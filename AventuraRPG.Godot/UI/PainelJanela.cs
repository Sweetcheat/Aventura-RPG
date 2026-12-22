using System;
using System.Linq;
using Godot;
using Motor;

/* Janela sobre o jogo (inventário, personagem, diário, loja e os menus): escurece
   o mundo e centraliza um painel de madeira com título, conteúdo e rodapé. Com
   uma janela aberta, o jogo pausa (Jogo). */
public abstract partial class PainelJanela : Control
{
    protected Label Cabeca { get; private set; }
    private Label _pe;
    private Func<string> _rodape;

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

    // Monta a janela e devolve a coluna onde entra o conteúdo
    protected VBoxContainer CriaJanela(string titulo, Func<string> rodape, float largura)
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
        centro.AddChild(caixa);

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 12);
        caixa.AddChild(coluna);

        Cabeca = Estilo.Rotulo(titulo, Estilo.Latao, Estilo.Titulo);
        Cabeca.HorizontalAlignment = HorizontalAlignment.Center;
        coluna.AddChild(Cabeca);

        var conteudo = new VBoxContainer();
        conteudo.AddThemeConstantOverride("separation", 8);
        coluna.AddChild(conteudo);

        _rodape = rodape;
        _pe = Estilo.Rotulo("", Estilo.TextoSuave);
        _pe.HorizontalAlignment = HorizontalAlignment.Right;
        coluna.AddChild(_pe);
        return conteudo;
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
