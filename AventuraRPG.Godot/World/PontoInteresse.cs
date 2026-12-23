using System;
using Godot;
using Motor;

/* Algo que se examina com a tecla E: um Achado do Motor (baú, carta, pessoa) ou
   um gesto do lugar (descansar). Só diz onde está e o que mostra; o conteúdo, o
   que ele exige e o que entrega são do Motor. */
public partial class PontoInteresse : Node2D
{
    private const float Alcance = 46f;

    public Achado Achado { get; init; }   // nulo: um gesto
    public string Dica { get; init; }     // "Abrir o baú"
    public Action Gesto { get; init; }
    public bool Ligado { get; set; } = true; // um gesto que ainda não se pode fazer não aparece
    public bool Pessoa { get; init; }     // depois da conversa, só o balão de fala
    // Como o cenário muda depois do achado (o baú aberto)
    public Action<bool> AoRefletir { get; init; }

    private CpuParticles2D _brilho;
    private bool _existe = true;
    private bool _feito;

    public bool Disponivel => _existe && Ligado && !(Pessoa && _feito);
    public bool Perto(Vector2 pes) => Disponivel && pes.DistanceTo(Position) < Alcance;

    public override void _Ready()
    {
        if (Achado == null)
            return;
        // O que ainda não foi visto cintila de longe
        _brilho = new CpuParticles2D
        {
            Position = new Vector2(0, -12),
            Amount = 5,
            Lifetime = 1.3,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(14, 10),
            Gravity = Vector2.Zero,
            Direction = Vector2.Up,
            InitialVelocityMin = 4f,
            InitialVelocityMax = 9f,
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 2.5f,
            Color = new Color("ffe9a8"),
            Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded },
            ZIndex = 4,
        };
        AddChild(_brilho);
    }

    public void Reflete(Partida partida)
    {
        if (Achado == null)
            return;
        _existe = partida.Existe(Achado);
        _feito = partida.Jogador.Fez(Achado.ID);
        _brilho.Emitting = _brilho.Visible = _existe && !_feito;
        AoRefletir?.Invoke(_feito);
    }
}
