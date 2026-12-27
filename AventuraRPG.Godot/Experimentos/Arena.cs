using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* Arena experimental (fora do jogo e da exportação): o combate real, em
   encontros montados na hora, para jogar à mão ou medir.
     Jogar:  <godot> --path AventuraRPG.Godot res://Experimentos/Arena.tscn
             Tab abre o painel; F1 repete o encontro.
             --ir=<ID do Local>,<personagem> começa num lugar de verdade (ex.: --ir=13,9).
             --ela: com a protagonista.
     Medir:  <godot> --headless --fixed-fps 60 --path AventuraRPG.Godot
               res://Experimentos/Arena.tscn -- --medir=combate   (ou campanha: os
             encontros dos Locais; ou desempenho)
             Um piloto joga cada encontro e sai uma tabela. Mesma semente, mesmo
             resultado. Opções: --filtro=<texto> (só as linhas com esse nome; + exige dois, ; aceita outro),
             --sementes=N, --reacao=<quadros> (15; 36 é um jogador distraído), --fotos=<pasta> (com janela), --sem-grupo (cada inimigo por si, como na v0.2.0-alpha),
             --sem-habilidades. A tática Hábil é a Mista, com as duas habilidades da arma; a Teimosa
             não sai da frente de nada: só golpeia e bebe.
             Escudo: --escudo=<ID do item>, no conjunto em uso; as táticas com ele são Muralha (sempre
             erguido), Escuda (ergue-o a cada aviso, sem sair do lugar) e Alterna (ergue-o para o que vem
             pela frente e sai do resto). As últimas colunas são do bloqueio. --variante=<físico %>,<mágico %>,<ângulo>,<sustento>
             troca os números do escudo, para comparar.
             Arco (personagens com um): Arqueira (guarda distância e recua atirando), Fixa (só sai do lugar para
             escapar de um golpe), Hibrida (de perto, passa ao conjunto 1; com --escudo, a espada e ele) e Reveza (os
             Dobrados: traz o cajado do conjunto 1 à mão só para o orbe). --armadura=<ID> troca a de todos (0: nenhuma); --vida=<vezes>
             estica as lutas do combate, para ver a mana acabar. As
             colunas do arco: flechas soltas, acerto, tempo puxando e recuando, dano por segundo. --mouse mira com o
             cursor, à frente de quem corre; sem isso, com a ajuda do teclado. --arco=<puxada>,<passo>,<alcance>,
             <velocidade>,<mín>,<máx>,<intervalo> troca os números do arco, para comparar.
             Mana (Fase 22-B.1): magos usam as táticas do arco. --mana=<em combate>,<golpeando> são as frações da
             mana natural que voltam por segundo (0,0.03: as do jogo); --pocoes-de-mana=N (0). As três últimas
             colunas: feitiços, mana gasta e poções de mana.
             --medir=jornada: uma aventura nova, sem nada de presente, da Casa aos primeiros 90 s da Estrada Velha, para cada estilo
             (--filtro=Mago): saídas, achados, lojas, quests, pontos e lutas são os do jogo.
             Poções: --pocoes=N[,encorpadas] (3), --espera=<segundos entre uma e outra> (a do jogo; 0: como
             até a Fase 20), --cura=<% da comum>,<% da encorpada> (as do jogo), --gole=<% da vida abaixo da qual o piloto bebe> (um terço).
             Fotografar (com janela e --fotos): --panorama, ou --ver=local,x,y,segundos;..., com --personagem=N.
   O F5 daqui grava num arquivo temporário, longe do save do jogo. */
public partial class Arena : Jogo
{
    protected override bool AutoTesta => false;
    protected override bool ApresentaMorte => false;

    // ---- O que se pode montar ----

