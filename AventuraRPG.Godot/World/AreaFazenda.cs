using System.Collections.Generic;
using Godot;
using Motor;

/* A Casa de Fazenda: área do Local CASA_DA_FAZENDA do Motor — terreiro em
   frente à casa, com saída leste para a Praça (LocalParaLeste) e oeste para
   a Area dos Camponeses (LocalParaOeste). É aqui que o Motor entrega a quest
   "Limpar a área dos camponeses" (Local.QuestDisponivelAqui) e onde ela é
   completada.
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   o terreiro ao fim da tarde, dourado. A casa de palha e enxaimel com as
   janelas acesas e fumaça na chaminé, o fazendeiro na frente dela, feno,
   a carroça da colheita, galinhas, a horta e o trigal atrás da cerca. O
   caminho de terra liga as duas saídas. O fazendeiro é decoração: a fala
   (AreaLocal.DefineFala) é escolhida pelo Jogo pelo estado da quest. */
public partial class AreaFazenda : AreaLocal
{
    private static readonly Vector2 TamanhoSala = new Vector2(600, 400);

    private const string Arte = "res://assets/arte/";

    private static readonly Vector2 PosicaoFazendeiro = new Vector2(228, 132);

    public AreaFazenda(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoSala.X / 2, TamanhoSala.Y / 2);

    // Fim de tarde dourado: mais quente que a Praça
    protected override Color Luz => new Color(1f, 0.9f, 0.76f);

    // Inclui o trigal além da cerca norte e a cerca sul
    protected override Rect2 LimitesCamera => new Rect2(-48, -72, 696, 504);

    protected override string Superficie(Vector2 ponto) => ponto.Y is > 160 and < 224 ? "terra" : "grama";

