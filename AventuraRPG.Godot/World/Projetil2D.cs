using System;
using Godot;
using Motor;

/* Um projétil em voo (apresentação de um Disparo do Motor): anda em linha reta
   rente ao chão, bate no cenário, acerta o jogador ou se perde no fim do
   alcance. Aqui só há espaço e tempo; quem fere é a Partida, avisada pelo Jogo.
   Vive na área: para com a pausa e some com a troca de área.
   A posição é a do chão (a da sombra), a mesma régua dos pés dos personagens; o
   desenho voa um pouco acima. */
public partial class Projetil2D : Node2D
{
    public const float Velocidade = 165f;
    public const float Alcance = 330f;
    private const float Raio = 5f;
    private const float Altura = 11f;

    public Disparo Disparo { get; }
    public Vector2 Origem { get; }
    public Vector2 Direcao => _direcao;
    // Folha com 2 quadros de 12x12, e a cor do rastro e do respingo
    public string Folha { get; init; } = "cuspe";
    public Color Cor { get; init; } = new Color("ff7ad8");

    // Encontrou o jogador: devolve se o acertou (falso = ele escapou, e o
    // projétil segue)
    public Func<Projetil2D, bool> AoEncontrar { get; set; }
    public Action<Projetil2D> AoSePerder { get; set; }

    private readonly Jogador2D _jogador;
    private readonly Vector2 _direcao;
    private float _percorrido;
    private bool _acabou;
    private bool _escapou;
    private CpuParticles2D _rastro;

    public Projetil2D(Disparo disparo, Jogador2D jogador, Vector2 origem, Vector2 direcao)
    {
        Disparo = disparo;
        _jogador = jogador;
        Position = Origem = origem;
        _direcao = direcao.Normalized();
    }

    public override void _Ready()
    {
        // Brilha por conta própria: visível também nas áreas escuras
        var semLuz = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        AddChild(Efeitos.Sombra(5f, 2.5f, 0f));
        _rastro = new CpuParticles2D
        {
            Position = new Vector2(0, -Altura),
            Amount = 10,
            Lifetime = 0.35,
            LocalCoords = false,
            Gravity = new Vector2(0, 30),
            InitialVelocityMax = 6f,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 2f,
            Color = new Color(Cor, 0.69f),
            Material = semLuz,
        };
        AddChild(_rastro);

        var textura = GD.Load<Texture2D>($"res://assets/arte/{Folha}.png");
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", 9f);
        for (int i = 0; i < 2; i++)
            quadros.AddFrame("default", new AtlasTexture { Atlas = textura, Region = new Rect2(i * 12, 0, 12, 12) });
        var gota = new AnimatedSprite2D
        {
            SpriteFrames = quadros,
            Position = new Vector2(0, -Altura),
            TextureFilter = TextureFilterEnum.Nearest,
            Material = semLuz,
            ZIndex = 8, // acima do grupo: o perigo se vê sempre
        };
        AddChild(gota);
        gota.Play();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_acabou)
            return;

        var area = GetParent<Node2D>();
        var de = Position;
        var ate = de + _direcao * Velocidade * (float)delta;
        var raio = PhysicsRayQueryParameters2D.Create(area.ToGlobal(de), area.ToGlobal(ate), Camadas.Cenario);
        raio.HitFromInside = true; // quem cospe encostado num bloco não atira através dele
        var parede = GetWorld2D().DirectSpaceState.IntersectRay(raio);
        if (parede.Count > 0)
            ate = area.ToLocal((Vector2)parede["position"]);

        // O trecho deste passo, e não só o ponto: nada é pulado
        var perto = Geometry2D.GetClosestPointToSegment(_jogador.Position, de, ate);
        if (perto.DistanceTo(_jogador.Position) <= Raio + Jogador2D.RaioDoCorpo && !_escapou)
        {
            if (AoEncontrar?.Invoke(this) != false)
            {
                Position = perto;
                Termina(false);
                return;
            }
            _escapou = true; // passou por ele: não acerta mais
        }

        Position = ate;
        _percorrido += Velocidade * (float)delta;
        if (parede.Count > 0 || _percorrido >= Alcance)
            Termina(true);
    }

    private void Termina(bool perdido)
    {
        _acabou = true;
        if (perdido)
        {
            AoSePerder?.Invoke(this);
            Som.Toca(_jogador, "respingo", -14f, 0.15f);
        }
        Efeitos.Respingo(GetParent<Node2D>(), Position + new Vector2(0, -Altura), Cor);
        QueueFree();
    }
}
