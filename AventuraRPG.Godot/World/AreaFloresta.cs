using System.Collections.Generic;
using Godot;
using Motor;

/* A Floresta: área do Local CAMPO_DAS_ARANHAS do Motor (nome "Floresta") —
   mata fechada com a Aranha gigante (Local.MonstroVivoAqui do Motor,
   representada pelo Inimigo2D) e uma saída oeste que leva à Ponte
   (LocalParaOeste do grafo do Motor).
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   noite. O jogador só enxerga bem o que a própria luz alcança; o resto é
   azul e névoa, com olhos que piscam além das árvores. A trilha passa por um
   acampamento abandonado e se desfaz diante do covil: a teia no chão, os
   casulos e os ovos. O meio fica livre de colisões: é onde a Aranha persegue
   o jogador. */
public partial class AreaFloresta : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 600);

    private const string Arte = "res://assets/arte/";

    private static readonly Vector2 Covil = new Vector2(500, 300);

    public AreaFloresta(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, TamanhoArea.Y / 2);

    // Noite: azul fundo; a lanterna do jogador abre um círculo quente
    protected override Color Luz => new Color(0.38f, 0.43f, 0.66f);
    protected override float Lanterna => 1.1f;

    protected override Rect2 LimitesCamera => new Rect2(-80, -110, 960, 790);

    protected override string Superficie(Vector2 ponto) => ponto.X < 330 && Mathf.Abs(ponto.Y - 300) < 32 ? "terra" : "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["mata"] = 0.8f, ["vento"] = 0.4f, ["agua"] = 0.05f };
    public override string Musica => "mata";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    // A Aranha gigante (MonstrosVivosAqui do Motor) fica no meio da mata, longe da porta
    protected override List<Vector2> PosicoesInimigos => new List<Vector2>
    {
        Covil,
    };

    protected override void CriaCenario()
    {
        // Personagens, árvores e objetos são desenhados na ordem da posição Y
        // (chão e teia do covil ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaChao();
        CriaMata();
        CriaAcampamento();
        CriaCovil();
        CriaAtmosfera();
        CriaPassagem();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita

        // Saída: porta oeste -> LocalParaOeste (Ponte); entrada na Ponte na extremidade leste
        var saida = CriaSaida(new Vector2(100, 300), Local.LocalParaOeste);
        saida.PosicaoEntradaDestino = new Vector2(700, 150);

        // Além do covil, a leste -> LocalParaLeste (Estrada Velha)
        CriaSaida(new Vector2(745, 215), Local.LocalParaLeste).PosicaoEntradaDestino = new Vector2(180, 752);
    }

    // A trilha recomeça depois do covil. Enquanto a Aranha não foi vencida, a teia
    // a fecha; depois, um casulo se abre junto dela. Longe do covil o bastante para
    // passar sem acordar a que voltou
    private void CriaPassagem()
    {
        var trilha = CriaCamada("TrilhaLeste", Arte + "trilha_floresta.png", new Vector2I(0, 0), new Vector2I(1, 0));
        trilha.ZIndex = -3;
        trilha.Position = new Vector2(0, -9);
        trilha.Modulate = new Color(0.85f, 0.95f, 0.85f, 0.8f);
        for (int coluna = 22; coluna < 29; coluna++)
            for (int i = 0; i < 2; i++)
                trilha.SetCell(new Vector2I(coluna, 6 + i), 0, new Vector2I(i, 0));
        // Lá fora ainda é dia
        Ambiente.Feixe(this, new[] { new Vector2(880, 150), new Vector2(880, 290), new Vector2(700, 250), new Vector2(700, 190) }, new Color(0.9f, 0.92f, 1f, 0.3f), new Color(0.9f, 0.92f, 1f, 0f));
        Ambiente.Luz(this, new Vector2(800, 220), 130f, new Color(0.85f, 0.9f, 1f), 0.7f);
        foreach (float x in new[] { 760f, 792f })
        {
            var teia = Movel(Arte + "teia_vao.png", new Vector2(x, 262), Vector2.Zero);
            _teia.Add(teia);
        }

        var bolsa = Movel(Arte + "bolsa_mensageiro.png", new Vector2(612, 214), Vector2.Zero, 46, 0);
        CriaPonto(Mundo.ACHADO_ID_MENSAGEIRO, new Vector2(612, 216), "Examinar o casulo aberto",
            aoRefletir: feito => bolsa.RegionRect = new Rect2(feito ? 46 : 0, 0, 46, 38));
        _bolsa = bolsa;
    }

    private readonly List<Sprite2D> _teia = new();
    private Sprite2D _bolsa;

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool venceu = partida.Jogador.DerrotouAranha;
        _bolsa.Visible = venceu;
        foreach (var teia in _teia)
            teia.Visible = !venceu;
    }

    private void CriaChao()
    {
        var tiles = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var chao = CriaCamada("Chao", Arte + "chao_floresta.png", tiles);
        chao.ZIndex = -4;
        for (int coluna = -4; coluna < 29; coluna++)
            for (int linha = -5; linha < 23; linha++)
                chao.SetCell(new Vector2I(coluna, linha), 0, tiles[Variacao(coluna, linha, 4)]);
        // A trilha se apaga antes do covil: cada trecho mais fraco que o anterior
        foreach (var (de, ate, forca) in new[] { (-4, 5, 1f), (6, 7, 0.75f), (8, 8, 0.5f), (9, 9, 0.3f), (10, 10, 0.15f) })
        {
            var trilha = CriaCamada("Trilha", Arte + "trilha_floresta.png", tiles[0], tiles[1]);
            trilha.ZIndex = -3;
            trilha.Position = new Vector2(0, -20); // centrada na saída (y 300)
            trilha.Modulate = new Color(0.85f, 0.95f, 0.85f, forca);
            for (int coluna = de; coluna <= ate; coluna++)
                for (int i = 0; i < 2; i++)
                    trilha.SetCell(new Vector2I(coluna, 9 + i), 0, tiles[i]);
        }
    }

    private void CriaMata()
    {
        // Muro de pinheiros além dos limites, em duas filas (aberto na trilha)
        for (int fila = 0; fila < 2; fila++)
            for (float x = -70 + fila * 30; x < 890; x += 58)
            {
                int sorte = Variacao((int)x, fila, 5);
                Movel(Arte + "pinheiro.png", new Vector2(x + sorte * 3, -34 + fila * 30 + sorte), Vector2.Zero, 80, sorte == 0 ? 1 : 0);
                Movel(Arte + "pinheiro.png", new Vector2(x + sorte * 3, 672 + fila * 40 + sorte), Vector2.Zero, 80, sorte == 1 ? 1 : 0);
            }
        for (int i = 0; i < 9; i++)
        {
            float y = 60 + i * 68;
            if (y < 150 || y > 340) // aberto na passagem para a Estrada
                Movel(Arte + "pinheiro.png", new Vector2(832 + i % 2 * 26, y), Vector2.Zero, 80, i % 3 == 0 ? 1 : 0);
            if (y < 250 || y > 420)
                Movel(Arte + "pinheiro.png", new Vector2(-30 - i % 2 * 24, y), Vector2.Zero, 80, i % 3 == 1 ? 1 : 0);
        }

        // Dentro da mata, longe da trilha e do covil
        foreach (var (x, y, quadro) in new[] { (60f, 130f, 0), (330f, 96f, 1), (740f, 130f, 0), (52f, 520f, 0), (380f, 566f, 1), (752f, 548f, 0), (140f, 80f, 1) })
            Movel(Arte + "pinheiro.png", new Vector2(x, y), new Vector2(12, 8), 80, quadro);
        foreach (var (x, y, quadro) in new[] { (250f, 170f, 0), (600f, 168f, 1), (300f, 480f, 1), (650f, 470f, 0) })
            Movel(Arte + "arvore_morta.png", new Vector2(x, y), new Vector2(18, 8), 140, quadro);
        foreach (var (x, y) in new[] { (460f, 40f), (700f, 330f), (520f, 580f), (30f, 220f), (180f, 580f) })
            Movel(Arte + "espinheiro.png", new Vector2(x, y), new Vector2(36, 8));
        Movel(Arte + "tronco_caido.png", new Vector2(160, 206), new Vector2(66, 12));

        // Cogumelos que brilham: pequenos faróis na escuridão
        foreach (var (x, y) in new[] { (206f, 212f), (54f, 400f), (420f, 120f), (720f, 250f), (330f, 520f), (590f, 560f) })
        {
            var posicao = new Vector2(x, y);
            MovelAnimado(Arte + "cogumelo_roxo.png", posicao, 30, 0.7f);
            Ambiente.Brilho(this, posicao + new Vector2(0, -12), 40f, new Color(0.55f, 0.4f, 1f, 0.35f), true);
        }
    }

    // Quem veio antes parou aqui — e não voltou
    private void CriaAcampamento()
    {
        Movel(Arte + "acampamento.png", new Vector2(196, 392), new Vector2(50, 8));
        Movel(Arte + "fogueira_apagada.png", new Vector2(248, 404), Vector2.Zero).ZIndex = -1;
        Movel(Arte + "ossos.png", new Vector2(436, 190), Vector2.Zero).ZIndex = -1;
        Movel(Arte + "ossos.png", new Vector2(470, 410), Vector2.Zero).ZIndex = -1;
        Ambiente.Brilho(this, new Vector2(248, 396), 22f, new Color(1f, 0.35f, 0.15f, 0.25f), true);

        // O arrasto: da fogueira até o covil
        var arrasto = new Line2D { Width = 5f, DefaultColor = new Color(0.05f, 0.05f, 0.09f, 0.35f), ZIndex = -2 };
        for (int i = 0; i <= 16; i++)
        {
            float t = i / 16f;
            arrasto.AddPoint((new Vector2(268, 396).Lerp(new Vector2(436, 330), t) + new Vector2(0, Mathf.Sin(t * 9f) * 5f)).Round());
        }
        AddChild(arrasto);
    }

    private void CriaCovil()
    {
        var teia = CriaSprite(Arte + "teia_chao.png", new Rect2(0, 0, 176, 120), Covil - new Vector2(88, 52));
        teia.ZIndex = -1;
        teia.Modulate = new Color(1f, 1f, 1f, 0.6f);

        // Teias entre os galhos (acima da cabeça, sem colisão)
        foreach (var (x, y) in new[] { (672f, 150f), (556f, 156f), (694f, 452f) })
        {
            var vao = Movel(Arte + "teia_vao.png", new Vector2(x, y), Vector2.Zero);
            vao.Modulate = new Color(1f, 1f, 1f, 0.75f);
        }
        CriaSprite(Arte + "teia_canto.png", new Rect2(0, 0, 56, 56), new Vector2(262, 86)).ZIndex = 1;

        // Casulos pendurados nos galhos: a base é o chão sob eles
        foreach (var (folha, largura, x, y, altura) in new[]
        {
            ("casulo", 22, 562f, 172f, 26f), ("casulo_grande", 26, 640f, 174f, 20f), ("casulo", 22, 216f, 174f, 34f), ("casulo", 22, 690f, 474f, 24f), ("casulo_grande", 26, 610f, 476f, 22f),
        })
        {
            var casulo = MovelAnimado(Arte + folha + ".png", new Vector2(x, y), largura, 0.5f + (int)x % 3 * 0.2f);
            casulo.Offset -= new Vector2(0, altura);
            var sombra = Efeitos.Sombra(8f, 2.5f, 0f);
            sombra.Position = new Vector2(x, y);
            sombra.ZIndex = -1;
            AddChild(sombra);
        }

        // Os ovos pulsam
        foreach (var (x, y) in new[] { (640f, 236f), (676f, 262f), (592f, 380f) })
        {
            var posicao = new Vector2(x, y);
            MovelAnimado(Arte + "ovos.png", posicao, 44, 0.9f);
            AdicionaParede(posicao - new Vector2(0, 5), new Vector2(36, 10));
            Ambiente.Brilho(this, posicao + new Vector2(0, -12), 34f, new Color(1f, 0.35f, 0.5f, 0.22f), true);
        }
    }

    private void CriaAtmosfera()
    {
        // O luar cai justamente sobre o covil
        var luar = new Color(0.55f, 0.7f, 1f, 0.16f);
        var fim = new Color(luar, 0f);
        Ambiente.Feixe(this, new[] { new Vector2(520, -110), new Vector2(580, -110), new Vector2(560, 330), new Vector2(430, 330) }, luar, fim);
        Ambiente.Feixe(this, new[] { new Vector2(610, -110), new Vector2(640, -110), new Vector2(620, 300), new Vector2(570, 300) }, luar, fim);
        Ambiente.Luz(this, Covil, 170f, new Color(0.6f, 0.75f, 1f), 0.5f);

        Ambiente.Nevoa(this, new Rect2(-60, -40, 920, 700), new Color(0.6f, 0.7f, 0.95f, 0.15f), 44, 8f);
        Ambiente.Particulas(this, new Rect2(-60, -60, 920, 720), new Color(0.75f, 0.85f, 1f, 0.5f), 36, new Vector2(4, 3));

        double atraso = 0.5;
        foreach (var (x, y) in new[] { (30f, 150f), (440f, 8f), (690f, 12f), (806f, 230f), (800f, 420f), (240f, 610f), (560f, 612f), (6f, 470f) })
            Ambiente.Olhos(this, new Vector2(x, y), atraso += 1.3);
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
