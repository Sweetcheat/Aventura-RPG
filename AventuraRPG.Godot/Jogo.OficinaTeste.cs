using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 21-B: as três oficinas do Pátio, com as teclas e o mouse; a venda
   avulsa; as receitas no diário; o que se fabrica, no corpo; os seis espaços. As regras
   são de Motor.Tests/OficinaTestes. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaOficinas()
    {
        _falhasMenus = 0;
        _prefixo = "F21-B";
        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        await TestaBancadas();
        await TestaFabricar();
        await TestaVendaAvulsa();
        await TestaAventurasNaOficina();
        return _falhasMenus;
    }

    private static Receita R(int id) => Mundo.ReceitaPorID(id);
    private int Quantos(int id) => _partida.Quantidade(Mundo.ItemPorID(id));
    private void DaMaterial(Receita receita, int vezes = 1)
    {
        foreach (var i in receita.Ingredientes)
            for (int n = 0; n < i.Quantidade * vezes; n++)
                _partida.Jogador.AdicioneItemAoInventario(i.Detalhes);
        AtualizaInterface();
    }
    private bool CabeNaTela(PainelJanela painel) => GetViewport().GetVisibleRect().Encloses(painel.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect());
    private Button BotaoDe(PainelJanela painel, string texto) => painel.FindChildren("*", "Button", true, false).OfType<Button>().Last(b => b.Text == texto);

    // ---- Onde se fabrica ----

    private async Task TestaBancadas()
    {
        var jogador = _partida.Jogador;
        jogador.Quests.Clear();
        foreach (var q in new[] { Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS, Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES })
            jogador.Quests.Add(new JogadorQuest(Mundo.QuestPorID(q)) { Completado = true });
        jogador.Ouro = 1000;
        AlternaPainel(_painelQuests);
        await Quadros(2);
        Confere(!_painelQuests.Textos.Contains("Receitas") || !BotaoDe(_painelQuests, "Receitas").IsVisibleInTree(), "sem conhecer artesão, o diário não fala em receitas");
        FechaPainelAberto();

        await Vai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        foreach (var (oficina, onde, conversa) in new[] { (Mundo.Forja, new Vector2(190, 352), Mundo.ACHADO_ID_BRITES),
            (Mundo.Caldeirao, new Vector2(634, 362), Mundo.ACHADO_ID_OLAVO), (Mundo.Bancada, new Vector2(772, 362), Mundo.ACHADO_ID_MIRELA) })
        {
            _areaAtiva.Jogador.Position = onde;
            await Quadros(3);
            Confere(_areaAtiva.PontoPerto?.Gesto == null, $"antes da conversa, não se mexe: {oficina.Nome}");
            await Le(conversa);
            FechaPainelAberto();
            _areaAtiva.Jogador.Position = onde;
            await Quadros(3);
            Confere(_areaAtiva.PontoPerto is { Gesto: not null } && _dica.Visible, "depois dela, a dica de usar aparece");
            Tecla(Key.E);
            await Quadros(3);
            var receitas = Mundo.Receitas.Where(r => r.Oficina == oficina).ToList();
            Confere(_painelAberto == _painelOficina && EmPausa && _painelOficina.Textos.Contains(oficina.Nome) && receitas.All(r => _painelOficina.Textos.Contains(r.Resultado.Nome)), "E a abre, com as receitas do artesão, e o jogo pausa");
            foreach (var receita in receitas)
            {
                string texto = _painelOficina.Textos;
                Confere(receita.Ingredientes.All(i => texto.Contains($"{i.Detalhes.Nome}  0/{i.Quantidade}") && texto.Contains(_partida.OndeObter(i.Detalhes))) && texto.Contains($"{receita.Preco} de ouro") && texto.Contains(_partida.ImpedeFabricar(receita).Trim()) && CabeNaTela(_painelOficina)
                    && BotaoDe(_painelOficina, oficina.Verbo).Disabled, $"sem material, {receita.Resultado.Nome} diz o que falta e onde há, e cabe na tela");
                Tecla(Key.Down);
                await Quadros(2);
            }
            Tecla(Key.E);
            await Quadros(2);
            Confere(_painelAberto == null && !EmPausa, "E a fecha");
        }
        Confere(_partida.Jogador.Ouro == 1000, "e consultar não custa nada");

        // Pela loja também se chega
        _areaAtiva.Jogador.Position = new Vector2(262, 372);
        await Quadros(3);
        Tecla(Key.E);
        await Quadros(3);
        Confere(_painelAberto == _painelLoja && _painelLoja.Textos.Contains("Forja de Brites: fabricar"), "a loja de Brites leva à forja");
        _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().ElementAt(_areaAtiva.LojaPerto.Itens.Count).EmitSignal(BaseButton.SignalName.Pressed);
        await Quadros(2);
        Confere(_painelAberto == _painelOficina && !_painelLoja.Visible, "e uma janela toma o lugar da outra");
        Tecla(Key.Escape);
        await Quadros(2);
        Confere(_painelAberto == null && !EmPausa, "Esc a fecha");
    }

    // ---- Fabricar ----

    private async Task TestaFabricar()
    {
        var cura = R(Mundo.RECEITA_ID_POCAO_DE_CURA);
        var garra = R(Mundo.RECEITA_ID_GARRA_DA_MATA);
        var jogador = _partida.Jogador;
        for (int i = jogador.Inventario.Count - 1; i >= 0; i--)
            if (jogador.Inventario[i].Lugar == null)
                jogador.Inventario.RemoveAt(i);
        DaMaterial(cura, 5);
        int ouro = jogador.Ouro;
        AbreOficina(Mundo.Caldeirao);
        await Quadros(2);
        Confere(_painelOficina.Textos.Contains("pronta") && !BotaoDe(_painelOficina, "Preparar").Disabled, "com material, a receita está pronta");
        Tecla(Key.Right);
        Tecla(Key.Right);
        await Quadros(2);
        Confere(_painelOficina.Textos.Contains("3 vezes") && _painelOficina.Textos.Contains("Cauda de rato  10/6") && _painelOficina.Textos.Contains("24 de ouro"), "direita escolhe quantas, e os números acompanham");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 6 && jogador.Ouro == ouro - 24 && _painelOficina.Resposta.Contains("Olavo entrega: 6"), "Enter prepara as três, e Olavo entrega");
        Confere(_painelOficina.Textos.Contains("2 vezes"), "a quantidade nunca passa do que dá");
        Tecla(Key.Left);
        await Quadros(2);
        // O mouse, clicando sem parar
        for (int i = 0; i < 8; i++)
        {
            var botao = BotaoDe(_painelOficina, "Preparar");
            if (!botao.Disabled)
                botao.EmitSignal(BaseButton.SignalName.Pressed);
        }
        await Quadros(2);
        Confere(Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 10 && jogador.Ouro == ouro - 40 && Quantos(Mundo.ITEM_ID_CAUDA_DE_RATO) == 0 && Quantos(Mundo.ITEM_ID_GLANDULA_DE_SAPO) == 0, "oito cliques com material para duas: duas");
        // Clicar numa receita só a mostra
        DaMaterial(cura);
        await Quadros(2);
        string intacto = Salvamento.ParaTexto(_partida);
        foreach (int i in new[] { 1, 0 })
        {
            var onde = _painelOficina.FindChildren("*", "Button", true, false).OfType<Button>().ElementAt(i).GetGlobalRect().GetCenter();
            foreach (bool apertado in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = apertado, Position = onde, GlobalPosition = onde }, true);
            await Quadros(2);
            Confere(Salvamento.ParaTexto(_partida) == intacto && _painelOficina.Textos.Contains(i == 1 ? "O pó de asa" : "Sim, é cauda"), $"clicar numa receita a mostra, e não a fabrica ({i})");
        }
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 12, "Enter, sim");
        string antes = Salvamento.ParaTexto(_partida);
        Tecla(Key.Enter);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Salvamento.ParaTexto(_partida) == antes && _painelOficina.Resposta.StartsWith("Falta"), "e Enter sem material só diz o que falta");
        FechaPainelAberto();
        Fabrica(cura, 1);
        Confere(Salvamento.ParaTexto(_partida) == antes, "um pedido que chega com o painel fechado passa pela mesma regra");

        // A arma: uma só, e aparece na mão
        DaMaterial(garra, 2);
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(11);
        jogador.Agilidade = 20;
        AbreOficina(Mundo.Forja);
        await Quadros(2);
        Tecla(Key.Enter);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Quantos(Mundo.ITEM_ID_GARRA_DA_MATA) == 1 && Quantos(Mundo.ITEM_ID_PRESA_DE_ARANHA) == 2 && _painelOficina.Textos.Contains("Você já tem"), "duas confirmações, uma Garra, e o material da outra fica");
        FechaPainelAberto();
        _partida.PassaTempo(Partida.TempoDeCombate);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_GARRA_DA_MATA));
        Confere(_partida.ArmaSelecionada.ID == Mundo.ITEM_ID_GARRA_DA_MATA && _cinta.TextoArma.Contains("Garra"), "e se empunha como qualquer outra");

        // O casacão, no corpo e no retrato
        DaMaterial(R(Mundo.RECEITA_ID_CASACAO_DE_PELES));
        jogador.Vigor = 12;
        AbreOficina(Mundo.Forja);
        await Quadros(2);
        Tecla(Key.Down);
        await Quadros(2);
        Confere(_painelOficina.Textos.Contains("vida máxima +20"), "a ficha diz o que o Casacão muda nela");
        Tecla(Key.Enter);
        FechaPainelAberto();
        var (corpo, retrato) = (CorpoNoMundo.SpriteFrames, Impressao(RetratoDe(_hud).Texture));
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_CASACAO_DE_PELES));
        Confere(CorpoNoMundo.SpriteFrames != corpo && Impressao(RetratoDe(_hud).Texture) != retrato, "vestido, muda o corpo e o retrato");

        // O colar depende do molde
        DaMaterial(R(Mundo.RECEITA_ID_COLAR_DE_CACOS));
        AbreOficina(Mundo.Bancada);
        await Quadros(2);
        _painelOficina.FindChildren("*", "Button", true, false).OfType<Button>().ElementAt(Mundo.Receitas.Where(r => r.Oficina == Mundo.Bancada).ToList().IndexOf(R(Mundo.RECEITA_ID_COLAR_DE_CACOS))).GrabFocus();
        await Quadros(2);
        Tecla(Key.Enter);
        Confere(Quantos(Mundo.ITEM_ID_COLAR_DE_CACOS) == 0 && _painelOficina.Textos.Contains("Ribeira"), "sem o molde, Mirela diz onde procurar");
        jogador.Feitos.Add(Mundo.ACHADO_ID_COFRE_DO_VIDREIRO);
        AtualizaInterface();
        Tecla(Key.Enter);
        Confere(Quantos(Mundo.ITEM_ID_COLAR_DE_CACOS) == 1, "com ele, monta o colar");
        FechaPainelAberto();

        AlternaPainel(_painelQuests);
        await Quadros(2);
        Tecla(Key.Right);
        await Quadros(3);
        string diario = _painelQuests.TextoConteudo;
        Confere(Mundo.Receitas.All(r => diario.Contains(r.Resultado.Nome)) && diario.Contains("você já tem") && diario.Contains("Glândula de sapo  0/1") && CabeNaTela(_painelQuests), "o diário tem as receitas, com o que falta, longe da oficina");
        Tecla(Key.Left);
        await Quadros(2);
        Confere(_painelQuests.TextoConteudo.Contains("Recompensa recebida"), "e volta às quests");
        FechaPainelAberto();
    }

    // ---- Vender o que é material ----

    private async Task TestaVendaAvulsa()
    {
        var jogador = _partida.Jogador;
        for (int i = 0; i < 3; i++)
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_SEDA_DE_ARANHA));
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PAVIO));
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_RETALHO_SEM_COR));
        _areaAtiva.Jogador.Position = new Vector2(850, 368);
        await Quadros(3);
        Tecla(Key.E);
        await Quadros(3);
        var loja = _areaAtiva.LojaPerto;
        Button Linha(int i) => _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().ElementAt(loja.Itens.Count + 1 + i);
        int ouro = jogador.Ouro, seda = Quantos(Mundo.ITEM_ID_SEDA_DE_ARANHA), presas = Quantos(Mundo.ITEM_ID_PRESA_DE_ARANHA), pavios = Quantos(Mundo.ITEM_ID_PAVIO), retalhos = 10 * Quantos(Mundo.ITEM_ID_RETALHO_SEM_COR);
        Linha(0).GrabFocus();
        await Quadros(2);
        Confere(_painelLoja.Textos.Contains("servem às oficinas"), "a venda em conjunto diz o que fica");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.Ouro == ouro + retalhos && Quantos(Mundo.ITEM_ID_RETALHO_SEM_COR) == 0 && Quantos(Mundo.ITEM_ID_PAVIO) == pavios && pavios > 0 && Quantos(Mundo.ITEM_ID_SEDA_DE_ARANHA) == seda && Quantos(Mundo.ITEM_ID_PRESA_DE_ARANHA) == presas, "e leva só o retalho");
        int qual = Enumerable.Range(1, 12).First(i => ((Label)Linha(i).GetChild(0).GetChild(1)).Text.Contains("Seda"));
        Linha(qual).GrabFocus();
        await Quadros(2);
        Tecla(Key.Right);
        await Quadros(2);
        Confere(((Label)Linha(qual).GetChild(0).GetChild(1)).Text == $"Vender 2 de {seda}: Seda de aranha" && Linha(qual).HasFocus(), "para o lado, duas sedas, e o foco não sai da linha");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.Ouro == ouro + retalhos + 80 && Quantos(Mundo.ITEM_ID_SEDA_DE_ARANHA) == seda - 2, "e se vendem as duas");
        Confere(((Label)Linha(qual).GetChild(0).GetChild(1)).Text.StartsWith("Vender 1 de"), "a venda seguinte começa de uma");
        for (int i = 0; i < 4; i++)
        {
            Tecla(Key.Enter);
            await Quadros(2);
        }
        Confere(Quantos(Mundo.ITEM_ID_SEDA_DE_ARANHA) == 0 && jogador.Ouro == ouro + retalhos + 40 * seda && Linha(qual).HasFocus() && _painelLoja.Textos.Contains("Seda de aranha: acabou"), "acabada, a linha fica, e insistir não vende outra coisa");
        FechaPainelAberto();

        // As que uma quest pede ficam, e a linha diz por quê
        jogador.Quests.Find(q => q.Detalhes.ID == Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS).Completado = false;
        for (int i = Quantos(Mundo.ITEM_ID_CAUDA_DE_RATO); i < 4; i++)
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        Tecla(Key.E);
        await Quadros(3);
        qual = Enumerable.Range(1, 12).First(i => ((Label)Linha(i).GetChild(0).GetChild(1)).Text.Contains("Cauda"));
        Linha(qual).GrabFocus();
        Tecla(Key.Enter);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Quantos(Mundo.ITEM_ID_CAUDA_DE_RATO) == 3 && _painelLoja.Textos.Contains("Cauda de rato: o resto é de uma quest"), "as caudas da quest não se vendem, e a linha explica");
        jogador.Quests.Find(q => q.Detalhes.ID == Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS).Completado = true;
        FechaPainelAberto();
    }

    // ---- Os seis espaços ----

    private async Task TestaAventurasNaOficina()
    {
        LimpaAventuras();
        for (int n = 1; n <= Aventuras.Total; n++)
        {
            NovaAventura(n, "Seis" + (char)('a' + n - 1));
            _partida.Jogador.Feitos.Add(Mundo.ACHADO_ID_OLAVO);
            _partida.Jogador.Quests.Add(new JogadorQuest(Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS)) { Completado = true });
            _partida.Jogador.Ouro = 100;
            DaMaterial(R(Mundo.RECEITA_ID_POCAO_DE_CURA), n);
            SalvarJogo();
        }
        string[] antes = Enumerable.Range(1, Aventuras.Total).Select(n => _aventuras.Conteudo(n)).ToArray();
        await Vai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        AbreOficina(Mundo.Caldeirao);
        await Quadros(2);
        Fabrica(R(Mundo.RECEITA_ID_POCAO_DE_CURA), 4);
        Confere(Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 8 && Enumerable.Range(1, 6).All(n => _aventuras.Conteudo(n) == antes[n - 1]), "fabricar não grava nada por si");
        // Outra aventura, com o painel ainda aberto
        SalvarJogo();
        _espaco = 2;
        CarregarJogo();
        await Quadros(3);
        Confere(_painelAberto == null && Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 0 && Quantos(Mundo.ITEM_ID_CAUDA_DE_RATO) == 4, "trocar de aventura fecha a oficina, e o material é o dela");
        await Vai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        Fabrica(R(Mundo.RECEITA_ID_POCAO_DE_CURA), 2);
        SalvarJogo();
        _espaco = 6;
        CarregarJogo();
        await Quadros(3);
        Confere(Quantos(Mundo.ITEM_ID_POCAO_DE_CURA) == 8 && Quantos(Mundo.ITEM_ID_GLANDULA_DE_SAPO) == 2 && _partida.Jogador.Ouro == 68, "salvo e carregado, o que se fez e o que sobrou");
        Confere(new[] { 1, 3, 4, 5 }.All(n => _aventuras.Conteudo(n) == antes[n - 1]) && _aventuras.Examinar(2).Estado.Ouro == 84, "e as outras quatro não mudaram um byte");
        LimpaAventuras();
        NovaAventura();
    }
}
