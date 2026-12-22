using System.Linq;
using Godot;
using Motor;

/* Cinta: a arma em uso e as poções, no canto inferior direito, cada uma com a
   tecla que a usa (F troca a arma, R bebe). Só exibe o estado do Motor. */
public partial class CintaItens : HBoxContainer
{
    private Control _iconeArma;
    private PanelContainer _espacoArma;
    private Label _nomeArma;
    private Label _pocoes;
    private PanelContainer _espacoPocao;

    // Textos na tela (usados apenas pela validação automática em modo headless)
    public string TextoArma => _nomeArma?.Text ?? "";
    public string TextoPocoes => _pocoes?.Text ?? "";

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
        Alignment = AlignmentMode.End;
        MouseFilter = MouseFilterEnum.Ignore;

        _nomeArma = Estilo.RotuloSolto("", Estilo.Pergaminho);
        _nomeArma.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        AddChild(_nomeArma);
        _espacoArma = CriaEspaco("F");
        _espacoPocao = CriaEspaco("R");
        _espacoPocao.AddChild(Estilo.IconeItem(Mundo.ITEM_ID_POCAO_DE_CURA, 2));
        _pocoes = Canto(_espacoPocao, "0", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
    }

    private PanelContainer CriaEspaco(string tecla)
    {
        var espaco = new PanelContainer { CustomMinimumSize = new Vector2(60, 60), MouseFilter = MouseFilterEnum.Ignore };
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.Latao));
        AddChild(espaco);
        Canto(espaco, tecla, Estilo.Latao, HorizontalAlignment.Left, SizeFlags.ShrinkBegin);
        return espaco;
    }

    private static Label Canto(PanelContainer espaco, string texto, Color cor, HorizontalAlignment lado, SizeFlags altura)
    {
        var rotulo = Estilo.Rotulo(texto, cor);
        rotulo.HorizontalAlignment = lado;
        rotulo.SizeFlagsVertical = altura;
        rotulo.ZIndex = 1; // sobre o ícone
        espaco.AddChild(rotulo);
        return rotulo;
    }

    public void Atualizar(Partida partida)
    {
        var arma = partida.ArmaSelecionada;
        if (_nomeArma.Text != (arma?.Nome ?? "-"))
        {
            _nomeArma.Text = arma?.Nome ?? "-";
            _iconeArma?.QueueFree();
            _iconeArma = null;
            if (arma != null)
                _espacoArma.AddChild(_iconeArma = Estilo.IconeItem(arma.ID, 2));
        }

        // Quantidade real de poções no inventário do Motor (0 quando não tem)
        int quantidade = partida.Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0;
        _pocoes.Text = $"{quantidade}";
        _espacoPocao.Modulate = new Color(1f, 1f, 1f, quantidade > 0 ? 1f : 0.5f);
    }
}
