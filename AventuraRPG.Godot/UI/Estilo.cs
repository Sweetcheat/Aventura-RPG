using Godot;

/* Identidade visual da interface: madeira escura, moldura de latão e texto
   cor de pergaminho, as mesmas cores em todos os painéis.
   A fonte pixel (Adventurer, de Brian J Smith, CC BY 3.0) vem do pack do
   Mixel, que não é versionado (ver ASSETS.md); sem ele, a fonte padrão. */
public static class Estilo
{
    public static readonly Color Madeira = new Color("2a1c15");
    public static readonly Color Latao = new Color("c9a14e");
    public static readonly Color LataoEscuro = new Color("6e5427");
    public static readonly Color Pergaminho = new Color("f1e4c6");
    public static readonly Color TextoSuave = new Color("b9a88a");
    public static readonly Color Vida = new Color("c8413a");
    public static readonly Color VidaFundo = new Color("3d1714");
    public static readonly Color Dano = new Color("ff4f3a");
    public static readonly Color Cura = new Color("7fd36a");

    private const string CaminhoFonte =
        "res://assets/packs/Godot 4.2.2 Ready Top-Down RPG 32x32 by Mixel v1.7" +
        "/Top-Down RPG 32x32 by Mixel v1.7/Font - Adventurer by Brian J Smith/Adventurer.ttf";

    private static Font _fonte;
    private static bool _fonteCarregada;

    // A fonte pixel sem suavização (nítida em qualquer zoom inteiro), ou nulo
    public static Font Fonte
    {
        get
        {
            if (!_fonteCarregada)
            {
                _fonteCarregada = true;
                if (ResourceLoader.Exists(CaminhoFonte))
                {
                    var fonte = (FontFile)GD.Load<FontFile>(CaminhoFonte).Duplicate();
                    fonte.Antialiasing = TextServer.FontAntialiasing.None;
                    fonte.Hinting = TextServer.Hinting.None;
                    fonte.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
                    _fonte = fonte;
                }
            }

            return _fonte;
        }
    }

    // Painel de madeira com moldura de latão
    public static StyleBoxFlat Painel(float opacidade = 0.92f, int margem = 10)
    {
        var caixa = new StyleBoxFlat
        {
            BgColor = new Color(Madeira, opacidade),
            BorderColor = Latao,
            ShadowColor = new Color(0f, 0f, 0f, 0.35f),
            ShadowSize = 4,
        };
        caixa.SetBorderWidthAll(2);
        caixa.SetCornerRadiusAll(3);
        caixa.SetContentMarginAll(margem);
        return caixa;
    }

    // Tema da interface: aplicado ao Control raiz, vale para todos os painéis
    public static Theme CriaTema()
    {
        var tema = new Theme { DefaultFontSize = 18 };
        if (Fonte != null)
            tema.DefaultFont = Fonte;

        tema.SetStylebox("panel", "PanelContainer", Painel());
        tema.SetColor("font_color", "Label", Pergaminho);
        tema.SetColor("default_color", "RichTextLabel", Pergaminho);
        tema.SetColor("font_shadow_color", "Label", new Color(0f, 0f, 0f, 0.6f));
        tema.SetConstant("shadow_offset_x", "Label", 1);
        tema.SetConstant("shadow_offset_y", "Label", 1);
        return tema;
    }

    // Texto no mundo (nome de inimigo, número de dano), centrado em x = 0:
    // fonte com escala 1/zoom, que a câmera devolve ao mesmo tamanho na tela
    // (nítido, sem ampliar a fonte)
    public static Label RotuloMundo(string texto, Color cor, float zoom, int tamanho = 16)
    {
        const float largura = 160f;
        var rotulo = new Label
        {
            Text = texto,
            HorizontalAlignment = HorizontalAlignment.Center,
            Size = new Vector2(largura, 0f),
            Scale = Vector2.One / zoom,
            Position = new Vector2(-largura / 2f / zoom, 0f),
        };
        if (Fonte != null)
            rotulo.AddThemeFontOverride("font", Fonte);
        rotulo.AddThemeFontSizeOverride("font_size", tamanho);
        rotulo.AddThemeColorOverride("font_color", cor);
        rotulo.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        rotulo.AddThemeConstantOverride("outline_size", tamanho > 16 ? 6 : 2);
        return rotulo;
    }
}
