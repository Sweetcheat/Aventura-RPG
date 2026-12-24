using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  Uma flecha do jogador em voo (apresentação de uma Flecha do Motor): anda em linha reta,
    bate no cenário, encontra o primeiro inimigo do caminho ou cai no fim do alcance. Quem
    fere é a Partida, avisada pelo Jogo. Vive na área: para com a pausa e some com ela.
    A posição é a do chão, como a dos pés de todos; o desenho voa um pouco acima.
    Cada passo varre o trecho inteiro, a começar do corpo de quem atira: nada é pulado, por
    mais depressa que ela vá, nem quem está encostado nele. */
public partial class Flecha2D : Node2D
{
    public const float Altura = 11f;
    private const float Raio = 3f;

    public Flecha Flecha { get; }
    public Vector2 Origem { get; }
    public Vector2 Direcao { get; }
    public float Percorrido { get; private set; }

    // Encontrou um inimigo: devolve se o feriu (falso = passa por ele)
    public Func<Flecha2D, Inimigo2D, bool> AoEncontrar { get; init; }
    public Action<Flecha2D> AoSePerder { get; init; }

    private readonly float _alcance, _velocidade;
    private bool _acabou;
    public bool Voando => !_acabou; // depois, só o que se vê dela
    private Node2D _haste;

    public Flecha2D(Flecha flecha, Vector2 origem, Vector2 direcao, float alcance, float velocidade)
    {
        Flecha = flecha;
        Position = Origem = origem;
        Direcao = direcao.Normalized();
        (_alcance, _velocidade) = (alcance, velocidade);
    }

    public override void _Ready()
    {
        AddChild(Efeitos.Sombra(5f, 1.5f, 0f));
        // Brilha por conta própria: lê-se também nas áreas escuras
        var semLuz = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        bool pesada = Flecha.Habilidade is { Alvos: > 1 };
        AddChild(_haste = new Node2D { Position = new Vector2(0, -Altura), Rotation = Direcao.Angle(), ZIndex = 7 });
        _haste.AddChild(new Line2D
        {
            Points = new[] { new Vector2(pesada ? -46 : -28, 0), new Vector2(-10, 0) }, Width = pesada ? 5f : 2f, Material = semLuz,
            Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color(Estilo.Pergaminho, 0f), new Color(pesada ? Estilo.Latao : Estilo.Pergaminho, 0.55f) } },
        });
        _haste.AddChild(new Sprite2D
        {
            Texture = GD.Load<Texture2D>("res://assets/arte/flecha.png"), Hframes = 2, Frame = pesada ? 1 : 0,
            TextureFilter = TextureFilterEnum.Nearest, Material = semLuz,
        });
        _haste.Visible = false; // sai do arco, e não do peito
    }

    // Quem o trecho encontra, do primeiro ao último, e onde ele acaba (na parede, se houver uma).
    // A mira usa a mesma conta: o que ela mostra é o que acontece
    public static (Vector2 Ate, bool Parede, List<(Inimigo2D Inimigo, Vector2 Onde)> Quem) Varre(AreaLocal area, Vector2 origem, Vector2 de, Vector2 ate)
    {
        var raio = PhysicsRayQueryParameters2D.Create(area.ToGlobal(de), area.ToGlobal(ate), Camadas.Cenario);
        raio.HitFromInside = true;
        var parede = area.GetWorld2D().DirectSpaceState.IntersectRay(raio);
        if (parede.Count > 0)
            ate = area.ToLocal((Vector2)parede["position"]);
        var rumo = (ate - origem).Normalized();
        var quem = new List<(Inimigo2D, Vector2)>();
        foreach (var i in area.Inimigos)
        {
            // Atrás de quem atira, ou do outro lado da parede em que ela bate: não conta
            if ((i.Position - origem).Dot(rumo) < 0f || parede.Count > 0 && (i.Position - ate).Dot(rumo) > 4f)
                continue;
            var onde = Geometry2D.GetClosestPointToSegment(i.Position, de, ate);
            if (onde.DistanceTo(i.Position) <= i.Raio + Raio)
                quem.Add((i, onde));
        }
        quem.Sort((a, b) => a.Item2.DistanceSquaredTo(de).CompareTo(b.Item2.DistanceSquaredTo(de)));
        return (ate, parede.Count > 0, quem);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_acabou)
            return;
        float passo = Mathf.Min(_velocidade * (float)delta, _alcance - Percorrido);
        var (ate, parede, quem) = Varre(GetParent<AreaLocal>(), Origem, Position, Position + Direcao * passo);
        foreach (var (inimigo, onde) in quem)
        {
            if (AoEncontrar?.Invoke(this, inimigo) != true)
                continue;
            if (Flecha.Restam > 0)
                continue;
            Position = onde;
            _acabou = true;
            QueueFree();
            return;
        }
        Position = ate;
        Percorrido += passo;
        _haste.Visible = Percorrido > 16f;
        if (parede || Percorrido >= _alcance - 0.01f)
            Perde(parede);
    }

    // Fincada no que a deteve, ou caída no chão, some aos poucos
    private void Perde(bool parede)
    {
        _acabou = true;
        AoSePerder?.Invoke(this);
        _haste.GetChild<CanvasItem>(0).Visible = false;
        _haste.Visible = true;
        _haste.ZIndex = 0;
        if (parede)
        {
            Som.Toca(this, "cravou", -13f, 0.12f);
            Efeitos.Lascas(GetParent<Node2D>(), Position + new Vector2(0, -Altura), -Direcao);
        }
        else
            _haste.Position = Vector2.Zero;
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 0f, 0.35).SetDelay(parede ? 0.7 : 0.25);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
