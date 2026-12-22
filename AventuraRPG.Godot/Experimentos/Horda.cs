using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* Experimento (fora do jogo e da exportação): o combate real contra grupos cada
   vez maiores, para medir desempenho, cerco e legibilidade.
       <godot> --headless --fixed-fps 60 --path AventuraRPG.Godot res://Experimentos/Horda.tscn
   Mede sozinho cada tamanho, imprime uma tabela e encerra. Assim, sem esperar o
   relógio, o tempo por quadro é o custo da simulação; com janela (sem as duas
   opções), a tabela traz os quadros por segundo de verdade.
   Com "-- --jogar=30", fica aberto com 30 inimigos para jogar à mão. O F5 daqui
   grava num arquivo temporário, longe do save do jogo. */
public partial class Horda : Jogo
{
    protected override bool AutoTesta => false;

    protected override AreaLocal CriaArea(Local local) => local.ID == 99 ? new Arena(local) : base.CriaArea(local);

    public override void _Ready()
    {
        _caminhoSave = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aventura_horda.json");
        base._Ready();
        NovaAventura(); // sem passar pela tela de título
        // Um aventureiro do futuro: nível 12, com o Porrete
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        jogador.Forca += 22;
        jogador.Vigor += 11;
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        _partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));

        string jogar = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--jogar="));
        if (jogar != null)
            Entra(int.Parse(jogar.Substring(8)));
        else
            _ = Mede();
    }

    private void Entra(int inimigos)
    {
        var monstros = Enumerable.Range(0, inimigos)
            .Select(i => Mundo.MonstroPorID(i % 4 == 3 ? Mundo.MONSTRO_ID_COBRA : Mundo.MONSTRO_ID_RATO)).ToList();
        _partida.Jogador.VidaAtual = _partida.Jogador.VidaMaximaEfetiva;
        _partida.MoverPara(new Local(99, "Arena", "Experimento.", null, null, monstros));
        AtualizaInterface();
    }

    private async Task Mede()
    {
        GD.Print("inimigos | ms por quadro | quadros/s | no alcance (máx.) | golpes por segundo no jogador | derrotados em 3 s");
        foreach (int inimigos in new[] { 3, 10, 25, 50, 100 })
        {
            Entra(inimigos);
            await Quadros(60); // assenta: a área anterior ainda é liberada
            _partida.Jogador.VidaAtual = 1000000; // mede o cerco, não a morte
            Input.ActionPress("atacar");
            int cerco = 0, golpes = 0, vida = _partida.Jogador.VidaAtual;
            ulong inicio = Time.GetTicksMsec();
            for (int i = 0; i < 180; i++)
            {
                await Quadros(1);
                cerco = Mathf.Max(cerco, _areaAtiva.Inimigos.Count(x => x.Position.DistanceTo(_areaAtiva.Jogador.Position) <= Inimigo2D.DistanciaAtaque));
                if (_partida.Jogador.VidaAtual < vida)
                    golpes++;
                vida = _partida.Jogador.VidaAtual;
                if (i == 60 && OS.GetEnvironment("AVENTURA_SAIDA") is { Length: > 0 } pasta && DisplayServer.GetName() != "headless")
                    GetViewport().GetTexture().GetImage().SavePng($"{pasta}/horda_{inimigos}.png");
            }
            Input.ActionRelease("atacar");
            double ms = (Time.GetTicksMsec() - inicio) / 180.0;
            GD.Print($"{inimigos,8} | {ms:0.00} | {1000 / ms:0} | {cerco} | {golpes / 3.0:0.0} | {inimigos - _partida.MonstrosAtuais.Count}");
        }
        GetTree().Quit();
    }

    private async Task Quadros(int n)
    {
        for (int i = 0; i < n; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    // Um campo aberto, com os inimigos em anéis em volta do jogador
    private partial class Arena : AreaLocal
    {
        public Arena(Local local) : base(local) { }

        protected override Vector2 PosicaoSpawn => new Vector2(600, 450);
        protected override Rect2 LimitesCamera => new Rect2(0, 0, 1200, 900);

        protected override List<Vector2> PosicoesInimigos => Enumerable.Range(0, Local.MonstrosVivosAqui.Count)
            .Select(i => PosicaoSpawn + Vector2.FromAngle(i * 2.4f) * (60f + 9f * Mathf.Sqrt(i) * 1.2f)).ToList();

        protected override void CriaCenario()
        {
            YSortEnabled = true;
            var tiles = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
            var chao = CriaCamada("Chao", "res://assets/arte/chao_floresta.png", tiles);
            chao.ZIndex = -3;
            for (int coluna = 0; coluna < 38; coluna++)
                for (int linha = 0; linha < 29; linha++)
                    chao.SetCell(new Vector2I(coluna, linha), 0, tiles[Variacao(coluna, linha, 3)]);
        }
    }
}
