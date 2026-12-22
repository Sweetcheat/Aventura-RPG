using System;
using Godot;
using Motor;

/* A derrota: a cena escurece, a tela diz o que houve e onde se acorda, e o mundo
   volta já no refúgio. O Motor resolveu tudo antes; aqui só se conta. Curta, e
   uma tecla a apressa depois de aparecer o texto. */
public partial class TelaMorte : Control
{
    private ColorRect _fundo;
    private VBoxContainer _textos;
    private Label _titulo, _perdas, _onde, _tecla;
    private Tween _tween;
    private bool _lendo;

    // Textos na tela (usado apenas pela validação automática em modo headless)
    public string Texto => $"{_titulo.Text}\n{_perdas.Text}\n{_onde.Text}";

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
        _fundo = new ColorRect { Color = new Color("0b0709") };
        _fundo.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fundo);
        var centro = new CenterContainer();
        centro.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centro);
        _textos = new VBoxContainer();
        _textos.AddThemeConstantOverride("separation", 14);
        centro.AddChild(_textos);

        Label Linha(Color cor, int tamanho = 16)
        {
            var rotulo = Estilo.Rotulo("", cor, tamanho);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            _textos.AddChild(rotulo);
            return rotulo;
        }
        _titulo = Linha(Estilo.Vida, 64);
        _textos.AddChild(new ColorRect { Color = Estilo.LataoEscuro, CustomMinimumSize = new Vector2(420, 2), SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        _perdas = Linha(Estilo.TextoSuave);
        _onde = Linha(Estilo.Latao, 32);
        _tecla = Linha(Estilo.TextoSuave);
    }

    // noEscuro: com a tela toda coberta, para trocar o mundo. fim: já aberta
    public void Conta(string nome, Morte morte, Action noEscuro, Action fim)
    {
        _titulo.Text = $"{nome} caiu";
        _perdas.Text = $"Último golpe: {morte.Algoz}\n"
            + (morte.OuroPerdido > 0 ? $"Você perdeu {morte.OuroPerdido} de ouro. O resto continua com você." : "Você não perdeu nada.")
            + (morte.Repovoou ? "\nOs inimigos derrotados além da mata voltaram." : "");
        _onde.Text = $"Você acorda em: {morte.Refugio.Nome}";
        _tecla.Text = $"{Controles.Texto("interagir")} continuar";
        _fundo.Modulate = _textos.Modulate = Colors.Transparent;
        Visible = true;
        _lendo = false;

        _tween?.Kill();
        _tween = CreateTween();
        _tween.TweenInterval(0.55); // o corpo cai
        _tween.TweenProperty(_fundo, "modulate:a", 1f, 0.75);
        _tween.TweenCallback(Callable.From(noEscuro));
        _tween.TweenProperty(_textos, "modulate:a", 1f, 0.35);
        _tween.TweenCallback(Callable.From(() => _lendo = true));
        _tween.TweenInterval(2.6);
        _tween.TweenProperty(_textos, "modulate:a", 0f, 0.3);
        _tween.TweenProperty(_fundo, "modulate:a", 0f, 0.6);
        _tween.TweenCallback(Callable.From(() =>
        {
            Visible = false;
            fim();
        }));
    }

    // Só com o texto à vista: a tecla batida no calor da luta não o esconde
    public void Apressa()
    {
        if (_lendo)
            _tween.SetSpeedScale(6f);
    }
}
