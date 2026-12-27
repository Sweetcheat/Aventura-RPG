using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Motor;

// Fase 18-B: espaços de aventura, migração do save único, refúgio, morte e descanso
static partial class Program
{
    static void NumaPasta(Action<string> teste)
    {
        string pasta = Path.Combine(Path.GetTempPath(), "motor_teste_aventuras_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        try { teste(pasta); }
        finally { Directory.Delete(pasta, true); }
    }

    // Um save de hoje como a v0.3.0-alpha o escrevia
    static string Versao3(string save)
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(save).AsObject();
        ComoAVersao5(json);
        json["Versao"] = 3;
        foreach (string campo in DaVersao4.Concat(DaVersao5))
            json.Remove(campo);
        return json.ToJsonString();
    }

    static Partida Abre(Aventuras aventuras, int numero)
    {
        var p = new Partida();
        return p.Carregar(aventuras.Caminho(numero)) ? p : null;
    }

    static void EspacosDeAventura() => NumaPasta(raiz =>
    {
        Cabecalho("Aventuras: cada espaço é um mundo à parte");
        var aventuras = new Aventuras(Path.Combine(raiz, "aventuras"));
        Verificar(aventuras.Todas().Count == Aventuras.Total && aventuras.Todas().All(e => e.Vazio && e.SalvoEm == null)
            && Aventuras.MaisRecente(aventuras.Todas(), aventuras.Ultima) == null, "sem nada salvo, todos vazios e nada a continuar");

        // Duas aventuras opostas em tudo o que se guarda
        var a = DepoisDaAranha();
        a.Jogador.Ouro = 500;
        a.TempoDeJogo = 3723.4;
        a.DistribuirPonto(Atributo.Forca);
        a.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_GIBAO_DE_COURO));
        a.Vestir((Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_GIBAO_DE_COURO));
        Vai(a, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Derrota(a, m => m.Encontro == "carcaça");
        Vai(a, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        a.DefinirRefugio();
        a.Dormir();
        Vai(a, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Derrota(a, m => m.Encontro == "carcaça");
        Vai(a, Mundo.LOCAL_ID_BREJO_DO_VAU);
        var b = NovaPartida();
        Vai(b, Mundo.LOCAL_ID_PRACA);
        Verificar(aventuras.Salvar(a, 1) && aventuras.Salvar(b, 4), "duas aventuras em espaços diferentes");
        string textoA = Salvamento.ParaTexto(a), textoB = Salvamento.ParaTexto(b), arquivoA = aventuras.Conteudo(1);
        var a2 = Abre(aventuras, 1);
        var b2 = Abre(aventuras, 4);
        Verificar(Salvamento.ParaTexto(a2) == textoA && Salvamento.ParaTexto(b2) == textoB, "cada uma volta inteira, sem nada da outra");
        Verificar(a2.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA && b2.Refugio.ID == Mundo.LOCAL_ID_CASA && a2.Jogador.Descanso > 0 && b2.Jogador.Descanso == 0
            && a2.Sobreviventes.Count > 0 && b2.Sobreviventes.Count == 0, "refúgio, descanso e caminhos abertos são de cada uma");
        Verificar(a2.TempoDeJogo == 3723, "o tempo de jogo é guardado");
        b2.Jogador.Ouro = 7;
        b2.AtaqueDoJogador(b2.ArmaSelecionada, b2.MonstrosAtuais[0]);
        aventuras.Salvar(b2, 4);
        Verificar(aventuras.Conteudo(1) == arquivoA && Salvamento.ParaTexto(Abre(aventuras, 1)) == textoA, "jogar e salvar uma não toca na outra");

        // Continuar
        Verificar(Aventuras.MaisRecente(aventuras.Todas(), aventuras.Ultima).Numero == 4, "continua-se a última usada");
        aventuras.MarcaUso(1);
        Verificar(new Aventuras(Path.Combine(raiz, "aventuras")).Ultima == 1, "a escolha sobrevive ao fechar do jogo");
        File.WriteAllText(aventuras.Caminho(1), "{ quebrado");
        var todas = aventuras.Todas();
        Verificar(todas[0].Situacao == Salvamento.Situacao.Corrompido && todas[0].Estado == null && todas[3].Abre && todas.Count(e => e.Vazio) == 4, "um arquivo estragado só fecha o próprio espaço");
        Verificar(Aventuras.MaisRecente(todas, aventuras.Ultima).Numero == 4, "e continuar passa à mais recente que abre");
        File.Delete(Path.Combine(raiz, "aventuras", "ultima.txt"));
        aventuras.Salvar(a, 2);
        File.Delete(Path.Combine(raiz, "aventuras", "ultima.txt"));
        Verificar(Aventuras.MaisRecente(aventuras.Todas(), aventuras.Ultima).Numero == 2, "sem a anotação, vale a data do salvamento");
        File.WriteAllText(aventuras.Caminho(3), arquivoA.Replace($"\"Versao\": {Salvamento.VersaoAtual}", "\"Versao\": 50"));
        Verificar(aventuras.Examinar(3).Situacao == Salvamento.Situacao.VersaoFutura, "uma aventura de versão futura é reconhecida");
        using (new FileStream(aventuras.Caminho(2), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Verificar(aventuras.Examinar(2).Situacao == Salvamento.Situacao.SemAcesso && aventuras.Examinar(4).Abre && aventuras.Conteudo(2) == "?", "um arquivo preso não impede os outros");
            Verificar(!aventuras.Excluir(2) && !aventuras.Salvar(b, 2) && !aventuras.Salvar(b, 2, true), "e não se deixa excluir nem substituir");
        }
        Verificar(Salvamento.ParaTexto(Abre(aventuras, 2)) == textoA, "continuando inteiro depois disso");

        // Excluir e substituir
        string antes = aventuras.Conteudo(2);
        File.WriteAllText(aventuras.Caminho(2) + ".v3", "cópia antiga");
        Verificar(aventuras.Excluir(2) && aventuras.Examinar(2).Vazio && File.ReadAllText(aventuras.Caminho(2) + ".excluida") == antes, "excluir esvazia o espaço, e o arquivo fica guardado à parte");
        Verificar(!File.Exists(aventuras.Caminho(2) + ".v3") && aventuras.Examinar(4).Abre, "as cópias de versão vão junto, e só as dela");
        Verificar(!aventuras.Excluir(2) && File.ReadAllText(aventuras.Caminho(2) + ".excluida") == antes, "excluir um espaço vazio não faz nada");
        antes = aventuras.Conteudo(4);
        Verificar(aventuras.Salvar(a, 4, true) && File.ReadAllText(aventuras.Caminho(4) + ".excluida") == antes && Salvamento.ParaTexto(Abre(aventuras, 4)) == textoA, "substituir guarda a aventura que estava ali");
        antes = aventuras.Conteudo(4);
        Directory.CreateDirectory(aventuras.Caminho(4) + ".tmp"); // a escrita falha no meio
        Verificar(!aventuras.Salvar(b, 4, true) && aventuras.Conteudo(4) == antes, "uma substituição que falha deixa a antiga no lugar");
        File.WriteAllText(Path.Combine(raiz, "ocupado"), "");
        Verificar(!new Aventuras(Path.Combine(raiz, "ocupado", "aventuras")).Salvar(b, 1), "sem poder criar a pasta => salvar falha, sem exceção");

        // O que não é progresso
        string igual = Salvamento.ParaTexto(a);
        a.TempoDeJogo += 600;
        Verificar(Salvamento.ParaTexto(a) == igual, "o tempo passar não conta como progresso não salvo");
    });

    static void MigracaoDoSaveUnico() => NumaPasta(raiz =>
    {
        Cabecalho("Aventuras: o save único das versões anteriores");
        string antigo = Path.Combine(raiz, "save.json"), pasta = Path.Combine(raiz, "aventuras");
        Aventuras Abertura() => new Aventuras(pasta); // cada uma, um processo novo
        int Cheios() => Abertura().Todas().Count(e => !e.Vazio);

        Verificar(Abertura().Migrar(antigo, out _) == Aventuras.Migracao.Nada && !Directory.Exists(pasta), "sem save antigo, nada a fazer");
        Verificar(Abertura().Migrar(null, out _) == Aventuras.Migracao.Nada, "nem quando não se procura um");

        var p = DepoisDaAranha();
        p.Jogador.Ouro = 321;
        p.Salvar(antigo);
        string v3 = Versao3(File.ReadAllText(antigo));
        File.WriteAllText(antigo, v3);
        var quando = new DateTime(2026, 12, 20, 10, 30, 0);
        File.SetLastWriteTime(antigo, quando);
        Verificar(Abertura().Migrar(antigo, out int n) == Aventuras.Migracao.Feita && n == 1 && Abertura().Conteudo(1) == v3 && File.ReadAllText(antigo) == v3,
            "o save ocupa o primeiro espaço, idêntico, e o original fica onde estava");
        Verificar(Abertura().Examinar(1) is { Abre: true, Estado.Ouro: 321 } e1 && e1.SalvoEm == quando, "com a data em que foi salvo");
        Verificar(Enumerable.Range(0, 3).All(_ => Abertura().Migrar(antigo, out int _) == Aventuras.Migracao.Nada) && Cheios() == 1, "abrir o jogo de novo não o duplica");

        var q = Abre(Abertura(), 1);
        Verificar(q.Refugio.ID == Mundo.LOCAL_ID_CASA && q.Jogador.Descanso == 0 && q.TempoDeJogo == 0 && q.Jogador.DerrotouAranha, "sem refúgio escolhido, vale a Casa");
        q.Jogador.Ouro = 1;
        Verificar(Abertura().Salvar(q, 1) && File.ReadAllText(Abertura().Caminho(1) + ".v3") == v3 && File.ReadAllText(antigo) == v3, "salvar por cima guarda a versão 3, e o original continua intocado");
        Verificar(Abertura().Migrar(antigo, out _) == Aventuras.Migracao.Nada && Cheios() == 1, "depois de jogar, também não duplica");
        Abertura().Excluir(1);
        Verificar(Abertura().Migrar(antigo, out _) == Aventuras.Migracao.Nada && Cheios() == 0, "excluída, a aventura não ressuscita");

        // Uma versão antiga do jogo voltou a salvar
        File.WriteAllText(antigo, v3.Replace("321", "400"));
        Abertura().Salvar(p, 1);
        Verificar(Abertura().Migrar(antigo, out n) == Aventuras.Migracao.Feita && n == 2 && Abertura().Examinar(2).Estado.Ouro == 400 && Abertura().Examinar(1).Estado.Ouro == 321, "um save antigo que mudou entra num espaço livre, sem cobrir ninguém");

        // Tudo ocupado: espera
        File.WriteAllText(antigo, v3.Replace("321", "500"));
        for (int i = 1; i <= Aventuras.Total; i++)
            Abertura().Salvar(p, i);
        Verificar(Abertura().Migrar(antigo, out _) == Aventuras.Migracao.SemEspaco && Abertura().Todas().All(e => e.Estado.Ouro == 321), "sem espaço livre, nenhuma aventura é coberta");
        Abertura().Excluir(5);
        Verificar(Abertura().Migrar(antigo, out n) == Aventuras.Migracao.Feita && n == 5, "e entra quando houver um");
    });

    static void MigracaoInterrompida()
    {
        Cabecalho("Aventuras: a migração interrompida em cada ponto");
        var p = NovaPartida();
        p.Jogador.Ouro = 88;
        void Caso(string nome, Action<string, string> interrompe, Func<string, string, bool> confere) => NumaPasta(raiz =>
        {
            string antigo = Path.Combine(raiz, "save.json"), pasta = Path.Combine(raiz, "aventuras");
            p.Salvar(antigo);
            interrompe(antigo, pasta);
            Verificar(confere(antigo, pasta), nome);
        });
        bool UmaSo(string antigo, string pasta)
        {
            new Aventuras(pasta).Migrar(antigo, out _);
            new Aventuras(pasta).Migrar(antigo, out _);
            var todas = new Aventuras(pasta).Todas();
            return todas.Count(e => !e.Vazio) == 1 && todas[0].Estado?.Ouro == 88 && !File.Exists(Path.Combine(pasta, "migracao.tmp"));
        }
        string Digital(string arquivo) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(arquivo)));

        Caso("no meio da cópia: recomeça", (antigo, pasta) =>
        {
            Directory.CreateDirectory(pasta);
            File.WriteAllText(Path.Combine(pasta, "migracao.tmp"), "{ \"Ver");
        }, UmaSo);
        Caso("anotada, com a cópia por colocar: termina", (antigo, pasta) =>
        {
            Directory.CreateDirectory(pasta);
            File.Copy(antigo, Path.Combine(pasta, "migracao.tmp"));
            File.WriteAllText(Path.Combine(pasta, "migrada.txt"), Digital(antigo) + " 1");
        }, UmaSo);
        Caso("anotada, mas outra aventura ocupou o lugar: vai para outro espaço", (antigo, pasta) =>
        {
            Directory.CreateDirectory(pasta);
            File.Copy(antigo, Path.Combine(pasta, "migracao.tmp"));
            File.WriteAllText(Path.Combine(pasta, "migrada.txt"), Digital(antigo) + " 1");
            for (int n = 1; n <= Aventuras.Total; n++)
                new Aventuras(pasta).Salvar(NovaPartida(), n);
        }, (antigo, pasta) =>
        {
            var a = new Aventuras(pasta);
            bool espera = a.Migrar(antigo, out _) == Aventuras.Migracao.SemEspaco && a.Migrar(antigo, out _) == Aventuras.Migracao.SemEspaco;
            a.Excluir(4);
            return espera && a.Migrar(antigo, out int n) == Aventuras.Migracao.Feita && n == 4 && a.Examinar(4).Estado.Ouro == 88
                && a.Examinar(1).Estado.Ouro == 0 && a.Migrar(antigo, out _) == Aventuras.Migracao.Nada;
        });
        Caso("colocada, mas a anotação se perdeu: reconhece a cópia", (antigo, pasta) =>
        {
            new Aventuras(pasta).Migrar(antigo, out _);
            File.Delete(Path.Combine(pasta, "migrada.txt"));
        }, UmaSo);
        Caso("sem poder anotar: não deixa nada pela metade", (antigo, pasta) => Directory.CreateDirectory(Path.Combine(pasta, "migrada.txt")), (antigo, pasta) =>
        {
            bool falhou = new Aventuras(pasta).Migrar(antigo, out _) == Aventuras.Migracao.Falhou && new Aventuras(pasta).Todas().All(e => e.Vazio) && File.Exists(antigo);
            Directory.Delete(Path.Combine(pasta, "migrada.txt"));
            return falhou && UmaSo(antigo, pasta);
        });
        Caso("save antigo preso por outro programa: avisa e tenta na próxima vez", (_, _) => { }, (antigo, pasta) =>
        {
            using (new FileStream(antigo, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                if (new Aventuras(pasta).Migrar(antigo, out _) != Aventuras.Migracao.Falhou)
                    return false;
            return UmaSo(antigo, pasta);
        });
        Caso("um save antigo estragado também vai, para o jogador ver o que houve", (antigo, _) => File.WriteAllText(antigo, "{ quebrado"), (antigo, pasta) =>
            new Aventuras(pasta).Migrar(antigo, out _) == Aventuras.Migracao.Feita && new Aventuras(pasta).Examinar(1).Situacao == Salvamento.Situacao.Corrompido && File.ReadAllText(antigo) == "{ quebrado");
    }

    static void RefugioEMorte() => NumaPasta(raiz =>
    {
        Cabecalho("Refúgio: onde se acorda");
        string caminho = Path.Combine(raiz, "save.json");
        var p = DepoisDaAranha();
        void Morre(Partida q)
        {
            q.Jogador.VidaAtual = 1;
            q.AtaqueDoMonstro(q.MonstrosAtuais[0]);
        }
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        int todos = p.MonstrosAtuais.Count;
        Verificar(p.Refugio.ID == Mundo.LOCAL_ID_CASA && p.DefinirRefugio().Count == 0 && p.Refugio.ID == Mundo.LOCAL_ID_CASA, "começa na Casa, e a estrada não serve de refúgio");
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        p.Descansar();
        p.Dormir();
        Verificar(p.Refugio.ID == Mundo.LOCAL_ID_CASA, "chegar, descansar e dormir não mudam o refúgio");
        Verificar(p.DefinirRefugio().Count == 1 && p.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA && p.DefinirRefugio().Count == 0, "só o pedido muda, uma vez");

        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Derrota(p, m => m.Encontro == "campo");
        p.Jogador.Ouro = 103;
        int xp = p.Jogador.PontosExperiencia, descanso = p.Jogador.Descanso;
        Morre(p);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_POUSO_DA_LEGUA && p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "a morte leva ao refúgio, inteiro");
        Verificar(p.Jogador.Ouro == 78 && p.Jogador.PontosExperiencia == xp && p.Jogador.Descanso == descanso, "custa 25% do ouro, e nada mais");
        Verificar(p.UltimaMorte is { OuroPerdido: 25, Repovoou: true } morte && morte.Refugio == p.Refugio && morte.Algoz != "", "e o que houve pode ser contado");
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Verificar(p.MonstrosAtuais.Count == todos, "os caminhos se repovoam, como na morte que leva à Casa");
        Morre(p);
        Verificar(p.UltimaMorte is { Repovoou: false }, "sem ninguém derrotado, não se diz que voltaram");

        // Trancado o atalho, a morte não passa por ele
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        p.MonstrosAtuais.Add(DepoisDaAranha().MonstrosAtuais.Concat(new[] { Mundo.MonstroPorID(Mundo.MONSTRO_ID_RATO) }).First());
        Morre(p);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_POUSO_DA_LEGUA, "nenhuma passagem fechada detém quem cai");

        p.Salvar(caminho);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && q.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA && q.UltimaMorte == null, "o refúgio volta com o save");
        Vai(q, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_POSTO_DE_GUARDA, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA);
        Verificar(q.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA, "entrar em Casa não o troca");
        string texto = File.ReadAllText(caminho);
        foreach (string id in new[] { "0", "999", "10", "-1" }) // ausente, inexistente, sem abrigo
        {
            File.WriteAllText(caminho, texto.Replace("\"RefugioId\": 11", "\"RefugioId\": " + id));
            Verificar(q.Carregar(caminho) && q.Refugio.ID == Mundo.LOCAL_ID_CASA, $"refúgio {id} no save => a Casa");
        }
        File.WriteAllText(caminho, Versao3(texto));
        Verificar(q.Carregar(caminho) && q.Refugio.ID == Mundo.LOCAL_ID_CASA && Aqui(q) == Mundo.LOCAL_ID_POUSO_DA_LEGUA, "save da v0.3.0-alpha => a Casa");

        Verificar(Mundo.Locais.Where(l => l.TemCama || l.TemDescanso || l.PodeSerRefugio).All(l => l.MonstrosVivosAqui.Count == 0), "nenhum lugar seguro tem monstros");
    });

    static void CamaEDescanso() => NumaPasta(raiz =>
    {
        Cabecalho("Dormir e o bônus de descanso");
        string caminho = Path.Combine(raiz, "save.json");
        var p = NovaPartida();
        Vai(p, Mundo.LOCAL_ID_PRACA);
        Verificar(p.Dormir().Count == 0 && p.Jogador.Descanso == 0, "sem cama não se dorme");
        Vai(p, Mundo.LOCAL_ID_CASA);
        Verificar(p.Jogador.Descanso == 0, "entrar em Casa cura, mas não é dormir");
        p.Jogador.VidaAtual = 3;
        Verificar(p.Dormir().Count == 1 && p.Jogador.VidaAtual == 50 && p.Jogador.Descanso == 10, "na cama: vida cheia e a reserva do nível 1 (10)");
        p.Dormir();
        p.Dormir();
        Verificar(p.Jogador.Descanso == 10, "dormir de novo não acumula");

        Vai(p, Mundo.LOCAL_ID_PRACA);
        Derrota(p, _ => true);
        Verificar(p.Jogador.PontosExperiencia == 10 && p.Jogador.Descanso == 8, "um Rato rende 8 e mais 2, que saem da reserva");
        p.Salvar(caminho);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && q.Jogador.Descanso == 8, "a reserva volta com o save");
        q.Jogador.VidaAtual = 1;
        Vai(q, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_PRACA);
        q.AtaqueDoMonstro(q.MonstrosAtuais[0]);
        Verificar(Aqui(q) == Mundo.LOCAL_ID_CASA && q.Jogador.Descanso == 8, "a morte não a gasta nem a enche");

        // Do começo ao fim: o ganho total é o da reserva, e nada além
        int derrotados = 0, xp = p.Jogador.PontosExperiencia;
        while (p.Jogador.Descanso > 0)
        {
            Vai(p, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA);
            Derrota(p, _ => true);
            derrotados++;
        }
        Verificar(derrotados == 4 && p.Jogador.PontosExperiencia == xp + 4 * 8 + 8, "a reserva acaba, e rendeu só o que era");
        Vai(p, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA);
        xp = p.Jogador.PontosExperiencia;
        Derrota(p, _ => true);
        Verificar(p.Jogador.PontosExperiencia == xp + 8, "sem ela, a experiência é a de sempre");

        // Só o combate conta
        p.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(4);
        Vai(p, Mundo.LOCAL_ID_CASA);
        p.PassaTempo(Partida.EntreSonos); // o sono volta
        p.Dormir();
        Verificar(p.Jogador.Descanso == 40, "a reserva cresce com o nível (40 no 4)");
        xp = p.Jogador.PontosExperiencia;
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        IrParaCabana(p);
        Vai(p, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        Verificar(p.Jogador.PontosExperiencia == xp + 50 && p.Jogador.Descanso == 40, "quests não a gastam nem rendem mais");

        p.Salvar(caminho);
        File.WriteAllText(caminho, File.ReadAllText(caminho).Replace("\"Descanso\": 40", "\"Descanso\": 99999"));
        Verificar(q.Carregar(caminho) && q.Jogador.Descanso == q.Jogador.DescansoCheio, "uma reserva impossível no arquivo é aparada");

        // O repovoamento continua o mesmo, dormindo ou junto ao fogo
        p = DepoisDaAranha();
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        int todos = p.MonstrosAtuais.Count;
        Derrota(p, m => m.Encontro == "praga");
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        int reserva = p.Jogador.Descanso;
        Verificar(p.Voltariam, "há quem voltaria com um descanso");
        p.Dormir();
        Verificar(!p.Voltariam && p.Jogador.Descanso > reserva, "dormir no Pouso também rende");
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Verificar(p.MonstrosAtuais.Count == todos, "e repovoa a estrada");
        Derrota(p, m => m.Encontro == "praga");
        reserva = p.Jogador.Descanso;
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        p.Descansar();
        Verificar(p.Jogador.Descanso == reserva, "o fogo cura e repovoa, sem mexer na reserva");
    });

    static void EsperaDoSono() => NumaPasta(raiz =>
    {
        Cabecalho("A espera entre um sono e outro");
        string caminho = Path.Combine(raiz, "save.json");
        const double Inteira = Partida.EntreSonos;
        // Recusado: diz por quê, e nada muda
        bool Recusa(Partida q, params string[] porque)
        {
            q.Jogador.VidaAtual = 7;
            string antes = Salvamento.ParaTexto(q);
            double espera = q.EsperaDoSono, mana = q.Mana;
            var ditas = q.Dormir();
            return ditas.Count == 1 && porque.All(ditas[0].Contains) && Salvamento.ParaTexto(q) == antes && q.EsperaDoSono == espera && q.Mana == mana && q.Jogador.VidaAtual == 7;
        }

        var p = DepoisDaAranha();
        Vai(p, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        Verificar(p.EsperaDoSono == 0 && p.ImpedeDormir == null, "uma aventura nova pode dormir");
        p.Dormir();
        int cheia = p.Jogador.Descanso;
        Verificar(p.EsperaDoSono == Inteira && cheia > 0, "dormir começa a espera");
        Verificar(Recusa(p, "ainda rende", "5 min") && Recusa(p, "ainda rende", "5 min"), "insistir não cura, não renova o bônus e não estica a espera");

        // As duas condições, uma de cada vez
        p.PassaTempo(Inteira - 75);
        Verificar(Recusa(p, "1 min 15 s"), "a recusa diz quanto falta");
        p.PassaTempo(75 - 0.4);
        Verificar(Recusa(p, " 1 s "), "até o último segundo");
        p.PassaTempo(1);
        Verificar(p.EsperaDoSono == 0 && Recusa(p, "ainda rende") && !p.ImpedeDormir.Contains("sono só volta"), "passada a espera, o bônus que resta ainda impede");
        p.Jogador.Descanso = 0;
        Verificar(p.ImpedeDormir == null && p.Dormir()[0].Contains("dormiu bem") && p.Jogador.Descanso == cheia, "gasto o bônus e passada a espera, dorme-se outra vez");
        p.Jogador.Descanso = 0;
        Verificar(Recusa(p, "5 min") && p.Jogador.Descanso == 0, "e gastar o bônus depressa não apressa o sono");

        // De cama em cama, e o que mais se faz num lugar seguro
        p.PassaTempo(100);
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        p.DefinirRefugio();
        p.Jogador.VidaAtual = 5;
        p.Descansar();
        Verificar(p.EsperaDoSono == Inteira - 100 && p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva && p.Refugio.ID == Mundo.LOCAL_ID_POUSO_DA_LEGUA && p.Jogador.Descanso == 0, "viajar, o fogo e o refúgio funcionam sem sono, e não mexem na espera");
        foreach (var cama in Mundo.Locais.Where(l => l.TemCama))
        {
            var antes = p.Jogador.LocalAtual;
            p.Jogador.LocalAtual = cama;
            Verificar(Recusa(p, "3 min 20 s"), $"a mesma espera em {cama.Nome}");
            Verificar(cama.TemDescanso || cama.ID == Mundo.LOCAL_ID_CASA, "onde, sem sono, ainda há como se curar");
            p.Jogador.LocalAtual = antes;
        }

        // Morrer, salvar e carregar
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        p.Jogador.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(Aqui(p) == Mundo.LOCAL_ID_POUSO_DA_LEGUA && p.EsperaDoSono == Inteira - 100 && p.Jogador.Descanso == 0, "morrer não a apaga nem a recomeça, e não dá bônus");
        p.Salvar(caminho);
        var outra = NovaPartida();
        Verificar(outra.EsperaDoSono == 0 && outra.ImpedeDormir == null, "outra aventura não a tem");
        Verificar(outra.Carregar(caminho) && outra.EsperaDoSono == Inteira - 100 && Recusa(outra, "3 min 20 s"), "ela volta com o save, exata");
        string texto = Salvamento.ParaTexto(p);
        p.PassaTempo(30);
        Verificar(p.EsperaDoSono == Inteira - 130 && outra.EsperaDoSono == Inteira - 100 && Salvamento.ParaTexto(p) == texto, "cada uma com a sua; e o tempo passar não é progresso por salvar");

        // Saves de antes dela, e editados
        string com = File.ReadAllText(caminho), linha = com.Split('\n').Single(l => l.Contains("EsperaDoSono"));
        File.WriteAllText(caminho, com.Replace(linha + "\n", ""));
        Verificar(outra.Carregar(caminho) && outra.EsperaDoSono == 0 && outra.ImpedeDormir == null, "um save sem o campo abre, e pode dormir");
        foreach (var (valor, vale) in new[] { ("-50", 0.0), ("1e300", Inteira) })
        {
            File.WriteAllText(caminho, com.Replace(linha, $"  \"EsperaDoSono\": {valor},"));
            Verificar(outra.Carregar(caminho) && outra.EsperaDoSono == vale, $"um valor impossível é aparado ({valor})");
        }
    });

    static void TrancaDoAtalho()
    {
        Cabecalho("A tranca do atalho, de um lado só");
        var p = DepoisDaAranha();
        var (posto, pouso) = (Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA), Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA));
        Vai(p, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Verificar(p.TrancaDaqui(pouso) == null, "uma saída aberta não tem tranca");
        Vai(p, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        Verificar(p.Bloqueio(pouso) != null && p.TrancaDaqui(pouso) == null, "do Posto se vê a portinhola, mas não há o que abrir");
        Vai(p, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, Mundo.LOCAL_ID_ESTRADA_VELHA, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        var tranca = p.TrancaDaqui(posto);
        Verificar(tranca?.ID == Mundo.ACHADO_ID_TRANCA, "do Pouso, a tranca está à mão");
        p.Examinar(tranca);
        Verificar(p.TrancaDaqui(posto) == null && p.Bloqueio(posto) == null, "erguida, a passagem é livre");
        Verificar(Mundo.LocalPorID(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS).Passagens.All(x => x.Tranca == null), "a teia da Floresta não é uma tranca");
    }
}
