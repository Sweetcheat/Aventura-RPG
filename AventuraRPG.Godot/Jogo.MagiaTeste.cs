using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 22-B.1: o cajado, os feitiços e a mana no mundo, pelas teclas de verdade. As contas são dos
   Motor.Tests; aqui, de onde se aprende, por onde o dardo passa, o que se vê e o que não pode ficar para trás.
   A jornada inteira de um mago, jogada por um piloto, é da Arena (--medir=jornada). Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaMagia()
    {
        _falhasMenus = 0;
        _prefixo = "F22-B.1";
        await TestaComecoDoMago();
        await TestaDardo();
        await TestaOrbe();
        await TestaPulso();
        await TestaBarreiraNoMundo();
        await TestaTrocaComMagia();
        await TestaPocaoDeManaNaTela();
        await TestaMagoDesenhado();
        await TestaMagiaNaTela();
        await TestaFimDaMagia();
        SoltaEscudo();
        SoltaTudo();
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    // ---- O Prólogo ----

    private async Task TestaComecoDoMago()
    {
        foreach (var quem in new[] { Aparencia.Masculina, Aparencia.Feminina })
        {
            LimpaAventuras();
            NovaAventura(1, null, quem);
            await Quadros(3);
            Confere(_hud.TextoMana == "", $"{quem}: sem cajado, a tela não fala de mana");
            int ouro = _partida.Jogador.Ouro;
            await Vai(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
            await Le(Mundo.ACHADO_ID_CAJADO_DA_CABANA);
            Confere(_partida.Pronto(2) && _painelLeitura.Textos.Contains("Cajado de aprendiz") && _mensagens.Texto.Contains("O cajado está no conjunto 2: X o traz à mão"), "antes de qualquer luta, a alquimista deixa levar um cajado, e se diz como usá-lo");
            FechaPainelAberto();
            Confere(_hud.TextoMana == "30/30", $"e a barra de mana aparece, cheia ({_hud.TextoMana})");
            _areaAtiva.Jogador.Position = new Vector2(416, 142);
            await Quadros(3);
            Tecla(Key.E);
            await Quadros(2);
            var licao = _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == "Aprender Orbe arcano"));
            licao.EmitSignal(BaseButton.SignalName.Pressed);
            await Quadros(2);
            Confere(_partida.Jogador.Sabe(Hab(Mundo.HABILIDADE_ID_ORBE_ARCANO)) && _partida.Jogador.Ouro == ouro && _mensagens.Texto.Contains("Feitiços gastam mana"), "e ensina o primeiro feitiço sem cobrar");
            FechaPainelAberto();
            Aciona("conjunto_2");
            await Quadros(2);
            Confere(_partida.ArmaSelecionada is Cajado && _cinta.TextoHabilidades.StartsWith("1:pronta"), "pronto para o primeiro rato");
            await Vai(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
            var rato = Alvo(0);
            _areaAtiva.Jogador.Position = rato.Position + new Vector2(0, 100);
            foreach (var i in _areaAtiva.Inimigos)
                i.ProcessMode = ProcessModeEnum.Disabled;
            int vida = _partida.MonstrosAtuais.Sum(m => m.VidaAtual);
            await Quadros(2);
            Aciona("atacar");
            Confere(await Ate(() => _partida.MonstrosAtuais.Sum(m => m.VidaAtual) < vida, 120), "que o dardo alcança");
            await Vai(Mundo.LOCAL_ID_PRACA);
            await Le(Mundo.ACHADO_ID_ARCO_DA_PRACA);
            Confere(_partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, 2))?.Detalhes is Cajado && _partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, 3))?.Detalhes is Arco && _mensagens.Texto.Contains("O arco está no conjunto 3"), "o arco, achado depois, tem o seu, e isso é dito");
            int antes = _mensagens.Texto.Length;
            Pede(() => { _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_FERRADO)); return new List<string>(); });
            Confere(!_mensagens.Texto[antes..].Contains("está no conjunto") && !_mensagens.Texto[antes..].Contains("ficou na mochila"), "e o segundo cajado não repete a lição");
            FechaPainelAberto();
        }
    }

    // ---- O dardo ----

    private async Task TestaDardo()
    {
        foreach (var cajado in Mundo.Itens.OfType<Cajado>())
        {
            var eu = await ComArco(cajado.ID, Rato);
            Dispoe(new Vector2(120, 0));
            _partida.Mana = 10;
            Aciona("atacar");
            await Quadros(3);
            bool acende = _puxando && CorpoNoMundo.ArcoPuxado && CorpoNoMundo.ArmaNaMao == cajado.ID && !Feriu(0);
            await Ate(() => NoAr().Length > 0, 90);
            bool voa = NoAr()[0].FindChildren("*", "", true, false).OfType<EfeitoVisual>().Single().Nome == "arcano_dardo" && _partida.Mana <= 10;
            await Ate(() => Feriu(0), 90);
            Confere(acende && voa && _partida.Mana > 10 && Viu("arcano_estalo"), $"{cajado.Nome}: acende, solta um dardo que nada custa, e ele devolve mana ao acertar");
        }

        // Quem está um pouco fora da linha, quem está atrás, e o que há no caminho
        var j = await ComArco(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Rato);
        Dispoe(new Vector2(600, 300));
        await Quadros(2);
        void Solta(Vector2 rumo) => PoeEmVoo(_partida.SoltarFlecha(), rumo, 0);
        Dispoe(new Vector2(150, 44));
        Solta(Vector2.Right);
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(Feriu(0), "o dardo corrige o rumo para quem está à frente");
        j = await ComArco(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Rato);
        Dispoe(new Vector2(-60, 10));
        Solta(Vector2.Right);
        await Quadros(4);
        bool reto = NoAr().Single().Direcao == Vector2.Right;
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(reto && !Feriu(0) && NoAr().Length == 0, "e não volta por quem ficou atrás");
        j = await ComArco(Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, Rato, Rato);
        Dispoe(new Vector2(70, 0), new Vector2(130, 30));
        Solta(Vector2.Right);
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(Feriu(0) && Feriu(1), "o de espelhos segue para um segundo");
        // Um muro entre o dardo e o mais próximo: vai para o outro, e a largura dele não fere através
        j = await ComArco(Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, Rato, Rato);
        Dispoe(new Vector2(170, 0), new Vector2(90, 40));
        var muro = new StaticBody2D { Position = j.Position + new Vector2(90, 17), CollisionLayer = Camadas.Cenario };
        muro.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(80, 4) } });
        _areaAtiva.AddChild(muro);
        await Quadros(2);
        Solta(Vector2.Right);
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(Feriu(0) && !Feriu(1), "não persegue quem está do outro lado de um muro");
        muro.QueueFree();
        // A flecha comum continua reta
        j = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(150, 44));
        Solta(Vector2.Right);
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(!Feriu(0), "uma flecha de arco, não");
    }

    // ---- Os feitiços ----

    private async Task<Jogador2D> ComFeitico(int id, params int[] monstros)
    {
        var eu = await ComArco(Mundo.ITEM_ID_CAJADO_FERRADO, monstros);
        _partida.DefinirAtalho(TipoDeArma.Cajado, 0, Hab(id));
        LimpaEfeitos();
        await Quadros(1);
        return eu;
    }

    private async Task TestaOrbe()
    {
        var orbe = Hab(Mundo.HABILIDADE_ID_ORBE_ARCANO);
        await ComFeitico(orbe.ID, Rato);
        Dispoe(new Vector2(140, 0));
        double mana = _partida.Mana;
        Aciona("habilidade_1");
        await Quadros(3);
        bool junta = _uso != null && Viu("arcano_conjura");
        await Ate(() => NoAr().Length > 0, 90);
        bool voa = NoAr()[0].FindChildren("*", "", true, false).OfType<EfeitoVisual>().Single().Nome == "arcano_orbe_violeta";
        await Ate(() => Feriu(0), 120);
        Confere(junta && voa && Viu("arcano_impacto_violeta") && Math.Abs(mana - orbe.Mana - _partida.Mana) < 1.5 && _partida.Folego == Partida.FolegoMaximo, "o orbe: a luz se junta, voa e estoura; gasta mana, e não fôlego");

        // Sem mana, a tecla recusa e nada se perde; o dardo continua
        await ComFeitico(orbe.ID, Rato);
        Dispoe(new Vector2(120, 0));
        _partida.Mana = orbe.Mana - 1;
        _partida.PassaTempo(0.01, true);
        AtualizaInterface();
        Aciona("habilidade_1");
        await Quadros(3);
        Confere(_uso == null && _partida.Mana >= orbe.Mana - 1 && _cinta.TextoHabilidades.StartsWith("1:apagada"), $"sem mana, não sai, e o atalho fica apagado ({_cinta.TextoHabilidades})");
        await Tiro();
        Confere(Feriu(0), "mas o dardo sai sempre");

        // Trocar de conjunto no preparo desiste: nada voa, e o que se gastou não volta
        await ComFeitico(orbe.ID, Rato);
        Dispoe(new Vector2(140, 0));
        mana = _partida.Mana;
        Aciona("habilidade_1");
        await Quadros(4);
        Aciona("conjunto_1");
        await Quadros(40);
        Confere(NoAr().Length == 0 && !Feriu(0) && _partida.Mana < mana && EfeitosVivos().Length == 0, "largar o cajado no meio desfaz o feitiço, sem devolver a mana");
    }

    private async Task TestaPulso()
    {
        var eu = await ComFeitico(Mundo.HABILIDADE_ID_PULSO_ARCANO, Rato, Rato, Rato, Rato);
        float alcance = Pixels(_partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_PULSO_ARCANO), _partida.ArmaSelecionada).Alcance);
        float raio = Alvo(0).Raio;
        Dispoe(new Vector2(40, 0), new Vector2(-(alcance + raio - 3f), 0), new Vector2(0, alcance + raio + 4f), new Vector2(0, -50));
        Aciona("habilidade_1");
        await Ate(() => Feriu(0), 60);
        Confere(Feriu(1) && !Feriu(2) && Feriu(3), $"o pulso fere até onde se vê ({alcance:0} px), e nem um passo além");
        Confere(EfeitosVivos().Count(e => e.Nome == "arcano_pulso") == 1 && EfeitosVivos().Length == 1, "e se mostra uma vez só, por muitos que fira");
        var folha = EfeitoVisual.Folhas["arcano_pulso"];
        Confere(Math.Abs(alcance - 85f) < 1f, "o desenho tem o tamanho da área (85 px: arcano_pulso.js)");
    }

    private async Task TestaBarreiraNoMundo()
    {
        var eu = await ComFeitico(Mundo.HABILIDADE_ID_BARREIRA_ARCANA, Rato);
        Dispoe(new Vector2(200, 0));
        Aciona("habilidade_1");
        await Quadros(3);
        int cheia = _partida.Barreira;
        Confere(cheia > 0 && Viu("arcano_barreira"), "a barreira sobe na hora, e se vê em volta de quem a conjurou");
        int vida = _partida.Jogador.VidaAtual;
        await Quadros(40); // os instantes depois de um golpe
        AtingeJogador(eu.Position + Vector2.Right * 20f, () => _partida.AtaqueDoMonstro(Alvo(0).Monstro));
        Confere(_partida.Jogador.VidaAtual == vida && _partida.Barreira < cheia, "e recebe o golpe no lugar da vida");
        Aciona("conjunto_1");
        await Quadros(3);
        Confere(_partida.Barreira > 0 && Viu("arcano_barreira"), "continua de pé com outra arma na mão");
        double falta = _partida.TempoDaBarreira;
        AlternaPainel(_painelInventario);
        await Quadros(30);
        Confere(_partida.TempoDaBarreira == falta, "com o jogo parado, o tempo dela também para");
        FechaPainelAberto();
        await Ate(() => _partida.Barreira == 0, 420);
        await Quadros(2);
        Confere(_partida.Barreira == 0 && EfeitosVivos().Length == 0, "acabado o tempo, some");
    }

    // ---- Os conjuntos ----

    private async Task TestaTrocaComMagia()
    {
        await ComFeitico(Mundo.HABILIDADE_ID_ORBE_ARCANO, Rato);
        Dispoe(new Vector2(150, 0));
        Aciona("habilidade_1");
        await Ate(() => NoAr().Length > 0, 90);
        double mana = _partida.Mana, folego = _partida.Folego;
        for (int i = 0; i < 6; i++)
        {
            Aciona(i % 2 == 0 ? "conjunto_1" : "conjunto_3");
            await Quadros(1);
        }
        Aciona("conjunto_1");
        await Quadros(1);
        Confere(NoAr().Length == 1 && _partida.Mana <= mana && _partida.Folego <= folego && _partida.Recarga(Hab(Mundo.HABILIDADE_ID_ORBE_ARCANO)) > 0, "trocar de conjunto não devolve mana, fôlego nem recarga, nem toca no que já voa");
        Aciona("habilidade_1");
        await Quadros(3);
        Confere(_uso?.Habilidade.Mana is not > 0, "com outra arma, o feitiço não sai");
        await Ate(() => Feriu(0), 120);
        Confere(Feriu(0), "e o orbe chega, com o que valia quando saiu");
    }

    private async Task TestaPocaoDeManaNaTela()
    {
        await ComFeitico(Mundo.HABILIDADE_ID_ORBE_ARCANO, Rato);
        Dispoe(new Vector2(200, 0));
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA));
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA));
        _partida.DefinirConsumivel(1, Mundo.ITEM_ID_POCAO_DE_MANA);
        AtualizaInterface();
        int Tenho() => _partida.Quantidade(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA));
        Aciona("usar_consumivel_2");
        await Quadros(2);
        Confere(Tenho() == 2, "cheia, a poção de mana não se gasta");
        _partida.Mana = 0;
        Aciona("usar_consumivel_2");
        await Quadros(2);
        Confere(Tenho() == 1 && _partida.Mana >= 20 && _cinta.TextoVagas.Contains("(10)"), $"vazia, uma tecla bebe, e a cinta conta a espera ({_cinta.TextoVagas})");
        _partida.Mana = 0;
        Aciona("usar_consumivel_2");
        await Quadros(2);
        Confere(Tenho() == 1, "e a seguinte espera");
    }

    // ---- O desenho e as telas ----

    private async Task TestaMagoDesenhado()
    {
        foreach (var quem in new[] { Aparencia.Masculina, Aparencia.Feminina })
        {
            LimpaAventuras();
            NovaAventura(1, null, quem);
            await ComArco(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Rato);
            Dispoe(new Vector2(0, -150));
            var vistos = new System.Collections.Generic.HashSet<Rect2>();
            foreach (var cajado in Mundo.Itens.OfType<Cajado>())
            {
                _partida.PassaTempo(100);
                _partida.SelecionarArma(cajado);
                AtualizaInterface();
                _areaAtiva.Jogador.Mira(Vector2.Right, cajado.ID);
                await Quadros(1);
                var arma = CorpoNoMundo.GetChildren().OfType<Sprite2D>().FirstOrDefault(s => s.Visible && s.Texture?.ResourcePath.EndsWith("cajados.png") == true);
                vistos.Add(arma?.RegionRect ?? default);
            }
            Confere(vistos.Count == Mundo.Itens.OfType<Cajado>().Count() && !vistos.Contains(default), $"{quem}: cada cajado tem o seu desenho na mão ({vistos.Count})");
        }
    }

    private async Task TestaMagiaNaTela()
    {
        await ComArco(Mundo.ITEM_ID_CANA_DO_VIDREIRO, Rato);
        foreach (int id in new[] { Mundo.ITEM_ID_POCAO_DE_MANA, Mundo.ITEM_ID_ANEL_DE_AMBAR })
            _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        bool Cabe(Control painel) => GetViewport().GetVisibleRect().Encloses(painel.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect());
        _partida.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(20);
        AlternaPainel(_painelPersonagem);
        await Quadros(2);
        int antes = _partida.Jogador.ManaMaxima;
        var mais = _painelPersonagem.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.Text == "+").ToList();
        mais[3].EmitSignal(BaseButton.SignalName.Pressed);
        await Quadros(2);
        Confere(Cabe(_painelPersonagem) && _painelPersonagem.Textos.Contains("Inteligência") && _partida.Jogador.ManaMaxima == antes + Jogador.ManaPorInteligencia && _painelPersonagem.Textos.Contains($"/{antes + Jogador.ManaPorInteligencia}"), "a ficha tem a Inteligência e a mana, e um ponto as muda na hora");
        FechaPainelAberto();

        AlternaPainel(_painelInventario);
        await Quadros(2);
        bool cabe = true;
        string textos = "";
        foreach (var espaco in _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().Where(e => e.Item?.Detalhes is Cajado or PocaoMana or Armadura { Inteligencia: > 0 }).ToList())
        {
            espaco.GrabFocus();
            await Quadros(1);
            cabe &= Cabe(_painelInventario);
            textos += _painelInventario.Textos;
        }
        Confere(cabe && textos.Contains("dano arcano") && textos.Contains("não gasta mana") && textos.Contains("Recupera") && textos.Contains("de Inteligência"), "e a mochila explica cajados, poção e anel, sem a janela crescer");
        FechaPainelAberto();

        AlternaPainel(_painelHabilidades);
        await Quadros(2);
        foreach (int id in new[] { Mundo.HABILIDADE_ID_ORBE_ARCANO, Mundo.HABILIDADE_ID_PULSO_ARCANO, Mundo.HABILIDADE_ID_BARREIRA_ARCANA })
        {
            _painelHabilidades.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == Hab(id).Nome)).GrabFocus();
            await Quadros(1);
            Confere(_painelHabilidades.Textos.Contains($"Mana: {Hab(id).Mana} de") && !_painelHabilidades.Textos.Contains("Fôlego:"), $"{Hab(id).Nome}: a tela diz quanta mana gasta");
        }
        FechaPainelAberto();
    }

    // ---- O que não pode ficar para trás ----

    private async Task TestaFimDaMagia()
    {
        LimpaAventuras();
        NovaAventura();
        bool limpo = true;
        SalvarJogo();
        foreach (string fim in new[] { "carregar", "mudar de área", "morrer" })
        {
            await ComFeitico(Mundo.HABILIDADE_ID_ORBE_ARCANO, Rato);
            Dispoe(new Vector2(200, 60));
            _partida.DefinirAtalho(TipoDeArma.Cajado, 1, Hab(Mundo.HABILIDADE_ID_BARREIRA_ARCANA));
            Aciona("habilidade_2");
            await Quadros(2);
            Aciona("habilidade_1");
            await Ate(() => NoAr().Length > 0, 90);
            for (int i = 0; i < 10; i++)
                PoeEmVoo(_partida.SoltarFlecha(), Vector2.FromAngle(i), 0);
            bool tinha = _partida.Barreira > 0 && NoAr().Length == 11;
            if (fim == "carregar")
                CarregarJogo();
            else if (fim == "mudar de área")
                await Vai(Mundo.LOCAL_ID_PRACA);
            else
            {
                _partida.Jogador.VidaAtual = 1;
                _partida.PassaTempo(10);
                AtingeJogador(_areaAtiva.Jogador.Position + Vector2.Right, () => _partida.AtaqueDoMonstro(Alvo(0).Monstro));
                await EsperaTransicao();
            }
            await Quadros(3);
            bool acabou = tinha && NoAr().Length == 0 && EfeitosVivos().Length == (fim == "mudar de área" ? 1 : 0) && _partida.FlechasNoAr == 0 && _partida.Barreira > 0 == (fim == "mudar de área") && _uso == null && _conjuro == null;
            if (!acabou)
                GD.Print($"   {fim}: tinha {tinha}, no ar {NoAr().Length}, {string.Join(",", Vistos())}, {_partida.FlechasNoAr}, barreira {_partida.Barreira}");
            limpo &= acabou;
        }
        Confere(limpo, "carregar, mudar de área ou cair não deixa dardo nem orbe para trás; a barreira só acompanha quem muda de área");

        // O que se gastou continua gasto depois de salvar e carregar
        LimpaAventuras();
        NovaAventura();
        Tem(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ));
        _partida.Mana = 7;
        SalvarJogo();
        _partida.Mana = 20;
        CarregarJogo();
        Confere(Math.Abs(_partida.Mana - 7) < 0.01 && _hud.TextoMana.StartsWith("7/"), $"carregar não enche a mana ({_hud.TextoMana})");

        // Muitos ao mesmo tempo, e nenhum fica
        await ComArco(Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, Rato, Rato, Rato);
        Dispoe(new Vector2(150, 0), new Vector2(-150, 20), new Vector2(0, 150));
        // Sem os sons: tocam em tempo real, e os testes correm mais depressa
        int Nos() => _areaAtiva.GetChildren().Count(n => n is not AudioStreamPlayer);
        int nos = Nos();
        for (int i = 0; i < 200; i++)
            PoeEmVoo(_partida.SoltarFlecha(), Vector2.FromAngle(i * 0.1f), 0);
        await Quadros(240);
        Confere(NoAr().Length == 0 && _partida.FlechasNoAr == 0 && EfeitosVivos().Length == 0 && Nos() <= nos, $"duzentos dardos de uma vez, e quatro segundos depois a área está como antes ({nos} e {Nos()} nós)");
    }
}
