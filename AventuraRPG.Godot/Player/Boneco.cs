using System;
using System.Collections.Generic;
using Godot;
using Motor;

/*  Um personagem desenhado: o corpo vestido pelo Figurino e a arma na mão. É o mesmo no
    mundo (Jogador2D) e no inventário, em outra escala: o que um mostra, o outro mostra.
    A arma é outro sprite, porque gira com a mão. */
public partial class Boneco : AnimatedSprite2D
{
    private const int LadoArma = 36;

    // Arma nova: 8 quadros em armas.txt e uma linha aqui, com o primeiro deles
    private static readonly Dictionary<int, int> Folhas = new()
    {
        [Mundo.ITEM_ID_ESPADA_ENFERRUJADA] = 0,
        [Mundo.ITEM_ID_PORRETE] = 8,
        [Mundo.ITEM_ID_FACA_DE_CACA] = 16,
        [Mundo.ITEM_ID_LANCA_DE_PESCA] = 24,
        [Mundo.ITEM_ID_MARTELO_DAS_HORAS] = 32,
        [Mundo.ITEM_ID_ESPADA_DA_PATRULHA] = 40,
        [Mundo.ITEM_ID_MACA_DA_GUARDA] = 48,
        [Mundo.ITEM_ID_PUNHAL_DE_VIDRO] = 56,
        [Mundo.ITEM_ID_PIQUE_DA_PONTE] = 64,
        [Mundo.ITEM_ID_CUTELO] = 72,
        [Mundo.ITEM_ID_VARA_DA_RONDA] = 80,
        [Mundo.ITEM_ID_GARRA_DA_MATA] = 88,
    };
    public static bool Desenha(int armaId) => Folhas.ContainsKey(armaId) || FolhasDosArcos.ContainsKey(armaId) || FolhasDosCajados.ContainsKey(armaId);

    // Arco novo: 16 quadros em arcos.txt (oito rumos com a corda solta, oito com ela puxada) e uma
    // linha aqui, com o primeiro deles
    private static readonly Dictionary<int, int> FolhasDosArcos = new()
    {
        [Mundo.ITEM_ID_ARCO_CURTO] = 0,
        [Mundo.ITEM_ID_ARCO_DE_CACA] = 16,
        [Mundo.ITEM_ID_ARCO_DA_SENTINELA] = 32,
        [Mundo.ITEM_ID_ARCO_DE_SEDA] = 48,
    };

    // Cajado novo: 16 quadros em cajados.txt (oito rumos apagado, oito com a ponta acesa) e uma linha aqui
    private static readonly Dictionary<int, int> FolhasDosCajados = new()
    {
        [Mundo.ITEM_ID_CAJADO_DE_APRENDIZ] = 0,
        [Mundo.ITEM_ID_CAJADO_FERRADO] = 16,
        [Mundo.ITEM_ID_CANA_DO_VIDREIRO] = 32,
        [Mundo.ITEM_ID_CAJADO_DE_ESPELHOS] = 48,
    };

    // Onde fica a mão e para onde aponta a arma (0 = leste, sentido horário,
    // de 45 em 45 graus) em cada quadro do ataque. A esquerda espelha a direita
    private static readonly (Vector2 Mao, int Orientacao)[] GolpeBaixo =
        { (new Vector2(25, 12), 7), (new Vector2(19, 26), 2), (new Vector2(12, 26), 3) };
    private static readonly (Vector2 Mao, int Orientacao)[] GolpeCima =
        { (new Vector2(25, 13), 7), (new Vector2(20, 10), 6), (new Vector2(9, 14), 5) };
    private static readonly (Vector2 Mao, int Orientacao)[] GolpeLado =
        { (new Vector2(8, 12), 5), (new Vector2(26, 19), 0), (new Vector2(24, 26), 1) };
    private static (Vector2 Mao, int Orientacao)[] Golpe(string lado) => lado == "up" ? GolpeCima : lado == "down" ? GolpeBaixo : GolpeLado;
    public static Vector2 Mao(string lado, int quadro) => Golpe(lado)[quadro].Mao;
    // E fora dele, com o braço caído: erguida de frente; de lado, baixa, longe do rosto
    private static readonly Vector2 MaoDeFrente = new(23, 23), MaoDeLado = new(16, 23);

