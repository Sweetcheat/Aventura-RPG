using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 22-B.0: os efeitos visuais, os do jogo e os experimentais, e o laboratório. O que se
   cobra é que apareça o certo na hora certa, que não deixem nada para trás e que não toquem em regra
   nenhuma; se são bonitos, só vendo.
   Só em modo headless. */
public partial class Jogo
{
    private const string Experimentais = "res://Experimentos/vfx/";
    private EfeitoVisual[] EfeitosVivos() => _areaAtiva.GetChildren().Concat(_areaAtiva.Jogador.GetChildren()).OfType<EfeitoVisual>().Where(e => !e.IsQueuedForDeletion()).ToArray();

    private async Task<int> TestaEfeitos()
    {
        _falhasMenus = 0;
        _prefixo = "F22-B.0";
        LimpaAventuras();
        NovaAventura();
        // Primeiro, só com o que o jogo carrega
        TestaFolhasDoJogo();
        await TestaImpactos();
        await TestaImpactosEmGrupo();
        await TestaBloqueiosVisiveis();
        await TestaCuraVisivel();
        await TestaFimDosEfeitos();
        TestaRecursos();
        if (FileAccess.FileExists(Experimentais + "efeitos.json")) // no jogo exportado, o laboratório não existe
        {
            EfeitoVisual.Inclui(Experimentais);
            TestaFolhas();
            await TestaUmEfeito();
            await TestaMuitosEfeitos();
            await TestaEfeitosSemRegra();
            await TestaLaboratorio();
        }
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    private static readonly string[] Aprovados = { "corte", "corte_critico", "martelo", "martelo_area", "martelo_area_maior", "bloqueio", "cura",
        "arcano_dardo", "arcano_estalo", "arcano_orbe_violeta", "arcano_impacto_violeta", "arcano_conjura", "arcano_pulso", "arcano_barreira" };
    private string[] Vistos() => EfeitosVivos().Select(e => e.Nome).OrderBy(n => n).ToArray();
    private bool Viu(params string[] nomes) => Vistos().SequenceEqual(nomes.OrderBy(n => n));
    private void LimpaEfeitos()
    {
        foreach (var efeito in EfeitosVivos())
            efeito.QueueFree();
    }

    private void TestaFolhasDoJogo()
    {
        Confere(EfeitoVisual.Folhas.Keys.OrderBy(n => n).SequenceEqual(Aprovados.OrderBy(n => n)) && EfeitoVisual.Folhas.Values.All(f => f.Pasta == EfeitoVisual.Pasta && f.Duracao <= 1.2),
            "o jogo tem as folhas aprovadas, e nenhuma experimental");
        string licencas = System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "LICENCAS.txt");
        Confere(!System.IO.File.Exists(licencas) || System.IO.File.ReadAllText(licencas) is var t && t.Contains("Copyright (c) 2026 Patch") && t.Contains("Copyright (c) 2026 Hugo Duprez"), "o aviso do PixelFX acompanha o jogo");
    }

    // Golpeia o alvo 0 com esta arma e esta chance de crítico (0 ou 100), e diz o que apareceu
    private void GolpeiaCom(int arma, bool critico)
    {
        LimpaEfeitos();
        var a = (Arma)Mundo.ItemPorID(arma);
        _partida.PassaTempo(100); // em combate, não se troca de arma
        _partida.SelecionarArma(a);
        int bonus = a.BonusCritico;
        a.BonusCritico = critico ? 1000 : -1000;
        _recargaGolpe = 0;
        AtacarInimigo();
        a.BonusCritico = bonus;
    }

    private async Task<Jogador2D> ComTudoNoCampo(params int[] monstros)
    {
        var eu = await ComHabilidade(Mundo.HABILIDADE_ID_BADALADA, monstros);
        _partida.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        _partida.Jogador.Forca = _partida.Jogador.Agilidade = 15; // para usar qualquer arma
        foreach (var i in _areaAtiva.Inimigos)
            i.ProcessMode = ProcessModeEnum.Disabled;
        return eu;
    }

