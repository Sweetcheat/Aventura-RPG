using Godot;

/* Identidade visual da interface: madeira escura, moldura de latão e texto
   cor de pergaminho, as mesmas cores em todos os painéis.
   A fonte (Aventura) é original do projeto: um alfabeto pixel de 16 px
   (ferramentas/fonte). Use 16 ou múltiplos: fora disso os traços ficam
   irregulares. */
public static class Estilo
{
    public static readonly Color Madeira = new Color("2a1c15");
    public static readonly Color Latao = new Color("c9a14e");
    public static readonly Color LataoEscuro = new Color("6e5427");
    public static readonly Color Pergaminho = new Color("f1e4c6");
    public static readonly Color TextoSuave = new Color("b9a88a");
    public static readonly Color Vida = new Color("c8413a");
    public static readonly Color VidaFundo = new Color("3d1714");
    public static readonly Color Mana = new Color("8a56e8");
    public static readonly Color ManaFundo = new Color("2a1c4a");
    public static readonly Color ManaClara = new Color("c9a8ff");
    public static readonly Color Dano = new Color("ff4f3a");
    public static readonly Color Cura = new Color("7fd36a");

    public const int Titulo = 32;

    private static Font _fonte;

    // A fonte pixel, sem suavização (nítida em qualquer escala inteira)
    public static Font Fonte
    {
        get
        {
            if (_fonte == null)
            {
                var fonte = (FontFile)Recursos.Carrega<FontFile>("res://assets/fonte/Aventura.ttf").Duplicate();
                fonte.Antialiasing = TextServer.FontAntialiasing.None;
                fonte.Hinting = TextServer.Hinting.None;
                fonte.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
                _fonte = fonte;
            }

            return _fonte;
        }
    }

