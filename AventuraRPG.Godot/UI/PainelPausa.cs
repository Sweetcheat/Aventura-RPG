using System;
using Godot;
using Motor;

/* Menu de pausa (Esc durante a partida). Só apresenta e pede: quem age é o Jogo. */
public partial class PainelPausa : PainelJanela
{
    public event Action Continuar, Salvar, Carregar, Opcoes, Titulo, Sair;

    // O que o Jogo sabe e o Motor não: há save para carregar? há o que salvar?
    public Func<(int Espaco, bool TemSave, bool NaoSalvo)> Situacao { get; set; }

    private Label _onde;
    private Label _progresso;
    private Button _continuar;
    private Button _carregar;
    private Button _emFoco;

    public override void _Ready()
    {
        var conteudo = CriaJanela("Pausa", () => "Setas e Enter, ou mouse     Esc continuar", 440);
        conteudo.AddThemeConstantOverride("separation", 2);
        _onde = Estilo.Rotulo("", Estilo.Pergaminho);
        _progresso = Estilo.Rotulo("", Estilo.TextoSuave);
        foreach (var rotulo in new[] { _onde, _progresso })
        {
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            conteudo.AddChild(rotulo);
        }
        conteudo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });

        Button Item(string texto, Action acao)
        {
            var item = Estilo.ItemMenu(texto, acao);
            item.FocusEntered += () => _emFoco = item;
            conteudo.AddChild(item);
            return item;
        }
        _continuar = _emFoco = Item("Continuar", () => Continuar?.Invoke());
        Item("Salvar jogo", () => Salvar?.Invoke());
        _carregar = Item("Carregar jogo", () => Carregar?.Invoke());
        Item("Opções", () => Opcoes?.Invoke());
        Item("Voltar ao menu principal", () => Titulo?.Invoke());
        Item("Sair do jogo", () => Sair?.Invoke());
    }

    // Uma pausa nova começa em Continuar; voltando de um submenu, o foco fica
    // onde estava
    public void Reinicia() => _emFoco = _continuar;

    public override void Atualizar(Partida partida)
    {
        var (espaco, temSave, naoSalvo) = Situacao();
        _onde.Text = $"{partida.Jogador.Nome}, nível {partida.Jogador.Level}\n{partida.Jogador.LocalAtual.Nome}";
        _progresso.Text = $"Aventura {espaco}: {(naoSalvo ? "há progresso não salvo" : "tudo salvo")}";
        _progresso.AddThemeColorOverride("font_color", naoSalvo ? Estilo.Latao : Estilo.TextoSuave);
        Estilo.Habilita(_carregar, temSave);
        (_emFoco.Disabled ? _continuar : _emFoco).GrabFocus();
    }
}
