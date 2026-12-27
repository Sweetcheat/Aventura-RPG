using System;
using System.Linq;
using Godot;
using Motor;

/* Janela sobre o jogo (inventário, personagem, diário, loja e os menus): escurece
   o mundo e centraliza um painel de madeira com título, conteúdo e rodapé. Com
   uma janela aberta, o jogo pausa (Jogo).
   Aberta, uma janela não muda de tamanho: se o que ela mostra depende do que se escolhe, tem
   altura fixa (CriaJanela com altura, ou FixaAltura ao abrir) e o texto vai numa CriaLeitura,
   que rola. O resto, botões inclusive, fica fora dela, parado. */
public abstract partial class PainelJanela : Control
{
    protected Label Cabeca { get; private set; }
    private Label _pe;
    private Func<string> _rodape;
    private Control _caixa;
    // O texto que rola (roda, Page Up e Page Down), se a janela tem um
    protected ScrollContainer Leitura { get; private set; }

    // Relê o estado do Motor (chamado ao abrir e a cada mudança). A partida é
    // nula nos menus abertos pela tela de título
    public abstract void Atualizar(Partida partida);

    // Esc dentro da janela: verdadeiro se ela cancelou algo seu e continua aberta
    public virtual bool Cancela() => false;

    public void Mostra(Partida partida)
    {
        Visible = true;
        _pe.Text = _rodape(); // as teclas podem ter mudado
        Atualizar(partida);
    }

    // Textos na janela (usado apenas pela validação automática em modo headless)
    public string Textos
    {
        get
        {
            string Junta(Node no) => ((no as Label)?.Text ?? (no as Button)?.Text ?? "") + "\n" + string.Concat(no.GetChildren().Select(Junta));
            return Junta(this);
        }
    }

    // Monta a janela e devolve a coluna onde entra o conteúdo. Sem altura, ela tem a do conteúdo
    protected VBoxContainer CriaJanela(string titulo, Func<string> rodape, float largura, float altura = 0)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var escurece = new ColorRect { Color = new Color(0f, 0f, 0f, 0.6f) };
        escurece.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(escurece);

        var centro = new CenterContainer();
        centro.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centro);

        var caixa = new PanelContainer { CustomMinimumSize = new Vector2(largura, 0) };
        caixa.AddThemeStyleboxOverride("panel", Estilo.Painel(0.97f, 16));
        _caixa = caixa;
        if (altura > 0)
        {
            // Um Control não cresce com o que tem dentro, como um PanelContainer
            _caixa = new Control { CustomMinimumSize = new Vector2(largura, altura) };
            _caixa.AddChild(caixa);
            caixa.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        centro.AddChild(_caixa);

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 12);
        caixa.AddChild(coluna);

        Cabeca = Estilo.Rotulo(titulo, Estilo.Latao, Estilo.Titulo);
        Cabeca.HorizontalAlignment = HorizontalAlignment.Center;
        coluna.AddChild(Cabeca);

        var conteudo = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        conteudo.AddThemeConstantOverride("separation", 8);
        coluna.AddChild(conteudo);

        _rodape = rodape;
        _pe = Estilo.Rotulo("", Estilo.TextoSuave);
        _pe.HorizontalAlignment = HorizontalAlignment.Right;
        if (altura > 0)
            _pe.AutowrapMode = TextServer.AutowrapMode.Word; // teclas de nome comprido não alargam a janela
        coluna.AddChild(_pe);
        return conteudo;
    }

    // Outra altura, para uma janela que a tem fixa: só ao abrir
    protected void FixaAltura(float altura) => _caixa.CustomMinimumSize = new Vector2(_caixa.CustomMinimumSize.X, altura);

    // Uma coluna de texto que rola, no espaço que sobrar em pai
    protected VBoxContainer CriaLeitura(Container pai, int separacao)
    {
        // O espaço da barra é reservado: a largura do texto não muda quando ela aparece
        Leitura = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        pai.AddChild(Leitura);
        var folga = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        folga.AddThemeConstantOverride("margin_right", 6);
        Leitura.AddChild(folga);
        var texto = new VBoxContainer();
        texto.AddThemeConstantOverride("separation", separacao);
        folga.AddChild(texto);
        return texto;
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (Leitura == null || !IsVisibleInTree() || !evento.IsPressed() || !evento.IsAction("ui_page_down") && !evento.IsAction("ui_page_up"))
            return;
        if (Controles.Acoes.Any(a => evento.IsAction(a.Id))) // a tecla que o jogador deu a uma ação continua dela
            return;
        Leitura.ScrollVertical += (int)Leitura.Size.Y / 2 * (evento.IsAction("ui_page_down") ? 1 : -1);
        GetViewport().SetInputAsHandled();
    }

    protected static void Esvazia(Node pai)
    {
        foreach (var filho in pai.GetChildren())
        {
            pai.RemoveChild(filho);
            filho.QueueFree();
        }
    }
}
