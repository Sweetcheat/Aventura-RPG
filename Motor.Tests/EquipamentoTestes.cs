using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 19-B: lugares, conjuntos de armas, comparação e save 6
static partial class Program
{
    static readonly Lugar Torso = new Lugar(Slot.Torso);
    static Lugar Mao(int conjunto) => new Lugar(Slot.MaoPrincipal, conjunto);

    // O que só a versão 6 tem, escrito como a 5: a arma e a armadura em uso apontadas de fora
    static void ComoAVersao5(JsonObject json)
    {
        int ativo = (int)json["ConjuntoAtivo"];
        int Em(Slot slot, int conjunto) => (int)(json["Inventario"].AsArray().FirstOrDefault(i => (int?)i["Slot"] == (int)slot && ((int?)i["Conjunto"] ?? 0) == conjunto)?["ItemId"] ?? 0);
        (json["ArmaId"], json["ArmaduraId"]) = (Em(Slot.MaoPrincipal, ativo), Em(Slot.Torso, 0));
        foreach (var item in json["Inventario"].AsArray())
        {
            item.AsObject().Remove("Slot");
            item.AsObject().Remove("Conjunto");
        }
        foreach (string novo in new[] { "ConjuntoAtivo", "Habilidades", "Atalhos", "Folego", "Recargas", "Visitados" })
            json.Remove(novo);
        json["Versao"] = 5;
    }

    static InventarioItem Da(Partida p, int itemId) => p.Jogador.Inventario.First(ii => ii.Detalhes.ID == itemId);

    // Onde está cada coisa, e quantas há: o que nunca pode mudar por acidente
    static string Posses(Partida p) => string.Join(" ", p.Jogador.Inventario.Where(ii => ii.Quantidade > 0).GroupBy(ii => ii.Detalhes.ID).OrderBy(g => g.Key).Select(g => $"{g.Key}x{g.Sum(ii => ii.Quantidade)}"));

    static Partida ComTudo()
    {
        var p = NovaPartida();
        foreach (var item in Mundo.Itens.OfType<Equipamento>().Where(e => !p.Jogador.Tem(e)))
            p.Jogador.AdicioneItemAoInventario(item);
        return p;
    }

    // Nenhum lugar com duas peças, nenhuma peça onde não cabe
    static bool Coerentes(Partida p)
    {
        var equipadas = p.Jogador.Inventario.Where(ii => ii.Lugar != null).ToList();
        return equipadas.Select(ii => ii.Lugar).Distinct().Count() == equipadas.Count && equipadas.All(ii => ii.Quantidade == 1 && ((Equipamento)ii.Detalhes).Cabe(ii.Lugar.Value));
    }

