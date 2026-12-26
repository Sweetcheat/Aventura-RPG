using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    // Para que serve um item: decide a ordem na mochila e o que o mercador leva de uma vez
    public enum Categoria { Equipamento, Consumivel, Quest, Material, Lembranca }

    /*  As oficinas do Pátio dos Ofícios e o que nelas se fabrica (Fase 21-B). Receita nova: um
        ID, uma entrada em ColoqueReceitas e, se o resultado é novo, o item (ver
        PROJECT_CONTEXT.md). Os números estão justificados em BALANCEAMENTO.md. */
    public static partial class Mundo
    {
        // Itens que só saem das oficinas
        public const int ITEM_ID_GARRA_DA_MATA        = 49;
        public const int ITEM_ID_CASACAO_DE_PELES     = 50;
        public const int ITEM_ID_ANEL_DE_ESCAMAS      = 51;
        public const int ITEM_ID_COLAR_DE_CACOS       = 52;

        // Receitas
        public const int RECEITA_ID_GARRA_DA_MATA     = 1;
        public const int RECEITA_ID_CASACAO_DE_PELES  = 2;
        public const int RECEITA_ID_POCAO_DE_CURA     = 3;
        public const int RECEITA_ID_POCAO_FORTE       = 4;
        public const int RECEITA_ID_ANEL_DE_ESCAMAS   = 5;
        public const int RECEITA_ID_COLAR_DE_CACOS    = 6;
        public const int RECEITA_ID_ESCUDO_DE_CACOS   = 7;
        public const int RECEITA_ID_ARCO_DE_SEDA     = 8;
        public const int RECEITA_ID_CAJADO_DE_ESPELHOS = 9;
        public const int RECEITA_ID_POCAO_DE_MANA    = 10;
        public const int RECEITA_ID_MANTO_DAS_CANDEIAS = 11;

        public static readonly Oficina Forja = new Oficina("Forja de Brites", "Brites", "Forjar", ACHADO_ID_BRITES);
        public static readonly Oficina Caldeirao = new Oficina("Caldeirão de Olavo", "Olavo", "Preparar", ACHADO_ID_OLAVO);
        public static readonly Oficina Bancada = new Oficina("Bancada de Mirela", "Mirela", "Montar", ACHADO_ID_MIRELA);

        public static readonly List<Receita> Receitas = new List<Receita>();
        public static Receita ReceitaPorID(int id) => Receitas.FirstOrDefault(x => x.ID == id);

        public static Categoria CategoriaDe(Item item) => item switch
        {
            Equipamento => Categoria.Equipamento,
            Consumivel => Categoria.Consumivel,
            { Preco: <= 0 } => Categoria.Quest,
            _ => Receitas.Any(r => r.Ingredientes.Any(i => i.Detalhes.ID == item.ID)) ? Categoria.Material : Categoria.Lembranca,
        };

        private static void ColoqueItensDasOficinas()
        {
            // Dois cortes por golpe: num alvo só, perde do Punhal de vidro; contra dois, ganha
            Itens.Add(new Arma(ITEM_ID_GARRA_DA_MATA, "Garra da Mata", "Garras da Mata", 4, 6, 0.4, 2, 0, 3, 8)
                { Alcance = 1.15, Tipo = TipoDeArma.Faca, NivelExigido = 10, AgilidadeExigida = 15 });
            // Vida em vez de placa: vale também contra o que o ferro não apara
            Itens.Add(new Armadura(ITEM_ID_CASACAO_DE_PELES, "Casacão de peles", "Casacões de peles", 4, -4)
                { Vida = 20, NivelExigido = 10, VigorExigido = 12 });
            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_ESCAMAS, "Anel de escamas", "Anéis de escamas", 0, 0, 5) { Slot = Slot.Anel, Agilidade = 2 });
            Itens.Add(new Armadura(ITEM_ID_COLAR_DE_CACOS, "Colar de cacos", "Colares de cacos", 2)
                { Slot = Slot.Amuleto, Vida = 10, Descricao = "Seis cacos numa corda de seda. De perto, seis pedaços do mesmo rosto." });
        }

        private static void ColoqueReceitas()
        {
            Receitas.Add(new Receita(RECEITA_ID_GARRA_DA_MATA, Forja, ITEM_ID_GARRA_DA_MATA, 1, 160,
                "\"Duas presas grandes num cabo só. Onde uma corta, a outra também. As pequenas viram rebite.\"")
                .Com(ITEM_ID_PRESA_DE_ARANHA, 2).Com(ITEM_ID_PRESA_DE_COBRA, 8).Com(ITEM_ID_PELE_DE_LOBO, 2));
            Receitas.Add(new Receita(RECEITA_ID_CASACAO_DE_PELES, Forja, ITEM_ID_CASACAO_DE_PELES, 1, 180,
                "\"Ferro não segura cuspe nem reflexo. Pele grossa também não, mas você aguenta mais tempo de pé.\"")
                .Com(ITEM_ID_PELE_DE_LOBO, 8).Com(ITEM_ID_PELE_DE_COBRA, 4).Com(ITEM_ID_FIVELA_DE_GUARDA, 3));
            Receitas.Add(new Receita(RECEITA_ID_ESCUDO_DE_CACOS, Forja, ITEM_ID_ESCUDO_DE_CACOS, 1, 190,
                "\"Vidro por fora, couro por dentro, fivela no meio. O que vem de luz bate aí e se perde. O que vem de ferro continua a ser ferro.\"")
                .Com(ITEM_ID_CACO_DE_ESPELHO, 8).Com(ITEM_ID_PELE_DE_LOBO, 3).Com(ITEM_ID_FIVELA_DE_GUARDA, 4));
            Receitas.Add(new Receita(RECEITA_ID_ARCO_DE_SEDA, Forja, ITEM_ID_ARCO_DE_SEDA, 1, 180,
                "\"Não é ferro, mas a corda é minha: seda de aranha, torcida três vezes. Podem sacudir você à vontade, que ela não sai do dedo.\"")
                .Com(ITEM_ID_SEDA_DE_ARANHA, 2).Com(ITEM_ID_PRESA_DE_COBRA, 6).Com(ITEM_ID_PELE_DE_LOBO, 3));

            Receitas.Add(new Receita(RECEITA_ID_POCAO_DE_CURA, Caldeirao, ITEM_ID_POCAO_DE_CURA, 2, 8,
                "\"Sim, é cauda de rato. Não, não dá gosto. Quer dizer, dá.\"")
                .Com(ITEM_ID_GLANDULA_DE_SAPO, 1).Com(ITEM_ID_CAUDA_DE_RATO, 2));
            Receitas.Add(new Receita(RECEITA_ID_POCAO_FORTE, Caldeirao, ITEM_ID_POCAO_FORTE, 1, 6,
                "\"O pó de asa é o que a engrossa. Mexa para um lado só, e não pergunte o que há no outro.\"")
                .Com(ITEM_ID_GLANDULA_DE_SAPO, 1).Com(ITEM_ID_PO_DE_ASA, 2));

            Receitas.Add(new Receita(RECEITA_ID_POCAO_DE_MANA, Caldeirao, ITEM_ID_POCAO_DE_MANA, 2, 8,
                "\"Violeta, e não me pergunte por quê. O pó dá a cor, a presa dá o amargo. Se ficar verde, jogue fora. Longe.\"")
                .Com(ITEM_ID_PO_DE_ASA, 1).Com(ITEM_ID_PRESA_DE_COBRA, 2));

            Receitas.Add(new Receita(RECEITA_ID_ANEL_DE_ESCAMAS, Bancada, ITEM_ID_ANEL_DE_ESCAMAS, 1, 90,
                "\"Escama por fora, pelo trançado por dentro. Não aperta e não escorrega. O resto é contar até o fim.\"")
                .Com(ITEM_ID_PELE_DE_COBRA, 3).Com(ITEM_ID_PELO_DE_RATO, 6));
            Receitas.Add(new Receita(RECEITA_ID_CAJADO_DE_ESPELHOS, Bancada, ITEM_ID_CAJADO_DE_ESPELHOS, 1, 180,
                "\"Uma vara, seda para amarrar, oito cacos na ponta. O que sair daí vai bater em um e escapar para o lado, à procura de outro. Espelho é assim.\"")
                .Com(ITEM_ID_CACO_DE_ESPELHO, 8).Com(ITEM_ID_PELE_DE_LOBO, 3).Com(ITEM_ID_SEDA_DE_ARANHA, 1));
            Receitas.Add(new Receita(RECEITA_ID_MANTO_DAS_CANDEIAS, Bancada, ITEM_ID_MANTO_DAS_CANDEIAS, 1, 200,
                "\"Pavio é algodão torcido, e este não pega fogo de jeito nenhum: ótimo para uma bainha. Seda no forro, pó de asa na cor. São seis pavios. Contei duas vezes.\"")
                .Com(ITEM_ID_PAVIO, 6).Com(ITEM_ID_PO_DE_ASA, 8).Com(ITEM_ID_SEDA_DE_ARANHA, 2));
            Receitas.Add(new Receita(RECEITA_ID_COLAR_DE_CACOS, Bancada, ITEM_ID_COLAR_DE_CACOS, 1, 100,
                "\"Seis cacos, virados para fora. Para dentro, não. Já tenho quatrocentos virados para dentro.\"")
                {
                    FeitoExigido = ACHADO_ID_COFRE_DO_VIDREIRO,
                    Aviso = "\"O desenho eu tenho. Falta ver um molde de vidreiro. Na Ribeira havia quem os guardasse no cofre.\"",
                }.Com(ITEM_ID_CACO_DE_ESPELHO, 6).Com(ITEM_ID_SEDA_DE_ARANHA, 1));
        }
    }
}
