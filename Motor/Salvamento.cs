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
        ouro, XP, inventário, arma selecionada, quests e monstros vivos (com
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

        // Versão do formato e das regras. Sem o campo (0): v0.1.0-alpha.
        // 2: v0.2.0-alpha. 3: v0.3.0-alpha (feitos, armadura, locais além da
        // Floresta). 4: v0.4.0-alpha (refúgio, descanso, tempo de jogo, data).
        // 5: Fase 19-A (nome e aparência)
        public const int VersaoAtual = 5;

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
            public int ArmaId { get; set; }
            public bool RecebeuRecompensaPorrete { get; set; }
            // Só lido: a versão 2 guardava este único feito
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public bool? DerrotouAranha { get; set; }
            public List<int> Feitos { get; set; } = new List<int>();
            public int ArmaduraId { get; set; } // 0 = nenhuma
            public int RefugioId { get; set; }  // 0, ou um que não serve mais: a Casa
            public int Descanso { get; set; }
            public int Forca { get; set; } = Jogador.AtributoInicial;
            public int Agilidade { get; set; } = Jogador.AtributoInicial;
            public int Vigor { get; set; } = Jogador.AtributoInicial;
            public List<EstadoInventarioItem> Inventario { get; set; } = new List<EstadoInventarioItem>();
            public List<EstadoQuest> Quests { get; set; } = new List<EstadoQuest>();
            public List<EstadoMonstro> Monstros { get; set; } = new List<EstadoMonstro>();
            public List<EstadoRegiao> Regioes { get; set; } = new List<EstadoRegiao>();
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
                LocalId = partida.Jogador.LocalAtual?.ID ?? 0,
                VidaAtual = partida.Jogador.VidaAtual,
                VidaMaxima = partida.Jogador.VidaMaxima,
                Ouro = partida.Jogador.Ouro,
                PontosExperiencia = partida.Jogador.PontosExperiencia,
                ArmaId = partida.ArmaSelecionada?.ID ?? 0,
                RecebeuRecompensaPorrete = partida.Jogador.RecebeuRecompensaPorrete,
                Feitos = partida.Jogador.Feitos.OrderBy(f => f).ToList(),
                ArmaduraId = partida.Jogador.Armadura?.ID ?? 0,
                Forca = partida.Jogador.Forca,
                Agilidade = partida.Jogador.Agilidade,
                Vigor = partida.Jogador.Vigor,
            };

            foreach (var item in partida.Jogador.Inventario)
                estado.Inventario.Add(new EstadoInventarioItem { ItemId = item.Detalhes.ID, Quantidade = item.Quantidade });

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
        // passar não é progresso
        public static string ParaTexto(Partida partida)
        {
            var estado = ParaEstado(partida);
            estado.TempoDeJogo = 0;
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
            && Mundo.ItemPorID(estado.ArmaId) is Arma
            && estado.Feitos != null
            && (estado.ArmaduraId == 0 || Mundo.ItemPorID(estado.ArmaduraId) is Armadura)
            && estado.Regioes != null
            && estado.Regioes.TrueForAll(regiao => regiao?.Vagas != null && Mundo.LocalPorID(regiao.LocalId) != null);
    }
}
