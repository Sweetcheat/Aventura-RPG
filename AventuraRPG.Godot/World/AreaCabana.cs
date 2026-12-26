using System.Collections.Generic;
using Godot;
using Motor;

/* A Cabana: área do Local CABANA_DOS_ALQUIMISTAS do Motor — sala com 4 paredes,
   porta sul para a Praça (LocalParaSul) e porta norte para o Jardim
   (LocalParaNorte). É aqui que o Motor entrega a quest "Limpe o Jardim dos
   Alquimistas" (Local.QuestDisponivelAqui) e onde ela é completada.
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   a oficina da alquimista, vista do sul como a Casa. Estantes de poções,
   ervas secando, um caldeirão borbulhando, a bancada com o alambique e o
   círculo alquímico no piso; a luz é fria, verde-azulada, contra a luz
   quente da Casa. A alquimista é só decoração: a quest é do Motor. */
public partial class AreaCabana : AreaLocal
{
    private static readonly Vector2 TamanhoSala = new Vector2(600, 400);

    private const string Arte = "res://assets/arte/";

    // A alquimista fica ao lado da bancada; a fala aparece com o jogador perto
    private static readonly Vector2 PosicaoAlquimista = new Vector2(416, 118);

    public AreaCabana(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoSala.X / 2, TamanhoSala.Y / 2);

    // Diante da alquimista
    protected override Vector2? PontoLoja => PosicaoAlquimista + new Vector2(0, 20);

    // Penumbra fria: o caldeirão, o alambique e a vela dão a cor da sala
    protected override Color Luz => new Color(0.72f, 0.76f, 0.82f);

    // Paredes incluídas: topo norte em y = -96 e fachada sul até y = 496
    protected override Rect2 LimitesCamera => new Rect2(-32, -96, 664, 592);

