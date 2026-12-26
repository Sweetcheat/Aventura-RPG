using System;
using System.Collections.Generic;
using Godot;

/* Sons do jogo, sintetizados por código na primeira vez que tocam (sem
   arquivos de áudio: funcionam sem os packs): efeitos curtos e laços de
   ambiente (ver Ambiencia). Só apresentação: quem toca um som apenas reage ao
   que o Motor decidiu. */
public static class Som
{
    private const int Taxa = 22050;
    private static readonly Dictionary<string, AudioStreamWav> Gerados = new();
    private static readonly Random Sorteio = new();

    // Os sons disponíveis e a duração de cada um (s)
    public static readonly Dictionary<string, float> Duracoes = new()
    {
        ["golpe"] = 0.16f,   // a arma cortando o ar
        ["giro"] = 0.34f,    // habilidades (Fase 19-C): a lâmina que dá a volta
        ["estocada"] = 0.22f, // a lança que sai reta
        ["impacto"] = 0.3f,  // madeira num corpo
        ["aparo"] = 0.45f,   // aço que apara aço
        ["erguer"] = 0.12f,  // escudos (Fase 22-A.1): a correia que estica
        ["bloqueio_madeira"] = 0.26f,
        ["bloqueio_metal"] = 0.34f,
        ["bloqueio_vidro"] = 0.36f,
        ["bloqueio_magico"] = 0.4f, // luz ou som que se abre em volta dele
        ["guarda_rompida"] = 0.55f,
        ["puxar"] = 0.3f,    // arcos (Fase 22-A.2): a madeira que verga
        ["flecha"] = 0.24f,  // a corda se solta
        ["flecha_corpo"] = 0.12f,
        ["cravou"] = 0.2f,   // na madeira ou na pedra
        ["leque"] = 0.32f,   // três cordas numa
        ["perfurante"] = 0.42f,
        ["conjurar"] = 0.4f, // cajados (Fase 22-B.1): um tom que se junta
        ["dardo"] = 0.22f,   // e que se solta
        ["dardo_corpo"] = 0.18f,
        ["orbe"] = 0.5f,
        ["orbe_corpo"] = 0.45f,
        ["pulso"] = 0.6f,
        ["barreira"] = 0.6f,
        ["barreira_quebra"] = 0.5f,
        ["badalada"] = 0.9f, // o martelo no chão, e o bronze que responde
        ["brado"] = 0.6f,    // um grito, sem palavra
        ["acerto"] = 0.14f,  // o golpe acertou
        ["dano"] = 0.2f,     // o jogador foi ferido
        ["derrota"] = 0.4f,  // o inimigo caiu
        ["moeda"] = 0.22f,   // ouro ou loot recebido
        ["passo_grama"] = 0.08f,   // passos, conforme o chão (AreaLocal.Superficie)
        ["passo_terra"] = 0.07f,
        ["passo_pedra"] = 0.07f,
        ["passo_madeira"] = 0.09f,
        ["quest"] = 0.7f,    // quest concluída
        ["guincho"] = 0.18f, // o Rato percebeu o jogador
        ["silvo"] = 0.5f,    // a Cobra
        ["chiado"] = 0.6f,   // a Aranha gigante
        ["bote"] = 0.22f,    // mordida de um inimigo
        ["gole"] = 0.5f,     // poção bebida
        ["nivel"] = 1.1f,    // o jogador subiu de nível
        ["negado"] = 0.35f,  // passagem recusada
        ["selo"] = 0.45f,    // Passe de Aventureiro aceito
        ["toque"] = 0.06f,   // escolha num menu
        ["esquiva"] = 0.24f, // o rolamento
        ["coaxo"] = 0.4f,    // o Sapo percebeu o jogador
        ["papo"] = 0.7f,     // enche o papo: vai cuspir
        ["cuspe"] = 0.2f,    // o projétil sai
        ["respingo"] = 0.22f, // e se desfaz
        ["rosnado"] = 0.55f, // o Lobo percebeu o jogador
        ["uivo"] = 1.5f,     // a Loba Branca
        ["arrasto"] = 0.7f,  // o Oco: pano no chão
        ["sussurro"] = 0.9f, // o Eco e a Sineira: uma voz sem palavras
        ["zumbido"] = 0.8f,  // o Eco junta som
        ["onda"] = 0.45f,    // e o solta
        ["pancada"] = 0.45f, // golpe pesado no chão
        ["bau"] = 0.4f,      // a tampa range
        ["papel"] = 0.3f,    // uma folha
        ["tranca"] = 0.6f,   // a barra de madeira
        ["vestir"] = 0.35f,  // couro e fivela
        ["trocar"] = 0.22f,  // uma arma volta à bainha, a outra sai
        ["descanso"] = 1.6f, // o fogo e um acorde calmo
        ["queda"] = 1.5f,    // o jogador cai: um baque e duas notas que se apagam
        ["sino"] = 6f,       // o sino de Campanário
        ["sino_longe"] = 5f, // e a resposta
        ["asas"] = 0.4f,     // a Traça: papel que bate no ar
        ["armadura"] = 0.55f, // o Vigia e o Alferes: placas sem ninguém dentro
        ["vidro"] = 0.6f,    // o Reflexo some e volta
        ["luz"] = 1.5f,      // o Acendedor acode alguém: um tom que se acende
        ["faisca"] = 0.3f,   // ou atira
        ["giro_espelho"] = 1.4f, // a moldura range, e a luz a encontra
        ["janelas"] = 5.5f,  // a Cidade se acende, janela a janela
        ["apaga"] = 1.6f,    // e se apaga, depressa demais
        ["campanula"] = 0.8f, // o latão do Apagador se fecha no chão
        ["matraca"] = 0.55f, // madeira que estala: hora de apagar
        ["forja"] = 0.75f,   // oficinas (Fase 21-B): três marteladas na bigorna
        ["caldeirao"] = 0.7f, // o caldo que ferve
        ["lapidar"] = 0.6f,  // uma lima curta, e o cristal que responde
    };

