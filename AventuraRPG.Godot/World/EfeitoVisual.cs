using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

/* Um efeito visual tocado de uma folha pronta (assets/efeitos, gerada por ferramentas/gerar-vfx.ps1).
   Só apresentação: não conhece inimigos, dano nem tempo de jogo, e o jogo não espera por ele.
   Três camadas, cada uma no seu lugar entre o que já existe:
     chao  -2, abaixo dos avisos de perigo dos inimigos (-1), que nunca podem sumir;
     cor    6, acima dos personagens e abaixo de projéteis (7 e 8), alertas (9) e números de dano (10);
     luz    6, somada, sem que a noite do lugar a apague.
   Vive na área: para com a pausa, some com ela e, acabado, se libera sozinho. */
public partial class EfeitoVisual : Node2D
{
    public const string Pasta = "res://assets/efeitos/";

    // O que efeitos.json diz de cada folha. Rumo: o recorte de um quadro, a partir da origem do efeito
    public record Rumo(int Topo, int X, int Y, int W, int H);
    public record Camada(int Colunas, Rumo[] Rumos);
    public record Folha(string Titulo, string Familia, string Origem, int Quadros, int Fps, bool Loop, bool Direcional, bool Aceso, string Cor, long Memoria, float[] Energia, Dictionary<string, Camada> Camadas)
    {
        public string Pasta { get; init; }
        public double Duracao => Quadros / (double)Fps;
    }

    private static readonly Dictionary<string, Folha> _folhas = new();
    public static IReadOnlyDictionary<string, Folha> Folhas => _folhas;
    static EfeitoVisual() => Inclui(Pasta);

    // Também as de outra pasta (as experimentais, para o laboratório)
    public static void Inclui(string pasta)
    {
        foreach (var (nome, folha) in JsonSerializer.Deserialize<Dictionary<string, Folha>>(FileAccess.GetFileAsString(pasta + "efeitos.json"), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }))
            _folhas[nome] = folha with { Pasta = pasta };
    }

    // Tudo o que os efeitos usam, lido antes da primeira luta: do disco, cada folha leva de 2 a 10 ms
    public static void Carrega()
    {
        Recursos.Carrega<Material>(Pasta + "aceso.tres");
        Recursos.Carrega<Material>(Pasta + "somado.tres");
        foreach (var (nome, folha) in Folhas)
            foreach (string camada in folha.Camadas.Keys)
                Recursos.Carrega<Texture2D>($"{folha.Pasta}{nome}_{camada}.png");
    }

    private const int MaximoDeLuzes = 8; // o Godot aceita 15 sobre um mesmo desenho, e o lugar já tem as dele
    private static int _luzes;
    public static int Luzes => _luzes;

    public string Nome { get; }
    public Folha Dados { get; }
    public double Dura { get; init; }           // de um laço, em segundos; 0: até quem o criou o liberar
    public float Brilho { get; init; } = 1f;    // da camada de luz
    public bool Ilumina { get; init; }          // clareia também o cenário em volta
    public int Quadro => (int)(_tempo * Dados.Fps) % Dados.Quadros;

    private readonly List<(Sprite2D Sprite, Camada Camada)> _camadas = new();
    private readonly Vector2 _rumo;
    private (int Linha, bool Espelha) _virado;
    private PointLight2D _luz;
    private double _tempo;
    private int _mostrado = -1;

    public EfeitoVisual(string nome, Vector2 onde, Vector2 rumo = default)
    {
        (Nome, Dados, _rumo) = (nome, Folhas[nome], rumo);
        Position = onde.Round(); // no pixel do mundo, como a arte
    }

    public static EfeitoVisual Toca(Node2D area, string nome, Vector2 onde, Vector2 rumo = default, float brilho = 1f, bool ilumina = false, double dura = 0)
    {
        var efeito = new EfeitoVisual(nome, onde, rumo) { Brilho = brilho, Ilumina = ilumina, Dura = dura };
        area.AddChild(efeito);
        return efeito;
    }

    // As folhas trazem nove rumos, de cima a baixo, virados para a direita; os outros são o espelho.
    // Girar o sprite entortaria os pixels
    public static (int Linha, bool Espelha) RumoDaFolha(Vector2 rumo)
    {
        if (rumo == Vector2.Zero)
            return (4, false);
        bool espelha = rumo.X < -0.0001f;
        float angulo = Mathf.Atan2(rumo.Y, Mathf.Abs(rumo.X));
        return (Math.Clamp(Mathf.RoundToInt(angulo / (Mathf.Pi / 8f)) + 4, 0, 8), espelha);
    }

    public override void _Ready()
    {
        // Clarões reduzidos: um terço da luz, e nada que pisque no cenário
        float brilho = Brilho * (Preferencias.MenosClaroes ? 0.35f : 1f);
        _virado = Dados.Direcional ? RumoDaFolha(_rumo) : (0, false);
        foreach (var (nome, camada) in Dados.Camadas)
        {
            bool luz = nome == "luz";
            if (luz && brilho <= 0f)
                continue;
            var sprite = new Sprite2D
            {
                Texture = Recursos.Carrega<Texture2D>($"{Dados.Pasta}{Nome}_{nome}.png"),
                RegionEnabled = true,
                Centered = false,
                TextureFilter = TextureFilterEnum.Nearest,
                // os mesmos para todos: o Godot desenha juntos os que têm o mesmo
                Material = luz ? Recursos.Carrega<Material>(Pasta + "somado.tres") : Dados.Aceso ? Recursos.Carrega<Material>(Pasta + "aceso.tres") : null,
                SelfModulate = luz ? new Color(1f, 1f, 1f, Mathf.Min(1f, brilho)) : Colors.White,
                ZIndex = nome == "chao" ? -2 : 6,
            };
            AddChild(sprite);
            _camadas.Add((sprite, camada));
        }
        if (Ilumina && !Preferencias.MenosClaroes && _luzes < MaximoDeLuzes)
        {
            _luzes++;
            _luz = Ambiente.Luz(this, new Vector2(0, -6), 90f, new Color(Dados.Cor), 0f);
        }
        Mostra();
    }

    // Um projétil que muda de rumo em voo
    public void Vira(Vector2 rumo)
    {
        var virado = RumoDaFolha(rumo);
        if (virado == _virado || !Dados.Direcional)
            return;
        _virado = virado;
        _mostrado = -1;
        Mostra();
    }

    public override void _ExitTree()
    {
        if (_luz != null)
            _luzes--;
        _luz = null;
    }

    public override void _Process(double delta)
    {
        _tempo += delta;
        if (Dados.Loop ? Dura > 0 && _tempo >= Dura : _tempo >= Dados.Duracao)
        {
            QueueFree();
            return;
        }
        Mostra();
    }

    private void Mostra()
    {
        int quadro = Quadro;
        if (quadro == _mostrado)
            return;
        _mostrado = quadro;
        foreach (var (sprite, camada) in _camadas)
        {
            var r = camada.Rumos[_virado.Linha];
            sprite.FlipH = _virado.Espelha;
            sprite.Position = new Vector2(_virado.Espelha ? -r.X - r.W : r.X, r.Y);
            sprite.RegionRect = new Rect2(quadro % camada.Colunas * r.W, r.Topo + quadro / camada.Colunas * r.H, r.W, r.H);
        }
        if (_luz != null)
            _luz.Energy = 0.9f * Brilho * Dados.Energia[quadro];
    }
}
