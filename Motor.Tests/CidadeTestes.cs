using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 21: a Soleira. A descida do Alto, as histórias, as lojas do Pátio, o atalho e o save
static partial class Program
{
    // Quem tirou o pano do último espelho: o fim do Ato I, como um save da v0.7.0-alpha
    static Partida DepoisDoAtoI()
    {
        var p = DepoisDoSino();
        Vai(p, Mundo.LOCAL_ID_LADEIRA, Mundo.LOCAL_ID_FAROL, Mundo.LOCAL_ID_RIBEIRA);
        Derrota(p, m => m.Encontro is "torre" or "moinho");
        p.Examinar(Achado(Mundo.ACHADO_ID_TEO));
        Vai(p, Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Derrota(p, _ => true);
        p.Examinar(Achado(Mundo.ACHADO_ID_ESPELHO_DA_PONTE));
        Vai(p, Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        return p;
    }

    static void JornadaDaCidade()
    {
        Cabecalho("A Soleira, do portão à janela");
        var soleira = Mundo.LocalPorID(Mundo.LOCAL_ID_SOLEIRA);
        var p = DepoisDoAtoI();
        var j = p.Jogador;
        Verificar(p.MoverPara(soleira).Single().Contains("bruma") && Aqui(p) == Mundo.LOCAL_ID_ALTO_DA_VIGIA && p.TrancaDaqui(soleira) == null && !p.Existe(Achado(Mundo.ACHADO_ID_DESCIDA)), "antes de ver a Cidade, não há por onde descer");
        p.Examinar(Achado(Mundo.ACHADO_ID_CIDADE));
        var janela = Mundo.QuestPorID(Mundo.QUEST_ID_JANELA);
        Console.WriteLine($"  (nível ao fim do Ato I: {j.Level})");
        Verificar(!j.TemEstaQuest(janela), "ver a Cidade não começa a quest sozinho");
        p.Examinar(Achado(Mundo.ACHADO_ID_DESCIDA));
        Verificar(j.TemEstaQuest(janela), "a trilha a começa");
        Vai(p, Mundo.LOCAL_ID_SOLEIRA);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_SOLEIRA && j.Fez(Mundo.FEITO_ID_ENTROU_NA_CIDADE) && p.MonstrosAtuais.Count == 0, "e ela leva à Soleira, sem inimigos");
        Vai(p, Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_ALTO_DA_VIGIA, "de onde se sai quando se quer");

        // Quem não parou para ler a trilha não perde a quest
        var direto = DepoisDoAtoI();
        direto.Examinar(Achado(Mundo.ACHADO_ID_CIDADE));
        Vai(direto, Mundo.LOCAL_ID_SOLEIRA);
        Verificar(direto.Jogador.TemEstaQuest(janela) && Mundo.LocalPorID(Mundo.LOCAL_ID_SOLEIRA).QuestDisponivelAqui == janela, "entrar direto também a começa");

        Vai(p, Mundo.LOCAL_ID_SOLEIRA);
        var rua = Mundo.LocalPorID(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Verificar(p.MoverPara(rua).Single().Contains("tapume") && !p.Existe(Achado(Mundo.ACHADO_ID_BALTAZAR)), "a rua está fechada, e Baltazar só fala do pão a quem sabe dele");
        p.Examinar(Achado(Mundo.ACHADO_ID_AMALIA));
        p.Examinar(Achado(Mundo.ACHADO_ID_BALTAZAR));
        foreach (int id in new[] { Mundo.ACHADO_ID_EULALIA, Mundo.ACHADO_ID_ZENOBIA, Mundo.ACHADO_ID_ODILA, Mundo.ACHADO_ID_ABEL })
            p.Examinar(Achado(id));
        var lanterna = Achado(Mundo.ACHADO_ID_ABEL_ACENDE);
        Verificar(p.Impedido(lanterna) && p.Examinar(lanterna).Count == 0 && !p.Existe(Achado(Mundo.ACHADO_ID_EULALIA_ESCREVE)), "Abel e Eulália esperam o que ficou na rua");

        Vai(p, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_RUA_DAS_CANDEIAS && p.MonstrosAtuais.Count(m => m.ID == Mundo.MONSTRO_ID_APAGADOR) >= 6, "tirado o tapume, a rua, com a ronda");
        Verificar(p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_JANELA)).Single().Contains("Mestre da Ronda") && p.Impedido(Achado(Mundo.ACHADO_ID_OFICINA_DE_ABEL)), "o Mestre guarda a casa, e a ronda, a oficina");
        Derrota(p, _ => true);
        foreach (int id in new[] { Mundo.ACHADO_ID_OFICINA_DE_ABEL, Mundo.ACHADO_ID_DIARIO_DA_RUA, Mundo.ACHADO_ID_ARMARIO_DA_RONDA })
            p.Examinar(Achado(id));
        Verificar(TemItem(p, Mundo.ITEM_ID_VARA_DA_RONDA, 1) && TemItem(p, Mundo.ITEM_ID_SOBRETUDO, 1) && TemItem(p, Mundo.ITEM_ID_LANTERNA_DE_PAPEL, 1), "a vara, o sobretudo e a lanterna");
        Vai(p, Mundo.LOCAL_ID_CASA_DA_JANELA);
        p.Examinar(Achado(Mundo.ACHADO_ID_LINA));
        Verificar(j.QuestEstaCompletada(janela) && TemItem(p, Mundo.ITEM_ID_VIDRO_DA_JANELA, 1) && TemItem(p, Mundo.ITEM_ID_CARTA_DE_LINA, 1), "Lina, a sétima, encerra a busca da janela e manda a carta");
        Console.WriteLine($"  (nível à janela: {j.Level})");

        Vai(p, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Verificar(p.MonstrosAtuais.Count == 0, "sem descanso, a ronda não volta");
        Vai(p, Mundo.LOCAL_ID_SOLEIRA);
        p.Examinar(lanterna);
        p.Examinar(Achado(Mundo.ACHADO_ID_EULALIA_ESCREVE));
        Verificar(j.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_LANTERNA)) && TemItem(p, Mundo.ITEM_ID_LANTERNA_DE_PAPEL, 0) && TemItem(p, Mundo.ITEM_ID_BROCHE_DA_SOLEIRA, 1), "Abel acende a lanterna");
        Verificar(j.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_VERSOES)), "e Eulália tem a quarta versão");

        // O atalho, e as notícias ao Farol
        Vai(p, Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        var farol = Mundo.LocalPorID(Mundo.LOCAL_ID_FAROL);
        var grade = p.TrancaDaqui(farol);
        Verificar(grade?.ID == Mundo.ACHADO_ID_COMPORTA_DA_CIDADE && p.MoverPara(farol).Single().Contains("grade"), "a grade do rio se abre do lado do Pátio");
        p.Examinar(grade);
        Vai(p, Mundo.LOCAL_ID_FAROL);
        p.Examinar(Achado(Mundo.ACHADO_ID_ANSELMO_LE));
        p.Examinar(Achado(Mundo.ACHADO_ID_QUITERIA_RESPONDE));
        Verificar(Aqui(p) == Mundo.LOCAL_ID_FAROL && j.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_CARTAS_AO_FAROL)) && TemItem(p, Mundo.ITEM_ID_CARTA_DE_LINA, 0), "Anselmo lê, e Quitéria muda a frase");
        Vai(p, Mundo.LOCAL_ID_PATIO_DOS_OFICIOS, Mundo.LOCAL_ID_SOLEIRA, Mundo.LOCAL_ID_ESTALAGEM);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_ESTALAGEM, "o rio vale nos dois sentidos");

        // A Estalagem: cama de graça, refúgio por escolha, e a ronda volta com o descanso
        int ouro = j.Ouro;
        Verificar(p.Refugio.ID != Mundo.LOCAL_ID_ESTALAGEM && p.Dormir().Count == 1 && j.Descanso > 0 && j.Ouro == ouro, "a cama é direito: dorme-se sem pagar, e sem trocar de refúgio");
        p.DefinirRefugio();
        p.Descansar();
        Vai(p, Mundo.LOCAL_ID_SOLEIRA, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Verificar(p.Refugio.ID == Mundo.LOCAL_ID_ESTALAGEM && p.MonstrosAtuais.Any(m => m.ID == Mundo.MONSTRO_ID_APAGADOR) && p.MonstrosAtuais.All(m => !m.Unico), "descansando, voltam os apagadores, não o Mestre");
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_ESTALAGEM && j.Fez(Mundo.ACHADO_ID_LINA), "quem cai na rua acorda na Estalagem");
        Verificar(Mundo.Achados.Where(a => a.LocalID >= Mundo.LOCAL_ID_SOLEIRA).All(a => a.Quest == null || j.TemEstaQuest(a.Quest)), "nenhuma quest da Cidade ficou sem começar");
    }

    static void ComercioDaCidade()
    {
        Cabecalho("As lojas da Cidade");
        var p = NovaPartida();
        var j = p.Jogador;
        Item Do(int id) => Mundo.ItemPorID(id);
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        j.Ouro = 5000;
        Verificar(j.LocalAtual.Lojas.Count == 3 && j.LocalAtual.Lojas.SelectMany(l => l.Itens).All(i => i.Preco > 0), "três balcões no Pátio, e tudo tem preço");
        foreach (var item in j.LocalAtual.Lojas.SelectMany(l => l.Itens))
            p.Comprar(item);
        Verificar(j.LocalAtual.Lojas.SelectMany(l => l.Itens).All(j.Tem) && j.Ouro == 5000 - j.LocalAtual.Lojas.SelectMany(l => l.Itens).Sum(i => i.Preco), "compra-se em cada um");
        int ouro = j.Ouro;
        p.Comprar(Do(Mundo.ITEM_ID_FACA_DE_CACA));
        Verificar(j.Ouro == ouro && !j.Tem(Do(Mundo.ITEM_ID_FACA_DE_CACA)), "e só o que há neles");
        j.AdicioneItemAoInventario(Do(Mundo.ITEM_ID_PAVIO));
        p.VenderLembrancas();
        Verificar(j.Tem(Do(Mundo.ITEM_ID_PAVIO)), "o pavio agora é material: vender tudo o poupa");
        p.Vender(Do(Mundo.ITEM_ID_PAVIO), 1);
        Verificar(j.Ouro == ouro + Do(Mundo.ITEM_ID_PAVIO).Preco && !j.Tem(Do(Mundo.ITEM_ID_PAVIO)), "Mirela compra materiais");
        j.Forca += 3;
        p.RedistribuirPontos();
        Verificar(j.LocalAtual.Lojas.Count(l => l.RedistribuiPontos) == 1, "e Olavo redistribui, como a alquimista do povoado");

        // Nada do que a Cidade dá torna inútil o que se trouxe do vale
        var (cutelo, vara, espada, pique) = ((Arma)Do(Mundo.ITEM_ID_CUTELO), (Arma)Do(Mundo.ITEM_ID_VARA_DA_RONDA), (Arma)Do(Mundo.ITEM_ID_ESPADA_DA_PATRULHA), (Arma)Do(Mundo.ITEM_ID_PIQUE_DA_PONTE));
        Verificar(cutelo.DanoMaximo + cutelo.DanoMinimo > espada.DanoMaximo + espada.DanoMinimo && cutelo.AlvosMaximos < espada.AlvosMaximos, "o Cutelo fere mais, e menos gente");
        Verificar(vara.Alcance > pique.Alcance && vara.DanoMaximo + vara.DanoMinimo < pique.DanoMaximo + pique.DanoMinimo, "a Vara alcança mais, e fere menos");
        var sobretudo = (Armadura)Do(Mundo.ITEM_ID_SOBRETUDO);
        Verificar(sobretudo.Protecao < ((Armadura)Do(Mundo.ITEM_ID_BRIGANDINA)).Protecao && sobretudo.Protecao > ((Armadura)Do(Mundo.ITEM_ID_CASACO_DE_ASAS)).Protecao, "o Sobretudo fica entre a Brigandina e o Casaco");
        Verificar(j.LocalAtual.Lojas.SelectMany(l => l.Itens).Concat(Mundo.Quests.Select(q => q.ItemRecompensa)).OfType<Equipamento>().All(e => e.NivelExigido <= 10), "nada exige mais nível do que se tem ao chegar");
    }

    static void SaveDaCidade() => NumaPasta(pasta =>
    {
        Cabecalho("O save da v0.7.0-alpha na Cidade");
        string caminho = Path.Combine(pasta, "s.json");
        var p = DepoisDoAtoI();
        p.Examinar(Achado(Mundo.ACHADO_ID_CIDADE));
        p.Salvar(caminho);
        var json = JsonNode.Parse(File.ReadAllText(caminho));
        json["Versao"] = 8;
        string v8 = json.ToJsonString();
        File.WriteAllText(caminho, v8);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && Aqui(q) == Mundo.LOCAL_ID_ALTO_DA_VIGIA && Posses(q) == Posses(p) && q.Existe(Achado(Mundo.ACHADO_ID_DESCIDA)), "quem terminou o Ato I volta ao Alto, e a trilha está lá");
        Vai(q, Mundo.LOCAL_ID_SOLEIRA);
        foreach (int id in new[] { Mundo.ACHADO_ID_AMALIA, Mundo.ACHADO_ID_BALTAZAR, Mundo.ACHADO_ID_ABEL })
            q.Examinar(Achado(id));
        Vai(q, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Derrota(q, m => m.Encontro == "oficinas");
        q.Examinar(Achado(Mundo.ACHADO_ID_OFICINA_DE_ABEL));
        Vai(q, Mundo.LOCAL_ID_SOLEIRA, Mundo.LOCAL_ID_ESTALAGEM);
        q.DefinirRefugio();
        Verificar(q.Salvar(caminho) && File.ReadAllText(caminho + ".v8") == v8, "ao salvar, o original da versão 8 fica guardado");
        var r = NovaPartida();
        Verificar(r.Carregar(caminho) && Aqui(r) == Mundo.LOCAL_ID_ESTALAGEM && r.Refugio.ID == Mundo.LOCAL_ID_ESTALAGEM && Posses(r) == Posses(q) && r.Jogador.Feitos.SetEquals(q.Jogador.Feitos) && r.Jogador.Visitados.SetEquals(q.Jogador.Visitados), "e a Cidade volta do save: lugar, refúgio, quests, itens e mapa");
        Verificar(r.Jogador.Quests.Count == q.Jogador.Quests.Count && r.Jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_LANTERNA_DE_PAPEL)), "com a lanterna ainda por entregar");
    });
}
