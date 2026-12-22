using System;
using System.IO;
using Godot;

public enum Canal { Geral, Musica, Efeitos, Ambiente }

/* As preferências do jogador: áudio, tela e controles. Valem para qualquer
   partida e ficam num arquivo próprio, separado do save. Quem muda um valor
   aqui o vê aplicado na hora; Salva grava. Um arquivo ausente ou estragado é o
   mesmo que nenhum: valem os padrões, valor a valor. */
public static class Preferencias
{
    // O AutoTeste troca por um arquivo temporário
    public static string Caminho { get; set; } = ProjectSettings.GlobalizePath("user://preferencias.cfg");

    // Canais de áudio do Godot (default_bus_layout.tres), na ordem de Canal
    public static readonly string[] Barramentos = { "Master", "Musica", "Efeitos", "Ambiente" };

    private static readonly float[] _volumes = { 1f, 1f, 1f, 1f };
    private static readonly bool[] _mudos = new bool[4];
    private static bool _mudou; // há o que gravar

    public static float Volume(Canal canal) => _volumes[(int)canal];
    public static bool Mudo(Canal canal) => _mudos[(int)canal];
    public static bool Audivel(Canal canal) => !Mudo(canal) && Volume(canal) > 0f;

    // Mexer no volume de um canal calado o religa
    public static void DefineVolume(Canal canal, float volume)
    {
        _volumes[(int)canal] = Mathf.Clamp(volume, 0f, 1f);
        _mudos[(int)canal] = false;
        AplicaAudio();
    }

    // Liga ou cala o canal; ligar com o volume em zero o devolve à metade, para
    // que ligar sempre signifique ouvir
    public static void AlternaMudo(Canal canal)
    {
        _mudos[(int)canal] = Audivel(canal);
        if (!Mudo(canal) && Volume(canal) <= 0f)
            _volumes[(int)canal] = 0.5f;
        AplicaAudio();
    }

    private static void AplicaAudio()
    {
        _mudou = true;
        for (int i = 0; i < Barramentos.Length; i++)
        {
            int barramento = AudioServer.GetBusIndex(Barramentos[i]);
            // Ao quadrado: o ouvido percebe a metade como metade
            AudioServer.SetBusVolumeDb(barramento, Mathf.LinearToDb(Mathf.Max(_volumes[i] * _volumes[i], 0.0001f)));
            AudioServer.SetBusMute(barramento, !Audivel((Canal)i));
        }
    }

    // ---- Tela ----

    // Força do tremor da câmera (0 a 1)
    private static float _tremor = 1f;
    public static float Tremor
    {
        get => _tremor;
        set { _tremor = Mathf.Clamp(value, 0f, 1f); _mudou = true; }
    }

    // Clarões mais fracos e sem pulsação
    private static bool _menosClaroes;
    public static bool MenosClaroes
    {
        get => _menosClaroes;
        set { _menosClaroes = value; _mudou = true; }
    }

    // O retrato sempre com a roupa de partida, em vez da armadura em uso
    private static bool _retratoClassico;
    public static bool RetratoClassico
    {
        get => _retratoClassico;
        set { _retratoClassico = value; _mudou = true; }
    }

    private static bool _telaCheia;
    public static bool TelaCheia
    {
        get => _telaCheia;
        set { _telaCheia = value; _mudou = true; AplicaTela(); AplicaTamanho(); }
    }

    private static bool SemTela => DisplayServer.GetName() == "headless";

