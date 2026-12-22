namespace Motor
{
    /*  Um projétil já lançado por um monstro. Vale até acertar, se perder ou a
        luta acabar (troca de local, morte, load), mesmo que o autor morra
        antes. Onde ele está e no que bate é da apresentação; o que ele causa é
        da Partida (Disparar, AcertoDoDisparo, DisparoPerdido). */
    public class Disparo
    {
        public Monstro Autor { get; }

        internal Disparo(Monstro autor)
        {
            Autor = autor;
        }
    }
}
