using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* A Ladeira da Névoa: de Campanário ao fundo do vale. A estrada desce em zigue-zague
   por degraus de rocha, e uma corda desce com ela, de poste em poste: é o que orienta
   quem não vê vinte passos. A névoa rareia conforme se desce, e a luz do farol, no
   canto de baixo, cresce. Fora da corda, três desvios: o fogo da caravana, a pedreira e
   a ermida. */
public partial class AreaLadeira : AreaAberta
{
    public AreaLadeira(Local local) : base(local) { }

    protected override Vector2 Tamanho => new Vector2(1700, 2000);
    protected override Vector2 PosicaoSpawn => new Vector2(170, 262);
    protected override Color Luz => new Color(0.74f, 0.80f, 0.88f);
    protected override float Lanterna => 0.4f;
    public override string Musica => "ladeira";
    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.55f, ["agua"] = 0.08f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    private static readonly Vector2[] Estrada =
    {
        new(-120, 262), new(90, 262), new(420, 250), new(900, 300), new(1320, 400), new(1420, 580), new(1180, 730), new(700, 800),
        new(330, 890), new(250, 1070), new(480, 1210), new(900, 1250), new(1300, 1330), new(1430, 1520), new(1280, 1680), new(1420, 1800), new(1610, 1812), new(1820, 1812),
    };

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["curva"] = (new Vector2(860, 300), 60),
        ["terraço"] = (new Vector2(1130, 730), 84),
        ["acampamento"] = (new Vector2(380, 690), 80),
        ["pedreira"] = (new Vector2(1500, 1130), 88),
        ["ermida"] = (new Vector2(250, 1600), 104),
        ["pedágio"] = (new Vector2(1290, 1660), 92),
    };

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 34, Estrada);
        Terreno.Faixa(Terreno.Canal.Terra, 48, Estrada);
        Terreno.Faixa(Terreno.Canal.Terra, 18, new(620, 812), new(500, 740), new(360, 660));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(350, 660), new Vector2(120, 62));
        Terreno.Faixa(Terreno.Canal.Terra, 20, new(1220, 1300), new(1380, 1230), new(1520, 1120));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(1520, 1110), new Vector2(150, 90));
        Terreno.Faixa(Terreno.Canal.Terra, 18, new(300, 1120), new(210, 1250), new(230, 1420));
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(500, 200), new Vector2(1100, 520));   // no alto, ainda a cor de Campanário
        Terreno.Monta(this, "grama_vale", "grama_cinza", "calcada_estrada", "terra_estrada", Colors.White, Colors.White);

        Saida(new Vector2(90, 262), Local.LocalParaOeste, new Vector2(1756, 700));
        Saida(new Vector2(1612, 1812), Local.LocalParaLeste, new Vector2(170, 402));

        // Os degraus: rocha de lado a lado, aberta onde a estrada dobra
        Barranco(0, 1184, 540);
        Barranco(512, 1700, 1010);
        Barranco(0, 1120, 1390);

        CriaCorda();
        CriaAcampamento();
        CriaPedreira();
        CriaErmida();
        CriaPedagio();
        CriaMirante();
        CriaVegetacao();

        // Densa em cima, rala embaixo
        for (int faixa = 0; faixa < 4; faixa++)
            Ambiente.Nevoa(this, new Rect2(-60, -40 + faixa * 500, 1820, 520), new Color(0.84f, 0.88f, 0.94f, 0.24f - 0.05f * faixa), 46 - faixa * 8, 8f);
        LuzDistante(new Vector2(1668, 1960), 60f);
    }

    // Uma linha de rocha entre dois x: vê-se por cima, não se passa
    private void Barranco(float de, float ate, float y)
    {
        for (float x = de; x < ate; x += 64)
            Movel(Arte + "barranco.png", new Vector2(x + 32, y), Vector2.Zero, 64, Variacao((int)x, (int)y, 3));
        Parede(new Vector2((de + ate) / 2, y - 14), new Vector2(ate - de, 28));
        for (float x = de; x <= ate; x += 40)
            Reserva(new Vector2(x, y - 14), 34);
    }

    // Postes ao longo da estrada, do lado do vale, e a corda que pende entre eles
    private void CriaCorda()
    {
        var curva = Terreno.Curva(Estrada);
        var postes = new List<Vector2>();
        float falta = 0;
        for (int i = 1; i + 1 < curva.Count; i++)
        {
            var (a, b) = (curva[i], curva[i + 1]);
            var lado = (b - a).Normalized().Orthogonal() * -52f;
            for (; falta < a.DistanceTo(b); falta += 104)
            {
                var p = (a.MoveToward(b, falta) + lado).Round();
                if (p.X > 150 && p.X < 1560)
                    postes.Add(p);
            }
            falta -= a.DistanceTo(b);
        }
        for (int i = 0; i < postes.Count; i++)
        {
            Poe("poste_corda", postes[i].X, postes[i].Y, 6, 5);
            if (i == 0 || postes[i].DistanceTo(postes[i - 1]) > 150)
                continue;
            var (de, ate) = (postes[i - 1] + new Vector2(0, -31), postes[i] + new Vector2(0, -31));
            var corda = new Line2D { Width = 2f, DefaultColor = new Color("cdb68a"), ZIndex = 2 };
            for (int k = 0; k <= 8; k++)
                corda.AddPoint((de.Lerp(ate, k / 8f) + new Vector2(0, 9f * Mathf.Sin(k / 8f * Mathf.Pi))).Round());
            AddChild(corda);
        }
        Ponto(Mundo.ACHADO_ID_CORDA, 470, 210, "Examinar a corda");
        Poe("placa_estrada", 196, 214, 8, 6, 38, 1);
    }

    // Sete pedras e a oitava
    private void CriaAcampamento()
    {
        var fogo = new Vector2(300, 650);
        Poe("fogueira_apagada", fogo.X, fogo.Y).ZIndex = -1;
        for (int i = 0; i < 7; i++)
        {
            var p = fogo + new Vector2(Mathf.Cos(i * Mathf.Tau / 7) * 52, Mathf.Sin(i * Mathf.Tau / 7) * 30);
            Movel(Arte + "pedra_rio.png", p, Vector2.Zero, 17, 0);
        }
        Movel(Arte + "pedra_rio.png", fogo + new Vector2(-96, 34), Vector2.Zero, 17, 0);
        Reserva(fogo, 90);
        Poe("tenda", 190, 640, 60, 12);
        Poe("sacos", 250, 600, 22, 8);
        Ponto(Mundo.ACHADO_ID_ACAMPAMENTO, fogo.X, fogo.Y + 10, "Olhar o fogo apagado");
    }

    private void CriaPedreira()
    {
        foreach (var (x, y, q) in new[] { (1400f, 1080f, 0), (1640f, 1100f, 1), (1636f, 1190f, 0), (1420f, 1190f, 1) })
            Poe("pedra", x, y, 38, 12, 46, q);
        Poe("carroca", 1450, 1070, 60, 14);
        Poe("roda", 1600, 1220);
        Poe("ruina_parede", 1560, 1060, 62, 12, 70, 2);
        Bau(Mundo.ACHADO_ID_PEDREIRA, 1610, 1140, "Abrir o caixote");
    }

    // Uma capela sem teto, forrada de asas
    private void CriaErmida()
    {
        Poe("capela", 230, 1500, 128, 14).Modulate = new Color(0.92f, 0.88f, 0.78f);
        Ponto(Mundo.ACHADO_ID_ERMIDA, 230, 1516, "Entrar na ermida");
        Reserva(new Vector2(230, 1500), 150);
        var sorteio = new Random(5);
        for (int i = 0; i < 26; i++)
        {
            var traca = MovelAnimado(Arte + "traca.png", new Vector2(172 + sorteio.Next(116), 1500), 32, 1.5f + i % 4 * 0.4f, 2);
            traca.Offset += new Vector2(0, -8 - sorteio.Next(58));
            traca.Scale = new Vector2(0.5f, 0.5f);
            traca.Offset *= new Vector2(1, 1.6f);
        }
        Ambiente.Luz(this, new Vector2(230, 1470), 120f, new Color(1f, 0.86f, 0.6f), 0.5f);
        foreach (float x in new[] { 150f, 312f })
            Poe("vela", x, 1512);
    }

    private void CriaPedagio()
    {
        for (int parte = 0; parte < 4; parte++)
            Poe("cancela", 1420 + parte * 28, 1742, 0, 0, 28, parte);
        Poe("barricada", 1150, 1600, 66, 12);
        Poe("barricada", 1430, 1640, 66, 12, 0, 0, true);
        Poe("casa_vazia", 1530, 1700, 108, 30, 132, 1);
        Ponto(Mundo.ACHADO_ID_PEDAGIO, 1530, 1720, "Ler o caderno do pedágio");
        MovelAnimado(Arte + "braseiro.png", new Vector2(1350, 1770), 26, 9f);
        Reserva(new Vector2(1350, 1770), 24);
        Ambiente.Luz(this, new Vector2(1350, 1754), 110f, new Color(1f, 0.72f, 0.4f), 0.8f);
        Poe("placa_estrada", 1590, 1760, 8, 6, 38, 0);
    }

    // À beira do degrau, de onde se atira na estrada: o poste do arco e três estacas
    private void CriaMirante()
    {
        var poste = Poe("posto_arco", 780, 936, 10, 6, 26);
        foreach (float x in new[] { 690f, 590f, 480f })
            Poe("posto_arco", x, 940, 0, 0, 26, 2);
        Ponto(Mundo.ACHADO_ID_ARCO_DA_SENTINELA, 780, 950, "Examinar o arco", aoRefletir: feito => poste.RegionRect = new Rect2(feito ? 26 : 0, 0, 26, 46));
    }

    private void CriaVegetacao()
    {
        Borda(p => p.Y < 700 ? ArvoreMorta(p) : ("pinheiro", 80, 0), 78);
        Semeia(31, 96, 22, _ => 0.36f, (p, n) =>
        {
            bool alto = p.Y < 700;
            if (n < 380)
                Poe(alto ? "arvore_morta" : "pinheiro", p.X, p.Y, 16, 8, alto ? 140 : 80, n % 2);
            else if (n < 700)
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, 1, n % 2 == 0);
            else
                Poe("pedra", p.X, p.Y, 34, 10, 46, n % 2);
        });
        Semeia(32, 40, 0, _ => 0.3f, (p, n) => Tufo(p.Y < 900 ? "capim" : "juncos", p, 26, 0.8f + n % 5 * 0.1f));
    }
}
