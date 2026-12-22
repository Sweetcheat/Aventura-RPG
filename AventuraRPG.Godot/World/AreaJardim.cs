using System.Collections.Generic;
using Godot;
using Motor;

/* O Jardim: área do Local JARDIM_DOS_ALQUIMISTAS do Motor — jardim aberto com
   os Ratos (Local.MonstrosVivosAqui do Motor, representados pelos
   Inimigo2D) e uma porta sul que leva de volta à Cabana (LocalParaSul do
   grafo do Motor).
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   o horto murado atrás da Cabana, ao anoitecer. Canteiros de lavanda e de
   flores rubras nas laterais, repolhos roídos e tocas onde estão os Ratos,
   o poço, cogumelos que brilham, vaga-lumes e, no centro, o mesmo círculo
   alquímico do piso da Cabana, cercado de lajes. O meio fica livre de
   colisões: é onde os Ratos perseguem o jogador. */
public partial class AreaJardim : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 600);

    private const string Arte = "res://assets/arte/";

    private static readonly Vector2 CentroCirculo = new Vector2(400, 250);

    public AreaJardim(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, TamanhoArea.Y / 2);

    // Anoitecer: azulado, com a luz quente das janelas e a fria dos cogumelos
    protected override Color Luz => new Color(0.64f, 0.70f, 0.88f);

    // Inclui as árvores além do muro norte e o fundo da Cabana ao sul
    protected override Rect2 LimitesCamera => new Rect2(-64, -150, 928, 846);

    // Os 3 Ratos do Jardim (MonstrosVivosAqui do Motor) ficam no meio do
    // jardim, junto às tocas, longe da porta
    protected override List<Vector2> PosicoesInimigos => new List<Vector2>
    {
        new Vector2(550, 300),
        new Vector2(620, 340),
        new Vector2(480, 340),
    };

    protected override string Superficie(Vector2 ponto) => "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["insetos"] = 0.4f, ["vento"] = 0.2f };
    public override string Musica => "alquimia";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Personagens, canteiros, poço e árvores são desenhados na ordem da
        // posição Y (chão e muros ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaChaoEMuros();
        CriaCaminho();
        CriaPlantas();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita

        // Saída: porta sul -> LocalParaSul (Cabana); entrada na Cabana perto da porta norte dela
        var saida = CriaSaida(new Vector2(400, 545), Local.LocalParaSul);
        saida.PosicaoEntradaDestino = new Vector2(300, 100);
    }

    private void CriaChaoEMuros()
    {
        // Grama em toda a vista (o último quadro tem flores: mais raro)
        var variacoes = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var grama = CriaCamada("Grama", Arte + "grama_jardim.png", variacoes);
        grama.ZIndex = -3;
        for (int coluna = -4; coluna < 29; coluna++)
            for (int linha = -6; linha < 23; linha++)
                grama.SetCell(new Vector2I(coluna, linha), 0, variacoes[Variacao(coluna, linha, 7) == 0 ? 3 : Variacao(linha, coluna, 3)]);

        // Muro de pedra: topo e face (com hera em algumas colunas) ao norte,
        // só o topo nas laterais
        var topoMuro = new Vector2I(0, 0);
        var faceMuro = new Vector2I(1, 0);
        var hera = new Vector2I(2, 0);
        TileMapLayer Muro(Vector2 posicao)
        {
            var camada = CriaCamada("Muro", Arte + "muro_jardim.png", topoMuro, faceMuro, hera);
            camada.ZIndex = -1;
            camada.Position = posicao;
            return camada;
        }
        var norte = Muro(new Vector2(-32, -64)); // y -64..0
        for (int coluna = 0; coluna < 27; coluna++)
        {
            norte.SetCell(new Vector2I(coluna, 0), 0, topoMuro);
            norte.SetCell(new Vector2I(coluna, 1), 0, Variacao(coluna, 1, 3) == 0 ? hera : faceMuro);
        }
        foreach (float x in new[] { -32f, TamanhoArea.X })
        {
            var lateral = Muro(new Vector2(x, -32));
            for (int linha = 0; linha < 20; linha++)
                lateral.SetCell(new Vector2I(0, linha), 0, topoMuro);
        }

        // Ao sul, os fundos da Cabana (a mesma parede de dentro): topo,
        // reboco e pedra, y 600..696, com a porta e as janelas acesas
        var topo = new Vector2I(0, 0);
        var reboco = new Vector2I(1, 0);
        var esteio = new Vector2I(2, 0);
        var pedra = new Vector2I(3, 0);
        var cabana = CriaCamada("Cabana", Arte + "parede_cabana.png", topo, reboco, esteio, pedra);
        cabana.ZIndex = -1;
        cabana.Position = new Vector2(-32, TamanhoArea.Y);
        for (int coluna = 0; coluna < 27; coluna++)
        {
            cabana.SetCell(new Vector2I(coluna, 0), 0, topo);
            cabana.SetCell(new Vector2I(coluna, 1), 0, coluna % 5 == 1 ? esteio : reboco);
            cabana.SetCell(new Vector2I(coluna, 2), 0, pedra);
        }
        CriaSprite(Arte + "porta_cabana.png", new Rect2(0, 0, 36, 56), new Vector2(382, 640)).ZIndex = -1;
        foreach (float x in new[] { 286f, 486f })
        {
            CriaSprite(Arte + "janela.png", new Rect2(0, 0, 28, 26), new Vector2(x, 636)).ZIndex = -1;
            Ambiente.Brilho(this, new Vector2(x + 14, 648), 46f, new Color(1f, 0.7f, 0.3f, 0.4f), true);
            Ambiente.Brilho(this, new Vector2(x + 14, 590), 40f, new Color(1f, 0.65f, 0.3f, 0.16f), false);
        }

        // Árvores além do muro norte (abaixo do muro, que esconde o pé)
        foreach (var (x, espelho) in new[] { (40f, false), (250f, true), (530f, false), (700f, true) })
        {
            var arvore = Movel(Arte + "arvore.png", new Vector2(x, -36), Vector2.Zero);
            arvore.ZIndex = -2;
            arvore.FlipH = espelho;
        }
    }

    // Lajes do caminho (rente ao chão, sem colisão): da porta da Cabana até
    // o círculo alquímico, o anel em volta dele e os ramais até os canteiros
    private void CriaCaminho()
    {
        int n = 0;
        void Laje(Vector2 posicao) => Movel(Arte + "laje.png", posicao.Round(), Vector2.Zero, 16, n++ % 3).ZIndex = -2;

        for (float y = 586; y > CentroCirculo.Y + 70; y -= 22)
            Laje(new Vector2(400 + (n % 2 == 0 ? -3 : 3), y));
        for (int i = 0; i < 20; i++)
            Laje(CentroCirculo + Vector2.FromAngle(Mathf.Tau * i / 20) * new Vector2(78, 62) + new Vector2(0, 6));
        for (float x = 300; x > 150; x -= 24)
            Laje(new Vector2(x, CentroCirculo.Y + 6 + (n % 2 == 0 ? -2 : 2)));
        for (float x = 500; x < 660; x += 24)
            Laje(new Vector2(x, CentroCirculo.Y + 6 + (n % 2 == 0 ? -2 : 2)));

        Ambiente.Sigilo(this, CentroCirculo, 50f, new Color(0.35f, 0.9f, 0.75f, 0.4f));
    }

    private void CriaPlantas()
    {
        // Canteiros elevados nas laterais: lavanda (0), flores rubras (1) e,
        // perto das tocas, repolhos roídos pelos Ratos (2)
        foreach (var (posicao, quadro) in new[]
        {
            (new Vector2(96, 180), 0), (new Vector2(96, 320), 1), (new Vector2(96, 460), 0),
            (new Vector2(704, 180), 2), (new Vector2(704, 470), 1),
        })
            Movel(Arte + "canteiro.png", posicao, new Vector2(64, 24), 64, quadro);

        // Tocas de onde saíram os Ratos
        foreach (var posicao in new[] { new Vector2(586, 282), new Vector2(664, 372), new Vector2(456, 372) })
            Movel(Arte + "toca.png", posicao, Vector2.Zero).ZIndex = -2;

        // Poço e regador no canto noroeste; árvore no canto nordeste
        Movel(Arte + "poco.png", new Vector2(170, 80), new Vector2(40, 16));
        Movel(Arte + "regador.png", new Vector2(206, 78), Vector2.Zero);
        Movel(Arte + "arvore.png", new Vector2(744, 100), new Vector2(18, 10));

        // Vasos junto à parede da Cabana, longe da porta
        Movel(Arte + "vasos.png", new Vector2(250, 594), new Vector2(14, 6), 20, 0);
        Movel(Arte + "vasos.png", new Vector2(556, 594), new Vector2(14, 6), 20, 2);

        // Cogumelos que brilham: no canto sudoeste e sob a árvore
        foreach (var posicao in new[] { new Vector2(50, 572), new Vector2(92, 586), new Vector2(712, 118), new Vector2(30, 96) })
        {
            var cogumelos = new AnimatedSprite2D
            {
                SpriteFrames = Quadros(Arte + "cogumelos.png", 22, 1.2f),
                Centered = false,
                Position = posicao,
                Offset = new Vector2(-11, -16),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            AddChild(cogumelos);
            cogumelos.Play();
            Ambiente.Brilho(this, posicao + new Vector2(0, -8), 30f, new Color(0.3f, 0.75f, 1f, 0.4f), false);
        }

        // Vaga-lumes sobre o jardim
        Ambiente.Vagalumes(this, new Rect2(0, 0, TamanhoArea.X, TamanhoArea.Y - 20), 26);
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
