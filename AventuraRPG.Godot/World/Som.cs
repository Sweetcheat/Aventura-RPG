using System;
using System.Collections.Generic;
using Godot;

/* Sons curtos do jogo, sintetizados por código na primeira vez que tocam
   (sem arquivos de áudio: funcionam sem os packs). Só apresentação: quem
   toca um som apenas reage ao que o Motor decidiu. */
public static class Som
{
    private const int Taxa = 22050;
    private static readonly Dictionary<string, AudioStreamWav> Gerados = new();
    private static readonly Random Sorteio = new();

    // Os sons disponíveis e a duração de cada um (s)
    public static readonly Dictionary<string, float> Duracoes = new()
    {
        ["golpe"] = 0.16f,   // a arma cortando o ar
        ["acerto"] = 0.14f,  // o golpe acertou
        ["dano"] = 0.2f,     // o jogador foi ferido
        ["derrota"] = 0.4f,  // o inimigo caiu
        ["moeda"] = 0.22f,   // ouro ou loot recebido
        ["passo"] = 0.05f,   // um passo
        ["quest"] = 0.7f,    // quest concluída
    };

    // Toca o som (variacao: desvio aleatório de altura, para não repetir igual)
    public static void Toca(Node pai, string nome, float volumeDb = 0f, float variacao = 0f)
    {
        if (!Gerados.TryGetValue(nome, out var som))
            Gerados[nome] = som = Gera(nome);
        var tocador = new AudioStreamPlayer
        {
            Stream = som,
            VolumeDb = volumeDb,
            PitchScale = 1f + variacao * (float)(Sorteio.NextDouble() * 2 - 1),
        };
        pai.AddChild(tocador);
        tocador.Finished += tocador.QueueFree;
        tocador.Play();
    }

    public static AudioStreamWav Gera(string nome)
    {
        int n = (int)(Duracoes[nome] * Taxa);
        var amostras = new float[n];
        var ruido = new Random(n); // semente fixa: o mesmo som a cada execução
        float filtrado = 0f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Taxa, u = (float)i / n;
            float branco = (float)(ruido.NextDouble() * 2 - 1);
            float v;
            switch (nome)
            {
                case "golpe": // ruído com filtro que abre e fecha
                    filtrado += (branco - filtrado) * (0.05f + 0.35f * Mathf.Sin(Mathf.Pi * u));
                    v = filtrado * Mathf.Sin(Mathf.Pi * u) * 1.4f;
                    break;
                case "acerto": // baque grave que cai de altura, com estalo
                case "dano":
                    float grave = nome == "acerto" ? 150f : 95f;
                    fase += Mathf.Tau * grave * (1f - 0.5f * u) / Taxa;
                    v = Mathf.Sin(fase) * (1f - u) * (1f - u) + (t < 0.02f ? branco * 0.6f : 0f);
                    if (nome == "dano")
                        v = Mathf.Clamp(v * 1.6f, -0.8f, 0.8f);
                    break;
                case "derrota": // sopro de poeira e um tom que desce
                    filtrado += (branco - filtrado) * 0.12f * (1f - u);
                    fase += Mathf.Tau * Mathf.Lerp(420f, 140f, u) / Taxa;
                    v = (filtrado * 1.5f + Mathf.Sin(fase) * 0.4f) * (1f - u);
                    break;
                case "moeda": // dois toques agudos
                    float nota = t < 0.06f ? 1320f : 1760f;
                    fase += Mathf.Tau * nota / Taxa;
                    v = Mathf.Sign(Mathf.Sin(fase)) * 0.25f * Mathf.Exp(-(t < 0.06f ? t : t - 0.06f) * 18f);
                    break;
                case "passo": // ruído abafado e curto
                    filtrado += (branco - filtrado) * 0.08f;
                    v = filtrado * 2.5f * (1f - u);
                    break;
                default: // "quest": arpejo ascendente (dó, mi, sol, dó)
                    float[] notas = { 523f, 659f, 784f, 1047f };
                    int k = Math.Min((int)(t / 0.09f), notas.Length - 1);
                    fase += Mathf.Tau * notas[k] / Taxa;
                    float inicio = k * 0.09f;
                    v = (2f / Mathf.Pi) * Mathf.Asin(Mathf.Sin(fase)) * 0.4f * Mathf.Exp(-(t - inicio) * (k == 3 ? 4f : 10f));
                    break;
            }

            // entrada e saída suaves, sem estalos
            amostras[i] = v * Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / 40f);
        }

        var dados = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            short s = (short)(Mathf.Clamp(amostras[i], -1f, 1f) * 30000f);
            dados[2 * i] = (byte)(s & 0xff);
            dados[2 * i + 1] = (byte)((s >> 8) & 0xff);
        }

        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Taxa, Stereo = false, Data = dados };
    }
}