    protected override string Superficie(Vector2 ponto) => "madeira";

    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.25f, ["agua"] = 0.05f };
    public override string Musica => "alquimia";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Personagens e móveis são desenhados na ordem da posição Y (piso e
        // paredes ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaPisoEParedes();
        CriaMobilia();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoSala.X / 2, -20), new Vector2(TamanhoSala.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoSala.X / 2, TamanhoSala.Y + 20), new Vector2(TamanhoSala.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoSala.X + 20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40)); // direita

        // Saída: porta sul -> LocalParaSul (Praça); entrada na Praça perto da porta norte dela
        var saidaSul = CriaSaida(new Vector2(300, 345), Local.LocalParaSul);
        saidaSul.PosicaoEntradaDestino = new Vector2(550, 80);

        // Saída: porta norte -> LocalParaNorte (Jardim); entrada no Jardim perto da porta sul dele
        var saidaNorte = CriaSaida(new Vector2(300, 60), Local.LocalParaNorte);
        saidaNorte.PosicaoEntradaDestino = new Vector2(400, 520);
    }

    private void CriaPisoEParedes()
    {
        var variacoes = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
        var piso = CriaCamada("Piso", Arte + "piso_cabana.png", variacoes);
        piso.ZIndex = -3;
        for (int coluna = 0; coluna < 19; coluna++)
            for (int linha = 0; linha < 13; linha++)
                piso.SetCell(new Vector2I(coluna, linha), 0, variacoes[Variacao(coluna, linha, 3)]);

        // Tiles da folha de paredes: topo (a espessura vista de cima), reboco,
        // reboco com esteio e base de pedra
        var topo = new Vector2I(0, 0);
        var reboco = new Vector2I(1, 0);
        var esteio = new Vector2I(2, 0);
        var pedra = new Vector2I(3, 0);
        TileMapLayer Camada(Vector2 posicao)
        {
            var camada = CriaCamada("Parede", Arte + "parede_cabana.png", topo, reboco, esteio, pedra);
            camada.ZIndex = -1; // abaixo de móveis e personagens
            camada.Position = posicao;
            return camada;
        }

        // Parede de frente (21 colunas, x -32..640): topo, reboco e pedra
        void Frente(float y)
        {
            var camada = Camada(new Vector2(-32, y));
            for (int coluna = 0; coluna < 21; coluna++)
            {
                camada.SetCell(new Vector2I(coluna, 0), 0, topo);
                camada.SetCell(new Vector2I(coluna, 1), 0, coluna % 5 == 3 ? esteio : reboco);
                camada.SetCell(new Vector2I(coluna, 2), 0, pedra);
            }
        }

        // Laterais: só o topo, entre a parede norte e a fachada sul
        void Lateral(float x)
        {
            var camada = Camada(new Vector2(x, -64));
            for (int linha = 0; linha < 15; linha++)
                camada.SetCell(new Vector2I(0, linha), 0, topo);
        }

        Frente(-96); // norte: face interna, y -96..0 (a borda inferior é a colisão)
        Lateral(-32);
        Lateral(TamanhoSala.X);
        Frente(TamanhoSala.Y); // sul: fachada, y 400..496

        // Portas (apenas visual — a interação é da SaidaLocal) e janelas
        // para o Jardim, já de noite
        CriaSprite(Arte + "porta_cabana.png", new Rect2(0, 0, 36, 56), new Vector2(282, -56)).ZIndex = -1;
        CriaSprite(Arte + "porta_cabana.png", new Rect2(0, 0, 36, 56), new Vector2(282, 440)).ZIndex = -1;
        foreach (float x in new[] { 216f, 356f })
            CriaSprite(Arte + "janela.png", new Rect2(28, 0, 28, 26), new Vector2(x, -60)).ZIndex = -1;
        foreach (float x in new[] { 410f, 500f })
            CriaSprite(Arte + "ervas_secando.png", new Rect2(0, 0, 46, 24), new Vector2(x, -60)).ZIndex = -1;
    }

    // Móveis com volume, posicionados pela base; o centro da sala, o
    // caminho entre as portas e os pontos de entrada ficam livres
    private void CriaMobilia()
    {
        // Estantes de poções na parede norte
        Movel(Arte + "estante_pocoes.png", new Vector2(90, 6), new Vector2(54, 10), 54, 0);
        Movel(Arte + "estante_pocoes.png", new Vector2(148, 6), new Vector2(54, 10), 54, 1);

        // O cajado que ela deixa levar (ver Mundo.Magia)
        var cajado = Movel(Arte + "cajado_parede.png", new Vector2(236, 4), Vector2.Zero, 16, 0);
        var luz = Ambiente.Brilho(this, new Vector2(236, -34), 22f, new Color(0.6f, 0.4f, 1f, 0.5f), true);
        CriaPonto(Mundo.ACHADO_ID_CAJADO_DA_CABANA, new Vector2(236, 14), "Ver o cajado", aoRefletir: levado =>
        {
            cajado.RegionRect = new Rect2(levado ? 16 : 0, 0, 16, 46);
            luz.Visible = !levado;
        });

        // Caldeirão sobre as brasas, com bolhas subindo e brilho verde
        var caldeirao = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "caldeirao.png", 36, 4f),
            Centered = false,
            Position = new Vector2(140, 262),
            Offset = new Vector2(-18, -36),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(caldeirao);
        caldeirao.Play();
        AdicionaParede(new Vector2(140, 256), new Vector2(32, 12));
        Ambiente.Brilho(this, new Vector2(140, 236), 90f, new Color(0.3f, 1f, 0.7f, 0.42f), true);
        Ambiente.Brilho(this, new Vector2(140, 258), 26f, new Color(1f, 0.5f, 0.15f, 0.5f), true);
        Ambiente.Particulas(this, new Rect2(130, 220, 20, 4), new Color(0.6f, 1f, 0.8f, 0.9f), 5, new Vector2(0, -7));

        // Bancada com o alambique, o almofariz, o livro e a vela; a
        // alquimista ao lado, com um frasco que brilha
        Movel(Arte + "bancada.png", new Vector2(480, 128), new Vector2(76, 18));
        Ambiente.Brilho(this, new Vector2(513, 92), 40f, new Color(1f, 0.75f, 0.35f, 0.4f), true);
        Ambiente.Brilho(this, new Vector2(457, 100), 22f, new Color(0.4f, 0.8f, 1f, 0.45f), true);

        var alquimista = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "alquimista.png", 22, 1.5f),
            Centered = false,
            Position = PosicaoAlquimista,
            Offset = new Vector2(-11, -34),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(alquimista);
        alquimista.Play();
        AdicionaParede(PosicaoAlquimista - new Vector2(0, 4), new Vector2(16, 8));
        Ambiente.Brilho(this, PosicaoAlquimista + new Vector2(0, -14), 20f, new Color(0.3f, 1f, 0.7f, 0.35f), false);

        CriaFala(PosicaoAlquimista, 70f);

        // Anel de pedras sob o caldeirão; lenha e ervas armazenadas na parede
        // oeste e no canto sudoeste
        Movel(Arte + "anel_pedras.png", new Vector2(140, 272), Vector2.Zero).ZIndex = -2;
        Movel(Arte + "barril.png", new Vector2(36, 232), new Vector2(20, 10));
        Movel(Arte + "barril.png", new Vector2(62, 248), new Vector2(20, 10));
        Movel(Arte + "sacos.png", new Vector2(42, 300), new Vector2(24, 8));
        Movel(Arte + "caixote.png", new Vector2(40, 384), new Vector2(24, 10));
        Movel(Arte + "vasos.png", new Vector2(76, 392), new Vector2(14, 6), 20, 0);

        // Mesa de apoio no canto sudeste, com frascos prontos
        var mesa = Movel(Arte + "mesa.png", new Vector2(520, 316), new Vector2(40, 12));
        for (int i = 0; i < 3; i++)
            mesa.AddChild(new Sprite2D
            {
                Texture = Recursos.Carrega<Texture2D>(Arte + "frascos.png"),
                RegionEnabled = true,
                RegionRect = new Rect2(12 * i, 0, 12, 16),
                Centered = false,
                Position = new Vector2(-18 + 12 * i, -29 + (i % 2) * 2), // sobre o tampo (relativo à base)
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            });
        Movel(Arte + "bau.png", new Vector2(568, 392), new Vector2(22, 10));

        // Vasos e frascos esquecidos no chão
        Movel(Arte + "vasos.png", new Vector2(30, 40), new Vector2(14, 6), 20, 1);
        Movel(Arte + "vasos.png", new Vector2(574, 40), new Vector2(14, 6), 20, 2);
        Movel(Arte + "frascos.png", new Vector2(200, 22), Vector2.Zero, 12, 0);
        Movel(Arte + "frascos.png", new Vector2(560, 150), Vector2.Zero, 12, 2);

        // O círculo alquímico no centro e a poeira no ar
        Ambiente.Sigilo(this, new Vector2(300, 214), 42f, new Color(0.35f, 0.9f, 0.7f, 0.35f));
        Ambiente.Particulas(this, new Rect2(30, 20, 540, 340), new Color(0.85f, 1f, 0.9f, 0.5f), 18, new Vector2(2, -2));
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
