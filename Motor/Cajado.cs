namespace Motor
{
    /*  Um cajado: o ataque comum é um dardo arcano, que não gasta mana e procura o alvo, devagar.
        É também o que os feitiços pedem na mão (Habilidade.Mana).
        Cajado novo: um item no Mundo com estes números, 16 quadros em cajados.txt e uma linha no
        Boneco, e o ícone em itens.txt. */
    public class Cajado : ArmaADistancia
    {
        // Quanto os feitiços ferem a mais (ou a menos) por ele (%)
        public int Feitico { get; init; }

        public Cajado(int id, string nome, string nomePlural, int danoMinimo, int danoMaximo, double intervalo, int escalaInteligencia, int alvosMaximos = 1, int preco = 0)
            : base(id, nome, nomePlural, danoMinimo, danoMaximo, intervalo, alvosMaximos, 0, 0, 0, preco)
        {
            Tipo = TipoDeArma.Cajado;
            TipoDeDano = TipoDeDano.Arcano;
            EscalaInteligencia = escalaInteligencia;
            Largura = 0.28;
            Guia = 80;
        }
    }
}
