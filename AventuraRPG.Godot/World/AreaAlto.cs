using System.Collections.Generic;
using Godot;
using Motor;

/* O Alto da Vigia: o fim da estrada e do Ato I. Um morro nu, um banco, um espelho coberto
   por um pano, e nada para enfrentar. Do outro lado do vale, atrás da bruma, está a
   Cidade; quando o pano cai, ela responde (Revela). */
public partial class AreaAlto : AreaAberta
{
    public AreaAlto(Local local) : base(local) { }

    private const float Beira = 250; // até onde se anda; dali para cima, é a vista
    private static readonly Vector2 Espelho = new(450, 340);

    private VistaDaCidade _cidade;
    private Sprite2D _espelho;
    private Node2D _luz;
    private bool _refletida, _respondeu, _revelando;

    protected override Vector2 Tamanho => new Vector2(900, 700);
    protected override Vector2 PosicaoSpawn => new Vector2(450, 590);
    protected override Color Luz => new Color(0.60f, 0.62f, 0.86f);
    protected override float Lanterna => 0.3f;
    public override string Musica => _respondeu ? "cidade" : "alto";
    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.7f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;
    protected override Rect2 LimitesCamera => new Rect2(-70, -120, 1040, 890);

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Terra, 26, new Vector2(450, 820), new Vector2(450, 600), new Vector2(430, 470), new Vector2(450, 360));
        Terreno.Faixa(Terreno.Canal.Terra, 20, new Vector2(450, 580), new Vector2(620, 570), new Vector2(812, 560), new Vector2(1000, 580));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(450, 360), new Vector2(150, 60));
        Terreno.Monta(this, "grama_vale", "grama_cinza", "laje_ponte", "terra_estrada", Colors.White, Colors.White);

        Saida(new Vector2(450, 646), Local.LocalParaOeste, new Vector2(1900, 300));

        // A descida para a Cidade, que só se acha com a bruma aberta
        Saida(new Vector2(812, 560), Local.LocalParaLeste, new Vector2(1100, 260));
        Ponto(Mundo.ACHADO_ID_DESCIDA, 700, 560, "Ver a trilha que desce");

        // A vista cobre o chão além da beira do morro
        _cidade = new VistaDaCidade { Position = new Vector2(450, Beira), ZIndex = -2 };
        AddChild(_cidade);
        Parede(new Vector2(450, Beira + 4), new Vector2(1100, 24));
        for (float x = -110; x < 1010; x += 64)
        {
            var borda = CriaSprite(Arte + "barranco.png", new Rect2(Variacao((int)x, 1, 3) * 64, 0, 64, 9), new Vector2(x, Beira - 4));
            borda.ZIndex = -1;
        }

        _espelho = Poe("espelho", Espelho.X, Espelho.Y, 34, 8, 48, 2);
        Ponto(Mundo.ACHADO_ID_CIDADE, Espelho.X, Espelho.Y + 14, "Tirar o pano do espelho");
        Poe("banco", 610, 316, 44, 8);
        Ponto(Mundo.ACHADO_ID_BANCO_DO_ALTO, 610, 330, "Olhar o banco");
        Poe("marco", 306, 320, 24, 8);
        Poe("arvore_morta", 212, 420, 18, 8, 140, 0);
        Poe("arvore_morta", 742, 470, 18, 8, 140, 1);
        _luz = new Node2D { Visible = false };
        AddChild(_luz);
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(120, 1100));
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(520, -60));

        Semeia(71, 92, 24, p => p.Y > 400 ? 0.4f : 0f, (p, n) =>
        {
            if (n < 500)
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, 1, n % 2 == 0);
            else
                Poe("pedra", p.X, p.Y, 34, 10, 46, n % 2);
        });
        Semeia(72, 34, 0, p => p.Y > Beira + 34 ? 0.5f : 0f, (p, n) => Tufo("capim", p, 26, 1.6f + n % 5 * 0.1f));
        Ambiente.Particulas(this, new Rect2(-60, 150, 1020, 560), new Color(0.9f, 0.92f, 1f, 0.35f), 40, new Vector2(46, 3));
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool viu = partida.Jogador.Fez(Mundo.ACHADO_ID_CIDADE);
        // De volta depois, ela está à vista, e escura
        if (viu && !_refletida)
        {
            _respondeu = true;
            _cidade.Mostra();
        }
        _refletida = true;
        _luz.Visible = viu;
        _espelho.RegionRect = new Rect2(viu ? 48 : 96, 0, 48, 66);
    }

    // ---- A resposta ----

    public const double Duracao = 15.5;

    // A câmera sobe até a Cidade, a bruma se abre, as janelas se acendem, o sino toca; e
    // tudo se apaga, menos uma. O jogo não para: quem quiser, anda
    public void Revela()
    {
        if (_revelando)
            return;
        _revelando = EmCena = true;
        var antes = GetViewport().GetCamera2D();
        var olhar = new Camera2D { Position = antes.GetScreenCenterPosition(), Zoom = antes.Zoom };
        AddChild(olhar);
        olhar.MakeCurrent();
        Som.Toca(this, "giro_espelho", -3f);
        var tween = CreateTween();
        tween.TweenProperty(olhar, "position", new Vector2(450, 62), 2.6).SetTrans(Tween.TransitionType.Sine);
        tween.Parallel().TweenCallback(Callable.From(() => _cidade.Abre(2.6))).SetDelay(0.8);
        tween.TweenInterval(0.5);
        tween.TweenCallback(Callable.From(() =>
        {
            _respondeu = true;
            Som.Toca(this, "janelas", -4f);
            _cidade.Acende(4.4);
        }));
        tween.TweenInterval(4.2);
        tween.TweenCallback(Callable.From(() => Som.Toca(this, "sino_longe", 0f)));
        tween.TweenInterval(3.4);
        tween.TweenCallback(Callable.From(() =>
        {
            Som.Toca(this, "apaga", -3f);
            _cidade.Apaga(1.5);
        }));
        tween.TweenInterval(2.6);
        // De volta a quem joga, que pode ter andado e ainda andar
        var alto = Vector2.Zero;
        tween.TweenCallback(Callable.From(() => alto = olhar.Position));
        tween.TweenMethod(Callable.From((float quanto) => olhar.Position = alto.Lerp(antes.GetScreenCenterPosition(), quanto)), 0f, 1f, 1.6).SetTrans(Tween.TransitionType.Sine);
        tween.TweenCallback(Callable.From(() =>
        {
            antes.MakeCurrent();
            olhar.QueueFree();
            EmCena = false;
        }));
    }

    public float Acesa => _cidade.Acesa;
    public bool EmCena { get; private set; }
}
