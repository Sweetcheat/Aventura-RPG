using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* Laboratório de efeitos visuais (Fase 22-B.0; fora do jogo e da exportação). Mostra os efeitos do jogo
   (assets/efeitos), os ainda experimentais (Experimentos/vfx) e os de antes da adoção, sem mudar regra nenhuma.
     Abrir:  <godot> --path AventuraRPG.Godot res://Experimentos/LaboratorioVFX.tscn
     Vitrine: inimigos parados; o painel escolhe o efeito, onde, quantos, a luz e o fundo. Clicar no chão o toca ali.
     Combate: o jogo de verdade, com espada e escudo, martelo ou arco; F7 troca o conjunto de efeitos no meio
              da luta. F4 lança o efeito escolhido como magia, que não fere.
     F1 recomeça   F2/F3 efeito   F4 toca   F6 repete   F7 novos/de antes/alternados   F8 fundo   F10 vitrine/combate
     F11 esconde o painel   Tab: o painel da Arena (encontro, mapa, personagem)
     Depois de --:  --vfx=medir (o custo) e --vfx=primeira (a primeira vez de cada um), em janela   --vfx=coletas (as pausas do .NET em cinco minutos de luta; com --headless --fixed-fps 60; a mais: ,trocas recolhe a cada dois minutos, como o jogo ao trocar de área; ,forcada a cada 2 MB; ,longa meia hora)   --vfx=fotos,<pasta>   --vfx=roteiro (todos, um a um)   --vfx=lutas (os de antes e os novos)
   Joga num save e em preferências temporários: os de verdade nunca são abertos. */
public partial class LaboratorioVFX : Arena
{
    private enum Conjunto { Novos, DeAntes, Alternados }
    private enum Lugar { NoAlvo, EmQuemConjura, EmVolta }

    private static readonly (string Nome, Color Luz)[] Fundos =
    {
        ("Dia", Colors.White), ("Tarde na vila", new Color(1f, 0.90f, 0.76f)), ("Noite na mata", new Color(0.38f, 0.43f, 0.66f)), ("Candeias, no Silêncio", new Color(0.46f, 0.46f, 0.70f)),
    };
    // Locais de verdade, para ver o efeito sobre o chão deles. 0: o campo do laboratório
    private static readonly int[] Locais = { 0, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS };
    private static readonly (string Nome, int Personagem, int Escudo)[] Lutas =
    {
        ("Espada e escudo", 13, Mundo.ITEM_ID_ESCUDO_DE_TABUAS), ("Martelo", 12, 0), ("Arco", 29, 0), ("Porrete", 5, 0),
    };
    private static readonly Dictionary<string, string> Impactos = new()
    {
        ["fogo_projetil"] = "fogo_explosao", ["gelo_lanca"] = "gelo_impacto", ["arcano_orbe"] = "arcano_impacto", ["arcano_orbe_violeta"] = "arcano_impacto_violeta",
    };
    private const string Cadeia = "raio_em_cadeia"; // desenhado na hora, e não de uma folha
    private const string Experimentais = "res://Experimentos/vfx/";
    private static readonly string[] Nomes = TodosOsNomes();
    private static string[] TodosOsNomes()
    {
        EfeitoVisual.Inclui(Experimentais);
        return EfeitoVisual.Folhas.Keys.Append(Cadeia).ToArray();
    }

    private int _efeito, _fundo, _local, _luta, _quantos = 1, _protagonista;
    private Conjunto _conjunto;
    private Lugar _lugar;
    private bool _repete = true, _combate, _ilumina, _vezDosDeAntes;
    private bool _sozinho; // sem o painel, para gravar
    private float _brilho = 1f;
    private double _relogio, _espera = 0.6;
    private CanvasLayer _camada;
    private Label _ficha;
    private readonly List<Action> _textos = new();

    private string Escolhido => Nomes[_efeito];
    private bool UsaNovos => _conjunto == Conjunto.Novos || _conjunto == Conjunto.Alternados && !_vezDosDeAntes;

    public override void _Ready()
    {
        // Antes de tudo: as preferências são as de fábrica, num arquivo temporário: o que se muda aqui não sai daqui
        Preferencias.Caminho = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aventura_vfx_{OS.GetProcessId()}.cfg");
        EfeitoVisual.Inclui(Experimentais);
        base._Ready(); // que carrega todas as folhas
        CriaPainelDeEfeitos();
        Recomeca();
        string pedido = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vfx="))?[6..];
        if (pedido != null)
            _ = Roda(pedido);
    }

