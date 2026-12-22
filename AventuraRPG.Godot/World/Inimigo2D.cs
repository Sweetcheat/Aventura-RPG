using System;
using System.Collections.Generic;
using Godot;
using Motor;

/* O inimigo no mundo 2D: representação visual de um Monstro da
   Partida.MonstrosAtuais do Motor (corpo, nome e barra de HP) que persegue o
   jogador. Uma área pode ter vários inimigos; cada um corresponde a um
   Monstro independente.
   Não detém estado RPG próprio: a barra é relida do Monstro (a mesma
   instância que o Motor altera).
   Toda a lógica espacial (percepção, perseguição, ataque, colisão) é do
   Godot: o Motor não conhece posição, velocidade nem física. O inimigo
   apenas sinaliza (AtaqueSolicitado, com a fonte) que está em posição de
   atacar; as regras de dano/morte/respawn são aplicadas pelo Motor. */
public partial class Inimigo2D : CharacterBody2D
{
    // O Monstro do Motor que este inimigo representa (a instância viva da
    // Partida.MonstrosAtuais; o Motor é a fonte de verdade do HP/dano)
    public Monstro Monstro { get; }
    // Perseguição (apenas apresentação): percebe o jogador dentro de
    // Percepcao, o persegue a Velocidade (mais lento que o jogador) e
    // para a DistanciaParada dele, sem ficar sobreposto.
    public const float Percepcao = 150f;
    public const float DistanciaParada = 30f;
    public const float Velocidade = 80f;
    // Alcance do ataque (o mesmo do jogador no Jogo), salvo o de cada bicho
    // (Folhas). O ataque tem três tempos: aviso (parado, com um "!"), golpe e
    // recuperação. Só acerta quem ainda está no alcance no fim do aviso: é
    // assim que o jogador esquiva. O intervalo e o dano são do Motor.
    public const float DistanciaAtaque = 50f;
    // Entre perceber o jogador e poder dar o primeiro aviso
    private const double Reacao = 0.4;

    // O Jogo assina para aplicar as regras (Partida.AtaqueDoMonstro com o
    // Monstro deste inimigo); o inimigo não conhece dano, morte, ouro nem
    // respawn
    public event Action<Inimigo2D> AtaqueSolicitado;

    private readonly Jogador2D _jogador;
    private double _recarga = Reacao; // até poder avisar de novo
    private double _aviso;            // aviso em andamento (0 = nenhum)
    private bool _percebeu;
    private double _tempoBote;       // bote em exibição
    private Vector2 _posicaoVisual;  // posição de repouso do visual
    private Tween _movimento;
    private AnimatedSprite2D _olhos; // brilham no escuro (só a Aranha)
    private Arte _arte;
    private Polygon2D _sombra;

    private Node2D _visual;
    private Label _alerta;
    private ColorRect _barraFundo;
    private ColorRect _barraVida;

    public Inimigo2D(Monstro monstro, Jogador2D jogador)
    {
        Monstro = monstro;
        _jogador = jogador;
    }

    public override void _Ready()
    {
        // Colisão (círculo) — a mesma solução do jogador: via MoveAndSlide
        // o inimigo respeita as paredes da área
        var forma = new CollisionShape2D { Shape = new CircleShape2D { Radius = 10f } };
        AddChild(forma);

        Folhas.TryGetValue(Monstro.ID, out _arte);
        _sombra = Efeitos.Sombra(_arte?.Sombra ?? 11f, (_arte?.Sombra ?? 11f) * 0.32f, 6f);
        AddChild(_sombra);
        float topo = -17f; // onde fica a barra de vida

        // Visual: arte original quando existe para este monstro (ver
        // ferramentas/arte); senão, o quadrado provisório
        if (_arte != null)
        {
            var corpo = Animado(_arte.Folha);
            // pés na base do círculo de colisão, em pixels inteiros
            int altura = corpo.SpriteFrames.GetFrameTexture("default", 0).GetHeight();
            corpo.Position = new Vector2(-_arte.Largura / 2, 7 - altura);
            topo = Mathf.Min(topo, 3 - altura);
            _visual = corpo;
            if (_arte.Olhos != null)
            {
                _olhos = Animado(_arte.Olhos);
                _olhos.Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
                corpo.AddChild(_olhos);
            }
        }
        else
        {
            _visual = new Node2D();
            _visual.AddChild(new ColorRect
            {
                Position = new Vector2(-12, -12),
                Size = new Vector2(24, 24),
                Color = new Color(0.65f, 0.20f, 0.20f),
            });
        }
        AddChild(_visual);
        _posicaoVisual = _visual.Position;

        // Nome e barra de vida acima do corpo, em pixels do mundo (nítidos
        // com o zoom da câmera); o texto tem 16 px na tela em qualquer zoom
        float zoom = _jogador.ZoomCamera;
        var rotulo = Estilo.RotuloMundo(Monstro.Nome, Estilo.Pergaminho, zoom);
        rotulo.Position = new Vector2(rotulo.Position.X, topo - 1 - 24f / zoom);
        AddChild(rotulo);

        // O aviso do ataque: acima do nome, visível no meio de um grupo
        _alerta = Estilo.RotuloMundo("!", Estilo.Dano, zoom, 32);
        _alerta.Position = new Vector2(_alerta.Position.X, rotulo.Position.Y - 34f / zoom);
        _alerta.ZIndex = 9;
        _alerta.Visible = false;
        AddChild(_alerta);

        _barraFundo = new ColorRect
        {
            Position = new Vector2(-13, topo),
            Size = new Vector2(26, 4),
            Color = new Color("1a1010"),
        };
        AddChild(_barraFundo);

        _barraVida = new ColorRect
        {
            Position = new Vector2(-12, topo + 1),
            Color = Estilo.Vida,
        };
        AddChild(_barraVida);

        AtualizarHp();
    }

