using System;
using System.Collections.Generic;
using Godot;
using Motor;

/* O Pouso da Légua: a única luz acesa da Estrada. Dalva cuida do fogo, Tomé da
   forja; aqui se descansa, se compra a primeira armadura e se abre o atalho para
   casa. Pequeno e quente de propósito, entre dois lugares que não são. */
public partial class AreaPouso : AreaAberta
{
    public AreaPouso(Local local) : base(local) { }

    private static readonly Vector2 Fogo = new(440, 366), Dalva = new(560, 256), Tome = new(262, 262), Nilo = new(630, 292);

    private Sprite2D _portinhola;
    private AnimatedSprite2D _nilo;

    private Node2D _lama;
    private Sprite2D _bote;

    protected override Vector2 Tamanho => new Vector2(900, 620);
    protected override Vector2 PosicaoSpawn => new Vector2(165, 330);
    // Fim de tarde que não acaba
    protected override Color Luz => new Color(0.74f, 0.66f, 0.76f);
    protected override float Lanterna => 0.35f;
    public override string Musica => "pouso";
    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.5f, ["vento"] = 0.3f, ["insetos"] = 0.12f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;
    protected override Vector2? PontoLoja => Tome + new Vector2(0, 14);

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 38, new(-120, 330), new(200, 330), new(450, 420), new(700, 350), new(1020, 330));
        Terreno.Faixa(Terreno.Canal.Terra, 52, new(-120, 330), new(200, 330), new(450, 420), new(700, 350), new(1020, 330));
        Terreno.Faixa(Terreno.Canal.Terra, 22, new(640, -60), new(650, 120), new(610, 260), new(560, 380));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(420, 330), new Vector2(240, 110));
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(860, 420), new Vector2(190, 420));
        // O fim do canal que vem do vale
        Terreno.Mancha(Terreno.Canal.Agua, new Vector2(452, 672), new Vector2(150, 78));
        Terreno.Faixa(Terreno.Canal.Terra, 17, new(446, 440), new(462, 500), new(452, 600));
        Terreno.Monta(this, "grama_estrada", "grama_cinza", "calcada_estrada", "terra_estrada", new Color("6f9088"), new Color("2f4c58"));

        Saida(new Vector2(90, 330), Local.LocalParaOeste, new Vector2(2240, 656));
        Saida(new Vector2(812, 330), Local.LocalParaLeste, new Vector2(170, 700));
        Saida(new Vector2(646, 122), Local.LocalParaNorte, new Vector2(470, 64));

        Saida(new Vector2(452, 574), Local.LocalParaSul, new Vector2(500, 560));
        _lama = Lama(new Vector2(452, 676), new Vector2(172, 100));
        _bote = Poe("barco", 452, 622);
        Poe("placa_estrada", 502, 566, 8, 6, 38, 2);

        // A casa de Dalva, com a porta para o fogo
        Poe("casa_estalagem", 440, 226, 160, 34);
        foreach (float x in new[] { 330f, 548f })
        {
            MovelAnimado(Arte + "lampiao.png", new Vector2(x, 236), 24, 4f, 2);
            Reserva(new Vector2(x, 236), 20);
            Ambiente.Brilho(this, new Vector2(x, 194), 40f, new Color(1f, 0.65f, 0.3f, 0.35f), true);
            Ambiente.Luz(this, new Vector2(x, 206), 90f, new Color(1f, 0.75f, 0.45f), 0.6f);
        }

        // A forja de Tomé
        Poe("forja", 200, 250, 56, 12);
        Ambiente.Brilho(this, new Vector2(192, 226), 46f, new Color(1f, 0.45f, 0.15f, 0.45f), true);
        Ambiente.Luz(this, new Vector2(192, 240), 100f, new Color(1f, 0.6f, 0.3f), 0.8f);
        Poe("armeiro", 126, 246, 42, 10);
        Poe("barril", 312, 252, 18, 8);

        // O fogo, onde se descansa
        foreach (var (x, y) in new[] { (-20f, 4f), (-10f, 10f), (4f, 12f), (16f, 8f), (22f, 0f) })
            Movel(Arte + "pedra_rio.png", Fogo + new Vector2(x, y), Vector2.Zero, 17, 0);
        MovelAnimado(Arte + "fogo.png", Fogo, 16, 8f).Scale = new Vector2(2, 2);
        Parede(Fogo - new Vector2(0, 2), new Vector2(34, 10));
        Reserva(Fogo, 50);
        Ambiente.Brilho(this, Fogo - new Vector2(0, 14), 90f, new Color(1f, 0.55f, 0.2f, 0.45f), true);
        Ambiente.Luz(this, Fogo, 220f, new Color(1f, 0.72f, 0.42f), 0.9f);
        Ambiente.Particulas(this, new Rect2(Fogo.X - 8, Fogo.Y - 50, 16, 30), new Color(1f, 0.65f, 0.3f, 0.9f), 8, new Vector2(2, -14));
        Poe("banco", 372, 384, 44, 8);
        Poe("banco", 508, 384, 44, 8);
        Poe("tenda", 330, 508, 60, 12);
        Poe("tenda", 560, 520, 60, 12);
        Poe("sacos", 398, 520, 22, 8);
        Poe("varal", 700, 480, 80, 6);
        CriaGesto(Fogo + new Vector2(0, 18), "Descansar junto ao fogo", () => PedeDescanso());
        // Dalva aluga camas a quem passa; a quem chega a pé pela Estrada, não cobra
        CriaCama(new Vector2(440, 242), "Hospedar-se");

        // Quem ficou
        Gente("dalva", Dalva);
        CriaFala(Dalva, 78);
        Ponto(Mundo.ACHADO_ID_DALVA, Dalva.X, Dalva.Y + 12, "Falar com Dalva", true);
        Ponto(Mundo.ACHADO_ID_DALVA_LE, Dalva.X, Dalva.Y + 12, "Mostrar o recado a Dalva", true);
        Gente("tome", Tome, 40);
        CriaFala(Tome, 78);
        Ponto(Mundo.ACHADO_ID_TOME, Tome.X, Tome.Y + 12, "Falar com Tomé", true);
        _nilo = Gente("nilo", Nilo, solido: false);
        CriaFala(Nilo, 72);

        // A trilha da patrulha
        _portinhola = Poe("portinhola", 646, 84, 0, 0, 76, 0);
        Parede(new Vector2(646, 78), new Vector2(72, 12));
        foreach (float x in new[] { 560f, 494f, 732f, 798f })
            Poe("barricada", x, 84, 70, 10, 0, 0);
        Ponto(Mundo.ACHADO_ID_TRANCA, 646, 96, "Erguer a tranca", aoRefletir: aberta => _portinhola.RegionRect = new Rect2(aberta ? 76 : 0, 0, 76, 70));

        // Por aqui se volta para casa: a placa e uma luz chamam para o portão
        Poe("placa_estrada", 722, 128, 8, 6, 38, 3);
        Ambiente.Brilho(this, new Vector2(646, 60), 44f, new Color(1f, 0.7f, 0.35f, 0.3f), true);
        Ambiente.Luz(this, new Vector2(646, 96), 110f, new Color(1f, 0.78f, 0.5f), 0.55f);
        Poe("placa_estrada", 760, 290, 8, 6, 38, 1);
        Poe("placa_estrada", 150, 384, 8, 6, 38, 3);

        Borda(ArvoreRala, 70);
        Semeia(3, 90, 20, _ => 0.3f, (p, n) =>
        {
            if (n < 300)
                Poe("arvore_rala", p.X, p.Y, 14, 8, 112, n % 2);
            else
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, n % 2);
        });
        Semeia(4, 36, 0, _ => 0.4f, (p, n) => Tufo("capim", p, 26, 0.8f + n % 5 * 0.1f));
        Ambiente.Vagalumes(this, new Rect2(100, 380, 700, 220), 14);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        _lama.Visible = !partida.Jogador.Fez(Mundo.ACHADO_ID_COMPORTA);
        _bote.RotationDegrees = _lama.Visible ? 8 : 0;
        var jogador = partida.Jogador;
        bool achou = jogador.Fez(Mundo.ACHADO_ID_NILO), soou = jogador.Fez(Mundo.ACHADO_ID_SINO);
        _nilo.Visible = achou;
        DefineFala(!jogador.Fez(Mundo.ACHADO_ID_DALVA) ? ""
            : jogador.Fez(Mundo.ACHADO_ID_DALVA_LE) ? "Ontem ela me contou uma piada.\nLevou a noite inteira. Valeu."
            : soou ? "Senti no chão, com os pés descalços.\nEra o sino, não era?"
            : achou ? "Ele come por três. Obrigada.\nO fogo é seu quando quiser."
            : "Meu neto foi ao brejo, ao sul da estrada.\nTraga-o. Ele não me ouve, imagine...");
        DefineFala(!jogador.Fez(Mundo.ACHADO_ID_TOME) ? ""
            : jogador.Fez(Mundo.FEITO_ID_ALFERES) ? "Aquele pique é obra da Guarda da Ponte.\nEntão ninguém foi rendê-los. Nunca."
            : soou ? "Nove anos sem ouvir aquilo.\nVou acabar chorando na bigorna."
            : "Couro para quem corre, malha\npara quem aguenta. Escolha.", 1);
        DefineFala(!achou ? "" : soou ? "Ouviu o outro, bem longe?\nÉ de lá que a luz pisca!" : "A luz continua piscando, lá longe.\nIgual, igual, igual.", 2);
    }
}