    // Quadro de uma folha de ícones quadrados (assets/arte), ampliado em
    // escala inteira
    public static TextureRect Icone(string folha, int lado, int quadro, int escala)
    {
        return new TextureRect
        {
            Texture = Recorte(folha, lado, quadro),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new Vector2(lado, lado) * escala,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    public static AtlasTexture Recorte(string folha, int lado, int quadro) => new()
    {
        Atlas = Recursos.Carrega<Texture2D>($"res://assets/arte/{folha}.png"),
        Region = new Rect2(quadro * lado, 0, lado, lado),
    };

    // Ícone de um item do Motor: a folha segue a ordem dos IDs, a partir de 1
    public static TextureRect IconeItem(int itemId, int escala) => Icone("itens", 24, itemId - 1, escala);

    public static Label Rotulo(string texto, Color cor, int tamanho = 16)
    {
        var rotulo = new Label { Text = texto };
        rotulo.AddThemeFontSizeOverride("font_size", tamanho);
        rotulo.AddThemeColorOverride("font_color", cor);
        return rotulo;
    }

    // Texto da interface direto sobre o mundo: contorno escuro, para ler
    // sobre qualquer fundo
    public static Label RotuloSolto(string texto, Color cor)
    {
        var rotulo = Rotulo(texto, cor);
        rotulo.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        rotulo.AddThemeConstantOverride("outline_size", 4);
        var faixa = new StyleBoxFlat { BgColor = new Color("1a1010b0") };
        faixa.SetCornerRadiusAll(2);
        faixa.ContentMarginLeft = faixa.ContentMarginRight = 6;
        rotulo.AddThemeStyleboxOverride("normal", faixa);
        return rotulo;
    }

    // Espaço de item: fundo escuro rebaixado, com a borda dada
    public static StyleBoxFlat Espaco(Color borda)
    {
        var caixa = new StyleBoxFlat { BgColor = new Color("1a110d"), BorderColor = borda };
        caixa.SetBorderWidthAll(2);
        caixa.SetCornerRadiusAll(2);
        caixa.SetContentMarginAll(4);
        return caixa;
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
        var tema = new Theme { DefaultFontSize = 16, DefaultFont = Fonte };

        tema.SetStylebox("panel", "PanelContainer", Painel());
        tema.SetColor("font_color", "Label", Pergaminho);
        tema.SetColor("default_color", "RichTextLabel", Pergaminho);
        tema.SetColor("font_shadow_color", "Label", new Color(0f, 0f, 0f, 0.6f));
        tema.SetConstant("shadow_offset_x", "Label", 1);
        tema.SetConstant("shadow_offset_y", "Label", 1);

        // Botões: latão apagado; claro quando em foco (mouse ou setas)
        foreach (var (estado, borda) in new[] { ("normal", LataoEscuro), ("hover", Latao), ("pressed", Pergaminho), ("disabled", new Color(LataoEscuro, 0.45f)), ("focus", Pergaminho) })
        {
            var caixa = Espaco(borda);
            caixa.DrawCenter = estado != "focus"; // desenhado por cima dos outros
            caixa.ContentMarginLeft = caixa.ContentMarginRight = 10;
            tema.SetStylebox(estado, "Button", caixa);
        }
        foreach (string estado in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" })
            tema.SetColor(estado, "Button", Pergaminho);
        tema.SetColor("font_disabled_color", "Button", new Color(TextoSuave, 0.6f));

        // Botão ligado (aba aberta): fundo de latão apagado
        var ligado = (StyleBoxFlat)tema.GetStylebox("normal", "Button").Duplicate();
        ligado.BgColor = LataoEscuro;
        ligado.BorderColor = Latao;
        tema.SetTypeVariation("Aba", "Button");
        foreach (string estado in new[] { "pressed", "hover_pressed" })
            tema.SetStylebox(estado, "Aba", ligado);

        // Itens de menu: só o texto; em foco, uma faixa escura entre dois
        // filetes de latão
        tema.SetTypeVariation("ItemMenu", "Button");
        foreach (string estado in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var caixa = new StyleBoxFlat { BgColor = new Color("1a1010c0"), BorderColor = Latao, DrawCenter = estado == "focus" };
            caixa.BorderWidthTop = caixa.BorderWidthBottom = estado == "focus" ? 2 : 0;
            caixa.SetContentMarginAll(8);
            tema.SetStylebox(estado, "ItemMenu", caixa);
        }
        tema.SetColor("font_outline_color", "ItemMenu", new Color("1a1010"));
        tema.SetConstant("outline_size", "ItemMenu", 6);
        tema.SetColor("font_focus_color", "ItemMenu", new Color("ffd98a"));

        // Campo de texto: como um espaço de item, claro enquanto se escreve
        foreach (var (estado, borda) in new[] { ("normal", LataoEscuro), ("focus", Pergaminho), ("read_only", LataoEscuro) })
        {
            var caixa = Espaco(borda);
            caixa.ContentMarginLeft = caixa.ContentMarginRight = 10;
            tema.SetStylebox(estado, "LineEdit", caixa);
        }
        tema.SetColor("font_color", "LineEdit", Pergaminho);
        tema.SetColor("caret_color", "LineEdit", Latao);
        tema.SetColor("selection_color", "LineEdit", LataoEscuro);
        tema.SetConstant("caret_width", "LineEdit", 2);

        // Controle deslizante: trilho rebaixado, parte cheia e puxador de latão
        var trilho = Espaco(LataoEscuro);
        trilho.SetContentMarginAll(5);
        tema.SetStylebox("slider", "HSlider", trilho);
        foreach (var (estado, cor) in new[] { ("grabber_area", LataoEscuro), ("grabber_area_highlight", Latao) })
        {
            var cheio = Espaco(cor);
            cheio.BgColor = cor;
            tema.SetStylebox(estado, "HSlider", cheio);
        }
        tema.SetIcon("grabber", "HSlider", Puxador(Latao));
        tema.SetIcon("grabber_highlight", "HSlider", Puxador(Pergaminho));
        tema.SetIcon("grabber_disabled", "HSlider", Puxador(LataoEscuro));
        return tema;
    }

    private static ImageTexture Puxador(Color cor)
    {
        var imagem = Image.CreateEmpty(12, 22, false, Image.Format.Rgba8);
        imagem.Fill(new Color("1a110d"));
        imagem.FillRect(new Rect2I(2, 2, 8, 18), cor);
        return ImageTexture.CreateFromImage(imagem);
    }

    // O controle ganha o foco quando o mouse passa por ele. Só com o mouse em
    // movimento: parado, ele não rouba o foco do teclado; nem de quem está escrevendo
    public static T FocoComMouse<T>(T controle) where T : Control
    {
        controle.GuiInput += evento =>
        {
            if (evento is InputEventMouseMotion { Relative: var passo } && passo != Vector2.Zero && controle.FocusMode != Control.FocusModeEnum.None && !controle.HasFocus()
                && controle.GetViewport().GuiGetFocusOwner() is not LineEdit)
            {
                // Uma linha meio à vista não puxa a lista: nada anda debaixo do mouse
                Node pai = controle.GetParent();
                while (pai is Control and not ScrollContainer)
                    pai = pai.GetParent();
                var rolagem = pai as ScrollContainer;
                bool segue = rolagem?.FollowFocus == true;
                if (segue)
                    rolagem.FollowFocus = false;
                controle.GrabFocus();
                if (segue)
                    rolagem.FollowFocus = true;
            }
        };
        return controle;
    }

    // Um item de menu (título e pausa)
    public static Button ItemMenu(string texto, System.Action aoEscolher)
    {
        var item = FocoComMouse(new Button { Text = texto, ThemeTypeVariation = "ItemMenu" });
        item.AddThemeFontSizeOverride("font_size", 32);
        item.FocusEntered += () => Som.Toca(item, "toque", -16f, 0.05f);
        item.Pressed += () => aoEscolher();
        return item;
    }

    // Apagado, um item não recebe foco
    public static void Habilita(Button botao, bool sim)
    {
        botao.Disabled = !sim;
        botao.FocusMode = sim ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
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
        rotulo.AddThemeFontOverride("font", Fonte);
        rotulo.AddThemeFontSizeOverride("font_size", tamanho);
        rotulo.AddThemeColorOverride("font_color", cor);
        rotulo.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        rotulo.AddThemeConstantOverride("outline_size", tamanho > 16 ? 6 : 4);
        return rotulo;
    }
}
