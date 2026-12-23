using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Campanário: a vila onde o som acabou, no meio de uma festa. Sem música nem
   ambiente, e os golpes chegam abafados: é o único lugar do jogo assim. As roupas
   de quem morava aqui continuam andando.
   Quando o sino toca, a cor e o ar voltam, na hora e para sempre. */
public partial class AreaCampanario : AreaAberta
{
    public AreaCampanario(Local local) : base(local) { }

    private static readonly Vector2 Torre = new(1010, 392);
    private static readonly Color Mudo = new(0.66f, 0.69f, 0.80f), Vivo = new(1f, 0.90f, 0.78f);

    private bool _soou, _refletida;
    private Sprite2D _sino;
    private CpuParticles2D _suspensas;

    protected override Vector2 Tamanho => new Vector2(1900, 1300);
    protected override Vector2 PosicaoSpawn => new Vector2(170, 700);
    protected override Color Luz => Mudo;
    public override bool Abafada => !_soou;
    public override string Musica => _soou ? "campanario" : "";
    private static readonly Dictionary<string, float> Silencio = new(), Sons = new() { ["vento"] = 0.4f, ["passaros"] = 0.3f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => _soou ? Sons : Silencio;

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["rua"] = (new Vector2(450, 700), 40),
        ["casas"] = (new Vector2(600, 440), 84),
        ["festa"] = (new Vector2(940, 790), 120),
        ["celeiro"] = (new Vector2(1500, 420), 112),
        ["cancela"] = (new Vector2(1560, 720), 90),
        ["torre"] = (new Vector2(1010, 480), 76),
    };

    protected override void CriaMapa()
    {
        var rua = new Vector2[] { new(-120, 700), new(300, 700), new(700, 720), new(1200, 730), new(1500, 710), new(2020, 700) };
        Terreno.Faixa(Terreno.Canal.Estrada, 44, rua);
        Terreno.Faixa(Terreno.Canal.Terra, 58, rua);
        Terreno.Mancha(Terreno.Canal.Estrada, new Vector2(940, 740), new Vector2(270, 170));
        Terreno.Faixa(Terreno.Canal.Estrada, 38, new Vector2(1000, 640), new Vector2(1010, 420));
        Terreno.Mancha(Terreno.Canal.Estrada, new Vector2(1010, 460), new Vector2(150, 90));
        Terreno.Faixa(Terreno.Canal.Terra, 24, new Vector2(560, 700), new Vector2(600, 560), new Vector2(600, 440));
        Terreno.Faixa(Terreno.Canal.Terra, 24, new Vector2(1420, 710), new Vector2(1470, 560), new Vector2(1500, 420));
        Terreno.Faixa(Terreno.Canal.Terra, 20, new Vector2(820, 860), new Vector2(760, 960), new Vector2(720, 1060));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(1500, 430), new Vector2(150, 90));
        Terreno.Monta(this, "grama_cinza", "grama_estrada", "calcada_vila", "terra_estrada", Colors.White, Colors.White);

        Saida(new Vector2(90, 700), Local.LocalParaOeste, new Vector2(740, 330));

        CriaVila();
        CriaPraca();
        CriaTorre();
        CriaCeleiroEDivisa();