    // Arte original por monstro (gerada por ferramentas/gerar-arte.ps1): folha
    // com os quadros lado a lado. Os de andar vêm primeiro; se Gestos, depois
    // deles há o aviso, o bote e o corpo caído. Recuo: quanto o desenho fica
    // atrás do ponto de colisão, para um corpo grande não cobrir o jogador.
    // Passo, Alcance e Aviso são o jeito de lutar de cada um
    private record Arte(string Folha, int Largura, string Voz, float Sombra = 11f, int Andar = 0, bool Gestos = false, string Olhos = null, int Recuo = 0,
        float Passo = Velocidade, float Alcance = DistanciaAtaque, double Aviso = 0.35);

    private static readonly Dictionary<int, Arte> Folhas = new()
    {
        [Mundo.MONSTRO_ID_RATO] = new("rato", 24, "guincho", Passo: 90f, Aviso: 0.45),
        [Mundo.MONSTRO_ID_COBRA] = new("cobra", 32, "silvo", Passo: 65f, Alcance: 72f, Aviso: 0.65),
        [Mundo.MONSTRO_ID_ARANHA_GIGANTE] = new("aranha", 72, "chiado", 27f, 4, true, "aranha_olhos", 13, Passo: 75f, Alcance: 66f, Aviso: 0.7),
    };

    // Onde o número do dano aparece: num corpo grande, sobre ele, para não
    // cobrir o nome e a barra de vida
    public Vector2 PontoDano => Position + (_arte is { Gestos: true } ? new Vector2(_sombra.Position.X, 32f) : Vector2.Zero);

    private AnimatedSprite2D Animado(string folha)
    {
        var textura = GD.Load<Texture2D>("res://assets/arte/" + folha + ".png");
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", 8f);
        int total = textura.GetWidth() / _arte.Largura;
        for (int i = 0; i < total; i++)
        {
            string animacao = "default";
            if (_arte.Gestos && i >= _arte.Andar)
            {
                animacao = new[] { "aviso", "bote", "caida" }[i - _arte.Andar];
                quadros.AddAnimation(animacao);
            }
            quadros.AddFrame(animacao, new AtlasTexture { Atlas = textura, Region = new Rect2(i * _arte.Largura, 0, _arte.Largura, textura.GetHeight()) });
        }
        return new AnimatedSprite2D { SpriteFrames = quadros, Centered = false, TextureFilter = TextureFilterEnum.Nearest };
    }

    // Reação visual a um golpe que acertou: clarão e tremor (só apresentação)
    public void MostraGolpe()
    {
        _visual.Modulate = Preferencias.MenosClaroes ? new Color(1.5f, 1.3f, 1.3f) : new Color(4f, 4f, 4f);
        CreateTween().TweenProperty(_visual, "modulate", Colors.White, 0.2);
        Desloca(new Vector2(3, 0), 0.05, 0.08);
    }

    // O corpo sai do repouso e volta (golpe recebido, bote)
    private void Desloca(Vector2 desvio, double ida, double volta)
    {
        _movimento?.Kill();
        _visual.Position = _posicaoVisual;
        _movimento = CreateTween();
        _movimento.TweenProperty(_visual, "position", _posicaoVisual + desvio.Round(), ida);
        _movimento.TweenProperty(_visual, "position", _posicaoVisual, volta);
    }

    // Investida contra o jogador, no momento do ataque (só apresentação)
    private void MostraBote()
    {
        _tempoBote = 0.2;
        // Quem alcança de longe avança mais
        float avanco = Mathf.Clamp(Position.DistanceTo(_jogador.Position) - DistanciaParada, 8f, 34f);
        Desloca((_jogador.Position - Position).Normalized() * avanco, 0.06, 0.14);
        Som.Toca(_jogador, "bote", -10f, 0.1f);
    }

