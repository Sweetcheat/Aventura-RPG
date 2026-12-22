using System.Collections.Generic;
using Godot;
using Motor;

/* A Ponte: área do Local PONTE do Motor — ponte de pedra sobre um rio, com a
   extremidade oeste ligada ao Posto de Guarda (LocalParaOeste) e a
   extremidade leste ligada à Floresta (LocalParaLeste do grafo do Motor).
   Visual (arte original em assets/arte, versionada: não depende dos packs):
   a travessia do entardecer para a noite. A luz, a névoa e os sons mudam com
   a posição do jogador: a oeste, grama e lampiões acesos; a leste, os
   lampiões se apagaram, a pedra tem musgo e teias e uma placa avisa do que
   vive na mata. */
public partial class AreaPonte : AreaLocal
{
    private static readonly Vector2 TamanhoArea = new Vector2(800, 300);

    private const string Arte = "res://assets/arte/";

    // O rio (e a ponte sobre ele) vai de margem a margem; o tabuleiro fica
    // entre os parapeitos
    private const float MargemOeste = 96f;
    private const float MargemLeste = 704f;
    private const float Cabeceira = 32f; // o tabuleiro avança sobre cada margem
    private const float ParapeitoNorte = 86f;
    private const float ParapeitoSul = 214f;

    private static readonly Color Entardecer = new Color(1f, 0.82f, 0.72f);
    private static readonly Color Noite = new Color(0.46f, 0.50f, 0.74f);

    private readonly CanvasModulate _luz = new CanvasModulate { Color = Entardecer };
    private readonly Dictionary<string, float> _sons = new() { ["agua"] = 0.45f };

    public AreaPonte(Local local)
        : base(local)
    {
    }

    protected override Vector2 PosicaoSpawn => new Vector2(TamanhoArea.X / 2, TamanhoArea.Y / 2);

    protected override Rect2 LimitesCamera => new Rect2(-64, -90, 928, 490);

    protected override string Superficie(Vector2 ponto) => ponto.X < MargemOeste ? "terra" : ponto.X < MargemLeste ? "pedra" : "grama";

    public override string Musica => "vigia";
    public override IReadOnlyDictionary<string, float> SonsAmbiente => _sons;

    // Quanto da travessia já foi feito: 0 no lado do povoado, 1 na Floresta
    public float Travessia => Mathf.SmoothStep(MargemOeste, MargemLeste, Jogador.Position.X);

    protected override void CriaCenario()
    {
        // Personagens, lampiões e árvores são desenhados na ordem da posição
        // Y (rio, chão e tabuleiro ficam abaixo pelo ZIndex)
        YSortEnabled = true;
        AddChild(_luz);
        CriaRio();
        CriaMargens();
        CriaTabuleiro();
        CriaLampioes();
        CriaNoite();

        // Paredes (limites da área) e o rio dos dois lados da ponte
        AdicionaParede(new Vector2(TamanhoArea.X / 2, -20), new Vector2(TamanhoArea.X + 40, 40));               // topo
        AdicionaParede(new Vector2(TamanhoArea.X / 2, TamanhoArea.Y + 20), new Vector2(TamanhoArea.X + 40, 40)); // base
        AdicionaParede(new Vector2(-20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40));               // esquerda
        AdicionaParede(new Vector2(TamanhoArea.X + 20, TamanhoArea.Y / 2), new Vector2(40, TamanhoArea.Y + 40)); // direita
        float largura = MargemLeste - MargemOeste + 2 * Cabeceira;
        AdicionaParede(new Vector2(TamanhoArea.X / 2, ParapeitoNorte / 2), new Vector2(largura, ParapeitoNorte));
        AdicionaParede(new Vector2(TamanhoArea.X / 2, (ParapeitoSul + TamanhoArea.Y) / 2), new Vector2(largura, TamanhoArea.Y - ParapeitoSul));

        // Saída: extremidade oeste -> LocalParaOeste (Posto de Guarda); entrada no Posto perto da porta leste dele
        var saidaOeste = CriaSaida(new Vector2(100, 150), Local.LocalParaOeste);
        saidaOeste.PosicaoEntradaDestino = new Vector2(500, 200);

        // Saída: extremidade leste -> LocalParaLeste (Floresta); entrada na Floresta perto da porta oeste dela
        var saidaLeste = CriaSaida(new Vector2(700, 150), Local.LocalParaLeste);
        saidaLeste.PosicaoEntradaDestino = new Vector2(100, 300);
    }

