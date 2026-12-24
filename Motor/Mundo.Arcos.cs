namespace Motor
{
    /*  Os arcos (Fase 22-A.2). O que tem mais força e alcance pede mais tempo parado. Os
        números estão justificados em BALANCEAMENTO.md. */
    public static partial class Mundo
    {
        public const int ITEM_ID_ARCO_CURTO         = 57;
        public const int ITEM_ID_ARCO_DE_CACA       = 58;
        public const int ITEM_ID_ARCO_DA_SENTINELA  = 59;
        public const int ITEM_ID_ARCO_DE_SEDA       = 60;

        public const int ACHADO_ID_ARCO_DA_SENTINELA = 155;

        private static void ColoqueArcos()
        {
            // O primeiro: leve, para quem anda enquanto puxa
            Itens.Add(new Arco(ITEM_ID_ARCO_CURTO, "Arco curto", "Arcos curtos", 4, 7, 0.85, 0, 3, 0, 90)
                { Puxada = 0.45, Passo = 0.6, Alcance = 4.4, Velocidade = 8.5 });
            Itens.Add(new Arco(ITEM_ID_ARCO_DE_CACA, "Arco de caça", "Arcos de caça", 7, 11, 1.05, 1, 3, 0, 260)
                { Puxada = 0.6, Passo = 0.5, Alcance = 5.4, Velocidade = 9.5 });
            // Um tiro que conta, de longe, e quase nada depois dele
            Itens.Add(new Arco(ITEM_ID_ARCO_DA_SENTINELA, "Arco da Sentinela", "Arcos da Sentinela", 14, 20, 1.6, 2, 3)
                { Puxada = 1.0, Passo = 0.3, Alcance = 6.2, Velocidade = 12, NivelExigido = 8, AgilidadeExigida = 12 });
            // Para atirar de perto: a corda não escapa dos dedos
            Itens.Add(new Arco(ITEM_ID_ARCO_DE_SEDA, "Arco de seda", "Arcos de seda", 8, 11, 0.9, 0, 3, 8)
                { Puxada = 0.5, Passo = 0.75, Alcance = 4.6, Velocidade = 9.5, Firme = true, NivelExigido = 10, AgilidadeExigida = 15 });
        }

        private static void ColoqueAchadosDosArcos()
        {
            Achados.Add(new Achado(ACHADO_ID_ARCO_DA_SENTINELA, LOCAL_ID_LADEIRA, "O arco da sentinela",
                "Um arco da altura de um homem, pendurado sem corda, como se faz com o que se pretende usar de novo. A corda está ao lado, enrolada e encerada.\n\n" +
                "Riscado na madeira, abaixo do punho: \"Espere chegar à terceira estaca.\" As estacas ainda estão na encosta, e não há uma flecha à volta delas.")
                { TextoDepois = "Um prego na madeira e, no chão, três estacas em fila, cada uma mais longe do que a outra." }.Com(ITEM_ID_ARCO_DA_SENTINELA));
        }
    }
}
