using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  Sessão de jogo: detém o estado (jogador + monstro atual) e concentra as
        regras de movimentação, combate, poção e morte/respawn.
        A camada de apresentação (o projeto Godot) chama os métodos e exibe
        as mensagens retornadas. */
    public class Partida
    {
        public Jogador Jogador { get; private set; }

        // Monstros vivos do local atual (Fase 13): recriados a cada mudança de
        // local a partir dos templates do Mundo; um local pode ter mais de um
        public List<Monstro> MonstrosAtuais { get; private set; }

        // A arma atualmente em uso pelo jogador (Fase 12): estado da Partida,
        // não do inventário — selecionar não altera quantidades nem duplica itens
        public Arma ArmaSelecionada { get; private set; }

        public Partida()
        {
            Jogador = new Jogador(Jogador.VidaInicial, Jogador.VidaInicial, 0, 0);
            // A espada inicial é adicionada antes do primeiro MoverPara, para que
            // o inventário já apareça com ela ao iniciar o jogo
            Jogador.Inventario.Add(new InventarioItem(Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA), 1));
            ArmaSelecionada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
            MonstrosAtuais = new List<Monstro>();
        }

        /*  Move o jogador para um novo local: gate de entrada, cura na Casa, quests,
            recompensa especial e respawn de monstro.
            Retorna as mensagens que a camada de apresentação deve exibir. */
        public List<string> MoverPara(Local novoLocal)
        {
            var mensagens = new List<string>();

            // Se o local exige um item que o jogador não tem, bloqueia a entrada
            if (!Jogador.TemItemNecessarioParaEntrarNesteLocal(novoLocal))
            {
                mensagens.Add($"Você precisa ter um {novoLocal.ItemNecessarioEntrar.Nome} para acessar este local.{Environment.NewLine}");
                return mensagens;
            }

            // A cura e o respawn de monstro só ocorrem em mudanças reais de local.
            // Ao encerrar um combate, a apresentação não reentra em MoverPara (ver Atacar),
            // então o monstro derrotado só volta quando o jogador sair e voltar a este local.
            bool mudouDeLocal = !ReferenceEquals(novoLocal, Jogador.LocalAtual);
            Jogador.LocalAtual = novoLocal;

            // Apenas a Casa cura a vida (total): nos demais locais o jogador
            // mantém a vida que tinha (cura em campo só com poção)
            if (mudouDeLocal && novoLocal.ID == Mundo.LOCAL_ID_CASA)
                Jogador.VidaAtual = Jogador.VidaMaximaEfetiva;

            // Lógica de quest do local
            if (novoLocal.QuestDisponivelAqui != null)
            {
                bool jogadorJaTemQuest    = Jogador.TemEstaQuest(novoLocal.QuestDisponivelAqui);
                bool jogadorJaCompletouQuest = Jogador.QuestEstaCompletada(novoLocal.QuestDisponivelAqui);

                if (jogadorJaTemQuest)
                {
                    if (!jogadorJaCompletouQuest && Jogador.TemTodosItensParaCompletarQuest(novoLocal.QuestDisponivelAqui))
                    {
                        mensagens.Add(Environment.NewLine);
                        mensagens.Add($"Você completou '{novoLocal.QuestDisponivelAqui.Nome}'.{Environment.NewLine}");

                        Jogador.RemovaItensDeQuestCompletada(novoLocal.QuestDisponivelAqui);

                        mensagens.Add($"Você recebe:{Environment.NewLine}");
                        mensagens.Add($"{novoLocal.QuestDisponivelAqui.PontosExperienciaRecompensa} pontos de experiência{Environment.NewLine}");
                        mensagens.Add($"{novoLocal.QuestDisponivelAqui.OuroRecompensa} ouro{Environment.NewLine}");
                        mensagens.Add($"{novoLocal.QuestDisponivelAqui.ItemRecompensa.Nome}{Environment.NewLine}");
                        mensagens.Add(Environment.NewLine);

                        GanhaExperiencia(novoLocal.QuestDisponivelAqui.PontosExperienciaRecompensa, mensagens);
                        Jogador.Ouro              += novoLocal.QuestDisponivelAqui.OuroRecompensa;

                        Jogador.AdicioneItemAoInventario(novoLocal.QuestDisponivelAqui.ItemRecompensa);
                        Jogador.MarqueQuestCompletada(novoLocal.QuestDisponivelAqui);
                    }
                }
                else
                {
                    // Jogador ainda não tem a quest: entrega ela
                    mensagens.Add(Environment.NewLine);
                    mensagens.Add($"Você recebeu a quest: {novoLocal.QuestDisponivelAqui.Nome}.{Environment.NewLine}");
                    mensagens.Add($"{novoLocal.QuestDisponivelAqui.Descricao}{Environment.NewLine}");
                    mensagens.Add($"Para completá-la, retorne com:{Environment.NewLine}");

                    foreach (var qci in novoLocal.QuestDisponivelAqui.QuestCompletadaItem)
                    {
                        var nomeItem = qci.Quantidade == 1 ? qci.Detalhes.Nome : qci.Detalhes.NomePlural;
                        mensagens.Add($"{qci.Quantidade} {nomeItem}{Environment.NewLine}");
                    }

                    mensagens.Add(Environment.NewLine);
                    Jogador.Quests.Add(new JogadorQuest(novoLocal.QuestDisponivelAqui));
                }
            }

            // Recompensa especial: o Porrete é concedido uma única vez, na primeira
            // quest completada (qualquer uma), para ser usado no resto da jornada
            if (!Jogador.RecebeuRecompensaPorrete && Jogador.Quests.Any(jq => jq.Completado))
            {
                mensagens.Add(Environment.NewLine);
                mensagens.Add($"O povoado agradece a sua ajuda: você recebeu um Porrete!{Environment.NewLine}");

                Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
                Jogador.RecebeuRecompensaPorrete = true;
            }

            // Lógica de monstros do local: são recriados apenas quando o jogador
            // realmente muda de local (sai e volta), evitando o respawn instantâneo
            // logo após a derrota.
            if (mudouDeLocal)
            {
                MonstrosAtuais.Clear();
                _disparos.Clear();

                foreach (var monstroNormal in novoLocal.MonstrosVivosAqui)
                {
                    mensagens.Add($"Você vê um(a) {monstroNormal.Nome}{Environment.NewLine}");
                    MonstrosAtuais.Add(CriaMonstro(monstroNormal));
                }
            }

            return mensagens;
        }

        /*  Instancia um monstro vivo a partir do template do Mundo (dados
            fixos do mundo: dano, XP, ouro e LootTable). Usado na troca de
            local e no load de save. */
        private Monstro CriaMonstro(Monstro modelo)
        {
            var monstro = new Monstro(
                modelo.ID, modelo.Nome, modelo.DanoMinimo, modelo.DanoMaximo, modelo.IntervaloAtaque,
                modelo.PontosExperienciaRecompensa, modelo.OuroRecompensa,
                modelo.VidaMaxima, modelo.VidaMaxima);

            foreach (var itemLoot in modelo.LootTable)
                monstro.LootTable.Add(itemLoot);

            return monstro;
        }

        /*  Ataque do jogador: dano da arma com os atributos, crítico (sorteado
            para cada alvo) e morte do monstro (XP, ouro e loot). A arma limita
            quantos dos alvos são atingidos, na ordem dada (o mais próximo
            primeiro). O monstro não contra-ataca: esta é a parte do turno que
            pertence ao jogador (também usada pelo combate espacial). Só vale
            quem está em combate (MonstrosAtuais); sem alvo válido, não faz nada. */
        public List<string> AtaqueDoJogador(Arma armaAtual, params Monstro[] alvos)
        {
            var mensagens = new List<string>();
            foreach (var alvo in alvos.Where(MonstrosAtuais.Contains).Distinct().Take(armaAtual.AlvosMaximos).ToList())
                GolpeiaMonstro(armaAtual, alvo, mensagens);
            return mensagens;
        }

        private void GolpeiaMonstro(Arma armaAtual, Monstro alvo, List<string> mensagens)
        {
            var (minimo, maximo) = Jogador.DanoCom(armaAtual);
            int danoAoMonstro = GeradorNumeroAleatorio.NumeroEntre(minimo, maximo);

            // Crítico: dobra o dano
            bool critico = GeradorNumeroAleatorio.NumeroEntre(1, 100) <= Jogador.CriticoCom(armaAtual);
            if (critico)
                danoAoMonstro *= 2;

            alvo.VidaAtual -= danoAoMonstro;
            mensagens.Add($"Você acertou o(a) {alvo.Nome} e causou {danoAoMonstro} ponto(s) de dano{(critico ? " (CRÍTICO!)" : "")}.{Environment.NewLine}");

            if (alvo.VidaAtual <= 0)
            {
                mensagens.Add(Environment.NewLine);
                mensagens.Add($"Você derrotou o(a) {alvo.Nome}{Environment.NewLine}");

                GanhaExperiencia(alvo.PontosExperienciaRecompensa, mensagens);
                mensagens.Add($"Você recebe {alvo.PontosExperienciaRecompensa} pontos de experiência.{Environment.NewLine}");

                Jogador.Ouro             += alvo.OuroRecompensa;
                mensagens.Add($"Você recebe {alvo.OuroRecompensa} de ouro.{Environment.NewLine}");

                // Sorteia o loot do monstro
                var itensSaqueados = alvo.LootTable
                    .Where(il => GeradorNumeroAleatorio.NumeroEntre(1, 100) <= il.PorcentagemDrop)
                    .Select(il => new InventarioItem(il.Detalhes, 1))
                    .ToList();

                // Garante ao menos o item comum se nada caiu
                if (itensSaqueados.Count == 0)
                {
                    itensSaqueados = alvo.LootTable
                        .Where(il => il.EItemComum)
                        .Select(il => new InventarioItem(il.Detalhes, 1))
                        .ToList();
                }

                foreach (var item in itensSaqueados)
                {
                    Jogador.AdicioneItemAoInventario(item.Detalhes);
                    var nomeItem = item.Quantidade == 1 ? item.Detalhes.Nome : item.Detalhes.NomePlural;
                    mensagens.Add($"Seu saque: {item.Quantidade} {nomeItem}{Environment.NewLine}");
                }

                // Encerra o combate deste monstro: ele sai da luta (os demais
                // monstros do local continuam vivos) sem reentrar em MoverPara:
                // não ressuscita no local nem o jogador ganha cura gratuita.
                // Só volta se o jogador sair e voltar a este local.
                MonstrosAtuais.Remove(alvo);
                if (alvo.ID == Mundo.MONSTRO_ID_ARANHA_GIGANTE)
                    Jogador.DerrotouAranha = true;

                mensagens.Add(Environment.NewLine);
            }
        }

        /*  Turno completo de combate por turnos: ataque do jogador ao primeiro
            monstro vivo do local seguido, se ele sobreviver, do contra-ataque.
            Se o jogador morre, é teletransportado para a Casa. */
        public List<string> Atacar(Arma armaAtual)
        {
            var mensagens = AtaqueDoJogador(armaAtual, MonstrosAtuais.Count > 0 ? MonstrosAtuais[0] : null);

            // Monstro ainda vivo: contra-ataca
            if (MonstrosAtuais.Count > 0)
                mensagens.AddRange(AtaqueDoMonstro(MonstrosAtuais[0]));

            return mensagens;
        }

        /*  Ataque de um monstro específico contra o jogador (dano de
            DanoMinimo a DanoMaximo). Não há erro sorteado: evita-se o golpe
            saindo do alcance, o que a apresentação decide. Usado pelo
            contra-ataque do combate por turnos
            (Atacar) e pelo combate espacial (quando a apresentação avisa que o
            inimigo está em posição de atacar). Se o jogador morre, a regra de
            morte é aplicada (Casa, ouro, respawn). Sem monstro em combate,
            não faz nada. */
        public List<string> AtaqueDoMonstro(Monstro monstro)
        {
            var mensagens = new List<string>();
            if (monstro != null && MonstrosAtuais.Contains(monstro))
                FereJogador(monstro, mensagens);
            return mensagens;
        }

        // ---- Projéteis dos monstros ----

        private readonly List<Disparo> _disparos = new List<Disparo>();

        /*  Um monstro em combate lança um projétil (nulo: não está em combate). */
        public Disparo Disparar(Monstro monstro)
        {
            if (monstro == null || !MonstrosAtuais.Contains(monstro))
                return null;
            var disparo = new Disparo(monstro);
            _disparos.Add(disparo);
            return disparo;
        }

        /*  O projétil atingiu o jogador: o dano do autor, uma vez só. Um disparo
            de uma luta que já acabou não faz nada. */
        public List<string> AcertoDoDisparo(Disparo disparo)
        {
            var mensagens = new List<string>();
            if (_disparos.Remove(disparo))
                FereJogador(disparo.Autor, mensagens);
            return mensagens;
        }

        /*  O projétil se perdeu (parede, alcance) sem ferir ninguém. */
        public void DisparoPerdido(Disparo disparo) => _disparos.Remove(disparo);

        // Todo dano ao jogador passa por aqui
        private void FereJogador(Monstro monstro, List<string> mensagens)
        {
            int danoAoJogador = GeradorNumeroAleatorio.NumeroEntre(monstro.DanoMinimo, monstro.DanoMaximo);
            mensagens.Add($"O(A) {monstro.Nome} causou a você {danoAoJogador} pontos de dano.{Environment.NewLine}");

            Jogador.VidaAtual -= danoAoJogador;

            if (Jogador.VidaAtual <= 0)
                MorreuNaMaoDo(monstro, mensagens);
        }

        /*  Seleciona a arma em uso pelo jogador. A arma precisa estar no
            inventário (quantidade > 0); senão a seleção é recusada.
            Selecionar não altera o inventário: a arma continua onde estava. */
        public List<string> SelecionarArma(Arma arma)
        {
            var mensagens = new List<string>();

            var itemArma = Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == arma.ID && ii.Detalhes is Arma);

            if (itemArma == null || itemArma.Quantidade <= 0)
            {
                mensagens.Add($"Você não tem {arma.Nome} no inventário.{Environment.NewLine}");
                return mensagens;
            }

            ArmaSelecionada = (Arma)itemArma.Detalhes;
            mensagens.Add($"Você equipou o(a) {arma.Nome}.{Environment.NewLine}");

            return mensagens;
        }

        /*  Usa uma poção de cura: sem poção no inventário nada acontece e,
            com a vida cheia, a poção não é consumida.
            Usar a poção não consome o turno: o monstro não contra-ataca. */
        public List<string> UsarPocao(PocaoCura pocao)
        {
            var mensagens = new List<string>();

            // Com a vida cheia a poção não é consumida e o turno não é gasto
            // (o monstro não contra-ataca)
            if (Jogador.VidaAtual >= Jogador.VidaMaximaEfetiva)
            {
                mensagens.Add($"Sua vida já está cheia; a {pocao.Nome} não foi utilizada.{Environment.NewLine}");
                return mensagens;
            }

            // Sem poção no inventário: nada acontece
            var itemPocao = Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == pocao.ID);
            if (itemPocao == null || itemPocao.Quantidade <= 0)
            {
                mensagens.Add($"Você não tem uma {pocao.Nome} para usar.{Environment.NewLine}");
                return mensagens;
            }

            // Aplica cura sem exceder a vida máxima
            int cura = (int)Math.Ceiling(Jogador.VidaMaximaEfetiva * pocao.PorcentagemCura / 100.0);
            Jogador.VidaAtual = Math.Min(Jogador.VidaAtual + cura, Jogador.VidaMaximaEfetiva);

            // Remove a poção do inventário
            itemPocao.Quantidade--;

            mensagens.Add($"Você bebeu uma {pocao.Nome}{Environment.NewLine}");

            return mensagens;
        }

        // Única rotina de morte: teletransporta o jogador para a casa e cobra a
        // penalidade de ouro (perde 25% do ouro, arredondado para baixo)
        private void MorreuNaMaoDo(Monstro monstro, List<string> mensagens)
        {
            int ouroPerdido = Jogador.Ouro / 4;

            mensagens.Add($"O(A) {monstro.Nome} matou você.{Environment.NewLine}");
            if (ouroPerdido > 0)
                mensagens.Add($"Você perdeu {ouroPerdido} de ouro por conta da derrota.{Environment.NewLine}");

            Jogador.Ouro -= ouroPerdido;
            MonstrosAtuais.Clear();

            mensagens.AddRange(MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA)));
        }

        // Concentra o ganho de XP. Subir de level enche a vida e dá pontos de atributo
        private void GanhaExperiencia(int quantidade, List<string> mensagens)
        {
            int levelAntes = Jogador.Level;
            Jogador.PontosExperiencia = Math.Min(Jogador.ExperienciaMaxima, Jogador.PontosExperiencia + quantidade);

            if (Jogador.Level > levelAntes)
            {
                Jogador.VidaAtual = Math.Max(Jogador.VidaAtual, Jogador.VidaMaximaEfetiva);
                mensagens.Add($"Você subiu para o nível {Jogador.Level}! Pontos de atributo para distribuir: {Jogador.PontosDisponiveis}.{Environment.NewLine}");
            }
        }

        /*  Gasta um ponto de atributo. O Vigor novo já vem cheio. */
        public List<string> DistribuirPonto(Atributo atributo)
        {
            var mensagens = new List<string>();
            if (Jogador.PontosDisponiveis <= 0)
            {
                mensagens.Add($"Você não tem pontos para distribuir.{Environment.NewLine}");
                return mensagens;
            }

            switch (atributo)
            {
                case Atributo.Forca: Jogador.Forca++; break;
                case Atributo.Agilidade: Jogador.Agilidade++; break;
                case Atributo.Vigor:
                    Jogador.Vigor++;
                    Jogador.VidaAtual += Jogador.VidaPorVigor;
                    break;
            }
            return mensagens;
        }

        // ---- Comércio: só com a loja do local atual ----

        public List<string> Comprar(Item item)
        {
            var mensagens = new List<string>();
            var loja = Jogador.LocalAtual?.Loja;
            if (loja == null || !loja.Itens.Contains(item))
                return mensagens;

            if (item is Arma && Jogador.Inventario.Any(ii => ii.Detalhes.ID == item.ID && ii.Quantidade > 0))
                mensagens.Add($"Você já tem: {item.Nome}.{Environment.NewLine}");
            else if (Jogador.Ouro < item.Preco)
                mensagens.Add($"Ouro insuficiente: {item.Nome} custa {item.Preco}.{Environment.NewLine}");
            else
            {
                Jogador.Ouro -= item.Preco;
                Jogador.AdicioneItemAoInventario(item);
                mensagens.Add($"Você comprou: {item.Nome} ({item.Preco} de ouro).{Environment.NewLine}");
            }
            return mensagens;
        }

        /*  Vende de uma vez todas as lembranças de caça que nenhuma quest vai
            pedir (Jogador.QuantidadeVendavel). */
        public List<string> VenderLembrancas()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.Loja?.CompraLembrancas != true)
                return mensagens;

            int total = Jogador.ValorDasLembrancas;
            if (total == 0)
            {
                mensagens.Add($"Você não tem lembranças de caça para vender.{Environment.NewLine}");
                return mensagens;
            }

            foreach (var ii in Jogador.Inventario)
                ii.Quantidade -= Jogador.QuantidadeVendavel(ii.Detalhes);
            Jogador.Ouro += total;
            mensagens.Add($"Você vendeu suas lembranças de caça por {total} de ouro.{Environment.NewLine}");
            return mensagens;
        }

        // Barato no começo, uma decisão depois
        public int PrecoRedistribuicao => 10 * Jogador.Level;

        /*  Devolve todos os pontos de atributo para distribuir de novo. */
        public List<string> RedistribuirPontos()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.Loja?.RedistribuiPontos != true)
                return mensagens;

            if (Jogador.PontosDistribuidos == 0)
                mensagens.Add($"Você não tem pontos distribuídos.{Environment.NewLine}");
            else if (Jogador.Ouro < PrecoRedistribuicao)
                mensagens.Add($"Ouro insuficiente: redistribuir os pontos custa {PrecoRedistribuicao}.{Environment.NewLine}");
            else
            {
                Jogador.Ouro -= PrecoRedistribuicao;
                ZerarPontos();
                mensagens.Add($"Seus pontos voltaram: {Jogador.PontosDisponiveis} para distribuir.{Environment.NewLine}");
            }
            return mensagens;
        }

        private void ZerarPontos()
        {
            Jogador.Forca = Jogador.Agilidade = Jogador.Vigor = Jogador.AtributoInicial;
            Jogador.VidaAtual = Math.Min(Jogador.VidaAtual, Jogador.VidaMaximaEfetiva);
        }

        /*  Save (Fase 14): grava o estado do jogo em JSON no caminho
            informado (a camada de apresentação decide o local do arquivo;
            nunca dentro do repositório). O conteúdo é todo estado do Motor —
            ver Salvamento. Retorna false se a escrita no disco falhar. */
        public bool Salvar(string caminho)
        {
            return Salvamento.EscreverArquivo(caminho, Salvamento.ParaEstado(this));
        }

        /*  Load (Fase 14): restaura o estado do jogo a partir do arquivo.
            Retorna false (e não altera nada) se o arquivo não existir,
            estiver inválido/corrompido ou referenciar dados inexistentes no
            Mundo. O load não cura, ressuscita nem teleporta: ele restaura o
            estado exatamente como ele estava no save. */
        public bool Carregar(string caminho)
        {
            var estado = Salvamento.LerArquivo(caminho);
            if (estado == null)
                return false;

            AplicarEstado(estado);
            return true;
        }

        // Aplica o estado salvo à Partida (chamado só após a validação do
        // arquivo em LerArquivo). Monstros vivos são recriados como novas
        // instâncias a partir dos templates do Mundo, com o HP individual
        // do save; dados fixos (dano, XP, loot) vêm do template.
        private void AplicarEstado(Salvamento.EstadoJogo estado)
        {
            Jogador.LocalAtual = Mundo.LocalPorID(estado.LocalId);
            Jogador.VidaAtual = estado.VidaAtual;
            Jogador.VidaMaxima = estado.VidaMaxima;
            Jogador.Ouro = estado.Ouro;
            Jogador.PontosExperiencia = estado.PontosExperiencia;
            Jogador.RecebeuRecompensaPorrete = estado.RecebeuRecompensaPorrete;
            Jogador.DerrotouAranha = estado.DerrotouAranha;
            Jogador.Forca = estado.Forca;
            Jogador.Agilidade = estado.Agilidade;
            Jogador.Vigor = estado.Vigor;
            // Distribuição impossível (regra de pontos mudou, arquivo editado):
            // os pontos voltam para o jogador em vez de o save ser recusado
            if (Math.Min(estado.Forca, Math.Min(estado.Agilidade, estado.Vigor)) < Jogador.AtributoInicial
                || (long)estado.Forca + estado.Agilidade + estado.Vigor - 3 * Jogador.AtributoInicial > (Jogador.Level - 1) * Jogador.PontosPorLevel)
                ZerarPontos();

            Jogador.Inventario = new List<InventarioItem>();
            foreach (var item in estado.Inventario)
                Jogador.Inventario.Add(new InventarioItem(Mundo.ItemPorID(item.ItemId), item.Quantidade));

            Jogador.Quests = new List<JogadorQuest>();
            foreach (var quest in estado.Quests)
            {
                var jogadorQuest = new JogadorQuest(Mundo.QuestPorID(quest.QuestId));
                jogadorQuest.Completado = quest.Completado;
                Jogador.Quests.Add(jogadorQuest);
            }

            ArmaSelecionada = (Arma)Mundo.ItemPorID(estado.ArmaId);

            _disparos.Clear();
            MonstrosAtuais = new List<Monstro>();
            foreach (var monstroSalvo in estado.Monstros)
            {
                var monstro = CriaMonstro(Mundo.MonstroPorID(monstroSalvo.MonstroId));
                monstro.VidaAtual = monstroSalvo.VidaAtual;
                MonstrosAtuais.Add(monstro);
            }
        }
    }
}
