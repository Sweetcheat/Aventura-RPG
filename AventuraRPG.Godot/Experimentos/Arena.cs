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
     Medir:  <godot> --headless --fixed-fps 60 --path AventuraRPG.Godot
               res://Experimentos/Arena.tscn -- --medir=combate   (ou desempenho)
             Um piloto joga cada encontro e sai uma tabela. Mesma semente, mesmo
             resultado. Opções: --filtro=<texto> (só as linhas com esse nome; + exige dois, ; aceita outro),
             --sementes=N, --fotos=<pasta> (com janela), --sem-grupo (cada inimigo por si, como na v0.2.0-alpha).
   O F5 daqui grava num arquivo temporário, longe do save do jogo. */
public partial class Arena : Jogo
{
    protected override bool AutoTesta => false;

    // ---- O que se pode montar ----

    private static readonly (string Nome, int Ratos, int Cobras, int Sapos, int Aranhas)[] Encontros =
    {
        ("1 Rato", 1, 0, 0, 0), ("1 Sapo", 0, 0, 1, 0), ("3 Ratos", 3, 0, 0, 0), ("3 Cobras", 0, 3, 0, 0), ("Aranha", 0, 0, 0, 1),
        ("Misto 5", 3, 1, 1, 0), ("Misto 8", 4, 2, 2, 0), ("Sapos 6", 0, 0, 6, 0), ("Ratos 8", 8, 0, 0, 0),
        ("Misto 14", 8, 3, 3, 0), ("Misto 25", 15, 6, 4, 0), ("Aranha e 6", 4, 0, 2, 1),
        ("Misto 50", 32, 12, 6, 0), ("Misto 100", 66, 24, 10, 0),
    };
    private static readonly string[] Mapas = { "Campo aberto", "Pedras", "Corredor" };
    private static readonly (string Nome, int Nivel, int Arma, int Forca, int Agilidade, int Vigor)[] Personagens =
    {
        ("Iniciante, Espada (1)", 1, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 0, 0, 0),
        ("Equilibrado, Espada (4)", 4, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1, 1, 1),
        ("Esmagador, Porrete (4)", 4, Mundo.ITEM_ID_PORRETE, 2, 0, 1),
        ("Lâmina, Faca (4)", 4, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1),
        ("Resistente, Porrete (4)", 4, Mundo.ITEM_ID_PORRETE, 0, 0, 3),
        ("Esmagador, Porrete (12)", 12, Mundo.ITEM_ID_PORRETE, 2, 0, 1),
        ("Lâmina, Faca (12)", 12, Mundo.ITEM_ID_FACA_DE_CACA, 0, 2, 1),
    };

    private int _encontro = 6, _mapa, _personagem = 2, _semente = 1;
    private bool _imortal, _coordena = true;
    private double _ritmo = 1;
    private string _fotos;
    private CanvasLayer _painel;
    private Label _placar;
    private double _tempo;
    private int _sofrido, _vidaAntes, _total;

