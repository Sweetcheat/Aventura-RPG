using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Opções: áudio, controles e tela. Cada mudança vale na hora (Preferencias,
   Controles); o Jogo grava ao fechar.
   Trocar uma tecla: escolher a vaga, apertar a tecla nova. Enquanto espera, a
   janela fica com todas as teclas e botões (_Input): nada vira golpe nem
   navegação. Tecla de outra ação só muda depois de confirmar a troca. */
public partial class PainelOpcoes : PainelJanela
{
    private readonly List<(Button Aba, Control Pagina)> _abas = new();
    private readonly List<Action> _releituras = new(); // cada controle relê o seu valor
    private readonly Dictionary<(string Acao, int Vaga), Button> _vagas = new();
    private Button _volta;
    private Label _estado;
    private Button _trocar;
    private Button _restaurar;
    private (string Acao, int Vaga)? _capturando;
    private Controles.Entrada _pedida;   // de outra ação, à espera da confirmação
    private Action _voltar;              // só nesta visita
    private ulong _ultimaAmostra;

    public bool Capturando => _capturando != null && _pedida.Vazia;
    public string TextoEstado => _estado.Text;

    public void Abre(Action voltar)
    {
        _voltar = voltar;
        MostraAba(0);
    }

    public override void _Ready()
    {
        var conteudo = CriaJanela("Opções", () => "Setas e Enter, ou mouse     Esc voltar", 900);
        var barra = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        barra.AddThemeConstantOverride("separation", 8);
        conteudo.AddChild(barra);
        var moldura = new PanelContainer { CustomMinimumSize = new Vector2(0, 396) };
        var estilo = Estilo.Espaco(Estilo.LataoEscuro);
        estilo.SetContentMarginAll(16);
        moldura.AddThemeStyleboxOverride("panel", estilo);
        conteudo.AddChild(moldura);

        foreach (var (nome, cria) in new (string, Action<VBoxContainer>)[] { ("Áudio", CriaAudio), ("Controles", CriaControles), ("Tela", CriaTela) })
        {
            var pagina = new VBoxContainer();
            pagina.AddThemeConstantOverride("separation", 12);
            moldura.AddChild(pagina);
            cria(pagina);
            int indice = _abas.Count;
            var aba = Botao(nome, 160, () => MostraAba(indice));
            aba.ToggleMode = true;
            aba.ThemeTypeVariation = "Aba";
            barra.AddChild(aba);
            _abas.Add((aba, pagina));
        }
        _volta = Botao("Voltar", 160, () => _voltar?.Invoke());
        _volta.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        conteudo.AddChild(_volta);
        VisibilityChanged += () => { if (!IsVisibleInTree()) TerminaCaptura(); };
    }

    private static Button Botao(string texto, float largura, Action aoEscolher)
    {
        var botao = Estilo.FocoComMouse(new Button { Text = texto, CustomMinimumSize = new Vector2(largura, 34) });
        botao.Pressed += () => aoEscolher();
        return botao;
    }

    public void MostraAba(int indice)
    {
        TerminaCaptura();
        for (int i = 0; i < _abas.Count; i++)
        {
            _abas[i].Pagina.Visible = i == indice;
            _abas[i].Aba.SetPressedNoSignal(i == indice);
        }
        Atualizar(null);
        if (IsVisibleInTree())
            _abas[indice].Aba.GrabFocus();
    }

    public override void Atualizar(Partida partida)
    {
        foreach (var rele in _releituras)
            rele();
        Encadeia();
        if (GetViewport().GuiGetFocusOwner() is not { } dono || !IsAncestorOf(dono))
            _abas.Find(a => a.Pagina.Visible).Aba?.GrabFocus();
    }

