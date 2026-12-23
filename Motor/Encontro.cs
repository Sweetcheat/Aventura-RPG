namespace Motor
{
    /*  Um grupo de monstros que vive e luta junto num Local: as vagas de Inicio
        em diante da lista Local.MonstrosVivosAqui. */
    public record Encontro(string Nome, int Inicio, int Quantidade);

    /*  Uma saída que só se abre com um feito; até lá, o jogador lê o Aviso. */
    public record Passagem(Local Destino, int Feito, string Aviso)
    {
        // Um atalho se abre com um achado (a tranca), que fica de um lado só
        public Achado Tranca => PelaHistoria ? null : Mundo.AchadoPorID(Feito);
        // O achado que a abre não é uma tranca: está noutro lugar, e não na porta
        public bool PelaHistoria { get; init; }
    }

    /*  Uma derrota do jogador: quem o venceu, o que custou, onde ele acordou e se os
        mapas grandes se repovoaram. */
    public record Morte(string Algoz, int OuroPerdido, Local Refugio, bool Repovoou);

    /*  Um objetivo de quest que não é um item: um feito, com o texto do diário. */
    public record QuestFeito(int Feito, string Texto);
}
