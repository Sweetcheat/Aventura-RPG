using System.Linq;
using Godot;
using Motor;

/* Cinta: a arma em uso (e, menores, as dos outros conjuntos prontos) e as vagas de consumível, no canto inferior direito, cada
   uma com a tecla que a usa. Só exibe o estado do Motor. */
public partial class CintaItens : HBoxContainer
{
    private Control _iconeArma;
    // Os outros conjuntos prontos, cada um com a sua tecla
    private readonly (PanelContainer Espaco, TextureRect Icone, Label Tecla)[] _reservas = new (PanelContainer, TextureRect, Label)[Conjuntos.Total];
    private Label _conjunto;
    private TextureRect _iconeEsquiva;
    private PanelContainer _espacoArma;
    private ColorRect _recarga;
    private ColorRect _recargaEsquiva;
    private Label _teclaArma;
    private Label _teclaEsquiva;
    private Label _nomeArma;

    // As vagas de consumível
    private class Vaga
    {
        public PanelContainer Espaco;
        public TextureRect Icone;
        public ColorRect Recarga;
        public Label Tecla, Quantidade, Segundos, Auto;
    }
    private readonly Vaga[] _vagas = new Vaga[Jogador.VagasDeConsumivel];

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
    private readonly Atalho _escudo = new(); // só com um no conjunto em uso

