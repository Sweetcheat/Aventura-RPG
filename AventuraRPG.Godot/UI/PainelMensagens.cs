using Godot;

/* Área de mensagens: apresenta as mensagens retornadas pelo Motor (Partida).
   Não gera, altera ou reescreve nenhum texto de gameplay. */
public partial class PainelMensagens : PanelContainer
{
    private const int AlturaLinha = 16;

    private RichTextLabel _texto;
    private Tween _esmaecer;

    // Texto completo (usado apenas pela validação automática em modo headless).
    // GetParsedText() lê o conteúdo real do tag stack: a propriedade Text é um
    // buffer separado que não reflete textos adicionados via AppendText
    public string Texto => _texto != null ? _texto.GetParsedText() : "";

    // Linhas realmente visíveis na tela (validação automática: o texto existir
    // no componente não garante que o jogador o veja)
    public int LinhasVisiveis => _texto != null ? _texto.GetVisibleLineCount() : 0;

    public override void _Ready()
    {
        Visible = false; // sem mensagens, não cobre o cenário
        AddThemeStyleboxOverride("panel", Estilo.Painel(0.80f, 4));

        var margem = new MarginContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        margem.AddThemeConstantOverride("margin_left", 8);
        margem.AddThemeConstantOverride("margin_right", 8);
        margem.AddThemeConstantOverride("margin_top", 4);
        margem.AddThemeConstantOverride("margin_bottom", 4);
        AddChild(margem);

        _texto = new RichTextLabel
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, AlturaLinha),
            ScrollFollowing = true, // sempre mostra a mensagem mais recente
        };
        margem.AddChild(_texto);
    }

    public int MaximoDeLinhas
    {
        get => _maximoDeLinhas;
        set
        {
            if (_maximoDeLinhas == value)
                return;
            _maximoDeLinhas = value;
            AjustaAltura();
            OffsetTop = OffsetBottom; // encolhe até o mínimo, com a base no lugar
        }
    }
    private int _maximoDeLinhas = 5;

    private void AjustaAltura() =>
        _texto.CustomMinimumSize = new Vector2(0, AlturaLinha * Mathf.Clamp(_texto.GetParagraphCount() - 1, 1, _maximoDeLinhas));

    // Outra partida: o histórico da anterior não vale mais
    public void Limpa()
    {
        _esmaecer?.Kill();
        _texto.Clear();
        Visible = false;
    }

    public void AdicionaMensagem(string mensagem)
    {
        if (string.IsNullOrWhiteSpace(mensagem))
            return; // linha em branco do Motor: aqui só ocuparia espaço

        _texto.AppendText(mensagem);
        Visible = true;
        // O RichTextLabel não pede espaço para o próprio texto: o painel
        // cresce com as mensagens, até MaximoDeLinhas
        AjustaAltura();

        // Em destaque ao chegar; sem novidades por alguns segundos, some e
        // devolve o espaço ao mundo (volta, com o histórico, na próxima)
        _esmaecer?.Kill();
        Modulate = Colors.White;
        if (IsInsideTree())
        {
            _esmaecer = CreateTween();
            _esmaecer.TweenProperty(this, "modulate:a", 0f, 1.0).SetDelay(8.0);
        }
    }
}
