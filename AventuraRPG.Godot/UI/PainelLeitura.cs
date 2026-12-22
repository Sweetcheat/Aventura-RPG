using Godot;
using Motor;

/* O que se lê ou se ouve ao examinar algo: uma folha de pergaminho com o texto
   do Motor e, na primeira vez, o que foi encontrado. */
public partial class PainelLeitura : PainelJanela
{
    private Label _texto;
    private Label _ganhos;

    public override void _Ready()
    {
        var conteudo = CriaJanela("", () => $"{Controles.Texto("interagir")} ou Esc fechar", 620);
        var folha = new PanelContainer();
        var papel = new StyleBoxFlat { BgColor = new Color("e6d5ae"), BorderColor = new Color("a98d58") };
        papel.SetBorderWidthAll(2);
        papel.SetContentMarginAll(20);
        folha.AddThemeStyleboxOverride("panel", papel);
        conteudo.AddChild(folha);
        _texto = Estilo.Rotulo("", new Color("3a2618"));
        _texto.AutowrapMode = TextServer.AutowrapMode.Word;
        _texto.CustomMinimumSize = new Vector2(540, 0);
        _texto.AddThemeConstantOverride("shadow_offset_x", 0);
        _texto.AddThemeConstantOverride("shadow_offset_y", 0);
        _texto.AddThemeConstantOverride("line_spacing", 5);
        folha.AddChild(_texto);
        _ganhos = Estilo.Rotulo("", Estilo.Cura);
        _ganhos.AutowrapMode = TextServer.AutowrapMode.Word;
        conteudo.AddChild(_ganhos);
    }

    public void Escreve(string titulo, string texto, string ganhos)
    {
        Cabeca.Text = titulo;
        _texto.Text = texto;
        _ganhos.Text = ganhos;
        _ganhos.Visible = ganhos != "";
    }

    public override void Atualizar(Partida partida) { }
}
