using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* O Pátio dos Ofícios: três oficinas em volta de um poço, cada uma com o seu balcão, e o
   cais por onde o rio sai da Cidade. É o lugar que mais se parece com a vida de antes. */
public partial class AreaOficios : AreaAberta
{
    public AreaOficios(Local local) : base(local) { }

    private static readonly Vector2 Brites = new(262, 356), Olavo = new(560, 346), Mirela = new(850, 352), Cais = new(700, 600);

    private Sprite2D _grade;

    // O jogador quer fabricar: a oficina diante da qual está
    public event Action<Oficina> Fabrica;
    private static readonly (Vector2 Onde, string Dica, Oficina Oficina, Color Brilho)[] Oficinas =
    {
        (new(190, 344), "Usar a forja", Mundo.Forja, new("ffb050")),
        (new(634, 354), "Usar o caldeirão", Mundo.Caldeirao, new("8fe05e")),
        (new(772, 354), "Usar a bancada", Mundo.Bancada, new("b9e2e6")),
    };
    private readonly List<PontoInteresse> _usos = new();

    protected override Vector2 Tamanho => new Vector2(1060, 780);
    protected override Vector2 PosicaoSpawn => new Vector2(150, 430);
    protected override Rect2 LimitesCamera => new Rect2(0, 20, 1060, 770);
    protected override Color Luz => new Color(0.88f, 0.79f, 0.84f);
    protected override string Superficie(Vector2 ponto) => "pedra";
    public override string Musica => "oficios";
    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.35f, ["agua"] = 0.3f, ["gente"] = 0.2f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    // Na ordem de Local.Lojas
    private static readonly Vector2[] Balcoes = { Brites, Olavo, Mirela };
    public override Loja LojaPerto => Balcoes.Zip(Local.Lojas).Where(b => PertoDe(b.First + new Vector2(0, 14)))
        .OrderBy(b => b.First.DistanceSquaredTo(Jogador.Position)).Select(b => b.Second).FirstOrDefault();

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Estrada, 110, new(-100, 430), new(500, 440), new(1160, 430));
        Terreno.Faixa(Terreno.Canal.Estrada, 44, new(700, 450), new(700, 540), new(700, 640));
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(520, 470), new Vector2(170, 90));
        // O rio passa por baixo da muralha e leva ao vale
        Terreno.Faixa(Terreno.Canal.Agua, 74, new(-120, 730), new(300, 736), new(760, 730), new(1180, 736));
        Terreno.Monta(this, "chao_cidade", "calcada_vila", "laje_cidade", "terra_estrada", new Color("6d93a8"), new Color("2b4a66"));

        Saida(new Vector2(92, 430), Local.LocalParaOeste, new Vector2(1755, 634));
        Saida(Cais, Local.LocalParaSul, new Vector2(700, 530));

        // Atrás de tudo, a muralha: é por baixo dela que o rio sai
        for (float x = 32; x < 1120; x += 64)
            Movel(Arte + "muralha_cidade.png", new Vector2(x, 160), Vector2.Zero, 64, Variacao((int)x, 5, 3));
        Parede(new Vector2(530, 120), new Vector2(1140, 80));

        // As casas em volta, com as oficinas embaixo
        foreach (var (x, q) in new[] { (58f, 3), (174f, 2), (392f, 1), (508f, 0), (624f, 3), (740f, 1), (856f, 2), (972f, 0) })
            Poe("casa_alta", x, 292, 116, 200, 116, q);
        Parede(new Vector2(284, 200), new Vector2(110, 190));
        Movel(Arte + "muralha.png", new Vector2(268, 292), Vector2.Zero, 32, 0);
        Movel(Arte + "muralha.png", new Vector2(300, 292), Vector2.Zero, 32, 0);
        Movel(Arte + "muralha.png", new Vector2(324, 291), Vector2.Zero, 32, 0);
        Parede(new Vector2(1046, 420), new Vector2(28, 300));

        // Brites: a forja que só acende na terceira ofensa
        Poe("forja", 190, 330, 56, 12);
        Ambiente.Brilho(this, new Vector2(182, 306), 50f, new Color(1f, 0.45f, 0.15f, 0.5f), true);
        Ambiente.Luz(this, new Vector2(182, 320), 150f, new Color(1f, 0.6f, 0.3f), 0.9f);
        Ambiente.Particulas(this, new Rect2(170, 270, 24, 40), new Color(1f, 0.65f, 0.3f, 0.9f), 8, new Vector2(2, -14));
        Poe("armeiro", 326, 326, 42, 10);
        Poe("barril", 366, 330, 18, 8);

        // Olavo: o caldeirão enfim no fogo
        Poe("bancada", 484, 336, 70, 10);
        Poe("caldeirao", 634, 340, 30, 10, 36);
        Ambiente.Particulas(this, new Rect2(622, 296, 24, 12), new Color(0.6f, 0.9f, 0.5f, 0.6f), 5, new Vector2(1, -10));
        Poe("estante_pocoes", 430, 318, 40, 10);
        Ambiente.Brilho(this, new Vector2(484, 306), 40f, new Color(0.4f, 1f, 0.8f, 0.3f), true);

        // Mirela: tudo pequeno, tudo contado
        Poe("bancada_joias", 772, 340, 88, 10);
        Poe("espelho", 934, 340, 34, 8, 48, 1);
        Ambiente.Cintilar(this, new Rect2(730, 290, 90, 30), 6);

        Poe("poco", 520, 480, 40, 16);
        foreach (var (x, y) in new[] { (430f, 560f), (900f, 480f), (190f, 560f) })
        {
            MovelAnimado(Arte + "lampiao.png", new Vector2(x, y), 24, 4f, 2);
            Parede(new Vector2(x, y - 3), new Vector2(10, 6));
            Ambiente.Luz(this, new Vector2(x, y - 20), 130f, new Color(1f, 0.77f, 0.48f), 0.75f);
        }
        foreach (var (x, y) in new[] { (110f, 560f), (330f, 600f), (980f, 560f) })
            Poe("caixote", x, y, 18, 8);
        Poe("sacos", 356, 604, 20, 8);
        Poe("varal", 860, 590, 80, 6);

        // O cais
        Movel(Arte + "barco.png", Cais + new Vector2(8, 74), Vector2.Zero);
        _grade = Poe("comporta", 800, 664, 44, 8, 48);
        Poe("placa_estrada", 644, 590, 8, 6, 38, 3);
        Ponto(Mundo.ACHADO_ID_COMPORTA_DA_CIDADE, 800, 646, "Puxar a corrente da grade", aoRefletir: aberta => _grade.RegionRect = new Rect2(aberta ? 48 : 0, 0, 48, 52));

        foreach (var (folha, onde, achado, dica) in new[] { ("brites", Brites, Mundo.ACHADO_ID_BRITES, "Falar com a ferreira"),
            ("olavo", Olavo, Mundo.ACHADO_ID_OLAVO, "Falar com o alquimista"), ("mirela", Mirela, Mundo.ACHADO_ID_MIRELA, "Falar com a joalheira") })
        {
            Gente(folha, onde, 40);
            CriaFala(onde, 82);
            Ponto(achado, onde.X, onde.Y + 12, dica, true);
        }
        foreach (var (onde, dica, oficina, _) in Oficinas)
            _usos.Add(CriaGesto(onde, dica, () => Fabrica?.Invoke(oficina)));
        Vector2 Eu() => Jogador?.Position ?? Vector2.Zero;
        AddChild(new Passante(4, Eu, new(240, 480), new(420, 520), new(620, 540), new(840, 520)));
        AddChild(new Passante(3, Eu, new(960, 400), new(700, 420), new(420, 420)));
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        var j = partida.Jogador;
        // A oficina é de quem a abre: antes da conversa, não se mexe nela
        foreach (var (uso, oficina) in _usos.Zip(Oficinas))
            uso.Ligado = j.Fez(oficina.Oficina.FeitoDoArtesao);
        DefineFala(!j.Fez(Mundo.ACHADO_ID_BRITES) ? "" : j.Fez(Mundo.FEITO_ID_MESTRE_DA_RONDA) ? "A vara dele? Latão bom.\nNão, não derreta. Ainda."
            : "Traga coisa de fora e não venda tudo.\nA forja está acesa. Ofendi três vezes.");
        DefineFala(!j.Fez(Mundo.ACHADO_ID_OLAVO) ? "" : "O caldeirão ferve! Traga glândula.\nNão me conte como ela saiu do sapo.", 1);
        DefineFala(!j.Fez(Mundo.ACHADO_ID_MIRELA) ? "" : "Trezentos. Chega por hoje.\nTrezentos é um número ótimo.", 2);
    }

    // Faíscas onde se acabou de trabalhar: vistas ao fechar o painel, ou por trás dele
    public void Trabalha(Oficina oficina)
    {
        var (onde, _, _, brilho) = Array.Find(Oficinas, o => o.Oficina == oficina);
        Efeitos.Respingo(this, onde + new Vector2(0, -34), brilho);
    }
}