    private static readonly Dictionary<string, float> Sons = new() { ["passaros"] = 0.4f, ["vento"] = 0.25f };
    public override string Musica => "campo";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Personagens, casa, feno e carroça são desenhados na ordem da
        // posição Y (chão e cercas ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaChao();
        CercaETrigal(TamanhoSala, 5);
        CriaTerreiro();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoSala.X / 2, -20), new Vector2(TamanhoSala.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoSala.X / 2, TamanhoSala.Y + 20), new Vector2(TamanhoSala.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoSala.X + 20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40)); // direita

        // Saída: porta leste -> LocalParaLeste (Praça); entrada na Praça perto da porta oeste dela
        var saidaLeste = CriaSaida(new Vector2(500, 200), Local.LocalParaLeste);
        saidaLeste.PosicaoEntradaDestino = new Vector2(100, 400);

        // Saída: porta oeste -> LocalParaOeste (Area dos Camponeses); entrada na area perto da porta leste dela
        var saidaOeste = CriaSaida(new Vector2(100, 200), Local.LocalParaOeste);
        saidaOeste.PosicaoEntradaDestino = new Vector2(700, 300);
    }

    private void CriaChao()
    {
        // Grama dourada; o caminho de terra (linhas 5 e 6, y 160..224) cruza
        // o terreiro de leste a oeste e sobe até a porta da casa
        var grama = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var chao = CriaCamada("Grama", Arte + "grama_fazenda.png", grama);
        chao.ZIndex = -3;
        var terra = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
        var caminho = CriaCamada("Caminho", Arte + "caminho_terra.png", terra);
        caminho.ZIndex = -3;
        for (int coluna = -3; coluna < 22; coluna++)
            for (int linha = -4; linha < 15; linha++)
            {
                bool porta = coluna == 9 && linha >= 3 && linha <= 5;
                if (linha == 5 || linha == 6 || porta)
                    caminho.SetCell(new Vector2I(coluna, linha), 0, terra[porta ? 2 : linha - 5]);
                else
                    chao.SetCell(new Vector2I(coluna, linha), 0, grama[Variacao(coluna, linha, 9) == 0 ? 3 : Variacao(linha, coluna, 3)]);
            }
    }

    private void CriaTerreiro()
    {
        // A casa: a base da fachada em y = 100, colisão em todo o pé
        Movel(Arte + "casa_fazenda.png", new Vector2(300, 100), new Vector2(156, 100));
        foreach (float x in new[] { 246f, 355f })
            Ambiente.Brilho(this, new Vector2(x, 46), 30f, new Color(1f, 0.75f, 0.35f, 0.35f), true);
        // Fumaça da chaminé
        Ambiente.Particulas(this, new Rect2(334, -40, 8, 4), new Color(0.85f, 0.82f, 0.78f, 0.5f), 10, new Vector2(5, -12));

        // O fazendeiro, à esquerda da porta, com a fala acima
        var fazendeiro = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "fazendeiro.png", 24, 1.4f),
            Centered = false,
            Position = PosicaoFazendeiro,
            Offset = new Vector2(-12, -36),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(fazendeiro);
        fazendeiro.Play();
        AdicionaParede(PosicaoFazendeiro - new Vector2(0, 4), new Vector2(16, 8));
        CriaFala(PosicaoFazendeiro, 70f);

        // Feno e sacos no canto noroeste; carroça da colheita e barril a leste
        Movel(Arte + "feno.png", new Vector2(64, 120), new Vector2(40, 14));
        Movel(Arte + "feno.png", new Vector2(120, 92), new Vector2(40, 14)).FlipH = true;
        Movel(Arte + "sacos.png", new Vector2(176, 104), new Vector2(20, 8));
        Movel(Arte + "carroca.png", new Vector2(470, 120), new Vector2(54, 12));
        Movel(Arte + "barril.png", new Vector2(402, 104), new Vector2(18, 8));
        Movel(Arte + "caixote.png", new Vector2(540, 116), new Vector2(18, 8));

        // Horta no sudoeste (rente ao chão, sem colisão): abóboras e repolhos
        var solo = CriaCamada("Horta", Arte + "solo_arado.png", new Vector2I(0, 0), new Vector2I(1, 0));
        solo.ZIndex = -2;
        for (int coluna = 1; coluna < 6; coluna++)
            for (int linha = 8; linha < 11; linha++)
                solo.SetCell(new Vector2I(coluna, linha), 0, new Vector2I(Variacao(coluna, linha, 2), 0));
        for (int linha = 0; linha < 3; linha++)
            for (float x = 48; x < 192; x += 26)
                Movel(Arte + "plantas.png", new Vector2(x + (linha % 2) * 10, 284 + linha * 32), Vector2.Zero, 20, linha == 1 ? 4 : 0);
        Movel(Arte + "utensilios.png", new Vector2(224, 300), Vector2.Zero, 30, 2).ZIndex = -1;

        // Feno e carroça no sudeste; galinhas ciscando no terreiro
        Movel(Arte + "feno.png", new Vector2(540, 372), new Vector2(40, 14));
        foreach (var (posicao, espelho) in new[] { (new Vector2(420, 290), false), (new Vector2(452, 318), true), (new Vector2(390, 330), false), (new Vector2(300, 264), true) })
            Galinha(posicao, espelho);

        // Palha dourada no ar
        Ambiente.Particulas(this, new Rect2(-48, -60, 696, 480), new Color(1f, 0.9f, 0.55f, 0.6f), 40, new Vector2(8, 2));
    }

    // Uma galinha que cisca: bica no lugar e anda um pouco de um lado ao outro
    private void Galinha(Vector2 posicao, bool espelho)
    {
        var galinha = new AnimatedSprite2D
        {
            SpriteFrames = Quadros(Arte + "galinha.png", 16, 1.5f + posicao.X % 3 * 0.4f),
            Centered = false,
            Position = posicao,
            Offset = new Vector2(-8, -13),
            FlipH = espelho,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(galinha);
        galinha.Play();

        float passo = espelho ? -16f : 16f;
        var vaivem = galinha.CreateTween().SetLoops();
        vaivem.TweenInterval(1.5 + posicao.Y % 2);
        vaivem.TweenProperty(galinha, "position:x", posicao.X + passo, 1.2);
        vaivem.TweenCallback(Callable.From(() => galinha.FlipH = !galinha.FlipH));
        vaivem.TweenInterval(2.0);
        vaivem.TweenProperty(galinha, "position:x", posicao.X, 1.2);
        vaivem.TweenCallback(Callable.From(() => galinha.FlipH = !galinha.FlipH));
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
