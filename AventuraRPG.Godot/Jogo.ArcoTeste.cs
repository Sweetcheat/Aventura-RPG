using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 22-A.2: o arco no mundo, pela tecla de verdade. As contas são dos
   Motor.Tests; aqui, a puxada, a mira, por onde a flecha passa, em quem ela para e o que a
   desfaz. Só em modo headless. */
public partial class Jogo
{
    private const int Rato = Mundo.MONSTRO_ID_RATO;

    private async Task<int> TestaArcos()
    {
        _falhasMenus = 0;
        _prefixo = "F22-A.2";
        LimpaAventuras();
        NovaAventura();
        await TestaPuxada();
        await TestaMira();
        await TestaVoo();
        await TestaPuxadaInterrompida();
        await TestaTrocasComArco();
        await TestaHabilidadesDeArco();
        await TestaPassoDepoisDoTiro();
        await TestaQuemFoiFerido();
        await TestaFimDasFlechas();
        await TestaArcoNaTela();
        TestaTeclasDosConjuntos();
        await TestaOndeEstaoOsArcos();
        SoltaEscudo();
        _cursor = null;
        _miraComMouse = false;
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    private Flecha2D[] NoAr() => _areaAtiva.GetChildren().OfType<Flecha2D>().Where(f => f.Voando && !f.IsQueuedForDeletion()).ToArray();
    private Inimigo2D Alvo(int i) => _areaAtiva.Inimigos[i];

    // No campo, com este arco na mão, mirando com o teclado; os inimigos ficam onde se puser
    private async Task<Jogador2D> ComArco(int arco, params int[] monstros)
    {
        SoltaEscudo();
        TerminaHabilidade();
        AfrouxaCorda();
        await NoCampo(monstros);
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        jogador.Agilidade = jogador.Inteligencia = 15;
        foreach (var arma in Mundo.Itens.OfType<Arma>().Where(a => !jogador.Tem(a)))
            jogador.AdicioneItemAoInventario(arma);
        foreach (var h in Mundo.Habilidades)
            jogador.Aprende(h);
        _partida.PassaTempo(100);
        // No conjunto 3, para não tirar a arma que os testes têm noutro
        if (Mundo.ItemPorID(arco) is ArmaADistancia && Peca(arco).Lugar == null)
            _partida.Equipar(Peca(arco), new Lugar(Slot.MaoPrincipal, 3));
        _partida.SelecionarArma((Arma)Mundo.ItemPorID(arco));
        jogador.VidaAtual = 100000;
        _partida.Mana = jogador.ManaMaxima;
        _recargaGolpe = _golpePedido = _habilidadePedida = 0;
        _miraComMouse = false;
        _mouseMexido = 0;
        foreach (var inimigo in _areaAtiva.Inimigos)
        {
            inimigo.ProcessMode = ProcessModeEnum.Disabled;
            inimigo.Monstro.VidaAtual = inimigo.Monstro.VidaMaxima = 100000;
        }
        AtualizaInterface();
        _areaAtiva.Jogador.Position = new Vector2(300, 250); // longe da pedra
        await Quadros(2);
        return _areaAtiva.Jogador;
    }

    // Um toque: puxa, solta e espera a flecha acabar. Quantos quadros até ela sair
    private async Task<int> Tiro()
    {
        Aciona("atacar");
        int quadros = 0;
        while (NoAr().Length == 0 && quadros++ < 150)
            await Quadros(1);
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        await Quadros(1);
        return quadros;
    }

    private async Task TestaPuxada()
    {
        foreach (var arco in Mundo.Itens.OfType<Arco>())
        {
            var eu = await ComArco(arco.ID, Rato);
            Dispoe(new Vector2(150, 0));
            Aciona("atacar");
            await Quadros(3);
            bool puxando = _puxando && eu.Mirando && CorpoNoMundo.ArcoPuxado && CorpoNoMundo.ArmaNaMao == arco.ID && !Feriu(0) && NoAr().Length == 0;
            int quadros = 3;
            while (NoAr().Length == 0 && quadros++ < 150)
                await Quadros(1);
            double resta = _recargaGolpe, puxada = _partida.Jogador.PuxadaCom(arco);
            Confere(puxando && Math.Abs(quadros / 60.0 - puxada) < 0.06, $"{arco.Nome}: a corda leva {puxada:0.00} s, e nada sai antes ({quadros} quadros)");
            Confere(Math.Abs(resta - (_partida.Jogador.IntervaloCom(arco) - puxada)) < 0.04 && !_puxando && !Feriu(0), $"{arco.Nome}: depois, a recuperação ({resta:0.00} s), com a flecha ainda a caminho");
            Confere(await Ate(() => Feriu(0), 60), $"{arco.Nome}: e só então ela fere");
        }

        // Segurar repete, no ritmo da arma; apertar depressa não o passa
        var eu2 = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(120, 0));
        int soltas = 0, noAr = 0;
        double ritmo = _partida.Jogador.IntervaloCom(_partida.ArmaSelecionada);
        for (int i = 0; i < 300; i++)
        {
            if (i % 5 == 0)
                Aciona("atacar");
            await Quadros(1);
            int agora = _partida.FlechasNoAr;
            soltas += Math.Max(0, agora - noAr);
            noAr = agora;
        }
        Confere(soltas >= (int)(5 / ritmo) - 1 && soltas <= (int)(5 / ritmo) + 1, $"apertar sem parar não atira mais depressa ({soltas} em 5 s, a {ritmo:0.00} s)");

        // O passo, enquanto se puxa
        eu2 = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato);
        Dispoe(new Vector2(0, 300));
        Input.ActionPress("mover_direita");
        await Quadros(20);
        float de = eu2.Position.X;
        await Quadros(20);
        float livre = eu2.Position.X - de;
        Input.ActionPress("bloquear");
        await Quadros(3);
        de = eu2.Position.X;
        await Quadros(20);
        float mirando = eu2.Position.X - de;
        Confere(mirando > livre * 0.2f && mirando < livre * 0.4f, $"puxar o arco longo prende os pés ({livre:0} e {mirando:0} px)");
        SoltaEscudo();
        await Quadros(2);
        Confere(!_puxando && NoAr().Length == 0 && _recargaGolpe == 0, "soltar a tecla da mira relaxa a corda, sem flecha e sem custo");

