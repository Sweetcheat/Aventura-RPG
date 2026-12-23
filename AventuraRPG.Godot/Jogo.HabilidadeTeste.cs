using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 19-C: as habilidades no mundo, pelas teclas de verdade. As contas
   (dano, custo, limites) são dos Motor.Tests; aqui, quem é alcançado, quando, o que
   interrompe e o que a tela diz. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaHabilidades()
    {
        _falhasMenus = 0;
        _prefixo = "F19-C";
        await TestaAprender();
        await TestaAlcances();
        await TestaTempos();
        await TestaInterrupcoes();
        await TestaTelaDeHabilidades();
        return _falhasMenus;
    }

    private static Habilidade Hab(int id) => Mundo.HabilidadePorID(id);

    // No campo, com todas as armas e habilidades, esta arma na mão e esta habilidade no
    // atalho 1. Os inimigos têm muita vida e ficam onde se puser
    private async Task<Jogador2D> ComHabilidade(int habilidade, params int[] monstros)
    {
        TerminaHabilidade();
        await NoCampo(monstros);
        var jogador = _partida.Jogador;
        var h = Hab(habilidade);
        foreach (var arma in Mundo.Itens.OfType<Arma>().Where(a => !jogador.Tem(a)))
            jogador.AdicioneItemAoInventario(arma);
        foreach (var cada in Mundo.Habilidades)
            jogador.Aprende(cada);
        _partida.PassaTempo(100);
        _partida.SelecionarArma(Mundo.Itens.OfType<Arma>().First(a => h.Serve(a.Tipo)));
        _partida.DefinirAtalho(_partida.ArmaSelecionada.Tipo, 0, h);
        _recargaGolpe = _golpePedido = _habilidadePedida = 0;
        foreach (var monstro in _partida.MonstrosAtuais)
            monstro.VidaAtual = monstro.VidaMaxima = 100000;
        AtualizaInterface();
        _areaAtiva.Jogador.Position = new Vector2(300, 400);
        await Quadros(1);
        return _areaAtiva.Jogador;
    }

    // Põe os inimigos em torno do jogador, na ordem
    private void Dispoe(params Vector2[] onde)
    {
        for (int i = 0; i < onde.Length; i++)
            _areaAtiva.Inimigos[i].Position = _areaAtiva.Jogador.Position + onde[i];
    }

    private bool Feriu(int i) => _areaAtiva.Inimigos[i].Monstro.VidaAtual < 100000;

    private async Task<bool> UsaAteOFim(params string[] andando)
    {
        foreach (string acao in andando)
            Input.ActionPress(acao);
        await Quadros(1);
        Aciona("habilidade_1");
        await Quadros(2);
        bool comecou = _uso != null || _partida.Folego < Partida.FolegoMaximo;
        SoltaTudo();
        await Ate(() => _uso == null, 120);
        return comecou && _uso == null;
    }

    // ---- Aprender ----

    private async Task TestaAprender()
    {
        LimpaAventuras();
        NovaAventura(1, "Bento", Aparencia.Masculina);
        await Quadros(3);
        var jogador = _partida.Jogador;
        Confere(!_cinta.MostrandoHabilidades && !_hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Visible && l.Text.Contains("capitão")), "no começo da aventura, a tela não fala de habilidades");
        Tecla(Key.Key1);
        await Quadros(2);
        Confere(_uso == null && _partida.Folego == 3, "sem nenhuma, a tecla não faz nada");
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(2);
        Confere(_hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Visible && l.Text.Contains("capitão")), "com o Passe, a tela diz quem ensina");
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        await Quadros(2);
        Confere(!PodeNegociar, "longe do capitão, não se treina");
        _areaAtiva.Jogador.Position = new Vector2(440, 182);
        await Quadros(3);
        Confere(PodeNegociar && _dica.Visible, "perto dele, aparece a dica");
        Tecla(Key.E);
        await Quadros(2);
        Confere(_painelAberto == _painelLoja && EmPausa && _painelLoja.Textos.Contains("Aprender Corte giratório") && _painelLoja.Textos.Contains("de graça"), "a lista de lições, com a primeira de graça");
        var linhas = _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().ToList();
        linhas[1].EmitSignal(BaseButton.SignalName.Pressed);
        await Quadros(2);
        Confere(jogador.Habilidades.Count == 0 && _painelLoja.Resposta.Contains("porrete"), "sem porrete, ele diz com o que voltar");
        _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().First().EmitSignal(BaseButton.SignalName.Pressed);
        await Quadros(2);
        Confere(jogador.Sabe(Hab(Mundo.HABILIDADE_ID_CORTE_GIRATORIO)) && _painelLoja.Resposta.Contains("Tecla 1"), "aprendida, ele diz a tecla");
        FechaPainelAberto();
        await Quadros(2);
        Confere(_cinta.MostrandoHabilidades && _cinta.TextoHabilidades == "1:pronta 2:vazia", $"e ela aparece na cinta ({_cinta.TextoHabilidades})");
        Tecla(Key.Key1);
        await Quadros(3);
        Confere(_partida.Folego < 3 && _cinta.TextoHabilidades.StartsWith("1:pronta4"), $"a tecla a usa, e a cinta conta a recarga ({_cinta.TextoHabilidades})");
        await Ate(() => _uso == null, 100);
        Confere(NaoSalvo, "aprender é progresso a salvar");
    }

    // ---- Quem cada uma alcança ----

    private async Task TestaAlcances()
    {
        int rato = Mundo.MONSTRO_ID_RATO;
        var eu = await ComHabilidade(Mundo.HABILIDADE_ID_CORTE_GIRATORIO, rato, rato, rato, rato);
        Dispoe(new(45, 0), new(-45, 0), new(0, -60), new(0, 110));
        Confere(await UsaAteOFim() && Feriu(0) && Feriu(1) && Feriu(2) && !Feriu(3), "Corte giratório: todos em volta, e ninguém além do círculo");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_ESTOCADA, rato, rato, rato, rato);
        Dispoe(new(50, 0), new(95, 6), new(135, -4), new(60, 60));
        Confere(await UsaAteOFim() && Feriu(0) && Feriu(1) && Feriu(2) && !Feriu(3), "Estocada: os três em linha, e não o que está ao lado");
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_ESTOCADA, rato, rato, rato);
        Dispoe(new(40, 0), new(0, -60), new(0, -100));
        Confere(await UsaAteOFim() && !Feriu(0) && Feriu(1) && Feriu(2), "sozinha, ela mira onde pega mais gente");
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_ESTOCADA, rato, rato, rato);
        Dispoe(new(60, 0), new(0, -60), new(0, -100));
        Confere(await UsaAteOFim("mover_direita") && Feriu(0) && !Feriu(1), "mas o jogador manda: vai para onde ele anda");
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_ESTOCADA, rato, rato);
        eu.Position = new Vector2(455, 400);
        Dispoe(new(92, 0), new(0, -100));
        Confere(await UsaAteOFim() && !Feriu(0) && Feriu(1), "e não se gasta em quem está atrás de uma pedra, mesmo mais perto");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE, rato, rato);
        Dispoe(new(40, 0), new(46, 14));
        Confere(await UsaAteOFim() && Feriu(0) && !Feriu(1) && _areaAtiva.Inimigos[0].Monstro.EstaAtordoado, "Pancada: um só, e atordoado");
        float parado = _areaAtiva.Inimigos[0].Position.X;
        await Quadros(20);
        Confere(_areaAtiva.Inimigos[0].Aberto && Mathf.Abs(_areaAtiva.Inimigos[0].Velocity.Length()) < 1f, "atordoado, não anda nem avisa");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE, rato);
        Dispoe(new Vector2(200, 0));
        Aciona("habilidade_1");
        await Quadros(3);
        Confere(_uso == null && _partida.Folego == 3 && _partida.Recargas.Count == 0, "sem ninguém ao alcance, não gasta nada");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_SEQUENCIA_DE_CORTES, rato);
        Dispoe(new Vector2(40, 0));
        int golpes = 0, vida = 100000;
        Aciona("habilidade_1");
        for (int i = 0; i < 60; i++)
        {
            await Quadros(1);
            if (_areaAtiva.Inimigos[0].Monstro.VidaAtual < vida)
                golpes++;
            vida = _areaAtiva.Inimigos[0].Monstro.VidaAtual;
        }
        Confere(golpes == _partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_SEQUENCIA_DE_CORTES), _partida.ArmaSelecionada).Cortes, $"Sequência: um corte de cada vez ({golpes})");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_PASSO_CORTANTE, rato, rato, rato);
        Dispoe(new(35, 0), new(80, 8), new(50, 60));
        var de = eu.Position;
        Confere(await UsaAteOFim("mover_direita") && Feriu(0) && Feriu(1) && !Feriu(2) && eu.Position.X - de.X is > 100f and < 125f, $"Passo cortante: atravessa e corta quem estava no caminho ({eu.Position.X - de.X:0} px)");
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_PASSO_CORTANTE, rato);
        eu.Position = new Vector2(440, 400);
        Dispoe(new Vector2(110, 0));
        Confere(await UsaAteOFim("mover_direita") && eu.Position.X < CampoDeTeste.Bloco.Position.X && !Feriu(0), "e não atravessa o cenário, nem corta através dele");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato, rato, rato);
        eu.Position = new Vector2(455, 400);
        Dispoe(new(-60, 0), new(0, 60), new(92, 0));
        Confere(await UsaAteOFim() && Feriu(0) && Feriu(1) && !Feriu(2), "Badalada: em volta, mas não do outro lado de uma pedra");
        Confere(_partida.Folego < 1.5, "e custa dois fôlegos");

        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BRADO, rato, rato);
        Dispoe(new(40, 0), new(-60, 0));
        float antes = _areaAtiva.Inimigos[1].Position.X;
        Confere(await UsaAteOFim() && !Feriu(0) && !Feriu(1) && _areaAtiva.Inimigos.All(i => i.Monstro.EstaAtordoado) && eu.Firme, "Brado: não fere, interrompe todos e firma o jogador");
        await Quadros(15);
        Confere(_areaAtiva.Inimigos[1].Position.X < antes - 15f, "e os empurra");
    }

    // ---- O tempo ----

    private async Task TestaTempos()
    {
        int rato = Mundo.MONSTRO_ID_RATO, cobra = Mundo.MONSTRO_ID_COBRA;
        var eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato);
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Quadros(20);
        Confere(_uso != null && !Feriu(0) && _marcaDoUso != null && eu.Passo < 0.5f, "o preparo prende os pés e mostra no chão onde vai cair");
        Input.ActionPress("atacar");
        await Ate(() => _uso == null, 60);
        double recuperacao = _partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_BADALADA), _partida.ArmaSelecionada).Recuperacao;
        Confere(Feriu(0) && Mathf.Abs(_recargaGolpe - recuperacao) < 0.05 && eu.Passo == 1f && _marcaDoUso == null, "depois, a recuperação ocupa a recarga do golpe comum");
        int vida = _areaAtiva.Inimigos[0].Monstro.VidaAtual;
        await Quadros((int)(recuperacao * 60) - 6);
        Confere(_areaAtiva.Inimigos[0].Monstro.VidaAtual == vida, "segurar o ataque não a encurta");
        SoltaTudo();

        // Durante a recarga de um golpe, a habilidade espera por ela
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE, rato);
        Dispoe(new Vector2(40, 0));
        _golpePedido = 0.1;
        await Quadros(3);
        double falta = _recargaGolpe;
        Aciona("habilidade_1");
        await Quadros((int)(falta * 60) - 5);
        bool cedo = _uso != null;
        Dispoe(new Vector2(40, 0));
        await Quadros(12);
        Confere(falta > 0.8 && !cedo && _uso != null, "pedida no meio de um golpe, sai assim que ele acaba");
        await Ate(() => _uso == null, 60);

        // As imediatas não esperam, nem apressam o golpe
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BRADO, rato);
        Dispoe(new Vector2(40, 0));
        _golpePedido = 0.1;
        await Quadros(2);
        falta = _recargaGolpe;
        Aciona("habilidade_1");
        await Quadros(1);
        Confere(_uso != null && falta > 0.4, "o Brado sai mesmo na recarga do golpe");
        await Ate(() => _uso == null, 60);
        Confere(_recargaGolpe > 0 && _recargaGolpe < falta, "que continua correndo como antes");

        // Revide: no fim do aviso, por todas as etapas de verdade
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_REVIDE, cobra);
        Dispoe(new Vector2(45, 0));
        Confere(await Ate(() => _areaAtiva.Inimigos[0].Avisando, 300), "a Cobra avisa");
        await Quadros(24);
        int vidaMinha = _partida.Jogador.VidaAtual;
        Aciona("habilidade_1");
        await Quadros(40);
        Confere(_partida.Aparos > 0 && _partida.Jogador.VidaAtual == vidaMinha && Feriu(0) && _areaAtiva.Inimigos[0].Monstro.EstaAtordoado, "o Revide apara o bote e devolve");

        // O troco pode matar
        await ComHabilidade(Mundo.HABILIDADE_ID_REVIDE, cobra);
        Dispoe(new Vector2(45, 0));
        await Ate(() => _areaAtiva.Inimigos[0].Avisando, 300);
        await Quadros(24);
        _areaAtiva.Inimigos[0].Monstro.VidaAtual = 1;
        int xp = _partida.Jogador.PontosExperiencia;
        Aciona("habilidade_1");
        await Quadros(40);
        Confere(_partida.MonstrosAtuais.Count == 0 && _areaAtiva.Inimigos.Count == 0 && _partida.Jogador.PontosExperiencia > xp && _uso == null, "e o troco derruba quem estava por um fio, uma vez só");

        // Um projétil aparado acaba ali
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_REVIDE, Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        Dispoe(new Vector2(150, 0));
        Projetil2D NoAr() => _areaAtiva.GetChildren().OfType<Projetil2D>().FirstOrDefault(p => !p.IsQueuedForDeletion());
        bool veio = await Ate(() => NoAr() is { } p && p.Position.DistanceTo(eu.Position) < 60f, 900);
        int vidaAntes = _partida.Jogador.VidaAtual, aparos = _partida.Aparos;
        Aciona("habilidade_1");
        bool aparou = await Ate(() => _partida.Aparos > aparos, 40);
        await Quadros(2);
        Confere(veio && aparou && _partida.Jogador.VidaAtual == vidaAntes && NoAr() == null && !Feriu(0), "um projétil aparado acaba ali, e quem atirou não recebe o troco");
    }

    // ---- O que interrompe ----

    private async Task TestaInterrupcoes()
    {
        int rato = Mundo.MONSTRO_ID_RATO;
        var eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato);
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Quadros(10);
        Aciona("esquivar");
        await Quadros(45);
        Confere(_uso == null && !Feriu(0) && _partida.Folego < 1.8 && _recargaGolpe == 0 && !IsInstanceValid(_marcaDoUso) && eu.Passo == 1f, "esquivar no preparo desiste, e o fôlego se perde");

        // Trocar de arma no preparo; e depois do golpe
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato);
        _partida.Equipar(Peca(Mundo.ITEM_ID_ESPADA_ENFERRUJADA), new Lugar(Slot.MaoPrincipal, 3 - _partida.Jogador.ConjuntoAtivo));
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Quadros(10);
        TrocarConjunto();
        await Quadros(1);
        Confere(CorpoNoMundo.ArmaNaMao == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "trocar de arma no preparo larga a pose: a nova já está na mão");
        await Quadros(50);
        Confere(_uso == null && !Feriu(0), "e desiste da habilidade");
        TrocarConjunto();
        _partida.PassaTempo(100);
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Ate(() => Feriu(0), 60);
        await Quadros(1);
        double recarga = _recargaGolpe;
        TrocarConjunto();
        await Quadros(2);
        Confere(recarga > 0.5 && _recargaGolpe > recarga - 0.1 && _partida.Recarga(Hab(Mundo.HABILIDADE_ID_BADALADA)) > 6, "trocar logo depois do golpe não livra da recuperação nem da recarga");
        Confere(_cinta.TextoArma == "Espada Enferrujada" && !_cinta.TextoHabilidades.StartsWith("1:pronta7"), "e a cinta mostra os atalhos da outra arma");

        // Um pedido à espera da hora não passa de uma arma a outra, nem de um menu ao jogo
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato);
        _partida.Equipar(Peca(Mundo.ITEM_ID_ESPADA_ENFERRUJADA), new Lugar(Slot.MaoPrincipal, 3 - _partida.Jogador.ConjuntoAtivo));
        Dispoe(new Vector2(40, 0));
        _recargaGolpe = 0.4;
        Aciona("habilidade_1");
        await Quadros(2);
        bool pedida = _habilidadePedida > 0;
        TrocarConjunto();
        await Quadros(40);
        Confere(pedida && _uso == null && _partida.Folego == 3, "trocar de arma esquece a habilidade pedida");
        _recargaGolpe = 0.4;
        Aciona("habilidade_1");
        await Quadros(2);
        AbreMenu(_pausa);
        Confere(_habilidadePedida <= 0, "e abrir a pausa também");
        FechaMenu();
        await Quadros(2);

        // Pausa: nada corre
        eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, rato);
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Quadros(10);
        AlternaPainel(_painelInventario);
        double fase = _fase, folego = _partida.Folego;
        await Quadros(60);
        Confere(_fase == fase && _partida.Folego == folego && !Feriu(0), "com o inventário aberto, nem o preparo nem o fôlego correm");
        Tecla(Key.K);
        Confere(_habilidadePedida <= 0, "e a tecla de habilidade não vale");
        FechaPainelAberto();
        await Ate(() => _uso == null, 60);
        Confere(Feriu(0), "fechado, ela termina");

        // Cair no meio
        var h = Hab(Mundo.HABILIDADE_ID_BADALADA);
        eu = await ComHabilidade(h.ID, rato);
        Dispoe(new Vector2(40, 0));
        Aciona("habilidade_1");
        await Quadros(10);
        _partida.Jogador.VidaAtual = 1;
        _habilidadePedida = 1.5;
        AtingeJogador(Vector2.Zero, () => _partida.AtaqueDoMonstro(_partida.MonstrosAtuais[0]));
        await EsperaTransicao();
        await Quadros(3);
        await Quadros(20);
        Confere(_uso == null && _partida.EmUso == null && _areaAtiva.Jogador.Passo == 1f && _partida.Jogador.Sabe(h) && _partida.Folego == 3, "cair no meio a encerra, nada se esquece, e nenhum pedido sobra para quando acordar");

        // Um salto entre aventuras não leva nada
        Tecla(Key.F5);
        _partida.Usar(_partida.NoAtalho(0) ?? h);
        CarregarJogo();
        await Quadros(3);
        Confere(_uso == null && _partida.EmUso == null && _partida.Jogador.Habilidades.Count == Mundo.Habilidades.Count, "carregar traz as habilidades salvas");
    }

    // ---- A tela ----

    private async Task TestaTelaDeHabilidades()
    {
        await ComHabilidade(Mundo.HABILIDADE_ID_CORTE_GIRATORIO);
        Tecla(Key.H);
        await Quadros(2);
        Confere(_painelAberto == _painelHabilidades && EmPausa && Mundo.Habilidades.All(h => _painelHabilidades.Textos.Contains(h.Nome)), "H abre a tela, com todas");
        foreach (var h in Mundo.Habilidades)
        {
            var linha = _painelHabilidades.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.GetChildCount() > 0 && b.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == h.Nome));
            linha.GrabFocus();
            await Quadros(1);
            Confere(_painelHabilidades.Textos.Contains(h.Descricao) && _painelHabilidades.Textos.Contains(h.Sinergia) && _painelHabilidades.Textos.Contains($"Recarga: {h.Recarga:0} s"), $"{h.Nome}: o que faz, a sinergia e a recarga");
            Confere(GetViewport().GetVisibleRect().Encloses(_painelHabilidades.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect()), $"{h.Nome}: a janela cabe na tela");
        }
        _painelHabilidades.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == "Revide")).GrabFocus();
        await Quadros(2);
        Tecla(Key.Enter);
        await Quadros(2);
        Tecla(Key.Right);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_partida.Jogador.NoAtalho(TipoDeArma.Espada, 1) == Hab(Mundo.HABILIDADE_ID_REVIDE), "só com o teclado, põe-se uma habilidade no atalho 2");
        Tecla(Key.H);
        Confere(_painelAberto == null && !EmPausa, "H a fecha");
        Tecla(Key.C);
        await Quadros(2);
        _painelPersonagem.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Habilidades").EmitSignal(BaseButton.SignalName.Pressed);
        Confere(_painelAberto == _painelHabilidades && _painelPersonagem.Visible == false, "da ficha do personagem também se chega lá");
        FechaPainelAberto();

        // Tomé vende e ensina: a lista rola e a janela cabe
        _partida.Jogador.Feitos.Add(Mundo.FEITO_ID_ARANHA);
        _partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA));
        AtualizaInterface();
        await Quadros(2);
        AlternaPainel(_painelLoja);
        await Quadros(2);
        Confere(_painelLoja.Textos.Contains("Badalada") && _painelLoja.Textos.Contains("Gibão") && GetViewport().GetVisibleRect().Encloses(_painelLoja.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect()), "Tomé vende e ensina na mesma janela, que cabe na tela");
        FechaPainelAberto();

        // Os sprites e sons existem para todas
        Confere(GD.Load<Texture2D>("res://assets/arte/habilidades.png").GetWidth() == 24 * Mundo.Habilidades.Max(h => h.ID), "cada habilidade tem o seu ícone");
        Confere(Mundo.Habilidades.All(h => Som.Duracoes.ContainsKey(SonsDasHabilidades.GetValueOrDefault(h.ID, "golpe"))), "e o seu som");
        SoltaTudo();
    }
}
