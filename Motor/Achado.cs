using System.Collections.Generic;

namespace Motor
{
    /*  Algo no cenário que se examina uma vez e fica registrado como um feito do
        jogador (com o mesmo ID): um baú, uma carta, um sobrevivente, um sino.
        Depois disso continua ali para ser relido, sem dar nada de novo.
        Onde está no mapa é da apresentação; o que ele dá e pede, daqui. */
    public class Achado
    {
        public int ID { get; }
        public int LocalID { get; }
        public string Titulo { get; }
        public string Texto { get; }
        // O que se lê ao voltar (nulo = o mesmo texto)
        public string TextoDepois { get; set; }

        public List<InventarioItem> Itens { get; } = new List<InventarioItem>();
        public int Ouro { get; set; }
        public int Experiencia { get; set; }
        // Começa esta quest
        public Quest Quest { get; set; }

        // Só existe para quem já tem este feito (0 = sempre)
        public int FeitoExigido { get; set; }
        // Só se alcança com este encontro do Local vencido
        public string EncontroExigido { get; set; }
        // Gasta um destes; sem ele (ou com o encontro de pé), só se lê o Aviso
        public Item ItemExigido { get; set; }
        public string Aviso { get; set; }
        // Encerra a luta: os monstros do Local se desfazem, sem recompensa
        public bool DesfazMonstros { get; set; }

        public Achado(int id, int localId, string titulo, string texto)
        {
            ID = id;
            LocalID = localId;
            Titulo = titulo;
            Texto = texto;
        }

        public Achado Com(int itemId, int quantidade = 1)
        {
            Itens.Add(new InventarioItem(Mundo.ItemPorID(itemId), quantidade));
            return this;
        }
    }
}
