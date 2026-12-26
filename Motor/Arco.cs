using System.Collections.Generic;

namespace Motor
{
    /*  Um arco: a corda se puxa, e a flecha voa reta e depressa (ver ArmaADistancia).
        Arco novo: um item no Mundo com estes números, 16 quadros em arcos.txt e uma linha no
        Boneco, e o ícone em itens.txt. */
    public class Arco : ArmaADistancia
    {
        public Arco(int id, string nome, string nomePlural, int danoMinimo, int danoMaximo, double intervalo, int escalaForca, int escalaAgilidade, int bonusCritico = 0, int preco = 0)
            : base(id, nome, nomePlural, danoMinimo, danoMaximo, intervalo, 1, escalaForca, escalaAgilidade, bonusCritico, preco)
        {
            Tipo = TipoDeArma.Arco;
        }
    }

    /*  Um projétil já solto pelo jogador: a flecha de um arco, o dardo de um cajado, um orbe. Leva consigo tudo o que ela vale: trocar de arma, de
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
        public double Largura { get; }
        // Graus por segundo com que procura quem está à frente (0 = voa reta)
        public int Guia { get; init; }
        // Quantos inimigos ainda pode ferir
        public int Restam { get; internal set; }

        internal int DanoMinimo { get; init; }
        internal int DanoMaximo { get; init; }
        internal int Critico { get; init; }
        internal int Percentual { get; init; } = 100;
        // O que devolve ao primeiro que ferir: o arco, fôlego; o cajado, mana
        internal double Folego { get; set; }
        internal double Mana { get; set; }
        // Quem já foi ferido por ela ou por outra do mesmo leque: ninguém é ferido duas vezes
        public bool JaFeriu(Monstro monstro) => Feridos.Contains(monstro);
        internal HashSet<Monstro> Feridos { get; init; }

        internal Flecha(Arma arma, Habilidade habilidade, double alcance, double velocidade, double largura, int alvos)
        {
            (Arma, Habilidade, Alcance, Velocidade, Largura, Restam) = (arma, habilidade, alcance, velocidade, largura, alvos);
        }
    }
}
