using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* A Estrada Velha: o primeiro mapa além da Floresta. De oeste a leste, a estrada
   de pedra que ligava o povoado ao resto do mundo, e o que restou de quem a usava.
   Perto do povoado o capim ainda tem cor; passado o marco da légua, não. A
   estrada orienta: tudo o que não é ela (as covas, o açude, a capela, a
   encruzilhada) se vê dela ou de uma trilha que sai dela. */
public partial class AreaEstrada : AreaAberta
{
    public AreaEstrada(Local local) : base(local) { }

    protected override Vector2 Tamanho => new Vector2(2400, 1500);
    protected override Vector2 PosicaoSpawn => new Vector2(180, 752);
    // Dia encoberto: a luz não vem de lugar nenhum
    protected override Color Luz => new Color(0.86f, 0.88f, 0.94f);
    public override string Musica => "estrada";
    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.75f, ["passaros"] = 0.06f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    private static readonly Vector2[] Estrada = { new(-120, 752), new(90, 752), new(270, 745), new(520, 672), new(800, 690), new(1050, 812), new(1340, 836), new(1600, 726), new(1880, 640), new(2140, 660), new(2520, 652) };
    private static readonly Vector2[] ParaOSul = { new(1090, 830), new(1130, 960), new(1080, 1120), new(1160, 1290), new(1168, 1620) };
    private static readonly Vector2[] ParaACapela = { new(1420, 826), new(1470, 680), new(1390, 520), new(1420, 330) };
    private static readonly Vector2[] ParaOAcude = { new(420, 720), new(400, 880), new(330, 1000) };

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["carcaça"] = (new Vector2(560, 800), 36),
        ["campo"] = (new Vector2(810, 380), 100),
        ["caravana"] = (new Vector2(1060, 745), 84),
        ["praga"] = (new Vector2(1500, 1120), 96),
        ["açude"] = (new Vector2(300, 1090), 74),
        ["capela"] = (new Vector2(1420, 300), 96),
        ["barreira"] = (new Vector2(2010, 640), 88),
    };

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 38, Estrada);
        Terreno.Faixa(Terreno.Canal.Terra, 50, Estrada);
        Terreno.Faixa(Terreno.Canal.Terra, 26, ParaOSul);
        Terreno.Faixa(Terreno.Canal.Terra, 20, ParaACapela);
        Terreno.Faixa(Terreno.Canal.Terra, 17, ParaOAcude);
        Terreno.Faixa(Terreno.Canal.Terra, 15, new Vector2(720, 680), new Vector2(690, 520), new Vector2(660, 400));
        Terreno.Faixa(Terreno.Canal.Terra, 17, new Vector2(1130, 960), new Vector2(1300, 1040), new Vector2(1480, 1090));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(1500, 1110), new Vector2(150, 90));
        // Depois do marco, o capim perde a cor; em volta dele, o verde resiste
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(1750, 760), new Vector2(1010, 1150));
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(650, 380), new Vector2(110, 70));
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(250, 1240), new Vector2(190, 110));
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(400, 1300), new Vector2(130, 80));
        Terreno.Monta(this, "grama_estrada", "grama_cinza", "calcada_estrada", "terra_estrada", new Color("6f9088"), new Color("2f4c58"));

        Saida(new Vector2(90, 752), Local.LocalParaOeste, new Vector2(690, 215));
        Saida(new Vector2(2312, 656), Local.LocalParaLeste, new Vector2(165, 330));
        Saida(new Vector2(1166, 1410), Local.LocalParaSul, new Vector2(800, 165));

        CriaMarco();
        CriaCaravana();
        CriaCovas();
        CriaCapela();
        CriaEncruzilhada();
        CriaAcude();
        CriaBarreira();
        CriaVegetacao();

        Ambiente.Particulas(this, new Rect2(0, 0, Tamanho), new Color(0.95f, 0.93f, 0.85f, 0.4f), 90, new Vector2(20, 3));
        Ambiente.Nevoa(this, new Rect2(1100, 0, 1400, 1500), new Color(0.82f, 0.85f, 0.92f, 0.10f), 40, 12f);
    }

    private void CriaMarco()
    {
        Poe("marco", 700, 628, 24, 8);
        Ponto(Mundo.ACHADO_ID_MARCO, 700, 640, "Examinar o marco");
        // O primeiro encontro: dois lobos sobre um boi
        Poe("carcaca", 560, 812).ZIndex = -1;
        Poe("placa_estrada", 182, 712, 8, 6, 38, 0);
        Poe("placa_estrada", 330, 704, 8, 6, 38, 3);
        Poe("roda", 430, 634);
    }

    // Os lobos moram na caravana
    private void CriaCaravana()
    {
        Poe("carroca_coberta", 1010, 742, 84, 16, 104, 0);
        Poe("carroca_coberta", 1160, 690, 84, 16, 104, 0, true);
        Bau(Mundo.ACHADO_ID_BAU_DA_CARAVANA, 1090, 684, "Abrir o baú");
        Ponto(Mundo.ACHADO_ID_CARAVANA, 956, 746, "Ler o livro da caravana");
        Poe("caixote", 928, 730, 18, 8);
        Poe("sacos", 1236, 716, 22, 8);
        Poe("barril", 1254, 700, 18, 8);
        Poe("roda", 1120, 890);
        Poe("ossos", 940, 860).ZIndex = -1;
        Poe("ossos", 1190, 780).ZIndex = -1;
        Poe("fogueira_apagada", 1080, 900).ZIndex = -1;
    }

    private void CriaCovas()
    {
        Poe("covas", 610, 392, 26, 8, 34, 0);
        Poe("covas", 656, 386, 26, 8, 34, 0);
        Poe("covas", 704, 394, 0, 0, 34, 1);
        Ponto(Mundo.ACHADO_ID_COVAS, 700, 404, "Examinar as covas");
        Poe("arvore_morta", 560, 356, 18, 8, 140, 0);
    }

    private void CriaCapela()
    {
        Poe("capela", 1420, 172, 128, 14);
        Poe("ruina_parede", 1316, 214, 62, 12, 70, 1, true);
        Poe("ruina_parede", 1300, 330, 62, 12, 70, 2);
        Poe("ruina_parede", 1530, 206, 62, 12, 70, 1);
        Poe("ruina_parede", 1552, 318, 62, 12, 70, 0);
        Poe("ruina_parede", 1548, 408, 62, 12, 70, 2);
        Poe("altar", 1420, 210, 42, 10);
        Ponto(Mundo.ACHADO_ID_CAPELA, 1420, 224, "Ler a parede");
        foreach (var (x, y) in new[] { (1366f, 268f), (1476f, 270f), (1370f, 340f) })
            Poe("banco", x, y, 40, 8);
        Poe("ossos", 1450, 350).ZIndex = -1;
        Ambiente.Feixe(this, new[] { new Vector2(1408, 60), new Vector2(1440, 60), new Vector2(1480, 300), new Vector2(1370, 300) }, new Color(1f, 0.96f, 0.8f, 0.18f), new Color(1f, 0.96f, 0.8f, 0f));
    }

    // Uma casa de fazenda que os ratos herdaram
    private void CriaEncruzilhada()
    {
        Poe("placa_estrada", 1132, 878, 8, 6, 38, 2);
        Poe("placa_estrada", 1210, 772, 8, 6, 38, 0);
        Poe("casa_vazia", 1500, 1040, 108, 30, 132, 1);
        Poe("sacos", 1404, 1064, 22, 8);
        Poe("caixote", 1590, 1060, 18, 8);
        Poe("barril", 1612, 1072, 18, 8);
        Poe("varal", 1650, 1150, 80, 6);
        Poe("poco", 1370, 1180, 40, 16);
        CriaEspantalhos();
    }

    // Uma lavoura inteira de espantalhos, todos virados para o mesmo lado: o da
    // Cidade. Ninguém explica
    private void CriaEspantalhos()
    {
        for (int fila = 0; fila < 4; fila++)
            for (int i = 0; i < 5; i++)
                if ((fila * 5 + i) % 7 != 3)
                    Poe("espantalho", 1880 + i * 74 + fila % 2 * 34, 1060 + fila * 84, 10, 6, 34, 0);
        // E o que restou de uma casa, do outro lado da estrada
        Poe("ruina_parede", 1880, 262, 62, 12, 70, 0);
        Poe("ruina_parede", 1950, 262, 62, 12, 70, 1);
        Poe("ruina_parede", 1868, 366, 62, 12, 70, 2);
        Poe("ruina_parede", 2010, 372, 62, 12, 70, 2);
        Poe("cama", 1900, 300, 26, 8);
        Poe("comoda", 1956, 290, 26, 8);
        Poe("roda", 2060, 290);
        Poe("poco", 2120, 330, 40, 16);
    }

    private void CriaAcude()
    {
        Ponto(Mundo.ACHADO_ID_ACUDE, 150, 1090, "Examinar a sacola");
        Poe("sacos", 150, 1080, 22, 8);
        Poe("tronco_caido", 420, 1170, 66, 12);
        foreach (var (x, y, q) in new[] { (210f, 1230f, 0), (290f, 1262f, 1), (240f, 1290f, 0), (390f, 1310f, 1) })
            Movel(Arte + "nenufar.png", new Vector2(x, y), Vector2.Zero, 22, q).ZIndex = -2;
        foreach (var (x, y) in new[] { (90f, 1170f), (118f, 1158f), (440f, 1232f), (468f, 1246f), (350f, 1180f), (76f, 1190f), (520f, 1290f) })
            Tufo("juncos", new Vector2(x, y), 26, 1.2f);
        Ambiente.Cintilar(this, new Rect2(120, 1190, 380, 110), 10);
    }

    // Quem ficou por último tentou fechar a estrada. O que vinha não usava a estrada
    private void CriaBarreira()
    {
        Poe("barricada", 1900, 596, 66, 12, 0, 0);
        Poe("barricada", 1918, 720, 66, 12, 0, 0, true);
        Poe("barricada", 2080, 580, 66, 12, 0, 0);
        Poe("barricada", 2096, 726, 66, 12, 0, 0, true);
        Poe("carroca_coberta", 2010, 556, 84, 16, 104, 0);
        Poe("caixote", 1990, 716, 18, 8);
        Poe("barril", 1968, 722, 18, 8);
        Poe("tenda", 2110, 520, 60, 12);
        Poe("fogueira_apagada", 2170, 560).ZIndex = -1;
        Poe("placa_estrada", 2230, 610, 8, 6, 38, 0);
    }

    private void CriaVegetacao()
    {
        // Perto do povoado, árvores com folhas; para leste, cada vez mais nuas
        Borda(p => p.X < 900 ? ArvoreRala(p) : ArvoreMorta(p), 78);
        float Seco(Vector2 p) => Mathf.Clamp((p.X - 500) / 900f, 0f, 1f);
        Semeia(7, 120, 34, p => 0.34f, (p, n) =>
        {
            if (n < Seco(p) * 700)
                Poe("arvore_morta", p.X, p.Y, 18, 8, 140, n % 2);
            else
                Poe("arvore_rala", p.X, p.Y, 14, 8, 112, Seco(p) > 0.5f ? 1 : n % 2, n % 3 == 0);
        });
        Semeia(8, 86, 14, p => 0.3f, (p, n) =>
        {
            if (n < 550)
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, Seco(p) > 0.4f ? 1 : 0, n % 2 == 0);
            else if (n < 800)
                Poe("pedra", p.X, p.Y, 34, 10, 46, n % 2);
            else
                Poe("espinheiro", p.X, p.Y, 36, 8);
        });
        Semeia(9, 40, 0, p => 0.36f - 0.24f * Seco(p), (p, n) => Tufo("capim", p, 26, 0.8f + n % 5 * 0.1f));
        Semeia(10, 34, 0, p => 0.12f - 0.1f * Seco(p), (p, n) => Movel(Arte + "flores_praca.png", p, Vector2.Zero, 16, n % 9).ZIndex = -1);
    }
}
