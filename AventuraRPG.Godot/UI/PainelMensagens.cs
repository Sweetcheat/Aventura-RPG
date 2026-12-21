using Godot;

/* Área de mensagens: apresenta as mensagens retornadas pelo Motor (Partida).
   Não gera, altera ou reescreve nenhum texto de gameplay. */
public partial class PainelMensagens : PanelContainer
{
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
            // Sem altura mínima o layout do Jogo reduzia o painel a uma faixa
            // vazia (o RichTextLabel não pede espaço para o próprio
            // texto); 96 px = 4 linhas com a fonte do tema
            CustomMinimumSize = new Vector2(0, 96),
            ScrollFollowing = true, // sempre mostra a mensagem mais recente
        };
        margem.AddChild(_texto);
    }

    public void AdicionaMensagem(string mensagem)
    {
        _texto.AppendText(mensagem);
        Visible = true;

        // Em destaque ao chegar; sem novidades por alguns segundos, esmaece
        // para não disputar a atenção com o mundo (continua legível)
        _esmaecer?.Kill();
        Modulate = Colors.White;
        if (IsInsideTree())
        {
            _esmaecer = CreateTween();
            _esmaecer.TweenProperty(this, "modulate:a", 0.45f, 1.0).SetDelay(6.0);
        }
    }
}
