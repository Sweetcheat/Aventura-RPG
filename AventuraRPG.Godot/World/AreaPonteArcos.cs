using System.Collections.Generic;
using Godot;
using Motor;

/* A Ponte dos Nove Arcos: reta, larga e guardada até hoje. É onde a estrada deixa de ser
   de aldeias: tudo aqui foi feito para muito mais gente. As ameias dão para o lado da
   Cidade. Por baixo, na margem, uma passarela leva à guarita da ilha (opcional); no
   fim, o Alferes, o último espelho antes do Alto e o portão. */
public partial class AreaPonteArcos : AreaAberta
{
    public AreaPonteArcos(Local local) : base(local) { }

    private const float Oeste = 330, Leste = Oeste + 9 * 152, Norte = 236, Sul = 470;
    private static readonly Vector2 Portao = new(1900, 236), Espelho = new(1772, 262);

    private Sprite2D _portao, _espelho;
    private Node2D _luz;
    private bool _refletida; // chegando com o portão já aberto, não se ouve nada

    protected override Vector2 Tamanho => new Vector2(2120, 900);
    protected override Vector2 PosicaoSpawn => new Vector2(170, 344);
    protected override Color Luz => new Color(0.86f, 0.74f, 0.78f); // o sol se põe atrás de quem vem
    protected override float Lanterna => 0.3f;
    public override string Musica => "arcos";
    private static readonly Dictionary<string, float> Sons = new() { ["agua"] = 0.4f, ["vento"] = 0.6f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override Dictionary<string, (Vector2, float)> Encontros => new()
    {
        ["cabeceira"] = (new Vector2(520, 352), 78),
        ["fila"] = (new Vector2(860, 352), 92),
        ["vão"] = (new Vector2(1180, 352), 88),
        ["guarita"] = (new Vector2(960, 752), 98),
        ["portão"] = (new Vector2(1880, 420), 84),
    };

    protected override string Superficie(Vector2 ponto) => NaPassarela(ponto) ? "madeira" : ponto.X > Oeste && ponto.Y < Sul ? "pedra" : base.Superficie(ponto);
    private static bool NaPassarela(Vector2 p) => new Rect2(400, 720, 416, 64).HasPoint(p);

    protected override void CriaMapa()
    {
        Terreno.Faixa(Terreno.Canal.Agua, 900, new Vector2(1060, -100), new Vector2(1060, 1100));
        Terreno.Seca(190, new Vector2(60, -200), new Vector2(60, 1200));
        Terreno.Seca(150, new Vector2(100, 200), new Vector2(120, 700));
        Terreno.Seca(116, new Vector2(100, 352), new Vector2(2200, 352));           // o tabuleiro
        Terreno.Seca(210, new Vector2(1930, 380), new Vector2(2200, 380));          // a cabeceira leste
        Terreno.Seca(130, new Vector2(930, 756), new Vector2(1000, 756));           // a ilha
        Terreno.Seca(38, new Vector2(300, 752), new Vector2(860, 752));             // sob a passarela
        Terreno.Faixa(Terreno.Canal.Estrada, 128, new Vector2(260, 352), new Vector2(1800, 352));
        Terreno.Faixa(Terreno.Canal.Estrada, 40, new Vector2(-120, 344), new Vector2(300, 350));
        Terreno.Mancha(Terreno.Canal.Estrada, new Vector2(1900, 390), new Vector2(230, 190));
        Terreno.Faixa(Terreno.Canal.Terra, 22, new Vector2(230, 370), new Vector2(250, 560), new Vector2(330, 752));
        Terreno.Mancha(Terreno.Canal.Terra, new Vector2(965, 750), new Vector2(130, 80));
        Terreno.Monta(this, "grama_vale", "grama_estrada", "laje_ponte", "terra_estrada", new Color("6a8fa0"), new Color("27405a"));

        Saida(new Vector2(88, 344), Local.LocalParaOeste, new Vector2(1830, 640));
        Saida(new Vector2(Portao.X, Portao.Y + 20), Local.LocalParaLeste, new Vector2(450, 590));

        CriaTabuleiro();
        CriaCabeceira();
        CriaGuarita();
        CriaPortao();

        Borda(p => p.X < 300 ? ("pinheiro", 80, 0) : ("pedra", 46, 0), 74);
        Semeia(61, 70, 12, p => p.X < 290 || p.X > 2060 ? 0.4f : 0f, (p, n) =>
        {
            if (n < 400)
                Poe("pinheiro", p.X, p.Y, 14, 8, 80, n % 2);
            else
                Poe("arbusto_seco", p.X, p.Y, 26, 6, 40, 1);
        });
        Semeia(62, 40, 0, p => p.X < 290 ? 0.35f : 0f, (p, n) => Tufo("capim", p, 26, 1.2f));
        Ambiente.Cintilar(this, new Rect2(330, 40, 1400, 160), 30);
        Ambiente.Cintilar(this, new Rect2(330, 580, 1700, 300), 40);
        Ambiente.Particulas(this, new Rect2(0, 0, Tamanho), new Color(1f, 0.86f, 0.7f, 0.4f), 60, new Vector2(38, 4));
        Ambiente.Nevoa(this, new Rect2(300, 600, 1820, 300), new Color(0.95f, 0.8f, 0.8f, 0.1f), 24, 14f);
    }

    private void CriaTabuleiro()
    {
        // Os parapeitos: o do norte atrás de quem passa; o do sul, com os nove arcos, à frente
        for (float x = Oeste - 32; x < Leste + 64; x += 32)
        {
            bool caiu = Variacao((int)x, 5, 7) == 0;
            Movel(Arte + "ponte_parapeito.png", new Vector2(x + 16, Norte), Vector2.Zero, 32, caiu ? 1 : 0);
            Reserva(new Vector2(x + 16, Norte), 20);
        }
        for (int arco = 0; arco < 9; arco++)
        {
            var vao = CriaSprite(Arte + "ponte_arco.png", new Rect2(arco % 3 == 1 ? 152 : 0, 0, 152, 96), new Vector2(Oeste + arco * 152, Sul));
            vao.Offset = new Vector2(0, -14);
        }
        float meio = (Oeste + Leste) / 2, largura = Leste - Oeste + 40;
        Parede(new Vector2(meio, Norte - 8), new Vector2(largura, 20));
        Parede(new Vector2(meio, Sul + 4), new Vector2(largura, 20));
        foreach (float x in new[] { 420f, 700f, 1010f, 1330f, 1610f })
        {
            var lampiao = MovelAnimado(Arte + "lampiao.png", new Vector2(x, Norte + 14), 24, 4f, 2);
            Reserva(lampiao.Position, 20);
            Ambiente.Luz(this, lampiao.Position - new Vector2(0, 30), 90f, new Color(1f, 0.78f, 0.5f), 0.6f);
        }
        foreach (var (x, y) in new[] { (640f, 290f), (1040f, 420f), (1440f, 300f), (1520f, 420f) })
            Poe("barricada", x, y, 66, 12, 0, 0, x > 1100);
        // Voltados para o leste, como as ameias
        foreach (float x in new[] { 560f, 1240f, 1640f })
        {
            var estandarte = MovelAnimado(Arte + "estandarte.png", new Vector2(x, Norte + 6), 28, 5f);
            estandarte.Modulate = new Color(0.72f, 0.66f, 0.72f);
        }
        var paves = Movel(Arte + "escudos.png", new Vector2(1120, Norte + 16), Vector2.Zero, 20, 6);
        Ponto(Mundo.ACHADO_ID_PAVES, 1120, Norte + 30, "Olhar o parapeito", aoRefletir: levado => paves.Visible = !levado);
        Ponto(Mundo.ACHADO_ID_ORDENS, 1580, 276, "Ler as ordens pregadas");
        Poe("placa_estrada", 1580, 264, 8, 6, 38, 0);
    }

    private void CriaCabeceira()
    {
        Poe("torre", 330, 226, 60, 20);
        Poe("mesa", 236, 262, 34, 10);
        Ponto(Mundo.ACHADO_ID_REGISTRO, 236, 276, "Ler o registro da ponte");
        Poe("marco", 176, 290, 24, 8);
        Poe("placa_estrada", 282, 450, 8, 6, 38, 2);
        Poe("barricada", 300, 520, 66, 12);
    }

    private void CriaGuarita()
    {
        Passarela(new Rect2I(400, 720, 13, 2), true);
        Poe("torre", 1010, 690, 60, 20);
        Poe("armeiro", 930, 690, 42, 10);
        Bau(Mundo.ACHADO_ID_ARSENAL, 880, 700, "Abrir o arsenal");
        Poe("acampamento", 1050, 780);
        MovelAnimado(Arte + "braseiro.png", new Vector2(1080, 740), 26, 9f);
        Reserva(new Vector2(1080, 740), 24);
        Ambiente.Luz(this, new Vector2(1060, 730), 130f, new Color(1f, 0.7f, 0.4f), 0.8f);
    }

    private void CriaPortao()
    {
        // As muralhas do fim da ponte, e o portão, ao norte, para o morro
        for (float x = Leste + 48; x < 2120; x += 32)
            if (Mathf.Abs(x + 16 - Portao.X) > 62)
                Movel(Arte + "muralha.png", new Vector2(x + 16, Portao.Y - 2), Vector2.Zero, 32, Variacao((int)x, 3, 2));
        Parede(new Vector2((Leste + Portao.X - 30) / 2, Portao.Y - 10), new Vector2(Portao.X - 30 - Leste, 24));
        Parede(new Vector2((Portao.X + 30 + 2160) / 2, Portao.Y - 10), new Vector2(2130 - Portao.X, 24));
        Parede(new Vector2(Portao.X, Portao.Y - 30), new Vector2(80, 24));
        _portao = Movel(Arte + "portao_ponte.png", Portao, Vector2.Zero, 128, 0);
        Reserva(Portao, 80);
        foreach (float x in new[] { Portao.X - 84, Portao.X + 84 })
        {
            MovelAnimado(Arte + "braseiro.png", new Vector2(x, Portao.Y + 14), 26, 9f);
            Reserva(new Vector2(x, Portao.Y + 14), 24);
            Ambiente.Luz(this, new Vector2(x, Portao.Y), 120f, new Color(1f, 0.7f, 0.4f), 0.9f);
        }
        _espelho = Poe("espelho", Espelho.X, Espelho.Y, 34, 8, 48, 0);
        Ponto(Mundo.ACHADO_ID_ESPELHO_DA_PONTE, Espelho.X, Espelho.Y + 14, "Virar o espelho", aoRefletir: virado => _espelho.RegionRect = new Rect2(virado ? 48 : 0, 0, 48, 66));
        _luz = new Node2D { Visible = false };
        AddChild(_luz);
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(-300, 60));
        AreaFarol.Pisca(_luz, Espelho + new Vector2(0, -40), new Vector2(2010, -300));
        foreach (var (x, y) in new[] { (1770f, 500f), (2010f, 500f) })
            Poe("barricada", x, y, 66, 12, 0, 0, x > 1900);
    }

    public void ViraEspelho()
    {
        Som.Toca(this, "giro_espelho", -3f);
        Efeitos.Anel(this, Espelho + new Vector2(0, -40), 60f, 0.8, new Color(1f, 0.92f, 0.66f), 4f);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        bool venceu = partida.Jogador.Fez(Mundo.FEITO_ID_ALFERES);
        if (venceu && _portao.RegionRect.Position.X == 0 && _refletida)
            Som.Toca(this, "tranca", -4f);
        _refletida = true;
        _portao.RegionRect = new Rect2(venceu ? 128 : 0, 0, 128, 120);
        _luz.Visible = partida.Jogador.Fez(Mundo.ACHADO_ID_ESPELHO_DA_PONTE);
    }
}
