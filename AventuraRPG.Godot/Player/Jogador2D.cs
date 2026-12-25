using System;
using Godot;
using Motor;

/* O jogador no mundo 2D: movimentação por WASD/setas (ações mover_* do
   Input Map), colisão com o cenário (paredes/limites) e a câmera que o
   acompanha. Toda a movimentação é apresentação (Godot); o estado do jogo
   (Local, HP, XP...) é do Motor.
   Visual: o Figurino monta quem ele é e o que veste numa folha só: parado,
   andando, atacando e ferido, em 4 direções (a esquerda é o espelho da direita).
   O desenho, com a arma na mão, é o Boneco. A origem do CharacterBody2D
   fica nos pés e o sprite é deslocado para casar com ela. */
public partial class Jogador2D : CharacterBody2D
{
	private const float Velocidade = 150f;

	// O corpo no chão; perto disso os inimigos comuns cedem espaço, mas pesam
	public const float RaioDoCorpo = 10f;
	public const float RaioDeContato = 22f;
	private const float PesoDoContato = 0.5f; // velocidade ao abrir caminho entre eles

	// ---- Esquiva ativa ----
	// Um rolamento curto que atravessa inimigos, mas não o cenário. Durante a
	// maior parte dele nada atinge o jogador; depois vem um instante lento e
	// vulnerável. A espera é maior que o intervalo de um Rato: não dá para viver
	// de esquiva, e andar continua sendo a defesa de todo golpe
	public const double DuracaoEsquiva = 0.26;
	public const double Intocabilidade = 0.22;
	public const double RecuperacaoEsquiva = 0.14;
	public const double EsperaEsquiva = 1.4; // do começo de uma ao da próxima
	public const float DistanciaEsquiva = 88f;
	private const double MemoriaDaEsquiva = 0.15; // a tecla um pouco antes da hora
	private double _esquiva;           // tempo desde o começo (só vale se Esquivando)
	private double _esperaEsquiva;
	private double _esquivaPedida;
	private Vector2 _direcaoEsquiva;
	private Sprite2D _rolando;
	private double _proximoVulto;
	private Line2D _base;
	private Tween _tremor;

	public bool Esquivando { get; private set; }
	// Nada o atinge agora: o Jogo pergunta antes de todo dano (o escudo, depois: Partida.Escudo)
	public bool Intocavel => Esquivando && _esquiva < Intocabilidade;
	// Não golpeia durante a esquiva nem na recuperação dela, nem avançando
	public bool PodeGolpear => !Esquivando && !Avancando;
	public float FracaoDaEspera => (float)(_esperaEsquiva / EsperaEsquiva);
	// Para onde o jogador quer ir agora (zero: parado)
	public Vector2 DirecaoPedida { get; private set; }

	public void PedeEsquiva() => _esquivaPedida = MemoriaDaEsquiva;

	// ---- Durante uma habilidade (Jogo.Habilidades) ----

	// Fração do passo normal: preparar um golpe pesado prende os pés
	public float Passo { get; set; } = 1f;
	// E puxar um arco também (Jogo.Arco)
	public float PassoDoArco { get; set; } = 1f;
	private double _avanca;
	private Vector2 _velocidadeDoAvanco;
	public bool Avancando => _avanca > 0;

	// Um avanço reto, através dos inimigos mas não do cenário. Não protege de nada
	public void Avanca(Vector2 direcao, float distancia, double duracao)
	{
		_avanca = duracao;
		_velocidadeDoAvanco = direcao * (distancia / (float)duracao);
		CollisionMask = Camadas.Barreiras;
	}

	// Em combate, a arma fica na mão entre um golpe e outro (0 = guardada)
	private int _armaEmPunho;
	public int ArmaEmPunho
	{
		get => _armaEmPunho;
		set
		{
			if (_armaEmPunho == value)
				return;
			_armaEmPunho = value;
			if (!Esquivando && _tempoAcao <= 0 && _tempoTroca <= 0 && _mira == null)
				_sprite.Empunha(value);
		}
	}

	// ---- Em guarda (Jogo.Escudo) ----

	// Para onde ele está virado, em oito direções (ou direto a um alvo): é a frente do escudo.
	// Animacao, com quatro, só o desenha
	public Vector2 Frente { get; private set; } = Vector2.Down;
	private double _soltando;
	private Escudo _escudo;
	public bool TemEscudo => _escudo != null;
	public bool EmGuarda { get; private set; }
	private float _passoDaGuarda = 1f;
	private Node2D _arco;
	private Line2D _borda;
	private Polygon2D _setor;
	private int _anguloDoArco;
	private Tween _clarao;

