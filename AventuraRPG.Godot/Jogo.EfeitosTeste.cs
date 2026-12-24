using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 22-B.0: os efeitos visuais experimentais e o laboratório. O que se cobra é
   que não deixem nada para trás e que não toquem em regra nenhuma; se são bonitos, só vendo.
   Só em modo headless. */
public partial class Jogo
{
    private EfeitoVisual[] EfeitosVivos() => _areaAtiva.GetChildren().OfType<EfeitoVisual>().Where(e => !e.IsQueuedForDeletion()).ToArray();

    private async Task<int> TestaEfeitos()
    {
        _falhasMenus = 0;
        _prefixo = "F22-B.0";
        LimpaAventuras();
        NovaAventura();
        TestaFolhas();
        await TestaUmEfeito();
        await TestaMuitosEfeitos();
        await TestaEfeitosSemRegra();
        await TestaLaboratorio();
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    private void TestaFolhas()
    {
        var folhas = EfeitoVisual.Folhas;
        Confere(folhas.Count >= 10 && folhas.Values.All(f => f.Quadros > 0 && f.Fps > 0 && f.Duracao <= 2 && f.Energia.Length == f.Quadros && f.Origem is "pixelfx" or "adaptado"), $"o índice descreve as {folhas.Count} folhas, cada uma com origem");
        // Cada quadro de cada rumo cabe na imagem que existe
        Confere(folhas.All(f => f.Value.Camadas.Count > 0 && f.Value.Camadas.All(c =>
        {
            var folha = GD.Load<Texture2D>($"{EfeitoVisual.Pasta}{f.Key}_{c.Key}.png");
            int linhas = Mathf.CeilToInt(f.Value.Quadros / (float)c.Value.Colunas);
            return folha != null && c.Value.Rumos.Length == (f.Value.Direcional ? 9 : 1)
                && c.Value.Rumos.All(r => r.W * c.Value.Colunas <= folha.GetWidth() && r.Topo + r.H * linhas <= folha.GetHeight());
        })), "todas as imagens existem e contêm todos os quadros");

        Confere(EfeitoVisual.RumoDaFolha(Vector2.Right) == (4, false) && EfeitoVisual.RumoDaFolha(Vector2.Left) == (4, true)
            && EfeitoVisual.RumoDaFolha(Vector2.Up) == (0, false) && EfeitoVisual.RumoDaFolha(Vector2.Down) == (8, false)
            && EfeitoVisual.RumoDaFolha(new Vector2(-1, 1)) == (6, true) && EfeitoVisual.RumoDaFolha(new Vector2(1, -1)) == (2, false), "cada rumo acha a sua linha, e a esquerda é o espelho");

        string exporta = FileAccess.GetFileAsString("res://export_presets.cfg");
        Confere(exporta.Contains("Experimentos/*") && (string)ProjectSettings.GetSetting("application/run/main_scene") == "res://Jogo.tscn", "o laboratório e as folhas ficam fora do jogo exportado");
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

        // O jogo de sempre continua com os efeitos de sempre
        Confere(Enum.GetValues<Momento>().All(m => !ApresentaOutro(m, eu.Position, Vector2.Right, 10f)), "no jogo, ninguém troca os efeitos");
        _recargaGolpe = 0;
        AtacarInimigo();
        Confere(Alvo(1).Monstro.VidaAtual < 100000 && EfeitosVivos().Length == 0, "um golpe da campanha não toca nenhum candidato");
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

        // Uma pancada na mesma luta, com os candidatos: o Motor resolve, e o efeito novo aparece
        lab.Prepara("cura", 0, true, 0);
        var alvo = lab._areaAtiva.Inimigos[0];
        alvo.Position = lab._areaAtiva.Jogador.Position + new Vector2(30, 0);
        lab._partida.Jogador.VidaAtual /= 2;
        lab._UnhandledInput(new InputEventAction { Action = "usar_pocao", Pressed = true });
        lab.AtacarInimigo();
        var nomes = lab._areaAtiva.GetChildren().OfType<EfeitoVisual>().Select(e => e.Nome).ToArray();
        Confere(nomes.Contains("cura") && nomes.Any(n => n.StartsWith("corte")) && alvo.Monstro.VidaAtual < alvo.Monstro.VidaMaxima, "na luta, o golpe e a poção mostram os candidatos");
        Preferencias.Tremor = Preferencias.Tremor > 0.5f ? 0.25f : 1f; // mudou: ao sair, grava
        lab.QueueFree();
        await Quadros(3);
        ProcessMode = ProcessModeEnum.Always;
        Confere(!System.IO.File.Exists(dele), "e não deixa preferências para trás");
        Preferencias.Caminho = preferencias;
        Preferencias.Carrega();
    }
}
