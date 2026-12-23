using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 21: do Alto da Vigia à janela e de volta ao Farol, com as teclas do
   jogador; os três balcões do Pátio; a campânula; a Estalagem; o mapa. O terreno das áreas
   é de TestaLugares; as regras, de Motor.Tests/CidadeTestes. Só em modo headless. */
public partial class Jogo
{
    private async Task<int> TestaCidade()
    {
        _falhasMenus = 0;
        _prefixo = "F21";
        await TestaCampanula();
        await TestaJornadaDaCidade();
        await TestaBalcoes();
        await TestaEstalagem();
        return _falhasMenus;
    }

    private Campanula2D[] Campanulas => _areaAtiva.GetChildren().OfType<Campanula2D>().Where(c => !c.Caiu).ToArray();

    // ---- O que cai ----

    private async Task TestaCampanula()
    {
        var jogador = await NoCampo(Mundo.MONSTRO_ID_APAGADOR);
        jogador.Position = new Vector2(200, 600);
        _areaAtiva.Inimigos[0].Position = new Vector2(380, 600);
        Confere(await Ate(() => Campanulas.Length == 1, 500), "o Apagador larga uma campânula");
        var onde = Campanulas[0].Position;
        Confere(onde.DistanceTo(jogador.Position) < 4f && !_areaAtiva.Projeteis.Any(), "sobre o jogador, e nada voa");
        int vida = _partida.Jogador.VidaAtual;
        jogador.Position += new Vector2(0, 80);
        await Ate(() => Campanulas.Length == 0, 90);
        await Quadros(2);
        Confere(_partida.Jogador.VidaAtual == vida, "quem sai do círculo não é ferido");
        await Ate(() => Campanulas.Length == 1, 500);
        await Ate(() => Campanulas.Length == 0, 90);
        await Quadros(2);
        Confere(_partida.Jogador.VidaAtual < vida, "quem fica, é");

        jogador = await NoCampo(Mundo.MONSTRO_ID_MESTRE_DA_RONDA);
        jogador.Position = new Vector2(200, 600);
        var mestre = _areaAtiva.Inimigos[0];
        _areaAtiva.Grupo.Percepcao = 340f;
        mestre.Position = new Vector2(440, 600); // de longe; de perto, é a pancada
        int mais = 0;
        await Ate(() => (mais = Math.Max(mais, Campanulas.Length)) >= 5, 900);
        Confere(mais == 5, $"o Mestre fecha cinco de uma vez, uma no meio e quatro em volta ({mais})");
        var em = Campanulas.Select(c => c.Position).ToList();
        Confere(em.Count > 0 && Enumerable.Range(0, 24).Any(i => em.All(c => c.DistanceTo(jogador.Position + Vector2.FromAngle(i * Mathf.Tau / 24) * 60f) > Campanula2D.Raio + 4f)), "e entre elas há por onde sair");
        SoltaTudo();
    }

    // ---- A jornada ----

