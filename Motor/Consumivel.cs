namespace Motor
{
    /*  O que se gasta ao usar e pode ocupar uma das vagas de acesso rápido
        (Partida.Consumiveis). Um tipo novo é uma classe daqui e um caso em UsarConsumivel,
        RecargaDe e EsperaDe: a cinta, a mochila, as teclas e o save já o recebem. */
    public abstract class Consumivel : Item
    {
        protected Consumivel(int id, string nome, string nomePlural, int preco) : base(id, nome, nomePlural, preco)
        {
        }
    }
}