    // Laços de ambiente e a duração de cada um (s)
    public static readonly Dictionary<string, float> Lacos = new()
    {
        ["agua"] = 6f,      // rio (alto) ou fonte (baixo)
        ["vento"] = 8f,
        ["insetos"] = 5f,   // grilos
        ["passaros"] = 9f,
        ["fogo"] = 5f,
        ["gente"] = 10f,    // a rua cheia, sem que se entenda uma palavra
        ["mata"] = 12f,     // o fundo grave da Floresta, com a coruja ao longe
    };

    // Os efeitos chegam abafados, como se o ar os engolisse (Campanário)
    public static void Abafa(bool sim)
    {
        int canal = AudioServer.GetBusIndex("Efeitos");
        if (AudioServer.GetBusEffectCount(canal) == 0)
        {
            if (!sim)
                return;
            AudioServer.AddBusEffect(canal, new AudioEffectLowPassFilter { CutoffHz = 900f });
        }
        AudioServer.SetBusEffectEnabled(canal, 0, sim);
    }

    // Toca o som (variacao: desvio aleatório de altura, para não repetir igual)
    // O mesmo som duas vezes no mesmo instante só soma volume: toca uma
    private const ulong Intervalo = 35;

    // As medições da arena correm mais rápido que o relógio: os sons, que não,
    // se acumulariam
    public static bool Desligado { get; set; }
    private static readonly Dictionary<string, ulong> Tocados = new();

    public static void Toca(Node pai, string nome, float volumeDb = 0f, float variacao = 0f)
    {
        ulong agora = Time.GetTicksMsec();
        if (Desligado || Tocados.TryGetValue(nome, out ulong antes) && agora - antes < Intervalo)
            return;
        Tocados[nome] = agora;
        var tocador = new AudioStreamPlayer
        {
            Stream = Obtem(nome),
            Bus = "Efeitos",
            VolumeDb = volumeDb,
            PitchScale = 1f + variacao * (float)(Sorteio.NextDouble() * 2 - 1),
        };
        pai.AddChild(tocador);
        tocador.Finished += tocador.QueueFree;
        tocador.Play();
    }

