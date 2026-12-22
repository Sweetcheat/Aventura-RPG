using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 18-B: os espaços de aventura e a migração nos menus, a queda,
   o refúgio e a cama. As regras em si estão em Motor.Tests. Só em modo headless,
   com uma pasta temporária (ver _Ready). */
public partial class Jogo
{
    private async Task<int> TestaAventuras()
    {
        _falhasMenus = 0;
        _prefixo = "F18-B";
        await TestaMigracaoNoTitulo();
        await TestaEspacos();
        await TestaQueda();
        await TestaCama();
        return _falhasMenus;
    }

    private void LimpaAventuras()
    {
        MostraTitulo();
        if (Directory.Exists(_pastaDeTeste))
            Directory.Delete(_pastaDeTeste, true);
        ReleSaveNoTitulo();
    }

    private async Task TestaMigracaoNoTitulo()
    {
        LimpaAventuras();
        string antigo = _pastaDeTeste + "_antigo.json";
        var partida = new Partida();
        partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        partida.Jogador.Ouro = 64;
        partida.Salvar(antigo);
        string original = File.ReadAllText(antigo);
        _saveAntigo = antigo;
        TrazSaveAntigo();
        MostraTitulo();
        Confere(_titulo.PodeContinuar && _titulo.Resumo.Contains("Aventura 1") && _titulo.Resumo.Contains("64 de ouro") && _aviso.Texto.Contains("aventura 1"), "o save único de antes vira a aventura 1, e o título avisa");
        TrazSaveAntigo();
        AbreSalvas(PainelAventuras.Uso.Abrir);
        Confere(_aventuras.Todas().Count(e => !e.Vazio) == 1 && File.ReadAllText(antigo) == original, "uma vez só, e o original fica intacto");
        Tecla(Key.Escape);
        // Sem espaço, ele espera; excluir uma aventura o traz na hora
        partida.Jogador.Ouro = 65;
        for (int n = 1; n <= Aventuras.Total; n++)
            partida.Salvar(_aventuras.Caminho(n));
        partida.Jogador.Ouro = 66;
        partida.Salvar(antigo);
        _aventuras.MarcaUso(2);
        AbreSalvas(PainelAventuras.Uso.Abrir);
        Confere(_aviso.Texto.Contains("Libere um espaço"), "sem espaço livre, o save anterior espera e o jogo avisa");
        Tecla(Key.Delete);
        Escolhe("Excluir");
        Confere(_aventuras.Examinar(2).Estado?.Ouro == 66 && _salvas.Textos.Contains("66 de ouro"), "liberado um espaço, ele entra na hora");
        Tecla(Key.Escape);
        _saveAntigo = null;
        File.Delete(antigo);
        await Quadros(1);
    }

