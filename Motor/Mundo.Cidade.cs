using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  O começo do Ato II: a Soleira, primeiro distrito da Cidade. A rua e as praças, a
        Estalagem, o Pátio dos Ofícios, a Rua das Candeias (interditada) e a casa da
        janela que respondeu. Só dados, como em Mundo.Vale.cs.
        O que cada texto afirma, e o que só alguém diz, está em NARRATIVA.md. */
    public static partial class Mundo
    {
        // Itens
        public const int ITEM_ID_PAVIO                = 40;
        public const int ITEM_ID_CUTELO               = 41;
        public const int ITEM_ID_VARA_DA_RONDA        = 42;
        public const int ITEM_ID_SOBRETUDO            = 43;
        public const int ITEM_ID_ANEL_DE_COMPASSO     = 44;
        public const int ITEM_ID_BROCHE_DA_SOLEIRA    = 45;
        public const int ITEM_ID_VIDRO_DA_JANELA      = 46;
        public const int ITEM_ID_CARTA_DE_LINA        = 47;
        public const int ITEM_ID_LANTERNA_DE_PAPEL    = 48;

        // Monstros
        public const int MONSTRO_ID_APAGADOR          = 15;
        public const int MONSTRO_ID_MESTRE_DA_RONDA   = 16;

        // Quests
        public const int QUEST_ID_JANELA              = 8;
        public const int QUEST_ID_CARTAS_AO_FAROL     = 9;
        public const int QUEST_ID_VERSOES             = 10;
        public const int QUEST_ID_LANTERNA            = 11;

        // Locais
        public const int LOCAL_ID_SOLEIRA             = 19;
        public const int LOCAL_ID_ESTALAGEM           = 20;
        public const int LOCAL_ID_PATIO_DOS_OFICIOS   = 21;
        public const int LOCAL_ID_RUA_DAS_CANDEIAS    = 22;
        public const int LOCAL_ID_CASA_DA_JANELA      = 23;

        // Feitos
        public const int FEITO_ID_ENTROU_NA_CIDADE    = 8;
        public const int FEITO_ID_MESTRE_DA_RONDA     = 9;

        // Achados
        public const int ACHADO_ID_ANSELMO_LE         = 166;
        public const int ACHADO_ID_QUITERIA_RESPONDE  = 167;
        public const int ACHADO_ID_DESCIDA            = 192;
        public const int ACHADO_ID_BASTIANA           = 200;
        public const int ACHADO_ID_MURALHA            = 201;
        public const int ACHADO_ID_AMALIA             = 202;
        public const int ACHADO_ID_BALTAZAR           = 203;
        public const int ACHADO_ID_EULALIA            = 204;
        public const int ACHADO_ID_ZENOBIA            = 205;
        public const int ACHADO_ID_ODILA              = 206;
        public const int ACHADO_ID_ABEL               = 207;
        public const int ACHADO_ID_ABEL_ACENDE        = 208;
        public const int ACHADO_ID_EULALIA_ESCREVE    = 209;
        public const int ACHADO_ID_ESCADARIA          = 210;
        public const int ACHADO_ID_MIRANTE            = 211;
        public const int ACHADO_ID_PERPETUA           = 212;
        public const int ACHADO_ID_ZITO               = 213;
        public const int ACHADO_ID_ARMACAO_DO_SINO    = 214;
        public const int ACHADO_ID_SERAFIM            = 220;
        public const int ACHADO_ID_CORVINA            = 221;
        public const int ACHADO_ID_LIVRO_DE_HOSPEDES  = 222;
        public const int ACHADO_ID_BRITES             = 230;
        public const int ACHADO_ID_OLAVO              = 231;
        public const int ACHADO_ID_MIRELA             = 232;
        public const int ACHADO_ID_COMPORTA_DA_CIDADE = 233;
        public const int ACHADO_ID_EDITAL             = 240;
        public const int ACHADO_ID_OFICINA_DE_ABEL    = 241;
        public const int ACHADO_ID_DIARIO_DA_RUA      = 242;
        public const int ACHADO_ID_ARMARIO_DA_RONDA   = 243;
        public const int ACHADO_ID_MESA_DO_JANTAR     = 244;
        public const int ACHADO_ID_LINA               = 250;
        public const int ACHADO_ID_CADERNO_DE_LUZ     = 251;
        public const int ACHADO_ID_VIDRO              = 252;

        private static void ColoqueItensDaCidade()
        {
            Itens.Add(new Item(ITEM_ID_PAVIO, "Pavio apagado", "Pavios apagados", 16));

            // Alternativas ao que o vale deu, e não degraus acima dele: o Cutelo fere um só, e
            // mais forte; a Vara alcança mais longe que o Pique, e fere menos
            Itens.Add(new Arma(ITEM_ID_CUTELO, "Cutelo de Brites", "Cutelos de Brites", 9, 13, 0.7, 1, 3, 3, 4, 460)
                { Tipo = TipoDeArma.Espada, NivelExigido = 10, ForcaExigida = 11, AgilidadeExigida = 10 });
            Itens.Add(new Arma(ITEM_ID_VARA_DA_RONDA, "Vara da Ronda", "Varas da Ronda", 8, 11, 0.8, 2, 3, 4)
                { Alcance = 1.85, Tipo = TipoDeArma.Lanca, DuasMaos = true, NivelExigido = 10, ForcaExigida = 9, AgilidadeExigida = 10 });
            // Entre a Brigandina (7, lenta) e o Casaco de asas (3, ligeiro)
            Itens.Add(new Armadura(ITEM_ID_SOBRETUDO, "Sobretudo da Ronda", "Sobretudos da Ronda", 5)
                { NivelExigido = 10, AgilidadeExigida = 8, VigorExigido = 8 });

            Itens.Add(new Armadura(ITEM_ID_ANEL_DE_COMPASSO, "Anel de compasso", "Anéis de compasso", 0, 6, 0, 190) { Slot = Slot.Anel });
            Itens.Add(new Armadura(ITEM_ID_BROCHE_DA_SOLEIRA, "Broche da Soleira", "Broches da Soleira", 0)
                { Slot = Slot.Amuleto, Vigor = 4, Descricao = "Uma portinha de latão, com luz pintada do lado de dentro. A filha de Abel fazia um para cada casa da rua." });
            Itens.Add(new Armadura(ITEM_ID_VIDRO_DA_JANELA, "Vidro da janela", "Vidros da janela", 0)
                { Slot = Slot.Amuleto, Vida = 15, Cura = 20, Descricao = "Um pedaço da vidraça que ficou acesa, com a marca de um polegar." });

            Itens.Add(new Item(ITEM_ID_CARTA_DE_LINA, "Carta de Lina", "Cartas de Lina")
                { Descricao = "Letra grande, de quem aprendeu tarde. Assinada com a mão inteira. Para Anselmo, no Farol da Baixada." });
            Itens.Add(new Item(ITEM_ID_LANTERNA_DE_PAPEL, "Lanterna de papel", "Lanternas de papel")
                { Descricao = "Pequena, dobrada com cuidado. Nunca foi acesa. Para Abel, na Soleira." });
        }

        private static void ColoqueMonstrosDaCidade()
        {
            // Deixa cair a campânula onde o jogador está, e segue andando: obriga a mover-se no
            // meio da luta. O golpe se vê no chão antes de fechar (Inimigo2D)
            var apagador = new Monstro(MONSTRO_ID_APAGADOR, "Apagador", 17, 23, 2.6, 42, 17, 84, 84);
            apagador.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PAVIO), 60, true));

            var mestre = new Monstro(MONSTRO_ID_MESTRE_DA_RONDA, "Mestre da Ronda", 26, 34, 2.4, 380, 180, 760, 760)
                { FeitoDaDerrota = FEITO_ID_MESTRE_DA_RONDA, Unico = true, Resistente = true };
            mestre.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_VARA_DA_RONDA), 100, false));
            mestre.LootTable.Add(new ItemLoot(ItemPorID(ITEM_ID_PAVIO), 100, true));

            Monstros.AddRange(new[] { apagador, mestre });
        }

        private static void ColoqueQuestsDaCidade()
        {
            var janela = new Quest(QUEST_ID_JANELA, "A janela que não se apagou",
                "Quando a Cidade se apagou, uma janela ficou: curto, curto, comprido. Alguém lá dentro repete a frase do Farol. Entre na Cidade e descubra quem.", 420, 160)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_VIDRO_DA_JANELA),
                ConcluiSozinha = true,
            };
            janela.Feitos.Add(new QuestFeito(FEITO_ID_ENTROU_NA_CIDADE, "Descer do Alto da Vigia e entrar na Cidade"));
            janela.Feitos.Add(new QuestFeito(ACHADO_ID_AMALIA, "Perguntar pela janela na Casa da Partilha"));
            janela.Feitos.Add(new QuestFeito(ACHADO_ID_BALTAZAR, "Descobrir para onde vão dois pães por semana"));
            janela.Feitos.Add(new QuestFeito(ACHADO_ID_LINA, "Chegar à janela, no fim da Rua das Candeias"));
            Quests.Add(janela);

            var cartas = new Quest(QUEST_ID_CARTAS_AO_FAROL, "Notícias para o Farol",
                "No Farol da Baixada, um homem espera por sete pessoas, e uma mulher, por uma resposta. Lina tem algo para cada um. No Pátio dos Ofícios há um cais: por ele o caminho é curto.", 240, 90)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_POCAO_FORTE),
                ConcluiSozinha = true,
            };
            cartas.Feitos.Add(new QuestFeito(ACHADO_ID_ANSELMO_LE, "Entregar a carta de Lina a Anselmo"));
            cartas.Feitos.Add(new QuestFeito(ACHADO_ID_QUITERIA_RESPONDE, "Contar a Quitéria quem respondeu"));
            Quests.Add(cartas);

            var versoes = new Quest(QUEST_ID_VERSOES, "Quatro jeitos de contar",
                "O que houve na Rua das Candeias? Eulália, a arquivista, junta as versões sem escolher nenhuma. Tem três, de ouvido. Falta-lhe uma escrita por quem estava lá.", 220, 120)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_POCAO_FORTE),
                ConcluiSozinha = true,
            };
            versoes.Feitos.Add(new QuestFeito(ACHADO_ID_AMALIA, "Ouvir a Partilha: Amália"));
            versoes.Feitos.Add(new QuestFeito(ACHADO_ID_ZENOBIA, "Ouvir os Sineiros: Zenóbia"));
            versoes.Feitos.Add(new QuestFeito(ACHADO_ID_ODILA, "Ouvir os Mudos: Odila"));
            versoes.Feitos.Add(new QuestFeito(ACHADO_ID_DIARIO_DA_RUA, "Procurar algo escrito, na própria rua"));
            versoes.Feitos.Add(new QuestFeito(ACHADO_ID_EULALIA_ESCREVE, "Levar a Eulália o que a rua escreveu"));
            Quests.Add(versoes);

            var lanterna = new Quest(QUEST_ID_LANTERNA, "Uma luz a mais",
                "Abel acende os lampiões da Soleira e os apaga quando mandam. Tinha uma oficina na Rua das Candeias, e nela ficou uma lanterna de papel que a filha dobrou. Ele não pede. Mas falou dela duas vezes.", 180, 70)
            {
                ItemRecompensa = ItemPorID(ITEM_ID_BROCHE_DA_SOLEIRA),
                ConcluiSozinha = true,
            };
            lanterna.Feitos.Add(new QuestFeito(ACHADO_ID_OFICINA_DE_ABEL, "Achar a oficina de Abel, na Rua das Candeias"));
            lanterna.Feitos.Add(new QuestFeito(ACHADO_ID_ABEL_ACENDE, "Levar a lanterna a Abel"));
            Quests.Add(lanterna);
        }

        private static void ColoqueLocaisDaCidade()
        {
            var soleira = new Local(LOCAL_ID_SOLEIRA, "A Soleira", "O primeiro bairro da Cidade. Nele cabe o seu povoado inteiro, e sobra rua.", null, QuestPorID(QUEST_ID_JANELA), null)
            {
                FeitoDaChegada = FEITO_ID_ENTROU_NA_CIDADE,
                Loja = new Loja("Custódio, feirante", new[] { ITEM_ID_POCAO_DE_CURA }.Select(ItemPorID).ToList(), true, false),
            };

            var estalagem = new Local(LOCAL_ID_ESTALAGEM, "Estalagem do Oitavo Prato", "Há sempre um lugar a mais à mesa.", null, null, null)
            {
                TemDescanso = true,
                TemCama = true,
                PodeSerRefugio = true,
            };

            // Três oficinas, cada uma com o seu balcão
            var patio = new Local(LOCAL_ID_PATIO_DOS_OFICIOS, "Pátio dos Ofícios", "Aqui o martelo tem hora para bater, e bate.", null, null, null);
            patio.Lojas.Add(new Loja("Brites, ferreira", new[] { ITEM_ID_CUTELO, ITEM_ID_ESPADA_DA_PATRULHA }.Select(ItemPorID).ToList(), false, false));
            patio.Lojas.Add(new Loja("Olavo, alquimista", new[] { ITEM_ID_POCAO_DE_CURA, ITEM_ID_POCAO_FORTE, ITEM_ID_POCAO_DE_MANA }.Select(ItemPorID).ToList(), false, true));
            patio.Lojas.Add(new Loja("Mirela, joalheira", new[] { ITEM_ID_ANEL_DE_COMPASSO, ITEM_ID_ANEL_DE_FERRO, ITEM_ID_ANEL_DE_JUNCO, ITEM_ID_AMULETO_DE_ASA, ITEM_ID_ANEL_DE_AMBAR }.Select(ItemPorID).ToList(), true, false));

            foreach (var (loja, oficina) in patio.Lojas.Zip(new[] { Forja, Caldeirao, Bancada }))
                loja.Oficina = oficina;

            var rua = new Local(LOCAL_ID_RUA_DAS_CANDEIAS, "Rua das Candeias", "Ninguém mora aqui. Os lampiões continuam a ser apagados.", null, null, null) { RepovoaNoDescanso = true };
            rua.Povoa("entrada", (MONSTRO_ID_APAGADOR, 1), (MONSTRO_ID_TRACA, 3));
            rua.Povoa("oficinas", (MONSTRO_ID_APAGADOR, 2), (MONSTRO_ID_OCO, 2));
            rua.Povoa("pátio", (MONSTRO_ID_REFLEXO, 3), (MONSTRO_ID_TRACA, 3));
            rua.Povoa("beco", (MONSTRO_ID_APAGADOR, 2), (MONSTRO_ID_REFLEXO, 1));
            rua.Povoa("arcada", (MONSTRO_ID_APAGADOR, 3), (MONSTRO_ID_OCO, 3));
            rua.Povoa("largo", (MONSTRO_ID_MESTRE_DA_RONDA, 1), (MONSTRO_ID_APAGADOR, 2));

            var casa = new Local(LOCAL_ID_CASA_DA_JANELA, "A casa da janela", "Cem degraus, e uma luz no fim deles.", null, null, null);

            var alto = LocalPorID(LOCAL_ID_ALTO_DA_VIGIA);
            var farol = LocalPorID(LOCAL_ID_FAROL);
            alto.LocalParaLeste = soleira;
            soleira.LocalParaOeste = alto;
            soleira.LocalParaLeste = patio;
            patio.LocalParaOeste = soleira;
            soleira.LocalParaSul = estalagem;
            estalagem.LocalParaNorte = soleira;
            soleira.LocalParaNorte = rua;
            rua.LocalParaSul = soleira;
            rua.LocalParaNorte = casa;
            casa.LocalParaSul = rua;
            // O atalho: do cais do Pátio, rio abaixo, até o lago do Farol
            patio.LocalParaSul = farol;
            farol.LocalParaNorte = patio;

            alto.Passagens.Add(new Passagem(soleira, ACHADO_ID_CIDADE, "A trilha entra na bruma e, dez passos depois, sai dela no mesmo morro. O último espelho continua coberto.") { PelaHistoria = true });
            soleira.Passagens.Add(new Passagem(rua, ACHADO_ID_BALTAZAR, "Um tapume, pregos novos e um papel: \"Rua vazia. Por ordem da Partilha\". Atrás das tábuas, bem no fundo, algo pisca.") { PelaHistoria = true });
            rua.Passagens.Add(new Passagem(casa, FEITO_ID_MESTRE_DA_RONDA, "O Mestre da Ronda ainda guarda a porta. Lá em cima, a janela continua: curto, curto, comprido."));
            patio.Passagens.Add(new Passagem(farol, ACHADO_ID_COMPORTA_DA_CIDADE, "A grade da água está baixada. A corrente que a ergue fica deste lado."));
            farol.Passagens.Add(new Passagem(patio, ACHADO_ID_COMPORTA_DA_CIDADE, "Rio acima, a água sai da muralha da Cidade por uma grade. Ela só se ergue por dentro."));

            Locais.AddRange(new[] { soleira, estalagem, patio, rua, casa });
        }

        private static void ColoqueAchadosDaCidade()
        {
            // ---- Alto da Vigia, de novo ----
            Achados.Add(new Achado(ACHADO_ID_DESCIDA, LOCAL_ID_ALTO_DA_VIGIA, "O caminho da Cidade",
                "Sem a bruma, a trilha enfim vai a algum lugar: desce do morro e dá direto num portão. Aberto.\n\n" +
                "Na primeira pedra, alguém riscou \"entrar pode\". O resto da frase foi raspado a faca, com força.\n\nLá embaixo, a janela: curto, curto, comprido.")
            {
                Experiencia = 20,
                FeitoExigido = ACHADO_ID_CIDADE,
                Quest = QuestPorID(QUEST_ID_JANELA),
            });

            // ---- A Soleira ----
            Achados.Add(new Achado(ACHADO_ID_BASTIANA, LOCAL_ID_SOLEIRA, "Bastiana, porteira",
                "\"Entrou. Ótimo. Agora a parte chata: não se sai.\n\nO portão nunca foi trancado. Quem quiser, anda até a bruma, dá dez passos e está entrando de novo, com cara de bobo. " +
                "Só acha o caminho quem ouve alguém chamar do lado de fora. E lá fora faz anos que ninguém chama ninguém.\"\n\n" +
                "Ela para. Você virou a cabeça: longe, muito longe, o sino de Campanário. O que você tocou.\n\n" +
                "\"Está ouvindo alguma coisa. Eu não ouço nada.\" Ela abre um caderno novo na primeira página. \"Então você sai. Vá, volte, tanto faz. Mas volte. Quero escrever isso duas vezes.\"") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_MURALHA, LOCAL_ID_SOLEIRA, "Os espelhos da muralha",
                "Quatrocentos espelhos do tamanho de um rosto, virados para dentro. Embaixo de cada um, um nome a giz.\n\n" +
                "Toda manhã cada morador vem, se olha e vai buscar o pão. Chamam a isso a Contagem: quem está no espelho está na Cidade. Alguns nomes foram apagados com a manga.\n\n" +
                "Você se olha num que não tem nome. Você para. Ele para junto. Desta vez.") { Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_AMALIA, LOCAL_ID_SOLEIRA, "Amália, intendente da Partilha",
                "\"Um pão por dia, uma cama, uma vela por semana. Para todos, inclusive para você. É pouco e nunca faltou. Isto é a Partilha.\n\n" +
                "Na noite das janelas a Soleira inteira acendeu ao mesmo tempo. Gastamos um mês de velas. Foi lindo. Veio a ordem, e fiz apagar.\n\n" +
                "Uma ficou acesa? Só se for na Rua das Candeias, e lá não há ninguém. Um dia se recusaram a apagar as luzes; na manhã seguinte a rua estava vazia. O Silêncio vem à luz. Está nos meus livros.\n\n" +
                "Nos livros também faltam dois pães por semana. Anoto 'ratos'. Se quiser ser útil, descubra o nome do rato.\"") { Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_BALTAZAR, LOCAL_ID_SOLEIRA, "Baltazar, carregador",
                "\"Dois pães? Eu... são para os pombos.\" Não há pombos na Cidade. Ele também se dá conta.\n\n" +
                "\"Éramos sete, de uma caravana. Fomos os últimos a entrar. Eu carrego saco. Odila parou de falar. Dois subiram a escadaria atrás de trabalho e não desceram. " +
                "Dois tentaram sair pela bruma, tantas vezes, que um dia só voltou o barulho dos passos.\n\n" +
                "E a menina mora no fim da Rua das Candeias, na casa alta, porque tem uma janela que dá para o vale. Deixo o pão no tapume. Faz três dias que ela não vem buscar.\"\n\n" +
                "Ele arranca duas tábuas sem fazer barulho. Tem prática. \"Eu não luto. Você luta?\"")
            {
                Experiencia = 45,
                FeitoExigido = ACHADO_ID_AMALIA,
            });
            Achados.Add(new Achado(ACHADO_ID_EULALIA, LOCAL_ID_SOLEIRA, "Eulália, arquivista",
                "\"De fora! De que lado? Mostre no mapa. Não, aí não há nada. É um branco do tamanho do meu polegar. Sempre achei que fosse sujeira.\n\n" +
                "Guardo versões. Verdades, só tenho três, e uma é o preço do trigo. Pergunte da Rua das Candeias: a Partilha dirá que foi a luz. Os Sineiros, que foi a falta de um sino. " +
                "Os Mudos escreverão que ninguém sumiu.\n\nOuça os três. E, se achar algo escrito por alguém de lá, traga. Prometo não acreditar.\"")
            {
                Experiencia = 25,
                Quest = QuestPorID(QUEST_ID_VERSOES),
            });
            Achados.Add(new Achado(ACHADO_ID_ZENOBIA, LOCAL_ID_SOLEIRA, "Zenóbia, dos Sineiros",
                "\"Fale mais alto! Aqui pode. É o único canto da Cidade em que se grita.\n\n" +
                "Tiraram os sinos das torres, um por um. Para derreter, disseram. Para guardar, disseram depois. Rua sem sino não tem quem a acorde: foi assim que perdemos a das Candeias. Dormiram, e ninguém bateu.\n\n" +
                "Nós vamos pôr um sino de volta. Na última vez que tentamos, com um tacho, o meu irmão perdeu a voz e a rua de cima, o eco. Vale o risco. Quase sempre digo que vale.\n\n" +
                "O sino que respondeu ao seu? Não fomos nós. Bem que eu queria. Veio lá de cima.\"") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_ODILA, LOCAL_ID_SOLEIRA, "Odila, dos Mudos",
                "Ela escreve numa lousa, apaga com a manga e escreve de novo. Tem pressa nenhuma.\n\n" +
                "\"Não perdi a voz. Guardei.\"\n\n\"Quem para de fazer barulho começa a ouvir. A água embaixo das pedras. A respiração do prédio. Às vezes, passos na Rua das Candeias, muitos, de gente calçada. Ninguém sumiu de lá. Só não os escutamos.\"\n\n" +
                "Ela hesita. \"Os meus acham que o Silêncio quer dizer alguma coisa. Eu acho que, se quiser, já teve tempo.\"\n\n" +
                "Por último, menor: \"Vim com mais seis. Se falar com o Baltazar, diga que eu ouço ele roncar daqui.\"") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_ABEL, LOCAL_ID_SOLEIRA, "Abel, candeeiro",
                "\"Acendo ao anoitecer. Apago quando a Partilha toca a matraca. Entre uma coisa e outra, a Soleira é minha.\n\n" +
                "Eu tinha oficina na Rua das Candeias. Naquela noite dormi aqui: vim entregar lampiões e choveu. A minha filha ficou. Dobrava lanternas de papel, uma por casa. A minha ela não terminou. Ou terminou, não sei.\n\n" +
                "Não vou lá. Tenho a chave e não vou. É uma lanterna pequena. Deste tamanho.\"")
            {
                Experiencia = 25,
                Quest = QuestPorID(QUEST_ID_LANTERNA),
            });
            Achados.Add(new Achado(ACHADO_ID_ABEL_ACENDE, LOCAL_ID_SOLEIRA, "Uma luz a mais",
                "Ele vira a lanterna nas mãos até achar a dobra certa. \"Terminou.\"\n\n" +
                "Leva um tempo procurando onde pendurá-la, e escolhe a armação vazia do sino, no meio do largo, onde todo mundo vê. Acende.\n\n" +
                "A matraca da Partilha toca. Os lampiões se apagam, um a um. A lanterna, não. Amália olha da porta, olha para o caderno, e entra sem escrever nada.")
            {
                Experiencia = 40,
                FeitoExigido = ACHADO_ID_ABEL,
                ItemExigido = ItemPorID(ITEM_ID_LANTERNA_DE_PAPEL),
                Aviso = "\"Não, não achou. Está na sua cara. Tudo bem. É só papel.\"",
            });
            Achados.Add(new Achado(ACHADO_ID_EULALIA_ESCREVE, LOCAL_ID_SOLEIRA, "A quarta versão",
                "Eulália lê o diário em pé, e no meio senta.\n\n\"'Vamos subir com as luzes na mão.' Então não foi a luz, nem o sino, nem o sono. Foram pela escadaria. Ou queriam ir. Ou alguém escreveu isto para que se pensasse assim: a letra está calma demais.\n\n" +
                "Quatro versões, e agora a pior pergunta: se subiram, por que lá em cima ninguém disse que chegaram?\"\n\n" +
                "Ela escreve as quatro lado a lado, com a mesma letra e do mesmo tamanho.")
            {
                Experiencia = 40,
                FeitoExigido = ACHADO_ID_DIARIO_DA_RUA,
            });
            Achados.Add(new Achado(ACHADO_ID_ESCADARIA, LOCAL_ID_SOLEIRA, "A escadaria do Bairro Alto",
                "Degraus até onde a vista alcança, e janelas dos dois lados. Lá no alto há música, ou vento que aprendeu a imitar.\n\n" +
                "A grade está fechada por dentro. Uma placa: \"Sobe quem for chamado\". No degrau de baixo, do lado de lá, há cera derretida. Muita. Como se cem pessoas tivessem parado ali com velas.") { Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_MIRANTE, LOCAL_ID_SOLEIRA, "O mirante",
                "A Soleira acaba num parapeito, e a Cidade não: telhados embaixo de telhados, pontes de um sótão a outro, um rio que entra por um arco e não se vê sair.\n\n" +
                "Você tenta contar os bairros pelas torres. Na décima quarta, uma delas muda de lugar. Era um guindaste. Provavelmente.") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_PERPETUA, LOCAL_ID_SOLEIRA, "Perpétua, da casa da esquina",
                "Ela segura um espelhinho virado para a rua, e fala com os olhos fechados.\n\n" +
                "\"Regra da minha rua: antes de sair, olhe no espelho da porta. Se ele piscar primeiro, fique em casa. Meu marido ria. Um dia saiu sem olhar, e o que ficou no espelho continuou aqui mais uma semana. Era mais educado que ele.\n\n" +
                "Não estou triste, criatura. Estou contando. Quer uma bala?\"") { Experiencia = 25 }.Com(ITEM_ID_POCAO_DE_CURA));
            Achados.Add(new Achado(ACHADO_ID_ZITO, LOCAL_ID_SOLEIRA, "Zito, mensageiro",
                "\"Você veio de FORA? De fora mesmo? Eu entrego carta na Cidade toda. Quer dizer, na Soleira toda. As dos outros bairros eu deixo na grade, e de manhã sumiram. Alguém lê. Ou come.\n\n" +
                "Tenho uma aqui que não consigo entregar. É velha. O nome é de um lugar, não de gente: 'Campanário'. Conhece? Não? Conhece! Dá para ver que conhece.\n\nA resposta é só uma linha: 'Já não recebemos cartas. Não por não querermos.'\"") { Experiencia = 35 });
            Achados.Add(new Achado(ACHADO_ID_ARMACAO_DO_SINO, LOCAL_ID_SOLEIRA, "A armação vazia",
                "Quatro pilares e uma trave, no meio do largo, feitos para um sino do tamanho de uma carroça. A trave está polida no lugar em que ele pendia.\n\n" +
                "Alguém prendeu um bilhete: \"O silêncio desta praça é provisório\". Outra mão riscou \"provisório\". Uma terceira riscou \"silêncio\".") { Experiencia = 25 });

            // ---- Estalagem do Oitavo Prato ----
            Achados.Add(new Achado(ACHADO_ID_SERAFIM, LOCAL_ID_ESTALAGEM, "Serafim, estalajadeiro",
                "\"Cama é direito, não se paga. A sopa também não, mas aceito elogio.\n\n" +
                "O nome? Uma gente de caravana chegou com fome, sete pessoas, e pediu mesa para oito. Puseram o prato e ninguém sentou. Na noite seguinte, a mesma coisa. Quando se mudaram, eu continuei pondo. Agora é o nome da casa.\n\n" +
                "Só uma regra: depois da matraca, luz apagada. Se ouvir alguém assobiar no corredor, não é hóspede.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_CORVINA, LOCAL_ID_ESTALAGEM, "Corvina, viajante",
                "\"Não desfaço a mala porque vou embora amanhã. Cheguei ontem.\"\n\n" +
                "A mala tem uma camada de pó. Serafim, atrás dela, faz com os dedos: seis. Anos.\n\n" +
                "\"Vim comprar vidro para revender na Ribeira. Gente alegre, a da Ribeira. Você passou por lá? Como estão?\" Ela espera a resposta com a mão na alça.") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_LIVRO_DE_HOSPEDES, LOCAL_ID_ESTALAGEM, "O livro de hóspedes",
                "Cada um assina ao chegar. A coluna \"saída\" está em branco em todas as páginas, menos numa.\n\n" +
                "\"Hóspede do quarto dos fundos. Chegou: na noite em que os sinos desceram. Saiu: antes de chegar.\" A letra é de Serafim. Ele diz que não se lembra de ter escrito, e que o quarto dos fundos é um armário.\n\n" +
                "Mais adiante, sete assinaturas juntas. Seis nomes e uma mão pequena, em tinta.") { Experiencia = 30 });

            // ---- Pátio dos Ofícios ----
            Achados.Add(new Achado(ACHADO_ID_BRITES, LOCAL_ID_PATIO_DOS_OFICIOS, "Brites, ferreira",
                "\"Ferro novo não entra aqui desde que o portão deixou de servir para sair. Bato o que já foi outra coisa. Esse cutelo foi dobradiça, ferradura e metade de um sino. Não conte a Zenóbia.\n\n" +
                "Você anda lá fora. Então vê couro, presa, fivela de guarda, e passa por cima. Traga, que eu mostro o que se faz com isso. A forja está convencida: pegou depois da terceira ofensa, como sempre.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_OLAVO, LOCAL_ID_PATIO_DOS_OFICIOS, "Olavo, alquimista",
                "Ele fareja o ar à sua volta e fica quieto tempo demais. \"Esse cheiro é de cozimento medido. Quem mede assim tem paciência. Aqui já ninguém mede assim. Não, não me diga quem. Prefiro admirar sem inveja.\n\n" +
                "Tenho as receitas, falta-me o resto. Glândula de sapo! Pó de asa! Aqui dentro não há sapos. Li sobre eles. Se trouxer, não venda na feira por ninharia. O caldeirão está limpo e o livro, aberto na página certa. Há dois anos na mesma página.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_MIRELA, LOCAL_ID_PATIO_DOS_OFICIOS, "Mirela, joalheira",
                "\"A Partilha me paga para polir os quatrocentos espelhos. Um por um, da esquerda para a direita. Quando termino, recomeço.\n\n" +
                "Já reparou que ninguém os vê todos de uma vez? Eu contei. Quatrocentos e um. Contei de novo: quatrocentos. Agora conto só até trezentos, e durmo melhor.\n\n" +
                "Caco de espelho eu compro. Seda de aranha também, para encordoar. Mas junte dos bons, que rendem mais na bancada do que na balança. Tenho desenhos na gaveta esperando material.\"") { Experiencia = 25 });
            Achados.Add(new Achado(ACHADO_ID_COMPORTA_DA_CIDADE, LOCAL_ID_PATIO_DOS_OFICIOS, "A grade do rio",
                "A corrente sobe elo por elo, e a grade com ela. O rio sai por baixo da muralha e desce para o vale. No fim dele, uma luz: curto, curto, comprido.\n\n" +
                "\"Já tentaram por aí\", diz alguém do Pátio. \"A água dá a volta e traz de novo.\" Você solta o bote. Longe, o sino de Campanário. O bote vai reto.") { Experiencia = 40 });

            // ---- Rua das Candeias ----
            Achados.Add(new Achado(ACHADO_ID_EDITAL, LOCAL_ID_RUA_DAS_CANDEIAS, "O último edital",
                "\"À Rua das Candeias, terceiro aviso. Ao toque da matraca, toda luz se apaga. Não perguntem por quê. Nós também perguntamos, e a resposta foi este edital.\"\n\n" +
                "Embaixo, dezenas de assinaturas a carvão, e uma frase só: \"Hoje, não\".") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_OFICINA_DE_ABEL, LOCAL_ID_RUA_DAS_CANDEIAS, "A oficina de Abel",
                "Vidros por cortar, latão por dobrar, tudo no lugar. Não há sinal de pressa: as ferramentas foram limpas, e a cadeira, encostada à mesa.\n\n" +
                "No banco menor, uma lanterna de papel, terminada. Dentro dela, um bilhete: \"Pai, esta é a sua. As outras a gente levou.\"")
            {
                Experiencia = 40,
                EncontroExigido = "oficinas",
                Aviso = "Os apagadores vão de porta em porta. Enquanto fizerem a ronda, não dá para procurar nada.",
            }.Com(ITEM_ID_LANTERNA_DE_PAPEL));
            Achados.Add(new Achado(ACHADO_ID_DIARIO_DA_RUA, LOCAL_ID_RUA_DAS_CANDEIAS, "O diário da rua",
                "Um caderno que passou de casa em casa, uma letra por noite.\n\n\"Primeira noite com tudo aceso. Nada veio.\"\n\"Quarta. Nada veio. O padeiro cantou.\"\n\"Nona. Vieram os apagadores. Apagaram, e nós acendemos. Eles não ficam bravos. Não ficam nada.\"\n\n" +
                "\"Décima. Decidido. Vamos subir a escadaria com as luzes na mão e perguntar, educadamente, quem manda apagar. Voltamos para o jantar.\"")
            {
                Experiencia = 45,
                EncontroExigido = "pátio",
                Aviso = "Nos vidros do pátio, mais de um reflexo seu olha para o mesmo caderno.",
            });
            Achados.Add(new Achado(ACHADO_ID_ARMARIO_DA_RONDA, LOCAL_ID_RUA_DAS_CANDEIAS, "O armário da ronda",
                "Um cabide por apagador, com o nome em latão. Os sobretudos saíram para trabalhar e não voltaram a ter quem os vista. Sobrou um, escovado.\n\n" +
                "Na porta, a escala: \"Noite: todos. Dia: todos. Folga: a definir.\"")
            {
                Ouro = 90,
                EncontroExigido = "arcada",
                Aviso = "Os donos do armário ainda estão de serviço.",
            }.Com(ITEM_ID_SOBRETUDO).Com(ITEM_ID_POCAO_FORTE));
            Achados.Add(new Achado(ACHADO_ID_MESA_DO_JANTAR, LOCAL_ID_RUA_DAS_CANDEIAS, "O jantar",
                "A mesa está posta para a rua inteira. Pratos emborcados, para não pegar pó. Guardanapos dobrados.\n\n" +
                "Não é como em Campanário. Ali foram interrompidos. Aqui, alguém arrumou tudo contando com a volta.") { Ouro = 50, Experiencia = 35 });

            // ---- A casa da janela ----
            Achados.Add(new Achado(ACHADO_ID_VIDRO, LOCAL_ID_CASA_DA_JANELA, "A marca no vidro",
                "Na vidraça, contra a luz, uma mão pequena, de anos atrás. Por cima, a mesma mão, maior. E outra, maior.\n\n" +
                "A mais antiga é de quem ainda não sabia escrever, e assinava assim.") { Experiencia = 30 });
            Achados.Add(new Achado(ACHADO_ID_LINA, LOCAL_ID_CASA_DA_JANELA, "Lina, da janela",
                "\"Você não é o Baltazar.\" Ela baixa a lanterna. \"Torci o pé na escada, faz três dias. Eles não sobem. Eu não desço. Trouxe pão?\n\n" +
                "Cheguei à Cidade do tamanho desta mesa. Nas primeiras noites havia uma luz lá no vale: curto, curto, comprido. Um dia parou. Achei que o defeito fosse do meu lado, e continuei fazendo, para o caso de alguém estar esperando. " +
                "Nunca soube o que quer dizer. Você sabe?\"\n\nVocê conta. Ela fica um tempo com a mão no vidro. \"'Estou aqui.' Todas as noites, eu disse a verdade.\n\n" +
                "Anselmo está vivo? Ele guardava a minha aliança, dizia que eu ainda não tinha com quem usar. Leve isto a ele. Aprendi a escrever só para poder mandar.\n\n" +
                "E veja: antes de cada matraca, pisca uma luz numa torre, lá no alto. O sino daquela noite veio de lá também. Quem tocou e quem mandou calar... pode ser a mesma pessoa.\"")
            {
                Experiencia = 90,
                Quest = QuestPorID(QUEST_ID_CARTAS_AO_FAROL),
            }.Com(ITEM_ID_CARTA_DE_LINA));
            Achados.Add(new Achado(ACHADO_ID_CADERNO_DE_LUZ, LOCAL_ID_CASA_DA_JANELA, "O caderno do inquilino anterior",
                "Estava atrás da estante. Riscos curtos e compridos de um lado, palavras do outro. Na primeira página:\n\n" +
                "\"Copiado das duas meninas dos espelhinhos, da janela do meio. Nunca souberam que eu via.\"\n\n" +
                "Na última, de um inverno: \"A luz do vale fala a língua delas. Respondi 'apague'. Não por mal: aqui, toda luz se paga, e eu não queria que ela pagasse. Não apagou. Que bom. Que medo.\"\n\n" +
                "Não está assinado. O quarto ficou vago antes de Lina.") { Experiencia = 50 });

            // ---- Farol da Baixada, de novo ----
            Achados.Add(new Achado(ACHADO_ID_ANSELMO_LE, LOCAL_ID_FAROL, "Anselmo lê",
                "Ele lê a carta três vezes, mexendo a boca. Na terceira, sai som.\n\n" +
                "\"'Baltazar ronca. Odila finge que não. Dos outros eu não sei, e não vou mentir. Aprendi a escrever. Quando a porta deixar, eu vou. Ponha o meu prato.'\"\n\n" +
                "Embaixo, no lugar do nome, uma mão. Anselmo põe a dele por cima e não cobre mais do que os dedos. \"Cresceu\", ele diz. E desta vez todo mundo no Farol escuta.")
            {
                Experiencia = 50,
                FeitoExigido = ACHADO_ID_LINA,
                ItemExigido = ItemPorID(ITEM_ID_CARTA_DE_LINA),
                Aviso = "Anselmo olha para as suas mãos vazias. A carta de Lina não está com você.",
            });
            Achados.Add(new Achado(ACHADO_ID_QUITERIA_RESPONDE, LOCAL_ID_FAROL, "Quitéria pensa no que dizer",
                "\"Uma menina. Respondia sem saber o quê.\" Ela ri, depois não ri. \"Eu fiz igual com você, não foi? 'Estou aqui', e que outro descobrisse o resto.\n\n" +
                "Nove anos com uma frase só. Hoje vai outra. Comprido, curto, comprido. Quer dizer 'eu vi'.\"\n\n" +
                "Ela sobe. Por uma noite, a luz muda de ritmo, a primeira vez em nove anos, e lá longe, na Cidade, depois de um instante, alguém tenta imitar. Erra o último. Tenta de novo.")
            {
                Experiencia = 50,
                FeitoExigido = ACHADO_ID_LINA,
            });
        }
    }
}
