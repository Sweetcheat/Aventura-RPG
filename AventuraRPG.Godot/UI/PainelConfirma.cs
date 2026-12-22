using System;
using System.Linq;
using Godot;
using Motor;

/* Pergunta antes de algo que não se desfaz. A última opção é sempre a de não
   fazer nada: é a que Esc escolhe e a que começa em foco. */
public partial class PainelConfirma : PainelJanela
{
    // O jogador escolheu: o Jogo fecha a janela e executa a ação (nula = nada)
    public event Action<Action> Escolhido;

    private Label _texto;
    private VBoxContainer _opcoes;

    public override void _Ready()
    {
        var conteudo = CriaJanela("", () => "Setas e Enter, ou mouse     Esc cancelar", 560);
        _texto = Estilo.Rotulo("", Estilo.Pergaminho);
        _texto.HorizontalAlignment = HorizontalAlignment.Center;
        _texto.AutowrapMode = TextServer.AutowrapMode.Word;
        _texto.CustomMinimumSize = new Vector2(520, 0);
        conteudo.AddChild(_texto);
        _opcoes = new VBoxContainer();
        conteudo.AddChild(_opcoes);
    }

    public void Pergunta(string titulo, string texto, params (string Texto, Action Acao)[] opcoes)
    {
        Cabeca.Text = titulo;
        _texto.Text = texto;
        Esvazia(_opcoes);
        foreach (var (rotulo, acao) in opcoes)
            _opcoes.AddChild(Estilo.ItemMenu(rotulo, () => Escolhido?.Invoke(acao)));
    }

    public override void Atualizar(Partida partida) => _opcoes.GetChildren().OfType<Button>().Last().GrabFocus();
}
