namespace Motor
{
    public class PocaoCura : Consumivel
    {
        // Parte da vida natural que a poção recupera (em %): a conta é de Jogador.CuraCom
        public int PorcentagemCura { get; set; }
        // Cargas de fôlego que devolve junto
        public int Folego { get; set; }

        public PocaoCura(int id, string nome, string nomePlural, int porcentagemCura, int preco = 0)
            : base(id, nome, nomePlural, preco)
        {
            PorcentagemCura = porcentagemCura;
        }
    }
}
