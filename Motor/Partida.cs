using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  Sessão de jogo: detém o estado (jogador + monstro atual) e concentra as
        regras de movimentação, combate, poção e morte/respawn.
        A camada de apresentação (o projeto Godot) chama os métodos e exibe
        as mensagens retornadas. */
    public partial class Partida
    {
        public Jogador Jogador { get; private set; }

        // Monstros vivos do local atual (Fase 13): recriados a cada mudança de
        // local a partir dos templates do Mundo; um local pode ter mais de um
        public List<Monstro> MonstrosAtuais { get; private set; }

        // A arma do conjunto em uso; sem nenhuma, as mãos (nunca nula)
        public Arma ArmaSelecionada => Jogador.Arma;

        public Partida()
        {
            Jogador = new Jogador(Jogador.VidaInicial, Jogador.VidaInicial, 0, 0);
            // A espada inicial já vem na mão, antes do primeiro MoverPara
            Jogador.Inventario.Add(new InventarioItem(Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA), 1) { Lugar = new Lugar(Slot.MaoPrincipal, 1) });
            MonstrosAtuais = new List<Monstro>();
            Refugio = Mundo.LocalPorID(Mundo.LOCAL_ID_CASA);
            Mana = Jogador.ManaMaxima;
        }

        // Uma aventura nova, com quem o jogador criou. O começo é o mesmo para todos
        public Partida(string nome, Aparencia aparencia) : this()
        {
            Jogador.Aparencia = aparencia;
            Jogador.Nome = Identidade.NomePadrao(aparencia);
            Renomear(nome);
        }

        // Um nome que não serve é recusado, e fica o que havia
        public bool Renomear(string nome)
        {
            if (Identidade.Problema(nome) != null)
                return false;
            Jogador.Nome = Identidade.Limpa(nome);
            return true;
        }

        // Segundos de jogo, somados pela apresentação (o relógio é dela)
        public double TempoDeJogo { get; set; }

        /*  Move o jogador para um novo local: gate de entrada, cura na Casa, quests,
            recompensa especial e respawn de monstro.
            Retorna as mensagens que a camada de apresentação deve exibir. */
        public List<string> MoverPara(Local novoLocal)
        {
            var mensagens = new List<string>();

            // A saída usada depende de algo que o jogador ainda não fez
            var passagem = Bloqueio(novoLocal);
            if (passagem != null)
            {
                mensagens.Add(passagem.Aviso + Environment.NewLine);
                return mensagens;
            }

            // Se o local exige um item que o jogador não tem, bloqueia a entrada
            if (!Jogador.TemItemNecessarioParaEntrarNesteLocal(novoLocal))
            {
                mensagens.Add($"Você precisa ter um {novoLocal.ItemNecessarioEntrar.Nome} para acessar este local.{Environment.NewLine}");
                return mensagens;
            }

            Entra(novoLocal, mensagens);
            return mensagens;
        }

        // A chegada, sem perguntar se podia: quem anda passa antes por MoverPara
        private void Entra(Local novoLocal, List<string> mensagens)
        {
            // A cura e o respawn de monstro só ocorrem em mudanças reais de local.
            // Ao encerrar um combate, a apresentação não reentra em MoverPara (ver Atacar),
            // então o monstro derrotado só volta quando o jogador sair e voltar a este local.
            bool mudouDeLocal = !ReferenceEquals(novoLocal, Jogador.LocalAtual);
            if (mudouDeLocal && Jogador.LocalAtual?.RepovoaNoDescanso == true)
                _sobreviventes[Jogador.LocalAtual.ID] = MonstrosAtuais.Select(m => m.Vaga).ToList();
            Jogador.LocalAtual = novoLocal;
            Jogador.Visitados.Add(novoLocal.ID);

            // Apenas a Casa cura a vida (total): nos demais locais o jogador
            // mantém a vida que tinha (cura em campo só com poção)
            if (mudouDeLocal && novoLocal.ID == Mundo.LOCAL_ID_CASA)
            {
                if (Voltariam)
                    mensagens.Add($"Em casa, você se recupera. Além da mata, os caminhos voltam a ter passos.{Environment.NewLine}");
                Descansa();
            }

            RegistraFeito(novoLocal.FeitoDaChegada, mensagens);

            // Lógica de quest do local
            if (novoLocal.QuestDisponivelAqui != null)
            {
                bool jogadorJaTemQuest    = Jogador.TemEstaQuest(novoLocal.QuestDisponivelAqui);
                bool jogadorJaCompletouQuest = Jogador.QuestEstaCompletada(novoLocal.QuestDisponivelAqui);

                if (!jogadorJaTemQuest)
                    RecebeQuest(novoLocal.QuestDisponivelAqui, mensagens);
                // O que se pede pode já estar feito: a que é só de feitos termina na hora
                bool podeConcluir = jogadorJaTemQuest || novoLocal.QuestDisponivelAqui.Feitos.Count > 0;
                if (podeConcluir && !jogadorJaCompletouQuest && Jogador.CumpriuQuest(novoLocal.QuestDisponivelAqui))
                    ConcluiQuest(novoLocal.QuestDisponivelAqui, mensagens);
            }

            // Recompensa especial: o Porrete é concedido uma única vez, na primeira
            // quest completada (qualquer uma), para ser usado no resto da jornada
            if (!Jogador.RecebeuRecompensaPorrete && Jogador.Quests.Any(jq => jq.Completado))
            {
                mensagens.Add(Environment.NewLine);
                mensagens.Add($"O povoado agradece a sua ajuda: você recebeu um Porrete!{Environment.NewLine}");

                Recebe(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE), mensagens);
                Jogador.RecebeuRecompensaPorrete = true;
            }

            // Lógica de monstros do local: são recriados apenas quando o jogador
            // realmente muda de local (sai e volta), evitando o respawn instantâneo
            // logo após a derrota.
            if (mudouDeLocal)
            {
                MonstrosAtuais.Clear();
                LimpaDisparos();
                Encerrar(EmUso);
                BaixaEscudo();
                _combate = 0; // a luta ficou para trás
                PovoaLocal(novoLocal);

                // Num mapa grande, quem está longe não se vê da entrada
                if (novoLocal.Encontros.Count == 0)
                    foreach (var monstro in MonstrosAtuais)
                        mensagens.Add($"Você vê um(a) {monstro.Nome}{Environment.NewLine}");
            }
        }

        // ---- Quests ----

        private void RecebeQuest(Quest quest, List<string> mensagens)
        {
            mensagens.Add(Environment.NewLine);
            mensagens.Add($"Você recebeu a quest: {quest.Nome}.{Environment.NewLine}");
            mensagens.Add($"{quest.DescricaoPara(Jogador)}{Environment.NewLine}");
            if (quest.QuestCompletadaItem.Count > 0)
                mensagens.Add($"Para completá-la, retorne com:{Environment.NewLine}");

            foreach (var qci in quest.QuestCompletadaItem)
            {
                var nomeItem = qci.Quantidade == 1 ? qci.Detalhes.Nome : qci.Detalhes.NomePlural;
                mensagens.Add($"{qci.Quantidade} {nomeItem}{Environment.NewLine}");
            }

            mensagens.Add(Environment.NewLine);
            Jogador.Quests.Add(new JogadorQuest(quest));
        }

        private void ConcluiQuest(Quest quest, List<string> mensagens)
        {
            mensagens.Add(Environment.NewLine);
            mensagens.Add($"Você completou '{quest.Nome}'.{Environment.NewLine}");

            Jogador.RemovaItensDeQuestCompletada(quest);

            mensagens.Add($"Você recebe:{Environment.NewLine}");
            mensagens.Add($"{quest.PontosExperienciaRecompensa} pontos de experiência{Environment.NewLine}");
            mensagens.Add($"{quest.OuroRecompensa} ouro{Environment.NewLine}");
            mensagens.Add($"{quest.ItemRecompensa.Nome}{Environment.NewLine}");
            mensagens.Add(Environment.NewLine);

            GanhaExperiencia(quest.PontosExperienciaRecompensa, mensagens);
            Jogador.Ouro += quest.OuroRecompensa;

            Recebe(quest.ItemRecompensa, mensagens);
            Jogador.MarqueQuestCompletada(quest);
        }

        // Aonde ir agora por uma quest (nulo = ela não diz, ou já acabou): o próximo
        // objetivo, onde vive quem deixa o que ela pede ou, com tudo feito, quem a deu
        public Local DestinoDe(JogadorQuest jq)
        {
            if (jq.Completado)
                return null;
            var quest = jq.Detalhes;
            if (quest.Feitos.Find(f => !Jogador.Fez(f.Feito)) is { } falta)
                return Mundo.LocalDoFeito(falta.Feito);
            if (!Jogador.CumpriuQuest(quest))
                return Mundo.Locais.Where(l => l.Encontros.Count == 0)
                    .MaxBy(l => l.MonstrosVivosAqui.Count(m => m.LootTable.Any(il => quest.QuestCompletadaItem.Any(q => q.Detalhes.ID == il.Detalhes.ID))));
            return Mundo.Locais.Find(l => l.QuestDisponivelAqui == quest);
        }

        // ---- Feitos, passagens e achados ----

        // O que impede de ir daqui para o destino (nulo = nada)
        public Passagem Bloqueio(Local destino) =>
            Jogador.LocalAtual?.Passagens.Find(p => ReferenceEquals(p.Destino, destino) && !Jogador.Fez(p.Feito));

        private void RegistraFeito(int feito, List<string> mensagens)
        {
            if (feito == 0 || !Jogador.Feitos.Add(feito))
                return;
            foreach (var quest in Jogador.Quests.Where(q => !q.Completado && q.Detalhes.ConcluiSozinha && Jogador.CumpriuQuest(q.Detalhes)).ToList())
                ConcluiQuest(quest.Detalhes, mensagens);
        }

        // A tranca que fecha o atalho para o destino, se ela fica deste lado (nulo =
        // não há o que abrir daqui)
        public Achado TrancaDaqui(Local destino) => Bloqueio(destino)?.Tranca is { } tranca && Existe(tranca) ? tranca : null;

        // Existe para este jogador, no Local em que ele está
        public bool Existe(Achado achado) =>
            Jogador.LocalAtual?.ID == achado.LocalID && (achado.FeitoExigido == 0 || Jogador.Fez(achado.FeitoExigido));

        // Falta algo para alcançá-lo: o encontro que o guarda ou o item que pede
        public bool Impedido(Achado achado) => !Jogador.Fez(achado.ID)
            && (achado.EncontroExigido != null && MonstrosAtuais.Any(m => m.Encontro == achado.EncontroExigido)
                || achado.ItemExigido != null && !Jogador.Tem(achado.ItemExigido));

        // O que se lê ao examiná-lo agora
        public string TextoDe(Achado achado) =>
            Impedido(achado) ? achado.Aviso
            : Jogador.Fez(achado.ID) ? achado.TextoDepois ?? achado.Texto
            : achado.Texto;

        /*  Examina algo do Local. Na primeira vez (e se nada impede), entrega o
            que há, começa a quest e registra o feito; depois, só se relê. */
        public List<string> Examinar(Achado achado)
        {
            var mensagens = new List<string>();
            if (!Existe(achado) || Jogador.Fez(achado.ID) || Impedido(achado))
                return mensagens;

            if (achado.ItemExigido != null)
                Jogador.Inventario.First(ii => ii.Detalhes.ID == achado.ItemExigido.ID).Quantidade--;
            foreach (var item in achado.Itens)
            {
                // Equipamento é um de cada: quem já o comprou não o ganha outra vez
                if (EhEquipamento(item.Detalhes) && Jogador.Tem(item.Detalhes))
                    continue;
                mensagens.Add($"Você encontrou: {item.Quantidade} {(item.Quantidade == 1 ? item.Detalhes.Nome : item.Detalhes.NomePlural)}{Environment.NewLine}");
                for (int i = 0; i < item.Quantidade; i++)
                    Recebe(item.Detalhes, mensagens);
            }
            if (achado.Ouro > 0)
            {
                Jogador.Ouro += achado.Ouro;
                mensagens.Add($"Você encontrou {achado.Ouro} de ouro.{Environment.NewLine}");
            }
            if (achado.Experiencia > 0)
            {
                mensagens.Add($"Você recebe {achado.Experiencia} pontos de experiência.{Environment.NewLine}");
                GanhaExperiencia(achado.Experiencia, mensagens);
            }
            if (achado.DesfazMonstros)
            {
                MonstrosAtuais.Clear();
                LimpaDisparos();
            }
            if (achado.Quest != null && !Jogador.TemEstaQuest(achado.Quest))
                RecebeQuest(achado.Quest, mensagens);
            RegistraFeito(achado.ID, mensagens);
            return mensagens;
        }

        // ---- Monstros do Local, descanso e refúgio ----

        // Onde RepovoaNoDescanso: as vagas de quem ainda vive em cada Local já
        // visitado desde o último descanso
        private readonly Dictionary<int, List<int>> _sobreviventes = new Dictionary<int, List<int>>();
        public IReadOnlyDictionary<int, List<int>> Sobreviventes => _sobreviventes;

        // Quem escapou de uma luta volta inteiro: só a morte é lembrada
        private void PovoaLocal(Local local)
        {
            bool lembra = _sobreviventes.TryGetValue(local.ID, out var vagas);
            for (int vaga = 0; vaga < local.MonstrosVivosAqui.Count; vaga++)
            {
                var modelo = local.MonstrosVivosAqui[vaga];
                if (lembra && !vagas.Contains(vaga) || modelo.Unico && Jogador.Fez(modelo.FeitoDaDerrota))
                    continue;
                MonstrosAtuais.Add(CriaMonstro(modelo, local, vaga));
            }
        }

        // Há quem voltaria aos mapas grandes com um descanso
        public bool Voltariam => _sobreviventes.Any(r => Mundo.LocalPorID(r.Key).MonstrosVivosAqui
            .Where((m, vaga) => !r.Value.Contains(vaga) && !(m.Unico && Jogador.Fez(m.FeitoDaDerrota))).Any());

        // Cura e devolve os monstros aos mapas grandes
        private void Descansa()
        {
            Jogador.VidaAtual = Jogador.VidaMaximaEfetiva;
            Folego = FolegoMaximo;
            Mana = Jogador.ManaMaxima;
            RecargaDaPocao = RecargaDaPocaoDeMana = 0;
            _sobreviventes.Clear();
        }

        /*  Descansa onde há um fogo e um teto (Local.TemDescanso): a mesma cura da
            Casa e, como nela, o mundo lá fora se repovoa. */
        public List<string> Descansar()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.TemDescanso != true)
                return mensagens;
            Descansa();
            mensagens.Add($"Você descansa junto ao fogo. Lá fora, a estrada volta a ter passos.{Environment.NewLine}");
            return mensagens;
        }

        /*  Dorme numa cama (Local.TemCama): um descanso completo e, ao acordar, a
            reserva de Jogador.Descanso cheia. Só com sono: gasta a reserva e passada a
            EsperaDoSono, a mesma em qualquer cama. Recusado, nada muda. Não muda o
            refúgio nem salva. */
        public List<string> Dormir()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.TemCama != true)
                return mensagens;
            if (ImpedeDormir is { } impede)
            {
                mensagens.Add(impede + Environment.NewLine);
                return mensagens;
            }
            Descansa();
            EsperaDoSono = EntreSonos;
            Jogador.Descanso = Jogador.DescansoCheio;
            mensagens.Add($"Você dormiu bem: +{Jogador.BonusDoDescanso}% de experiência por inimigo derrotado, até render mais {Jogador.Descanso}.{Environment.NewLine}");
            return mensagens;
        }

        // Segundos de jogo (PassaTempo: em pausa, não passam) entre um sono e outro
        public const double EntreSonos = 300;
        public double EsperaDoSono { get; private set; }

        // Por que não dá para dormir agora (nulo = dá)
        public string ImpedeDormir
        {
            get
            {
                var porque = new List<string>();
                if (Jogador.Descanso > 0)
                    porque.Add($"o último descanso ainda rende (mais {Jogador.Descanso} de experiência, lutando)");
                if (EsperaDoSono > 0)
                {
                    int s = (int)Math.Ceiling(EsperaDoSono);
                    porque.Add($"o sono só volta depois de {(s < 60 ? "" : $"{s / 60} min")}{(s >= 60 && s % 60 > 0 ? " " : "")}{(s % 60 > 0 ? $"{s % 60} s" : "")} de aventura");
                }
                return porque.Count == 0 ? null : $"Ainda sem sono: {string.Join(", e ", porque)}.";
            }
        }

        // Onde o jogador acorda se cair. Só muda quando ele pede
        public Local Refugio { get; private set; }

        public List<string> DefinirRefugio()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.PodeSerRefugio != true || ReferenceEquals(Refugio, Jogador.LocalAtual))
                return mensagens;
            Refugio = Jogador.LocalAtual;
            mensagens.Add($"Seu refúgio agora é: {Refugio.Nome}. Se cair em combate, é aqui que você acorda.{Environment.NewLine}");
            return mensagens;
        }

        /*  Instancia um monstro vivo a partir do template do Mundo (dados
            fixos do mundo: dano, XP, ouro e LootTable). Usado na troca de
            local e no load de save. */
        private static Monstro CriaMonstro(Monstro modelo, Local local, int vaga)
        {
            var monstro = new Monstro(
                modelo.ID, modelo.Nome, modelo.DanoMinimo, modelo.DanoMaximo, modelo.IntervaloAtaque,
                modelo.PontosExperienciaRecompensa, modelo.OuroRecompensa,
                modelo.VidaMaxima, modelo.VidaMaxima)
            {
                FeitoDaDerrota = modelo.FeitoDaDerrota,
                Unico = modelo.Unico,
                IgnoraArmadura = modelo.IgnoraArmadura,
                Natureza = modelo.Natureza,
                NaturezaDeLonge = modelo.NaturezaDeLonge,
                Resistente = modelo.Resistente,
                Socorro = modelo.Socorro,
                Vaga = vaga,
                Encontro = local.EncontroDaVaga(vaga)?.Nome,
            };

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
            _golpes = new List<Golpe>();
            AbreGuarda();
            var mensagens = new List<string>();
            var atingidos = alvos.Where(MonstrosAtuais.Contains).Distinct().Take(armaAtual.AlvosMaximos).ToList();
            foreach (var alvo in atingidos)
                GolpeiaMonstro(armaAtual, alvo, mensagens);
            if (atingidos.Count > 0) // lutar devolve o fôlego
                Folego += FolegoPorSegundoGolpeando * Jogador.IntervaloCom(armaAtual);
            return mensagens;
        }

        // O que a última ação fez aos monstros, na ordem em que os feriu: um ataque, um corte de
        // habilidade, o acerto de uma flecha ou o golpe de um monstro (o troco do Revide)
        private List<Golpe> _golpes = new List<Golpe>();
        public IReadOnlyList<Golpe> Golpes => _golpes;

        // percentual: quanto do golpe da arma (as habilidades)
        private void GolpeiaMonstro(Arma armaAtual, Monstro alvo, List<string> mensagens, int percentual = 100)
        {
            var (minimo, maximo) = Jogador.DanoCom(armaAtual);
            GolpeiaMonstro(alvo, minimo, maximo, Jogador.CriticoCom(armaAtual), mensagens, percentual, armaAtual.TipoDeDano);
        }

        // Com os números já em mãos: os de agora ou os de quando a flecha saiu
        private void GolpeiaMonstro(Monstro alvo, int minimo, int maximo, int chanceDeCritico, List<string> mensagens, int percentual, TipoDeDano tipo)
        {
            _combate = TempoDeCombate;
            int danoAoMonstro = GeradorNumeroAleatorio.NumeroEntre(minimo, maximo);

            // Crítico: dobra o dano
            bool critico = GeradorNumeroAleatorio.NumeroEntre(1, 100) <= chanceDeCritico;
            if (critico)
                danoAoMonstro *= 2;
            if (percentual != 100)
                danoAoMonstro = Jogador.Parte(danoAoMonstro, percentual);

            _golpes.Add(new Golpe(alvo, danoAoMonstro, critico, tipo, Math.Min(danoAoMonstro, alvo.VidaAtual)));
            alvo.VidaAtual -= danoAoMonstro;
            mensagens.Add($"Você acertou o(a) {alvo.Nome} e causou {danoAoMonstro} ponto(s) de dano{(critico ? " (CRÍTICO!)" : "")}.{Environment.NewLine}");

            if (alvo.VidaAtual <= 0)
            {
                mensagens.Add(Environment.NewLine);
                mensagens.Add($"Você derrotou o(a) {alvo.Nome}{Environment.NewLine}");

                // Descansado, o combate rende um pouco mais (arredondado para cima)
                int extra = Math.Min(Jogador.Descanso, (alvo.PontosExperienciaRecompensa * Jogador.BonusDoDescanso + 99) / 100);
                Jogador.Descanso -= extra;
                GanhaExperiencia(alvo.PontosExperienciaRecompensa + extra, mensagens);
                mensagens.Add($"Você recebe {alvo.PontosExperienciaRecompensa} pontos de experiência{(extra > 0 ? $", e mais {extra} pelo descanso" : "")}.{Environment.NewLine}");
                if (extra > 0 && Jogador.Descanso == 0)
                    mensagens.Add($"O efeito do descanso passou.{Environment.NewLine}");

                Jogador.Ouro             += alvo.OuroRecompensa;
                mensagens.Add($"Você recebe {alvo.OuroRecompensa} de ouro.{Environment.NewLine}");

                // Sorteia o loot do monstro
                var itensSaqueados = alvo.LootTable
                    .Where(il => GeradorNumeroAleatorio.NumeroEntre(1, 100) <= il.PorcentagemDrop)
                    .Where(il => !(EhEquipamento(il.Detalhes) && Jogador.Tem(il.Detalhes))) // um de cada basta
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
                    var nomeItem = item.Quantidade == 1 ? item.Detalhes.Nome : item.Detalhes.NomePlural;
                    mensagens.Add($"Seu saque: {item.Quantidade} {nomeItem}{Environment.NewLine}");
                    Recebe(item.Detalhes, mensagens);
                }

                // Encerra o combate deste monstro: ele sai da luta (os demais
                // monstros do local continuam vivos) sem reentrar em MoverPara:
                // não ressuscita no local nem o jogador ganha cura gratuita.
                // Só volta se o jogador sair e voltar a este local.
                MonstrosAtuais.Remove(alvo);
                RegistraFeito(alvo.FeitoDaDerrota, mensagens);

                mensagens.Add(Environment.NewLine);
            }
        }

        /*  Turno completo de combate por turnos: ataque do jogador ao primeiro
            monstro vivo do local seguido, se ele sobreviver, do contra-ataque.
            Se o jogador morre, acorda no refúgio. */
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
            morte é aplicada (refúgio, ouro, respawn). Sem monstro em combate,
            não faz nada. */
        public List<string> AtaqueDoMonstro(Monstro monstro, Chegada? chegada = null)
        {
            _golpes = new List<Golpe>();
            var mensagens = new List<string>();
            if (monstro != null && MonstrosAtuais.Contains(monstro))
                FereJogador(monstro, true, chegada, mensagens);
            return mensagens;
        }

        // ---- Socorro entre monstros ----

        // Quem este poderia curar agora: o mais ferido dos companheiros do encontro
        public Monstro QuemSocorrer(Monstro autor) => autor.Socorro <= 0 ? null
            : MonstrosAtuais.Where(m => m != autor && m.Encontro == autor.Encontro && m.VidaMaxima - m.VidaAtual >= autor.Socorro / 2).MinBy(m => (double)m.VidaAtual / m.VidaMaxima);

        /*  Um monstro terminou de socorrer outro: devolve-lhe vida, sem passar da
            máxima. Devolve quem foi curado (nulo: ninguém, também se ele já caiu). */
        public Monstro Socorrer(Monstro autor, Monstro ferido)
        {
            if (!MonstrosAtuais.Contains(autor) || !MonstrosAtuais.Contains(ferido) || autor == ferido || autor.Socorro <= 0)
                return null;
            ferido.VidaAtual = Math.Min(ferido.VidaMaxima, ferido.VidaAtual + autor.Socorro);
            return ferido;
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
        public List<string> AcertoDoDisparo(Disparo disparo, Chegada? chegada = null)
        {
            _golpes = new List<Golpe>();
            var mensagens = new List<string>();
            if (_disparos.Remove(disparo))
                FereJogador(disparo.Autor, false, chegada, mensagens);
            return mensagens;
        }

        /*  O projétil se perdeu (parede, alcance) sem ferir ninguém. */
        public void DisparoPerdido(Disparo disparo) => _disparos.Remove(disparo);

        // Todo dano ao jogador passa por aqui: o Revide, a armadura, o escudo, o Brado e a
        // Barreira arcana, nesta ordem. Sem chegada, o golpe não vem de lado nenhum, e o escudo não o encontra
        private void FereJogador(Monstro monstro, bool dePerto, Chegada? chegada, List<string> mensagens)
        {
            _combate = TempoDeCombate;
            if (Apara(monstro, dePerto, mensagens))
                return;
            int danoAoJogador = GeradorNumeroAleatorio.NumeroEntre(monstro.DanoMinimo, monstro.DanoMaximo);
            var natureza = dePerto ? monstro.Natureza : monstro.NaturezaDeLonge ?? monstro.Natureza;
            int aparado = danoAoJogador - Jogador.DanoRecebido(danoAoJogador, monstro.IgnoraArmadura, natureza);
            int sorteado = danoAoJogador;
            danoAoJogador -= aparado;
            int seguro = SeguraNoEscudo(danoAoJogador, natureza, chegada);
            danoAoJogador -= seguro;
            if (Firmeza > 0)
                danoAoJogador -= danoAoJogador * _aparaDaFirmeza / 100;
            if (seguro > 0)
                danoAoJogador = Math.Max(danoAoJogador, (sorteado * PassaPeloEscudo + 99) / 100);
            int absorvido = AbsorveNaBarreira(danoAoJogador);
            danoAoJogador -= absorvido;
            string defesas = string.Join(", ", new[] { aparado > 0 ? $"a armadura aparou {aparado}" : null, seguro > 0 ? $"o escudo segurou {seguro}" : null, absorvido > 0 ? $"a barreira absorveu {absorvido}" : null }.Where(d => d != null));
            mensagens.Add($"O(A) {monstro.Nome} causou a você {danoAoJogador} pontos de dano{(defesas != "" ? $" ({defesas})" : "")}.{Environment.NewLine}");

            Jogador.VidaAtual -= danoAoJogador;

            if (Jogador.VidaAtual <= 0)
                MorreuNaMaoDo(monstro, mensagens);
        }

        // ---- Equipamento ----

        // Do que basta ter um
        public static bool EhEquipamento(Item item) => item is Equipamento;

        /*  Todo item que entra passa por aqui. Uma arma nova ocupa um conjunto que esteja
            vazio, para a tecla de trocar já servir; nunca o que está em uso, nem o lugar
            de outra: ganhar um item não muda como se luta. */
        private void Recebe(Item item, List<string> mensagens)
        {
            Jogador.AdicioneItemAoInventario(item);
            PreparaVagaDeMana(item);
            if (item is not Arma arma)
                return;
            if (Jogador.Falta(arma) is { } falta)
            {
                mensagens.Add($"{arma.Nome} {falta}. Fica na mochila até lá.{Environment.NewLine}");
                return;
            }
            foreach (var lugar in Mundo.Lugares.Where(l => arma.Cabe(l) && l.Conjunto != Jogador.ConjuntoAtivo && Jogador.Em(l) == null
                && !(arma.DuasMaos && Jogador.Em(new Lugar(Slot.MaoSecundaria, l.Conjunto)) != null)).Take(1))
            {
                Jogador.Inventario[^1].Lugar = lugar;
                mensagens.Add($"{arma.Nome}: no conjunto {lugar.Conjunto}.{Environment.NewLine}");
            }
        }

        // Onde a peça vai, se o jogador não diz: no conjunto em uso. Se lá ela tiraria algo da outra
        // mão (uma arma de duas mãos e um escudo), num em que não tire, se houver: a arma, num
        // vazio; o escudo, num com arma ou, na falta dele, num vazio: nada desarma quem não pediu
        public Lugar LugarPadrao(Equipamento peca)
        {
            if (new Lugar(peca.Slot) is { NaMao: false } corpo)
                return corpo;
            var lugares = Enumerable.Range(1, Conjuntos.Total).Select(c => new Lugar(peca.Slot, c)).Where(peca.Cabe).OrderBy(l => l.Conjunto != Jogador.ConjuntoAtivo).ToList();
            bool Serve(Lugar l) => !Jogador.Disputados(peca, l).Any()
                && (l.Conjunto == Jogador.ConjuntoAtivo || (peca.Slot == Slot.MaoPrincipal ? Jogador.Em(l) == null : Pronto(l.Conjunto)));
            return lugares.Where(Serve).Concat(lugares.Where(l => Jogador.Em(l) == null && !Jogador.Disputados(peca, l).Any())).Append(lugares[0]).First();
        }

        /*  Põe a peça no lugar. A que estava ali vai para onde esta estava, se servir, ou
            para a mochila: nada some e nada se duplica. */
        public List<string> Equipar(InventarioItem item, Lugar lugar)
        {
            var mensagens = new List<string>();
            if (!Jogador.Inventario.Contains(item) || item.Quantidade <= 0)
                mensagens.Add($"Você não tem {item.Detalhes.Nome} no inventário.{Environment.NewLine}");
            else if (item.Detalhes is not Equipamento peca || !peca.Cabe(lugar))
                mensagens.Add($"{item.Detalhes.Nome} não serve aí.{Environment.NewLine}");
            else if (Jogador.Falta(peca) is { } falta)
                mensagens.Add($"{peca.Nome} {falta}.{Environment.NewLine}");
            else if (item.Lugar != lugar && !Travado(mensagens))
            {
                var antes = item.Lugar;
                var ocupante = Jogador.Em(lugar);
                item.Lugar = lugar;
                if (ocupante != null)
                    ocupante.Lugar = antes; // o mesmo slot: serve nos dois sentidos
                var soltos = SoltaOutraMao(item);
                if (ocupante != null)
                    soltos.AddRange(SoltaOutraMao(ocupante));
                LimitaVida();
                mensagens.Add((!lugar.NaMao ? $"Você vestiu: {peca.Nome}."
                    : lugar.Conjunto == Jogador.ConjuntoAtivo ? $"Você equipou o(a) {peca.Nome}."
                    : $"{peca.Nome}: no conjunto {lugar.Conjunto}.") + Environment.NewLine);
                foreach (var solto in soltos)
                    mensagens.Add($"Não cabem nas mesmas mãos: {solto.Detalhes.Nome} voltou para a mochila.{Environment.NewLine}");
            }
            return mensagens;
        }

        // Uma arma de duas mãos não divide o conjunto: o que estava na outra mão é guardado
        private List<InventarioItem> SoltaOutraMao(InventarioItem item)
        {
            var soltos = item.Lugar is { } lugar ? Jogador.Disputados((Equipamento)item.Detalhes, lugar).ToList() : new List<InventarioItem>();
            foreach (var outro in soltos)
                outro.Lugar = null;
            return soltos;
        }

        /*  Tira a peça de onde está. Ela continua do jogador, na mochila. */
        public List<string> Guardar(InventarioItem item)
        {
            var mensagens = new List<string>();
            if (item.Lugar == null || !Jogador.Inventario.Contains(item) || Travado(mensagens))
                return mensagens;
            mensagens.Add($"{(item.Lugar.Value.NaMao ? "Você guardou" : "Você tirou")}: {item.Detalhes.Nome}.{Environment.NewLine}");
            item.Lugar = null;
            LimitaVida();
            return mensagens;
        }

        // Sem a joia, a vida e a mana que ela dava se vão; pô-la de volta não as devolve
        private void LimitaVida()
        {
            Jogador.VidaAtual = Math.Min(Jogador.VidaAtual, Jogador.VidaMaximaEfetiva);
            Mana = _mana;
        }

        /*  Com os pontos de volta, uma peça pode pedir o que ele não tem mais: vai para a
            mochila, e nada se perde. Sem arma no conjunto em uso, passa-se a outro. */
        private void GuardaOQueNaoServe(List<string> mensagens)
        {
            bool desarmou = false; // quem já estava de mãos vazias, por escolha, continua
            foreach (var item in Jogador.Inventario.Where(ii => ii.Lugar != null && !Jogador.PodeUsar((Equipamento)ii.Detalhes)))
            {
                desarmou |= item.Lugar == new Lugar(Slot.MaoPrincipal, Jogador.ConjuntoAtivo);
                item.Lugar = null;
                mensagens.Add($"{item.Detalhes.Nome} {Jogador.Falta((Equipamento)item.Detalhes)}: foi para a mochila.{Environment.NewLine}");
            }
            if (desarmou && ProximoConjunto is var outro and not 0)
                Jogador.ConjuntoAtivo = outro;
            LimitaVida();
        }

        // Um conjunto está pronto se tem arma: escudo sozinho não luta
        public bool Pronto(int conjunto) => Jogador.Em(new Lugar(Slot.MaoPrincipal, conjunto)) != null;

        /*  Passa a usar outro conjunto. Um vazio é recusado: a tecla de trocar nunca
            deixa ninguém de mãos vazias no meio de uma luta. */
        public List<string> AtivarConjunto(int conjunto)
        {
            var mensagens = new List<string>();
            if (conjunto == Jogador.ConjuntoAtivo)
                return mensagens;
            if (!Pronto(conjunto))
            {
                mensagens.Add($"O conjunto {conjunto} está vazio.{Environment.NewLine}");
                return mensagens;
            }
            Jogador.ConjuntoAtivo = conjunto;
            mensagens.Add($"Conjunto {conjunto}: {Jogador.Arma.Nome}.{Environment.NewLine}");
            return mensagens;
        }

        // O próximo conjunto pronto (0 = não há outro)
        public int ProximoConjunto => Enumerable.Range(1, Conjuntos.Total - 1)
            .Select(passo => (Jogador.ConjuntoAtivo - 1 + passo) % Conjuntos.Total + 1).FirstOrDefault(Pronto);

        public List<string> TrocarConjunto() => ProximoConjunto is var proximo and not 0 ? AtivarConjunto(proximo)
            : new List<string> { $"Não há arma em outro conjunto.{Environment.NewLine}" };

        /*  Passa a usar esta arma: ativa o conjunto em que ela está ou, se está na
            mochila, a põe no que está em uso. */
        public List<string> Empunhar(InventarioItem item)
        {
            var arma = (Arma)item.Detalhes;
            var mensagens = new List<string>();
            if (item.Lugar == null)
            {
                mensagens = Equipar(item, LugarPadrao(arma));
                if (item.Lugar == null)
                    return mensagens;
            }
            Jogador.ConjuntoAtivo = item.Lugar.Value.Conjunto;
            return new List<string> { $"Você equipou o(a) {arma.Nome}.{Environment.NewLine}" };
        }

        // A peça do jogador com esta definição, de preferência a que já está equipada
        private InventarioItem PecaDe(Item item) =>
            Jogador.Inventario.Where(ii => ii.Detalhes.ID == item.ID && ii.Quantidade > 0).OrderBy(ii => ii.Lugar == null).FirstOrDefault();

        public List<string> SelecionarArma(Arma arma) => PecaDe(arma) is { } item ? Empunhar(item)
            : new List<string> { $"Você não tem {arma.Nome} no inventário.{Environment.NewLine}" };

        /*  Veste a armadura do inventário ou, se é a que já está no corpo, a tira. */
        public List<string> Vestir(Armadura armadura) => PecaDe(armadura) is not { } item
            ? new List<string> { $"Você não tem {armadura.Nome} no inventário.{Environment.NewLine}" }
            : item.Lugar != null ? Guardar(item) : Equipar(item, LugarPadrao(armadura));

        /*  A poção que a tecla bebe: a mais fraca que baste para o que falta de vida ou, se
            nenhuma basta, a mais forte que houver (nula = nenhuma). */
        public PocaoCura PocaoIndicada
        {
            get
            {
                // A interface pergunta a cada passo: percorre a mochila sem criar nada
                PocaoCura basta = null, forte = null;
                int falta = Jogador.VidaMaximaEfetiva - Jogador.VidaAtual;
                foreach (var ii in Jogador.Inventario)
                {
                    if (ii.Quantidade <= 0 || ii.Detalhes is not PocaoCura p)
                        continue;
                    if (Jogador.CuraCom(p) >= falta && (basta == null || p.PorcentagemCura < basta.PorcentagemCura))
                        basta = p;
                    if (forte == null || p.PorcentagemCura >= forte.PorcentagemCura)
                        forte = p;
                }
                return basta ?? forte;
            }
        }

        // Segundos entre uma poção e outra, sejam quais forem (Fase 20-B). A espera é do
        // jogador, e não da poção nem da arma. Só a arena a muda, para comparar
        public double EsperaDaPocao { get; set; } = 5;
        public double RecargaDaPocao { get; private set; }

        /*  Usa uma poção de cura: sem poção no inventário nada acontece e,
            com a vida cheia ou logo depois de outra, a poção não é consumida.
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

            // Cedo demais depois da última: nem gasta a poção nem recomeça a espera
            if (RecargaDaPocao > 0)
            {
                mensagens.Add($"Ainda é cedo para outra poção: espere {Math.Ceiling(RecargaDaPocao)} s.{Environment.NewLine}");
                return mensagens;
            }

            // Aplica cura sem exceder a vida máxima
            Jogador.VidaAtual = Math.Min(Jogador.VidaAtual + Jogador.CuraCom(pocao), Jogador.VidaMaximaEfetiva);

            Folego += pocao.Folego;

            // Remove a poção do inventário
            itemPocao.Quantidade--;
            RecargaDaPocao = EsperaDaPocao;

            mensagens.Add($"Você bebeu uma {pocao.Nome}{Environment.NewLine}");

            return mensagens;
        }

        // A última morte, para a apresentação contar o que houve (não é salva)
        public Morte UltimaMorte { get; private set; }

        /*  Única rotina de morte: cobra a penalidade de ouro (25%, arredondado para
            baixo) e o jogador acorda no refúgio, inteiro, com os caminhos repovoados,
            seja qual for o refúgio. O descanso que ainda houver não se perde.
            Tudo acontece aqui, de uma vez: a apresentação só mostra depois. */
        private void MorreuNaMaoDo(Monstro monstro, List<string> mensagens)
        {
            int ouroPerdido = Jogador.Ouro / 4;

            mensagens.Add($"O(A) {monstro.Nome} matou você.{Environment.NewLine}");
            if (ouroPerdido > 0)
                mensagens.Add($"Você perdeu {ouroPerdido} de ouro por conta da derrota.{Environment.NewLine}");

            Jogador.Ouro -= ouroPerdido;
            if (Jogador.LocalAtual?.RepovoaNoDescanso == true)
                _sobreviventes[Jogador.LocalAtual.ID] = MonstrosAtuais.Select(m => m.Vaga).ToList();
            MonstrosAtuais.Clear();
            UltimaMorte = new Morte(monstro.Nome, ouroPerdido, Refugio, Voltariam);

            _recargas.Clear();
            Firmeza = 0;
            DesfazBarreira();
            BaixaEscudo();
            // Não é uma viagem: nenhuma passagem ou porta o detém
            _sobreviventes.Clear();
            Jogador.LocalAtual = null;
            mensagens.Add($"Você acorda em: {Refugio.Nome}.{Environment.NewLine}");
            Entra(Refugio, mensagens);
            Descansa();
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

        /*  Gasta um ponto de atributo. O Vigor novo já vem cheio; a mana da Inteligência, não. */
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
                case Atributo.Inteligencia: Jogador.Inteligencia++; break;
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
            if (Jogador.LocalAtual?.Lojas.Any(l => l.Itens.Contains(item)) != true)
                return mensagens;

            if (EhEquipamento(item) && Jogador.Tem(item))
                mensagens.Add($"Você já tem: {item.Nome}.{Environment.NewLine}");
            else if (Jogador.Ouro < item.Preco)
                mensagens.Add($"Ouro insuficiente: {item.Nome} custa {item.Preco}.{Environment.NewLine}");
            else
            {
                Jogador.Ouro -= item.Preco;
                mensagens.Add($"Você comprou: {item.Nome} ({item.Preco} de ouro).{Environment.NewLine}");
                Recebe(item, mensagens);
            }
            return mensagens;
        }

        /*  Vende tantos de um item só, material ou lembrança. É assim, um a um e de propósito,
            que se vende o que alguma oficina usa. */
        public List<string> Vender(Item item, int quantidade)
        {
            var mensagens = new List<string>();
            if (item == null || Jogador.LocalAtual?.Lojas.Any(l => l.CompraLembrancas) != true)
                return mensagens;
            int pode = Jogador.QuantidadeVendavel(item);
            if (quantidade < 1 || quantidade > pode)
            {
                mensagens.Add((pode == 0 ? $"Você não tem {item.Nome} para vender." : $"Você só pode vender {pode}: {item.Nome}.") + Environment.NewLine);
                return mensagens;
            }
            Jogador.Gasta(item, quantidade);
            Jogador.Ouro += quantidade * item.Preco;
            mensagens.Add($"Você vendeu: {quantidade} {(quantidade == 1 ? item.Nome : item.NomePlural)} ({quantidade * item.Preco} de ouro).{Environment.NewLine}");
            return mensagens;
        }

        /*  Vende de uma vez todas as lembranças de caça que nenhuma quest vai
            pedir e nenhuma oficina usa (Jogador.Lembrancas). */
        public List<string> VenderLembrancas()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.Lojas.Any(l => l.CompraLembrancas) != true)
                return mensagens;

            int total = Jogador.ValorDasLembrancas;
            if (total == 0)
            {
                mensagens.Add($"Você não tem lembranças de caça para vender.{Environment.NewLine}");
                return mensagens;
            }

            foreach (var item in Jogador.Lembrancas.ToList())
                Jogador.Gasta(item, Jogador.QuantidadeVendavel(item));
            Jogador.Ouro += total;
            mensagens.Add($"Você vendeu suas lembranças de caça por {total} de ouro.{Environment.NewLine}");
            return mensagens;
        }

        // Barato no começo, uma decisão depois. Quem já tinha gasto pontos quando a Inteligência
        // chegou refaz a conta uma vez de graça (Salvamento.MigraDaVersao10)
        public int PrecoRedistribuicao => Jogador.Fez(Mundo.FEITO_ID_PODE_REPENSAR) ? 0 : 10 * Jogador.Level;

        /*  Devolve todos os pontos de atributo para distribuir de novo. */
        public List<string> RedistribuirPontos()
        {
            var mensagens = new List<string>();
            if (Jogador.LocalAtual?.Lojas.Any(l => l.RedistribuiPontos) != true)
                return mensagens;

            if (Jogador.PontosDistribuidos == 0)
                mensagens.Add($"Você não tem pontos distribuídos.{Environment.NewLine}");
            else if (Jogador.Ouro < PrecoRedistribuicao)
                mensagens.Add($"Ouro insuficiente: redistribuir os pontos custa {PrecoRedistribuicao}.{Environment.NewLine}");
            else
            {
                Jogador.Ouro -= PrecoRedistribuicao;
                Jogador.Feitos.Remove(Mundo.FEITO_ID_PODE_REPENSAR);
                ZerarPontos();
                mensagens.Add($"Seus pontos voltaram: {Jogador.PontosDisponiveis} para distribuir.{Environment.NewLine}");
                GuardaOQueNaoServe(mensagens);
            }
            return mensagens;
        }

        private void ZerarPontos()
        {
            Jogador.Forca = Jogador.Agilidade = Jogador.Vigor = Jogador.Inteligencia = Jogador.AtributoInicial;
            LimitaVida();
        }

        /*  Save (Fase 14): grava o estado do jogo em JSON no caminho
            informado (a camada de apresentação decide o local do arquivo;
            nunca dentro do repositório). O conteúdo é todo estado do Motor —
            ver Salvamento. Retorna false se a escrita no disco falhar. */
        public bool Salvar(string caminho)
        {
            var estado = Salvamento.ParaEstado(this);
            estado.SalvoEm = DateTime.UtcNow;
            return Salvamento.EscreverArquivo(caminho, estado);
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
            UltimaMorte = null;
            TempoDeJogo = Math.Max(0, estado.TempoDeJogo);
            Refugio = Mundo.LocalPorID(estado.RefugioId) is { PodeSerRefugio: true } refugio ? refugio : Mundo.LocalPorID(Mundo.LOCAL_ID_CASA);
            Jogador.Nome = estado.Nome;
            Jogador.Aparencia = estado.Aparencia;
            Jogador.VidaAtual = estado.VidaAtual;
            Jogador.VidaMaxima = estado.VidaMaxima;
            Jogador.Ouro = estado.Ouro;
            Jogador.PontosExperiencia = estado.PontosExperiencia;
            Jogador.Descanso = Math.Clamp(estado.Descanso, 0, Jogador.DescansoCheio);
            EsperaDoSono = Math.Clamp(estado.EsperaDoSono, 0, EntreSonos);
            Jogador.RecebeuRecompensaPorrete = estado.RecebeuRecompensaPorrete;
            Jogador.Feitos.Clear();
            Jogador.Feitos.UnionWith(estado.Feitos);
            Jogador.Forca = estado.Forca;
            Jogador.Agilidade = estado.Agilidade;
            Jogador.Vigor = estado.Vigor;
            Jogador.Inteligencia = estado.Inteligencia;
            // Distribuição impossível (regra de pontos mudou, arquivo editado):
            // os pontos voltam para o jogador em vez de o save ser recusado
            if (new[] { estado.Forca, estado.Agilidade, estado.Vigor, estado.Inteligencia }.Min() < Jogador.AtributoInicial
                || (long)estado.Forca + estado.Agilidade + estado.Vigor + estado.Inteligencia - 4 * Jogador.AtributoInicial > (Jogador.Level - 1) * Jogador.PontosPorLevel)
                ZerarPontos();

            Jogador.Inventario = new List<InventarioItem>();
            foreach (var item in estado.Inventario)
                Jogador.Inventario.Add(new InventarioItem(Mundo.ItemPorID(item.ItemId), item.Quantidade) { Lugar = item.Lugar });
            Jogador.ConjuntoAtivo = estado.ConjuntoAtivo;
            foreach (var item in Jogador.Inventario)
                SoltaOutraMao(item);
            GuardaOQueNaoServe(new List<string>());
            Jogador.Visitados.Clear();
            Jogador.Visitados.UnionWith(estado.Visitados);
            Jogador.Visitados.Add(estado.LocalId);

            Jogador.Quests = new List<JogadorQuest>();
            foreach (var quest in estado.Quests)
            {
                var jogadorQuest = new JogadorQuest(Mundo.QuestPorID(quest.QuestId));
                jogadorQuest.Completado = quest.Completado;
                Jogador.Quests.Add(jogadorQuest);
            }

            _sobreviventes.Clear();
            foreach (var regiao in estado.Regioes)
                _sobreviventes[regiao.LocalId] = regiao.Vagas;

            Jogador.EsqueceHabilidades();
            foreach (int id in estado.Habilidades)
                Jogador.Aprende(Mundo.HabilidadePorID(id));
            foreach (var atalho in estado.Atalhos)
                atalho.Habilidades.CopyTo(Jogador.Atalhos(atalho.Tipo));
            estado.Consumiveis.CopyTo(Jogador.Consumiveis);
            Encerrar(EmUso);
            Firmeza = 0;
            DesfazBarreira();
            BaixaEscudo();
            _combate = Math.Clamp(estado.Combate, 0, TempoDeCombate); // carregar não é uma saída da luta
            Folego = estado.Folego;
            Mana = estado.Mana;
            RecargaDaPocao = Math.Clamp(estado.RecargaDaPocao, 0, EsperaDaPocao);
            RecargaDaPocaoDeMana = Math.Clamp(estado.RecargaDaPocaoDeMana, 0, EsperaDaPocaoDeMana);
            _recargas.Clear();
            foreach (var recarga in estado.Recargas)
                DefineRecarga(recarga.HabilidadeId, Math.Min(recarga.Segundos, Mundo.HabilidadePorID(recarga.HabilidadeId).Recarga));

            LimpaDisparos();
            MonstrosAtuais = new List<Monstro>();
            for (int i = 0; i < estado.Monstros.Count; i++)
            {
                var monstroSalvo = estado.Monstros[i];
                // Até a versão 2 não se guardava a vaga: valia a ordem
                var monstro = CriaMonstro(Mundo.MonstroPorID(monstroSalvo.MonstroId), Jogador.LocalAtual, monstroSalvo.Vaga ?? i);
                monstro.VidaAtual = monstroSalvo.VidaAtual;
                MonstrosAtuais.Add(monstro);
            }
        }
    }
}
