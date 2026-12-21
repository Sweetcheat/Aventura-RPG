using Godot;
using Motor;

/* A Casa: área do Local CASA do Motor — sala com 4 paredes e uma porta
   que leva à Praça (LocalParaNorte do grafo do Motor).
   Visual (pack Summer Village v1.0, câmera vista do sul): a parede norte
   mostra a face interna, as laterais só o topo e a parede sul a fachada, com
   a porta alinhada à saída. Sem o pack (não versionado, ver ASSETS.md), a
   sala usa formas simples; colisões, spawn e saída são os mesmos. */
public partial class AreaCasa : AreaLocal
{
    private static readonly Vector2 TamanhoSala = new Vector2(600, 400);

    private const string Tiles = "res://assets/packs/summer_village_v1.0/tiles/";
    private const string TexturaGrama = Tiles + "tiles-grass-32x32.png";
    private const string TexturaPiso = Tiles + "cobblestone_tiles_brown.png";
    private const string TexturaParede = Tiles + "tiles-wall-32x32.png";
    private const string TexturaPorta = Tiles + "tiles-door-32x32.png";
    private const string TexturaJanela = Tiles + "tiles-window-32x32.png";

    public AreaCasa(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoSala.X / 2, TamanhoSala.Y / 2);

    protected override float ZoomCamera => 2f;

    // Interior à meia-luz, mais quente: o fogo e a vela se destacam
    protected override Color Luz => new Color(0.86f, 0.78f, 0.70f);

    protected override void CriaCenario()
    {
        if (ArteDisponivel(TexturaGrama, TexturaPiso, TexturaParede, TexturaPorta, TexturaJanela))
            CriaVisual();
        else
            CriaVisualSimples();

        // Jogador e móveis são desenhados na ordem da posição Y (o piso fica
        // abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaMobilia();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoSala.X / 2, -20), new Vector2(TamanhoSala.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoSala.X / 2, TamanhoSala.Y + 20), new Vector2(TamanhoSala.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoSala.X + 20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40)); // direita

        // Saída: porta -> LocalParaNorte (Praça); entrada na Praça perto da porta sul dela
        var saida = CriaSaida(new Vector2(455, 345), Local.LocalParaNorte);
        saida.PosicaoEntradaDestino = new Vector2(400, 740);
    }

    // Sem o pack de arte: chão e porta em cores lisas
    private void CriaVisualSimples()
    {
        var chao = new Polygon2D
        {
            Color = new Color(0.22f, 0.25f, 0.22f),
            Polygon = new[]
            {
                Vector2.Zero,
                new Vector2(TamanhoSala.X, 0f),
                TamanhoSala,
                new Vector2(0f, TamanhoSala.Y),
            },
        };
        chao.ZIndex = -3;
        AddChild(chao);

        var porta = new ColorRect
        {
            Position = new Vector2(430, 392),
            Size = new Vector2(60, 16),
            Color = new Color(0.45f, 0.30f, 0.18f),
        };
        AddChild(porta);
    }

    private void CriaVisual()
    {
        // Células que cobrem a sala (a última coluna/linha passa da borda e
        // fica por baixo das paredes leste e sul)
        int colunas = Mathf.CeilToInt(TamanhoSala.X / 32f); // 19
        int linhas = Mathf.CeilToInt(TamanhoSala.Y / 32f);  // 13

        // Só os tiles centrais (1,1) são contínuos: os demais têm bordas,
        // cantos ou transparência
        var centro = new Vector2I(1, 1);

        var grama = CriaCamada("Grama", TexturaGrama, centro);
        grama.ZIndex = -3;
        for (int coluna = -21; coluna < 40; coluna++)
            for (int linha = -14; linha < 28; linha++)
                grama.SetCell(new Vector2I(coluna, linha), 0, centro);

        var piso = CriaCamada("Piso", TexturaPiso, centro);
        piso.ZIndex = -3;
        for (int coluna = 0; coluna < colunas; coluna++)
            for (int linha = 0; linha < linhas; linha++)
                piso.SetCell(new Vector2I(coluna, linha), 0, centro);

        // ---- Paredes: a borda interna coincide com as colisões ----
        var viga = new Vector2I(9, 15);       // topo da parede de frente (só a metade inferior é opaca)
        var tijoloAlto = new Vector2I(9, 16);
        var tijoloBaixo = new Vector2I(9, 17);
        var lateralNorte = new Vector2I(5, 13); // topo da parede lateral (só a metade inferior é opaca)
        var lateral = new Vector2I(5, 15);
        var lateralSul = new Vector2I(5, 16);
        var tilesParede = new[] { viga, tijoloAlto, tijoloBaixo, lateralNorte, lateral, lateralSul };

        // Parede de frente: viga (16 px) + 64 px de tijolos a partir da linha dada
        void Frente(TileMapLayer camada, int coluna, int linha)
        {
            camada.SetCell(new Vector2I(coluna, linha), 0, viga);
            camada.SetCell(new Vector2I(coluna, linha + 1), 0, tijoloAlto);
            camada.SetCell(new Vector2I(coluna, linha + 2), 0, tijoloBaixo);
        }

        // Parede lateral: do topo da parede norte até a fachada sul
        void Lateral(TileMapLayer camada, int coluna)
        {
            Frente(camada, coluna, linhas - 1);
            camada.SetCell(new Vector2I(coluna, linhas - 1), 0, lateralSul); // no lugar da viga
            camada.SetCell(new Vector2I(coluna, -3), 0, lateralNorte);
            for (int linha = -2; linha < linhas - 1; linha++)
                camada.SetCell(new Vector2I(coluna, linha), 0, lateral);
        }

        var paredes = CriaCamada("Paredes", TexturaParede, tilesParede);
        paredes.ZIndex = -1; // abaixo de portas, janelas, móveis e personagens
        for (int coluna = 0; coluna < colunas; coluna++)
        {
            Frente(paredes, coluna, -3);         // norte: face interna, y -80..0
            Frente(paredes, coluna, linhas - 1); // sul: fachada, y 400..480
        }
        Lateral(paredes, -1); // oeste: x -32..0

        // A largura da sala não é múltipla de 32: a parede leste tem camada
        // própria, deslocada para começar exatamente em x = 600
        var paredeLeste = CriaCamada("ParedeLeste", TexturaParede, tilesParede);
        paredeLeste.ZIndex = -1;
        paredeLeste.Position = new Vector2(TamanhoSala.X, 0);
        Lateral(paredeLeste, 0);

        // ---- Porta e janelas (apenas visual — a interação é da SaidaLocal) ----
        CriaSprite(TexturaPorta, new Rect2(120, 320, 48, 64), new Vector2(431, 416));
        foreach (float x in new[] { 117f, 417f })
            CriaSprite(TexturaJanela, new Rect2(47, 288, 66, 44), new Vector2(x, -54)); // parede norte
        foreach (float x in new[] { 87f, 267f })
            CriaSprite(TexturaJanela, new Rect2(47, 288, 66, 44), new Vector2(x, 426)); // fachada sul

        // Sol da tarde entrando pelas janelas do norte, com poeira no ar
        foreach (float x in new[] { 117f, 417f })
        {
            Ambiente.Feixe(this, new[]
            {
                new Vector2(x + 14, -12), new Vector2(x + 52, -12),
                new Vector2(x + 96, 170), new Vector2(x + 40, 170),
            }, new Color(1f, 0.86f, 0.6f, 0.09f));
            Ambiente.Particulas(this, new Rect2(x + 20, 10, 60, 140), new Color(1f, 0.93f, 0.75f, 0.8f), 8, new Vector2(3, 2));
        }
    }

