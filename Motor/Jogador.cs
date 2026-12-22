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
        public double IntervaloCom(Arma arma) => arma.Intervalo / (1 + (RitmoPorAgilidade * Agilidade + Pecas.Sum(p => p.Ritmo)) / 100.0);

        // Chance de crítico (em %)
        public int CriticoCom(Arma arma) => Math.Min(100, CriticoBase + CriticoPorAgilidade * Agilidade + arma.BonusCritico + Pecas.Sum(p => p.Critico));

        // Dano médio por segundo contra um alvo, contando o crítico (dano x2)
        public double DanoPorSegundoCom(Arma arma)
        {
            var (minimo, maximo) = DanoCom(arma);
            return (minimo + maximo) / 2.0 * (1 + CriticoCom(arma) / 100.0) / IntervaloCom(arma);
        }

        // ---- Descansado: o que uma noite de sono ainda rende ----

        // Cada inimigo derrotado dá este tanto a mais de experiência, até a reserva
        // acabar. Ela só se gasta lutando: andar, ler e esperar não custam nada
        public const int BonusDoDescanso = 25; // %
        public int Descanso { get; set; }
        // A reserva cheia: um quinto do que o nível atual pede
        public int DescansoCheio => (ExperienciaParaLevel(Level + 1) - ExperienciaParaLevel(Level)) / 5;

        // ---- Equipamento: quem equipa, guarda e troca é a Partida ----

        // O conjunto de armas em uso (1 a Conjuntos.Total)
        public int ConjuntoAtivo { get; internal set; } = 1;

        // A peça que está ali (nula = nada)
        public InventarioItem Em(Lugar lugar) => Inventario.Find(ii => ii.Lugar == lugar);

        // O que vale agora: o que está no corpo e nas mãos do conjunto ativo
        public IEnumerable<Equipamento> EmUso => ComConjunto(ConjuntoAtivo);
        private IEnumerable<Equipamento> ComConjunto(int conjunto) =>
            Inventario.Where(ii => ii.Lugar is { } l && (!l.NaMao || l.Conjunto == conjunto)).Select(ii => (Equipamento)ii.Detalhes);

        // A arma em uso; sem nenhuma, as mãos (nunca nula)
        public Arma Arma => EmUso.OfType<Arma>().FirstOrDefault() ?? Mundo.MaosVazias;
        // Tudo que protege, somado
        private IEnumerable<Armadura> Pecas => EmUso.OfType<Armadura>();
        public int Protecao => Pecas.Sum(p => p.Protecao);
        // A do corpo (nula = nenhuma)
        public Armadura Armadura => Em(new Lugar(Slot.Torso))?.Detalhes as Armadura;

        // O que sobra de um golpe depois da armadura: nunca menos de um terço
        public int DanoRecebido(int dano, bool ignoraArmadura = false) =>
            ignoraArmadura || Protecao == 0 ? dano : Math.Max((dano + 2) / 3, dano - Protecao);

        public Estatisticas Estatisticas => EstatisticasDo(ConjuntoAtivo);
        // Se o conjunto em uso fosse este
        public Estatisticas EstatisticasDo(int conjunto) => EstatisticasCom(ComConjunto(conjunto).ToList());

        // Se só estas peças estivessem em uso. As contas são as de sempre, num jogador
        // de mentira, para o que se mostra nunca divergir do que se luta
        private Estatisticas EstatisticasCom(List<Equipamento> pecas)
        {
            var outro = new Jogador(1, VidaMaxima, 0, PontosExperiencia) { Forca = Forca, Agilidade = Agilidade, Vigor = Vigor };
            foreach (var peca in pecas)
                outro.Inventario.Add(new InventarioItem(peca, 1) { Lugar = new Lugar(peca.Slot, peca.Slot is Slot.MaoPrincipal or Slot.MaoSecundaria ? 1 : 0) });
            var arma = outro.Arma;
            var (minimo, maximo) = outro.DanoCom(arma);
            return new Estatisticas(minimo, maximo, 1 / outro.IntervaloCom(arma), outro.CriticoCom(arma), arma.AlvosMaximos, arma.Alcance, outro.Protecao);
        }

        /*  O antes e o depois de pôr a peça no lugar. Para o que vai nas mãos, compara-se
            o conjunto daquele lugar, como se estivesse em uso; para o resto, o que está
            em uso agora. */
        public (Estatisticas Antes, Estatisticas Depois) Compara(Equipamento peca, Lugar lugar)
        {
            var antes = ComConjunto(lugar.NaMao ? lugar.Conjunto : ConjuntoAtivo).ToList();
            var depois = antes.Where(p => p.Slot != lugar.Slot && !Disputam(p, peca)).Append(peca).ToList();
            return (EstatisticasCom(antes), EstatisticasCom(depois));
        }

        // Uma arma de duas mãos e o que iria na outra mão
        internal static bool Disputam(Equipamento a, Equipamento b) =>
            a is Arma { DuasMaos: true } && b.Slot == Slot.MaoSecundaria || b is Arma { DuasMaos: true } && a.Slot == Slot.MaoSecundaria;

        public Local LocalAtual { get; set; }
        public List<InventarioItem> Inventario { get; set; }
        public List<JogadorQuest> Quests { get; set; }
        // Marca se a recompensa do Porrete (concluir a primeira quest) já foi entregue
        public bool RecebeuRecompensaPorrete { get; set; }
        // O que o jogador já fez e o mundo não esquece (Mundo.FEITO_ID_* e os IDs
        // dos Achados): não depende de guardar o saque
        public HashSet<int> Feitos { get; } = new HashSet<int>();
        public bool Fez(int feito) => Feitos.Contains(feito);
        public bool DerrotouAranha => Fez(Mundo.FEITO_ID_ARANHA);

        public bool Tem(Item item) => Inventario.Any(ii => ii.Detalhes.ID == item.ID && ii.Quantidade > 0);

        // Quem ele é: nenhuma regra depende disto
        public string Nome { get; set; } = Identidade.NomePadrao(Aparencia.Masculina);
        public Aparencia Aparencia { get; set; }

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

        public bool CumpriuQuest(Quest quest)
        {
            // Todos os itens pedidos, na quantidade certa, e todos os feitos
            foreach (var qci in quest.QuestCompletadaItem)
            {
                var itemNoInventario = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == qci.Detalhes.ID);

                if (itemNoInventario == null || itemNoInventario.Quantidade < qci.Quantidade)
                    return false;
            }

            return quest.Feitos.All(f => Fez(f.Feito));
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
            // Equipamento não se empilha: cada peça é uma
            var itemExistente = itemParaAdicionar is Equipamento ? null : Inventario.FirstOrDefault(ii => ii.Detalhes.ID == itemParaAdicionar.ID);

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
