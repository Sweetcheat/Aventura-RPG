using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/* O jogador no mundo 2D: movimentação por WASD/setas (ações mover_* do
   Input Map), colisão com o cenário (paredes/limites) e a câmera que o
   acompanha. Toda a movimentação é apresentação (Godot); o estado do jogo
   (Local, HP, XP...) é do Motor.
   Visual: MainCharacter (idle/walk × 4 direções + sombra) do pack
   "Top-Down RPG 32x32 by Mixel v1.7"; sem o pack (não versionado, ver
   ASSETS.md), um círculo. A origem do CharacterBody2D fica nos pés e os
   sprites são deslocados para casar com ela. */
public partial class Jogador2D : CharacterBody2D
{
	private const float Velocidade = 150f;

	// A apresentação pode pausar o jogador (ex.: um painel aberto)
	public bool Ativo { get; set; } = true;

	// Zoom da câmera que acompanha o jogador (definido pela área)
	public float ZoomCamera { get; set; } = 1f;

	// Região que a câmera pode mostrar (definida pela área; vazia = sem limites)
	public Rect2 LimitesCamera { get; set; }

	private const string BaseSprite =
		"res://assets/packs/Godot 4.2.2 Ready Top-Down RPG 32x32 by Mixel v1.7" +
		"/Top-Down RPG 32x32 by Mixel v1.7/MainCharacter v.1.0";

	// Animação => folha do pack (quadros de 32x33 lado a lado)
	private static readonly Dictionary<string, string> Folhas = new Dictionary<string, string>
	{
		["idle_down"] = BaseSprite + "/MainC_Idle_Front.PNG",
		["idle_up"] = BaseSprite + "/MainC_Idle_Back.PNG",
		["idle_left"] = BaseSprite + "/MainC_Idle_Left.PNG",
		["idle_right"] = BaseSprite + "/MainC_Idle_Right.PNG",
		["run_down"] = BaseSprite + "/MainC_Walk_Front.PNG",
		["run_up"] = BaseSprite + "/MainC_Walk_Back.PNG",
		["run_left"] = BaseSprite + "/MainC_Walk_Left.PNG",
		["run_right"] = BaseSprite + "/MainC_Walk_Right.PNG",
	};
	private const string FolhaSombra = BaseSprite + "/MainC_Shadow.png";

	private AnimatedSprite2D _sprite; // nulo quando o pack não está instalado
	private Node2D _visual;            // o sprite ou o círculo (para os efeitos)
	private Vector2 _posicaoVisual;    // posição de repouso do visual
	private double _tempoPasso;        // até o próximo som de passo
	private Camera2D _camera;

	// Animação em uso (a direção do personagem é só apresentação)
	public string Animacao { get; private set; } = "idle_down";

	public override void _Ready()
	{
		// Colisão (círculo, nos pés)
		var forma = new CollisionShape2D { Shape = new CircleShape2D { Radius = 10f } };
		AddChild(forma);

		if (AreaLocal.ArteDisponivel(Folhas.Values.Append(FolhaSombra).ToArray()))
			CriaVisual();
		else
		{
			_visual = new Polygon2D { Color = new Color(0.85f, 0.65f, 0.35f), Polygon = CriaCirculo(10f, 12) };
			AddChild(_visual);
		}

		_posicaoVisual = _visual.Position;

		// A câmera acompanha o personagem. MakeCurrent: na troca de área a
		// câmera da área antiga ainda existe por 1 s e continuaria ativa,
		// mostrando uma tela vazia
		_camera = new Camera2D { Zoom = new Vector2(ZoomCamera, ZoomCamera) };
		AddChild(_camera);
		_camera.MakeCurrent();
		AplicaLimitesCamera();
		// A vista muda com a janela (aspect expand): os limites acompanham
		GetViewport().SizeChanged += AplicaLimitesCamera;
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= AplicaLimitesCamera;
	}

	// A câmera não mostra o vazio além do cenário. Numa direção em que o
	// cenário é menor que a vista, os limites se abrem por igual e ele fica
	// centralizado
	private void AplicaLimitesCamera()
	{
		if (!LimitesCamera.HasArea())
			return;

		var vista = GetViewportRect().Size / ZoomCamera;
		var limites = LimitesCamera;
		float sobraX = Mathf.Max(0f, vista.X - limites.Size.X) / 2f;
		float sobraY = Mathf.Max(0f, vista.Y - limites.Size.Y) / 2f;
		limites = limites.GrowIndividual(sobraX, sobraY, sobraX, sobraY);

		_camera.LimitLeft = Mathf.FloorToInt(limites.Position.X);
		_camera.LimitTop = Mathf.FloorToInt(limites.Position.Y);
		_camera.LimitRight = Mathf.CeilToInt(limites.End.X);
		_camera.LimitBottom = Mathf.CeilToInt(limites.End.Y);
	}