    private async Task TestaJornadaDaCidade()
    {
        NovaAventura();
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(11);
        await Vai(Mundo.LOCAL_ID_ALTO_DA_VIGIA);
        await Sai(Mundo.LOCAL_ID_SOLEIRA);
        Confere(_areaAtiva is AreaAlto && _aviso.Texto.Contains("bruma"), "coberto o espelho, a trilha não leva a lugar nenhum");
        AlternaPainel(_painelMapa);
        Confere(!_painelMapa.TextoConteudo.Contains("Soleira"), "nem o mapa conta");
        FechaPainelAberto();

        // Como abre um save de quem terminou o Ato I
        jogador.Feitos.Add(Mundo.ACHADO_ID_CIDADE);
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        jogador = _partida.Jogador;
        await Le(Mundo.ACHADO_ID_DESCIDA);
        Confere(jogador.TemEstaQuest(Mundo.QuestPorID(Mundo.QUEST_ID_JANELA)), "depois, ela começa a busca da janela");
        await Sai(Mundo.LOCAL_ID_SOLEIRA);
        Confere(_areaAtiva is AreaSoleira { Musica: "soleira" } && _areaAtiva.GetChildren().OfType<Passante>().Count() >= 6, "e chega-se à Soleira, com gente na rua");

        await Sai(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Confere(_areaAtiva is AreaSoleira && _aviso.Texto.Contains("tapume"), "a rua está fechada");
        foreach (int id in new[] { Mundo.ACHADO_ID_BASTIANA, Mundo.ACHADO_ID_MURALHA, Mundo.ACHADO_ID_AMALIA, Mundo.ACHADO_ID_ABEL, Mundo.ACHADO_ID_BALTAZAR })
        {
            await Le(id);
            Confere(_painelAberto == _painelLeitura && jogador.Fez(id), $"lê-se {Mundo.AchadoPorID(id).Titulo}");
        }
        await Sai(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        Confere(_areaAtiva is AreaCandeias { Acesos: false } && _areaAtiva.Inimigos.Count > 0, "Baltazar abre o tapume, e a rua está às escuras");
        jogador.Feitos.Add(Mundo.FEITO_ID_MESTRE_DA_RONDA); // como quem limpou a rua
        _partida.MonstrosAtuais.Clear();
        AtualizaInterface();
        Confere(_areaAtiva is AreaCandeias { Acesos: true }, "sem o Mestre, os lampiões se acendem");
        await Le(Mundo.ACHADO_ID_OFICINA_DE_ABEL);
        await Sai(Mundo.LOCAL_ID_CASA_DA_JANELA);
        Confere(_areaAtiva is AreaJanela, "e a porta da casa alta se abre");
        await Le(Mundo.ACHADO_ID_LINA);
        Confere(jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_JANELA)) && jogador.TemEstaQuest(Mundo.QuestPorID(Mundo.QUEST_ID_CARTAS_AO_FAROL)), "Lina responde, e pede que se leve a carta");
        FechaPainelAberto();
        SalvarJogo();
        CarregarJogo();
        await Quadros(3);
        jogador = _partida.Jogador;
        Confere(_areaAtiva is AreaJanela && jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_CARTA_DE_LINA)), "salvar e carregar devolve ao quarto, com a carta");

        await Sai(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        await Sai(Mundo.LOCAL_ID_SOLEIRA);
        await Le(Mundo.ACHADO_ID_ABEL_ACENDE);
        Confere(jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_BROCHE_DA_SOLEIRA)), "Abel tem a lanterna");
        await Sai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        await Sai(Mundo.LOCAL_ID_FAROL);
        await Ate(() => _painelAberto == _painelLeitura, 400);
        Confere(_areaAtiva is AreaOficios && _painelAberto == _painelLeitura && jogador.Fez(Mundo.ACHADO_ID_COMPORTA_DA_CIDADE), "no cais, a grade se ergue dali mesmo");
        await Sai(Mundo.LOCAL_ID_FAROL);
        Confere(_areaAtiva is AreaFarol, "e o bote desce até o Farol");
        // Antes da carta, o que cada um já tinha a dizer a quem passou direto
        foreach (int id in new[] { Mundo.ACHADO_ID_ANSELMO_LE, Mundo.ACHADO_ID_QUITERIA_RESPONDE })
            for (int vez = 0; vez < 4 && !jogador.Fez(id); vez++)
                await Le(id);
        Confere(jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_CARTAS_AO_FAROL)), "Anselmo e Quitéria têm as suas notícias");
        await Sai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        Confere(_areaAtiva is AreaOficios, "e rio acima se volta");
        AlternaPainel(_painelMapa);
        await Quadros(2);
        Confere(_painelMapa.TextoConteudo.Contains("Pátio dos Ofícios [aqui]") && _painelMapa.TextoConteudo.Contains("A Soleira") && _painelMapa.TextoConteudo.Contains("Rua das Candeias"), "o mapa tem a Cidade que se andou");
        FechaPainelAberto();
    }

    // ---- Os balcões ----

    private async Task TestaBalcoes()
    {
        await Vai(Mundo.LOCAL_ID_PATIO_DOS_OFICIOS);
        _partida.Jogador.Ouro = 1000;
        var balcoes = _areaAtiva.Local.Lojas.Zip(new[] { Mundo.ACHADO_ID_BRITES, Mundo.ACHADO_ID_OLAVO, Mundo.ACHADO_ID_MIRELA });
        foreach (var (loja, conversa) in balcoes)
        {
            await Le(conversa);
            FechaPainelAberto();
            await Quadros(3);
            Confere(_areaAtiva.LojaPerto == loja, $"diante de {loja.Mercador}, é ali que se negocia");
            Tecla(Key.E);
            await Quadros(3);
            Confere(_painelAberto == _painelLoja && _painelLoja.Textos.Contains(loja.Mercador) && loja.Itens.All(i => _painelLoja.Textos.Contains(i.Nome)), $"E abre a loja de {loja.Mercador}, com o que é seu");
            int ouro = _partida.Jogador.Ouro;
            _painelLoja.FindChildren("*", "Button", true, false).OfType<Button>().First().EmitSignal(BaseButton.SignalName.Pressed);
            await Quadros(2);
            Confere(_partida.Jogador.Ouro == ouro - loja.Itens[0].Preco, "e a compra é a do item mostrado");
        }
        FechaPainelAberto();
        _areaAtiva.Jogador.Position = new Vector2(520, 560);
        await Quadros(3);
        Confere(_areaAtiva.LojaPerto == null && !PodeNegociar, "no meio do Pátio não há com quem negociar");
    }

    // ---- O refúgio ----

    private async Task TestaEstalagem()
    {
        await Vai(Mundo.LOCAL_ID_ESTALAGEM);
        _partida.Jogador.VidaAtual = 1;
        int ouro = _partida.Jogador.Ouro;
        _partida.Dormir();
        _partida.DefinirRefugio();
        AtualizaInterface();
        Confere(_partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva && _partida.Jogador.Ouro == ouro, "na Estalagem dorme-se de graça");
        _partida.Descansar();
        await Vai(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS);
        // Uma campânula no ar não sobrevive a carregar
        SalvarJogo();
        var ronda = _areaAtiva.Inimigos.First(i => i.Cobre);
        AoInimigoDisparou(ronda, Vector2.Zero);
        bool caia = Campanulas.Length == 1;
        CarregarJogo();
        await Quadros(3);
        int vida = _partida.Jogador.VidaAtual;
        bool limpa = Campanulas.Length == 0;
        await Quadros(70);
        Confere(caia && limpa && _partida.Jogador.VidaAtual == vida, "carregar com uma campânula no ar não fere quem voltou");
        AoInimigoDisparou(_areaAtiva.Inimigos.First(i => i.Cobre), Vector2.Zero);
        _partida.Jogador.VidaAtual = 1;
        AoInimigoAtacou(_areaAtiva.Inimigos[0]);
        await Ate(() => !_emTransicao && _areaAtiva is AreaEstalagem, 900);
        Confere(_areaAtiva is AreaEstalagem, "e quem cai na rua acorda nela");
        Confere(Campanulas.Length == 0 && _partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva, "sem nada caindo atrás");
    }
}
