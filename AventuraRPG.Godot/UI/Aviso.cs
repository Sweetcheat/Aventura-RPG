using Godot;

/* Aviso curto no alto da tela, acima de qualquer janela: o resultado de salvar,
   carregar ou ligar a música. Some sozinho. */
public partial class Aviso : PanelContainer
{
    private Label _texto;
    private Tween _some;

    // Texto na tela (usado apenas pela validação automática em modo headless)
    public string Texto => _texto.Text;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = OffsetBottom = 16;
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        _texto = Estilo.Rotulo("", Estilo.Pergaminho);
        AddChild(_texto);
    }

    public void Mostra(string texto, bool falha)
    {
        _texto.Text = texto;
        _texto.AddThemeColorOverride("font_color", falha ? Estilo.Dano : Estilo.Cura);
        OffsetLeft = OffsetRight = 0; // encolhe até o texto, para os dois lados
        _some?.Kill();
        Modulate = Colors.White;
        _some = CreateTween();
        _some.TweenProperty(this, "modulate:a", 0f, 0.5).SetDelay(falha ? 4.0 : 2.0);
    }
}