	private void CriaVisual()
	{
		// Posições inteiras pelo canto do quadro: centralizar um quadro de
		// 33 px de altura cairia em meio pixel e deformaria a pixel art
		AddChild(new Sprite2D
		{
			Texture = GD.Load<Texture2D>(FolhaSombra),
			Centered = false,
			Position = new Vector2(-13, -14),
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		});

		_sprite = new AnimatedSprite2D
		{
			SpriteFrames = CriaSpriteFrames(),
			Centered = false,
			Position = new Vector2(-16, -30),
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		};
		AddChild(_sprite);
		_sprite.Play(Animacao);
		_visual = _sprite;
	}

	// Para onde o personagem está virado (pela animação em uso)
	public Vector2 Direcao => Animacao.EndsWith("up") ? Vector2.Up
		: Animacao.EndsWith("left") ? Vector2.Left
		: Animacao.EndsWith("right") ? Vector2.Right
		: Vector2.Down;

	// Reação visual ao dano (só apresentação): tom vermelho e tremor da câmera
	public void MostraDano()
	{
		_visual.Modulate = new Color(1f, 0.35f, 0.35f);
		CreateTween().TweenProperty(_visual, "modulate", Colors.White, 0.3);
		var tremor = CreateTween();
		foreach (var deslocamento in new[] { new Vector2(3, -2), new Vector2(-3, 2), new Vector2(2, 1), Vector2.Zero })
			tremor.TweenProperty(_camera, "offset", deslocamento, 0.04);
	}

	// Avanço curto do corpo na direção do golpe (só apresentação)
	public void MostraAtaque(Vector2 direcao)
	{
		var avanco = CreateTween();
		avanco.TweenProperty(_visual, "position", _posicaoVisual + (direcao * 4f).Round(), 0.05);
		avanco.TweenProperty(_visual, "position", _posicaoVisual, 0.1);
	}

	// Animações do pack: idle (9 quadros) e walk (4 quadros) por direção, 6 fps
	private static SpriteFrames CriaSpriteFrames()
	{
		var frames = new SpriteFrames();
		foreach (var (animacao, folha) in Folhas)
		{
			var textura = GD.Load<Texture2D>(folha);
			frames.AddAnimation(animacao);
			frames.SetAnimationSpeed(animacao, 6f);
			for (int x = 0; x < textura.GetWidth(); x += 32)
				frames.AddFrame(animacao, new AtlasTexture { Atlas = textura, Region = new Rect2(x, 0, 32, 33) });
		}

		return frames;
	}

	public override void _PhysicsProcess(double delta)
	{
		var direcao = Vector2.Zero;
		if (Ativo)
		{
			if (Input.IsActionPressed("mover_cima"))
				direcao.Y -= 1f;
			if (Input.IsActionPressed("mover_baixo"))
				direcao.Y += 1f;
			if (Input.IsActionPressed("mover_esquerda"))
				direcao.X -= 1f;
			if (Input.IsActionPressed("mover_direita"))
				direcao.X += 1f;
		}

		Velocity = direcao.Normalized() * Velocidade;
		MoveAndSlide();
		AtualizaAnimacao(direcao);

		// Passos: um som a cada 0,3 s enquanto anda de fato (não contra a parede)
		_tempoPasso -= delta;
		if (direcao == Vector2.Zero || GetRealVelocity().Length() < 20f)
			_tempoPasso = 0;
		else if (_tempoPasso <= 0)
		{
			_tempoPasso = 0.3;
			Som.Toca(this, "passo", -16f, 0.15f);
		}
	}

	// Escolhe a animação conforme a direção do movimento (mesma regra do
	// Player.gd do pack: na diagonal vale a horizontal; parado mantém a
	// última direção, em idle)
	private void AtualizaAnimacao(Vector2 direcao)
	{
		string alvo;
		if (direcao == Vector2.Zero)
			alvo = Animacao.Replace("run", "idle");
		else if (direcao.X != 0)
			alvo = direcao.X > 0 ? "run_right" : "run_left";
		else
			alvo = direcao.Y > 0 ? "run_down" : "run_up";

		if (alvo == Animacao)
			return;

		Animacao = alvo;
		_sprite?.Play(alvo);
	}

	private static Vector2[] CriaCirculo(float raio, int pontos)
	{
		var pts = new Vector2[pontos];
		for (int i = 0; i < pontos; i++)
		{
			float angulo = (float)(Math.Tau * i / pontos);
			pts[i] = new Vector2(MathF.Cos(angulo) * raio, MathF.Sin(angulo) * raio);
		}

		return pts;
	}
}
