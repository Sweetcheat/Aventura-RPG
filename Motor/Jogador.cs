using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    public class Jogador : SerVivo
    {
        public int Ouro { get; set; }
        public int PontosExperiencia { get; set; }

        public const int VidaInicial = 50;
        public const int AtributoInicial = 5;
        public const int PontosPorLevel = 3;
        public const int VidaPorLevel = 5;
        public const int VidaPorVigor = 5;
        public const int RitmoPorAgilidade = 2;    // % de golpes por segundo
        public const int CriticoPorAgilidade = 1;  // % de chance
        private const int CriticoBase = 5;

        public const int ExperienciaMaxima = 1_000_000; // level 200: o cálculo não estoura, e o save aceita

        // Experiência total em que o level começa: cada level custa 50 a mais
        // que o anterior (50, 100, 150...)
        public static int ExperienciaParaLevel(int level) => 25 * level * (level - 1);

        // O level não é guardado: é a inversa de ExperienciaParaLevel
        public int Level => (int)((25 + Math.Sqrt(625 + 100L * PontosExperiencia)) / 50);

        // ---- Atributos e estatísticas derivadas ----

        public int Forca { get; set; } = AtributoInicial;
        public int Agilidade { get; set; } = AtributoInicial;
        public int Vigor { get; set; } = AtributoInicial;

        // Pontos ainda não distribuídos: derivados do level, não guardados
        public int PontosDisponiveis => (Level - 1) * PontosPorLevel - PontosDistribuidos;
        public int PontosDistribuidos => Forca + Agilidade + Vigor - 3 * AtributoInicial;

        // VidaMaxima é a base; o level e o Vigor somam
        public int VidaMaximaEfetiva =>
            VidaMaxima + (Level - 1) * VidaPorLevel + (Vigor - AtributoInicial) * VidaPorVigor;

        // Dano de um golpe, já com os atributos (antes do crítico)
        public (int Minimo, int Maximo) DanoCom(Arma arma)
        {
            double escala = 1 + (arma.EscalaForca * Forca + arma.EscalaAgilidade * Agilidade) / 100.0;
            return ((int)Math.Round(arma.DanoMinimo * escala), (int)Math.Round(arma.DanoMaximo * escala));
        }

        // Segundos entre golpes
        public double IntervaloCom(Arma arma) => arma.Intervalo / (1 + RitmoPorAgilidade * Agilidade / 100.0);

        // Chance de crítico (em %)
        public int CriticoCom(Arma arma) => Math.Min(100, CriticoBase + CriticoPorAgilidade * Agilidade + arma.BonusCritico);

        // Dano médio por segundo contra um alvo, contando o crítico (dano x2)
        public double DanoPorSegundoCom(Arma arma)
        {
            var (minimo, maximo) = DanoCom(arma);
            return (minimo + maximo) / 2.0 * (1 + CriticoCom(arma) / 100.0) / IntervaloCom(arma);
        }

        public Local LocalAtual { get; set; }
        public List<InventarioItem> Inventario { get; set; }
        public List<JogadorQuest> Quests { get; set; }
        // Marca se a recompensa do Porrete (concluir a primeira quest) já foi entregue
        public bool RecebeuRecompensaPorrete { get; set; }
        // O feito fica, mesmo que o saque dela seja vendido
        public bool DerrotouAranha { get; set; }

        public Jogador(int vidaAtual, int vidaMaxima, int ouro, int pontosExperiencia)
            : base(vidaAtual, vidaMaxima)
        {
            Ouro = ouro;
            PontosExperiencia = pontosExperiencia;
            Inventario = new List<InventarioItem>();
            Quests = new List<JogadorQuest>();
            RecebeuRecompensaPorrete = false;
        }

        public bool TemItemNecessarioParaEntrarNesteLocal(Local local)
        {
            // Se não há item necessário para entrar, libera acesso direto
            if (local.ItemNecessarioEntrar == null)
                return true;

            // Verifica se o jogador tem o item necessário no inventário
            return Inventario.Any(ii => ii.Detalhes.ID == local.ItemNecessarioEntrar.ID && ii.Quantidade > 0);
        }

        public bool TemEstaQuest(Quest quest)
        {
            return Quests.Any(jq => jq.Detalhes.ID == quest.ID);
        }

        public bool QuestEstaCompletada(Quest quest)
        {
            var jogadorQuest = Quests.FirstOrDefault(jq => jq.Detalhes.ID == quest.ID);
            return jogadorQuest != null && jogadorQuest.Completado;
        }

        public bool TemTodosItensParaCompletarQuest(Quest quest)
        {
            // Verifica se o jogador tem todos os itens necessários na quantidade certa
            foreach (var qci in quest.QuestCompletadaItem)
            {
                var itemNoInventario = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == qci.Detalhes.ID);

                if (itemNoInventario == null || itemNoInventario.Quantidade < qci.Quantidade)
                    return false;
            }

            return true;
        }

        public void RemovaItensDeQuestCompletada(Quest quest)
        {
            foreach (var qci in quest.QuestCompletadaItem)
            {
                var itemNoInventario = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == qci.Detalhes.ID);

                if (itemNoInventario != null)
                    itemNoInventario.Quantidade -= qci.Quantidade;
            }
        }

        public void AdicioneItemAoInventario(Item itemParaAdicionar)
        {
            var itemExistente = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == itemParaAdicionar.ID);

            if (itemExistente != null)
            {
                // O jogador já tem o item: apenas incrementa a quantidade
                itemExistente.Quantidade++;
            }
            else
            {
                // Item novo: adiciona ao inventário com quantidade 1
                Inventario.Add(new InventarioItem(itemParaAdicionar, 1));
            }
        }

        // Quantos deste item podem ser vendidos: só lembranças de caça, e nunca
        // o que uma quest ainda não concluída vai pedir
        public int QuantidadeVendavel(Item item)
        {
            if (item.GetType() != typeof(Item) || item.Preco <= 0)
                return 0;

            int tem = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == item.ID)?.Quantidade ?? 0;
            int reservado = Mundo.Quests.Where(q => !QuestEstaCompletada(q))
                .SelectMany(q => q.QuestCompletadaItem)
                .Where(qci => qci.Detalhes.ID == item.ID)
                .Sum(qci => qci.Quantidade);
            return Math.Max(0, tem - reservado);
        }

        public int ValorDasLembrancas => Inventario.Sum(ii => QuantidadeVendavel(ii.Detalhes) * ii.Detalhes.Preco);

        public void MarqueQuestCompletada(Quest quest)
        {
            var jogadorQuest = Quests.FirstOrDefault(jq => jq.Detalhes.ID == quest.ID);

            if (jogadorQuest != null)
                jogadorQuest.Completado = true;
        }
    }
}
