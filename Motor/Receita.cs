using System.Collections.Generic;

namespace Motor
{
    // O lugar em que se fabrica, e quem o abre: conversar com o artesão é conhecer as receitas dele
    public class Oficina
    {
        public string Nome { get; }      // "Forja de Brites"
        public string Artesao { get; }
        public string Verbo { get; }     // "Forjar"
        public int FeitoDoArtesao { get; }

        public Oficina(string nome, string artesao, string verbo, int feitoDoArtesao) => (Nome, Artesao, Verbo, FeitoDoArtesao) = (nome, artesao, verbo, feitoDoArtesao);
    }

    /*  Uma receita: só dados (Mundo.Oficinas.cs). Dá sempre o mesmo resultado. O que é
        ingrediente de alguma vira material (Mundo.CategoriaDe) e sai da venda em conjunto,
        sem mais nada a declarar. Quem confere e fabrica é a Partida (Fabricar). */
    public class Receita
    {
        public int ID { get; }           // nunca reaproveitar um número
        public Oficina Oficina { get; }
        public Item Resultado { get; }
        public int Rende { get; }        // quantos saem de cada vez (equipamento: um)
        public int Preco { get; }        // o trabalho, em ouro
        public string Descricao { get; } // o que o artesão diz dela
        public List<InventarioItem> Ingredientes { get; } = new List<InventarioItem>();

        // Só se faz depois deste feito (0 = basta conhecer o artesão); até lá, lê-se o Aviso
        public int FeitoExigido { get; set; }
        public string Aviso { get; set; }

        public Receita(int id, Oficina oficina, int resultadoId, int rende, int preco, string descricao)
        {
            ID = id;
            Oficina = oficina;
            Resultado = Mundo.ItemPorID(resultadoId);
            Rende = rende;
            Preco = preco;
            Descricao = descricao;
        }

        public Receita Com(int itemId, int quantidade)
        {
            Ingredientes.Add(new InventarioItem(Mundo.ItemPorID(itemId), quantidade));
            return this;
        }
    }
}
