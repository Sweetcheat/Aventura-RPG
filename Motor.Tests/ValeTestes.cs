using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 20: do fim de Campanário à Cidade; requisitos, joias, poção, socorro, mapa e save 8
static partial class Program
{
    static readonly Lugar Anel = new Lugar(Slot.Anel), Amuleto = new Lugar(Slot.Amuleto);

    static Achado Achado(int id) => Mundo.AchadoPorID(id);

    static Partida DoNivel(int nivel, int forca = 5, int agilidade = 5, int vigor = 5)
    {
        var p = ComTudo();
        p.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(nivel);
        (p.Jogador.Forca, p.Jogador.Agilidade, p.Jogador.Vigor) = (forca, agilidade, vigor);
        p.Jogador.VidaAtual = p.Jogador.VidaMaximaEfetiva;
        return p;
    }

    // Quem acabou de tocar o sino de Campanário
    static Partida DepoisDoSino()
    {
        var p = DepoisDaAranha();
        p.Examinar(Achado(Mundo.ACHADO_ID_MENSAGEIRO));
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_POUSO_DA_LEGUA, Mundo.LOCAL_ID_CAMPANARIO);
        Derrota(p, m => m.Encontro == "torre");
        p.Examinar(Achado(Mundo.ACHADO_ID_SINO));
        return p;
    }

    static void JornadaDoVale()
    {
        Cabecalho("De Campanário à Cidade");
        var antes = DepoisDaAranha();
        Vai(antes, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_POUSO_DA_LEGUA, Mundo.LOCAL_ID_CAMPANARIO);
        var ladeira = Mundo.LocalPorID(Mundo.LOCAL_ID_LADEIRA);
        Verificar(antes.MoverPara(ladeira).Single().Contains("névoa") && Aqui(antes) == Mundo.LOCAL_ID_CAMPANARIO && antes.TrancaDaqui(ladeira) == null, "sem o sino, a névoa devolve quem desce, e não há tranca a abrir");
        Vai(antes, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        Verificar(antes.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_FAROL)).Single().Contains("bote") && antes.TrancaDaqui(Mundo.LocalPorID(Mundo.LOCAL_ID_FAROL)) == null, "e o canal, do lado do Pouso, está seco");

        var p = DepoisDoSino();
        var j = p.Jogador;
        var luz = Mundo.QuestPorID(Mundo.QUEST_ID_LUZ_DO_VALE);
        Verificar(j.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_QUARTA_CARTA)) && j.Level < 8, "tocado o sino, a primeira parte acaba");
        Vai(p, Mundo.LOCAL_ID_LADEIRA);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_LADEIRA && j.TemEstaQuest(luz), "a névoa se abre em qualquer nível, e a descida começa a quest");
        p.Examinar(Achado(Mundo.ACHADO_ID_ACAMPAMENTO));
        Vai(p, Mundo.LOCAL_ID_FAROL);
        var sino = Mundo.QuestPorID(Mundo.QUEST_ID_SINO_PEQUENO);
        Verificar(j.TemEstaQuest(sino) && !j.QuestEstaCompletada(sino) && !p.Existe(Achado(Mundo.ACHADO_ID_RECADO)), "no Farol, a quest de Anselmo; o recado de Quitéria ainda não");
        p.DefinirRefugio();
        Verificar(p.Refugio.ID == Mundo.LOCAL_ID_FAROL && p.Dormir().Count == 1 && j.Descanso > 0, "ele é refúgio, com cama");

        Vai(p, Mundo.LOCAL_ID_RIBEIRA);
        var ponte = Mundo.LocalPorID(Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Verificar(p.MoverPara(ponte).Single().Contains("água") && p.Impedido(Achado(Mundo.ACHADO_ID_TEO)) && p.Examinar(Achado(Mundo.ACHADO_ID_TEO)).Count == 0, "a estrada da Ponte está coberta, e Téo, cercado");
        Derrota(p, m => m.Encontro is "torre" or "moinho");
        p.Examinar(Achado(Mundo.ACHADO_ID_TEO));
        p.Examinar(Achado(Mundo.ACHADO_ID_MOINHO));
        Vai(p, Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_PONTE_DOS_ARCOS, "com Téo livre, a água baixa");
        Verificar(p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_ALTO_DA_VIGIA)).Single().Contains("Alferes") && Aqui(p) == Mundo.LOCAL_ID_PONTE_DOS_ARCOS, "o portão só se abre com o Alferes vencido");
        p.Examinar(Achado(Mundo.ACHADO_ID_REGISTRO));
        Verificar(p.Impedido(Achado(Mundo.ACHADO_ID_ESPELHO_DA_PONTE)), "e ele guarda o espelho");
        Derrota(p, m => m.Encontro == "portão");
        Verificar(j.Fez(Mundo.FEITO_ID_ALFERES) && TemItem(p, Mundo.ITEM_ID_PIQUE_DA_PONTE, 1), "vencido, deixa o pique");
        Vai(p, Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        var cidade = Achado(Mundo.ACHADO_ID_CIDADE);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_ALTO_DA_VIGIA && !p.Existe(cidade), "no Alto, sem a luz da ponte o último espelho não tem o que mostrar");
        Vai(p, Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Verificar(p.MonstrosAtuais.All(m => m.Encontro != "portão"), "o Alferes e os seus não voltam sem descanso");
        p.Examinar(Achado(Mundo.ACHADO_ID_ESPELHO_DA_PONTE));
        Vai(p, Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        var msgs = p.Examinar(cidade);
        Verificar(j.QuestEstaCompletada(luz) && TemItem(p, Mundo.ITEM_ID_LENTE_DO_FAROL, 1) && msgs.Any(m => m.Contains("completou")), "a Cidade à vista encerra o ato, e a lente é do jogador");
        Verificar(p.TextoDe(cidade).Contains("escura"), "depois, só resta uma janela");

        // As outras histórias, e a volta
        Vai(p, Mundo.LOCAL_ID_PONTE_DOS_ARCOS, Mundo.LOCAL_ID_RIBEIRA, Mundo.LOCAL_ID_FAROL);
        Verificar(j.QuestEstaCompletada(sino) && TemItem(p, Mundo.ITEM_ID_ALIANCA_DA_CARAVANA, 1), "Anselmo ouve o que houve com os sete");
        p.Examinar(Achado(Mundo.ACHADO_ID_RECADO));
        var recado = Mundo.QuestPorID(Mundo.QUEST_ID_RECADO);
        Verificar(j.TemEstaQuest(recado) && TemItem(p, Mundo.ITEM_ID_RECADO_DE_LUZ, 1), "Quitéria entrega o recado");
        var pouso = Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        var comporta = p.TrancaDaqui(pouso);
        Verificar(comporta?.ID == Mundo.ACHADO_ID_COMPORTA, "a comporta fica do lado do Farol");
        p.Examinar(comporta);
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        p.Examinar(Achado(Mundo.ACHADO_ID_DALVA_LE));
        Verificar(j.QuestEstaCompletada(recado) && TemItem(p, Mundo.ITEM_ID_RECADO_DE_LUZ, 0) && TemItem(p, Mundo.ITEM_ID_ESPELHO_DE_DALVA, 1), "Dalva lê a luz, e o recado termina nela");
        Vai(p, Mundo.LOCAL_ID_FAROL);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_FAROL && j.Quests.Where(q => q.Detalhes.ID >= Mundo.QUEST_ID_LUZ_DO_VALE).All(q => q.Completado), "o canal vale nos dois sentidos, e nada ficou por fazer");
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA, Mundo.LOCAL_ID_CAMPANARIO, Mundo.LOCAL_ID_LADEIRA, Mundo.LOCAL_ID_FAROL);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_FAROL, "e tudo o que ficou para trás continua aberto");

        // Morrer no vale
        p.DefinirRefugio();
        Vai(p, Mundo.LOCAL_ID_RIBEIRA);
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_FAROL && p.UltimaMorte.Refugio.ID == Mundo.LOCAL_ID_FAROL && j.Fez(Mundo.ACHADO_ID_CIDADE), "cair na Ribeira devolve ao Farol, sem perder o que se fez");
    }

    static void RequisitosDeEquipamento()
    {
        Cabecalho("Requisitos de nível e de atributo");
        Verificar(Mundo.Itens.OfType<Equipamento>().Where(e => e.ID < Mundo.ITEM_ID_POCAO_FORTE).All(e => NovaPartida().Jogador.PodeUsar(e)), "nada do que já existia pede coisa alguma");
        var maca = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_MACA_DA_GUARDA);
        var p = DoNivel(7, 14);
        var j = p.Jogador;
        Verificar(p.Equipar(Da(p, maca.ID), Mao(1)).Single().Contains("exige nível 8 (você tem 7)") && p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "falta nível: diz quanto, e nada muda");
        p = DoNivel(8, 13);
        j = p.Jogador;
        Verificar(p.SelecionarArma(maca).Single().Contains("exige Força 14 (você tem 13)") && p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "falta Força: idem, por qualquer caminho");
        p.Equipar(Da(p, Mundo.ITEM_ID_ANEL_DE_FERRO), Anel);
        Verificar(j.ForcaTotal == 16 && !j.PodeUsar(maca), "a Força de um anel não conta para o requisito");
        j.Forca = 14;
        p.SelecionarArma(maca);
        Verificar(p.ArmaSelecionada == maca, "com o que ela pede, empunha-se");

        // Ganhar antes de poder usar
        var novo = NovaPartida();
        novo.Jogador.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_LADEIRA);
        var msgs = novo.Examinar(Achado(Mundo.ACHADO_ID_PEDREIRA));
        Verificar(novo.Jogador.Tem(maca) && Da(novo, maca.ID).Lugar == null && msgs.Any(m => m.Contains("exige")) && !novo.Pronto(2), "uma arma cedo demais fica na mochila, e o jogo diz por quê");

        // Redistribuir com ela na mão
        p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(2));
        Vai(p, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        j.Ouro = 1000;
        string posses = Posses(p);
        msgs = p.RedistribuirPontos();
        Verificar(Da(p, maca.ID).Lugar == null && msgs.Any(m => m.Contains("foi para a mochila")) && Posses(p) == posses && Coerentes(p), "com os pontos de volta, vai para a mochila, sem se perder");
        Verificar(j.ConjuntoAtivo == 2 && p.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE, "e a mão passa ao outro conjunto, em vez de ficar vazia");
        Verificar(Da(p, Mundo.ITEM_ID_ANEL_DE_FERRO).Lugar == Anel, "o que não pede nada fica onde estava");

        // Um save que diz o impossível
        NumaPasta(pasta =>
        {
            string caminho = Path.Combine(pasta, "s.json");
            p.Salvar(caminho);
            var json = JsonNode.Parse(File.ReadAllText(caminho)).AsObject();
            var item = json["Inventario"].AsArray().First(i => (int)i["ItemId"] == maca.ID);
            (item["Slot"], item["Conjunto"]) = ((int)Slot.MaoPrincipal, 1);
            json["Inventario"].AsArray().First(i => (int)i["ItemId"] == Mundo.ITEM_ID_ESPADA_ENFERRUJADA).AsObject().Remove("Slot");
            File.WriteAllText(caminho, json.ToJsonString());
            var q = NovaPartida();
            Verificar(q.Carregar(caminho) && Da(q, maca.ID).Lugar == null && Posses(q) == posses && Coerentes(q), "um arquivo com ela na mão de quem não pode: abre, e ela está na mochila");
        });

        // Para cada peça nova, há personagens do nível dela que a usam sem gastar tudo nisso
        Verificar(Mundo.Itens.OfType<Equipamento>().All(e => Math.Max(0, e.ForcaExigida - 5) + Math.Max(0, e.AgilidadeExigida - 5) + Math.Max(0, e.VigorExigido - 5) + Math.Max(0, e.InteligenciaExigida - 5) <= (Math.Max(1, e.NivelExigido) - 1) * Jogador.PontosPorLevel / 2),
            "nenhum requisito pede mais da metade dos pontos do nível dele");
    }

    static void Joias()
    {
        Cabecalho("Anéis e amuletos");
        var p = DoNivel(8);
        var j = p.Jogador;
        var espada = p.ArmaSelecionada;
        void Poe(int id, Lugar lugar) => p.Equipar(Da(p, id), lugar);
        var (minimo, _) = j.DanoCom(espada);
        double ritmo = j.IntervaloCom(espada);
        int critico = j.CriticoCom(espada), vida = j.VidaMaximaEfetiva, livres = j.PontosDisponiveis;
        Poe(Mundo.ITEM_ID_ANEL_DE_JUNCO, Anel);
        Verificar(j.IntervaloCom(espada) < ritmo && j.CriticoCom(espada) == critico + 3 && j.PontosDisponiveis == livres && j.Agilidade == 5, "o anel de junco dá Agilidade na luta, e não mexe nos pontos");
        Poe(Mundo.ITEM_ID_ANEL_DE_FERRO, Anel);
        Verificar(j.ForcaTotal == 8 && j.AgilidadeTotal == 5 && Da(p, Mundo.ITEM_ID_ANEL_DE_JUNCO).Lugar == null, "um anel de cada vez");
        Poe(Mundo.ITEM_ID_ANEL_DE_RAIZ, Anel);
        Verificar(j.VidaMaximaEfetiva == vida + 20 && j.VidaAtual == vida, "o de raiz dá vida máxima, e não cura");
        j.VidaAtual = j.VidaMaximaEfetiva;
        p.Guardar(Da(p, Mundo.ITEM_ID_ANEL_DE_RAIZ));
        Verificar(j.VidaAtual == vida, "sem ele, a vida que dava se vai");
        Poe(Mundo.ITEM_ID_ANEL_DE_RAIZ, Anel);
        Verificar(j.VidaAtual == vida, "tirar e pôr não rende nada");
        Poe(Mundo.ITEM_ID_AMULETO_DE_ASA, Amuleto);
        Verificar(j.CriticoCom(espada) == critico + 6 && Da(p, Mundo.ITEM_ID_ANEL_DE_RAIZ).Lugar == Anel, "o amuleto soma com o anel");
        Poe(Mundo.ITEM_ID_LENTE_DO_FAROL, Amuleto);
        Verificar(j.ForcaTotal == 7 && j.AgilidadeTotal == 7 && j.VigorTotal == 11, "a lente dá um pouco de cada");
        var giro = Mundo.Habilidades.First(h => h.Serve(espada.Tipo));
        Verificar(j.Com(giro, espada).DanoMinimo >= minimo * giro.Dano / 100, "e as habilidades contam com as joias");
        Poe(Mundo.ITEM_ID_ALIANCA_DA_CARAVANA, Anel);
        j.VidaAtual = 1;
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        p.UsarPocao((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        Verificar(j.VidaAtual == 1 + (int)Math.Ceiling(j.VidaNatural * 0.39), "com a aliança, a poção cura 30% a mais");
        Verificar(j.Inventario.Where(ii => ii.Detalhes is Armadura { Slot: Slot.Anel or Slot.Amuleto }).All(ii => j.QuantidadeVendavel(ii.Detalhes) == 0), "o mercador não leva joias");
        NumaPasta(pasta =>
        {
            string caminho = Path.Combine(pasta, "s.json");
            p.Salvar(caminho);
            var q = NovaPartida();
            Verificar(q.Carregar(caminho) && q.Jogador.Estatisticas == j.Estatisticas && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p), "e voltam com o save, no lugar");
        });
    }

    static void PocaoEncorpada()
    {
        Cabecalho("A poção encorpada");
        var p = NovaPartida();
        var j = p.Jogador;
        var (fraca, forte) = ((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA), (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        Verificar(p.PocaoIndicada == null, "sem poção, a tecla não tem o que beber");
        j.AdicioneItemAoInventario(forte);
        j.VidaAtual = 45;
        Verificar(p.PocaoIndicada == forte, "com uma só, é ela");
        j.AdicioneItemAoInventario(fraca);
        Verificar(p.PocaoIndicada == fraca, "faltando pouco, a tecla poupa a encorpada");
        j.VidaAtual = 10;
        Verificar(p.PocaoIndicada == forte, "faltando muito, é a que resolve");
        j.VidaAtual = 35;
        Verificar(j.VidaMaximaEfetiva == 50 && p.PocaoIndicada == fraca, "faltando os 30% que a comum cura, ela basta");
        j.VidaAtual = 34;
        Verificar(p.PocaoIndicada == forte, "faltando mais que isso, já não basta: a encorpada");
        j.VidaAtual = 10;
        p.Folego = 0.5;
        p.UsarPocao(forte);
        Verificar(j.VidaAtual == 33 && Math.Abs(p.Folego - 1.5) < 1e-9 && TemItem(p, forte.ID, 0) && TemItem(p, fraca.ID, 1), "cura 45% e devolve uma carga de fôlego");
        j.VidaAtual = 5;
        Verificar(p.PocaoIndicada == fraca, "acabada, volta a comum");
        Verificar(forte.Preco / (double)forte.PorcentagemCura > fraca.Preco / (double)fraca.PorcentagemCura, "por ponto de vida, a comum continua mais barata");
    }

    // A poção cura pelo nível e pela Cura das joias, e não pela vida a mais
    static void CuraENivel()
    {
        Cabecalho("A cura das poções não cresce com o Vigor");
        var (fraca, forte) = ((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA), (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        static Partida Nova(int level, int vigor)
        {
            var q = NovaPartida();
            q.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(level);
            q.Jogador.Vigor += vigor;
            return q;
        }
        // O que uma poção bebida quase sem vida devolve de verdade
        static int Bebe(Partida q, PocaoCura pocao)
        {
            q.Jogador.AdicioneItemAoInventario(pocao);
            q.Jogador.VidaAtual = 1;
            q.PassaTempo(q.EsperaDaPocao);
            q.UsarPocao(pocao);
            return q.Jogador.VidaAtual - 1;
        }
        static void Usa(Partida q, int id)
        {
            q.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
            q.Vestir((Armadura)Mundo.ItemPorID(id));
        }

        foreach (var (level, comum, encorpada) in new[] { (1, 15, 23), (4, 20, 30), (7, 24, 36), (12, 32, 48), (20, 44, 66) })
        {
            int pontos = (level - 1) * Jogador.PontosPorLevel;
            var (sem, com) = (Nova(level, 0), Nova(level, pontos));
            Verificar(Bebe(sem, fraca) == comum && Bebe(com, fraca) == comum && Bebe(sem, forte) == encorpada && Bebe(com, forte) == encorpada, $"nível {level}: {comum} e {encorpada}, com nenhum ou {pontos} pontos em Vigor");
            Verificar(com.Jogador.VidaMaximaEfetiva == sem.Jogador.VidaMaximaEfetiva + pontos * Jogador.VidaPorVigor && com.Jogador.VidaNatural == sem.Jogador.VidaMaximaEfetiva, $"nível {level}: e o Vigor continua a dar {pontos * Jogador.VidaPorVigor} de vida");
        }

        var p = Nova(12, 10);
        int vida = p.Jogador.VidaMaximaEfetiva;
        Usa(p, Mundo.ITEM_ID_ANEL_DE_RAIZ);
        Usa(p, Mundo.ITEM_ID_CASACAO_DE_PELES);
        Usa(p, Mundo.ITEM_ID_COLAR_DE_CACOS);
        Verificar(p.Jogador.VidaMaximaEfetiva == vida + 4 * Jogador.VidaPorVigor + 20 + 10 && Bebe(p, fraca) == 32 && Bebe(p, forte) == 48, "peças que dão Vigor ou vida aumentam a vida, e não a cura");
        Usa(p, Mundo.ITEM_ID_ALIANCA_DA_CARAVANA);
        Verificar(p.Jogador.Cura == 30 && Bebe(p, fraca) == 41 && Bebe(p, forte) == 62, "a aliança soma os seus 30% à cura do nível (105 x 30% e 45% x 1,3)");
        Usa(p, Mundo.ITEM_ID_VIDRO_DA_JANELA);
        Verificar(p.Jogador.Cura == 50 && Bebe(p, fraca) == 48 && Bebe(p, forte) == 71 && p.Jogador.CuraCom(forte) == 71, "e o vidro mais 20%; o que se mostra é o que se recebe");
        p.Jogador.VidaAtual = p.Jogador.VidaMaximaEfetiva - 3;
        p.Jogador.AdicioneItemAoInventario(forte);
        p.PassaTempo(p.EsperaDaPocao);
        p.UsarPocao(forte);
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "sem passar da vida máxima");

        // A tecla automática conta em vida, e não em porcentagem
        p = Nova(12, 33);
        foreach (var pocao in new[] { fraca, forte })
            p.Jogador.AdicioneItemAoInventario(pocao);
        int cheia = p.Jogador.VidaMaximaEfetiva;
        p.Jogador.VidaAtual = cheia - 32;
        Verificar(p.PocaoIndicada == fraca, "com 270 de vida, faltando os 32 que a comum cura, é ela");
        p.Jogador.VidaAtual = cheia - 33;
        Verificar(cheia == 270 && p.PocaoIndicada == forte, "faltando 33 (12% da vida), a comum já não basta: a encorpada");
        Usa(p, Mundo.ITEM_ID_ALIANCA_DA_CARAVANA);
        p.Jogador.VidaAtual = p.Jogador.VidaMaximaEfetiva - 41;
        Verificar(p.PocaoIndicada == fraca, "com a aliança, a comum basta até faltarem 41");
        p.Jogador.VidaAtual--;
        Verificar(p.PocaoIndicada == forte, "e não até 42");
    }

    static void VagasDeConsumivel()
    {
        Cabecalho("As vagas de consumível (Fase 20-B)");
        const int Auto = Jogador.MelhorCura;
        var (fraca, forte) = ((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA), (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        static string Vagas(Partida q) => $"{q.EscolhaDaVaga(0)},{q.EscolhaDaVaga(1)}";
        static string Bolsa(Partida q) => string.Join(" ", q.Jogador.Inventario.Select(ii => $"{ii.Detalhes.ID}x{ii.Quantidade}"));

        var p = NovaPartida();
        Verificar(Vagas(p) == $"{Auto},0" && p.ConsumivelDaVaga(0) == fraca && p.ConsumivelDaVaga(1) == null, "de início, a primeira escolhe sozinha e a segunda está vazia");
        Verificar(!p.DefinirConsumivel(1, fraca.ID) && !p.DefinirConsumivel(1, Mundo.ITEM_ID_ESPADA_ENFERRUJADA) && !p.DefinirConsumivel(1, 9999) && !p.DefinirConsumivel(1, -7)
            && !p.DefinirConsumivel(2, Auto) && !p.DefinirConsumivel(-1, 0) && Vagas(p) == $"{Auto},0", "o que ele não tem, o que não se consome e o que não existe não entram");

        for (int i = 0; i < 3; i++)
        {
            p.Jogador.AdicioneItemAoInventario(fraca);
            p.Jogador.AdicioneItemAoInventario(forte);
        }
        string bolsa = Bolsa(p);
        Verificar(p.DefinirConsumivel(1, forte.ID) && Vagas(p) == $"{Auto},{forte.ID}", "a encorpada na segunda");
        Verificar(p.DefinirConsumivel(0, forte.ID) && Vagas(p) == $"{forte.ID},{Auto}", "pedida na outra, as duas trocam: nunca se repete");
        Verificar(p.DefinirConsumivel(0, forte.ID) && Vagas(p) == $"{forte.ID},{Auto}", "na mesma, nada muda");
        Verificar(p.DefinirConsumivel(1, fraca.ID) && p.DefinirConsumivel(0, 0) && Vagas(p) == $"0,{fraca.ID}", "substitui-se e esvazia-se");
        Verificar(p.DefinirConsumivel(0, forte.ID) && Bolsa(p) == bolsa, "e nada disso gasta nem cria itens");

        // Usar: cada tecla a sua, e uma recarga só
        p.Jogador.VidaAtual = 49; // a automática pouparia a encorpada; a vaga fixa obedece
        p.UsarConsumivel(p.ConsumivelDaVaga(0));
        Verificar(p.Quantidade(forte) == 2 && p.Quantidade(fraca) == 3 && p.RecargaDe(forte) == 5 && p.RecargaDe(fraca) == 5 && p.EsperaDe(fraca) == 5, "a vaga fixa bebe a escolhida, e as duas esperam 5 s");
        p.Jogador.VidaAtual = 1;
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(1)).Single().Contains("Ainda é cedo") && p.Quantidade(fraca) == 3, "a outra tecla não contorna a espera");
        p.DefinirConsumivel(0, fraca.ID);
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(0)).Single().Contains("Ainda é cedo") && p.RecargaDaPocao == 5 && Vagas(p) == $"{fraca.ID},{forte.ID}", "nem trocar as vagas entre si");

        for (int i = 0; i < 2; i++)
        {
            p.PassaTempo(5);
            p.Jogador.VidaAtual = 1;
            p.UsarConsumivel(p.ConsumivelDaVaga(1));
        }
        p.PassaTempo(5);
        p.Jogador.VidaAtual = 1;
        Verificar(p.Quantidade(forte) == 0 && p.ConsumivelDaVaga(1) == forte, "acabada, a escolha fica");
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(1)).Single().Contains("não tem") && p.Jogador.VidaAtual == 1 && p.Quantidade(fraca) == 3 && p.RecargaDaPocao == 0, "e a tecla não gasta outra no lugar dela");
        p.Jogador.AdicioneItemAoInventario(forte);
        p.UsarConsumivel(p.ConsumivelDaVaga(1));
        Verificar(p.Quantidade(forte) == 0 && p.Jogador.VidaAtual > 1, "chegando outra, volta a servir");

        // Cada aventura tem as suas
        NumaPasta(pasta =>
        {
            string caminho = Path.Combine(pasta, "s.json"), outro = Path.Combine(pasta, "t.json");
            var q = NovaPartida();
            string antes = Salvamento.ParaTexto(q);
            q.DefinirConsumivel(0, 0);
            Verificar(Salvamento.ParaTexto(q) != antes, "mudar uma vaga é algo por salvar");
            p.Salvar(caminho);
            q.Salvar(outro);
            var r = NovaPartida();
            Verificar(r.Carregar(caminho) && Vagas(r) == $"{fraca.ID},{forte.ID}" && r.Quantidade(forte) == 0, "o save guarda as vagas, mesmo a do que acabou");
            Verificar(r.Carregar(outro) && Vagas(r) == "0,0", "outra aventura tem as suas, e carregá-la não mistura");
            Verificar(Vagas(NovaPartida()) == $"{Auto},0", "e uma nova começa do início");

            string bom = File.ReadAllText(caminho);
            string Lidas(string valor, int? versao = null)
            {
                var json = JsonNode.Parse(bom).AsObject();
                json.Remove("Consumiveis");
                if (valor != null)
                    json["Consumiveis"] = JsonNode.Parse(valor);
                if (versao is { } v)
                    json["Versao"] = v;
                File.WriteAllText(caminho, json.ToJsonString());
                var s = NovaPartida();
                return s.Carregar(caminho) ? Vagas(s) : "recusado";
            }
            Verificar(Lidas(null) == $"{Auto},0" && Lidas(null, 7) == $"{Auto},0", "um save sem vagas joga como sempre: a tecla escolhe sozinha");
            Verificar(Lidas("[9999,1]") == "0,0" && Lidas($"[{fraca.ID},{fraca.ID},{forte.ID}]") == $"{fraca.ID},0" && Lidas("[]") == "0,0", "o que não serve sai da vaga, e a aventura abre");
        });
    }

    // Achado da revisão da Fase 20: carregar trocava o conjunto de quem guardou a própria arma
    static void MaosVaziasNoSave()
    {
        Cabecalho("De mãos vazias, salvar e carregar");
        NumaPasta(pasta =>
        {
            string caminho = Path.Combine(pasta, "s.json");
            var p = NovaPartida();
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
            p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), new Lugar(Slot.MaoPrincipal, 2));
            p.Guardar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA));
            p.Salvar(caminho);
            var q = NovaPartida();
            Verificar(q.Carregar(caminho) && q.Jogador.ConjuntoAtivo == 1 && q.ArmaSelecionada.ID == 0 && q.Pronto(2), "o conjunto vazio que ele escolheu continua em uso");
            Verificar(Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p), "e a aventura volta igual");
        });
    }

    static void RecargaDasPocoes()
    {
        Cabecalho("A recarga das poções (Fase 20-B)");
        var (fraca, forte) = ((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA), (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        Partida Bebeu(PocaoCura qual)
        {
            var nova = NovaPartida();
            for (int i = 0; i < 5; i++)
            {
                nova.Jogador.AdicioneItemAoInventario(fraca);
                nova.Jogador.AdicioneItemAoInventario(forte);
            }
            nova.Jogador.VidaAtual = 1;
            nova.UsarPocao(qual);
            nova.Jogador.VidaAtual = 1;
            nova.Folego = 0;
            return nova;
        }
        // Recusada: nada muda, nem o que falta esperar
        bool Recusa(Partida q, PocaoCura qual)
        {
            int comuns = Da(q, fraca.ID).Quantidade, encorpadas = Da(q, forte.ID).Quantidade, vida = q.Jogador.VidaAtual;
            double falta = q.RecargaDaPocao, folego = q.Folego;
            return q.UsarPocao(qual).Single().Contains("Ainda é cedo") && Da(q, fraca.ID).Quantidade == comuns && Da(q, forte.ID).Quantidade == encorpadas
                && q.Jogador.VidaAtual == vida && q.RecargaDaPocao == falta && q.Folego == folego;
        }

        var p = NovaPartida();
        Verificar(p.RecargaDaPocao == 0 && p.EsperaDaPocao == 5, "5 s entre uma poção e outra, e a primeira não espera");
        p.Jogador.AdicioneItemAoInventario(fraca);
        p.UsarPocao(fraca);
        Verificar(p.RecargaDaPocao == 0, "com a vida cheia, nada começa a recarregar");
        p.Jogador.VidaAtual = 1;
        p.UsarPocao(forte);
        Verificar(p.RecargaDaPocao == 0, "nem pedindo a que não se tem");

        foreach (var (primeira, nome) in new[] { (fraca, "a comum"), (forte, "a encorpada") })
        {
            p = Bebeu(primeira);
            Verificar(p.RecargaDaPocao == 5 && Recusa(p, fraca) && Recusa(p, forte), $"depois de {nome}, nenhuma das duas; a recusa não gasta, não cura e não recomeça a espera");
        }
        p.PassaTempo(4.9);
        Verificar(Recusa(p, fraca) && Recusa(p, forte), "faltando um instante, ainda não");
        p.PassaTempo(0.2);
        p.UsarPocao(fraca);
        Verificar(p.Jogador.VidaAtual == 16 && p.RecargaDaPocao == 5, "passados os 5 s, cura como sempre e a espera recomeça");

        // Tentativas de contorno
        p.Jogador.VidaAtual = 1;
        p.PassaTempo(1);
        p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        p.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), new Lugar(Slot.MaoPrincipal, 2));
        p.TrocarConjunto();
        Verificar(p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA && p.RecargaDaPocao == 4 && Recusa(p, fraca), "trocar de arma não a reinicia");
        Vai(p, Mundo.LOCAL_ID_PRACA);
        Verificar(p.RecargaDaPocao == 4 && Recusa(p, forte), "nem mudar de lugar");
        p.Jogador.Ouro = 100;
        Vai(p, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        p.Comprar(fraca);
        Verificar(Recusa(p, fraca), "nem comprar outra");

        string bebido = Salvamento.ParaTexto(p);
        NumaPasta(pasta =>
        {
            string caminho = Path.Combine(pasta, "s.json");
            p.Salvar(caminho);
            var q = NovaPartida();
            Verificar(q.Carregar(caminho) && q.RecargaDaPocao == 4 && Recusa(q, fraca) && Recusa(q, forte), "nem salvar e carregar, numa partida nova");
            Verificar(p.Carregar(caminho) && p.RecargaDaPocao == 4, "ou na mesma");
            p.PassaTempo(10);
            Verificar(p.RecargaDaPocao == 0 && Salvamento.ParaTexto(p) == bebido, "o tempo que passa não é progresso por salvar");

            string bom = File.ReadAllText(caminho);
            double Lida(string valor)
            {
                var json = JsonNode.Parse(bom).AsObject();
                json.Remove("RecargaDaPocao");
                if (valor != null)
                    json["RecargaDaPocao"] = JsonNode.Parse(valor);
                File.WriteAllText(caminho, json.ToJsonString());
                var r = NovaPartida();
                return r.Carregar(caminho) ? r.RecargaDaPocao : -1;
            }
            Verificar(Lida(null) == 0, "um save anterior à recarga abre pronto para beber");
            Verificar(Lida("9999") == 5 && Lida("-5") == 0, "e um valor impossível não prende ninguém");
        });

        // O que a zera: o descanso, a Casa e a morte, que já devolvem a vida inteira
        p = Bebeu(fraca);
        Vai(p, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA);
        Verificar(p.RecargaDaPocao == 0 && p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "chegar em casa recupera de tudo");
        p = Bebeu(fraca);
        p.Dormir();
        Verificar(p.RecargaDaPocao == 0, "dormir também");
        p = Bebeu(fraca);
        IrParaJardim(p);
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(p.UltimaMorte != null && p.RecargaDaPocao == 0, "e quem cai acorda sem espera");
    }

    static void SocorroEntreMonstros()
    {
        Cabecalho("O Acendedor socorre os seus");
        var p = DepoisDoSino();
        Vai(p, Mundo.LOCAL_ID_LADEIRA);
        var acendedor = p.MonstrosAtuais.First(m => m.ID == Mundo.MONSTRO_ID_ACENDEDOR);
        var vigias = p.MonstrosAtuais.Where(m => m.Encontro == "pedágio" && m != acendedor).ToList();
        Verificar(p.QuemSocorrer(acendedor) == null && p.Socorrer(acendedor, null) == null, "sem feridos, não há a quem acudir");
        p.MonstrosAtuais.First(m => m.Encontro == "terraço").VidaAtual = 1;
        Verificar(p.QuemSocorrer(acendedor) == null, "nem conta quem é de outro encontro");
        (vigias[0].VidaAtual, vigias[1].VidaAtual) = (70, 40);
        Verificar(p.QuemSocorrer(acendedor) == vigias[1], "escolhe o mais ferido");
        vigias[0].VidaAtual = 20;
        Verificar(p.Socorrer(acendedor, vigias[1]) == vigias[1] && vigias[1].VidaAtual == 75 && vigias[0].VidaAtual == 20, "e cura quem escolheu, mesmo que outro piore no meio");
        p.Socorrer(acendedor, vigias[1]);
        Verificar(vigias[1].VidaAtual == vigias[1].VidaMaxima, "sem passar da vida máxima");
        acendedor.VidaAtual = 1;
        Verificar(p.Socorrer(acendedor, acendedor) == null, "e não a si mesmo");
        vigias[0].VidaAtual = 10;
        p.AtaqueDoJogador(p.ArmaSelecionada, acendedor);
        Verificar(p.Socorrer(acendedor, vigias[0]) == null && vigias[0].VidaAtual == 10 && p.Socorrer(vigias[0], vigias[1]) == null, "derrotado, não acode ninguém");
    }

    static void MapaEObjetivos()
    {
        Cabecalho("O que o mapa sabe");
        var p = NovaPartida();
        Verificar(p.Jogador.Visitados.SetEquals(new[] { Mundo.LOCAL_ID_CASA }), "no começo, só a Casa");
        IrParaCabana(p);
        var ratos = p.Jogador.Quests.Single();
        Verificar(p.Jogador.Visitados.Count == 3 && p.DestinoDe(ratos).ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "andar revela, e a quest aponta para os ratos");
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        Verificar(p.DestinoDe(ratos).ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "com tudo na mão, aponta para quem a deu");
        IrParaCabana(p);
        Verificar(p.DestinoDe(ratos) == null, "concluída, não aponta para nada");
        Verificar(Mundo.Quests.SelectMany(q => q.Feitos).All(f => Mundo.LocalDoFeito(f.Feito) != null), "todo objetivo de quest acontece em algum lugar");
        p = DepoisDoSino();
        Vai(p, Mundo.LOCAL_ID_LADEIRA);
        Verificar(p.DestinoDe(p.Jogador.Quests.Last()).ID == Mundo.LOCAL_ID_FAROL && !p.Jogador.Visitados.Contains(Mundo.LOCAL_ID_FAROL), "a luz do vale aponta para o Farol antes de se chegar a ele");
    }

    static void SaveDaVersao7() => NumaPasta(pasta =>
    {
        Cabecalho("O save da v0.6.0-alpha");
        string caminho = Path.Combine(pasta, "s.json");
        string Versao7(Partida de)
        {
            de.Salvar(caminho);
            var json = JsonNode.Parse(File.ReadAllText(caminho)).AsObject();
            json.Remove("Visitados");
            json["Versao"] = 7;
            File.WriteAllText(caminho, json.ToJsonString());
            return File.ReadAllText(caminho);
        }
        var p = DepoisDoSino();
        p.Jogador.Ouro = 432;
        p.Vestir((Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_MANTO_DA_LOBA));
        string v7 = Versao7(p);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && Aqui(q) == Mundo.LOCAL_ID_CAMPANARIO && Posses(q) == Posses(p) && q.Jogador.Ouro == 432 && q.Jogador.Feitos.SetEquals(p.Jogador.Feitos), "quem tocou o sino volta a Campanário com tudo");
        Verificar(Enumerable.Range(1, 11).Append(13).All(q.Jogador.Visitados.Contains) && !q.Jogador.Visitados.Contains(Mundo.LOCAL_ID_BREJO_DO_VAU) && !q.Jogador.Visitados.Contains(Mundo.LOCAL_ID_LADEIRA), "o mapa se deduz do que ele fez, sem inventar o Brejo");
        Vai(q, Mundo.LOCAL_ID_LADEIRA);
        Verificar(Aqui(q) == Mundo.LOCAL_ID_LADEIRA && q.Jogador.TemEstaQuest(Mundo.QuestPorID(Mundo.QUEST_ID_LUZ_DO_VALE)), "e o vale já está aberto para ele");
        Verificar(q.Salvar(caminho) && File.ReadAllText(caminho + ".v7") == v7 && NovaPartida().Carregar(caminho), "ao salvar, o original da versão 7 fica guardado");
        var novo = NovaPartida();
        IrParaCabana(novo);
        Versao7(novo);
        Verificar(q.Carregar(caminho) && q.Jogador.Visitados.SetEquals(new[] { Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS }), "quem mal saiu de casa só conhece a vizinhança");
        string atual = File.ReadAllText(caminho).Replace("\"Versao\":7", "\"Versao\":8").Replace("\"RefugioId\"", "\"Visitados\":[2,999,2],\"RefugioId\"");
        File.WriteAllText(caminho, atual);
        Verificar(q.Carregar(caminho) && q.Jogador.Visitados.SetEquals(new[] { Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS }), "um lugar que não existe é esquecido, e a aventura abre");
    });
}
