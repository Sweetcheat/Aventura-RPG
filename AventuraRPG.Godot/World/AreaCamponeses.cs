using System.Collections.Generic;
using Godot;
using Motor;

/* A Area dos Camponeses: área do Local AREA_DOS_CAMPONESES do Motor — lavoura
   aberta com a Cobra (Local.MonstroVivoAqui do Motor, representada pelo
   Inimigo2D) e uma porta leste que leva à Casa de Fazenda (LocalParaLeste do
   grafo do Motor).
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   a lavoura cercada, ao fim da tarde. Canteiros de repolho, cenoura e
   abóbora; perto da toca da Cobra, no meio, as plantas estão roídas e
   murchas e os rastros dela cortam o solo. Enquanto a quest não é concluída
   (estado do Motor, informado pelo Jogo), a enxada e o cesto ficam largados
   onde os camponeses fugiram; depois, as camponesas voltam a capinar. O meio
   fica livre de colisões: é onde a Cobra persegue o jogador. */
public partial class AreaCamponeses : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 600);

    private const string Arte = "res://assets/arte/";

    private static readonly Vector2 Toca = new Vector2(436, 292);

    // O que aparece com a lavoura abandonada e com ela livre
    private readonly List<CanvasItem> _abandono = new List<CanvasItem>();
    private readonly List<CanvasItem> _camponeses = new List<CanvasItem>();

    public AreaCamponeses(Local local)
        : base(local)
    {
    }

    // Os camponeses voltaram (quest concluída no Motor)
    public bool LavouraLivre { get; private set; }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, TamanhoArea.Y / 2);

    // Um pouco mais tarde que no terreiro: o sol já baixo
    protected override Color Luz => new Color(0.98f, 0.86f, 0.72f);

    // Inclui o trigal além da cerca norte e a cerca sul
    protected override Rect2 LimitesCamera => new Rect2(-48, -72, 896, 712);

    // As Cobras da area (MonstrosVivosAqui do Motor): uma junto à toca e duas
    // nos canteiros, longe da porta e uma da outra (dá para enfrentar uma por vez)
    protected override List<Vector2> PosicoesInimigos => new List<Vector2>
    {
        new Vector2(400, 300),
        new Vector2(270, 160),
        new Vector2(290, 440),
    };

    protected override string Superficie(Vector2 ponto) => ponto.X > 608 && ponto.Y is > 256 and < 320 ? "terra" : "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.4f, ["insetos"] = 0.12f };
    public override string Musica => "campo";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Personagens, plantas, espantalho e feno são desenhados na ordem da
        // posição Y (chão, solo e cercas ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaChao();
        CercaETrigal(TamanhoArea, 8, oeste: false);
        CriaLavoura();
        CriaRastros();
        CriaCamponeses();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita

        // Saída: porta leste -> LocalParaLeste (Casa de Fazenda); entrada na Fazenda perto da porta oeste dela
        var saida = CriaSaida(new Vector2(700, 300), Local.LocalParaLeste);
        saida.PosicaoEntradaDestino = new Vector2(100, 200);

        DefineLavouraLivre(false);
    }

    // Lavoura abandonada (enxada e cesto largados) ou com as camponesas de
    // volta ao trabalho. O Jogo decide pelo estado da quest no Motor
    public void DefineLavouraLivre(bool livre)
    {
        LavouraLivre = livre;
        foreach (var item in _abandono)
            item.Visible = !livre;
        foreach (var item in _camponeses)
            item.Visible = livre;
    }

    private void CriaChao()
    {
        // Grama em toda a vista; o caminho de terra (linhas 8 e 9) vem da
        // porteira leste até a beira da lavoura
        var grama = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var chao = CriaCamada("Grama", Arte + "grama_fazenda.png", grama);
        chao.ZIndex = -3;
        var terra = new[] { new Vector2I(0, 0), new Vector2I(1, 0) };
        var caminho = CriaCamada("Caminho", Arte + "caminho_terra.png", terra);
        caminho.ZIndex = -3;
        for (int coluna = -3; coluna < 28; coluna++)
            for (int linha = -4; linha < 21; linha++)
            {
                if (coluna >= 19 && (linha == 8 || linha == 9))
                    caminho.SetCell(new Vector2I(coluna, linha), 0, terra[linha - 8]);
                else
                    chao.SetCell(new Vector2I(coluna, linha), 0, grama[Variacao(coluna, linha, 9) == 0 ? 3 : Variacao(linha, coluna, 3)]);
            }
    }

    private void CriaLavoura()
    {
        // Quatro canteiros de solo arado em volta do meio livre
        var solo = CriaCamada("Solo", Arte + "solo_arado.png", new Vector2I(0, 0), new Vector2I(1, 0));
        solo.ZIndex = -2;
        void Canteiro(int coluna0, int linha0, int colunas, int linhas)
        {
            for (int coluna = coluna0; coluna < coluna0 + colunas; coluna++)
                for (int linha = linha0; linha < linha0 + linhas; linha++)
                    solo.SetCell(new Vector2I(coluna, linha), 0, new Vector2I(Variacao(coluna, linha, 2), 0));
        }
        Canteiro(2, 2, 6, 4);    // noroeste: repolhos (x 64..256, y 64..192)
        Canteiro(2, 11, 6, 6);   // sudoeste: cenouras (y 352..544)
        Canteiro(10, 2, 8, 4);   // norte: repolhos, roídos perto da toca (x 320..576)
        Canteiro(10, 12, 8, 5);  // sul: abóboras, murchas perto da toca (y 384..544)

        // Plantas em fileiras (rentes ao chão, sem colisão). Perto da toca da
        // Cobra, os repolhos estão roídos e as abóboras murcharam
        void Fileiras(float x0, float x1, float y0, float y1, int saudavel, int estragada)
        {
            for (int fila = 0; y0 + fila * 32 <= y1; fila++)
                for (float x = x0 + fila % 2 * 10; x <= x1; x += 26)
                {
                    var posicao = new Vector2(x, y0 + fila * 32);
                    bool perto = posicao.DistanceTo(Toca) < 170f && Variacao((int)x, fila, 4) != 0;
                    Movel(Arte + "plantas.png", posicao, Vector2.Zero, 20, perto ? estragada : saudavel);
                }
        }
        Fileiras(80, 240, 88, 184, 0, 2);
        Fileiras(80, 240, 376, 536, 1, 3);
        Fileiras(336, 560, 88, 184, 0, 2);
        Fileiras(336, 560, 408, 536, 4, 3);

        // A toca da Cobra, com a pele que ela trocou
        Movel(Arte + "toca.png", Toca, Vector2.Zero).ZIndex = -1;
        Movel(Arte + "utensilios.png", new Vector2(484, 334), Vector2.Zero, 30, 3).ZIndex = -1;

        // O espantalho não assusta cobras; feno e barril perto da porteira
        var espantalho = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "espantalho.png", 34, 0.8f),
            Centered = false,
            Position = new Vector2(620, 206),
            Offset = new Vector2(-17, -48),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(espantalho);
        espantalho.Play();
        AdicionaParede(new Vector2(620, 203), new Vector2(8, 6));
        Movel(Arte + "feno.png", new Vector2(736, 140), new Vector2(40, 14));
        Movel(Arte + "barril.png", new Vector2(752, 440), new Vector2(18, 8));
        Movel(Arte + "caixote.png", new Vector2(724, 452), new Vector2(18, 8));

        // Árvores além da cerca oeste
        foreach (var (y, espelho) in new[] { (170f, false), (470f, true) })
            Movel(Arte + "arvore.png", new Vector2(-28, y), Vector2.Zero).FlipH = espelho;

        // Palha dourada no ar
        Ambiente.Particulas(this, new Rect2(-48, -60, 896, 700), new Color(1f, 0.9f, 0.55f, 0.6f), 50, new Vector2(8, 2));
    }

    // Os rastros sinuosos da Cobra no solo, saindo da toca
    private void CriaRastros()
    {
        foreach (var destino in new[] { new Vector2(340, 120), new Vector2(530, 480), new Vector2(170, 300), new Vector2(580, 150), new Vector2(300, 440) })
        {
            var rastro = new Line2D
            {
                Width = 2f,
                DefaultColor = new Color(0.2f, 0.13f, 0.08f, 0.4f),
                ZIndex = -1,
            };
            var direcao = destino - Toca;
            var lado = direcao.Orthogonal().Normalized();
            for (int i = 2; i <= 30; i++)
            {
                float t = i / 30f;
                rastro.AddPoint((Toca + direcao * t + lado * Mathf.Sin(t * Mathf.Pi * 6) * 5f).Round());
            }
            AddChild(rastro);
        }
    }

    private void CriaCamponeses()
    {
        // Abandono: a enxada e o cesto tombado, largados na fuga
        var enxada = Movel(Arte + "utensilios.png", new Vector2(250, 226), Vector2.Zero, 30, 0);
        var tombado = Movel(Arte + "utensilios.png", new Vector2(150, 232), Vector2.Zero, 30, 1);
        enxada.ZIndex = tombado.ZIndex = -1;
        _abandono.AddRange(new CanvasItem[] { enxada, tombado });

        // De volta ao trabalho: duas camponesas capinando e o cesto cheio
        foreach (var (posicao, espelho) in new[] { (new Vector2(150, 140), false), (new Vector2(214, 470), true) })
        {
            var camponesa = new AnimatedSprite2D
            {
                SpriteFrames = Quadros(Arte + "camponesa.png", 26, 1.6f),
                Centered = false,
                Position = posicao,
                Offset = new Vector2(-13, -36),
                FlipH = espelho,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            AddChild(camponesa);
            camponesa.Play();
            _camponeses.Add(camponesa);
        }
        _camponeses.Add(Movel(Arte + "utensilios.png", new Vector2(110, 232), Vector2.Zero, 30, 2));
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