        Borda(ArvoreMorta, 82);
        Semeia(21, 100, 26, _ => 0.3f, (p, n) =>
        {
            if (n < 420)
                Poe("arvore_morta", p.X, p.Y, 18, 8, 140, n % 2);
            else if (n < 800)
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, 1, n % 2 == 0);
            else
                Poe("pedra", p.X, p.Y, 34, 10, 46, n % 2);
        });
        Semeia(22, 46, 0, _ => 0.22f, (p, n) => Movel(Arte + "capim.png", p, Vector2.Zero, 26, n % 2).Modulate = new Color(0.8f, 0.8f, 0.86f)); // parado: não há vento

        // Folhas e pó suspensos no ar, sem cair
        Ambiente.Particulas(this, new Rect2(0, 0, Tamanho), new Color(0.85f, 0.87f, 0.95f, 0.55f), 120, new Vector2(0.4f, 0.2f));
        _suspensas = GetChildren().OfType<CpuParticles2D>().Last();
        Ambiente.Nevoa(this, new Rect2(-60, -40, 2020, 1400), new Color(0.75f, 0.78f, 0.9f, 0.11f), 60, 2f);
    }

    private void CriaVila()
    {
        foreach (var (x, y, q) in new[] { (330f, 590f, 0), (480f, 360f, 2), (720f, 356f, 1), (330f, 940f, 2), (560f, 980f, 1), (1240f, 1000f, 0), (1480f, 980f, 2), (1230f, 420f, 2) })
            Poe("casa_vazia", x, y, 108, 30, 132, q);
        Ponto(Mundo.ACHADO_ID_CADERNO, 720, 376, "Entrar e olhar");
        Ponto(Mundo.ACHADO_ID_DIARIO_DE_IRENE, 1240, 1020, "Entrar e olhar");
        Poe("varal", 590, 330, 80, 6);
        Poe("varal", 430, 1000, 80, 6);
        Poe("carroca", 640, 620, 60, 14);
        Poe("barril", 408, 596, 18, 8);
        Poe("caixote", 800, 372, 18, 8);
        Poe("banco", 420, 420, 44, 8);
        Poe("sacos", 1330, 1010, 22, 8);
        Poe("placa_estrada", 214, 652, 8, 6, 38, 1);
        // O cemitério da vila: covas antigas, todas com nome
        foreach (var (x, y) in new[] { (640f, 1100f), (690f, 1096f), (742f, 1104f), (662f, 1166f), (716f, 1160f), (770f, 1168f) })
            Poe("covas", x, y, 26, 8, 34, 0);
    }

    // A festa da colheita, no meio
    private void CriaPraca()
    {
        Poe("mesa_festa", 850, 700, 104, 14);
        Poe("mesa_festa", 1040, 860, 104, 14);
        Poe("mesa_festa", 850, 872, 104, 14);
        foreach (var (x, y) in new[] { (850f, 722f), (1040f, 884f), (850f, 896f) })
            Movel(Arte + "banco.png", new Vector2(x, y), Vector2.Zero);
        Ponto(Mundo.ACHADO_ID_FESTA, 850, 716, "Olhar a mesa");
        Poe("poco", 1130, 700, 40, 16);
        Ponto(Mundo.ACHADO_ID_POCO, 1130, 714, "Olhar o poço");
        Poe("barril", 770, 800, 18, 8);
        Poe("barril", 1160, 800, 18, 8);
        // As bandeirolas não balançam
        foreach (var (x, y) in new[] { (820f, 640f), (948f, 640f), (1076f, 640f) })
        {
            var faixa = Movel(Arte + "bandeirolas.png", new Vector2(x, y), Vector2.Zero);
            faixa.Offset -= new Vector2(0, 46);
        }
    }

    private void CriaTorre()
    {
        Poe("torre_sino", Torre.X, Torre.Y, 96, 30);
        // Aparece no vão do alto da torre
        _sino = Movel(Arte + "sino.png", Torre + new Vector2(0, 1), Vector2.Zero);
        _sino.Position += new Vector2(0, -203);
        _sino.Offset = new Vector2(-22, 0);
        _sino.YSortEnabled = false;
        _sino.ZIndex = 1;
        Ponto(Mundo.ACHADO_ID_SINO, Torre.X, Torre.Y + 14, "Puxar a corda do sino");
        Poe("placa_estrada", 940, 420, 8, 6, 38, 1);
    }

    private void CriaCeleiroEDivisa()
    {
        Poe("casa_fazenda", 1500, 312, 150, 34).Modulate = new Color(0.72f, 0.72f, 0.80f);
        Poe("feno", 1610, 330, 40, 12);
        Poe("feno", 1392, 330, 40, 12);
        Poe("sacos", 1580, 352, 22, 8);
        Bau(Mundo.ACHADO_ID_CELEIRO, 1500, 336, "Abrir o cofre");
        // A leste, a vila acaba e a estrada desce para a névoa: a Ladeira
        // As traves no chão ficam sob os pés de quem chega; os postes, de pé
        for (int parte = 0; parte < 4; parte++)
            if (Poe("cancela", 1698 + parte * 28, 720, 0, 0, 28, parte) is { } trecho && parte is 1 or 2)
                trecho.ZIndex = -1;
        Saida(new Vector2(1830, 700), Local.LocalParaLeste, new Vector2(170, 262));
        Ponto(Mundo.ACHADO_ID_CANCELA, 1756, 700, "Olhar a estrada adiante");
        Poe("barricada", 1770, 600, 66, 12);
        Poe("barricada", 1770, 812, 66, 12, 0, 0, true);
        Ambiente.Nevoa(this, new Rect2(1780, 480, 220, 460), new Color(0.86f, 0.88f, 0.96f, 0.3f), 26, 5f);
        var luz = Ambiente.Brilho(this, new Vector2(1940, 640), 30f, new Color(1f, 0.92f, 0.7f, 0.9f), false);
        luz.ZIndex = 5;
        var tween = luz.CreateTween().SetLoops();
        tween.TweenProperty(luz, "modulate:a", 0.9f, 0.3);
        tween.TweenInterval(0.9);
        tween.TweenProperty(luz, "modulate:a", 0f, 0.3);
        tween.TweenInterval(1.5);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool soou = partida.Jogador.Fez(Mundo.ACHADO_ID_SINO);
        // Chegando depois do sino, a vila já está viva
        if (soou && !_refletida)
            Revive(0);
        _refletida = true;
    }

    // O toque: a corda, o bronze, e a onda que devolve o som à vila
    public void Soa()
    {
        Som.Toca(this, "sino", -1f);
        var balanco = _sino.CreateTween();
        for (int i = 0; i < 7; i++)
            balanco.TweenProperty(_sino, "rotation", (i % 2 == 0 ? 1 : -1) * 0.34f * (1f - i / 7f), 0.42).SetTrans(Tween.TransitionType.Sine);
        balanco.TweenProperty(_sino, "rotation", 0f, 0.4);
        var ondas = CreateTween(); // da área: some com ela
        for (int i = 0; i < 4; i++)
        {
            int volta = i;
            ondas.TweenInterval(i == 0 ? 0.1 : 0.55);
            ondas.TweenCallback(Callable.From(() => Efeitos.Anel(this, Torre - new Vector2(0, 40), 760f - volta * 120f, 1.9, new Color(1f, 0.88f, 0.55f, Preferencias.MenosClaroes ? 0.35f : 0.8f), 6f)));
        }
        Revive(2.6);
    }

    private void Revive(double duracao)
    {
        _soou = true;
        if (duracao <= 0)
            LuzAmbiente.Color = Vivo;
        else
            CreateTween().TweenProperty(LuzAmbiente, "color", Vivo, duracao);
        // O que estava suspenso cai
        _suspensas.Gravity = new Vector2(6, 26);
    }
}
