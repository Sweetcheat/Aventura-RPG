using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 18: a passagem da Floresta, os quatro Locais além dela, os
   bichos novos, a água, os caminhos, o descanso, a leitura e o sino. As regras
   em si estão em Motor.Tests; aqui, a ligação com o mundo. Só em modo headless. */
public partial class Jogo
{
    private static readonly int[] AlemDaFloresta = { Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_POUSO_DA_LEGUA, Mundo.LOCAL_ID_BREJO_DO_VAU, Mundo.LOCAL_ID_CAMPANARIO,
        Mundo.LOCAL_ID_LADEIRA, Mundo.LOCAL_ID_FAROL, Mundo.LOCAL_ID_RIBEIRA, Mundo.LOCAL_ID_PONTE_DOS_ARCOS, Mundo.LOCAL_ID_ALTO_DA_VIGIA,
        Mundo.LOCAL_ID_SOLEIRA, Mundo.LOCAL_ID_ESTALAGEM, Mundo.LOCAL_ID_PATIO_DOS_OFICIOS, Mundo.LOCAL_ID_RUA_DAS_CANDEIAS, Mundo.LOCAL_ID_CASA_DA_JANELA };

    private async Task<int> TestaEstrada()
    {
        _falhasMenus = 0;
        _prefixo = "F18";
        await TestaPassagem();
        await TestaLugares();
        await TestaBichosNovos();
        await TestaAguaECaminho();
        await TestaPainelDeLeitura();
        await TestaDescansoEAtalho();
        await TestaArmaduraNaTela();
        await TestaSino();
        return _falhasMenus;
    }

    private async Task Vai(int localId, Vector2? onde = null, bool vazio = false)
    {
        SoltaTudo();
        FechaPainelAberto();
        _partida.MoverPara(Mundo.LocalPorID(localId));
        _partida.Jogador.LocalAtual = Mundo.LocalPorID(localId);
        if (vazio)
            _partida.MonstrosAtuais.Clear();
        AtualizaInterface();
        if (onde is { } ponto)
            _areaAtiva.Jogador.Position = ponto;
        await Quadros(4);
    }

    private async Task TestaPassagem()
    {
        NovaAventura();
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        await Vai(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, new Vector2(730, 215), true);
        var saida = _areaAtiva.Saidas.Single(s => s.Destino.ID == Mundo.LOCAL_ID_ESTRADA_VELHA);
        Confere(saida.PodeInteragir && _areaAtiva.Pontos.All(p => !p.Disponivel), "a passagem está à vista e o casulo do mensageiro, fechado");
        saida.Interagir();
        await Quadros(3);
        Confere(_areaAtiva is AreaFloresta && _aviso.Visible && _spawnDestino == null, "sem vencer a Aranha, a passagem recusa e explica");

        _partida.Jogador.Feitos.Add(Mundo.FEITO_ID_ARANHA);
        await Vai(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, new Vector2(612, 226), true);
        Confere(_areaAtiva.PontoPerto?.Achado.ID == Mundo.ACHADO_ID_MENSAGEIRO && _dica.Visible, "vencida a Aranha, a bolsa do mensageiro pode ser examinada");
        Aciona("interagir");
        await Quadros(2);
        Confere(_painelAberto == _painelLeitura && _partida.Jogador.Quests.Any(q => q.Detalhes.ID == Mundo.QUEST_ID_QUARTA_CARTA), "a carta abre a leitura e a busca");
        Aciona("interagir");
        await Quadros(2);
        Confere(_painelAberto == null && !EmPausa, "a mesma tecla fecha a leitura");

        _areaAtiva.Jogador.Position = new Vector2(735, 215);
        await Quadros(6);
        _areaAtiva.Saidas.Single(s => s.Destino.ID == Mundo.LOCAL_ID_ESTRADA_VELHA).Interagir();
        await Quadros(4);
        Confere(_areaAtiva is AreaEstrada && _areaAtiva.Jogador.Position.DistanceTo(new Vector2(180, 752)) < 20f, "a passagem leva à Estrada Velha");
        Confere(_partida.MonstrosAtuais.Count == _areaAtiva.Inimigos.Count && _partida.MonstrosAtuais.Count > 30, "os encontros da Estrada estão nos seus lugares");
    }

