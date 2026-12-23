using System.Collections.Generic;

namespace Motor
{
    /*  Comércio de um Local: o que o mercador vende e que serviços presta.
        As transações são da Partida (Comprar,
        VenderLembrancas, Vender, RedistribuirPontos). */
    public class Loja
    {
        public string Mercador { get; set; }
        public List<Item> Itens { get; set; }
        // Compra as lembranças de caça do jogador
        public bool CompraLembrancas { get; set; }
        // Devolve os pontos de atributo, por um preço que cresce com o nível
        public bool RedistribuiPontos { get; set; }
        // As habilidades que se aprendem aqui (Partida.Aprender)
        public List<Habilidade> Ensina { get; set; } = new List<Habilidade>();
        // A oficina do mercador, se ele fabrica (Partida.Fabricar)
        public Oficina Oficina { get; set; }

        public Loja(string mercador, List<Item> itens, bool compraLembrancas, bool redistribuiPontos)
        {
            Mercador = mercador;
            Itens = itens;
            CompraLembrancas = compraLembrancas;
            RedistribuiPontos = redistribuiPontos;
        }
    }
}
