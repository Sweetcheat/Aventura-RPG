using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da espera do sono e das janelas que se abrem com alguém ou alguma coisa: lojas, treino, oficinas,
   habilidades, diário, cama e leitura. Aberta, nenhuma muda de tamanho nem tira do lugar o que
   se clica, seja qual for a linha escolhida. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaJanelas()
    {
        _falhasMenus = 0;
        _prefixo = "Janelas";
        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        jogador.Ouro = 100000;
        jogador.Feitos.UnionWith(Mundo.Achados.Select(a => a.ID));
        await TestaLojasParadas();
        await TestaOficinasParadas();
        await TestaHabilidadesParadas();
        await TestaDiarioParado();
        await TestaLeituraParada();
        await TestaCamaParada();
        await TestaPedidosParados();
        await TestaSono();
        return _falhasMenus;
    }

    private static Control CaixaDe(PainelJanela painel) => painel.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0);

    // Onde está o que não pode andar: a janela, o que rola e os botões fora da rolagem (pelo texto)
    private static Dictionary<string, Rect2> Fixos(PainelJanela painel)
    {
        var fixos = new Dictionary<string, Rect2> { ["janela"] = CaixaDe(painel).GetGlobalRect() };
        void Visita(Node no)
        {
            if (no is ScrollContainer { Visible: true } rolagem)
            {
                fixos[$"rolagem {fixos.Count(f => f.Key.StartsWith("rolagem"))}"] = rolagem.GetGlobalRect();
                return;
            }
            if (no is Button botao && botao.IsVisibleInTree())
                fixos[botao.Text != "" ? botao.Text : $"botão {fixos.Count}"] = botao.GetGlobalRect();
            foreach (var filho in no.GetChildren())
                Visita(filho);
        }
        Visita(CaixaDe(painel));
        return fixos;
    }

    // Nada passa da janela, e nenhuma linha é mais larga do que o lugar dela
    private static bool SemCorte(PainelJanela painel)
    {
        var caixa = CaixaDe(painel);
        var dentro = caixa.GetGlobalRect().Grow(0.5f);
        bool Cabe(Node no) => no is not Control { Visible: true } c
            || (no.GetParent() is not Button || c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f)
            && (no is ScrollContainer s ? dentro.Encloses(c.GetGlobalRect()) && s.GetChildren().OfType<Control>().All(f => f.GetCombinedMinimumSize().X <= s.Size.X + 0.5f && Linhas(f)) : dentro.Encloses(c.GetGlobalRect()) && no.GetChildren().All(Cabe));
        // Dentro da rolagem, só a largura conta: a altura rola
        bool Linhas(Node no) => (no.GetParent() is not Button || no is not Control c || c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f) && no.GetChildren().All(Linhas);
        return Cabe(caixa);
    }

    // Passa por cada botão da lista, pelo foco e pelo mouse, e diz o que saiu do lugar
    private async Task<string> Percorre(PainelJanela painel, Func<List<Button>> lista)
    {
        await Quadros(3);
        var antes = Fixos(painel);
        var alturas = new HashSet<int>();
        var problemas = new List<string>();
        var tela = GetViewport().GetScreenTransform();
        int quantos = lista().Count;
        for (int volta = 0; volta < 2; volta++)
            for (int i = 0; i < quantos; i++)
            {
                var alvo = lista()[i];
                if (volta == 0)
                    alvo.GrabFocus();
                else
                {
                    var onde = tela * alvo.GetGlobalRect().GetCenter();
                    if (!CaixaDe(painel).GetGlobalRect().HasPoint(alvo.GetGlobalRect().GetCenter()))
                        continue; // rolado para fora
                    GetViewport().PushInput(new InputEventMouseMotion { Relative = new Vector2(3, 0), Position = onde, GlobalPosition = onde });
                }
                await Quadros(2);
                var agora = Fixos(painel);
                alturas.Add((int)agora["janela"].Size.Y);
                foreach (var (nome, onde) in antes)
                    if (agora.TryGetValue(nome, out var novo) && !novo.IsEqualApprox(onde))
                        problemas.Add($"{nome}: {onde} > {novo}");
                if (!SemCorte(painel))
                    problemas.Add($"linha {i}: algo passa do lugar");
            }
        var caixa = CaixaDe(painel).GetGlobalRect();
        if (!GetViewport().GetVisibleRect().Encloses(caixa))
            problemas.Add($"não cabe na tela: {caixa}");
        GD.Print($"[medida] {painel.GetType().Name} {Titulo(painel)}: {quantos} linhas, largura {caixa.Size.X}, altura {alturas.Min()} a {alturas.Max()}");
        return string.Join("; ", problemas.Distinct().Take(4));
    }

    private static string Titulo(PainelJanela painel) => painel.FindChildren("*", "Label", true, false).OfType<Label>().First().Text;
    private static List<Button> Rolados(PainelJanela painel) => painel.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().First().FindChildren("*", "Button", true, false).OfType<Button>().ToList();

    private void ConfereParada(string problemas, string nome) => Confere(problemas == "", $"{nome}: nada sai do lugar{(problemas == "" ? "" : " | " + problemas)}");

    // Uma peça com mais propriedades do que qualquer uma de hoje
    private static Armadura Interminavel() => new(902, "Colar de propriedades sem fim", "Colares", 2)
        { Slot = Slot.Amuleto, Preco = 1, Descricao = string.Join("\n", Enumerable.Range(1, 40).Select(i => $"Propriedade {i}: +{i}%")) };

    private async Task TestaLojasParadas()
    {
        var jogador = _partida.Jogador;
        foreach (int id in Mundo.Itens.Where(i => Mundo.CategoriaDe(i) == Categoria.Material).Select(i => i.ID).ToList())
            for (int n = 0; n < 12; n++)
                jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        var longa = Interminavel();
        Mundo.Itens.Add(longa);
        var casa = jogador.LocalAtual;
        foreach (var local in Mundo.Locais.Where(l => l.Lojas.Count > 0))
            foreach (var loja in local.Lojas)
            {
                loja.Itens.Add(longa);
                jogador.LocalAtual = local;
                _painelLoja.Reinicia();
                _painelLoja.Loja = loja;
                AlternaPainel(_painelLoja);
                ConfereParada(await Percorre(_painelLoja, () => Rolados(_painelLoja)), loja.Mercador);
                FechaPainelAberto();
                loja.Itens.Remove(longa);
            }
        jogador.LocalAtual = casa;
        Mundo.Itens.Remove(longa);
    }

    private async Task TestaOficinasParadas()
    {
        var jogador = _partida.Jogador;
        var casa = jogador.LocalAtual;
        jogador.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        foreach (bool rico in new[] { false, true })
        {
            foreach (var i in Mundo.Receitas.SelectMany(r => r.Ingredientes))
                jogador.Inventario.RemoveAll(ii => ii.Detalhes == i.Detalhes);
            if (rico)
                foreach (var receita in Mundo.Receitas)
                    DaMaterial(receita, 4);
            foreach (var oficina in new[] { Mundo.Forja, Mundo.Caldeirao, Mundo.Bancada })
            {
                AbreOficina(oficina);
                ConfereParada(await Percorre(_painelOficina, () => _painelOficina.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.FocusMode != Control.FocusModeEnum.None).ToList()), $"{oficina.Nome}, {(rico ? "com" : "sem")} material");
                FechaPainelAberto();
            }
        }
        jogador.LocalAtual = casa;
    }

    private async Task TestaHabilidadesParadas()
    {
        var jogador = _partida.Jogador;
        foreach (bool sabe in new[] { false, true })
        {
            if (sabe)
                foreach (var h in Mundo.Habilidades)
                    jogador.Aprende(h);
            AlternaPainel(_painelHabilidades);
            ConfereParada(await Percorre(_painelHabilidades, () => Rolados(_painelHabilidades)), $"as habilidades, {(sabe ? "todas sabidas" : "nenhuma sabida")}");
            FechaPainelAberto();
        }
    }

    private async Task TestaDiarioParado()
    {
        _partida.Jogador.Quests.Clear();
        foreach (var quests in new[] { Mundo.Quests.Take(1), Mundo.Quests })
        {
            _partida.Jogador.Quests.Clear();
            _partida.Jogador.Quests.AddRange(quests.Select(q => new JogadorQuest(q)));
            AlternaPainel(_painelQuests);
            await Quadros(3);
            var antes = Fixos(_painelQuests);
            Tecla(Key.Right);
            await Quadros(3);
            var depois = Fixos(_painelQuests);
            GD.Print($"[medida] diário: altura {antes["janela"].Size.Y} nas quests, {depois["janela"].Size.Y} nas receitas");
            ConfereParada(string.Join("; ", antes.Where(f => depois.TryGetValue(f.Key, out var onde) && !onde.IsEqualApprox(f.Value)).Select(f => f.Key)) + (CabeNaTela(_painelQuests) ? "" : " não cabe"), $"o diário com {_partida.Jogador.Quests.Count} quest(s), de uma aba para a outra");
            Tecla(Key.Left);
            FechaPainelAberto();
        }
    }

    private async Task TestaLeituraParada()
    {
        float maior = 0;
        string qual = "", fora = "";
        foreach (var achado in Mundo.Achados)
        {
            _painelLeitura.Escreve(achado.Titulo, achado.Texto, string.Join("\n", Enumerable.Range(1, 5).Select(i => $"Você recebe algo {i}.")));
            AlternaPainel(_painelLeitura);
            await Quadros(2);
            float altura = CaixaDe(_painelLeitura).Size.Y;
            if (altura > maior)
                (maior, qual) = (altura, achado.Titulo);
            if (!CabeNaTela(_painelLeitura))
                fora += achado.Titulo + "; ";
            FechaPainelAberto();
        }
        GD.Print($"[medida] leitura: a mais alta é '{qual}', {maior}");
        Confere(fora == "", $"todo texto lido cabe na tela, com cinco linhas de ganhos {fora}");
    }

    private async Task TestaCamaParada()
    {
        var jogador = _partida.Jogador;
        var casa = jogador.LocalAtual;
        jogador.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_ESTALAGEM);
        Dictionary<string, Rect2> antes = null;
        // Com sono; já refúgio; sem sono, com o texto mais comprido
        foreach (string caso in new[] { "com sono", "já refúgio", "sem sono" })
        {
            if (caso == "sem sono")
                _partida.Dormir();
            AlternaPainel(_painelAbrigo);
            _painelAbrigo.Reinicia();
            await Quadros(3);
            antes ??= Fixos(_painelAbrigo);
            if (_partida.Refugio != jogador.LocalAtual)
            {
                Escolhe("Fazer daqui o meu refúgio");
                await Quadros(3);
            }
            var depois = Fixos(_painelAbrigo);
            GD.Print($"[medida] cama {caso}: altura {antes["janela"].Size.Y} e {depois["janela"].Size.Y}");
            ConfereParada(string.Join("; ", antes.Where(f => depois.TryGetValue(f.Key, out var onde) && !onde.IsEqualApprox(f.Value)).Select(f => f.Key)) + (SemCorte(_painelAbrigo) ? "" : " algo cortado"), $"a cama, {caso}");
            FechaPainelAberto();
        }
        jogador.LocalAtual = casa;
    }

    // Comprar, vender e fabricar: a resposta aparece sem empurrar nada. A roda e as teclas só rolam
    private async Task TestaPedidosParados()
    {
        var jogador = _partida.Jogador;
        var casa = jogador.LocalAtual;
        var pouso = Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        var longa = Interminavel();
        Mundo.Itens.Add(longa);
        pouso.Loja.Itens.Insert(1, longa);
        jogador.LocalAtual = pouso;
        _painelLoja.Reinicia();
        _painelLoja.Loja = pouso.Loja;
        AlternaPainel(_painelLoja);
        await Quadros(3);
        var antes = Fixos(_painelLoja);
        var problemas = new List<string>();
        void Compara(PainelJanela painel, string quando)
        {
            foreach (var (nome, onde) in Fixos(painel))
                if (antes.TryGetValue(nome, out var era) && !era.IsEqualApprox(onde))
                    problemas.Add($"{quando}, {nome}: {era} > {onde}");
        }
        for (int i = 0; i < Rolados(_painelLoja).Count; i++)
        {
            Rolados(_painelLoja)[i].GrabFocus();
            await Quadros(2);
            int rolada = _painelLoja.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().First().ScrollVertical;
            Rolados(_painelLoja)[i].EmitSignal(BaseButton.SignalName.Pressed);
            await Quadros(2);
            if (_painelLoja.Resposta == "" || !Rolados(_painelLoja)[i].HasFocus())
                problemas.Add($"linha {i}: sem resposta, ou o foco fugiu");
            Compara(_painelLoja, $"linha {i}");
            int agora = _painelLoja.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().First().ScrollVertical;
            if (agora != rolada)
                problemas.Add($"linha {i}: a lista pulou de {rolada} para {agora}");
        }
        ConfereParada(string.Join("; ", problemas.Take(4)), "Tomé, pedindo cada linha");

        var rolagens = _painelLoja.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().ToList();
        var (lista, leitura) = (rolagens[0], rolagens[1]);
        Rolados(_painelLoja)[1].GrabFocus();
        await Quadros(2);
        Confere(_painelLoja.Resposta != "" && leitura.ScrollVertical == 0, "outra linha se lê do começo, e a resposta fica até o próximo pedido");
        string estado = Salvamento.ParaTexto(_partida), resposta = _painelLoja.Resposta;
        var tela = GetViewport().GetScreenTransform();
        void Roda(Control sobre)
        {
            var onde = tela * sobre.GetGlobalRect().GetCenter();
            foreach (bool apertada in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = apertada, Factor = 1f, Position = onde, GlobalPosition = onde });
        }
        Tecla(Key.Pagedown);
        await Quadros(1);
        int pagina = leitura.ScrollVertical;
        for (int i = 0; i < 80; i++)
            Roda(leitura);
        await Quadros(1);
        int fim = (int)(leitura.GetVScrollBar().MaxValue - leitura.GetVScrollBar().Page);
        Confere(pagina > 0 && fim > pagina && leitura.ScrollVertical == fim, "Page Down e a roda levam até o fim de uma descrição comprida");
        Roda(lista);
        await Quadros(2);
        Confere(lista.ScrollVertical > 0 && Rolados(_painelLoja)[1].HasFocus() && _painelLoja.Resposta == resposta && Salvamento.ParaTexto(_partida) == estado, "a roda na lista só rola: não compra, não vende e não muda a escolha");
        // Da linha à leitura, em passos curtos, o mouse não troca de linha
        lista.ScrollVertical = 0;
        await Quadros(2);
        var saida = Rolados(_painelLoja)[1].GetGlobalRect().GetCenter();
        for (float x = saida.X; x < leitura.GetGlobalRect().End.X - 30; x += 10)
        {
            var onde = tela * new Vector2(x, saida.Y);
            GetViewport().PushInput(new InputEventMouseMotion { Relative = new Vector2(10, 0), Position = onde, GlobalPosition = onde });
        }
        await Quadros(1);
        Confere(Rolados(_painelLoja)[1].HasFocus() && leitura.GetGlobalRect().Position.X >= lista.GetGlobalRect().End.X, "o mouse vai da linha ao texto dela sem escolher outra");
        // Uma linha meio à vista não puxa a lista
        lista.ScrollVertical = 20;
        await Quadros(2);
        var meia = tela * (lista.GetGlobalRect().Position + new Vector2(200, 6));
        GetViewport().PushInput(new InputEventMouseMotion { Relative = new Vector2(3, 0), Position = meia, GlobalPosition = meia });
        await Quadros(2);
        Confere(Rolados(_painelLoja)[0].HasFocus() && lista.ScrollVertical == 20, "o mouse sobre uma linha meio à vista a escolhe, e a lista não anda");
        for (int i = 0; i < 12; i++)
        {
            Tecla(Key.Down);
            await Quadros(1);
        }
        Confere(Rolados(_painelLoja)[12].HasFocus() && lista.GetGlobalRect().Grow(1).Encloses(Rolados(_painelLoja)[12].GetGlobalRect()), "pelas setas, a lista acompanha");
        FechaPainelAberto();
        // Teclas de nome comprido, no rodapé
        var comprida = new InputEventKey { PhysicalKeycode = Key.KpMultiply };
        var eram = InputMap.ActionGetEvents("interagir");
        InputMap.ActionEraseEvents("interagir");
        InputMap.ActionAddEvent("interagir", comprida);
        AlternaPainel(_painelLoja);
        await Quadros(3);
        Confere(CaixaDe(_painelLoja).GetGlobalRect().IsEqualApprox(antes["janela"]) && SemCorte(_painelLoja), "o nome comprido de uma tecla não alarga a janela");
        FechaPainelAberto();
        InputMap.ActionEraseEvents("interagir");
        foreach (var evento in eram)
            InputMap.ActionAddEvent("interagir", evento);
        pouso.Loja.Itens.Remove(longa);
        Mundo.Itens.Remove(longa);
        jogador.Inventario.RemoveAll(ii => ii.Detalhes == longa);

        // Cada receita, fabricada e recusada
        jogador.LocalAtual = Mundo.LocalPorID(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        problemas.Clear();
        foreach (var receita in Mundo.Receitas)
        {
            jogador.Inventario.RemoveAll(ii => ii.Detalhes == receita.Resultado);
            DaMaterial(receita);
            AbreOficina(receita.Oficina);
            await Quadros(3);
            antes = Fixos(_painelOficina);
            _painelOficina.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.FocusMode != Control.FocusModeEnum.None).ElementAt(Mundo.Receitas.Where(r => r.Oficina == receita.Oficina).ToList().IndexOf(receita)).GrabFocus();
            for (int vez = 0; vez < 2; vez++)
            {
                Fabrica(receita, 1);
                await Quadros(2);
                Compara(_painelOficina, receita.Resultado.Nome);
                if (_painelOficina.Resposta == "" || !SemCorte(_painelOficina))
                    problemas.Add($"{receita.Resultado.Nome}: sem resposta ou cortada");
            }
            FechaPainelAberto();
        }
        ConfereParada(string.Join("; ", problemas.Take(4)), "as oficinas, a cada receita fabricada e recusada");
        jogador.LocalAtual = casa;
    }

    // ---- Dormir ----

    private async Task TestaSono()
    {
        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        await Vai(Mundo.LOCAL_ID_CASA, new Vector2(60, 44));
        Tecla(Key.E);
        await Quadros(2);
        Confere(_painelAberto == _painelAbrigo && BotaoDe(_painelAbrigo, "Dormir").HasFocus(), "com sono, dormir é a primeira escolha");
        Tecla(Key.Enter);
        await EsperaTransicao();
        await Quadros(2);
        double depois = _partida.EsperaDoSono;
        Confere(_partida.Jogador.Descanso > 0 && depois > Partida.EntreSonos - 2, "Enter dorme, e a espera começa");
        await Quadros(60);
        double passou = depois - _partida.EsperaDoSono;
        Confere(passou > 0.8 && passou < 1.2, $"jogando, um segundo é um segundo ({passou:0.00})");

        // Aberta outra vez: diz por quê, e as outras escolhas continuam
        Tecla(Key.E);
        await Quadros(2);
        double parada = _partida.EsperaDoSono;
        Confere(BotaoDe(_painelAbrigo, "Dormir").Disabled && _painelAbrigo.Textos.Contains("Ainda sem sono") && _painelAbrigo.Textos.Contains("4 min") && BotaoDe(_painelAbrigo, "Salvar jogo").HasFocus(), "sem sono, a cama diz por quê e quanto falta, e o teclado vai à próxima escolha");
        await Quadros(60);
        Dorme(); // nem por outro caminho
        await Quadros(2);
        Confere(_partida.EsperaDoSono == parada && !_emTransicao && _aviso.Texto.Contains("Ainda sem sono"), "com a janela aberta o tempo não passa, e um pedido recusado nada muda");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_aventuras.Examinar(_espaco).Abre, "salva-se sem sono");
        FechaPainelAberto();
        Tecla(Key.I);
        await Quadros(30);
        Confere(EmPausa && _partida.EsperaDoSono == parada, "nem o inventário a reduz");
        Tecla(Key.I);

        // Título, outra aventura e de volta
        MostraTitulo();
        await Quadros(60);
        NovaAventura(2, "Outra");
        Confere(_partida.EsperaDoSono == 0 && _partida.ImpedeDormir == null, "outra aventura tem sono");
        Abre(_aventuras.Examinar(1));
        await EsperaTransicao();
        Confere(_partida.Jogador.Nome == "Iara" && Math.Abs(parada - _partida.EsperaDoSono) < 0.5, "e a primeira volta com a espera de quando foi salva");
        LimpaAventuras();
        NovaAventura();
    }
}
