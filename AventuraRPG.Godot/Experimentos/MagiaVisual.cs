using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/* Magia só de ver, para o laboratório: um projétil que voa, encontra e se desfaz, e um raio que salta.
   Não fere, não empurra e não avisa a Partida: a magia de verdade é da Fase 22-B. */
public partial class ProjetilVisual : Node2D
{
    private const float Velocidade = 270f;
    private readonly Vector2 _origem, _rumo;
    private readonly float _alcance;
    public Func<string, Vector2, Vector2, EfeitoVisual> Cria { get; init; }
    public Action<Vector2> AoChegar { get; init; }
    private readonly string _nome;

    public ProjetilVisual(string nome, Vector2 origem, Vector2 rumo, float alcance)
    {
        (_nome, _origem, _rumo, _alcance) = (nome, origem, rumo.Normalized(), alcance);
        Position = origem + _rumo * 14f;
    }

    public override void _Ready()
    {
        AddChild(Efeitos.Sombra(6f, 2f, 0f));
        AddChild(Cria(_nome, new Vector2(0, -Flecha2D.Altura), _rumo));
    }

    // O mesmo caminho de uma flecha: o que o cenário detém e quem ela encontra
    public override void _PhysicsProcess(double delta)
    {
        var (ate, parede, quem) = Flecha2D.Varre(GetParent<AreaLocal>(), _origem, Position, Position + _rumo * Velocidade * (float)delta, 3f);
        bool chegou = quem.Count > 0 || parede || ate.DistanceTo(_origem) >= _alcance;
        Position = quem.Count > 0 ? quem[0].Inimigo.Position : ate;
        if (!chegou)
            return;
        AoChegar?.Invoke(Position);
        QueueFree();
    }
}

// O raio entre dois pontos quaisquer: comprido demais, e com rumos demais, para uma folha pronta. Pixel a pixel,
// na grade do mundo, com o contorno, o corpo e o miolo do relâmpago
public partial class RaioEmCadeia : Node2D
{
    private const double Duracao = 0.26, Troca = 0.05;
    private static readonly Color[] Cores = { new("5a55b8"), new("a9c8ff"), new("ffffff") };
    private readonly Vector2[] _pontos;
    private readonly List<Vector2I> _traco = new();
    private double _tempo;
    private int _forma = -1;

    public RaioEmCadeia(IEnumerable<Vector2> pontos)
    {
        _pontos = pontos.Select(p => p + new Vector2(0, -12)).ToArray();
        ZIndex = 6;
        Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
    }

    public override void _Process(double delta)
    {
        _tempo += delta;
        if (_tempo >= Duracao)
            QueueFree();
        else if ((int)(_tempo / Troca) != _forma)
        {
            _forma = (int)(_tempo / Troca);
            _traco.Clear();
            for (int i = 1; i < _pontos.Length; i++)
                Quebra(_pontos[i - 1], _pontos[i], _pontos[i - 1].DistanceTo(_pontos[i]) * 0.16f);
            QueueRedraw();
        }
    }

    private void Quebra(Vector2 a, Vector2 b, float desvio)
    {
        if (a.DistanceTo(b) > 7f)
        {
            // GD, e não o gerador do Motor: a aparência não pode mexer nos sorteios do combate
            var meio = (a + b) / 2f + (b - a).Orthogonal().Normalized() * (float)GD.RandRange(-desvio, desvio);
            Quebra(a, meio, desvio * 0.55f);
            Quebra(meio, b, desvio * 0.55f);
            return;
        }
        int passos = (int)Mathf.Ceil(a.DistanceTo(b)) + 1;
        for (int i = 0; i < passos; i++)
            _traco.Add((Vector2I)a.Lerp(b, i / (float)passos).Round());
    }

    public override void _Draw()
    {
        bool fraco = _tempo > Duracao * 0.6;
        for (int camada = fraco ? 1 : 0; camada < 3; camada++)
            foreach (var p in _traco)
                DrawRect(camada switch { 0 => new Rect2(p.X - 1, p.Y - 1, 3, 3), 1 => new Rect2(p.X, p.Y, fraco ? 1 : 2, fraco ? 1 : 2), _ => new Rect2(p.X, p.Y, fraco ? 0 : 1, 1) }, Cores[camada]);
    }
}
