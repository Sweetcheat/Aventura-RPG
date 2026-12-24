using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* Laboratório de efeitos visuais (Fase 22-B.0; fora do jogo e da exportação). Compara os efeitos do jogo com
   os candidatos de Experimentos/vfx, sem mudar regra nenhuma.
     Abrir:  <godot> --path AventuraRPG.Godot res://Experimentos/LaboratorioVFX.tscn
     Vitrine: inimigos parados; o painel escolhe o efeito, onde, quantos, a luz e o fundo. Clicar no chão o toca ali.
     Combate: o jogo de verdade, com espada e escudo, martelo ou arco; F7 troca o conjunto de efeitos no meio
              da luta. F4 lança o efeito escolhido como magia, que não fere.
     F1 recomeça   F2/F3 efeito   F4 toca   F6 repete   F7 candidatos/atuais/alternados   F8 fundo   F10 vitrine/combate
     F11 esconde o painel   Tab: o painel da Arena (encontro, mapa, personagem)
     Depois de --:  --vfx=medir (o custo; em janela)   --vfx=fotos,<pasta>   --vfx=roteiro (todos, um a um)   --vfx=lutas (os do jogo e os candidatos)
   Joga num save e em preferências temporários: os de verdade nunca são abertos. */
public partial class LaboratorioVFX : Arena
{
    private enum Conjunto { Candidatos, Atuais, Alternados }
    private enum Lugar { NoAlvo, EmQuemConjura, EmVolta }

    private static readonly (string Nome, Color Luz)[] Fundos =
    {
        ("Dia", Colors.White), ("Tarde na vila", new Color(1f, 0.90f, 0.76f)), ("Noite na mata", new Color(0.38f, 0.43f, 0.66f)), ("Candeias, no Silêncio", new Color(0.46f, 0.46f, 0.70f)),
    };
    // Locais de verdade, para ver o efeito sobre o chão deles. 0: o campo do laboratório
    private static readonly int[] Locais = { 0, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS };
    private static readonly (string Nome, int Personagem, int Escudo)[] Lutas =
    {
        ("Espada e escudo", 13, Mundo.ITEM_ID_ESCUDO_DE_TABUAS), ("Martelo", 12, 0), ("Arco", 29, 0),
    };
    private static readonly Dictionary<string, string> Impactos = new()
    {
        ["fogo_projetil"] = "fogo_explosao", ["gelo_lanca"] = "gelo_impacto", ["arcano_orbe"] = "arcano_impacto", ["arcano_orbe_violeta"] = "arcano_impacto_violeta",
    };
    private const string Cadeia = "raio_em_cadeia"; // desenhado na hora, e não de uma folha
    private static readonly string[] Nomes = EfeitoVisual.Folhas.Keys.Append(Cadeia).ToArray();

    private int _efeito, _fundo, _local, _luta, _quantos = 1, _protagonista;
    private Conjunto _conjunto;
    private Lugar _lugar;
    private bool _repete = true, _combate, _ilumina, _vezDosAtuais;
    private bool _sozinho; // sem o painel, para gravar
    private ulong _golpeDoMartelo;
    private float _brilho = 1f;
    private double _relogio, _espera = 0.6;
    private List<Resource> _carregados;
    private CanvasLayer _camada;
    private Label _ficha;
    private readonly List<Action> _textos = new();

    private string Escolhido => Nomes[_efeito];
    private bool UsaCandidatos => _conjunto == Conjunto.Candidatos || _conjunto == Conjunto.Alternados && !_vezDosAtuais;

    public override void _Ready()
    {
        // Antes de tudo: as preferências são as de fábrica, num arquivo temporário: o que se muda aqui não sai daqui
        Preferencias.Caminho = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aventura_vfx_{OS.GetProcessId()}.cfg");
        _carregados = EfeitoVisual.Carrega();
        base._Ready();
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
            _vezDosAtuais = !_vezDosAtuais;
        var onde = _lugar == Lugar.NoAlvo && !_combate ? Alvo : Eu;
        if (Escolhido is "cura" or "arcano_circulo" or "bloqueio" or "martelo_area")
            onde = Eu; // estes são sempre de quem os faz
        if (_combate && Escolhido is "raio_queda" or "fogo_explosao" or "gelo_impacto" && _areaAtiva.Inimigos.Count > 0)
            onde = _areaAtiva.Inimigos.MinBy(i => i.Position.DistanceSquaredTo(Eu)).Position;
        for (int i = 0; i < _quantos; i++)
            TocaEm(onde + (_quantos == 1 && _lugar != Lugar.EmVolta ? Vector2.Zero : Vector2.FromAngle(i * 2.4f) * (30f + 17f * Mathf.Sqrt(i))));
        Escreve();
    }