    // As células de 16 a que o jogador chega a pé, desde onde está
    private HashSet<Vector2I> Alcancaveis()
    {
        var espaco = GetWorld2D().DirectSpaceState;
        var corpo = new PhysicsShapeQueryParameters2D { Shape = new CircleShape2D { Radius = 10f }, CollisionMask = Camadas.Barreiras };
        var visto = new HashSet<Vector2I>();
        var fila = new Queue<Vector2I>();
        fila.Enqueue((Vector2I)(_areaAtiva.Jogador.Position / 16).Floor());
        while (fila.TryDequeue(out var c) && visto.Count < 40000)
            foreach (var v in new[] { Vector2I.Right, Vector2I.Left, Vector2I.Up, Vector2I.Down })
            {
                if (visto.Contains(c + v))
                    continue;
                corpo.Transform = new Transform2D(0f, ((Vector2)(c + v) + new Vector2(0.5f, 0.5f)) * 16);
                if (espaco.IntersectShape(corpo).All(b => b["collider"].As<GodotObject>() is not StaticBody2D))
                {
                    visto.Add(c + v);
                    fila.Enqueue(c + v);
                }
            }
        return visto;
    }

    private static bool Chega(HashSet<Vector2I> celulas, Vector2 ponto, float folga = 20f) =>
        celulas.Any(c => ((Vector2)c * 16 + new Vector2(8, 8)).DistanceTo(ponto) <= folga);

    private async Task TestaLugares()
    {
        var entradas = new List<(int Local, Vector2 Onde, string De)>();
        foreach (int id in AlemDaFloresta.Append(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS).Append(Mundo.LOCAL_ID_POSTO_DE_GUARDA))
        {
            await Vai(id);
            entradas.AddRange(_areaAtiva.Saidas.Where(s => s.PosicaoEntradaDestino != null).Select(s => (s.Destino.ID, s.PosicaoEntradaDestino.Value, _areaAtiva.Local.Nome)));
        }
        foreach (int id in AlemDaFloresta)
        {
            await Vai(id);
            var local = Mundo.LocalPorID(id);
            var chao = Alcancaveis();
            Confere(chao.Count < 40000, $"{local.Nome}: a área é fechada ({chao.Count} células)");
            foreach (var saida in _areaAtiva.Saidas)
                Confere(Chega(chao, saida.Position), $"{local.Nome}: chega-se à saída para {saida.Destino.Nome}");
            foreach (var (_, onde, de) in entradas.Where(e => e.Local == id))
                Confere(Chega(chao, onde, 12f), $"{local.Nome}: quem vem de {de} chega em terreno livre");
            foreach (var ponto in _areaAtiva.Pontos)
                Confere(Chega(chao, ponto.Position, 30f), $"{local.Nome}: chega-se a '{ponto.Dica}'");
            foreach (var encontro in local.Encontros)
            {
                var soltos = Enumerable.Range(0, encontro.Quantidade).Select(i => _areaAtiva.LugarNoEncontro(encontro.Nome, i)).Where(p => !Chega(chao, p, 12f)).ToList();
                Confere(soltos.Count == 0, $"{local.Nome}: o encontro '{encontro.Nome}' nasce em terreno livre ({string.Join(" ", soltos)})");
                Confere(_areaAtiva.Jogador.Position.DistanceTo(_areaAtiva.LugarNoEncontro(encontro.Nome, 0)) > 180f, $"{local.Nome}: '{encontro.Nome}' não espera em cima da entrada");
            }
            foreach (var achado in Mundo.Achados.Where(a => a.LocalID == id))
                Confere(_areaAtiva.Pontos.Any(p => p.Achado == achado), $"{local.Nome}: '{achado.Titulo}' está no mapa");
        }
    }

