namespace Motor
{
    // Que parte do corpo uma peça ocupa. O número vai para o save: nunca reaproveitar
    // um. Só aparecem na tela os que alguma peça do Mundo ocupa (Mundo.Lugares)
    public enum Slot { Cabeca = 1, Torso = 2, Maos = 3, Pes = 4, Costas = 5, MaoPrincipal = 6, MaoSecundaria = 7, Amuleto = 8, Anel = 9 }

    /*  Os conjuntos de armas: dois corpo a corpo e um à distância, em que só entram
        arcos e cajados. Um está em uso de cada vez; o que está nos outros não vale nada. */
    public static class Conjuntos
    {
        public const int ADistancia = 3;
        public const int Total = 3;
    }

    // Onde uma peça está equipada. O que vai nas mãos pertence a um conjunto (1 a
    // Conjuntos.Total); o resto do corpo é um só (0)
    public readonly record struct Lugar(Slot Slot, int Conjunto = 0)
    {
        public bool NaMao => Slot is Slot.MaoPrincipal or Slot.MaoSecundaria;
    }

    /*  Um item que se equipa. Isto é a definição, igual para todos que a têm; a peça
        que o jogador possui, e onde ela está, é um InventarioItem. */
    public abstract class Equipamento : Item
    {
        public Slot Slot { get; set; }
        // Do conjunto à distância (só para o que vai nas mãos)
        public bool ADistancia { get; set; }

        // O que pede de quem a usa: nível e pontos dados a cada atributo, sem contar as
        // joias (0 = nada). Só o que é avançado pede algo (Jogador.Falta)
        public int NivelExigido { get; set; }
        public int ForcaExigida { get; set; }
        public int AgilidadeExigida { get; set; }
        public int VigorExigido { get; set; }
        public int InteligenciaExigida { get; set; }

        protected Equipamento(int id, string nome, string nomePlural, Slot slot, int preco) : base(id, nome, nomePlural, preco) => Slot = slot;

        public bool Cabe(Lugar lugar) => lugar.Slot == Slot
            && (lugar.NaMao ? lugar.Conjunto is >= 1 and <= Conjuntos.Total && ADistancia == (lugar.Conjunto == Conjuntos.ADistancia) : lugar.Conjunto == 0);
    }
}
