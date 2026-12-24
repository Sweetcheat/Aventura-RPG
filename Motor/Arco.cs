using System.Collections.Generic;

namespace Motor
{
    /*  Uma arma do conjunto à distância. Não fere quem está perto: solta uma Flecha, que
        alguém tem de encontrar pelo caminho. O Intervalo de sempre se divide em duas partes,
        que o ritmo do personagem encurta por igual: a Puxada, em que ainda se desiste, e a
        recuperação, que não se apressa.
        Arco novo: um item no Mundo com estes números, 16 quadros em arcos.txt e uma linha no
        Boneco, e o ícone em itens.txt. Distâncias: 1 é o alcance de uma espada. */
    public class Arco : Arma
    {
        // Segundos até a corda chegar ao fim (parte do Intervalo)
        public double Puxada { get; init; }
        // Fração do passo normal enquanto se puxa
        public double Passo { get; init; } = 0.5;
        // Da flecha, por segundo
        public double Velocidade { get; init; } = 9;
        // Um golpe sofrido não desfaz a puxada
        public bool Firme { get; init; }

        public Arco(int id, string nome, string nomePlural, int danoMinimo, int danoMaximo, double intervalo, int escalaForca, int escalaAgilidade, int bonusCritico = 0, int preco = 0)
            : base(id, nome, nomePlural, danoMinimo, danoMaximo, intervalo, 1, escalaForca, escalaAgilidade, bonusCritico, preco)
        {
            Tipo = TipoDeArma.Arco;
            DuasMaos = true;
            ADistancia = true;
        }
    }

    /*  Uma flecha já solta pelo jogador. Leva consigo tudo o que ela vale: trocar de arma, de
        anel ou de nível depois não a muda. Onde ela está e quem encontra é da apresentação; o
        que ela causa é da Partida (Partida.Arco). Vale até ferir quantos pode, se perder ou a
        luta acabar. */
    public class Flecha
    {
        public Arma Arma { get; }
        // Nula: um tiro comum
        public Habilidade Habilidade { get; }
        public double Alcance { get; }
        public double Velocidade { get; }
        // Quantos inimigos ainda pode ferir
        public int Restam { get; internal set; }

        internal int DanoMinimo { get; init; }
        internal int DanoMaximo { get; init; }
        internal int Critico { get; init; }
        internal int Percentual { get; init; } = 100;
        internal double Folego { get; set; }
        // Quem já foi ferido por ela ou por outra do mesmo leque: ninguém é ferido duas vezes
        internal HashSet<Monstro> Feridos { get; init; }

        internal Flecha(Arma arma, Habilidade habilidade, double alcance, double velocidade, int alvos)
        {
            (Arma, Habilidade, Alcance, Velocidade, Restam) = (arma, habilidade, alcance, velocidade, alvos);
        }
    }
}