    // O som pronto para tocar (sintetizado só uma vez)
    public static AudioStreamWav Obtem(string nome)
    {
        if (!Gerados.TryGetValue(nome, out var som))
            Gerados[nome] = som = Lacos.ContainsKey(nome) ? GeraLaco(nome) : Gera(nome);
        return som;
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
            float v, v0 = 0f;
            switch (nome)
            {
                case "golpe": // ruído com filtro que abre e fecha
                    filtrado += (branco - filtrado) * (0.05f + 0.35f * Mathf.Sin(Mathf.Pi * u));
                    v = filtrado * Mathf.Sin(Mathf.Pi * u) * 1.1f;
                    break;
                case "acerto": // baque grave que cai de altura, com estalo
                case "dano":
                    float grave = nome == "acerto" ? 150f : 95f;
                    fase += Mathf.Tau * grave * (1f - 0.5f * u) / Taxa;
                    v = Mathf.Sin(fase) * (1f - u) * (1f - u) * 0.75f + (t < 0.02f ? branco * 0.2f : 0f);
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
                case "passo_grama": // folhas: ruído claro que abre e fecha
                    filtrado += (branco - filtrado) * 0.45f;
                    v = filtrado * 0.7f * Mathf.Sin(Mathf.Pi * u) * (1f - u);
                    break;
                case "passo_terra": // ruído abafado e curto
                    filtrado += (branco - filtrado) * 0.1f;
                    v = filtrado * 1.6f * (1f - u);
                    break;
                case "passo_pedra": // sola na pedra: estalo seco e um toque médio
                    filtrado += (branco - filtrado) * 0.3f;
                    v = filtrado * Mathf.Exp(-t * 90f) * 1.3f + Mathf.Sin(Mathf.Tau * 320f * t) * 0.35f * Mathf.Exp(-t * 80f);
                    break;
                case "passo_madeira": // tábua oca
                    filtrado += (branco - filtrado) * 0.12f;
                    v = filtrado * Mathf.Exp(-t * 60f) + Mathf.Sin(Mathf.Tau * 165f * t) * 0.6f * Mathf.Exp(-t * 45f);
                    break;
                case "guincho": // dois guinchos agudos
                    fase += Mathf.Tau * (1900f + 900f * Mathf.Sin(Mathf.Tau * 2f * u)) / Taxa;
                    v = Mathf.Sin(fase) * 0.45f * Mathf.Abs(Mathf.Sin(Mathf.Tau * u)) * (1f - 0.5f * u);
                    break;
                case "silvo": // sopro agudo e contínuo
                    filtrado += (branco - filtrado) * 0.25f;
                    v = (branco - filtrado) * 0.4f * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(u));
                    break;
                case "chiado": // estalos rápidos das quelíceras sobre um ronco
                    filtrado += (branco - filtrado) * 0.35f;
                    fase += Mathf.Tau * Mathf.Lerp(85f, 60f, u) / Taxa;
                    float estalo = Mathf.Exp(-(t * 26f % 1f) * 7f);
                    v = ((branco - filtrado) * 0.7f * estalo + Mathf.Sin(fase + 2f * Mathf.Sin(fase * 0.5f)) * 0.45f) * Mathf.Sin(Mathf.Pi * u);
                    break;
                case "bote": // investida e o fechar da mordida
                    filtrado += (branco - filtrado) * 0.2f;
                    v = filtrado * u * 1.2f * (1f - u) + (t > 0.12f ? (branco * 0.5f + Mathf.Sin(Mathf.Tau * 210f * t)) * 0.6f * Mathf.Exp(-(t - 0.12f) * 45f) : 0f);
                    break;
                case "gole": // três goles que sobem de altura
                    float gole = t % 0.13f;
                    fase += Mathf.Tau * (260f + 90f * (int)(t / 0.13f) + 1500f * gole) / Taxa;
                    v = t < 0.39f ? Mathf.Sin(fase) * 0.5f * Mathf.Sin(Mathf.Pi * gole / 0.13f) : 0f;
                    break;
                case "nivel": // fanfarra: três notas curtas e um acorde aberto
                    int passo = Math.Min((int)(t / 0.11f), 3);
                    float queda = Mathf.Exp(-(t - passo * 0.11f) * (passo == 3 ? 3f : 9f));
                    foreach (float tom in passo < 3 ? new[] { 392f + 131f * passo } : new[] { 523f, 659f, 784f, 1047f })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) + 0.35f * Mathf.Sin(2f * Mathf.Tau * tom * t);
                    v = v0 * queda * (passo == 3 ? 0.14f : 0.35f);
                    break;
                case "giro": // dois sopros emendados, o segundo mais agudo
                    filtrado += (branco - filtrado) * (0.06f + 0.4f * u * Mathf.Abs(Mathf.Sin(Mathf.Tau * u)));
                    v = filtrado * 1.2f * Mathf.Abs(Mathf.Sin(Mathf.Tau * u)) * (1.1f - 0.4f * u);
                    break;
                case "estocada": // sopro curto que sobe, e a ponta que canta
                    filtrado += (branco - filtrado) * (0.1f + 0.5f * u);
                    v = filtrado * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.5f)) + Mathf.Sin(Mathf.Tau * 1900f * t) * 0.14f * Mathf.Exp(-t * 22f);
                    break;
                case "impacto": // baque seco e oco
                    filtrado += (branco - filtrado) * 0.2f;
                    v = Mathf.Sin(Mathf.Tau * (150f - 220f * t) * t) * 0.65f * Mathf.Exp(-t * 20f) + filtrado * 0.6f * Mathf.Exp(-t * 45f);
                    break;
                case "aparo": // estalo e parciais de metal
                    foreach (var (tom, forca) in new[] { (1480f, 0.4f), (2210f, 0.3f), (3370f, 0.18f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) * forca * Mathf.Exp(-t * tom / 220f);
                    v = (v0 + branco * 0.4f * Mathf.Exp(-t * 110f)) * 0.6f;
                    break;
                case "erguer": // um roçar curto
                    filtrado += (branco - filtrado) * 0.3f;
                    v = filtrado * 0.8f * Mathf.Sin(Mathf.Pi * u);
                    break;
                case "bloqueio_madeira": // pancada em tábua grossa, com o aro
                    filtrado += (branco - filtrado) * 0.25f;
                    v = Mathf.Sin(Mathf.Tau * (196f - 160f * t) * t) * 0.6f * Mathf.Exp(-t * 26f) + Mathf.Sin(Mathf.Tau * 412f * t) * 0.25f * Mathf.Exp(-t * 34f) + filtrado * 0.7f * Mathf.Exp(-t * 60f);
                    break;
                case "bloqueio_metal": // chapa, mais surda que uma lâmina
                    foreach (var (tom, forca) in new[] { (640f, 0.4f), (1090f, 0.25f), (1730f, 0.14f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) * forca * Mathf.Exp(-t * tom / 70f);
                    v = v0 * 0.65f + (Mathf.Sin(Mathf.Tau * 130f * t) * 0.35f + branco * 0.25f) * Mathf.Exp(-t * 55f);
                    break;
                case "bloqueio_vidro": // cacos que tinem no couro
                    foreach (var (tom, forca) in new[] { (2350f, 0.22f), (3120f, 0.16f), (4180f, 0.1f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) * forca * Mathf.Exp(-t * 13f);
                    v = v0 + Mathf.Sin(Mathf.Tau * 170f * t) * 0.55f * Mathf.Exp(-t * 32f);
                    break;
                case "bloqueio_magico": // um tom que se abre e some
                    fase += Mathf.Tau * Mathf.Lerp(880f, 420f, u) / Taxa;
                    v = (Mathf.Sin(fase) + 0.4f * Mathf.Sin(fase * 1.5f)) * 0.3f * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(u)) * (1f - u);
                    break;
                case "guarda_rompida": // o baque, e a madeira que cede
                    filtrado += (branco - filtrado) * 0.15f;
                    v = Mathf.Sin(Mathf.Tau * (120f - 70f * t) * t) * 0.7f * Mathf.Exp(-t * 11f) + filtrado * 1.3f * Mathf.Exp(-(t * 9f % 1f) * 6f) * Mathf.Exp(-t * 6f);
                    break;
                case "campanula": // sino sem badalo, abafado pelo próprio chão
                    foreach (var (tom, forca, morre) in new[] { (523f, 0.4f, 6f), (1190f, 0.25f, 9f), (1874f, 0.16f, 14f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) * forca * Mathf.Exp(-t * morre);
                    v = v0 * 0.7f + (Mathf.Sin(Mathf.Tau * 82f * t) + branco * 0.3f) * 0.5f * Mathf.Exp(-t * 26f);
                    break;
                case "matraca": // seis estalos secos, cada vez mais juntos
                    float estala = Mathf.Sqrt(u) * 6f % 1f;
                    v = (branco * 0.5f + Mathf.Sin(Mathf.Tau * 760f * t)) * 0.55f * Mathf.Exp(-estala * 14f) * (1f - 0.5f * u);
                    break;
                case "puxar": // rangido baixo que sobe, em estalos miúdos
                    filtrado += (branco - filtrado) * 0.2f;
                    fase += Mathf.Tau * Mathf.Lerp(90f, 170f, u) / Taxa;
                    v = (filtrado * 0.8f * Mathf.Exp(-(t * 38f % 1f) * 5f) + Mathf.Sin(fase + 2f * Mathf.Sin(fase * 0.5f)) * 0.25f) * Mathf.Sin(Mathf.Pi * u);
                    break;
                case "flecha": // a corda que vibra e o sopro que se afasta
                case "leque":
                case "perfurante":
                    float corda = nome == "perfurante" ? 110f : 165f;
                    filtrado += (branco - filtrado) * (nome == "perfurante" ? 0.35f : 0.5f) * (1f - 0.7f * u);
                    float toque = nome == "leque" ? t % 0.045f : t;
                    v = Mathf.Sin(Mathf.Tau * corda * t + 1.6f * Mathf.Sin(Mathf.Tau * corda * 2f * t)) * 0.45f * Mathf.Exp(-t * 20f)
                        + filtrado * 0.5f * Mathf.Exp(-toque * 14f) * (1f - u)
                        + (nome == "perfurante" ? Mathf.Sin(Mathf.Tau * Mathf.Lerp(1500f, 700f, u) * t) * 0.12f * (1f - u) : 0f);
                    break;
                case "flecha_corpo": // ponta em couro
                    filtrado += (branco - filtrado) * 0.3f;
                    v = Mathf.Sin(Mathf.Tau * (240f - 700f * t) * t) * 0.55f * Mathf.Exp(-t * 34f) + filtrado * 0.6f * Mathf.Exp(-t * 60f);
                    break;
                case "conjurar": // dois tons próximos que sobem juntos
                    fase += Mathf.Tau * Mathf.Lerp(300f, 520f, u * u) / Taxa;
                    v = (Mathf.Sin(fase) + 0.6f * Mathf.Sin(fase * 1.504f)) * 0.3f * u * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.7f));
                    break;
                case "dardo": // um toque de vidro que se afasta
                    fase += Mathf.Tau * Mathf.Lerp(1050f, 480f, Mathf.Sqrt(u)) / Taxa;
                    v = (Mathf.Sin(fase) + 0.3f * Mathf.Sin(fase * 2.01f)) * 0.38f * Mathf.Exp(-t * 13f);
                    break;
                case "dardo_corpo": // e que se quebra
                    fase += Mathf.Tau * Mathf.Lerp(700f, 260f, u) / Taxa;
                    v = Mathf.Sin(fase) * 0.4f * Mathf.Exp(-t * 22f) + branco * 0.22f * Mathf.Exp(-t * 60f);
                    break;
                case "orbe": // fundo, com um zunido que gira
                    fase += Mathf.Tau * Mathf.Lerp(330f, 150f, u) / Taxa;
                    v = Mathf.Sin(fase + 1.4f * Mathf.Sin(fase * 0.5f)) * (0.45f + 0.15f * Mathf.Sin(Mathf.Tau * 18f * t)) * Mathf.Min(1f, t * 60f) * (1f - u);
                    break;
                case "orbe_corpo": // o baque, e lascas que tinem
                    foreach (var (tom, forca) in new[] { (1320f, 0.16f), (1980f, 0.12f), (2790f, 0.08f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t) * forca * Mathf.Exp(-t * 12f);
                    v = v0 + Mathf.Sin(Mathf.Tau * (140f - 90f * t) * t) * 0.6f * Mathf.Exp(-t * 14f) + branco * 0.2f * Mathf.Exp(-t * 50f);
                    break;
                case "pulso": // uma onda grave que se abre
                    filtrado += (branco - filtrado) * 0.08f;
                    fase += Mathf.Tau * Mathf.Lerp(260f, 70f, Mathf.Sqrt(u)) / Taxa;
                    v = (Mathf.Sin(fase) * 0.6f + filtrado * 0.9f) * Mathf.Min(1f, t * 80f) * Mathf.Exp(-t * 5.5f);
                    break;
                case "barreira": // uma quinta que se fecha em volta
                    foreach (var (tom, forca) in new[] { (392f, 0.2f), (588f, 0.17f), (1176f, 0.07f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t * (1f + 0.02f * u)) * forca;
                    v = v0 * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.45f));
                    break;
                case "barreira_quebra":
                    foreach (var (tom, forca) in new[] { (1568f, 0.18f), (2093f, 0.14f), (3322f, 0.09f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * (1f - 0.12f * u) * t) * forca * Mathf.Exp(-t * 9f);
                    v = v0 + branco * 0.35f * Mathf.Exp(-(t * 14f % 1f) * 9f) * Mathf.Exp(-t * 9f);
                    break;
                case "cravou": // estalo seco, e a haste que treme
                    v = branco * 0.4f * Mathf.Exp(-t * 130f) + Mathf.Sin(Mathf.Tau * 410f * t) * 0.5f * Mathf.Exp(-t * 22f) * (0.6f + 0.4f * Mathf.Sin(Mathf.Tau * 46f * t));
                    break;
                case "badalada": // pancada funda e um sino abafado
                    filtrado += (branco - filtrado) * 0.1f;
                    fase += Mathf.Tau * Mathf.Lerp(105f, 36f, Mathf.Sqrt(u)) / Taxa;
                    foreach (var (parcial, forca, morre) in new[] { (1f, 0.3f, 4f), (1.19f, 0.2f, 5f), (2.4f, 0.14f, 8f) })
                        v0 += Mathf.Sin(Mathf.Tau * 196f * parcial * t) * forca * Mathf.Exp(-t * morre);
                    v = (Mathf.Sin(fase) * 0.8f * Mathf.Exp(-t * 7f) + filtrado * Mathf.Exp(-t * 13f) + v0) * 0.6f;
                    break;
                case "brado": // garganta aberta: um tom rouco que sobe e cai
                    filtrado += (branco - filtrado) * 0.3f;
                    fase += Mathf.Tau * (170f + 90f * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.6f))) / Taxa;
                    v = (Mathf.Sin(fase + 1.8f * Mathf.Sin(fase)) * 0.5f + 0.25f * Mathf.Sin(3f * fase) + filtrado * 0.35f) * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.4f));
                    break;
                case "negado": // duas batidas graves da lança no chão
                    float batida = t < 0.16f ? t : t - 0.16f;
                    v = (Mathf.Sin(Mathf.Tau * 110f * batida) + branco * 0.25f * Mathf.Exp(-batida * 120f)) * 0.8f * Mathf.Exp(-batida * 26f);
                    break;
                case "toque": // nó do dedo na madeira
                    v = (Mathf.Sin(Mathf.Tau * 520f * t) + 0.5f * Mathf.Sin(Mathf.Tau * 1180f * t)) * 0.5f * Mathf.Exp(-t * 90f);
                    break;
                case "esquiva": // pano no ar e o rolar no chão
                    filtrado += (branco - filtrado) * (0.08f + 0.22f * (1f - u));
                    v = filtrado * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(u)) * (0.8f + 0.4f * Mathf.Sin(Mathf.Tau * 16f * t));
                    break;
                case "coaxo": // garganta: pulsos graves que sobem e descem
                    fase += Mathf.Tau * (150f + 60f * Mathf.Sin(Mathf.Pi * u)) / Taxa;
                    v = Mathf.Sin(fase + 1.5f * Mathf.Sin(fase * 2f)) * (0.5f + 0.5f * Mathf.Sin(Mathf.Tau * 32f * t)) * Mathf.Sin(Mathf.Pi * u) * 0.7f;
                    break;
                case "papo": // borracha esticando: um tom que sobe
                    fase += Mathf.Tau * Mathf.Lerp(120f, 330f, u * u) / Taxa;
                    v = Mathf.Sin(fase + 0.8f * Mathf.Sin(fase * 0.5f)) * 0.5f * u * (0.8f + 0.2f * Mathf.Sin(Mathf.Tau * 24f * t));
                    break;
                case "cuspe": // estalo úmido e um sopro que desce
                    filtrado += (branco - filtrado) * 0.3f;
                    fase += Mathf.Tau * Mathf.Lerp(520f, 160f, Mathf.Sqrt(u)) / Taxa;
                    v = (Mathf.Sin(fase) * 0.7f + filtrado * 0.5f) * (1f - u) * (1f - u);
                    break;
                case "respingo": // gotas
                    filtrado += (branco - filtrado) * 0.2f;
                    fase += Mathf.Tau * (300f + 500f * (t * 14f % 1f)) / Taxa;
                    v = (filtrado * 0.9f + Mathf.Sin(fase) * 0.35f) * Mathf.Exp(-t * 16f);
                    break;
                case "rosnado": // garganta: pulsos graves e ásperos
                    filtrado += (branco - filtrado) * 0.25f;
                    fase += Mathf.Tau * (78f + 22f * Mathf.Sin(Mathf.Pi * u)) / Taxa;
                    v = (Mathf.Sin(fase + 2.4f * Mathf.Sin(fase)) * 0.6f + filtrado * 0.7f) * (0.6f + 0.4f * Mathf.Sin(Mathf.Tau * 27f * t)) * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(u));
                    break;
                case "uivo": // sobe, sustenta e cai
                    float subida = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 4f)) - 0.45f * Mathf.SmoothStep(0.65f, 1f, u);
                    fase += Mathf.Tau * (330f + 330f * subida + 5f * Mathf.Sin(Mathf.Tau * 5.5f * t)) / Taxa;
                    v = (Mathf.Sin(fase) + 0.3f * Mathf.Sin(2f * fase) + 0.1f * Mathf.Sin(3f * fase)) * 0.4f * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.6f));
                    break;
                case "arrasto": // pano pesado, em dois puxões
                    filtrado += (branco - filtrado) * 0.07f;
                    v = filtrado * 1.8f * Mathf.Abs(Mathf.Sin(Mathf.Tau * u)) * (1f - 0.4f * u);
                    break;
                case "sussurro": // sopro com a forma de sílabas
                    filtrado += (branco - filtrado) * (0.16f + 0.12f * Mathf.Sin(Mathf.Tau * 3.3f * t));
                    v = filtrado * 0.9f * Mathf.Abs(Mathf.Sin(Mathf.Tau * 2.6f * t + 0.6f * Mathf.Sin(9f * t))) * Mathf.Sin(Mathf.Pi * u);
                    break;
                case "zumbido": // dois tons próximos que crescem
                    v = (Mathf.Sin(Mathf.Tau * 415f * t) + Mathf.Sin(Mathf.Tau * (415f + 14f * u) * t)) * 0.3f * u * u;
                    break;
                case "onda": // o tom solto, que desce
                    fase += Mathf.Tau * Mathf.Lerp(620f, 310f, Mathf.Sqrt(u)) / Taxa;
                    v = (Mathf.Sin(fase) + 0.4f * Mathf.Sin(2.76f * fase)) * 0.45f * (1f - u) * (1f - u);
                    break;
                case "pancada": // baque fundo e terra
                    filtrado += (branco - filtrado) * 0.09f;
                    fase += Mathf.Tau * Mathf.Lerp(92f, 38f, Mathf.Sqrt(u)) / Taxa;
                    v = Mathf.Clamp(Mathf.Sin(fase) * 1.5f, -0.76f, 0.76f) * Mathf.Exp(-t * 9f) + filtrado * 0.9f * Mathf.Exp(-t * 14f);
                    break;
                case "bau": // rangido e o baque da tampa
                    fase += Mathf.Tau * (210f + 120f * u + 30f * Mathf.Sin(Mathf.Tau * 19f * t)) / Taxa;
                    v = t < 0.26f ? Mathf.Sin(fase + 2f * Mathf.Sin(fase * 0.5f)) * 0.22f * Mathf.Sin(Mathf.Pi * t / 0.26f)
                        : (Mathf.Sin(Mathf.Tau * 120f * t) * 0.8f + branco * 0.2f) * Mathf.Exp(-(t - 0.26f) * 38f);
                    break;
                case "papel": // folha que se abre
                    filtrado += (branco - filtrado) * 0.5f;
                    v = (branco - filtrado) * 0.45f * Mathf.Abs(Mathf.Sin(Mathf.Tau * 4.5f * t)) * (1f - u);
                    break;
                case "tranca": // madeira que corre e bate
                    filtrado += (branco - filtrado) * 0.14f;
                    v = t < 0.34f ? filtrado * 1.1f * (0.6f + 0.4f * Mathf.Sin(Mathf.Tau * 22f * t))
                        : (Mathf.Sin(Mathf.Tau * 88f * t) + 0.5f * Mathf.Sin(Mathf.Tau * 210f * t)) * 0.7f * Mathf.Exp(-(t - 0.34f) * 22f);
                    break;
                case "vestir": // couro e o clique da fivela
                    filtrado += (branco - filtrado) * 0.2f;
                    v = filtrado * 0.8f * Mathf.Sin(Mathf.Pi * u) + (t > 0.24f ? Mathf.Sin(Mathf.Tau * 2100f * t) * 0.25f * Mathf.Exp(-(t - 0.24f) * 60f) : 0f);
                    break;
                case "trocar": // couro, e o aço que raspa ao sair
                    filtrado += (branco - filtrado) * (t < 0.07f ? 0.15f : 0.75f);
                    v = t < 0.07f ? filtrado * 1.1f * Mathf.Sin(Mathf.Pi * t / 0.07f)
                        : ((branco - filtrado) * 0.35f + Mathf.Sin(Mathf.Tau * Mathf.Lerp(1500f, 2600f, u) * t) * 0.12f) * Mathf.Exp(-(t - 0.07f) * 22f);
                    break;
                case "queda": // o corpo no chão; depois, uma terça menor que desce
                    fase += Mathf.Tau * Mathf.Lerp(110f, 45f, Mathf.Min(1f, t * 5f)) / Taxa;
                    v = Mathf.Sin(fase) * Mathf.Exp(-t * 9f) * 0.8f;
                    foreach (var (comeco, tom) in new[] { (0.18f, 261.6f), (0.55f, 220f) })
                        if (t > comeco)
                            v += (Mathf.Sin(Mathf.Tau * tom * t) + 0.4f * Mathf.Sin(Mathf.Tau * tom * 0.5f * t)) * 0.24f
                                * Mathf.Min(1f, (t - comeco) * 25f) * Mathf.Exp(-(t - comeco) * 3f) * (1f - u);
                    break;
                case "descanso": // acorde que se abre devagar
                    foreach (float tom in new[] { 196f, 294f, 392f, 494f })
                        v0 += Mathf.Sin(Mathf.Tau * tom * t);
                    v = v0 * 0.13f * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(u)) + (ruido.NextDouble() < 0.0006 ? branco * 0.4f : 0f);
                    break;
                case "sino": // bronze grande: o zumbido grave fica, os agudos morrem
                case "sino_longe":
                    float bronze = nome == "sino" ? 165f : 247f;
                    foreach (var (parcial, forca, morre) in new[] { (0.5f, 0.5f, 0.5f), (1f, 0.6f, 0.75f), (1.19f, 0.4f, 1.1f), (1.5f, 0.25f, 1.5f), (2f, 0.45f, 1.7f), (2.74f, 0.25f, 3f), (4.1f, 0.18f, 5f) })
                        if (nome == "sino" || parcial < 2.5f) // de longe, o ar comeu os agudos
                            v0 += Mathf.Sin(Mathf.Tau * bronze * parcial * t) * forca * Mathf.Exp(-t * morre);
                    v = v0 * (nome == "sino" ? 0.42f : 0.2f * Mathf.Min(1f, t * 6f)) * (1f + 0.12f * Mathf.Sin(Mathf.Tau * 1.7f * t)) * Mathf.Min(1f, (1f - u) * 5f);
                    break;
                case "asas": // cinco batidas secas, cada vez mais fracas
                    filtrado += (branco - filtrado) * 0.4f;
                    v = (branco - filtrado) * 0.6f * Mathf.Exp(-(t * 13f % 1f) * 5f) * (1f - u);
                    break;
                case "armadura": // três placas que se encontram, e o oco de dentro
                    float placa = t % 0.17f;
                    filtrado += (branco - filtrado) * 0.3f;
                    foreach (var (tom, forca) in new[] { (520f, 0.3f), (1130f, 0.2f), (1870f, 0.12f) })
                        v0 += Mathf.Sin(Mathf.Tau * tom * (1f + 0.07f * (int)(t / 0.17f)) * placa) * forca * Mathf.Exp(-placa * (14f + tom / 60f));
                    v = t < 0.51f ? v0 * (1f - 0.5f * u) + filtrado * 0.4f * Mathf.Exp(-placa * 60f) : 0f;
                    break;
                case "vidro": // estilhaços: tons altos que não combinam
                    foreach (var (comeco, tom) in new[] { (0f, 2093f), (0.05f, 2960f), (0.11f, 2489f), (0.19f, 3520f) })
                        if (t > comeco)
                            v0 += Mathf.Sin(Mathf.Tau * tom * t) * Mathf.Exp(-(t - comeco) * 11f);
                    v = v0 * 0.16f + branco * 0.12f * Mathf.Exp(-t * 50f);
                    break;
                case "luz": // uma quinta que se abre e sobe
                    fase += Mathf.Tau * Mathf.Lerp(330f, 495f, u * u) / Taxa;
                    v = (Mathf.Sin(fase) + 0.5f * Mathf.Sin(1.5f * fase) + 0.25f * Mathf.Sin(3f * fase)) * 0.24f * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 1.6f));
                    break;
                case "faisca": // um estalo que sobe
                    filtrado += (branco - filtrado) * 0.5f;
                    fase += Mathf.Tau * Mathf.Lerp(500f, 1100f, u) / Taxa;
                    v = (Mathf.Sin(fase) * 0.4f + (branco - filtrado) * 0.5f) * (1f - u) * (1f - u);
                    break;
                case "giro_espelho": // ferro engraxado e, no fim, a luz
                    fase += Mathf.Tau * (150f + 60f * u + 18f * Mathf.Sin(Mathf.Tau * 11f * t)) / Taxa;
                    v = t < 0.7f ? Mathf.Sin(fase + 1.6f * Mathf.Sin(fase * 0.5f)) * 0.2f * Mathf.Sin(Mathf.Pi * t / 0.7f)
                        : (Mathf.Sin(Mathf.Tau * 988f * t) + 0.6f * Mathf.Sin(Mathf.Tau * 1480f * t)) * 0.24f * Mathf.Exp(-(t - 0.7f) * 4.5f);
                    break;
                case "janelas": // uma nota, duas, muitas: sinos pequenos que viram um acorde
                    for (int j = 0; j < 26; j++)
                    {
                        float comeco = 4.2f * Mathf.Sqrt(j / 26f), tom = new[] { 294f, 370f, 440f, 554f, 587f, 740f, 880f }[j * 5 % 7] * (j % 4 == 3 ? 2f : 1f);
                        if (t > comeco)
                            v0 += Mathf.Sin(Mathf.Tau * tom * t) * Mathf.Min(1f, (t - comeco) * 60f) * Mathf.Exp(-(t - comeco) * 1.6f);
                    }
                    v = v0 * 0.1f * (1f - u * u * 0.5f);
                    break;
                case "apaga": // o mesmo acorde, engolido
                    foreach (float tom in new[] { 294f, 370f, 440f })
                        v0 += Mathf.Sin(Mathf.Tau * tom * (t - 0.18f * t * t));
                    filtrado += (branco - filtrado) * 0.05f;
                    v = (v0 * 0.16f + filtrado * 0.9f) * (1f - u) * (1f - u);
                    break;
                case "forja": // aço em brasa: duas batidas de acerto e a que vale
                    foreach (var (comeco, forca) in new[] { (0f, 0.55f), (0.17f, 0.6f), (0.36f, 1f) })
                        if (t > comeco && t - comeco is var d)
                            v0 += (Mathf.Sin(Mathf.Tau * 1240f * d) * 0.5f + Mathf.Sin(Mathf.Tau * 1985f * d) * 0.3f + Mathf.Sin(Mathf.Tau * 180f * d) * Mathf.Exp(-d * 25f)
                                + branco * 0.5f * Mathf.Exp(-d * 90f)) * forca * Mathf.Exp(-d * (forca == 1f ? 9f : 22f));
                    v = v0 * 0.5f;
                    break;
                case "caldeirao": // bolhas que sobem, cada uma mais aguda, e o vapor
                    filtrado += (branco - filtrado) * 0.25f;
                    float bolha = t % 0.09f / 0.09f;
                    fase += Mathf.Tau * (220f + 90f * (int)(t / 0.09f) + 260f * bolha) / Taxa;
                    v = Mathf.Sin(fase) * 0.4f * Mathf.Sin(Mathf.Pi * bolha) * (1f - u * 0.6f) + filtrado * 0.35f * Mathf.Sin(Mathf.Pi * u);
                    break;
                case "lapidar": // três passadas de lima, e o cristal
                    filtrado += (branco - filtrado) * 0.6f;
                    v = t < 0.27f ? (branco - filtrado) * 0.4f * Mathf.Sin(Mathf.Pi * (t % 0.09f) / 0.09f)
                        : (Mathf.Sin(Mathf.Tau * 1760f * t) + 0.6f * Mathf.Sin(Mathf.Tau * 2637f * t)) * 0.24f * Mathf.Exp(-(t - 0.27f) * 9f);
                    break;
                case "selo": // carimbo e um acorde claro
                    v = Mathf.Sin(Mathf.Tau * 130f * t) * 0.7f * Mathf.Exp(-t * 40f);
                    if (t > 0.08f)
                        v += (Mathf.Sin(Mathf.Tau * 587f * t) + Mathf.Sin(Mathf.Tau * 880f * t)) * 0.22f * Mathf.Exp(-(t - 0.08f) * 8f);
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

        return Converte(amostras);
    }

    // Um laço de ambiente: a cauda se mistura ao começo, então a emenda não
    // se ouve. Os ritmos têm um número inteiro de ciclos na duração
    private static AudioStreamWav GeraLaco(string nome)
    {
        int n = (int)(Lacos[nome] * Taxa), emenda = Taxa / 2;
        var bruto = new float[n + emenda];
        var sorteio = new Random(nome.Length * 7919);
        float a = 0f, b = 0f, c = 0f, fase = 0f, evento = 0f, altura = 0f;
        for (int i = 0; i < bruto.Length; i++)
        {
            float t = (float)i / Taxa, giro = Mathf.Tau * i / n;
            float branco = (float)(sorteio.NextDouble() * 2 - 1);
            float v;
            switch (nome)
            {
                case "agua": // corrente (ruído em duas faixas) e borbulhas
                    a += (branco - a) * 0.06f;
                    b += (branco - b) * (0.22f + 0.06f * Mathf.Sin(giro * 3f));
                    if (sorteio.NextDouble() < 14.0 / Taxa)
                        (evento, altura) = (1f, 280f + 500f * (float)sorteio.NextDouble());
                    evento *= 0.9988f;
                    fase += Mathf.Tau * altura * (1.6f - 0.6f * evento) / Taxa;
                    v = a * 1.1f + (b - a) * 0.35f * (1f + 0.3f * Mathf.Sin(giro * 5f)) + Mathf.Sin(fase) * evento * 0.05f;
                    break;
                case "vento": // ruído cuja abertura sobe e desce em rajadas
                    float rajada = 0.5f + 0.3f * Mathf.Sin(giro) + 0.2f * Mathf.Sin(giro * 3f + 1f);
                    a += (branco - a) * (0.012f + 0.035f * rajada);
                    b += (a - b) * 0.3f;
                    v = b * (0.8f + 1.8f * rajada);
                    break;
                case "insetos": // dois grilos, cada um no seu ritmo
                    float g1 = Mathf.Max(0f, Mathf.Sin(giro * 6f)) * (0.5f + 0.5f * Mathf.Sin(giro * 150f));
                    float g2 = Mathf.Max(0f, Mathf.Sin(giro * 4f + 2f)) * (0.5f + 0.5f * Mathf.Sin(giro * 115f));
                    v = Mathf.Sin(Mathf.Tau * 4100f * t) * g1 * 0.16f + Mathf.Sin(Mathf.Tau * 3350f * t) * g2 * 0.12f;
                    break;
                case "passaros": // trinados espaçados
                    float canto = t % Lacos[nome], nota = 0f;
                    foreach (var (inicio, tom, notas) in new[] { (0.6f, 2600f, 4), (3.1f, 3300f, 6), (5.0f, 2300f, 3), (7.2f, 2900f, 5) })
                    {
                        float d = canto - inicio;
                        if (d < 0f || d >= notas * 0.13f)
                            continue;
                        float k = d / 0.13f % 1f;
                        fase += Mathf.Tau * (tom + 700f * Mathf.Sin(k * Mathf.Pi)) / Taxa;
                        nota = Mathf.Sin(fase) * Mathf.Sin(k * Mathf.Pi) * 0.2f;
                    }
                    v = nota;
                    break;
                case "fogo": // ronco baixo e estalos da lenha
                    a += (branco - a) * 0.03f;
                    if (sorteio.NextDouble() < 9.0 / Taxa)
                        evento = 0.25f + 0.6f * (float)sorteio.NextDouble();
                    evento *= 0.992f;
                    v = a * 0.9f + branco * evento * 0.5f;
                    break;
                case "gente": // três vozes de sílabas soltas, longe, sobre um murmúrio
                    a += (branco - a) * 0.05f;
                    v = a * 0.35f;
                    for (int k = 0; k < 3; k++)
                    {
                        float silaba = Mathf.Max(0f, Mathf.Sin(giro * (23f + 8f * k) + 2f * Mathf.Sin(giro * (5f + k)))) * Mathf.Max(0f, Mathf.Sin(giro * (2f + k) + 2.1f * k));
                        float voz = Mathf.Tau * Mathf.Round((150f + 62f * k) * n / Taxa) * i / n;
                        v += (Mathf.Sin(voz + 0.8f * Mathf.Sin(giro * 9f)) + 0.5f * Mathf.Sin(3f * voz) + 0.25f * Mathf.Sin(5f * voz)) * silaba * 0.09f;
                    }
                    break;
                default: // "mata": dois graves que batem entre si, ar parado e a coruja
                    a += (branco - a) * 0.02f;
                    c += (branco - c) * 0.15f;
                    float grave = Mathf.Sin(giro * 660f) + 0.8f * Mathf.Sin(giro * 666f) + 0.4f * Mathf.Sin(giro * 990f);
                    v = grave * 0.07f * (0.7f + 0.3f * Mathf.Sin(giro * 2f)) + a * 0.7f + (c - a) * 0.02f;
                    foreach (var (inicio, tamanho) in new[] { (4.0f, 0.25f), (4.45f, 0.7f) })
                    {
                        float d = (t % Lacos[nome] - inicio) / tamanho;
                        if (d >= 0f && d < 1f)
                            v += Mathf.Sin(Mathf.Tau * 390f * t + 2f * Mathf.Sin(d * Mathf.Pi)) * Mathf.Sin(d * Mathf.Pi) * 0.13f;
                    }
                    break;
            }
            bruto[i] = v;
        }

        // Uma folga dos dois lados repete o fim e o começo: ao reamostrar, o
        // tocador lê vizinhos além do laço, e o silêncio ali daria um estalo
        const int folga = 16;
        var amostras = new float[n + 2 * folga];
        for (int j = 0; j < amostras.Length; j++)
        {
            int i = (j - folga + n) % n;
            float k = Mathf.Min(1f, (float)i / emenda);
            amostras[j] = i < emenda ? bruto[i] * Mathf.Sqrt(k) + bruto[n + i] * Mathf.Sqrt(1f - k) : bruto[i];
        }

        var som = Converte(amostras);
        som.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        som.LoopBegin = folga;
        som.LoopEnd = folga + n;
        return som;
    }

    private static AudioStreamWav Converte(float[] amostras)
    {
        int n = amostras.Length;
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