    // O corpo que fica no chão por um tempo depois da derrota (o inimigo em
    // si é liberado logo, pela área)
    public void MostraQueda()
    {
        if (_visual is not AnimatedSprite2D corpo || !corpo.SpriteFrames.HasAnimation("caida"))
            return;

        var caida = new Sprite2D
        {
            Texture = corpo.SpriteFrames.GetFrameTexture("caida", 0),
            Centered = false,
            FlipH = corpo.FlipH,
            Position = Position,
            Offset = _posicaoVisual + corpo.Offset,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        GetParent().AddChild(caida);
        var tween = caida.CreateTween();
        tween.TweenProperty(caida, "position:y", caida.Position.Y - 8f, 0.1).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(caida, "position:y", caida.Position.Y, 0.14).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(caida, "modulate:a", 0f, 1.5).SetDelay(4.0);
        tween.TweenCallback(Callable.From(caida.QueueFree));
    }

    // Percebeu o jogador (só apresentação): a voz do bicho, uma vez a cada
    // aproximação, e os olhos que se acendem
    private void Percebe(bool percebe)
    {
        if (percebe && !_percebeu && _arte != null)
            Som.Toca(_jogador, _arte.Voz, -8f, 0.1f);
        _percebeu = percebe;
    }

    private void Anima(AnimatedSprite2D corpo, double delta)
    {
        // Virado para o jogador enquanto o percebe, mesmo parado
        float lado = _jogador.Position.X - Position.X;
        if (_percebeu && Mathf.Abs(lado) > 2f)
            corpo.FlipH = lado < 0f;
        corpo.Offset = new Vector2(corpo.FlipH ? _arte.Recuo : -_arte.Recuo, 0f);
        _sombra.Position = new Vector2(corpo.Offset.X, _sombra.Position.Y);

        _tempoBote -= delta;
        string gesto = _arte is not { Gestos: true } ? "default"
            : _tempoBote > 0 ? "bote"
            : _aviso > 0 ? "aviso"
            : "default";
        if (corpo.Animation != gesto)
            corpo.Animation = gesto;

        // Parado, fica no 1º quadro
        if (Velocity == Vector2.Zero)
            corpo.Stop();
        else if (!corpo.IsPlaying())
            corpo.Play();

        if (_olhos != null)
        {
            _olhos.Animation = corpo.Animation;
            _olhos.Frame = corpo.Frame;
            _olhos.FlipH = corpo.FlipH;
            _olhos.Offset = corpo.Offset;
            float brilho = Mathf.MoveToward(_olhos.Modulate.A, _percebeu ? 1f : 0.35f, (float)delta * 3f);
            _olhos.Modulate = new Color(1f, 1f, 1f, brilho);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float distancia = Position.DistanceTo(_jogador.Position);

        // Fora da percepção: fica parado (sem aggro persistente).
        // Dentro: persegue em linha reta até a distância de parada; avisando
        // um ataque, não sai do lugar.
        if (_aviso > 0 || distancia > Percepcao || distancia < DistanciaParada)
            Velocity = Vector2.Zero;
        else
            Velocity = (_jogador.Position - Position).Normalized() * (_arte?.Passo ?? Velocidade);

        MoveAndSlide();

        Percebe(distancia <= Percepcao);
        if (_visual is AnimatedSprite2D corpo)
            Anima(corpo, delta);

        Ataca(distancia, delta);
    }

    // Aviso, golpe e recuperação. No golpe, o inimigo sinaliza que acertou (o
    // Jogo pergunta ao Motor) ou, se o jogador saiu do alcance, erra
    private void Ataca(float distancia, double delta)
    {
        float alcance = _arte?.Alcance ?? DistanciaAtaque;
        double duracaoAviso = _arte?.Aviso ?? 0.35;

        if (_aviso > 0)
        {
            _aviso -= delta;
            if (_aviso > 0)
                return;

            _alerta.Visible = false;
            _recarga = Monstro.IntervaloAtaque - duracaoAviso;
            MostraBote();
            if (distancia <= alcance)
                AtaqueSolicitado?.Invoke(this);
            else
                Efeitos.Texto(GetParent<Node2D>(), _jogador.Position, "esquivou", Estilo.Pergaminho, _jogador.ZoomCamera);
            return;
        }

        // Fugir da percepção recomeça o encontro
        _recarga = distancia > Percepcao ? Reacao : _recarga - delta;
        if (_recarga <= 0 && distancia <= alcance)
        {
            _aviso = duracaoAviso;
            _alerta.Visible = true;
            if (_arte is not { Gestos: true }) // sem gesto próprio, recua para o bote
                Desloca((Position - _jogador.Position).Normalized() * 4f, duracaoAviso * 0.6, duracaoAviso * 0.4);
        }
    }

    // A barra reflete o estado real do Motor (Monstro.VidaAtual)
    public void AtualizarHp()
    {
        float razao = Monstro.VidaMaxima > 0 ? (float)Monstro.VidaAtual / Monstro.VidaMaxima : 0f;
        _barraVida.Size = new Vector2(Mathf.Round(24f * Mathf.Clamp(razao, 0f, 1f)), 2f);
    }
}
