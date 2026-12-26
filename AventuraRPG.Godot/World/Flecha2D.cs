using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  Uma flecha do jogador em voo (apresentação de uma Flecha do Motor), ou o dardo e o orbe de um
    cajado. Anda em linha reta ou, se Guia, corrige o rumo para quem está à frente, bate no
    cenário, encontra o primeiro inimigo do caminho ou cai no fim do alcance. Quem fere é a
    Partida, avisada pelo Jogo. Vive na área: para com a pausa e some com ela.
    A posição é a do chão, como a dos pés de todos; o desenho voa um pouco acima.
    Cada passo varre o trecho inteiro, a começar do corpo de quem atira: nada é pulado, por
    mais depressa que ela vá, nem quem está encostado nele. */
public partial class Flecha2D : Node2D
{
    public const float Altura = 11f;

    public Flecha Flecha { get; }
    public Vector2 Origem { get; }
    public Vector2 Direcao { get; private set; }
    public float Percorrido { get; private set; }

    // Encontrou um inimigo: devolve se o feriu (falso = passa por ele)
    public Func<Flecha2D, Inimigo2D, bool> AoEncontrar { get; init; }
    public Action<Flecha2D> AoSePerder { get; init; }

    private readonly float _alcance, _velocidade, _raio;
    private EfeitoVisual _luz; // nulo: uma flecha de verdade
    private bool _acabou;
    public bool Voando => !_acabou; // depois, só o que se vê dela
    private Node2D _haste;

    public Flecha2D(Flecha flecha, Vector2 origem, Vector2 direcao, float alcance, float velocidade, float raio = 3f)
    {
        Flecha = flecha;
        Position = Origem = origem;
        Direcao = direcao.Normalized();
        (_alcance, _velocidade, _raio) = (alcance, velocidade, raio);
    }

    public override void _Ready()
    {
        AddChild(Efeitos.Sombra(5f, 1.5f, 0f));
        if (Flecha.Arma.TipoDeDano == TipoDeDano.Arcano)
        {
            AddChild(_haste = new Node2D { Position = new Vector2(0, -Altura), ZIndex = 1, Visible = false });
            _haste.AddChild(_luz = new EfeitoVisual(Flecha.Habilidade == null ? "arcano_dardo" : "arcano_orbe_violeta", Vector2.Zero, Direcao));
            return;
        }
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
            Texture = Recursos.Carrega<Texture2D>("res://assets/arte/flecha.png"), Hframes = 2, Frame = pesada ? 1 : 0,
            TextureFilter = TextureFilterEnum.Nearest, Material = semLuz,
        });
        _haste.Visible = false; // sai do arco, e não do peito
    }

    // Quem o trecho encontra, do primeiro ao último, e onde ele acaba (na parede, se houver uma).
    // A mira usa a mesma conta: o que ela mostra é o que acontece
    public static (Vector2 Ate, bool Parede, List<(Inimigo2D Inimigo, Vector2 Onde)> Quem) Varre(AreaLocal area, Vector2 origem, Vector2 de, Vector2 ate, float raio)
    {
        bool parede = Camadas.Raio(area, area.ToGlobal(de), area.ToGlobal(ate), Camadas.Cenario, true, out var bateu);
        if (parede)
            ate = area.ToLocal(bateu);
        var rumo = (ate - origem).Normalized();
        var quem = new List<(Inimigo2D, Vector2)>();
        foreach (var i in area.Inimigos)
        {
            // Atrás de quem atira, ou do outro lado da parede em que ela bate: não conta
            if ((i.Position - origem).Dot(rumo) < 0f || parede && (i.Position - ate).Dot(rumo) > 4f)
                continue;
            var onde = Geometry2D.GetClosestPointToSegment(i.Position, de, ate);
            if (onde.DistanceTo(i.Position) > i.Raio + raio)
                continue;
            // O que é largo passa rente a uma quina: não fere quem está do outro lado dela
            if (raio > 4f && Camadas.Raio(area, area.ToGlobal(onde), area.ToGlobal(i.Position), Camadas.Cenario, false, out _))
                continue;
            quem.Add((i, onde));
        }
        quem.Sort((a, b) => a.Item2.DistanceSquaredTo(de).CompareTo(b.Item2.DistanceSquaredTo(de)));
        return (ate, parede, quem);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_acabou)
            return;
        if (Flecha.Guia > 0)
            Procura((float)delta);
        float passo = Mathf.Min(_velocidade * (float)delta, _alcance - Percorrido);
        // Longe de quem atirou, o que conta como "atrás" é o que já ficou para trás dela
        var (ate, parede, quem) = Varre(GetParent<AreaLocal>(), Percorrido > 24f ? Position - Direcao * 12f : Origem, Position, Position + Direcao * passo, _raio);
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

    // Vira aos poucos para o inimigo mais à frente: sem voltar atrás, sem quem ela já feriu e sem
    // quem está do outro lado de uma parede
    private void Procura(float delta)
    {
        Inimigo2D alvo = null;
        float menor = float.MaxValue;
        foreach (var i in GetParent<AreaLocal>().Inimigos)
        {
            var ate = i.Position - Position;
            float torto = Mathf.Abs(Direcao.AngleTo(ate));
            if (torto > Mathf.Pi / 3f || ate.Length() > _alcance - Percorrido + i.Raio || Flecha.JaFeriu(i.Monstro))
                continue;
            float peso = ate.Length() * (1f + torto);
            if (peso < menor && !Camadas.Raio(this, GlobalPosition, i.GlobalPosition, Camadas.Cenario, false, out _))
                (alvo, menor) = (i, peso);
        }
        if (alvo == null)
            return;
        float gira = Mathf.DegToRad(Flecha.Guia) * delta;
        Direcao = Direcao.Rotated(Mathf.Clamp(Direcao.AngleTo(alvo.Position - Position), -gira, gira));
        _luz?.Vira(Direcao);
    }

    // Fincada no que a deteve, ou caída no chão, some aos poucos
    private void Perde(bool parede)
    {
        _acabou = true;
        AoSePerder?.Invoke(this);
        if (_luz != null) // a luz não se finca: apaga-se
        {
            var onde = Position + new Vector2(0, parede ? 0 : 4f);
            if (parede && Flecha.Habilidade != null)
                EfeitoVisual.Toca(GetParent<Node2D>(), "arcano_impacto_violeta", onde);
            else
                Efeitos.Respingo(GetParent<Node2D>(), onde + new Vector2(0, -Altura), Estilo.ManaClara);
            Som.Toca(GetParent(), "dardo_corpo", -16f, 0.12f); // o dardo some já
            QueueFree();
            return;
        }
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
