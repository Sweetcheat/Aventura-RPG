using System.Collections.Generic;
using Godot;
using Motor;

/* O Posto de Guarda: área do Local POSTO_DE_GUARDA do Motor — quartel com
   porta oeste para a Praça (LocalParaOeste) e porta leste para a Ponte
   (LocalParaLeste). A regra de entrada (Passe de Aventureiro,
   Local.ItemNecessarioEntrar) é do Motor: o Godot apenas chama a Partida e
   exibe o resultado; se o Motor bloquear a entrada, o jogador fica na área
   atual e a mensagem de gate vem do Motor.
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   o último lugar seguro, ao pôr do sol. O pátio de pedra termina na muralha e
   no portão entre duas torres; a estrada segue para um chão mais frio. O
   capitão guarda o portão e faz continência quando o passe é apresentado. */
public partial class AreaPosto : AreaLocal
{
    private static readonly Vector2 TamanhoSala = new Vector2(600, 400);

    private const string Arte = "res://assets/arte/";

    private static readonly Vector2 Capitao = new Vector2(456, 160);

    private AnimatedSprite2D _capitao;

    public AreaPosto(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoSala.X / 2, TamanhoSala.Y / 2);

    // O sol se põe do lado do povoado
    protected override Color Luz => new Color(1f, 0.80f, 0.68f);

    // Inclui a muralha norte e o começo da estrada além do portão
    protected override Rect2 LimitesCamera => new Rect2(-64, -100, 800, 540);

