using System.Linq;
using Godot;
using Motor;

/* Janela sobre o jogo (inventário, personagem, diário, loja): escurece o mundo
   e centraliza um painel de madeira com título, conteúdo e rodapé. Com uma
   janela aberta, o jogo pausa (Jogo). */
public abstract partial class PainelJanela : Control
{
    // Relê o estado do Motor (chamado ao abrir e a cada mudança)
    public abstract void Atualizar(Partida partida);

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
    protected VBoxContainer CriaJanela(string titulo, string rodape, float largura)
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

        var cabeca = Estilo.Rotulo(titulo, Estilo.Latao, Estilo.Titulo);
        cabeca.HorizontalAlignment = HorizontalAlignment.Center;
        coluna.AddChild(cabeca);

        var conteudo = new VBoxContainer();
        conteudo.AddThemeConstantOverride("separation", 8);
        coluna.AddChild(conteudo);

        var pe = Estilo.Rotulo(rodape, Estilo.TextoSuave);
        pe.HorizontalAlignment = HorizontalAlignment.Right;
        coluna.AddChild(pe);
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
