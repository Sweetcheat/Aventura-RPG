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
