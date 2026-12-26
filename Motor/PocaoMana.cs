namespace Motor
{
    public class PocaoMana : Consumivel
    {
        // Parte da mana natural que ela recupera (em %): a conta é de Jogador.ManaCom
        public int PorcentagemMana { get; set; }

        public PocaoMana(int id, string nome, string nomePlural, int porcentagemMana, int preco = 0)
            : base(id, nome, nomePlural, preco)
        {
            PorcentagemMana = porcentagemMana;
        }
    }
}
