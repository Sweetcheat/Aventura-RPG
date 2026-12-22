namespace Motor
{
    /*  Um grupo de monstros que vive e luta junto num Local: as vagas de Inicio
        em diante da lista Local.MonstrosVivosAqui. */
    public record Encontro(string Nome, int Inicio, int Quantidade);

    /*  Uma saída que só se abre com um feito; até lá, o jogador lê o Aviso. */
    public record Passagem(Local Destino, int Feito, string Aviso);

    /*  Um objetivo de quest que não é um item: um feito, com o texto do diário. */
    public record QuestFeito(int Feito, string Texto);
}
