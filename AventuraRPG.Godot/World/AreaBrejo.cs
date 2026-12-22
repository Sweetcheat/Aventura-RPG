using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* O Brejo do Vau: opcional. A água subiu e deixou só línguas de terra; os Sapos
   cuspidores vivem nela. A água barra o passo e a esquiva, mas não o cuspe: aqui
   o lugar onde se luta importa mais que a arma. Na ilha do fundo, Nilo. */
public partial class AreaBrejo : AreaAberta
{
    public AreaBrejo(Local local) : base(local) { }

    private static readonly Vector2 Barco = new(1210, 820);
    private AnimatedSprite2D _nilo;

    protected override Vector2 Tamanho => new Vector2(1600, 1200);
    protected override Vector2 PosicaoSpawn => new Vector2(800, 165);
    protected override Color Luz => new Color(0.60f, 0.74f, 0.72f);
    protected override float Lanterna => 0.55f;
    public override string Musica => "brejo";
    private static readonly Dictionary<string, float> Sons = new() { ["insetos"] = 0.35f, ["agua"] = 0.18f, ["vento"] = 0.15f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["entrada"] = (new Vector2(770, 440), 78),
        ["juncal"] = (new Vector2(400, 700), 96),
        ["carroça"] = (new Vector2(1330, 420), 96),
        ["ilha"] = (new Vector2(1160, 910), 118),
    };

    protected override string Superficie(Vector2 ponto) => NaPassarela(ponto) ? "madeira" : base.Superficie(ponto);
    private static bool NaPassarela(Vector2 p) => new Rect2(1288, 540, 64, 260).HasPoint(p) || new Rect2(560, 890, 420, 64).HasPoint(p);