    // Móveis de arte original (assets/arte, versionada: aparecem também sem
    // os packs). Cada um é posicionado pela base, com colisão no pé; o
    // centro, a porta e o caminho até ela ficam livres
    private void CriaMobilia()
    {
        const string arte = "res://assets/arte/";

        // Tapete no centro da sala (sem volume)
        var tapete = new Node2D { Position = new Vector2(236, 160), ZIndex = -2 };
        void Faixa(int margem, Color cor) => tapete.AddChild(new ColorRect
        {
            Position = new Vector2(margem, margem),
            Size = new Vector2(128 - 2 * margem, 80 - 2 * margem),
            Color = cor,
        });
        Faixa(0, new Color("6b2a24"));
        Faixa(2, new Color("c9a14e"));
        Faixa(4, new Color("7e2f2a"));
        Faixa(10, new Color("9a3d33"));
        Faixa(12, new Color("c9a14e"));
        Faixa(13, new Color("7e2f2a"));
        AddChild(tapete);

        // Lareira na parede norte, com o fogo na boca e o brilho na sala
        var lareira = Movel(arte + "lareira.png", new Vector2(300, 14), new Vector2(48, 24)); // colisão funda: o jogador não tapa o fogo
        var fogo = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(arte + "fogo.png", 16),
            Centered = false,
            Position = new Vector2(-8, -19), // na boca da lareira (relativo à base)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        lareira.AddChild(fogo);
        fogo.Play();
        Ambiente.Brilho(this, new Vector2(300, 6), 110f, new Color(1f, 0.55f, 0.2f, 0.45f), true);

        Movel(arte + "cama.png", new Vector2(20, 50), new Vector2(28, 40));
        Movel(arte + "bau.png", new Vector2(20, 72), new Vector2(22, 10));

        // Mesa com uma vela acesa
        var mesa = Movel(arte + "mesa.png", new Vector2(520, 120), new Vector2(40, 14));
        mesa.AddChild(new Sprite2D
        {
            Texture = GD.Load<Texture2D>(arte + "vela.png"),
            Centered = false,
            Position = new Vector2(-10, -23), // sobre o tampo (relativo à base)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        });
        Ambiente.Brilho(this, new Vector2(513, 98), 40f, new Color(1f, 0.75f, 0.35f, 0.35f), true);
    }

    // Móvel posicionado pela base (centro do pé), com colisão no pé
    private Sprite2D Movel(string textura, Vector2 baseMovel, Vector2 colisao)
    {
        var sprite = new Sprite2D
        {
            Texture = GD.Load<Texture2D>(textura),
            Centered = false,
            Position = baseMovel,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        sprite.Offset = new Vector2(-Mathf.Floor(sprite.Texture.GetWidth() / 2f), -sprite.Texture.GetHeight());
        AddChild(sprite);
        AdicionaParede(baseMovel - new Vector2(0, colisao.Y / 2), colisao);
        return sprite;
    }

    private static SpriteFrames Quadros(string textura, int largura)
    {
        var folha = GD.Load<Texture2D>(textura);
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", 5f);
        for (int x = 0; x < folha.GetWidth(); x += largura)
            quadros.AddFrame("default", new AtlasTexture { Atlas = folha, Region = new Rect2(x, 0, largura, folha.GetHeight()) });
        return quadros;
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
