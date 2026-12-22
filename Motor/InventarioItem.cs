namespace Motor
{
    /*  O que o jogador possui: uma pilha de coisas iguais ou, se for equipamento, uma
        peça só (Quantidade 1). A própria peça sabe onde está. É a única fonte disso:
        não há como ela estar em dois lugares nem equipada sem ser do jogador. */
    public class InventarioItem
    {
        public Item Detalhes { get; set; }
        public int Quantidade { get; set; }
        // Onde está equipada (nulo = guardada na mochila). Quem muda é a Partida
        public Lugar? Lugar { get; internal set; }

        public InventarioItem(Item detalhes, int quantidade)
        {
            Detalhes = detalhes;
            Quantidade = quantidade;
        }
    }
}
