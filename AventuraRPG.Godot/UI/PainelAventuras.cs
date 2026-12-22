using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* As aventuras salvas, um cartão por espaço. Só mostra e pede: quem lê os
   arquivos, pergunta, abre e exclui é o Jogo.
   O retrato e o nome dizem de quem é cada uma. */
public partial class PainelAventuras : PainelJanela
{
    public enum Uso { Abrir, Trocar, Substituir }

    public event Action<Aventuras.Espaco> Escolhido, Excluido;

    public Func<List<Aventuras.Espaco>> Le { get; set; }
    // O espaço da partida em curso (0 = nenhuma)
    public Func<int> EmJogo { get; set; }

    public Uso UsoAtual => _uso;
    private Uso _uso;
    private int _emFoco;
    private Label _instrucao;
    private GridContainer _grade;
    private List<Aventuras.Espaco> _espacos = new();

    public override void _Ready()
    {
        var conteudo = CriaJanela("", () => "Setas e Enter, ou mouse     " + (_uso == Uso.Abrir ? "Del excluir     " : "") + "Esc voltar", 940);
        _instrucao = Estilo.Rotulo("", Estilo.Pergaminho);
        _instrucao.HorizontalAlignment = HorizontalAlignment.Center;
        conteudo.AddChild(_instrucao);
        _grade = new GridContainer { Columns = 2 };
        _grade.AddThemeConstantOverride("h_separation", 12);
        _grade.AddThemeConstantOverride("v_separation", 10);
        conteudo.AddChild(_grade);
    }

    // Abrir: pelo título. Trocar: durante uma partida. Substituir: a nova
    // aventura precisa de um lugar, e não há espaço vazio
    public void Prepara(Uso uso, int emFoco)
    {
        _uso = uso;
        _emFoco = emFoco;
        Cabeca.Text = uso == Uso.Substituir ? "Todos os espaços estão ocupados" : "Aventuras salvas";
        _instrucao.Text = uso == Uso.Substituir ? "Escolha qual delas dará lugar à nova aventura." : "";
        _instrucao.Visible = _instrucao.Text != "";
    }

    public override void Atualizar(Partida partida)
    {
        _espacos = Le();
        Esvazia(_grade);
        var cartoes = _espacos.Select(Cartao).ToList();
        var foco = cartoes.FirstOrDefault(c => c.Numero == _emFoco && !c.Botao.Disabled).Botao ?? cartoes.FirstOrDefault(c => !c.Botao.Disabled).Botao;
        foco?.GrabFocus();
    }

    private (int Numero, Button Botao) Cartao(Aventuras.Espaco espaco)
    {
        bool emJogo = espaco.Numero == EmJogo();
        var linha = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        linha.AddThemeConstantOverride("separation", 4);
        _grade.AddChild(linha);

        var botao = Estilo.FocoComMouse(new Button { CustomMinimumSize = new Vector2(396, 116), SizeFlagsHorizontal = SizeFlags.ExpandFill });
        // Numa partida, os espaços vazios não servem para nada
        Estilo.Habilita(botao, _uso != Uso.Trocar || !espaco.Vazio);
        botao.FocusEntered += () =>
        {
            _emFoco = espaco.Numero;
            Som.Toca(this, "toque", -16f, 0.05f);
        };
        botao.Pressed += () => Escolhido?.Invoke(espaco);
        linha.AddChild(botao);

        var dentro = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        dentro.AddThemeConstantOverride("separation", 14);
        dentro.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 10);
        botao.AddChild(dentro);
        var retrato = Estilo.Icone("retrato", 48, 0, 2);
        retrato.Texture = Figurino.Retrato(espaco.Estado?.Aparencia ?? Aparencia.Masculina, espaco.Estado?.EmUso() ?? Enumerable.Empty<int>());
        retrato.Modulate = espaco.Abre ? Colors.White : new Color(1f, 1f, 1f, 0.1f); // o lugar de alguém
        dentro.AddChild(retrato);

        var textos = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        textos.AddThemeConstantOverride("separation", 3);
        dentro.AddChild(textos);
        void Texto(string texto, Color cor) => textos.AddChild(Estilo.Rotulo(texto, cor));
        Texto((espaco.Abre ? espaco.Estado.Nome : $"Aventura {espaco.Numero}") + (emJogo ? "   em jogo" : ""), emJogo ? Estilo.Cura : Estilo.Latao);
        if (espaco.Abre)
        {
            Texto(Mundo.LocalPorID(espaco.Estado.LocalId).Nome, Estilo.Pergaminho);
            Texto($"Nível {Nivel(espaco.Estado)}     {espaco.Estado.Ouro} de ouro     {Tempo(espaco.Estado.TempoDeJogo)}", Estilo.Pergaminho);
            Texto($"Aventura {espaco.Numero}, salva em {espaco.SalvoEm:dd/MM/yyyy HH:mm}", Estilo.TextoSuave);
        }
        else if (espaco.Vazio)
            Texto(_uso == Uso.Abrir ? "Vazio: começar uma aventura" : "Vazio", Estilo.TextoSuave);
        else
            Texto(char.ToUpper(Problema(espaco.Situacao)[0]) + Problema(espaco.Situacao)[1..], Estilo.Dano);

        if (_uso == Uso.Abrir && !espaco.Vazio)
        {
            var exclui = Estilo.FocoComMouse(new Button { Text = "x", CustomMinimumSize = new Vector2(38, 0), TooltipText = "Excluir" });
            exclui.FocusEntered += () => _emFoco = espaco.Numero;
            exclui.Pressed += () => Excluido?.Invoke(espaco);
            linha.AddChild(exclui);
        }
        else if (_uso == Uso.Abrir)
            linha.AddChild(new Control { CustomMinimumSize = new Vector2(38, 0) });
        return (espaco.Numero, botao);
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (_uso != Uso.Abrir || !IsVisibleInTree() || evento is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Delete })
            return;
        GetViewport().SetInputAsHandled();
        if (_espacos.FirstOrDefault(e => e.Numero == _emFoco && !e.Vazio) is { } espaco)
            Excluido?.Invoke(espaco);
    }

    // ---- Textos sobre uma aventura salva ----

    public static int Nivel(Salvamento.EstadoJogo estado) => new Jogador(0, estado.VidaMaxima, 0, estado.PontosExperiencia).Level;

    // Menos de um minuto, ou de antes de o tempo ser contado: nada a dizer
    private static string Tempo(double segundos)
    {
        int minutos = (int)(segundos / 60);
        return minutos < 1 ? "" : minutos < 60 ? $"{minutos} min" : $"{minutos / 60} h {minutos % 60:00} min";
    }

    public static string Descreve(Aventuras.Espaco espaco) => $"Aventura {espaco.Numero}: " + (espaco.Abre
        ? $"{espaco.Estado.Nome}, nível {Nivel(espaco.Estado)}\n{Mundo.LocalPorID(espaco.Estado.LocalId).Nome}, {espaco.Estado.Ouro} de ouro\nSalva em {espaco.SalvoEm:dd/MM/yyyy HH:mm}"
        : Problema(espaco.Situacao));

    public static string Problema(Salvamento.Situacao situacao) => situacao switch
    {
        Salvamento.Situacao.Ausente => "nenhum save encontrado.",
        Salvamento.Situacao.SemAcesso => "o sistema não deixa abri-la.",
        Salvamento.Situacao.VersaoFutura => "é de uma versão mais nova do jogo.",
        _ => "o arquivo está corrompido.",
    };
}
