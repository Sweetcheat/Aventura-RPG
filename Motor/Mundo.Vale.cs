using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  O fim do Ato I: de Campanário ao primeiro olhar sobre a Cidade. A Ladeira da
        Névoa, o Farol da Baixada, a Ribeira dos Espelhos, a Ponte dos Nove Arcos e o
        Alto da Vigia. Só dados, como em Mundo.Estrada.cs. */
    public static partial class Mundo
    {
        // Itens
        public const int ITEM_ID_POCAO_FORTE          = 22;
        public const int ITEM_ID_PO_DE_ASA            = 23;
        public const int ITEM_ID_CACO_DE_ESPELHO      = 24;
        public const int ITEM_ID_FIVELA_DE_GUARDA     = 25;
        public const int ITEM_ID_ESPADA_DA_PATRULHA   = 26;
        public const int ITEM_ID_MACA_DA_GUARDA       = 27;
        public const int ITEM_ID_PUNHAL_DE_VIDRO      = 28;
        public const int ITEM_ID_PIQUE_DA_PONTE       = 29;
        public const int ITEM_ID_BRIGANDINA           = 30;
        public const int ITEM_ID_CASACO_DE_ASAS       = 31;
        public const int ITEM_ID_ANEL_DE_FERRO        = 32;
        public const int ITEM_ID_ANEL_DE_JUNCO        = 33;
        public const int ITEM_ID_ANEL_DE_RAIZ         = 34;
        public const int ITEM_ID_ALIANCA_DA_CARAVANA  = 35;
        public const int ITEM_ID_AMULETO_DE_ASA       = 36;
        public const int ITEM_ID_ESPELHO_DE_DALVA     = 37;
        public const int ITEM_ID_LENTE_DO_FAROL       = 38;
        public const int ITEM_ID_RECADO_DE_LUZ        = 39;

        // Monstros
        public const int MONSTRO_ID_TRACA             = 10;
        public const int MONSTRO_ID_VIGIA             = 11;
        public const int MONSTRO_ID_REFLEXO           = 12;
        public const int MONSTRO_ID_ACENDEDOR         = 13;
        public const int MONSTRO_ID_ALFERES           = 14;

        // Quests
        public const int QUEST_ID_LUZ_DO_VALE         = 5;
        public const int QUEST_ID_SINO_PEQUENO        = 6;
        public const int QUEST_ID_RECADO              = 7;

        // Locais
        public const int LOCAL_ID_LADEIRA             = 14;
        public const int LOCAL_ID_FAROL               = 15;
        public const int LOCAL_ID_RIBEIRA             = 16;
        public const int LOCAL_ID_PONTE_DOS_ARCOS     = 17;
        public const int LOCAL_ID_ALTO_DA_VIGIA       = 18;

        // Feitos
        public const int FEITO_ID_CHEGOU_AO_FAROL     = 6;
        public const int FEITO_ID_ALFERES             = 7;

        // Achados
        public const int ACHADO_ID_DALVA_LE           = 123;
        public const int ACHADO_ID_CORDA              = 150;
        public const int ACHADO_ID_ACAMPAMENTO        = 151;
        public const int ACHADO_ID_PEDREIRA           = 152;
        public const int ACHADO_ID_PEDAGIO            = 153;
        public const int ACHADO_ID_ERMIDA             = 154;
        public const int ACHADO_ID_QUITERIA           = 160;
        public const int ACHADO_ID_ANSELMO            = 161;
        public const int ACHADO_ID_ISMENIA            = 162;
        public const int ACHADO_ID_COMPORTA           = 163;
        public const int ACHADO_ID_LIVRO_DO_FAROL     = 164;
        public const int ACHADO_ID_RECADO             = 165;
        public const int ACHADO_ID_OFICINA            = 170;
        public const int ACHADO_ID_ESPELHO_COBERTO    = 171;
        public const int ACHADO_ID_TEO                = 172;
        public const int ACHADO_ID_MOINHO             = 173;
        public const int ACHADO_ID_COFRE_DO_VIDREIRO  = 174;
        public const int ACHADO_ID_REGISTRO           = 180;
        public const int ACHADO_ID_ORDENS             = 181;
        public const int ACHADO_ID_ARSENAL            = 182;
        public const int ACHADO_ID_ESPELHO_DA_PONTE   = 183;
        public const int ACHADO_ID_CIDADE             = 190;
        public const int ACHADO_ID_BANCO_DO_ALTO      = 191;

        private static void ColoqueItensDoVale()
        {
            Itens.Add(new PocaoCura(ITEM_ID_POCAO_FORTE, "Poção encorpada", "Poções encorpadas", 45, 40) { Folego = 1 });
            Itens.Add(new Item(ITEM_ID_PO_DE_ASA,        "Pó de asa",        "Pós de asa", 8));
            Itens.Add(new Item(ITEM_ID_CACO_DE_ESPELHO,  "Caco de espelho",  "Cacos de espelho", 13));
            Itens.Add(new Item(ITEM_ID_FIVELA_DE_GUARDA, "Fivela de guarda", "Fivelas de guarda", 14));

            // Uma arma melhor para cada jeito de lutar que já se conhece; o Martelo das
            // Horas continua o mais pesado de todos
            Itens.Add(new Arma(ITEM_ID_ESPADA_DA_PATRULHA, "Espada da Patrulha", "Espadas da Patrulha", 6, 10, 0.6, 2, 3, 3, 0, 320)
                { Tipo = TipoDeArma.Espada, NivelExigido = 8, ForcaExigida = 9, AgilidadeExigida = 9 });
            Itens.Add(new Arma(ITEM_ID_MACA_DA_GUARDA, "Maça da Guarda", "Maças da Guarda", 12, 17, 1.1, 3, 7, 0)
                { Tipo = TipoDeArma.Porrete, NivelExigido = 8, ForcaExigida = 14 });
            Itens.Add(new Arma(ITEM_ID_PUNHAL_DE_VIDRO, "Punhal de vidro", "Punhais de vidro", 5, 8, 0.42, 1, 0, 3, 14)
                { Tipo = TipoDeArma.Faca, NivelExigido = 8, AgilidadeExigida = 14 });
            Itens.Add(new Arma(ITEM_ID_PIQUE_DA_PONTE, "Pique da Ponte", "Piques da Ponte", 10, 14, 0.85, 2, 4, 3)
                { Alcance = 1.6, Tipo = TipoDeArma.Lanca, DuasMaos = true, NivelExigido = 9, ForcaExigida = 11, AgilidadeExigida = 8 });

            Itens.Add(new Armadura(ITEM_ID_BRIGANDINA, "Brigandina da Guarda", "Brigandinas da Guarda", 7, -8)
                { NivelExigido = 8, VigorExigido = 10 });
            Itens.Add(new Armadura(ITEM_ID_CASACO_DE_ASAS, "Casaco de asas", "Casacos de asas", 3, 8, 3, 300)
                { NivelExigido = 8, AgilidadeExigida = 12 });

            // Joias: um anel e um amuleto de cada vez. Cada uma dá uma coisa só, e se entende
            // de relance
            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_FERRO, "Anel de ferro", "Anéis de ferro", 0, 0, 0, 130) { Slot = Slot.Anel, Forca = 3 });
            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_JUNCO, "Anel de junco", "Anéis de junco", 0, 0, 0, 130) { Slot = Slot.Anel, Agilidade = 3 });
            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_RAIZ,  "Anel de raiz",  "Anéis de raiz", 0)              { Slot = Slot.Anel, Vigor = 4 });
            Itens.Add(new Armadura(ITEM_ID_ALIANCA_DA_CARAVANA, "Aliança da caravana", "Alianças da caravana", 0)
                { Slot = Slot.Anel, Vida = 10, Cura = 30, Descricao = "Eram sete iguais. Anselmo guardava a de quem ainda não tinha com quem usar." });
            Itens.Add(new Armadura(ITEM_ID_AMULETO_DE_ASA, "Amuleto de asa", "Amuletos de asa", 0, 0, 6, 150) { Slot = Slot.Amuleto });
            Itens.Add(new Armadura(ITEM_ID_ESPELHO_DE_DALVA, "Espelho de Dalva", "Espelhos de Dalva", 0, 8, 0)
                { Slot = Slot.Amuleto, Descricao = "Do tamanho de uma moeda. Duas meninas aprenderam a conversar com ele, de uma janela a outra." });
            Itens.Add(new Armadura(ITEM_ID_LENTE_DO_FAROL, "Lente do farol", "Lentes do farol", 0)
                { Slot = Slot.Amuleto, Forca = 2, Agilidade = 2, Vigor = 2, Inteligencia = 2, Descricao = "Um pedaço da primeira lente, a que Quitéria quebrou. Ainda junta a luz num ponto só." });

            Itens.Add(new Item(ITEM_ID_RECADO_DE_LUZ, "Recado de luz", "Recados de luz")
                { Descricao = "Uma tira de papel com riscos curtos e compridos. Não é escrita: é luz, anotada. Para Dalva, no Pouso da Légua." });
        }

        private static void ColoqueMonstrosDoVale()
        {
            var traca = new Monstro(MONSTRO_ID_TRACA, "Traça-da-luz", 9, 12, 2.2, 18, 8, 32, 32);
            traca.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PO_DE_ASA), 60, true));

            var vigia = new Monstro(MONSTRO_ID_VIGIA, "Vigia oco", 19, 26, 2.6, 38, 15, 90, 90);
            vigia.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_FIVELA_DE_GUARDA), 60, true));

            var reflexo = new Monstro(MONSTRO_ID_REFLEXO, "Reflexo", 14, 19, 3.2, 36, 14, 62, 62) { IgnoraArmadura = true, Natureza = Natureza.Magico };
            reflexo.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_CACO_DE_ESPELHO), 60, true));

            var acendedor = new Monstro(MONSTRO_ID_ACENDEDOR, "Acendedor", 9, 12, 3.4, 34, 16, 56, 56) { IgnoraArmadura = true, Natureza = Natureza.Magico, Socorro = 35 };
            acendedor.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_CACO_DE_ESPELHO), 60, true));

            var alferes = new Monstro(MONSTRO_ID_ALFERES, "Alferes da Ponte", 26, 34, 2.7, 300, 150, 640, 640) { FeitoDaDerrota = FEITO_ID_ALFERES, Unico = true, Resistente = true };
            alferes.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PIQUE_DA_PONTE), 100, false));
            alferes.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_FIVELA_DE_GUARDA), 100, true));

            Monstros.AddRange(new[] { traca, vigia, reflexo, acendedor, alferes });
        }

        private static void ColoqueQuestsDoVale()
        {
            var luz = new Quest(QUEST_ID_LUZ_DO_VALE, "A luz no fundo do vale",
                "Outro sino respondeu ao de Campanário, e no fundo do vale uma luz continua a piscar. Alguém a acende. Desça e descubra para quem.", 350, 150)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_LENTE_DO_FAROL),
                ConcluiSozinha = true,
            };
            luz.Feitos.Add(new QuestFeito(FEITO_ID_CHEGOU_AO_FAROL, "Descer a Ladeira até a luz"));
            luz.Feitos.Add(new QuestFeito(ACHADO_ID_TEO, "Achar Téo e virar o espelho da Ribeira"));
            luz.Feitos.Add(new QuestFeito(ACHADO_ID_ESPELHO_DA_PONTE, "Virar o espelho da Ponte dos Nove Arcos"));
            luz.Feitos.Add(new QuestFeito(ACHADO_ID_CIDADE, "Descobrir o último espelho, no Alto da Vigia"));
            Quests.Add(luz);

            var sino = new Quest(QUEST_ID_SINO_PEQUENO, "Quem levou o sino pequeno",
                "Sete pessoas da caravana desceram o vale a pé, atrás de um sino pequeno. Anselmo ficou para trás e nunca soube delas. Siga os sinais e conte a ele, no Farol da Baixada.", 200, 90)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_ALIANCA_DA_CARAVANA),
                Depois = (ACHADO_ID_ANSELMO_LE, "Anselmo já tem a carta de Lina, e sabe que ela vive. O que não sabe é o caminho que os sete fizeram sem ele, atrás de um sino pequeno. Siga os sinais e conte a ele, no Farol da Baixada."),
            };
            sino.Feitos.Add(new QuestFeito(ACHADO_ID_ACAMPAMENTO, "Achar onde dormiram, na Ladeira da Névoa"));
            sino.Feitos.Add(new QuestFeito(ACHADO_ID_MOINHO, "Procurar por eles na Ribeira dos Espelhos"));
            sino.Feitos.Add(new QuestFeito(ACHADO_ID_REGISTRO, "Saber se atravessaram a Ponte"));
            Quests.Add(sino);

            var recado = new Quest(QUEST_ID_RECADO, "Um recado que se vê",
                "Quitéria escreveu em luz para uma amiga de infância que nunca ouviu nada: Dalva, do Pouso da Légua. Leve o recado. A comporta do canal encurta o caminho.", 120, 60)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_ESPELHO_DE_DALVA),
                ConcluiSozinha = true,
            };
            recado.Feitos.Add(new QuestFeito(ACHADO_ID_DALVA_LE, "Mostrar o recado a Dalva, no Pouso da Légua"));
            Quests.Add(recado);
        }

        private static void ColoqueLocaisDoVale()
        {
            var ladeira = new Local(LOCAL_ID_LADEIRA, "Ladeira da Névoa", "Uma corda desce com a estrada, e a névoa com ela.", null, QuestPorID(QUEST_ID_LUZ_DO_VALE), null) { RepovoaNoDescanso = true };
            ladeira.Povoa("curva", (MONSTRO_ID_TRACA, 4));
            ladeira.Povoa("terraço", (MONSTRO_ID_VIGIA, 2), (MONSTRO_ID_TRACA, 3));
            ladeira.Povoa("acampamento", (MONSTRO_ID_LOBO, 4), (MONSTRO_ID_TRACA, 3));
            ladeira.Povoa("pedreira", (MONSTRO_ID_VIGIA, 3), (MONSTRO_ID_ECO, 2));
            ladeira.Povoa("ermida", (MONSTRO_ID_TRACA, 9));
            ladeira.Povoa("pedágio", (MONSTRO_ID_VIGIA, 3), (MONSTRO_ID_ACENDEDOR, 1));

            var farol = new Local(LOCAL_ID_FAROL, "Farol da Baixada", "Aqui se fala baixo, e com luz.", null, QuestPorID(QUEST_ID_SINO_PEQUENO), null)
            {
                TemDescanso = true,
                TemCama = true,
                PodeSerRefugio = true,
                FeitoDaChegada = FEITO_ID_CHEGOU_AO_FAROL,
                Loja = new Loja("Ismênia, ourives", new[] { ITEM_ID_POCAO_DE_CURA, ITEM_ID_POCAO_FORTE, ITEM_ID_ESPADA_DA_PATRULHA, ITEM_ID_CASACO_DE_ASAS,
                    ITEM_ID_ANEL_DE_FERRO, ITEM_ID_ANEL_DE_JUNCO, ITEM_ID_AMULETO_DE_ASA, ITEM_ID_ANEL_DE_AMBAR, ITEM_ID_POCAO_DE_MANA }.Select(ItemPorID).ToList(), true, true),
            };

            var ribeira = new Local(LOCAL_ID_RIBEIRA, "Ribeira dos Espelhos", "A vila dos vidreiros, com a água pelos joelhos.", null, null, null) { RepovoaNoDescanso = true };
            ribeira.Povoa("cais", (MONSTRO_ID_REFLEXO, 2), (MONSTRO_ID_SAPO_CUSPIDOR, 2));
            ribeira.Povoa("oficinas", (MONSTRO_ID_REFLEXO, 4));
            ribeira.Povoa("moinho", (MONSTRO_ID_SAPO_CUSPIDOR, 3), (MONSTRO_ID_TRACA, 5));
            ribeira.Povoa("largo", (MONSTRO_ID_VIGIA, 3), (MONSTRO_ID_REFLEXO, 2), (MONSTRO_ID_ACENDEDOR, 1));
            ribeira.Povoa("torre", (MONSTRO_ID_REFLEXO, 2), (MONSTRO_ID_TRACA, 4), (MONSTRO_ID_ACENDEDOR, 1));

            var ponte = new Local(LOCAL_ID_PONTE_DOS_ARCOS, "Ponte dos Nove Arcos", "As muralhas dela olham para o lado errado.", null, null, null) { RepovoaNoDescanso = true };
            ponte.Povoa("cabeceira", (MONSTRO_ID_VIGIA, 4));
            ponte.Povoa("fila", (MONSTRO_ID_VIGIA, 5), (MONSTRO_ID_ACENDEDOR, 1));
            ponte.Povoa("vão", (MONSTRO_ID_TRACA, 8), (MONSTRO_ID_REFLEXO, 2));
            ponte.Povoa("guarita", (MONSTRO_ID_VIGIA, 3), (MONSTRO_ID_ACENDEDOR, 2), (MONSTRO_ID_REFLEXO, 2));
            ponte.Povoa("portão", (MONSTRO_ID_ALFERES, 1), (MONSTRO_ID_VIGIA, 2), (MONSTRO_ID_ACENDEDOR, 1));

            var alto = new Local(LOCAL_ID_ALTO_DA_VIGIA, "Alto da Vigia", "O fim da estrada. Daqui se vê.", null, null, null);

            var campanario = LocalPorID(LOCAL_ID_CAMPANARIO);
            var pouso = LocalPorID(LOCAL_ID_POUSO_DA_LEGUA);
            campanario.LocalParaLeste = ladeira;
            ladeira.LocalParaOeste = campanario;
            ladeira.LocalParaLeste = farol;
            farol.LocalParaOeste = ladeira;
            farol.LocalParaLeste = ribeira;
            ribeira.LocalParaOeste = farol;
            ribeira.LocalParaLeste = ponte;
            ponte.LocalParaOeste = ribeira;
            ponte.LocalParaLeste = alto;
            alto.LocalParaOeste = ponte;
            // O atalho: o canal liga os dois refúgios
            farol.LocalParaSul = pouso;
            pouso.LocalParaSul = farol;

            // Nenhuma pede um nível: a história abre as três primeiras portas
            campanario.Passagens.Add(new Passagem(ladeira, ACHADO_ID_SINO, "A névoa fecha a estrada. Você dá dez passos e está de novo na cancela: sem som nenhum, nada diz para que lado fica o vale.") { PelaHistoria = true });
            ribeira.Passagens.Add(new Passagem(ponte, ACHADO_ID_TEO, "A água cobre a estrada do leste. Do alto da torre alguém agita os braços, e a voz não chega até aqui.") { PelaHistoria = true });
            ponte.Passagens.Add(new Passagem(alto, FEITO_ID_ALFERES, "O portão está fechado, e o Alferes tem a chave. Ele ainda cumpre a última ordem que recebeu."));
            farol.Passagens.Add(new Passagem(pouso, ACHADO_ID_COMPORTA, "Sem água no canal, o bote não sai do lugar. A comporta fica deste lado."));
            pouso.Passagens.Add(new Passagem(farol, ACHADO_ID_COMPORTA, "O canal está seco, e o bote, deitado na lama. A água vem do vale: é de lá que a comporta se abre."));

            Locais.AddRange(new[] { ladeira, farol, ribeira, ponte, alto });
        }

        private static void ColoqueAchadosDoVale()
        {
            // ---- Ladeira da Névoa ----
            Achados.Add(new Achado(ACHADO_ID_CORDA, LOCAL_ID_LADEIRA, "A corda da descida",
                "Uma corda desce a ladeira de poste em poste, na altura da mão. A cada dez passos pende um sininho, e cada sininho tem o badalo enrolado em pano.\n\n" +
                "Quem a esticou queria guiar gente pela névoa, e não queria que ninguém ouvisse.") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_ACAMPAMENTO, LOCAL_ID_LADEIRA, "Um fogo de sete lugares",
                "Sete pedras em volta de uma fogueira velha, e uma oitava, um pouco afastada, com um prato virado em cima.\n\n" +
                "Num toco, a canivete: \"Anselmo não veio. Deixamos o lugar dele. Seguimos o sino pequeno até a água.\"") { Experiencia = 40 }.Com(ITEM_ID_POCAO_DE_CURA));
            Achados.Add(new Achado(ACHADO_ID_PEDREIRA, LOCAL_ID_LADEIRA, "O caixote da pedreira",
                "Ferramentas, e uma arma que não é de pedreiro. A nota de entrega diz: \"Para a guarda da ponte. Pedem mais pedra. Não disseram para fechar o quê.\"")
            {
                Ouro = 60,
                EncontroExigido = "pedreira",
                Aviso = "Os vigias ainda rondam o corte da pedra.",
            }.Com(ITEM_ID_MACA_DA_GUARDA));
            Achados.Add(new Achado(ACHADO_ID_PEDAGIO, LOCAL_ID_LADEIRA, "O caderno do pedágio",
                "\"Segunda: entram 41, saem 38. Terça: entram 40, saem 44.\nQuarta: saem 212. Não trazem bagagem. Um deles pagou com a aliança e não quis o troco.\n" +
                "Quinta: não sai ninguém. Mandaram dizer que a Cidade está fechada para obras.\nSexta: o portão da ponte está fechado, sim. Mas por que as trancas estão do lado de cá?\"") { Ouro = 50, Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_ERMIDA, LOCAL_ID_LADEIRA, "A ermida das traças",
                "Milhares de asas forram as paredes, todas viradas para o fundo do vale. Quando a luz pisca, elas piscam.\n\n" +
                "No altar há oferendas: pão que virou pó, uma vela nunca acesa, um anel de raiz trançada.")
            {
                Experiencia = 35,
                EncontroExigido = "ermida",
                Aviso = "O ar está cheio de asas. Não dá para chegar ao altar assim.",
            }.Com(ITEM_ID_ANEL_DE_RAIZ));

            // ---- Farol da Baixada ----
            Achados.Add(new Achado(ACHADO_ID_QUITERIA, LOCAL_ID_FAROL, "Quitéria, faroleira",
                "\"Fale baixo. Aqui a voz gasta. Foi você que tocou o sino? Então foi por sua causa que choveu ontem. Fazia anos.\n\n" +
                "Minha luz diz uma coisa só: 'estou aqui'. Três vezes, e espera. Ia de espelho em espelho, pela Ribeira e pela Ponte, até o Alto da Vigia, e de lá se via da Cidade. " +
                "Agora ela para na curva do vale. Os espelhos foram virados.\n\n" +
                "Meu aprendiz foi desvirar o da Ribeira. Téo. Já devia ter voltado.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_ANSELMO, LOCAL_ID_FAROL, "Anselmo, da caravana",
                "Ele fala como quem grita, e mal se ouve. \"Você leu o livro da carroça? Então sabe. Chamei a noite inteira. Dormiam a dez passos.\n\n" +
                "De manhã tinham ido, com o sino pequeno na frente. Eu gritava 'esperem', e eles olhavam em volta e não me viam. Sete. Se achar algum sinal deles, me conte. Mesmo que seja o que eu penso.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_ISMENIA, LOCAL_ID_FAROL, "Ismênia, ourives",
                "\"Eu fazia joias para quem ia à Cidade. Hoje conserto lanterna e remendo gente.\n\n" +
                "Quer saber do Silêncio? Cada um aqui tem a sua história. Quitéria acha que é um bicho com fome. Anselmo acha que é castigo. Eu acho que alguém fez uma conta e nós ficamos no resto. " +
                "Nenhum de nós sabe nada. Quer ver um anel?\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_COMPORTA, LOCAL_ID_FAROL, "A comporta do canal",
                "A roda range, cede, e a água desce pelo canal velho até levantar o bote. Rio acima, ele vai dar atrás do Pouso da Légua: os dois fogos ficaram vizinhos.") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_LIVRO_DO_FAROL, LOCAL_ID_FAROL, "O livro do farol",
                "Uma linha por noite, há nove anos. \"Estou aqui. Sem resposta.\" \"Estou aqui. Sem resposta.\"\n\n" +
                "Há uma só diferente, do primeiro inverno: \"Resposta da Cidade, curta: 'apague'. Não apaguei.\"\n\nE a de ontem, com a letra tremida: \"Ouvi um sino. Dois.\"") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_RECADO, LOCAL_ID_FAROL, "O recado de Quitéria",
                "\"Você trouxe o Téo. Então vou abusar.\n\nInventei esta fala de luz quando era menina, com um espelhinho, para conversar com a vizinha da frente. Ela é surda de nascença. " +
                "Dalva. Depois o mundo ficou como ela, e a nossa brincadeira virou a única língua que ainda funciona.\n\n" +
                "Dizem que há uma mulher no Pouso da Légua que lê os lábios. Leve isto. Se for ela, vai saber ler.\"")
            {
                FeitoExigido = ACHADO_ID_TEO,
                Quest = QuestPorID(QUEST_ID_RECADO),
                TextoDepois = "\"Curto, curto, comprido. Ela sempre errava o comprido.\"",
            }.Com(ITEM_ID_RECADO_DE_LUZ));

            // ---- Pouso da Légua, de novo ----
            Achados.Add(new Achado(ACHADO_ID_DALVA_LE, LOCAL_ID_POUSO_DA_LEGUA, "Dalva lê a luz",
                "Ela passa o dedo pelos riscos, devagar, e no comprido para.\n\n" +
                "\"Quitéria. Ela escreve igual até hoje. Nove anos piscando 'estou aqui', e eu aqui, vendo aquilo todas as noites, achando que era estrela.\"\n\n" +
                "Dalva pega um espelhinho do avental, vira-o para o fogo, e o ponto de luz corre pelo teto: curto, curto, comprido. \"Pronto. Agora leve este. Eu já sei o que ela vai dizer.\"")
            {
                FeitoExigido = ACHADO_ID_RECADO,
                ItemExigido = ItemPorID(ITEM_ID_RECADO_DE_LUZ),
                Aviso = "Dalva espera, com os olhos na sua boca. O recado não está com você.",
            });

            // ---- Ribeira dos Espelhos ----
            Achados.Add(new Achado(ACHADO_ID_OFICINA, LOCAL_ID_RIBEIRA, "A última encomenda",
                "\"Encomenda da Cidade: quatrocentos espelhos, para as muralhas. Paga adiantada.\n\nMedida de cada um: a de um rosto.\n\n" +
                "Instrução: montar voltados para dentro.\"\n\nAlguém riscou \"voltados para dentro\", escreveu \"tem certeza?\", e depois riscou também a pergunta.") { Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_ESPELHO_COBERTO, LOCAL_ID_RIBEIRA, "O espelho coberto",
                "Você ergue uma ponta do pano. É você, com a roupa certa, o cansaço certo.\n\nVocê para. Ele leva um instante a mais para parar.\n\nMexe a boca. Pelo jeito dos lábios, é o seu nome.\n\nVocê solta o pano.")
            { Experiencia = 35, TextoDepois = "O pano está no lugar. Você não se lembra de tê-lo ajeitado tão bem." });
            Achados.Add(new Achado(ACHADO_ID_TEO, LOCAL_ID_RIBEIRA, "Téo, aprendiz de faroleiro",
                "\"Cinco dias aqui em cima! Eles não sobem escada. Descobri no terceiro.\n\n" +
                "Me ajude com isto.\" O espelho da torre range e gira. Um fio de luz chega do Farol, bate nele e dobra para o leste.\n\n" +
                "\"Agora a comporta. Vou baixar a água da estrada, e você passa para a Ponte. Lá tem outro espelho. Eu volto para a mestra. Ela conta as noites, sabe? Finge que não.\"")
            {
                Experiencia = 60,
                EncontroExigido = "torre",
                Aviso = "\"Não suba ainda! Eles estão bem aí embaixo! Atrás de você! Não, do outro lado!\"",
            });
            Achados.Add(new Achado(ACHADO_ID_MOINHO, LOCAL_ID_RIBEIRA, "O sino no moinho",
                "O sino pequeno está aqui, amarrado à roda do moinho: a cada volta da água, ele balança. Alguém quis que continuasse chamando sem ninguém para segurá-lo.\n\n" +
                "Na trave, seis nomes e uma marca de mão. \"Se Anselmo passar, que ouça. Fomos pela ponte.\"")
            {
                Ouro = 40,
                Experiencia = 45,
                EncontroExigido = "moinho",
                Aviso = "Há algo na água, entre você e a roda.",
            }.Com(ITEM_ID_POCAO_FORTE));
            Achados.Add(new Achado(ACHADO_ID_COFRE_DO_VIDREIRO, LOCAL_ID_RIBEIRA, "O cofre do vidreiro",
                "Moldes, areia fina de três cores e uma lâmina que ele nunca vendeu. A luz entra nela e demora a sair.")
            {
                Ouro = 80,
                EncontroExigido = "oficinas",
                Aviso = "Nas vitrines, os reflexos se viram para você antes de você se mexer.",
            }.Com(ITEM_ID_PUNHAL_DE_VIDRO));

            // ---- Ponte dos Nove Arcos ----
            Achados.Add(new Achado(ACHADO_ID_REGISTRO, LOCAL_ID_PONTE_DOS_ARCOS, "O registro da ponte",
                "Entradas e saídas, hora a hora, até a tinta acabar. A última página:\n\n\"Sete, a pé, com fome. Um grupo de caravana. Perguntam por um oitavo e pedem que se anote o nome: Anselmo. " +
                "Deixaram entrar os sete.\"\n\nEmbaixo, noutra letra: \"Entrar pode. Avisei que não se sai. Entraram assim mesmo, porque lá dentro havia luz.\"") { Experiencia = 45 });
            Achados.Add(new Achado(ACHADO_ID_ORDENS, LOCAL_ID_PONTE_DOS_ARCOS, "As ordens do Alferes",
                "\"As ameias da ponte serão refeitas do outro lado, voltadas para a Cidade. Nada do que está lá dentro atravessa, seja quem for, chame pelo nome de quem chamar.\n\n" +
                "A troca da guarda chega em três dias.\"\n\nNa margem há riscos, um por dia. Passam de três. Passam de cem.") { Experiencia = 40 });
            Achados.Add(new Achado(ACHADO_ID_ARSENAL, LOCAL_ID_PONTE_DOS_ARCOS, "O arsenal da guarita",
                "Cabides com nomes. Quase tudo foi levado. Uma brigandina ficou, passada e engraxada, à espera de quem não veio render a guarda.")
            {
                Ouro = 90,
                EncontroExigido = "guarita",
                Aviso = "A guarita ainda está guardada.",
            }.Com(ITEM_ID_BRIGANDINA).Com(ITEM_ID_POCAO_FORTE));
            Achados.Add(new Achado(ACHADO_ID_ESPELHO_DA_PONTE, LOCAL_ID_PONTE_DOS_ARCOS, "O espelho da ponte",
                "Você empurra a moldura, e ela gira sem esforço. Alguém a manteve engraxada todos esses anos, mesmo virada para a parede.\n\n" +
                "A luz do Farol atravessa o vale, bate no vidro e sobe o morro à sua frente. Falta um.")
            {
                Experiencia = 60,
                EncontroExigido = "portão",
                Aviso = "A guarda do portão ainda está entre você e o espelho.",
            });

            // ---- Alto da Vigia ----
            Achados.Add(new Achado(ACHADO_ID_BANCO_DO_ALTO, LOCAL_ID_ALTO_DA_VIGIA, "O banco do vigia",
                "Um banco de pedra, gasto num lugar só. Quem se sentava aqui olhava para a Cidade.\n\n" +
                "Riscado no encosto: \"De longe ela parece inteira. É de perto que falta gente. Ou é o contrário. Já não sei de que lado estou olhando.\"") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_CIDADE, LOCAL_ID_ALTO_DA_VIGIA, "A Cidade",
                "O pano cai, e a luz de Quitéria dá o último salto: 'estou aqui', três vezes.\n\n" +
                "Uma janela se acende. Depois uma rua. Depois mais luzes do que há gente em todos os lugares por onde você passou. Muralhas, torres partidas, telhados sobre telhados até onde a noite deixa ver. E um sino.\n\n" +
                "Então elas se apagam, uma a uma, depressa demais para ser sono. Alguém mandou.\n\nUma ficou. Lá embaixo, sozinha: curto, curto, comprido.")
            {
                Experiencia = 100,
                FeitoExigido = ACHADO_ID_ESPELHO_DA_PONTE,
                Quest = QuestPorID(QUEST_ID_LUZ_DO_VALE),
                TextoDepois = "A Cidade está escura, menos uma janela. A sua casa inteira caberia dentro de uma daquelas torres.",
            });
        }

        // Onde um feito acontece: o achado, a chegada ou a derrota de alguém (nulo = em
        // lugar nenhum em especial)
        public static Local LocalDoFeito(int feito) => AchadoPorID(feito) is { } achado ? LocalPorID(achado.LocalID)
            : Locais.Find(l => feito != 0 && (l.FeitoDaChegada == feito || l.MonstrosVivosAqui.Any(m => m.FeitoDaDerrota == feito)));
    }
}
