using System;
using System.Collections.Generic;
using Godot;
using Motor;

/* A criação do personagem: os dois protagonistas em casa, junto ao fogo. Quem é
   escolhido fica na luz e se mostra de todos os lados; o outro espera na penumbra.
   Só apresenta e pede: a aventura nasce no Jogo, e só se for confirmada. */
public partial class PainelCriacao : PainelJanela
{
    public event Action<string, Aparencia> Criado;
    public event Action Cancelado;

    private const string Arte = "res://assets/arte/";
    private const int Escala = 4; // pixels da tela por pixel da arte
    private static readonly Vector2 Palco = new(900, 304);
    private const float Chao = -28; // onde a parede encontra o piso

    // Como o escolhido se mostra: gesto e segundos
    private static readonly (string Gesto, double Tempo)[] Passeio =
        { ("idle_down", 1.8), ("run_down", 1.2), ("run_right", 1.2), ("run_up", 1.2), ("run_left", 1.2) };

    private record Figura(Button Cartao, AnimatedSprite2D Corpo, Sprite2D Luz, Label Nome);
    private readonly Dictionary<Aparencia, Figura> _figuras = new();
    private TextureRect _retrato;
    private CampoNome _campo;
    private Button _volta;
    private double _tempo;
    private int _passo;

    public Aparencia Escolhida { get; private set; }

    public override void _Ready()
    {
        var conteudo = CriaJanela("Quem vai viver esta aventura?", () => "Setas e Enter, ou mouse     Esc voltar", 940);
        var subtitulo = Estilo.Rotulo("A escolha é só de aparência. O resto da história é com você.", Estilo.TextoSuave);
        subtitulo.HorizontalAlignment = HorizontalAlignment.Center;
        conteudo.AddChild(subtitulo);

        var moldura = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var borda = Estilo.Espaco(Estilo.LataoEscuro);
        borda.SetContentMarginAll(2);
        moldura.AddThemeStyleboxOverride("panel", borda);
        conteudo.AddChild(moldura);
        var palco = new Control { CustomMinimumSize = Palco, ClipContents = true, TextureFilter = TextureFilterEnum.Nearest };
        moldura.AddChild(palco);
        CriaCena(palco);

        var linha = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        linha.AddThemeConstantOverride("separation", 20);
        conteudo.AddChild(linha);
        var quadro = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        quadro.AddThemeStyleboxOverride("panel", borda);
        linha.AddChild(quadro);
        quadro.AddChild(_retrato = Estilo.Icone("retrato", 48, 0, 2));
        var coluna = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        linha.AddChild(coluna);
        coluna.AddChild(Estilo.Rotulo("Como vai se chamar?", Estilo.Latao));
        _campo = new CampoNome();
        _campo.Confirmado += nome => Criado?.Invoke(nome, Escolhida);
        coluna.AddChild(_campo);

        var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        botoes.AddThemeConstantOverride("separation", 24);
        conteudo.AddChild(botoes);
        var comeca = Estilo.ItemMenu("Começar", () => _campo.Confirma());
        var volta = _volta = Estilo.ItemMenu("Voltar", () => Cancelado?.Invoke());
        foreach (var botao in new[] { comeca, volta })
        {
            botao.CustomMinimumSize = new Vector2(260, 0);
            botoes.AddChild(botao);
            botao.FocusNeighborTop = botao.GetPathTo(_campo.Linha);
        }
        _campo.Linha.FocusNeighborBottom = _campo.Linha.GetPathTo(comeca);
        foreach (var figura in _figuras.Values)
        {
            // Tab também: passar pelo outro cartão mudaria a escolha
            figura.Cartao.FocusNeighborBottom = figura.Cartao.FocusNext = figura.Cartao.GetPathTo(_campo.Linha);
            figura.Cartao.FocusPrevious = figura.Cartao.GetPathTo(volta);
        }
        var (ele, ela) = (_figuras[Aparencia.Masculina].Cartao, _figuras[Aparencia.Feminina].Cartao);
        (ele.FocusNeighborRight, ela.FocusNeighborLeft) = (ele.GetPathTo(ela), ela.GetPathTo(ele));
    }

    // Uma criação nova: ninguém escreveu nada ainda
    public void Prepara()
    {
        _campo.Comeca("");
        Escolhe(Aparencia.Masculina);
    }

    public override void Atualizar(Partida partida) => _figuras[Escolhida].Cartao.GrabFocus();

    private void Escolhe(Aparencia aparencia)
    {
        Escolhida = aparencia;
        _tempo = _passo = 0;
        _retrato.Texture = Figurino.Retrato(aparencia, System.Array.Empty<int>());
        foreach (var (qual, figura) in _figuras)
        {
            bool sim = qual == aparencia;
            figura.Corpo.Modulate = sim ? Colors.White : new Color(0.42f, 0.4f, 0.5f);
            figura.Luz.Visible = sim;
            figura.Nome.AddThemeColorOverride("font_color", sim ? new Color("ffd98a") : Estilo.TextoSuave);
            Mostra(figura.Corpo, "idle_down");
        }
        _campo.Linha.FocusNeighborTop = _campo.Linha.FocusPrevious = _campo.Linha.GetPathTo(_figuras[aparencia].Cartao);
        _volta.FocusNext = _volta.GetPathTo(_figuras[aparencia].Cartao);
    }