    protected override void CriaMapa()
    {
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(800, 760), new Vector2(1000, 520));
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(120, 420), new Vector2(330, 220));
        // As línguas de terra
        var norte = new Vector2[] { new(800, -60), new(800, 180), new(780, 330), new(770, 440) };
        var oeste = new Vector2[] { new(770, 440), new(610, 520), new(480, 620), new(400, 700), new(420, 820), new(520, 920) };
        var leste = new Vector2[] { new(770, 440), new(960, 420), new(1140, 380), new(1330, 420) };
        Terreno.Seca(66, norte);
        Terreno.Seca(108, new Vector2(740, 440), new Vector2(800, 440));
        Terreno.Seca(52, oeste);
        Terreno.Seca(130, new Vector2(380, 700), new Vector2(430, 700));
        Terreno.Seca(52, leste);
        Terreno.Seca(130, new Vector2(1310, 420), new Vector2(1370, 420));
        Terreno.Seca(158, new Vector2(1110, 900), new Vector2(1230, 890));
        Terreno.Seca(36, new Vector2(1320, 500), new Vector2(1320, 820));   // sob as passarelas
        Terreno.Seca(36, new Vector2(520, 922), new Vector2(1000, 922));
        Terreno.Faixa(Terreno.Canal.Terra, 26, norte);
        Terreno.Faixa(Terreno.Canal.Terra, 20, oeste);
        Terreno.Faixa(Terreno.Canal.Terra, 20, leste);
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(800, 60), new Vector2(760, 190));
        Terreno.Monta(this, "grama_brejo", "grama_estrada", "calcada_estrada", "terra_estrada", new Color("4f7a68"), new Color("1d3a3c"));

        Saida(new Vector2(800, 90), Local.LocalParaNorte, new Vector2(1166, 1330));
        Poe("placa_estrada", 880, 120, 8, 6, 38, 2);

        Passarela(new Rect2I(1288, 544, 2, 8), false);
        Passarela(new Rect2I(560, 890, 13, 2), true);

        // A carroça que não passou
        Poe("carroca_coberta", 1390, 372, 84, 16, 104, 1);
        Ponto(Mundo.ACHADO_ID_CARROCA_AFUNDADA, 1390, 392, "Abrir o cofre do cocheiro");
        Poe("roda", 1290, 330);
        Poe("caixote", 1444, 420, 18, 8);

        // O barco de Nilo
        Poe("barco", Barco.X, Barco.Y, 74, 12);
        _nilo = MovelAnimado(Arte + "nilo.png", Barco + new Vector2(0, 1), 36, 1.6f);
        _nilo.Offset -= new Vector2(0, 12);
        CriaFala(Barco, 92);
        Ponto(Mundo.ACHADO_ID_NILO, Barco.X, Barco.Y + 16, "Falar com Nilo", true);
        Ambiente.Luz(this, Barco - new Vector2(0, 20), 130f, new Color(1f, 0.85f, 0.6f), 0.5f);

        // Cobertura contra os cuspes
        foreach (var (x, y) in new[] { (700f, 470f), (850f, 410f), (330f, 660f), (470f, 760f), (1260f, 470f), (1070f, 880f), (1240f, 960f) })
            Poe("pedra", x, y, 38, 12, 46, 1);
        Poe("tronco_caido", 380, 790, 66, 12);
        Poe("tronco_caido", 1090, 990, 66, 12);
        foreach (var (x, y, q) in new[] { (540f, 470f, 0), (296f, 760f, 1), (1230f, 330f, 1), (1300f, 1000f, 0), (900f, 480f, 1) })
            Poe("arvore_morta", x, y, 18, 8, 140, q);

        Borda(ArvoreRala, 78);
        Semeia(12, 70, 6, p => Terreno.Valor(Terreno.Canal.Agua, p) < 0.2f && !NaPassarela(p) ? 0.5f : 0f, (p, n) =>
        {
            if (n < 180)
                Poe("arvore_rala", p.X, p.Y, 14, 8, 112, 1, n % 2 == 0);
            else if (n < 600)
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, 1, n % 2 == 0);
            else
                Tufo("juncos", p, 26, 1.1f);
        });
        // Juncos na margem, folhas no fundo
        Semeia(13, 27, -30, p => Terreno.Valor(Terreno.Canal.Agua, p) is > 0.42f and < 0.75f ? 0.5f : 0f, (p, n) =>
        {
            if (new[] { p, p + new Vector2(16, 0), p - new Vector2(16, 0), p + new Vector2(0, 8), p - new Vector2(0, 32) }.All(q => !NaPassarela(q)))
                Tufo("juncos", p, 26, 0.9f + n % 4 * 0.15f);
        }, true);
        Semeia(14, 52, -20, p => Terreno.Valor(Terreno.Canal.Agua, p) > 0.9f ? 0.3f : 0f, (p, n) => Movel(Arte + "nenufar.png", p, Vector2.Zero, 22, n % 4 == 0 ? 1 : 0).ZIndex = -2, true);

        Ambiente.Nevoa(this, new Rect2(-60, 200, 1720, 1050), new Color(0.7f, 0.86f, 0.8f, 0.13f), 60, 9f);
        Ambiente.Vagalumes(this, new Rect2(0, 200, 1600, 950), 46);
        Ambiente.Cintilar(this, new Rect2(0, 400, 1600, 750), 26);
        // Longe, para o lado da Cidade: acende e apaga, sempre no mesmo ritmo
        LuzDistante(new Vector2(1572, 640));
    }

    private void LuzDistante(Vector2 onde)
    {
        var luz = Ambiente.Brilho(this, onde, 34f, new Color(1f, 0.92f, 0.7f, 0.9f), false);
        luz.ZIndex = 4;
        var tween = luz.CreateTween().SetLoops();
        tween.TweenProperty(luz, "modulate:a", 0.9f, 0.3);
        tween.TweenInterval(0.9);
        tween.TweenProperty(luz, "modulate:a", 0f, 0.3);
        tween.TweenInterval(1.5);
    }

    private void Passarela(Rect2I r, bool deitada)
    {
        for (int i = 0; i < r.Size.X; i++)
            for (int j = 0; j < r.Size.Y; j++)
            {
                var tabua = CriaSprite(Arte + "passarela.png", new Rect2(Variacao(i, j, 2) * 32, 0, 32, 32), r.Position + new Vector2(i, j) * 32);
                tabua.ZIndex = -3;
                if (!deitada) // as tábuas atravessam o caminho
                {
                    tabua.Centered = true;
                    tabua.Position += new Vector2(16, 16);
                    tabua.RotationDegrees = 90;
                }
            }
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool achou = partida.Jogador.Fez(Mundo.ACHADO_ID_NILO);
        _nilo.Visible = !achou;
        DefineFala(achou ? "" : partida.Impedido(Mundo.AchadoPorID(Mundo.ACHADO_ID_NILO)) ? "Aqui! Em cima do barco!" : "Já foram? Todos?");
    }
}
