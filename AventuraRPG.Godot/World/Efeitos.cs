using System.Collections.Generic;
using System.Linq;
using Godot;

/* Efeitos visuais curtos de combate, desenhados acima de tudo e liberados
   sozinhos. Só apresentação: quem decide acerto e dano é o Motor; o Jogo
   apenas mostra a diferença de HP que o Motor produziu. */
public static class Efeitos
{
    private const int Camada = 10;

    // Sombra (elipse) sob um personagem
    public static Polygon2D Sombra(float raioX, float raioY, float y)
    {
        var pontos = new Vector2[16];
        for (int i = 0; i < pontos.Length; i++)
        {
            float angulo = Mathf.Tau * i / pontos.Length;
            pontos[i] = new Vector2(Mathf.Cos(angulo) * raioX, Mathf.Sin(angulo) * raioY);
        }

        return new Polygon2D { Color = new Color(0f, 0f, 0f, 0.28f), Polygon = pontos, Position = new Vector2(0, y) };
    }

    // Duas presas que se fecham sobre quem foi mordido
    public static void Mordida(Node2D area, Vector2 pes)
    {
        foreach (int lado in new[] { -1, 1 })
        {
            var presa = new Line2D
            {
                Points = new[] { new Vector2(lado * 9, -9), new Vector2(lado * 5, -5), new Vector2(lado * 3, 4) },
                Width = 2f,
                DefaultColor = Estilo.Pergaminho,
                Position = pes + new Vector2(lado * 5, -14),
                ZIndex = Camada,
            };
            area.AddChild(presa);
            var tween = presa.CreateTween();
            tween.TweenProperty(presa, "position", pes + new Vector2(0, -12), 0.07);
            tween.TweenProperty(presa, "modulate:a", 0f, 0.13);
            tween.TweenCallback(Callable.From(presa.QueueFree));
        }
    }

