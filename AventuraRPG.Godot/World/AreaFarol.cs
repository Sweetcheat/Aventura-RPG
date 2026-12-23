using System.Collections.Generic;
using Godot;
using Motor;

/* O Farol da Baixada: o segundo refúgio, e o contrário do Pouso: lá se fala à vontade
   junto ao fogo; aqui se fala baixo, em volta de uma luz. Quitéria a acende todas as
   noites, sempre a mesma frase: curto, curto, comprido. Do canal, aberta a comporta, um
   bote leva de volta ao Pouso. */
public partial class AreaFarol : AreaAberta
{
    public AreaFarol(Local local) : base(local) { }

    private static readonly Vector2 Torre = new(500, 300), Fogo = new(700, 440), Quiteria = new(440, 344), Anselmo = new(764, 410),
        Ismenia = new(236, 322), Teo = new(604, 350), Lampada = new(486, 137);

    private Sprite2D _comporta, _bote;
    private AnimatedSprite2D _teo;

    protected override Vector2 Tamanho => new Vector2(1000, 740);
    protected override Vector2 PosicaoSpawn => new Vector2(170, 402);
    protected override Color Luz => new Color(0.56f, 0.62f, 0.82f);
    protected override float Lanterna => 0.35f;
    public override string Musica => "farol";
    private static readonly Dictionary<string, float> Sons = new() { ["agua"] = 0.35f, ["insetos"] = 0.2f, ["fogo"] = 0.2f, ["vento"] = 0.12f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;
    protected override Vector2? PontoLoja => Ismenia + new Vector2(0, 14);

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 34, new(-120, 402), new(200, 402), new(500, 420), new(780, 410), new(1120, 400));
        Terreno.Faixa(Terreno.Canal.Terra, 50, new(-120, 402), new(200, 402), new(500, 420), new(780, 410), new(1120, 400));
        Terreno.Faixa(Terreno.Canal.Terra, 24, new(500, 420), new(520, 510), new(500, 640));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(500, 370), new Vector2(260, 90));
        // O lago, e o canal que sai dele
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(800, 740), new Vector2(330, 170));
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(470, 742), new Vector2(260, 100));
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(120, 720), new Vector2(190, 110));
        Terreno.Monta(this, "grama_vale", "grama_brejo", "calcada_estrada", "terra_estrada", new Color("5d8c96"), new Color("1f3b52"));

        Saida(new Vector2(88, 402), Local.LocalParaOeste, new Vector2(1530, 1808));
        Saida(new Vector2(912, 402), Local.LocalParaLeste, new Vector2(170, 700));
        Saida(new Vector2(500, 604), Local.LocalParaSul, new Vector2(452, 520));

        // Rio acima, aberta a grade por dentro, chega-se ao Pátio dos Ofícios
        Saida(new Vector2(752, 552), Local.LocalParaNorte, new Vector2(700, 560));
        Poe("placa_estrada", 700, 560, 8, 6, 38, 2);
        Movel(Arte + "barco.png", new Vector2(772, 630), Vector2.Zero);

        CriaTorre();
        CriaCasas();
        CriaCanal();

        // Quem ficou
        Gente("quiteria", Quiteria);
        CriaFala(Quiteria, 78);
        Ponto(Mundo.ACHADO_ID_QUITERIA, Quiteria.X, Quiteria.Y + 12, "Falar com Quitéria", true);
        Ponto(Mundo.ACHADO_ID_QUITERIA_RESPONDE, Quiteria.X, Quiteria.Y + 12, "Contar a Quitéria quem respondeu", true);
        Ponto(Mundo.ACHADO_ID_RECADO, Quiteria.X, Quiteria.Y + 12, "Ouvir o pedido de Quitéria", true);
        Gente("anselmo", Anselmo, 40);
        CriaFala(Anselmo, 78);
        Ponto(Mundo.ACHADO_ID_ANSELMO, Anselmo.X, Anselmo.Y + 12, "Falar com Anselmo", true);
        Ponto(Mundo.ACHADO_ID_ANSELMO_LE, Anselmo.X, Anselmo.Y + 12, "Entregar a carta a Anselmo", true);
        Gente("ismenia", Ismenia, 28);
        CriaFala(Ismenia, 70);
        Ponto(Mundo.ACHADO_ID_ISMENIA, Ismenia.X, Ismenia.Y + 12, "Falar com Ismênia", true);
        _teo = Gente("teo", Teo, 36, false, 2);
        CriaFala(Teo, 72);

        Borda(_ => ("pinheiro", 80, 0), 70);
        Semeia(41, 88, 20, _ => 0.3f, (p, n) =>
        {
            if (n < 350)
                Poe("pinheiro", p.X, p.Y, 14, 8, 80, n % 2);
            else
                Poe("arbusto", p.X, p.Y, 26, 6, 40, n % 2);
        });
        Semeia(42, 34, 0, _ => 0.35f, (p, n) => Tufo(n % 3 == 0 ? "juncos" : "capim", p, 26, 0.8f + n % 5 * 0.1f));
        Semeia(43, 26, -30, p => Terreno.Valor(Terreno.Canal.Agua, p) is > 0.45f and < 0.75f && p.DistanceTo(new Vector2(500, 690)) > 90 ? 0.45f : 0f, (p, n) => Tufo("juncos", p, 26, 0.9f), true);
        Ambiente.Vagalumes(this, new Rect2(60, 420, 880, 300), 24);
        Ambiente.Cintilar(this, new Rect2(200, 660, 760, 80), 16);
        Ambiente.Nevoa(this, new Rect2(0, 560, 1000, 200), new Color(0.7f, 0.82f, 0.95f, 0.1f), 18, 6f);
    }

    private void CriaTorre()
    {
        Poe("farol", Torre.X + 14, Torre.Y, 92, 24);
        CriaCama(new Vector2(546, 316), "Hospedar-se");
        Poe("mesa", 366, 306, 34, 10);
        Ponto(Mundo.ACHADO_ID_LIVRO_DO_FAROL, 366, 320, "Ler o livro do farol");
        Ambiente.Luz(this, Torre + new Vector2(0, 20), 260f, new Color(1f, 0.86f, 0.62f), 0.7f);
        Pisca(this, Lampada, new Vector2(1400, -40));
    }

    // A frase de Quitéria, em luz: curto, curto, comprido, e a espera. Em Preferencias
    // .MenosClaroes, o facho mal muda
    public static void Pisca(Node2D area, Vector2 de, Vector2 ate)
    {
        float forte = Preferencias.MenosClaroes ? 0.2f : 0.42f, fraco = Preferencias.MenosClaroes ? 0.14f : 0.04f;
        var halo = Ambiente.Brilho(area, de, 52f, new Color(1f, 0.9f, 0.6f, 0.4f), false);
        halo.ZIndex = 4;
        var lado = (ate - de).Normalized().Orthogonal();
        var facho = new Polygon2D
        {
            Polygon = new[] { de - lado * 4, de + lado * 4, ate + lado * 90, ate - lado * 90 },
            VertexColors = new[] { new Color(1f, 0.92f, 0.66f), new Color(1f, 0.92f, 0.66f), new Color(1f, 0.92f, 0.66f, 0f), new Color(1f, 0.92f, 0.66f, 0f) },
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            ZIndex = 4,
            Modulate = new Color(1f, 1f, 1f, fraco),
        };
        area.AddChild(facho);
        var tween = facho.CreateTween().SetLoops();
        foreach (double tempo in new[] { 0.22, 0.22, 0.85 })
        {
            tween.TweenProperty(facho, "modulate:a", forte, 0.12);
            tween.Parallel().TweenProperty(halo, "modulate:a", forte, 0.12);
            tween.TweenInterval(tempo);
            tween.TweenProperty(facho, "modulate:a", fraco, 0.16);
            tween.Parallel().TweenProperty(halo, "modulate:a", 0.12f, 0.16);
            tween.TweenInterval(0.18);
        }
        tween.TweenInterval(2.2);
    }

    private void CriaCasas()
    {
        // A oficina de Ismênia
        Poe("casa_ardosia", 180, 288, 100, 30);
        Poe("bancada", 288, 318, 60, 10);
        Ambiente.Luz(this, new Vector2(230, 300), 120f, new Color(1f, 0.78f, 0.5f), 0.7f);
        Poe("casa_tabuinha", 800, 290, 100, 30);
        Poe("barril", 872, 300, 18, 8);
        Poe("caixote", 712, 292, 18, 8);

        // Um fogo pequeno, de quem não quer ser visto
        foreach (var (x, y) in new[] { (-20f, 4f), (-10f, 10f), (4f, 12f), (16f, 8f), (22f, 0f) })
            Movel(Arte + "pedra_rio.png", Fogo + new Vector2(x, y), Vector2.Zero, 17, 0);
        MovelAnimado(Arte + "fogo.png", Fogo, 16, 8f).Scale = new Vector2(1.5f, 1.5f);
        Parede(Fogo - new Vector2(0, 2), new Vector2(30, 10));
        Reserva(Fogo, 50);
        Ambiente.Brilho(this, Fogo - new Vector2(0, 12), 70f, new Color(1f, 0.55f, 0.2f, 0.4f), true);
        Ambiente.Luz(this, Fogo, 170f, new Color(1f, 0.72f, 0.42f), 0.85f);
        Poe("banco", 640, 456, 44, 8);
        Poe("carroca_coberta", 850, 520, 84, 16, 104, 1);
        CriaGesto(Fogo + new Vector2(0, 18), "Descansar junto ao fogo", PedeDescanso);
        foreach (float x in new[] { 330f, 616f })
        {
            MovelAnimado(Arte + "lampiao.png", new Vector2(x, 470), 24, 4f, 2);
            Reserva(new Vector2(x, 470), 20);
            Ambiente.Luz(this, new Vector2(x, 440), 90f, new Color(1f, 0.75f, 0.45f), 0.6f);
        }
        Poe("placa_estrada", 140, 352, 8, 6, 38, 1);
        Poe("placa_estrada", 858, 356, 8, 6, 38, 2);
    }

    private void CriaCanal()
    {
        _comporta = Poe("comporta", 584, 636, 44, 8, 48);
        var lama = Lama(new Vector2(486, 748), new Vector2(108, 106));
        Ponto(Mundo.ACHADO_ID_COMPORTA, 584, 616, "Girar a roda da comporta", aoRefletir: aberta =>
        {
            lama.Visible = !aberta;
            _comporta.RegionRect = new Rect2(aberta ? 48 : 0, 0, 48, 52);
            _bote.RotationDegrees = aberta ? 0 : 9; // no seco, deitado
            _bote.Modulate = aberta ? Colors.White : new Color(0.7f, 0.66f, 0.62f);
        });
        _bote = Movel(Arte + "barco.png", new Vector2(488, 694), Vector2.Zero);
        Poe("placa_estrada", 446, 630, 8, 6, 38, 3);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        var jogador = partida.Jogador;
        bool teo = jogador.Fez(Mundo.ACHADO_ID_TEO), cidade = jogador.Fez(Mundo.ACHADO_ID_CIDADE);
        _teo.Visible = teo;
        DefineFala(!jogador.Fez(Mundo.ACHADO_ID_QUITERIA) ? ""
            : jogador.Fez(Mundo.ACHADO_ID_QUITERIA_RESPONDE) ? "Ela erra o último, sempre o último.\nDalva também errava. Vai aprender."
            : cidade ? "Responderam. Nove anos, e responderam.\nAgora preciso pensar no que dizer."
            : jogador.Fez(Mundo.ACHADO_ID_DALVA_LE) ? "Há uma luzinha ao norte, toda noite.\nCurto, curto, comprido. Ela lembra!"
            : teo ? "Cinco noites. Eu não contei, claro.\nVocê contou?"
            : "Meu aprendiz está na Ribeira, a leste.\nA água lá mostra coisas. Não acredite.");
        bool soube = jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_SINO_PEQUENO));
        DefineFala(!jogador.Fez(Mundo.ACHADO_ID_ANSELMO) ? ""
            : jogador.Fez(Mundo.ACHADO_ID_ANSELMO_LE) ? "Pus um prato a mais ontem.\nNão é tristeza. É que ela vem."
            : soube ? "Perguntaram por mim no portão.\nEntão não foi por raiva que foram."
            : "Sete, e um sino pequeno na frente.\nSe achar um sinal deles, me conte.", 1);
        DefineFala(!jogador.Fez(Mundo.ACHADO_ID_ISMENIA) ? ""
            : cidade ? "Tantas janelas? E eu aqui,\nvendendo anel para sapo."
            : "Um anel e um amuleto por vez.\nMais que isso é vitrine.", 2);
        DefineFala(!teo ? "" : cidade ? "Eu vi daqui! O céu ficou amarelo.\nDepois ficou preto. O preto foi pior." : "Eles repetem o que você faz, atrasados.\nSe sumir, saia de onde está!", 3);
    }
}
