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

    protected override void CriaCenario()
    {
        if (ArteDisponivel(TexturaGrama, TexturaPiso, TexturaParede, TexturaPorta, TexturaJanela))
            CriaVisual();
        else
            CriaVisualSimples();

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
        for (int coluna = -21; coluna < 40; coluna++)
            for (int linha = -14; linha < 28; linha++)
                grama.SetCell(new Vector2I(coluna, linha), 0, centro);

        var piso = CriaCamada("Piso", TexturaPiso, centro);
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
        for (int coluna = 0; coluna < colunas; coluna++)
        {
            Frente(paredes, coluna, -3);         // norte: face interna, y -80..0
            Frente(paredes, coluna, linhas - 1); // sul: fachada, y 400..480
        }
        Lateral(paredes, -1); // oeste: x -32..0

        // A largura da sala não é múltipla de 32: a parede leste tem camada
        // própria, deslocada para começar exatamente em x = 600
        var paredeLeste = CriaCamada("ParedeLeste", TexturaParede, tilesParede);
        paredeLeste.Position = new Vector2(TamanhoSala.X, 0);
        Lateral(paredeLeste, 0);

        // ---- Porta e janelas (apenas visual — a interação é da SaidaLocal) ----
        CriaSprite(TexturaPorta, new Rect2(120, 320, 48, 64), new Vector2(431, 416));
        foreach (float x in new[] { 117f, 417f })
            CriaSprite(TexturaJanela, new Rect2(47, 288, 66, 44), new Vector2(x, -54)); // parede norte
        foreach (float x in new[] { 87f, 267f })
            CriaSprite(TexturaJanela, new Rect2(47, 288, 66, 44), new Vector2(x, 426)); // fachada sul
    }

    private TileMapLayer CriaCamada(string nome, string textura, params Vector2I[] tiles)
    {
        var fonte = new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(textura),
            TextureRegionSize = new Vector2I(32, 32),
        };
        foreach (var tile in tiles)
            fonte.CreateTile(tile);

        var tileSet = new TileSet { TileSize = new Vector2I(32, 32) };
        tileSet.AddSource(fonte, 0);

        var camada = new TileMapLayer
        {
            Name = nome,
            TileSet = tileSet,
            // pixel art: filtro nearest, local ao node (sem mudança global)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(camada);
        return camada;
    }

    // Recorte de uma folha, posicionado pelo canto superior esquerdo
    private void CriaSprite(string textura, Rect2 regiao, Vector2 posicao)
    {
        AddChild(new Sprite2D
        {
            Texture = GD.Load<Texture2D>(textura),
            RegionEnabled = true,
            RegionRect = regiao,
            Centered = false,
            Position = posicao,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        });
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