    public override void _ExitTree()
    {
        Engine.TimeScale = 1;
        base._ExitTree(); // grava as preferências, se mudaram
        System.IO.File.Delete(Preferencias.Caminho);
    }

    // ---- A cena ----

    // Também para roteiros: call("Prepara", efeito, fundo, combate, luta)
    public void Prepara(string efeito, int fundo, bool combate, int luta)
    {
        (_efeito, _fundo, _combate, _luta) = (Array.IndexOf(Nomes, efeito), fundo, combate, luta);
        Recomeca();
    }

    private void Recomeca()
    {
        var (_, personagem, escudo) = Lutas[_luta];
        _escudo = escudo;
        Protagonista(_protagonista);
        if (!_combate && Locais[_local] != 0)
            Visita(Locais[_local], Vector2.Zero, personagem);
        else
            Monta(_combate ? 5 : 6, 0, personagem, 1);
        _imortal = true;
        MostraInterface(_combate);
        foreach (var menus in GetChildren().OfType<CanvasLayer>().Where(c => c.Layer is 3 or 4)) // a pausa e as perguntas, sempre
            menus.Visible = true;
        _espera = 0.6;
        _painel.Visible = false;
        _camada.Visible = !_sozinho;
        if (Fundos[_fundo].Luz != Colors.White && Locais[_combate ? 0 : _local] == 0)
            _areaAtiva.AddChild(new CanvasModulate { Color = Fundos[_fundo].Luz });
        if (!_combate)
        {
            // Quem recebe à direita de quem conjura, os outros em volta: parados, mas de pé
            var centro = _areaAtiva.Jogador.Position;
            var postos = new[] { new Vector2(92, 0), new Vector2(128, -34), new Vector2(136, 26), new Vector2(66, 44), new Vector2(76, -48), new Vector2(-70, -40), new Vector2(-84, 30), new Vector2(0, 70) };
            for (int i = 0; i < _areaAtiva.Inimigos.Count; i++)
            {
                _areaAtiva.Inimigos[i].ProcessMode = ProcessModeEnum.Disabled;
                if (Locais[_local] == 0 && i < postos.Length)
                    _areaAtiva.Inimigos[i].Position = centro + postos[i];
            }
            _areaAtiva.Jogador.Encara(Vector2.Right);
        }
        _relogio = 0.3;
        Escreve();
    }

    private Vector2 Eu => _areaAtiva.Jogador.Position;
    private Vector2 Alvo => _areaAtiva.Inimigos.Count > 0 ? _areaAtiva.Inimigos.MinBy(i => i.Position.DistanceSquaredTo(Eu + new Vector2(92, 0))).Position : Eu + new Vector2(92, 0);

    // ---- Tocar ----

    // O efeito escolhido, com os ajustes do painel. Também para roteiros
    public void Toca()
    {
        if (_areaAtiva == null) // no título: F1 volta
            return;
        if (_conjunto == Conjunto.Alternados)
            _vezDosDeAntes = !_vezDosDeAntes;
        var onde = _lugar == Lugar.NoAlvo && !_combate ? Alvo : Eu;
        if (Escolhido is "cura" or "arcano_circulo" or "bloqueio" or "martelo_area" or "martelo_area_maior")
            onde = Eu; // estes são sempre de quem os faz
        if (_combate && Escolhido is "raio_queda" or "fogo_explosao" or "gelo_impacto" && _areaAtiva.Inimigos.Count > 0)
            onde = _areaAtiva.Inimigos.MinBy(i => i.Position.DistanceSquaredTo(Eu)).Position;
        for (int i = 0; i < _quantos; i++)
            TocaEm(onde + (_quantos == 1 && _lugar != Lugar.EmVolta ? Vector2.Zero : Vector2.FromAngle(i * 2.4f) * (30f + 17f * Mathf.Sqrt(i))));
        Escreve();
    }

    // Também os do combate passam por aqui, com os ajustes do painel
    protected override EfeitoVisual Efeito(string nome, Vector2 onde, Vector2 rumo = default, double dura = 0) =>
        new(nome, onde, rumo) { Brilho = _brilho, Ilumina = _ilumina, Dura = 2.4 };

