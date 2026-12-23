using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/* Música original, composta aqui como texto e sintetizada por código (sem
   arquivos de áudio): um tema por região (AreaLocal.Musica), tocado em laço.
   Na troca de região um tema some enquanto o outro surge. A síntese leva uma
   fração de segundo e roda fora do quadro do jogo; o tema fica guardado. */
public partial class Musica : Node
{
    private const int Taxa = 22050;
    private const float Transicao = 0.4f; // volume (0..1) por segundo
    private const float VolumeDb = -9f;

    // Calada nas preferências, some aos poucos e para de tocar
    private static bool Ligada => Preferencias.Audivel(Canal.Musica);

    private readonly Dictionary<string, Task<byte[]>> _sinteses = new();
    private readonly Dictionary<string, AudioStreamPlayer> _tocadores = new();
    private readonly Dictionary<string, float> _volumes = new();

    // Volume atual de um tema (0 = calado)
    public float Volume(string tema) => _volumes.GetValueOrDefault(tema);

    // Um tema: andamento (batidas por minuto), batidas por compasso, um acorde
    // por compasso, a melodia ("nota:batidas", "-" = pausa) e os instrumentos.
    // O tema passa duas vezes; a melodia só entra na segunda
    private record Tema(float Andamento, int Compasso, string Acordes, string Melodia, string Dedilhado, string Solo, float Fundo);

    private const string AcordesPovoado = "G Em C D G Em Am D C G Am Em C D G G";
    private const string MelodiaPovoado =
        "D5:2 B4:1 G4:2 B4:1 E5:1.5 D5:.5 C5:1 A4:3 B4:2 D5:1 E5:2 G5:1 E5:1 C5:1 A4:1 D5:3 " +
        "E5:2 G5:1 D5:2 B4:1 C5:1 B4:1 A4:1 B4:3 C5:1 D5:1 E5:1 F#5:1 E5:1 D5:1 G4:3 -:3";

