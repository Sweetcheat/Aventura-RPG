using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    public class Local
    {
        public int ID { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public Item ItemNecessarioEntrar { get; set; }
        public Quest QuestDisponivelAqui { get; set; }
        // Monstros que vivem neste local (templates do Mundo; a Partida cria as
        // instâncias vivas). Pode haver mais de um (ex.: 3 Ratos no Jardim)
        public List<Monstro> MonstrosVivosAqui { get; set; }
        // O comércio do local. Quase sempre é um só (nulo = não há); um pátio de oficinas tem vários
        public List<Loja> Lojas { get; } = new List<Loja>();
        public Loja Loja
        {
            get => Lojas.FirstOrDefault();
            set { Lojas.Clear(); Lojas.Add(value); }
        }
        // Os grupos dentro de MonstrosVivosAqui (só nos mapas grandes)
        public List<Encontro> Encontros { get; } = new List<Encontro>();
        // Quem foi derrotado aqui só volta depois que o jogador descansa (e não
        // a cada entrada, como no povoado)
        public bool RepovoaNoDescanso { get; set; }
        // Lugar seguro. Cada coisa por si: um fogo (Partida.Descansar), uma cama
        // (Partida.Dormir) e poder ser o refúgio do jogador (Partida.DefinirRefugio)
        public bool TemDescanso { get; set; }
        public bool TemCama { get; set; }
        public bool PodeSerRefugio { get; set; }
        // Registrado na primeira vez que se chega (0 = nenhum)
        public int FeitoDaChegada { get; set; }
        // As saídas que dependem de um feito
        public List<Passagem> Passagens { get; } = new List<Passagem>();
        public Local LocalParaNorte { get; set; }
        public Local LocalParaLeste { get; set; }
        public Local LocalParaSul { get; set; }
        public Local LocalParaOeste { get; set; }

        public Local(int id, string nome, string descricao,
            Item itemNecessarioEntrar, Quest questDisponivelAqui, List<Monstro> monstrosVivosAqui)
        {
            ID = id;
            Nome = nome;
            Descricao = descricao;
            ItemNecessarioEntrar = itemNecessarioEntrar;
            QuestDisponivelAqui = questDisponivelAqui;
            MonstrosVivosAqui = monstrosVivosAqui ?? new List<Monstro>();
        }

        // Acrescenta um encontro: o nome liga estes monstros a um lugar do mapa
        public void Povoa(string encontro, params (int MonstroID, int Quantidade)[] monstros)
        {
            int inicio = MonstrosVivosAqui.Count;
            foreach (var (id, quantidade) in monstros)
                for (int i = 0; i < quantidade; i++)
                    MonstrosVivosAqui.Add(Mundo.MonstroPorID(id));
            Encontros.Add(new Encontro(encontro, inicio, MonstrosVivosAqui.Count - inicio));
        }

        public Encontro EncontroDaVaga(int vaga) =>
            Encontros.Find(e => vaga >= e.Inicio && vaga < e.Inicio + e.Quantidade);
    }
}
