using System;
using System.Collections.Generic;
using Godot;

/* Tela de título: o povoado aceso de um lado, a mata escura do outro e, entre
   os dois, o herói de costas, olhando para uma cidade em ruínas sob a lua que
   ele ainda não conhece. A cena usa a pixel art do jogo; o céu, as montanhas e
   a cidade distante são desenhados aqui, pixel a pixel. Planos em velocidades
   diferentes dão a profundidade.
   Só apresenta e pede: quem lê o save e começa a partida é o Jogo. */
public partial class TelaTitulo : Control
{
    public event Action Continuar, Nova, Carregar, Opcoes, Sair;

    // O que se ouve aqui: vento e grilos, sem gente nem água
    public static readonly IReadOnlyDictionary<string, float> Sons = new Dictionary<string, float> { ["vento"] = 0.4f, ["insetos"] = 0.35f };
    public const string Musica = "titulo";

    private const string Arte = "res://assets/arte/";
    private const int Largura = 1100; // cobre telas largas (21:9), em pixels da arte
    private static readonly Color Quente = new Color(1f, 0.84f, 0.7f);
    private static readonly Color Frio = new Color(0.3f, 0.36f, 0.58f);

    private Node2D _cena;
    private readonly List<(Node2D Plano, float Passo)> _planos = new();
    private ShaderMaterial _ceu;
    private VBoxContainer _menu;
    private Button _continuar, _nova, _carregar, _emFoco;
    private Label _resumo;
    private double _tempo;