    private static readonly Dictionary<string, Tema> Temas = new()
    {
        // Tela de título: o motivo do povoado, em tom menor e sem pressa — a casa
        // lembrada de longe
        ["titulo"] = new(66, 3, "Em C G D Em C Am B Em G D A C Am B Em",
            "B4:2 G4:1 E4:2 G4:1 D5:1.5 C5:.5 B4:1 A4:3 B4:2 D5:1 E5:2 G5:1 E5:1 C5:1 A4:1 B4:3 " +
            "E5:2 B4:1 D5:2 B4:1 A4:1 D5:1 F#5:1 E5:3 E5:1 D5:1 C5:1 C5:1 B4:1 A4:1 F#4:2 B4:1 E4:3", "alaude", "flauta", 0.16f),
        // O mesmo tema na rua (flauta) e em casa (só o alaúde, mais lento)
        ["povoado"] = new(92, 3, AcordesPovoado, MelodiaPovoado, "alaude", "flauta", 0.05f),
        ["lar"] = new(74, 3, AcordesPovoado, MelodiaPovoado, "alaude", "alaude", 0.07f),
        ["campo"] = new(138, 3, "D D C G D Bm C D G G D D C G A D",
            "A4:1 D5:1 E5:1 F#5:2 D5:1 E5:1 D5:1 C5:1 B4:2 G4:1 A4:1 D5:1 E5:1 F#5:1 E5:1 D5:1 E5:1 C5:1 E5:1 D5:3 " +
            "G5:2 F#5:1 E5:1 D5:1 B4:1 F#5:2 E5:1 D5:1 B4:1 A4:1 C5:1 D5:1 E5:1 D5:1 B4:1 G4:1 A4:1 B4:1 C#5:1 D5:3",
            "alaude", "flauta", 0.03f),
        ["alquimia"] = new(66, 4, "Em A Em C G A Bm Em",
            "B4:3 C#5:1 E5:4 G4:2 B4:2 B4:1.5 A4:.5 G4:2 D5:3 B4:1 C#5:4 F#4:2 D5:2 E4:4", "sino", "sino", 0.12f),
        ["vigia"] = new(62, 4, "Am F G Am Dm Am E Am",
            "A3:3 C4:1 C4:2 A3:2 B3:3 D4:1 C4:4 D4:2 F4:2 E4:4 E4:2 D4:1 B3:1 A3:4", "alaude", "trompa", 0.12f),
        ["mata"] = new(48, 4, "Em Em F Em Em Bb F Em",
            "-:2 B4:2 -:4 C5:2 -:2 -:4 -:3 E4:1 A#4:4 F4:3 -:1 E4:4", "nenhum", "sino", 0.3f),
        // O motivo do povoado, partido: anda, para, e não chega a resolver
        ["estrada"] = new(76, 4, "Am G F Em Am C Dm E F G Am Am Dm F E Am",
            "E4:3 C4:1 D4:3 -:1 A4:2 G4:1 F4:1 E4:4 A4:1.5 B4:.5 C5:2 E5:3 -:1 D5:2 A4:2 B4:4 " +
            "C5:2 A4:2 B4:2 D5:2 C5:3 B4:1 A4:4 F4:2 A4:2 C5:3 A4:1 G#4:4 A4:2 -:2", "alaude", "trompa", 0.14f),
        ["pouso"] = new(70, 3, "C G Am F C G F C F C Dm G Am F G C",
            "E4:2 G4:1 D4:3 C4:1 E4:1 A4:1 A4:2 G4:1 G4:3 B4:2 D5:1 C5:1 A4:1 F4:1 G4:3 " +
            "A4:2 C5:1 G4:3 F4:1 A4:1 D5:1 B4:3 C5:2 E5:1 A4:3 B4:1 G4:1 D4:1 E4:3", "alaude", "flauta", 0.1f),
        ["brejo"] = new(54, 4, "Dm Bb Dm A Gm Dm Bb A",
            "-:1 D4:2 F4:1 F4:3 -:1 A4:1 G#4:1 A4:2 E4:4 -:2 A#4:2 A4:3 -:1 D5:2 A#4:2 C#5:3 -:1", "nenhum", "flauta", 0.26f),
        // Campanário depois do sino: o tema do povoado, em sinos
        ["campanario"] = new(60, 3, AcordesPovoado, MelodiaPovoado, "nenhum", "sino", 0.14f),
        // A Ladeira: uma melodia que desce, nota a nota, como a corda
        ["ladeira"] = new(66, 3, "Am Em F C Dm Am E E Am G F Em Dm F E Am",
            "E5:2 C5:1 B4:2 G4:1 A4:3 G4:2 -:1 F4:1 A4:1 D5:1 C5:3 B4:2 G#4:1 B4:3 A4:1 " +
            "C5:1 E5:1 D5:2 B4:1 C5:2 A4:1 G4:3 F4:1 E4:1 D4:1 A4:2 C5:1 B4:3 A4:3", "alaude", "flauta", 0.2f),
        // O Farol: a luz de Quitéria em notas, curto, curto, comprido
        ["farol"] = new(72, 3, "G D Em C G D C C Em Bm C G Am D G G",
            "G4:.5 G4:.5 D5:2 F#4:.5 F#4:.5 D5:2 B4:2 G4:1 E4:3 G4:.5 G4:.5 D5:2 F#5:2 E5:1 E5:1 D5:1 C5:1 G4:3 " +
            "B4:.5 B4:.5 G5:2 F#5:2 D5:1 E5:1 C5:1 G4:1 B4:3 C5:1 B4:1 A4:1 A4:.5 A4:.5 D5:2 G4:3 -:3", "alaude", "flauta", 0.1f),
        // A Ribeira: vidro sobre água; a segunda metade é a primeira, refletida
        ["ribeira"] = new(56, 4, "Dm Bb Gm A Dm F Gm A",
            "A5:1 F5:1 D5:2 D5:1 F5:1 A#5:2 G5:3 D5:1 E5:4 " +
            "F5:1 E5:1 D5:2 C5:3 A4:1 A#4:2 D5:2 C#5:4", "sino", "sino", 0.2f),
        // A Ponte: a marcha de uma guarda que ninguém rendeu
        ["arcos"] = new(84, 4, "Dm Dm Bb C Dm Gm A A Dm F C Bb Gm Dm A Dm",
            "D4:2 D4:1 E4:1 F4:3 D4:1 F4:2 A#4:2 G4:4 A4:2 F4:1 A4:1 G4:3 A#4:1 A4:2 C#5:2 " +
            "A4:4 D5:2 A4:2 C5:3 A4:1 G4:2 E4:2 F4:4 G4:2 A#4:2 A4:2 F4:2 E4:2 C#4:2 D4:4", "alaude", "trompa", 0.18f),
        // O Alto da Vigia: quase nada, à espera
        ["alto"] = new(50, 4, "Em C G D",
            "-:4 B4:2 -:2 -:2 D5:2 -:4", "nenhum", "flauta", 0.24f),
        // A Cidade: o tema do povoado, do tamanho de um lugar que não acaba
        ["cidade"] = new(63, 3, "D Bm F#m G D Bm Em A G D Em Bm Em G A D",
            "A4:2 F#4:1 D4:2 F#4:1 C#5:1.5 B4:.5 A4:1 G4:3 A4:2 D5:1 F#5:2 D5:1 G5:1 E5:1 B4:1 C#5:3 D5:2 " +
            "B4:1 F#5:2 D5:1 G5:1 F#5:1 E5:1 D5:3 E5:1 B4:1 G4:1 B4:1 D5:1 G5:1 E5:2 C#5:1 D5:3", "sino", "trompa", 0.24f),
        // A Soleira: o tema da Cidade de perto, com passos dentro; a segunda metade hesita
        ["soleira"] = new(96, 3, "D Bm G A D F#m G A Bm G D A G Em A D",
            "A4:1 F#4:1 A4:1 D5:2 B4:1 B4:1 D5:1 G4:1 A4:2 C#5:1 D5:1 E5:1 F#5:1 C#5:2 A4:1 B4:1 G4:1 B4:1 C#5:2 -:1 " +
            "D5:2 B4:1 G4:1 B4:1 D5:1 F#5:2 D5:1 E5:2 -:1 D5:1 B4:1 G4:1 E4:1 G4:1 B4:1 A4:1 B4:1 C#5:1 D5:3", "alaude", "flauta", 0.08f),
        // A Estalagem: a mesma casa de sempre, em outro lugar
        ["estalagem"] = new(68, 3, "D G D A Bm G A D",
            "F#4:2 A4:1 B4:2 G4:1 A4:2 F#4:1 E4:3 D4:1 F#4:1 B4:1 B4:1 G4:1 D5:1 C#5:2 A4:1 D5:3", "alaude", "alaude", 0.09f),
        // Os Ofícios: marteladas em compasso, cada um no seu tempo
        ["oficios"] = new(116, 4, "D D G A Bm G A D",
            "D5:1 A4:1 D5:1 F#5:1 E5:1 D5:1 A4:2 B4:1 D5:1 G5:1 D5:1 C#5:2 E5:2 D5:1 F#5:1 B4:1 D5:1 B4:1 G4:1 B4:2 A4:1 C#5:1 E5:1 C#5:1 D5:3 -:1", "alaude", "sino", 0.05f),
        // A Rua das Candeias: a frase do Farol, tocada por quem não sabe o que ela diz
        ["candeias"] = new(58, 4, "Bm G Em F# Bm Em C F#",
            "F#4:.5 F#4:.5 B4:2 -:1 -:2 G4:.5 G4:.5 B4:1 E4:4 A#4:2 -:2 F#4:.5 F#4:.5 D5:2 -:1 -:1 B4:1 G4:2 E4:3 -:1 F#4:3 -:1", "nenhum", "sino", 0.26f),
    };

