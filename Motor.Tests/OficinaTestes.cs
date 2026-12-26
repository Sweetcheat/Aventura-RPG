using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Motor;

// Fase 21-B: receitas, fabricação, materiais e a venda deles
static partial class Program
{
    static Item Coisa(int id) => Mundo.ItemPorID(id);

    static void Da(Partida p, int itemId, int quantos)
    {
        for (int i = 0; i < quantos; i++)
            p.Jogador.AdicioneItemAoInventario(Coisa(itemId));
    }

    // No Pátio, já apresentado aos três, sem quests que reservem nada
    static Partida NoPatio()
    {
        var p = NovaPartida();
        var j = p.Jogador;
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(11);
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        j.Feitos.UnionWith(new[] { Mundo.ACHADO_ID_BRITES, Mundo.ACHADO_ID_OLAVO, Mundo.ACHADO_ID_MIRELA, Mundo.ACHADO_ID_COFRE_DO_VIDREIRO });
        j.Visitados.Add(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        j.RecebeuRecompensaPorrete = true;
        foreach (int id in new[] { Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS, Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES })
            j.Quests.Add(new JogadorQuest(Mundo.QuestPorID(id)) { Completado = true });
        j.Ouro = 1000;
        return p;
    }

    static void DaIngredientes(Partida p, Receita r, int vezes = 1)
    {
        foreach (var i in r.Ingredientes)
            Da(p, i.Detalhes.ID, i.Quantidade * vezes);
    }

    static int Tem(Partida p, int id) => p.Quantidade(Coisa(id));

    static void ReceitasDoMundo()
    {
        Cabecalho("As receitas");
        Verificar(Mundo.Receitas.Count == 11 && Mundo.Receitas.Select(r => r.ID).Distinct().Count() == 11 && Mundo.Receitas.All(r => Mundo.ReceitaPorID(r.ID) == r), "onze receitas, cada uma com o seu ID");
        Verificar(Mundo.Receitas.All(r => r.Resultado != null && r.Rende >= 1 && r.Preco > 0 && r.Ingredientes.Count is >= 1 and <= 4 && !string.IsNullOrEmpty(r.Descricao)), "todas têm resultado, preço, ingredientes e o que o artesão diz");
        Verificar(Mundo.Receitas.All(r => r.Ingredientes.All(i => i.Detalhes != null && i.Quantidade > 0) && r.Ingredientes.Select(i => i.Detalhes.ID).Distinct().Count() == r.Ingredientes.Count), "ingredientes existem, em quantidade, sem repetição");
        Verificar(Mundo.Receitas.All(r => !Partida.EhEquipamento(r.Resultado) || r.Rende == 1), "equipamento sai um de cada vez");
        Verificar(Mundo.Receitas.All(r => (r.FeitoExigido == 0) == (r.Aviso == null) && (r.FeitoExigido == 0 || Mundo.LocalDoFeito(r.FeitoExigido) != null)), "o que uma receita ainda pede existe, e está escrito");
        Verificar(Mundo.Receitas.All(r => Mundo.Locais.Any(l => l.Lojas.Any(o => o.Oficina == r.Oficina)) && Mundo.AchadoPorID(r.Oficina.FeitoDoArtesao) != null), "toda receita tem onde ser feita, e quem a ensine");

        var ingredientes = Mundo.Receitas.SelectMany(r => r.Ingredientes).Select(i => i.Detalhes).Distinct().ToList();
        // Renovável: cai de quem volta, sem depender só da sorte rara
        bool Renovavel(Item item) => Mundo.Monstros.Any(m => !m.Unico && m.LootTable.Any(l => l.Detalhes.ID == item.ID && l.PorcentagemDrop >= 30) && Mundo.Locais.Any(l => l.MonstrosVivosAqui.Any(v => v.ID == m.ID)));
        Verificar(ingredientes.All(Renovavel), "todo ingrediente é renovável");
        Verificar(ingredientes.All(i => Mundo.CategoriaDe(i) == Categoria.Material) && !ingredientes.Any(i => Mundo.Achados.Any(a => a.ItemExigido == i) || Mundo.Locais.Any(l => l.ItemNecessarioEntrar == i)), "nenhum é item de quest, equipamento ou consumível");
        Verificar(Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_PASSE_AVENTUREIRO)) == Categoria.Quest && Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_CARTA_DE_LINA)) == Categoria.Quest
            && Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_PAVIO)) == Categoria.Material && Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_RETALHO_SEM_COR)) == Categoria.Lembranca && Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_POCAO_FORTE)) == Categoria.Consumivel && Mundo.CategoriaDe(Coisa(Mundo.ITEM_ID_COLAR_DE_CACOS)) == Categoria.Equipamento, "cada item sabe para que serve");
        // Nada do que sai de uma oficina se revende: não há ciclo que dê ouro
        var p = NoPatio();
        foreach (var r in Mundo.Receitas)
            Da(p, r.Resultado.ID, 1);
        Verificar(Mundo.Receitas.All(r => p.Jogador.QuantidadeVendavel(r.Resultado) == 0 && !r.Ingredientes.Any(i => Mundo.Receitas.Any(o => o.Resultado == i.Detalhes))), "o que se fabrica não se vende nem vira ingrediente");
        foreach (var r in Mundo.Receitas.Where(r => r.Resultado is Consumivel))
        {
            int custo = r.Preco + r.Ingredientes.Sum(i => i.Quantidade * i.Detalhes.Preco), loja = r.Rende * r.Resultado.Preco;
            Verificar(custo < loja && custo * 2 > loja, $"{r.Resultado.Nome}: fabricar custa {custo}, comprar {loja}");
        }
    }

    static void FabricarNasOficinas()
    {
        Cabecalho("Fabricar: tudo ou nada");
        foreach (var r in Mundo.Receitas)
        {
            var c = NoPatio();
            DaIngredientes(c, r);
            Da(c, Mundo.ITEM_ID_RETALHO_SEM_COR, 2);
            Verificar(c.VezesPossiveis(r) == 1 && c.ImpedeFabricar(r) == null, $"{r.Resultado.Nome}: dá para uma");
            c.Fabricar(r);
            Verificar(Tem(c, r.Resultado.ID) == r.Rende && c.Jogador.Ouro == 1000 - r.Preco && r.Ingredientes.All(i => Tem(c, i.Detalhes.ID) == 0) && Tem(c, Mundo.ITEM_ID_RETALHO_SEM_COR) == 2, "gasta os ingredientes e o ouro, entrega o resultado, e mais nada");
            string depois = Salvamento.ParaTexto(c);
            c.Fabricar(r);
            Verificar(Salvamento.ParaTexto(c) == depois, "repetir o pedido sem material não faz nada");

            // Falta um de cada, um por vez; e falta uma moeda
            bool nada = true;
            foreach (var falta in r.Ingredientes)
            {
                var f = NoPatio();
                DaIngredientes(f, r);
                f.Jogador.Inventario.Find(ii => ii.Detalhes == falta.Detalhes).Quantidade--;
                string antes = Salvamento.ParaTexto(f);
                nada &= f.Fabricar(r).Single().StartsWith("Falta: 1 " + falta.Detalhes.Nome) && Salvamento.ParaTexto(f) == antes && f.VezesPossiveis(r) == 0;
            }
            var pobre = NoPatio();
            DaIngredientes(pobre, r);
            pobre.Jogador.Ouro = r.Preco - 1;
            string intacto = Salvamento.ParaTexto(pobre);
            nada &= pobre.Fabricar(r).Single().Contains("Ouro insuficiente") && Salvamento.ParaTexto(pobre) == intacto && pobre.VezesPossiveis(r) == 0;
            Verificar(nada, "faltando qualquer coisa, nada muda");
        }

        var cura = Mundo.ReceitaPorID(Mundo.RECEITA_ID_POCAO_DE_CURA);
        var garra = Mundo.ReceitaPorID(Mundo.RECEITA_ID_GARRA_DA_MATA);
        var colar = Mundo.ReceitaPorID(Mundo.RECEITA_ID_COLAR_DE_CACOS);
        var p = NoPatio();
        var j = p.Jogador;
        bool Intacto(Receita r, int vezes = 1)
        {
            string antes = Salvamento.ParaTexto(p);
            return p.Fabricar(r, vezes).Count == 1 && Salvamento.ParaTexto(p) == antes;
        }
        DaIngredientes(p, cura, 5);
        Verificar(new[] { 0, -1, -99, int.MinValue, int.MaxValue, 100, 6 }.All(v => Intacto(cura, v)), "quantidade inválida, ou maior do que dá: nada muda");
        Verificar(Intacto(null) && Intacto(new Receita(1, Mundo.Caldeirao, Mundo.ITEM_ID_POCAO_DE_CURA, 99, 0, "").Com(Mundo.ITEM_ID_CAUDA_DE_RATO, 1)), "receita que não é do Mundo: nada muda");
        Verificar(p.VezesPossiveis(cura) == 5, "dá para cinco");
        p.Fabricar(cura, 3);
        Verificar(Tem(p, Mundo.ITEM_ID_POCAO_DE_CURA) == 6 && j.Ouro == 1000 - 24 && Tem(p, Mundo.ITEM_ID_GLANDULA_DE_SAPO) == 2 && Tem(p, Mundo.ITEM_ID_CAUDA_DE_RATO) == 4, "três de uma vez, da pilha");
        for (int i = 0; i < 10; i++)
            p.Fabricar(cura);
        Verificar(Tem(p, Mundo.ITEM_ID_POCAO_DE_CURA) == 10 && j.Ouro == 1000 - 40 && Tem(p, Mundo.ITEM_ID_CAUDA_DE_RATO) == 0, "dez cliques com material para dois: duas fabricações");

        DaIngredientes(p, garra, 3);
        Verificar(Intacto(garra, 2), "equipamento, só um por vez");
        p.Fabricar(garra);
        Verificar(Tem(p, Mundo.ITEM_ID_GARRA_DA_MATA) == 1 && Intacto(garra) && p.VezesPossiveis(garra) == 0 && p.ImpedeFabricar(garra).Contains("já tem"), "e um de cada basta");

        // Duas pilhas do mesmo item (arquivo editado) somam, e uma peça em uso nunca é gasta
        j.Inventario.Add(new InventarioItem(Coisa(Mundo.ITEM_ID_CAUDA_DE_RATO), 1));
        j.Inventario.Add(new InventarioItem(Coisa(Mundo.ITEM_ID_CAUDA_DE_RATO), 1));
        Da(p, Mundo.ITEM_ID_GLANDULA_DE_SAPO, 1);
        p.Fabricar(cura);
        Verificar(Tem(p, Mundo.ITEM_ID_CAUDA_DE_RATO) == 0 && Tem(p, Mundo.ITEM_ID_POCAO_DE_CURA) == 12, "pilhas repartidas somam");
        Verificar(j.QuantidadeLivre(Coisa(Mundo.ITEM_ID_ESPADA_ENFERRUJADA)) == 0 && j.Tem(Coisa(Mundo.ITEM_ID_ESPADA_ENFERRUJADA)), "o que está equipado não conta como livre");

        // Quest aberta: o que ela pede não se gasta
        j.Quests.Find(q => q.Detalhes.ID == Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS).Completado = false;
        Da(p, Mundo.ITEM_ID_CAUDA_DE_RATO, 4);
        Da(p, Mundo.ITEM_ID_GLANDULA_DE_SAPO, 1);
        Verificar(Intacto(cura) && p.ImpedeFabricar(cura) == "Falta: 1 Cauda de rato.", "as 3 caudas da quest não vão para o caldeirão");
        Da(p, Mundo.ITEM_ID_CAUDA_DE_RATO, 1);
        p.Fabricar(cura);
        Verificar(Tem(p, Mundo.ITEM_ID_CAUDA_DE_RATO) == 3 && j.CumpriuQuest(Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS)), "só as que sobram");

        // Conhecer e poder
        DaIngredientes(p, colar);
        j.Feitos.Remove(Mundo.ACHADO_ID_COFRE_DO_VIDREIRO);
        Verificar(p.Conhece(colar) && p.Fechada(colar) && Intacto(colar) && p.ImpedeFabricar(colar).Contains("Ribeira"), "sem o molde do vidreiro, o colar é só um desenho");
        j.Feitos.Add(Mundo.ACHADO_ID_COFRE_DO_VIDREIRO);
        j.Feitos.Remove(Mundo.ACHADO_ID_MIRELA);
        Verificar(!p.ReceitasConhecidas.Contains(colar) && Intacto(colar), "e, sem conhecer Mirela, nem isso");
        j.Feitos.Add(Mundo.ACHADO_ID_MIRELA);
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        Verificar(Intacto(colar) && p.VezesPossiveis(colar) == 1, "longe da oficina se consulta, e não se fabrica");
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        p.Fabricar(colar);
        Verificar(Tem(p, Mundo.ITEM_ID_COLAR_DE_CACOS) == 1, "de volta ao Pátio, sim");

        // O que se faz serve: requisito, efeito e conjunto
        p = NoPatio();
        DaIngredientes(p, garra);
        Verificar(p.Fabricar(garra).Any(m => m.Contains("exige")) && p.Jogador.Em(new Lugar(Slot.MaoPrincipal, 2)) == null, "sem os atributos, a Garra espera na mochila");
        p.Jogador.Agilidade = 20;
        p.SelecionarArma((Arma)garra.Resultado);
        Verificar(p.ArmaSelecionada == garra.Resultado, "com eles, vai à mão");
        var casacao = Mundo.ReceitaPorID(Mundo.RECEITA_ID_CASACAO_DE_PELES);
        p.Jogador.Vigor = 12;
        DaIngredientes(p, casacao);
        p.Fabricar(casacao);
        int vida = p.Jogador.VidaMaximaEfetiva;
        p.Vestir((Armadura)casacao.Resultado);
        Verificar(p.Jogador.VidaMaximaEfetiva == vida + 20 && p.Jogador.Protecao == 4, "e o Casacão dá vida e proteção");

        // Alternativas, e não degraus
        var (g, punhal, maca) = ((Arma)Coisa(Mundo.ITEM_ID_GARRA_DA_MATA), (Arma)Coisa(Mundo.ITEM_ID_PUNHAL_DE_VIDRO), (Arma)Coisa(Mundo.ITEM_ID_MACA_DA_GUARDA));
        var agil = new Jogador(1, 50, 0, 0) { Agilidade = 25 };
        var forte = new Jogador(1, 50, 0, 0) { Forca = 25 };
        Verificar(agil.DanoPorSegundoCom(g) < agil.DanoPorSegundoCom(punhal) && 2 * agil.DanoPorSegundoCom(g) > agil.DanoPorSegundoCom(punhal), "a Garra perde do Punhal num alvo e ganha em dois");
        Verificar(2 * agil.DanoPorSegundoCom(g) < 3 * forte.DanoPorSegundoCom(maca), "e não alcança a Maça num grupo");
    }

    static void VendaEMateriais()
    {
        Cabecalho("Vender materiais, só de propósito");
        var p = NoPatio();
        var j = p.Jogador;
        var materiais = Mundo.Itens.Where(i => Mundo.CategoriaDe(i) == Categoria.Material).ToList();
        foreach (var m in materiais)
            Da(p, m.ID, 5);
        Da(p, Mundo.ITEM_ID_RETALHO_SEM_COR, 3);
        Da(p, Mundo.ITEM_ID_CARTA_DE_LINA, 1);
        Verificar(j.ValorDasLembrancas == 30, "o botão conta só o que nenhuma oficina usa");
        p.VenderLembrancas();
        Verificar(j.Ouro == 1030 && materiais.All(m => Tem(p, m.ID) == 5) && Tem(p, Mundo.ITEM_ID_RETALHO_SEM_COR) == 0 && Tem(p, Mundo.ITEM_ID_CARTA_DE_LINA) == 1, "vender tudo leva os retalhos, e poupa os materiais");
        Verificar(p.VenderLembrancas().Single().Contains("não tem") && j.Ouro == 1030, "de novo, não há o que vender");
        var seda = Coisa(Mundo.ITEM_ID_SEDA_DE_ARANHA);
        p.Vender(seda, 2);
        Verificar(Tem(p, seda.ID) == 3 && j.Ouro == 1030 + 80, "um a um, o material se vende");
        string antes = Salvamento.ParaTexto(p);
        foreach (int n in new[] { 0, -1, 4, int.MaxValue, int.MinValue })
            p.Vender(seda, n);
        p.Vender(null, 1);
        foreach (int id in new[] { Mundo.ITEM_ID_CARTA_DE_LINA, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, Mundo.ITEM_ID_POCAO_DE_CURA })
            p.Vender(Coisa(id), 1);
        Verificar(Salvamento.ParaTexto(p) == antes, "nem mais do que tem, nem zero, nem o que não se vende");
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        p.Vender(seda, 1);
        Verificar(Tem(p, seda.ID) == 3, "e só a quem compra");

        // De onde vem: o que ele já viu
        var pele = Coisa(Mundo.ITEM_ID_PELE_DE_LOBO);
        Verificar(p.OndeObter(pele).Contains("ainda não encontrou"), "de lobo, quem não saiu do povoado nada sabe");
        j.Visitados.Add(Mundo.LOCAL_ID_ESTRADA_VELHA);
        string onde = p.OndeObter(pele);
        Verificar(onde.Contains("Lobo magro (Estrada Velha)") && !onde.Contains("Ladeira"), "depois da Estrada, sabe dela, e só dela");
        j.Visitados.UnionWith(Mundo.Locais.Select(l => l.ID));
        Verificar(materiais.All(m => p.OndeObter(m).Contains('(')), "e, tendo andado tudo, sabe de todos");

        // A carta entregue com a outra quest aberta
        var sino = Mundo.QuestPorID(Mundo.QUEST_ID_SINO_PEQUENO);
        Verificar(sino.DescricaoPara(j).Contains("nunca soube"), "antes da carta, Anselmo nunca soube dos sete");
        j.Feitos.Add(Mundo.ACHADO_ID_ANSELMO_LE);
        Verificar(!sino.DescricaoPara(j).Contains("nunca soube") && sino.DescricaoPara(j).Contains("Lina"), "depois dela, o diário não o diz mais");
        j.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_LADEIRA);
        Verificar(p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_FAROL)).Any(m => m.Contains("Lina")) && j.TemEstaQuest(sino), "nem quem recebe a quest só então");
    }

    static void FabricarESalvar()
    {
        Cabecalho("Fabricar, salvar e carregar");
        string pasta = Path.Combine(Path.GetTempPath(), "aventura_oficina_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        try
        {
            string[] caminhos = { Path.Combine(pasta, "aventura1.json"), Path.Combine(pasta, "aventura2.json") };
            var p = NoPatio();
            foreach (var r in Mundo.Receitas)
                DaIngredientes(p, r, 2);
            p.Salvar(caminhos[1]); // a outra aventura: com tudo por fazer
            string outra = File.ReadAllText(caminhos[1]);
            p.Jogador.Agilidade = 20;
            foreach (var r in Mundo.Receitas)
                p.Fabricar(r);
            p.Equipar(p.Jogador.Inventario.Find(ii => ii.Detalhes.ID == Mundo.ITEM_ID_COLAR_DE_CACOS), new Lugar(Slot.Amuleto));
            p.Salvar(caminhos[0]);
            string antes = Salvamento.ParaTexto(p);
            var q = NovaPartida();
            Verificar(q.Carregar(caminhos[0]) && Salvamento.ParaTexto(q) == antes && q.Jogador.Protecao == 2, "o que se fabricou, o que sobrou e o que está em uso voltam iguais");
            Verificar(Mundo.Receitas.All(r => q.Conhece(r)), "sem campo novo no save: as receitas vêm do que ele já fez");
            Verificar(File.ReadAllText(caminhos[1]) == outra, "a outra aventura não mudou");
            Verificar(q.Carregar(caminhos[1]) && Mundo.Receitas.All(r => q.VezesPossiveis(r) >= 1) && Tem(q, Mundo.ITEM_ID_GARRA_DA_MATA) == 0, "e, aberta, tem só o que era dela");
        }
        finally { Directory.Delete(pasta, true); }
    }
}
