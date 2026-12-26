namespace Motor
{
    /*  Uma arma do conjunto à distância: um Arco ou um Cajado. Não fere quem está perto: solta
        um projétil (Flecha), que alguém tem de encontrar pelo caminho. O Intervalo de sempre se
        divide em duas partes, que o ritmo do personagem encurta por igual: a Puxada, em que ainda
        se desiste, e a recuperação, que não se apressa. Distâncias: 1 é o alcance de uma espada. */
    public abstract class ArmaADistancia : Arma
    {
        // Segundos de preparo até o projétil poder sair (parte do Intervalo)
        public double Puxada { get; init; }
        // Fração do passo normal durante ele
        public double Passo { get; init; } = 0.5;
        // Do projétil, por segundo
        public double Velocidade { get; init; } = 9;
        // E a largura dele: quem ela toca é atingido
        public double Largura { get; init; } = 0.12;
        // Quantos graus por segundo ele corrige o rumo para o inimigo à frente (0 = voa reto)
        public int Guia { get; init; }
        // Um golpe sofrido não desfaz o preparo
        public bool Firme { get; init; }

        protected ArmaADistancia(int id, string nome, string nomePlural, int danoMinimo, int danoMaximo, double intervalo, int alvosMaximos, int escalaForca, int escalaAgilidade, int bonusCritico, int preco)
            : base(id, nome, nomePlural, danoMinimo, danoMaximo, intervalo, alvosMaximos, escalaForca, escalaAgilidade, bonusCritico, preco)
        {
            DuasMaos = true;
            ADistancia = true;
        }
    }
}
