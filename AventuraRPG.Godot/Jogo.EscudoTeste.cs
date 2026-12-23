using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 22-A.1: o escudo no mundo, pela tecla de verdade. As contas (quanto
   segura, quanto custa) são dos Motor.Tests; aqui, para onde ele está virado, por onde cada
   golpe chega, o que o interrompe e o que a tela mostra. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaEscudos()
    {
        _falhasMenus = 0;
        _prefixo = "F22-A.1";
        LimpaAventuras();
        NovaAventura();
        await TestaDirecoes();
        await TestaChegadas();
        await TestaEscudoEGolpes();
        await TestaEscudoInterrompido();
        TestaEscudoNaTela();
        TestaTeclaDoEscudo();
        await TestaOndeEstao();
        SoltaEscudo();
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    private static void SoltaEscudo()
    {
        SoltaTudo();
        Input.ActionRelease("bloquear");
    }

    // No campo, com este escudo e uma espada, fôlego cheio; os inimigos ficam onde se puser
    private async Task<Jogador2D> ComEscudo(int escudo, params int[] monstros)
    {
        SoltaEscudo();
        await NoCampo(monstros);
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        jogador.Vigor = 20;
        if (!jogador.Tem(Mundo.ItemPorID(escudo)))
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(escudo));
        _partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA));
        _partida.Equipar(Peca(escudo), new Lugar(Slot.MaoSecundaria, jogador.ConjuntoAtivo));
        jogador.VidaAtual = 100000;
        _recargaGolpe = _golpePedido = 0;
        foreach (var inimigo in _areaAtiva.Inimigos)
        {
            inimigo.ProcessMode = ProcessModeEnum.Disabled; // só os golpes do teste
            (inimigo.Monstro.DanoMinimo, inimigo.Monstro.DanoMaximo) = (20, 20);
            inimigo.Monstro.VidaAtual = inimigo.Monstro.VidaMaxima = 100000;
        }
        AtualizaInterface();
        _partida.PassaTempo(100);
        await Quadros(2);
        return _areaAtiva.Jogador;
    }

    // Quanto a vida cai com este golpe
    private int Sofre(Action golpe)
    {
        int antes = _partida.Jogador.VidaAtual;
        _partida.Folego = Partida.FolegoMaximo;
        golpe();
        return antes - _partida.Jogador.VidaAtual;
    }

    // ---- Para onde ele está virado ----

    private async Task TestaDirecoes()
    {
        var eu = await ComEscudo(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Mundo.MONSTRO_ID_RATO);
        var rato = _areaAtiva.Inimigos[0];
        rato.Position = eu.Position + new Vector2(400, 0);
        foreach (var (acoes, rumo) in new[]
        {
            (new[] { "mover_direita" }, Vector2.Right), (new[] { "mover_esquerda" }, Vector2.Left), (new[] { "mover_cima" }, Vector2.Up), (new[] { "mover_baixo" }, Vector2.Down),
            (new[] { "mover_direita", "mover_cima" }, new Vector2(1, -1)), (new[] { "mover_esquerda", "mover_baixo" }, new Vector2(-1, 1)),
            (new[] { "mover_direita", "mover_baixo" }, new Vector2(1, 1)), (new[] { "mover_esquerda", "mover_cima" }, new Vector2(-1, -1)),
        })
        {
            SoltaEscudo();
            eu.Position = new Vector2(300, 400);
            foreach (string acao in acoes)
                Input.ActionPress(acao);
            Input.ActionPress("bloquear");
            await Quadros(4);
            // Uma tecla da diagonal se solta antes da outra
            Input.ActionRelease(acoes[0]);
            await Quadros(2);
            SoltaTudo();
            await Quadros(3);
            var certo = rumo.Normalized();
            bool frente = eu.EmGuarda && eu.Frente.DistanceTo(certo) < 0.01f;
            bool lados = true;
            for (int graus = 0; graus < 360; graus += 15)
            {
                rato.Position = eu.Position + certo.Rotated(Mathf.DegToRad(graus)) * 40f;
                int volta = Math.Min(graus, 360 - graus);
                lados &= Sofre(() => AoInimigoAtacou(rato)) == (volta <= 60 ? 8 : 20);
            }
            Confere(frente && lados, $"virado para {certo.Round()}: segura 60 graus de cada lado, e só");
        }

        // Em guarda, anda mais devagar, e parado vira para a ameaça
        SoltaEscudo();
        eu.Position = new Vector2(300, 400);
        rato.Position = new Vector2(300, 700);
        await Quadros(2);
        var de = eu.Position;
        Input.ActionPress("mover_direita");
        await Quadros(30);
        float livre = eu.Position.X - de.X;
        eu.Position = de;
        Input.ActionPress("bloquear");
        await Quadros(30);
        float emGuarda = eu.Position.X - de.X;
        Confere(emGuarda > livre * 0.45f && emGuarda < livre * 0.65f, $"com o escudo erguido, o passo encurta ({livre:0} e {emGuarda:0} px)");
        Input.ActionPress("mover_baixo");
        Input.ActionRelease("mover_direita");
        await Quadros(3);
        Confere(eu.Frente == Vector2.Down && eu.Animacao == "run_down", "andar vira o escudo, e o corpo com ele");
        SoltaEscudo();
        await Quadros(2);
        Confere(!eu.EmGuarda && CorpoNoMundo is { ComEscudoErguido: false, EscudoNoBraco: Mundo.ITEM_ID_ESCUDO_DE_TABUAS }, "soltar a tecla o baixa, e ele continua no braço");
    }

    // ---- Por onde os golpes chegam ----

    private async Task TestaChegadas()
    {
        var eu = await ComEscudo(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Mundo.MONSTRO_ID_SAPO_CUSPIDOR, Mundo.MONSTRO_ID_LOBO, Mundo.MONSTRO_ID_REFLEXO, Mundo.MONSTRO_ID_APAGADOR, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_ECO);
        var (sapo, lobo, reflexo, apagador, rato, eco) = (_areaAtiva.Inimigos[0], _areaAtiva.Inimigos[1], _areaAtiva.Inimigos[2], _areaAtiva.Inimigos[3], _areaAtiva.Inimigos[4], _areaAtiva.Inimigos[5]);
        foreach (var inimigo in _areaAtiva.Inimigos)
            inimigo.Position = new Vector2(900, 700);
        eu.Encara(Vector2.Right);
        Input.ActionPress("bloquear");
        await Quadros(2);
        Confere(eu.EmGuarda && eu.Frente == Vector2.Right && CorpoNoMundo.ComEscudoErguido, "parado e sem ameaça, ergue-se para onde se olha");

        async Task<int> Leva(Inimigo2D de, Vector2 direcao)
        {
            _partida.Folego = Partida.FolegoMaximo;
            int vida = _partida.Jogador.VidaAtual;
            var gota = Lanca(de, eu.Position - direcao * 60f, direcao);
            de.Position = eu.Position + direcao * 300f; // o autor já está do outro lado: vale por onde ela chega
            await Ate(() => !IsInstanceValid(gota), 60);
            await Quadros(1);
            return vida - _partida.Jogador.VidaAtual;
        }
        Confere(await Leva(sapo, Vector2.Left) == 8 && await Leva(sapo, Vector2.Right) == 20 && await Leva(sapo, Vector2.Down) == 20 && await Leva(sapo, new Vector2(-1, 1).Normalized()) == 8,
            "o projétil é seguro por onde chega, onde quer que o autor esteja");
        Confere(await Leva(eco, Vector2.Left) == 17, "a onda do Eco, que é som, o escudo de tábuas quase não segura");
        eco.Position = sapo.Position = new Vector2(900, 700);

        // Vários no mesmo quadro: cada um pela sua direção
        rato.Position = eu.Position + new Vector2(40, 0);
        apagador.Position = eu.Position + new Vector2(-40, 0);
        Confere(Sofre(() => { AoInimigoAtacou(rato); AoInimigoAtacou(apagador); }) == 28, "dois ao mesmo tempo, um pela frente e outro pelas costas: segura um");

        // O Reflexo surge debaixo dos pés; a campânula cai do alto
        reflexo.Position = eu.Position + new Vector2(20, 0);
        Confere(!reflexo.Bloqueavel && Sofre(() => AoInimigoAtacou(reflexo)) == 20, "o que surge debaixo dos pés não se bloqueia");
        int antes = _partida.Jogador.VidaAtual;
        AoInimigoDisparou(apagador, Vector2.Zero);
        var campanula = _areaAtiva.GetChildren().OfType<Campanula2D>().Last();
        Confere(campanula.GetChildren().OfType<Node2D>().Any(n => n.Position == Efeitos.AlturaDoSemBloqueio && n.Visible), "um sinal avisa a quem tem escudo");
        await Quadros(65);
        Confere(antes - _partida.Jogador.VidaAtual == 20, "nem o que cai do alto");

        // A investida vem do lado de onde correu, mesmo com o Lobo já em cima, e o escudo a detém
        foreach (var inimigo in _areaAtiva.Inimigos.Where(i => i != lobo))
            inimigo.Position = new Vector2(900, 700);
        foreach (var (lado, seguro) in new[] { (Vector2.Right, true), (Vector2.Left, false) })
        {
            SoltaEscudo();
            _partida.PassaTempo(5);
            eu.Position = new Vector2(300, 400);
            lobo.Position = eu.Position + lado * 110f;
            lobo.ProcessMode = ProcessModeEnum.Inherit;
            await Ate(() => lobo.Avisando, 400);
            eu.Encara(Vector2.Right);
            _seguravaEscudo = true; // sem que a tecla o vire para o Lobo
            Input.ActionPress("bloquear");
            _partida.Folego = Partida.FolegoMaximo;
            int vida = _partida.Jogador.VidaAtual;
            await Ate(() => _partida.Jogador.VidaAtual < vida, 120);
            await Quadros(2);
            int dano = vida - _partida.Jogador.VidaAtual;
            Confere(dano == (seguro ? 8 : 20) && (!seguro || lobo.Tonto && lobo.Position.X > eu.Position.X - 5f), $"a investida {(seguro ? "de frente é segura, e o Lobo para ali, tonto" : "pelas costas passa inteira")} ({dano})");
            await Ate(() => !lobo.Investindo, 60);
            lobo.ProcessMode = ProcessModeEnum.Disabled;
        }
    }

    // ---- Com os outros gestos ----

    private async Task TestaEscudoEGolpes()
    {
        var eu = await ComEscudo(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Mundo.MONSTRO_ID_RATO);
        var rato = _areaAtiva.Inimigos[0];
        rato.Position = eu.Position + new Vector2(40, 0);
        eu.Encara(Vector2.Right);
        Input.ActionPress("bloquear");
        Input.ActionPress("atacar");
        await Quadros(50);
        Confere(eu.EmGuarda && rato.Monstro.VidaAtual == 100000, "com o escudo seguro, o ataque seguro não golpeia: não se faz as duas coisas de graça");
        Aciona("atacar");
        await Quadros(2);
        Confere(rato.Monstro.VidaAtual < 100000 && !eu.EmGuarda && Sofre(() => AoInimigoAtacou(rato)) == 20, "um toque golpeia, e abre a guarda");
        await Quadros(24);
        Confere(eu.EmGuarda && Sofre(() => AoInimigoAtacou(rato)) == 8, "que se fecha sozinha, para quem ele golpeou");
        Input.ActionRelease("bloquear");
        int vida = rato.Monstro.VidaAtual;
        await Quadros(50);
        Confere(rato.Monstro.VidaAtual < vida, "solto o escudo, o ataque seguro volta a golpear");
        SoltaTudo();
        await Quadros(50);

        // A esquiva vem antes de tudo
        Input.ActionPress("bloquear");
        await Quadros(2);
        Aciona("esquivar");
        await Quadros(4);
        Confere(eu.Esquivando && eu.Intocavel && !eu.EmGuarda && Sofre(() => AoInimigoAtacou(rato)) == 0, "de escudo erguido, esquivar funciona na hora");
        Confere(await Ate(() => eu.EmGuarda, 60) && eu.Frente.Dot((rato.Position - eu.Position).Normalized()) > 0.99f, "e ele volta quando a esquiva acaba, virado para quem ameaça");

        // Um toque no vazio não o tira da diagonal
        var onde = rato.Position;
        rato.Position = new Vector2(900, 700);
        eu.Encara(new Vector2(1, -1));
        await Quadros(40);
        Aciona("atacar");
        await Ate(() => !eu.EmGuarda, 60);
        await Ate(() => eu.EmGuarda, 60);
        Confere(eu.EmGuarda && eu.Frente.DistanceTo(new Vector2(1, -1).Normalized()) < 0.01f, "um golpe no vazio não o tira da diagonal");
        rato.Position = onde;
        await Quadros(50); // a recuperação do golpe

        // Uma habilidade o baixa enquanto dura
        _partida.Jogador.Aprende(Hab(Mundo.HABILIDADE_ID_CORTE_GIRATORIO));
        _partida.DefinirAtalho(TipoDeArma.Espada, 0, Hab(Mundo.HABILIDADE_ID_CORTE_GIRATORIO));
        _partida.Folego = Partida.FolegoMaximo;
        Aciona("habilidade_1");
        await Quadros(3);
        Confere(_uso != null && !eu.EmGuarda, "uma habilidade sai da guarda");
        Confere(await Ate(() => _uso == null && eu.EmGuarda, 180), "e a devolve no fim");

        // Rompida, e outra vez de pé
        _partida.Folego = 0.2;
        rato.Position = eu.Position + eu.Frente * 40f;
        AoInimigoAtacou(rato);
        await Quadros(2);
        Confere(_partida.Ruptura > 0 && !eu.EmGuarda && _cinta.TextoEscudo.EndsWith("rompida"), "sem fôlego, a guarda se rompe, e a cinta mostra");
        vida = rato.Monstro.VidaAtual;
        await Quadros(20);
        Aciona("atacar");
        await Quadros(3);
        Confere(rato.Monstro.VidaAtual < vida, "rompida, ainda se golpeia");
        Confere(await Ate(() => eu.EmGuarda, 130), "e volta sozinha");
        SoltaEscudo();
    }

    // ---- O que o interrompe ----

    private async Task TestaEscudoInterrompido()
    {
        var eu = await ComEscudo(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Mundo.MONSTRO_ID_RATO);
        var jogador = _partida.Jogador;
        Tem(Mundo.ITEM_ID_LANCA_DE_PESCA);
        _partida.Equipar(Peca(Mundo.ITEM_ID_LANCA_DE_PESCA), new Lugar(Slot.MaoPrincipal, 3 - jogador.ConjuntoAtivo));
        Input.ActionPress("bloquear");
        await Quadros(3);
        _partida.Folego = 1.5;
        TrocarConjunto();
        await Quadros(2);
        Confere(!eu.EmGuarda && jogador.Escudo == null && CorpoNoMundo.EscudoNoBraco == 0 && _cinta.TextoEscudo == "" && !_atalhos.Text.Contains("bloquear"), "com a Lança, de duas mãos, não há escudo nem na mão nem na tela");
        TrocarConjunto();
        await Quadros(2);
        Confere(eu.EmGuarda && _partida.Folego < 1.6, "de volta, ergue-se de novo, com o fôlego que havia");

        // De um escudo a outro, sem soltar a tecla: o passo é o do que está na mão
        Tem(Mundo.ITEM_ID_PAVES_DA_GUARDA, Mundo.ITEM_ID_PORRETE);
        _partida.PassaTempo(10);
        _partida.Equipar(Peca(Mundo.ITEM_ID_PORRETE), new Lugar(Slot.MaoPrincipal, 3 - jogador.ConjuntoAtivo));
        _partida.Equipar(Peca(Mundo.ITEM_ID_PAVES_DA_GUARDA), new Lugar(Slot.MaoSecundaria, 3 - jogador.ConjuntoAtivo));
        async Task<float> Anda()
        {
            eu.Position = new Vector2(200, 500);
            Input.ActionPress("mover_direita");
            await Quadros(30);
            Input.ActionRelease("mover_direita");
            return eu.Position.X - 200;
        }
        await Quadros(3);
        float comTabuas = await Anda();
        TrocarConjunto();
        await Quadros(2);
        Confere(eu.EmGuarda && jogador.Escudo.ID == Mundo.ITEM_ID_PAVES_DA_GUARDA && await Anda() < comTabuas * 0.85f, "de um escudo a outro sem soltar a tecla, anda-se ao passo do novo");
        TrocarConjunto();
        await Quadros(2);

        // Pausa e inventário: nada corre; ao voltar, vale a tecla
        AlternaPainel(_painelInventario);
        double folego = _partida.Folego;
        await Quadros(20);
        Confere(GetTree().Paused && _partida.Folego == folego && _painelInventario.Modelo.EscudoNoBraco == Mundo.ITEM_ID_ESCUDO_DE_TABUAS, "no inventário o tempo para, e o modelo mostra o escudo");
        Input.ActionRelease("bloquear");
        FechaPainelAberto();
        await Quadros(2);
        Confere(!eu.EmGuarda, "solta lá dentro, a guarda está baixa na volta");
        Input.ActionPress("bloquear");
        await Quadros(2);
        Tecla(Key.Escape);
        await Quadros(10);
        Tecla(Key.Escape);
        await Quadros(2);
        Confere(!EmPausa && eu.EmGuarda, "e, segura através da pausa, continua de pé");

        // Beber não a baixa; perder a janela, sim
        Tem(Mundo.ITEM_ID_POCAO_DE_CURA);
        jogador.VidaAtual = 5;
        int pocoes = _partida.Quantidade(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        Aciona("usar_pocao");
        await Quadros(2);
        Confere(_partida.Quantidade(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA)) == pocoes - 1 && eu.EmGuarda, "bebe-se de escudo erguido");
        _Notification((int)NotificationApplicationFocusOut);
        await Quadros(2);
        Confere(!eu.EmGuarda && !Input.IsActionPressed("bloquear"), "a janela que perde o foco solta a tecla");

        // Save, área, outra aventura e morte
        await Vai(Mundo.LOCAL_ID_PRACA);
        Input.ActionPress("bloquear");
        await Quadros(3);
        Confere(_areaAtiva.Jogador.EmGuarda, "noutro lugar, a tecla segura o ergue de novo");
        SoltaEscudo();
        await Quadros(2);
        SalvarJogo();
        CarregarJogo();
        await EsperaTransicao();
        await Quadros(3);
        Confere(_partida.Jogador.Escudo?.ID == Mundo.ITEM_ID_ESCUDO_DE_TABUAS && !_areaAtiva.Jogador.EmGuarda && !_partida.EscudoErguido && CorpoNoMundo.EscudoNoBraco != 0, "carregar traz o escudo, baixo");
        NovaAventura(2, "Iara", Aparencia.Feminina);
        await Quadros(3);
        Confere(_partida.Jogador.Escudo == null && CorpoNoMundo.EscudoNoBraco == 0 && _cinta.TextoEscudo == "", "outra aventura não o herda");
        int recusas = _areaAtiva.GetChildren().OfType<Label>().Count();
        Aciona("bloquear");
        Confere(_areaAtiva.GetChildren().OfType<Label>().Count() == recusas + 1, "sem escudo, a tecla diz por que nada acontece");

        eu = await ComEscudo(Mundo.ITEM_ID_BROQUEL, Mundo.MONSTRO_ID_RATO);
        Input.ActionPress("bloquear");
        await Quadros(3);
        _partida.Jogador.VidaAtual = 1;
        _areaAtiva.Inimigos[0].Position = eu.Position - eu.Frente * 40f;
        AoInimigoAtacou(_areaAtiva.Inimigos[0]);
        Confere(_partida.UltimaMorte != null && !_partida.EscudoErguido, "cair baixa o escudo");
        var caido = CorpoNoMundo;
        Confere(caido.Offset != Vector2.Zero && caido.GetChildren().OfType<Sprite2D>().Any(e => e.Visible && new Rect2(caido.Offset, new Vector2(Figurino.Largura, 36)).HasPoint(e.Position)), "e ele tomba com o corpo, no braço");
        SoltaEscudo();
        await EsperaTransicao();
        await Quadros(3);
        Confere(_partida.Jogador.Escudo?.ID == Mundo.ITEM_ID_BROQUEL && !_areaAtiva.Jogador.EmGuarda, "e ele acorda com quem o levava");
    }

    // ---- O que a tela diz ----

    private void TestaEscudoNaTela()
    {
        AtualizaInterface();
        Confere(_cinta.MostrandoFolego && _cinta.TextoEscudo.StartsWith(Controles.Texto("bloquear") + ":") && _atalhos.Text.Contains($"{Controles.Texto("bloquear")} bloquear"), "a cinta mostra o escudo, a tecla e o fôlego, mesmo a quem não sabe habilidade nenhuma");
        foreach (var escudo in Mundo.Itens.OfType<Escudo>())
        {
            string texto = PainelInventario.Descricao(_partida, escudo);
            Confere(texto.Contains($"{escudo.Fisico}%") && texto.Contains($"{escudo.Magico}%") && texto.Contains($"{escudo.Angulo} graus") && texto.Contains($"{escudo.Sustento} de dano"), $"{escudo.Nome}: a ficha diz quanto, por onde e a que custo");
        }
        var j = _partida.Jogador;
        var (antes, depois) = j.Compara((Equipamento)Mundo.ItemPorID(Mundo.ITEM_ID_LANCA_DE_PESCA), new Lugar(Slot.MaoPrincipal, j.ConjuntoAtivo));
        Confere(Comparacao.Resumo(antes, depois).Contains("bloqueio físico -"), "a comparação conta a perda do escudo para uma arma de duas mãos");

        // Nenhuma peça da ficha faz a janela passar da tela
        foreach (var escudo in Mundo.Itens.OfType<Escudo>().Where(e => !j.Tem(e)))
            j.AdicioneItemAoInventario(escudo);
        AlternaPainel(_painelInventario);
        bool cabe = true;
        foreach (var espaco in _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().Where(e => e.Item?.Detalhes is Escudo or Arma).ToList())
        {
            espaco.GrabFocus();
            cabe &= _painelInventario.GetCombinedMinimumSize().Y <= 720f;
        }
        Confere(cabe, "a ficha de um escudo cabe na janela");
        FechaPainelAberto();
    }

    private void TestaTeclaDoEscudo()
    {
        Confere(Controles.Acoes.SelectMany(a => new[] { Controles.Vaga(a.Id, 0), Controles.Vaga(a.Id, 1) }).Where(e => !e.Vazia).GroupBy(e => e).All(g => g.Count() == 1), "nenhuma tecla padrão serve a duas ações");
        File.WriteAllText(Preferencias.Caminho, $"[controles]\natacar=\"tecla:{(long)Key.Ctrl},mouse:3\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("atacar") == "Ctrl" && Controles.Texto("bloquear") is not ("-" or "Ctrl" or "Mouse meio"), $"quem já usava as teclas dele fica com elas, e o escudo recebe outra ({Controles.Texto("bloquear")})");
        File.Delete(Preferencias.Caminho);
        Preferencias.Carrega();
        Confere(Controles.Texto("bloquear") == "Ctrl", "o padrão é Ctrl");
    }

    // ---- Onde se conseguem ----

    private async Task TestaOndeEstao()
    {
        LimpaAventuras();
        NovaAventura();
        Tem(Mundo.ITEM_ID_PASSE_AVENTUREIRO);
        await Vai(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        await Le(Mundo.ACHADO_ID_ARMEIRO_DO_POSTO);
        FechaPainelAberto();
        Confere(_partida.Jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_ESCUDO_DE_TABUAS)), "o capitão dá o primeiro, no Posto");
        var peca = Peca(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        Equipa(() => _partida.Equipar(peca, _partida.LugarPadrao((Escudo)peca.Detalhes)));
        Confere(_mensagens.Texto.Contains($"Segure {Controles.Texto("bloquear")}"), "equipado, diz-se como usá-lo");
        await Vai(Mundo.LOCAL_ID_PONTE_DOS_ARCOS, vazio: true);
        await Le(Mundo.ACHADO_ID_PAVES);
        FechaPainelAberto();
        Confere(_partida.Jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_PAVES_DA_GUARDA)), "o pavês está na ponte");
    }
}
