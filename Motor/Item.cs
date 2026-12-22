namespace Motor
{
    public class Item
    {
        public int ID { get; set; }
        public string Nome { get; set; }
        public string NomePlural { get; set; }
        // Ouro: o que custa numa loja ou, numa lembrança de caça, o que o
        // mercador paga por ela (0 = não se negocia)
        public int Preco { get; set; }
        // Só para o que não se explica pelos números (nulo = nada a dizer)
        public string Descricao { get; set; }

        public Item(int id, string nome, string nomePlural, int preco = 0)
        {
            ID = id;
            Nome = nome;
            NomePlural = nomePlural;
            Preco = preco;
        }
    }
}
