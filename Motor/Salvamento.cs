using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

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
        }

        // Versão do formato e das regras. Sem o campo (0): v0.1.0-alpha
        public const int VersaoAtual = 2;

        public class EstadoJogo
        {
            public int Versao { get; set; }
            public int LocalId { get; set; }
            public int VidaAtual { get; set; }
            public int VidaMaxima { get; set; }
            public int Ouro { get; set; }
            public int PontosExperiencia { get; set; }
            public int ArmaId { get; set; }
            public bool RecebeuRecompensaPorrete { get; set; }
            public bool DerrotouAranha { get; set; } // ausente nos saves até a v0.2.0-alpha
            public int Forca { get; set; } = Jogador.AtributoInicial;
            public int Agilidade { get; set; } = Jogador.AtributoInicial;
            public int Vigor { get; set; } = Jogador.AtributoInicial;
            public List<EstadoInventarioItem> Inventario { get; set; } = new List<EstadoInventarioItem>();
            public List<EstadoQuest> Quests { get; set; } = new List<EstadoQuest>();
            public List<EstadoMonstro> Monstros { get; set; } = new List<EstadoMonstro>();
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
                LocalId = partida.Jogador.LocalAtual?.ID ?? 0,
                VidaAtual = partida.Jogador.VidaAtual,
                VidaMaxima = partida.Jogador.VidaMaxima,
                Ouro = partida.Jogador.Ouro,
                PontosExperiencia = partida.Jogador.PontosExperiencia,
                ArmaId = partida.ArmaSelecionada?.ID ?? 0,
                RecebeuRecompensaPorrete = partida.Jogador.RecebeuRecompensaPorrete,
                DerrotouAranha = partida.Jogador.DerrotouAranha,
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
                estado.Monstros.Add(new EstadoMonstro { MonstroId = monstro.ID, VidaAtual = monstro.VidaAtual });

            return estado;
        }

        // O estado como texto: dois textos iguais = nada mudou entre eles
        public static string ParaTexto(Partida partida) => JsonSerializer.Serialize(ParaEstado(partida), Opcoes);

        // Grava o estado em JSON no caminho informado. false = falha de escrita
        // (disco, permissão, diretório inexistente). Escreve em um temporário e
        // só então substitui o arquivo: uma falha no meio da escrita não destrói
        // o save anterior. Um save da v0.1.0-alpha ganha uma cópia (.v1) antes
        // de ser substituído, para ainda abrir naquela versão.
        public static bool EscreverArquivo(string caminho, EstadoJogo estado)
        {
            try
            {
                string temporario = caminho + ".tmp";
                File.WriteAllText(temporario, JsonSerializer.Serialize(estado, Opcoes));
                if (EhDaVersaoAlpha(caminho) && !File.Exists(caminho + ".v1"))
                    File.Copy(caminho, caminho + ".v1");
                File.Move(temporario, caminho, true);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static bool EhDaVersaoAlpha(string caminho)
        {
            try
            {
                return JsonSerializer.Deserialize<EstadoJogo>(File.ReadAllText(caminho), Opcoes)?.Versao == 0;
            }
            catch (Exception)
            {
                return false; // sem arquivo ou ilegível: nada a preservar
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
            estado.Versao = VersaoAtual;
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

            if (lido.Versao < VersaoAtual)
                MigraDaAlpha(lido);
            // Saves sem o registro do feito: o saque guardado o comprova
            lido.DerrotouAranha |= lido.Inventario.Exists(item => item.Quantidade > 0
                && item.ItemId is Mundo.ITEM_ID_PRESA_DE_ARANHA or Mundo.ITEM_ID_SEDA_DE_ARANHA);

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
            && Mundo.ItemPorID(estado.ArmaId) is Arma;
    }
}