    public override void _Ready()
    {
        _caminhoSave = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aventura_arena.json");
        base._Ready();
        string Opcao(string nome) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(nome + "="))?.Substring(nome.Length + 1);
        if (OS.GetCmdlineUserArgs().Contains("--sem-grupo"))
            _coordena = false;
        CriaPainel();
        Monta(_encontro, _mapa, _personagem, _semente);
        _fotos = Opcao("--fotos");
        string medir = Opcao("--medir");
        if (medir != null)
            _ = Mede(medir, Opcao("--filtro") ?? "", int.Parse(Opcao("--sementes") ?? "6"));
    }

    protected override AreaLocal CriaArea(Local local) => local.ID == 99 ? new Campo(local, _mapa) : base.CriaArea(local);

    // Um encontro novo, com um personagem novo. Também para roteiros de teste
    // (call("Monta", encontro, mapa, personagem, semente))
    public void Monta(int encontro, int mapa, int personagem, int semente)
    {
        (_encontro, _mapa, _personagem, _semente) = (encontro, mapa, personagem, semente);
        GeradorNumeroAleatorio.Semear(semente);
        NovaAventura(); // sem passar pela tela de título
        var (_, nivel, arma, forca, agilidade, vigor) = Personagens[personagem];
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(nivel);
        jogador.Forca += forca * (nivel - 1);
        jogador.Agilidade += agilidade * (nivel - 1);
        jogador.Vigor += vigor * (nivel - 1);
        foreach (int id in new[] { Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_DE_CURA })
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        _partida.SelecionarArma((Arma)Mundo.ItemPorID(arma));
        jogador.VidaAtual = jogador.VidaMaximaEfetiva;

        // Intercalados: os tipos se espalham em volta do jogador
        var (_, ratos, cobras, sapos, aranhas) = Encontros[encontro];
        var tipos = Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, ratos).Concat(Enumerable.Repeat(Mundo.MONSTRO_ID_COBRA, cobras))
            .Concat(Enumerable.Repeat(Mundo.MONSTRO_ID_SAPO_CUSPIDOR, sapos)).Concat(Enumerable.Repeat(Mundo.MONSTRO_ID_ARANHA_GIGANTE, aranhas))
            .Select((id, i) => (id, Vez: i * 0.618034 % 1)).OrderBy(x => x.Vez).Select(x => Mundo.MonstroPorID(x.id)).ToList();
        _partida.MoverPara(new Local(99, "Arena", "Experimento.", null, null, tipos));
        AtualizaInterface();
        _areaAtiva.Grupo.Coordena = _coordena;
        _areaAtiva.Grupo.Percepcao = 340f; // o encontro já começa percebido
        _vidaAntes = jogador.VidaAtual;
        _tempo = _sofrido = 0;
        _total = tipos.Count;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (_partida == null || GetTree().Paused)
            return;
        int perda = _vidaAntes - _partida.Jogador.VidaAtual;
        if (perda > 0)
            _sofrido += perda;
        if (_imortal && _areaAtiva is Campo)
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
        Ajuste(() => "Semente: " + _semente, () => _semente = _semente % 9 + 1);
        Ajuste(() => "Coordenação do grupo: " + (_coordena ? "ligada" : "desligada"), () => _coordena = !_coordena);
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
            if (oQue == "desempenho")
                await MedeDesempenho();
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

    private enum Tatica { Parado, Anda, Esquiva, Mista }

    // Um piloto reage 0,25 s depois de cada aviso. É uma régua para comparar
    // versões, não um jogador: não planeja e não se cansa
    private async Task MedeCombate(string filtro, int sementes)
    {
        GD.Print("encontro | mapa | personagem | tática | vitórias | tempo (s) | derrotados | dano sofrido/s | golpes sofridos/s | avisos/s | evitados");
        for (int e = 0; e < Encontros.Length; e++)
            for (int mapa = 0; mapa < Mapas.Length; mapa++)
                foreach (int personagem in new[] { 0, 2, 3, 5 })
                    foreach (Tatica tatica in Enum.GetValues<Tatica>())
                    {
                        string nome = $"{Encontros[e].Nome} | {Mapas[mapa]} | {Personagens[personagem].Nome} | {tatica}";
                        if (!filtro.Split(';').Any(f => f.Split('+').All(nome.Contains)))
                            continue;
                        var r = new List<(bool Venceu, double Tempo, int Derrotados, int Dano, int Golpes, int Avisos)>();
                        for (int s = 1; s <= sementes; s++)
                            r.Add(await Joga(e, mapa, personagem, s, tatica));
                        double tempo = r.Sum(x => x.Tempo);
                        GD.Print($"{nome} | {r.Count(x => x.Venceu)}/{sementes} | {r.Average(x => x.Tempo):0.0} | {r.Average(x => x.Derrotados):0.0} | {r.Sum(x => x.Dano) / tempo:0.0} | {r.Sum(x => x.Golpes) / tempo:0.00} | {r.Sum(x => x.Avisos) / tempo:0.00} | {100.0 - 100.0 * r.Sum(x => x.Golpes) / Math.Max(1, r.Sum(x => x.Avisos)):0}%");
                    }
    }

    private async Task<(bool, double, int, int, int, int)> Joga(int encontro, int mapa, int personagem, int semente, Tatica tatica)
    {
        Monta(encontro, mapa, personagem, semente);
        var jogador = _partida.Jogador;
        var avisando = new HashSet<Inimigo2D>();
        int avisos = 0, golpes = 0, vida = jogador.VidaAtual, dano = 0, quadro = 0, derrotados = 0;
        var alarme = new Queue<(int Quadro, Inimigo2D De)>();
        for (; quadro < 45 * 60 && _areaAtiva is Campo && _partida.MonstrosAtuais.Count > 0; quadro++)
        {
            var eu = _areaAtiva.Jogador;
            foreach (var inimigo in _areaAtiva.Inimigos)
                if (!inimigo.Avisando)
                    avisando.Remove(inimigo);
                else if (avisando.Add(inimigo))
                {
                    avisos++;
                    alarme.Enqueue((quadro + 15, inimigo));
                }
            if (jogador.VidaAtual * 3 < jogador.VidaMaximaEfetiva)
                _UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });

            // Perigos já percebidos: quem avisa e me alcança, e o que voa para cá
            while (alarme.Count > 0 && (alarme.Peek().Quadro < quadro - 40 || !_areaAtiva.Inimigos.Contains(alarme.Peek().De)))
                alarme.Dequeue();
            var perigos = alarme.Where(a => a.Quadro <= quadro && _areaAtiva.Inimigos.Contains(a.De) && a.De.Avisando && !a.De.AtacaDeLonge && a.De.Distancia < 80f).Select(a => a.De.Position).ToList();
            var gota = _areaAtiva.Projeteis.FirstOrDefault(p => p.Position.DistanceTo(eu.Position) < 70f);
            var fuga = Vector2.Zero;
            foreach (var p in perigos)
                fuga += (eu.Position - p).Normalized();
            if (gota != null)
                fuga += (eu.Position - gota.Position).Normalized().Orthogonal() * 1.2f;
            var alvo = _areaAtiva.Inimigos.MinBy(i => i.Distancia);
            var rumo = fuga.Length() > 0.1f && tatica != Tatica.Parado ? fuga.Normalized()
                : alvo != null && alvo.Distancia > 42f && tatica != Tatica.Parado ? (alvo.Position - eu.Position).Normalized() : Vector2.Zero;
            // Longe das bordas
            if (rumo != Vector2.Zero && !new Rect2(60, 60, Campo.Tamanho.X - 120, Campo.Tamanho.Y - 120).HasPoint(eu.Position))
                rumo = (rumo + (Campo.Tamanho / 2 - eu.Position).Normalized() * 1.5f).Normalized();
            bool usaEsquiva = fuga != Vector2.Zero && (tatica == Tatica.Esquiva || tatica == Tatica.Mista && (perigos.Count > 1 || jogador.VidaAtual * 2 < jogador.VidaMaximaEfetiva));
            if (tatica == Tatica.Esquiva && !usaEsquiva && fuga != Vector2.Zero)
                rumo = Vector2.Zero;
            Aperta(rumo);
            if (usaEsquiva && eu.FracaoDaEspera <= 0)
                eu.PedeEsquiva();
            if (!Input.IsActionPressed("atacar"))
                Input.ActionPress("atacar");
            await Quadros(1);
            if (_fotos != null && quadro % 50 == 40)
                GetViewport().GetTexture().GetImage().SavePng($"{_fotos}/{Encontros[encontro].Nome} {Mapas[mapa]} {personagem} {tatica} {semente} {quadro:0000}.png".Replace(' ', '_'));
            int perda = vida - jogador.VidaAtual;
            if (_areaAtiva is not Campo) // morreu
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
        Input.ActionRelease("atacar");
        bool venceu = _areaAtiva is Campo && _partida.MonstrosAtuais.Count == 0;
        await Quadros(2);
        return (venceu, quadro / 60.0, derrotados, dano, golpes, avisos);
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
    private async Task MedeDesempenho()
    {
        GD.Print("inimigos | ms por quadro | quadros/s | pior quadro (ms) | nós");
        foreach (int e in new[] { 2, 6, 10, 12, 13 })
        {
            Monta(e, 1, 5, 1);
            await Quadros(90); // assenta: a área anterior ainda é liberada
            Input.ActionPress("atacar");
            ulong inicio = Time.GetTicksUsec(), antes = inicio, pior = 0;
            const int amostra = 240;
            for (int i = 0; i < amostra; i++)
            {
                _partida.Jogador.VidaAtual = 1000000; // mede o custo, não a morte
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ulong agora = Time.GetTicksUsec();
                pior = Math.Max(pior, agora - antes);
                antes = agora;
                foreach (var monstro in _partida.MonstrosAtuais)
                    monstro.VidaAtual = monstro.VidaMaxima; // e ninguém sai da conta
            }
            Input.ActionRelease("atacar");
            double ms = (Time.GetTicksUsec() - inicio) / 1000.0 / amostra;
            GD.Print($"{_total,8} | {ms:0.00} | {1000 / ms:0} | {pior / 1000.0:0.0} | {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}");
        }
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