    private void TocaEm(Vector2 onde)
    {
        var rumo = _combate ? _areaAtiva.Jogador.Frente : onde == Eu ? Vector2.Right : (onde - Eu).Normalized();
        if (!UsaNovos)
        {
            TocaDeAntes(onde, rumo);
            return;
        }
        if (Escolhido == Cadeia)
            _areaAtiva.AddChild(new RaioEmCadeia(new[] { Eu }.Concat(Salta(Eu, 4))));
        else if (Impactos.TryGetValue(Escolhido, out string impacto))
            Lanca(Escolhido, impacto, rumo, _combate ? 260f : Mathf.Max(40f, onde.DistanceTo(Eu)));
        else
            _areaAtiva.AddChild(Efeito(Escolhido, onde, rumo));
    }

    private void Lanca(string projetil, string impacto, Vector2 rumo, float alcance)
    {
        var area = _areaAtiva;
        area.AddChild(new ProjetilVisual(projetil, Eu, rumo, alcance)
        {
            Cria = (nome, onde, para) => Efeito(nome, onde, para),
            AoChegar = onde => area.AddChild(Efeito(impacto, onde + (impacto.StartsWith("arcano_impacto") ? Vector2.Down : Vector2.Zero))),
        });
    }

    // De um em um, sempre ao mais perto que ainda não levou
    private IEnumerable<Vector2> Salta(Vector2 de, int saltos)
    {
        var restam = _areaAtiva.Inimigos.Select(i => i.Position).ToList();
        for (int i = 0; i < saltos && restam.Count > 0; i++)
        {
            de = restam.MinBy(p => p.DistanceSquaredTo(de));
            restam.Remove(de);
            yield return de;
        }
    }

    // O que o jogo mostrava no mesmo momento. Magia, ele ainda não tem
    private void TocaDeAntes(Vector2 onde, Vector2 rumo)
    {
        var corpo = onde + new Vector2(0, -12);
        switch (Escolhido)
        {
            case "corte" or "corte_critico": Efeitos.Golpe(_areaAtiva, onde - rumo * 18f, rumo); break;
            case "martelo" or "martelo_area" or "martelo_area_maior":
                float alcance = Escolhido switch { "martelo" => 30f, "martelo_area" => 80f, _ => 108f };
                Efeitos.Anel(_areaAtiva, onde, alcance, 0.25, Estilo.Latao, 6f);
                Efeitos.Rachas(_areaAtiva, onde, alcance);
                break;
            case "bloqueio": Efeitos.Faiscas(_areaAtiva, corpo + rumo * 14f, rumo); break;
            case "flecha": Efeitos.Lascas(_areaAtiva, onde + new Vector2(0, -Flecha2D.Altura), -rumo); break;
            case "cura": Efeitos.Texto(_areaAtiva, onde, "+20", Estilo.Cura, _areaAtiva.Jogador.ZoomCamera); break;
        }
    }

    // ---- No combate ----

    // O golpe já foi resolvido pelo Motor: aqui só se escolhe como ele aparece
    protected override void Apresenta(Momento momento, Vector2 onde, Vector2 rumo, float alcance = 0f)
    {
        if (_conjunto == Conjunto.Alternados) // um de cada
            _vezDosDeAntes = !_vezDosDeAntes;
        var corpo = onde + new Vector2(0, -12) + rumo * 14f;
        if (UsaNovos && momento == Momento.Flecha) // não foi adotada: o jogo mostra as lascas
            _areaAtiva.AddChild(Efeito("flecha", onde, rumo));
        else if (UsaNovos || momento == Momento.Flecha)
            base.Apresenta(momento, onde, rumo, alcance);
        else if (momento == Momento.Pancada)
        {
            Efeitos.Anel(_areaAtiva, onde, alcance, 0.25, Estilo.Latao, 6f);
            Efeitos.Rachas(_areaAtiva, onde, alcance);
        }
        else if (momento == Momento.Bloqueio)
            Efeitos.Faiscas(_areaAtiva, corpo, rumo);
        else if (momento == Momento.BloqueioMagico)
            Efeitos.Respingo(_areaAtiva, corpo, new Color("b9e2ff"));
        // o corte, o crítico, o martelo e a cura não tinham nada seu
    }

    // ---- O relógio e a ficha ----

