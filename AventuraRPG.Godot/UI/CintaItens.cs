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
    private TextureRect _iconePocao;
    private PanelContainer _espacoPocao;
    private ColorRect _recargaPocao;
    private Label _segundosPocao;

    // Os atalhos de habilidade da arma em uso e, por cima, o fôlego que elas gastam
    private class Atalho
    {
        public PanelContainer Espaco;
        public TextureRect Icone;
        public ColorRect Recarga;
        public Label Tecla, Segundos;
    }
    private VBoxContainer _habilidades;
    private readonly Atalho[] _atalhos = new Atalho[Jogador.AtalhosPorArma];
    private readonly ColorRect[] _folego = new ColorRect[Partida.FolegoMaximo];

    // Textos na tela (usados apenas pela validação automática em modo headless)
    public string TextoArma => _nomeArma?.Text ?? "";
    public string TextoPocoes => _pocoes?.Text ?? "";
    public string TextoRecargaPocao => _segundosPocao.Text;
    public string TextoTeclas => _teclaArma.Text + " " + _teclaPocao.Text;
    public bool MostrandoHabilidades => _habilidades.Visible;
    public string TextoHabilidades => string.Join(" ", _atalhos.Select(a => $"{a.Tecla.Text}:{(a.Icone.Visible ? a.Espaco.Modulate.A < 1f ? "apagada" : "pronta" : "vazia")}{a.Segundos.Text}"));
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
        CriaHabilidades();
        var espacoEsquiva = CriaEspaco(out _teclaEsquiva);
        _recargaEsquiva = CriaRecarga(espacoEsquiva);
        PoeAoFundo(espacoEsquiva, _iconeEsquiva = Estilo.Icone("heroi_rolando", 24, 0, 2));
        _espacoPocao = CriaEspaco(out _teclaPocao);
        _recargaPocao = CriaRecarga(_espacoPocao);
        PoeAoFundo(_espacoPocao, _iconePocao = Estilo.IconeItem(Mundo.ITEM_ID_POCAO_DE_CURA, 2));
        _pocoes = Canto(_espacoPocao, "0", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        _segundosPocao = Canto(_espacoPocao, "", Estilo.Pergaminho, HorizontalAlignment.Center, SizeFlags.ShrinkCenter);
        _segundosPocao.AddThemeFontSizeOverride("font_size", 32); // lê-se no meio da luta
        _segundosPocao.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        _segundosPocao.AddThemeConstantOverride("outline_size", 8);
        _espacoPocao.MoveChild(_teclaPocao, -1); // a sombra não apaga a tecla
    }

    private void CriaHabilidades()
    {
        AddChild(_habilidades = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkEnd, Visible = false });
        _habilidades.AddThemeConstantOverride("separation", 4);
        var folego = new HBoxContainer();
        folego.AddThemeConstantOverride("separation", 3);
        _habilidades.AddChild(folego);
        for (int i = 0; i < _folego.Length; i++)
        {
            var carga = new ColorRect { Color = new Color(Estilo.Madeira, 0.9f), CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            folego.AddChild(carga);
            carga.AddChild(_folego[i] = new ColorRect { AnchorBottom = 1f });
        }
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 8);
        _habilidades.AddChild(linha);
        for (int i = 0; i < _atalhos.Length; i++)
        {
            var atalho = _atalhos[i] = new Atalho();
            atalho.Espaco = CriaEspaco(out atalho.Tecla, linha);
            atalho.Recarga = CriaRecarga(atalho.Espaco);
            PoeAoFundo(atalho.Espaco, atalho.Icone = Estilo.Icone("habilidades", 24, 0, 2));
            atalho.Segundos = Canto(atalho.Espaco, "", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        }
    }

    // A cada passo: o que mudou desde o último é só a sombra, os segundos e o fôlego
    public void MostraHabilidades(Partida partida)
    {
        for (int i = 0; i < _atalhos.Length; i++)
        {
            if (partida.NoAtalho(i) is not { } h)
                continue;
            double falta = partida.Recarga(h);
            _atalhos[i].Recarga.AnchorTop = 1f - (float)(falta / h.Recarga);
            string segundos = falta > 0 ? $"{Mathf.CeilToInt((float)falta)}" : "";
            if (_atalhos[i].Segundos.Text != segundos)
                _atalhos[i].Segundos.Text = segundos;
            _atalhos[i].Espaco.Modulate = new Color(1f, 1f, 1f, partida.Folego < h.Custo ? 0.5f : 1f);
        }
        for (int i = 0; i < _folego.Length; i++)
        {
            float cheio = Mathf.Clamp((float)partida.Folego - i, 0f, 1f);
            _folego[i].AnchorRight = cheio;
            _folego[i].Color = cheio >= 1f ? Estilo.Cura : Estilo.LataoEscuro; // só a carga inteira serve
        }
    }

    // A cada passo: quanto falta para poder beber outra, de qualquer tipo
    public void MostraPocao(Partida partida)
    {
        double falta = partida.RecargaDaPocao;
        _recargaPocao.AnchorTop = falta > 0 ? 1f - (float)(falta / partida.EsperaDaPocao) : 1f;
        string segundos = falta > 0 ? $"{Mathf.CeilToInt((float)falta)}" : "";
        if (_segundosPocao.Text != segundos)
            _segundosPocao.Text = segundos;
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

    private PanelContainer CriaEspaco(out Label tecla, Control onde = null)
    {
        var espaco = new PanelContainer { CustomMinimumSize = new Vector2(60, 60), MouseFilter = MouseFilterEnum.Ignore };
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.Latao));
        espaco.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        (onde ?? this).AddChild(espaco);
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
        // Quem nunca aprendeu uma habilidade não vê espaços para elas
        _habilidades.Visible = partida.Jogador.Habilidades.Count > 0;
        for (int i = 0; i < _atalhos.Length; i++)
        {
            var h = partida.NoAtalho(i);
            var atalho = _atalhos[i];
            atalho.Tecla.Text = Controles.Texto($"habilidade_{i + 1}");
            atalho.Icone.Visible = h != null;
            if (h != null)
                ((AtlasTexture)atalho.Icone.Texture).Region = new Rect2((h.ID - 1) * 24, 0, 24, 24);
            else
            {
                atalho.Recarga.AnchorTop = 1f;
                atalho.Segundos.Text = "";
                atalho.Espaco.Modulate = new Color(1f, 1f, 1f, 0.5f);
            }
        }
        MostraHabilidades(partida);
        int proximo = partida.ProximoConjunto;
        _conjunto.Text = proximo != 0 ? $"{partida.Jogador.ConjuntoAtivo}" : "";
        _reserva.Visible = proximo != 0;
        if (proximo != 0)
            _iconeReserva.Texture = Estilo.Recorte("itens", 24, partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, proximo)).Detalhes.ID - 1);

        // A que a tecla beberia agora, e quantas há dela
        var pocao = partida.PocaoIndicada;
        int quantidade = partida.Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes == pocao)?.Quantidade ?? 0;
        _iconePocao.Texture = Estilo.Recorte("itens", 24, (pocao?.ID ?? Mundo.ITEM_ID_POCAO_DE_CURA) - 1);
        _pocoes.Text = $"{quantidade}";
        _espacoPocao.Modulate = new Color(1f, 1f, 1f, quantidade > 0 ? 1f : 0.5f);
        MostraPocao(partida);
    }
}
