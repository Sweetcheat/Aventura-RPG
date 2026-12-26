namespace Motor
{
    /*  O que um golpe do jogador fez a um monstro, já resolvido: para a apresentação mostrar sem
        adivinhar. Dano é o causado, também o que passa da vida que restava; Efetivo, a vida que
        ele tirou. O que mais um golpe vier a ter (o que foi mitigado, os efeitos que deixou)
        entra aqui.
        O que o escudo do jogador fez com um golpe sofrido está em Defesa. */
    public record Golpe(Monstro Alvo, int Dano, bool Critico, TipoDeDano Tipo, int Efetivo);
}