	// Soltar as duas teclas de uma diagonal nunca é no mesmo instante: a que sobra por um
	// momento não vira o escudo
	private void AtualizaFrente(double delta)
	{
		if (_mira is { } mira) // quem mira anda para um lado e olha para outro
		{
			Frente = mira;
			return;
		}
		bool sobra = DirecaoPedida != Vector2.Zero && DirecaoPedida.X * DirecaoPedida.Y == 0 && Mathf.Abs(Frente.X * Frente.Y) > 0.1f && Frente.Dot(DirecaoPedida) > 0.6f;
		_soltando = sobra ? _soltando + delta : 0;
		if (DirecaoPedida != Vector2.Zero && (!sobra || _soltando > 0.07))
			Frente = DirecaoPedida;
	}

	public void Encara(Vector2 rumo)
	{
		if (rumo != Vector2.Zero)
			Vira(rumo.Normalized());
	}

	// ---- Mirando (Jogo.Arco) ----

	private Vector2? _mira;
	private double _fimDaMira;   // depois do tiro, o gesto ainda se vê por um instante
	public bool Mirando => _mira != null && _fimDaMira <= 0;
	public bool ComCordaPuxada => _sprite.ArcoPuxado;

	// O corpo de frente para o tiro, o arco à frente dele, a corda puxada
	public void Mira(Vector2 rumo, int arcoId) => Aponta(rumo, arcoId, true, 0);

	// A corda se soltou
	public void MostraTiro(Vector2 rumo, int arcoId)
	{
		Aponta(rumo, arcoId, false, 0.18);
		_avanco?.Kill();
		_sprite.Position = Repouso - (rumo * 2f).Round();
		_avanco = CreateTween();
		_avanco.TweenProperty(_sprite, "position", Repouso, 0.12);
	}

	private void Aponta(Vector2 rumo, int arcoId, bool puxado, double fim)
	{
		_mira = Frente = rumo;
		_fimDaMira = fim;
		_tempoTroca = 0;
		if (_sprite.ArmaNaMao != arcoId)
			_sprite.Empunha(arcoId);
		_sprite.Aponta(rumo, puxado);
	}

	public void LargaMira()
	{
		if (_mira == null)
			return;
		_mira = null;
		_fimDaMira = 0;
		_sprite.Aponta(null, false);
		if (Esquivando || _tempoAcao > 0)
			return;
		_sprite.Empunha(_armaEmPunho);
		_sprite.Mostra(Animacao = "idle_" + LadoDe(Frente));
	}

