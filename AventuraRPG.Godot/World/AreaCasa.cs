using System.Collections.Generic;
using Godot;
using Motor;

/* A Casa: área do Local CASA do Motor — sala com 4 paredes e uma porta
   que leva à Praça (LocalParaNorte do grafo do Motor).
   Visual (arte original em assets/arte, câmera vista do sul): o lar do
   protagonista ao fim da tarde. A parede norte mostra a face interna, as
   laterais só o topo e a parede sul a fachada, com a porta alinhada à saída.
   Lareira acesa, cantos de dormir, de leitura e da cozinha. */
public partial class AreaCasa : AreaLocal
{
    private static readonly Vector2 TamanhoSala = new Vector2(600, 400);

    private const string Arte = "res://assets/arte/";

    public AreaCasa(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoSala.X / 2, TamanhoSala.Y / 2);

    // Interior à meia-luz, mais quente: o fogo e a vela se destacam
    protected override Color Luz => new Color(0.94f, 0.84f, 0.74f);

    // Paredes incluídas: topo da parede norte em y = -96 e fachada até y = 496
    protected override Rect2 LimitesCamera => new Rect2(-32, -96, 664, 592);

    protected override string Superficie(Vector2 ponto) => "madeira";

    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.35f };
    public override string Musica => "lar";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Jogador e móveis são desenhados na ordem da posição Y (piso e
        // paredes ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaPisoEParedes();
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

    private void CriaPisoEParedes()
    {
        var tabuas = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
        var piso = CriaCamada("Piso", Arte + "piso_casa.png", tabuas);
        piso.ZIndex = -3;
        for (int coluna = 0; coluna < 19; coluna++)
            for (int linha = 0; linha < 13; linha++)
                piso.SetCell(new Vector2I(coluna, linha), 0, tabuas[Variacao(coluna, linha, 3)]);

        // Tiles da folha de paredes: topo (a espessura vista de cima), reboco,
        // reboco com esteio, lambri (dentro) e base de pedra (fachada)
        var topo = new Vector2I(0, 0);
        var reboco = new Vector2I(1, 0);
        var esteio = new Vector2I(2, 0);
        var lambri = new Vector2I(3, 0);
        var pedra = new Vector2I(4, 0);
        TileMapLayer Camada(Vector2 posicao)
        {
            var camada = CriaCamada("Parede", Arte + "parede_casa.png", topo, reboco, esteio, lambri, pedra);
            camada.ZIndex = -1; // abaixo de móveis e personagens
            camada.Position = posicao;
            return camada;
        }

        // Parede de frente (x -32..632). A sala não é múltipla do ladrilho: a última
        // coluna é uma camada à parte, rente à parede lateral
        void Frente(float y, Vector2I rodape)
        {
            void Coluna(TileMapLayer camada, int coluna, bool comEsteio)
            {
                camada.SetCell(new Vector2I(coluna, 0), 0, topo);
                camada.SetCell(new Vector2I(coluna, 1), 0, comEsteio ? esteio : reboco);
                camada.SetCell(new Vector2I(coluna, 2), 0, rodape);
            }
            var parede = Camada(new Vector2(-32, y));
            for (int coluna = 0; coluna < 20; coluna++)
                Coluna(parede, coluna, coluna % 5 == 0);
            Coluna(Camada(new Vector2(TamanhoSala.X, y)), 0, true);
        }

        // Laterais: só o topo, entre a parede norte e a fachada sul
        void Lateral(float x)
        {
            var camada = Camada(new Vector2(x, -64));
            for (int linha = 0; linha < 15; linha++)
                camada.SetCell(new Vector2I(0, linha), 0, topo);
        }

        Frente(-96, lambri); // norte: face interna, y -96..0 (a borda inferior é a colisão)
        Lateral(-32);
        Lateral(TamanhoSala.X);
        Frente(TamanhoSala.Y, pedra); // sul: fachada, y 400..496

        // Porta e janelas (apenas visual: a interação é da SaidaLocal)
        CriaSprite(Arte + "porta_casa.png", new Rect2(0, 0, 40, 58), new Vector2(435, 438)).ZIndex = -1;
        foreach (float x in new[] { 102f, 262f })
            CriaSprite(Arte + "janela_casa.png", new Rect2(36, 0, 36, 32), new Vector2(x, 434)).ZIndex = -1;
        foreach (float x in new[] { 190f, 374f })
        {
            CriaSprite(Arte + "janela_casa.png", new Rect2(0, 0, 36, 32), new Vector2(x, -62)).ZIndex = -1;

            // Sol da tarde entrando pelas janelas do norte, com poeira no ar
            Ambiente.Feixe(this, new[]
            {
                new Vector2(x + 4, -36), new Vector2(x + 32, -36),
                new Vector2(x + 84, 170), new Vector2(x + 28, 170),
            }, new Color(1f, 0.8f, 0.5f, 0.16f), new Color(1f, 0.8f, 0.5f, 0f));
            Ambiente.Particulas(this, new Rect2(x + 10, 0, 60, 150), new Color(1f, 0.93f, 0.75f, 0.8f), 8, new Vector2(3, 2));
        }
        CriaSprite(Arte + "enfeites_casa.png", new Rect2(60, 0, 30, 22), new Vector2(285, -62)).ZIndex = -1; // escudo sobre a lareira
        CriaSprite(Arte + "enfeites_casa.png", new Rect2(30, 0, 30, 22), new Vector2(505, -60)).ZIndex = -1; // quadro
    }

    // Móveis posicionados pela base, com colisão no pé; o centro, a porta e o
    // caminho até ela ficam livres
    private void CriaMobilia()
    {
        // Tapete no centro da sala (sem volume)
        CriaSprite(Arte + "tapete.png", new Rect2(0, 0, 136, 84), new Vector2(232, 158)).ZIndex = -2;

        // Lareira na parede norte, com o fogo na boca e o brilho na sala
        var lareira = Movel(Arte + "lareira.png", new Vector2(300, 14), new Vector2(48, 24)); // colisão funda: o jogador não tapa o fogo
        var fogo = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "fogo.png", 16),
            Centered = false,
            Position = new Vector2(-8, -19), // na boca da lareira (relativo à base)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        lareira.AddChild(fogo);
        fogo.Play();
        Ambiente.Brilho(this, new Vector2(300, 6), 110f, new Color(1f, 0.55f, 0.2f, 0.45f), true);
        Movel(Arte + "enfeites_casa.png", new Vector2(346, 14), new Vector2(26, 10), 30, 0); // lenha

        // Canto de dormir: cama, baú e a cômoda com flores
        Movel(Arte + "cama.png", new Vector2(20, 50), new Vector2(28, 40));
        CriaCama(new Vector2(50, 40), "Usar a cama");
        Movel(Arte + "bau.png", new Vector2(20, 72), new Vector2(22, 10));
        Movel(Arte + "comoda.png", new Vector2(66, 10), new Vector2(40, 12));

        // Canto de leitura: estante, escrivaninha com uma vela acesa e cadeira
        Movel(Arte + "estante_livros.png", new Vector2(450, 8), new Vector2(52, 12));
        var mesa = Movel(Arte + "mesa.png", new Vector2(540, 74), new Vector2(40, 14));
        mesa.AddChild(new Sprite2D
        {
            Texture = Recursos.Carrega<Texture2D>(Arte + "vela.png"),
            Centered = false,
            Position = new Vector2(-10, -23), // sobre o tampo (relativo à base)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        });
        Ambiente.Brilho(this, new Vector2(533, 52), 44f, new Color(1f, 0.75f, 0.35f, 0.35f), true);
        Movel(Arte + "cadeira.png", new Vector2(546, 98), new Vector2(14, 6), 20, 1);

        // Canto da cozinha: mesa posta com banquetas, barril, caixote e sacos
        Movel(Arte + "mesa_posta.png", new Vector2(110, 306), new Vector2(68, 24));
        Movel(Arte + "cadeira.png", new Vector2(110, 272), new Vector2(14, 6), 20, 0);
        Movel(Arte + "cadeira.png", new Vector2(58, 312), new Vector2(14, 6), 20, 1);
        Movel(Arte + "cadeira.png", new Vector2(162, 314), new Vector2(14, 6), 20, 1);
        Movel(Arte + "barril.png", new Vector2(18, 384), new Vector2(18, 8));
        Movel(Arte + "barril.png", new Vector2(42, 392), new Vector2(18, 8));
        Movel(Arte + "sacos.png", new Vector2(74, 394), new Vector2(20, 8));

        // Junto à porta: vasos e o caixote das compras
        Movel(Arte + "vasos.png", new Vector2(582, 392), new Vector2(12, 6), 20, 0);
        Movel(Arte + "vasos.png", new Vector2(562, 396), new Vector2(12, 6), 20, 1);
        Movel(Arte + "caixote.png", new Vector2(580, 236), new Vector2(18, 8));
        MovelAnimado(Arte + "gato.png", new Vector2(256, 60), 20, 0.8f); // dorme perto do fogo
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