    public override void _PhysicsProcess(double delta)
    {
        if (!_combate && Input.IsActionPressed("atacar"))
            Input.ActionRelease("atacar"); // na vitrine, o clique escolhe; não golpeia
        if (_medindo)
        {
            if (_instante >= 8)
            {
                _remontou = true;
                Prepara(Nomes[0], 0, true, ++_rodada % Lutas.Length);
                if (_nasTrocas && _rodada % 15 == 0) // como se trocasse de área a cada dois minutos
                    GC.Collect(0, GCCollectionMode.Forced, true);
            }
            _instante = _instante >= 8 ? 0 : _instante + 1.0 / 60;
            PassoDaLuta(_rodada % Lutas.Length, _instante);
        }
        base._PhysicsProcess(delta);
        if (_areaAtiva == null || GetTree().Paused)
            return;
        if (_combate && _partida.MonstrosAtuais.Count == 0 && (_espera -= delta) < -1.5)
        {
            _espera = 0.6;
            Recomeca();
        }
        if (_combate || !_repete || (_relogio -= delta) > 0)
            return;
        _relogio = _espera + (EfeitoVisual.Folhas.TryGetValue(Escolhido, out var f) ? f.Loop && !Impactos.ContainsKey(Escolhido) ? 2.4 : f.Duracao : 0.5);
        Toca();
    }

    private void Escreve()
    {
        foreach (var texto in _textos)
            texto();
        _ficha.Text = Escolhido == Cadeia
            ? "Raio em cadeia\nDesenhado na hora pelo Godot, porque liga\ndois pontos quaisquer. 0,26 s"
            : EfeitoVisual.Folhas[Escolhido] is var f ? $"{f.Titulo}\n{(f.Origem == "pixelfx" ? "Do PixelFX, com as nossas cores e medidas" : "Nosso, com o motor de desenho do PixelFX")}\n{f.Quadros} quadros a {f.Fps}/s: {f.Duracao:0.00} s{(f.Loop ? ", em laço" : "")}\n{(f.Direcional ? "16 rumos" : "Sem rumo")}, {f.Memoria / 1048576.0:0.0} MB de textura" : "";
        bool noJogo = EfeitoVisual.Folhas.TryGetValue(Escolhido, out var folha) && folha.Pasta == EfeitoVisual.Pasta;
        _ficha.Text += noJogo ? "\nNo jogo" : "\nExperimental";
        if (_conjunto != Conjunto.Novos)
            _ficha.Text += UsaNovos ? ". Agora: o novo" : noJogo || Escolhido == "flecha" ? ". Agora: o de antes" : ". Não há equivalente";
    }

