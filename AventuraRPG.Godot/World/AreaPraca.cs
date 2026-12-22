using System.Collections.Generic;
using Godot;
using Motor;

/* A Praça: área do Local PRACA do Motor — praça aberta com fonte central e
   saídas para a Casa (LocalParaSul), a Cabana dos Alquimistas
   (LocalParaNorte), o Posto de Guarda (LocalParaLeste) e a Casa de Fazenda
   (LocalParaOeste) do grafo do Motor.
   Visual (pack Summer Village v1.0, câmera vista do sul): largo de pedra com
   fonte de mármore, casas na borda norte, feira, árvores e cerca ao sul; os
   caminhos de pedra levam às saídas. Uma sentinela (arte original) guarda a
   estrada do Posto e pede o Passe de Aventureiro. Sem o pack (não versionado, ver
   ASSETS.md), formas simples; colisões, spawn e saídas são os mesmos. */
public partial class AreaPraca : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 800);

    private const string Tiles = "res://assets/packs/summer_village_v1.0/tiles/";
    private const string Objetos = "res://assets/packs/summer_village_v1.0/assets/";
    private const string TexturaGrama = Tiles + "tiles-grass-32x32.png";
    private const string TexturaPedra = Tiles + "cobblestone_tiles_grey.png";
    private const string TexturaAgua = Tiles + "tiles-water-32x32.png";
    private const string TexturaMarmore = Tiles + "marble_fence.png";
    private const string TexturaCerca = Tiles + "wooden_fence.png";
    private const string TexturaCasas = Objetos + "houses.png";
    private const string TexturaNatureza = Objetos + "nature_assets.png";
    private const string TexturaFeira = Objetos + "market_assets.png";

    // Fonte: o corpo cobre a bacia de mármore (x 320..480, y 304..432)
    private static readonly Rect2 ColisaoFonte = new Rect2(328, 318, 144, 110);

    // Recortes das folhas de objetos
    private static readonly Rect2 CasaVerde = new Rect2(27, 10, 138, 248);
    private static readonly Rect2 CasaAzul = new Rect2(589, 108, 166, 150);
    private static readonly Rect2 CasaMarrom = new Rect2(795, 10, 138, 248);
    private static readonly Rect2 CasaGrandeAzul = new Rect2(411, 282, 232, 248);
    private static readonly Rect2 Arvore = new Rect2(4, 1, 97, 140);
    private static readonly Rect2 ArvoreMedia = new Rect2(109, 17, 85, 113);
    private static readonly Rect2 ArvoreJovem = new Rect2(198, 9, 48, 68);
    private static readonly Rect2 Arbusto = new Rect2(257, 19, 37, 34);
    private static readonly Rect2 Banco = new Rect2(117, 164, 53, 19);
    private static readonly Rect2 Placa = new Rect2(472, 123, 32, 43);
    private static readonly Rect2 BancaVerde = new Rect2(100, 11, 77, 91);
    private static readonly Rect2 BancaVermelha = new Rect2(188, 11, 77, 91);
    private static readonly Rect2 Barris = new Rect2(33, 193, 47, 44);
    private static readonly Rect2 Sacos = new Rect2(86, 202, 27, 30);

    // Objetos com volume: o ponto (base) fica embaixo, no centro, e ordena o
    // desenho com o jogador; a colisão (largura x altura) fica sobre a base.
    // Casas e árvores fora dos limites da área não precisam de colisão
    private static readonly (string Textura, Rect2 Regiao, Vector2 Base, Vector2 Colisao)[] Cenario =
    {
        // Casas na borda norte; entre a marrom e a azul, a rua para a Cabana
        (TexturaCasas, CasaVerde, new Vector2(40, 0), Vector2.Zero),
        (TexturaCasas, CasaAzul, new Vector2(200, 0), Vector2.Zero),
        (TexturaCasas, CasaMarrom, new Vector2(370, 0), Vector2.Zero),
        (TexturaCasas, CasaGrandeAzul, new Vector2(740, 0), Vector2.Zero),
        (TexturaNatureza, ArvoreJovem, new Vector2(470, -2), Vector2.Zero),

        // Árvores e arbustos além das bordas oeste, leste e sul
        (TexturaNatureza, Arvore, new Vector2(-50, 150), Vector2.Zero),
        (TexturaNatureza, Arbusto, new Vector2(-24, 300), Vector2.Zero),
        (TexturaNatureza, ArvoreMedia, new Vector2(-46, 590), Vector2.Zero),
        (TexturaNatureza, Arvore, new Vector2(-40, 790), Vector2.Zero),
        (TexturaNatureza, ArvoreMedia, new Vector2(850, 170), Vector2.Zero),
        (TexturaNatureza, Arbusto, new Vector2(826, 320), Vector2.Zero),
        (TexturaNatureza, Arvore, new Vector2(850, 620), Vector2.Zero),
        (TexturaNatureza, Arbusto, new Vector2(210, 868), Vector2.Zero),
        (TexturaNatureza, ArvoreMedia, new Vector2(120, 930), Vector2.Zero),
        (TexturaNatureza, Arbusto, new Vector2(590, 862), Vector2.Zero),
        (TexturaNatureza, Arvore, new Vector2(700, 950), Vector2.Zero),

        // Feira na borda norte do largo
        (TexturaFeira, Barris, new Vector2(210, 230), new Vector2(44, 14)),
        (TexturaFeira, BancaVerde, new Vector2(270, 238), new Vector2(72, 18)),
        (TexturaFeira, BancaVermelha, new Vector2(352, 238), new Vector2(72, 18)),
        (TexturaFeira, Sacos, new Vector2(404, 232), new Vector2(22, 10)),

        // Bancos voltados para a fonte
        (TexturaNatureza, Banco, new Vector2(466, 232), new Vector2(50, 8)),
        (TexturaNatureza, Banco, new Vector2(664, 240), new Vector2(50, 8)),

        // Árvores e arbustos nos gramados, longe dos caminhos
        (TexturaNatureza, Arvore, new Vector2(735, 206), new Vector2(18, 10)),
        (TexturaNatureza, ArvoreMedia, new Vector2(96, 214), new Vector2(18, 10)),
        (TexturaNatureza, Arbusto, new Vector2(150, 604), new Vector2(26, 10)),
        (TexturaNatureza, Arbusto, new Vector2(652, 604), new Vector2(26, 10)),
        (TexturaNatureza, ArvoreMedia, new Vector2(78, 716), new Vector2(18, 10)),

        // Placas junto às saídas
        (TexturaNatureza, Placa, new Vector2(470, 790), new Vector2(10, 6)),
        (TexturaNatureza, Placa, new Vector2(40, 484), new Vector2(10, 6)),
        (TexturaNatureza, Placa, new Vector2(760, 484), new Vector2(10, 6)),
    };

    // Flores e tufos de grama (sem volume): canto superior esquerdo e o
    // quadro na grade de 14 px da folha de natureza (coluna, linha)
    private static readonly (Vector2 Posicao, Vector2I Quadro)[] Flores =
    {
        (new Vector2(110, 300), new Vector2I(0, 1)), (new Vector2(124, 312), new Vector2I(2, 2)),
        (new Vector2(60, 470), new Vector2I(5, 1)), (new Vector2(100, 520), new Vector2I(1, 0)),
        (new Vector2(180, 650), new Vector2I(3, 1)), (new Vector2(196, 662), new Vector2I(1, 3)),
        (new Vector2(290, 740), new Vector2I(4, 1)), (new Vector2(520, 690), new Vector2I(2, 0)),
        (new Vector2(610, 740), new Vector2I(0, 2)), (new Vector2(700, 640), new Vector2I(2, 1)),
        (new Vector2(716, 652), new Vector2I(5, 3)), (new Vector2(700, 470), new Vector2I(1, 1)),
        (new Vector2(690, 290), new Vector2I(3, 2)), (new Vector2(30, 120), new Vector2I(4, 1)),
        (new Vector2(470, 120), new Vector2I(0, 1)), (new Vector2(640, 110), new Vector2I(5, 2)),
    };

    public AreaPraca(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, 300f);

    // Luz de fim de tarde, levemente dourada
    protected override Color Luz => new Color(1f, 0.96f, 0.9f);

    // Inclui os telhados ao norte e as árvores além da cerca ao sul
    protected override Rect2 LimitesCamera => new Rect2(-160, -260, 1120, 1230);

    // O Rato da Praça fica ao lado da fonte, ao alcance do jogador
    protected override List<Vector2> PosicoesInimigos => new List<Vector2>
    {
        new Vector2(550, 450),
    };

    // Pedra no largo e nos quatro caminhos (ver CriaPedra); grama no resto
    protected override string Superficie(Vector2 ponto) =>
        (ponto.X is > 176 and < 624 && ponto.Y is > 208 and < 560)
        || ponto.Y is > 352 and < 448
        || (ponto.X is > 512 and < 608 && ponto.Y < 208)
        || (ponto.X is > 352 and < 448 && ponto.Y > 560) ? "pedra" : "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["agua"] = 0.12f, ["passaros"] = 0.35f, ["vento"] = 0.12f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        if (ArteDisponivel(TexturaGrama, TexturaPedra, TexturaAgua, TexturaMarmore, TexturaCerca,
                TexturaCasas, TexturaNatureza, TexturaFeira))
            CriaVisual();
        else
            CriaVisualSimples();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita

        // Fonte e objetos do largo
        AdicionaParede(ColisaoFonte.GetCenter(), ColisaoFonte.Size);
        foreach (var objeto in Cenario)
        {
            if (objeto.Colisao != Vector2.Zero)
                AdicionaParede(objeto.Base - new Vector2(0, objeto.Colisao.Y / 2), objeto.Colisao);
        }

        // A sentinela na estrada do Posto (quem decide a passagem é o Motor;
        // a fala vem do Jogo)
        var sentinela = new Vector2(772, 356);
        MovelAnimado("res://assets/arte/sentinela.png", sentinela, 34, 1.1f).FlipH = true;
        AdicionaParede(sentinela - new Vector2(0, 4), new Vector2(16, 8));
        CriaFala(sentinela, 76);

        // Saída: porta sul -> LocalParaSul (Casa); entrada na Casa perto da porta sul dela
        var saidaSul = CriaSaida(new Vector2(400, 700), Local.LocalParaSul);
        saidaSul.PosicaoEntradaDestino = new Vector2(455, 300);

        // Saída: porta norte -> LocalParaNorte (Cabana dos Alquimistas);
        // entrada na Cabana perto da porta sul dela
        var saidaNorte = CriaSaida(new Vector2(550, 60), Local.LocalParaNorte);
        saidaNorte.PosicaoEntradaDestino = new Vector2(300, 345);

        // Saída: porta leste -> LocalParaLeste (Posto de Guarda);
        // entrada no Posto perto da porta oeste dele
        var saidaLeste = CriaSaida(new Vector2(740, 400), Local.LocalParaLeste);
        saidaLeste.PosicaoEntradaDestino = new Vector2(100, 200);

        // Saída: porta oeste -> LocalParaOeste (Casa de Fazenda);
        // entrada na Fazenda perto da porta leste dela
        var saidaOeste = CriaSaida(new Vector2(60, 400), Local.LocalParaOeste);
        saidaOeste.PosicaoEntradaDestino = new Vector2(500, 200);
    }

    // Sem o pack de arte: chão, fonte, objetos e portas em cores lisas
    private void CriaVisualSimples()
    {
        var chao = new Polygon2D
        {
            Color = new Color(0.28f, 0.26f, 0.23f),
            Polygon = new[]
            {
                Vector2.Zero,
                new Vector2(TamanhoArea.X, 0f),
                TamanhoArea,
                new Vector2(0f, TamanhoArea.Y),
            },
        };
        AddChild(chao);

        AddChild(new ColorRect { Position = ColisaoFonte.Position, Size = ColisaoFonte.Size, Color = new Color(0.40f, 0.55f, 0.65f) });
        foreach (var objeto in Cenario)
        {
            if (objeto.Colisao != Vector2.Zero)
                AddChild(new ColorRect
                {
                    Position = objeto.Base - new Vector2(objeto.Colisao.X / 2, objeto.Colisao.Y),
                    Size = objeto.Colisao,
                    Color = new Color(0.40f, 0.32f, 0.22f),
                });
        }

        var corPorta = new Color(0.45f, 0.30f, 0.18f);
        AddChild(new ColorRect { Position = new Vector2(370, TamanhoArea.Y - 8), Size = new Vector2(60, 16), Color = corPorta }); // Casa
        AddChild(new ColorRect { Position = new Vector2(520, -8), Size = new Vector2(60, 16), Color = corPorta });               // Cabana
        AddChild(new ColorRect { Position = new Vector2(TamanhoArea.X - 8, 370), Size = new Vector2(16, 60), Color = corPorta }); // Posto
        AddChild(new ColorRect { Position = new Vector2(-8, 370), Size = new Vector2(16, 60), Color = corPorta });               // Fazenda
    }

    private void CriaVisual()
    {
        // O jogador e os inimigos são desenhados na ordem da posição Y junto
        // com casas, árvores e bancas (passam por trás ou pela frente); o
        // chão fica abaixo de tudo pelo ZIndex
        YSortEnabled = true;

        // Grama em toda a vista (inclusive além dos limites da área)
        var centro = new Vector2I(1, 1);
        var grama = CriaCamada("Grama", TexturaGrama, centro);
        grama.ZIndex = -3;
        for (int coluna = -14; coluna < 39; coluna++)
            for (int linha = -14; linha < 41; linha++)
                grama.SetCell(new Vector2I(coluna, linha), 0, centro);

        CriaPedra();
        CriaFonte();

        // Cerca de corda na borda sul, aberta no caminho da Casa
        var cerca = CriaCamada("Cerca", TexturaCerca, new Vector2I(0, 3), new Vector2I(1, 3), new Vector2I(2, 3));
        cerca.ZIndex = -2;
        void Cerca(int de, int ate)
        {
            for (int coluna = de; coluna <= ate; coluna++)
                cerca.SetCell(new Vector2I(coluna, 25), 0, new Vector2I(coluna == de ? 0 : coluna == ate ? 2 : 1, 3));
        }
        Cerca(-14, 10);
        Cerca(14, 38);

        foreach (var (posicao, quadro) in Flores)
        {
            var regiao = new Rect2(424 + 14 * quadro.X, new[] { 8, 20, 32, 46 }[quadro.Y], 14, 12);
            CriaSprite(TexturaNatureza, regiao, posicao).ZIndex = -2;
        }

        // Pólen no ar e brilho na água da fonte
        Ambiente.Particulas(this, new Rect2(-200, -100, 1200, 1000), new Color(1f, 0.97f, 0.75f, 0.75f), 60, new Vector2(6, 3));
        Ambiente.Cintilar(this, new Rect2(344, 330, 112, 56), 5);

        // Objetos com volume, posicionados pela base (pixels inteiros)
        foreach (var objeto in Cenario)
        {
            var sprite = CriaSprite(objeto.Textura, objeto.Regiao, objeto.Base);
            sprite.Offset = new Vector2(-Mathf.Floor(objeto.Regiao.Size.X / 2), -objeto.Regiao.Size.Y);
        }
    }

    // Largo e caminhos de pedra. Cada célula escolhe o tile da moldura 3x3
    // da folha pelos vizinhos: nas bordas as pedras ocupam só a metade
    // interna do tile, o que dá um contorno irregular sobre a grama
    private void CriaPedra()
    {
        var celulas = new HashSet<Vector2I>();
        void Retangulo(int coluna0, int linha0, int coluna1, int linha1)
        {
            for (int coluna = coluna0; coluna <= coluna1; coluna++)
                for (int linha = linha0; linha <= linha1; linha++)
                    celulas.Add(new Vector2I(coluna, linha));
        }
        Retangulo(5, 6, 19, 17);     // largo: x 176..624, y 208..560
        Retangulo(16, -14, 18, 5);   // rua para a Cabana (norte), centrada em x 560
        Retangulo(11, 18, 13, 40);   // caminho da Casa (sul), centrado em x 400
        Retangulo(-14, 11, 4, 13);   // caminho da Fazenda (oeste), centrado em y 400
        Retangulo(20, 11, 38, 13);   // caminho do Posto (leste)

        // Moldura 3x3 (cantos, bordas e centro) e os cantos internos, onde
        // um caminho encontra o largo (falta só a célula na diagonal)
        var tiles = new List<Vector2I>();
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                tiles.Add(new Vector2I(x, y));
        var cantosInternos = new Dictionary<Vector2I, Vector2I>
        {
            [new Vector2I(1, 1)] = new Vector2I(3, 0),   // falta a de baixo à direita
            [new Vector2I(-1, 1)] = new Vector2I(5, 0),  // de baixo à esquerda
            [new Vector2I(1, -1)] = new Vector2I(3, 2),  // de cima à direita
            [new Vector2I(-1, -1)] = new Vector2I(5, 2), // de cima à esquerda
        };
        tiles.AddRange(cantosInternos.Values);

        var pedra = CriaCamada("Pedra", TexturaPedra, tiles.ToArray());
        pedra.ZIndex = -3;
        foreach (var celula in celulas)
        {
            int x = !celulas.Contains(celula + Vector2I.Left) ? 0 : !celulas.Contains(celula + Vector2I.Right) ? 2 : 1;
            int y = !celulas.Contains(celula + Vector2I.Up) ? 0 : !celulas.Contains(celula + Vector2I.Down) ? 2 : 1;
            var tile = new Vector2I(x, y);
            if (tile == Vector2I.One)
            {
                foreach (var (diagonal, canto) in cantosInternos)
                {
                    if (!celulas.Contains(celula + diagonal))
                        tile = canto;
                }
            }
            pedra.SetCell(celula, 0, tile);
        }
    }

    // Fonte: água sob uma balaustrada de mármore de 5x4 tiles (x 320..480,
    // y 304..432), com duas vitórias-régias
    private void CriaFonte()
    {
        var aguaTile = new Vector2I(0, 3);
        var agua = CriaCamada("Agua", TexturaAgua, aguaTile);
        agua.ZIndex = -3;
        agua.Position = new Vector2(16, 0); // x 336..464, y 320..416 (as bordas ficam sob o mármore)
        for (int coluna = 10; coluna < 14; coluna++)
            for (int linha = 10; linha < 13; linha++)
                agua.SetCell(new Vector2I(coluna, linha), 0, aguaTile);

        CriaSprite(TexturaNatureza, new Rect2(304, 133, 22, 14), new Vector2(362, 350)).ZIndex = -3;
        CriaSprite(TexturaNatureza, new Rect2(334, 133, 22, 13), new Vector2(414, 374)).ZIndex = -3;

        var moldura = new List<Vector2I>();
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                if (x != 1 || y != 1)
                    moldura.Add(new Vector2I(x, y));

        var marmore = CriaCamada("Fonte", TexturaMarmore, moldura.ToArray());
        marmore.ZIndex = -2;
        marmore.Position = new Vector2(0, 16);
        for (int coluna = 10; coluna <= 14; coluna++)
        {
            for (int linha = 9; linha <= 12; linha++)
            {
                int x = coluna == 10 ? 0 : coluna == 14 ? 2 : 1;
                int y = linha == 9 ? 0 : linha == 12 ? 2 : 1;
                if (x != 1 || y != 1)
                    marmore.SetCell(new Vector2I(coluna, linha), 0, new Vector2I(x, y));
            }
        }
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
