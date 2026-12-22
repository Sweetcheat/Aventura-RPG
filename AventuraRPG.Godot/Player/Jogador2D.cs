using System;
using Godot;
using Motor;

/* O jogador no mundo 2D: movimentação por WASD/setas (ações mover_* do
   Input Map), colisão com o cenário (paredes/limites) e a câmera que o
   acompanha. Toda a movimentação é apresentação (Godot); o estado do jogo
   (Local, HP, XP...) é do Motor.
   Visual: pixel art original (ferramentas/arte/heroi_*.txt e armas.txt):
   parado, andando, atacando com a arma em uso e ferido, em 4 direções (a
   esquerda é o espelho da direita). A origem do CharacterBody2D fica nos pés
   e o sprite é deslocado para casar com ela. */
public partial class Jogador2D : CharacterBody2D
{
	private const float Velocidade = 150f;

	// A apresentação pode pausar o jogador (ex.: um painel aberto)
	public bool Ativo { get; set; } = true;

	// Zoom da câmera que acompanha o jogador (definido pela área)
	public float ZoomCamera { get; set; } = 1f;

	// Região que a câmera pode mostrar (definida pela área; vazia = sem limites)
	public Rect2 LimitesCamera { get; set; }

	// O chão sob o jogador (definido pela área): escolhe o som do passo
	public Func<Vector2, string> Superficie { get; set; } = _ => "terra";

	// Luz que o jogador carrega nas áreas escuras (0 = apagada)
	public float Lanterna { get; set; }

	private const string Arte = "res://assets/arte/";
	private const int Largura = 32;
	private const int Altura = 36;
	private const int LadoArma = 36;
	private static readonly Vector2 Repouso = new Vector2(-16, -32);

	// Onde fica a mão e para onde aponta a arma (0 = leste, sentido horário,
	// de 45 em 45 graus) em cada quadro do ataque. A esquerda espelha a direita
	private static readonly (Vector2 Mao, int Orientacao)[] GolpeBaixo =
		{ (new Vector2(25, 12), 7), (new Vector2(19, 26), 2), (new Vector2(12, 26), 3) };
	private static readonly (Vector2 Mao, int Orientacao)[] GolpeCima =
		{ (new Vector2(25, 13), 7), (new Vector2(20, 10), 6), (new Vector2(9, 14), 5) };
	private static readonly (Vector2 Mao, int Orientacao)[] GolpeLado =
		{ (new Vector2(8, 12), 5), (new Vector2(26, 19), 0), (new Vector2(24, 26), 1) };

	private AnimatedSprite2D _sprite;
	private Sprite2D _arma;            // só aparece durante o golpe
	private int _folhaArma;            // primeiro quadro da arma em uso
	private PointLight2D _luz;
	private Tween _avanco;
	private double _tempoAcao;         // golpe ou dano em exibição
	private double _tempoPasso;        // até o próximo som de passo
	private Camera2D _camera;

	// Animação em uso (a direção do personagem é só apresentação)
	public string Animacao { get; private set; } = "idle_down";

	public override void _Ready()
	{
		// Colisão (círculo, nos pés)
		var forma = new CollisionShape2D { Shape = new CircleShape2D { Radius = 10f } };
		AddChild(forma);

		CriaVisual();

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
		AddChild(Efeitos.Sombra(9f, 3f, 2f));

		_sprite = new AnimatedSprite2D
		{
			SpriteFrames = CriaSpriteFrames(),
			Centered = false,
			Position = Repouso,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		};
		AddChild(_sprite);

		_arma = new Sprite2D
		{
			Texture = GD.Load<Texture2D>(Arte + "armas.png"),
			RegionEnabled = true,
			Centered = false,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Visible = false,
		};
		_sprite.AddChild(_arma);
		_sprite.FrameChanged += PosicionaArma;
		_sprite.Play(Animacao);

		_luz = Ambiente.Luz(this, new Vector2(0, -12), 150f, new Color(1f, 0.78f, 0.5f), Lanterna);
	}

	// Para onde o personagem está virado (pela animação em uso)
	public Vector2 Direcao => Animacao.EndsWith("up") ? Vector2.Up
		: Animacao.EndsWith("left") ? Vector2.Left
		: Animacao.EndsWith("right") ? Vector2.Right
		: Vector2.Down;

	private string Lado => Animacao.Substring(Animacao.IndexOf('_') + 1);

	// Reação visual ao dano (só apresentação): o corpo recua, tom vermelho e
	// tremor da câmera
	public void MostraDano()
	{
		Acao("ferido", 0.22);
		_sprite.Modulate = new Color(1f, 0.35f, 0.35f);
		CreateTween().TweenProperty(_sprite, "modulate", Colors.White, 0.3);
		var tremor = CreateTween();
		foreach (var deslocamento in new[] { new Vector2(3, -2), new Vector2(-3, 2), new Vector2(2, 1), Vector2.Zero })
			tremor.TweenProperty(_camera, "offset", deslocamento, 0.04);
	}

