using Godot;

/* Quem passa pela rua: vai de um ponto a outro, para um instante, e volta. Não conversa,
   não barra ninguém, e espera quando o jogador está no caminho. Só apresentação. */
public partial class Passante : AnimatedSprite2D
{
    private const float Passo = 34f;
    private readonly Vector2[] _caminho;
    private readonly System.Func<Vector2> _jogador;
    private int _alvo = 1, _sentido = 1;
    private double _pausa;

    public Passante(int quem, System.Func<Vector2> jogador, params Vector2[] caminho)
    {
        _caminho = caminho;
        _jogador = jogador;
        var folha = Recursos.Carrega<Texture2D>($"res://assets/arte/povo_{quem}.png");
        SpriteFrames = new SpriteFrames();
        foreach (var (nome, primeiro, fps) in new[] { ("parado", 0, 1.4), ("andando", 2, 5.0) })
        {
            SpriteFrames.AddAnimation(nome);
            SpriteFrames.SetAnimationSpeed(nome, fps);
            for (int i = 0; i < 2; i++)
                SpriteFrames.AddFrame(nome, new AtlasTexture { Atlas = folha, Region = new Rect2((primeiro + i) * 40, 0, 40, 46) });
        }
        Centered = false;
        Offset = new Vector2(-20, -46);
        Position = caminho[0];
        TextureFilter = TextureFilterEnum.Nearest;
        var sombra = Efeitos.Sombra(9f, 3f, 0f);
        sombra.ShowBehindParent = true;
        AddChild(sombra);
        Play("parado");
        _pausa = quem * 0.8;
    }

    public override void _Process(double delta)
    {
        _pausa -= delta;
        var ate = _caminho[_alvo] - Position;
        bool barrado = _jogador() is var j && j.DistanceTo(Position) < 30f && (j - Position).Dot(ate) > 0;
        if (_pausa > 0 || barrado)
        {
            if (Animation != "parado")
                Play("parado");
            return;
        }
        if (Animation != "andando")
            Play("andando");
        if (Mathf.Abs(ate.X) > 2f)
            FlipH = ate.X < 0;
        Position = Position.MoveToward(_caminho[_alvo], Passo * (float)delta);
        if (Position != _caminho[_alvo])
            return;
        if (_alvo + _sentido < 0 || _alvo + _sentido >= _caminho.Length)
        {
            _sentido = -_sentido;
            _pausa = 2.5;
        }
        _alvo += _sentido;
    }
}