    private static void AplicaTela()
    {
        if (SemTela)
            return;
        bool cheia = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (cheia != _telaCheia)
            DisplayServer.WindowSetMode(_telaCheia ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    // Tamanhos de janela que mantêm cada pixel da arte com a mesma medida: o
    // mundo aparece ampliado 2, 3, 4 e 6 vezes
    public static readonly Vector2I[] Tamanhos = { new(1280, 720), new(1920, 1080), new(2560, 1440), new(3840, 2160) };

    // Os que cabem na tela do jogador, com a moldura da janela
    public static Vector2I[] TamanhosPossiveis()
    {
        if (SemTela)
            return new[] { Tamanhos[0] };
        var livre = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size;
        var cabem = Array.FindAll(Tamanhos, t => t.X <= livre.X && t.Y + 32 <= livre.Y);
        return cabem.Length > 0 ? cabem : new[] { Tamanhos[0] };
    }

    private static int _tamanho; // índice em Tamanhos
    public static Vector2I Tamanho
    {
        get => Tamanhos[_tamanho];
        set { _tamanho = Math.Max(0, Array.IndexOf(Tamanhos, value)); _mudou = true; AplicaTamanho(); }
    }

    private static void AplicaTamanho()
    {
        if (SemTela || _telaCheia)
            return;
        var livre = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed) // maximizada, não muda de tamanho
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(Tamanho);
        DisplayServer.WindowSetPosition(livre.Position + (livre.Size - Tamanho) / 2 + new Vector2I(0, 16));
    }

    public static void ControlesMudaram() => _mudou = true;

    // ---- Arquivo ----

    public static void Carrega()
    {
        var arquivo = new ConfigFile();
        if (File.Exists(Caminho) && arquivo.Load(Caminho) != Error.Ok)
        {
            GD.Print("[Preferencias] arquivo ilegível: valem os padrões");
            arquivo = new ConfigFile();
        }

        float Numero(string secao, string chave, float padrao)
        {
            var valor = arquivo.GetValue(secao, chave, padrao);
            float numero = valor.VariantType is Variant.Type.Float or Variant.Type.Int ? valor.AsSingle() : padrao;
            return float.IsFinite(numero) ? Mathf.Clamp(numero, 0f, 1f) : padrao;
        }
        bool Chave(string secao, string chave)
        {
            var valor = arquivo.GetValue(secao, chave, false);
            return valor.VariantType == Variant.Type.Bool && valor.AsBool();
        }

        foreach (var canal in Enum.GetValues<Canal>())
        {
            _volumes[(int)canal] = Numero("audio", $"{canal}", 1f);
            _mudos[(int)canal] = Chave("audio", $"{canal}Mudo");
        }
        _tremor = Numero("tela", "Tremor", 1f);
        _menosClaroes = Chave("tela", "MenosClaroes");
        _retratoClassico = Chave("tela", "RetratoClassico");
        _telaCheia = Chave("tela", "TelaCheia");
        var largura = arquivo.GetValue("tela", "Largura", Tamanhos[0].X);
        _tamanho = largura.VariantType == Variant.Type.Int ? Math.Max(0, Array.FindIndex(TamanhosPossiveis(), t => t.X == largura.AsInt32())) : 0;
        Controles.Le(arquivo);

        AplicaAudio();
        AplicaTela();
        if (_tamanho > 0)
            AplicaTamanho();
        _mudou = false;
    }

    // Grava o que mudou. Falso = o arquivo não pôde ser escrito
    public static bool Salva()
    {
        if (!_mudou)
            return true;

        var arquivo = new ConfigFile();
        foreach (var canal in Enum.GetValues<Canal>())
        {
            arquivo.SetValue("audio", $"{canal}", Volume(canal));
            arquivo.SetValue("audio", $"{canal}Mudo", Mudo(canal));
        }
        arquivo.SetValue("tela", "Tremor", Tremor);
        arquivo.SetValue("tela", "MenosClaroes", MenosClaroes);
        arquivo.SetValue("tela", "RetratoClassico", RetratoClassico);
        arquivo.SetValue("tela", "TelaCheia", TelaCheia);
        arquivo.SetValue("tela", "Largura", Tamanho.X);
        Controles.Grava(arquivo);

        // Como o save: um temporário e só então a troca
        try
        {
            File.WriteAllText(Caminho + ".tmp", arquivo.EncodeToText());
            File.Move(Caminho + ".tmp", Caminho, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        _mudou = false;
        return true;
    }
}