    private void CriaPainelDeEfeitos()
    {
        AddChild(_camada = new CanvasLayer { Layer = 6 });
        var caixa = new PanelContainer { Theme = Estilo.CriaTema() };
        caixa.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        caixa.GrowHorizontal = Control.GrowDirection.Begin;
        caixa.OffsetTop = 12;
        caixa.OffsetRight = -12;
        _camada.AddChild(caixa);
        var lista = new VBoxContainer();
        lista.AddThemeConstantOverride("separation", 2);
        caixa.AddChild(lista);
        lista.AddChild(_ficha = Estilo.Rotulo("", Estilo.Latao, 14));
        _ficha.CustomMinimumSize = new Vector2(300, 100);

        void Botao(Func<string> texto, Action proximo, bool recomeca = false)
        {
            var botao = new Button { FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
            botao.AddThemeFontSizeOverride("font_size", 14);
            _textos.Add(() => botao.Text = texto());
            botao.Pressed += () => { proximo(); if (recomeca) Recomeca(); else Escreve(); };
            lista.AddChild(botao);
        }
        Botao(() => $"F3  Efeito {_efeito + 1} de {Nomes.Length}", () => Passa(1));
        Botao(() => "F4  Tocar", Toca);
        Botao(() => "F6  Repetir: " + (_repete ? "sim" : "não"), () => _repete = !_repete);
        Botao(() => "F7  Conjunto: " + _conjunto switch { Conjunto.Novos => "os novos", Conjunto.DeAntes => "os de antes", _ => "alternados" }, AlternaConjunto);
        Botao(() => "F8  Fundo: " + Fundos[_fundo].Nome, () => _fundo = (_fundo + 1) % Fundos.Length, true);
        Botao(() => "F10 Modo: " + (_combate ? "combate" : "vitrine"), () => _combate = !_combate, true);
        Botao(() => "Luta: " + Lutas[_luta].Nome, () => _luta = (_luta + 1) % Lutas.Length, true);
        Botao(() => "Local: " + (Locais[_local] == 0 ? "campo" : Mundo.LocalPorID(Locais[_local]).Nome), () => _local = (_local + 1) % Locais.Length, true);
        Botao(() => "Onde: " + _lugar switch { Lugar.NoAlvo => "no alvo", Lugar.EmQuemConjura => "em quem conjura", _ => "espalhado em volta" }, () => _lugar = (Lugar)(((int)_lugar + 1) % 3));
        Botao(() => "Quantos: " + _quantos, () => _quantos = _quantos switch { 1 => 10, 10 => 25, 25 => 50, 50 => 100, _ => 1 });
        Botao(() => $"Luz do efeito: {_brilho * 100:0}%", () => _brilho = _brilho switch { 1f => 0.5f, 0.5f => 0f, _ => 1f });
        Botao(() => "Ilumina o cenário: " + (_ilumina ? "sim" : "não"), () => _ilumina = !_ilumina);
        Botao(() => "Clarões: " + (Preferencias.MenosClaroes ? "reduzidos" : "normais"), () => Preferencias.MenosClaroes = !Preferencias.MenosClaroes);
        Botao(() => $"Aproximação: {_areaAtiva?.Jogador.ZoomCamera ?? 2f:0}x", Aproxima);
        Botao(() => $"Ritmo: {Engine.TimeScale * 100:0}%", () => Engine.TimeScale = Engine.TimeScale switch { 1 => 0.5, 0.5 => 0.2, _ => 1 });
        Botao(() => "Protagonista: " + (_protagonista == 0 ? "ele" : "ela"), () => _protagonista = 1 - _protagonista, true);
    }

    private void Aproxima()
    {
        if (_areaAtiva?.Jogador is not { } eu)
            return;
        eu.ZoomCamera = eu.ZoomCamera >= 4f ? 1f : eu.ZoomCamera + 1f;
        GetViewport().GetCamera2D().Zoom = Vector2.One * eu.ZoomCamera;
    }

    private void Passa(int n)
    {
        _efeito = (_efeito + n + Nomes.Length) % Nomes.Length;
        _relogio = 0;
        Escreve();
    }

    private void AlternaConjunto()
    {
        _conjunto = (Conjunto)(((int)_conjunto + 1) % 3);
        _vezDosDeAntes = false;
        Escreve();
    }

    public override void _Input(InputEvent evento)
    {
        // Com um menu aberto, as teclas são dele; no título, só F1, que volta
        Action pedido = evento is InputEventKey { Pressed: true, Echo: false } tecla && (!GetTree().Paused || _areaAtiva == null && tecla.Keycode == Key.F1) ? tecla.Keycode switch
        {
            Key.F1 => Recomeca,
            Key.F2 => () => Passa(-1),
            Key.F3 => () => Passa(1),
            Key.F4 => Toca,
            Key.F6 => () => { _repete = !_repete; Escreve(); },
            Key.F7 => AlternaConjunto,
            Key.F8 => () => { _fundo = (_fundo + 1) % Fundos.Length; Recomeca(); },
            Key.F10 => () => { _combate = !_combate; Recomeca(); },
            Key.F11 => () => _camada.Visible = !_camada.Visible,
            _ => null,
        } : null;
        if (pedido == null)
        {
            if (_combate || evento is not InputEventKey { Keycode: Key.Tab }) // os encontros da Arena são do combate
                base._Input(evento);
            return;
        }
        GetViewport().SetInputAsHandled();
        pedido();
    }

    // O clique que nenhum botão quis: o efeito, onde se clicou
    public override void _UnhandledInput(InputEvent evento)
    {
        if (!_combate && _areaAtiva != null && !GetTree().Paused && evento is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            TocaEm(_areaAtiva.GetGlobalMousePosition());
            GetViewport().SetInputAsHandled();
            return;
        }
        // Na vitrine não há mochila nem golpe: só a pausa
        if (_combate || _areaAtiva == null || GetTree().Paused || evento.IsActionPressed("ui_cancel"))
            base._UnhandledInput(evento);
    }

    // ---- Sozinho ----

    private async Task Espera(double segundos)
    {
        for (int i = 0; i < segundos * 60; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private async Task Roda(string pedido)
    {
        try
        {
            if (pedido == "medir")
                await Mede();
            else if (pedido == "primeira")
                await MedePrimeiraVez();
            else if (pedido.StartsWith("coletas"))
                await MedeColetas(pedido.Contains("forcada"), pedido.Contains("trocas"), pedido.Contains("longa") ? 1800 : 300);
            else if (pedido.StartsWith("fotos,"))
                await Fotografa(pedido[6..]);
            else if (pedido == "roteiro")
                await Demonstra();
            else if (pedido == "lutas")
                await DemonstraLutas();
            else
                GD.PrintErr($"--vfx={pedido}: não conheço");
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
        }
        GetTree().Quit();
    }

    private void Fotografa(string pasta, string nome) => GetViewport().GetTexture().GetImage().SavePng($"{pasta}/{nome}.png");

    // Cada efeito no meio do que faz, de dia e de noite
    private async Task Fotografa(string pasta)
    {
        _repete = false;
        foreach (int fundo in new[] { 0, 2 })
            for (int e = 0; e < Nomes.Length; e++)
            {
                _ilumina = fundo != 0;
                Prepara(Nomes[e], fundo, false, 0);
                await Espera(0.4);
                Toca();
                bool voa = Impactos.ContainsKey(Nomes[e]);
                await Espera(0.1);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Fotografa(pasta, $"{Nomes[e]}_{fundo}_a");
                await Espera(voa ? 0.25 : 0.12);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Fotografa(pasta, $"{Nomes[e]}_{fundo}_b");
            }
    }

    // Para gravar: cada um na vitrine e, depois, as magias no meio de um grupo
    private async Task Demonstra()
    {
        _repete = false;
        _sozinho = _ilumina = true;
        for (int e = 0; e < Nomes.Length; e++)
        {
            Prepara(Nomes[e], e % 2 == 0 ? 2 : 0, false, 0);
            await Espera(0.3);
            Toca();
            await Espera(1.3);
        }
        foreach (string magia in new[] { "fogo_projetil", "gelo_lanca", Cadeia, "gelo_nova" })
        {
            Prepara(magia, 2, true, 0);
            await Espera(0.8);
            Toca();
            await Espera(1.8);
        }
    }

    // As mesmas lutas, com os efeitos de antes e com os novos
    private async Task DemonstraLutas()
    {
        _repete = false;
        _sozinho = true;
        for (int luta = 0; luta < Lutas.Length; luta++)
            foreach (var conjunto in new[] { Conjunto.DeAntes, Conjunto.Novos })
            {
                _conjunto = conjunto;
                await Luta(luta, 7);
            }
    }

    // Uma luta de verdade, pelas teclas: golpeia, bloqueia, usa as habilidades e bebe
    private async Task Luta(int luta, double segundos)
    {
        Prepara(Nomes[0], 0, true, luta);
        for (double t = 0; t < segundos; t += 1.0 / 60)
        {
            PassoDaLuta(luta, t);
            await Espera(1.0 / 60);
        }
        Segura(Bloquear, false);
        Segura(Atacar, false);
    }

    private static readonly StringName Atacar = "atacar", Bloquear = "bloquear";

    private void PassoDaLuta(int luta, double t)
    {
        if (_areaAtiva.Inimigos.Count > 0)
            _areaAtiva.Jogador.Encara(_areaAtiva.Inimigos.MinBy(i => i.Position.DistanceSquaredTo(Eu)).Position - Eu);
        bool guarda = luta == 0 && t % 3.5 < 1.8;
        Segura(Bloquear, guarda);
        // o arco solta quando a tecla sobe
        Segura(Atacar, !guarda && (luta != 2 || t % 1.1 < 0.9));
        if (t % 2.5 < 1.0 / 60 && t > 1)
            PedeHabilidade((int)(t / 2.5) % 2);
        if (Math.Abs(t - 4) < 0.5 / 60)
        {
            _imortal = false;
            _partida.Jogador.VidaAtual /= 2;
            _UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });
            _imortal = true;
        }
    }

    private static void Segura(StringName acao, bool sim)
    {
        if (sim && !Input.IsActionPressed(acao))
            Input.ActionPress(acao);
        else if (!sim && Input.IsActionPressed(acao))
            Input.ActionRelease(acao);
    }

    // O que pode ter custado um quadro: a coleta de lixo do .NET, desenhos preparados pela placa e métodos compilados
    private static string Contexto() => $"coletas {GC.CollectionCount(0)} ({GC.GetTotalPauseDuration().TotalMilliseconds:0.0} ms), desenhos preparados {Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw)}, métodos {System.Runtime.JitInfo.GetCompiledMethodCount()} ({System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds:0.0} ms)";

    private void SemLimiteDeQuadros()
    {
        _repete = false;
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.AlwaysOnTop, true); // coberta, o Windows a segura
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
    }