    private async Task TestaEspacos()
    {
        LimpaAventuras();
        // Duas aventuras começadas e salvas pelos menus
        Escolhe("Nova aventura");
        CriaPersonagem("Teste");
        await EsperaTransicao();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        _partida.Jogador.Ouro = 11;
        Confere(!_aventuras.Todas().Any(e => !e.Vazio), "começar uma aventura não grava nada");
        Tecla(Key.F9);
        Confere(_aviso.Texto.Contains("ainda não foi salva") && _partida.Jogador.Ouro == 11 && !_emTransicao, "F9 antes do primeiro salvamento só explica");
        Tecla(Key.F5);
        PedeTitulo();
        await EsperaTransicao();
        Escolhe("Nova aventura");
        CriaPersonagem("Teste");
        await EsperaTransicao();
        _partida.Jogador.Ouro = 22;
        Tecla(Key.F5);
        Confere(_espaco == 2 && _aventuras.Examinar(1).Estado.Ouro == 11 && _aventuras.Examinar(2).Estado.Ouro == 22, "cada aventura salva no próprio espaço");

        // Trocar pela pausa
        string umAntes = _aventuras.Conteudo(1), doisAntes = _aventuras.Conteudo(2);
        _partida.Jogador.Ouro = 23;
        Tecla(Key.Escape);
        Escolhe("Carregar jogo");
        await Quadros(2); // os cartões tomam o lugar deles
        Tecla(Key.Left);
        Tecla(Key.Enter);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("Abrir a aventura 1") && _confirma.Textos.Contains("será perdido"), "abrir outra aventura com progresso não salvo pergunta");
        Escolhe("Abrir");
        await EsperaTransicao();
        Confere(_espaco == 1 && _partida.Jogador.Ouro == 11 && _areaAtiva is AreaPraca && !NaoSalvo && _aventuras.Conteudo(1) == umAntes && _aventuras.Conteudo(2) == doisAntes, "a troca traz a outra inteira, e não grava nenhuma");
        _partida.Jogador.Ouro = 12;
        Tecla(Key.F5);
        _partida.Jogador.Ouro = 99;
        Tecla(Key.F9);
        Escolhe("Carregar");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 12 && _aventuras.Conteudo(2) == doisAntes, "depois da troca, F5 e F9 são da aventura ativa");

        // O título continua a última usada, mesmo que outra tenha sido salva depois
        PedeTitulo();
        await EsperaTransicao();
        Confere(_titulo.Resumo.StartsWith("Aventura 1"), "o título oferece a última usada");
        File.WriteAllText(_aventuras.Caminho(1), "{ quebrado");
        ReleSaveNoTitulo();
        Confere(_titulo.PodeContinuar && _titulo.Resumo.Contains("Aventura 1: o arquivo está corrompido") && _titulo.Resumo.Contains("Aventura 2"), "se ela estragar, o título conta e oferece a outra");
        Escolhe("Continuar");
        await EsperaTransicao();
        Confere(_partida?.Jogador.Ouro == 22 && _espaco == 2, "e Continuar a abre");
        PedeTitulo();
        await EsperaTransicao();

        // Excluir
        Escolhe("Aventuras salvas");
        Confere(NoAlto(_salvas) && _salvas.Textos.Contains("corrompido") && _salvas.Textos.Contains("22 de ouro") && _salvas.Textos.Contains("Vazio"), "a lista distingue válidas, corrompidas e vazias");
        Tecla(Key.Delete);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("Excluir a aventura 2"), "Del pede confirmação para a que está em foco");
        Tecla(Key.Escape);
        Confere(NoAlto(_salvas) && _aventuras.Conteudo(2) == doisAntes, "e desistir não exclui");
        Tecla(Key.Delete);
        Escolhe("Excluir");
        Confere(NoAlto(_salvas) && _aventuras.Examinar(2).Vazio && !_aventuras.Examinar(1).Vazio, "confirmada, exclui só aquela");
        Tecla(Key.Escape);
        Confere(!_titulo.PodeContinuar, "sem aventura que abra, não há o que continuar");

        // Tudo ocupado: a nova precisa de um lugar
        var cheia = new Partida();
        cheia.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        for (int n = 1; n <= Aventuras.Total; n++)
        {
            cheia.Jogador.Ouro = 100 + n;
            cheia.Salvar(_aventuras.Caminho(n));
        }
        _aventuras.MarcaUso(3);
        Escolhe("Nova aventura");
        Confere(NoAlto(_salvas) && _salvas.UsoAtual == PainelAventuras.Uso.Substituir, "sem espaço vazio, pergunta qual substituir");
        Tecla(Key.Enter);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("103 de ouro"), "e confirma antes");
        Escolhe("Substituir");
        CriaPersonagem("Outra");
        await EsperaTransicao();
        Confere(_espaco == 3 && _partida.Jogador.Ouro == 0 && _aventuras.Examinar(3).Estado.Ouro == 103, "a antiga fica até a nova ser salva");
        Tecla(Key.F9);
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 0 && _menus.Count == 0, "F9 não carrega a antiga por engano");
        Tecla(Key.F5);
        Confere(_menus.Count == 0 && _aventuras.Examinar(3).Estado.Ouro == 0 && File.Exists(_aventuras.Caminho(3) + ".excluida")
            && _aventuras.Todas().Where(e => e.Numero != 3).All(e => e.Estado.Ouro == 100 + e.Numero), "salvar substitui só ela, e guarda uma cópia");
        LimpaAventuras();
    }

    private async Task TestaQueda()
    {
        NovaAventura();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(3);
        var jogador = _partida.Jogador;
        void Mata(int ouro)
        {
            jogador.VidaAtual = 1;
            jogador.Ouro = ouro;
            AtingeJogador(Vector2.Zero, () => _partida.AtaqueDoMonstro(_partida.MonstrosAtuais[0]));
        }
        // Com um painel aberto e uma nova queda pedida no meio
        AlternaPainel(_painelInventario);
        Mata(100);
        var cena = _areaAtiva;
        Confere(_emTransicao && GetTree().Paused && _telaMorte.Visible && _painelAberto == null && !_camadaInterface.Visible && cena is AreaPraca, "a queda para o jogo e fecha os painéis, ainda na cena da luta");
        var onde = cena.Jogador.Position;
        Input.ActionPress("mover_direita");
        Input.ActionPress("atacar");
        foreach (var tecla in new[] { Key.R, Key.F, Key.I, Key.F5, Key.F9, Key.E, Key.Escape })
            Tecla(tecla);
        AtingeJogador(Vector2.Zero, () => _partida.AtaqueDoMonstro(Mundo.MonstroPorID(Mundo.MONSTRO_ID_RATO)));
        await Quadros(20);
        SoltaTudo();
        Confere(jogador.Ouro == 75 && cena.Jogador.Position == onde && _menus.Count == 0 && _painelAberto == null && !_aventuras.Todas().Any(e => !e.Vazio), "caindo, nada se move, nenhuma tecla vale e a penalidade é uma só");
        Confere(_telaMorte.Texto.Contains("Rato") && _telaMorte.Texto.Contains("25 de ouro") && _telaMorte.Texto.Contains("Você acorda em: Casa"), "a tela diz quem, quanto custou e onde se acorda");
        _Notification((int)NotificationWMCloseRequest);
        await EsperaTransicao();
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("não salvo"), "fechar a janela durante a queda pergunta assim que a tela volta");
        Tecla(Key.Escape);
        await Quadros(2);
        Confere(_areaAtiva is AreaCasa && !EmPausa && !_telaMorte.Visible && _camadaInterface.Visible && _hud.TextoVida == "50/50" && _areaAtiva.Jogador.Position.DistanceTo(new Vector2(50, 40)) < 4f, "acorda em Casa, junto à cama, e o jogo corre");

        // Com o Pouso como refúgio
        jogador.Feitos.Add(Mundo.FEITO_ID_ARANHA);
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        _partida.DefinirRefugio();
        await Vai(Mundo.LOCAL_ID_ESTRADA_VELHA);
        _partida.MonstrosAtuais.RemoveAll(m => m.Encontro == "carcaça");
        // Nilo já foi achado: acordar junto à avó conclui a quest dela
        jogador.Feitos.Add(Mundo.ACHADO_ID_NILO);
        int levelAntes = jogador.Level;
        Mata(0);
        Confere(_telaMorte.Texto.Contains("não perdeu nada") && _telaMorte.Texto.Contains("Pouso da Légua") && _telaMorte.Texto.Contains("voltaram"), "sem ouro, no Pouso, e os caminhos se repovoaram");
        for (int i = 0; i < 200 && _areaAtiva is not AreaPouso; i++)
            await Quadros(1);
        int espera = 0;
        for (; _emTransicao && espera < 400; espera++)
        {
            if (espera == 40)
                Tecla(Key.E);
            await Quadros(1);
        }
        Confere(_areaAtiva is AreaPouso && _areaAtiva.Jogador.Position.DistanceTo(new Vector2(440, 242)) < 4f && !_areaAtiva.Projeteis.Any() && _painelAberto == null && espera < 90, $"acorda no Pouso, e uma tecla apressa a leitura ({espera} quadros)");
        Confere(jogador.Level > levelAntes && jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_QUEM_FICOU_NO_BREJO))
            && _areaAtiva.GetChildren().OfType<Label>().Any(l => l.Text == $"Nível {jogador.Level}!"), "a quest concluída ao acordar é apresentada");
        Confere(GetChildren().OfType<AreaLocal>().Count(a => a.ProcessMode != ProcessModeEnum.Disabled) == 1, "só uma área continua viva");
    }

    private async Task TestaCama()
    {
        // O Pouso, onde a queda deixou o jogador, à porta de Dalva
        await Vai(Mundo.LOCAL_ID_POUSO_DA_LEGUA, new Vector2(440, 250));
        Confere(_dica.Texto.Contains("Hospedar-se"), "a hospedagem do Pouso está à vista");
        await Vai(Mundo.LOCAL_ID_CASA, new Vector2(60, 44));
        var jogador = _partida.Jogador;
        Confere(_partida.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA && _dica.Texto.Contains("cama"), "chegar em Casa não muda o refúgio");
        Tecla(Key.E);
        Confere(_painelAberto == _painelAbrigo && EmPausa && _painelAbrigo.Textos.Contains("Hoje, seria em: Pouso da Légua") && _painelAbrigo.Textos.Contains("+25% de experiência"), "a cama mostra o que cada escolha faz");
        string antes = Salvamento.ParaTexto(_partida);
        Escolhe("Salvar jogo");
        Confere(Salvamento.ParaTexto(_partida) == antes && _aventuras.Examinar(_espaco).Abre && _painelAberto == _painelAbrigo, "salvar só salva");
        Escolhe("Fazer daqui o meu refúgio");
        Confere(_partida.Refugio.ID == Mundo.LOCAL_ID_CASA && jogador.Descanso == 0 && _painelAbrigo.Textos.Contains("Este é o seu refúgio") && _aviso.Texto.Contains("Casa"), "definir o refúgio só o define, e avisa");
        Escolhe("Dormir");
        await EsperaTransicao();
        await Quadros(2);
        Confere(jogador.Descanso == jogador.DescansoCheio && !EmPausa && _hud.TextoExperiencia.Contains("+25%"), "dormir enche o descanso, e o HUD o mostra");
        AlternaPainel(_painelPersonagem);
        Confere(_painelPersonagem.Textos.Contains("Refúgio") && _painelPersonagem.Textos.Contains("rende mais"), "a ficha diz o refúgio e quanto resta do descanso");
        FechaPainelAberto();
        Tecla(Key.F5);
        jogador.Descanso = 0;
        CarregarJogo();
        await Quadros(2);
        Confere(_partida.Jogador.Descanso > 0 && _partida.Refugio.ID == Mundo.LOCAL_ID_CASA, "e o save guarda os dois");
        LimpaAventuras();
        NovaAventura();
    }
}