    public static IEnumerable<string> Nomes => Temas.Keys;

    public void Atualiza(string atual, double delta)
    {
        if (atual != "" && !_sinteses.ContainsKey(atual)) // vazio: silêncio
            _sinteses[atual] = Task.Run(() => Sintetiza(atual));

        foreach (var (nome, sintese) in _sinteses)
        {
            float volume = Mathf.MoveToward(Volume(nome), Ligada && nome == atual ? 1f : 0f, Transicao * (float)delta);
            if (volume == Volume(nome) || !sintese.IsCompletedSuccessfully)
                continue;

            if (!_tocadores.TryGetValue(nome, out var tocador))
            {
                _tocadores[nome] = tocador = new AudioStreamPlayer { Stream = Som(sintese.Result), Bus = "Musica" };
                AddChild(tocador);
            }
            _volumes[nome] = volume;
            tocador.VolumeDb = VolumeDb + Mathf.LinearToDb(Mathf.Max(volume, 0.0001f));
            if (volume <= 0f)
                tocador.Stop();
            else if (!tocador.Playing)
                tocador.Play();
        }
    }

    private static AudioStreamWav Som(byte[] dados) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = Taxa,
        Stereo = true,
        Data = dados,
        LoopMode = AudioStreamWav.LoopModeEnum.Forward,
        LoopEnd = dados.Length / 4,
    };

    // O tema pronto: 16 bits, estéreo. Notas e ecos que passam do fim voltam
    // ao começo, então o laço não tem emenda
    public static byte[] Sintetiza(string nome)
    {
        var tema = Temas[nome];
        var acordes = tema.Acordes.Split(' ');
        float batida = 60f / tema.Andamento;
        int batidas = acordes.Length * tema.Compasso;
        int n = (int)(2 * batidas * batida * Taxa);
        var seco = new float[n];
        var sorteio = new Random(nome.Length * 104729);

        for (int volta = 0; volta < 2; volta++)
        {
            float inicio = volta * batidas;
            for (int c = 0; c < acordes.Length; c++)
            {
                var notas = Acorde(acordes[c]);
                float compasso = inicio + c * tema.Compasso;
                foreach (int nota in notas)
                    Toca(seco, "fundo", nota - 12, compasso * batida, tema.Compasso * batida, tema.Fundo, sorteio);
                if (tema.Dedilhado == "nenhum")
                    continue;

                // Dedilhado: o baixo na cabeça do compasso e o acorde em colcheias
                int[] ordem = { 0, 2, 1, 2, 0, 2, 1, 2 };
                Toca(seco, tema.Dedilhado, notas[0] - 12, compasso * batida, 2f, 0.3f, sorteio);
                for (int k = 1; k < tema.Compasso * 2; k++)
                    Toca(seco, tema.Dedilhado, notas[ordem[k]] + (k % 4 == 2 ? 12 : 0), (compasso + k * 0.5f) * batida, 1.6f,
                        (k % 2 == 0 ? 0.17f : 0.11f) * (0.85f + 0.3f * (float)sorteio.NextDouble()), sorteio);
            }
        }

        float posicao = batidas;
        foreach (var texto in tema.Melodia.Split(' '))
        {
            var partes = texto.Split(':');
            float duracao = float.Parse(partes[1], System.Globalization.CultureInfo.InvariantCulture);
            if (partes[0] != "-")
                Toca(seco, tema.Solo, Nota(partes[0]), posicao * batida, duracao * batida, 0.24f, sorteio);
            posicao += duracao;
        }

        // Sala: ecos curtos, diferentes em cada ouvido
        var dados = new byte[n * 4];
        int[][] ecos = { new[] { 1709, 3301, 5113, 8017 }, new[] { 1973, 3643, 4703, 8887 } };
        var saida = new float[2 * n];
        for (int i = 0; i < n; i++)
            for (int lado = 0; lado < 2; lado++)
            {
                float v = seco[i];
                for (int e = 0; e < 4; e++)
                    v += seco[(i - ecos[lado][e] + n) % n] * (0.3f - 0.06f * e);
                saida[2 * i + lado] = v;
            }
        // Mesmo volume médio em todos os temas, sem estourar nos picos
        float media = Mathf.Sqrt(saida.Average(v => v * v));
        float ganho = Mathf.Min(0.8f / saida.Max(Mathf.Abs), 0.12f / media);
        for (int i = 0; i < saida.Length; i++)
        {
            short s = (short)(saida[i] * ganho * short.MaxValue);
            dados[2 * i] = (byte)(s & 0xff);
            dados[2 * i + 1] = (byte)((s >> 8) & 0xff);
        }
        return dados;
    }

    // Nota em semitons (MIDI): "C4" = 60
    private static int Nota(string nome)
    {
        int altura = "C D EF G A B".IndexOf(nome[0]);
        if (nome[1] == '#')
            altura++;
        return altura + 12 * (nome[^1] - '0' + 1);
    }

    // As três notas de um acorde ("Em", "G", "Bb"), a partir da oitava 3
    private static int[] Acorde(string nome)
    {
        bool menor = nome.EndsWith('m');
        int baixo = Nota(nome[0] + "3") - (nome.Length < 2 ? 0 : nome[1] == 'b' ? 1 : nome[1] == '#' ? -1 : 0);
        return new[] { baixo, baixo + (menor ? 3 : 4), baixo + 7 };
    }

    // Soma uma nota ao tema, dando a volta no fim do laço
    private static void Toca(float[] destino, string instrumento, int nota, float inicio, float duracao, float volume, Random sorteio)
    {
        float frequencia = 440f * Mathf.Pow(2f, (nota - 69) / 12f);
        int primeiro = (int)(inicio * Taxa);
        float cauda = instrumento switch { "sino" => 2.4f, "alaude" => 1.2f, "fundo" => 0.8f, _ => 0.12f };
        int total = (int)((duracao + cauda) * Taxa);

        // Alaúde: corda pulsada (Karplus-Strong), um ruído que circula e abafa
        if (instrumento == "alaude")
        {
            // O filtro mistura cada amostra com a vizinha: abafa menos nas
            // agudas, que senão morreriam cedo, e atrasa a volta em (1 - brilho)
            float brilho = Mathf.Clamp(0.5f + frequencia / 1600f, 0.5f, 0.9f);
            float periodo = Taxa / frequencia - (1f - brilho);
            int volta = (int)periodo;
            float fracao = periodo - volta, suave = 0f, energia = 0f;
            var corda = new float[total + volta + 3]; // a excitação e, depois dela, a nota
            int inicioNota = volta + 3;
            for (int i = 0; i < inicioNota; i++)
            {
                corda[i] = suave += ((float)sorteio.NextDouble() * 2f - 1f - suave) * 0.5f;
                energia += corda[i] * corda[i];
            }
            float forca = 0.33f / Mathf.Sqrt(energia / inicioNota);
            for (int i = 0; i < inicioNota; i++)
                corda[i] *= forca;
            for (int i = inicioNota; i < corda.Length; i++)
            {
                float perto = Mathf.Lerp(corda[i - volta - 1], corda[i - volta], brilho);
                float longe = Mathf.Lerp(corda[i - volta - 2], corda[i - volta - 1], brilho);
                corda[i] = 0.997f * Mathf.Lerp(perto, longe, fracao);
                float fim = Mathf.Min(1f, (corda.Length - i) / (0.4f * Taxa));
                destino[(primeiro + i - inicioNota) % destino.Length] += corda[i] * volume * 1.8f * fim;
            }
            return;
        }

        float fase = 0f, sopro = 0f;
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / Taxa, v;
            switch (instrumento)
            {
                case "flauta": // quase um seno, com vibrato que cresce e um sopro
                    fase += Mathf.Tau * frequencia * (1f + 0.005f * Mathf.Min(1f, t * 2f) * Mathf.Sin(Mathf.Tau * 5.2f * t)) / Taxa;
                    sopro += ((float)sorteio.NextDouble() * 2f - 1f - sopro) * 0.3f;
                    v = (Mathf.Sin(fase) + 0.22f * Mathf.Sin(2f * fase) + 0.06f * Mathf.Sin(3f * fase) + 0.05f * sopro)
                        * Mathf.Min(1f, t / 0.05f) * Mathf.Clamp((duracao + cauda - t) / cauda, 0f, 1f);
                    break;
                case "sino": // parciais inarmônicas que morrem em tempos diferentes
                    fase = Mathf.Tau * frequencia * t;
                    v = (Mathf.Sin(fase) * Mathf.Exp(-t * 1.6f) + 0.4f * Mathf.Sin(2.76f * fase) * Mathf.Exp(-t * 4f)
                        + 0.2f * Mathf.Sin(5.4f * fase) * Mathf.Exp(-t * 9f)) * Mathf.Min(1f, t / 0.004f)
                        * Mathf.Clamp((duracao + cauda - t) / 0.5f, 0f, 1f);
                    break;
                case "trompa": // harmônicos que se abrem com o sopro
                    fase += Mathf.Tau * frequencia / Taxa;
                    float abre = Mathf.Min(1f, t / 0.18f);
                    v = (Mathf.Sin(fase) + 0.5f * abre * Mathf.Sin(2f * fase) + 0.3f * abre * abre * Mathf.Sin(3f * fase) + 0.12f * abre * Mathf.Sin(4f * fase))
                        * 0.7f * abre * Mathf.Clamp((duracao + cauda - t) / cauda, 0f, 1f);
                    break;
                default: // "fundo": dois tons quase iguais, que surgem e somem devagar
                    fase = Mathf.Tau * frequencia * t;
                    v = (Mathf.Sin(fase) + Mathf.Sin(fase * 1.004f + 1f) + 0.3f * Mathf.Sin(2.002f * fase)) * 0.5f
                        * Mathf.Min(1f, t / 0.7f) * Mathf.Clamp((duracao + cauda - t) / cauda, 0f, 1f);
                    break;
            }
            destino[(primeiro + i) % destino.Length] += v * volume;
        }
    }
}
