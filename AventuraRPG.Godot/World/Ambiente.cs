using Godot;

/* Atmosfera das áreas: brilho de luz quente (fogo, vela), feixes de luz e
   partículas no ar. Só apresentação, tudo gerado por código (sem assets). */
public static class Ambiente
{
    private static GradientTexture2D _halo;

    // Halo radial suave, somado à cor do que está embaixo
    private static GradientTexture2D Halo
    {
        get
        {
            if (_halo == null)
            {
                var gradiente = new Gradient();
                gradiente.SetColor(0, Colors.White);
                gradiente.SetColor(1, new Color(1f, 1f, 1f, 0f));
                _halo = new GradientTexture2D
                {
                    Gradient = gradiente,
                    Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f),
                    FillTo = new Vector2(1f, 0.5f),
                    Width = 128,
                    Height = 128,
                };
            }

            return _halo;
        }
    }

    // Brilho de uma fonte de luz; se tremula, oscila como chama
    public static Sprite2D Brilho(Node pai, Vector2 centro, float raio, Color cor, bool tremula)
    {
        var brilho = new Sprite2D
        {
            Texture = Halo,
            Position = centro,
            Scale = Vector2.One * (raio * 2f / 128f),
            Modulate = cor,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            ZIndex = 1,
        };
        pai.AddChild(brilho);

        if (tremula)
        {
            var tween = brilho.CreateTween().SetLoops();
            tween.TweenProperty(brilho, "modulate:a", cor.A * 0.75f, 0.23).SetTrans(Tween.TransitionType.Sine);
            tween.TweenProperty(brilho, "modulate:a", cor.A, 0.31).SetTrans(Tween.TransitionType.Sine);
            tween.TweenProperty(brilho, "modulate:a", cor.A * 0.85f, 0.17).SetTrans(Tween.TransitionType.Sine);
            tween.TweenProperty(brilho, "modulate:a", cor.A, 0.27).SetTrans(Tween.TransitionType.Sine);
        }

        return brilho;
    }

    // Feixe de luz (polígono somado à cena), ex.: sol entrando pela janela
    public static void Feixe(Node pai, Vector2[] pontos, Color cor)
    {
        pai.AddChild(new Polygon2D
        {
            Polygon = pontos,
            Color = cor,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            ZIndex = -1,
        });
    }

    // Partículas pequenas que flutuam devagar numa região (poeira, pólen)
    public static void Particulas(Node pai, Rect2 regiao, Color cor, int quantidade, Vector2 deriva)
    {
        var aparece = new Gradient();
        aparece.SetColor(0, new Color(1f, 1f, 1f, 0f));
        aparece.AddPoint(0.3f, Colors.White);
        aparece.AddPoint(0.7f, Colors.White);
        aparece.SetColor(aparece.GetPointCount() - 1, new Color(1f, 1f, 1f, 0f));

        pai.AddChild(new CpuParticles2D
        {
            Position = regiao.GetCenter(),
            Amount = quantidade,
            Lifetime = 7.0,
            Preprocess = 7.0,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = regiao.Size / 2f,
            Direction = deriva.Normalized(),
            Spread = 40f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = deriva.Length() * 0.5f,
            InitialVelocityMax = deriva.Length(),
            ScaleAmountMin = 1f,
            ScaleAmountMax = 2f,
            Color = cor,
            ColorRamp = aparece,
            ZIndex = 2,
        });
    }

    // Brilhos rápidos na superfície da água
    public static void Cintilar(Node pai, Rect2 regiao, int quantidade)
    {
        var pisca = new Gradient();
        pisca.SetColor(0, new Color(1f, 1f, 1f, 0f));
        pisca.AddPoint(0.5f, Colors.White);
        pisca.SetColor(pisca.GetPointCount() - 1, new Color(1f, 1f, 1f, 0f));

        pai.AddChild(new CpuParticles2D
        {
            Position = regiao.GetCenter(),
            Amount = quantidade,
            Lifetime = 0.9,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = regiao.Size / 2f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 0f,
            InitialVelocityMax = 0f,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 2f,
            Color = new Color(1f, 1f, 1f, 0.85f),
            ColorRamp = pisca,
            ZIndex = -1,
        });
    }
}