	// O golpe (só apresentação): o personagem se vira para o alvo, a arma em
	// uso descreve o arco e o corpo avança um pouco
	public void MostraAtaque(Vector2 direcao, int armaId)
	{
		Animacao = "idle_" + (Mathf.Abs(direcao.X) >= Mathf.Abs(direcao.Y)
			? direcao.X < 0 ? "left" : "right"
			: direcao.Y < 0 ? "up" : "down");
		_folhaArma = armaId == Mundo.ITEM_ID_PORRETE ? 8 : 0;
		Acao("ataque", 0.24);
		PosicionaArma();

		_avanco?.Kill();
		_sprite.Position = Repouso;
		_avanco = CreateTween();
		_avanco.TweenProperty(_sprite, "position", Repouso + (direcao * 4f).Round(), 0.05);
		_avanco.TweenProperty(_sprite, "position", Repouso, 0.1);
	}

	// Mostra um gesto (golpe, dano) por um instante; depois a animação de
	// andar ou de parado continua
	private void Acao(string gesto, double duracao)
	{
		_tempoAcao = duracao;
		Mostra(gesto + "_" + Lado);
		_arma.Visible = gesto == "ataque";
	}

	private void Mostra(string animacao)
	{
		_sprite.FlipH = animacao.EndsWith("left");
		_sprite.Stop();
		_sprite.Play(animacao.Replace("left", "right"));
	}

	// A arma acompanha a mão no quadro atual do golpe
	private void PosicionaArma()
	{
		if (!_arma.Visible)
			return;

		string lado = Lado;
		var golpe = lado == "up" ? GolpeCima : lado == "down" ? GolpeBaixo : GolpeLado;
		var (mao, orientacao) = golpe[Math.Min(_sprite.Frame, golpe.Length - 1)];
		bool espelho = lado == "left";
		if (espelho)
			mao.X = Largura - 1 - mao.X;
		_arma.FlipH = espelho;
		_arma.Position = mao - new Vector2(LadoArma, LadoArma) / 2f;
		_arma.RegionRect = new Rect2((_folhaArma + orientacao) * LadoArma, 0, LadoArma, LadoArma);
		_arma.ShowBehindParent = lado == "up"; // de costas, o corpo cobre a arma
	}

	// Os 14 quadros de cada folha: 4 parado, 6 andando, 3 golpe, 1 ferido
	private static SpriteFrames CriaSpriteFrames()
	{
		var frames = new SpriteFrames();
		foreach (var (lado, folha) in new[] { ("down", "heroi_frente"), ("up", "heroi_costas"), ("right", "heroi_lado") })
		{
			var textura = GD.Load<Texture2D>(Arte + folha + ".png");
			int quadro = 0;
			foreach (var (gesto, quadros, fps) in new[] { ("idle", 4, 3f), ("run", 6, 11f), ("ataque", 3, 14f), ("ferido", 1, 1f) })
			{
				string animacao = gesto + "_" + lado;
				frames.AddAnimation(animacao);
				frames.SetAnimationSpeed(animacao, fps);
				frames.SetAnimationLoopMode(animacao, gesto is "idle" or "run" ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
				for (int i = 0; i < quadros; i++, quadro++)
				{
					// Parado, respira devagar e pisca rápido (o último quadro)
					float duracao = gesto != "idle" ? 1f : i == quadros - 1 ? 0.4f : i % 2 == 0 ? 2.5f : 1f;
					frames.AddFrame(animacao, new AtlasTexture { Atlas = textura, Region = new Rect2(quadro * Largura, 0, Largura, Altura) }, duracao);
				}
			}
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
		AtualizaAnimacao(direcao, delta);
		_luz.Energy = Lanterna;

		// Passos: um som a cada 0,3 s enquanto anda de fato (não contra a parede)
		_tempoPasso -= delta;
		if (direcao == Vector2.Zero || GetRealVelocity().Length() < 20f)
			_tempoPasso = 0;
		else if (_tempoPasso <= 0)
		{
			_tempoPasso = 0.3;
			Som.Toca(this, "passo_" + Superficie(Position), -8f, 0.15f);
		}
	}

	// Escolhe a animação conforme a direção do movimento: na diagonal vale a
	// horizontal; parado mantém a última direção. Um golpe ou dano em
	// exibição termina antes
	private void AtualizaAnimacao(Vector2 direcao, double delta)
	{
		string alvo;
		if (direcao == Vector2.Zero)
			alvo = Animacao.Replace("run", "idle");
		else if (direcao.X != 0)
			alvo = direcao.X > 0 ? "run_right" : "run_left";
		else
			alvo = direcao.Y > 0 ? "run_down" : "run_up";

		bool emAcao = _tempoAcao > 0;
		if (emAcao)
		{
			_tempoAcao -= delta;
			if (_tempoAcao > 0)
				return; // vira-se para onde anda só depois do gesto
			_arma.Visible = false;
		}
		else if (alvo == Animacao)
			return;

		Animacao = alvo;
		Mostra(alvo);
	}
}
