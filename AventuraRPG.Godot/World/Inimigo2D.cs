using System;
using System.Collections.Generic;
using System.Linq;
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
   apenas sinaliza (AtaqueSolicitado, DisparoSolicitado) que golpeou ou
   lançou algo; as regras de dano/morte/respawn são aplicadas pelo Motor.
   O que depende dos outros inimigos (papel, vez de atacar, espaço) vem do
   Grupo da área. */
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
    // Alcance do ataque (o mesmo do jogador no Jogo), salvo o de cada bicho
    // (Folhas). O ataque tem três tempos: aviso (parado, com um "!"), golpe e
    // recuperação. Só acerta quem ainda está no alcance no fim do aviso: é
    // assim que o jogador esquiva. O intervalo e o dano são do Motor.
    public const float DistanciaAtaque = 50f;
    // Entre perceber o jogador e poder dar o primeiro aviso
    private const double Reacao = 0.4;

    // O Jogo assina para aplicar as regras (Partida.AtaqueDoMonstro com o
    // Monstro deste inimigo); o inimigo não conhece dano, morte, ouro nem
    // respawn
    public event Action<Inimigo2D> AtaqueSolicitado;
    // Lançou um projétil, na direção dada (só quem ataca de longe)
    public event Action<Inimigo2D, Vector2> DisparoSolicitado;
    // Completou o socorro a um aliado (só o Acendedor)
    public event Action<Inimigo2D, Monstro> SocorroSolicitado;

    // ---- O que o Grupo lê e define a cada passo ----
    public float Distancia { get; set; } = float.MaxValue; // até o jogador
    public Vector2 Separacao { get; set; }                 // empurrão dos vizinhos
    public bool NaFrente { get; set; }                     // luta agora, ou ronda à espera
    public double Espera { get; set; }                     // há quanto tempo ronda
    public double Pronto { get; private set; }             // há quanto tempo quer golpear e não pode
    // Quem ataca de longe percebe de mais longe do que a distância que mantém
    public float AlcanceDaPercepcao => Desistiu ? 0f
        : Alerta || Provocado ? 700f
        : AtacaDeLonge ? Mathf.Max(Monstro.Encontro != null ? 200f : 260f, _grupo.Percepcao) : _grupo.Percepcao;
    public bool Alerta { get; set; }                       // o encontro dele acordou
    // Ferido de longe, ou perto de quem foi: por um tempo, vai atrás de quem atirou, esteja onde estiver
    public bool Provocado => _provocado > 0;
    private double _provocado;
    public void Provoca() => _provocado = 6;
    public bool Desistiu => _desistencia > 0;              // foi longe demais do seu lugar
    public bool Percebeu => _percebeu;
    public bool Avisando => _aviso > 0;
    public double FaltaDoAviso => _aviso;
    public bool Recuando => _recuo > 0;
    public bool AtacaDeLonge => _arte is { Tiro: true };
    public bool Especial => _arte is { Grande: true };
    public bool Cobre => _arte is { Cobre: true };
    public bool Morde => _arte is not ({ Area: > 0f } or { Linha: > 0f });
    public string FolhaDoProjetil => _arte is { Socorre: true } ? "faisca" : _arte is { Leque: > 1 } ? "onda" : "cuspe";
    public Vector2 Mira => _mira;
    public float AlcanceDoGolpe => _arte == null ? DistanciaAtaque : Mathf.Max(_arte.Alcance, Mathf.Max(_arte.Area, _arte.Investida));
    public bool Investe => _arte is { Investida: > 0f };
    public bool Tonto => _tonto > 0;
    // Sem defesa: parado depois do próprio golpe ou atordoado pelo do jogador
    public bool Aberto => Tonto || Monstro.EstaAtordoado;
    public bool Investindo => _investida > 0;
    // De onde o golpe vem, para quem o recebe: a investida, do lado de onde ele correu, mesmo
    // que já esteja em cima; o resto, de onde ele está
    public Vector2 RumoDoGolpe => Investe || Position.DistanceTo(_jogador.Position) < 4f ? -_mira : Position - _jogador.Position;
    // O Reflexo surge debaixo dos pés: não há lado para onde virar um escudo
    public bool Bloqueavel => _arte is not { Surge: true };
    // Um escudo no caminho acaba com a investida, salvo a de quem é grande demais
    public void Detem()
    {
        if (Investindo && !Especial)
            _investida = 0;
    }
    public bool EmLinha => _reta;                          // o aviso é de uma estocada: sai-se de lado
    public Vector2 CentroDoGolpe => _arte is { Surge: true } && Avisando ? _surto : Position;
    public bool Socorrendo => _socorro != null && Avisando;
    public bool Ferido => Monstro.VidaAtual < Monstro.VidaMaxima;
    public int Peso => _arte?.Peso ?? 1;
    public float Raio => _arte?.Raio ?? 11f;

    private const float ForcaDaSeparacao = 110f;

    private readonly Jogador2D _jogador;
    private readonly Grupo _grupo;
    private double _recuo;           // cedendo o lugar na frente
    private double _finta;           // ameaça de quem espera (negativo: até a próxima)
    private int _giro = 1;           // sentido em que ronda
    private Vector2 _empurrao;       // o golpe do jogador o desloca
    private double _contorno;        // desviando de um obstáculo
    private double _lembraLado;
    private float _ladoDoContorno = 1f;
    private Vector2 _tangente;
    private double _salto;           // salto em andamento (Sapo)
    private double _pausaSalto;
    private Vector2 _direcaoSalto;
    private Vector2 _mira = Vector2.Right;
    // Investida (Lobo): corre em linha reta para onde mirou e, depois, fica
    // tonto: é a hora de golpear
    private double _investida;
    private bool _feriuNaInvestida;
    private int _repete;             // investidas seguidas que ainda faltam
    private double _tonto;           // recuperação depois de um golpe pesado
    private bool _leque;             // este aviso é o do leque, e não o do golpe
    private bool _reta;              // este aviso é o de uma estocada (Vigia, Alferes)
    private Line2D _linhaVisivel;    // por onde ela vai passar
    private Vector2 _surto;          // onde o Reflexo vai reaparecer
    private Monstro _socorro;        // a quem o Acendedor acode
    private Line2D _fio;             // a luz entre os dois
    private Polygon2D _areaVisivel;  // onde a pancada vai cair
    private Node2D _semBloqueio;     // o aviso, a quem tem escudo, de que este não se segura
    private Node2D _raiosVisiveis;   // para onde sai o leque
    // Longe do jogador, num encontro
    private Vector2 _posto;
    private double _desistencia;
    private double _ocio;
    private double _foraDoPosto;
    private int _passeio;
    private double _olha;            // até conferir de novo se há passagem direta
    private bool _semPassagem;
    private float _relogio; // o balanço de quem voa
    private Line2D _alcanceVisivel;  // até onde o golpe chega, ou a mira
    private Label _rotulo;
    private float _alturaDoAlerta;
    private double _recarga = Reacao; // até poder avisar de novo
    private double _aviso;            // aviso em andamento (0 = nenhum)
    private bool _percebeu;
    private double _tempoBote;       // bote em exibição
    private Vector2 _posicaoVisual;  // posição de repouso do visual
    private Tween _movimento;
    private AnimatedSprite2D _olhos; // brilham no escuro (só a Aranha)
    private Arte _arte;
    private Polygon2D _sombra;
    private Node2D _estrelas;        // giram sobre quem está aberto

    private Node2D _visual;
    private Label _alerta;
    private ColorRect _barraFundo;
    private ColorRect _barraVida;

    public Inimigo2D(Monstro monstro, Jogador2D jogador, Grupo grupo)
    {
        Monstro = monstro;
        _jogador = jogador;
        _grupo = grupo;
        Folhas.TryGetValue(monstro.ID, out _arte);
        _repete = _arte?.Repete ?? 0;
    }

    // A ordem de chegada varia o jeito de rondar (e o torna reproduzível)
    public int Ordem
    {
        set
        {
            _giro = value % 2 == 0 ? 1 : -1;
            _finta = -1.2 - value % 5 * 0.7;
            _pausaSalto = 0.2 + value % 4 * 0.15;
        }
    }

    public override void _Ready()
    {
        // Colisão (círculo) — a mesma solução do jogador: via MoveAndSlide
        // o inimigo respeita as paredes da área
        var forma = new CollisionShape2D { Shape = new CircleShape2D { Radius = 10f } };
        AddChild(forma);
        // Entre si e com o jogador, o espaço é do Grupo (Separacao); só um corpo
        // grande bloqueia a passagem
        CollisionLayer = _arte is { Bloqueia: true } ? Camadas.InimigoGrande : Camadas.Inimigo;
        CollisionMask = _arte is { Foge: true } ? Camadas.Cenario : Camadas.Barreiras; // a Traça cruza a água
        _posto = Position;
        MotionMode = MotionModeEnum.Floating;
        WallMinSlideAngle = 0f;

        _sombra = Efeitos.Sombra(_arte?.Sombra ?? 11f, (_arte?.Sombra ?? 11f) * 0.32f, 6f);
        _sombra.Visible = _arte is not { Sombra: 0f }; // o Oco não tem
        AddChild(_sombra);
        float topo = -17f; // onde fica a barra de vida

        // Visual: arte original quando existe para este monstro (ver
        // ferramentas/arte); senão, o quadrado provisório
        if (_arte != null)
        {
            var corpo = Animado(_arte.Folha);
            // pés na base do círculo de colisão, em pixels inteiros
            int altura = corpo.SpriteFrames.GetFrameTexture("default", 0).GetHeight();
            corpo.Position = new Vector2(-_arte.Largura / 2, 7 - altura);
            topo = Mathf.Min(topo, 3 - altura);
            _visual = corpo;
            if (_arte.Olhos != null)
            {
                _olhos = Animado(_arte.Olhos);
                _olhos.Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
                corpo.AddChild(_olhos);
            }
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
        _posicaoVisual = _visual.Position;

        // Nome e barra de vida acima do corpo, em pixels do mundo (nítidos
        // com o zoom da câmera); o texto tem 16 px na tela em qualquer zoom
        float zoom = _jogador.ZoomCamera;
        _rotulo = Estilo.RotuloMundo(Monstro.Nome, Estilo.Pergaminho, zoom);
        _rotulo.Position = new Vector2(_rotulo.Position.X, topo - 1 - 24f / zoom);
        AddChild(_rotulo);

        // O aviso do ataque: acima do nome, visível no meio de um grupo
        _alerta = Estilo.RotuloMundo("!", Estilo.Dano, zoom, 32);
        _alerta.Position = new Vector2(_alerta.Position.X, _rotulo.Position.Y - 34f / zoom);
        _alturaDoAlerta = _alerta.Position.Y;
        _alerta.ZIndex = 9;
        _alerta.Visible = false;
        AddChild(_alerta);

        // No chão: o arco que o golpe alcança, do lado do jogador, ou a mira
        float investida = _arte?.Investida ?? 0f;
        _alcanceVisivel = new Line2D { Width = investida > 0 ? 20f : AtacaDeLonge ? 3f : 2f, DefaultColor = Estilo.Dano, ZIndex = -1, Visible = false };
        if (investida > 0)
        {
            // A faixa inteira por onde ele vai passar, que se apaga no fim
            _alcanceVisivel.Points = new[] { new Vector2(12, 0), new Vector2(investida * 0.6f, 0), new Vector2(investida, 0) };
            _alcanceVisivel.Gradient = new Gradient { Offsets = new[] { 0f, 0.7f, 1f }, Colors = new[] { new Color(Estilo.Dano, 0.55f), new Color(Estilo.Dano, 0.45f), new Color(Estilo.Dano, 0.1f) } };
        }
        else if (_arte is { Leque: > 1, Tiro: true })
        {
            // As três ondas do Eco, num traço só: vai e volta pela origem
            _alcanceVisivel.Points = AngulosDoLeque().SelectMany(a => new[] { Vector2.FromAngle(a) * 16f, Vector2.FromAngle(a) * 74f, Vector2.FromAngle(a) * 16f }).ToArray();
        }
        else if (AtacaDeLonge)
            _alcanceVisivel.Points = new[] { new Vector2(16, 0), new Vector2(74, 0) };
        else
            for (int i = -6; i <= 6; i++)
                _alcanceVisivel.AddPoint(Vector2.FromAngle(i * 0.09f) * (_arte?.Alcance ?? DistanciaAtaque));
        AddChild(_alcanceVisivel);
        if (_arte is { Area: > 0f })
        {
            var circulo = Enumerable.Range(0, 40).Select(i => Vector2.FromAngle(Mathf.Tau * i / 40) * _arte.Area).ToArray();
            _alcanceVisivel.Points = circulo;
            _alcanceVisivel.Closed = true;
            _areaVisivel = new Polygon2D { Polygon = circulo, Color = new Color(Estilo.Dano, 0.28f), ZIndex = -1, Visible = false };
            AddChild(_areaVisivel);
            if (_arte is { Leque: > 1, Cobre: false })
            {
                _raiosVisiveis = new Node2D { ZIndex = -1, Visible = false };
                foreach (float angulo in AngulosDoLeque())
                    _raiosVisiveis.AddChild(new Line2D { Width = 3f, DefaultColor = Estilo.Dano, Points = new[] { Vector2.FromAngle(angulo) * 26f, Vector2.FromAngle(angulo) * 96f } });
                AddChild(_raiosVisiveis);
            }
        }

        if (_arte is { Linha: > 0f })
        {
            _linhaVisivel = new Line2D
            {
                Width = _arte.Linha, DefaultColor = Estilo.Dano, ZIndex = -1, Visible = false,
                Points = new[] { new Vector2(12, 0), new Vector2(_arte.Alcance * 0.7f, 0), new Vector2(_arte.Alcance, 0) },
                Gradient = new Gradient { Offsets = new[] { 0f, 0.8f, 1f }, Colors = new[] { new Color(Estilo.Dano, 0.55f), new Color(Estilo.Dano, 0.5f), new Color(Estilo.Dano, 0.25f) } },
            };
            AddChild(_linhaVisivel);
        }
        if (!Bloqueavel)
            AddChild(_semBloqueio = Efeitos.SemBloqueio());
        if (_arte is { Socorre: true })
            AddChild(_fio = new Line2D { Width = 2f, DefaultColor = new Color("ffd97a"), ZIndex = 7, Visible = false, Points = new Vector2[2] });

        _barraFundo = new ColorRect
        {
            Position = new Vector2(-13, topo),
            Size = new Vector2(26, 4),
            Color = new Color("1a1010"),
        };
        AddChild(_barraFundo);

        _barraVida = new ColorRect
        {
            Position = new Vector2(-12, topo + 1),
            Color = Estilo.Vida,
        };
        AddChild(_barraVida);

        _estrelas = new Node2D { Position = new Vector2(0, topo + 9), Visible = false, ZIndex = 8 };
        for (int i = 0; i < 3; i++)
            _estrelas.AddChild(new Polygon2D { Color = Estilo.Latao, Polygon = new[] { new Vector2(0, -2.5f), new Vector2(2.5f, 0), new Vector2(0, 2.5f), new Vector2(-2.5f, 0) } });
        AddChild(_estrelas);

        AtualizarHp();
    }

    private void GiraEstrelas()
    {
        _estrelas.Visible = Aberto;
        if (!Aberto)
            return;
        _estrelas.Modulate = new Color(1f, 1f, 1f, Monstro.EstaAtordoado ? 1f : 0.55f);
        for (int i = 0; i < 3; i++)
        {
            float angulo = Time.GetTicksMsec() * 0.006f + i * Mathf.Tau / 3f;
            _estrelas.GetChild<Node2D>(i).Position = new Vector2(Mathf.Cos(angulo) * Raio, Mathf.Sin(angulo) * 3.5f);
        }
    }

    // Atordoado (o Motor diz até quando): larga o que fazia e só o empurrão o move
    private void FicaAtordoado(double delta)
    {
        if (Avisando)
            EncerraAviso();
        _investida = _salto = _tempoBote = 0;
        _tonto -= delta; // as duas aberturas correm juntas, e não uma depois da outra
        _repete = _arte?.Repete ?? 0;
        _recarga = Math.Max(_recarga, Reacao);
        Pronto = 0;
        Velocity = _empurrao;
        _empurrao = _empurrao.MoveToward(Vector2.Zero, 900f * (float)delta);
        if (Velocity != Vector2.Zero)
            MoveAndSlide();
        Velocity = Vector2.Zero;
        if (_visual is AnimatedSprite2D corpo)
            Anima(corpo, delta);
    }

    // Arte original por monstro (gerada por ferramentas/gerar-arte.ps1): folha
    // com os quadros lado a lado. Os de andar vêm primeiro; se Gestos, depois
    // deles há o aviso, o bote e o corpo caído. Recuo: quanto o desenho fica
    // atrás do ponto de colisão, para um corpo grande não cobrir o jogador.
    // Passo, Alcance e Aviso são o jeito de lutar de cada um; Raio e Peso, o
    // espaço e a parte da onda que ocupa (Grupo). Tiro: luta de longe, aos
    // saltos (ou Flutua), e lança projéteis, em Leque se mais de um. Investida:
    // corre essa distância em linha reta, Repete vezes a mais. Area: a pancada
    // pega em volta toda, até esse raio. Tonto: quanto fica parado depois.
    // Grande: não é empurrado e mostra sempre o nome; Bloqueia: nem se atravessa.
    // Vagueia: longe do jogador, anda em volta do seu lugar.
    // Linha: a largura de uma estocada que vai reta até o Alcance; com Area também, a
    // estocada é para quem está longe. Surge: some e reaparece onde o jogador estava.
    // Foge: morde e recua, voando. Socorre: antes de atirar, acode um aliado ferido.
    // Cobre: o que lança não voa, cai onde o jogador está (Campanula2D); em Leque, também em volta
    private record Arte(string Folha, int Largura, string Voz, float Sombra = 11f, int Andar = 0, bool Gestos = false, string Olhos = null, int Recuo = 0,
        float Passo = Velocidade, float Alcance = DistanciaAtaque, double Aviso = 0.35, float Raio = 11f, int Peso = 1, bool Tiro = false,
        bool Grande = false, bool Bloqueia = false, float Investida = 0f, int Repete = 0, float Area = 0f, int Leque = 1, bool Flutua = false, double Tonto = 0, bool Vagueia = true,
        float Linha = 0f, bool Surge = false, bool Foge = false, bool Socorre = false, bool Cobre = false);

    private static readonly Dictionary<int, Arte> Folhas = new()
    {
        [Mundo.MONSTRO_ID_RATO] = new("rato", 24, "guincho", Passo: 90f, Aviso: 0.45),
        [Mundo.MONSTRO_ID_COBRA] = new("cobra", 32, "silvo", Passo: 65f, Alcance: 72f, Aviso: 0.65, Raio: 13f),
        [Mundo.MONSTRO_ID_ARANHA_GIGANTE] = new("aranha", 72, "chiado", 27f, 4, true, "aranha_olhos", 13, Passo: 75f, Alcance: 66f, Aviso: 0.7, Raio: 24f, Peso: 3, Grande: true, Bloqueia: true),
        [Mundo.MONSTRO_ID_SAPO_CUSPIDOR] = new("sapo", 30, "coaxo", 13f, 2, true, Passo: 200f, Alcance: 230f, Aviso: 0.8, Raio: 15f, Tiro: true),
        [Mundo.MONSTRO_ID_LOBO] = new("lobo", 48, "rosnado", 15f, 4, true, Passo: 118f, Alcance: 128f, Aviso: 0.6, Raio: 15f, Investida: 165f, Tonto: 0.9),
        [Mundo.MONSTRO_ID_LOBA_BRANCA] = new("loba", 62, "uivo", 20f, 4, true, Passo: 125f, Alcance: 150f, Aviso: 0.65, Raio: 19f, Peso: 3, Grande: true, Investida: 200f, Repete: 1, Tonto: 1.3),
        [Mundo.MONSTRO_ID_OCO] = new("oco", 40, "arrasto", 0f, 4, true, Passo: 46f, Alcance: 46f, Aviso: 0.85, Raio: 14f, Peso: 2, Area: 60f, Tonto: 1.1, Vagueia: false),
        [Mundo.MONSTRO_ID_ECO] = new("eco", 30, "sussurro", 7f, 2, true, Passo: 105f, Alcance: 220f, Aviso: 0.85, Raio: 14f, Tiro: true, Leque: 3, Flutua: true),
        [Mundo.MONSTRO_ID_SINEIRA] = new("sineira", 76, "sussurro", 22f, 4, true, Passo: 60f, Alcance: 70f, Aviso: 1.0, Raio: 24f, Peso: 3, Grande: true, Bloqueia: true, Area: 94f, Leque: 10, Tonto: 1.4, Vagueia: false),
        [Mundo.MONSTRO_ID_TRACA] = new("traca", 32, "asas", 7f, 4, true, Passo: 128f, Alcance: 44f, Aviso: 0.42, Raio: 10f, Flutua: true, Foge: true),
        [Mundo.MONSTRO_ID_VIGIA] = new("vigia", 82, "armadura", 13f, 4, true, Passo: 58f, Alcance: 118f, Aviso: 0.75, Raio: 15f, Peso: 2, Linha: 24f, Tonto: 0.9, Vagueia: false),
        [Mundo.MONSTRO_ID_REFLEXO] = new("reflexo", 40, "vidro", 9f, 4, true, Passo: 96f, Alcance: 230f, Aviso: 1.0, Raio: 12f, Area: 42f, Surge: true, Tonto: 1.2),
        [Mundo.MONSTRO_ID_ACENDEDOR] = new("acendedor", 40, "luz", 8f, 4, true, Passo: 92f, Alcance: 230f, Aviso: 1.0, Raio: 13f, Tiro: true, Flutua: true, Socorre: true),
        [Mundo.MONSTRO_ID_APAGADOR] = new("apagador", 64, "arrasto", 10f, 4, true, Passo: 88f, Alcance: 220f, Aviso: 0.8, Raio: 14f, Tiro: true, Flutua: true, Cobre: true),
        [Mundo.MONSTRO_ID_MESTRE_DA_RONDA] = new("mestre_ronda", 112, "arrasto", 21f, 4, true, Passo: 62f, Alcance: 80f, Aviso: 0.95, Raio: 24f, Peso: 3, Grande: true, Bloqueia: true, Area: 92f, Leque: 4, Tonto: 1.4, Vagueia: false, Cobre: true),
        [Mundo.MONSTRO_ID_ALFERES] = new("alferes", 132, "armadura", 23f, 4, true, Passo: 64f, Alcance: 190f, Aviso: 0.9, Raio: 24f, Peso: 3, Grande: true, Bloqueia: true, Area: 88f, Linha: 38f, Tonto: 1.3, Vagueia: false),
    };

    // Onde o número do dano aparece: num corpo grande, sobre ele, para não
    // cobrir o nome e a barra de vida
    public Vector2 PontoDano => Position + (Especial ? new Vector2(_sombra.Position.X, AlturaDoCorpo - 34f) : Vector2.Zero);

    private float AlturaDoCorpo => -_posicaoVisual.Y * 0.5f;

    // Os ângulos do leque: três à frente (Eco) ou em volta toda (Sineira)
    private IEnumerable<float> AngulosDoLeque() => Enumerable.Range(0, _arte.Leque)
        .Select(i => _arte.Tiro ? (i - (_arte.Leque - 1) / 2f) * 0.42f : Mathf.Tau * i / _arte.Leque);

    private AnimatedSprite2D Animado(string folha)
    {
        var textura = Recursos.Carrega<Texture2D>("res://assets/arte/" + folha + ".png");
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", 8f);
        int total = textura.GetWidth() / _arte.Largura;
        for (int i = 0; i < total; i++)
        {
            string animacao = "default";
            if (_arte.Gestos && i >= _arte.Andar)
            {
                animacao = new[] { "aviso", "bote", "caida" }[i - _arte.Andar];
                quadros.AddAnimation(animacao);
            }
            quadros.AddFrame(animacao, new AtlasTexture { Atlas = textura, Region = new Rect2(i * _arte.Largura, 0, _arte.Largura, textura.GetHeight()) });
        }
        return new AnimatedSprite2D { SpriteFrames = quadros, Centered = false, TextureFilter = TextureFilterEnum.Nearest };
    }

    // Reação a um golpe que acertou: clarão, tremor e um passo para trás. Quem
    // ataca de longe perde o tiro que preparava: chegar perto compensa. Uma flecha comum
    // (corta: falso) não o faz perder, mas todos em volta acodem
    public void MostraGolpe(Vector2 direcao, float forca, bool corta = true, bool deLonge = false)
    {
        _grupo.Golpeou(this, deLonge);
        if (Monstro.Encontro != null)
            Alerta = true;
        if (Desistiu) // perseguido na volta: luta ali mesmo
        {
            _desistencia = 0;
            _posto = Position;
        }
        if (!Especial && !Investindo)
            _empurrao = direcao * forca;
        if (AtacaDeLonge && Avisando && corta)
        {
            EncerraAviso();
            _recarga = 1.2;
            Efeitos.Texto(GetParent<Node2D>(), Position, _arte.Socorre ? "apagou" : _arte.Cobre ? "largou" : _arte.Flutua ? "calou-se" : "engasgou", Estilo.Pergaminho, _jogador.ZoomCamera);
        }
        _visual.Modulate = Preferencias.MenosClaroes ? new Color(1.5f, 1.3f, 1.3f) : new Color(4f, 4f, 4f);
        CreateTween().TweenProperty(_visual, "modulate", Colors.White, 0.2);
        Desloca(new Vector2(3, 0), 0.05, 0.08);
    }

    // O corpo sai do repouso e volta (golpe recebido, bote)
    private void Desloca(Vector2 desvio, double ida, double volta)
    {
        _movimento?.Kill();
        _visual.Position = _posicaoVisual;
        _movimento = CreateTween();
        _movimento.TweenProperty(_visual, "position", _posicaoVisual + desvio.Round(), ida);
        _movimento.TweenProperty(_visual, "position", _posicaoVisual, volta);
    }

    // Investida contra o jogador, no momento do ataque (só apresentação)
    private void MostraBote()
    {
        _tempoBote = 0.2;
        // Quem alcança de longe avança mais
        float avanco = Mathf.Clamp(Position.DistanceTo(_jogador.Position) - DistanciaParada, 8f, 34f);
        Desloca((_jogador.Position - Position).Normalized() * avanco, 0.06, 0.14);
        Som.Toca(_jogador, "bote", -10f, 0.1f);
    }

    // O corpo que fica no chão por um tempo depois da derrota (o inimigo em
    // si é liberado logo, pela área)
    public void MostraQueda()
    {
        if (_visual is not AnimatedSprite2D corpo || !corpo.SpriteFrames.HasAnimation("caida"))
            return;

        var caida = new Sprite2D
        {
            Texture = corpo.SpriteFrames.GetFrameTexture("caida", 0),
            Centered = false,
            FlipH = corpo.FlipH,
            Position = Position,
            Offset = _posicaoVisual + corpo.Offset,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        GetParent().AddChild(caida);
        var tween = caida.CreateTween();
        tween.TweenProperty(caida, "position:y", caida.Position.Y - 8f, 0.1).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(caida, "position:y", caida.Position.Y, 0.14).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(caida, "modulate:a", 0f, 1.5).SetDelay(4.0);
        tween.TweenCallback(Callable.From(caida.QueueFree));
    }

    // Percebeu o jogador (só apresentação): a voz do bicho, uma vez a cada
    // aproximação, e os olhos que se acendem
    private void Percebe(bool percebe)
    {
        if (percebe && !_percebeu && _arte != null)
            Som.Toca(_jogador, _arte.Voz, -8f, 0.1f);
        _percebeu = percebe;
    }

    // Nome e barra de vida (o Grupo decide de quem)
    public void MostraInfo(bool nome, bool barra)
    {
        _rotulo.Visible = nome;
        _alerta.Position = new Vector2(_alerta.Position.X, _alturaDoAlerta + (nome ? 0f : 11f)); // sem o nome, desce
        _barraFundo.Visible = _barraVida.Visible = barra;
    }

    private string _gesto = "default"; // a animação em uso

    private void Anima(AnimatedSprite2D corpo, double delta)
    {
        // Virado para o jogador enquanto o percebe, mesmo parado
        float lado = _jogador.Position.X - Position.X;
        if (Investindo || Tonto)
            lado = _mira.X;
        else if (!_percebeu)
            lado = Velocity.X;
        if (Mathf.Abs(lado) > (_percebeu ? 2f : 0.5f))
            corpo.FlipH = lado < 0f;
        corpo.Offset = new Vector2(corpo.FlipH ? _arte.Recuo : -_arte.Recuo, 0f);
        _sombra.Position = new Vector2(corpo.Offset.X, _sombra.Position.Y);

        _tempoBote -= delta;
        string gesto = _arte is not { Gestos: true } ? "default"
            : _tempoBote > 0 ? "bote"
            : _aviso > 0 ? "aviso"
            : Tonto ? _arte.Area > 0 || _arte.Linha > 0 ? "bote" : "aviso"
            : "default";
        if (_gesto != gesto) // perguntar ao Godot qual é criaria um objeto por inimigo, por passo
        {
            _gesto = gesto;
            corpo.Animation = gesto;
            if (_olhos != null)
                _olhos.Animation = gesto;
        }

        if (AtacaDeLonge)
        {
            // O Eco paira; o Sapo salta: um quadro só, num arco, e a sombra no chão
            if (_arte.Flutua)
            {
                if (!corpo.IsPlaying())
                    corpo.Play();
                corpo.SpeedScale = 0.35f;
                corpo.Offset = new Vector2(0f, -5f + Mathf.Round(2.5f * Mathf.Sin(Time.GetTicksMsec() * 0.003f + _posto.X)));
                return;
            }
            if (gesto == "default")
                corpo.Frame = _salto > 0 ? 1 : 0;
            corpo.Offset = new Vector2(0f, -Mathf.Round(12f * Mathf.Sin(Mathf.Pi * (float)Math.Clamp(_salto / DuracaoSalto, 0, 1))));
            return;
        }

        // As asas não param
        if (_arte is { Flutua: true })
        {
            corpo.Offset -= new Vector2(0f, 9f - Mathf.Round(3f * Mathf.Sin(_relogio * 7f + _posto.X)));
            corpo.SpeedScale = _percebeu ? 1.8f : 1f;
            corpo.Play();
            return;
        }

        // Parado, fica no 1º quadro
        if (Velocity == Vector2.Zero)
            corpo.Stop();
        else if (!corpo.IsPlaying())
            corpo.Play();

        if (_olhos != null)
        {
            _olhos.Frame = corpo.Frame;
            _olhos.FlipH = corpo.FlipH;
            _olhos.Offset = corpo.Offset;
            float brilho = Mathf.MoveToward(_olhos.Modulate.A, _percebeu ? 1f : 0.35f, (float)delta * 3f);
            _olhos.Modulate = new Color(1f, 1f, 1f, brilho);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var ate = _jogador.Position - Position;
        Distancia = ate.Length();
        _desistencia -= delta;
        _provocado -= delta;
        _relogio += (float)delta;
        if (Alerta && Position.DistanceTo(_posto) > DistanciaDoPosto)
            _desistencia = 4;
        Percebe(Distancia <= AlcanceDaPercepcao);
        GiraEstrelas();
        if (Monstro.EstaAtordoado)
        {
            FicaAtordoado(delta);
            return;
        }
        if (Investindo)
        {
            Corre(delta);
            return;
        }

        var desejo = Avisando || Tonto ? Vector2.Zero
            : !_percebeu ? Ocioso(delta)
            : AtacaDeLonge ? Salta(ate, delta)
            : Persegue(Rumo(ate, delta), delta);
        // Com o caminho em mãos, a borda do obstáculo não precisa ser tateada
        var velocidade = (_semPassagem && _percebeu ? desejo : Contorna(desejo, delta)) + _empurrao;
        _empurrao = _empurrao.MoveToward(Vector2.Zero, 900f * (float)delta);
        // Quase parado é parado: sem tremer no lugar
        if (_percebeu && Separacao.Length() > 0.06f && _salto <= 0)
            velocidade += Separacao * ForcaDaSeparacao;
        Velocity = velocidade;
        if (velocidade != Vector2.Zero)
        {
            MoveAndSlide();
            NotaObstaculo(desejo, ate);
        }

        if (_visual is AnimatedSprite2D corpo)
            Anima(corpo, delta);

        if (AtacaDeLonge)
            Dispara(_jogador.Position - Position, delta);
        else
            Ataca(Distancia, delta);
    }

    // ---- Corpo a corpo ----

    // Na frente, vai até o jogador e para a DistanciaParada. À espera de vaga,
    // ronda num anel em volta dele, e de vez em quando ameaça entrar
    private Vector2 Persegue(Vector2 direcao, double delta)
    {
        float passo = _arte?.Passo ?? Velocidade;
        _recuo -= delta;
        // O Lobo cerca a presa e só então investe
        if (_arte is { Investida: > 0f } or { Surge: true } && !_semPassagem)
        {
            float sobra = Distancia - DistanciaDoCerco;
            var lado = direcao.Orthogonal() * _giro;
            return (sobra > 20f ? direcao + lado * 0.35f : sobra < -20f ? lado * 0.6f - direcao : lado * 0.7f) * passo;
        }
        // A Traça vem em ziguezague
        if (_arte is { Foge: true })
            direcao = (direcao + direcao.Orthogonal() * (0.7f * Mathf.Sin(_relogio * 6f + _posto.X))).Normalized();
        if (NaFrente && !Recuando)
            return Distancia < (_arte is { Linha: > 0f } && !_semPassagem ? _arte.Alcance * 0.55f : DistanciaParada) ? Vector2.Zero : direcao * passo;

        _finta -= delta;
        if (_finta < -3.2)
        {
            _finta = 0.35;
            _giro = -_giro;
        }
        if (_finta > 0 && !Recuando)
            return direcao * passo;
        float folga = Distancia - Grupo.AnelDaEspera;
        if (folga > 12f)
            return direcao * passo;
        if (folga < -12f)
            return direcao * -passo * 0.8f;
        return direcao.Orthogonal() * (_giro * passo * 0.55f);
    }

    // Aviso, golpe e recuperação. No golpe, o inimigo sinaliza que acertou (o
    // Jogo pergunta ao Motor) ou, se o jogador saiu do alcance, erra
    private void Ataca(float distancia, double delta)
    {
        float alcance = _arte?.Alcance ?? DistanciaAtaque;
        double duracaoAviso = _arte?.Aviso ?? 0.35;

        if (Avisando)
        {
            _aviso -= delta;
            if (_aviso > (!_reta ? TravaDaInvestida : Especial ? TravaDoAlferes : TravaDaEstocada))
                _mira = (_jogador.Position - Position).Normalized();
            if (_arte is { Surge: true } && _aviso > TravaDoSurto)
                _surto = _jogador.Position;
            if (_aviso > 0)
            {
                MostraAlcance(_reta || _arte is { Investida: > 0f } ? _mira.Angle() : (_jogador.Position - Position).Angle(), 1f - (float)(_aviso / duracaoAviso));
                return;
            }

            EncerraAviso();
            _recarga = Monstro.IntervaloAtaque - duracaoAviso;
            if (_arte is { Investida: > 0f })
            {
                _investida = _arte.Investida / VelocidadeDaInvestida;
                _feriuNaInvestida = false;
                _tempoBote = _investida;
                Som.Toca(_jogador, "bote", -8f, 0.1f);
                return;
            }
            if (_reta)
            {
                Estoca();
                return;
            }
            if (_arte is { Area: > 0f })
            {
                if (_arte.Surge)
                {
                    Efeitos.Anel(GetParent<Node2D>(), Position, 18f, 0.3, new Color("b9e2e6"), 2f);
                    Position = _surto;
                }
                Pancada();
                return;
            }
            if (_arte is { Foge: true })
                _recuo = 1.1;
            else if (_grupo.HaEspera)
                _recuo = 0.8; // outro toma o lugar
            MostraBote();
            if (distancia <= alcance)
                AtaqueSolicitado?.Invoke(this);
            else
                Efeitos.Esquivou(GetParent<Node2D>(), _jogador.Position, _jogador.ZoomCamera);
            return;
        }

        // Fugir da percepção recomeça o encontro
        _tonto -= delta;
        _recarga = distancia > AlcanceDaPercepcao ? Reacao : _recarga - delta;
        _leque = _arte is { Area: > 0f, Leque: > 1 } && distancia > _arte.Area + 30f;
        _reta = _arte is { Linha: > 0f } && (_arte.Area == 0f || distancia > _arte.Area * 0.9f);
        // A estocada começa um pouco antes do seu limite: um passo atrás não a evita
        bool pronto = _recarga <= 0 && !Tonto && (_leque ? distancia < 280f : distancia <= (_reta ? alcance * 0.85f : alcance))
            && (_arte is not ({ Investida: > 0f } or { Surge: true }) && !_leque && !_reta || Livre(_jogador.Position - Position));
        Pronto = pronto ? Pronto + delta : 0;
        if (pronto && _grupo.PodeAvisar(this))
        {
            Pronto = 0;
            ComecaAviso(duracaoAviso);
            if (_arte is not { Gestos: true }) // sem gesto próprio, recua para o bote
                Desloca((Position - _jogador.Position).Normalized() * 4f, duracaoAviso * 0.6, duracaoAviso * 0.4);
        }
    }

    // ---- Investida e pancada ----

    private const float DistanciaDoCerco = 98f;
    private const float VelocidadeDaInvestida = 440f;
    private const double TravaDaEstocada = 0.24, TravaDoAlferes = 0.22;
    private const double TravaDaInvestida = 0.18; // o fim do aviso, com a mira já parada

    // Em linha reta, através de tudo que não seja cenário. Contra uma parede,
    // fica tonto por mais tempo: vale atraí-lo
    private void Corre(double delta)
    {
        _investida -= delta;
        var de = Position;
        Velocity = _mira * VelocidadeDaInvestida;
        MoveAndSlide();
        if (_visual is AnimatedSprite2D corpo)
            Anima(corpo, delta);
        var perto = Geometry2D.GetClosestPointToSegment(_jogador.Position, de, Position);
        if (!_feriuNaInvestida && perto.DistanceTo(_jogador.Position) < 20f)
        {
            _feriuNaInvestida = true;
            AtaqueSolicitado?.Invoke(this);
        }
        bool bateu = GetSlideCollisionCount() > 0 && GetSlideCollision(0).GetNormal().Dot(_mira) < -0.5f;
        if (_investida > 0 && !bateu)
            return;

        _investida = 0;
        Velocity = Vector2.Zero;
        _tonto = _arte.Tonto + (bateu ? 0.9 : 0);
        if (bateu)
        {
            _repete = 0;
            Som.Toca(_jogador, "pancada", -12f, 0.1f);
            Efeitos.Texto(GetParent<Node2D>(), Position, "tonto", Estilo.Pergaminho, _jogador.ZoomCamera);
        }
        else if (_repete > 0) // a Loba emenda outra
        {
            _repete--;
            _tonto = 0;
            ComecaAviso(_arte.Aviso * 0.7);
            return;
        }
        _repete = _arte.Repete;
        _giro = -_giro;
    }

    private const double TravaDoSurto = 0.6; // o Reflexo já escolheu onde

    // O pique, reto: fere quem está na linha. O Alferes, já ferido, emenda outra
    private void Estoca()
    {
        _tempoBote = 0.3;
        var area = GetParent<Node2D>();
        var fim = Position + _mira * _arte.Alcance;
        Desloca(_mira * 12f, 0.06, 0.24);
        Efeitos.Risco(area, Position + _mira * 18f, fim, _arte.Linha * 0.5f, new Color("e8f0ee"));
        Som.Toca(_jogador, "estocada", Especial ? -3f : -8f, 0.06f);
        float distancia = Geometry2D.GetClosestPointToSegment(_jogador.Position, Position, fim).DistanceTo(_jogador.Position);
        if (distancia <= _arte.Linha * 0.5f + 7f && Livre(_jogador.Position - Position))
            AtaqueSolicitado?.Invoke(this);
        else if (distancia <= _arte.Linha * 0.5f + 40f)
            Efeitos.Esquivou(area, _jogador.Position, _jogador.ZoomCamera);
        if (Especial && Monstro.VidaAtual * 2 < Monstro.VidaMaxima && _repete == 0)
        {
            _repete = 1;
            ComecaAviso(_arte.Aviso * 0.75);
            return;
        }
        _repete = 0;
        _tonto = _arte.Tonto;
    }

    // As mangas (ou o badalo) no chão: fere em volta toda. A Sineira, com o
    // jogador longe, toca o sino que não tem: ondas para todos os lados
    private void Pancada()
    {
        _tempoBote = 0.3;
        _tonto = _arte.Tonto;
        var area = GetParent<Node2D>();
        if (_leque)
        {
            float giro = (float)(_passeio++ % 2) * Mathf.Pi / _arte.Leque;
            if (_arte.Cobre)
                DisparoSolicitado?.Invoke(this, Vector2.Zero); // e uma no meio
            foreach (float angulo in AngulosDoLeque())
                DisparoSolicitado?.Invoke(this, Vector2.FromAngle(angulo + giro));
            Efeitos.Anel(area, Position, 60f, 0.4, new Color(_arte.Cobre ? "d9a23e" : "8fd8ff"));
            Som.Toca(_jogador, _arte.Cobre ? "matraca" : "onda", -6f, 0.05f);
            return;
        }
        Efeitos.Anel(area, Position, _arte.Area, 0.25, new Color("e8dcc8"));
        Efeitos.PoeiraDoChao(area, Position, Vector2.Up);
        Som.Toca(_jogador, "pancada", Especial ? -4f : -9f, 0.08f);
        float distancia = _jogador.Position.DistanceTo(Position);
        if (distancia <= _arte.Area)
            AtaqueSolicitado?.Invoke(this);
        else if (distancia <= _arte.Area + 50f)
            Efeitos.Esquivou(area, _jogador.Position, _jogador.ZoomCamera);
    }

    // ---- Longe do jogador ----

    private const float DistanciaDoPosto = 620f;

    // Volta ao seu lugar no encontro e anda por ali. No povoado e na mata, sem
    // encontros, fica parado, como sempre
    private Vector2 Ocioso(double delta)
    {
        if (Monstro.Encontro == null)
            return Vector2.Zero;
        float passo = _arte?.Passo ?? Velocidade;
        var volta = _posto - Position;
        if (volta.Length() > 60f)
        {
            // Preso no caminho e fora da vista, reaparece no lugar
            _foraDoPosto += delta;
            if (_foraDoPosto > 9 && Distancia > 500f)
                Position = _posto;
            return volta.Normalized() * Mathf.Min(passo, 90f);
        }
        _foraDoPosto = 0;
        if (_arte is { Vagueia: false } or { Tiro: true })
            return volta.Length() > 6f ? volta.Normalized() * 40f : Vector2.Zero;

        _ocio -= delta;
        if (_ocio < -1.2)
        {
            _passeio++;
            _ocio = 1.4 + (_passeio * 7 + (int)_posto.X) % 5 * 0.5;
        }
        return _ocio > 0 ? Vector2.Zero : (volta / 40f + Vector2.FromAngle(_passeio * 2.4f + _posto.Y)).Normalized() * passo * 0.3f;
    }

    // Para onde ir até o jogador: em linha reta ou, com um obstáculo no meio,
    // pelo caminho em volta dele
    private Vector2 Rumo(Vector2 ate, double delta)
    {
        _olha -= delta;
        if (_olha <= 0)
        {
            _olha = 0.13;
            var lado = ate.Normalized().Orthogonal() * 9f;
            _semPassagem = !(Livre(ate, CollisionMask, lado) && Livre(ate, CollisionMask, -lado));
        }
        if (_semPassagem && _grupo.Caminho?.Direcao(Position, _jogador.Position) is { } rumo)
        {
            if (rumo != Vector2.Zero)
                return rumo;
            if (Provocado && Distancia > 60f)
                return -ate.Normalized(); // não há por onde chegar (água no meio): sai da mira
        }
        return ate.Normalized();
    }

    private void ComecaAviso(double duracao)
    {
        _aviso = duracao;
        _alerta.Visible = true;
        _alcanceVisivel.Visible = !_leque && !_reta && _socorro == null && _arte is not { Tiro: true, Cobre: true }; // o perigo dela é onde cai
        if (_areaVisivel != null)
            _areaVisivel.Visible = !_leque && !_reta;
        if (_linhaVisivel != null)
            _linhaVisivel.Visible = _reta;
        if (_raiosVisiveis != null)
        {
            _raiosVisiveis.Visible = _leque;
            _raiosVisiveis.Rotation = _passeio % 2 * Mathf.Pi / _arte.Leque;
        }
        _visual.SelfModulate = _arte is { Surge: true } ? new Color(1f, 1f, 1f, 0.22f)
            : _socorro != null ? new Color(1.5f, 1.35f, 0.9f)
            : new Color(1.45f, 0.8f, 0.72f); // quem vai golpear, no meio do grupo
        if (_arte is { Surge: true })
            Som.Toca(_jogador, "vidro", -10f, 0.08f);
    }

    private void EncerraAviso()
    {
        _aviso = 0;
        _alerta.Visible = false;
        _alcanceVisivel.Visible = false;
        if (_areaVisivel != null)
            _areaVisivel.Visible = false;
        if (_raiosVisiveis != null)
            _raiosVisiveis.Visible = false;
        if (_linhaVisivel != null)
            _linhaVisivel.Visible = false;
        if (_fio != null)
            _fio.Visible = false;
        if (_semBloqueio != null)
            _semBloqueio.Visible = false;
        _socorro = null;
        _visual.SelfModulate = Colors.White;
    }

    private void MostraAlcance(float angulo, float andamento)
    {
        _alcanceVisivel.Rotation = angulo;
        _alcanceVisivel.Modulate = new Color(1f, 1f, 1f, (AtacaDeLonge ? 0.4f : 0.15f) + 0.6f * andamento);
        if (_linhaVisivel != null)
        {
            _linhaVisivel.Rotation = angulo;
            _linhaVisivel.Modulate = new Color(1f, 1f, 1f, 0.25f + 0.75f * andamento);
        }
        if (_arte is { Surge: true })
        {
            _areaVisivel.Position = _alcanceVisivel.Position = _surto - Position;
            _semBloqueio.Position = _areaVisivel.Position + Efeitos.AlturaDoSemBloqueio;
            _semBloqueio.Visible = _jogador.TemEscudo;
        }
        if (_areaVisivel != null) // enche até a hora da pancada
            _areaVisivel.Scale = Vector2.One * andamento;
        if (_raiosVisiveis != null)
            _raiosVisiveis.Modulate = new Color(1f, 1f, 1f, 0.3f + 0.6f * andamento);
    }

    // ---- De longe (Sapo cuspidor) ----

    private const double DuracaoSalto = 0.32;
    private const float DistanciaIdeal = 145f;
    // Só atira no que o jogador vê: a menor vista do jogo tem 640 x 360
    private static readonly Vector2 Vista = new(300f, 160f);
    private const double Trava = 0.25; // o fim do aviso, com a mira já parada

    private bool EmPosicao(Vector2 ate) =>
        Distancia <= _arte.Alcance && Mathf.Abs(ate.X) <= Vista.X && Mathf.Abs(ate.Y) <= Vista.Y && Livre(ate);

    // Nada do cenário entre ele e o ponto
    private bool Livre(Vector2 ate, uint camadas = Camadas.Cenario, Vector2 desvio = default) =>
        !Camadas.Raio(this, GlobalPosition + desvio, GlobalPosition + desvio + ate, camadas, false, out _);

    // Anda aos saltos, com uma pausa entre eles: foge de quem chega perto,
    // aproxima-se de quem está longe ou escondido e, bem colocado, muda de ângulo.
    // É nas pausas que o jogador o alcança
    private Vector2 Salta(Vector2 ate, double delta)
    {
        if (_salto > 0)
        {
            _salto -= delta;
            return _direcaoSalto * _arte.Passo;
        }
        _pausaSalto -= delta;
        if (_pausaSalto > 0)
            return Vector2.Zero;

        var direcao = ate.Normalized();
        bool foge = Distancia < 90f;
        if (!foge && _recarga <= 0.3 && EmPosicao(ate))
            return Vector2.Zero; // prestes a atirar: não sai do lugar
        // Escondido, dá a volta sempre pelo mesmo lado; à vista, alterna
        bool escondido = !Livre(ate);
        var volta = escondido ? _grupo.Caminho?.Direcao(Position, _jogador.Position) ?? Vector2.Zero : Vector2.Zero;
        // Ferido de longe por quem ele não alcança, com água no meio: sai da mira, como os outros
        bool barrado = !foge && !escondido && Provocado && !EmPosicao(ate) && _grupo.Caminho?.Direcao(Position, _jogador.Position) == Vector2.Zero;
        if (!escondido)
            _giro = -_giro;
        var rumo = foge || barrado ? -direcao
            : escondido ? volta != Vector2.Zero ? volta : direcao.Rotated(_giro * 1.2f)
            : Distancia > DistanciaIdeal + 35f ? direcao.Rotated(_giro * 0.35f)
            : direcao.Orthogonal() * _giro;
        // O primeiro rumo livre, abrindo para os lados; encurralado, fica
        _direcaoSalto = Vector2.Zero;
        foreach (float desvio in new[] { 0f, 0.7f, -0.7f, 1.4f, -1.4f })
            if (Livre(rumo.Rotated(desvio * _giro) * (volta != Vector2.Zero ? 34f : 70f), Camadas.Barreiras))
            {
                _direcaoSalto = rumo.Rotated(desvio * _giro);
                break;
            }
        _pausaSalto = foge ? 0.5 : 0.75;
        if (_direcaoSalto == Vector2.Zero)
            return Vector2.Zero;
        _salto = DuracaoSalto;
        return _direcaoSalto * _arte.Passo;
    }

    // Enche o papo com a mira no jogador, trava a mira e cospe
    private void Dispara(Vector2 ate, double delta)
    {
        if (Socorrendo)
        {
            Acode(delta);
            return;
        }
        if (Avisando)
        {
            _aviso -= delta;
            if (_aviso > Trava)
                _mira = ate.Normalized();
            if (_aviso > 0)
            {
                MostraAlcance(_mira.Angle(), 1f - (float)(_aviso / _arte.Aviso));
                return;
            }
            EncerraAviso();
            _recarga = Monstro.IntervaloAtaque - _arte.Aviso;
            _tempoBote = 0.2;
            Som.Toca(_jogador, _arte.Cobre ? "golpe" : _arte.Socorre ? "faisca" : _arte.Flutua ? "onda" : "cuspe", _arte.Flutua ? -12f : -8f, 0.08f);
            foreach (float angulo in _arte.Leque > 1 ? AngulosDoLeque() : new[] { 0f })
                DisparoSolicitado?.Invoke(this, _arte.Cobre ? Vector2.Zero : _mira.Rotated(angulo));
            return;
        }

        _recarga = _percebeu ? _recarga - delta : Reacao + 0.4;
        if (_arte.Socorre && _recarga <= 0 && _salto <= 0 && _grupo.QuemSocorrer?.Invoke(Monstro) is { } ferido)
        {
            _socorro = ferido;
            ComecaAviso(TempoDeSocorro);
            Som.Toca(_jogador, "luz", -8f, 0.05f);
            return;
        }
        if (_recarga <= 0 && _salto <= 0 && EmPosicao(ate) && _grupo.PodePreparar())
        {
            _mira = ate.Normalized();
            ComecaAviso(_arte.Aviso);
            Som.Toca(_jogador, _arte.Cobre ? "matraca" : _arte.Flutua ? "zumbido" : "papo", -12f, 0.08f);
        }
    }

    // A luz corre do Acendedor ao ferido, e quem o golpeia antes do fim a apaga. Se o
    // aliado cai no meio, ela se perde
    private const double TempoDeSocorro = 1.7;

    private void Acode(double delta)
    {
        _aviso -= delta;
        var ferido = GetParent<AreaLocal>().Inimigos.Find(i => i.Monstro == _socorro);
        if (_aviso > 0 && ferido != null)
        {
            _fio.Visible = true;
            var ate = ferido.Position - Position + new Vector2(0, -16);
            _fio.Points = new[] { new Vector2(0, -36), new Vector2(0, -36).Lerp(ate, 1f - (float)(_aviso / TempoDeSocorro)) };
            return;
        }
        EncerraAviso();
        _recarga = ferido != null ? Monstro.IntervaloAtaque : 0.8;
        if (ferido != null)
            SocorroSolicitado?.Invoke(this, ferido.Monstro);
    }

    // O aliado o socorreu
    public void MostraSocorro(int vida)
    {
        Efeitos.Texto(GetParent<Node2D>(), PontoDano, $"+{vida}", new Color("ffd97a"), _jogador.ZoomCamera);
        Efeitos.Anel(GetParent<Node2D>(), Position, 30f, 0.4, new Color("ffd97a"), 3f);
        AtualizarHp();
    }

    // ---- Obstáculos ----

    // Bateu de frente no cenário: segue pela borda por um instante, sempre para
    // o mesmo lado, em vez de empurrar a parede. Resolve pedras, troncos e
    // quinas; não é uma busca de caminho
    private Vector2 Contorna(Vector2 desejo, double delta)
    {
        _contorno -= delta;
        _lembraLado -= delta;
        return _contorno > 0 && desejo != Vector2.Zero ? _tangente * desejo.Length() : desejo;
    }

    private void NotaObstaculo(Vector2 desejo, Vector2 ate)
    {
        if (desejo == Vector2.Zero)
            return;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var normal = GetSlideCollision(i).GetNormal();
            if (desejo.Normalized().Dot(normal) > -0.6f)
                continue;
            var lado = normal.Orthogonal();
            if (_lembraLado <= 0)
                _ladoDoContorno = Mathf.Abs(lado.Dot(ate)) > 8f ? Mathf.Sign(lado.Dot(ate)) : _giro;
            _tangente = lado * _ladoDoContorno;
            _contorno = 0.35;
            _lembraLado = 1.5;
            return;
        }
    }

    // A barra reflete o estado real do Motor (Monstro.VidaAtual)
    public void AtualizarHp()
    {
        float razao = Monstro.VidaMaxima > 0 ? (float)Monstro.VidaAtual / Monstro.VidaMaxima : 0f;
        _barraVida.Size = new Vector2(Mathf.Round(24f * Mathf.Clamp(razao, 0f, 1f)), 2f);
    }
}