    private const int R = Mundo.MONSTRO_ID_RATO, C = Mundo.MONSTRO_ID_COBRA, S = Mundo.MONSTRO_ID_SAPO_CUSPIDOR, A = Mundo.MONSTRO_ID_ARANHA_GIGANTE,
        L = Mundo.MONSTRO_ID_LOBO, O = Mundo.MONSTRO_ID_OCO, E = Mundo.MONSTRO_ID_ECO,
        T = Mundo.MONSTRO_ID_TRACA, V = Mundo.MONSTRO_ID_VIGIA, X = Mundo.MONSTRO_ID_REFLEXO, F = Mundo.MONSTRO_ID_ACENDEDOR, P = Mundo.MONSTRO_ID_APAGADOR;
    private static readonly (string Nome, (int Id, int Quantos)[] Quem)[] Encontros =
    {
        ("1 Rato", new[] { (R, 1) }), ("1 Sapo", new[] { (S, 1) }), ("3 Ratos", new[] { (R, 3) }), ("3 Cobras", new[] { (C, 3) }), ("Aranha", new[] { (A, 1) }),
        ("Misto 5", new[] { (R, 3), (C, 1), (S, 1) }), ("Misto 8", new[] { (R, 4), (C, 2), (S, 2) }), ("Sapos 6", new[] { (S, 6) }), ("Ratos 8", new[] { (R, 8) }),
        ("Misto 14", new[] { (R, 8), (C, 3), (S, 3) }), ("Misto 25", new[] { (R, 15), (C, 6), (S, 4) }), ("Aranha e 6", new[] { (R, 4), (S, 2), (A, 1) }),
        ("Misto 50", new[] { (R, 32), (C, 12), (S, 6) }), ("Misto 100", new[] { (R, 66), (C, 24), (S, 10) }),
        // Além da Floresta (Fase 19-C)
        ("Lobos 3", new[] { (L, 3) }), ("Ocos 2", new[] { (O, 2) }), ("Ocos e Ecos", new[] { (O, 2), (E, 2) }),
        ("Loba Branca", new[] { (Mundo.MONSTRO_ID_LOBA_BRANCA, 1) }), ("Sineira", new[] { (Mundo.MONSTRO_ID_SINEIRA, 1) }),
        // O vale (Fase 20)
        ("Traças 5", new[] { (T, 5) }), ("Traças 9", new[] { (T, 9) }), ("Vigias 3", new[] { (V, 3) }), ("Vigias e Acendedor", new[] { (V, 3), (F, 1) }),
        ("Reflexos 2", new[] { (X, 2) }), ("Reflexos 4", new[] { (X, 4) }), ("Vale misto", new[] { (V, 2), (X, 2), (T, 3), (F, 1) }),
        ("Alferes", new[] { (Mundo.MONSTRO_ID_ALFERES, 1) }), ("Alferes e guarda", new[] { (Mundo.MONSTRO_ID_ALFERES, 1), (V, 2), (F, 1) }),
        // A Rua das Candeias (Fase 21)
        ("Apagadores 2", new[] { (P, 2) }), ("Apagadores e Ocos", new[] { (P, 3), (O, 3) }), ("Mestre da Ronda", new[] { (Mundo.MONSTRO_ID_MESTRE_DA_RONDA, 1) }),
    };
    private static readonly string[] Mapas = { "Campo aberto", "Pedras", "Corredor" };
    private static readonly int[] Nada = Array.Empty<int>();
    private static readonly (string Nome, int Nivel, int Arma, int Forca, int Agilidade, int Vigor, int Inteligencia, int Armadura, int[] Joias)[] Personagens =
    {
        ("Iniciante, Espada (1)", 1, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 0, 0, 0, 0, 0, Nada),
        ("Equilibrado, Espada (4)", 4, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1, 1, 1, 0, 0, Nada),
        ("Esmagador, Porrete (4)", 4, Mundo.ITEM_ID_PORRETE, 2, 0, 1, 0, 0, Nada),
        ("Lâmina, Faca (4)", 4, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1, 0, 0, Nada),
        ("Resistente, Porrete (4)", 4, Mundo.ITEM_ID_PORRETE, 0, 0, 3, 0, 0, Nada),
        ("Esmagador, Porrete (12)", 12, Mundo.ITEM_ID_PORRETE, 2, 0, 1, 0, 0, Nada),
        ("Lâmina, Faca (12)", 12, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1, 0, 0, Nada),
        // A campanha além da Floresta
        ("Esmagador, Porrete (5)", 5, Mundo.ITEM_ID_PORRETE, 2, 0, 1, 0, 0, Nada),
        ("Lâmina, Faca (5)", 5, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1, 0, 0, Nada),
        ("Equilibrado, Lança e Gibão (7)", 7, Mundo.ITEM_ID_LANCA_DE_PESCA, 1, 1, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Esmagador, Porrete e Cota (7)", 7, Mundo.ITEM_ID_PORRETE, 2, 0, 1, 0, Mundo.ITEM_ID_COTA_REMENDADA, Nada),
        ("Lâmina, Faca e Gibão (7)", 7, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Sineiro, Martelo e Cota (9)", 9, Mundo.ITEM_ID_MARTELO_DAS_HORAS, 2, 0, 1, 0, Mundo.ITEM_ID_COTA_REMENDADA, Nada),
        ("Equilibrado, Espada e Gibão (7)", 7, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1, 1, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        // Quem chega ao vale com o que já tinha, e quem usa o que ele dá
        ("Vale: Lança e Gibão (8)", 8, Mundo.ITEM_ID_LANCA_DE_PESCA, 1, 1, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Vale: Porrete e Cota (8)", 8, Mundo.ITEM_ID_PORRETE, 2, 0, 1, 0, Mundo.ITEM_ID_COTA_REMENDADA, Nada),
        ("Vale: Faca e Gibão (8)", 8, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Vale: Espada da Patrulha e Brigandina (10)", 10, Mundo.ITEM_ID_ESPADA_DA_PATRULHA, 1, 1, 1, 0, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_RAIZ }),
        ("Vale: Maça e Brigandina (10)", 10, Mundo.ITEM_ID_MACA_DA_GUARDA, 2, 0, 1, 0, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_FERRO }),
        ("Vale: Punhal e Casaco (10)", 10, Mundo.ITEM_ID_PUNHAL_DE_VIDRO, 0, 2, 1, 0, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_JUNCO, Mundo.ITEM_ID_AMULETO_DE_ASA }),
        ("Cidade: Cutelo e Sobretudo (11)", 11, Mundo.ITEM_ID_CUTELO, 1, 1, 1, 0, Mundo.ITEM_ID_SOBRETUDO, new[] { Mundo.ITEM_ID_ANEL_DE_COMPASSO, Mundo.ITEM_ID_BROCHE_DA_SOLEIRA }),
        ("Cidade: Vara e Sobretudo (11)", 11, Mundo.ITEM_ID_VARA_DA_RONDA, 1, 1, 1, 0, Mundo.ITEM_ID_SOBRETUDO, new[] { Mundo.ITEM_ID_ANEL_DE_COMPASSO, Mundo.ITEM_ID_VIDRO_DA_JANELA }),
        // O que se fabrica no Pátio (Fase 21-B), ao lado do que se acha: a mesma build, uma peça trocada
        ("Oficina: Garra e Casaco (10)", 10, Mundo.ITEM_ID_GARRA_DA_MATA, 0, 2, 1, 0, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_JUNCO, Mundo.ITEM_ID_AMULETO_DE_ASA }),
        ("Oficina: Maça e Casacão (10)", 10, Mundo.ITEM_ID_MACA_DA_GUARDA, 2, 0, 1, 0, Mundo.ITEM_ID_CASACAO_DE_PELES, new[] { Mundo.ITEM_ID_ANEL_DE_FERRO }),
        // Todos os pontos em Vigor, com o que ele deixa vestir
        ("Vigor, Porrete e Cota (7)", 7, Mundo.ITEM_ID_PORRETE, 0, 0, 3, 0, Mundo.ITEM_ID_COTA_REMENDADA, Nada),
        ("Vigor, Porrete e Casacão (10)", 10, Mundo.ITEM_ID_PORRETE, 0, 0, 3, 0, Mundo.ITEM_ID_CASACAO_DE_PELES, Nada),
        ("Vigor, Maça e Brigandina (12)", 12, Mundo.ITEM_ID_MACA_DA_GUARDA, 1, 0, 2, 0, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_RAIZ }),
        // Arcos (Fase 22-A.2): a build da Faca, com arco; e quem não investiu em Agilidade
        ("Arqueiro, Arco curto (4)", 4, Mundo.ITEM_ID_ARCO_CURTO, 0, 2, 1, 0, 0, Nada),
        ("Arqueiro, Arco curto e Gibão (7)", 7, Mundo.ITEM_ID_ARCO_CURTO, 0, 2, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Arqueiro, Arco de caça e Gibão (7)", 7, Mundo.ITEM_ID_ARCO_DE_CACA, 0, 2, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Equilibrado, Arco de caça e Gibão (7)", 7, Mundo.ITEM_ID_ARCO_DE_CACA, 1, 1, 1, 0, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Arqueiro, Arco da Sentinela e Casaco (10)", 10, Mundo.ITEM_ID_ARCO_DA_SENTINELA, 0, 2, 1, 0, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_JUNCO, Mundo.ITEM_ID_AMULETO_DE_ASA }),
        ("Arqueiro, Arco de seda e Casaco (10)", 10, Mundo.ITEM_ID_ARCO_DE_SEDA, 0, 2, 1, 0, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_JUNCO, Mundo.ITEM_ID_AMULETO_DE_ASA }),
        // Cajados (Fase 22-B.1), do Prólogo ao Pátio, e as misturas
        ("Mago, Cajado de aprendiz (1)", 1, Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, 0, 0, 0, 0, 0, Nada),
        ("Mago, Cajado de aprendiz (4)", 4, Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, 0, 0, 1, 2, 0, Nada),
        ("Mago, Cajado ferrado e Gibão (7)", 7, Mundo.ITEM_ID_CAJADO_FERRADO, 0, 0, 1, 2, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Mago de Vigor, Cajado ferrado e Gibão (7)", 7, Mundo.ITEM_ID_CAJADO_FERRADO, 0, 0, 2, 1, Mundo.ITEM_ID_GIBAO_DE_COURO, Nada),
        ("Mago, Cana e Brigandina (10)", 10, Mundo.ITEM_ID_CANA_DO_VIDREIRO, 0, 0, 1, 2, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
        ("Mago, Cajado de espelhos e Brigandina (10)", 10, Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, 0, 0, 1, 2, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
        ("Híbrido, Cana e Maça (10)", 10, Mundo.ITEM_ID_CANA_DO_VIDREIRO, 1, 0, 1, 1, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
        ("Híbrido, Cana e Punhal (10)", 10, Mundo.ITEM_ID_CANA_DO_VIDREIRO, 0, 1, 1, 1, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
        // Dois conjuntos à distância (Fase 22-B.1-B): o segundo, no 1, é sempre a Cana
        ("Dobrado, Arco da Sentinela e Cana (10)", 10, Mundo.ITEM_ID_ARCO_DA_SENTINELA, 0, 1, 1, 1, Mundo.ITEM_ID_CASACO_DE_ASAS, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
        ("Dobrado, Cajado de espelhos e Cana (10)", 10, Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, 0, 0, 1, 2, Mundo.ITEM_ID_BRIGANDINA, new[] { Mundo.ITEM_ID_ANEL_DE_AMBAR }),
    };
    private const int PrimeiroArqueiro = 27;
    // Onde o piloto leva o arco ou o cajado; o que é de perto, no 1
    private const int DeLonge = 3;

    private static readonly int[] DoVale = { 14, 15, 16, 17, 18, 19, 22, 23, 25, 26 }, DaCidade = { 17, 18, 19, 20, 21, 22, 23, 25, 26 };

    private int _encontro = 6, _mapa, _personagem = 2, _semente = 1;
    private Aparencia _aparencia;
    protected bool _imortal;
    private bool _coordena = true, _comHabilidades = true;
    private double _ritmo = 1;
    private int[] _pocoes = { 3, 0 }; // comuns e encorpadas
    private double? _espera;
    private int? _gole;
    private double[] _modeloDeMana;
    private int? _armadura;
    private double _vidaDeles = 1;
    private int _pocoesDeMana, _feiticos;
    private double _manaGasta;
    protected int _escudo;
    private int[] _variante;
    private double[] _varianteDoArco;
    private bool _comMouse;
    private int _flechasPorQuadro;
    private int _soltas, _acertos, _quadrosPuxando, _quadrosDepois, _quadros;
    private double _causado;
    protected override void AoAcertarFlecha(Flecha2D flecha) => _acertos++;
    protected override void PoeEmVoo(Flecha flecha, Vector2 rumo, float empurrao)
    {
        _soltas++;
        base.PoeEmVoo(flecha, rumo, empurrao);
    }
    // Do bloqueio: dano seguro (físico e mágico), guardas rompidas, golpes que ele segurou e que passaram por fora
    private int _seguroFisico, _seguroMagico, _rompidas, _segurados, _porFora;
    private double _folegoGasto;
    private string _fotos;
    protected CanvasLayer _painel;
    private Label _placar;
    private double _tempo;
    private int _sofrido, _vidaAntes, _total;

    public override void _Ready()
    {
        // Cada processo com os seus arquivos: várias medições correm ao mesmo tempo. Só quem
        // joga à mão usa (e pode mudar) as próprias preferências
        string temporario = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"aventura_arena_{OS.GetProcessId()}");
        _aventuras = new Aventuras(temporario);
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--medir") || a.StartsWith("--fotos")))
            Preferencias.Caminho = temporario + ".cfg";
        _saveAntigo = null;
        base._Ready();
        string Opcao(string nome) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(nome + "="))?.Substring(nome.Length + 1);
        if (OS.GetCmdlineUserArgs().Contains("--sem-grupo"))
            _coordena = false;
        _comHabilidades = !OS.GetCmdlineUserArgs().Contains("--sem-habilidades");
        if (Opcao("--pocoes") is { } pocoes)
            _pocoes = pocoes.Split(',').Select(int.Parse).Append(0).Take(2).ToArray();
        if (Opcao("--espera") is { } espera)
            _espera = double.Parse(espera, System.Globalization.CultureInfo.InvariantCulture);
        if (Opcao("--cura")?.Split(',') is { } cura)
            foreach (var (id, valor) in new[] { Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_FORTE }.Zip(cura))
                ((PocaoCura)Mundo.ItemPorID(id)).PorcentagemCura = int.Parse(valor);
        _escudo = int.Parse(Opcao("--escudo") ?? "0");
        _variante = Opcao("--variante")?.Split(',').Select(int.Parse).ToArray();
        _varianteDoArco = Opcao("--arco")?.Split(',').Select(n => double.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        _comMouse = OS.GetCmdlineUserArgs().Contains("--mouse");
        _modeloDeMana = Opcao("--mana")?.Split(',').Select(n => double.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        _pocoesDeMana = int.Parse(Opcao("--pocoes-de-mana") ?? "0");
        _armadura = Opcao("--armadura") is { } veste ? int.Parse(veste) : null;
        _vidaDeles = double.Parse(Opcao("--vida") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
        _gole = Opcao("--gole") is { } gole ? int.Parse(gole) : null;
        CriaPainel();
        Protagonista(OS.GetCmdlineUserArgs().Contains("--ela") ? 1 : 0);
        Monta(_encontro, _mapa, _personagem, _semente);
        _fotos = Opcao("--fotos");
        string medir = Opcao("--medir");
        _reacao = int.Parse(Opcao("--reacao") ?? "15");
        if (OS.GetCmdlineUserArgs().Contains("--panorama"))
            _ = Panorama();
        else if (Opcao("--ver") is { } lugares)
            _ = Ve(lugares);
        else if (Opcao("--ir")?.Split(',') is { } ir)
            Visita(int.Parse(ir[0]), Vector2.Zero, int.Parse(ir[1]));
        else if (medir != null)
            _ = Mede(medir, Opcao("--filtro") ?? "", int.Parse(Opcao("--sementes") ?? "6"));
    }

    // Quem aparece dali em diante (o número de Motor.Aparencia). Também para roteiros
    public void Protagonista(int aparencia) => _aparencia = (Aparencia)aparencia;

    // Um Local de verdade, com o personagem dado, já passada a Aranha. Também para
    // roteiros de teste (call("Visita", local, posição, personagem))
    public void Visita(int localId, Vector2 onde, int personagem)
    {
        CriaPersonagem(personagem);
        _partida.Jogador.Feitos.Add(Mundo.FEITO_ID_ARANHA);
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        _partida.MoverPara(Mundo.LocalPorID(localId));
        AtualizaInterface();
        if (onde != Vector2.Zero)
            _areaAtiva.Jogador.Position = onde;
        _vidaAntes = _partida.Jogador.VidaAtual;
        _tempo = _sofrido = 0;
        _total = _partida.MonstrosAtuais.Count;
    }

    // Cada área grande inteira, vista de longe
    private async Task Panorama()
    {
        foreach (int id in Mundo.Locais.Where(l => l.ID >= Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS).Select(l => l.ID))
        {
            Visita(id, Vector2.Zero, 2);
            await Quadros(10);
            var camera = GetViewport().GetCamera2D();
            var limites = new Rect2(camera.LimitLeft, camera.LimitTop, camera.LimitRight - camera.LimitLeft, camera.LimitBottom - camera.LimitTop);
            var vista = GetViewportRect().Size;
            var longe = new Camera2D { Position = limites.GetCenter(), Zoom = Vector2.One * Mathf.Min(vista.X / limites.Size.X, vista.Y / limites.Size.Y) };
            _areaAtiva.AddChild(longe);
            longe.MakeCurrent();
            MostraInterface(false);
            await Quadros(30);
            GetViewport().GetTexture().GetImage().SavePng($"{_fotos}/panorama_{id}.png");
        }
        GetTree().Quit();
    }

    // Fotos de pontos dos Locais: "local,x,y,segundos[,feitos já cumpridos];..."; feito 0: aperta E ao chegar; --acao=abrir_mapa: abre o painel
    private async Task Ve(string lugares)
    {
        foreach (string lugar in lugares.Split(';'))
        {
            var n = lugar.Split(',').Select(int.Parse).ToArray();
            Visita(n[0], new Vector2(n[1], n[2]), OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--personagem=")) is { } quem ? int.Parse(quem[13..]) : n[0] >= Mundo.LOCAL_ID_LADEIRA ? 17 : 2);
            _partida.Jogador.Feitos.UnionWith(n.Skip(4));
            if (n.Contains(Mundo.FEITO_ID_ALFERES) || n.Contains(Mundo.FEITO_ID_MESTRE_DA_RONDA))
                _partida.MonstrosAtuais.Clear();
            _partida.Jogador.Visitados.UnionWith(Enumerable.Range(1, n[0])); // para o mapa
            RetiraArea();
            AtualizaInterface();
            _areaAtiva.Jogador.Position = new Vector2(n[1], n[2]);
            _imortal = true;
            await Quadros(20);
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--acao=")) is { } acao) // um painel aberto
                _UnhandledInput(new InputEventAction { Action = acao[7..], Pressed = true });
            if (n.Skip(4).Contains(0))
            {
                Interage();
                for (int s = 1; s < n[3]; s++) // e uma foto por segundo
                {
                    await Quadros(60);
                    GetViewport().GetTexture().GetImage().SavePng($"{_fotos}/{lugar.Replace(',', '_')}_{s:00}.png");
                }
            }
            await Quadros(n.Skip(4).Contains(0) ? 60 : 60 * n[3]);
            GetViewport().GetTexture().GetImage().SavePng($"{_fotos}/{lugar.Replace(',', '_')}.png");
        }
        GetTree().Quit();
    }

    protected void MostraInterface(bool visivel)
    {
        foreach (var camada in GetChildren().OfType<CanvasLayer>())
            camada.Visible = visivel;
    }

    protected override AreaLocal CriaArea(Local local) => local.ID == 99 ? new Campo(local, _mapa) : base.CriaArea(local);

    // Um encontro novo, com um personagem novo. Também para roteiros de teste
    // (call("Monta", encontro, mapa, personagem, semente))
    public void Monta(int encontro, int mapa, int personagem, int semente)
    {
        (_encontro, _mapa, _personagem, _semente) = (encontro, mapa, personagem, semente);
        GeradorNumeroAleatorio.Semear(semente);
        var jogador = CriaPersonagem(personagem);

        // Intercalados: os tipos se espalham em volta do jogador
        var tipos = Encontros[encontro].Quem.SelectMany(q => Enumerable.Repeat(q.Id, q.Quantos))
            .Select((id, i) => (id, Vez: i * 0.618034 % 1)).OrderBy(x => x.Vez).Select(x => Mundo.MonstroPorID(x.id)).ToList();
        _partida.MoverPara(new Local(99, "Arena", "Experimento.", null, null, tipos));
        AtualizaInterface();
        _areaAtiva.Grupo.Coordena = _coordena;
        _areaAtiva.Grupo.Percepcao = 340f; // o encontro já começa percebido
        _vidaAntes = jogador.VidaAtual;
        _tempo = _sofrido = 0;
        _total = tipos.Count;
        foreach (var m in _partida.MonstrosAtuais)
            m.VidaAtual = m.VidaMaxima = (int)(m.VidaMaxima * _vidaDeles);
    }

    private void UsaModeloDeMana()
    {
        if (_modeloDeMana is { } modelo)
            (_partida.ManaPorSegundoEmCombate, _partida.ManaPorSegundoGolpeando) = (modelo[0], modelo[1]);
    }

    private Jogador CriaPersonagem(int personagem)
    {
        NovaAventura(1, null, _aparencia); // sem passar pela tela de título
        var (_, nivel, arma, forca, agilidade, vigor, inteligencia, armadura, joias) = Personagens[personagem];
        armadura = _armadura ?? armadura;
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(nivel);
        jogador.Forca += forca * (nivel - 1);
        jogador.Agilidade += agilidade * (nivel - 1);
        jogador.Vigor += vigor * (nivel - 1);
        jogador.Inteligencia += inteligencia * (nivel - 1);
        UsaModeloDeMana();
        foreach (int id in new[] { Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_FACA_DE_CACA }
            .Concat(Enumerable.Repeat(Mundo.ITEM_ID_POCAO_DE_CURA, _pocoes[0])).Concat(Enumerable.Repeat(Mundo.ITEM_ID_POCAO_FORTE, _pocoes[1])).Concat(Enumerable.Repeat(Mundo.ITEM_ID_POCAO_DE_MANA, _pocoesDeMana)))
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        _partida.EsperaDaPocao = _espera ?? _partida.EsperaDaPocao;
        if (!jogador.Tem(Mundo.ItemPorID(arma)))
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(arma));
        if (_varianteDoArco is { } a && Mundo.ItemPorID(arma) is Arco { } o)
        {
            var outro = new Arco(o.ID, o.Nome, o.NomePlural, (int)a[4], (int)a[5], a[6], o.EscalaForca, o.EscalaAgilidade, o.BonusCritico) { Puxada = a[0], Passo = a[1], Alcance = a[2], Velocidade = a[3], Firme = o.Firme, NivelExigido = o.NivelExigido, AgilidadeExigida = o.AgilidadeExigida };
            Mundo.Itens[Mundo.Itens.IndexOf(o)] = outro;
            jogador.Inventario.RemoveAll(ii => ii.Detalhes.ID == arma);
            jogador.AdicioneItemAoInventario(outro);
        }
        bool arqueiro = Mundo.ItemPorID(arma) is ArmaADistancia;
        if (arqueiro)
        {
            _partida.Equipar(jogador.Inventario.First(ii => ii.Detalhes.ID == arma), new Lugar(Slot.MaoPrincipal, DeLonge));
            _partida.AtivarConjunto(DeLonge);
        }
        else
            _partida.SelecionarArma((Arma)Mundo.ItemPorID(arma));
        if (armadura != 0)
        {
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(armadura));
            _partida.Vestir((Armadura)Mundo.ItemPorID(armadura));
        }
        foreach (int id in joias)
        {
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
            _partida.Vestir((Armadura)Mundo.ItemPorID(id));
        }
        if (_partida.ArmaSelecionada.ID != arma || jogador.Inventario.Count(ii => ii.Lugar is { NaMao: false }) != joias.Length + (armadura != 0 ? 1 : 0))
            GD.PrintErr($"{Personagens[personagem].Nome}: não atende aos requisitos do que levaria");
        // O outro conjunto, para experimentar as trocas: a Faca ou, com ela na mão (ou com o escudo de um arqueiro), a Espada
        int outra = arma == Mundo.ITEM_ID_FACA_DE_CACA || arqueiro && _escudo != 0 ? Mundo.ITEM_ID_ESPADA_ENFERRUJADA : Mundo.ITEM_ID_FACA_DE_CACA;
        if (arqueiro && _escudo == 0 && nivel >= 10)
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(outra = Mundo.ITEM_ID_PUNHAL_DE_VIDRO));
        if (forca > 0 && inteligencia > 0) // o híbrido de Força leva uma arma dela
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(outra = Mundo.ITEM_ID_MACA_DA_GUARDA));
        if (Personagens[personagem].Nome.StartsWith("Dobrado"))
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(outra = Mundo.ITEM_ID_CANA_DO_VIDREIRO));
        if (_pocoesDeMana > 0)
            _partida.DefinirConsumivel(1, Mundo.ITEM_ID_POCAO_DE_MANA);
        _partida.Equipar(jogador.Inventario.First(ii => ii.Detalhes.ID == outra), new Lugar(Slot.MaoPrincipal, arqueiro ? 1 : 3 - jogador.ConjuntoAtivo));
        if (_escudo != 0)
        {
            var escudo = (Escudo)Mundo.ItemPorID(_escudo);
            if (_variante is { } v)
                escudo = new Escudo(escudo.ID, escudo.Nome, escudo.NomePlural) { Fisico = v[0], Magico = v[1], Angulo = v[2], Sustento = v[3], Passo = escudo.Passo, Abertura = escudo.Abertura, Material = escudo.Material };
            jogador.AdicioneItemAoInventario(escudo);
            _partida.Equipar(jogador.Inventario.First(ii => ii.Detalhes == escudo), new Lugar(Slot.MaoSecundaria, arqueiro ? 1 : jogador.ConjuntoAtivo));
            if (!arqueiro && jogador.Escudo != escudo || _partida.ArmaSelecionada.ID != arma)
                GD.PrintErr($"{Personagens[personagem].Nome}: não pode levar {escudo.Nome}");
        }
        // As próprias de cada arma antes do Brado, que fica onde sobrar
        if (_comHabilidades)
            foreach (var h in Mundo.Habilidades.OrderBy(h => h.ID == Mundo.HABILIDADE_ID_BRADO))
                jogador.Aprende(h);
        jogador.VidaAtual = jogador.VidaMaximaEfetiva;
        _partida.Mana = jogador.ManaMaxima;
        return jogador;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (_partida == null || GetTree().Paused)
            return;
        int perda = _vidaAntes - _partida.Jogador.VidaAtual;
        if (perda > 0)
            _sofrido += perda;
        if (_imortal)
            _partida.Jogador.VidaAtual = _partida.Jogador.VidaMaximaEfetiva;
        _vidaAntes = _partida.Jogador.VidaAtual;
        if (_partida.MonstrosAtuais.Count > 0)
            _tempo += delta;
        _placar.Text = $"{Encontros[_encontro].Nome}, {Mapas[_mapa]}   {_total - _partida.MonstrosAtuais.Count}/{_total} derrotados   {_tempo:0.0} s   dano sofrido {_sofrido}   {Engine.GetFramesPerSecond():0} q/s\nTab painel   F1 repetir";
    }

    // ---- Painel de desenvolvimento ----

    public override void _Input(InputEvent evento)
    {
        if (evento is InputEventKey { Pressed: true, Echo: false } tecla && tecla.Keycode is Key.Tab or Key.F1)
        {
            GetViewport().SetInputAsHandled();
            if (((InputEventKey)evento).Keycode == Key.F1)
                Monta(_encontro, _mapa, _personagem, _semente);
            else
                _painel.Visible = !_painel.Visible;
            return;
        }
        base._Input(evento);
    }

    private void CriaPainel()
    {
        var camada = new CanvasLayer { Layer = 5 };
        AddChild(camada);
        _placar = Estilo.RotuloSolto("", Estilo.Latao);
        _placar.AddThemeFontOverride("font", Estilo.Fonte);
        _placar.Position = new Vector2(330, 12);
        _placar.MouseFilter = Control.MouseFilterEnum.Ignore;
        camada.AddChild(_placar);

        _painel = new CanvasLayer { Layer = 5, Visible = false };
        AddChild(_painel);
        var caixa = new PanelContainer { Theme = Estilo.CriaTema(), Position = new Vector2(330, 64) };
        _painel.AddChild(caixa);
        var lista = new VBoxContainer();
        caixa.AddChild(lista);

        // Um botão por ajuste: cada clique passa ao próximo valor e recomeça
        void Ajuste(Func<string> texto, Action proximo)
        {
            var botao = new Button { Text = texto(), FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(380, 0) };
            botao.Pressed += () =>
            {
                proximo();
                Monta(_encontro, _mapa, _personagem, _semente);
                botao.Text = texto();
            };
            lista.AddChild(botao);
        }
        Ajuste(() => "Encontro: " + Encontros[_encontro].Nome, () => _encontro = (_encontro + 1) % Encontros.Length);
        Ajuste(() => "Mapa: " + Mapas[_mapa], () => _mapa = (_mapa + 1) % Mapas.Length);
        Ajuste(() => "Personagem: " + Personagens[_personagem].Nome, () => _personagem = (_personagem + 1) % Personagens.Length);
        Ajuste(() => "Aparência: " + Identidade.NomePadrao(_aparencia), () => _aparencia = _aparencia == Aparencia.Masculina ? Aparencia.Feminina : Aparencia.Masculina);
        Ajuste(() => "Semente: " + _semente, () => _semente = _semente % 9 + 1);
        Ajuste(() => "Coordenação do grupo: " + (_coordena ? "ligada" : "desligada"), () => _coordena = !_coordena);
        Ajuste(() => "Habilidades: " + (_comHabilidades ? "todas" : "nenhuma"), () => _comHabilidades = !_comHabilidades);
        Ajuste(() => "Imortal: " + (_imortal ? "sim" : "não"), () => _imortal = !_imortal);
        Ajuste(() => $"Ritmo do jogo: {_ritmo * 100:0}%", () => Engine.TimeScale = _ritmo = _ritmo switch { 1 => 0.5, 0.5 => 0.25, _ => 1 });
    }

    // ---- Medições ----

    private async Task Mede(string oQue, string filtro, int sementes)
    {
        Som.Desligado = DisplayServer.GetName() == "headless";
        await Quadros(5);
        try
        {
            if (oQue == "jornada")
                await MedeJornada(filtro, sementes);
            else if (oQue == "campanha")
                await MedeCampanha(filtro, sementes);
            else if (oQue == "desempenho")
                await MedeDesempenho(filtro);
            else
                await MedeCombate(filtro, sementes);
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
        }
        GetTree().Quit();
    }

    private async Task Quadros(int n)
    {
        for (int i = 0; i < n; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private enum Tatica { Parado, Anda, Esquiva, Mista, Habil, Teimosa, Muralha, Escuda, Alterna, Arqueira, Fixa, Hibrida, Reveza }
    private static bool DeEscudo(Tatica t) => t is Tatica.Muralha or Tatica.Escuda or Tatica.Alterna;

    protected override bool MostraDefesa(Defesa defesa, Vector2 origem, int dano)
    {
        if (defesa.Natureza == Natureza.Magico)
            _seguroMagico += defesa.Seguro;
        else
            _seguroFisico += defesa.Seguro;
        if (defesa.Desfecho == Desfecho.Rompeu)
            _rompidas++;
        if (defesa.Desfecho is Desfecho.Segurou or Desfecho.Rompeu)
            _segurados++;
        else
            _porFora++;
        return base.MostraDefesa(defesa, origem, dano);
    }

    private int Bebidas => _pocoes.Sum() - _partida.Jogador.Inventario.Where(ii => ii.Detalhes is PocaoCura).Sum(ii => ii.Quantidade);

    private int _reacao; // em quadros

    // Um piloto reage 0,25 s depois de cada aviso (ou --reacao=quadros). É uma régua para comparar
    // versões, não um jogador: não planeja e não se cansa
    private async Task MedeCombate(string filtro, int sementes)
    {
        GD.Print("encontro | mapa | personagem | tática | vitórias | tempo (s) | derrotados | dano sofrido/s | golpes sofridos/s | avisos/s | evitados | poções | seguro físico | seguro mágico | segurados | por fora | rompidas | fôlego gasto || flechas | acerto | puxando | recuperando | dano causado/s || feitiços | mana gasta | poções de mana");
        for (int e = 0; e < Encontros.Length; e++)
            for (int mapa = 0; mapa < Mapas.Length; mapa++)
                foreach (int personagem in (e >= 28 ? DaCidade : e >= 19 ? DoVale : e >= 14 ? new[] { 9, 10, 11, 12, 13, 24 } : new[] { 0, 1, 2, 3, 4, 5 }).Concat(e >= 19 ? new[] { 31, 32, 37, 38, 39, 40, 41, 42 } : e >= 14 ? new[] { 28, 29, 30, 35, 36 } : new[] { 27, 33, 34 }))
                    foreach (Tatica tatica in Enum.GetValues<Tatica>())
                    {
                        string nome = $"{Encontros[e].Nome} | {Mapas[mapa]} | {Personagens[personagem].Nome} | {tatica}";
                        if (!filtro.Split(';').Any(f => f.Split('+').All(nome.Contains)) || DeEscudo(tatica) && _escudo == 0 || personagem >= PrimeiroArqueiro != tatica >= Tatica.Arqueira
                            || tatica == Tatica.Reveza && !nome.Contains("Dobrado"))
                            continue;
                        var r = new List<(bool Venceu, double Tempo, int Derrotados, int Dano, int Golpes, int Avisos)>();
                        int bebidas = 0;
                        _seguroFisico = _seguroMagico = _rompidas = _segurados = _porFora = 0;
                        _folegoGasto = _causado = _manaGasta = 0;
                        _feiticos = 0;
                        int deMana = 0;
                        _soltas = _acertos = _quadrosPuxando = _quadrosDepois = _quadros = 0;
                        for (int s = 1; s <= sementes; s++)
                        {
                            int semente = s;
                            r.Add(await Joga(() => Monta(e, mapa, personagem, semente), tatica, $"{Encontros[e].Nome} {Mapas[mapa]} {personagem} {s}"));
                            bebidas += Bebidas;
                            deMana += _pocoesDeMana - _partida.Quantidade(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA));
                        }
                        double tempo = r.Sum(x => x.Tempo);
                        GD.Print($"{nome} | {r.Count(x => x.Venceu)}/{sementes} | {r.Average(x => x.Tempo):0.0} | {r.Average(x => x.Derrotados):0.0} | {r.Sum(x => x.Dano) / tempo:0.0} | {r.Sum(x => x.Golpes) / tempo:0.00} | {r.Sum(x => x.Avisos) / tempo:0.00} | {100.0 - 100.0 * r.Sum(x => x.Golpes) / Math.Max(1, r.Sum(x => x.Avisos)):0}% | {bebidas / (double)sementes:0.0}" + (_escudo == 0 ? "" : $" | {_seguroFisico / (double)sementes:0} | {_seguroMagico / (double)sementes:0} | {_segurados / (double)sementes:0.0} | {_porFora / (double)sementes:0.0} | {_rompidas / (double)sementes:0.0} | {_folegoGasto / sementes:0.0}") + (tatica < Tatica.Arqueira ? $" || {_causado / tempo:0.0}" : $" || {_soltas / (double)sementes:0.0} | {100 * _acertos / Math.Max(1, _soltas)}% | {100 * _quadrosPuxando / Math.Max(1, _quadros)}% | {100 * _quadrosDepois / Math.Max(1, _quadros)}% | {_causado / tempo:0.0}") + (_feiticos == 0 ? "" : $" || {_feiticos / (double)sementes:0.0} | {_manaGasta / sementes:0} | {deMana / (double)sementes:0.0}"));
                    }
    }

    // Cada encontro de verdade, no lugar dele, sem os vizinhos: chega-se a pé,
    // com 3 poções
    private async Task MedeCampanha(string filtro, int sementes)
    {
        GD.Print("local, encontro | personagem | tática | vitórias | tempo (s) | derrotados | vida perdida (barras) | poções | XP");
        foreach (var local in Mundo.Locais.Where(l => l.Encontros.Count > 0))
            foreach (var encontro in local.Encontros)
                foreach (int personagem in (local.ID == Mundo.LOCAL_ID_ESTRADA_VELHA ? new[] { 7, 8, 9, 24 } : local.ID >= Mundo.LOCAL_ID_SOLEIRA ? DaCidade : local.ID >= Mundo.LOCAL_ID_LADEIRA ? DoVale : new[] { 9, 10, 11, 12, 24 }).Concat(local.ID >= Mundo.LOCAL_ID_LADEIRA ? new[] { 31, 32, 37, 38, 39, 40, 41, 42 } : new[] { 28, 29, 35, 36 }))
                    foreach (var tatica in personagem >= PrimeiroArqueiro ? new[] { Tatica.Arqueira, Tatica.Fixa, Tatica.Hibrida, Tatica.Reveza } : new[] { Tatica.Anda, Tatica.Mista, Tatica.Habil, Tatica.Teimosa })
                    {
                        string nome = $"{local.Nome}, {encontro.Nome} | {Personagens[personagem].Nome} | {tatica}";
                        if (!filtro.Split(';').Any(f => f.Split('+').All(nome.Contains)) || tatica == Tatica.Reveza && !nome.Contains("Dobrado"))
                            continue;
                        var r = new List<(bool Venceu, double Tempo, int Derrotados, int Dano, int Golpes, int Avisos)>();
                        int pocoes = 0, vida = 1;
                        for (int s = 1; s <= sementes; s++)
                        {
                            int semente = s;
                            r.Add(await Joga(() => VaiAoEncontro(local, encontro, personagem, semente), tatica, nome.Replace(" | ", " ") + s));
                            vida = _partida.Jogador.VidaMaximaEfetiva;
                            pocoes += Bebidas;
                        }
                        GD.Print($"{nome} | {r.Count(x => x.Venceu)}/{sementes} | {r.Average(x => x.Tempo):0.0} | {r.Average(x => x.Derrotados):0.0}/{encontro.Quantidade} | {r.Average(x => x.Dano) / vida:0.00} | {pocoes / (double)sementes:0.0} | {Enumerable.Range(encontro.Inicio, encontro.Quantidade).Sum(v => local.MonstrosVivosAqui[v].PontosExperienciaRecompensa)}");
                    }
    }

    // ---- A jornada ----

    private bool _naJornada;

    private static readonly (string Nome, int Achado, Atributo[] Pontos, Tatica Tatica, int[] Lojas)[] Estilos =
    {
        ("Espada, Força", 0, new[] { Atributo.Forca, Atributo.Vigor, Atributo.Forca }, Tatica.Habil, Nada),
        ("Faca, Agilidade", 0, new[] { Atributo.Agilidade, Atributo.Vigor, Atributo.Agilidade }, Tatica.Habil, new[] { Mundo.ITEM_ID_FACA_DE_CACA }),
        ("Arqueiro", Mundo.ACHADO_ID_ARCO_DA_PRACA, new[] { Atributo.Agilidade, Atributo.Vigor, Atributo.Agilidade }, Tatica.Arqueira, Nada),
        ("Mago", Mundo.ACHADO_ID_CAJADO_DA_CABANA, new[] { Atributo.Inteligencia, Atributo.Vigor, Atributo.Inteligencia }, Tatica.Arqueira, new[] { Mundo.ITEM_ID_VESTE_DE_APRENDIZ }),
        ("Híbrido, espada e cajado", Mundo.ACHADO_ID_CAJADO_DA_CABANA, new[] { Atributo.Inteligencia, Atributo.Vigor, Atributo.Forca }, Tatica.Hibrida, Nada),
        ("Híbrido, faca e cajado", Mundo.ACHADO_ID_CAJADO_DA_CABANA, new[] { Atributo.Inteligencia, Atributo.Vigor, Atributo.Agilidade }, Tatica.Hibrida, new[] { Mundo.ITEM_ID_FACA_DE_CACA }),
    };

    private async Task MedeJornada(string filtro, int sementes)
    {
        GD.Print("estilo | semente | etapa | nível | lutas | tempo (s) | vida perdida (barras) | poções | feitiços | mana gasta | quedas | noites | ouro | mana");
        foreach (var estilo in Estilos.Where(e => e.Nome.Contains(filtro)))
            for (int s = 1; s <= sementes; s++)
                await Jornada(estilo, s);
    }

    private async Task Jornada((string Nome, int Achado, Atributo[] Pontos, Tatica Tatica, int[] Lojas) estilo, int semente)
    {
        GeradorNumeroAleatorio.Semear(semente);
        NovaAventura(1, null, _aparencia);
        _naJornada = true;
        UsaModeloDeMana();
        await Quadros(3);
        var jogador = _partida.Jogador;
        int lutas = 0, quedas = 0, noites = 0, bebidas = 0;
        double tempo = 0, barras = 0;
        (_feiticos, _manaGasta) = (0, 0);

        void Etapa(string nome)
        {
            GD.Print($"{estilo.Nome} | {semente} | {nome} | {jogador.Level} | {lutas} | {tempo:0} | {barras:0.00} | {bebidas} | {_feiticos} | {_manaGasta:0} | {quedas} | {noites} | {jogador.Ouro} | {_partida.Mana:0}/{jogador.ManaMaxima}");
            (lutas, tempo, barras, bebidas, _feiticos, _manaGasta, quedas, noites) = (0, 0, 0, 0, 0, 0, 0, 0);
        }
        async Task Aperta()
        {
            // Pela tela: as saídas ouvem a tecla por conta própria
            foreach (bool apertada in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = Key.E, PhysicalKeycode = Key.E, Pressed = apertada });
            await Quadros(4);
            FechaPainelAberto();
            await Quadros(2);
        }
        // Pelas saídas, uma a uma, como quem anda
        var fechadas = new HashSet<(Local, Local)>(); // atalhos que ainda não se abriram
        async Task Anda(int destino)
        {
            while (jogador.LocalAtual.ID != destino)
            {
                var veio = new Dictionary<Local, Local> { [jogador.LocalAtual] = null };
                var fila = new Queue<Local>(veio.Keys);
                var de = jogador.LocalAtual;
                while (fila.Count > 0 && fila.Dequeue() is var l)
                    foreach (var v in new[] { l.LocalParaNorte, l.LocalParaSul, l.LocalParaLeste, l.LocalParaOeste }.Where(v => v != null && !veio.ContainsKey(v) && !fechadas.Contains((l, v))))
                    {
                        veio[v] = l;
                        fila.Enqueue(v);
                    }
                var passo = Mundo.LocalPorID(destino);
                if (!veio.ContainsKey(passo))
                    throw new InvalidOperationException($"não há caminho de {de.Nome} para {passo.Nome}");
                while (veio[passo] != jogador.LocalAtual)
                    passo = veio[passo];
                _areaAtiva.Jogador.Position = _areaAtiva.Saidas.Single(x => x.Destino == passo).Position;
                await Quadros(4);
                await Aperta();
                if (jogador.LocalAtual == de)
                    fechadas.Add((de, passo));
            }
        }
        async Task Examina(int achado)
        {
            _areaAtiva.Jogador.Position = _areaAtiva.Pontos.Single(p => p.Achado?.ID == achado).Position + new Vector2(0, 14);
            await Quadros(4);
            await Aperta();
            if (!jogador.Fez(achado))
                throw new InvalidOperationException($"{estilo.Nome}: o achado {achado} não foi alcançado");
            if (jogador.Inventario.Find(ii => ii.Detalhes is ArmaADistancia) is { } deLonge) // cada um no conjunto em que o piloto o procura
                Pede(() => _partida.Equipar(deLonge, new Lugar(Slot.MaoPrincipal, DeLonge)));
        }
        void Gasta()
        {
            while (jogador.PontosDisponiveis > 0)
                _partida.DistribuirPonto(estilo.Pontos[jogador.PontosDistribuidos % 3]);
            AtualizaInterface();
        }
        async Task Compra()
        {
            foreach (var h in jogador.LocalAtual.Lojas.SelectMany(l => l.Ensina).Where(h => _partida.ImpedeAprender(h) == null && h.Arma == _partida.ArmaSelecionada.Tipo).ToList())
                Pede(() => _partida.Aprender(h));
            foreach (var item in jogador.LocalAtual.Lojas.SelectMany(l => l.Itens).Where(i => estilo.Lojas.Contains(i.ID) && !jogador.Tem(i) && jogador.Ouro >= i.Preco).ToList())
            {
                Pede(() => _partida.Comprar(item));
                Pede(() => _partida.Equipar(jogador.Inventario.First(ii => ii.Detalhes == item), item is Armadura ? new Lugar(Slot.Torso) : new Lugar(Slot.MaoPrincipal, 1)));
            }
            var cura = Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
            while (jogador.LocalAtual.Lojas.Any(l => l.Itens.Contains(cura)) && _partida.Quantidade(cura) < 3 && jogador.Ouro >= cura.Preco)
                Pede(() => _partida.Comprar(cura));
            await Quadros(2);
        }
        // Limpa a área; caiu, volta de onde acordou. Abaixo de metade da vida, dorme antes de seguir
        async Task Limpa(int local)
        {
            for (int vez = 0; vez < 16; vez++)
            {
                if (jogador.VidaAtual * 2 < jogador.VidaMaximaEfetiva)
                {
                    await Anda(Mundo.LOCAL_ID_CASA);
                    if (_partida.ImpedeDormir == null)
                        noites++;
                    Pede(_partida.Dormir); // sem sono, chegar em casa já curou
                }
                if (Pocoes() < 3 && jogador.Ouro >= 15) // e reabastece com a alquimista
                {
                    await Anda(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
                    await Compra();
                }
                await Anda(local);
                if (jogador.Inventario.Any(ii => ii.Lugar is { } l && l.Slot == Slot.MaoPrincipal && l.Conjunto == DeLonge))
                    _UnhandledInput(new InputEventAction { Action = $"conjunto_{DeLonge}", Pressed = true });
                await Quadros(2);
                int pocoes = Pocoes(), vida = jogador.VidaMaximaEfetiva;
                var r = await Joga(() => _total = _partida.MonstrosAtuais.Count, estilo.Tatica, $"{estilo.Nome} {local}");
                lutas++;
                tempo += r.Item2;
                barras += r.Item4 / (double)vida;
                bebidas += Math.Max(0, pocoes - Pocoes());
                Gasta();
                if (r.Item1)
                    return;
                GD.Print($"   {estilo.Nome}, {Mundo.LocalPorID(local).Nome}: {(jogador.LocalAtual.ID == local ? "o tempo acabou" : "caiu")} em {r.Item2:0} s, {r.Item3} derrotados, {bebidas} poções, mana {_partida.Mana:0}, vida {jogador.VidaAtual}/{jogador.VidaMaximaEfetiva}");
                if (jogador.LocalAtual.ID != local)
                    quedas++;
            }
            throw new InvalidOperationException($"{estilo.Nome}: dezesseis tentativas e ainda há inimigos em {Mundo.LocalPorID(local).Nome}");
        }
        int Pocoes() => jogador.Inventario.Where(ii => ii.Detalhes is PocaoCura).Sum(ii => ii.Quantidade);
        async Task Quest(int casa, int campo, string nome)
        {
            await Anda(casa);
            int feitas = jogador.Quests.Count(q => q.Completado);
            for (int vez = 0; vez < 12 && jogador.Quests.Count(q => q.Completado) == feitas; vez++)
            {
                await Limpa(campo);
                await Anda(casa);
                await Compra();
            }
            Etapa(nome);
        }

        try
        {
            await Anda(Mundo.LOCAL_ID_PRACA);
            if (estilo.Achado == Mundo.ACHADO_ID_ARCO_DA_PRACA)
                await Examina(estilo.Achado);
            await Anda(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
            if (estilo.Achado == Mundo.ACHADO_ID_CAJADO_DA_CABANA)
            {
                await Examina(estilo.Achado);
                _UnhandledInput(new InputEventAction { Action = $"conjunto_{DeLonge}", Pressed = true });
            }
            await Compra();
            Etapa($"Antes de lutar: {_partida.ArmaSelecionada.Nome}, {jogador.Habilidades.Count} habilidade(s)");
            await Quest(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "Ratos no Jardim, primeira quest");
            await Anda(Mundo.LOCAL_ID_PRACA);
            await Compra();
            await Quest(Mundo.LOCAL_ID_CASA_DA_FAZENDA, Mundo.LOCAL_ID_AREA_DOS_CAMPONESES, "Cobras, e o Passe");
            await Anda(Mundo.LOCAL_ID_PRACA);
            await Compra();
            await Anda(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
            if (_partida.Pronto(1) && estilo.Tatica != Tatica.Arqueira)
                _UnhandledInput(new InputEventAction { Action = $"conjunto_{1}", Pressed = true }); // a lição de graça, para a arma de perto
            await Compra();
            await Limpa(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
            Etapa("Ponte, Floresta e a Aranha Gigante");
            // A Estrada é longa: descansado, um minuto e meio dela
            await Anda(Mundo.LOCAL_ID_CASA);
            Pede(_partida.Dormir);
            await Anda(Mundo.LOCAL_ID_ESTRADA_VELHA);
            int pocoes = Pocoes(), vida = jogador.VidaMaximaEfetiva;
            var estrada = await Joga(() => _total = _partida.MonstrosAtuais.Count, estilo.Tatica, $"{estilo.Nome} estrada");
            (lutas, tempo, barras, bebidas, quedas) = (1, estrada.Item2, estrada.Item4 / (double)vida, Math.Max(0, pocoes - Pocoes()), jogador.LocalAtual.ID == Mundo.LOCAL_ID_ESTRADA_VELHA ? 0 : 1);
            Gasta();
            Etapa($"Estrada Velha: {estrada.Item3} derrotados");
        }
        catch (InvalidOperationException e)
        {
            GD.Print($"{estilo.Nome} | {semente} | INTERROMPIDA: {e.Message}");
        }
    }

    private void VaiAoEncontro(Local local, Encontro encontro, int personagem, int semente)
    {
        GeradorNumeroAleatorio.Semear(semente);
        Visita(local.ID, Vector2.Zero, personagem);
        _partida.MonstrosAtuais.RemoveAll(m => m.Encontro != encontro.Nome);
        AtualizaInterface();
        _total = _partida.MonstrosAtuais.Count;
        // De onde se vem: em terreno livre, com caminho até o meio, do lado da entrada
        var meio = _areaAtiva.LugarNoEncontro(encontro.Nome, 0);
        var entrada = _areaAtiva.Jogador.Position;
        var passos = new Caminho(_areaAtiva);
        _areaAtiva.Jogador.Position = Enumerable.Range(0, 96).Select(i => meio + Vector2.FromAngle(i % 24 * Mathf.Tau / 24) * (260f - i / 24 * 30f))
            .Where(p => passos.Direcao(p, meio) != Vector2.Zero).Append(entrada).MinBy(p => p.DistanceTo(entrada) + (p == entrada ? 9999f : 0f));
        _vidaAntes = _partida.Jogador.VidaAtual;
    }

    private async Task<(bool, double, int, int, int, int)> Joga(Action prepara, Tatica tatica, string rotulo)
    {
        prepara();
        var arena = _areaAtiva;
        var limites = arena is Campo ? new Rect2(Vector2.Zero, Campo.Tamanho) : new Rect2(Vector2.Zero, arena.Jogador.LimitesCamera.Size - new Vector2(140, 140));
        var passos = new Caminho(arena);
        var jogador = _partida.Jogador;
        var avisando = new HashSet<Inimigo2D>();
        int avisos = 0, golpes = 0, vida = jogador.VidaAtual, dano = 0, quadro = 0, derrotados = 0;
        var alarme = new Queue<(int Quadro, Inimigo2D De)>();
        var visto = new Dictionary<Inimigo2D, int>(); // desde quando avisa: o escudo espera pelo golpe, por mais que demore
        for (; quadro < 60 * 90 && _areaAtiva == arena && _partida.MonstrosAtuais.Count > 0; quadro++)
        {
            var eu = _areaAtiva.Jogador;
            foreach (var inimigo in _areaAtiva.Inimigos)
                if (!inimigo.Avisando || inimigo.Socorrendo) // acudir um aliado não ameaça
                    avisando.Remove(inimigo);
                else if (avisando.Add(inimigo))
                {
                    avisos++;
                    alarme.Enqueue((quadro + _reacao, inimigo));
                }
            if ((_gole is { } gole ? jogador.VidaAtual * 100 < jogador.VidaMaximaEfetiva * gole : jogador.VidaAtual * 3 < jogador.VidaMaximaEfetiva) && _partida.RecargaDaPocao <= 0)
                _UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });

            if (_pocoesDeMana > 0 && _partida.UsaMagia && _partida.Mana < 14 && _partida.RecargaDaPocaoDeMana <= 0)
                _UnhandledInput(new InputEventAction { Action = Controles.Consumiveis[1], Pressed = true });

            // Perigos já percebidos: quem avisa e me alcança, e o que voa para cá
            while (alarme.Count > 0 && (alarme.Peek().Quadro < quadro - 40 || !_areaAtiva.Inimigos.Contains(alarme.Peek().De)))
                alarme.Dequeue();
            var perigos = alarme.Where(a => a.Quadro <= quadro && _areaAtiva.Inimigos.Contains(a.De) && a.De.Avisando && !a.De.AtacaDeLonge && a.De.CentroDoGolpe.DistanceTo(eu.Position) < Math.Max(80f, a.De.AlcanceDoGolpe + 12f)).Select(a => a.De).ToList();
            var gota = _areaAtiva.Projeteis.FirstOrDefault(p => p.Position.DistanceTo(eu.Position) < 70f);
            var fuga = Vector2.Zero;
            foreach (var p in perigos)
            {
                // De uma investida ou estocada se sai pelo lado; do resto, para longe
                var de = (eu.Position - p.CentroDoGolpe).Normalized();
                fuga += p.Investe || p.EmLinha ? de.Orthogonal() * (de.Orthogonal().Dot(eu.Position - p.Position - p.Mira * 200f) >= 0 ? 1 : -1) : de;
            }
            // A campânula: sai-se de baixo pelo lado mais perto
            foreach (var c in _areaAtiva.GetChildren().OfType<Campanula2D>().Where(c => c.Idade * 60 >= _reacao && !c.Caiu && c.Position.DistanceTo(eu.Position) < Campanula2D.Raio + 12f))
                fuga += c.Position == eu.Position ? Vector2.Right : (eu.Position - c.Position).Normalized() * 1.2f;
            if (gota != null)
                fuga += (eu.Position - gota.Position).Normalized().Orthogonal() * 1.2f;
            // De frente para quem golpeia primeiro, se o escudo aguenta e ninguém golpeia por fora dele
            foreach (var i in _areaAtiva.Inimigos)
                if (i.Avisando && !i.Socorrendo && !i.AtacaDeLonge || i.Investindo && visto.ContainsKey(i))
                    visto.TryAdd(i, quadro);
                else
                    visto.Remove(i);
            var vindo = visto.Where(v => v.Value + _reacao <= quadro && _areaAtiva.Inimigos.Contains(v.Key)
                && (v.Key.Investe || v.Key.CentroDoGolpe.DistanceTo(eu.Position) < Math.Max(80f, v.Key.AlcanceDoGolpe + 12f))).Select(v => v.Key).ToList();
            var ameaca = vindo.Where(p => p.Bloqueavel).MinBy(p => p.FaltaDoAviso);
            Vector2 frente = ameaca?.RumoDoGolpe ?? (gota != null ? -gota.Direcao : Vector2.Zero);
            bool escuda = frente != Vector2.Zero && _partida.Ruptura <= 0 && (DeEscudo(tatica) || tatica == Tatica.Hibrida && jogador.Escudo != null)
                && (tatica != Tatica.Alterna || _partida.Folego >= 0.8 && vindo.All(p => p.Bloqueavel && Mathf.Abs(frente.AngleTo(p.RumoDoGolpe)) < Mathf.DegToRad(jogador.Escudo.Angulo / 2f - 10f)));
            if (tatica is Tatica.Teimosa or Tatica.Muralha or Tatica.Escuda || escuda)
                fuga = Vector2.Zero;
            var alvo = _areaAtiva.Inimigos.MinBy(i => i.Distancia);
            var rumo = fuga.Length() > 0.1f && tatica != Tatica.Parado ? fuga.Normalized()
                : alvo != null && alvo.Distancia > 42f && tatica != Tatica.Parado ? passos.Direcao(eu.Position, alvo.Position) is { } passo && passo != Vector2.Zero && alvo.Distancia > 60f ? passo : (alvo.Position - eu.Position).Normalized() : Vector2.Zero;
            bool deLonge = tatica >= Tatica.Arqueira && jogador.Arma is ArmaADistancia;
            if (tatica == Tatica.Hibrida && alvo != null && (deLonge ? alvo.Distancia < 100f : alvo.Distancia > 170f))
                _UnhandledInput(new InputEventAction { Action = deLonge ? "conjunto_1" : "conjunto_3", Pressed = true });
            if (tatica == Tatica.Reveza && _uso == null && !_puxando)
            {
                bool orbe = Enumerable.Range(0, Jogador.AtalhosPorArma).Any(v => jogador.NoAtalho(TipoDeArma.Cajado, v) is { Forma: Forma.Tiro } h && _partida.Recarga(h) <= 0 && _partida.Mana >= h.Mana);
                _UnhandledInput(new InputEventAction { Action = $"conjunto_{(orbe ? 1 : DeLonge)}", Pressed = true });
            }
            deLonge &= jogador.Arma is ArmaADistancia;
            bool atira = false;
            if (deLonge && alvo != null)
            {
                float alcance = 50f * (float)jogador.Arma.Alcance;
                bool vejo = Avista(alvo);
                atira = vejo && alvo.Distancia < alcance;
                MiraDoPiloto(alvo, alcance);
                if (fuga.Length() > 0.1f)
                    (rumo, atira) = (fuga.Normalized(), false); // puxar prende os pés: primeiro, sair
                else if (atira && alvo.Distancia < 130f && tatica != Tatica.Fixa)
                    rumo = _areaAtiva.Inimigos.Where(i => i.Distancia < 170f).Aggregate(Vector2.Zero, (soma, i) => soma + (eu.Position - i.Position).Normalized() * (170f - i.Distancia)).Normalized();
                else if (vejo && alvo.Distancia < alcance * 0.9f)
                    rumo = Vector2.Zero;
                else if (!vejo && alvo.Distancia < 60f) // um tronco entre os dois: sai de trás dele
                    rumo = (limites.GetCenter() - eu.Position).Normalized();
            }
            if (escuda) // um toque na direção o vira
                rumo = Mathf.Abs(eu.Frente.AngleTo(frente)) > Mathf.DegToRad(25f) ? frente.Normalized() : Vector2.Zero;
            // Longe das bordas
            if (!escuda && rumo != Vector2.Zero && !limites.Grow(-60).HasPoint(eu.Position))
            {
                var dentro = (limites.GetCenter() - eu.Position).Normalized();
                // Na jornada, quem entra pela porta e a encontra tapada sai rente à parede
                if (_naJornada && alvo != null && alvo.Distancia < 130f && dentro.Dot((alvo.Position - eu.Position).Normalized()) > 0.6f)
                    dentro = dentro.Orthogonal() * (limites.GetCenter().Y > eu.Position.Y + 60f == dentro.Orthogonal().Y > 0 ? 1f : -1f);
                rumo = (rumo + dentro * 1.5f).Normalized();
            }
            if (tatica == Tatica.Habil || tatica >= Tatica.Arqueira && _comHabilidades)
                UsaHabilidades(perigos);
            bool usaEsquiva = _uso == null && fuga != Vector2.Zero && (tatica == Tatica.Esquiva || tatica is Tatica.Mista or Tatica.Habil or Tatica.Alterna or >= Tatica.Arqueira && (perigos.Count > 1 || deLonge && _puxando || jogador.VidaAtual * 2 < jogador.VidaMaximaEfetiva));
            if (tatica == Tatica.Esquiva && !usaEsquiva && fuga != Vector2.Zero)
                rumo = Vector2.Zero;
            Aperta(rumo);
            if (usaEsquiva && eu.FracaoDaEspera <= 0)
                eu.PedeEsquiva();
            if (deLonge && !atira)
                Input.ActionRelease("atacar");
            else if (!Input.IsActionPressed("atacar"))
                Input.ActionPress("atacar");
            if (escuda && !deLonge || tatica == Tatica.Muralha)
                Input.ActionPress("bloquear");
            else
                Input.ActionRelease("bloquear");
            // A Muralha golpeia por toques, quando nada vem
            if (tatica == Tatica.Muralha && frente == Vector2.Zero && _recargaGolpe <= 0 && alvo != null && alvo.Distancia < 60f)
                _UnhandledInput(new InputEventAction { Action = "atacar", Pressed = true });
            double folego = _partida.Folego, mana = _partida.Mana;
            var vidas = _areaAtiva.Inimigos.Sum(i => i.Monstro.VidaAtual);
            await Quadros(1);
            _causado += Math.Max(0, vidas - (_areaAtiva == arena ? _partida.MonstrosAtuais.Sum(m => m.VidaAtual) : vidas));
            _quadros++;
            _quadrosPuxando += _puxando ? 1 : 0;
            _quadrosDepois += deLonge && _recargaGolpe > 0 ? 1 : 0;
            _folegoGasto += Math.Max(0, folego - (_partida?.Folego ?? folego));
            if (_partida != null && _partida.Mana < mana - 5)
                (_feiticos, _manaGasta) = (_feiticos + 1, _manaGasta + mana - _partida.Mana);
            if (_fotos != null && quadro % 50 == 40)
                GetViewport().GetTexture().GetImage().SavePng($"{_fotos}/{rotulo} {tatica} {quadro:0000}.png".Replace(' ', '_'));
            int perda = vida - jogador.VidaAtual;
            if (_areaAtiva != arena) // morreu
            {
                dano += vida;
                golpes++;
                break;
            }
            if (perda > 0)
            {
                dano += perda;
                golpes++;
            }
            vida = jogador.VidaAtual;
            derrotados = _total - _partida.MonstrosAtuais.Count;
        }
        Aperta(Vector2.Zero);
        _miraComMouse = false;
        _cursor = null;
        Input.ActionRelease("atacar");
        Input.ActionRelease("bloquear");
        bool venceu = _areaAtiva == arena && _partida.MonstrosAtuais.Count == 0;
        if (_areaAtiva == arena && !venceu) // o tempo acabou: quem sobrou, e onde
            GD.Print($"   tempo esgotado: jogador {arena.Jogador.Position.Round()}, " + string.Join(", ", arena.Inimigos.Select(i => $"{i.Monstro.Nome} {i.Position.Round()} vida {i.Monstro.VidaAtual}")));
        await Quadros(2);
        return (venceu, quadro / 60.0, derrotados, dano, golpes, avisos);
    }

    // Com o mouse, um jogador atento aponta para onde o alvo estará, com um erro pequeno
    private void MiraDoPiloto(Inimigo2D alvo, float alcance)
    {
        _miraComMouse = _comMouse;
        if (!_comMouse)
            return;
        var eu = _areaAtiva.Jogador.Position;
        float voo = eu.DistanceTo(alvo.Position) / (50f * (float)((_partida.ArmaSelecionada as ArmaADistancia)?.Velocidade ?? 9));
        var onde = alvo.Position + alvo.Velocity * voo * 0.8f - new Vector2(0, Flecha2D.Altura);
        _cursor = () => onde;
    }

    // Uma habilidade quando a situação dela aparece, sem planejar nem guardar fôlego
    private void UsaHabilidades(List<Inimigo2D> perigos)
    {
        var eu = _areaAtiva.Jogador;
        for (int vaga = 0; vaga < Jogador.AtalhosPorArma; vaga++)
        {
            if (_partida.NoAtalho(vaga) is not { } h || _partida.Impedimento(h) != null || !h.Imediata && _recargaGolpe > 0.15)
                continue;
            float alcance = 50f * (float)_partida.Jogador.Com(h, _partida.ArmaSelecionada).Alcance;
            int perto = _areaAtiva.Inimigos.Count(i => i.Distancia - i.Raio * 0.5f < alcance);
            var alvo = _areaAtiva.Inimigos.MinBy(i => i.Distancia);
            bool sozinho = _partida.MonstrosAtuais.Count <= 2 && alvo is { Especial: true };
            bool usa = h.Forma switch
            {
                Forma.Si => perigos.Count > 0,
                Forma.Tiro when h.Mana > 0 => alvo != null && alvo.Distancia < alcance && Avista(alvo) && alvo.Monstro.VidaAtual > 10 && perigos.Count == 0,
                Forma.EmVolta when h.Mana > 0 => perto >= 2 || perto == 1 && alvo.Distancia < 45f,
                Forma.Leque => _areaAtiva.Inimigos.Count(i => i.Distancia < alcance * 0.8f) >= 3 && Avista(alvo),
                Forma.Tiro => alvo != null && alvo.Distancia < alcance && Avista(alvo) && (alvo.AtacaDeLonge && alvo.Avisando || alvo.Especial && perigos.Count == 0 || _areaAtiva.Inimigos.Count(i => i.Distancia < alcance && Mathf.Abs((i.Position - eu.Position).AngleTo(alvo.Position - eu.Position)) < 0.12f) >= 3),
                Forma.Guarda => perigos.Any(p => p.Distancia < p.AlcanceDoGolpe + 10f && p.FaltaDoAviso < 0.3),
                Forma.EmVolta when h.Imediata => perigos.Count(p => p.Distancia < alcance) >= 2,
                Forma.EmVolta or Forma.Linha => (perto >= 3 || perto >= 1 && sozinho) && perigos.Count == 0,
                Forma.Alvo when h.Cortes > 1 => perto > 0 && alvo.Aberto || sozinho && alvo.Distancia < alcance && perigos.Count == 0,
                Forma.Alvo => perto > 0 && (alvo.Avisando || alvo.Monstro.VidaAtual > 25),
                _ => perto >= 2 && perigos.Count > 0,
            };
            if (usa)
            {
                PedeHabilidade(vaga);
                return;
            }
        }
    }

    private static void Aperta(Vector2 rumo)
    {
        foreach (var (acao, sim) in new[] { ("mover_direita", rumo.X > 0.38f), ("mover_esquerda", rumo.X < -0.38f), ("mover_baixo", rumo.Y > 0.38f), ("mover_cima", rumo.Y < -0.38f) })
            if (sim)
                Input.ActionPress(acao);
            else
                Input.ActionRelease(acao);
    }

    // O custo de um quadro, com o jogador golpeando no meio. Com --headless
    // --fixed-fps 60 é o custo da simulação; com janela, o de tudo
    private async Task MedeDesempenho(string filtro)
    {
        GD.Print("inimigos | ms por quadro | quadros/s | pior quadro (ms) | nós");
        foreach (int e in filtro == "" ? new[] { 2, 6, 10, 12, 13 } : Nada)
        {
            Monta(e, 1, 5, 1);
            await MedeQuadros("");
        }
        // Projéteis: muito mais flechas do que um arco solta (o de seda, umas 2 por segundo)
        // e dardos, que procuram alvo e são duas camadas de luz cada um
        foreach (var (encontro, porQuadro, quem) in (filtro is "" or "flechas" ? new[] { (6, 0, 32), (6, 1, 32), (6, 5, 32), (10, 5, 32), (10, 20, 32) } : new (int, int, int)[0])
            .Concat(filtro is "" or "dardos" ? new[] { (6, 0, 38), (6, 1, 38), (6, 5, 38), (10, 5, 38), (10, 20, 38) } : new (int, int, int)[0]))
        {
            Monta(encontro, 1, quem, 1);
            _flechasPorQuadro = porQuadro;
            await MedeQuadros($" {porQuadro} {(quem == 38 ? "dardos" : "flechas")} por quadro");
            _flechasPorQuadro = 0;
            int voando = _areaAtiva.GetChildren().OfType<Flecha2D>().Count();
            await Quadros(180);
            GD.Print($"         |      |     |     | na área: {voando} ao parar, {_areaAtiva.GetChildren().OfType<Flecha2D>().Count()} três segundos depois");
        }
        // Os Locais de verdade, no meio do maior encontro e com todos atentos
        foreach (var local in Mundo.Locais.Where(l => (l.Encontros.Count > 0 || l.ID == Mundo.LOCAL_ID_SOLEIRA) && l.Nome.Contains(filtro)))
        {
            ulong inicio = Time.GetTicksUsec();
            Visita(local.ID, Vector2.Zero, 9);
            double abrir = (Time.GetTicksUsec() - inicio) / 1000.0;
            if (local.Encontros.Count > 0)
                _areaAtiva.Jogador.Position = _areaAtiva.LugarNoEncontro(local.Encontros.MaxBy(e => e.Quantidade).Nome, 0);
            _areaAtiva.Grupo.Percepcao = 3000f;
            await MedeQuadros($" {local.Nome} (abre em {abrir:0} ms)");
            await MedeQuadros($" {local.Nome}, com habilidades", true);
        }
    }

    private void FlechaDeTeste(Vector2 rumo) => base.PoeEmVoo(_partida.SoltarFlecha(), rumo, 0);

    private async Task MedeQuadros(string onde, bool habilidades = false)
    {
        await Quadros(90); // assenta: a área anterior ainda é liberada
        Input.ActionPress("atacar");
        ulong inicio = Time.GetTicksUsec(), antes = inicio, pior = 0;
        int amostra = habilidades ? 3600 : 240, usos = 0; // as recargas pedem uns segundos
        for (int i = 0; i < amostra; i++)
        {
            _partida.Jogador.VidaAtual = 1000000; // mede o custo, não a morte
            for (int vaga = 0; habilidades && vaga < Jogador.AtalhosPorArma; vaga++)
            {
                _partida.Folego = Partida.FolegoMaximo;
                _partida.Mana = _partida.Jogador.ManaMaxima;
                if (_uso != null || _partida.NoAtalho(vaga) is not { } h || _partida.Impedimento(h) != null)
                    continue;
                PedeHabilidade(vaga);
                usos++;
            }
            for (int f = 0; f < _flechasPorQuadro; f++)
                FlechaDeTeste(Vector2.FromAngle((i * 7 + f * 31) % 360 * Mathf.Tau / 360));
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            ulong agora = Time.GetTicksUsec();
            pior = Math.Max(pior, agora - antes);
            antes = agora;
            foreach (var monstro in _partida.MonstrosAtuais)
                monstro.VidaAtual = monstro.VidaMaxima; // e ninguém sai da conta
        }
        Input.ActionRelease("atacar");
        double ms = (Time.GetTicksUsec() - inicio) / 1000.0 / amostra;
        GD.Print($"{_total,8} | {ms:0.00} | {1000 / ms:0} | {pior / 1000.0:0.0} | {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}{onde}{(habilidades ? $" ({usos} usos)" : "")}");
    }

    // ---- O lugar ----

    private partial class Campo : AreaLocal
    {
        public static readonly Vector2 Tamanho = new(1280, 960);
        private readonly int _mapa;

        public Campo(Local local, int mapa) : base(local) { _mapa = mapa; }

        protected override Vector2 PosicaoSpawn => Tamanho / 2;
        protected override Rect2 LimitesCamera => new Rect2(Vector2.Zero, Tamanho);

        // Em espiral, do mais perto ao mais longe; no corredor, dos dois lados
        protected override List<Vector2> PosicoesInimigos => Enumerable.Range(0, Local.MonstrosVivosAqui.Count)
            .Select(i => _mapa == 2
                ? PosicaoSpawn + new Vector2((i % 2 == 0 ? 1 : -1) * (150f + i / 6 * 30f), -50f + i % 6 / 2 * 50f)
                : PosicaoSpawn + Vector2.FromAngle(i * 2.4f + 0.6f) * (150f + 17f * Mathf.Sqrt(i))).ToList();

        protected override void CriaCenario()
        {
            YSortEnabled = true;
            const string arte = "res://assets/arte/";
            var tiles = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
            var chao = CriaCamada("Chao", arte + "grama_fazenda.png", tiles);
            chao.ZIndex = -3;
            for (int coluna = 0; coluna < 40; coluna++)
                for (int linha = 0; linha < 30; linha++)
                    chao.SetCell(new Vector2I(coluna, linha), 0, tiles[Variacao(coluna, linha, 3)]);

            Parede(new Rect2(-20, 0, 20, Tamanho.Y));
            Parede(new Rect2(Tamanho.X, 0, 20, Tamanho.Y));
            Parede(new Rect2(0, -20, Tamanho.X, 20));
            Parede(new Rect2(0, Tamanho.Y, Tamanho.X, 20));

            if (_mapa == 1)
                foreach (var (x, y) in new[] { (-100, -60), (90, -80), (120, 70), (-80, 90), (0, -170), (-210, 10), (220, 0), (10, 190), (-190, -170), (200, 180) })
                    Movel(arte + ((x + y) % 20 == 0 ? "barril.png" : "caixote.png"), PosicaoSpawn + new Vector2(x, y), new Vector2(30, 16));
            else if (_mapa == 2)
                foreach (int lado in new[] { -1, 1 })
                    for (int i = -12; i <= 12; i++)
                        Movel(arte + "caixote.png", PosicaoSpawn + new Vector2(i * 30, lado * 90 + 8), new Vector2(30, 16));
        }

        private void Parede(Rect2 r)
        {
            var corpo = new StaticBody2D { Position = r.GetCenter() };
            corpo.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
            AddChild(corpo);
        }
    }
}
