using System.Collections.Generic;
using Godot;
using Motor;

/* A Praça: área do Local PRACA do Motor — praça aberta com fonte central e
   saídas para a Casa (LocalParaSul), a Cabana dos Alquimistas
   (LocalParaNorte), o Posto de Guarda (LocalParaLeste) e a Casa de Fazenda
   (LocalParaOeste) do grafo do Motor.
   Visual (arte original em assets/arte, câmera vista do sul): largo de pedra
   com a fonte, casas e a estalagem na borda norte, feira, carvalhos, lampiões
   e cerca ao sul; os caminhos de pedra levam às saídas, cada um com a sua
   placa. Uma sentinela guarda a estrada do Posto e pede o Passe de Aventureiro. */
public partial class AreaPraca : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 800);

    private const string Arte = "res://assets/arte/";

    // Fonte: o corpo cobre a bacia de pedra (x 320..480, y 320..432)
    private static readonly Rect2 ColisaoFonte = new Rect2(328, 340, 144, 88);

    // Objetos com volume: folha, largura do quadro (0 = folha inteira), quadro,
    // base (centro do pé, que ordena o desenho com o jogador) e colisão
    // (largura x altura) sobre a base. Casas e árvores fora dos limites da
    // área não precisam de colisão
    private static readonly (string Folha, int Largura, int Quadro, Vector2 Base, Vector2 Colisao)[] Cenario =
    {
        // Árvores atrás das casas e casas na borda norte; entre a de tabuinha
        // e a estalagem, a rua para a Cabana
        ("arvore_praca", 104, 0, new Vector2(-110, -40), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(118, -46), Vector2.Zero),
        ("arvore_praca", 104, 1, new Vector2(276, -40), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(486, -52), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(646, -44), Vector2.Zero),
        ("arvore_praca", 104, 1, new Vector2(850, -36), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(930, -20), Vector2.Zero),
        ("casa_tabuinha", 0, 0, new Vector2(44, 0), Vector2.Zero),
        ("casa_ardosia", 0, 0, new Vector2(204, 0), Vector2.Zero),
        ("casa_tabuinha", 0, 0, new Vector2(368, 0), Vector2.Zero),
        ("casa_estalagem", 0, 0, new Vector2(728, 0), Vector2.Zero),
        ("arbusto", 40, 1, new Vector2(124, 2), Vector2.Zero),
        ("arbusto", 40, 1, new Vector2(286, 2), Vector2.Zero),
        ("arbusto", 40, 0, new Vector2(454, 2), Vector2.Zero),
        ("barril", 0, 0, new Vector2(812, 6), Vector2.Zero),
        ("barril", 0, 0, new Vector2(836, 2), Vector2.Zero),
        ("arbusto", 40, 0, new Vector2(624, 4), Vector2.Zero),

        // Árvores e arbustos além das bordas oeste, leste e sul
        ("arvore_praca", 104, 0, new Vector2(-56, 160), Vector2.Zero),
        ("arbusto", 40, 1, new Vector2(-26, 300), Vector2.Zero),
        ("arvore", 0, 0, new Vector2(-60, 330), Vector2.Zero),
        ("arvore", 0, 0, new Vector2(-46, 590), Vector2.Zero),
        ("arvore_praca", 104, 1, new Vector2(-70, 770), Vector2.Zero),
        ("arvore", 0, 0, new Vector2(852, 170), Vector2.Zero),
        ("arbusto", 40, 0, new Vector2(832, 320), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(856, 620), Vector2.Zero),
        ("arbusto", 40, 1, new Vector2(836, 740), Vector2.Zero),
        ("arbusto", 40, 1, new Vector2(210, 868), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(90, 940), Vector2.Zero),
        ("arbusto", 40, 0, new Vector2(590, 862), Vector2.Zero),
        ("arvore_praca", 104, 0, new Vector2(700, 950), Vector2.Zero),
        ("arvore", 0, 0, new Vector2(290, 950), Vector2.Zero),

        // Feira na borda norte do largo
        ("barril", 0, 0, new Vector2(196, 236), new Vector2(18, 8)),
        ("barril", 0, 0, new Vector2(218, 242), new Vector2(18, 8)),
        ("banca", 84, 0, new Vector2(274, 244), new Vector2(76, 18)),
        ("banca", 84, 1, new Vector2(366, 244), new Vector2(76, 18)),
        ("sacos", 0, 0, new Vector2(422, 242), new Vector2(20, 8)),
        ("caixote", 0, 0, new Vector2(446, 238), new Vector2(18, 8)),

        // Bancos voltados para a fonte
        ("banco", 0, 0, new Vector2(488, 262), new Vector2(50, 8)),
        ("banco", 0, 0, new Vector2(256, 520), new Vector2(50, 8)),

        // Árvores e arbustos nos gramados, longe dos caminhos
        ("arvore_praca", 104, 1, new Vector2(700, 236), new Vector2(18, 10)),
        ("arvore_praca", 104, 0, new Vector2(90, 246), new Vector2(18, 10)),
        ("arbusto", 40, 1, new Vector2(150, 604), new Vector2(30, 10)),
        ("arbusto", 40, 1, new Vector2(652, 604), new Vector2(30, 10)),
        ("arbusto", 40, 0, new Vector2(684, 612), new Vector2(30, 10)),
        ("arvore", 0, 0, new Vector2(78, 716), new Vector2(18, 10)),
        ("arvore_praca", 104, 0, new Vector2(560, 716), new Vector2(18, 10)),
        ("arbusto", 40, 0, new Vector2(250, 700), new Vector2(30, 10)),

        // Placas junto às saídas
        ("placa_praca", 34, 0, new Vector2(470, 790), new Vector2(10, 6)),
        ("placa_praca", 34, 1, new Vector2(630, 100), new Vector2(10, 6)),
        ("placa_praca", 34, 2, new Vector2(40, 484), new Vector2(10, 6)),
        ("placa_praca", 34, 3, new Vector2(752, 484), new Vector2(10, 6)),
    };

    // Lampiões acesos nos cantos do largo e na rua para a Cabana
    private static readonly Vector2[] Lampioes =
    {
        new Vector2(190, 346), new Vector2(610, 346), new Vector2(190, 548), new Vector2(610, 548), new Vector2(500, 96),
    };

    // Tufos de flores (sem volume), pela base, e o quadro da folha
    private static readonly (Vector2 Base, int Quadro)[] Flores =
    {
        (new Vector2(110, 316), 0), (new Vector2(128, 324), 2), (new Vector2(60, 340), 5), (new Vector2(100, 532), 4),
        (new Vector2(180, 664), 3), (new Vector2(198, 672), 0), (new Vector2(290, 752), 6), (new Vector2(500, 640), 7),
        (new Vector2(620, 752), 1), (new Vector2(700, 660), 2), (new Vector2(718, 666), 5), (new Vector2(700, 500), 6),
        (new Vector2(690, 320), 3), (new Vector2(30, 130), 1), (new Vector2(470, 150), 4), (new Vector2(660, 120), 0),
        (new Vector2(170, 90), 2), (new Vector2(300, 110), 7), (new Vector2(330, 118), 3), (new Vector2(740, 90), 5),
        (new Vector2(140, 480), 1), (new Vector2(330, 620), 5), (new Vector2(480, 600), 0), (new Vector2(40, 600), 3),
    };

    public AreaPraca(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, 300f);

    // Luz de fim de tarde, dourada: a da Fazenda, um pouco mais cedo
    protected override Color Luz => new Color(1f, 0.93f, 0.84f);

    // Inclui os telhados ao norte e as árvores além da cerca ao sul
    protected override Rect2 LimitesCamera => new Rect2(-160, -210, 1120, 1170);

    // O Rato da Praça fica ao lado da fonte, ao alcance do jogador
    protected override List<Vector2> PosicoesInimigos => new List<Vector2>
    {
        new Vector2(550, 450),
    };

    // Diante das bancas da feira
    protected override Vector2? PontoLoja => new Vector2(320, 264);

    // Pedra no largo e nos quatro caminhos (ver CriaChao); grama no resto
    protected override string Superficie(Vector2 ponto) =>
        (ponto.X is > 164 and < 636 && ponto.Y is > 196 and < 572)
        || ponto.Y is > 352 and < 448
        || (ponto.X is > 512 and < 608 && ponto.Y < 208)
        || (ponto.X is > 352 and < 448 && ponto.Y > 560) ? "pedra" : "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["agua"] = 0.12f, ["passaros"] = 0.35f, ["vento"] = 0.12f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // O jogador e os inimigos são desenhados na ordem da posição Y junto
        // com casas, árvores e bancas (passam por trás ou pela frente); o
        // chão fica abaixo de tudo pelo ZIndex
        YSortEnabled = true;
        CriaChao();
        CriaLargo();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita

        AdicionaParede(ColisaoFonte.GetCenter(), ColisaoFonte.Size);

        // A sentinela na estrada do Posto (quem decide a passagem é o Motor;
        // a fala vem do Jogo)
        var sentinela = new Vector2(772, 356);
        MovelAnimado(Arte + "sentinela.png", sentinela, 34, 1.1f).FlipH = true;
        AdicionaParede(sentinela - new Vector2(0, 4), new Vector2(16, 8));
        CriaFala(sentinela, 76);

        // O arco da ronda, num cavalete à beira da estrada (ver Mundo.Magia)
        var cavalete = Movel(Arte + "cavalete_arco.png", new Vector2(676, 330), new Vector2(28, 6), 30, 0);
        CriaPonto(Mundo.ACHADO_ID_ARCO_DA_PRACA, new Vector2(676, 334), "Ver o arco", aoRefletir: levado => cavalete.RegionRect = new Rect2(levado ? 30 : 0, 0, 30, 42));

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

    // Grama em toda a vista (inclusive além dos limites da área) e, sobre
    // ela, o largo e os caminhos de pedra, com a beira de grama irregular
    private void CriaChao()
    {
        var variacoes = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var grama = CriaCamada("Grama", Arte + "grama_praca.png", variacoes);
        grama.ZIndex = -3;
        for (int coluna = -6; coluna < 31; coluna++)
            for (int linha = -9; linha < 31; linha++)
                grama.SetCell(new Vector2I(coluna, linha), 0, variacoes[Variacao(coluna, linha, 7) == 0 ? 3 : Variacao(linha, coluna, 3)]);

        var celulas = new HashSet<Vector2I>();
        void Retangulo(int coluna0, int linha0, int coluna1, int linha1)
        {
            for (int coluna = coluna0; coluna <= coluna1; coluna++)
                for (int linha = linha0; linha <= linha1; linha++)
                    celulas.Add(new Vector2I(coluna, linha));
        }
        Retangulo(5, 6, 19, 17);     // largo: x 160..640, y 192..576
        Retangulo(16, -9, 18, 5);    // rua para a Cabana (norte), centrada em x 560
        Retangulo(11, 18, 13, 31);   // caminho da Casa (sul), centrado em x 400
        Retangulo(-7, 11, 4, 13);    // caminho da Fazenda (oeste), centrado em y 400
        Retangulo(20, 11, 31, 13);   // caminho do Posto (leste)

        // A folha é um desenho contínuo de 64x64: o tile vem da paridade da célula
        var pedra = CriaCamada("Pedra", Arte + "pedra_praca.png", variacoes);
        pedra.ZIndex = -3;
        var beiras = new Vector2I[20];
        for (int i = 0; i < beiras.Length; i++)
            beiras[i] = new Vector2I(i, 0);
        var beira = CriaCamada("Beira", Arte + "beira_praca.png", beiras);
        beira.ZIndex = -2;
        foreach (var celula in celulas)
        {
            pedra.SetCell(celula, 0, new Vector2I((celula.X & 1) + 2 * (celula.Y & 1), 0));

            // Quadro da beira: soma dos lados com grama; sem nenhum, o canto
            // interno em que falta só a célula da diagonal
            bool Grama(int x, int y) => !celulas.Contains(celula + new Vector2I(x, y));
            int quadro = (Grama(0, -1) ? 1 : 0) + (Grama(1, 0) ? 2 : 0) + (Grama(0, 1) ? 4 : 0) + (Grama(-1, 0) ? 8 : 0);
            if (quadro == 0)
                quadro = Grama(-1, -1) ? 16 : Grama(1, -1) ? 17 : Grama(1, 1) ? 18 : Grama(-1, 1) ? 19 : 0;
            if (quadro > 0)
                beira.SetCell(celula, 0, beiras[quadro]);
        }

        // Cerca na borda sul (a mesma da Fazenda), aberta no caminho da Casa
        var trave = new Vector2I(0, 0);
        var cerca = CriaCamada("Cerca", Arte + "cerca.png", trave);
        cerca.ZIndex = -1;
        for (int coluna = -5; coluna < 30; coluna++)
            if (coluna is < 11 or > 13)
                cerca.SetCell(new Vector2I(coluna, 25), 0, trave);
    }

    private void CriaLargo()
    {
        foreach (var (folha, largura, quadro, pe, colisao) in Cenario)
            Movel(Arte + folha + ".png", pe, colisao, largura, quadro);
        foreach (var (pe, quadro) in Flores)
            Movel(Arte + "flores_praca.png", pe, Vector2.Zero, 18, quadro).ZIndex = -1;

        // A fonte: água correndo da taça para a bacia
        MovelAnimado(Arte + "fonte_praca.png", new Vector2(400, 432), 160, 7f);

        // Lampiões já acesos ao cair da tarde
        foreach (var pe in Lampioes)
        {
            MovelAnimado(Arte + "lampiao.png", pe, 24, 4f, 2);
            AdicionaParede(pe - new Vector2(0, 3), new Vector2(10, 6));
            Ambiente.Brilho(this, pe - new Vector2(0, 50), 46f, new Color(1f, 0.72f, 0.32f, 0.38f), true);
        }

        // Vida no largo: feirantes atrás das bancas, o gato no banco e pombos
        MovelAnimado(Arte + "feirante.png", new Vector2(320, 226), 22, 1.2f);
        MovelAnimado(Arte + "gato.png", new Vector2(490, 263), 20, 0.8f).Offset += new Vector2(0, -14);
        foreach (var (pe, espelho) in new[] { (new Vector2(300, 470), false), (new Vector2(322, 484), true), (new Vector2(284, 490), false), (new Vector2(530, 330), true) })
            Pombo(pe, espelho);

        // Fumaça das chaminés, folhas no ar e brilho na água da fonte
        foreach (var x in new[] { 77f, 237f, 401f, 779f })
            Ambiente.Particulas(this, new Rect2(x - 4, x > 700 ? -168 : -138, 8, 4), new Color(0.88f, 0.85f, 0.82f, 0.5f), 9, new Vector2(5, -12));
        Ambiente.Particulas(this, new Rect2(-160, -100, 1120, 1000), new Color(1f, 0.85f, 0.45f, 0.7f), 60, new Vector2(8, 4));
        Ambiente.Cintilar(this, new Rect2(344, 372, 112, 40), 5);
    }

    // Um pombo que cisca no largo e levanta voo quando o jogador chega perto
    private void Pombo(Vector2 pe, bool espelho)
    {
        var pombo = MovelAnimado(Arte + "pombo.png", pe, 14, 1.3f + pe.X % 3 * 0.3f, 2);
        pombo.FlipH = espelho;
        var perto = new Area2D { Position = pe, CollisionMask = Camadas.Jogador };
        perto.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 34f } });
        AddChild(perto);
        perto.BodyEntered += corpo =>
        {
            if (corpo != Jogador || !pombo.IsPlaying())
                return;
            pombo.Stop(); // já voou: não ouve mais ninguém
            pombo.SpriteFrames = Quadros(Arte + "pombo.png", 14);
            pombo.Frame = 2;
            pombo.ZIndex = 5;
            float lado = pe.X < Jogador.Position.X ? -1f : 1f;
            pombo.FlipH = lado > 0f;
            var voo = pombo.CreateTween();
            voo.TweenProperty(pombo, "position", pe + new Vector2(lado * 190f, -210f), 1.6).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Sine);
            voo.Parallel().TweenProperty(pombo, "modulate:a", 0f, 0.4).SetDelay(1.2);
        };
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