    private async Task TestaImpactos()
    {
        for (int quem = 0; quem < 2; quem++) // ele e ela
        {
            NovaAventura(aparencia: (Aparencia)quem);
            var eu = await ComTudoNoCampo(Rato);
            string nome = quem == 0 ? "ele" : "ela";
            bool certo = _partida.Jogador.Aparencia == (Aparencia)quem;
            foreach (var arma in Mundo.Itens.OfType<Arma>().Where(a => a is not ArmaADistancia))
            {
                Dispoe(new Vector2(28, 0));
                string normal = arma.Tipo is TipoDeArma.Martelo or TipoDeArma.Porrete ? "martelo" : "corte";
                GolpeiaCom(arma.ID, false);
                certo &= _partida.ArmaSelecionada == arma && Viu(normal) && EfeitosVivos()[0].Position == Alvo(0).Position.Round();
                GolpeiaCom(arma.ID, true);
                certo &= (normal == "martelo" ? Viu("martelo", "corte_critico") : Viu("corte_critico")) && EfeitosVivos().All(e => e.Position == Alvo(0).Position.Round());
            }
            Confere(certo, $"{nome}: o corte das lâminas e da lança, o impacto do que é pesado, e o crítico, no inimigo, com cada arma");

            // Nos 16 rumos
            certo = true;
            for (int i = 0; i < 16; i++)
            {
                var rumo = Vector2.FromAngle(Mathf.Tau * i / 16);
                Dispoe(rumo * 30f);
                GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, false);
                var efeito = EfeitosVivos().Single();
                var (linha, espelha) = EfeitoVisual.RumoDaFolha(rumo);
                var cor = efeito.GetChildren().OfType<Sprite2D>().First();
                certo &= cor.FlipH == espelha && (int)cor.RegionRect.Position.Y == efeito.Dados.Camadas["cor"].Rumos[linha].Topo && efeito.Position.DistanceTo(Alvo(0).Position) < 1f;
            }
            Confere(certo, $"{nome}: o corte segue os 16 rumos do golpe");
        }
        NovaAventura();