    // Textos na tela (usados apenas pela validação automática em modo headless)
    public string TextoArma => _nomeArma?.Text ?? "";
    public string TextoPocoes => _vagas[0].Quantidade.Text;
    public string TextoRecargaPocao => _vagas[0].Segundos.Text;
    public string TextoVagas => string.Join(" ", _vagas.Where(v => v.Espaco.Visible).Select(v => $"{v.Tecla.Text}:{(v.Icone.Visible ? v.Auto.Text + v.Quantidade.Text : "vazia")}{(v.Segundos.Text != "" ? $"({v.Segundos.Text})" : "")}"));
    public string TextoReservas => string.Join(" ", _reservas.Where(r => r.Espaco.Visible).Select(r => r.Tecla.Text));
    public string TextoTeclas => _teclaArma.Text + " " + _vagas[0].Tecla.Text;
    public bool MostrandoHabilidades => _habilidades.Visible && _atalhos[0].Espaco.Visible;
    public bool MostrandoFolego => _habilidades.Visible;
    public string TextoEscudo => !_escudo.Espaco.Visible ? "" : _escudo.Tecla.Text + ":" + (_escudo.Recarga.AnchorTop < 1f ? "rompida" : _escudo.Espaco.Modulate.A < 1f ? "baixo" : "erguido");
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
        for (int i = 0; i < _reservas.Length; i++)
        {
            var espaco = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd, MouseFilter = MouseFilterEnum.Ignore };
            espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.LataoEscuro));
            var coluna = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            coluna.AddThemeConstantOverride("separation", -2);
            espaco.AddChild(coluna);
            var tecla = Estilo.Rotulo("", Estilo.TextoSuave);
            tecla.HorizontalAlignment = HorizontalAlignment.Center;
            coluna.AddChild(tecla);
            var icone = Estilo.IconeItem(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1);
            icone.Modulate = new Color(1f, 1f, 1f, 0.7f);
            coluna.AddChild(icone);
            AddChild(espaco);
            _reservas[i] = (espaco, icone, tecla);
        }
        _espacoArma = CriaEspaco(out _teclaArma);
        _conjunto = Canto(_espacoArma, "", Estilo.TextoSuave, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        _recarga = CriaRecarga(_espacoArma);
        CriaHabilidades();
        var espacoEsquiva = CriaEspaco(out _teclaEsquiva);
        _recargaEsquiva = CriaRecarga(espacoEsquiva);
        PoeAoFundo(espacoEsquiva, _iconeEsquiva = Estilo.Icone("heroi_rolando", 24, 0, 2));
        for (int i = 0; i < _vagas.Length; i++)
            _vagas[i] = CriaVaga();
    }

    private Vaga CriaVaga()
    {
        var vaga = new Vaga();
        vaga.Espaco = CriaEspaco(out vaga.Tecla);
        vaga.Recarga = CriaRecarga(vaga.Espaco);
        PoeAoFundo(vaga.Espaco, vaga.Icone = Estilo.IconeItem(Mundo.ITEM_ID_POCAO_DE_CURA, 2));
        vaga.Auto = Canto(vaga.Espaco, "", Estilo.Latao, HorizontalAlignment.Left, SizeFlags.ShrinkEnd);
        vaga.Auto.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        vaga.Auto.AddThemeConstantOverride("outline_size", 6);
        vaga.Quantidade = Canto(vaga.Espaco, "0", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        vaga.Segundos = Canto(vaga.Espaco, "", Estilo.Pergaminho, HorizontalAlignment.Center, SizeFlags.ShrinkCenter);
        vaga.Segundos.AddThemeFontSizeOverride("font_size", 32); // lê-se no meio da luta
        vaga.Segundos.AddThemeColorOverride("font_outline_color", new Color("1a1010"));
        vaga.Segundos.AddThemeConstantOverride("outline_size", 8);
        vaga.Espaco.MoveChild(vaga.Tecla, -1); // a sombra não apaga a tecla
        return vaga;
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
        _escudo.Espaco = CriaEspaco(out _escudo.Tecla, linha);
        _escudo.Recarga = CriaRecarga(_escudo.Espaco);
        PoeAoFundo(_escudo.Espaco, _escudo.Icone = Estilo.IconeItem(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 2));
        for (int i = 0; i < _atalhos.Length; i++)
        {
            var atalho = _atalhos[i] = new Atalho();
            atalho.Espaco = CriaEspaco(out atalho.Tecla, linha);
            atalho.Recarga = CriaRecarga(atalho.Espaco);
            PoeAoFundo(atalho.Espaco, atalho.Icone = Estilo.Icone("habilidades", 24, 0, 2));
            atalho.Segundos = Canto(atalho.Espaco, "", Estilo.Pergaminho, HorizontalAlignment.Right, SizeFlags.ShrinkEnd);
        }
    }

    // A cada passo: aceso, está erguido; a sombra é o que falta para a guarda rompida voltar
    public void MostraEscudo(Partida partida)
    {
        _escudo.Recarga.AnchorTop = 1f - (float)(partida.Ruptura / Partida.DuracaoDaRuptura);
        _escudo.Espaco.Modulate = new Color(1f, 1f, 1f, partida.EscudoErguido ? 1f : 0.7f);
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
            _atalhos[i].Espaco.Modulate = new Color(1f, 1f, 1f, partida.Folego < h.Custo || partida.Mana < h.Mana ? 0.5f : 1f);
        }
        for (int i = 0; i < _folego.Length; i++)
        {
            float cheio = Mathf.Clamp((float)partida.Folego - i, 0f, 1f);
            _folego[i].AnchorRight = cheio;
            _folego[i].Color = cheio >= 1f ? Estilo.Cura : Estilo.LataoEscuro; // só a carga inteira serve
        }
    }

    // A cada passo: quanto falta para poder usar o que está em cada vaga
    public void MostraEsperas(Partida partida)
    {
        for (int i = 0; i < _vagas.Length; i++)
        {
            var item = partida.ConsumivelDaVaga(i);
            double falta = item == null ? 0 : partida.RecargaDe(item);
            _vagas[i].Recarga.AnchorTop = falta > 0 ? 1f - (float)(falta / partida.EsperaDe(item)) : 1f;
            string segundos = falta > 0 ? $"{Mathf.CeilToInt((float)falta)}" : "";
            if (_vagas[i].Segundos.Text != segundos)
                _vagas[i].Segundos.Text = segundos;
        }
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
        // Quem nunca aprendeu uma habilidade não vê espaços para elas; o fôlego, quem o gasta
        var escudo = partida.Jogador.Escudo;
        _habilidades.Visible = partida.Jogador.Habilidades.Count > 0 || escudo != null;
        _escudo.Espaco.Visible = escudo != null;
        if (escudo != null)
        {
            _escudo.Tecla.Text = Controles.Texto("bloquear");
            _escudo.Icone.Texture = Estilo.Recorte("itens", 24, escudo.ID - 1);
        }
        MostraEscudo(partida);
        for (int i = 0; i < _atalhos.Length; i++)
        {
            var h = partida.NoAtalho(i);
            var atalho = _atalhos[i];
            atalho.Tecla.Text = Controles.Texto($"habilidade_{i + 1}");
            atalho.Espaco.Visible = partida.Jogador.Habilidades.Count > 0;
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
        for (int i = 0; i < _reservas.Length; i++)
        {
            var (espaco, icone, tecla) = _reservas[i];
            espaco.Visible = i + 1 != partida.Jogador.ConjuntoAtivo && partida.Pronto(i + 1);
            if (!espaco.Visible)
                continue;
            icone.Texture = Estilo.Recorte("itens", 24, partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, i + 1)).Detalhes.ID - 1);
            tecla.Text = Controles.Texto($"conjunto_{i + 1}");
        }

        // O que cada tecla usaria agora, e quantos há
        for (int i = 0; i < _vagas.Length; i++)
        {
            var (vaga, item) = (_vagas[i], partida.ConsumivelDaVaga(i));
            int quantidade = item == null ? 0 : partida.Quantidade(item);
            vaga.Tecla.Text = Controles.Texto(Controles.Consumiveis[i]);
            vaga.Icone.Visible = item != null;
            if (item != null)
                vaga.Icone.Texture = Estilo.Recorte("itens", 24, item.ID - 1);
            vaga.Auto.Text = partida.EscolhaDaVaga(i) == Jogador.MelhorCura ? "auto" : "";
            vaga.Quantidade.Text = item != null ? $"{quantidade}" : "";
            vaga.Espaco.Modulate = new Color(1f, 1f, 1f, quantidade > 0 ? 1f : 0.5f);
            // A segunda só aparece quando serve: escolhida, ou com dois tipos entre os quais escolher
            vaga.Espaco.Visible = i == 0 || item != null || partida.Jogador.Inventario.Where(ii => ii.Detalhes is Consumivel).Select(ii => ii.Detalhes.ID).Distinct().Count() > 1;
        }
        MostraEsperas(partida);
    }
}
