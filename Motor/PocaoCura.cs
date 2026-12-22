namespace Motor
{
    public class PocaoCura : Item
    {
        // Parte da vida máxima que a poção recupera (em %): acompanha o Vigor
        public int PorcentagemCura { get; set; }

        public PocaoCura(int id, string nome, string nomePlural, int porcentagemCura, int preco = 0)
            : base(id, nome, nomePlural, preco)
        {
            PorcentagemCura = porcentagemCura;
        }
    }
}
