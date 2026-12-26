using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  O começo do Ato I: a Estrada Velha, o Pouso da Légua, o Brejo do Vau e
        Campanário. Só dados; o lugar de cada encontro e de cada achado no mapa é
        da apresentação, pelo nome e pelo ID. */
    public static partial class Mundo
    {
        // Itens
        public const int ITEM_ID_PELE_DE_LOBO         = 12;
        public const int ITEM_ID_GLANDULA_DE_SAPO     = 13;
        public const int ITEM_ID_RETALHO_SEM_COR      = 14;
        public const int ITEM_ID_GIBAO_DE_COURO       = 15;
        public const int ITEM_ID_COTA_REMENDADA       = 16;
        public const int ITEM_ID_MANTO_DA_LOBA        = 17;
        public const int ITEM_ID_LANCA_DE_PESCA       = 18;
        public const int ITEM_ID_MARTELO_DAS_HORAS    = 19;
        public const int ITEM_ID_BADALO               = 20;
        public const int ITEM_ID_QUARTA_CARTA         = 21;

        // Monstros
        public const int MONSTRO_ID_LOBO              = 5;
        public const int MONSTRO_ID_LOBA_BRANCA       = 6;
        public const int MONSTRO_ID_OCO               = 7;
        public const int MONSTRO_ID_ECO               = 8;
        public const int MONSTRO_ID_SINEIRA           = 9;

        // Quests
        public const int QUEST_ID_QUARTA_CARTA        = 3;
        public const int QUEST_ID_QUEM_FICOU_NO_BREJO = 4;

        // Locais
        public const int LOCAL_ID_ESTRADA_VELHA       = 10;
        public const int LOCAL_ID_POUSO_DA_LEGUA      = 11;
        public const int LOCAL_ID_BREJO_DO_VAU        = 12;
        public const int LOCAL_ID_CAMPANARIO          = 13;

        // Feitos: o que o mundo não esquece. Vão para o save: nunca reaproveitar
        // um número. A partir de 101, são os IDs dos Achados
        public const int FEITO_ID_ARANHA              = 1;
        public const int FEITO_ID_LOBA_BRANCA         = 2;
        public const int FEITO_ID_SINEIRA             = 3;
        public const int FEITO_ID_CHEGOU_AO_POUSO     = 4;
        public const int FEITO_ID_CHEGOU_A_CAMPANARIO = 5;

        // Achados
        public const int ACHADO_ID_MENSAGEIRO         = 101;
        public const int ACHADO_ID_MARCO              = 110;
        public const int ACHADO_ID_CARAVANA           = 111;
        public const int ACHADO_ID_BAU_DA_CARAVANA    = 112;
        public const int ACHADO_ID_COVAS              = 113;
        public const int ACHADO_ID_CAPELA             = 114;
        public const int ACHADO_ID_ACUDE              = 115;
        public const int ACHADO_ID_DALVA              = 120;
        public const int ACHADO_ID_TOME               = 121;
        public const int ACHADO_ID_TRANCA             = 122;
        public const int ACHADO_ID_NILO               = 130;
        public const int ACHADO_ID_CARROCA_AFUNDADA   = 131;
        public const int ACHADO_ID_FESTA              = 140;
        public const int ACHADO_ID_POCO               = 141;
        public const int ACHADO_ID_CADERNO            = 142;
        public const int ACHADO_ID_CELEIRO            = 143;
        public const int ACHADO_ID_DIARIO_DE_IRENE    = 144;
        public const int ACHADO_ID_SINO               = 145;
        public const int ACHADO_ID_CANCELA            = 146;

        public static readonly List<Achado> Achados = new List<Achado>();
        public static Achado AchadoPorID(int id) => Achados.FirstOrDefault(x => x.ID == id);

        private static void ColoqueItensDaEstrada()
        {
            Itens.Add(new Item(ITEM_ID_PELE_DE_LOBO,     "Pele de lobo",     "Peles de lobo", 7));
            Itens.Add(new Item(ITEM_ID_GLANDULA_DE_SAPO, "Glândula de sapo", "Glândulas de sapo", 8));
            Itens.Add(new Item(ITEM_ID_RETALHO_SEM_COR,  "Retalho sem cor",  "Retalhos sem cor", 10));

            // Armaduras: proteção, ritmo, crítico e preço
            Itens.Add(new Armadura(ITEM_ID_GIBAO_DE_COURO, "Gibão de couro",  "Gibões de couro", 2, 0, 0, 90));
            Itens.Add(new Armadura(ITEM_ID_COTA_REMENDADA, "Cota remendada",  "Cotas remendadas", 5, -12, 0, 240));
            Itens.Add(new Armadura(ITEM_ID_MANTO_DA_LOBA,  "Manto da Loba",   "Mantos da Loba", 3, 0, 8));

            Itens.Add(new Arma(ITEM_ID_LANCA_DE_PESCA,    "Lança de pesca",    "Lanças de pesca", 7, 10, 0.8, 2, 3, 3) { Alcance = 1.5, Tipo = TipoDeArma.Lanca, DuasMaos = true });
            Itens.Add(new Arma(ITEM_ID_MARTELO_DAS_HORAS, "Martelo das Horas", "Martelos das Horas", 15, 21, 1.45, 4, 8, 0) { Tipo = TipoDeArma.Martelo, DuasMaos = true });

            Itens.Add(new Item(ITEM_ID_BADALO,       "Badalo do sino", "Badalos do sino") { Descricao = "Ferro frio, pesado demais para o tamanho. Alguém o arrancou do sino de Campanário." });
            Itens.Add(new Item(ITEM_ID_QUARTA_CARTA, "Quarta carta",   "Quartas cartas")  { Descricao = "De Irene, sineira de Campanário, ao povoado além da mata. Nunca foi entregue." });
        }

        private static void ColoqueMonstrosDaEstrada()
        {
            var sapo = MonstroPorID(MONSTRO_ID_SAPO_CUSPIDOR);
            sapo.IgnoraArmadura = true;
            sapo.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_GLANDULA_DE_SAPO), 60, true));

            var lobo = new Monstro(MONSTRO_ID_LOBO, "Lobo magro", 8, 12, 2.4, 15, 7, 40, 40);
            lobo.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PELE_DE_LOBO), 60, true));

            var loba = new Monstro(MONSTRO_ID_LOBA_BRANCA, "Loba Branca", 15, 21, 2.2, 110, 70, 280, 280) { FeitoDaDerrota = FEITO_ID_LOBA_BRANCA, Resistente = true };
            loba.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_MANTO_DA_LOBA), 100, false));
            loba.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PELE_DE_LOBO), 100, true));

            var oco = new Monstro(MONSTRO_ID_OCO, "Oco", 16, 22, 3.0, 30, 12, 85, 85);
            oco.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_RETALHO_SEM_COR), 60, true));

            var eco = new Monstro(MONSTRO_ID_ECO, "Eco", 7, 10, 3.2, 22, 10, 34, 34) { IgnoraArmadura = true, Natureza = Natureza.Magico };
            eco.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_RETALHO_SEM_COR), 60, true));

            var sineira = new Monstro(MONSTRO_ID_SINEIRA, "Sineira", 22, 30, 2.8, 200, 100, 520, 520) { FeitoDaDerrota = FEITO_ID_SINEIRA, Unico = true, Resistente = true, NaturezaDeLonge = Natureza.Magico };
            sineira.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_BADALO), 100, true));

            Monstros.AddRange(new[] { lobo, loba, oco, eco, sineira });
        }

        private static void ColoqueQuestsDaEstrada()
        {
            var carta = new Quest(QUEST_ID_QUARTA_CARTA, "A quarta carta",
                "Uma carta de nove anos atrás pedia ajuda ao seu povoado. Siga a Estrada Velha até Campanário e descubra por que o sino se calou.", 250, 120)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_MARTELO_DAS_HORAS),
                ConcluiSozinha = true,
            };
            carta.Feitos.Add(new QuestFeito(FEITO_ID_CHEGOU_AO_POUSO, "Seguir a Estrada Velha para o leste"));
            carta.Feitos.Add(new QuestFeito(FEITO_ID_CHEGOU_A_CAMPANARIO, "Chegar a Campanário"));
            carta.Feitos.Add(new QuestFeito(FEITO_ID_SINEIRA, "Achar o que falta ao sino"));
            carta.Feitos.Add(new QuestFeito(ACHADO_ID_SINO, "Fazer o sino soar"));
            Quests.Add(carta);

            var brejo = new Quest(QUEST_ID_QUEM_FICOU_NO_BREJO, "Quem ficou no brejo",
                "Nilo, neto de Dalva, foi pescar no Brejo do Vau, ao sul da Estrada Velha, e não voltou. Encontre-o e avise a avó, no Pouso da Légua.", 110, 40)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_LANCA_DE_PESCA),
            };
            brejo.Feitos.Add(new QuestFeito(ACHADO_ID_NILO, "Encontrar Nilo no Brejo do Vau"));
            Quests.Add(brejo);
        }

        private static void ColoqueLocaisDaEstrada()
        {
            var estrada = new Local(LOCAL_ID_ESTRADA_VELHA, "Estrada Velha", "Pedras gastas por rodas que não passam mais.", null, null, null) { RepovoaNoDescanso = true };
            estrada.Povoa("carcaça", (MONSTRO_ID_LOBO, 2));
            estrada.Povoa("campo", (MONSTRO_ID_COBRA, 5), (MONSTRO_ID_RATO, 3));
            estrada.Povoa("caravana", (MONSTRO_ID_LOBO, 5), (MONSTRO_ID_RATO, 3));
            estrada.Povoa("praga", (MONSTRO_ID_RATO, 12));
            estrada.Povoa("açude", (MONSTRO_ID_SAPO_CUSPIDOR, 2), (MONSTRO_ID_COBRA, 3));
            estrada.Povoa("capela", (MONSTRO_ID_LOBA_BRANCA, 1), (MONSTRO_ID_LOBO, 5));
            estrada.Povoa("barreira", (MONSTRO_ID_LOBO, 5), (MONSTRO_ID_SAPO_CUSPIDOR, 2));

            var pouso = new Local(LOCAL_ID_POUSO_DA_LEGUA, "Pouso da Légua", "Um telhado, um fogo e duas pessoas.", null, QuestPorID(QUEST_ID_QUEM_FICOU_NO_BREJO), null)
            {
                TemDescanso = true,
                TemCama = true,
                PodeSerRefugio = true,
                FeitoDaChegada = FEITO_ID_CHEGOU_AO_POUSO,
                Loja = new Loja("Tomé, ferreiro", new List<Item> { ItemPorID(ITEM_ID_GIBAO_DE_COURO), ItemPorID(ITEM_ID_COTA_REMENDADA), ItemPorID(ITEM_ID_MANTO_DO_PEREGRINO), ItemPorID(ITEM_ID_BROQUEL), ItemPorID(ITEM_ID_ARCO_DE_CACA), ItemPorID(ITEM_ID_CAJADO_FERRADO), ItemPorID(ITEM_ID_POCAO_DE_CURA), ItemPorID(ITEM_ID_POCAO_DE_MANA) }, true, false),
            };

            var brejo = new Local(LOCAL_ID_BREJO_DO_VAU, "Brejo do Vau", "A água subiu sobre a estrada do sul.", null, null, null) { RepovoaNoDescanso = true };
            brejo.Povoa("entrada", (MONSTRO_ID_COBRA, 4), (MONSTRO_ID_SAPO_CUSPIDOR, 1));
            brejo.Povoa("juncal", (MONSTRO_ID_COBRA, 5), (MONSTRO_ID_SAPO_CUSPIDOR, 2));
            brejo.Povoa("carroça", (MONSTRO_ID_SAPO_CUSPIDOR, 4), (MONSTRO_ID_RATO, 4));
            brejo.Povoa("ilha", (MONSTRO_ID_SAPO_CUSPIDOR, 3), (MONSTRO_ID_COBRA, 6));

            var campanario = new Local(LOCAL_ID_CAMPANARIO, "Campanário", "Uma vila inteira, e nenhum som.", null, null, null)
            {
                RepovoaNoDescanso = true,
                FeitoDaChegada = FEITO_ID_CHEGOU_A_CAMPANARIO,
            };
            campanario.Povoa("rua", (MONSTRO_ID_OCO, 2));
            campanario.Povoa("casas", (MONSTRO_ID_OCO, 3), (MONSTRO_ID_ECO, 1));
            campanario.Povoa("festa", (MONSTRO_ID_OCO, 5), (MONSTRO_ID_ECO, 2));
            campanario.Povoa("celeiro", (MONSTRO_ID_OCO, 3), (MONSTRO_ID_ECO, 4));
            campanario.Povoa("cancela", (MONSTRO_ID_OCO, 4), (MONSTRO_ID_ECO, 1));
            campanario.Povoa("torre", (MONSTRO_ID_SINEIRA, 1), (MONSTRO_ID_OCO, 2), (MONSTRO_ID_ECO, 1));

            var floresta = LocalPorID(LOCAL_ID_CAMPO_DAS_ARANHAS);
            var posto = LocalPorID(LOCAL_ID_POSTO_DE_GUARDA);
            floresta.LocalParaLeste = estrada;
            estrada.LocalParaOeste  = floresta;
            estrada.LocalParaLeste  = pouso;
            estrada.LocalParaSul    = brejo;
            brejo.LocalParaNorte    = estrada;
            pouso.LocalParaOeste    = estrada;
            pouso.LocalParaLeste    = campanario;
            campanario.LocalParaOeste = pouso;
            // O atalho: a trilha da patrulha contorna a mata
            posto.LocalParaNorte    = pouso;
            pouso.LocalParaNorte    = posto;

            floresta.Passagens.Add(new Passagem(estrada, FEITO_ID_ARANHA, "A teia fecha a trilha do leste. Enquanto a Aranha viver, ninguém passa."));
            posto.Passagens.Add(new Passagem(pouso, ACHADO_ID_TRANCA, "A portinhola está trancada pelo outro lado."));
            pouso.Passagens.Add(new Passagem(posto, ACHADO_ID_TRANCA, "Uma tranca pesada fecha a trilha da patrulha. Ela fica deste lado."));

            Locais.AddRange(new[] { estrada, pouso, brejo, campanario });
        }

        private static void ColoqueAchados()
        {
            // ---- Floresta ----
            Achados.Add(new Achado(ACHADO_ID_MENSAGEIRO, LOCAL_ID_CAMPO_DAS_ARANHAS, "A bolsa do mensageiro",
                "Com a Aranha caída, um casulo se abriu. Dentro há um uniforme de mensageiro, vazio, e uma bolsa. O lacre da carta está inteiro.\n\n" +
                "\"Ao povoado além da mata. Esta é a quarta carta. O sino de Campanário parou de soar. Não quebrou: puxamos a corda, ele balança, e não soa. Os pássaros já foram embora. " +
                "O seu povoado não está em mapa nenhum, só na memória da minha avó. Se ainda houver alguém aí, responda. Irene, sineira.\"\n\n" +
                "A data é de nove anos atrás.")
            {
                FeitoExigido = FEITO_ID_ARANHA,
                Quest = QuestPorID(QUEST_ID_QUARTA_CARTA),
            }.Com(ITEM_ID_QUARTA_CARTA));

            // ---- Estrada Velha ----
            Achados.Add(new Achado(ACHADO_ID_MARCO, LOCAL_ID_ESTRADA_VELHA, "O marco da légua",
                "Uma pedra alta com um círculo entalhado. Parece o desenho do chão da Cabana dos Alquimistas, mas neste falta um pedaço: o círculo não se fecha.\n\n" +
                "Do lado do povoado, a grama em volta da pedra é verde. Do outro, não.") { Experiencia = 20 });
            Achados.Add(new Achado(ACHADO_ID_CARAVANA, LOCAL_ID_ESTRADA_VELHA, "O livro da caravana",
                "\"Dia 11. Os bois pararam. Não empacaram: pararam de ouvir. Gritamos, estalamos o chicote, e nada.\n\n" +
                "Dia 12. O velho Anselmo jura que gritou por nós a noite inteira. Dormíamos a dez passos dele.\n\n" +
                "Dia 13. Vamos a pé. Quem levar o sino pequeno vai na frente, para os outros seguirem o som.\"\n\n" +
                "Na carroça ficou só o gancho em que o sino pequeno pendia.") { Experiencia = 20 });
            Achados.Add(new Achado(ACHADO_ID_BAU_DA_CARAVANA, LOCAL_ID_ESTRADA_VELHA, "O baú da caravana",
                "Tecidos mofados e, embrulhado neles, o que alguém pretendia voltar para buscar.")
            {
                Ouro = 45,
                EncontroExigido = "caravana",
                Aviso = "Não com os lobos tão perto.",
            }.Com(ITEM_ID_POCAO_DE_CURA, 2));
            Achados.Add(new Achado(ACHADO_ID_COVAS, LOCAL_ID_ESTRADA_VELHA, "Três covas",
                "Duas covas têm nome. A terceira está aberta, vazia, com a pá ainda fincada ao lado.\n\nQuem cavava parou no meio de um golpe. Junto da pá, uma sacola arrumada para a viagem.")
            { Ouro = 15, Experiencia = 20 }.Com(ITEM_ID_POCAO_DE_CURA));
            Achados.Add(new Achado(ACHADO_ID_CAPELA, LOCAL_ID_ESTRADA_VELHA, "A capela sem teto",
                "Na parede, uma lista de nomes riscados um a um. O último, sem risco, é o de quem escrevia.\n\n" +
                "Abaixo: \"Não foi fogo, nem peste, nem guerra. Foi como quando alguém sai do quarto. Se a cidade ainda tem gente, eles sabem.\"\n\nSob o altar há uma caixa de esmolas, cheia.")
            {
                Ouro = 90,
                Experiencia = 40,
                EncontroExigido = "capela",
                Aviso = "A matilha está entre você e o altar.",
            });
            Achados.Add(new Achado(ACHADO_ID_ACUDE, LOCAL_ID_ESTRADA_VELHA, "A sacola do açude",
                "Uma vara de pesca, um par de botas secas e um bilhete: \"Vó, desci para o brejo. Os sapos daqui já não prestam. Volto antes do escuro. N.\"")
            { Ouro = 20, Experiencia = 15 }.Com(ITEM_ID_POCAO_DE_CURA));

            // ---- Pouso da Légua ----
            Achados.Add(new Achado(ACHADO_ID_DALVA, LOCAL_ID_POUSO_DA_LEGUA, "Dalva",
                "\"Fale de frente, que eu leio a boca. Nasci surda.\n\n" +
                "Eu morava em Campanário. Era dia de festa, eu varria a cozinha. Não percebi nada: para mim o mundo sempre foi quieto. " +
                "Quando levantei os olhos, a vassoura era a única coisa que se mexia na vila.\n\n" +
                "A mesa estava posta. As cadeiras, puxadas. As roupas ficaram. As pessoas, não.\"") { Experiencia = 15 });
            Achados.Add(new Achado(ACHADO_ID_TOME, LOCAL_ID_POUSO_DA_LEGUA, "Tomé",
                "\"Eu tinha ido buscar carvão. Voltei e a vila estava assim. Aquelas coisas andam de roupa, mas não tem ninguém dentro. Batem devagar e batem em volta de si: afaste-se quando erguerem os braços, e volte quando baixarem.\n\n" +
                "Do seu povoado? Engraçado. Passei a vida nesta estrada e nunca me falaram dele.\"") { Experiencia = 15 });
            Achados.Add(new Achado(ACHADO_ID_TRANCA, LOCAL_ID_POUSO_DA_LEGUA, "A trilha da patrulha",
                "A tranca cede. A trilha contorna a mata e sai na portinhola norte do Posto de Guarda: o caminho de casa ficou curto.\n\n" +
                "A madeira está gasta do lado de cá. Alguém vigiou esta porta por muito tempo, para que ela não se abrisse.") { Experiencia = 20 });

            // ---- Brejo do Vau ----
            Achados.Add(new Achado(ACHADO_ID_NILO, LOCAL_ID_BREJO_DO_VAU, "Nilo",
                "\"Eles não me deixavam descer! Três dias em cima deste barco.\n\n" +
                "De noite, daqui, dá para ver uma luz muito longe, para o lado da cidade. Pisca. Minha avó diz que é estrela. Estrela não pisca igual, igual, igual.\n\n" +
                "Eu sei o caminho de volta. Diga a ela que estou indo!\"")
            {
                Experiencia = 40,
                EncontroExigido = "ilha",
                Aviso = "\"Cuidado! Tire essas coisas de perto do barco primeiro!\"",
            });
            Achados.Add(new Achado(ACHADO_ID_CARROCA_AFUNDADA, LOCAL_ID_BREJO_DO_VAU, "A carroça afundada",
                "A carga era de espelhos, dezenas deles, todos virados para baixo com cuidado. O cofre do cocheiro ainda está sob o banco.")
            {
                Ouro = 70,
                Experiencia = 20,
                EncontroExigido = "carroça",
                Aviso = "Os sapos vigiam a carroça.",
            }.Com(ITEM_ID_POCAO_DE_CURA, 2));

            // ---- Campanário ----
            Achados.Add(new Achado(ACHADO_ID_FESTA, LOCAL_ID_CAMPANARIO, "A mesa da festa",
                "Pão, sopa, vinho servido. Nove anos, e o pão está macio. A sopa não está quente nem fria.\n\nHá um lugar a mais, com um cartão: \"Para quem vier do povoado\".") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_POCO, LOCAL_ID_CAMPANARIO, "O poço",
                "Você deixa cair uma pedra. Espera.\n\nEspera mais um pouco.")
            { Experiencia = 10, TextoDepois = "Você não joga outra pedra." });
            Achados.Add(new Achado(ACHADO_ID_CADERNO, LOCAL_ID_CAMPANARIO, "Um caderno de criança",
                "Um desenho por página: a torre, a festa, um cachorro. Nos últimos, as pessoas estão sem boca.\n\nNo canto da última folha: \"a mamãe falou mas eu não escutei. todo mundo ri igual\".") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_CELEIRO, LOCAL_ID_CAMPANARIO, "O cofre do celeiro",
                "O dízimo da colheita, contado e recontado. O recibo é da Cidade: \"Recebido. Não enviem mais mensageiros.\"")
            {
                Ouro = 110,
                Experiencia = 30,
                EncontroExigido = "celeiro",
                Aviso = "Eles ainda guardam o celeiro.",
            }.Com(ITEM_ID_POCAO_DE_CURA, 2));
            Achados.Add(new Achado(ACHADO_ID_DIARIO_DE_IRENE, LOCAL_ID_CAMPANARIO, "O diário de Irene",
                "\"Entendi tarde. O sino não se calou: está sendo ouvido por outra coisa. A cada badalada, um pouco mais do som não volta.\n\n" +
                "Tirei o badalo. Se eu não puder tocar, talvez ela perca o caminho até aqui. Vou levá-lo comigo e não largo. Não largo.\"\n\nA letra vai ficando reta, até ser só uma linha.") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_SINO, LOCAL_ID_CAMPANARIO, "O sino de Campanário",
                "Você prende o badalo e puxa a corda.\n\nO som sai inteiro, como se tivesse esperado nove anos na garganta do bronze. Os vazios param. As roupas caem no chão, só roupas.\n\n" +
                "Um cachorro late em algum lugar. O vento volta.\n\nE então, muito longe, para o lado da Cidade, outro sino responde.")
            {
                Quest = QuestPorID(QUEST_ID_QUARTA_CARTA),
                ItemExigido = ItemPorID(ITEM_ID_BADALO),
                Aviso = "A corda desce até a mão. O sino balança, enorme, e não faz som nenhum. Falta-lhe o badalo.",
                TextoDepois = "O bronze ainda está morno. Você pensa em tocar outra vez, e lembra que alguém ouviu.",
                DesfazMonstros = true,
            });
            Achados.Add(new Achado(ACHADO_ID_CANCELA, LOCAL_ID_CAMPANARIO, "A estrada para a Cidade",
                "A cancela caiu para fora, como se tivesse sido empurrada daqui.\n\nAdiante a estrada desce para um vale coberto de névoa. No fundo dele, uma luz acende e apaga, sempre no mesmo ritmo.\n\n" +
                "Agora você sabe que há alguém lá.")
            { Experiencia = 25, TextoDepois = "A estrada desce para o vale. No fundo dele, a luz continua: acende, apaga, espera." });
        }
    }
}
