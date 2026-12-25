using System;
using Godot;
using Motor;

/* A campânula do Apagador: a apresentação de um Disparo do Motor que não voa. Fecha-se
   sobre o lugar onde o jogador estava; a sombra no chão enche até a hora de ela cair, e só
   fere quem ainda está debaixo. Quem fere é a Partida, avisada pelo Jogo. */
public partial class Campanula2D : Node2D
{
    public const float Raio = 34f;
    public const double Queda = 0.95;
    private const float Altura = 150f;

    private readonly Disparo _disparo;
    private readonly Jogador2D _jogador;
    private Polygon2D _sombra;
    private Sprite2D _corpo;
    private double _tempo;
    private bool _caiu;
    public double Idade => _tempo;
    public bool Caiu => _caiu;

    public Vector2 Origem { get; }
    public Disparo Disparo => _disparo;
    public Action<Campanula2D> AoFechar { get; set; }
    public Action<Campanula2D> AoSePerder { get; set; }

    public Campanula2D(Disparo disparo, Jogador2D jogador, Vector2 origem, Vector2 onde)
    {
        (_disparo, _jogador, Origem, Position) = (disparo, jogador, origem, onde);
    }

    public override void _Ready()
    {
        var circulo = new Vector2[32];
        for (int i = 0; i < circulo.Length; i++)
            circulo[i] = Vector2.FromAngle(Mathf.Tau * i / circulo.Length) * Raio;
        AddChild(new Line2D { Points = circulo, Closed = true, Width = 2f, DefaultColor = new Color(Estilo.Dano, 0.8f), ZIndex = -1 });
        AddChild(_sombra = new Polygon2D { Polygon = circulo, Color = new Color(Estilo.Dano, 0.32f), Scale = Vector2.Zero, ZIndex = -1 });
        if (_jogador.TemEscudo)
        {
            var semBloqueio = Efeitos.SemBloqueio();
            semBloqueio.Visible = true;
            semBloqueio.Position = Efeitos.AlturaDoSemBloqueio;
            AddChild(semBloqueio);
        }
        AddChild(_corpo = new Sprite2D
        {
            Texture = Recursos.Carrega<Texture2D>("res://assets/arte/campanula.png"),
            Centered = false,
            Offset = new Vector2(-24, -44),
            Position = new Vector2(0, 8 - Altura),
            Modulate = new Color(1f, 1f, 1f, 0f),
            TextureFilter = TextureFilterEnum.Nearest,
            ZIndex = 8,
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_caiu)
            return;
        _tempo += delta;
        float u = (float)Math.Min(1, _tempo / Queda);
        _sombra.Scale = Vector2.One * u;
        _corpo.Position = new Vector2(0, 8 - Altura * (1f - u * u * u));
        _corpo.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, u * 1.6f));
        if (u < 1f)
            return;

        _caiu = true;
        _corpo.ZIndex = 0;
        var area = GetParent<Node2D>();
        Som.Toca(_jogador, "campanula", -7f, 0.08f);
        Efeitos.PoeiraDoChao(area, Position, Vector2.Up);
        if (Position.DistanceTo(_jogador.Position) <= Raio + 4f)
            AoFechar?.Invoke(this);
        else
        {
            AoSePerder?.Invoke(this);
            if (Position.DistanceTo(_jogador.Position) <= Raio + 40f)
                Efeitos.Esquivou(area, _jogador.Position, _jogador.ZoomCamera);
        }
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 0f, 0.45).SetDelay(0.2);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
