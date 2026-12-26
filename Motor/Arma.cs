namespace Motor
{
    /*  Cada arma aproveita os atributos do seu jeito: é daí que saem as
        builds (pesada com Força, leve com Agilidade, cajado com Inteligência), sem classes. */
    public class Arma : Equipamento
    {
        public int DanoMinimo { get; set; }
        public int DanoMaximo { get; set; }
        // Segundos entre golpes, antes da Agilidade
        public double Intervalo { get; set; }
        // Quantos inimigos um golpe pode acertar
        public int AlvosMaximos { get; set; }
        // Quanto cada ponto do atributo aumenta o dano (em %)
        public int EscalaForca { get; set; }
        public int EscalaAgilidade { get; set; }
        public int EscalaInteligencia { get; set; }
        // De que é o dano dela, e o das habilidades que se usam com ela
        public TipoDeDano TipoDeDano { get; init; }
        // Somado à chance de crítico (em %)
        public int BonusCritico { get; set; }
        // Até onde chega, em relação a uma espada (a distância é da apresentação)
        public double Alcance { get; set; } = 1;
        // Que habilidades servem nela
        public TipoDeArma Tipo { get; set; }
        // Ocupa também a outra mão do conjunto
        public bool DuasMaos { get; set; }

        public Arma(int id, string nome, string nomePlural, int danoMinimo, int danoMaximo,
            double intervalo, int alvosMaximos, int escalaForca, int escalaAgilidade, int bonusCritico = 0, int preco = 0)
            : base(id, nome, nomePlural, Slot.MaoPrincipal, preco)
        {
            DanoMinimo = danoMinimo;
            DanoMaximo = danoMaximo;
            Intervalo = intervalo;
            AlvosMaximos = alvosMaximos;
            EscalaForca = escalaForca;
            EscalaAgilidade = escalaAgilidade;
            BonusCritico = bonusCritico;
        }
    }
}
