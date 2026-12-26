using System.Collections.Generic;
using Godot;
using Motor;

/* A Ribeira dos Espelhos: a vila dos vidreiros, alagada. As ruas são o que sobra acima
   da água; ela barra o passo, não os cuspes nem as Traças. O largo é o centro, e dele se
   vê tudo: ao norte as oficinas e a torre, ao sul o moinho e uma ilhota com um espelho
   coberto. A estrada do leste só aparece quando Téo baixa a água. */
public partial class AreaRibeira : AreaAberta
{
    public AreaRibeira(Local local) : base(local) { }

    private static readonly Vector2 Torre = new(1500, 262), Espelho = new(1588, 330);
    private static readonly Rect2 Coberta = new(1690, 560, 420, 170);

    private Sprite2D _espelho;
    private AnimatedSprite2D _teo;
    private Polygon2D _enchente;
    private Node2D _luz;

    protected override Vector2 Tamanho => new Vector2(2000, 1400);
    protected override Vector2 PosicaoSpawn => new Vector2(170, 700);
    protected override Color Luz => new Color(0.72f, 0.84f, 0.92f);
    protected override float Lanterna => 0.25f;
    public override string Musica => "ribeira";
    private static readonly Dictionary<string, float> Sons = new() { ["agua"] = 0.5f, ["vento"] = 0.15f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["cais"] = (new Vector2(440, 850), 76),
        ["oficinas"] = (new Vector2(740, 390), 84),
        ["moinho"] = (new Vector2(800, 1140), 96),
        ["largo"] = (new Vector2(1040, 750), 92),
        ["torre"] = (new Vector2(1470, 390), 92),
    };

    protected override void CriaMapa()
    {
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(1100, 760), new Vector2(1500, 1250));
        var rua = new Vector2[] { new(-120, 700), new(200, 700), new(420, 716), new(720, 700), new(1040, 700), new(1400, 670), new(1700, 640), new(2120, 640) };
        void Rua(float raio, float calcada, params Vector2[] pontos)
        {
            Terreno.Seca(raio, pontos);
            Terreno.Faixa(Terreno.Canal.Estrada, calcada, pontos);
        }
        Rua(70, 50, rua);
        Terreno.Seca(150, new Vector2(-60, 700), new Vector2(120, 700));
        void Patio(float x, float y, float raio)
        {
            Terreno.Seca(raio, new Vector2(x - raio * 0.35f, y), new Vector2(x + raio * 0.35f, y));
            Terreno.Mancha(Terreno.Canal.Estrada, new Vector2(x, y), new Vector2(raio * 1.15f, raio * 0.84f));
        }
        Patio(1040, 690, 176);
        Patio(740, 370, 152);
        Patio(440, 850, 122);
        Patio(800, 1130, 150);
        Patio(1480, 360, 150);
        Patio(1300, 1020, 92);
        Rua(44, 26, new(740, 690), new(730, 560), new(740, 420));
        Rua(44, 26, new(430, 720), new(440, 850));
        Rua(44, 26, new(940, 760), new(880, 900), new(810, 1080));
        Rua(46, 28, new(1420, 670), new(1470, 540), new(1480, 400));
        Terreno.Seca(34, new Vector2(1150, 800), new Vector2(1290, 1000)); // sob a passarela
        Terreno.Monta(this, "grama_vale", "grama_brejo", "laje_ribeira", "terra_estrada", new Color("6fa3b4"), new Color("234a62"));

        Saida(new Vector2(88, 700), Local.LocalParaOeste, new Vector2(836, 402));
        Saida(new Vector2(1912, 640), Local.LocalParaLeste, new Vector2(170, 344));

        CriaPassarela();
        CriaOficinas();
        CriaCaisEMoinho();
        CriaLargo();
        CriaTorre();
        CriaEnchente();
        CriaVegetacao();