    // As setas para cima e para baixo passam por todas as linhas da página, em
    // ordem (pela geometria, o Godot pularia as que não estão bem embaixo)
    private void Encadeia()
    {
        var (aba, pagina) = _abas.Find(a => a.Pagina.Visible);
        if (aba == null)
            return;
        var linhas = pagina.GetChildren().OfType<HBoxContainer>()
            .Select(l => l.GetChildren().OfType<Control>().Where(c => c.FocusMode == FocusModeEnum.All && c.Visible).ToList()).Where(l => l.Count > 0).ToList();
        bool teclas = pagina.IsAncestorOf(_vagas.Values.First());
        foreach (var outra in _abas)
            outra.Aba.FocusNeighborBottom = outra.Aba.GetPathTo(teclas ? _vagas.Values.First() : linhas[0][0]);
        if (teclas)
        {
            _volta.FocusNeighborTop = _volta.GetPathTo(_restaurar);
            return; // uma grade: a geometria basta
        }
        for (int i = 0; i < linhas.Count; i++)
            for (int j = 0; j < linhas[i].Count; j++)
            {
                Control Vizinho(int linha) => linha < 0 ? aba : linha >= linhas.Count ? _volta : linhas[linha][Math.Min(j, linhas[linha].Count - 1)];
                linhas[i][j].FocusNeighborTop = linhas[i][j].GetPathTo(Vizinho(i - 1));
                linhas[i][j].FocusNeighborBottom = linhas[i][j].GetPathTo(Vizinho(i + 1));
            }
        _volta.FocusNeighborTop = _volta.GetPathTo(linhas[^1][0]);
    }