    // Escudo novo: três vistas em escudos.txt e uma linha aqui, com a primeira delas
    private static readonly Dictionary<int, int> FolhasDosEscudos = new()
    {
        [Mundo.ITEM_ID_ESCUDO_DE_TABUAS] = 0,
        [Mundo.ITEM_ID_BROQUEL] = 3,
        [Mundo.ITEM_ID_PAVES_DA_GUARDA] = 6,
        [Mundo.ITEM_ID_ESCUDO_DE_CACOS] = 9,
    };
    public static bool DesenhaEscudo(int escudoId) => FolhasDosEscudos.ContainsKey(escudoId);

    // Onde fica o centro dele, qual das vistas (0 de frente, 1 de lado, 2 por dentro), se
    // espelhada e se o corpo o cobre. No braço, pende do lado contrário ao da arma; erguido,
    // vem para a frente do corpo
    private static (Vector2 Centro, int Vista, bool Espelho, bool Atras) Braco(string lado, bool erguido) => (lado, erguido) switch
    {
        ("down", false) => (new Vector2(7, 23), 1, true, false),
        ("down", true) => (new Vector2(13, 22), 0, false, false),
        ("up", false) => (new Vector2(7, 22), 1, true, false),
        ("up", true) => (new Vector2(11, 14), 2, false, true),
        (_, false) => (new Vector2(21, 22), 1, false, true),
        _ => (new Vector2(24, 21), 1, false, false),
    };
    private static readonly Vector2 QuadroDoEscudo = new(20, 26);

    private Sprite2D _escudo;
    private int _escudoId;
    private bool _erguido;
    public bool ComEscudoErguido => _escudo.Visible && _erguido;
    public int EscudoNoBraco => _escudo.Visible ? _escudoId : 0;

    private static Texture2D Armas => Recursos.Carrega<Texture2D>("res://assets/arte/armas.png");
    private static Texture2D Arcos => Recursos.Carrega<Texture2D>("res://assets/arte/arcos.png");
    private static Texture2D Cajados => Recursos.Carrega<Texture2D>("res://assets/arte/cajados.png");
    private Sprite2D _arma;
    private int _armaId;
    public int ArmaNaMao => _armaId;
    private Figurino.Roupa _roupa;

    // A animação em uso; as de "left" são o espelho das de "right"
    public string Animacao { get; private set; } = "idle_down";
    private string Lado => Animacao[(Animacao.IndexOf('_') + 1)..];

    public Boneco()
    {
        Centered = false;
        TextureFilter = TextureFilterEnum.Nearest;
        _arma = new Sprite2D
        {
            Texture = Armas,
            RegionEnabled = true,
            Centered = false,
            TextureFilter = TextureFilterEnum.Nearest,
            Visible = false,
        };
        AddChild(_arma);
        _escudo = new Sprite2D
        {
            Texture = Recursos.Carrega<Texture2D>("res://assets/arte/escudos.png"),
            RegionEnabled = true,
            TextureFilter = TextureFilterEnum.Nearest,
            Visible = false,
        };
        AddChild(_escudo);
        FrameChanged += PosicionaArma;
    }

    // Muda a roupa sem interromper o gesto em curso
    public void Veste(Figurino.Roupa roupa)
    {
        if (roupa == _roupa)
            return;
        _roupa = roupa;
        var (animacao, quadro, andamento) = (Animation, Frame, FrameProgress);
        bool primeira = SpriteFrames == null || !SpriteFrames.HasAnimation(animacao);
        SpriteFrames = roupa.Corpo;
        if (primeira)
        {
            Mostra(Animacao);
            return;
        }
        Play(animacao);
        SetFrameAndProgress(quadro, andamento);
    }

    public void Mostra(string animacao)
    {
        Animacao = animacao;
        FlipH = animacao.EndsWith("left");
        Stop();
        Play(animacao.Replace("left", "right"));
        PosicionaArma();
    }

    // A arma na mão, à vista (0, ou sem folha: nenhuma)
    public void Empunha(int armaId)
    {
        _armaId = armaId;
        _arma.Visible = Desenha(armaId);
        PosicionaArma();
    }