        Ambiente.Cintilar(this, new Rect2(0, 100, 2000, 1250), 90);
        Ambiente.Nevoa(this, new Rect2(-60, 300, 2120, 1100), new Color(0.78f, 0.9f, 0.96f, 0.1f), 44, 7f);
    }

    protected override string Superficie(Vector2 ponto) => NaPassarela(ponto) ? "madeira" : base.Superficie(ponto);
    private static bool NaPassarela(Vector2 p) => new Rect2(1190, 820, 64, 160).HasPoint(p);

    private void CriaPassarela() => Passarela(new Rect2I(1190, 816, 2, 5), false);

    private void Reflexo(float x, float y, string folha, int largura, int quadro = 0)
    {
        // O que está na margem aparece na água, de cabeça para baixo e tremendo
        var sprite = Movel(Arte + folha + ".png", new Vector2(x, y), Vector2.Zero, largura, quadro);
        sprite.FlipV = true;
        sprite.Offset = new Vector2(sprite.Offset.X, 0);
        sprite.ZIndex = -3;
        sprite.Modulate = new Color(0.55f, 0.8f, 0.95f, 0.3f);
        var tween = sprite.CreateTween().SetLoops();
        tween.TweenProperty(sprite, "scale:y", 0.94f, 1.3).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(sprite, "scale:y", 1f, 1.5).SetTrans(Tween.TransitionType.Sine);
    }

    private void CriaOficinas()
    {
        Poe("casa_vidreiro", 660, 312, 108, 30, 132, 0);
        Poe("casa_vidreiro", 826, 306, 108, 30, 132, 1);
        Bau(Mundo.ACHADO_ID_COFRE_DO_VIDREIRO, 744, 296, "Abrir o cofre");
        // A veste, entre as duas oficinas
        var cabide = Movel(Arte + "veste_gancho.png", new Vector2(704, 352), new Vector2(12, 6), 24, 0);
        CriaPonto(Mundo.ACHADO_ID_VESTE_DO_VIDREIRO, new Vector2(704, 362), "Olhar a veste", aoRefletir: levada => cabide.RegionRect = new Rect2(levada ? 24 : 0, 0, 24, 40));
        Ponto(Mundo.ACHADO_ID_CANA_DO_VIDREIRO, 648, 330, "Olhar as canas");
        Ponto(Mundo.ACHADO_ID_OFICINA, 826, 326, "Ler a encomenda");
        Poe("espelho", 610, 420, 34, 8, 48, 1);
        Poe("espelho", 872, 420, 34, 8, 48, 2);
        Poe("caixote", 900, 372, 18, 8);
        Ambiente.Luz(this, new Vector2(740, 350), 150f, new Color(0.8f, 0.95f, 1f), 0.35f);
    }

    private void CriaCaisEMoinho()
    {
        Poe("barco", 326, 946);
        Poe("barco", 560, 938);
        Poe("barril", 380, 800, 18, 8);
        Poe("sacos", 506, 806, 22, 8);
        Poe("caixote", 350, 868, 18, 8);

        Poe("casa_vidreiro", 760, 1090, 108, 30, 132, 0);
        var roda = MovelAnimado(Arte + "roda_dagua.png", new Vector2(676, 1108), 72, 5f);
        roda.ZIndex = 0;
        Parede(new Vector2(676, 1102), new Vector2(60, 12));
        Reserva(new Vector2(676, 1090), 50);
        // O sino pequeno, amarrado ao eixo
        var sino = Movel(Arte + "sino.png", new Vector2(702, 1118), Vector2.Zero);
        sino.Scale = new Vector2(0.4f, 0.4f);
        var balanco = sino.CreateTween().SetLoops();
        balanco.TweenProperty(sino, "rotation", 0.3f, 0.8).SetTrans(Tween.TransitionType.Sine);
        balanco.TweenProperty(sino, "rotation", -0.3f, 0.8).SetTrans(Tween.TransitionType.Sine);
        Ponto(Mundo.ACHADO_ID_MOINHO, 706, 1126, "Olhar o sino da roda");
        Reflexo(760, 1240, "casa_vidreiro", 132);
    }

    private void CriaLargo()
    {
        MovelAnimado(Arte + "fonte_praca.png", new Vector2(1040, 660), 160, 7f);
        Parede(new Vector2(1040, 646), new Vector2(140, 40));
        Reserva(new Vector2(1040, 640), 90);
        foreach (var (x, y, q) in new[] { (900f, 612f, 1), (1190f, 616f, 1), (884f, 770f, 2), (1206f, 748f, 1) })
            Poe("espelho", x, y, 34, 8, 48, q);
        Poe("casa_vidreiro", 1240, 560, 108, 30, 132, 1);
        Poe("banco", 980, 800, 44, 8);
        Poe("placa_estrada", 960, 610, 8, 6, 38, 2);

        // Coberto, na ilhota
        Poe("espelho", 1320, 1000, 34, 8, 48, 2);
        Ponto(Mundo.ACHADO_ID_ESPELHO_COBERTO, 1320, 1014, "Levantar o pano");
        Poe("vela", 1286, 1010);
        Poe("vela", 1354, 1010);
        Ambiente.Luz(this, new Vector2(1320, 1000), 80f, new Color(1f, 0.8f, 0.5f), 0.5f);
    }

    private void CriaTorre()
    {
        Poe("torre_sino", Torre.X, Torre.Y, 96, 30);
        _espelho = Poe("espelho", Espelho.X, Espelho.Y, 34, 8, 48, 0);
        // Téo, no vão do alto, de onde não desce
        _teo = MovelAnimado(Arte + "teo.png", Torre + new Vector2(0, 2), 36, 2.4f);
        _teo.SpriteFrames = Acenando();
        _teo.Play();
        _teo.Offset -= new Vector2(0, 168);
        CriaFala(Torre + new Vector2(0, -20), 96);
        Ponto(Mundo.ACHADO_ID_TEO, Torre.X, Torre.Y + 14, "Chamar quem está no alto", true, soltou =>
        {
            _espelho.RegionRect = new Rect2(soltou ? 48 : 0, 0, 48, 66);
            _teo.Visible = !soltou;
        });
        _luz = new Node2D { Visible = false };
        AddChild(_luz);
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(-300, 420));
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(2300, 420));
    }

    private static SpriteFrames Acenando()
    {
        var quadros = Quadros(Arte + "teo.png", 36, 3f);
        quadros.RemoveFrame("default", 1);
        quadros.RemoveFrame("default", 0);
        return quadros;
    }

    // A água sobre a estrada do leste: quem barra é o Motor; isto só mostra por quê
    private void CriaEnchente()
    {
        var (a, b) = (Coberta.Position, Coberta.End);
        _enchente = new Polygon2D
        {
            Polygon = new[] { a + new Vector2(30, 0), new Vector2(b.X, a.Y), b, new Vector2(a.X, b.Y), a + new Vector2(-16, 90) },
            Color = new Color("3f7488", 0.86f),
            ZIndex = -2,
        };
        AddChild(_enchente);
        Ambiente.Cintilar(_enchente, Coberta, 16);
    }

    // O espelho gira, e a água da estrada desce
    public void ViraEspelho()
    {
        Som.Toca(this, "giro_espelho", -3f);
        Efeitos.Anel(this, Espelho + new Vector2(0, -40), 60f, 0.8, new Color(1f, 0.92f, 0.66f), 4f);
        _enchente.Visible = true;
        _enchente.Modulate = Colors.White;
        _enchente.CreateTween().TweenProperty(_enchente, "modulate:a", 0f, 2.4);
    }

    private void CriaVegetacao()
    {
        Borda(_ => ("pinheiro", 80, 0), 74);
        Semeia(51, 74, 12, p => Terreno.Valor(Terreno.Canal.Agua, p) < 0.2f && !NaPassarela(p) ? 0.35f : 0f, (p, n) =>
        {
            if (n < 300)
                Poe("arbusto", p.X, p.Y, 26, 6, 40, n % 2);
            else
                Tufo("juncos", p, 26, 1f);
        });
        Semeia(52, 27, -30, p => Terreno.Valor(Terreno.Canal.Agua, p) is > 0.42f and < 0.75f && !NaPassarela(p) ? 0.34f : 0f, (p, n) => Tufo("juncos", p, 26, 0.9f + n % 4 * 0.15f), true);
        Semeia(53, 60, -20, p => Terreno.Valor(Terreno.Canal.Agua, p) > 0.9f ? 0.22f : 0f, (p, n) => Movel(Arte + "nenufar.png", p, Vector2.Zero, 22, n % 4 == 0 ? 1 : 0).ZIndex = -2, true);
        // Telhados do que ficou por baixo
        foreach (var (x, y) in new[] { (240f, 420f), (1080f, 380f), (1120f, 1240f), (1660f, 940f), (1500f, 1190f), (420f, 1190f) })
        {
            var casa = Poe("casa_vidreiro", x, y, 0, 0, 132, (int)x % 2);
            casa.RegionRect = new Rect2(casa.RegionRect.Position, new Vector2(132, 62)); // só o telhado
            casa.Offset = new Vector2(casa.Offset.X, -62);
        }
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool livre = partida.Jogador.Fez(Mundo.ACHADO_ID_TEO);
        _luz.Visible = livre;
        if (!livre || _enchente.Modulate.A >= 1f)
            _enchente.Visible = !livre;
        DefineFala(livre ? "" : partida.Impedido(Mundo.AchadoPorID(Mundo.ACHADO_ID_TEO)) ? "Ei! Aqui em cima!\nCuidado, um deles é você!" : "Já foram? Todos? Conte de novo!");
    }
}