    private EfeitoVisual Candidato(string nome, Vector2 onde, Vector2 rumo = default) =>
        new(nome, onde, rumo) { Brilho = _brilho, Ilumina = _ilumina, Dura = 2.4 };

    private void TocaEm(Vector2 onde)
    {
        var rumo = _combate ? _areaAtiva.Jogador.Frente : onde == Eu ? Vector2.Right : (onde - Eu).Normalized();
        if (!UsaCandidatos)
        {
            TocaAtual(onde, rumo);
            return;
        }
        if (Escolhido == Cadeia)
            _areaAtiva.AddChild(new RaioEmCadeia(new[] { Eu }.Concat(Salta(Eu, 4))));
        else if (Impactos.TryGetValue(Escolhido, out string impacto))
            Lanca(Escolhido, impacto, rumo, _combate ? 260f : Mathf.Max(40f, onde.DistanceTo(Eu)));
        else
            _areaAtiva.AddChild(Candidato(Escolhido, onde, rumo));
    }

    private void Lanca(string projetil, string impacto, Vector2 rumo, float alcance)
    {
        var area = _areaAtiva;
        area.AddChild(new ProjetilVisual(projetil, Eu, rumo, alcance)
        {
            Cria = Candidato,
            AoChegar = onde => area.AddChild(Candidato(impacto, onde + (impacto.StartsWith("arcano_impacto") ? Vector2.Down : Vector2.Zero))),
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

    // O que o jogo mostra hoje no mesmo momento. Magia, ele ainda não tem
    private void TocaAtual(Vector2 onde, Vector2 rumo)
    {
        var corpo = onde + new Vector2(0, -12);
        switch (Escolhido)
        {
            case "corte" or "corte_critico": Efeitos.Golpe(_areaAtiva, onde - rumo * 18f, rumo); break;
            case "martelo" or "martelo_area":
                float alcance = Escolhido == "martelo" ? 30f : 80f;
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
    protected override bool ApresentaOutro(Momento momento, Vector2 onde, Vector2 rumo, float medida)
    {
        if (_conjunto == Conjunto.Alternados) // um de cada
            _vezDosAtuais = !_vezDosAtuais;
        if (!UsaCandidatos)
            return false;
        var arma = _partida.ArmaSelecionada;
        bool martelo = arma.Tipo == TipoDeArma.Martelo;
        // O Motor não diz à tela qual golpe foi crítico: passar do máximo comum da arma é um sinal quase igual
        bool forte = momento == Momento.Acerto && medida > _partida.Jogador.DanoCom(arma).Maximo;
        string nome = momento switch
        {
            Momento.Acerto => martelo ? "martelo" : forte ? "corte_critico" : "corte",
            Momento.Pancada => "martelo_area",
            Momento.Bloqueio or Momento.BloqueioMagico => "bloqueio",
            Momento.Flecha => "flecha",
            _ => "cura",
        };
        if (momento == Momento.Acerto && _uso is { Habilidade.Atordoa: > 0, Habilidade.Forma: Forma.EmVolta })
            return false; // a pancada no chão já diz tudo: um impacto por inimigo seria lama
        if (martelo && momento == Momento.Acerto)
        {
            // Um só por golpe, e não um por inimigo: três impactos juntos escondem os três
            if (_golpeDoMartelo == Engine.GetPhysicsFrames())
                return false;
            _golpeDoMartelo = Engine.GetPhysicsFrames();
        }
        if (momento == Momento.Pancada) // a folha tem um tamanho só; quem diz até onde o golpe vai é o anel
            Efeitos.Anel(_areaAtiva, onde, medida, 0.25, Estilo.Latao, 2f);
        _areaAtiva.AddChild(Candidato(nome, onde, rumo));
        if (forte)
            _areaAtiva.Jogador.Treme(0.6f); // e obedece à preferência de tremor
        return true;
    }

    // ---- O relógio e a ficha ----

    public override void _PhysicsProcess(double delta)
    {
        if (!_combate && Input.IsActionPressed("atacar"))
            Input.ActionRelease("atacar"); // na vitrine, o clique escolhe; não golpeia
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
        if (_conjunto != Conjunto.Candidatos)
            _ficha.Text += UsaCandidatos ? "\nAgora: o candidato" : Escolhido is "corte" or "corte_critico" or "martelo" or "martelo_area" or "bloqueio" or "flecha" or "cura" ? "\nAgora: o do jogo" : "\nO jogo ainda não tem um equivalente";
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
        Botao(() => "F7  Conjunto: " + _conjunto switch { Conjunto.Candidatos => "candidatos", Conjunto.Atuais => "os do jogo", _ => "alternados" }, AlternaConjunto);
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
        _vezDosAtuais = false;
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

    // As mesmas lutas, com os efeitos do jogo e com os candidatos
    private async Task DemonstraLutas()
    {
        _repete = false;
        _sozinho = true;
        for (int luta = 0; luta < Lutas.Length; luta++)
            foreach (var conjunto in new[] { Conjunto.Atuais, Conjunto.Candidatos })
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
            if (_areaAtiva.Inimigos.Count > 0)
                _areaAtiva.Jogador.Encara(_areaAtiva.Inimigos.MinBy(i => i.Position.DistanceSquaredTo(Eu)).Position - Eu);
            bool guarda = luta == 0 && t % 3.5 < 1.8;
            Segura("bloquear", guarda);
            // o arco solta quando a tecla sobe
            Segura("atacar", !guarda && (luta != 2 || t % 1.1 < 0.9));
            if (t % 2.5 < 1.0 / 60 && t > 1)
                PedeHabilidade((int)(t / 2.5) % 2);
            if (Math.Abs(t - 4) < 0.5 / 60)
            {
                _imortal = false;
                _partida.Jogador.VidaAtual /= 2;
                _UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });
                _imortal = true;
            }
            await Espera(1.0 / 60);
        }
        Segura("bloquear", false);
        Segura("atacar", false);
    }

    private static void Segura(string acao, bool sim)
    {
        if (sim && !Input.IsActionPressed(acao))
            Input.ActionPress(acao);
        else if (!sim && Input.IsActionPressed(acao))
            Input.ActionRelease(acao);
    }

    // O custo de manter N efeitos vivos sobre um grupo de 25 inimigos. Sem limite de quadros
    private async Task Mede()
    {
        _repete = false;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        var tela = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(tela, true);
        GD.Print("efeitos vivos | ms por quadro (mediana) | 99% | pior | GPU ms | desenhos | nós | sobraram");
        foreach (var (titulo, n, atuais, luz) in new[]
        {
            ("nenhum", 0, false, false), ("10 do jogo", 10, true, false), ("50 do jogo", 50, true, false), ("1 candidato", 1, false, false), ("10 candidatos", 10, false, false), ("25 candidatos", 25, false, false),
            ("50 candidatos", 50, false, false), ("100 candidatos", 100, false, false), ("10 e luz no cenário", 10, false, true), ("50 e luz no cenário", 50, false, true),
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
            for (int q = 0; q < 1500; q++)
            {
                vivos.RemoveAll(v => !IsInstanceValid(v) || v.IsQueuedForDeletion());
                while (vivos.Count < n)
                {
                    vez++;
                    var onde = Eu + Vector2.FromAngle(vez * 2.4f) * (20f + vez * 7 % 150);
                    if (atuais)
                    {
                        int filhos = _areaAtiva.GetChildCount();
                        Efeitos.Golpe(_areaAtiva, onde, Vector2.FromAngle(vez));
                        vivos.Add(_areaAtiva.GetChild(filhos));
                        continue;
                    }
                    var efeito = Candidato(Nomes[vez % (Nomes.Length - 1)], onde, Vector2.FromAngle(vez));
                    _areaAtiva.AddChild(efeito);
                    vivos.Add(efeito);
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ulong agora = Time.GetTicksUsec();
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