    // Uma linha: nome, controles e, embaixo, a explicação (se houver)
    private static HBoxContainer Linha(VBoxContainer pagina, string nome, string explicacao = null)
    {
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 16);
        var titulo = Estilo.Rotulo(nome, Estilo.Pergaminho);
        titulo.CustomMinimumSize = new Vector2(190, 34);
        titulo.VerticalAlignment = VerticalAlignment.Center;
        linha.AddChild(titulo);
        pagina.AddChild(linha);
        if (explicacao != null)
            pagina.AddChild(Estilo.Rotulo(explicacao, Estilo.TextoSuave));
        return linha;
    }

    private void Deslizante(HBoxContainer linha, Func<float> le, Action<float> define)
    {
        var barra = Estilo.FocoComMouse(new HSlider { MinValue = 0, MaxValue = 100, Step = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var numero = Estilo.Rotulo("", Estilo.Latao);
        numero.CustomMinimumSize = new Vector2(56, 0);
        numero.HorizontalAlignment = HorizontalAlignment.Right;
        numero.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        linha.AddChild(barra);
        linha.AddChild(numero);
        barra.ValueChanged += valor =>
        {
            define((float)valor / 100f);
            Atualizar(null);
        };
        _releituras.Add(() =>
        {
            barra.SetValueNoSignal(Mathf.Round(le() * 100f));
            numero.Text = $"{barra.Value}%";
        });
    }

    private void Chave(HBoxContainer linha, Func<string> texto, Action alterna, Func<bool> podeUsar = null)
    {
        var botao = Botao("", 150, () =>
        {
            alterna();
            Atualizar(null);
        });
        linha.AddChild(botao);
        _releituras.Add(() =>
        {
            botao.Text = texto();
            Estilo.Habilita(botao, podeUsar?.Invoke() ?? true);
        });
    }

    // ---- Áudio ----

    private void CriaAudio(VBoxContainer pagina)
    {
        foreach (var (canal, nome) in new[] { (Canal.Geral, "Volume geral"), (Canal.Musica, "Música"), (Canal.Efeitos, "Efeitos sonoros"), (Canal.Ambiente, "Sons ambientes") })
        {
            var linha = Linha(pagina, nome);
            Deslizante(linha, () => Preferencias.Volume(canal), v =>
            {
                Preferencias.DefineVolume(canal, v);
                Amostra(canal);
            });
            Chave(linha, () => Preferencias.Mudo(canal) ? "Calado" : "Ligado", () =>
            {
                Preferencias.AlternaMudo(canal);
                Amostra(canal);
            });
        }
        var dica = Estilo.Rotulo("", Estilo.TextoSuave);
        pagina.AddChild(dica);
        _releituras.Add(() => dica.Text = $"Durante o jogo, {Controles.Texto("alternar_musica")} liga e desliga a música.");
    }

    // Música e ambiente já estão tocando; os efeitos precisam de um exemplo
    private void Amostra(Canal canal)
    {
        if (canal is not (Canal.Geral or Canal.Efeitos) || Time.GetTicksMsec() < _ultimaAmostra + 120)
            return;
        _ultimaAmostra = Time.GetTicksMsec();
        Som.Toca(this, "acerto", -6f);
    }

    // ---- Tela ----

    private void CriaTela(VBoxContainer pagina)
    {
        Chave(Linha(pagina, "Modo de exibição"), () => Preferencias.TelaCheia ? "Tela cheia" : "Janela", () => Preferencias.TelaCheia = !Preferencias.TelaCheia);
        Chave(Linha(pagina, "Tamanho da janela", "Só os que cabem na sua tela e deixam a pixel art uniforme. A janela também estica à mão."),
            () => $"{Preferencias.Tamanho.X} x {Preferencias.Tamanho.Y}",
            () =>
            {
                var tamanhos = Preferencias.TamanhosPossiveis();
                Preferencias.Tamanho = tamanhos[(Array.IndexOf(tamanhos, Preferencias.Tamanho) + 1) % tamanhos.Length];
            },
            () => !Preferencias.TelaCheia && Preferencias.TamanhosPossiveis().Length > 1);
        Deslizante(Linha(pagina, "Tremor da câmera"), () => Preferencias.Tremor, v => Preferencias.Tremor = v);
        Chave(Linha(pagina, "Clarões", "Reduzidos: os golpes clareiam menos o inimigo e a borda vermelha de perigo não pulsa."),
            () => Preferencias.MenosClaroes ? "Reduzidos" : "Normais", () => Preferencias.MenosClaroes = !Preferencias.MenosClaroes);
        Chave(Linha(pagina, "Retrato", "Dinâmico: veste a armadura em uso. Clássico: sempre a roupa de partida. O personagem no mundo não muda."),
            () => Preferencias.RetratoClassico ? "Clássico" : "Dinâmico", () => Preferencias.RetratoClassico = !Preferencias.RetratoClassico);
    }

    // ---- Controles ----

    private void CriaControles(VBoxContainer pagina)
    {
        pagina.AddThemeConstantOverride("separation", 8);
        var colunas = new HBoxContainer();
        colunas.AddThemeConstantOverride("separation", 28);
        pagina.AddChild(colunas);
        int metade = (Controles.Acoes.Length + 1) / 2;
        GridContainer grade = null;
        for (int i = 0; i < Controles.Acoes.Length; i++)
        {
            if (i % metade == 0)
            {
                grade = new GridContainer { Columns = 1 + Controles.Vagas, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                grade.AddThemeConstantOverride("h_separation", 6);
                grade.AddThemeConstantOverride("v_separation", 4);
                colunas.AddChild(grade);
                foreach (string titulo in new[] { "", "Principal", "Alternativa" })
                    grade.AddChild(Estilo.Rotulo(titulo, Estilo.TextoSuave));
            }
            var (acao, nome) = Controles.Acoes[i];
            var rotulo = Estilo.Rotulo(nome, Estilo.Pergaminho);
            rotulo.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grade.AddChild(rotulo);
            for (int v = 0; v < Controles.Vagas; v++)
            {
                var vaga = (acao, v);
                var botao = Botao("", 106, () => Captura(vaga));
                botao.CustomMinimumSize = new Vector2(106, 32);
                botao.ClipText = true;
                botao.GuiInput += evento =>
                {
                    if (evento is InputEventKey { Pressed: true, Keycode: Key.Delete or Key.Backspace })
                        Esvazia(vaga);
                };
                grade.AddChild(botao);
                _vagas[vaga] = botao;
            }
        }
        _releituras.Add(() =>
        {
            foreach (var (vaga, botao) in _vagas)
                botao.Text = _capturando == vaga ? "..." : Controles.Nome(Controles.Vaga(vaga.Acao, vaga.Vaga));
        });

        _estado = Estilo.Rotulo("", Estilo.Latao);
        _estado.HorizontalAlignment = HorizontalAlignment.Center;
        _estado.AutowrapMode = TextServer.AutowrapMode.Word;
        _estado.CustomMinimumSize = new Vector2(0, 20);
        pagina.AddChild(_estado);
        var pe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        pe.AddThemeConstantOverride("separation", 8);
        pagina.AddChild(pe);
        _trocar = Botao("Trocar entre si", 190, ConfirmaTroca);
        _trocar.Visible = false;
        pe.AddChild(_trocar);
        // Desfaz tudo: pede um segundo toque
        _restaurar = Botao(TextoRestaurar, 230, () =>
        {
            TerminaCaptura();
            if (_restaurar.Text == TextoRestaurar)
            {
                _restaurar.Text = "Restaurar mesmo?";
                return;
            }
            Controles.RestauraPadrao();
            Mudou("Controles padrão restaurados.");
        });
        _restaurar.FocusExited += () => _restaurar.Text = TextoRestaurar;
        pe.AddChild(_restaurar);
        TerminaCaptura();
    }

    private const string TextoRestaurar = "Restaurar padrão";
    private const string Instrucao = "Enter ou clique: trocar a tecla     Delete: esvaziar";

    private void Mudou(string estado)
    {
        Preferencias.ControlesMudaram();
        TerminaCaptura();
        _restaurar.Text = TextoRestaurar;
        _estado.Text = estado;
        Atualizar(null);
    }

    private void Captura((string Acao, int Vaga) vaga)
    {
        TerminaCaptura();
        _capturando = vaga;
        _estado.Text = $"{Controles.NomeDa(vaga.Acao)}: aperte a tecla ou o botão do mouse. Esc cancela.";
        Atualizar(null);
    }

    private void TerminaCaptura()
    {
        var vaga = _capturando;
        _capturando = null;
        _pedida = default;
        _trocar.Visible = false;
        _estado.Text = Instrucao;
        if (vaga is { } v)
        {
            _vagas[v].Text = Controles.Nome(Controles.Vaga(v.Acao, v.Vaga));
            if (_vagas[v].IsVisibleInTree())
                _vagas[v].GrabFocus();
        }
    }

    // Esc desiste da troca pendente e fica na janela
    public override bool Cancela()
    {
        if (_capturando == null)
            return false;
        TerminaCaptura();
        return true;
    }

    public override void _Input(InputEvent evento)
    {
        if (!Capturando || !IsVisibleInTree() || evento is not (InputEventKey or InputEventMouseButton))
            return;

        GetViewport().SetInputAsHandled();
        if (!evento.IsPressed() || evento.IsEcho())
            return;
        if (evento is InputEventKey { Keycode: Key.Escape })
        {
            Cancela();
            return;
        }

        var (acao, vaga) = _capturando.Value;
        var entrada = Controles.De(evento);
        if (entrada.Vazia || Controles.Reservada(entrada))
        {
            _estado.Text = "Essa não pode ser usada. Aperte outra, ou Esc para cancelar.";
            return;
        }
        if (Controles.Dono(entrada) is { } dono && dono.Acao != acao)
        {
            _pedida = entrada;
            _estado.Text = $"{Controles.Nome(entrada)} já é de: {Controles.NomeDa(dono.Acao)}. Trocar uma pela outra? Esc cancela.";
            _trocar.Visible = true;
            _trocar.GrabFocus();
            return;
        }
        Define(entrada);
    }

    private void ConfirmaTroca()
    {
        if (_capturando != null && !_pedida.Vazia)
            Define(_pedida);
    }

    private void Define(Controles.Entrada entrada)
    {
        var (acao, vaga) = _capturando.Value;
        string nome = Controles.NomeDa(acao);
        // Na vaga livre não há o que dar em troca: a outra ação ficaria sem tecla
        string recusa = Controles.Dono(entrada) is { } dono ? $"{Controles.Nome(entrada)} é a única tecla de: {Controles.NomeDa(dono.Acao)}. Nada mudou." : "";
        if (Controles.Define(acao, vaga, entrada))
            Mudou($"{nome}: {Controles.Nome(entrada)}");
        else
        {
            TerminaCaptura();
            _estado.Text = recusa;
        }
    }

    private void Esvazia((string Acao, int Vaga) vaga)
    {
        if (Controles.Limpa(vaga.Acao, vaga.Vaga))
            Mudou($"{Controles.NomeDa(vaga.Acao)}: agora só {Controles.Texto(vaga.Acao)}");
        else
            _estado.Text = $"{Controles.NomeDa(vaga.Acao)} precisa de ao menos uma tecla.";
    }
}