    static void RegrasDosLugares()
    {
        Cabecalho("Equipar, guardar e substituir");
        var p = ComTudo();
        var j = p.Jogador;
        string posses = Posses(p);
        var (gibao, cota) = (Da(p, Mundo.ITEM_ID_GIBAO_DE_COURO), Da(p, Mundo.ITEM_ID_COTA_REMENDADA));
        Verificar(Mundo.Lugares.SequenceEqual(new[] { Torso, Mao(1), Mao(2), Mao(3), new Lugar(Slot.MaoSecundaria, 1), new Lugar(Slot.MaoSecundaria, 2), new Lugar(Slot.Amuleto), new Lugar(Slot.Anel) }), "só existem os lugares que alguma peça ocupa: torso, dois conjuntos com as suas duas mãos, o do arco, amuleto e anel");

        p.Equipar(gibao, Torso);
        Verificar(j.Armadura == gibao.Detalhes && j.Protecao == 2, "vestida, protege");
        p.Equipar(cota, Torso);
        Verificar(j.Protecao == 5 && gibao.Lugar == null && j.Inventario.Contains(gibao), "a de antes volta à mochila, e a proteção não se soma");
        Verificar(p.Equipar(cota, Torso).Count == 0 && cota.Lugar == Torso, "equipar no mesmo lugar não faz nada");
        foreach (var errado in new[] { Mao(1), new Lugar(Slot.Cabeca), new Lugar(Slot.Torso, 1), new Lugar((Slot)77) })
            Verificar(p.Equipar(cota, errado).Single().Contains("não serve") && cota.Lugar == Torso, $"não cabe em {errado.Slot} {errado.Conjunto}, e fica onde estava");
        foreach (var errado in new[] { Mao(0), Mao(3), Mao(4), Mao(-1), Torso })
            Verificar(p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), errado).Single().Contains("não serve"), $"nem um porrete em {errado.Slot} {errado.Conjunto}");
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        Verificar(p.Equipar(Da(p, Mundo.ITEM_ID_POCAO_DE_CURA), Torso).Single().Contains("não serve"), "nem uma poção no torso");
        var alheio = new InventarioItem(Mundo.ItemPorID(Mundo.ITEM_ID_GIBAO_DE_COURO), 1);
        Verificar(p.Equipar(alheio, Torso).Single().Contains("não tem") && alheio.Lugar == null && cota.Lugar == Torso, "nem o que não é do jogador");
        p.Guardar(cota);
        Verificar(j.Protecao == 0 && j.Armadura == null && j.Inventario.Contains(cota) && p.Guardar(cota).Count == 0, "guardada, não protege e continua do jogador");
        Verificar(Posses(p).Replace(" 7x1", "") == posses, "no fim, ele tem exatamente o que tinha");
        posses = Posses(p);

        // Mil gestos ao acaso: nada some, nada se duplica
        var sorte = new Random(5);
        var lugares = Mundo.Lugares.ToList();
        bool certo = true;
        for (int i = 0; i < 1000; i++)
        {
            var item = j.Inventario[sorte.Next(j.Inventario.Count)];
            switch (sorte.Next(5))
            {
                case 0: p.Guardar(item); break;
                case 1: p.TrocarConjunto(); break;
                case 2 when item.Detalhes is Arma arma: p.SelecionarArma(arma); break;
                case 3 when item.Detalhes is Armadura armadura: p.Vestir(armadura); break;
                default: p.Equipar(item, lugares[sorte.Next(lugares.Count)]); break;
            }
            certo &= Coerentes(p) && Posses(p) == posses && j.Arma != null;
        }
        Verificar(certo, "mil trocas ao acaso: cada peça num lugar só, e as posses são sempre as mesmas");

        // Morte e comércio respeitam o que está equipado
        p.Equipar(cota, Torso);
        p.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        IrParaJardim(p);
        string Onde() => string.Join(" ", j.Inventario.Where(ii => ii.Detalhes is Equipamento).Select(ii => $"{ii.Detalhes.ID}:{ii.Lugar}"));
        string onde = Onde();
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(p.UltimaMorte != null && Onde() == onde
            && cota.Lugar == Torso && p.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE, "cair em combate não desequipa nada");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        string antes = Posses(p);
        p.VenderLembrancas();
        Verificar(Posses(p) == antes && j.Inventario.All(ii => ii.Detalhes is not Equipamento || j.QuantidadeVendavel(ii.Detalhes) == 0), "o mercador não leva equipamento, em uso ou guardado");
    }

    static void RegrasDosConjuntos()
    {
        Cabecalho("Dois conjuntos de armas");
        var p = NovaPartida();
        var j = p.Jogador;
        Verificar(j.ConjuntoAtivo == 1 && Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA).Lugar == Mao(1) && !p.Pronto(2), "começa com a espada no conjunto 1");
        Verificar(p.TrocarConjunto().Count == 1 && j.ConjuntoAtivo == 1 && p.AtivarConjunto(2).Single().Contains("vazio") && p.AtivarConjunto(3).Single().Contains("vazio") && p.AtivarConjunto(9).Count == 1 && j.ConjuntoAtivo == 1,
            "um conjunto vazio não se ativa: a tecla nunca desarma");

        // A primeira quest dá o Porrete
        IrParaCabana(p);
        for (int i = 0; i < 3; i++)
            j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(Da(p, Mundo.ITEM_ID_PORRETE).Lugar == Mao(2) && p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "uma arma nova ocupa o conjunto vazio, sem mudar a que está em uso");
        var espada = j.Estatisticas;
        Verificar(p.TrocarConjunto().Single() == "Conjunto 2: Porrete." + Environment.NewLine && j.ConjuntoAtivo == 2 && j.Estatisticas != espada, "trocar muda a arma e os números");
        p.TrocarConjunto();
        Verificar(j.Estatisticas == espada, "e destrocar os devolve, exatos");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        j.Ouro = 100;
        p.Comprar(Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        var faca = Da(p, Mundo.ITEM_ID_FACA_DE_CACA);
        Verificar(faca.Lugar == null, "sem conjunto vazio, a arma nova fica na mochila");

        // A do conjunto parado não ajuda: a Faca dá crítico
        int critico = j.CriticoCom(p.ArmaSelecionada);
        p.Equipar(faca, Mao(2));
        Verificar(j.CriticoCom(p.ArmaSelecionada) == critico && j.Estatisticas == espada && Da(p, Mundo.ITEM_ID_PORRETE).Lugar == null, "a arma do conjunto parado não vale nada, e a que saiu dele foi guardada");
        p.Equipar(faca, Mao(1));
        Verificar(faca.Lugar == Mao(1) && Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA).Lugar == Mao(2) && p.ArmaSelecionada == faca.Detalhes, "entre conjuntos, as duas trocam de lugar");

        // Mãos vazias
        p.Guardar(faca);
        Verificar(p.ArmaSelecionada == Mundo.MaosVazias && j.Estatisticas.DanoMaximo < espada.DanoMaximo && j.IntervaloCom(p.ArmaSelecionada) > 0, "guardada a arma em uso, restam as mãos");
        var rato = p.MonstrosAtuais[0];
        int vida = rato.VidaAtual;
        p.AtaqueDoJogador(p.ArmaSelecionada, rato);
        Verificar(rato.VidaAtual < vida, "que ainda batem");
        p.PassaTempo(Partida.TempoDeCombate); // em combate, não se rearrumam os conjuntos
        Verificar(Mundo.Itens.OfType<Arma>().All(a => new[] { 5, 20, 80 }.All(f => { j.Forca = j.Agilidade = j.Inteligencia = f; return j.DanoPorSegundoCom(a) > j.DanoPorSegundoCom(Mundo.MaosVazias); })), "e nunca são melhores que uma arma");
        j.Forca = j.Agilidade = Jogador.AtributoInicial;
        p.TrocarConjunto();
        Verificar(j.ConjuntoAtivo == 2 && p.TrocarConjunto().Single().Contains("Não há") && j.ConjuntoAtivo == 2, "a tecla sai das mãos vazias, e não volta a elas");
        p.SelecionarArma((Arma)faca.Detalhes);
        Verificar(faca.Lugar == Mao(2) && j.ConjuntoAtivo == 2, "empunhar da mochila usa o conjunto ativo");
        p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(1));
        p.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        Verificar(j.ConjuntoAtivo == 1 && faca.Lugar == Mao(2), "empunhar a que está no outro conjunto passa para ele");
    }

    static void RegrasDaComparacao()
    {
        Cabecalho("Comparar antes de trocar");
        var p = ComTudo();
        var j = p.Jogador;
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(20); // para poder usar tudo
        j.Forca = j.Agilidade = j.Vigor = j.Inteligencia = 15;
        p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
        p.Equipar(Da(p, Mundo.ITEM_ID_ARCO_CURTO), Mao(3));
        p.Equipar(Da(p, Mundo.ITEM_ID_GIBAO_DE_COURO), Torso);
        bool certo = true;
        foreach (var item in j.Inventario.Where(ii => ii.Detalhes is Equipamento).ToList())
            foreach (var lugar in Mundo.Lugares.Where(((Equipamento)item.Detalhes).Cabe))
            {
                // Promete o que acontece: compara, e depois equipa de verdade numa cópia
                string texto = Path.GetTempFileName();
                p.Salvar(texto);
                var q = NovaPartida();
                q.Carregar(texto);
                File.Delete(texto);
                if (lugar.NaMao)
                    q.AtivarConjunto(lugar.Conjunto);
                var (antes, depois) = j.Compara((Equipamento)item.Detalhes, lugar);
                certo &= antes == q.Jogador.Estatisticas;
                q.Equipar(Da(q, item.Detalhes.ID), lugar);
                certo &= depois == q.Jogador.Estatisticas;
            }
        Verificar(certo, "a comparação promete exatamente o que resulta de equipar, em todos os lugares");
        var (_, martelo) = j.Compara((Equipamento)Mundo.ItemPorID(Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(1));
        var (atual, _) = j.Compara((Equipamento)Mundo.ItemPorID(Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(1));
        Verificar(martelo.Alvos == 4 && martelo.GolpesPorSegundo < atual.GolpesPorSegundo && martelo.DanoPorSegundoEmGrupo > atual.DanoPorSegundoEmGrupo, "o Martelo perde em ritmo e ganha em grupo: as duas coisas aparecem");
        Verificar(Math.Abs(j.Estatisticas.DanoPorSegundo - j.DanoPorSegundoCom(p.ArmaSelecionada)) < 1e-9, "e a conta é a mesma da ficha");
    }

    // O que ainda não existe no jogo, para provar que cabe nele
    static void EquipamentosFuturos()
    {
        Cabecalho("Um elmo, um escudo, um arco e uma arma de duas mãos, só com dados");
        var elmo = new Armadura(901, "Elmo", "Elmos", 2) { Slot = Slot.Cabeca };
        var escudo = new Armadura(902, "Escudo", "Escudos", 4, -5) { Slot = Slot.MaoSecundaria };
        var arco = new Arma(903, "Arco", "Arcos", 5, 9, 1, 1, 0, 4) { ADistancia = true };
        var montante = new Arma(904, "Montante", "Montantes", 14, 20, 1.3, 3, 7, 0) { DuasMaos = true };
        var novos = new Item[] { elmo, escudo, arco, montante };
        Mundo.Itens.AddRange(novos);
        string caminho = Path.GetTempFileName();
        try
        {
            Verificar(Mundo.Lugares.SequenceEqual(new[] { new Lugar(Slot.Cabeca), Torso, Mao(1), Mao(2), Mao(3), new Lugar(Slot.MaoSecundaria, 1), new Lugar(Slot.MaoSecundaria, 2), new Lugar(Slot.Amuleto), new Lugar(Slot.Anel) }),
                "os lugares passam a existir sozinhos: cabeça, outra mão e o conjunto à distância");
            var p = ComTudo();
            var j = p.Jogador;
            string posses = Posses(p);
            p.Vestir((Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
            p.Equipar(Da(p, 901), new Lugar(Slot.Cabeca));
            Verificar(j.Protecao == 7 && j.Armadura.ID == Mundo.ITEM_ID_COTA_REMENDADA, "elmo e cota se somam");
            p.Equipar(Da(p, 902), new Lugar(Slot.MaoSecundaria, 2));
            Verificar(j.Protecao == 7, "o escudo do conjunto parado não protege");
            p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(2));
            p.TrocarConjunto();
            Verificar(j.ConjuntoAtivo == 2 && j.Protecao == 11 && Math.Abs(j.IntervaloCom(p.ArmaSelecionada) - 1.1 / 0.93) < 1e-9, "em uso, protege e pesa no ritmo");
            Verificar(p.Equipar(Da(p, 903), Mao(2)).Single().Contains("não serve"), "um arco não vai a um conjunto corpo a corpo");
            p.Equipar(Da(p, 903), Mao(3));
            p.TrocarConjunto();
            Verificar(j.ConjuntoAtivo == 3 && p.ArmaSelecionada == arco && j.Protecao == 7, "a tecla de trocar passa pelo terceiro conjunto");
            var (antes, depois) = j.Compara(montante, Mao(2));
            Verificar(antes.Protecao == 11 && depois.Protecao == 7, "a comparação sabe que duas mãos dispensam o escudo");
            p.Equipar(Da(p, 904), Mao(2));
            Verificar(Da(p, 902).Lugar == null && Da(p, 904).Lugar == Mao(2), "a arma de duas mãos guarda o escudo");
            p.Equipar(Da(p, 902), new Lugar(Slot.MaoSecundaria, 2));
            Verificar(Da(p, 904).Lugar == null, "e o escudo a guarda");
            Verificar(Posses(p) == posses && Coerentes(p), "sem perder nem duplicar nada");
            Verificar(p.Salvar(caminho) && NovaPartida() is var q && q.Carregar(caminho) && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p) && q.ArmaSelecionada == arco, "o save já os guarda, sem versão nova");
        }
        finally
        {
            Mundo.Itens.RemoveAll(novos.Contains);
            File.Delete(caminho);
        }
    }

    // Escrito pelo código da Fase 19-A (af9d21c)
    const string SaveReal5 = """
        { "Versao": 5, "SalvoEm": "2026-12-22T23:31:28.6318378Z", "TempoDeJogo": 1234, "Nome": "Iara", "Aparencia": 1, "LocalId": 2, "VidaAtual": 80, "VidaMaxima": 50, "Ouro": 777, "PontosExperiencia": 900, "ArmaId": 11, "RecebeuRecompensaPorrete": true, "Feitos": [], "ArmaduraId": 16, "RefugioId": 1, "Descanso": 60, "Forca": 6, "Agilidade": 5, "Vigor": 6, "Inventario": [ { "ItemId": 1, "Quantidade": 1 }, { "ItemId": 2, "Quantidade": 0 }, { "ItemId": 7, "Quantidade": 1 }, { "ItemId": 6, "Quantidade": 1 }, { "ItemId": 11, "Quantidade": 1 }, { "ItemId": 15, "Quantidade": 1 }, { "ItemId": 16, "Quantidade": 1 }, { "ItemId": 17, "Quantidade": 1 }, { "ItemId": 18, "Quantidade": 1 }, { "ItemId": 19, "Quantidade": 1 } ], "Quests": [ { "QuestId": 1, "Completado": true } ], "Monstros": [ { "MonstroId": 1, "VidaAtual": 9, "Vaga": 0 } ], "Regioes": []}
        """;

    static void SaveDaVersao5() => NumaPasta(raiz =>
    {
        Cabecalho("Um save da versão 5 vira 6 sem perder nem duplicar nada");
        var aventuras = new Aventuras(raiz);
        File.WriteAllText(aventuras.Caminho(1), SaveReal5);
        var estado = aventuras.Examinar(1).Estado;
        Verificar(estado.EmUso().SequenceEqual(new[] { Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_COTA_REMENDADA }), "o cartão já sabe o que ela usa");
        var p = Abre(aventuras, 1);
        var j = p.Jogador;
        Verificar(j.ConjuntoAtivo == 1 && Da(p, 11).Lugar == Mao(1) && j.Armadura.ID == 16 && Da(p, 18).Lugar == Mao(2), "a arma em uso no conjunto 1, a seguinte no 2, a cota no corpo");
        Verificar(Posses(p) == "1x1 6x1 7x1 11x1 15x1 16x1 17x1 18x1 19x1" && Coerentes(p), "as posses são as mesmas");
        Verificar(j.Nome == "Iara" && j.Aparencia == Aparencia.Feminina && j.Ouro == 777 && j.PontosExperiencia == 900 && j.Forca == 6 && j.Vigor == 6 && j.VidaAtual == 80 && j.Descanso == 60
            && p.TempoDeJogo == 1234 && p.Refugio.ID == Mundo.LOCAL_ID_CASA && j.LocalAtual.ID == Mundo.LOCAL_ID_PRACA && p.MonstrosAtuais.Single().VidaAtual == 9 && j.Quests.Single().Completado, "e todo o resto também");
        Verificar(aventuras.Conteudo(1) == SaveReal5, "abrir não altera o arquivo");
        p.TrocarConjunto();
        Verificar(aventuras.Salvar(p, 1) && File.ReadAllText(aventuras.Caminho(1) + ".v5") == SaveReal5, "ao salvar, o original da versão 5 fica guardado");
        string texto = aventuras.Conteudo(1);
        Verificar(!texto.Contains("ArmaId") && !texto.Contains("ArmaduraId") && texto.Contains("\"ConjuntoAtivo\": 2"), "o arquivo novo só diz as coisas de um jeito");
        var q = Abre(aventuras, 1);
        Verificar(q.Jogador.ConjuntoAtivo == 2 && q.ArmaSelecionada.ID == 18 && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p), "e volta igual, com o conjunto que estava em uso");

        // Casos raros da versão 5
        Partida Le(Action<JsonObject> muda, string de = SaveReal5)
        {
            var json = JsonNode.Parse(de).AsObject();
            muda(json);
            File.WriteAllText(aventuras.Caminho(2), json.ToJsonString());
            return Abre(aventuras, 2);
        }
        var uma = Le(json => { json["ArmaId"] = 1; json["ArmaduraId"] = 0; json["Inventario"] = JsonNode.Parse("[{\"ItemId\":1,\"Quantidade\":1}]"); });
        Verificar(Da(uma, 1).Lugar == Mao(1) && !uma.Pronto(2) && uma.Jogador.Armadura == null && Posses(uma) == "1x1", "com uma arma só, o conjunto 2 fica vazio");
        var fora = Le(json => json["Inventario"] = JsonNode.Parse("[{\"ItemId\":7,\"Quantidade\":2}]"));
        Verificar(Posses(fora) == "7x2 11x1 16x1" && fora.ArmaSelecionada.ID == 11 && fora.Jogador.Armadura.ID == 16, "o que estava em uso não se perde, mesmo fora da lista");
        var dois = Le(json => json["Inventario"][4]["Quantidade"] = 3);
        Verificar(Posses(dois).Contains("11x3") && Coerentes(dois) && dois.Jogador.Inventario.Count(ii => ii.Detalhes.ID == 11) == 3 && Da(dois, 18).Lugar == Mao(2), "peças repetidas viram peças separadas, com uma só em uso");
        Verificar(Le(json => json["ArmaId"] = 7) == null && Le(json => json["ArmaduraId"] = 6) == null && Le(json => json.Remove("ArmaId")) == null, "uma arma ou armadura impossível: save recusado, como sempre");

        // Um arquivo da versão 6 mexido à mão não multiplica benefícios nem se perde
        void Poe(JsonObject json, int itemId, int slot, int conjunto)
        {
            var item = json["Inventario"].AsArray().First(i => (int)i["ItemId"] == itemId);
            (item["Slot"], item["Conjunto"]) = (slot, conjunto);
        }
        var torto = Le(json => { Poe(json, 15, 2, 0); Poe(json, 17, 2, 0); Poe(json, 1, 2, 0); Poe(json, 6, 6, 3); Poe(json, 7, 6, 1); Poe(json, 19, 99, 5); json["ConjuntoAtivo"] = 8; }, texto);
        Verificar(torto != null && Coerentes(torto) && Posses(torto) == Posses(p) && torto.Jogador.Protecao == 2 && torto.Jogador.ConjuntoAtivo == 1, "lugares repetidos ou impossíveis: a peça vai para a mochila, e a aventura abre");
        var muitos = Le(json => json["Inventario"][3]["Quantidade"] = int.MaxValue, texto);
        Verificar(muitos.Jogador.Inventario.Count < 200 && Coerentes(muitos), "um número absurdo não vira uma lista absurda");
        Verificar(Le(json => json["Inventario"][0]["Slot"] = "torso", texto) == null && aventuras.Examinar(1).Abre, "o que não é número é um arquivo corrompido, e só ele");

        // Isolamento
        var outra = ComTudo();
        outra.Equipar(Da(outra, Mundo.ITEM_ID_MANTO_DA_LOBA), Torso);
        aventuras.Salvar(outra, 3);
        Verificar(q.Carregar(aventuras.Caminho(3)) && q.Jogador.Armadura.ID == 17 && q.Jogador.ConjuntoAtivo == 1 && !q.Pronto(2) && q.Carregar(aventuras.Caminho(1)) && q.Jogador.Armadura.ID == 16 && q.Jogador.ConjuntoAtivo == 2,
            "alternar entre aventuras não mistura o que cada uma veste");
    });
}
