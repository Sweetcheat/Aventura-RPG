using Godot;

/* Dica de interação ("E  Ir para Praça"): desenhada na interface, em pixels
   da tela (nítida em qualquer zoom), logo acima da cabeça do personagem. */
public partial class DicaInteracao : PanelContainer
{
    private Label _tecla;
    private Label _texto;

    // Texto na tela (usado apenas pela validação automática em modo headless)
    public string Texto => _tecla.Text + "  " + _texto.Text;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Estilo.Painel(0.88f, 6));

        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 8);
        AddChild(linha);

        // A tecla, como uma pequena peça de latão
        var tecla = new PanelContainer();
        var fundoTecla = new StyleBoxFlat { BgColor = Estilo.Latao, BorderColor = Estilo.Pergaminho };
        fundoTecla.SetBorderWidthAll(1);
        fundoTecla.SetCornerRadiusAll(2);
        fundoTecla.ContentMarginLeft = 6;
        fundoTecla.ContentMarginRight = 6;
        tecla.AddThemeStyleboxOverride("panel", fundoTecla);
        _tecla = new Label();
        _tecla.AddThemeColorOverride("font_color", Estilo.Madeira);
        _tecla.AddThemeConstantOverride("shadow_offset_x", 0);
        _tecla.AddThemeConstantOverride("shadow_offset_y", 0);
        tecla.AddChild(_tecla);
        linha.AddChild(tecla);

        _texto = new Label();
        linha.AddChild(_texto);
    }

    // Mostra o texto centrado acima do personagem (pelos pés, na tela) ou, se
    // há uma fala naquele espaço, abaixo dele
    public void Mostra(string texto, Vector2 pesNaTela, bool abaixo)
    {
        _tecla.Text = Controles.Texto("interagir");
        _texto.Text = texto;
        Visible = true;
        ResetSize();
        Position = (pesNaTela + new Vector2(-Size.X / 2f, abaixo ? 22f : -Size.Y - 76f)).Round();
    }

    public void Esconde()
    {
        Visible = false;
    }
}