    // O arco à frente do corpo, no rumo exato do tiro (de 45 em 45 graus), com a corda puxada ou
    // já solta. Nulo: volta à mão
    private Vector2? _mira;
    private bool _puxado;
    public bool ArcoPuxado => _mira != null && _puxado;
    public void Aponta(Vector2? rumo, bool puxado)
    {
        (_mira, _puxado) = (rumo, puxado);
        PosicionaArma();
    }

    // O escudo no braço (0, ou sem folha: nenhum): pendendo, ou erguido à frente
    public void Embraca(int escudoId, bool erguido)
    {
        (_escudoId, _erguido) = (escudoId, erguido);
        _escudo.Visible = DesenhaEscudo(escudoId);
        PosicionaEscudo();
    }

    private void PosicionaEscudo()
    {
        if (!_escudo.Visible)
            return;
        bool espelho = Lado == "left";
        var (centro, vista, vira, atras) = Braco(espelho ? "right" : Lado, _erguido && !Animacao.StartsWith("ataque"));
        if (Animacao.StartsWith("idle") && Frame >= 2)
            centro.Y++;
        if (espelho)
            centro.X = Figurino.Largura - 1 - centro.X;
        _escudo.Position = centro + Offset; // caído, o corpo gira em torno dos pés
        _escudo.FlipH = espelho != vira;
        _escudo.RegionRect = new Rect2(new Vector2((FolhasDosEscudos[_escudoId] + vista) * QuadroDoEscudo.X, 0), QuadroDoEscudo);
        _escudo.ShowBehindParent = atras;
    }

    // A arma acompanha a mão no quadro atual
    private void PosicionaArma()
    {
        PosicionaEscudo();
        if (!_arma.Visible)
            return;

        string lado = Lado;
        bool costas = lado == "up", frente = lado == "down";
        var golpe = Golpe(lado);
        var (mao, orientacao) = Animacao.StartsWith("ataque") ? golpe[Math.Min(Frame, golpe.Length - 1)]
            : ((costas || frente ? MaoDeFrente : MaoDeLado) + (Animacao.StartsWith("idle") && Frame >= 2 ? Vector2.Down : Vector2.Zero), costas || frente ? 7 : 1);
        bool espelho = lado == "left";
        if (espelho)
            mao.X = Figurino.Largura - 1 - mao.X;
        if (FolhasDosArcos.TryGetValue(_armaId, out int folha))
        {
            PosicionaArco(Arcos, folha, mao, costas, espelho ? 4 : 0);
            return;
        }
        if (FolhasDosCajados.TryGetValue(_armaId, out folha))
        {
            PosicionaArco(Cajados, folha, mao, costas, 6); // de pé
            return;
        }
        _arma.Texture = Armas;
        _arma.FlipH = espelho;
        _arma.Position = mao - new Vector2(LadoArma, LadoArma) / 2f;
        _arma.RegionRect = new Rect2((Folhas[_armaId] + orientacao) * LadoArma, 0, LadoArma, LadoArma);
        _arma.ShowBehindParent = costas; // de costas, o corpo cobre a arma
    }

    private static readonly Vector2 PeitoDoArqueiro = new(15.5f, 20f);

    private void PosicionaArco(Texture2D folhas, int folha, Vector2 mao, bool costas, int emRepouso)
    {
        _arma.Texture = folhas;
        _arma.FlipH = false;
        // Fora da mira, de pé na mão, com a corda para dentro
        int rumo = _mira is { } mira ? Mathf.PosMod(Mathf.RoundToInt(mira.Angle() / (Mathf.Pi / 4f)), 8) : emRepouso;
        var centro = _mira is { } para ? PeitoDoArqueiro + (para * 9f).Round() : mao;
        _arma.Position = centro - new Vector2(LadoArma, LadoArma) / 2f + Offset;
        _arma.RegionRect = new Rect2((folha + rumo + (_mira != null && _puxado ? 8 : 0)) * LadoArma, 0, LadoArma, LadoArma);
        _arma.ShowBehindParent = _mira is { } v ? v.Y < -0.3f : costas;
    }
}
