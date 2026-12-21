using Godot;

/* Efeitos visuais curtos de combate, desenhados acima de tudo e liberados
   sozinhos. Só apresentação: quem decide acerto e dano é o Motor; o Jogo
   apenas mostra a diferença de HP que o Motor produziu. */
public static class Efeitos
{
    private const int Camada = 10;

    // Arco do golpe da arma, à frente do personagem
    public static void Golpe(Node2D area, Vector2 pes, Vector2 direcao)
    {
        var arco = new Line2D
        {
            Width = 3f,
            DefaultColor = new Color(Estilo.Pergaminho, 0.9f),
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            Position = pes + new Vector2(0, -12) + direcao * 8f,
            Rotation = direcao.Angle(),
            ZIndex = Camada,
        };
        for (int i = 0; i <= 8; i++)
        {
            float angulo = Mathf.Lerp(-1.1f, 1.1f, i / 8f);
            arco.AddPoint(new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * 16f);
        }
        area.AddChild(arco);

        var tween = arco.CreateTween();
        tween.TweenProperty(arco, "rotation", arco.Rotation + 0.5f, 0.14);
        tween.Parallel().TweenProperty(arco, "modulate:a", 0f, 0.14);
        tween.TweenCallback(Callable.From(arco.QueueFree));
    }

    // Número (dano, cura) ou palavra ("errou") que sobe e some
    public static void Texto(Node2D area, Vector2 posicao, string texto, Color cor, float zoom)
    {
        var rotulo = Estilo.RotuloMundo(texto, cor, zoom, 26);
        rotulo.Position += posicao + new Vector2(0, -50);
        rotulo.ZIndex = Camada;
        area.AddChild(rotulo);

        var tween = rotulo.CreateTween();
        tween.TweenProperty(rotulo, "position:y", rotulo.Position.Y - 12f, 0.45).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.Parallel().TweenProperty(rotulo, "modulate:a", 0f, 0.2).SetDelay(0.3);
        tween.TweenCallback(Callable.From(rotulo.QueueFree));
    }

    // Nuvem de poeira quando um inimigo é derrotado
    public static void Poeira(Node2D area, Vector2 posicao)
    {
        var poeira = new CpuParticles2D
        {
            Position = posicao,
            ZIndex = Camada,
            Emitting = true,
            OneShot = true,
            Amount = 14,
            Lifetime = 0.5,
            Explosiveness = 1f,
            Direction = Vector2.Up,
            Spread = 180f,
            Gravity = new Vector2(0, -20),
            InitialVelocityMin = 20f,
            InitialVelocityMax = 45f,
            ScaleAmountMin = 2f,
            ScaleAmountMax = 4f,
            Color = new Color("d8cbb0"),
        };
        var some = new Gradient();
        some.SetColor(0, Colors.White);
        some.SetColor(1, new Color(1f, 1f, 1f, 0f));
        poeira.ColorRamp = some;
        area.AddChild(poeira);
        poeira.Finished += poeira.QueueFree;
    }
}