    protected override Vector2? PontoLoja => Capitao + new Vector2(0, 14);
    protected override string Superficie(Vector2 ponto) => ponto.X > 40 ? "pedra" : "terra";

    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.35f, ["vento"] = 0.4f, ["agua"] = 0.06f };
    public override string Musica => "vigia";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaCenario()
    {
        // Personagens, torres e objetos são desenhados na ordem da posição Y
        // (chão e muralha ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        CriaChao();
        CriaMuralha();
        CriaPatio();
        CriaGuarda();

        // Paredes (limites da área)
        AdicionaParede(new Vector2(TamanhoSala.X / 2, -20), new Vector2(TamanhoSala.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoSala.X / 2, TamanhoSala.Y + 20), new Vector2(TamanhoSala.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoSala.X + 20, TamanhoSala.Y / 2), new Vector2(40, TamanhoSala.Y + 40)); // direita

        // Saída: porta oeste -> LocalParaOeste (Praça); entrada na Praça perto da porta leste dela
        var saidaOeste = CriaSaida(new Vector2(100, 200), Local.LocalParaOeste);
        saidaOeste.PosicaoEntradaDestino = new Vector2(700, 400);

        // Saída: porta leste -> LocalParaLeste (Ponte); entrada na Ponte na extremidade oeste
        var saidaLeste = CriaSaida(new Vector2(500, 200), Local.LocalParaLeste);
        saidaLeste.PosicaoEntradaDestino = new Vector2(100, 150);

        // Portinhola norte -> LocalParaNorte (Pouso da Légua): o atalho, trancado por fora
        CriaSaida(new Vector2(470, 44), Local.LocalParaNorte).PosicaoEntradaDestino = new Vector2(640, 165);
        _portinhola = Movel(Arte + "portinhola.png", new Vector2(470, 8), Vector2.Zero, 76, 0);
        _portinhola.ZIndex = -1;
    }

    private Sprite2D _portinhola;

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        _portinhola.RegionRect = new Rect2(partida.Jogador.Fez(Mundo.ACHADO_ID_TRANCA) ? 76 : 0, 0, 76, 70);
    }

    // O capitão confere o passe: continência por um instante
    public void Continencia()
    {
        _capitao.Play("continencia");
    }

    private void CriaChao()
    {
        var grama = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var terra = new[] { new Vector2I(0, 0), new Vector2I(1, 0) };
        var povoado = CriaCamada("Grama", Arte + "grama_fazenda.png", grama);
        var fora = CriaCamada("Fora", Arte + "grama_jardim.png", grama);
        var estrada = CriaCamada("Estrada", Arte + "caminho_terra.png", terra);
        var patio = CriaCamada("Patio", Arte + "patio_pedra.png", grama[0], grama[1], grama[2]);
        // As mesmas pedras da Ponte ligam os dois portões
        var passagem = CriaCamada("Passagem", Arte + "ponte_piso.png", grama[0], grama[1]);
        povoado.ZIndex = fora.ZIndex = estrada.ZIndex = patio.ZIndex = -3;
        // O caminho fica centrado nas saídas (y 200)
        estrada.Position = passagem.Position = new Vector2(0, 8);
        estrada.ZIndex = passagem.ZIndex = -2;
        passagem.Modulate = new Color(1f, 0.96f, 0.88f);
        // Além do portão, a luz do povoado já não chega
        fora.Modulate = new Color(0.8f, 0.85f, 1f);

        for (int coluna = -3; coluna < 24; coluna++)
        {
            for (int linha = -5; linha < 15; linha++)
            {
                var celula = new Vector2I(coluna, linha);
                if (coluna >= 2 && coluna < 18 && linha >= 0 && linha < 14)
                    patio.SetCell(celula, 0, grama[Variacao(coluna, linha, 3)]);
                else
                    (coluna < 18 ? povoado : fora).SetCell(celula, 0, grama[Variacao(coluna, linha, 9) == 0 ? 3 : Variacao(linha, coluna, 3)]);
            }
            for (int i = 0; i < 2; i++)
                if (coluna < 2 || coluna >= 19)
                    estrada.SetCell(new Vector2I(coluna, 5 + i), 0, terra[i]);
                else
                    passagem.SetCell(new Vector2I(coluna, 5 + i), 0, grama[Variacao(coluna, i, 2)]);
        }
    }

    private void CriaMuralha()
    {
        // Ao norte, a muralha vista de frente (a base fica em y = 6), com a
        // porta do alojamento
        for (int i = 0; i < 18; i++)
            CriaSprite(Arte + "muralha.png", new Rect2(Variacao(i, 3, 3) == 0 ? 32 : 0, 0, 32, 72), new Vector2(i * 32, -66)).ZIndex = -1;
        for (float x = -40; x < 560; x += 74)
            Movel(Arte + "arvore.png", new Vector2(x, -48 - Variacao((int)x, 1, 3) * 6), Vector2.Zero).ZIndex = -2;
        Movel(Arte + "porta_cabana.png", new Vector2(300, 6), Vector2.Zero).ZIndex = -1;

        // A leste, a muralha corre de norte a sul, vista de cima, aberta no
        // portão entre as duas torres
        var muro = CriaCamada("Muro", Arte + "muralha_topo.png", Vector2I.Zero);
        muro.Position = new Vector2(8, 0);
        muro.ZIndex = -1;
        foreach (var (de, ate) in new[] { (-4, 3), (9, 14) })
            for (int linha = de; linha <= ate; linha++)
                muro.SetCell(new Vector2I(18, linha), 0, Vector2I.Zero);
        AdicionaParede(new Vector2(592, 70), new Vector2(48, 180));
        AdicionaParede(new Vector2(592, 325), new Vector2(48, 150));
        Movel(Arte + "torre.png", new Vector2(600, 164), Vector2.Zero);
        Movel(Arte + "torre.png", new Vector2(600, 386), Vector2.Zero);
        Movel(Arte + "portao.png", new Vector2(552, 158), new Vector2(24, 8));

        // O mundo lá fora: pinheiros escuros à beira da estrada
        foreach (var (x, y, quadro) in new[] { (664f, 70f, 0), (712f, 130f, 1), (690f, 340f, 1), (730f, 410f, 0), (668f, 430f, 0) })
            Movel(Arte + "pinheiro.png", new Vector2(x, y), Vector2.Zero, 80, quadro);
        Ambiente.Nevoa(this, new Rect2(660, 60, 120, 340), new Color(0.6f, 0.68f, 0.9f, 0.16f), 10, 6f);
    }

    private void CriaPatio()
    {
        // Braseiros dos dois lados do portão e junto à porta do alojamento
        foreach (var posicao in new[] { new Vector2(520, 150), new Vector2(536, 268), new Vector2(252, 26), new Vector2(348, 26) })
        {
            MovelAnimado(Arte + "braseiro.png", posicao, 26, 9f);
            AdicionaParede(posicao - new Vector2(0, 4), new Vector2(20, 8));
            Ambiente.Brilho(this, posicao + new Vector2(0, -26), 58f, new Color(1f, 0.55f, 0.2f, 0.38f), true);
            Ambiente.Particulas(this, new Rect2(posicao.X - 6, posicao.Y - 46, 12, 14), new Color(1f, 0.6f, 0.25f, 0.9f), 4, new Vector2(1, -9));
        }

        foreach (float x in new[] { 200f, 400f })
            MovelAnimado(Arte + "estandarte.png", new Vector2(x, 24), 28, 5f);

        // Canto de armas e de treino
        Movel(Arte + "armeiro.png", new Vector2(130, 44), new Vector2(42, 10));
        CriaPonto(Mundo.ACHADO_ID_ARMEIRO_DO_POSTO, new Vector2(130, 60), "Ver o armeiro");
        Movel(Arte + "barril.png", new Vector2(84, 40), new Vector2(18, 8));
        Movel(Arte + "caixote.png", new Vector2(176, 340), new Vector2(18, 8));
        Movel(Arte + "sacos.png", new Vector2(204, 352), new Vector2(22, 8));
        Movel(Arte + "boneco_treino.png", new Vector2(330, 316), new Vector2(10, 6));
        Movel(Arte + "boneco_treino.png", new Vector2(396, 334), new Vector2(10, 6));
        Movel(Arte + "feno.png", new Vector2(100, 366), new Vector2(40, 12));
        Movel(Arte + "barril.png", new Vector2(470, 372), new Vector2(18, 8));

        Ambiente.Particulas(this, new Rect2(-64, -60, 660, 480), new Color(1f, 0.85f, 0.6f, 0.5f), 30, new Vector2(9, 1));
    }

    private void CriaGuarda()
    {
        // Respira (e o 3º quadro pisca); o 4º é a continência, à parte
        _capitao = MovelAnimado(Arte + "guarda.png", Capitao, 48, 1.4f, 3);
        var quadros = _capitao.SpriteFrames;
        quadros.SetFrame("default", 2, quadros.GetFrameTexture("default", 2), 0.2f);
        quadros.AddAnimation("continencia");
        quadros.SetAnimationLoopMode("continencia", SpriteFrames.LoopMode.None);
        quadros.SetAnimationSpeed("continencia", 0.5f);
        quadros.AddFrame("continencia", new AtlasTexture { Atlas = Recursos.Carrega<Texture2D>(Arte + "guarda.png"), Region = new Rect2(3 * 48, 0, 48, 50) });
        _capitao.AnimationFinished += () => _capitao.Play("default");
        AdicionaParede(Capitao - new Vector2(0, 5), new Vector2(26, 10));
        CriaFala(Capitao, 84);

        var sentinela = MovelAnimado(Arte + "sentinela.png", new Vector2(508, 288), 34, 1.1f);
        sentinela.FlipH = true;
        AdicionaParede(new Vector2(508, 284), new Vector2(16, 8));
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
