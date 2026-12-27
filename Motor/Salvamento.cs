using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Motor
{
    /*  Save/Load (Fase 14): converte o estado do jogo da Partida em uma
        estrutura de dados simples (IDs + números, sem objetos de domínio) e
        grava/lê em um arquivo JSON. O caminho do arquivo é decisão da
        apresentação (user:// no Godot; caminhos temporários nos testes) —
        o Motor só lê/escreve texto e não conhece o Godot.

        O arquivo representa ESTADO DO JOGO, não estado visual: local, vida,
        ouro, XP, inventário (e onde cada peça está equipada), quests e monstros vivos (com
        o HP individual de cada um). Não há nada de apresentação no save:
        posições 2D, câmera, HUD e sprites vivem no Godot e são
        reconstruídos a partir do Local salvo.

        Também não é persistido nada que venha dos templates do Mundo:
        nomes, dano, XP, ouro e LootTable dos monstros, e as propriedades dos
        itens (o save guarda só os IDs). O level não é salvo: é derivado do XP. */
    public static class Salvamento
    {
        public class EstadoInventarioItem
        {
            public int ItemId { get; set; }
            public int Quantidade { get; set; }
            // Onde está equipado, em números (ausentes = na mochila; assim até a versão 5)
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
            public int Slot { get; set; }
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
            public int Conjunto { get; set; }

            [JsonIgnore]
            public Lugar? Lugar
            {
                get => Slot == 0 ? null : new Lugar((Slot)Slot, Conjunto);
                set => (Slot, Conjunto) = ((int)(value?.Slot ?? 0), value?.Conjunto ?? 0);
            }
        }

        public class EstadoQuest
        {
            public int QuestId { get; set; }
            public bool Completado { get; set; }
        }

        public class EstadoMonstro
        {
            public int MonstroId { get; set; }
            public int VidaAtual { get; set; }
            public int? Vaga { get; set; } // ausente até a versão 2
        }

        // Quem ainda vive num mapa grande desde o último descanso
        public class EstadoRegiao
        {
            public int LocalId { get; set; }
            public List<int> Vagas { get; set; } = new List<int>();
        }

        // Os atalhos de um tipo de arma (0 = vazio) e uma recarga em andamento
        public class EstadoAtalhos
        {
            public TipoDeArma Tipo { get; set; }
            public List<int> Habilidades { get; set; } = new List<int>();
        }

        public class EstadoRecarga
        {
            public int HabilidadeId { get; set; }
            public double Segundos { get; set; }
        }

        // Versão do formato e das regras. Sem o campo (0): v0.1.0-alpha.
        // 2: v0.2.0-alpha. 3: v0.3.0-alpha (feitos, armadura, locais além da
        // Floresta). 4: v0.4.0-alpha (refúgio, descanso, tempo de jogo, data).
        // 5: Fase 19-A (nome e aparência). 6: Fase 19-B (cada peça diz onde está
        // equipada, e o conjunto de armas em uso). 7: Fase 19-C (habilidades, atalhos,
        // fôlego e recargas). 8: Fase 20 (lugares visitados, vagas de consumível; itens e lugares do vale, que uma
        // versão anterior não conhece). 9: Fase 21 (só itens, lugares e quests da Cidade, pelo mesmo
        // motivo: a v0.7.0-alpha diz "versão futura", e não "corrompido", e o original fica guardado).
        // 10: Fase 22-A.2 (só arcos e as habilidades deles, pelo mesmo motivo). 11: Fase 22-B.1 (Inteligência,
        // mana, a espera das poções de mana, cajados e feitiços). 12: Fase 22-B.1-B (a vaga de consumível vazia
        // por escolha se distingue da que nunca se mexeu; as vestimentas arcanas, pelo motivo da 9)
        public const int VersaoAtual = 12;

        public class EstadoJogo
        {
            public int Versao { get; set; }
            // Quando foi salvo (UTC) e quanto se jogou, em segundos: dizem respeito ao
            // arquivo, e não ao progresso (ver ParaTexto)
            public DateTime? SalvoEm { get; set; }
            public double TempoDeJogo { get; set; }
            // Ausentes até a versão 4: o protagonista de sempre, ainda sem nome
            public string Nome { get; set; }
            public Aparencia Aparencia { get; set; }
            public int LocalId { get; set; }
            public int VidaAtual { get; set; }
            public int VidaMaxima { get; set; }
            public int Ouro { get; set; }
            public int PontosExperiencia { get; set; }
            // Só lidos: até a versão 5, a arma e a armadura em uso (0 = nenhuma)
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public int? ArmaId { get; set; }
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public int? ArmaduraId { get; set; }
            public int ConjuntoAtivo { get; set; } = 1;
            public bool RecebeuRecompensaPorrete { get; set; }
            // Só lido: a versão 2 guardava este único feito
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public bool? DerrotouAranha { get; set; }
            public List<int> Feitos { get; set; } = new List<int>();
            public List<int> Visitados { get; set; } = new List<int>(); // ausente até a versão 7
            public int RefugioId { get; set; }  // 0, ou um que não serve mais: a Casa
            public int Descanso { get; set; }
            public double EsperaDoSono { get; set; } // segundos até poder dormir outra vez (ausente = 0: não pede outra versão)
            public int Forca { get; set; } = Jogador.AtributoInicial;
            public int Agilidade { get; set; } = Jogador.AtributoInicial;
            public int Vigor { get; set; } = Jogador.AtributoInicial;
            public int Inteligencia { get; set; } = Jogador.AtributoInicial; // ausente até a versão 10
            public List<EstadoInventarioItem> Inventario { get; set; } = new List<EstadoInventarioItem>();
            public List<EstadoQuest> Quests { get; set; } = new List<EstadoQuest>();
            public List<EstadoMonstro> Monstros { get; set; } = new List<EstadoMonstro>();
            public List<EstadoRegiao> Regioes { get; set; } = new List<EstadoRegiao>();
            // Ausentes até a versão 6: nada aprendido, fôlego cheio
            public List<int> Habilidades { get; set; } = new List<int>();
            public List<EstadoAtalhos> Atalhos { get; set; } = new List<EstadoAtalhos>();
            // Guardados para que salvar e carregar não os devolva cheios
            public double Folego { get; set; } = Partida.FolegoMaximo;
            public List<EstadoRecarga> Recargas { get; set; } = new List<EstadoRecarga>();
            public double Combate { get; set; } // segundos até a luta acabar
            public double RecargaDaPocao { get; set; } // segundos até poder beber outra (ausente = 0)
            public double Mana { get; set; } = int.MaxValue; // ausente até a versão 10: cheia (a Partida a limita)
            public double RecargaDaPocaoDeMana { get; set; }
            public List<int> Consumiveis { get; set; } // as vagas (ausente = a cura automática na primeira, como sempre foi)

            // Os itens que ele tem no corpo e nas mãos, para mostrar quem é sem abrir a aventura
            public IEnumerable<int> EmUso() => Inventario.Where(i => i.Lugar is { } l && (!l.NaMao || l.Conjunto == ConjuntoAtivo)).Select(i => i.ItemId);
        }

        private static readonly JsonSerializerOptions Opcoes = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

        // Estado atual da Partida => estrutura serializável
        public static EstadoJogo ParaEstado(Partida partida)
        {
            var estado = new EstadoJogo
            {
                Versao = VersaoAtual,
                TempoDeJogo = Math.Round(partida.TempoDeJogo),
                Nome = partida.Jogador.Nome,
                Aparencia = partida.Jogador.Aparencia,
                RefugioId = partida.Refugio.ID,
                Descanso = partida.Jogador.Descanso,
                EsperaDoSono = Math.Round(partida.EsperaDoSono, 2),
                LocalId = partida.Jogador.LocalAtual?.ID ?? 0,
                VidaAtual = partida.Jogador.VidaAtual,
                VidaMaxima = partida.Jogador.VidaMaxima,
                Ouro = partida.Jogador.Ouro,
                PontosExperiencia = partida.Jogador.PontosExperiencia,
                ConjuntoAtivo = partida.Jogador.ConjuntoAtivo,
                RecebeuRecompensaPorrete = partida.Jogador.RecebeuRecompensaPorrete,
                Feitos = partida.Jogador.Feitos.OrderBy(f => f).ToList(),
                Visitados = partida.Jogador.Visitados.OrderBy(v => v).ToList(),
                Forca = partida.Jogador.Forca,
                Agilidade = partida.Jogador.Agilidade,
                Vigor = partida.Jogador.Vigor,
                Inteligencia = partida.Jogador.Inteligencia,
            };

            estado.Habilidades = partida.Jogador.Habilidades.ToList();
            foreach (var tipo in Enum.GetValues<TipoDeArma>().Where(t => partida.Jogador.Atalhos(t).Any(id => id != 0)))
                estado.Atalhos.Add(new EstadoAtalhos { Tipo = tipo, Habilidades = partida.Jogador.Atalhos(tipo).ToList() });
            estado.Folego = Math.Round(partida.Folego, 2);
            estado.Combate = Math.Round(partida.RestoDoCombate, 2);
            estado.RecargaDaPocao = Math.Round(partida.RecargaDaPocao, 2);
            estado.Mana = Math.Round(partida.Mana, 2);
            estado.RecargaDaPocaoDeMana = Math.Round(partida.RecargaDaPocaoDeMana, 2);
            estado.Consumiveis = partida.Jogador.Consumiveis.ToList();
            foreach (var (id, segundos) in partida.Recargas.OrderBy(r => r.Key))
                estado.Recargas.Add(new EstadoRecarga { HabilidadeId = id, Segundos = Math.Round(segundos, 2) });

            foreach (var item in partida.Jogador.Inventario)
                estado.Inventario.Add(new EstadoInventarioItem { ItemId = item.Detalhes.ID, Quantidade = item.Quantidade, Lugar = item.Lugar });

            foreach (var quest in partida.Jogador.Quests)
                estado.Quests.Add(new EstadoQuest { QuestId = quest.Detalhes.ID, Completado = quest.Completado });

            // Monstros vivos (a ordem da lista é mantida); os mortos não
            // existem mais na Partida e por isso não entram no save
            foreach (var monstro in partida.MonstrosAtuais)
                estado.Monstros.Add(new EstadoMonstro { MonstroId = monstro.ID, VidaAtual = monstro.VidaAtual, Vaga = monstro.Vaga });

            foreach (var regiao in partida.Sobreviventes.OrderBy(r => r.Key))
                estado.Regioes.Add(new EstadoRegiao { LocalId = regiao.Key, Vagas = regiao.Value.ToList() });

            return estado;
        }

        // O progresso como texto: dois textos iguais = nada mudou entre eles. O tempo
        // passar não é progresso, nem o fôlego e a mana que ele devolve
        public static string ParaTexto(Partida partida)
        {
            var estado = ParaEstado(partida);
            estado.TempoDeJogo = 0;
            estado.Folego = estado.Combate = estado.RecargaDaPocao = estado.Mana = estado.RecargaDaPocaoDeMana = estado.EsperaDoSono = 0;
            estado.Recargas.Clear();
            return JsonSerializer.Serialize(estado, Opcoes);
        }

        // Grava o estado em JSON no caminho informado. false = falha de escrita
        // (disco, permissão, diretório inexistente). Escreve em um temporário e
        // só então substitui o arquivo: uma falha no meio da escrita não destrói
        // o save anterior. Um save de uma versão anterior ganha uma cópia (.v1,
        // .v2...) antes de ser substituído, para ainda abrir nela.
        public static bool EscreverArquivo(string caminho, EstadoJogo estado)
        {
            try
            {
                string temporario = caminho + ".tmp";
                // No disco de fato antes da troca: uma queda de energia não deixa um
                // arquivo vazio no lugar do bom
                using (var arquivo = File.Create(temporario))
                {
                    JsonSerializer.Serialize(arquivo, estado, Opcoes);
                    arquivo.Flush(true);
                }
                string copia = CopiaDaVersaoAnterior(caminho);
                if (copia != null && !File.Exists(copia))
                    File.Copy(caminho, copia);
                File.Move(temporario, caminho, true);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        // Onde guardar o arquivo atual, se ele é de uma versão anterior (nulo = não é)
        private static string CopiaDaVersaoAnterior(string caminho)
        {
            try
            {
                int versao = JsonSerializer.Deserialize<EstadoJogo>(File.ReadAllText(caminho), Opcoes)?.Versao ?? VersaoAtual;
                return versao < VersaoAtual ? $"{caminho}.v{Math.Max(1, versao)}" : null;
            }
            catch (Exception)
            {
                return null; // sem arquivo ou ilegível: nada a preservar
            }
        }

        /*  Save da v0.1.0-alpha para as regras atuais. A experiência nunca
            rebaixa o level; a vida (do jogador e dos monstros) mantém a
            proporção. Os pontos dos levels já ganhos ficam livres. */
        private static void MigraDaAlpha(EstadoJogo estado)
        {
            int levelAntigo = estado.PontosExperiencia / 100 + 1;
            int vidaMaximaAntiga = Math.Max(1, estado.VidaMaxima + (levelAntigo - 1) * 2);
            estado.PontosExperiencia = Math.Min(Jogador.ExperienciaMaxima,
                Math.Max(estado.PontosExperiencia, Jogador.ExperienciaParaLevel(levelAntigo)));
            estado.VidaMaxima = Jogador.VidaInicial;

            var jogador = new Jogador(0, estado.VidaMaxima, 0, estado.PontosExperiencia);
            estado.VidaAtual = Proporcao(estado.VidaAtual, vidaMaximaAntiga, jogador.VidaMaximaEfetiva);
            foreach (var monstro in estado.Monstros)
                monstro.VidaAtual = Proporcao(monstro.VidaAtual,
                    monstro.MonstroId == Mundo.MONSTRO_ID_ARANHA_GIGANTE ? 10 : 3, // a vida que tinham
                    Mundo.MonstroPorID(monstro.MonstroId).VidaMaxima);
        }

        // Até a versão 2 só havia um feito, a Aranha. Sem o registro dele, o saque
        // guardado o comprova
        private static void MigraDaVersao2(EstadoJogo estado)
        {
            if (estado.DerrotouAranha == true || estado.Inventario.Exists(item => item.Quantidade > 0
                && item.ItemId is Mundo.ITEM_ID_PRESA_DE_ARANHA or Mundo.ITEM_ID_SEDA_DE_ARANHA))
                estado.Feitos = new List<int> { Mundo.FEITO_ID_ARANHA };
            estado.DerrotouAranha = null;
        }

        // Até a versão 5 havia uma arma em uso e uma armadura vestida, apontadas de fora
        // do inventário. A arma fica no conjunto 1; no 2, a próxima que a tecla de trocar
        // traria, para ela continuar servindo
        private static void MigraDaVersao5(EstadoJogo estado)
        {
            Poe(estado.ArmaId, new Lugar(Slot.MaoPrincipal, 1));
            Poe(estado.ArmaduraId, new Lugar(Slot.Torso));
            var armas = estado.Inventario.Where(i => i.Quantidade > 0 && Mundo.ItemPorID(i.ItemId) is Arma).Select(i => i.ItemId).Distinct().ToList();
            if (armas.Count > 1)
                Poe(armas[(armas.IndexOf(estado.ArmaId.Value) + 1) % armas.Count], new Lugar(Slot.MaoPrincipal, 2));
            estado.ArmaId = estado.ArmaduraId = null;

            // O que estava em uso é do jogador, mesmo que a lista não o dissesse
            void Poe(int? itemId, Lugar lugar)
            {
                if (itemId is null or 0)
                    return;
                var item = estado.Inventario.Find(i => i.ItemId == itemId && i.Quantidade > 0);
                if (item == null)
                    estado.Inventario.Add(item = new EstadoInventarioItem { ItemId = itemId.Value, Quantidade = 1 });
                item.Lugar = lugar;
            }
        }

        // Até a versão 7 não se guardava por onde ele andou. Deduz-se do que fez: quem
        // passou da Floresta conhece o povoado inteiro; antes dela, basta a vizinhança
        private static void MigraDaVersao7(EstadoJogo estado)
        {
            var vistos = estado.Feitos.Select(Mundo.LocalDoFeito).Where(l => l != null).Select(l => l.ID)
                .Concat(estado.Regioes.Select(r => r.LocalId)).Append(estado.LocalId).Append(Mundo.LOCAL_ID_CASA).ToHashSet();
            if (vistos.Any(id => id > Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS) || estado.Feitos.Contains(Mundo.FEITO_ID_ARANHA))
                vistos.UnionWith(Mundo.Locais.Select(l => l.ID).Where(id => id <= Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS));
            else if (estado.LocalId != Mundo.LOCAL_ID_CASA || estado.Quests.Count > 0)
                vistos.UnionWith(new[] { Mundo.LOCAL_ID_PRACA }
                    .Concat(estado.Quests.Select(q => Mundo.Locais.Find(l => l.QuestDisponivelAqui?.ID == q.QuestId)?.ID ?? Mundo.LOCAL_ID_PRACA)));
            if (vistos.Any(id => id > Mundo.LOCAL_ID_ESTRADA_VELHA))
                vistos.Add(Mundo.LOCAL_ID_ESTRADA_VELHA);
            estado.Visitados = vistos.ToList();
        }

        // Até a versão 10 não havia Inteligência. Ninguém perde nem ganha pontos; quem já os tinha
        // distribuído pode refazê-los uma vez sem pagar, se quiser
        private static void MigraDaVersao10(EstadoJogo estado)
        {
            if (estado.Forca + estado.Agilidade + estado.Vigor > 3 * Jogador.AtributoInicial && !estado.Feitos.Contains(Mundo.FEITO_ID_PODE_REPENSAR))
                estado.Feitos.Add(Mundo.FEITO_ID_PODE_REPENSAR);
        }

        // Até a versão 11, 0 era tanto a vaga esvaziada como a que nunca se mexeu. A primeira nasce
        // cheia: vazia, foi ele. A segunda, só se ele já teve poção de mana (o Motor guarda na lista
        // até as que acabaram), porque a primeira que se ganha a ocupava
        private static void MigraDaVersao11(EstadoJogo estado)
        {
            if (estado.Consumiveis is { Count: > 1 } vagas && vagas[1] == 0 && !estado.Inventario.Exists(i => Mundo.ItemPorID(i.ItemId) is PocaoMana))
                vagas[1] = Jogador.NuncaMexida;
        }

        // Cada equipamento é uma peça só, num lugar em que cabe e que ninguém mais ocupa.
        // O que um arquivo editado disser de outro modo vai para a mochila: não se perde
        // a peça nem a aventura
        private static void ArrumaEquipamento(EstadoJogo estado)
        {
            const int maximo = 99; // um número absurdo não vira uma lista absurda
            var ocupados = new HashSet<Lugar>();
            var arrumado = new List<EstadoInventarioItem>();
            foreach (var item in estado.Inventario)
            {
                var peca = Mundo.ItemPorID(item.ItemId) as Equipamento;
                if (peca == null)
                    item.Lugar = null;
                else if (item.Lugar is { } lugar && (item.Quantidade <= 0 || !peca.Cabe(lugar) || !ocupados.Add(lugar)))
                    item.Lugar = null;
                arrumado.Add(item);
                if (peca == null || item.Quantidade <= 1)
                    continue;
                int copias = Math.Min(item.Quantidade, maximo) - 1;
                item.Quantidade = 1;
                for (int i = 0; i < copias; i++)
                    arrumado.Add(new EstadoInventarioItem { ItemId = item.ItemId, Quantidade = 1 });
            }
            estado.Inventario = arrumado;
            if (estado.ConjuntoAtivo is < 1 or > Conjuntos.Total)
                estado.ConjuntoAtivo = 1;
        }

        // Uma habilidade que não existe (ou não se sabe), um atalho repetido ou em que ela não
        // serve: some só isso, e a aventura abre
        private static void ArrumaHabilidades(EstadoJogo estado)
        {
            estado.Habilidades = (estado.Habilidades ?? new List<int>()).Where(id => Mundo.HabilidadePorID(id) != null).Distinct().ToList();
            var arrumados = new List<EstadoAtalhos>();
            foreach (var atalho in (estado.Atalhos ?? new List<EstadoAtalhos>()).Where(a => a?.Habilidades != null && Enum.IsDefined(a.Tipo)).DistinctBy(a => a.Tipo))
            {
                var vagas = new int[Jogador.AtalhosPorArma];
                for (int i = 0; i < Math.Min(vagas.Length, atalho.Habilidades.Count); i++)
                    if (estado.Habilidades.Contains(atalho.Habilidades[i]) && !vagas.Contains(atalho.Habilidades[i]) && Mundo.HabilidadePorID(atalho.Habilidades[i]).Serve(atalho.Tipo))
                        vagas[i] = atalho.Habilidades[i];
                arrumados.Add(new EstadoAtalhos { Tipo = atalho.Tipo, Habilidades = vagas.ToList() });
            }
            estado.Atalhos = arrumados;
            estado.Visitados = (estado.Visitados ?? new List<int>()).Where(id => Mundo.LocalPorID(id) != null).Distinct().ToList();
            estado.Recargas = (estado.Recargas ?? new List<EstadoRecarga>()).Where(r => r != null && Mundo.HabilidadePorID(r.HabilidadeId) != null).ToList();
        }

        // Uma escolha que não existe, não é consumível ou se repete deixa a vaga vazia
        private static void ArrumaConsumiveis(EstadoJogo estado)
        {
            var lidas = estado.Consumiveis ?? new List<int> { Jogador.MelhorCura, Jogador.NuncaMexida };
            var vagas = new int[Jogador.VagasDeConsumivel];
            for (int i = 0; i < Math.Min(vagas.Length, lidas.Count); i++)
                if ((lidas[i] is Jogador.MelhorCura or Jogador.NuncaMexida || Mundo.ItemPorID(lidas[i]) is Consumivel) && !vagas.Contains(lidas[i]))
                    vagas[i] = lidas[i];
            estado.Consumiveis = vagas.ToList();
        }

        private static int Proporcao(int vida, int maximaAntiga, int maximaNova) =>
            Math.Clamp((int)Math.Round((double)vida * maximaNova / maximaAntiga), 1, maximaNova);

        // O que há no caminho do save, para a apresentação explicar ao jogador
        public enum Situacao { Ausente, Valido, Corrompido, VersaoFutura, SemAcesso }

        // Lê e valida o arquivo; null = não há save utilizável (ver Examinar).
        // Quem lê valida tudo antes de aplicar nada: a Partida não deve ser
        // alterada se o save for inválido.
        public static EstadoJogo LerArquivo(string caminho)
        {
            Examinar(caminho, out var estado);
            return estado;
        }

        // Corrompido: JSON inválido, estrutura incompleta ou qualquer ID
        // inexistente no Mundo. O estado só vem preenchido se for Valido
        public static Situacao Examinar(string caminho, out EstadoJogo estado)
        {
            estado = null;
            EstadoJogo lido;
            try
            {
                lido = JsonSerializer.Deserialize<EstadoJogo>(File.ReadAllText(caminho), Opcoes);
            }
            catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException)
            {
                return Situacao.Ausente;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return Situacao.SemAcesso;
            }
            catch (Exception)
            {
                return Situacao.Corrompido;
            }

            if (lido?.Versao > VersaoAtual)
                return Situacao.VersaoFutura;
            if (lido == null || !Coerente(lido))
                return Situacao.Corrompido;

            if (lido.Versao < 2)
                MigraDaAlpha(lido);
            if (lido.Versao < 3)
                MigraDaVersao2(lido);
            if (lido.Versao < 6)
                MigraDaVersao5(lido);
            if (lido.Versao < 8)
                MigraDaVersao7(lido);
            if (lido.Versao < 11)
                MigraDaVersao10(lido);
            if (lido.Versao < 12)
                MigraDaVersao11(lido);
            ArrumaEquipamento(lido);
            ArrumaHabilidades(lido);
            ArrumaConsumiveis(lido);
            // Um texto que não serve de nome ou um número sem aparência não tiram a
            // aventura de ninguém (de outro tipo, o JSON já foi recusado acima)
            if (!Enum.IsDefined(lido.Aparencia))
                lido.Aparencia = Aparencia.Masculina;
            lido.Nome = Identidade.Problema(lido.Nome) == null ? Identidade.Limpa(lido.Nome) : Identidade.NomePadrao(lido.Aparencia);
            lido.Versao = VersaoAtual;

            estado = lido;
            return Situacao.Valido;
        }

        private static bool Coerente(EstadoJogo estado) =>
            estado.Inventario != null && estado.Quests != null && estado.Monstros != null
            && estado.PontosExperiencia is >= 0 and <= Jogador.ExperienciaMaxima
            && Mundo.LocalPorID(estado.LocalId) != null
            && estado.Inventario.TrueForAll(item => item != null && Mundo.ItemPorID(item.ItemId) != null)
            && estado.Quests.TrueForAll(quest => quest != null && Mundo.QuestPorID(quest.QuestId) != null)
            && estado.Monstros.TrueForAll(monstro => monstro != null && Mundo.MonstroPorID(monstro.MonstroId) != null)
            && (estado.Versao >= 6 || Mundo.ItemPorID(estado.ArmaId ?? 0) is Arma && (estado.ArmaduraId is null or 0 || Mundo.ItemPorID(estado.ArmaduraId.Value) is Armadura))
            && estado.Feitos != null
            && estado.Regioes != null
            && estado.Regioes.TrueForAll(regiao => regiao?.Vagas != null && Mundo.LocalPorID(regiao.LocalId) != null);
    }
}
