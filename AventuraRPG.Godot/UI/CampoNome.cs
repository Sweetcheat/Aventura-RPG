using System;
using System.Linq;
using Godot;
using Motor;

/* Onde se escreve o nome do personagem: o que não serve não entra, e uma linha
   embaixo diz por quê. As regras são do Motor (Identidade). */
public partial class CampoNome : VBoxContainer
{
    // Enter com um nome que serve
    public event Action<string> Confirmado;

    private const string Ajuda = "Letras, números, espaço, hífen e apóstrofo.";
    private LineEdit _linha;
    private Label _recado;

    public LineEdit Linha => _linha;
    public string Recado => _recado.Text;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        _linha = new LineEdit
        {
            MaxLength = Identidade.TamanhoMaximo,
            CustomMinimumSize = new Vector2(440, 0),
            ContextMenuEnabled = false,
            KeepEditingOnTextSubmit = true, // recusado, o nome continua sendo escrito
            CaretBlink = true,
        };
        _linha.AddThemeFontSizeOverride("font_size", 32);
        _linha.FocusEntered += () => _linha.Edit(); // chegar pelo teclado já é escrever
        _linha.TextChanged += Filtra;
        _linha.TextSubmitted += _ => Confirma();
        AddChild(_linha);
        _recado = Estilo.Rotulo(Ajuda, Estilo.TextoSuave);
        AddChild(_recado);
    }

    public void Comeca(string nome)
    {
        _linha.Text = nome;
        _linha.CaretColumn = nome.Length;
        Diz(Ajuda, false);
    }

    // Uma letra batida fora do campo vai para ele, e não para os atalhos do jogo
    public override void _UnhandledInput(InputEvent evento)
    {
        if (!IsVisibleInTree() || evento is not InputEventKey { Pressed: true, Unicode: > 0 and < 0xFFFF } tecla || !Identidade.Letra((char)tecla.Unicode))
            return;
        GetViewport().SetInputAsHandled();
        _linha.GrabFocus();
        _linha.InsertTextAtCaret(((char)tecla.Unicode).ToString());
        Filtra(_linha.Text);
    }

    public void Confirma()
    {
        if (Identidade.Problema(_linha.Text) is { } problema)
        {
            Diz(problema, true);
            Som.Toca(this, "negado", -10f);
            _linha.GrabFocus();
        }
        else
            Confirmado?.Invoke(Identidade.Limpa(_linha.Text));
    }

    private void Filtra(string texto)
    {
        string serve = Identidade.Filtra(texto);
        Diz(Ajuda, serve != texto);
        if (serve == texto)
            return;
        int cursor = Math.Clamp(_linha.CaretColumn - (texto.EnumerateRunes().Count() - serve.Length), 0, serve.Length);
        _linha.Text = serve;
        _linha.CaretColumn = cursor;
    }

    private void Diz(string texto, bool problema)
    {
        _recado.Text = texto;
        _recado.AddThemeColorOverride("font_color", problema ? Estilo.Dano : Estilo.TextoSuave);
    }

    // Enquanto se escreve, o campo gastaria Esc só para deixar de editar, e as setas
    // para mover o cursor: aqui, Esc é da janela, e para cima e para baixo se sai dele
    public override void _Input(InputEvent evento)
    {
        if (!_linha.HasFocus())
            return;
        if (evento.IsActionPressed("ui_cancel"))
            _linha.ReleaseFocus();
        else if (evento.IsActionPressed("ui_up") || evento.IsActionPressed("ui_down"))
        {
            _linha.FindValidFocusNeighbor(evento.IsActionPressed("ui_up") ? Side.Top : Side.Bottom)?.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }
}