    // Textos na tela (usados apenas pela validação automática em modo headless)
    public string Resumo => _resumo.Text;
    public bool PodeContinuar => !_continuar.Disabled;
    public bool PodeCarregar => !_carregar.Disabled;
    public bool MenuVisivel => _menu.IsVisibleInTree();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest;
        CriaCena();
        CriaMenu();
        Resized += Enquadra;
        Enquadra();
    }

    // ---- Menu ----

    private void CriaMenu()
    {
        _menu = new VBoxContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetLeft = -250, OffsetRight = 250, OffsetTop = 44,
        };
        _menu.AddThemeConstantOverride("separation", 0);
        AddChild(_menu);

        Label Letreiro(string texto, Color cor, int tamanho, int contorno)
        {
            var rotulo = Estilo.Rotulo(texto, cor, tamanho);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            rotulo.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
            rotulo.AddThemeConstantOverride("outline_size", contorno);
            _menu.AddChild(rotulo);
            return rotulo;
        }
        var titulo = Letreiro("AVENTURA", Estilo.Pergaminho, 96, 18);
        titulo.AddThemeColorOverride("font_shadow_color", Estilo.LataoEscuro);
        titulo.AddThemeConstantOverride("shadow_offset_x", 0);
        titulo.AddThemeConstantOverride("shadow_offset_y", 6);
        Letreiro("R  P  G", Estilo.Latao, 32, 8);
        _menu.AddChild(new Control { CustomMinimumSize = new Vector2(0, 34) });

        Button Item(string texto, Action acao)
        {
            var item = Estilo.ItemMenu(texto, acao);
            item.CustomMinimumSize = new Vector2(340, 0);
            item.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            item.FocusEntered += () => _emFoco = item;
            _menu.AddChild(item);
            return item;
        }
        _continuar = Item("Continuar", () => Continuar?.Invoke());
        // De quem é a aventura salva, ou por que ela não abre
        _resumo = Letreiro("", Estilo.TextoSuave, 16, 4);
        _nova = Item("Nova aventura", () => Nova?.Invoke());
        _carregar = Item("Aventuras salvas", () => Carregar?.Invoke());
        Item("Opções", () => Opcoes?.Invoke());
        Item("Sair", () => Sair?.Invoke());
    }

    // Os saves como o Jogo os encontrou: há algum? há o que continuar? e o que
    // dizer; problema: o texto fala de uma aventura que não abre
    public void DefineSave(bool existe, bool abre, string resumo, bool problema)
    {
        Estilo.Habilita(_continuar, abre);
        Estilo.Habilita(_carregar, existe);
        _resumo.Text = resumo;
        _resumo.AddThemeColorOverride("font_color", problema ? Estilo.Dano : Estilo.TextoSuave);
        if (_emFoco == null || _emFoco.Disabled)
            _emFoco = abre ? _continuar : _nova;
    }

    // Chegando à tela, a escolha começa do alto
    public void Reinicia() => _emFoco = null;

    public void MostraMenu(bool visivel)
    {
        _menu.Visible = visivel;
        if (visivel)
            _emFoco.GrabFocus();
    }

    // ---- Cena ----

    // A origem da cena é o centro da borda de baixo da tela; cada pixel da arte
    // tem 2 da tela, como no jogo
    private void Enquadra()
    {
        _cena.Position = new Vector2(Mathf.Round(Size.X / 2f), Size.Y);
        _ceu.SetShaderParameter("tela", Size);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _tempo += delta;
        float olhar = Mathf.Sin((float)_tempo * 0.09f) * 22f;
        foreach (var (plano, passo) in _planos)
            plano.Position = new Vector2(Mathf.Round(-olhar * passo * 2f) / 2f, 0f); // em pixels da tela
    }

    // Quente à esquerda, frio à direita
    private static Color Tom(float x) => Quente.Lerp(Frio, Mathf.SmoothStep(-130f, 170f, x));

    private void CriaCena()
    {
        _ceu = new ShaderMaterial { Shader = new Shader { Code = ShaderCeu } };
        var ceu = new ColorRect { Material = _ceu, MouseFilter = MouseFilterEnum.Ignore };
        ceu.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(ceu);
        _cena = new Node2D { Scale = new Vector2(2f, 2f) };
        AddChild(_cena);

        Node2D Plano(float passo)
        {
            var plano = new Node2D();
            _cena.AddChild(plano);
            _planos.Add((plano, passo));
            return plano;
        }

        // A lua atrás da cidade
        var longe = Plano(0.06f);
        Ambiente.Brilho(longe, new Vector2(158, -204), 120f, new Color(0.45f, 0.6f, 0.95f, 0.38f), false).ZIndex = 0;
        Desenha(longe, new Vector2(158 - 35, -204 - 35), 70, 70, Lua);

        Desenha(Plano(0.12f), new Vector2(-Largura / 2, -170), Largura, 170, Montanhas);
        var cidade = Plano(0.22f);
        Desenha(cidade, new Vector2(-Largura / 2, -200), Largura, 200, CidadeEmRuinas);
        Ambiente.Nevoa(cidade, new Rect2(20, -110, 420, 40), new Color(0.5f, 0.62f, 0.9f, 0.16f), 16, 5f);
        Desenha(Plano(0.45f), new Vector2(-Largura / 2, -120), Largura, 120, Colinas);

        var perto = Plano(0.8f);
        CriaChao(perto);
        CriaPovoado(perto);
        CriaMata(perto);
        CriaHeroi(perto);

        // À frente de tudo: folhas douradas do lado de casa, névoa do outro
        var frente = Plano(1.2f);
        Ambiente.Particulas(frente, new Rect2(-420, -260, 420, 220), new Color(1f, 0.8f, 0.42f, 0.7f), 26, new Vector2(12, 5));
        Ambiente.Nevoa(frente, new Rect2(120, -60, 420, 50), new Color(0.5f, 0.6f, 0.9f, 0.14f), 16, 6f);
        Ambiente.Vagalumes(frente, new Rect2(-60, -90, 220, 60), 9);
    }

    private static Sprite2D Objeto(Node2D plano, string folha, float x, float y, int largura = 0, int quadro = 0, Color? cor = null)
    {
        var textura = GD.Load<Texture2D>(Arte + folha + ".png");
        if (largura == 0)
            largura = textura.GetWidth();
        var sprite = new Sprite2D
        {
            Texture = textura,
            RegionEnabled = true,
            RegionRect = new Rect2(quadro * largura, 0, largura, textura.GetHeight()),
            Centered = false,
            Position = new Vector2(x - largura / 2, y - textura.GetHeight()),
            Modulate = cor ?? Tom(x),
        };
        plano.AddChild(sprite);
        return sprite;
    }

    private const int Chao = -44; // onde o chão começa

    private static void CriaChao(Node2D plano)
    {
        // Em fatias estreitas, para a luz mudar sem degraus. Grama escurecendo para a mata, com o caminho de pedra que sai do
        // povoado e acaba aos pés do herói
        void Fatia(string folha, int x, float y, int altura, int tile, Color cor)
        {
            var fatia = Objeto(plano, folha, x + 2, y + 32, 4, 0, cor);
            fatia.RegionRect = new Rect2(tile * 32 + (x & 31), 0, 4, altura);
        }
        for (int x = -Largura / 2 & ~31; x < Largura / 2; x += 4)
        {
            for (int linha = 0; linha < 2; linha++)
                Fatia("grama_praca", x, Chao + 32 * linha, 32, Math.Abs((x >> 5) * 7 + linha * 3) % 3, Tom(x).Darkened(0.12f + linha * 0.14f));
            if (x < 24)
                Fatia("pedra_praca", x, Chao + 12, 14, (x >> 5) & 1, new Color(Tom(x).Darkened(0.12f), Mathf.Min(1f, (24 - x) / 90f)));
        }
        foreach (var (x, quadro) in new[] { (-300, 0), (-212, 2), (-150, 5), (-96, 3), (-52, 1), (30, 4), (86, 6) })
            Objeto(plano, "flores_praca", x, Chao + 6 + quadro % 3 * 2, 18, quadro);
    }

    private static void CriaPovoado(Node2D plano)
    {
        foreach (var (x, quadro) in new[] { (-470, 0), (-352, 1), (-148, 0) })
            Objeto(plano, "arvore_praca", x, Chao + 2, 104, quadro, Tom(x).Darkened(0.12f));
        Objeto(plano, "casa_fazenda", -520, Chao + 4);
        Objeto(plano, "casa_tabuinha", -388, Chao + 4);
        Objeto(plano, "casa_estalagem", -242, Chao + 5);
        Objeto(plano, "arbusto", -138, Chao + 6, 40, 1);
        Objeto(plano, "barril", -330, Chao + 8);
        Objeto(plano, "banco", -196, Chao + 11);
        Objeto(plano, "gato", -196, Chao - 1, 20, 0);
        foreach (int x in new[] { -318, -112 })
        {
            Objeto(plano, "lampiao", x, Chao + 12, 24, 0, Colors.White);
            Ambiente.Brilho(plano, new Vector2(x, Chao - 38), 54f, new Color(1f, 0.66f, 0.28f, 0.5f), true);
            Ambiente.Brilho(plano, new Vector2(x, Chao + 12), 40f, new Color(1f, 0.6f, 0.25f, 0.22f), true).Scale *= new Vector2(1f, 0.3f);
        }
        // O calor que sai das casas, e a fumaça das chaminés
        Ambiente.Brilho(plano, new Vector2(-250, Chao - 40), 120f, new Color(1f, 0.55f, 0.22f, 0.22f), true);
        foreach (int x in new[] { -190, -354 })
            Ambiente.Particulas(plano, new Rect2(x - 3, Chao - 160, 6, 4), new Color(0.9f, 0.8f, 0.76f, 0.4f), 9, new Vector2(5, -11));
    }

    private static void CriaMata(Node2D plano)
    {
        for (int i = 0; i < 9; i++)
            Objeto(plano, "pinheiro", 262 + i * 38, Chao - 2, 80, i % 4 == 1 ? 1 : 0, Frio.Darkened(0.45f));
        Objeto(plano, "arvore_morta", 238, Chao + 4, 140, 0, Frio.Darkened(0.12f));
        for (int i = 0; i < 6; i++)
            Objeto(plano, "pinheiro", 306 + i * 58, Chao + 8, 80, i % 3 == 2 ? 1 : 0, Frio.Darkened(0.15f));
        Objeto(plano, "espinheiro", 190, Chao + 10, 0, 0, Frio);
        Objeto(plano, "ossos", 134, Chao + 18, 0, 0, Frio);
        double atraso = 1.0;
        foreach (var (x, y) in new[] { (268f, -70f), (296f, -88f), (330f, -66f), (372f, -92f) })
            Ambiente.Olhos(plano, new Vector2(x, y), atraso += 1.7);
    }

    // De costas, no fim do caminho: meio corpo na luz de casa
    private static void CriaHeroi(Node2D plano)
    {
        const int x = 22;
        var sombra = Efeitos.Sombra(9f, 3f, 0f);
        sombra.Position = new Vector2(x, Chao + 24);
        plano.AddChild(sombra);
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", 3f);
        for (int i = 0; i < 4; i++) // como no jogo: respira devagar
            quadros.AddFrame("default", new AtlasTexture { Atlas = GD.Load<Texture2D>(Arte + "heroi_costas.png"), Region = new Rect2(i * 32, 0, 32, 36) }, i == 3 ? 0.4f : i % 2 == 0 ? 2.5f : 1f);
        var heroi = new AnimatedSprite2D { SpriteFrames = quadros, Centered = false, Position = new Vector2(x - 16, Chao + 24 - 34), Modulate = new Color(0.95f, 0.88f, 0.86f) };
        plano.AddChild(heroi);
        heroi.Play();
        Ambiente.Brilho(plano, new Vector2(x - 6, Chao + 8), 30f, new Color(1f, 0.6f, 0.3f, 0.2f), true);
    }

    // ---- Desenhos por pixel ----

    // Uma imagem em que cada pixel vem da função (transparente = nada ali)
    private static void Desenha(Node2D plano, Vector2 posicao, int largura, int altura, Func<int, int, Color> pixel)
    {
        var dados = new byte[largura * altura * 4];
        for (int y = 0, i = 0; y < altura; y++)
            for (int x = 0; x < largura; x++, i += 4)
            {
                var cor = pixel(x, y);
                dados[i] = (byte)cor.R8;
                dados[i + 1] = (byte)cor.G8;
                dados[i + 2] = (byte)cor.B8;
                dados[i + 3] = (byte)cor.A8;
            }
        plano.AddChild(new Sprite2D
        {
            Texture = ImageTexture.CreateFromImage(Image.CreateFromData(largura, altura, false, Image.Format.Rgba8, dados)),
            Centered = false,
            Position = posicao,
        });
    }

    // Número estável entre 0 e 1
    private static float Sorte(int n)
    {
        uint h = (uint)n * 2654435761u;
        h ^= h >> 15;
        h *= 2246822519u;
        return ((h ^ (h >> 13)) & 0xffff) / 65535f;
    }

    // Trama de 4x4: mistura duas cores sem sair da pixel art
    private static readonly int[] Trama = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    private static bool Pontilha(int x, int y, float quanto) => quanto * 16f > Trama[(y & 3) * 4 + (x & 3)] + 0.5f;

    private static Color Lua(int x, int y)
    {
        var d = new Vector2(x - 34.5f, y - 34.5f);
        if (d.Length() > 34f)
            return Colors.Transparent;
        foreach (var (cx, cy, raio) in new[] { (22, 24, 7f), (44, 20, 4f), (40, 44, 9f), (20, 46, 4f), (54, 34, 4f) })
            if (new Vector2(x - cx, y - cy).Length() < raio)
                return new Color("a9bbd8");
        float sombra = (d.X + d.Y) / 68f;
        return Pontilha(x, y, sombra * 1.4f) ? new Color("b4c5df") : new Color("dbe6f2");
    }

    private static Color Montanhas(int x, int y)
    {
        float altura = 62f + 26f * Mathf.Sin(x * 0.011f + 1f) + 15f * Mathf.Sin(x * 0.027f) + 7f * Mathf.Sin(x * 0.071f) + 3f * Sorte(x / 3);
        int topo = 170 - (int)altura;
        if (y < topo)
            return Colors.Transparent;
        float lado = Mathf.SmoothStep(380f, 720f, x);
        var cor = new Color("6a4456").Lerp(new Color("2b3a5e"), lado);
        var bruma = new Color("a5645a").Lerp(new Color("40557f"), lado);
        return Pontilha(x, y, (y - topo) / 90f) ? bruma : cor;
    }

    // Torres partidas, uma ponte caída e o campanário sem sino. Nenhuma janela acesa
    private static readonly (int X, int Largura, int Altura, float Quebra)[] Predios =
    {
        (600, 20, 92, 6), (618, 28, 112, 14), (646, 16, 146, 4), (660, 32, 104, 14), (692, 22, 178, 16), (714, 34, 122, 12),
        (748, 18, 152, 6), (764, 34, 106, 18), (800, 26, 134, 24), (828, 44, 98, 8), (876, 20, 124, 12), (898, 50, 88, 14), (952, 24, 108, 10), (978, 60, 80, 12),
    };

    private static Color CidadeEmRuinas(int x, int y)
    {
        int altura = 200 - y;
        bool cheio = false, luz = false;
        for (int i = 0; i < Predios.Length && !cheio; i++)
        {
            var (px, largura, alto, quebra) = Predios[i];
            int dx = x - px;
            if (dx < 0 || dx >= largura)
                continue;
            // O topo desaba para um lado, em degraus irregulares
            float queda = quebra * (i % 2 == 0 ? dx : largura - dx) / largura + quebra * 0.5f * Sorte(px + dx / 3);
            if (altura > alto - (int)queda)
                continue;
            cheio = true;
            luz = dx < 2;
            // Janelas vazadas, em fileiras; algumas ruíram juntas
            bool janela = largura > 17 && dx % 7 is 3 or 4 && altura % 13 is > 4 and < 10 && altura < alto - quebra - 6 && Sorte(px + dx / 7 * 31 + altura / 13 * 57) > 0.35f;
            // O arco do campanário
            bool arco = px == 692 && altura > 136 && Mathf.Abs(dx - 11) < 5 && altura < 150 + Mathf.Sqrt(Mathf.Max(0f, 25 - (dx - 11) * (dx - 11)));
            if (janela || arco)
                return arco ? Colors.Transparent : new Color(0.42f, 0.54f, 0.8f, 0.55f);
        }
        // O aqueduto que sai da cidade e termina no ar
        if (!cheio && x is > 470 and < 612 && altura < 86 - (x < 500 ? (500 - x) / 2 + (int)(Sorte(x / 2) * 6) : 0))
        {
            int arco = (x - 470) % 26 - 13;
            cheio = x > 484 && (altura > 76 || Mathf.Abs(arco) > 9 || altura > 62 + Mathf.Sqrt(Mathf.Max(0f, 81 - arco * arco)));
        }
        if (!cheio)
            return Colors.Transparent;
        var pedra = luz ? new Color("3d5078") : new Color("1f2a47");
        return Pontilha(x, y, (104 - altura) / 60f) ? new Color("40557f") : pedra;
    }

    private static Color Colinas(int x, int y)
    {
        float altura = 54f + 10f * Mathf.Sin(x * 0.013f + 4f) + 5f * Mathf.Sin(x * 0.037f);
        // Copas no alto da colina
        float copa = 5f * Mathf.Abs(Mathf.Sin(x * 0.21f)) + 4f * Sorte(x / 2);
        if (120 - y > altura + copa)
            return Colors.Transparent;
        float lado = Mathf.SmoothStep(380f, 700f, x);
        var cor = new Color("3c2a35").Lerp(new Color("131b33"), lado);
        return Pontilha(x, y, (y - (120 - altura)) / 110f) ? cor.Lightened(0.08f) : cor;
    }

    // Do pôr do sol à noite, em faixas pontilhadas; as estrelas só aparecem do
    // lado escuro
    private const string ShaderCeu = @"