    private async Task TestaBichosNovos()
    {
        var jogador = await NoCampo(Mundo.MONSTRO_ID_LOBO);
        var lobo = _areaAtiva.Inimigos[0];
        int golpes = 0;
        _areaAtiva.InimigoAtacou += _ => golpes++;
        jogador.Position = new Vector2(200, 600);
        lobo.Position = new Vector2(310, 600);
        Confere(await Ate(() => lobo.Avisando, 300), "o Lobo avisa a investida");
        await Ate(() => lobo.Investindo, 90);
        jogador.Position += new Vector2(0, 70); // sai da linha
        Confere(await Ate(() => lobo.Tonto, 60) && golpes == 0, "fora da linha, a investida passa e o Lobo fica tonto");

        jogador = await NoCampo(Mundo.MONSTRO_ID_LOBO);
        golpes = 0;
        _areaAtiva.InimigoAtacou += _ => golpes++;
        jogador.Position = new Vector2(200, 600);
        _areaAtiva.Inimigos[0].Position = new Vector2(310, 600);
        await Ate(() => _areaAtiva.Inimigos[0].Tonto, 400);
        Confere(golpes == 1, $"na linha, a investida fere uma vez ({golpes})");

        jogador = await NoCampo(Mundo.MONSTRO_ID_OCO);
        golpes = 0;
        _areaAtiva.InimigoAtacou += _ => golpes++;
        var oco = _areaAtiva.Inimigos[0];
        jogador.Position = new Vector2(200, 600);
        oco.Position = new Vector2(245, 600);
        Confere(await Ate(() => oco.Avisando, 400), "o Oco ergue os braços");
        jogador.Position = oco.Position - new Vector2(oco.AlcanceDoGolpe + 30f, 0);
        await Ate(() => !oco.Avisando, 120);
        await Quadros(4);
        Confere(golpes == 0, "fora do círculo, a pancada não fere");

        jogador = await NoCampo(Mundo.MONSTRO_ID_ECO);
        jogador.Position = new Vector2(200, 600);
        _areaAtiva.Inimigos[0].Position = new Vector2(330, 600);
        Confere(await Ate(() => _areaAtiva.Projeteis.Count() >= 3, 500) && _areaAtiva.Projeteis.All(p => p.Folha == "onda"), "o Eco solta três ondas");
    }

