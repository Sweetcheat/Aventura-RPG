using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 20: a jornada de Campanário à Cidade, os bichos do vale, os
   requisitos, as joias, a poção encorpada e o mapa, como o jogador os encontra. O terreno
   das áreas é de TestaLugares; as regras, de Motor.Tests. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaVale()
    {
        _falhasMenus = 0;
        _prefixo = "F20";
        await TestaBichosDoVale();
        await TestaRequisitosNaTela();
        await TestaPocoesNaTela();
        await TestaJornadaDoVale();
        await TestaMapa();
        return _falhasMenus;
    }

    // Usa a saída como o jogador: em cima dela, com a tecla
    private async Task Sai(int destino)
    {
        FechaPainelAberto();
        _areaAtiva.Jogador.Position = _areaAtiva.Saidas.Single(s => s.Destino.ID == destino).Position;
        await Quadros(5);
        Tecla(Key.E);
        await Quadros(5);
    }

    // Vai até o achado, aperta a tecla e espera o texto
    private async Task Le(int achadoId, int quadros = 5)
    {
        FechaPainelAberto();
        _areaAtiva.Jogador.Position = _areaAtiva.Pontos.Single(p => p.Achado?.ID == achadoId).Position + new Vector2(0, 14);
        await Quadros(5);
        Tecla(Key.E);
        await Ate(() => _painelAberto == _painelLeitura, quadros);
    }

    private EspacoItem EspacoDe(int item) => _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().First(e => e.Item?.Detalhes.ID == item);

    // ---- Os bichos ----

    private async Task TestaBichosDoVale()
    {
        int golpes = 0;
        async Task<(Jogador2D, Inimigo2D)> Frente(int id, float distancia)
        {
            var j = await NoCampo(id);
            golpes = 0;
            _areaAtiva.InimigoAtacou += _ => golpes++;
            j.Position = new Vector2(200, 600);
            _areaAtiva.Inimigos[0].Position = new Vector2(200 + distancia, 600);
            return (j, _areaAtiva.Inimigos[0]);
        }

        var (jogador, traca) = await Frente(Mundo.MONSTRO_ID_TRACA, 40);
        Confere(await Ate(() => golpes == 1, 400), "a Traça morde");
        float perto = traca.Distancia;
        await Quadros(45);
        Confere(traca.Distancia > perto + 30, $"e se afasta logo depois ({perto:0} > {traca.Distancia:0})");

        Inimigo2D vigia;
        (jogador, vigia) = await Frente(Mundo.MONSTRO_ID_VIGIA, 90);
        Confere(await Ate(() => vigia.Avisando, 400) && vigia.EmLinha, "o Vigia aponta o pique, em linha");
        await Quadros(35);
        jogador.Position += new Vector2(0, 45); // um passo de lado, já travada a mira
        await Ate(() => !vigia.Avisando, 90);
        await Quadros(3);
        Confere(golpes == 0 && vigia.Tonto, "de lado, a estocada passa e ele fica exposto");
        (jogador, vigia) = await Frente(Mundo.MONSTRO_ID_VIGIA, 90);
        await Ate(() => vigia.Tonto, 500);
        Confere(golpes == 1, $"na linha, ela fere uma vez ({golpes})");

        Inimigo2D reflexo;
        (jogador, reflexo) = await Frente(Mundo.MONSTRO_ID_REFLEXO, 120);
        Confere(await Ate(() => reflexo.Avisando, 400), "o Reflexo some");
        await Quadros(40);
        var marca = reflexo.CentroDoGolpe;
        jogador.Position += new Vector2(0, 90);
        await Ate(() => !reflexo.Avisando, 90);
        await Quadros(2);
        Confere(golpes == 0 && reflexo.Position.DistanceTo(marca) < 12f && reflexo.Tonto, "reaparece onde a marca estava; fora dela, não fere, e fica exposto");
        (jogador, reflexo) = await Frente(Mundo.MONSTRO_ID_REFLEXO, 120);
        await Ate(() => reflexo.Tonto, 500);
        Confere(golpes == 1, "quem fica parado é atingido");

        Inimigo2D acendedor;
        (jogador, acendedor) = await Frente(Mundo.MONSTRO_ID_ACENDEDOR, 180);
        Confere(await Ate(() => _areaAtiva.Projeteis.Any(), 500) && _areaAtiva.Projeteis.First().Folha == "faisca", "sozinho, o Acendedor atira");

        // Com um ferido ao lado, acode; interrompido, não cura
        async Task<(Inimigo2D, Monstro)> Dupla()
        {
            var j = await NoCampo(Mundo.MONSTRO_ID_ACENDEDOR, Mundo.MONSTRO_ID_VIGIA);
            var luz = _areaAtiva.Inimigos.First(i => i.Monstro.ID == Mundo.MONSTRO_ID_ACENDEDOR);
            var outro = _areaAtiva.Inimigos.First(i => i != luz);
            j.Position = new Vector2(200, 600);
            luz.Position = new Vector2(400, 600);
            outro.Position = new Vector2(330, 500);
            outro.Monstro.VidaAtual = 40;
            return (luz, outro.Monstro);
        }
        var (quemAcode, ferido) = await Dupla();
        Confere(await Ate(() => quemAcode.Socorrendo, 500) && ferido.VidaAtual == 40, "com um aliado ferido, ele acode, e a luz leva um tempo");
        Confere(await Ate(() => !quemAcode.Socorrendo, 150) && ferido.VidaAtual == 40 + quemAcode.Monstro.Socorro, $"ao fim, o aliado recupera vida ({ferido.VidaAtual})");
        (quemAcode, ferido) = await Dupla();
        await Ate(() => quemAcode.Socorrendo, 500);
        await Quadros(20);
        quemAcode.MostraGolpe(Vector2.Right, 200f);
        await Quadros(3);
        Confere(!quemAcode.Socorrendo && ferido.VidaAtual == 40, "um golpe no Acendedor apaga o socorro");

        var (_, alferes) = await Frente(Mundo.MONSTRO_ID_ALFERES, 150);
        Confere(await Ate(() => alferes.Avisando, 500) && alferes.EmLinha, "de longe, o Alferes estoca");
        (jogador, alferes) = await Frente(Mundo.MONSTRO_ID_ALFERES, 50);
        Confere(await Ate(() => alferes.Avisando, 500) && !alferes.EmLinha, "de perto, bate em volta");
        (jogador, alferes) = await Frente(Mundo.MONSTRO_ID_ALFERES, 150);
        alferes.Monstro.VidaAtual = alferes.Monstro.VidaMaxima / 3;
        await Ate(() => alferes.Avisando, 500);
        int avisos = 0;
        bool antes = true;
        for (int i = 0; i < 200 && !alferes.Tonto; i++)
        {
            _partida.Jogador.VidaAtual = _partida.Jogador.VidaMaximaEfetiva;
            avisos += alferes.Avisando && !antes ? 1 : 0;
            antes = alferes.Avisando;
            await Quadros(1);
        }
        Confere(golpes == 2, $"ferido, emenda duas estocadas ({golpes})");
        SoltaTudo();
    }

    // ---- Requisitos e joias ----

    private async Task TestaRequisitosNaTela()
    {
        NovaAventura();
        await Vai(Mundo.LOCAL_ID_CASA);
        Tem(Mundo.ITEM_ID_PUNHAL_DE_VIDRO, Mundo.ITEM_ID_ANEL_DE_FERRO, Mundo.ITEM_ID_AMULETO_DE_ASA);
        var jogador = _partida.Jogador;
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoDe(Mundo.ITEM_ID_PUNHAL_DE_VIDRO).GrabFocus();
        await Quadros(2);
        Confere(_painelInventario.Textos.Contains("Exige nível 8 (você tem 1) e Agilidade 14 (você tem 5)."), "a mochila diz o que falta para usar");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Peca(Mundo.ITEM_ID_PUNHAL_DE_VIDRO).Lugar == null && _mensagens.Texto.Contains("exige"), "e a recusa explica, sem perder a peça");
        FechaPainelAberto();

        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(8);
        jogador.Agilidade = 14;
        Equipa(() => _partida.Equipar(Peca(Mundo.ITEM_ID_PUNHAL_DE_VIDRO), new Lugar(Slot.MaoPrincipal, 1)));
        Confere(_partida.ArmaSelecionada.ID == Mundo.ITEM_ID_PUNHAL_DE_VIDRO, "com o nível e a Agilidade, o punhal vai à mão");
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_ANEL_DE_FERRO));
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_AMULETO_DE_ASA));
        AlternaPainel(_painelPersonagem);
        Confere(jogador.ForcaTotal == jogador.Forca + 3 && _painelPersonagem.Textos.Contains($"{jogador.Forca}+3"), "a ficha separa a Força do anel");
        FechaPainelAberto();
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoDe(Mundo.ITEM_ID_ANEL_DE_FERRO).GrabFocus();
        await Quadros(2);
        Confere(_painelInventario.Textos.Contains("Enquanto se usa: +3 de Força."), "a joia diz o que dá");
        FechaPainelAberto();
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        Confere(Peca(Mundo.ITEM_ID_ANEL_DE_FERRO).Lugar?.Slot == Slot.Anel && Peca(Mundo.ITEM_ID_AMULETO_DE_ASA).Lugar?.Slot == Slot.Amuleto && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_PUNHAL_DE_VIDRO, "joias e arma voltam do save no lugar");

        // A loja mostra o requisito antes de vender
        await Vai(Mundo.LOCAL_ID_FAROL);
        _partida.Jogador.Agilidade = 5;
        _painelLoja.Reinicia();
        AlternaPainel(_painelLoja);
        var linha = _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().ElementAt(3);
        linha.GrabFocus();
        await Quadros(2);
        Confere(_painelLoja.Textos.Contains("Agilidade 12 (você tem 5)"), "a loja diz o que o casaco exige");
        FechaPainelAberto();
    }

    // ---- As duas poções ----

    private async Task TestaPocoesNaTela()
    {
        var jogador = _partida.Jogador;
        foreach (var ii in jogador.Inventario.Where(i => i.Detalhes is PocaoCura))
            ii.Quantidade = 0;
        Tem(Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_FORTE);
        int Quantas(int id) => jogador.Inventario.Where(ii => ii.Detalhes.ID == id).Sum(ii => ii.Quantidade);
        jogador.VidaAtual = jogador.VidaMaximaEfetiva - 5;
        AtualizaInterface();
        Aciona("usar_pocao");
        Confere(Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 0 && Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1, "ferida leve: a tecla gasta a comum");
        jogador.VidaAtual = 2;
        AtualizaInterface();
        Confere(_cinta.TextoPocoes == "1", "sem a comum, a cinta passa a mostrar a encorpada");

        // A recarga (Fase 20-B): a mesma pela tecla e pela mochila, parada com o jogo parado
        Confere(_cinta.TextoRecargaPocao == "5" && _cinta.TextoVagas == "R:auto1(5) T:vazia", "a cinta conta os segundos até a próxima");
        Aciona("usar_pocao");
        Confere(Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1 && jogador.VidaAtual == 2 && _mensagens.Texto.Contains("Ainda é cedo para outra poção: espere 5 s"), "a outra poção espera a mesma recarga, e o Motor diz quanto");
        await Quadros(50);
        double falta = _partida.RecargaDaPocao;
        Confere(falta is > 4 and < 4.4 && _cinta.TextoRecargaPocao == $"{Math.Ceiling(falta)}", "ela corre com o jogo, e a cinta acompanha");
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoDe(Mundo.ITEM_ID_POCAO_FORTE).GrabFocus();
        await Quadros(2);
        Confere(_painelInventario.Textos.Contains("Ainda é cedo"), "a mochila avisa antes do gole");
        Tecla(Key.Enter);
        await Quadros(90);
        Confere(_partida.RecargaDaPocao == falta && Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1 && jogador.VidaAtual == 2, "com a mochila aberta não se bebe outra, nem a espera anda");
        FechaPainelAberto();
        Tecla(Key.Escape);
        await Quadros(30);
        Confere(_menus.Count == 1 && _partida.RecargaDaPocao == falta, "na pausa também não");
        Tecla(Key.Escape);
        await Quadros(260);
        Confere(_partida.RecargaDaPocao == 0 && _cinta.TextoRecargaPocao == "", "passados os segundos, a cinta limpa");
        jogador.VidaAtual = 2;

        Aciona("usar_pocao");
        Confere(Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 0 && jogador.VidaAtual == 2 + (jogador.VidaNatural * 45 * (100 + jogador.Cura) + 9999) / 10000, "e a tecla a bebe: 45% da vida natural");
        int[] curas = new[] { Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_FORTE }.Select(id => jogador.CuraCom((PocaoCura)Mundo.ItemPorID(id))).ToArray();
        Confere(PainelInventario.Descricao(_partida, Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE)).StartsWith($"Recupera {curas[1]} de vida e 1 de fôlego."), "a mochila, a loja e a oficina dizem quanta vida ela devolve a este jogador");
        AlternaPainel(_painelPersonagem);
        Confere(_painelPersonagem.Textos.Contains($"{curas[0]} e {curas[1]} de vida") && !_painelPersonagem.Textos.Contains("curam mais"), "a ficha também, e já não promete mais cura pelo Vigor");
        FechaPainelAberto();
        Tem(Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_FORTE);
        jogador.VidaAtual = jogador.VidaMaximaEfetiva - 5;
        _partida.PassaTempo(_partida.EsperaDaPocao);
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoDe(Mundo.ITEM_ID_POCAO_FORTE).GrabFocus();
        await Quadros(2);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 0 && Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 1, "na mochila, bebe-se a escolhida");
        FechaPainelAberto();

        // As duas vagas: escolher na mochila, pelo teclado, e beber pelas teclas
        Tem(Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_FORTE, Mundo.ITEM_ID_POCAO_FORTE);
        _partida.PassaTempo(_partida.EsperaDaPocao);
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoDe(Mundo.ITEM_ID_POCAO_FORTE).GrabFocus();
        await Quadros(2);
        Confere(_painelInventario.Textos.Contains("Pôr na tecla R") && _painelInventario.Textos.Contains("Pôr na tecla T"), "a ficha da poção oferece as duas teclas");
        Tecla(Key.Key2);
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:auto2 T:2" && _painelInventario.Textos.Contains("Tirar da tecla T"), $"2 a põe na segunda ({_cinta.TextoVagas})");
        EspacoDe(Mundo.ITEM_ID_POCAO_DE_CURA).GrabFocus();
        await Quadros(2);
        Tecla(Key.Key1);
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:2 T:2", $"1 põe a comum na primeira ({_cinta.TextoVagas})");
        FechaPainelAberto();

        jogador.VidaAtual = 2;
        AtualizaInterface();
        Tecla(Key.T);
        Confere(Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1 && Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 2 && _cinta.TextoVagas == "R:2(5) T:1(5)", $"T bebe a encorpada, e as duas vagas esperam ({_cinta.TextoVagas})");
        jogador.VidaAtual = 2;
        Tecla(Key.R);
        Confere(Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 2 && jogador.VidaAtual == 2, "R não contorna a espera");
        _partida.PassaTempo(_partida.EsperaDaPocao);
        Tecla(Key.R);
        Confere(Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 1 && _cinta.TextoVagas == "R:1(5) T:1(5)", "passada, R bebe a comum, mesmo faltando muita vida");
        _partida.PassaTempo(_partida.EsperaDaPocao);
        jogador.VidaAtual = 2;
        Tecla(Key.T);
        _partida.PassaTempo(_partida.EsperaDaPocao);
        jogador.VidaAtual = 2;
        Tecla(Key.T);
        Confere(_cinta.TextoVagas == "R:1 T:0" && jogador.VidaAtual == 2 && Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 1, "acabada a encorpada, T não gasta a comum");
        Tem(Mundo.ITEM_ID_POCAO_FORTE);
        AtualizaInterface();
        Confere(_cinta.TextoVagas == "R:1 T:1", "achada outra, a vaga a conta");

        // Mexer numa vaga pela própria vaga
        AlternaPainel(_painelInventario);
        await Quadros(2);
        EspacoItem Vaga(int v) => _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().First(e => e.Vaga == v);
        Vaga(1).GrabFocus();
        await Quadros(2);
        void Aperta(string texto) => _painelInventario.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == texto).EmitSignal(BaseButton.SignalName.Pressed);
        Aperta("Esvaziar");
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:1 T:vazia" && Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1 && Vaga(1).HasFocus(), "o botão esvazia a vaga, sem gastar nada");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:1 T:1", $"Enter na vaga vazia põe a que falta, sem tirar a da outra ({_cinta.TextoVagas})");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:1(5) T:0(5)" && jogador.VidaAtual > 2, $"e na cheia bebe, como a tecla ({_cinta.TextoVagas})");
        jogador.VidaAtual = 2;
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:1(5) T:0(5)" && jogador.VidaAtual == 2, "acabada, mais um Enter não gasta nada");
        _partida.PassaTempo(_partida.EsperaDaPocao);
        Tem(Mundo.ITEM_ID_POCAO_FORTE);
        Aperta("Deixar automática");
        await Quadros(2);
        Confere(_cinta.TextoVagas == "R:1 T:auto1", $"e o botão a deixa automática ({_cinta.TextoVagas})");
        FechaPainelAberto();
        _partida.DefinirConsumivel(1, 0);
        AtualizaInterface();
        Tecla(Key.T);
        Confere(Quantas(Mundo.ITEM_ID_POCAO_FORTE) == 1 && Quantas(Mundo.ITEM_ID_POCAO_DE_CURA) == 1, "a tecla de uma vaga vazia não faz nada");
        _partida.DefinirConsumivel(0, Jogador.MelhorCura);
        AtualizaInterface();
    }

    // ---- A jornada ----

    private async Task TestaJornadaDoVale()
    {
        NovaAventura();
        var jogador = _partida.Jogador;
        void Vence() // só o que está ali, como quem limpou a área
        {
            foreach (var m in _partida.MonstrosAtuais.Where(m => m.FeitoDaDerrota != 0))
                jogador.Feitos.Add(m.FeitoDaDerrota);
            _partida.MonstrosAtuais.Clear();
            AtualizaInterface();
        }
        await Vai(Mundo.LOCAL_ID_CAMPANARIO, null, true);
        await Sai(Mundo.LOCAL_ID_LADEIRA);
        Confere(_areaAtiva is AreaCampanario && _aviso.Texto.Contains("névoa"), "sem o sino, a névoa devolve o jogador a Campanário");
        jogador.Feitos.Add(Mundo.ACHADO_ID_SINO);
        AtualizaInterface();
        await Sai(Mundo.LOCAL_ID_LADEIRA);
        Confere(_areaAtiva is AreaLadeira && jogador.Quests.Any(q => q.Detalhes.ID == Mundo.QUEST_ID_LUZ_DO_VALE), "tocado o sino, a Ladeira se abre e a busca começa");
        var erva = _areaAtiva.Pontos.Single(p => p.Achado?.ID == Mundo.ACHADO_ID_ERMIDA);
        Examina(erva);
        Confere(_painelAberto == null && !jogador.Fez(Mundo.ACHADO_ID_ERMIDA), "com as Traças vivas, o altar não se alcança");
        Vence();
        foreach (int id in new[] { Mundo.ACHADO_ID_CORDA, Mundo.ACHADO_ID_ACAMPAMENTO, Mundo.ACHADO_ID_PEDREIRA, Mundo.ACHADO_ID_ERMIDA, Mundo.ACHADO_ID_PEDAGIO })
            await Le(id);
        Confere(new[] { Mundo.ITEM_ID_MACA_DA_GUARDA, Mundo.ITEM_ID_ANEL_DE_RAIZ }.All(i => jogador.Tem(Mundo.ItemPorID(i))), "os desvios da Ladeira entregam a Maça e o anel");

        await Sai(Mundo.LOCAL_ID_FAROL);
        Confere(_areaAtiva is AreaFarol && jogador.Fez(Mundo.FEITO_ID_CHEGOU_AO_FAROL), "a estrada chega ao Farol");
        foreach (int id in new[] { Mundo.ACHADO_ID_QUITERIA, Mundo.ACHADO_ID_ANSELMO, Mundo.ACHADO_ID_ISMENIA, Mundo.ACHADO_ID_LIVRO_DO_FAROL })
            await Le(id);
        FechaPainelAberto();
        Confere(_areaAtiva.Pontos.Single(p => p.Achado?.ID == Mundo.ACHADO_ID_RECADO).Disponivel == false, "antes de Téo, Quitéria não pede nada");
        jogador.VidaAtual = 1;
        _areaAtiva.Pontos.Single(p => p.Dica.Contains("fogo")).Gesto();
        Confere(jogador.VidaAtual == jogador.VidaMaximaEfetiva, "o fogo do Farol também descansa");
        _areaAtiva.Jogador.Position = new Vector2(546, 330);
        await Quadros(5);
        Tecla(Key.E);
        await Quadros(3);
        Confere(_painelAberto == _painelAbrigo, "o Farol tem cama");
        FechaPainelAberto();
        Pede(_partida.DefinirRefugio);
        Confere(_partida.Refugio.ID == Mundo.LOCAL_ID_FAROL, "e pode ser o refúgio");

        await Sai(Mundo.LOCAL_ID_RIBEIRA);
        await Sai(Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Confere(_areaAtiva is AreaRibeira && _aviso.Texto.Contains("água"), "alagada, a estrada do leste não deixa passar");
        Vence();
        foreach (int id in new[] { Mundo.ACHADO_ID_MOINHO, Mundo.ACHADO_ID_COFRE_DO_VIDREIRO, Mundo.ACHADO_ID_OFICINA, Mundo.ACHADO_ID_ESPELHO_COBERTO })
            await Le(id);
        await Le(Mundo.ACHADO_ID_TEO, 200);
        Confere(_painelAberto == _painelLeitura && _painelLeitura.Textos.Contains("Cinco dias"), "Téo vira o espelho, e as palavras vêm depois");

        await Sai(Mundo.LOCAL_ID_FAROL);
        await Le(Mundo.ACHADO_ID_RECADO);
        Confere(jogador.Quests.Any(q => q.Detalhes.ID == Mundo.QUEST_ID_RECADO) && _areaAtiva.Fala.Length > 0, "de volta ao Farol, Quitéria entrega o recado");
        await Sai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        await Ate(() => _painelAberto == _painelLeitura, 100);
        Confere(_areaAtiva is AreaFarol && jogador.Fez(Mundo.ACHADO_ID_COMPORTA), "a comporta abre o canal");
        await Sai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        Confere(_areaAtiva is AreaPouso, "e o bote leva ao Pouso");
        await Le(Mundo.ACHADO_ID_DALVA); // primeiro, conhecê-la
        await Le(Mundo.ACHADO_ID_DALVA_LE);
        Confere(jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_ESPELHO_DE_DALVA)), "Dalva lê o recado e dá o espelhinho");
        await Sai(Mundo.LOCAL_ID_FAROL);
        Confere(_areaAtiva is AreaFarol, "o bote também volta");

        await Vai(Mundo.LOCAL_ID_RIBEIRA, null, true);
        await Sai(Mundo.LOCAL_ID_PONTE_DOS_ARCOS);
        Confere(_areaAtiva is AreaPonteArcos, "a estrada do leste leva à Ponte");
        await Sai(Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        Confere(_areaAtiva is AreaPonteArcos && _aviso.Texto.Contains("Alferes"), "com o Alferes de pé, o portão não abre");
        Vence();
        foreach (int id in new[] { Mundo.ACHADO_ID_REGISTRO, Mundo.ACHADO_ID_ORDENS, Mundo.ACHADO_ID_ARSENAL })
            await Le(id);
        await Le(Mundo.ACHADO_ID_ESPELHO_DA_PONTE, 200);
        await Sai(Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        Confere(_areaAtiva is AreaAlto { Musica: "alto" } && _partida.MonstrosAtuais.Count == 0, "vencido, chega-se ao Alto da Vigia, sem inimigos");
        SalvarJogo();

        // A Cidade: luzes, sino, escuro, e só então as palavras
        await Le(Mundo.ACHADO_ID_CIDADE, 3);
        var alto = (AreaAlto)_areaAtiva;
        Confere(alto.EmCena && _painelAberto == null && _hud.Modulate.A == 0f, "descoberto o espelho, só a Cidade ocupa a tela");
        Confere(await Ate(() => alto.Acesa >= 1f, 700) && alto.Musica == "cidade", "todas as janelas se acendem");
        Confere(await Ate(() => alto.Acesa <= 0f, 500), "e se apagam");
        Confere(await Ate(() => _painelAberto == _painelLeitura, 400) && !alto.EmCena, "as palavras vêm por último");
        await Quadros(2);
        Confere(GetViewport().GetCamera2D().GetParent() == alto.Jogador && _hud.Modulate.A == 1f, "a câmera e a interface voltam ao jogador");
        Confere(jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_LUZ_DO_VALE)) && jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_LENTE_DO_FAROL)), "a busca do Ato I se cumpre");
        FechaPainelAberto();
        CarregarJogo();
        await Quadros(3);
        jogador = _partida.Jogador;
        Confere(_areaAtiva is AreaAlto { Musica: "alto" } && !jogador.Fez(Mundo.ACHADO_ID_CIDADE), "um save de antes devolve o pano ao espelho");
        await Le(Mundo.ACHADO_ID_CIDADE, 60);
        bool esperava = VendoAntes;
        CarregarJogo();
        await Quadros(3);
        Confere(esperava && !VendoAntes && _areaAtiva is AreaAlto { EmCena: false } && _mensagens.Visible && _hud.Modulate.A == 1f, "carregar no meio da cena não deixa nada preso");
        await Quadros(570);
        Confere(_mensagens.Modulate.A < 0.01f, "sem novidades, as mensagens esmaecem");
        _mensagens.Limpa();
        await Quadros(2);
        Confere(!_mensagens.Visible, "e, sem nenhuma, não há caixa vazia");
        await Le(Mundo.ACHADO_ID_CIDADE, 1100);
        FechaPainelAberto();
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        Confere(_areaAtiva is AreaAlto { Musica: "cidade", EmCena: false }, "depois de vista, ela continua à vista, sem repetir a cena");

        await Vai(Mundo.LOCAL_ID_FAROL);
        Confere(_partida.Jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_SINO_PEQUENO)) && _partida.Jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_ALIANCA_DA_CARAVANA)), "Anselmo ouve sobre os sete e dá a aliança");

        // Cair no vale: acorda-se no Farol
        await Vai(Mundo.LOCAL_ID_LADEIRA);
        _partida.Jogador.VidaAtual = 1;
        AoInimigoAtacou(_areaAtiva.Inimigos[0]);
        await Ate(() => !_emTransicao && _areaAtiva is AreaFarol, 900);
        Confere(_areaAtiva is AreaFarol, "quem cai no vale acorda no Farol");
    }

    // ---- O mapa ----

    private async Task TestaMapa()
    {
        Tecla(Key.N);
        await Quadros(2);
        Confere(_painelAberto == _painelMapa && EmPausa, "N abre o mapa");
        Confere(_painelMapa.TextoConteudo.Contains("Farol da Baixada [aqui] [refúgio]") && _painelMapa.TextoConteudo.Contains("Alto da Vigia"), "com os lugares, a posição e o refúgio");
        Confere(GetViewport().GetVisibleRect().Encloses(_painelMapa.GetGlobalRect()), "e cabe na tela");
        Tecla(Key.N);
        await Quadros(2);
        Confere(_painelAberto == null, "e a mesma tecla o fecha");
        AlternaPainel(_painelQuests);
        await Quadros(3);
        Confere(_painelQuests.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().Single().Size.Y <= 470f, "o diário rola, em vez de crescer");
        FechaPainelAberto();

        NovaAventura();
        AlternaPainel(_painelMapa);
        Confere(_painelMapa.TextoConteudo == "Casa [aqui] [refúgio]\n?", $"no começo, só a Casa e uma porta: {_painelMapa.TextoConteudo.Replace("\n", " / ")}");
        FechaPainelAberto();
    }
}
