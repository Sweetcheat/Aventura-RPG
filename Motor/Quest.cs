using System.Collections.Generic;

namespace Motor
{
    public class Quest
    {
        public int ID { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public int PontosExperienciaRecompensa { get; set; }
        public int OuroRecompensa { get; set; }
        public Item ItemRecompensa { get; set; }
        public List<QuestCompletadaItem> QuestCompletadaItem { get; set; }
        // Objetivos que não são itens, na ordem em que o diário os mostra
        public List<QuestFeito> Feitos { get; } = new List<QuestFeito>();
        // Termina com o último objetivo, sem ninguém a quem voltar
        public bool ConcluiSozinha { get; set; }
        // O que o diário diz se, com ela ainda aberta, este feito já desmentiu a Descricao
        public (int Feito, string Descricao)? Depois { get; set; }
        public string DescricaoPara(Jogador jogador) => Depois is { } depois && jogador.Fez(depois.Feito) ? depois.Descricao : Descricao;

        public Quest(int id, string nome, string descricao, int pontosExperienciaRecompensa, int ouroRecompensa)
        {
            ID = id;
            Nome = nome;
            Descricao = descricao;
            PontosExperienciaRecompensa = pontosExperienciaRecompensa;
            OuroRecompensa = ouroRecompensa;
            QuestCompletadaItem = new List<QuestCompletadaItem>();
        }
    }
}
