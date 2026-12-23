using System.Collections.Generic;

namespace Motor
{
    public class Monstro : SerVivo
    {
        public int ID { get; set; }
        public string Nome { get; set; }
        public int DanoMinimo { get; set; }
        public int DanoMaximo { get; set; }
        // Segundos entre um ataque e o próximo (a apresentação conta o tempo)
        public double IntervaloAtaque { get; set; }
        public int PontosExperienciaRecompensa { get; set; }
        public int OuroRecompensa { get; set; }
        public List<ItemLoot> LootTable { get; set; }
        // Registrado em quem o derrota (0 = nenhum)
        public int FeitoDaDerrota { get; set; }
        // Derrotado, não volta mais
        public bool Unico { get; set; }
        // O que ele causa não é um golpe físico: a armadura não ajuda
        public bool IgnoraArmadura { get; set; }
        // De que é feito o que ele causa (importa ao escudo); de longe, se for outra coisa
        public Natureza Natureza { get; set; }
        public Natureza? NaturezaDeLonge { get; set; }
        // Vida que devolve a um companheiro ferido (0 = não socorre)
        public int Socorro { get; set; }
        // Grande demais para ficar muito tempo atordoado
        public bool Resistente { get; set; }

        // ---- Atordoamento: parado e aberto. Não vai para o save ----

        private double _atordoado;
        private double _refeito; // até poder ser atordoado de novo: ninguém fica preso nisso
        public bool EstaAtordoado => _atordoado > 0;

        internal void Atordoa(double segundos)
        {
            if (segundos <= 0 || _refeito > 0)
                return;
            _atordoado = Resistente ? segundos / 3 : segundos;
            _refeito = _atordoado + (Resistente ? 8 : 3);
        }

        internal void PassaTempo(double segundos)
        {
            _atordoado -= segundos;
            _refeito -= segundos;
        }

        // Qual dos monstros do Local ele é (posição em Local.MonstrosVivosAqui)
        // e o encontro de que faz parte; só nas instâncias vivas
        public int Vaga { get; set; } = -1;
        public string Encontro { get; set; }

        public Monstro(int id, string nome, int danoMinimo, int danoMaximo, double intervaloAtaque, int pontosExperienciaRecompensa,
            int ouroRecompensa, int vidaAtual, int vidaMaxima) : base(vidaAtual, vidaMaxima)
        {
            ID = id;
            Nome = nome;
            DanoMinimo = danoMinimo;
            DanoMaximo = danoMaximo;
            IntervaloAtaque = intervaloAtaque;
            PontosExperienciaRecompensa = pontosExperienciaRecompensa;
            OuroRecompensa = ouroRecompensa;
            LootTable = new List<ItemLoot>();
        }
    }
}
