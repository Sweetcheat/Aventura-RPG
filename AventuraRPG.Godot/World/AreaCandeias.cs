using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* A Rua das Candeias: a rua que se recusou a apagar as luzes, atrás do tapume. Sobe em
   curvas, de fila em fila de casas fechadas, até o largo da casa alta. Os lampiões estão
   apagados; vencido o Mestre da Ronda, não há mais quem os apague. */
public partial class AreaCandeias : AreaAberta
{
    public AreaCandeias(Local local) : base(local) { }

    private const float FilaA = 1820, FilaB = 1360, FilaC = 880, FilaD = 330;
    private static readonly Vector2 Torre = new(600, FilaD);

    private readonly List<(AnimatedSprite2D Aceso, Sprite2D Apagado, Node2D Luz)> _lampioes = new();

    protected override Vector2 Tamanho => new Vector2(1200, 2140);
    protected override Vector2 PosicaoSpawn => new Vector2(600, 2030);
    protected override Rect2 LimitesCamera => new Rect2(0, 20, 1200, 2170);
    protected override Color Luz => new Color(0.46f, 0.46f, 0.70f);
    protected override float Lanterna => 0.75f;
    protected override string Superficie(Vector2 ponto) => "pedra";
    public override string Musica => "candeias";
    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.4f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["entrada"] = (new Vector2(860, 1900), 66),
        ["oficinas"] = (new Vector2(780, 1480), 90),
        ["pátio"] = (new Vector2(330, 1490), 90),
        ["beco"] = (new Vector2(330, 1010), 80),
        ["arcada"] = (new Vector2(850, 1010), 96),
        ["largo"] = (new Vector2(600, 510), 90),
    };

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 100, new(600, 2260), new(620, 1970), new(930, 1890), new(935, 1700), new(800, 1490), new(300, 1490), new(230, 1250), new(330, 1020), new(860, 1010), new(875, 780), new(620, 560), new(600, 360));
        Terreno.Monta(this, "chao_cidade", "calcada_vila", "laje_cidade", "terra_estrada", Colors.White, Colors.White);

        Saida(new Vector2(600, 2092), Local.LocalParaSul, new Vector2(214, 650));
        Saida(new Vector2(600, FilaD + 26), Local.LocalParaNorte, new Vector2(256, 268));

        // Três filas de casas, cada uma aberta num lado só
        Fila(FilaA, 860, 1010, 1);
        Fila(FilaB, 150, 312, 2);
        Fila(FilaC, 800, 950, 0);
        foreach (var (x, q) in new[] { (58f, 1), (174f, 0), (290f, 2), (406f, 1), (794f, 0), (910f, 2), (1026f, 1), (1142f, 0) })
            Poe("casa_apagada", x, FilaD - 10, 116, 190, 116, q);
        Poe("casa_janela", Torre.X, Torre.Y, 96, 60);
        Parede(new Vector2(600, FilaD - 110), new Vector2(330, 150));
        AreaFarol.Pisca(this, Torre + new Vector2(0, -190), new Vector2(-400, 60));
        Ambiente.Luz(this, Torre + new Vector2(0, -160), 200f, new Color(1f, 0.84f, 0.56f), 0.7f);

        foreach (var (x, y) in new[] { (420f, 1960f), (1080f, 1930f), (560f, 1420f), (1090f, 1560f), (110f, 1560f), (560f, 960f), (1100f, 950f), (110f, 960f), (330f, 430f), (870f, 430f), (330f, 640f), (1040f, 640f) })
            Lampiao(new Vector2(x, y));

        Poe("tapume", 470, 2070, 116, 10, 132);
        Poe("tapume", 730, 2070, 116, 10, 132);
        Poe("placa_praca", 760, 1866, 20, 6);
        Ponto(Mundo.ACHADO_ID_EDITAL, 760, 1882, "Ler o edital");
        Poe("bancada", 640, 1382, 70, 10);
        Ponto(Mundo.ACHADO_ID_OFICINA_DE_ABEL, 640, 1400, "Entrar na oficina de Abel");
        Poe("mesa", 420, 1382, 40, 14);
        Ponto(Mundo.ACHADO_ID_DIARIO_DA_RUA, 420, 1398, "Abrir o caderno");
        Poe("armeiro", 1040, 900, 42, 10);
        Ponto(Mundo.ACHADO_ID_ARMARIO_DA_RONDA, 1040, 916, "Abrir o armário da ronda");
        Poe("mesa_festa", 210, 620, 90, 20);
        Ponto(Mundo.ACHADO_ID_MESA_DO_JANTAR, 210, 638, "Olhar a mesa posta");
        foreach (var (x, y) in new[] { (300f, 1890f), (1090f, 1420f), (150f, 1090f), (700f, 910f), (1080f, 480f) })
            Poe("caixote", x, y, 18, 8);
        foreach (var (x, y) in new[] { (240f, 1960f), (980f, 1420f), (470f, 1090f), (1000f, 520f) })
            Poe("barril", x, y, 18, 8);
        Poe("carroca", 200, 2060, 70, 14);

        Ambiente.Particulas(this, new Rect2(0, 0, Tamanho), new Color(0.85f, 0.85f, 1f, 0.35f), 70, new Vector2(3, 2));
        Ambiente.Nevoa(this, new Rect2(0, 300, 1200, 1800), new Color(0.6f, 0.62f, 0.9f, 0.08f), 50, 4f);
    }

    // De ponta a ponta, menos a passagem
    private void Fila(float y, float de, float ate, int semente)
    {
        void Trecho(float inicio, float fim)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((fim - inicio) / 116f));
            float passo = (fim - inicio) / n;
            for (int i = 0; i < n; i++)
                Poe("casa_apagada", Mathf.Round(inicio + passo * (i + 0.5f)), y, 0, 0, 116, (i * 2 + semente) % 3);
            Parede(new Vector2((inicio + fim) / 2, y - 92), new Vector2(fim - inicio, 184));
        }
        Trecho(-20, de);
        Trecho(ate, 1220);
    }

    private void Lampiao(Vector2 onde)
    {
        Parede(onde - new Vector2(0, 3), new Vector2(10, 6));
        var apagado = Movel(Arte + "lampiao.png", onde, Vector2.Zero, 24, 2);
        var aceso = MovelAnimado(Arte + "lampiao.png", onde, 24, 4f, 2);
        var luz = new Node2D();
        AddChild(luz);
        Ambiente.Brilho(luz, onde - new Vector2(0, 46), 36f, new Color(1f, 0.7f, 0.35f, 0.4f), true);
        Ambiente.Luz(luz, onde - new Vector2(0, 20), 150f, new Color(1f, 0.77f, 0.48f), 0.85f);
        _lampioes.Add((aceso, apagado, luz));
    }

    public bool Acesos => _lampioes.All(l => l.Aceso.Visible);

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool livre = partida.Jogador.Fez(Mundo.FEITO_ID_MESTRE_DA_RONDA);
        foreach (var (aceso, apagado, luz) in _lampioes)
        {
            aceso.Visible = luz.Visible = livre;
            apagado.Visible = !livre;
        }
    }
}
