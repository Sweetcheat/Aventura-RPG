namespace Motor
{
    /*  Proteção física. Cada golpe fere Protecao a menos, mas um terço dele
        sempre passa: vale muito contra várias mordidas leves e pouco contra uma
        pancada pesada. As mais pesadas atrasam o golpe de quem as veste. */
    public class Armadura : Item
    {
        public int Protecao { get; set; }
        // Somados ao ritmo e à chance de crítico (em %; negativo = atrapalha)
        public int Ritmo { get; set; }
        public int Critico { get; set; }

        public Armadura(int id, string nome, string nomePlural, int protecao, int ritmo = 0, int critico = 0, int preco = 0)
            : base(id, nome, nomePlural, preco)
        {
            Protecao = protecao;
            Ritmo = ritmo;
            Critico = critico;
        }
    }
}
