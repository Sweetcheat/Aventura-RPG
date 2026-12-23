using System;
using Godot;

/* A Cidade vista do Alto da Vigia, desenhada pixel a pixel: muralhas de um lado a outro
   da tela, torres partidas, bairros sobre bairros. Cada janela guarda, na própria cor, a
   ordem em que se acende (R) e em que se apaga (G); o shader só compara. A origem é o
   centro da beira do morro; a vista fica para cima. */
public partial class VistaDaCidade : Node2D
{
    private const int Largura = 1100, Altura = 380;
    private const int Chao = 58; // do pé das muralhas à beira do morro: a bruma do vale

    private ShaderMaterial _luzes;
    private CpuParticles2D _bruma;
    private ColorRect _veu;
    private Sprite2D _resposta;

    // 0: escura; 1: todas as janelas
    public float Acesa { get; private set; }

    public override void _Ready()
    {
        var semLuz = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        var (fundo, janelas) = Desenha();
        Sprite2D Imagem(byte[] dados, Material material)
        {
            var sprite = new Sprite2D
            {
                Texture = ImageTexture.CreateFromImage(Image.CreateFromData(Largura, Altura, false, Image.Format.Rgba8, dados)),
                Centered = false,
                Position = new Vector2(-Largura / 2, -Altura),
                TextureFilter = TextureFilterEnum.Nearest,
                Material = material,
            };
            AddChild(sprite);
            return sprite;
        }
        Imagem(fundo, semLuz);
        _luzes = new ShaderMaterial { Shader = new Shader { Code = ShaderJanelas } };
        Imagem(janelas, _luzes);

        // A janela que fica: a mesma frase do farol
        _resposta = Ambiente.Brilho(this, new Vector2(Resposta.X - Largura / 2 + 1, Resposta.Y - Altura + 2), 20f, new Color(1f, 0.85f, 0.5f), false);
        _resposta.Visible = false;
        var pisca = _resposta.CreateTween().SetLoops();
        foreach (double tempo in new[] { 0.22, 0.22, 0.85 })
        {
            pisca.TweenProperty(_resposta, "modulate:a", 1f, 0.1);
            pisca.TweenInterval(tempo);
            pisca.TweenProperty(_resposta, "modulate:a", 0.12f, 0.12);
            pisca.TweenInterval(0.2);
        }
        pisca.TweenInterval(2.2);

        _veu = new ColorRect { Position = new Vector2(-Largura / 2, -Altura), Size = new Vector2(Largura, Altura), Color = new Color("5b6489", 0.93f), MouseFilter = Control.MouseFilterEnum.Ignore, Material = semLuz };
        AddChild(_veu);
        Ambiente.Nevoa(this, new Rect2(-Largura / 2, -120, Largura, 110), new Color(0.62f, 0.68f, 0.9f, 0.2f), 40, 9f);
        _bruma = GetChild<CpuParticles2D>(-1);
        _bruma.ZIndex = 0;
    }

    public void Mostra()
    {
        _veu.Visible = false;
        _resposta.Visible = true;
    }

    public void Abre(double duracao) => CreateTween().TweenProperty(_veu, "modulate:a", 0f, duracao).SetTrans(Tween.TransitionType.Sine);

    public void Acende(double duracao)
    {
        var tween = CreateTween();
        // Devagar no começo: uma janela, uma rua, e então tudo
        tween.TweenMethod(Callable.From<float>(v => _luzes.SetShaderParameter("acende", Acesa = v)), 0f, 1f, duracao).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
    }

    public void Apaga(double duracao)
    {
        _resposta.Visible = true;
        CreateTween().TweenMethod(Callable.From<float>(v =>
        {
            _luzes.SetShaderParameter("apaga", v);
            Acesa = 1f - v;
        }), 0f, 1f, duracao);
    }

    // ---- O desenho ----

    private static readonly Vector2I Resposta = new(604, Altura - Chao - 78);

    private static float Sorte(int n)
    {
        uint h = (uint)n * 2654435761u;
        h ^= h >> 15;
        h *= 2246822519u;
        return ((h ^ (h >> 13)) & 0xffff) / 65535f;
    }

    private static readonly int[] Trama = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    private static bool Pontilha(int x, int y, float quanto) => quanto * 16f > Trama[(y & 3) * 4 + (x & 3)] + 0.5f;