        // O tamanho do dano não decide nada
        await ComTudoNoCampo(Rato);
        Dispoe(new Vector2(28, 0));
        int VidaPerdida(bool critico, int forca)
        {
            _partida.Jogador.Forca = forca;
            int antes = Alvo(0).Monstro.VidaAtual;
            GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, critico);
            return antes - Alvo(0).Monstro.VidaAtual;
        }
        int forte = 0, fraco = 0;
        bool certos = true;
        for (int i = 0; i < 100 && fraco >= forte; i++) // o dano é sorteado: repete até o normal passar do crítico
        {
            forte = VidaPerdida(false, 120);
            certos &= Viu("corte");
            fraco = VidaPerdida(true, 5);
            certos &= Viu("corte_critico");
        }
        Confere(certos && fraco < forte, $"um golpe normal de {forte} é um corte; um crítico de {fraco}, um crítico");

        // Cada corte de uma sequência diz o seu; a flecha continua como era
        await ComHabilidade(Mundo.HABILIDADE_ID_SEQUENCIA_DE_CORTES, Rato);
        Alvo(0).ProcessMode = ProcessModeEnum.Disabled;
        Dispoe(new Vector2(28, 0));
        int nasceram = 0;
        void Conta(Node no) => nasceram += no is EfeitoVisual ? 1 : 0;
        _areaAtiva.ChildEnteredTree += Conta;
        int cortes = _partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_SEQUENCIA_DE_CORTES), _partida.ArmaSelecionada).Cortes;
        await UsaAteOFim();
        Confere(nasceram == cortes, $"a Sequência mostra os seus {cortes} cortes");
        await ComArco(Mundo.ITEM_ID_ARCO_CURTO, Rato);
        LimpaEfeitos();
        _areaAtiva.ChildEnteredTree += Conta;
        nasceram = 0;
        Alvo(0).Position = _areaAtiva.Jogador.Position + new Vector2(60, 0);
        int lascas = 0;
        _areaAtiva.ChildEnteredTree += no => lascas += no is CpuParticles2D ? 1 : 0;
        PoeEmVoo(_partida.SoltarFlecha(), Vector2.Right, 0f);
        Confere(await Ate(() => Alvo(0).Monstro.VidaAtual < 100000, 60) && lascas > 0 && nasceram == 0, "a flecha bate como sempre, com as lascas");

        // Aparar não é bloquear, mas o troco é um golpe
        await ComHabilidade(Mundo.HABILIDADE_ID_REVIDE, Rato);
        Alvo(0).ProcessMode = ProcessModeEnum.Disabled;
        Dispoe(new Vector2(30, 0));
        Aciona("habilidade_1");
        await Quadros(2);
        LimpaEfeitos();
        AoInimigoAtacou(Alvo(0));
        Confere(Feriu(0) && Vistos() is ["corte"] or ["corte_critico"], "o troco do Revide mostra o golpe, e nenhum bloqueio");
        await Ate(() => _uso == null, 120);
        SoltaTudo();
    }

    private async Task TestaImpactosEmGrupo()
    {
        var eu = await ComTudoNoCampo(Enumerable.Repeat(Rato, 8).ToArray());
        Dispoe(new Vector2(26, 0), new Vector2(28, 14), new Vector2(28, -14), new Vector2(34, 6), new Vector2(-30, 0), new Vector2(0, 40), new Vector2(0, -40), new Vector2(60, 0));
        int Feridos() => _areaAtiva.Inimigos.Count(i => i.Monstro.VidaAtual < 100000);
        void Cura()
        {
            foreach (var i in _areaAtiva.Inimigos)
                i.Monstro.VidaAtual = 100000;
        }
        GolpeiaCom(Mundo.ITEM_ID_MARTELO_DAS_HORAS, false);
        Confere(Feridos() > 1 && Viu("martelo"), $"o martelo fere {Feridos()} e bate no chão uma vez só");
        Cura();
        GolpeiaCom(Mundo.ITEM_ID_MARTELO_DAS_HORAS, true);
        Confere(Vistos().Count(n => n == "martelo") == 1 && Vistos().Count(n => n == "corte_critico") == Feridos(), "num golpe todo crítico também, com o sinal em cada um que o levou");
        Cura();
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, false);
        Confere(Feridos() == 2 && Viu("corte", "corte"), "a espada corta dois, um corte em cada");

        // A Badalada: uma folha só, do tamanho mais próximo, e o anel no alcance de verdade
        foreach (int forca in new[] { Jogador.AtributoInicial, 40 })
        {
            Cura();
            _partida.Jogador.Forca = forca;
            _partida.PassaTempo(100);
            _partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_MARTELO_DAS_HORAS));
            var arma = _partida.ArmaSelecionada;
            float alcance = Pixels(_partida.Jogador.Com(Hab(Mundo.HABILIDADE_ID_BADALADA), arma).Alcance);
            int bonus = arma.BonusCritico;
            arma.BonusCritico = -1000;
            _partida.PassaTempo(100);
            _recargaGolpe = 0;
            LimpaEfeitos();
            await Quadros(2);
            var nomes = new List<string>();
            var aneis = new List<float>();
            void Ve(Node no)
            {
                if (no is EfeitoVisual e)
                    nomes.Add(e.Nome);
                else if (no is Line2D { Closed: true } anel)
                    aneis.Add(anel.Points[0].Length());
            }
            _areaAtiva.ChildEnteredTree += Ve;
            bool usou = await UsaAteOFim();
            _areaAtiva.ChildEnteredTree -= Ve;
            arma.BonusCritico = bonus;
            Confere(usou && Feridos() == 8 && nomes.SequenceEqual(new[] { alcance < 98f ? "martelo_area" : "martelo_area_maior" }) && aneis.Any(a => Mathf.Abs(a - alcance) < 0.5f),
                $"a Badalada de {alcance:0} px fere oito com um efeito só, e o anel mostra até onde vai");
        }
        _partida.Jogador.Forca = Jogador.AtributoInicial;

        // Nada do que enfeita passa por cima de um aviso
        Confere(Aprovados.All(n =>
        {
            var efeito = EfeitoVisual.Toca(_areaAtiva, n, eu.Position, Vector2.Right);
            bool sob = efeito.GetChildren().OfType<Sprite2D>().All(s => s.ZIndex is < -1 or (> 0 and < 7));
            efeito.QueueFree();
            return sob;
        }), "o chão fica sob os avisos de perigo; o resto, sob projéteis, alertas e números");
        await Quadros(2);
    }

    // Um recurso que ninguém segura morre na coleta, e pedi-lo de novo nesse instante derruba o Godot (Recursos.cs)
    private void TestaRecursos()
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static WeakReference Pede() => new(Recursos.Carrega<Texture2D>("res://assets/arte/passe.png"));
        var folha = Pede();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Confere(folha.Target is Texture2D viva && ReferenceEquals(viva, Recursos.Carrega<Texture2D>("res://assets/arte/passe.png")), "uma folha que ninguém usa atravessa a coleta de lixo, e é a mesma ao ser pedida de novo");

        NovaAventura();
        var origem = _partida.Jogador.LocalAtual;
        int coletas = GC.CollectionCount(0);
        MoverPara(origem.LocalParaNorte ?? origem.LocalParaLeste ?? origem.LocalParaSul ?? origem.LocalParaOeste);
        Confere(_partida.Jogador.LocalAtual != origem && GC.CollectionCount(0) > coletas, "ao trocar de área, o lixo se recolhe");

        string raiz = ProjectSettings.GlobalizePath("res://");
        if (!System.IO.File.Exists(raiz + "Jogo.cs"))
            return; // no jogo exportado não há código para ler
        var soltos = System.IO.Directory.GetFiles(raiz, "*.cs", System.IO.SearchOption.AllDirectories)
            .Where(c => !c.EndsWith("Teste.cs") && !c.EndsWith("Recursos.cs") && !c.Contains(".godot") ).Sum(c => System.IO.File.ReadAllText(c).Split("GD.Load<").Length - 1);
        Confere(soltos == 0, $"só Recursos carrega o que é do jogo ({soltos} fora dele)");
    }

    private async Task TestaBloqueiosVisiveis()
    {
        var eu = await ComEscudo(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Rato);
        var rato = Alvo(0);
        rato.Position = eu.Position + new Vector2(40, 0);
        eu.Encara(Vector2.Right);
        Input.ActionPress("bloquear");
        await Quadros(3);
        string[] Defende(Vector2 lado, Natureza natureza, double folego = Partida.FolegoMaximo)
        {
            LimpaEfeitos();
            rato.Position = eu.Position + lado * 40f;
            rato.Monstro.Natureza = natureza;
            _partida.Folego = folego;
            AoInimigoAtacou(rato);
            rato.Monstro.Natureza = Natureza.Fisico;
            return Vistos();
        }
        var fisico = Defende(Vector2.Right, Natureza.Fisico);
        Confere(fisico is ["bloqueio"] && EfeitosVivos()[0].Position == eu.Position.Round() && !EfeitosVivos()[0].GetChildren().OfType<Sprite2D>().First().FlipH, "um golpe segurado mostra o bloqueio, do lado de onde veio");
        Confere(Defende(Vector2.Right, Natureza.Magico) is ["bloqueio"], "também o mágico");
        Confere(Defende(Vector2.Left, Natureza.Fisico).Length == 0, "pelas costas, nenhum bloqueio");
        Confere(Defende(Vector2.Right, Natureza.Fisico, 0.1) is ["bloqueio"] && _partida.Ruptura > 0, "a guarda que se rompe ainda segurou uma parte");
        Confere(Defende(Vector2.Right, Natureza.Fisico).Length == 0, "rompida, nada");
        _partida.PassaTempo(10);
        Input.ActionRelease("bloquear");
        await Quadros(3);
        Confere(Defende(Vector2.Right, Natureza.Fisico).Length == 0, "de escudo baixo, nada");
        SoltaEscudo();
    }

    private async Task TestaCuraVisivel()
    {
        var eu = await NoCampo();
        var jogador = _partida.Jogador;
        foreach (var pocao in Mundo.Itens.OfType<PocaoCura>())
        {
            jogador.AdicioneItemAoInventario(pocao);
            jogador.AdicioneItemAoInventario(pocao);
            _partida.PassaTempo(100);
            LimpaEfeitos();
            jogador.VidaAtual = 1;
            Consome(pocao);
            bool viu = Viu("cura") && eu.GetChildren().OfType<EfeitoVisual>().Count() == 1;
            Consome(pocao); // cedo demais
            bool uma = Viu("cura");
            await Ate(() => EfeitosVivos().Length == 0, 90);
            _partida.PassaTempo(100);
            jogador.VidaAtual = jogador.VidaMaximaEfetiva;
            Consome(pocao); // já inteiro
            Confere(viu && uma && EfeitosVivos().Length == 0, $"{pocao.Nome}: a cura acompanha quem bebeu, e só quando curou");
        }
    }

    // Pausa, clarões e tremor, mudança de área, carregar e morrer
    private async Task TestaFimDosEfeitos()
    {
        var eu = await ComTudoNoCampo(Rato);
        Dispoe(new Vector2(28, 0));
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, false);
        await Quadros(4);
        GetTree().Paused = true;
        int quadro = EfeitosVivos().Single().Quadro;
        await Quadros(60);
        Confere(EfeitosVivos().Single().Quadro == quadro, "a pausa congela o efeito de um golpe");
        GetTree().Paused = false;
        Confere(await Ate(() => EfeitosVivos().Length == 0, 60), "e ele acaba depois dela");

        float Luz() => EfeitosVivos().Single().GetChildren().OfType<Sprite2D>().Last().SelfModulate.A;
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, true);
        float cheia = Luz();
        Preferencias.MenosClaroes = true;
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, true);
        Confere(Luz() < cheia * 0.5f, "clarões reduzidos valem para o crítico");
        Preferencias.MenosClaroes = false;
        async Task<float> Treme(float forca)
        {
            float antes = Preferencias.Tremor, maior = 0;
            Preferencias.Tremor = forca;
            GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, true);
            for (int i = 0; i < 12; i++)
            {
                await Quadros(1);
                maior = Mathf.Max(maior, GetViewport().GetCamera2D().Offset.Length());
            }
            Preferencias.Tremor = antes;
            return maior;
        }
        Confere(await Treme(1f) > 0.5f && await Treme(0f) == 0f, "o tremor do crítico obedece à preferência");

        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, false);
        var vivo = EfeitosVivos().Single();
        eu.AddChild(Efeito("cura", Vector2.Zero));
        _areaAtiva.LimpaProjeteis(); // o que carregar faz no mesmo Local
        Confere(EfeitosVivos().Length == 0, "carregar no mesmo Local não deixa efeitos da luta de antes");
        await Quadros(2);
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, false);
        vivo = EfeitosVivos().Single();
        _partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        AtualizaInterface();
        Confere(await Ate(() => !IsInstanceValid(vivo), 90) && EfeitosVivos().Length == 0, "mudar de área os leva junto");

        // Cair no mesmo instante em que se golpeia
        await ComTudoNoCampo(Rato);
        Dispoe(new Vector2(28, 0));
        GolpeiaCom(Mundo.ITEM_ID_ESPADA_ENFERRUJADA, true);
        vivo = EfeitosVivos().Single();
        _partida.Jogador.VidaAtual = 1;
        Alvo(0).Monstro.DanoMinimo = Alvo(0).Monstro.DanoMaximo = 1000;
        AoInimigoAtacou(Alvo(0));
        Confere(_partida.UltimaMorte != null && await Ate(() => !IsInstanceValid(vivo) && !_emTransicao, 900) && EfeitosVivos().Length == 0, "cair no meio de um efeito não deixa nada no refúgio");
        SoltaTudo();
    }

    private void TestaFolhas()
    {
        var folhas = EfeitoVisual.Folhas;
        Confere(folhas.Count >= 10 && folhas.Values.All(f => f.Quadros > 0 && f.Fps > 0 && f.Duracao <= 2 && f.Energia.Length == f.Quadros && f.Origem is "pixelfx" or "adaptado"), $"o índice descreve as {folhas.Count} folhas, cada uma com origem");
        // Cada quadro de cada rumo cabe na imagem que existe
        Confere(folhas.All(f => f.Value.Camadas.Count > 0 && f.Value.Camadas.All(c =>
        {
            var folha = Recursos.Carrega<Texture2D>($"{f.Value.Pasta}{f.Key}_{c.Key}.png");
            int linhas = Mathf.CeilToInt(f.Value.Quadros / (float)c.Value.Colunas);
            return folha != null && c.Value.Rumos.Length == (f.Value.Direcional ? 9 : 1)
                && c.Value.Rumos.All(r => r.W * c.Value.Colunas <= folha.GetWidth() && r.Topo + r.H * linhas <= folha.GetHeight());
        })), "todas as imagens existem e contêm todos os quadros");

        Confere(EfeitoVisual.RumoDaFolha(Vector2.Right) == (4, false) && EfeitoVisual.RumoDaFolha(Vector2.Left) == (4, true)
            && EfeitoVisual.RumoDaFolha(Vector2.Up) == (0, false) && EfeitoVisual.RumoDaFolha(Vector2.Down) == (8, false)
            && EfeitoVisual.RumoDaFolha(new Vector2(-1, 1)) == (6, true) && EfeitoVisual.RumoDaFolha(new Vector2(1, -1)) == (2, false), "cada rumo acha a sua linha, e a esquerda é o espelho");

        string exporta = FileAccess.GetFileAsString("res://export_presets.cfg");
        Confere(exporta.Contains("Experimentos/*") && (string)ProjectSettings.GetSetting("application/run/main_scene") == "res://Jogo.tscn", "o laboratório e as folhas experimentais ficam fora do jogo exportado");
    }

    private async Task TestaUmEfeito()
    {
        await NoCampo();
        var onde = _areaAtiva.Jogador.Position;
        var efeito = EfeitoVisual.Toca(_areaAtiva, "fogo_explosao", onde);
        var camadas = efeito.GetChildren().OfType<Sprite2D>().ToArray();
        Confere(efeito.Quadro == 0 && camadas.Length == 3 && camadas[0].ZIndex < -1 && camadas.All(c => c.ZIndex < 7), "nasce no primeiro quadro, sob os avisos do chão, os projéteis e os números");
        await Quadros(12);
        int quadro = efeito.Quadro;
        Confere(quadro > 0, "os quadros correm");
        GetTree().Paused = true;
        await Quadros(90);
        Confere(IsInstanceValid(efeito) && efeito.Quadro == quadro, "a pausa o congela");
        GetTree().Paused = false;
        Confere(await Ate(() => !IsInstanceValid(efeito), 90) && EfeitosVivos().Length == 0, "acabado, some sozinho");

        var laco = EfeitoVisual.Toca(_areaAtiva, "arcano_circulo", onde, dura: 0.5);
        var semFim = EfeitoVisual.Toca(_areaAtiva, "arcano_circulo", onde);
        await Quadros(120);
        Confere(!IsInstanceValid(laco) && IsInstanceValid(semFim), "um laço dura o que se pediu, ou até ser liberado");

        float Luz(EfeitoVisual e) => e.GetChildren().OfType<Sprite2D>().Last().SelfModulate.A;
        float normal = Luz(semFim);
        Preferencias.MenosClaroes = true;
        var fraco = EfeitoVisual.Toca(_areaAtiva, "arcano_circulo", onde, ilumina: true);
        Confere(Luz(fraco) < normal * 0.5f && !fraco.GetChildren().OfType<PointLight2D>().Any(), "clarões reduzidos: menos luz, e nenhuma no cenário");
        Preferencias.MenosClaroes = false;

        var campo = _areaAtiva;
        _partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        AtualizaInterface();
        Confere(await Ate(() => !IsInstanceValid(semFim) && !IsInstanceValid(fraco), 60) && _areaAtiva != campo, "trocar de área os leva junto");
    }

    private async Task TestaMuitosEfeitos()
    {
        await NoCampo();
        int antes = _areaAtiva.GetChildCount();
        var nomes = EfeitoVisual.Folhas.Keys.ToArray();
        for (int i = 0; i < 100; i++)
            EfeitoVisual.Toca(_areaAtiva, nomes[i % nomes.Length], new Vector2(200 + i, 200), Vector2.FromAngle(i), ilumina: true, dura: 1);
        await Quadros(2);
        Confere(EfeitosVivos().Length == 100 && EfeitoVisual.Luzes is > 0 and <= 8, "cem ao mesmo tempo, e só oito iluminam o cenário");
        Confere(await Ate(() => _areaAtiva.GetChildCount() == antes, 150) && EfeitoVisual.Luzes == 0, "em dois segundos não sobra nó nem luz");
    }

    // Nada do que se vê aqui muda uma luta
    private async Task TestaEfeitosSemRegra()
    {
        var eu = await NoCampo(Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        foreach (var i in _areaAtiva.Inimigos)
        {
            i.ProcessMode = ProcessModeEnum.Disabled;
            i.Monstro.VidaAtual = i.Monstro.VidaMaxima = 100000;
        }
        Alvo(0).Position = eu.Position + new Vector2(90, 0);
        Alvo(1).Position = eu.Position + new Vector2(-30, 0);
        int vida = _partida.Jogador.VidaAtual, chegou = 0;
        GeradorNumeroAleatorio.Semear(5);
        int sorteio = GeradorNumeroAleatorio.NumeroEntre(1, 1000000);
        GeradorNumeroAleatorio.Semear(5);
        var projetil = new ProjetilVisual("arcano_orbe", eu.Position, Vector2.Right, 300f) { Cria = (n, onde, rumo) => new EfeitoVisual(n, onde, rumo), AoChegar = _ => chegou++ };
        _areaAtiva.AddChild(projetil);
        var raio = new RaioEmCadeia(new[] { eu.Position, Alvo(0).Position, Alvo(1).Position });
        _areaAtiva.AddChild(raio);
        Confere(await Ate(() => !IsInstanceValid(projetil) && !IsInstanceValid(raio), 90) && chegou == 1, "a magia de mostra voa, encontra o inimigo uma vez e some");
        Confere(_partida.MonstrosAtuais.All(m => m.VidaAtual == 100000) && _partida.Jogador.VidaAtual == vida, "e não fere ninguém");
        Confere(GeradorNumeroAleatorio.NumeroEntre(1, 1000000) == sorteio, "nem gasta um sorteio do combate");

        // Os da campanha também não gastam sorteios
        GeradorNumeroAleatorio.Semear(5);
        foreach (var momento in Enum.GetValues<Momento>())
            Apresenta(momento, eu.Position, Vector2.Right, 80f);
        Confere(GeradorNumeroAleatorio.NumeroEntre(1, 1000000) == sorteio, "nem os do jogo");
        Confere(EfeitosVivos().All(e => e.Dados.Pasta == EfeitoVisual.Pasta), "e a campanha não toca nenhum experimental");
        GeradorNumeroAleatorio.Semear(null);
    }

    // A cena inteira, ao lado deste jogo: com arquivos só dela, sem deixar rastro
    private async Task TestaLaboratorio()
    {
        string preferencias = Preferencias.Caminho, usuario = ProjectSettings.GlobalizePath("user://");
        ProcessMode = ProcessModeEnum.Disabled;
        var lab = GD.Load<PackedScene>("res://Experimentos/LaboratorioVFX.tscn").Instantiate<LaboratorioVFX>();
        GetTree().Root.AddChild(lab);
        string dele = Preferencias.Caminho;
        Confere(dele != preferencias && !dele.StartsWith(usuario) && !lab._aventuras.Caminho(1).StartsWith(usuario) && lab._saveAntigo == null, "o laboratório usa save e preferências temporários");
        await Quadros(30);
        bool viu = lab._areaAtiva.GetChildren().OfType<ProjetilVisual>().Any() || lab._areaAtiva.GetChildren().OfType<EfeitoVisual>().Any();
        lab.Prepara("cura", 2, false, 1);
        lab.Toca();
        Confere(viu && lab._areaAtiva.GetChildren().OfType<EfeitoVisual>().Any(e => e.Nome == "cura"), "toca sozinho ao abrir, e o que se escolhe");

        // Na vitrine não há HUD, mas a pausa aparece; e voltar do combate não dispara os efeitos em rajada
        lab._UnhandledInput(new InputEventAction { Action = "ui_cancel", Pressed = true });
        Confere(GetTree().Paused && lab._menus.Count > 0 && lab._menus.Peek().IsVisibleInTree(), "a pausa se vê também na vitrine");
        lab._UnhandledInput(new InputEventAction { Action = "ui_cancel", Pressed = true });
        lab.Prepara("corte", 0, true, 0);
        lab._partida.MonstrosAtuais.Clear();
        await Quadros(80);
        lab.Prepara("corte", 0, false, 0);
        int tocados = 0;
        lab._areaAtiva.ChildEnteredTree += no => tocados += no is EfeitoVisual ? 1 : 0;
        await Quadros(120);
        Confere(tocados is > 0 and <= 3, $"voltar do combate não muda o ritmo da repetição ({tocados} em dois segundos)");

        // Uma pancada na mesma luta, com os efeitos novos: o Motor resolve, e o efeito novo aparece
        lab.Prepara("cura", 0, true, 0);
        var alvo = lab._areaAtiva.Inimigos[0];
        alvo.Position = lab._areaAtiva.Jogador.Position + new Vector2(30, 0);
        lab._partida.Jogador.VidaAtual /= 2;
        lab._UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });
        lab.AtacarInimigo();
        var nomes = lab.EfeitosVivos().Select(e => e.Nome).ToArray();
        Confere(nomes.Contains("cura") && nomes.Any(n => n.StartsWith("corte")) && alvo.Monstro.VidaAtual < alvo.Monstro.VidaMaxima, "na luta, o golpe e a poção mostram os efeitos do jogo");
        Preferencias.Tremor = Preferencias.Tremor > 0.5f ? 0.25f : 1f; // mudou: ao sair, grava
        lab.QueueFree();
        await Quadros(3);
        ProcessMode = ProcessModeEnum.Always;
        Confere(!System.IO.File.Exists(dele), "e não deixa preferências para trás");
        Preferencias.Caminho = preferencias;
        Preferencias.Carrega();
    }
}
