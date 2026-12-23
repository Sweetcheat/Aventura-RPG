namespace Motor
{
    /*  Os escudos (Fase 22-A.1). Nenhum é obrigatório nem o melhor de todos: o que segura mais
        prende mais os pés e abre a guarda por mais tempo. Os números estão justificados em
        BALANCEAMENTO.md. */
    public static partial class Mundo
    {
        public const int ITEM_ID_ESCUDO_DE_TABUAS   = 53;
        public const int ITEM_ID_BROQUEL            = 54;
        public const int ITEM_ID_PAVES_DA_GUARDA    = 55;
        public const int ITEM_ID_ESCUDO_DE_CACOS    = 56;

        public const int ACHADO_ID_ARMEIRO_DO_POSTO = 103;
        public const int ACHADO_ID_PAVES            = 184;

        private static void ColoqueEscudos()
        {
            // O primeiro: antes da mata, sem pedir nada
            Itens.Add(new Escudo(ITEM_ID_ESCUDO_DE_TABUAS, "Escudo de tábuas", "Escudos de tábuas")
                { Fisico = 60, Magico = 15, Angulo = 120, Sustento = 12, Passo = 0.55, Abertura = 0.35, Material = Material.Madeira });
            // Para quem não para quieto: segura pouco, atrapalha pouco
            Itens.Add(new Escudo(ITEM_ID_BROQUEL, "Broquel", "Broquéis", 170)
                { Fisico = 50, Magico = 10, Angulo = 100, Sustento = 13, Passo = 0.8, Abertura = 0.2, Material = Material.Metal });
            // Uma parede: firme, larga e lenta, até para golpear
            Itens.Add(new Escudo(ITEM_ID_PAVES_DA_GUARDA, "Pavês da Guarda", "Paveses da Guarda")
                { Fisico = 78, Magico = 25, Angulo = 150, Sustento = 20, Passo = 0.4, Abertura = 0.5, Ritmo = -10, Material = Material.Metal, NivelExigido = 8, VigorExigido = 12 });
            // Contra som e luz, que nenhuma armadura apara
            Itens.Add(new Escudo(ITEM_ID_ESCUDO_DE_CACOS, "Escudo de cacos", "Escudos de cacos")
                { Fisico = 52, Magico = 40, Angulo = 120, Sustento = 15, Passo = 0.55, Abertura = 0.35, Material = Material.Vidro, NivelExigido = 10 });
        }

        private static void ColoqueAchadosDosEscudos()
        {
            Achados.Add(new Achado(ACHADO_ID_ARMEIRO_DO_POSTO, LOCAL_ID_POSTO_DE_GUARDA, "O armeiro do Posto",
                "O capitão fala sem tirar os olhos do portão.\n\n" +
                "\"Leve o de tábuas. Aparou mais tombo de recruta do que dente, mas apara. Só não pensa por ninguém: segura o que vem pela frente, enquanto você tiver fôlego. Pelas costas, não segura nada. E do que cai do alto, saia de baixo.\n\n" +
                "Acostume o braço aqui dentro. Aqui nada revida.\"")
                { TextoDepois = "Lanças de treino e o escudo azul da Guarda, que ninguém empresta. O de tábuas foi com você." }.Com(ITEM_ID_ESCUDO_DE_TABUAS));
            Achados.Add(new Achado(ACHADO_ID_PAVES, LOCAL_ID_PONTE_DOS_ARCOS, "Um pavês encostado",
                "Alto como uma porta, escorado no parapeito por quem pretendia voltar logo. No avesso, a carvão, uma coluna de nomes e outra de turnos. O último turno não tem nome.")
                { TextoDepois = "A marca que o pavês deixou na pedra: um retângulo limpo, no meio do pó." }.Com(ITEM_ID_PAVES_DA_GUARDA));
        }
    }
}
