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
    // Dentro desta distância o inimigo está em posição de atacar (o mesmo
    // alcance do ataque do jogador no Jogo); a cadência (AtaqueCooldown)
    // é apenas apresentação — o dano é todo do Motor.
    public const float DistanciaAtaque = 50f;
    public const double AtaqueCooldown = 1.0; // segundos entre ataques

    // O Jogo assina para aplicar as regras (Partida.AtaqueDoMonstro com o
    // Monstro deste inimigo); o inimigo não conhece dano, morte, ouro nem
    // respawn
    public event Action<Inimigo2D> AtaqueSolicitado;

    private readonly Jogador2D _jogador;
    private double _tempoSemAtaque;

    private Node2D _visual;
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

        // Sombra (elipse) nos pés
        AddChild(new Polygon2D
        {
            Color = new Color(0f, 0f, 0f, 0.28f),
            Polygon = Elipse(11f, 3.5f),
            Position = new Vector2(0, 6),
        });

        // Visual: arte original quando existe para este monstro (ver
        // ferramentas/arte); senão, o quadrado provisório
        if (Folhas.TryGetValue(Monstro.ID, out var folha))
        {
            var textura = GD.Load<Texture2D>(folha.Caminho);
            var quadros = new SpriteFrames();
            quadros.SetAnimationSpeed("default", 8f);
            for (int x = 0; x < textura.GetWidth(); x += folha.Largura)
                quadros.AddFrame("default", new AtlasTexture { Atlas = textura, Region = new Rect2(x, 0, folha.Largura, textura.GetHeight()) });
            _visual = new AnimatedSprite2D
            {
                SpriteFrames = quadros,
                Centered = false,
                // pés na base do círculo de colisão, em pixels inteiros
                Position = new Vector2(-folha.Largura / 2, 7 - textura.GetHeight()),
                TextureFilter = TextureFilterEnum.Nearest,
            };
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

        // Nome e barra de vida acima do corpo, em pixels do mundo (nítidos
        // com o zoom da câmera); o texto tem 16 px na tela em qualquer zoom
        float zoom = _jogador.ZoomCamera;
        var rotulo = Estilo.RotuloMundo(Monstro.Nome, Estilo.Pergaminho, zoom);
        rotulo.Position = new Vector2(rotulo.Position.X, -18 - 24f / zoom);
        AddChild(rotulo);

        _barraFundo = new ColorRect
        {
            Position = new Vector2(-13, -17),
            Size = new Vector2(26, 4),
            Color = new Color("1a1010"),
        };
        AddChild(_barraFundo);

        _barraVida = new ColorRect
        {
            Position = new Vector2(-12, -16),
            Color = Estilo.Vida,
        };
        AddChild(_barraVida);

        AtualizarHp();
    }

    // Arte original por monstro (gerada por ferramentas/gerar-arte.ps1):
    // folha com os quadros lado a lado
    private static readonly Dictionary<int, (string Caminho, int Largura)> Folhas = new()
    {
        [Mundo.MONSTRO_ID_RATO] = ("res://assets/arte/rato.png", 24),
        [Mundo.MONSTRO_ID_COBRA] = ("res://assets/arte/cobra.png", 32),
    };

    // Reação visual a um golpe que acertou: clarão e tremor (só apresentação)
    public void MostraGolpe()
    {
        float x = _visual.Position.X;
        _visual.Modulate = new Color(4f, 4f, 4f);
        var tween = CreateTween();
        tween.TweenProperty(_visual, "modulate", Colors.White, 0.2);
        tween.Parallel().TweenProperty(_visual, "position:x", x + 3f, 0.05);
        tween.Parallel().TweenProperty(_visual, "position:x", x, 0.08).SetDelay(0.05);
    }

    private static Vector2[] Elipse(float raioX, float raioY)
    {
        var pontos = new Vector2[12];
        for (int i = 0; i < pontos.Length; i++)
        {
            float angulo = Mathf.Tau * i / pontos.Length;
            pontos[i] = new Vector2(Mathf.Cos(angulo) * raioX, Mathf.Sin(angulo) * raioY);
        }

        return pontos;
    }

    public override void _PhysicsProcess(double delta)
    {
        float distancia = Position.DistanceTo(_jogador.Position);

        // Fora da percepção: fica parado (sem aggro persistente).
        // Dentro: persegue em linha reta até a distância de parada.
        if (distancia > Percepcao || distancia < DistanciaParada)
            Velocity = Vector2.Zero;
        else
            Velocity = (_jogador.Position - Position).Normalized() * Velocidade;

        MoveAndSlide();

        // Anda virado para o lado em que se move; parado, fica no 1º quadro
        if (_visual is AnimatedSprite2D animado)
        {
            if (Velocity.X != 0f)
                animado.FlipH = Velocity.X < 0f;
            if (Velocity == Vector2.Zero)
                animado.Stop();
            else if (!animado.IsPlaying())
                animado.Play();
        }

        // Ataque espacial: dentro do alcance, a cada AtaqueCooldown o inimigo
        // sinaliza que está em posição de atacar (o Jogo pergunta ao Motor).
        // Sair da percepção (o jogador fugiu) zera o cooldown.
        if (distancia > Percepcao)
        {
            _tempoSemAtaque = 0;
        }
        else if (distancia <= DistanciaAtaque)
        {
            _tempoSemAtaque += delta;
            if (_tempoSemAtaque >= AtaqueCooldown)
            {
                _tempoSemAtaque = 0;
                AtaqueSolicitado?.Invoke(this);
            }
        }
    }

    // A barra reflete o estado real do Motor (Monstro.VidaAtual)
    public void AtualizarHp()
    {
        float razao = Monstro.VidaMaxima > 0 ? (float)Monstro.VidaAtual / Monstro.VidaMaxima : 0f;
        _barraVida.Size = new Vector2(Mathf.Round(24f * Mathf.Clamp(razao, 0f, 1f)), 2f);
    }
}
