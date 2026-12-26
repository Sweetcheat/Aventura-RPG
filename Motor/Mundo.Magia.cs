namespace Motor
{
    /*  Os cajados, a poção de mana e como cada estilo começa (Fase 22-B.1). O aprendiz está na
        Cabana, de graça, antes da primeira quest; o arco curto, com a sentinela da Praça. Os
        números estão justificados em BALANCEAMENTO.md. */
    public static partial class Mundo
    {
        public const int ITEM_ID_CAJADO_DE_APRENDIZ = 61;
        public const int ITEM_ID_CAJADO_FERRADO     = 62;
        public const int ITEM_ID_CANA_DO_VIDREIRO   = 63;
        public const int ITEM_ID_CAJADO_DE_ESPELHOS = 64;
        public const int ITEM_ID_POCAO_DE_MANA      = 65;
        public const int ITEM_ID_ANEL_DE_AMBAR      = 66;

        // Uma redistribuição de graça ainda por usar (Partida.PrecoRedistribuicao)
        public const int FEITO_ID_PODE_REPENSAR     = 10;

        public const int ACHADO_ID_CAJADO_DA_CABANA = 104;
        public const int ACHADO_ID_ARCO_DA_PRACA    = 105;
        public const int ACHADO_ID_CANA_DO_VIDREIRO = 175;

        private static void ColoqueItensDaMagia()
        {
            // O primeiro: leve, para quem anda enquanto conjura
            Itens.Add(new Cajado(ITEM_ID_CAJADO_DE_APRENDIZ, "Cajado de aprendiz", "Cajados de aprendiz", 4, 8, 1.05, 5)
                { Puxada = 0.35, Passo = 0.75, Alcance = 4, Velocidade = 5.5 });
            // Um dardo pesado, que pede mais tempo e quase não se desvia
            Itens.Add(new Cajado(ITEM_ID_CAJADO_FERRADO, "Cajado ferrado", "Cajados ferrados", 9, 14, 1.35, 5, 1, 260)
                { Puxada = 0.6, Passo = 0.5, Alcance = 4.6, Velocidade = 6.5, Largura = 0.36, Guia = 45 });
            // O dardo é fraco: a força dela está nos feitiços
            Itens.Add(new Cajado(ITEM_ID_CANA_DO_VIDREIRO, "Cana do vidreiro", "Canas de vidreiro", 6, 10, 1.05, 5)
                { Puxada = 0.35, Passo = 0.75, Alcance = 4.2, Velocidade = 6, Feitico = 45, NivelExigido = 8, InteligenciaExigida = 12 });
            // Cada dardo atravessa um inimigo e procura o seguinte
            Itens.Add(new Cajado(ITEM_ID_CAJADO_DE_ESPELHOS, "Cajado de espelhos", "Cajados de espelhos", 9, 13, 1.05, 5, 2)
                { Puxada = 0.4, Passo = 0.65, Alcance = 5, Velocidade = 6.5, Guia = 140, NivelExigido = 10, InteligenciaExigida = 15 });

            Itens.Add(new PocaoMana(ITEM_ID_POCAO_DE_MANA, "Poção de mana", "Poções de mana", 50, 15));
            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_AMBAR, "Anel de âmbar", "Anéis de âmbar", 0, 0, 0, 130) { Slot = Slot.Anel, Inteligencia = 3 });
        }

        private static void ColoqueAchadosDaMagia()
        {
            Achados.Add(new Achado(ACHADO_ID_CAJADO_DA_CABANA, LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "Um cajado na parede",
                "Freixo claro, gasto na altura da mão. Você mal o toca, e a ponta se acende: um violeta pequeno, que não esquenta.\n\n" +
                "A alquimista nem se vira. \"Ele faz isso com quem segura sem apertar. Leve. Bate de longe, e o que sai dele não custa nada. O resto custa, e ensino o primeiro passo de graça, se quiser. Se não quiser, serve para afastar galinha.\n\n" +
                "Onde aprendi? Lendo rótulos. Agora, os meus ratos.\"")
                { TextoDepois = "Um prego na parede e, no reboco, a sombra clara de um cajado que ficou ali muito tempo." }.Com(ITEM_ID_CAJADO_DE_APRENDIZ));
            Achados.Add(new Achado(ACHADO_ID_ARCO_DA_PRACA, LOCAL_ID_PRACA, "O arco da ronda",
                "Um arco curto num cavalete à beira da estrada, com a corda nova.\n\n" +
                "\"Pode levar\", diz a sentinela. \"Deram-me a lança, e o arco ficou para os pombos. Atire de longe e não pare no lugar: a cada flecha, quem vem chega um passo mais perto. Só me faça um favor: não acerte a fonte.\"")
                { TextoDepois = "O cavalete, sem arco nenhum. Os pombos parecem mais tranquilos." }.Com(ITEM_ID_ARCO_CURTO));
            Achados.Add(new Achado(ACHADO_ID_CANA_DO_VIDREIRO, LOCAL_ID_RIBEIRA, "Uma cana de soprar vidro",
                "Um tubo de ferro da altura de uma pessoa. Na ponta ficou presa a última peça: uma bolha de vidro violeta, inteira, que ninguém separou da cana.\n\n" +
                "Quem a soprou parou no meio do fôlego. Na sua mão, a bolha se acende.")
                { TextoDepois = "O suporte das canas. As outras estão frias, e de nenhuma pende coisa alguma." }.Com(ITEM_ID_CANA_DO_VIDREIRO));
        }
    }
}