    private async Task TestaAguaECaminho()
    {
        // Um U aberto para o lado oposto ao do jogador: era a armadilha
        var jogador = await NoCampo(Mundo.MONSTRO_ID_RATO);
        foreach (var r in new[] { new Rect2(560, 560, 20, 140), new Rect2(560, 540, 160, 20), new Rect2(560, 700, 160, 20) })
        {
            var corpo = new StaticBody2D { Position = r.GetCenter() };
            corpo.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
            _areaAtiva.AddChild(corpo);
        }
        _areaAtiva.Grupo.Percepcao = 500f;
        jogador.Position = new Vector2(510, 630);
        _areaAtiva.Inimigos[0].Position = new Vector2(610, 630);
        Confere(await Ate(() => _areaAtiva.Inimigos[0].Position.DistanceTo(jogador.Position) < 45f, 600), "um inimigo sai de dentro de um obstáculo em U");

        // A água detém o passo e a esquiva, não o que voa
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA, new Vector2(300, 1100), true);
        jogador = _areaAtiva.Jogador;
        Input.ActionPress("mover_baixo");
        await Quadros(60);
        Aciona("esquivar");
        await Quadros(60);
        Input.ActionRelease("mover_baixo");
        float margem = jogador.Position.Y;
        Confere(margem is > 1105f and < 1200f, $"a água detém o passo e a esquiva ({margem:0})");
        var cuspe = new Projetil2D(null, jogador, jogador.Position + new Vector2(0, 160), Vector2.Up);
        bool chegou = false;
        cuspe.AoEncontrar = _ => chegou = true;
        _areaAtiva.Lanca(cuspe);
        Confere(await Ate(() => chegou, 120), "o cuspe atravessa a água");
    }

    private async Task TestaPainelDeLeitura()
    {
        // Baú guardado: enquanto o encontro vive, recusa; depois, entrega uma vez
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        _partida.Descansar();
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA);
        var bau = _areaAtiva.Pontos.Single(p => p.Achado?.ID == Mundo.ACHADO_ID_BAU_DA_CARAVANA);
        int ouro = _partida.Jogador.Ouro;
        Examina(bau);
        Confere(_painelAberto == null && _partida.Jogador.Ouro == ouro && _aviso.Visible, "com a matilha viva, o baú não se abre");
        _partida.MonstrosAtuais.Clear();
        Examina(bau);
        await Quadros(2);
        Confere(_painelAberto == _painelLeitura && _partida.Jogador.Ouro > ouro && EmPausa, "vencida a matilha, o baú entrega e o jogo espera a leitura");
        ouro = _partida.Jogador.Ouro;
        FechaPainelAberto();
        Examina(bau);
        Confere(_partida.Jogador.Ouro == ouro, "o baú só entrega uma vez");
        FechaPainelAberto();
        foreach (var achado in Mundo.Achados)
        {
            _painelLeitura.Escreve(achado.Titulo, achado.Texto, "+1");
            AlternaPainel(_painelLeitura);
            await Quadros(2);
            if (!new Rect2(Vector2.Zero, GetViewportRect().Size).Encloses(_painelLeitura.GetGlobalRect()))
                Confere(false, $"o texto de '{achado.Titulo}' cabe na tela");
            FechaPainelAberto();
        }
    }

    private async Task TestaDescansoEAtalho()
    {
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA);
        _partida.MonstrosAtuais.RemoveAll(m => m.Encontro == "carcaça");
        int restantes = _partida.MonstrosAtuais.Count;
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA);
        Confere(_partida.MonstrosAtuais.Count == restantes, "o que foi vencido na Estrada continua vencido ao voltar");
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        Confere(_areaAtiva is AreaEstrada && _partida.MonstrosAtuais.Count == restantes && _areaAtiva.Inimigos.Count == restantes, "e também depois de salvar e carregar ali");

        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        _partida.Jogador.VidaAtual = 3;
        _areaAtiva.Pontos.Single(p => p.Dica.Contains("fogo")).Gesto();
        await Quadros(2);
        Confere(_partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva, "junto ao fogo, a vida volta");
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA);
        Confere(_partida.MonstrosAtuais.Count > restantes, "e os caminhos voltam a ter passos");

        await Vai(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA));
        await Quadros(2);
        Confere(_areaAtiva is AreaPosto, "a portinhola do Posto não abre pelo lado de cá");
        _areaAtiva.Jogador.Position = _areaAtiva.Saidas.Single(s => s.Destino.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA).Position;
        await Quadros(4);
        Confere(_dica.Texto.Contains("Atalho trancado do outro lado: Pouso da Légua"), "e a dica conta por quê");
        Tecla(Key.E);
        await Quadros(2);
        Confere(_areaAtiva is AreaPosto && !_partida.Jogador.Fez(Mundo.ACHADO_ID_TRANCA), "insistir não a abre");
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        await TestaTranca();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        await Quadros(3);
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA));
        await Quadros(3);
        Confere(_areaAtiva is AreaPouso, "destrancada, liga o Pouso ao Posto nos dois sentidos");
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        Confere(_partida.Bloqueio(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA)) == null, "e continua aberta depois do save");
    }

    // Como quem não sabe da tranca: sobe a trilha e aperta a tecla da dica
    private async Task TestaTranca()
    {
        _areaAtiva.Jogador.Position = new Vector2(630, 210);
        Input.ActionPress("mover_cima");
        bool viu = await Ate(() => _dica.Visible && _dica.Texto.Contains("Destrancar o atalho: Posto de Guarda"), 60);
        Input.ActionRelease("mover_cima");
        Confere(viu && _areaAtiva.Jogador.Position.Y > 130, "subindo a trilha, a dica diz que é um atalho e para onde, sem contornar nada");
        Controles.Define("interagir", 0, new Controles.Entrada(false, (long)Key.G));
        await Quadros(2);
        Confere(_dica.Texto.StartsWith("G "), "com a tecla que o jogador escolheu");
        Tecla(Key.G);
        Controles.RestauraPadrao();
        await Quadros(2);
        Confere(_partida.Jogador.Fez(Mundo.ACHADO_ID_TRANCA) && _painelAberto == null && !EmPausa && _aviso.Texto.Contains("Atalho aberto"), "a passagem se abre à vista, com aviso");
        Tecla(Key.E);
        await Quadros(80);
        Confere(_areaAtiva is AreaPouso && _painelAberto == _painelLeitura, "e o texto vem depois, mesmo com a tecla repetida");
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA, new Vector2(646, 140));
        Confere(_dica.Texto.EndsWith("Ir para Posto de Guarda"), "aberta, é uma saída como as outras");
    }

    private async Task TestaArmaduraNaTela()
    {
        var gibao = (Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_GIBAO_DE_COURO);
        _partida.Jogador.AdicioneItemAoInventario(gibao);
        UsaItem(gibao);
        await Quadros(2);
        Confere(ReferenceEquals(_partida.Jogador.Armadura, gibao), "o inventário veste a armadura");
        // O painel de mensagens encolhe em grupo e volta a crescer sem sair da tela
        foreach (int linhas in new[] { 2, 5, 2, 5 })
        {
            _mensagens.MaximoDeLinhas = linhas;
            for (int i = 0; i < 6; i++)
                _mensagens.AdicionaMensagem("Mensagem.\n");
            await Quadros(2);
            if (!GetViewport().GetVisibleRect().Encloses(_mensagens.GetGlobalRect()))
                Confere(false, $"o painel de mensagens cabe na tela com {linhas} linhas");
        }
        AlternaPainel(_painelPersonagem);
        Confere(_painelPersonagem.Textos.Contains(gibao.Nome), "a ficha mostra a armadura");
        FechaPainelAberto();
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        Confere(_partida.Jogador.Armadura?.ID == gibao.ID, "vestida, continua vestida depois do save");
    }

    private async Task TestaSino()
    {
        await Vai(Mundo.LOCAL_ID_CAMPANARIO);
        Confere(_areaAtiva.Abafada && _areaAtiva.Musica == "", "Campanário recebe o jogador em silêncio");
        var sino = _areaAtiva.Pontos.Single(p => p.Achado?.ID == Mundo.ACHADO_ID_SINO);
        Examina(sino);
        await Quadros(2);
        Confere(_areaAtiva.Abafada && _painelAberto == _painelLeitura && !_partida.Jogador.Fez(Mundo.ACHADO_ID_SINO), "sem o badalo, o sino não toca");
        FechaPainelAberto();
        _partida.MonstrosAtuais.Clear();
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_BADALO));
        AtualizaInterface();
        SalvarJogo();
        Examina(sino);
        await Quadros(3);
        Confere(!_areaAtiva.Abafada && _areaAtiva.Musica == "campanario" && _painelAberto == null, "o sino devolve o som à vila, antes das palavras");
        Examina(sino); // apressado
        Confere(await Ate(() => _painelAberto == _painelLeitura, 240) && _painelLeitura.Textos.Contains("outro sino responde"), "e as palavras vêm depois, inteiras");
        FechaPainelAberto();
        CarregarJogo();
        await Quadros(3);
        Confere(_areaAtiva is AreaCampanario && _areaAtiva.Abafada, "carregado um save de antes do sino, a vila volta ao silêncio");
        Examina(_areaAtiva.Pontos.Single(p => p.Achado?.ID == Mundo.ACHADO_ID_SINO));
        await Quadros(260);
        FechaPainelAberto();
        await Vai(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        Confere(_areaAtiva.Fala.Contains("sino"), "o capitão ouviu o sino");
        await Vai(Mundo.LOCAL_ID_CAMPANARIO);
        Confere(!_areaAtiva.Abafada, "ao voltar, a vila continua com som");
        await Vai(Mundo.LOCAL_ID_PRACA);
    }
}