    private static (byte[] Fundo, byte[] Janelas) Desenha()
    {
        var fundo = new byte[Largura * Altura * 4];
        var janelas = new byte[Largura * Altura * 4];
        void P(byte[] onde, int x, int y, Color cor)
        {
            if (x < 0 || y < 0 || x >= Largura || y >= Altura)
                return;
            int i = (y * Largura + x) * 4;
            (onde[i], onde[i + 1], onde[i + 2], onde[i + 3]) = ((byte)cor.R8, (byte)cor.G8, (byte)cor.B8, (byte)cor.A8);
        }

        // O céu: o último azul da tarde, e um resto de sol à esquerda
        Color zenite = new("1b2042"), baixo = new("6a6594"), brasa = new("c08483");
        for (int y = 0; y < Altura; y++)
            for (int x = 0; x < Largura; x++)
            {
                float u = Mathf.Floor(y * 22f / (Altura - Chao) + Trama[(y & 3) * 4 + (x & 3)] / 16f) / 22f;
                var cor = zenite.Lerp(baixo, Mathf.Clamp(u, 0f, 1f)).Lerp(brasa, Mathf.Clamp((u - 0.55f) * 1.4f, 0f, 1f) * Mathf.Clamp(1f - x / 640f, 0f, 1f));
                if (y < 190 && Sorte(y * Largura + x) > 0.9985f)
                    cor = cor.Lerp(new Color("e6ecff"), 0.7f);
                P(fundo, x, y, cor);
            }

        // Uma construção: o topo quebrado, a luz de um lado, as janelas
        void Predio(int px, int pe, int largura, int alto, float quebra, Color pedra, float brumaAtras, int semente, bool telhado)
        {
            float centro = Mathf.Abs(px + largura / 2 - 560) / 560f;
            for (int dx = 0; dx < largura; dx++)
            {
                float queda = quebra * (semente % 2 == 0 ? dx : largura - dx) / largura + quebra * 0.45f * Sorte(semente * 31 + dx / 2);
                int topo = alto - (int)queda;
                // Inteira, um telhado íngreme; larga, com um pináculo no meio
                bool inteira = telhado && quebra < 1;
                if (inteira)
                    topo = alto + largura / 2 - (int)(Mathf.Abs(dx * 2 - largura) * 0.9f) + (Mathf.Abs(dx * 2 - largura) < 3 ? 7 : 0);
                else if (quebra < 1 && dx % 6 < 3)
                    topo += 3; // ameias
                for (int h = 0; h < topo; h++)
                {
                    var cor = dx < 1 + largura / 9 ? pedra.Lightened(0.16f) : dx > largura - 2 - largura / 6 ? pedra.Darkened(0.2f) : pedra;
                    if (inteira && h > alto - largura * 0.4f)
                        cor = cor.Darkened(0.28f).Lerp(new Color("3b2c52"), 0.35f);
                    if (h == topo - 1)
                        cor = pedra.Lightened(0.24f);
                    if (Pontilha(px + dx, pe - h, brumaAtras + 0.5f * (1f - (float)h / alto) - 0.25f))
                        cor = cor.Lerp(baixo, 0.45f);
                    P(fundo, px + dx, pe - h, cor);
                    P(janelas, px + dx, pe - h, Colors.Transparent); // o que está na frente cobre a janela de trás
                }
            }
            // As janelas, sem régua: cada andar com a sua altura e o seu recuo
            for (int h = 7; h < alto - quebra * 1.5f - (telhado ? largura * 0.4f : 0) - 6; h += 9 + (int)(Sorte(semente * 7 + h) * 5))
                for (int dx = 4 + (int)(Sorte(semente + h * 3) * 3); dx < largura - 4; dx += 4 + (int)(Sorte(semente * 3 + h + dx) * 4))
                {
                    int n = semente * 977 + h * 13 + dx;
                    if (Sorte(n) < 0.16f)
                        continue;
                    // Do centro para fora, e de baixo para cima, com desordem
                    float ordem = Mathf.Clamp(0.06f + centro * 0.55f + h / 420f + Sorte(n + 5) * 0.34f, 0.03f, 1f);
                    var luz = new Color(ordem, 0.05f + 0.9f * Sorte(n + 9), Sorte(n + 3));
                    for (int j = 0; j < 3; j++)
                        for (int i = 0; i < (largura > 26 ? 2 : 1); i++)
                        {
                            P(janelas, px + dx + i, pe - h - j, luz);
                            P(fundo, px + dx + i, pe - h - j, pedra.Darkened(0.45f));
                        }
                }
        }

        int solo = Altura - Chao;
        // De trás para a frente: cada fila mais perto é mais escura e mais baixa
        for (int fila = 0; fila < 5; fila++)
        {
            var pedra = new Color("565a86").Lerp(new Color("1d2140"), fila / 4f);
            int subida = 62 - fila * 15;
            for (int x = -20 + fila * 9, i = 0; x < Largura; i++)
            {
                int n = fila * 1000 + i;
                int largura = 14 + (int)(Sorte(n) * 26);
                // O morro da Cidade: mais alto no meio
                float meio = 1f - Mathf.Pow(Mathf.Abs(x - 560) / 620f, 1.7f);
                int alto = (int)((26 + Sorte(n + 7) * 52) * (0.55f + 0.75f * meio)) + (int)(subida * 1.5f * meio);
                float quebra = Sorte(n + 11) > 0.6f ? 8 + Sorte(n + 12) * 26 : 0;
                Predio(x, solo, largura, Math.Max(alto, 14), Mathf.Min(quebra, alto * 0.5f), pedra, 0.32f - fila * 0.07f, n, Sorte(n + 13) > 0.2f);
                x += largura - 1 + (Sorte(n + 17) > 0.9f ? 16 : 0); // uma ou outra rua, ou o que caiu
            }
            if (fila == 1) // as torres grandes, no meio da cidade
            {
                var torre = new Color("484c78");
                Predio(520, solo, 42, 246, 44, torre, 0.2f, 9001, false);
                Predio(580, solo, 26, 200, 0, torre, 0.2f, 9002, true);
                Predio(462, solo, 30, 186, 0, torre, 0.2f, 9003, true);
                Predio(300, solo, 26, 170, 0, torre, 0.25f, 9004, true);
                Predio(812, solo, 38, 190, 70, torre, 0.25f, 9005, false);
                Predio(690, solo, 24, 168, 0, torre, 0.25f, 9006, true);
            }
        }

        // A muralha, de ponta a ponta, com torres a cada cem passos e duas brechas
        for (int x = 0; x < Largura; x++)
        {
            int passo = x % 104;
            bool torre = passo < 22;
            int alto = torre ? 58 : 40;
            foreach (var (brecha, meia) in new[] { (236, 34f), (870, 46f) })
                if (Mathf.Abs(x - brecha) < meia)
                    alto = Math.Min(alto, (int)(10 + 30 * Mathf.Pow(Mathf.Abs(x - brecha) / meia, 1.6f) + 6 * Sorte(x / 3)));
            if (alto >= 40 && x % 6 < 3)
                alto += 4;
            for (int h = -4; h < alto; h++)
            {
                var cor = new Color("151931");
                if (h >= alto - 1)
                    cor = new Color("4b5180");
                else if ((h + 40) % 9 == 0 && (x + h * 7) % 13 > 3 || torre && passo < 2)
                    cor = new Color("242a4c");
                P(fundo, x, solo - h, cor);
                P(janelas, x, solo - h, Colors.Transparent);
            }
        }
        // O portão principal, do tamanho de uma rua inteira
        for (int dx = -17; dx <= 17; dx++)
            for (int h = 0; h < 34; h++)
                if (h < 20 || dx * dx + (h - 20) * (h - 20) < 170)
                    P(fundo, 560 + dx, solo - h, h > 0 && (dx + 40) % 5 == 0 ? new Color("242a4c") : new Color("090b18"));

        // O vale entre os dois morros
        for (int y = solo; y < Altura; y++)
            for (int x = 0; x < Largura; x++)
            {
                float u = (float)(y - solo) / Chao;
                P(fundo, x, y, Pontilha(x, y, u * 1.2f) ? new Color("222946") : Pontilha(x, y, 0.7f - u) ? new Color("545c8a") : new Color("353d64"));
            }

        // A que responde: a última a se apagar é a que não se apaga
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 2; i++)
                P(janelas, Resposta.X + i, Resposta.Y + j, new Color(0.02f, 1f, 0.4f));
        return (fundo, janelas);
    }

    private const string ShaderJanelas = @"
shader_type canvas_item;
render_mode unshaded;
uniform float acende = 0.0;
uniform float apaga = 0.0;
void fragment() {
    vec4 j = texture(TEXTURE, UV);
    if (j.a < 0.5 || j.r > acende || j.g < apaga) discard;
    float novo = clamp(1.0 - (acende - j.r) * 9.0, 0.0, 1.0);
    vec3 cor = mix(vec3(1.0, 0.72, 0.34), vec3(1.0, 0.9, 0.62), j.b);
    COLOR = vec4(mix(cor, vec3(1.0, 0.98, 0.88), novo), 1.0);
}";
}
