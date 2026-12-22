using System.Linq;
using Godot;
using Motor;

/* Cinta: a arma em uso (e, menor, a do outro conjunto) e as poções, no canto inferior direito, cada uma com a
   tecla que a usa (trocar a arma, beber). Só exibe o estado do Motor. */
public partial class CintaItens : HBoxContainer
{
    private Control _iconeArma;
    private PanelContainer _reserva;  // o conjunto que a tecla de trocar traria
    private TextureRect _iconeReserva;
    private Label _conjunto;
    private TextureRect _iconeEsquiva;
    private PanelContainer _espacoArma;
    private ColorRect _recarga;
    private ColorRect _recargaEsquiva;
    private Label _teclaArma;
    private Label _teclaEsquiva;
    private Label _teclaPocao;
    private Label _nomeArma;
    private Label _pocoes;
    private PanelContainer _espacoPocao;

    // Textos na tela (usados apenas pela validação automática em modo headless)
    public string TextoArma => _nomeArma?.Text ?? "";
    public string TextoPocoes => _pocoes?.Text ?? "";
    public string TextoTeclas => _teclaArma.Text + " " + _teclaPocao.Text;
    public float RecargaEsquiva => 1f - _recargaEsquiva.AnchorTop;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
        Alignment = AlignmentMode.End;
        MouseFilter = MouseFilterEnum.Ignore;

        _nomeArma = Estilo.RotuloSolto("", Estilo.Pergaminho);
        _nomeArma.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        AddChild(_nomeArma);
        _reserva = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd, MouseFilter = MouseFilterEnum.Ignore };
        _reserva.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.LataoEscuro));
        _reserva.AddChild(_iconeReserva = Estilo.IconeItem(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1));
        _iconeReserva.Modulate = new Color(1f, 1f, 1f, 0.6f);
        AddChild(_reserva);
        _espacoArma = CriaEspaco(out _teclaArma);
        _conjunto = Canto(_espacoArma, "", Estilo.TextoSuave, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        _recarga = CriaRecarga(_espacoArma);
        var espacoEsquiva = CriaEspaco(out _teclaEsquiva);
        _recargaEsquiva = CriaRecarga(espacoEsquiva);
        PoeAoFundo(espacoEsquiva, _iconeEsquiva = Estilo.Icone("heroi_rolando", 24, 0, 2));
        _espacoPocao = CriaEspaco(out _teclaPocao);
        PoeAoFundo(_espacoPocao, Estilo.IconeItem(Mundo.ITEM_ID_POCAO_DE_CURA, 2));
        _pocoes = Canto(_espacoPocao, "0", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
    }

    // O ícone fica sob a tecla, o número e a sombra da recarga
    private static void PoeAoFundo(PanelContainer espaco, Control icone)
    {
        espaco.AddChild(icone);
        espaco.MoveChild(icone, 0);
    }

    // A recuperação (do golpe, da esquiva): uma sombra que desce sobre o ícone
    private static ColorRect CriaRecarga(PanelContainer espaco)
    {
        var area = new Control { MouseFilter = MouseFilterEnum.Ignore };
        espaco.AddChild(area);
        var recarga = new ColorRect { Color = new Color(0.05f, 0.03f, 0.02f, 0.6f), AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f, MouseFilter = MouseFilterEnum.Ignore };
        area.AddChild(recarga);
        return recarga;
    }

    private PanelContainer CriaEspaco(out Label tecla)
    {
        var espaco = new PanelContainer { CustomMinimumSize = new Vector2(60, 60), MouseFilter = MouseFilterEnum.Ignore };
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.Latao));
        AddChild(espaco);
        tecla = Canto(espaco, "", Estilo.Latao, HorizontalAlignment.Left, SizeFlags.ShrinkBegin);
        return espaco;
    }

    private static Label Canto(PanelContainer espaco, string texto, Color cor, HorizontalAlignment lado, SizeFlags altura)
    {
        var rotulo = Estilo.Rotulo(texto, cor);
        rotulo.HorizontalAlignment = lado;
        rotulo.SizeFlagsVertical = altura;
        espaco.AddChild(rotulo);
        return rotulo;
    }

    // Quanto falta para o próximo golpe (1 = acabou de golpear, 0 = pronto)
    public void MostraRecarga(float fracao) => _recarga.AnchorTop = 1f - Mathf.Clamp(fracao, 0f, 1f);

    public void MostraEsquiva(float fracao) => _recargaEsquiva.AnchorTop = 1f - Mathf.Clamp(fracao, 0f, 1f);

    public void Atualizar(Partida partida)
    {
        _teclaEsquiva.Text = Controles.Texto("esquivar");
        _teclaArma.Text = Controles.Texto("trocar_arma");
        _teclaPocao.Text = Controles.Texto("usar_pocao");
        ((AtlasTexture)_iconeEsquiva.Texture).Atlas = Figurino.De(partida.Jogador).Rolando;
        var arma = partida.ArmaSelecionada;
        if (_nomeArma.Text != arma.Nome)
        {
            _nomeArma.Text = arma.Nome;
            _iconeArma?.QueueFree();
            _iconeArma = null;
            if (arma.ID != 0) // mãos vazias: o espaço também
                PoeAoFundo(_espacoArma, _iconeArma = Estilo.IconeItem(arma.ID, 2));
        }
        int proximo = partida.ProximoConjunto;
        _conjunto.Text = proximo != 0 ? $"{partida.Jogador.ConjuntoAtivo}" : "";
        _reserva.Visible = proximo != 0;
        if (proximo != 0)
            _iconeReserva.Texture = Estilo.Recorte("itens", 24, partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, proximo)).Detalhes.ID - 1);

        // Quantidade real de poções no inventário do Motor (0 quando não tem)
        int quantidade = partida.Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0;
        _pocoes.Text = $"{quantidade}";
        _espacoPocao.Modulate = new Color(1f, 1f, 1f, quantidade > 0 ? 1f : 0.5f);
    }
}