	// Nulo: escudo baixo. folego: o da carga em uso (0 a 1), que o arco mostra ao acabar
	public void MostraGuarda(Escudo escudo, float folego)
	{
		bool erguido = escudo != null;
		_passoDaGuarda = (float)(escudo?.Passo ?? 1); // trocar de conjunto pode trocar de escudo sem o baixar
		if (erguido != EmGuarda)
		{
			EmGuarda = erguido;
			_sprite.SpeedScale = erguido ? 0.65f : 1f;
			_arco.Visible = erguido;
			if (erguido && _tempoAcao > 0) // o golpe acabou: a pose dele não esconde o escudo
				_tempoAcao = 0;
			_sprite.Embraca(_escudo?.ID ?? 0, erguido);
			if (!Esquivando && _tempoAcao <= 0)
				_sprite.Mostra(Animacao = Animacao[..(Animacao.IndexOf('_') + 1)] + LadoDe(Frente));
		}
		if (!erguido)
			return;
		if (_anguloDoArco != escudo.Angulo)
		{
			_anguloDoArco = escudo.Angulo;
			float meio = Mathf.DegToRad(escudo.Angulo) / 2f;
			var curva = new Vector2[17];
			for (int i = 0; i < curva.Length; i++)
				curva[i] = Vector2.FromAngle(Mathf.Lerp(-meio, meio, i / 16f)) * 27f;
			_borda.Points = curva;
			_setor.Polygon = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(curva, Vector2.Zero));
		}
		_arco.Rotation = Frente.Angle();
		_borda.DefaultColor = Efeitos.Escudo.Lerp(Estilo.Dano, 1f - folego);
	}

	// O golpe empurra um passo e o arco clareia; rompida, ele se parte
	public void SenteOBloqueio(Vector2 rumo, bool rompeu)
	{
		_avanco?.Kill();
		_sprite.Position = Repouso;
		_avanco = CreateTween();
		_avanco.TweenProperty(_sprite, "position", Repouso - (rumo * (rompeu ? 6f : 3f)).Round(), 0.04);
		_avanco.TweenProperty(_sprite, "position", Repouso, 0.12);
		_clarao?.Kill();
		_clarao = CreateTween();
		_arco.Modulate = new Color(2f, 2f, 2f);
		_clarao.TweenProperty(_arco, "modulate", Colors.White, 0.22);
		Treme(rompeu ? 1.5f : 0.35f);
	}

	private static string LadoDe(Vector2 direcao) => Mathf.Abs(direcao.X) >= Mathf.Abs(direcao.Y)
		? direcao.X < 0 ? "left" : "right"
		: direcao.Y < 0 ? "up" : "down";

	// O Brado: um anel verde nos pés enquanto se sofre menos dano
	public bool Firme { get => _firme.Visible; set => _firme.Visible = value; }
	private Line2D _firme;

	// Zoom da câmera que acompanha o jogador (definido pela área)
	public float ZoomCamera { get; set; } = 1f;

	// Região que a câmera pode mostrar (definida pela área; vazia = sem limites)
	public Rect2 LimitesCamera { get; set; }

	// O chão sob o jogador (definido pela área): escolhe o som do passo
	public Func<Vector2, string> Superficie { get; set; } = _ => "terra";

	// Luz que o jogador carrega nas áreas escuras (0 = apagada)
	public float Lanterna { get; set; }

	private static readonly Vector2 Repouso = new Vector2(-16, -32);

	private const double DuracaoTroca = 0.45; // a arma nova à vista

	private Figurino.Roupa _roupa = Figurino.De(Aparencia.Masculina);
	private Boneco _sprite;            // a arma aparece no golpe, na troca e em combate
	private double _tempoTroca;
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
		CollisionLayer = Camadas.Jogador;
		CollisionMask = Camadas.Barreiras | Camadas.InimigoGrande;
		MotionMode = MotionModeEnum.Floating;
		WallMinSlideAngle = 0f;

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

		// Em grupo, um anel de latão no chão diz onde ele está
		_base = new Line2D { Width = 1.5f, DefaultColor = new Color(Estilo.Latao, 0.85f), Closed = true, ZIndex = -1, Visible = false };
		for (int i = 0; i < 20; i++)
			_base.AddPoint(new Vector2(0, 2) + Vector2.FromAngle(Mathf.Tau * i / 20) * new Vector2(14f, 6f));
		AddChild(_base);
		_firme = new Line2D { Width = 2f, DefaultColor = new Color(Estilo.Cura, 0.8f), Closed = true, ZIndex = -1, Visible = false, Points = _base.Points, Scale = Vector2.One * 1.25f };
		AddChild(_firme);

		_arco = new Node2D { ZIndex = -1, Visible = false };
		_arco.AddChild(_setor = new Polygon2D { Color = new Color(Efeitos.Escudo, 0.16f) });
		_arco.AddChild(_borda = new Line2D { Width = 3f, DefaultColor = Efeitos.Escudo });
		AddChild(_arco);

		_sprite = new Boneco { Position = Repouso };
		_sprite.Veste(_roupa);
		_sprite.Embraca(_escudo?.ID ?? 0, false);
		AddChild(_sprite);
		_rolando = new Sprite2D
		{
			Texture = _roupa.Rolando,
			Hframes = 4,
			Position = new Vector2(0, -11),
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Visible = false,
		};
		AddChild(_rolando);

		_luz = Ambiente.Luz(this, new Vector2(0, -12), 150f, new Color(1f, 0.78f, 0.5f), Lanterna);
	}

	// Quem ele é e o que tem no corpo, conforme o Motor. O gesto em curso continua
	public void Veste(Jogador jogador)
	{
		if (_escudo != jogador.Escudo)
		{
			_escudo = jogador.Escudo;
			_sprite?.Embraca(_escudo?.ID ?? 0, EmGuarda && _escudo != null);
		}
		var roupa = Figurino.De(jogador);
		if (roupa == _roupa)
			return;
		_roupa = roupa;
		if (_sprite == null)
			return; // ainda fora da cena: _Ready a usa
		_sprite.Veste(roupa);
		_rolando.Texture = roupa.Rolando;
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
		Treme();
	}

	public void Treme(float forca = 1f)
	{
		_tremor?.Kill(); // golpes seguidos não somam tremores
		var tremor = _tremor = CreateTween();
		foreach (var deslocamento in new[] { new Vector2(3, -2), new Vector2(-3, 2), new Vector2(2, 1), Vector2.Zero })
			tremor.TweenProperty(_camera, "offset", deslocamento * forca * Preferencias.Tremor, 0.04);
	}

	// A derrota (só apresentação): o corpo tomba e a cor o deixa. A área já está
	// parada: quem anima é o Jogo
	public void Cai(Node animador)
	{
		_tremor?.Kill();
		_camera.Offset = Vector2.Zero;
		_mira = null;
		_sprite.Aponta(null, false);
		_sprite.Empunha(0);
		_rolando.Visible = false;
		_sprite.Visible = true;
		_sprite.Mostra("ferido_" + Lado);
		// Gira em torno dos pés, para trás
		_sprite.Position = Vector2.Zero;
		_sprite.Offset = Repouso;
		_sprite.Embraca(_escudo?.ID ?? 0, false);
		_arco.Visible = false;
		float lado = Animacao.EndsWith("left") ? 1f : -1f;
		var tween = animador.CreateTween().SetParallel();
		tween.TweenProperty(_sprite, "rotation", lado * Mathf.Pi / 2f, 0.45).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		tween.TweenProperty(_sprite, "modulate", new Color(0.55f, 0.5f, 0.6f), 0.7).From(new Color(1f, 0.35f, 0.35f));
	}

	// O golpe (só apresentação): o personagem se vira para o alvo, a arma em
	// uso descreve o arco e o corpo avança um pouco
	public void MostraAtaque(Vector2 direcao, int armaId)
	{
		Vira(direcao);
		Acao("ataque", 0.24);
		_sprite.Empunha(armaId);

		_avanco?.Kill();
		_sprite.Position = Repouso;
		_avanco = CreateTween();
		_avanco.TweenProperty(_sprite, "position", Repouso + (direcao * 4f).Round(), 0.05);
		_avanco.TweenProperty(_sprite, "position", Repouso, 0.1);
	}

	private void Vira(Vector2 direcao)
	{
		Frente = direcao;
		Animacao = "idle_" + LadoDe(direcao);
	}

	// Parado num quadro do golpe: a arma erguida (0) ou à frente do corpo (1)
	public void MostraPose(Vector2 direcao, int armaId, int quadro, double duracao)
	{
		Vira(direcao);
		Acao("ataque", duracao);
		_sprite.Pause();
		_sprite.Frame = quadro;
		_sprite.Empunha(armaId);
	}

	// O gesto perdeu a razão (a arma trocada no meio de um preparo): acaba já
	public void LargaPose()
	{
		if (Esquivando || _tempoAcao <= 0)
			return;
		_tempoAcao = 0;
		_sprite.Mostra(Animacao);
	}

	// A troca de conjunto (só apresentação): a arma nova aparece na mão por um
	// instante, sem interromper nada
	public void MostraTroca(int armaId)
	{
		LargaMira();
		if (Esquivando || _tempoAcao > 0)
			return;
		_tempoTroca = DuracaoTroca;
		_sprite.Empunha(armaId);
	}

	// Mostra um gesto (golpe, dano) por um instante; depois a animação de
	// andar ou de parado continua
	private void Acao(string gesto, double duracao)
	{
		_tempoAcao = duracao;
		_tempoTroca = 0;
		if (_mira == null)
			_sprite.Empunha(_armaEmPunho);
		_sprite.Mostra(gesto + "_" + Lado);
	}

	public override void _PhysicsProcess(double delta)
	{
		var direcao = Vector2.Zero;
		if (Input.IsActionPressed(Controles.Cima))
			direcao.Y -= 1f;
		if (Input.IsActionPressed(Controles.Baixo))
			direcao.Y += 1f;
		if (Input.IsActionPressed(Controles.Esquerda))
			direcao.X -= 1f;
		if (Input.IsActionPressed(Controles.Direita))
			direcao.X += 1f;

		DirecaoPedida = direcao.Normalized();
		if (_fimDaMira > 0 && (_fimDaMira -= delta) <= 0)
			LargaMira();
		AtualizaFrente(delta);

		_esperaEsquiva = Math.Max(0, _esperaEsquiva - delta);
		if (Avancando)
		{
			_avanca -= delta;
			Velocity = _velocidadeDoAvanco;
			MoveAndSlide();
			if (!Avancando)
				CollisionMask = Camadas.Barreiras | Camadas.InimigoGrande;
			return; // a esquiva pedida agora sai logo depois
		}
		_esquivaPedida -= delta;
		if (_esquivaPedida > 0 && _esperaEsquiva <= 0)
			ComecaEsquiva();
		if (Esquivando)
		{
			Esquiva(delta);
			_luz.Energy = Lanterna;
			return;
		}

		Velocity = DirecaoPedida * Velocidade * Passo * PassoDoArco * _passoDaGuarda * (Contido() ? PesoDoContato : 1f);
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

	// Os inimigos em volta (o Grupo da área os informa); parado no meio deles ou
	// saindo, nada pesa: só contra quem está no caminho
	public Func<System.Collections.Generic.IReadOnlyList<Inimigo2D>> Vizinhos { get; set; }

	private bool Contido()
	{
		if (DirecaoPedida == Vector2.Zero || Vizinhos == null)
			return false;
		foreach (var inimigo in Vizinhos())
		{
			var ate = inimigo.Position - Position;
			if (!inimigo.Especial && ate.LengthSquared() < RaioDeContato * RaioDeContato && ate.Normalized().Dot(DirecaoPedida) > 0.4f)
				return true;
		}
		return false;
	}

	// Para onde o jogador anda; parado, para trás, longe do que ele encara
	private void ComecaEsquiva()
	{
		LargaMira();
		Esquivando = true;
		_esquiva = 0;
		_esquivaPedida = 0;
		_esperaEsquiva = EsperaEsquiva;
		_direcaoEsquiva = DirecaoPedida != Vector2.Zero ? DirecaoPedida : -Direcao;
		CollisionMask = Camadas.Barreiras;
		_tempoAcao = _tempoTroca = 0;
		_sprite.Empunha(0);
		_sprite.Visible = false;
		_rolando.Visible = true;
		_proximoVulto = 0;
		Som.Toca(this, "esquiva", -8f, 0.08f);
		Efeitos.PoeiraDoChao(GetParent<Node2D>(), Position, -_direcaoEsquiva);
	}

	// Rápido no começo, mais lento no fim; o cenário o detém como a um passo
	private void Esquiva(double delta)
	{
		_esquiva += delta;
		float andamento = (float)(_esquiva / DuracaoEsquiva);
		if (andamento < 1f)
		{
			// Média 1: a distância total é DistanciaEsquiva
			float curva = 1.4f - 0.8f * andamento;
			Velocity = _direcaoEsquiva * (DistanciaEsquiva / (float)DuracaoEsquiva * curva);
			int volta = (int)(andamento * 5f) % 4;
			_rolando.Frame = _direcaoEsquiva.X < 0f ? 3 - volta : volta;
			_proximoVulto -= delta;
			if (_proximoVulto <= 0)
			{
				_proximoVulto = 0.05;
				Efeitos.Vulto(GetParent<Node2D>(), _rolando, Position);
			}
		}
		else
		{
			if (_rolando.Visible)
			{
				_rolando.Visible = false;
				_sprite.Visible = true;
				CollisionMask = Camadas.Barreiras | Camadas.InimigoGrande;
				Vira(_direcaoEsquiva);
				_sprite.Empunha(_armaEmPunho);
				_sprite.Mostra(Animacao);
			}
			Velocity = DirecaoPedida * Velocidade * 0.4f;
		}
		MoveAndSlide();
		if (_esquiva >= DuracaoEsquiva + RecuperacaoEsquiva)
			Esquivando = false;
	}

	public void DestacaBase(bool sim) => _base.Visible = sim;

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
		if (EmGuarda || _mira != null)
			alvo = alvo[..(alvo.IndexOf('_') + 1)] + LadoDe(Frente);

		bool emAcao = _tempoAcao > 0;
		if (emAcao)
		{
			_tempoAcao -= delta;
			if (_tempoAcao > 0)
				return; // vira-se para onde anda só depois do gesto
			if (_mira == null)
				_sprite.Empunha(_armaEmPunho);
		}
		else if (_tempoTroca > 0 && (_tempoTroca -= delta) <= 0)
			_sprite.Empunha(_armaEmPunho);
		if (!emAcao && alvo == Animacao)
			return;

		Animacao = alvo;
		_sprite.Mostra(alvo);
	}
}