        // A mira segura: a flecha espera pelo ataque
        eu2 = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(120, 0));
        Input.ActionPress("bloquear");
        await Quadros(90);
        bool esperou = _puxando && NoAr().Length == 0 && _partida.FlechasNoAr == 0;
        Aciona("atacar");
        await Quadros(2);
        Confere(esperou && _partida.FlechasNoAr == 1, "com a mira segura, a flecha sai na hora do toque");
        SoltaEscudo();
    }

    private async Task TestaMira()
    {
        // Teclado: do lado em que se anda; à vista; e o mesmo até o fim
        var eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, Rato, Rato);
        Dispoe(new(-90, 0), new(150, 40));
        Input.ActionPress("mover_direita");
        await Quadros(1);
        await Tiro();
        SoltaTudo();
        Confere(!Feriu(0) && Feriu(1), "com o teclado, mira em quem está do lado em que se anda, mesmo mais longe");
        eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, Rato, Rato);
        eu.Position = new Vector2(420, 400);
        Dispoe(new(150, 0), new(0, -170));
        await Tiro();
        Confere(!Feriu(0) && Feriu(1), "não escolhe quem está atrás de uma pedra");
        eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, Rato, Rato);
        Dispoe(new(150, 0), new(-200, 0));
        Aciona("atacar");
        await Quadros(5);
        Alvo(1).Position = eu.Position + new Vector2(-60, 0);
        await Ate(() => Feriu(0) || Feriu(1), 90);
        Confere(Feriu(0) && !Feriu(1), "e não muda de alvo no meio da puxada");

        // Quem foi mirado pode sair da frente; quem entra na frente é que é ferido
        eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato, Rato);
        Dispoe(new(200, 0), new(100, 400));
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        Alvo(0).Position += new Vector2(0, 60);
        await Ate(() => _partida.FlechasNoAr == 0, 90);
        Confere(!Feriu(0) && !Feriu(1), "quem sai do caminho escapa: a flecha não persegue");
        eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato, Rato);
        Dispoe(new(200, 0), new(100, 400));
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        Alvo(1).Position = eu.Position + new Vector2(110, 4);
        await Ate(() => _partida.FlechasNoAr == 0, 90);
        Confere(!Feriu(0) && Feriu(1), "quem entra no caminho a recebe, e ela não atravessa");

        // Sem ninguém, em frente
        eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(600, 300));
        Input.ActionPress("mover_cima");
        Input.ActionPress("mover_esquerda");
        await Quadros(3);
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        Confere(NoAr()[0].Direcao.DistanceTo(new Vector2(-1, -1).Normalized()) < 0.01f, "sem ninguém à vista, atira para onde se anda, também na diagonal");
        SoltaTudo();

        // Mouse: exatamente no cursor, sem ajuda, nos oito lados e entre eles
        bool certo = true;
        foreach (float graus in new[] { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f, 17f, 200f })
        {
            eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
            Dispoe(new Vector2(70, 70));
            var rumo = Vector2.FromAngle(Mathf.DegToRad(graus));
            _cursor = () => eu.Position + rumo * 130f - new Vector2(0, Flecha2D.Altura);
            _UnhandledInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
            Aciona("atacar");
            _miraComMouse = true;
            await Ate(() => NoAr().Length > 0, 90);
            certo &= NoAr()[0].Direcao.DistanceTo(rumo) < 0.01f && eu.Frente.DistanceTo(rumo) < 0.01f;
        }
        Confere(certo, "com o mouse, a flecha sai para o cursor, e o corpo olha para lá");
        eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        _miraComMouse = true;
        _cursor = () => eu.Position + new Vector2(100, -Flecha2D.Altura);
        Input.ActionPress("bloquear");
        await Quadros(5);
        _cursor = () => eu.Position + new Vector2(0, -100);
        await Quadros(2);
        Confere(_rumoDaMira.DistanceTo(Vector2.Up) < 0.01f && eu.Animacao.EndsWith("up"), "antes de soltar, a mira ainda muda");
        SoltaEscudo();

        // Quem manda na mira
        _miraComMouse = false;
        _mouseMexido = 0;
        _UnhandledInput(new InputEventMouseMotion { Relative = new Vector2(5, 0) });
        Aciona("atacar");
        bool comMouse = _miraComMouse;
        await Tiro();
        _mouseMexido = 1; // há muito tempo
        Aciona("atacar");
        Confere(comMouse && (!_miraComMouse || Time.GetTicksMsec() < MemoriaDoMouse + 100), "o mouse em uso mira, mesmo com o ataque numa tecla; parado há tempo, não");
        _cursor = null;
        AfrouxaCorda();
    }

    private async Task TestaVoo()
    {
        // O alcance é o da ficha
        foreach (var arco in Mundo.Itens.OfType<Arco>())
        {
            var eu = await ComArco(arco.ID, Rato, Rato);
            float alcance = Pixels(arco.Alcance);
            Dispoe(new(alcance + 25, 0), new(0, -700));
            Input.ActionPress("mover_direita");
            await Quadros(2);
            SoltaTudo();
            eu.Position = new Vector2(500, 200);
            Dispoe(new(alcance + 25, 0), new(0, 560));
            await Tiro();
            bool longe = Feriu(0);
            _recargaGolpe = 0;
            Dispoe(new Vector2(alcance - 5, 0));
            await Tiro();
            Confere(!longe && Feriu(0), $"{arco.Nome}: chega a {alcance:0} px, e não além");
        }

        // Paredes: no meio, encostado nela, e com o inimigo logo atrás
        var j = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato);
        _miraComMouse = true;
        _cursor = () => j.Position + new Vector2(200, -Flecha2D.Altura);
        foreach (float x in new[] { 380f, 455f, 469f })
        {
            j.Position = new Vector2(x, 400);
            Alvo(0).Position = new Vector2(535, 400);
            _recargaGolpe = 0;
            await Tiro();
        }
        Confere(!Feriu(0), "uma pedra a detém, de longe ou encostado nela");
        j.Position = new Vector2(300, 400);
        Alvo(0).Position = new Vector2(465, 400);
        _recargaGolpe = 0;
        await Tiro();
        Confere(Feriu(0), "mas não quem está encostado na pedra, do lado de cá");

        // À queima-roupa, e atrás de quem atira
        j = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato, Rato);
        _miraComMouse = true;
        _cursor = () => j.Position + new Vector2(200, -Flecha2D.Altura);
        Dispoe(new(4, 0), new(-8, 0));
        await Tiro();
        Confere(Feriu(0) && !Feriu(1), "um inimigo sobre ele é ferido; um atrás dele, não");

        // Nada é pulado: uma flecha absurda, um alvo pequeno em cada distância
        bool todos = true;
        for (int d = 20; d <= 300; d += 14)
        {
            j = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato);
            j.Position = new Vector2(100, 200);
            Dispoe(new Vector2(d, 0));
            PoeEmVoo(_partida.SoltarFlecha(), Vector2.Right, 0);
            var normal = NoAr().Single();
            normal.QueueFree();
            var veloz = new Flecha2D(_partida.SoltarFlecha(), j.Position, Vector2.Right, 310f, 6000f) { AoEncontrar = normal.AoEncontrar, AoSePerder = normal.AoSePerder };
            _areaAtiva.AddChild(veloz);
            await Quadros(6);
            todos &= Feriu(0);
        }
        Confere(todos, "a 100 px por quadro, ainda encontra quem está no caminho");
        _cursor = null;
        _miraComMouse = false;

        // A pausa a detém
        j = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(200, 0));
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        AlternaPainel(_painelInventario);
        var parada = NoAr()[0].Position;
        await Quadros(40);
        bool imovel = NoAr().Length == 1 && NoAr()[0].Position == parada && !Feriu(0);
        FechaPainelAberto();
        await Quadros(40);
        Confere(imovel && Feriu(0), "na pausa ela espera no ar, e depois segue");
    }

    private async Task TestaPuxadaInterrompida()
    {
        async Task<Jogador2D> Puxando(int arco = Mundo.ITEM_ID_ARCO_DE_CACA)
        {
            var eu = await ComArco(arco, Rato);
            Dispoe(new Vector2(150, 0));
            Aciona("atacar");
            await Quadros(10);
            return eu;
        }
        async Task<bool> Nada()
        {
            await Quadros(70);
            return !_puxando && NoAr().Length == 0 && !Feriu(0) && !IsInstanceValid(_linhaDaMira);
        }
        var eu = await Puxando();
        Aciona("esquivar");
        await Quadros(2);
        Confere(eu.Esquivando && !_puxando && await Nada(), "esquivar desfaz a puxada, sem flecha");
        eu = await Puxando();
        AoInimigoAtacou(Alvo(0));
        Confere(!_puxando && await Nada(), "um golpe sofrido também");
        eu = await Puxando(Mundo.ITEM_ID_ARCO_DE_SEDA);
        AoInimigoAtacou(Alvo(0));
        Confere(_puxando && await Ate(() => Feriu(0), 90), "menos com o arco de seda, que é firme");
        eu = await Puxando();
        AlternaPainel(_painelInventario);
        FechaPainelAberto();
        Confere(!_puxando && await Nada(), "abrir um painel relaxa a corda");
        eu = await Puxando();
        Aciona("trocar_arma");
        Confere(!_puxando && _partida.ArmaSelecionada is not Arco && await Nada(), "trocar de conjunto também");
        eu = await Puxando();
        _partida.DefinirAtalho(TipoDeArma.Arco, 0, Hab(Mundo.HABILIDADE_ID_BRADO));
        Aciona("habilidade_1");
        await Quadros(3);
        Confere(!_puxando, "e uma habilidade toma o lugar do tiro");
        await Ate(() => _uso == null, 90);
    }

    private async Task TestaTrocasComArco()
    {
        var eu = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato);
        var j = _partida.Jogador;
        _partida.Equipar(Peca(Mundo.ITEM_ID_FACA_DE_CACA), new Lugar(Slot.MaoPrincipal, 1));
        _partida.Equipar(Peca(Mundo.ITEM_ID_MARTELO_DAS_HORAS), new Lugar(Slot.MaoPrincipal, 2));
        Dispoe(new Vector2(200, 0));
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 120);
        double recarga = _recargaGolpe;
        Aciona("conjunto_1");
        Confere(j.ConjuntoAtivo == 1 && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_FACA_DE_CACA, "a tecla direta vai ao conjunto 1");
        Aciona("conjunto_2");
        Aciona("conjunto_3");
        Aciona("conjunto_3");
        Aciona("conjunto_1");
        Confere(_recargaGolpe == recarga && recarga > 0.4, "trocar cinco vezes não encurta a recuperação do tiro");
        Aciona("atacar");
        await Quadros(4);
        Confere(_golpePedido > 0 || _recargaGolpe > recarga - 0.1, "nem deixa a Faca bater antes dela");
        var (minimo, maximo) = j.DanoCom((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ARCO_DA_SENTINELA));
        await Ate(() => Feriu(0), 60);
        int dano = 100000 - Alvo(0).Monstro.VidaAtual;
        Confere(dano >= minimo && dano <= maximo * 2, $"a flecha já no ar fere como arco, e não como faca ({dano})");

        // Um conjunto vazio, e o ciclo
        _partida.PassaTempo(100);
        _partida.Guardar(_partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, 2)));
        Aciona("conjunto_2");
        Confere(j.ConjuntoAtivo == 1 && _mensagens.Texto.Contains("vazio"), "um conjunto vazio não se ativa, e isso é dito");
        Aciona("trocar_arma");
        Confere(j.ConjuntoAtivo == 3, "e trocar o pula");

        // Do arco ao escudo: a guarda vem depois da abertura, e bloquear não puxa mais nada
        eu = await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        if (!j.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_ESCUDO_DE_TABUAS)))
            Tem(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        _partida.Equipar(Peca(Mundo.ITEM_ID_ESPADA_ENFERRUJADA), new Lugar(Slot.MaoPrincipal, 1));
        _partida.Equipar(Peca(Mundo.ITEM_ID_ESCUDO_DE_TABUAS), new Lugar(Slot.MaoSecundaria, 1));
        Dispoe(new Vector2(150, 0));
        Input.ActionPress("bloquear");
        await Quadros(40);
        bool mirava = _puxando && !eu.EmGuarda;
        Aciona("atacar");
        await Quadros(2);
        Aciona("conjunto_1");
        await Quadros(3);
        bool aberto = !eu.EmGuarda;
        await Quadros(30);
        Confere(mirava && aberto && eu.EmGuarda && !_puxando, "do tiro ao escudo, com a mesma tecla: primeiro a abertura, depois a guarda");
        Aciona("conjunto_3");
        await Quadros(3);
        Confere(!eu.EmGuarda && _puxando, "e de volta ao arco, a tecla puxa a corda");
        SoltaEscudo();
        await Quadros(2);
    }

    private async Task TestaHabilidadesDeArco()
    {
        async Task<Jogador2D> Pronta(int h, params int[] monstros)
        {
            var eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, monstros);
            _partida.DefinirAtalho(TipoDeArma.Arco, 0, Hab(h));
            return eu;
        }
        var eu = await Pronta(Mundo.HABILIDADE_ID_LEQUE, Rato, Rato, Rato, Rato);
        Dispoe(new(140, 0), Vector2.FromAngle(0.262f) * 140f, Vector2.FromAngle(-0.262f) * 140f, new(-80, 0));
        Input.ActionPress("mover_direita");
        await Quadros(1);
        Aciona("habilidade_1");
        await Ate(() => NoAr().Length > 0, 60);
        SoltaTudo();
        int flechas = NoAr().Length;
        await Ate(() => _partida.FlechasNoAr == 0, 90);
        Confere(flechas == 5 && Feriu(0) && Feriu(1) && Feriu(2) && !Feriu(3) && _partida.Folego < Partida.FolegoMaximo - 0.3, $"o Leque abre {flechas} flechas à frente, e não atrás");
        eu = await Pronta(Mundo.HABILIDADE_ID_LEQUE, Rato);
        Dispoe(new Vector2(16, 0));
        var arco = _partida.ArmaSelecionada;
        await UsaAteOFim();
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        int dano = 100000 - Alvo(0).Monstro.VidaAtual;
        Confere(dano > 0 && dano <= _partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_LEQUE), arco).DanoMaximo * 2 + 1, $"à queima-roupa, só uma delas fere ({dano})");
        Confere(_recargaGolpe >= 0 && eu.Passo == 1f && !IsInstanceValid(_linhaDaMira), "e a mira some");

        eu = await Pronta(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE, Rato, Rato, Rato, Rato, Rato);
        eu.Position = new Vector2(200, 200);
        Dispoe(new(60, 0), new(100, 3), new(140, -3), new(180, 0), new(220, 0));
        await UsaAteOFim();
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(Feriu(0) && Feriu(1) && Feriu(2) && Feriu(3) && !Feriu(4), "a perfurante atravessa quatro, e para");
        eu = await Pronta(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE, Rato, Rato);
        eu.Position = new Vector2(400, 400);
        Dispoe(new(50, 0), new(150, 0));
        await UsaAteOFim();
        await Ate(() => _partida.FlechasNoAr == 0, 120);
        Confere(Feriu(0) && !Feriu(1), "mas não atravessa pedra");

        // Desistir
        eu = await Pronta(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE, Rato);
        Dispoe(new Vector2(100, 0));
        Aciona("habilidade_1");
        await Quadros(12);
        Aciona("esquivar");
        await Quadros(70);
        Confere(_uso == null && !Feriu(0) && NoAr().Length == 0 && _partida.Recarga(Hab(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE)) > 0, "esquivar no preparo desiste dela, e a recarga corre");
        eu = await Pronta(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE, Rato);
        Dispoe(new Vector2(100, 0));
        Aciona("habilidade_1");
        await Quadros(12);
        Aciona("trocar_arma");
        await Quadros(70);
        Confere(_uso == null && !Feriu(0) && NoAr().Length == 0 && !IsInstanceValid(_linhaDaMira), "trocar de arma também");
    }

    // O passo curto é do arco: não sobra para a habilidade nem para a arma seguinte
    private async Task TestaPassoDepoisDoTiro()
    {
        var eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA);
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        await Quadros(1);
        bool curto = eu.PassoDoArco == PassoDepoisDoTiro && _recargaGolpe > 0;
        PedeHabilidade(0);
        await Ate(() => _uso != null, 60);
        await Quadros(2);
        bool livre = _uso != null && eu.PassoDoArco == 1f;
        eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA);
        Aciona("atacar");
        await Ate(() => NoAr().Length > 0, 90);
        await Quadros(1);
        bool deNovo = eu.PassoDoArco == PassoDepoisDoTiro;
        _partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        await Quadros(2);
        Confere(curto && livre && deNovo && eu.PassoDoArco == 1f, $"o passo de quem atirou acaba com o arco ({curto}, {livre}, {deNovo}, {eu.PassoDoArco})");
    }

    // ---- O que os inimigos fazem ----

    private async Task TestaQuemFoiFerido()
    {
        // Longe demais para perceber, vem atrás de quem o feriu, e o vizinho com ele
        var eu = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato, Rato, Rato);
        eu.Position = new Vector2(100, 200);
        Dispoe(new(270, 0), new(270, 60), new(600, 500));
        foreach (var i in _areaAtiva.Inimigos)
            i.ProcessMode = ProcessModeEnum.Inherit;
        await Quadros(10);
        bool quietos = _areaAtiva.Inimigos.All(i => !i.Percebeu);
        await Tiro();
        await Quadros(20);
        Confere(quietos && Feriu(0) && Alvo(0).Percebeu && Alvo(1).Percebeu && !Alvo(2).Percebeu, "ferido de longe, vem, e o vizinho também; quem está longe dele, não");
        float antes = Alvo(0).Distancia;
        await Quadros(60);
        Confere(Alvo(0).Distancia < antes - 50f, "e chega perto");

        // Morto na hora por uma flecha, ainda alerta quem estava ao lado
        eu = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, Rato, Rato);
        eu.Position = new Vector2(100, 200);
        Dispoe(new(270, 0), new(270, 60));
        Alvo(0).Monstro.VidaAtual = 1;
        var vizinho = Alvo(1);
        vizinho.ProcessMode = ProcessModeEnum.Inherit;
        await Tiro();
        await Quadros(20);
        Confere(_partida.MonstrosAtuais.Count == 1 && vizinho.Percebeu, "derrubar um com uma flecha só alerta o vizinho");

        // Água no meio, sem caminho: ninguém fica na margem a servir de alvo
        foreach (int monstro in new[] { Rato, Mundo.MONSTRO_ID_SAPO_CUSPIDOR })
        {
            eu = await ComArco(Mundo.ITEM_ID_ARCO_DA_SENTINELA, monstro);
            eu.Position = new Vector2(60, 200);
            var agua = new StaticBody2D { Position = new Vector2(160, 0), CollisionLayer = Camadas.Agua };
            agua.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(60, 4000) } });
            _areaAtiva.AddChild(agua);
            Dispoe(new Vector2(280, 0));
            Alvo(0).ProcessMode = ProcessModeEnum.Inherit;
            await Quadros(5);
            await Tiro();
            float daMargem = Alvo(0).Distancia;
            await Quadros(150);
            Confere(Feriu(0) && Alvo(0).Distancia > daMargem + 30f, $"{Alvo(0).Monstro.Nome}: ferido do outro lado da água, sai da mira ({daMargem:0} e {Alvo(0).Distancia:0} px)");
        }

        // O tiro de quem atira: a flecha comum não o corta, a perfurante sim
        eu = await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        Dispoe(new Vector2(150, 0));
        var sapo = Alvo(0);
        sapo.ProcessMode = ProcessModeEnum.Inherit;
        await Ate(() => sapo.Avisando, 400);
        ApresentaGolpe(new() { sapo }, () => _partida.AcertoDaFlecha(_partida.SoltarFlecha(), sapo.Monstro), 0, daFlecha: new Flecha2D(_partida.SoltarFlecha(), eu.Position, Vector2.Right, 1, 1));
        bool seguiu = sapo.Avisando && Feriu(0);
        var uso = _partida.Usar(Hab(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE));
        var pesada = _partida.SoltarFlechas(uso)[0];
        _partida.Encerrar(uso);
        ApresentaGolpe(new() { sapo }, () => _partida.AcertoDaFlecha(pesada, sapo.Monstro), 0, daFlecha: new Flecha2D(pesada, eu.Position, Vector2.Right, 1, 1));
        Confere(seguiu && !sapo.Avisando, "a flecha comum não corta o cuspe de ninguém; a perfurante, sim");
    }

    private async Task TestaFimDasFlechas()
    {
        async Task NoArAgora()
        {
            await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
            Dispoe(new Vector2(200, 0));
            Aciona("atacar");
            await Ate(() => NoAr().Length > 0, 90);
        }
        await NoArAgora();
        _recargaGolpe = 0;
        Input.ActionPress("bloquear");
        await Quadros(5);
        bool puxava = _puxando;
        _partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        AtualizaInterface();
        await Quadros(3);
        Confere(NoAr().Length == 0 && _partida.FlechasNoAr == 0, "mudar de lugar acaba com as flechas");
        Confere(puxava && _puxada < 0.1 && !_soltaNoFim, "e a puxada não passa de um lugar ao outro");
        Input.ActionRelease("bloquear");
        await Quadros(3);
        SalvarJogo();
        await NoArAgora();
        CarregarJogo();
        await Quadros(3);
        Confere(NoAr().Length == 0 && _partida.FlechasNoAr == 0 && !_puxando && _recargaGolpe == 0, "carregar também, e a recuperação recomeça do zero");
        await NoArAgora();
        Input.ActionPress("atacar");
        _partida.Jogador.VidaAtual = 1;
        AoInimigoAtacou(Alvo(0));
        SoltaTudo();
        Confere(_partida.FlechasNoAr == 0 && !_puxando, "cair também");
        await Ate(() => !_emTransicao, 900);
        Confere(NoAr().Length == 0 && _areaAtiva.Jogador.PassoDoArco == 1f, "e acorda-se sem nenhuma no ar");

        // Não se acumulam
        await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        Dispoe(new Vector2(600, 300));
        int filhos = _areaAtiva.GetChildCount();
        for (int i = 0; i < 200; i++)
            PoeEmVoo(_partida.SoltarFlecha(), Vector2.FromAngle(i * 0.3f), 0);
        await Quadros(180);
        Confere(NoAr().Length == 0 && _partida.FlechasNoAr == 0 && _areaAtiva.GetChildCount() <= filhos + 1, $"duzentas flechas depois, a área é a mesma ({filhos} e {_areaAtiva.GetChildCount()} nós)");
    }

    // ---- A tela ----

    private async Task TestaArcoNaTela()
    {
        await ComArco(Mundo.ITEM_ID_ARCO_DE_CACA, Rato);
        _partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        AtualizaInterface();
        _partida.Equipar(Peca(Mundo.ITEM_ID_FACA_DE_CACA), new Lugar(Slot.MaoPrincipal, 1));
        _partida.Equipar(Peca(Mundo.ITEM_ID_PORRETE), new Lugar(Slot.MaoPrincipal, 2));
        AtualizaInterface();
        Confere(_atalhos.Text.Contains("Ctrl segurar a mira") && _cinta.TextoReservas == "Z X" && _cinta.TextoArma == "Arco de caça", $"a tela mostra a tecla da mira e as dos outros conjuntos ({_cinta.TextoReservas})");
        foreach (var arco in Mundo.Itens.OfType<Arco>())
            Confere(Boneco.Desenha(arco.ID) && GD.Load<Texture2D>("res://assets/arte/itens.png").GetWidth() >= 24 * arco.ID, $"{arco.Nome} tem desenho no corpo e na mochila");

        // Os dois protagonistas, nas quatro direções
        foreach (var aparencia in new[] { Aparencia.Masculina, Aparencia.Feminina })
        {
            var boneco = new Boneco();
            AddChild(boneco);
            boneco.Veste(Figurino.De(aparencia));
            boneco.Empunha(Mundo.ITEM_ID_ARCO_DE_SEDA);
            bool vistos = true;
            var sprite = boneco.GetChildren().OfType<Sprite2D>().First();
            foreach (var (lado, rumo) in new[] { ("down", Vector2.Down), ("up", Vector2.Up), ("left", Vector2.Left), ("right", Vector2.Right) })
            {
                boneco.Mostra("idle_" + lado);
                var solto = sprite.RegionRect;
                boneco.Aponta(rumo, true);
                vistos &= sprite.Visible && boneco.ArcoPuxado && sprite.RegionRect != solto && sprite.ShowBehindParent == (lado == "up");
                boneco.Aponta(null, false);
            }
            boneco.QueueFree();
            Confere(vistos, $"o arco aparece solto e puxado em {aparencia}");
        }

        AlternaPainel(_painelInventario);
        await Quadros(2);
        bool cabe = _painelInventario.Textos.Contains("Conjunto 3");
        foreach (var espaco in _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().Where(e => e.Item?.Detalhes is Arma).ToList())
        {
            espaco.GrabFocus();
            await Quadros(1);
            var janela = _painelInventario.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect();
            if (!GetViewport().GetVisibleRect().Encloses(janela))
                GD.Print($"   {espaco.Item.Detalhes.Nome}: {janela}");
            cabe &= GetViewport().GetVisibleRect().Encloses(janela);
        }
        Confere(cabe, "os três conjuntos e a ficha de cada arma cabem na janela");
        FechaPainelAberto();
        AlternaPainel(_painelHabilidades);
        await Quadros(2);
        Confere(GetViewport().GetVisibleRect().Encloses(_painelHabilidades.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect()), "as habilidades também");
        FechaPainelAberto();
    }

    private void TestaTeclasDosConjuntos()
    {
        Confere(Enumerable.Range(1, 3).Select(c => Controles.Texto($"conjunto_{c}")).SequenceEqual(new[] { "Z", "X", "V" }), "Z, X e V, por padrão");
        File.WriteAllText(Preferencias.Caminho, $"[controles]\nusar_pocao=\"tecla:{(long)Key.V},\"\natacar=\"tecla:{(long)Key.Z},mouse:1\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("usar_pocao") == "V" && Controles.Texto("atacar") == "Z" && Controles.Vaga("conjunto_3", 0).Vazia && Controles.Vaga("conjunto_1", 0).Vazia && Controles.Texto("conjunto_2") == "X", "quem já usava essas teclas fica com elas; o conjunto fica sem, e trocar continua a servir");
        File.Delete(Preferencias.Caminho);
        Preferencias.Carrega();
    }

    private async Task TestaOndeEstaoOsArcos()
    {
        LimpaAventuras();
        NovaAventura();
        await Quadros(2);
        await Vai(Mundo.LOCAL_ID_PRACA);
        await Le(Mundo.ACHADO_ID_ARCO_DA_PRACA);
        FechaPainelAberto();
        Confere(_partida.Pronto(2) && _mensagens.Texto.Contains("O arco está no conjunto 2: X o traz à mão"), "o primeiro está num cavalete da Praça, e diz-se como usá-lo");
        await Vai(Mundo.LOCAL_ID_LADEIRA, vazio: true);
        await Le(Mundo.ACHADO_ID_ARCO_DA_SENTINELA);
        FechaPainelAberto();
        Confere(_partida.Jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_ARCO_DA_SENTINELA)), "o arco da sentinela está na Ladeira");
    }
}
