namespace Motor
{
    /*  Os cajados, a poção de mana e como cada estilo começa (Fase 22-B.1), e as vestimentas
        arcanas (22-B.1-B). O aprendiz está na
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
        public const int ITEM_ID_VESTE_DE_APRENDIZ  = 67;
        public const int ITEM_ID_MANTO_DO_PEREGRINO = 68;
        public const int ITEM_ID_VESTE_DO_VIDREIRO  = 69;
        public const int ITEM_ID_MANTO_DAS_CANDEIAS = 70;

        // Uma redistribuição de graça ainda por usar (Partida.PrecoRedistribuicao)
        public const int FEITO_ID_PODE_REPENSAR     = 10;

        public const int ACHADO_ID_CAJADO_DA_CABANA = 104;
        public const int ACHADO_ID_ARCO_DA_PRACA    = 105;
        public const int ACHADO_ID_CANA_DO_VIDREIRO = 175;
        public const int ACHADO_ID_VESTE_DO_VIDREIRO = 176;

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

            // As vestimentas arcanas: cada uma dá uma coisa que as outras não dão, e nenhuma protege
            // tanto quanto o ferro da mesma altura da campanha. Quem quiser as mistura com qualquer arma
            Itens.Add(new Armadura(ITEM_ID_VESTE_DE_APRENDIZ, "Veste de aprendiz", "Vestes de aprendiz", 1, 0, 0, 30)
                { Mana = 6, Descricao = "Linho violeta, tingido em casa, com mais bolsos do que coisas para pôr neles." });
            // A de quem divide os pontos: a mana dela não depende da Inteligência
            Itens.Add(new Armadura(ITEM_ID_MANTO_DO_PEREGRINO, "Manto do peregrino", "Mantos do peregrino", 3, 0, 0, 180)
                { Mana = 8, Resguardo = 2, Descricao = "Lã grossa, remendada por três mãos diferentes. Alguém o deixou no Pouso em troca de um par de solas." });
            // Feitiços mais fortes, e quase nada entre a pele e o golpe
            Itens.Add(new Armadura(ITEM_ID_VESTE_DO_VIDREIRO, "Veste do vidreiro", "Vestes do vidreiro", 1)
                { Mana = 10, Feitico = 20, NivelExigido = 8, InteligenciaExigida = 12, Descricao = "Leve, sem mangas, de quem trabalhava diante do forno. Pano solto pega fogo." });
            // Para lutas compridas: a mana volta mais depressa a quem não para de acertar
            Itens.Add(new Armadura(ITEM_ID_MANTO_DAS_CANDEIAS, "Manto das candeias", "Mantos das candeias", 4)
                { Resguardo = 5, Retorno = 35, NivelExigido = 10, InteligenciaExigida = 10, Descricao = "Seis pavios apagados na bainha. Mirela lhe deu o nome da rua de onde eles vêm." });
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
            Achados.Add(new Achado(ACHADO_ID_VESTE_DO_VIDREIRO, LOCAL_ID_RIBEIRA, "Uma veste no cabide",
                "Entre as duas oficinas, uma veste pendurada pelo ombro. Tem o peito queimado em pontinhos e pó de vidro nas costuras: sacudida, ela brilha.\n\n" +
                "As mangas foram cortadas com cuidado e bainha feita. No forro, nome nenhum. As duas oficinas têm porta para este cabide; ela podia ser de qualquer uma.")
                {
                    EncontroExigido = "oficinas",
                    Aviso = "Há mais gente refletida na água do que gente no pátio.",
                    TextoDepois = "O cabide, e no chão um pouco de brilho que a água ainda não levou.",
                }.Com(ITEM_ID_VESTE_DO_VIDREIRO));
            Achados.Add(new Achado(ACHADO_ID_CANA_DO_VIDREIRO, LOCAL_ID_RIBEIRA, "Uma cana de soprar vidro",
                "Um tubo de ferro da altura de uma pessoa. Na ponta ficou presa a última peça: uma bolha de vidro violeta, inteira, que ninguém separou da cana.\n\n" +
                "Quem a soprou parou no meio do fôlego. Na sua mão, a bolha se acende.")
                { TextoDepois = "O suporte das canas. As outras estão frias, e de nenhuma pende coisa alguma." }.Com(ITEM_ID_CANA_DO_VIDREIRO));
        }
    }
}