    // O Passe de Aventureiro erguido acima do personagem: aceito, brilha e o
    // selo aparece; recusado (o jogador não o tem), treme, riscado de vermelho
    public static void Passe(Node2D area, Vector2 pes, bool aceito)
    {
        var passe = new Sprite2D
        {
            Texture = Recursos.Carrega<Texture2D>("res://assets/arte/passe.png"),
            Position = pes + new Vector2(0, -68), // acima da dica de interação
            Modulate = aceito ? Colors.White : new Color(0.75f, 0.5f, 0.5f, 0.85f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            ZIndex = Camada,
        };
        area.AddChild(passe);

        var tween = passe.CreateTween();
        if (aceito)
        {
            Ambiente.Brilho(passe, Vector2.Zero, 34f, new Color(1f, 0.8f, 0.4f, 0.55f), false).ZIndex = -1;
            tween.TweenProperty(passe, "position:y", passe.Position.Y - 12f, 0.35).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
            tween.TweenInterval(1.1);
        }
        else
        {
            foreach (int lado in new[] { -1, 1 })
                passe.AddChild(new Line2D { Points = new[] { new Vector2(-11, -9 * lado), new Vector2(11, 9 * lado) }, Width = 3f, DefaultColor = Estilo.Dano });
            foreach (float x in new[] { -4f, 4f, -3f, 3f, 0f })
                tween.TweenProperty(passe, "position:x", pes.X + x, 0.09);
            tween.TweenInterval(0.6);
        }
        tween.TweenProperty(passe, "modulate:a", 0f, 0.4);
        tween.TweenCallback(Callable.From(passe.QueueFree));
    }

    // Arco do golpe da arma, à frente do personagem
    public static void Golpe(Node2D area, Vector2 pes, Vector2 direcao, float alcance = 1f)
    {
        var arco = new Line2D
        {
            Width = 3f,
            DefaultColor = new Color(Estilo.Pergaminho, 0.9f),
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            Position = pes + new Vector2(0, -12) + direcao * (8f + 30f * (alcance - 1f)),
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

    // ---- Habilidades: o desenho tem o tamanho do que de fato alcança ----

    private static Vector2[] Circulo(float raio) => Enumerable.Range(0, 40).Select(i => Vector2.FromAngle(Mathf.Tau * i / 40) * raio).ToArray();

    // No chão, durante o preparo: onde vai cair. Latão, para não se confundir com o
    // vermelho dos inimigos. Largura 0: um círculo; senão, uma faixa à frente
    public static Node2D Marca(Node2D dono, float alcance, float largura)
    {
        var contorno = largura <= 0 ? Circulo(alcance)
            : new[] { new Vector2(0, -largura / 2), new Vector2(alcance, -largura / 2), new Vector2(alcance, largura / 2), new Vector2(0, largura / 2) };
        var marca = new Node2D { ZIndex = -1 };
        marca.AddChild(new Polygon2D { Polygon = contorno, Color = new Color(Estilo.Latao, 0.16f) });
        marca.AddChild(new Line2D { Points = contorno, Closed = true, Width = 1.5f, DefaultColor = new Color(Estilo.Latao, 0.7f) });
        dono.AddChild(marca);
        return marca;
    }

    private static void Some(Node2D efeito, double duracao)
    {
        var tween = efeito.CreateTween();
        tween.TweenProperty(efeito, "modulate:a", 0f, duracao);
        tween.TweenCallback(Callable.From(efeito.QueueFree));
    }

    // A lâmina dá a volta inteira
    public static void Giro(Node2D dono, float raio, double duracao)
    {
        var arco = new Line2D { Width = 7f, DefaultColor = Estilo.Pergaminho, Position = new Vector2(0, -4), ZIndex = Camada };
        for (int i = 0; i <= 16; i++)
            arco.AddPoint(Vector2.FromAngle(-1.9f + 1.9f * i / 16f) * (raio - 4f));
        arco.WidthCurve = new Curve();
        arco.WidthCurve.AddPoint(new Vector2(0, 0));
        arco.WidthCurve.AddPoint(new Vector2(1, 1));
        dono.AddChild(arco);
        var tween = arco.CreateTween();
        tween.TweenProperty(arco, "rotation", Mathf.Tau, duracao);
        tween.TweenProperty(arco, "modulate:a", 0f, 0.1);
        tween.TweenCallback(Callable.From(arco.QueueFree));
    }

    // Um risco que afina: a estocada, ou o caminho de um avanço
    public static void Risco(Node2D area, Vector2 de, Vector2 ate, float largura, Color cor)
    {
        var risco = new Line2D { Points = new[] { de, ate }, Width = largura, DefaultColor = cor, ZIndex = Camada, WidthCurve = new Curve() };
        risco.WidthCurve.AddPoint(new Vector2(0, 0.15f));
        risco.WidthCurve.AddPoint(new Vector2(0.75f, 1));
        risco.WidthCurve.AddPoint(new Vector2(1, 0));
        area.AddChild(risco);
        Some(risco, 0.22);
    }

    // Um corte sobre quem o sofre; a vez muda o ângulo
    public static void Corte(Node2D area, Vector2 alvo, int vez)
    {
        var lado = Vector2.FromAngle(new[] { -0.7f, 0.8f, -0.1f, 1.6f }[vez % 4]) * 17f;
        Risco(area, alvo - lado, alvo + lado, 5f, Estilo.Pergaminho);
    }

    // O chão que racha em volta do martelo
    public static void Rachas(Node2D area, Vector2 centro, float raio)
    {
        var rachas = new Node2D { Position = centro, ZIndex = -1 };
        for (int i = 0; i < 9; i++)
        {
            float angulo = Mathf.Tau * i / 9f + 0.2f * (i % 3);
            rachas.AddChild(new Line2D
            {
                Width = 2f, DefaultColor = new Color(Estilo.Madeira, 0.55f),
                Points = new[] { Vector2.FromAngle(angulo) * 12f, Vector2.FromAngle(angulo + 0.14f) * raio * 0.5f, Vector2.FromAngle(angulo - 0.05f) * raio * (0.75f + 0.08f * (i % 3)) },
            });
        }
        area.AddChild(rachas);
        Some(rachas, 0.6);
        for (int i = 0; i < 6; i++)
            PoeiraDoChao(area, centro + Vector2.FromAngle(Mathf.Tau * i / 6) * raio * 0.6f, Vector2.FromAngle(Mathf.Tau * i / 6));
    }

    // O anel da guarda, enquanto ela dura
    public static Node2D Guarda(Node2D dono, double duracao)
    {
        var anel = new Line2D { Points = Circulo(20f), Closed = true, Width = 2.5f, DefaultColor = Estilo.Pergaminho, Position = new Vector2(0, -12), ZIndex = Camada };
        dono.AddChild(anel);
        Some(anel, duracao);
        return anel;
    }

    // Aço contra aço
    public static void Faiscas(Node2D area, Vector2 posicao, Vector2 direcao) =>
        Particulas(area, posicao, 14, 0.3, direcao, 70f, 60f, 130f, Estilo.Latao);

    // De onde uma flecha bateu
    public static void Lascas(Node2D area, Vector2 posicao, Vector2 direcao) =>
        Particulas(area, posicao, 5, 0.25, direcao, 50f, 30f, 70f, Estilo.Pergaminho);

    // A mira de um arco, na altura em que a flecha voa: para cada flecha, uma linha e o anel nos
    // pés de quem ela encontraria. Visível também no escuro
    public static Node2D Mira(int flechas)
    {
        var mira = new Node2D { Position = new Vector2(0, -Flecha2D.Altura), ZIndex = 6 };
        var semLuz = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        for (int i = 0; i < flechas; i++)
        {
            mira.AddChild(new Line2D { Width = 1.5f, Material = semLuz });
            mira.AddChild(new Line2D { Width = 1.5f, Material = semLuz, Closed = true, Visible = false, ZIndex = -6, Points = Circulo(13f).Select(p => p * new Vector2(1f, 0.45f)).ToArray() });
        }
        return mira;
    }

    // Um escudo riscado, a quem tem escudo: o golpe vem de cima ou de baixo. Fica sob o círculo,
    // longe dos nomes e dos números
    public static readonly Vector2 AlturaDoSemBloqueio = new(0, 46);
    public static Node2D SemBloqueio()
    {
        var sinal = new Node2D { ZIndex = Camada, Visible = false };
        var forma = new[] { new Vector2(-6, -7), new Vector2(6, -7), new Vector2(6, 1), new Vector2(0, 7), new Vector2(-6, 1) };
        sinal.AddChild(new Polygon2D { Polygon = forma, Color = new Color("2b1e24", 0.85f) });
        sinal.AddChild(new Line2D { Points = forma, Closed = true, Width = 1.5f, DefaultColor = Estilo.Pergaminho });
        sinal.AddChild(new Line2D { Points = new[] { new Vector2(-8, -8), new Vector2(8, 8) }, Width = 2.5f, DefaultColor = Estilo.Dano });
        return sinal;
    }

    // Número (dano, cura) ou palavra ("esquivou") que sobe e some
    public static Label Texto(Node2D area, Vector2 posicao, string texto, Color cor, float zoom)
    {
        var rotulo = Estilo.RotuloMundo(texto, cor, zoom, 32);
        rotulo.Position += posicao + new Vector2(0, -50);
        rotulo.ZIndex = Camada;
        area.AddChild(rotulo);

        var tween = rotulo.CreateTween();
        tween.TweenProperty(rotulo, "position:y", rotulo.Position.Y - 12f, 0.45).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.Parallel().TweenProperty(rotulo, "modulate:a", 0f, 0.2).SetDelay(0.3);
        tween.TweenCallback(Callable.From(rotulo.QueueFree));
        return rotulo;
    }

    // ---- Em grupo: o que se repete se soma, em vez de se empilhar ----

    private static Label _danoSofrido, _esquivou, _segurou, _defendeu;
    private static int _somaSofrida, _somaSegura;

    // Ainda na tela, nesta área, e legível
    private static bool Vivo(Label rotulo, Node2D area) =>
        GodotObject.IsInstanceValid(rotulo) && !rotulo.IsQueuedForDeletion() && rotulo.GetParent() == area && rotulo.Modulate.A > 0.9f;

    // Dano no jogador: golpes quase juntos viram um número só; e um risco
    // vermelho mostra de que lado veio
    public static void DanoSofrido(Node2D area, Vector2 pes, Vector2 origem, int dano, float zoom)
    {
        if (Vivo(_danoSofrido, area))
            _danoSofrido.Text = $"-{_somaSofrida += dano}";
        else
            _danoSofrido = Texto(area, pes, $"-{_somaSofrida = dano}", Estilo.Dano, zoom);

        var lado = (origem - pes).Normalized();
        if (lado == Vector2.Zero)
            return;
        var risco = new Line2D { Width = 3f, DefaultColor = Estilo.Dano, Position = pes + new Vector2(0, -12), Rotation = lado.Angle(), ZIndex = Camada };
        for (int i = -4; i <= 4; i++)
            risco.AddPoint(Vector2.FromAngle(i * 0.16f) * 24f);
        area.AddChild(risco);
        var tween = risco.CreateTween();
        tween.TweenProperty(risco, "modulate:a", 0f, 0.4);
        tween.TweenCallback(Callable.From(risco.QueueFree));
    }

    // Quanto o escudo segurou, ao lado do que passou
    public static void Segurou(Node2D area, Vector2 pes, int quanto, float zoom)
    {
        if (Vivo(_segurou, area))
            _segurou.Text = $"bloqueou {_somaSegura += quanto}";
        else
            _segurou = Texto(area, pes + new Vector2(0, -16), $"bloqueou {_somaSegura = quanto}", Escudo, zoom);
    }
    public static readonly Color Escudo = new("a9cdf0");

    // Por que o escudo não segurou, ou deixou de segurar
    public static void Defendeu(Node2D area, Vector2 pes, string texto, Color cor, float zoom)
    {
        if (!Vivo(_defendeu, area) || _defendeu.Text != texto)
            _defendeu = Texto(area, pes + new Vector2(0, -22), texto, cor, zoom);
    }

    // Escapar de uma onda inteira se diz uma vez
    public static void Esquivou(Node2D area, Vector2 pes, float zoom)
    {
        if (!Vivo(_esquivou, area))
            _esquivou = Texto(area, pes + new Vector2(0, -14), "esquivou", Estilo.Pergaminho, zoom);
    }

    // Recompensas: o mesmo item, enquanto o texto está na tela, só aumenta a
    // conta; itens diferentes ocupam linhas diferentes
    private const string Saindo = "saindo"; // já se apaga: o próximo ganho pede outro rótulo
    private static readonly Dictionary<string, (Label Rotulo, int Total, int Linha)> _recompensas = new();

    public static void Recompensa(Node2D area, Vector2 posicao, string nome, int quantidade, float zoom, int itemId = 0)
    {
        foreach (string velha in _recompensas.Where(r => !GodotObject.IsInstanceValid(r.Value.Rotulo) || r.Value.Rotulo.IsQueuedForDeletion() || r.Value.Rotulo.GetParent() != area).Select(r => r.Key).ToList())
            _recompensas.Remove(velha);

        if (_recompensas.TryGetValue(nome, out var atual) && !atual.Rotulo.HasMeta(Saindo))
        {
            _recompensas[nome] = atual with { Total = atual.Total + quantidade };
            atual.Rotulo.Text = $"+{atual.Total + quantidade} {nome}";
            return;
        }
        int linha = Enumerable.Range(0, 20).First(l => _recompensas.Values.All(r => r.Linha != l));
        _recompensas[nome] = (Ganho(area, posicao, $"+{quantidade} {nome}", zoom, linha, itemId), quantidade, linha);
    }

    // ---- Esquiva e projéteis ----

    // O rastro do rolamento: cópias que somem
    public static void Vulto(Node2D area, Sprite2D modelo, Vector2 pes)
    {
        var vulto = new Sprite2D
        {
            Texture = modelo.Texture,
            Hframes = modelo.Hframes,
            Frame = modelo.Frame,
            Position = pes,
            Offset = modelo.Position,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = new Color(0.75f, 0.9f, 1f, 0.45f),
        };
        area.AddChild(vulto);
        var tween = vulto.CreateTween();
        tween.TweenProperty(vulto, "modulate:a", 0f, 0.22);
        tween.TweenCallback(Callable.From(vulto.QueueFree));
    }

    public static void PoeiraDoChao(Node2D area, Vector2 pes, Vector2 direcao) =>
        Particulas(area, pes, 7, 0.3, direcao, 35f, 25f, 50f, new Color("d8cbb0c0"));

    // A gota que se desfaz
    public static void Respingo(Node2D area, Vector2 posicao, Color cor) =>
        Particulas(area, posicao, 12, 0.35, Vector2.Up, 180f, 30f, 65f, cor);

    // Um anel que se abre no chão: a pancada de um inimigo, o som do sino
    public static void Anel(Node2D area, Vector2 centro, float raio, double duracao, Color cor, float largura = 4f)
    {
        var anel = new Line2D { Width = largura, DefaultColor = cor, Closed = true, Position = centro, ZIndex = -1, Scale = Vector2.One * 0.2f };
        for (int i = 0; i < 48; i++)
            anel.AddPoint(Vector2.FromAngle(Mathf.Tau * i / 48) * raio);
        area.AddChild(anel);
        var tween = anel.CreateTween();
        tween.TweenProperty(anel, "scale", Vector2.One, duracao).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.Parallel().TweenProperty(anel, "modulate:a", 0f, duracao * 0.6).SetDelay(duracao * 0.4);
        tween.TweenCallback(Callable.From(anel.QueueFree));
    }

    private static void Particulas(Node2D area, Vector2 posicao, int quantidade, double vida, Vector2 direcao, float abertura, float minima, float maxima, Color cor)
    {
        var particulas = new CpuParticles2D
        {
            Position = posicao,
            ZIndex = Camada,
            Emitting = true,
            OneShot = true,
            Amount = quantidade,
            Lifetime = vida,
            Explosiveness = 1f,
            Direction = direcao,
            Spread = abertura,
            Gravity = new Vector2(0, 60),
            InitialVelocityMin = minima,
            InitialVelocityMax = maxima,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 3f,
            Color = cor,
        };
        area.AddChild(particulas);
        particulas.Finished += particulas.QueueFree;
    }

    // O que o jogador ganhou (ouro, loot): sobe devagar de onde o inimigo
    // caiu, um rótulo por linha (ordem), e fica tempo suficiente para ler
    public static Label Ganho(Node2D area, Vector2 posicao, string texto, float zoom, int ordem, int itemId = 0)
    {
        var rotulo = Estilo.RotuloMundo(texto, Estilo.Latao, zoom);
        rotulo.Position += posicao + new Vector2(0, -40 - 14 * ordem);
        rotulo.ZIndex = Camada;
        rotulo.Modulate = new Color(1f, 1f, 1f, 0f);
        area.AddChild(rotulo);
        if (itemId != 0)
        {
            var icone = Estilo.IconeItem(itemId, 1);
            icone.Position = new Vector2(rotulo.Size.X / 2f - rotulo.GetMinimumSize().X / 2f - 30f, -4f);
            rotulo.AddChild(icone);
        }

        var tween = rotulo.CreateTween();
        tween.TweenProperty(rotulo, "modulate:a", 1f, 0.15).SetDelay(0.25 + 0.15 * ordem);
        tween.Parallel().TweenProperty(rotulo, "position:y", rotulo.Position.Y - 16f, 1.4).SetDelay(0.25 + 0.15 * ordem)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenCallback(Callable.From(() => rotulo.SetMeta(Saindo, true)));
        tween.TweenProperty(rotulo, "modulate:a", 0f, 0.4);
        tween.TweenCallback(Callable.From(rotulo.QueueFree));
        return rotulo;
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