    // A primeira vez de cada efeito, num processo novo, e a segunda: o pior dos 60 quadros seguintes
    private async Task MedePrimeiraVez()
    {
        SemLimiteDeQuadros();
        Monta(10, 0, 5, 1);
        _imortal = true;
        foreach (var i in _areaAtiva.Inimigos)
            i.ProcessMode = ProcessModeEnum.Disabled;
        await Espera(2);
        GD.Print("efeito | criar, ms | pior quadro, ms | antes -> depois");
        foreach (string nome in Nomes.Where(n => n != Cadeia))
            for (int vez = 1; vez <= 2; vez++)
            {
                string antesDisso = Contexto();
                ulong antes = Time.GetTicksUsec();
                _areaAtiva.AddChild(Efeito(nome, Eu, Vector2.Right));
                double criar = (Time.GetTicksUsec() - antes) / 1000.0, pior = 0;
                for (int q = 0; q < 60; q++)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    ulong agora = Time.GetTicksUsec();
                    pior = Math.Max(pior, (agora - antes) / 1000.0);
                    antes = agora;
                }
                GD.Print($"{nome}, {vez}a vez | {criar:0.00} | {pior:0.00} | {antesDisso} -> {Contexto()}");
                await Espera(0.3);
            }
    }

    // ---- A coleta de lixo do .NET, numa luta comprida ----

    private bool _medindo, _forcada, _nasTrocas, _remontou;
    private double _instante;
    private int _rodada;
    private readonly List<double> _quadros = new(200000), _pausas = new(4096), _nasRemontagens = new(4096);
    private long _quadroAntes, _recolhido, _pausaAntes;

    public override void _Process(double delta)
    {
        if (_medindo)
            AnotaQuadro();
        base._Process(delta);
    }

    // De um quadro ao seguinte; e o que as coletas pararam nele, seja qual for a estratégia. O quadro em que a luta é
    // remontada conta à parte: no jogo, é a troca de área
    private void AnotaQuadro()
    {
        double espera = 0; // a dos finalizadores, que o .NET não conta como pausa
        if (_forcada && GC.GetTotalAllocatedBytes() - _recolhido >= 2 << 20) // a que o jogo já teve: ver PROJECT_CONTEXT.md
        {
            GC.Collect(0, GCCollectionMode.Forced, true);
            long comeco = System.Diagnostics.Stopwatch.GetTimestamp();
            GC.WaitForPendingFinalizers();
            espera = System.Diagnostics.Stopwatch.GetElapsedTime(comeco).TotalMilliseconds;
            _recolhido = GC.GetTotalAllocatedBytes();
        }
        long agora = System.Diagnostics.Stopwatch.GetTimestamp(), pausa = GC.GetTotalPauseDuration().Ticks;
        if (_quadroAntes != 0 && !_remontou)
            _quadros.Add((agora - _quadroAntes) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        if (pausa != _pausaAntes)
            (_remontou ? _nasRemontagens : _pausas).Add((pausa - _pausaAntes) / 10000.0 + espera);
        (_quadroAntes, _pausaAntes, _remontou) = (agora, pausa, false);
    }

    private async Task MedeColetas(bool forcada, bool nasTrocas, int segundos)
    {
        (_forcada, _nasTrocas, _sozinho) = (forcada, nasTrocas, true);
        Prepara(Nomes[0], 0, true, 0);
        (_instante, _rodada, _medindo) = (0, 0, true);
        await Espera(16 * Lutas.Length); // cada luta duas vezes: o que só acontece uma vez, como compilar e sintetizar os sons
        foreach (var lista in new[] { _quadros, _pausas, _nasRemontagens })
            lista.Clear();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        int[] antes = { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        long alocado = _recolhido = GC.GetTotalAllocatedBytes();
        (_quadroAntes, _pausaAntes) = (0, GC.GetTotalPauseDuration().Ticks);
        await Espera(segundos);
        _medindo = false;
        alocado = GC.GetTotalAllocatedBytes() - alocado;
        double picoMB = System.Diagnostics.Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0;
        var q = _quadros.OrderBy(x => x).ToList();
        double Em(double p) => q[(int)((q.Count - 1) * p)];
        GD.Print($"{(forcada ? "forçada, a cada 2 MB" : nasTrocas ? "automática, e uma a cada dois minutos" : "automática")}, {segundos} s de luta, {q.Count} quadros");
        GD.Print($"  quadro (ms): mediana {Em(0.5):0.00} | 95% {Em(0.95):0.00} | 99% {Em(0.99):0.00} | 99,9% {Em(0.999):0.00} | pior {q[^1]:0.0} | acima de 16,7: {q.Count(x => x > 16.7)}");
        static string Resumo(List<double> p) => p.Count == 0 ? "nenhuma" : $"{p.Count}, média {p.Average():0.0} ms, pior {p.Max():0.0} ms, total {p.Sum():0} ms, {p.Count(x => x > 16.7)} acima de 16,7 ms";
        GD.Print($"  pausas na luta: {Resumo(_pausas)}");
        GD.Print($"  pausas ao trocar de área: {Resumo(_nasRemontagens)}");
        GD.Print($"  coletas: {GC.CollectionCount(0) - antes[0]} (que chegaram à geração 1: {GC.CollectionCount(1) - antes[1]}; à 2: {GC.CollectionCount(2) - antes[2]})");
        GD.Print($"  alocado {alocado / 1048576.0:0.0} MB, {alocado / (segundos * 60.0):0} B por passo; memória do processo {System.Environment.WorkingSet / 1048576.0:0} MB, pico {picoMB:0} MB; do .NET {GC.GetTotalMemory(false) / 1048576.0:0.0} MB");
    }

    // O custo de manter N efeitos vivos sobre um grupo de 25 inimigos. Sem limite de quadros
    private async Task Mede()
    {
        SemLimiteDeQuadros();
        var tela = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(tela, true);
        GD.Print("efeitos vivos | ms por quadro (mediana) | 99% | pior | GPU ms | desenhos | nós | sobraram");
        foreach (var (titulo, n, deAntes, luz) in new[]
        {
            ("nenhum", 0, false, false), ("10 de antes", 10, true, false), ("50 de antes", 50, true, false), ("1 novos", 1, false, false), ("10 novos", 10, false, false), ("25 novos", 25, false, false),
            ("50 novos", 50, false, false), ("100 novos", 100, false, false), ("10 e luz no cenário", 10, false, true), ("50 e luz no cenário", 50, false, true),
        })
        {
            Monta(10, 0, 5, 1);
            _imortal = true;
            _ilumina = luz;
            foreach (var i in _areaAtiva.Inimigos)
                i.ProcessMode = ProcessModeEnum.Disabled;
            await Espera(1);
            int nosAntes = _areaAtiva.GetChildCount(), vez = 0;
            var vivos = new List<Node>();
            var tempos = new List<double>();
            double gpu = 0, desenhos = 0;
            ulong antes = Time.GetTicksUsec();
            string antesDisso = Contexto();
            for (int q = 0; q < 1500; q++)
            {
                vivos.RemoveAll(v => !IsInstanceValid(v) || v.IsQueuedForDeletion());
                while (vivos.Count < n)
                {
                    vez++;
                    var onde = Eu + Vector2.FromAngle(vez * 2.4f) * (20f + vez * 7 % 150);
                    if (deAntes)
                    {
                        int filhos = _areaAtiva.GetChildCount();
                        Efeitos.Golpe(_areaAtiva, onde, Vector2.FromAngle(vez));
                        vivos.Add(_areaAtiva.GetChild(filhos));
                        continue;
                    }
                    var efeito = Efeito(Nomes[vez % (Nomes.Length - 1)], onde, Vector2.FromAngle(vez));
                    _areaAtiva.AddChild(efeito);
                    vivos.Add(efeito);
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ulong agora = Time.GetTicksUsec();
                if (agora - antes > 8000)
                    GD.Print($"   quadro {q}: {(agora - antes) / 1000.0:0.0} ms; {antesDisso} -> {Contexto()}");
                antesDisso = Contexto();
                if (q >= 100)
                {
                    tempos.Add((agora - antes) / 1000.0);
                    gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(tela);
                    desenhos += Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
                }
                antes = agora;
            }
            double nos = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
            await Espera(3);
            tempos.Sort();
            GD.Print($"{titulo} | {tempos[tempos.Count / 2]:0.00} | {tempos[tempos.Count * 99 / 100]:0.00} | {tempos[^1]:0.0} | {gpu / tempos.Count:0.00} | {desenhos / tempos.Count:0} | {nos:0} | {_areaAtiva.GetChildCount() - nosAntes}");
        }
    }
}