shader_type canvas_item;
uniform vec2 tela = vec2(1280.0, 720.0);
const int trama[16] = int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
float sorte(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
    vec2 px = floor(UV * tela / 2.0);
    vec2 uv = px * 2.0 / tela;
    float ponto = (float(trama[int(mod(px.x, 4.0)) + 4 * int(mod(px.y, 4.0))]) + 0.5) / 16.0;
    float y = floor(uv.y * 26.0 + ponto) / 26.0;
    float lado = floor(smoothstep(0.12, 0.78, uv.x) * 18.0 + ponto) / 18.0;
    vec3 alto = mix(vec3(0.17, 0.11, 0.22), vec3(0.035, 0.05, 0.12), lado);
    vec3 meio = mix(vec3(0.52, 0.24, 0.29), vec3(0.09, 0.14, 0.27), lado);
    vec3 baixo = mix(vec3(0.98, 0.60, 0.33), vec3(0.22, 0.30, 0.47), lado);
    vec3 cor = y < 0.45 ? mix(alto, meio, y / 0.45) : mix(meio, baixo, clamp((y - 0.45) / 0.32, 0.0, 1.0));
    float s = sorte(px);
    if (s > 0.9975 && uv.y < 0.6) {
        float brilho = (0.35 + 0.35 * sin(TIME * (0.6 + 2.0 * fract(s * 7919.0)) + s * 9000.0)) * smoothstep(0.62, 0.1, uv.y) * (0.25 + 0.75 * lado);
        cor += vec3(0.8, 0.88, 1.0) * brilho;
    }
    COLOR = vec4(cor, 1.0);
}";
}