    private static void Mostra(AnimatedSprite2D corpo, string gesto)
    {
        corpo.FlipH = gesto.EndsWith("left");
        corpo.Play(gesto.Replace("left", "right"));
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _tempo += delta;
        if (_tempo < Passeio[_passo].Tempo)
            return;
        _tempo = 0;
        _passo = (_passo + 1) % Passeio.Length;
        Mostra(_figuras[Escolhida].Corpo, Passeio[_passo].Gesto);
    }

    // ---- O palco ----

    private void CriaCena(Control palco)
    {
        // A origem é o meio da borda de baixo, em pixels da arte
        var cena = new Node2D { Position = new Vector2(Palco.X / 2, Palco.Y), Scale = new Vector2(Escala, Escala) };
        palco.AddChild(cena);
        CriaCasa(cena);

        foreach (var (aparencia, nome, lado) in new[] { (Aparencia.Masculina, "O aventureiro", -1), (Aparencia.Feminina, "A aventureira", 1) })
        {
            const float pes = -9;
            float x = 58 * lado;
            var luz = Ambiente.Brilho(cena, new Vector2(x, pes - 14), 40f, new Color(1f, 0.72f, 0.38f, 0.55f), true);
            luz.ZIndex = 0;
            var sombra = Efeitos.Sombra(9f, 3f, 2f);
            sombra.Position += new Vector2(x, pes);
            cena.AddChild(sombra);
            var corpo = new AnimatedSprite2D { SpriteFrames = Figurino.De(aparencia).Corpo, Centered = false, Position = new Vector2(x - 16, pes - 32) };
            cena.AddChild(corpo);

            var cartao = new Button { Position = new Vector2(lado < 0 ? 0 : Palco.X / 2, 0), Size = new Vector2(Palco.X / 2, Palco.Y) };
            var nada = new StyleBoxEmpty();
            foreach (string estado in new[] { "normal", "hover", "pressed" })
                cartao.AddThemeStyleboxOverride(estado, nada);
            cartao.FocusEntered += () =>
            {
                if (Escolhida != aparencia)
                    Som.Toca(this, "toque", -12f, 0.05f);
                Escolhe(aparencia);
            };
            cartao.Pressed += () => _campo.Linha.GrabFocus();
            palco.AddChild(cartao);
            var rotulo = Estilo.Rotulo(nome, Estilo.TextoSuave, 32);
            rotulo.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
            rotulo.AddThemeConstantOverride("outline_size", 8);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            rotulo.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            rotulo.OffsetTop = 10;
            cartao.AddChild(rotulo);
            _figuras[aparencia] = new(cartao, corpo, luz, rotulo);
        }
    }

    // Um canto da sala, com a arte da Casa: parede, piso, estante, cômoda e o fogo
    private static void CriaCasa(Node2D cena)
    {
        var penumbra = new Color(0.62f, 0.52f, 0.5f);
        void Peca(string folha, float x, float y, int largura, int altura, int quadro, Color cor)
        {
            cena.AddChild(new Sprite2D
            {
                Texture = Recursos.Carrega<Texture2D>(Arte + folha + ".png"),
                RegionEnabled = true,
                RegionRect = new Rect2(quadro * largura, 0, largura, altura),
                Centered = false,
                Position = new Vector2(x, y),
                Modulate = cor,
            });
        }
        for (int i = -4; i < 4; i++)
        {
            Peca("parede_casa", i * 32, Chao - 64, 32, 32, 1, penumbra);
            Peca("parede_casa", i * 32, Chao - 32, 32, 32, 3, penumbra);
            Peca("piso_casa", i * 32, Chao, 32, 32, (i * i + 3) % 3, penumbra);
        }
        Peca("tapete", -68, Chao + 9, 136, 84, 0, penumbra.Lightened(0.15f));
        Peca("estante_livros", -112, Chao - 52, 52, 58, 0, penumbra);
        Peca("comoda", 76, Chao - 38, 40, 44, 0, penumbra);
        Peca("lareira", -24, Chao - 42, 48, 48, 0, Colors.White);
        var fogo = new AnimatedSprite2D { SpriteFrames = AreaLocal.Quadros(Arte + "fogo.png", 16), Centered = false, Position = new Vector2(-8, Chao - 13) };
        cena.AddChild(fogo);
        fogo.Play();
        Ambiente.Brilho(cena, new Vector2(0, Chao - 6), 62f, new Color(1f, 0.55f, 0.2f, 0.45f), true).ZIndex = 0;
        var gato = new AnimatedSprite2D { SpriteFrames = AreaLocal.Quadros(Arte + "gato.png", 20), Centered = false, Position = new Vector2(-10, -15), SpeedScale = 0.12f };
        cena.AddChild(gato);
        gato.Play();
    }
}
