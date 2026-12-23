using System.Collections.Generic;
using Godot;
using Motor;

/* A Soleira: o primeiro bairro da Cidade, e o maior lugar sem inimigos do jogo. Entra-se
   pelo portão, ao norte, com a muralha dos espelhos nas costas; a avenida desce até o
   largo, e o bairro acaba num mirante, de onde se vê que ele é só o começo. A oeste, a
   Partilha e a rua fechada; a leste, os Ofícios e a escadaria; ao sul, a Estalagem, os
   Sineiros e os Mudos. */
public partial class AreaSoleira : AreaAberta
{
    public AreaSoleira(Local local) : base(local) { }

    private const float Muro = 170, Fila1 = 560, Fila2 = 1060, Beira = 1420;
    private static readonly Vector2 Bastiana = new(1010, 262), Amalia = new(470, 596), Baltazar = new(306, 622), Abel = new(1262, 690), Custodio = new(880, 706),
        Eulalia = new(1800, 1100), Zenobia = new(1560, 1112), Odila = new(330, 1290), Perpetua = new(1420, 1100), Zito = new(1216, 330), Sino = new(1100, 830);

    private Sprite2D _tapume, _lanterna;
    private Node2D _claridade;

    protected override Vector2 Tamanho => new Vector2(2200, 1430);
    protected override Vector2 PosicaoSpawn => new Vector2(1100, 260);
    protected override Rect2 LimitesCamera => new Rect2(0, -44, 2200, 1610);
    // O fim da tarde que a Cidade não deixa acabar
    protected override Color Luz => new Color(0.80f, 0.73f, 0.86f);
    protected override float Lanterna => 0.2f;
    protected override string Superficie(Vector2 ponto) => "pedra";
    public override string Musica => "soleira";
    private static readonly Dictionary<string, float> Sons = new() { ["gente"] = 0.45f, ["vento"] = 0.12f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;
    protected override Vector2? PontoLoja => Custodio + new Vector2(0, 14);

    protected override void CriaMapa()
    {
        // Ruas largas e gastas; o largo tem outra pedra
        Terreno.Faixa(Terreno.Canal.Estrada, 90, new(-100, 260), new(700, 262), new(1400, 262), new(2300, 260));
        Terreno.Faixa(Terreno.Canal.Estrada, 130, new(1100, 160), new(1100, 500), new(1100, 900), new(1100, 1450));
        Terreno.Faixa(Terreno.Canal.Estrada, 110, new(-100, 700), new(600, 700), new(1500, 700), new(2300, 700));
        Terreno.Faixa(Terreno.Canal.Estrada, 100, new(-100, 1200), new(700, 1190), new(1500, 1190), new(2300, 1200));
        Terreno.Mancha(Terreno.Canal.Outro, new Vector2(1100, 780), new Vector2(300, 190));
        Terreno.Monta(this, "chao_cidade", "calcada_vila", "laje_cidade", "terra_estrada", Colors.White, Colors.White);

        CriaMuralha();
        CriaCasario();
        CriaLargo();
        CriaMirante();

        Saida(new Vector2(1100, 196), Local.LocalParaOeste, new Vector2(730, 562));
        Saida(new Vector2(214, 586), Local.LocalParaNorte, new Vector2(600, 2030));
        Saida(new Vector2(1755, 588), Local.LocalParaLeste, new Vector2(150, 430));
        Saida(new Vector2(590, 1086), Local.LocalParaSul, new Vector2(352, 372));

        CriaGente();
    }

    // Os espelhos, em fiadas, de ponta a ponta. Por cima deles, só o céu
    private void CriaMuralha()
    {
        AddChild(new Polygon2D { ZIndex = -4, Polygon = new[] { new Vector2(-120, -120), new Vector2(2320, -120), new Vector2(2320, 40), new Vector2(-120, 40) },
            VertexColors = new[] { new Color("2a2c56"), new Color("2a2c56"), new Color("9a7d9c"), new Color("9a7d9c") } });
        for (float x = 32; x < 2240; x += 64)
            if (Mathf.Abs(x - 1100) > 90)
                Movel(Arte + "muralha_cidade.png", new Vector2(x, Muro), Vector2.Zero, 64, Variacao((int)x, 3, 5) switch { 0 => 1, 1 => 2, _ => 0 });
        Movel(Arte + "portao_cidade.png", new Vector2(1100, Muro + 2), Vector2.Zero);
        Parede(new Vector2(1100, Muro - 30), new Vector2(2260, 60));
        Ponto(Mundo.ACHADO_ID_MURALHA, 716, Muro + 22, "Olhar-se num dos espelhos");
        Ambiente.Cintilar(this, new Rect2(40, 60, 2120, 80), 22);
        foreach (float x in new[] { 1012f, 1188f })
            Ambiente.Luz(this, new Vector2(x, Muro + 30), 150f, new Color(1f, 0.78f, 0.5f), 0.7f);
    }

    private void Casa(float x, float y, int qual) => Poe("casa_alta", x, y, 116, 184, 116, qual);

    private void CriaCasario()
    {
        // A Partilha, e a rua fechada ao lado
        Poe("casa_partilha", 430, Fila1, 236, 176);
        Ambiente.Luz(this, new Vector2(430, Fila1 + 20), 230f, new Color(1f, 0.8f, 0.52f), 0.7f);
        Casa(608, Fila1, 1);
        Casa(722, Fila1, 0);
        Casa(838, Fila1, 3);
        Casa(953, Fila1, 2);
        Parede(new Vector2(296, Fila1 - 90), new Vector2(34, 180));
        Poe("barril", 296, Fila1 + 2, 18, 8);
        foreach (var (x, y) in new[] { (520f, 584f), (546f, 590f), (330f, 580f) })
            Poe("sacos", x, y, 20, 8);

        // Por cima das tábuas, a primeira casa da rua, às escuras; e, lá no fundo, a luz
        Movel(Arte + "casa_apagada.png", new Vector2(214, 496), Vector2.Zero, 116, 1).Modulate = new Color(0.62f, 0.62f, 0.82f);
        Parede(new Vector2(214, Fila1 - 100), new Vector2(150, 170));
        _tapume = Poe("tapume", 214, Fila1 + 4, 0, 0, 132);
        AreaFarol.Pisca(this, new Vector2(214, 416), new Vector2(214, 440));

        // Do outro lado: três casas, o arco dos Ofícios e a escadaria
        Casa(1285, Fila1, 1);
        Casa(1400, Fila1, 2);
        Casa(1515, Fila1, 3);
        Casa(1630, Fila1, 0);
        Casa(1836, Fila1 - 12, 1);
        Casa(2062, Fila1 - 12, 3);
        Poe("portao_ponte", 1755, Fila1, 128, 100, 128, 1);
        Poe("placa_estrada", 1670, Fila1 + 40, 8, 6, 38, 2);
        Poe("escadaria", 1950, Fila1 + 4, 176, 176);
        Ponto(Mundo.ACHADO_ID_ESCADARIA, 1950, Fila1 + 24, "Olhar pela grade da escadaria");
        Ambiente.Luz(this, new Vector2(1950, 470), 170f, new Color(1f, 0.82f, 0.6f), 0.8f);

        // A segunda fila: a Estalagem, a torre sem sino, o arquivo
        Casa(178, Fila2, 1);
        Casa(294, Fila2, 2);
        Casa(409, Fila2, 0);
        Poe("casa_estalagem", 590, Fila2, 184, 150);
        Ambiente.Luz(this, new Vector2(590, Fila2 + 16), 170f, new Color(1f, 0.76f, 0.46f), 0.85f);
        Casa(748, Fila2, 3);
        Casa(863, Fila2, 1);
        Casa(1325, Fila2, 0);
        Casa(1440, Fila2, 1);
        Poe("torre_sino", 1560, Fila2, 120, 184);
        Casa(1682, Fila2, 2);
        Casa(1798, Fila2, 0);
        Casa(1914, Fila2, 3);
        Casa(2030, Fila2, 1);

        // As beiras do bairro são mais casas: ele continua, e por ali não se passa
        for (int i = 0; i < 5; i++)
        {
            Casa(34, 420 + i * 230, (i + 1) % 4);
            Casa(2166, 420 + i * 230, (i * 3 + 2) % 4);
        }
        Parede(new Vector2(46, 800), new Vector2(92, 1300));
        Parede(new Vector2(2154, 800), new Vector2(92, 1300));

        foreach (var (x, y) in new[] { (1026f, 590f), (1212f, 590f), (640f, 620f), (1330f, 640f), (1010f, 1080f), (1196f, 1080f), (690f, 1130f), (1500f, 1130f), (1970f, 1130f), (200f, 1130f), (930f, 1340f), (1270f, 1340f) })
        {
            MovelAnimado(Arte + "lampiao.png", new Vector2(x, y), 24, 4f, 2);
            Parede(new Vector2(x, y - 3), new Vector2(10, 6));
            Reserva(new Vector2(x, y), 20);
            Ambiente.Brilho(this, new Vector2(x, y - 46), 36f, new Color(1f, 0.7f, 0.35f, 0.35f), true);
            Ambiente.Luz(this, new Vector2(x, y - 20), 130f, new Color(1f, 0.77f, 0.48f), 0.75f);
        }
        foreach (float x in new[] { 998f, 1126f })
            CriaSprite(Arte + "bandeirolas.png", new Rect2(0, 0, 128, 24), new Vector2(x, 460)).ZIndex = 5;
    }

    private void CriaLargo()
    {
        Poe("armacao_sino", Sino.X, Sino.Y, 0, 0);
        foreach (float x in new[] { -45f, 45f })
            Parede(Sino + new Vector2(x, -5), new Vector2(26, 12));
        Ponto(Mundo.ACHADO_ID_ARMACAO_DO_SINO, Sino.X, Sino.Y + 16, "Ler o bilhete na armação");
        _lanterna = Movel(Arte + "lanterna_papel.png", Sino + new Vector2(0, -78), Vector2.Zero, 24, 1);
        _lanterna.ZIndex = 1;
        _claridade = new Node2D();
        AddChild(_claridade);
        Ambiente.Brilho(_claridade, Sino + new Vector2(0, -92), 60f, new Color(1f, 0.72f, 0.36f, 0.5f), true);
        Ambiente.Luz(_claridade, Sino + new Vector2(0, -50), 230f, new Color(1f, 0.78f, 0.5f), 0.9f);

        // A feira: pouco, bem arrumado, e contado
        Poe("banca", Custodio.X, Custodio.Y - 16, 76, 14, 84, 0);
        Poe("banca", 760, 742, 76, 14, 84, 1);
        Poe("caixote", 820, 700, 18, 8);
        foreach (float x in new[] { 960f, 1240f })
        {
            Poe("banco", x, 1034, 44, 8);
            Poe("arvore_praca", x, 1010, 18, 8, 104, x > 1000 ? 1 : 0);
        }
        Poe("poco", 1340, 820, 40, 16);
    }

    // O bairro acaba no parapeito; a Cidade, não
    private void CriaMirante()
    {
        for (float x = 0; x < 2200; x += 256)
            CriaSprite(Arte + "telhados.png", new Rect2(0, 0, 256, 170), new Vector2(x, Beira - 2)).ZIndex = -3;
        Ambiente.Nevoa(this, new Rect2(0, Beira + 20, 2200, 150), new Color(0.6f, 0.62f, 0.86f, 0.16f), 60, 7f);
        for (float x = 32; x < 2232; x += 64)
            Movel(Arte + "balaustrada.png", new Vector2(x, Beira + 4), Vector2.Zero);
        Parede(new Vector2(1100, Beira - 4), new Vector2(2260, 18));
        Ponto(Mundo.ACHADO_ID_MIRANTE, 1100, Beira - 26, "Olhar do mirante");
        foreach (float x in new[] { 1000f, 1200f })
            Poe("banco", x, 1370, 44, 8);

        // O claustro dos Mudos: um canto de jardim em que ninguém levanta a voz
        foreach (float x in new[] { 220f, 440f })
            Poe("arvore_praca", x, 1330, 18, 8, 104, x > 300 ? 1 : 0);
        Poe("banco", 330, 1350, 44, 8);
        foreach (var (x, i) in new[] { (270f, 0), (390f, 1) })
            Poe("vasos", x, 1304, 12, 6, 20, i);
    }

    private AnimatedSprite2D Morador(string folha, Vector2 onde, float altura, params (int Achado, string Dica)[] conversas)
    {
        var pessoa = Gente(folha, onde, 40);
        CriaFala(onde, altura);
        foreach (var (achado, dica) in conversas)
            Ponto(achado, onde.X, onde.Y + 12, dica, true);
        return pessoa;
    }

    private void CriaGente()
    {
        Morador("bastiana", Bastiana, 82, (Mundo.ACHADO_ID_BASTIANA, "Falar com a porteira"));
        Morador("amalia", Amalia, 82, (Mundo.ACHADO_ID_AMALIA, "Falar com a intendente da Partilha"));
        Morador("baltazar", Baltazar, 82, (Mundo.ACHADO_ID_BALTAZAR, "Perguntar pelos dois pães"));
        Morador("abel", Abel, 84, (Mundo.ACHADO_ID_ABEL, "Falar com o candeeiro"), (Mundo.ACHADO_ID_ABEL_ACENDE, "Mostrar a lanterna a Abel"));
        Morador("eulalia", Eulalia, 80, (Mundo.ACHADO_ID_EULALIA, "Falar com a arquivista"), (Mundo.ACHADO_ID_EULALIA_ESCREVE, "Contar o que o diário diz"));
        Morador("zenobia", Zenobia, 80, (Mundo.ACHADO_ID_ZENOBIA, "Falar com a sineira"));
        Morador("odila", Odila, 82, (Mundo.ACHADO_ID_ODILA, "Ler a lousa"));
        Morador("perpetua", Perpetua, 78, (Mundo.ACHADO_ID_PERPETUA, "Falar com a senhora do espelhinho"));
        Morador("zito", Zito, 74, (Mundo.ACHADO_ID_ZITO, "Falar com o mensageiro"));
        Morador("custodio", Custodio, 82);
        Poe("estante_livros", 1856, Fila2 + 10, 52, 12);
        Poe("mesa", 1744, 1100, 40, 14);

        Vector2 Eu() => Jogador?.Position ?? Vector2.Zero;
        AddChild(new Passante(1, Eu, new(860, 300), new(1040, 420), new(1040, 640), new(700, 660)));
        AddChild(new Passante(2, Eu, new(560, 660), new(860, 780), new(960, 1120), new(620, 1130)));
        AddChild(new Passante(3, Eu, new(420, 1390), new(700, 1310), new(1060, 1330)));
        AddChild(new Passante(4, Eu, new(1700, 660), new(1400, 740), new(1180, 1060), new(1330, 1240), new(1740, 1230)));
        AddChild(new Passante(2, Eu, new(1880, 640), new(1560, 640), new(1340, 480), new(1180, 300)));
        AddChild(new Passante(3, Eu, new(1420, 300), new(1700, 280), new(1980, 300)));
        AddChild(new Passante(4, Eu, new(620, 290), new(380, 310), new(160, 300)));
        AddChild(new Passante(1, Eu, new(2040, 1260), new(1620, 1300), new(1290, 1390)));
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        var j = partida.Jogador;
        bool aberta = j.Fez(Mundo.ACHADO_ID_BALTAZAR), lina = j.Fez(Mundo.ACHADO_ID_LINA), acesa = j.Fez(Mundo.ACHADO_ID_ABEL_ACENDE);
        _tapume.RegionRect = new Rect2(aberta ? 132 : 0, 0, 132, 86);
        _lanterna.Visible = _claridade.Visible = acesa;

        string Se(int achado, string fala) => j.Fez(achado) ? fala : "";
        DefineFala(Se(Mundo.ACHADO_ID_BASTIANA, lina ? "Contam que você subiu até a janela.\nVou precisar de outro caderno." : "O portão está aberto. Sempre esteve.\nPara você, parece que serve."));
        DefineFala(Se(Mundo.ACHADO_ID_AMALIA, lina ? "Rua vazia, dois pães por semana.\nOs livros continuam certos. Não mexa neles."
            : aberta ? "Vi que faltam duas tábuas no tapume.\nAnotei 'cupim'." : "Um pão, uma cama, uma vela.\nSe achar o rato, não me diga: diga ao pão."), 1);
        DefineFala(!j.Fez(Mundo.ACHADO_ID_AMALIA) ? "Com licença. Pesado. Obrigado.\nNão olhe o saco. Quer dizer, olhe. É pão."
            : lina ? "Você a viu? Está comendo a casca?\nEntão está boa." : aberta ? "A casa alta, no fim. Onde pisca.\nSe ela perguntar, eu não chorei." : "", 2);
        DefineFala(Se(Mundo.ACHADO_ID_ABEL, acesa ? "A matraca tocou. Ouvi muito bem.\nBoa noite!" : "Lampião se limpa por dentro.\nGente também, mas demora mais."), 3);
        DefineFala(Se(Mundo.ACHADO_ID_EULALIA, j.Fez(Mundo.ACHADO_ID_EULALIA_ESCREVE) ? "Quatro versões, uma pergunta.\nÉ a melhor semana em anos."
            : j.Fez(Mundo.ACHADO_ID_DIARIO_DA_RUA) ? "" : "Não me conte o final.\nConte quem contou."), 4);
        DefineFala(Se(Mundo.ACHADO_ID_ZENOBIA, lina ? "A torre de cima tocou e mandou calar?\nEntão alguém lá discorda de si mesmo." : "Se ouvir um tacho às três da manhã,\nnão é fantasma. É ensaio."), 5);
        DefineFala(Se(Mundo.ACHADO_ID_ODILA, lina ? "(Na lousa:) \"Ela cresceu? Desenhe.\"" : "(Na lousa:) \"Você pisa forte.\nGostei. Assim sei que chegou.\""), 6);
        DefineFala(Se(Mundo.ACHADO_ID_PERPETUA, "O seu pisca junto. Pode sair.\nLeve um casaco."), 7);
        DefineFala(Se(Mundo.ACHADO_ID_ZITO, "Carta para fora? Eu? Lá fora?\n...Quanto você paga?"), 8);
        DefineFala("Vendo o que sobra e compro o que falta.\nDe fora, então? Mostre, mostre!", 9);
    }
}
