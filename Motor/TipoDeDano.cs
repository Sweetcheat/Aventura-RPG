namespace Motor
{
    /*  De que é feito o dano de um golpe do jogador. Quem o diz é a arma (Arma.TipoDeDano), e vai
        no resultado (Golpe.Tipo): a apresentação escolhe o efeito por ele, e nunca o contrário.
        Um tipo novo (fogo, gelo, eletricidade) é uma linha aqui e quem o causa. O que protege
        contra cada um é da Fase 22-B.2: hoje nenhum monstro mitiga nada.
        Não confundir com a Natureza dos golpes dos monstros, que é a do escudo. */
    public enum TipoDeDano { Fisico, Arcano }
}