    // A travessia: luz, lanterna e sons acompanham o jogador
    public override void _Process(double delta)
    {
        base._Process(delta);
        float t = Travessia;
        _luz.Color = Entardecer.Lerp(Noite, t);
        Jogador.Lanterna = 0.55f * t;
        _sons["vento"] = 0.25f + 0.3f * t;
        _sons["insetos"] = 0.5f * t * (1f - t) * 2f; // calam-se perto da mata
        _sons["mata"] = 0.5f * t;
    }

    // Água que corre para o sul, em faixas na grade dos pixels do mundo, com
    // espuma nas margens e nos pilares e o reflexo da lua a leste
    private const string ShaderRio = @"
shader_type canvas_item;
uniform float oeste;
uniform float leste;
varying vec2 mundo;
float sorteio(vec2 v) { return fract(sin(dot(v, vec2(127.1, 311.7))) * 43758.5453); }
float ruido(vec2 v) {
    vec2 i = floor(v), f = fract(v);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(sorteio(i), sorteio(i + vec2(1.0, 0.0)), f.x),
               mix(sorteio(i + vec2(0.0, 1.0)), sorteio(i + vec2(1.0, 1.0)), f.x), f.y);
}
void vertex() { mundo = VERTEX; }
void fragment() {
    vec2 p = floor(mundo);
    float y = p.y - floor(TIME * 34.0);
    float faixa = ruido(vec2(p.x * 0.10, y * 0.022)) * 0.6 + ruido(vec2(p.x * 0.27 + 9.0, y * 0.06)) * 0.4;
    vec3 cor = faixa < 0.38 ? vec3(0.10, 0.20, 0.30) : faixa < 0.56 ? vec3(0.14, 0.28, 0.39)
             : faixa < 0.70 ? vec3(0.20, 0.37, 0.48) : vec3(0.36, 0.55, 0.64);
    float margem = min(p.x - oeste, leste - p.x) + 14.0 - ruido(vec2(p.y * 0.06, step(400.0, p.x) * 7.0)) * 16.0 - ruido(vec2(p.y * 0.3, 3.0)) * 4.0;
    if (margem < 5.0 + ruido(vec2(p.y * 0.15, TIME * 0.9)) * 3.0) cor = vec3(0.62, 0.76, 0.80);
    if (margem < 3.0) cor = vec3(0.20, 0.15, 0.14);
    float pilar = abs(mod(p.x - oeste + 76.0, 152.0) - 76.0);
    float rastro = p.y - 304.0;
    if (rastro > 0.0 && rastro < 34.0 && abs(pilar - 20.0 - rastro * 0.25) < 1.5 + ruido(vec2(rastro * 0.3, TIME * 3.0)) * 2.0) cor = vec3(0.62, 0.76, 0.80);
    if (rastro > -40.0 && rastro < 14.0) cor *= 0.72;
    float lua = abs(p.x - 590.0) / 26.0 + ruido(vec2(p.y * 0.35, TIME * 1.6)) * 0.9;
    if (lua < 0.75 && faixa > 0.42 && (p.y < 60.0 || p.y > 318.0)) cor = mix(cor, vec3(0.95, 0.96, 1.0), 0.8);
    COLOR = vec4(cor, step(0.0, margem));
}";

    private void CriaRio()
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = ShaderRio } };
        material.SetShaderParameter("oeste", MargemOeste);
        material.SetShaderParameter("leste", MargemLeste);
        AddChild(new Polygon2D
        {
            Polygon = new[] { new Vector2(MargemOeste - 16, -120), new Vector2(MargemLeste + 16, -120), new Vector2(MargemLeste + 16, 440), new Vector2(MargemOeste - 16, 440) },
            Material = material,
            ZIndex = -3,
        });
        foreach (var (x, y) in new[] { (190f, 34f), (470f, -20f), (330f, 372f), (640f, 350f) })
            Movel(Arte + "pedra_rio.png", new Vector2(x, y), Vector2.Zero).ZIndex = -2;
        Ambiente.Cintilar(this, new Rect2(MargemOeste + 10, -80, 588, 130), 14);
        Ambiente.Cintilar(this, new Rect2(MargemOeste + 10, 320, 588, 80), 9);
    }

    private void CriaMargens()
    {
        var tiles = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0) };
        var oeste = CriaCamada("MargemOeste", Arte + "grama_fazenda.png", tiles);
        var leste = CriaCamada("MargemLeste", Arte + "chao_floresta.png", tiles);
        var estrada = CriaCamada("Estrada", Arte + "caminho_terra.png", tiles[0], tiles[1]);
        var trilha = CriaCamada("Trilha", Arte + "trilha_floresta.png", tiles[0], tiles[1]);
        oeste.ZIndex = leste.ZIndex = -4; // sob o rio, que recorta as margens
        estrada.ZIndex = trilha.ZIndex = -2;
        estrada.Position = trilha.Position = new Vector2(0, -10); // centrados na ponte (y 150)
        for (int linha = -4; linha < 14; linha++)
            for (int i = 0; i < 6; i++)
            {
                oeste.SetCell(new Vector2I(i - 3, linha), 0, tiles[Variacao(i, linha, 3)]);
                leste.SetCell(new Vector2I(i + 22, linha), 0, tiles[Variacao(linha, i, 4)]);
            }
        for (int i = 0; i < 6; i++)
            for (int linha = 0; linha < 2; linha++)
            {
                estrada.SetCell(new Vector2I(i - 3, linha + 4), 0, tiles[linha]);
                trilha.SetCell(new Vector2I(i + 22, linha + 4), 0, tiles[linha]);
            }

        // Juncos na água, dos dois lados
        foreach (var (x, y) in new[] { (102f, 20f), (108f, 56f), (100f, 262f), (112f, 300f), (104f, 350f), (696f, 30f), (690f, 262f), (700f, 318f), (694f, 372f) })
            MovelAnimado(Arte + "juncos.png", new Vector2(x, y), 26, 1.3f).Frame = (int)y % 2;

        // Do lado do povoado, uma árvore ainda verde; do outro, a mata
        Movel(Arte + "arvore.png", new Vector2(24, 62), new Vector2(18, 8));
        Movel(Arte + "arvore.png", new Vector2(36, 330), Vector2.Zero).FlipH = true;
        Movel(Arte + "barril.png", new Vector2(34, 104), new Vector2(18, 8));
        Movel(Arte + "arvore_morta.png", new Vector2(756, 70), new Vector2(18, 8), 140, 1);
        foreach (var (x, y, quadro) in new[] { (820f, 30f, 0), (838f, 96f, 1), (800f, 268f, 1), (846f, 320f, 0), (768f, 342f, 0), (814f, 392f, 0) })
            Movel(Arte + "pinheiro.png", new Vector2(x, y), Vector2.Zero, 80, quadro);
        Movel(Arte + "placa_aranha.png", new Vector2(758, 116), new Vector2(10, 6));
        Movel(Arte + "ossos.png", new Vector2(752, 208), Vector2.Zero).ZIndex = -1;
    }

    private void CriaTabuleiro()
    {
        // O musgo e as falhas aumentam para o leste
        var tiles = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
        var piso = CriaCamada("Tabuleiro", Arte + "ponte_piso.png", tiles);
        piso.Position = new Vector2(0, ParapeitoNorte);
        piso.ZIndex = -2;
        for (int coluna = 2; coluna < 23; coluna++)
        {
            for (int linha = 0; linha < 4; linha++)
                piso.SetCell(new Vector2I(coluna, linha), 0, tiles[Variacao(coluna, linha, 24) < coluna - 6 ? 2 : Variacao(linha, coluna, 2)]);
            bool quebrado = coluna is 13 or 18;
            CriaSprite(Arte + "ponte_parapeito.png", new Rect2(quebrado ? 32 : 0, 0, 32, 26), new Vector2(coluna * 32, ParapeitoNorte - 24)).ZIndex = -1;
            if (coluna is 2 or 22) // sobre a terra não há arco: o parapeito sul é um muro baixo
                Movel(Arte + "ponte_parapeito.png", new Vector2(coluna * 32 + 16, ParapeitoSul + 24), Vector2.Zero, 32);
        }
        // A face sul passa na frente de quem se encosta nela
        for (int vao = 0; vao < 4; vao++)
        {
            var arco = CriaSprite(Arte + "ponte_arco.png", new Rect2(vao < 2 ? 0 : 152, 0, 152, 96), new Vector2(MargemOeste + vao * 152, ParapeitoSul + 8));
            arco.Offset = new Vector2(0, -8);
        }
    }

    private void CriaLampioes()
    {
        // Os dois primeiros iluminam; o do meio falha; os últimos se apagaram
        foreach (float x in new[] { 140f, 280f, 420f, 560f, 672f })
        {
            var posicao = new Vector2(x, ParapeitoNorte + 4);
            if (x > 500f)
            {
                Movel(Arte + "lampiao.png", posicao, Vector2.Zero, 24, 2);
                continue;
            }

            MovelAnimado(Arte + "lampiao.png", posicao, 24, 4f, 2);
            bool falha = x > 400f;
            var brilho = Ambiente.Brilho(this, posicao + new Vector2(0, -50), 64f, new Color(1f, 0.7f, 0.35f, 0.42f), !falha);
            var luz = Ambiente.Luz(this, posicao + new Vector2(0, -20), 120f, new Color(1f, 0.72f, 0.42f), 0.5f);
            if (falha)
            {
                var pisca = brilho.CreateTween().SetLoops();
                foreach (var (forca, tempo) in new[] { (0.1f, 0.05), (0.9f, 0.08), (0.3f, 0.05), (1f, 0.06), (1f, 2.3), (0.2f, 0.07), (0.8f, 0.09), (0.8f, 0.9) })
                {
                    pisca.TweenProperty(brilho, "modulate:a", 0.42f * forca, tempo);
                    pisca.Parallel().TweenProperty(luz, "energy", 0.5f * forca, tempo);
                }
            }
        }
    }

    private void CriaNoite()
    {
        // Teias no parapeito e fios soltos: a mata avança sobre a ponte
        CriaSprite(Arte + "teia_canto.png", new Rect2(0, 0, 56, 56), new Vector2(564, 66)).ZIndex = -1;
        var teia = CriaSprite(Arte + "teia_canto.png", new Rect2(0, 0, 56, 56), new Vector2(648, 66));
        teia.FlipH = true;
        teia.ZIndex = -1;

        Ambiente.Nevoa(this, new Rect2(380, -60, 460, 420), new Color(0.72f, 0.78f, 0.95f, 0.13f), 26, 9f);
        Ambiente.Nevoa(this, new Rect2(120, 260, 560, 120), new Color(0.8f, 0.82f, 0.95f, 0.12f), 12, 7f);
        Ambiente.Vagalumes(this, new Rect2(280, 0, 260, 320), 9);
        Ambiente.Olhos(this, new Vector2(812, 214), 1.5);
        Ambiente.Olhos(this, new Vector2(836, 150), 4.0);
    }

    private void AdicionaParede(Vector2 posicao, Vector2 tamanho)
    {
        var parede = new StaticBody2D { Position = posicao };
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } };
        parede.AddChild(forma);
        AddChild(parede);
    }
}
