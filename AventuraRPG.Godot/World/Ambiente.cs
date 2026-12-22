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

    // Luz que ilumina de fato o cenário escurecido pela luz ambiente
    public static PointLight2D Luz(Node pai, Vector2 centro, float raio, Color cor, float energia)
    {
        var luz = new PointLight2D
        {
            Texture = Halo,
            TextureScale = raio * 2f / 128f,
            Position = centro,
            Color = cor,
            Energy = energia,
        };
        pai.AddChild(luz);
        return luz;
    }

    // Névoa rasteira: manchas largas e translúcidas que derivam devagar
    public static void Nevoa(Node pai, Rect2 regiao, Color cor, int quantidade, float deriva)
    {
        var aparece = new Gradient();
        aparece.SetColor(0, new Color(1f, 1f, 1f, 0f));
        aparece.AddPoint(0.5f, Colors.White);
        aparece.SetColor(aparece.GetPointCount() - 1, new Color(1f, 1f, 1f, 0f));

        pai.AddChild(new CpuParticles2D
        {
            Position = regiao.GetCenter(),
            Amount = quantidade,
            Lifetime = 14.0,
            Preprocess = 14.0,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = regiao.Size / 2f,
            Direction = Vector2.Right,
            Spread = 12f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = deriva * 0.5f,
            InitialVelocityMax = deriva,
            Texture = Halo,
            ScaleAmountMin = 1.2f,
            ScaleAmountMax = 2.4f,
            Color = cor,
            ColorRamp = aparece,
            ZIndex = 3,
        });
    }

    // Pares de olhos na escuridão além da mata: abrem, piscam e somem. Não
    // recebem a luz ambiente
    public static void Olhos(Node pai, Vector2 posicao, double atraso)
    {
        var olhos = new Node2D
        {
            Position = posicao,
            ZIndex = 2,
            Modulate = new Color(1f, 1f, 1f, 0f),
            Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded },
        };
        foreach (int x in new[] { 0, 5 })
            olhos.AddChild(new ColorRect { Position = new Vector2(x, 0), Size = new Vector2(2, 2), Color = new Color("ff7a4a"), UseParentMaterial = true });
        pai.AddChild(olhos);

        var tween = olhos.CreateTween().SetLoops();
        tween.TweenInterval(atraso);
        tween.TweenProperty(olhos, "modulate:a", 0.85f, 0.4);
        tween.TweenInterval(1.6);
        tween.TweenProperty(olhos, "modulate:a", 0f, 0.06);
        tween.TweenInterval(0.12);
        tween.TweenProperty(olhos, "modulate:a", 0.85f, 0.06);
        tween.TweenInterval(1.1);
        tween.TweenProperty(olhos, "modulate:a", 0f, 0.7);
        tween.TweenInterval(2.5);
    }

    // Feixe de luz (polígono somado à cena), ex.: sol entrando pela janela.
    // corFinal: a cor nos dois últimos pontos (o feixe se desfaz no caminho)
    public static void Feixe(Node pai, Vector2[] pontos, Color cor, Color? corFinal = null)
    {
        var cores = new Color[pontos.Length];
        for (int i = 0; i < cores.Length; i++)
            cores[i] = i < cores.Length - 2 ? cor : corFinal ?? cor;
        pai.AddChild(new Polygon2D
        {
            Polygon = pontos,
            VertexColors = cores,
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

    // Círculo alquímico gravado no chão, com brilho somado: círculos,
    // triângulo e quadrado que giram devagar e pulsam. Símbolo dos
    // Alquimistas, no piso da Cabana e no centro do Jardim
    public static void Sigilo(Node pai, Vector2 centro, float raio, Color cor)
    {
        // Achatado na vertical: deitado no chão, visto do sul
        var sigilo = new Node2D
        {
            Position = centro,
            Scale = new Vector2(1f, 0.8f),
            ZIndex = -2,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        var desenho = new Node2D { UseParentMaterial = true };
        sigilo.AddChild(desenho);

        void Traco(int lados, float r, float giro)
        {
            var pontos = new Vector2[lados];
            for (int i = 0; i < lados; i++)
                pontos[i] = Vector2.FromAngle(giro + Mathf.Tau * i / lados) * r;
            desenho.AddChild(new Line2D { Points = pontos, Closed = true, Width = 1f, DefaultColor = cor, UseParentMaterial = true });
        }
        Traco(48, raio, 0f);
        Traco(44, raio * 0.88f, 0f);
        Traco(3, raio * 0.88f, -Mathf.Pi / 2f);
        Traco(3, raio * 0.88f, Mathf.Pi / 2f);
        Traco(4, raio * 0.44f, Mathf.Pi / 4f);
        Traco(20, raio * 0.2f, 0f);
        pai.AddChild(sigilo);

        desenho.CreateTween().SetLoops().TweenProperty(desenho, "rotation", Mathf.Tau, 90.0).AsRelative();
        var pulso = sigilo.CreateTween().SetLoops();
        pulso.TweenProperty(sigilo, "modulate:a", 0.45f, 2.2).SetTrans(Tween.TransitionType.Sine);
        pulso.TweenProperty(sigilo, "modulate:a", 1f, 2.2).SetTrans(Tween.TransitionType.Sine);
    }

    // Vaga-lumes: pontos de luz que vagam e piscam devagar
    public static void Vagalumes(Node pai, Rect2 regiao, int quantidade)
    {
        var pisca = new Gradient();
        pisca.SetColor(0, new Color(1f, 1f, 1f, 0f));
        pisca.AddPoint(0.25f, Colors.White);
        pisca.AddPoint(0.45f, new Color(1f, 1f, 1f, 0.15f));
        pisca.AddPoint(0.7f, Colors.White);
        pisca.SetColor(pisca.GetPointCount() - 1, new Color(1f, 1f, 1f, 0f));

        pai.AddChild(new CpuParticles2D
        {
            Position = regiao.GetCenter(),
            Amount = quantidade,
            Lifetime = 6.0,
            Preprocess = 6.0,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = regiao.Size / 2f,
            Direction = Vector2.Up,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 3f,
            InitialVelocityMax = 10f,
            Texture = Halo,
            ScaleAmountMin = 0.05f,
            ScaleAmountMax = 0.08f,
            Color = new Color(0.8f, 1f, 0.45f),
            ColorRamp = pisca,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            ZIndex = 3,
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
