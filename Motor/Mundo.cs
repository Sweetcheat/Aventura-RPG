using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    public static partial class Mundo
    {
        /*  Listas estáticas que contêm todos os objetos do mundo do jogo.
            São preenchidas uma única vez pelo construtor estático abaixo. */

        public static readonly List<Item> Itens = new List<Item>();
        public static readonly List<Monstro> Monstros = new List<Monstro>();
        public static readonly List<Quest> Quests = new List<Quest>();
        public static readonly List<Local> Locais = new List<Local>();

        // Constantes de ID — evitam ter que decorar números espalhados pelo código.
        // Exemplo: em vez de MonstroPorID(3), usamos MonstroPorID(MONSTRO_ID_ARANHA_GIGANTE).

        // Itens
        public const int ITEM_ID_ESPADA_ENFERRUJADA  = 1;
        public const int ITEM_ID_CAUDA_DE_RATO        = 2;
        public const int ITEM_ID_PELO_DE_RATO         = 3;
        public const int ITEM_ID_PRESA_DE_COBRA       = 4;
        public const int ITEM_ID_PELE_DE_COBRA        = 5;
        public const int ITEM_ID_PORRETE              = 6;
        public const int ITEM_ID_POCAO_DE_CURA        = 7;
        public const int ITEM_ID_PRESA_DE_ARANHA      = 8;
        public const int ITEM_ID_SEDA_DE_ARANHA       = 9;
        public const int ITEM_ID_PASSE_AVENTUREIRO    = 10;
        public const int ITEM_ID_FACA_DE_CACA         = 11;

        // Monstros
        public const int MONSTRO_ID_RATO              = 1;
        public const int MONSTRO_ID_COBRA             = 2;
        public const int MONSTRO_ID_ARANHA_GIGANTE    = 3;
        public const int MONSTRO_ID_SAPO_CUSPIDOR     = 4;

        // Quests
        public const int QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS = 1;
        public const int QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES    = 2;

        // Locais
        public const int LOCAL_ID_CASA                    = 1;
        public const int LOCAL_ID_PRACA                   = 2;
        public const int LOCAL_ID_POSTO_DE_GUARDA         = 3;
        public const int LOCAL_ID_CABANA_DOS_ALQUIMISTAS  = 4;
        public const int LOCAL_ID_JARDIM_DOS_ALQUIMISTAS  = 5;
        public const int LOCAL_ID_CASA_DA_FAZENDA         = 6;
        public const int LOCAL_ID_AREA_DOS_CAMPONESES     = 7;
        public const int LOCAL_ID_PONTE                   = 8;
        public const int LOCAL_ID_CAMPO_DAS_ARANHAS       = 9;

        /*  Construtor estático: executado automaticamente na primeira vez que qualquer
            membro desta classe é acessado. Garante que as listas estejam prontas
            antes de qualquer outra parte do jogo tentar usá-las. */
        static Mundo()
        {
            ColoqueItems();
            ColoqueItensDaEstrada();
            ColoqueItensDoVale();
            ColoqueItensDaCidade();
            ColoqueItensDasOficinas();
            ColoqueEscudos();
            ColoqueArcos();
            ColoqueItensDaMagia();
            ColoqueReceitas();
            ColoqueMonstros();
            ColoqueMonstrosDaEstrada();
            ColoqueMonstrosDoVale();
            ColoqueMonstrosDaCidade();
            ColoqueQuests();
            ColoqueQuestsDaEstrada();
            ColoqueQuestsDoVale();
            ColoqueQuestsDaCidade();
            ColoqueLocais();
            ColoqueLocaisDaEstrada();
            ColoqueLocaisDoVale();
            ColoqueLocaisDaCidade();
            ColoqueAchados();
            ColoqueAchadosDoVale();
            ColoqueAchadosDaCidade();
            ColoqueAchadosDosEscudos();
            ColoqueAchadosDosArcos();
            ColoqueAchadosDaMagia();
            ColoqueMestres();
        }

        private static void ColoqueItems()
        {
            // Armas: dano, intervalo, alvos por golpe, escala de Força e de Agilidade (% por ponto)
            Itens.Add(new Arma(ITEM_ID_ESPADA_ENFERRUJADA, "Espada Enferrujada", "Espadas Enferrujadas", 4, 8, 0.6, 2, 3, 2) { Tipo = TipoDeArma.Espada });
            Itens.Add(new Item(ITEM_ID_CAUDA_DE_RATO,      "Cauda de rato",      "Caudas de rato", 2));
            Itens.Add(new Item(ITEM_ID_PELO_DE_RATO,       "Pelo de rato",       "Pelos de rato", 3));
            Itens.Add(new Item(ITEM_ID_PRESA_DE_COBRA,     "Presa de cobra",     "Presas de cobra", 4));
            Itens.Add(new Item(ITEM_ID_PELE_DE_COBRA,      "Pele de cobra",      "Peles de cobra", 6));
            Itens.Add(new Arma(ITEM_ID_PORRETE,            "Porrete",            "Porretes", 9, 13, 1.1, 3, 7, 0) { Tipo = TipoDeArma.Porrete });
            Itens.Add(new PocaoCura(ITEM_ID_POCAO_DE_CURA, "Poção de cura",      "Poções de cura", 30, 15));
            Itens.Add(new Item(ITEM_ID_PRESA_DE_ARANHA,    "Presa de aranha",    "Presas de aranha", 25));
            Itens.Add(new Item(ITEM_ID_SEDA_DE_ARANHA,     "Seda de aranha",     "Sedas de aranha", 40));
            Itens.Add(new Item(ITEM_ID_PASSE_AVENTUREIRO,  "Passe de Aventureiro","Passes de Aventureiro"));
            Itens.Add(new Arma(ITEM_ID_FACA_DE_CACA,       "Faca de Caça",       "Facas de Caça", 4, 6, 0.42, 1, 0, 3, 10, 80) { Tipo = TipoDeArma.Faca });
        }

        private static void ColoqueMonstros()
        {
            // Monstros: dano mínimo e máximo, intervalo, XP, ouro e vida. O item
            // pedido por uma quest cai sempre; a sorte decide só o extra
            var rato = new Monstro(MONSTRO_ID_RATO, "Rato", 4, 6, 1.2, 8, 3, 20, 20);
            rato.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_CAUDA_DE_RATO), 100, true));
            rato.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PELO_DE_RATO),  50, false));

            var cobra = new Monstro(MONSTRO_ID_COBRA, "Cobra", 7, 11, 1.6, 14, 6, 36, 36);
            cobra.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PRESA_DE_COBRA), 100, true));
            cobra.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PELE_DE_COBRA),  50, false));

            var aranhaGigante = new Monstro(MONSTRO_ID_ARANHA_GIGANTE, "Aranha gigante", 16, 24, 1.8, 120, 60, 300, 300) { FeitoDaDerrota = FEITO_ID_ARANHA, Resistente = true };
            aranhaGigante.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PRESA_DE_ARANHA), 100, true));
            aranhaGigante.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_SEDA_DE_ARANHA),  60, false));

            Monstros.Add(rato);
            Monstros.Add(cobra);
            Monstros.Add(aranhaGigante);

            // Ataca de longe, com um projétil. Vive na Estrada (ver Mundo.Estrada.cs)
            Monstros.Add(new Monstro(MONSTRO_ID_SAPO_CUSPIDOR, "Sapo cuspidor", 6, 9, 2.6, 16, 7, 26, 26));
        }

        private static void ColoqueQuests()
        {
            var limparJardimAlquimista = new Quest(
                QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS,
                "Limpe o Jardim dos Alquimistas",
                "Mate os ratos no jardim dos alquimistas e traga 3 caudas de rato. Você irá receber uma poção de cura e 25 moedas de ouro.",
                50, 25);
            limparJardimAlquimista.QuestCompletadaItem.Add(new QuestCompletadaItem(ItemPorID(ITEM_ID_CAUDA_DE_RATO), 3));
            limparJardimAlquimista.ItemRecompensa = ItemPorID(ITEM_ID_POCAO_DE_CURA);

            var limparAreaCamponeses = new Quest(
                QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES,
                "Limpar a área dos camponeses",
                "Mate as cobras na área dos camponeses e traga 3 presas de cobra. Você irá receber um passe de aventureiro e 40 moedas de ouro.",
                80, 40);
            limparAreaCamponeses.QuestCompletadaItem.Add(new QuestCompletadaItem(ItemPorID(ITEM_ID_PRESA_DE_COBRA), 3));
            limparAreaCamponeses.ItemRecompensa = ItemPorID(ITEM_ID_PASSE_AVENTUREIRO);

            Quests.Add(limparJardimAlquimista);
            Quests.Add(limparAreaCamponeses);
        }

        private static void ColoqueLocais()
        {
            // Cria cada local (o Jardim tem 3 Ratos e a Área dos Camponeses, 3 Cobras)
            var casa              = new Local(LOCAL_ID_CASA,                   "Casa",                  "Esta é a sua casa.",                                                  null,                              null,                                         null);
            var praca             = new Local(LOCAL_ID_PRACA,                  "Praça",                 "Você vê uma fonte grande.",                                           null,                              null,                                         new List<Monstro> { MonstroPorID(MONSTRO_ID_RATO) });
            var cabanaAlquimistas = new Local(LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "Cabana dos Alquimistas","Há várias plantas esquisitas nas prateleiras.",                       null,                              QuestPorID(QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS), null);
            var jardimAlquimistas = new Local(LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "Jardim dos Alquimistas","Várias plantas estão crescendo aqui.",                                null,                              null,                                         new List<Monstro> { MonstroPorID(MONSTRO_ID_RATO), MonstroPorID(MONSTRO_ID_RATO), MonstroPorID(MONSTRO_ID_RATO) });
            var casaFazenda       = new Local(LOCAL_ID_CASA_DA_FAZENDA,        "Casa de Fazenda",       "Há uma pequena casa de fazenda aqui, com um fazendeiro na frente.",   null,                              QuestPorID(QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES),    null);
            var areaCamponeses    = new Local(LOCAL_ID_AREA_DOS_CAMPONESES,    "Área dos Camponeses",   "Você vê vegetais crescendo aqui.",                                    null,                              null,                                         new List<Monstro> { MonstroPorID(MONSTRO_ID_COBRA), MonstroPorID(MONSTRO_ID_COBRA), MonstroPorID(MONSTRO_ID_COBRA) });
            var postoGuarda       = new Local(LOCAL_ID_POSTO_DE_GUARDA,        "Posto de Guarda",       "Há um grande e forte guarda aqui.",                                   ItemPorID(ITEM_ID_PASSE_AVENTUREIRO), null,                                      null);
            var ponte             = new Local(LOCAL_ID_PONTE,                  "Ponte",                 "Uma ponte de pedra que cruza um rio grande.",                         null,                              null,                                         null);
            var campoAranha       = new Local(LOCAL_ID_CAMPO_DAS_ARANHAS,      "Floresta",              "Você vê teias de aranha cobrindo as árvores.",                        null,                              null,                                         new List<Monstro> { MonstroPorID(MONSTRO_ID_ARANHA_GIGANTE) });

            casa.TemCama = casa.PodeSerRefugio = true;

            // Comércio: a alquimista cuida do corpo; o feirante negocia coisas
            cabanaAlquimistas.Loja = new Loja("Alquimista", new List<Item> { ItemPorID(ITEM_ID_POCAO_DE_CURA), ItemPorID(ITEM_ID_POCAO_DE_MANA), ItemPorID(ITEM_ID_VESTE_DE_APRENDIZ) }, false, true);
            praca.Loja = new Loja("Feirante", new List<Item> { ItemPorID(ITEM_ID_FACA_DE_CACA) }, true, false);

            // Liga os locais pelo mapa (desenhado à mão para não errar as conexões)
            casa.LocalParaNorte              = praca;

            praca.LocalParaNorte             = cabanaAlquimistas;
            praca.LocalParaSul               = casa;
            praca.LocalParaLeste             = postoGuarda;
            praca.LocalParaOeste             = casaFazenda;

            casaFazenda.LocalParaLeste       = praca;
            casaFazenda.LocalParaOeste       = areaCamponeses;

            areaCamponeses.LocalParaLeste    = casaFazenda;

            cabanaAlquimistas.LocalParaSul   = praca;
            cabanaAlquimistas.LocalParaNorte = jardimAlquimistas;

            jardimAlquimistas.LocalParaSul   = cabanaAlquimistas;

            postoGuarda.LocalParaLeste       = ponte;
            postoGuarda.LocalParaOeste       = praca;

            ponte.LocalParaOeste             = postoGuarda;
            ponte.LocalParaLeste             = campoAranha;

            campoAranha.LocalParaOeste       = ponte;

            // Adiciona todos os locais à lista estática
            Locais.Add(casa);
            Locais.Add(praca);
            Locais.Add(postoGuarda);
            Locais.Add(cabanaAlquimistas);
            Locais.Add(jardimAlquimistas);
            Locais.Add(casaFazenda);
            Locais.Add(areaCamponeses);
            Locais.Add(ponte);
            Locais.Add(campoAranha);
        }

        // Sem arma no conjunto em uso. Não é um item: não se tem, não se guarda nem se vende
        public static readonly Arma MaosVazias = new Arma(0, "Mãos vazias", "Mãos vazias", 1, 3, 0.6, 1, 3, 2) { Alcance = 0.8 };

        // Os lugares que alguma peça do Mundo ocupa, na ordem da tela. Um slot novo
        // passa a existir com o primeiro item que serve nele
        public static IEnumerable<Lugar> Lugares =>
            System.Enum.GetValues<Slot>().SelectMany(s => new Lugar(s).NaMao ? Enumerable.Range(1, Conjuntos.Total).Select(c => new Lugar(s, c)) : new[] { new Lugar(s) })
                .Where(l => Itens.OfType<Equipamento>().Any(e => e.Cabe(l)));

        // Métodos auxiliares para buscar objetos pelo ID nas listas estáticas
        public static Item    ItemPorID(int id)    => Itens.FirstOrDefault(x => x.ID == id);
        public static Monstro MonstroPorID(int id) => Monstros.FirstOrDefault(x => x.ID == id);
        public static Quest   QuestPorID(int id)   => Quests.FirstOrDefault(x => x.ID == id);
        public static Local   LocalPorID(int id)   => Locais.FirstOrDefault(x => x.ID == id);
    }
}
