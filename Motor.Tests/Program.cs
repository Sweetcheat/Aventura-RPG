using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Motor;

// Testes da Motor (net8.0): rodam as regras da Partida diretamente, sem WinForms.
// Substitui o harness antigo (.NET 3.5), que não consome o Motor net8.0.
static class Program
{
    static int _falhas = 0;

    static void Verificar(bool condicao, string mensagem)
    {
        Console.WriteLine((condicao ? "  OK   : " : "  FALHA: ") + mensagem);
        if (!condicao) _falhas++;
    }

    static void Cabecalho(string texto)
    {
        Console.WriteLine();
        Console.WriteLine("Cenário: " + texto);
    }

    // Replica a inicialização da apresentação: o Form cria a Partida e faz o
    // primeiro MoverPara para a Casa (a Partida em si não define local inicial)
    static Partida NovaPartida()
    {
        var partida = new Partida();
        partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        return partida;
    }

    static bool TemItem(Partida p, int id, int qtd)
    {
        var ii = p.Jogador.Inventario.FirstOrDefault(x => x.Detalhes.ID == id);
        return ii != null && ii.Quantidade == qtd;
    }

    // Rotas pelo grafo do mundo (partindo da Casa)
    static void IrParaCabana(Partida p)
    {
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
    }

    static void IrParaJardim(Partida p)
    {
        IrParaCabana(p);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
    }

    static void IrParaAreaCamponeses(Partida p)
    {
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_AREA_DOS_CAMPONESES));
    }

    // CasaFazenda -> Leste Praça -> Sul Casa ; Cabana -> Sul Praça -> Sul Casa
    static void IrParaCasa(Partida p)
    {
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
    }

    static void CenarioPorreteOrdem1()
    {
        Cabecalho("Porrete: ordem Jardim dos Alquimistas -> Área dos Camponeses");

        var p = NovaPartida();
        var questJardim  = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS);
        var questCampos  = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES);

        IrParaCabana(p);                                   // recebe a quest do Jardim
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        IrParaCasa(p);
        var msgs = p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS)); // completa a quest do Jardim

        Verificar(p.Jogador.QuestEstaCompletada(questJardim), "quest do Jardim concluída");
        Verificar(msgs.Any(m => m.Contains("Você completou 'Limpe o Jardim dos Alquimistas'.")), "mensagem de conclusão da quest");
        Verificar(p.Jogador.Ouro == 25, "ouro de recompensa da quest (25)");
        Verificar(TemItem(p, Mundo.ITEM_ID_POCAO_DE_CURA, 1), "recompensa da quest: poção de cura");
        Verificar(!TemItem(p, Mundo.ITEM_ID_CAUDA_DE_RATO, 3) && !p.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_CAUDA_DE_RATO && ii.Quantidade > 0), "itens da quest removidos do inventário");
        Verificar(p.Jogador.RecebeuRecompensaPorrete && TemItem(p, Mundo.ITEM_ID_PORRETE, 1), "primeira quest concluída => Porrete (quantidade 1)");
        Verificar(msgs.Any(m => m.Contains("você recebeu um Porrete!")), "mensagem de concessão do Porrete");

        IrParaAreaCamponeses(p);                           // recebe a quest dos Camponeses
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PRESA_DE_COBRA));
        IrParaCasa(p);
        msgs = p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));             // completa a quest dos Camponeses

        Verificar(p.Jogador.QuestEstaCompletada(questCampos), "quest dos Camponeses concluída");
        Verificar(TemItem(p, Mundo.ITEM_ID_PORRETE, 1) && !msgs.Any(m => m.Contains("Porrete")), "segunda quest => sem segundo Porrete");

        IrParaCasa(p);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));                    // novas entradas => sem segunda concessão
        IrParaCasa(p);
        IrParaCabana(p);
        Verificar(TemItem(p, Mundo.ITEM_ID_PORRETE, 1), "novas entradas em locais => sem segunda concessão");
    }

    static void CenarioPorreteOrdem2()
    {
        Cabecalho("Porrete: ordem Área dos Camponeses -> Jardim dos Alquimistas");

        var p = NovaPartida();
        var questJardim = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS);
        var questCampos = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES);

        IrParaAreaCamponeses(p);
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PRESA_DE_COBRA));
        IrParaCasa(p);
        var msgs = p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));         // completa a 1ª quest => Porrete

        Verificar(p.Jogador.RecebeuRecompensaPorrete && TemItem(p, Mundo.ITEM_ID_PORRETE, 1), "primeira quest concluída => Porrete (quantidade 1)");
        Verificar(msgs.Any(m => m.Contains("recebeu um Porrete!")), "mensagem de concessão do Porrete");

        IrParaCabana(p);
        for (int i = 0; i < 3; i++)
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
        IrParaCasa(p);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));             // completa a 2ª quest

        Verificar(p.Jogador.QuestEstaCompletada(questCampos) && p.Jogador.QuestEstaCompletada(questJardim), "duas quests concluídas");

        IrParaCasa(p);
        IrParaAreaCamponeses(p);
        Verificar(TemItem(p, Mundo.ITEM_ID_PORRETE, 1), "novas entradas em locais => sem segunda concessão");
    }

    static void CenarioPorreteParcial()
    {
        Cabecalho("Porrete: nenhuma quest concluída");

        var p = NovaPartida();

        IrParaCabana(p);
        IrParaCasa(p);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));             // volta sem as caudas

        Verificar(!p.Jogador.RecebeuRecompensaPorrete, "quest pendente => sem Porrete");
        Verificar(!p.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PORRETE), "sem item Porrete no inventário");
    }

    static void RegrasIniciaisEGates()
    {
        Cabecalho("Estado inicial, gates e cura");

        var p = NovaPartida();
        Verificar(TemItem(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1), "espada inicial no inventário");
        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "jogador inicia na Casa");
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "vida cheia no início");

        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        var msgsBloqueio = p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "gate: sem o passe a entrada é bloqueada (fica na Praça)");
        Verificar(msgsBloqueio.Count == 1 && msgsBloqueio[0] == "Você precisa ter um Passe de Aventureiro para acessar este local." + Environment.NewLine, "mensagem exata do gate");

        p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA, "gate: com o passe a entrada é liberada");

        p.Jogador.VidaAtual = 5;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(p.Jogador.VidaAtual == 5, "fora da Casa a vida não recupera");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "volta à Casa cura a vida (total)");
    }

    static void RegrasCombate()
    {
        Cabecalho("Combate: morte do monstro, loot, XP, level-up, respawn");

        var p = NovaPartida();
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        p.Jogador.PontosExperiencia = 45;   // +8 do rato => level 2
        p.Jogador.Ouro = 100;

        IrParaJardim(p);
        Verificar(p.MonstrosAtuais.Count == 3 && p.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_RATO,
            "monstros aparecem ao entrar no local (3 Ratos no Jardim)");

        var alvo = p.MonstrosAtuais[0];
        alvo.VidaAtual = 1;                                             // mata em 1 golpe
        alvo.LootTable.Clear();
        alvo.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, false)); // drop garantido p/ teste determinístico

        var msgs = p.Atacar(espada);
        Verificar(!p.MonstrosAtuais.Contains(alvo), "monstro derrotado sai da luta");
        Verificar(p.MonstrosAtuais.Count == 2, "os demais monstros do local continuam vivos");
        Verificar(msgs.Any(m => m.Contains("Você acertou o(a) Rato")), "mensagem de acerto");
        Verificar(msgs.Any(m => m.Contains("Você derrotou o(a) Rato")), "mensagem de derrota do monstro");
        Verificar(msgs.Any(m => m == "Você recebe 8 pontos de experiência." + Environment.NewLine), "XP do monstro (8)");
        Verificar(msgs.Any(m => m == "Você recebe 3 de ouro." + Environment.NewLine), "ouro do monstro (3)");
        Verificar(msgs.Any(m => m.Contains("Seu saque: 1 Pelo de rato")), "loot com drop de 100% cai");
        Verificar(msgs.Any(m => m.StartsWith("Você subiu para o nível 2! Pontos de atributo para distribuir: 3.")), "level-up (45 + 8 >= 50) com 3 pontos");
        Verificar(p.Jogador.Level == 2, "level 2 após o XP");
        Verificar(p.Jogador.Ouro == 103, "ouro somado (100 + 3)");
        Verificar(TemItem(p, Mundo.ITEM_ID_PELO_DE_RATO, 1), "item do saque no inventário");

        IrParaCasa(p);
        IrParaJardim(p);
        Verificar(p.MonstrosAtuais.Count == 3 && p.MonstrosAtuais.TrueForAll(m => m.VidaAtual == 20),
            "monstros ressurgem ao sair e voltar ao local");
    }

    static void RegrasCritico()
    {
        Cabecalho("Combate: crítico (10%) — amostra de 300 golpes");

        var p = NovaPartida();
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);

        IrParaJardim(p);
        p.MonstrosAtuais[0].VidaAtual = 100000;   // o monstro atacado não morre durante a amostra

        int criticos = 0;
        for (int i = 0; i < 300; i++)
        {
            // O jogador pode morrer no meio da amostra (comportamento normal:
            // Morte teleporta para a Casa). Se morreu, volta ao Jardim e recria o combate.
            if (p.MonstrosAtuais.Count == 0)
            {
                if (p.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS)
                    IrParaCasa(p);
                IrParaJardim(p);
                p.MonstrosAtuais[0].VidaAtual = 100000;
            }

            if (p.Jogador.VidaAtual < 10)
                p.Jogador.VidaAtual = 50;    // mantém o jogador vivo na amostra

            var msgs = p.Atacar(espada);
            if (msgs.Any(m => m.Contains("(CRÍTICO!)"))) criticos++;
        }

        Verificar(p.Jogador.CriticoCom(espada) == 10, "chance de crítico inicial: 10%");
        Verificar(criticos is > 5 and < 70, $"críticos ocorreram na amostra ({criticos} em 300)");
    }

    static void RegrasLootVazioEPoacao()
    {
        Cabecalho("Loot vazio (sem item comum) e poção");

        var p = NovaPartida();
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var pocao = (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);

        IrParaJardim(p);
        var alvo = p.MonstrosAtuais[0];
        alvo.VidaAtual = 1;
        alvo.LootTable.Clear();   // sem nenhum item: nada cai
        var msgs = p.Atacar(espada);
        Verificar(!p.MonstrosAtuais.Contains(alvo), "monstro derrotado");
        Verificar(!msgs.Any(m => m.Contains("Seu saque")), "loot vazio => sem saque");

        // Poção com vida cheia: não é consumida e o monstro não contra-ataca
        var p2 = NovaPartida();
        p2.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        var msgsCheia = p2.UsarPocao(pocao);
        Verificar(msgsCheia.Count == 1 && msgsCheia[0] == "Sua vida já está cheia; a Poção de cura não foi utilizada." + Environment.NewLine, "vida cheia => poção não utilizada (mensagem exata)");
        Verificar(TemItem(p2, Mundo.ITEM_ID_POCAO_DE_CURA, 1), "poção não consumida com vida cheia");
        Verificar(p2.Jogador.VidaAtual == p2.Jogador.VidaMaximaEfetiva, "vida inalterada");

        // Poção com vida parcial: cura e consome, com teto na vida máxima
        p2.Jogador.VidaAtual = 5;
        p2.UsarPocao(pocao);
        Verificar(p2.Jogador.VidaAtual == 25, "cura aplicada: 40% da vida máxima (5 + 20 = 25)");
        Verificar(!p2.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA && ii.Quantidade > 0), "poção consumida");

        p2.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        p2.Jogador.VidaAtual = 42;
        p2.UsarPocao(pocao);
        Verificar(p2.Jogador.VidaAtual == 50, "cura não excede a vida máxima (42 + 20 => 50)");
    }

    static void RegrasMorte()
    {
        Cabecalho("Morte: perda de 25% do ouro e respawn na Casa");

        var p = NovaPartida();
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);

        IrParaJardim(p);
        p.MonstrosAtuais[0].VidaAtual = 100000;   // o monstro não morre
        p.MonstrosAtuais[0].DanoMaximo = 10;      // contra vida 1 => morte certa
        p.Jogador.Ouro = 100;
        p.Jogador.VidaAtual = 1;

        var msgs = null as System.Collections.Generic.List<string>;
        for (int i = 0; i < 500 && p.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_CASA; i++)
            msgs = p.Atacar(espada);

        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "morte => teletransporte para a Casa");
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "respawn com vida cheia");
        Verificar(p.MonstrosAtuais.Count == 0, "monstros limpos após a morte");
        Verificar(p.Jogador.Ouro == 75, "perde 25% do ouro (100 - 25 = 75)");
        Verificar(msgs != null && msgs.Any(m => m.Contains("matou você")), "mensagem de morte");
        Verificar(msgs != null && msgs.Any(m => m.Contains("Você perdeu 25 de ouro por conta da derrota.")), "mensagem da perda de ouro");
    }

    static void RegrasAtaqueDoMonstro()
    {
        Cabecalho("Ataque do monstro: dano, teto de dano, sobrevivência, morte e respawn");

        var p = NovaPartida();
        IrParaJardim(p);
        p.MonstrosAtuais[0].DanoMaximo = 5;
        p.Jogador.VidaAtual = 10000;   // o jogador não morre durante a amostra

        int vidaInicial = p.Jogador.VidaAtual;
        int xpInicial = p.Jogador.PontosExperiencia;
        int ouroInicial = p.Jogador.Ouro;
        bool houveDano = false;
        for (int i = 0; i < 200; i++)
        {
            var msgs = p.AtaqueDoMonstro(p.MonstrosAtuais.Count > 0 ? p.MonstrosAtuais[0] : null);
            if (msgs.Any(m => m.Contains("causou a você"))) houveDano = true;
        }

        Verificar(p.Jogador.VidaAtual < vidaInicial, "ataque do monstro causa dano ao jogador");
        Verificar(p.Jogador.VidaAtual >= vidaInicial - 5 * 200 && p.Jogador.VidaAtual <= vidaInicial - 4 * 200, "dano do monstro fica entre o mínimo e o máximo, sem erro sorteado");
        Verificar(houveDano, "mensagem de dano do monstro existe");
        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "jogador sobrevive com HP > 0 (sem morte)");
        Verificar(p.Jogador.PontosExperiencia == xpInicial && p.Jogador.Ouro == ouroInicial, "ataque do monstro não altera XP/ouro");
        Verificar(p.MonstrosAtuais.Count == 3 && p.MonstrosAtuais.TrueForAll(m => m.VidaAtual == 20),
            "ataque do monstro não altera a vida dos monstros");

        // Morte: HP 1 => o próximo acerto mata; a regra existente é aplicada
        // (Casa, perda de 25% do ouro, respawn com vida cheia)
        p.Jogador.VidaAtual = 1;
        p.Jogador.Ouro = 100;
        var msgsMorte = null as List<string>;
        for (int i = 0; i < 500 && p.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_CASA; i++)
            msgsMorte = p.AtaqueDoMonstro(p.MonstrosAtuais.Count > 0 ? p.MonstrosAtuais[0] : null);

        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "morte pelo monstro => teletransporte para a Casa");
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "respawn com vida cheia");
        Verificar(p.MonstrosAtuais.Count == 0, "monstros limpos após a morte");
        Verificar(p.Jogador.Ouro == 75, "perde 25% do ouro (100 - 25 = 75)");
        Verificar(msgsMorte != null && msgsMorte.Any(m => m.Contains("matou você")), "mensagem de morte");
        Verificar(msgsMorte != null && msgsMorte.Any(m => m.Contains("Você perdeu 25 de ouro por conta da derrota.")), "mensagem da perda de ouro");

        // Sem monstro em combate: não faz nada
        var msgsSemMonstro = p.AtaqueDoMonstro(null);
        Verificar(msgsSemMonstro.Count == 0, "sem monstro em combate o ataque do monstro não faz nada");
    }

    static void RegrasArmaSelecionada()
    {
        Cabecalho("Arma selecionada: estado da Partida, validação e uso no ataque");

        var p = NovaPartida();
        var espada  = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var porrete = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);

        Verificar(p.ArmaSelecionada != null && p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA,
            "arma inicial selecionada = Espada Enferrujada");

        // Arma fora do inventário não pode ser selecionada
        var msgsInvalida = p.SelecionarArma(porrete);
        Verificar(p.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "arma inválida (fora do inventário) não é selecionada");
        Verificar(msgsInvalida.Count == 1 && msgsInvalida[0] == "Você não tem Porrete no inventário." + Environment.NewLine,
            "mensagem exata do Motor para arma inválida");

        // Seleção válida: o Porrete entra no inventário e é selecionado
        p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        var msgs = p.SelecionarArma(porrete);
        Verificar(p.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE, "seleção válida troca a arma selecionada");
        Verificar(msgs.Count == 1 && msgs[0] == "Você equipou o(a) Porrete." + Environment.NewLine,
            "mensagem exata de seleção");
        Verificar(TemItem(p, Mundo.ITEM_ID_PORRETE, 1) && TemItem(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1),
            "seleção não altera o inventário (sem duplicar armas)");

        // O ataque usa a arma selecionada: o Porrete em vez da
        // Espada, mais fraca — amostra de 50 golpes
        IrParaJardim(p);
        p.MonstrosAtuais[0].VidaAtual = 100000;

        bool danoSempreNoMinimo = true;
        for (int i = 0; i < 50; i++)
        {
            // O jogador pode morrer no meio da amostra (comportamento normal:
            // Morte teleporta para a Casa). Se morreu, volta ao Jardim e recria o combate.
            if (p.MonstrosAtuais.Count == 0)
            {
                if (p.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS)
                    IrParaCasa(p);
                IrParaJardim(p);
                p.MonstrosAtuais[0].VidaAtual = 100000;
            }

            if (p.Jogador.VidaAtual < 10)
                p.Jogador.VidaAtual = 50;    // mantém o jogador vivo na amostra

            int vidaAntes = p.MonstrosAtuais[0].VidaAtual;
            p.Atacar(p.ArmaSelecionada);
            if (p.MonstrosAtuais.Count > 0 && vidaAntes - p.MonstrosAtuais[0].VidaAtual < p.Jogador.DanoCom(porrete).Minimo)
                danoSempreNoMinimo = false;
        }
        Verificar(danoSempreNoMinimo, "50 ataques com o Porrete: dano sempre a partir do mínimo dele (a arma selecionada é usada)");
    }

    static void RegrasMultiplosMonstros()
    {
        Cabecalho("Múltiplos monstros: local com 3 Ratos (Jardim)");

        var p = NovaPartida();
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);

        IrParaJardim(p);
        Verificar(p.MonstrosAtuais.Count == 3, "Jardim tem 3 monstros vivos");
        Verificar(p.MonstrosAtuais.TrueForAll(m => m.ID == Mundo.MONSTRO_ID_RATO), "os 3 monstros são Ratos");
        Verificar(p.MonstrosAtuais.Distinct().Count() == 3, "instâncias independentes (sem compartilhamento)");

        // Derrota um monstro específico: os demais continuam vivos
        var alvo = p.MonstrosAtuais[0];
        alvo.VidaAtual = 1;
        alvo.LootTable.Clear();
        alvo.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));
        int xpAntes = p.Jogador.PontosExperiencia;
        int ouroAntes = p.Jogador.Ouro;
        var msgs = p.AtaqueDoJogador(espada, alvo);

        Verificar(!p.MonstrosAtuais.Contains(alvo), "monstro derrotado sai da luta");
        Verificar(p.MonstrosAtuais.Count == 2, "matar um monstro não remove os demais");
        Verificar(p.MonstrosAtuais.TrueForAll(m => m.VidaAtual == 20), "monstros restantes não são afetados pelo golpe");
        Verificar(msgs.Any(m => m.Contains("Você derrotou o(a) Rato")), "mensagem de derrota do monstro");
        Verificar(p.Jogador.PontosExperiencia == xpAntes + 8 && p.Jogador.Ouro == ouroAntes + 3,
            "XP (8) e ouro (3) do monstro morto (e não dos demais)");
        Verificar(p.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PELO_DE_RATO && ii.Quantidade > 0),
            "loot do monstro morto no inventário");

        // Ataque de um monstro específico: só o monstro indicado age
        var monstro2 = p.MonstrosAtuais[0];
        monstro2.DanoMaximo = 5;
        int vidaMonstro2 = monstro2.VidaAtual;
        int vidaJogador = p.Jogador.VidaAtual;
        p.AtaqueDoMonstro(monstro2);
        Verificar(monstro2.VidaAtual == vidaMonstro2, "ataque do monstro não altera a vida dele");
        Verificar(p.MonstrosAtuais[1].VidaAtual == 20, "outro monstro não é afetado");
        Verificar(p.Jogador.VidaAtual <= vidaJogador, "o monstro escolhido causa dano ao jogador");

        // Alvo fora da luta não pode ser atacado
        var msgsAlvoFora = p.AtaqueDoJogador(espada, alvo);
        Verificar(msgsAlvoFora.Count == 0, "atacar um monstro fora da luta não faz nada");

        // Morte do jogador: todos os monstros são limpos e o respawn segue a
        // regra existente (Casa, 25% do ouro, vida cheia)
        p.Jogador.VidaAtual = 1;
        p.Jogador.Ouro = 100;
        var agressor = p.MonstrosAtuais[0];
        agressor.DanoMaximo = 10;
        var msgsMorte = null as List<string>;
        for (int i = 0; i < 500 && p.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_CASA; i++)
            msgsMorte = p.AtaqueDoMonstro(agressor);

        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "morte => teletransporte para a Casa");
        Verificar(p.MonstrosAtuais.Count == 0, "morte do jogador limpa todos os monstros");
        Verificar(p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "respawn com vida cheia");
        Verificar(p.Jogador.Ouro == 75, "perde 25% do ouro (100 - 25 = 75)");
        Verificar(msgsMorte != null && msgsMorte.Any(m => m.Contains("matou você")), "mensagem de morte");

        // Sair e voltar: o local recria todos os monstros
        IrParaJardim(p);
        Verificar(p.MonstrosAtuais.Count == 3, "sair e voltar recria os 3 monstros do local");
    }

    static void RegrasPocaoSemPoção()
    {
        Cabecalho("Poção: sem poção no inventário");

        var p = NovaPartida();
        var pocao = (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
        p.Jogador.VidaAtual = 5;

        var msgs = p.UsarPocao(pocao);
        Verificar(p.Jogador.VidaAtual == 5, "sem poção: vida inalterada");
        Verificar(msgs.Count == 1 && msgs[0] == "Você não tem uma Poção de cura para usar." + Environment.NewLine,
            "mensagem exata do Motor para uso sem poção");
    }

    static void CenarioSalvamento()
    {
        Cabecalho("Save/Load: estado completo (local, HP, ouro, XP, level, inventário, arma, quests, monstros)");

        string caminho = Path.Combine(Path.GetTempPath(), "motor_teste_save_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var p = NovaPartida();
            var porrete   = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);
            var questJardim = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS);
            var questCampos = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES);

            // Recebe e completa a quest do Jardim (progresso de quest no save)
            IrParaCabana(p);
            for (int i = 0; i < 3; i++)
                p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO));
            IrParaCasa(p);
            p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS)); // completa a quest
            Verificar(p.Jogador.QuestEstaCompletada(questJardim), "quest do Jardim concluída antes do save");

            // Estado a ser salvo: no Jardim, 2 Ratos vivos (um ferido)
            IrParaJardim(p);
            var alvo = p.MonstrosAtuais[0];
            alvo.VidaAtual = 1;
            alvo.LootTable.Clear();
            alvo.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true)); // drop determinístico
            p.AtaqueDoJogador(p.ArmaSelecionada, alvo);
            Verificar(p.MonstrosAtuais.Count == 2, "um Rato derrotado antes do save");
            p.MonstrosAtuais[0].VidaAtual = 2;        // o Rato ferido do save
            p.Jogador.VidaAtual = 7;
            p.Jogador.Ouro = 42;
            p.Jogador.PontosExperiencia = 150;        // level 3
            p.DistribuirPonto(Atributo.Forca);
            p.DistribuirPonto(Atributo.Forca);
            p.DistribuirPonto(Atributo.Agilidade);
            p.DistribuirPonto(Atributo.Vigor);
            p.Jogador.VidaAtual = 7;
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
            p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
            p.SelecionarArma(porrete);

            Verificar(p.Salvar(caminho), "salvar grava o arquivo");
            Verificar(File.Exists(caminho), "arquivo de save existe no disco");

            // Modifica o estado de várias formas (o load deve desfazer tudo)
            IrParaCasa(p);                             // monstros limpos + cura na Casa
            p.Jogador.Ouro = 0;
            p.Jogador.PontosExperiencia = 0;
            p.Jogador.VidaAtual = 15;
            p.Jogador.Forca = p.Jogador.Agilidade = p.Jogador.Vigor = Jogador.AtributoInicial;
            p.MonstrosAtuais.Clear();

            Verificar(p.Carregar(caminho), "carregar restaura o estado");
            Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "localização restaurada (Jardim)");
            Verificar(p.Jogador.VidaAtual == 7, "HP restaurado (7)");
            Verificar(p.Jogador.Ouro == 42, "ouro restaurado (42)");
            Verificar(p.Jogador.PontosExperiencia == 150, "XP restaurado (150)");
            Verificar(p.Jogador.Level == 3, "level restaurado (3, derivado do XP)");
            Verificar(p.Jogador.Forca == 7 && p.Jogador.Agilidade == 6 && p.Jogador.Vigor == 6 && p.Jogador.PontosDisponiveis == 2,
                "atributos restaurados, com os 2 pontos que faltavam distribuir");
            Verificar(p.ArmaSelecionada != null && p.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE,
                "arma selecionada restaurada (Porrete)");
            Verificar(TemItem(p, Mundo.ITEM_ID_POCAO_DE_CURA, 3), "quantidade de poções restaurada (1 da quest + 2)");
            Verificar(TemItem(p, Mundo.ITEM_ID_PORRETE, 2), "armas no inventário restauradas (1 da quest + 1)");
            Verificar(p.Jogador.QuestEstaCompletada(questJardim), "quest concluída restaurada");
            Verificar(!p.Jogador.TemEstaQuest(questCampos), "quest não recebida continua ausente");
            Verificar(p.MonstrosAtuais.Count == 2, "monstros vivos restaurados (2 Ratos)");
            Verificar(p.MonstrosAtuais[0].VidaAtual == 2, "HP individual do monstro ferido restaurado");
            Verificar(p.MonstrosAtuais[1].VidaAtual == 20, "monstro intacto restaurado com vida cheia");
            Verificar(p.MonstrosAtuais.TrueForAll(m => m.LootTable.Count > 0),
                "LootTable recriada dos templates do Mundo (não é persistida)");
        }
        finally
        {
            if (File.Exists(caminho))
                File.Delete(caminho);
        }

        Cabecalho("Save/Load: arquivo inexistente, corrompido e com ID inexistente");

        var p2 = NovaPartida();
        int localAntes = p2.Jogador.LocalAtual.ID;

        string caminhoFantasma = Path.Combine(Path.GetTempPath(), "motor_teste_save_" + Guid.NewGuid().ToString("N") + ".json");
        Verificar(!p2.Carregar(caminhoFantasma), "arquivo inexistente => carregar falha");
        Verificar(p2.Jogador.LocalAtual.ID == localAntes, "estado intacto após arquivo inexistente");

        string caminhoCorrompido = Path.Combine(Path.GetTempPath(), "motor_teste_save_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(caminhoCorrompido, "isto não é JSON válido {");
            Verificar(!p2.Carregar(caminhoCorrompido), "arquivo corrompido => carregar falha");
            Verificar(p2.Jogador.LocalAtual.ID == localAntes, "estado intacto após arquivo corrompido");

            // JSON válido, mas referenciando um local inexistente no Mundo
            File.WriteAllText(caminhoCorrompido,
                "{\"LocalId\": 999, \"VidaAtual\": 1, \"VidaMaxima\": 15, \"Ouro\": 0, " +
                "\"PontosExperiencia\": 0, \"ArmaId\": 1, \"RecebeuRecompensaPorrete\": false, " +
                "\"Inventario\": [], \"Quests\": [], \"Monstros\": []}");
            Verificar(!p2.Carregar(caminhoCorrompido), "JSON com local inexistente no Mundo => carregar falha");
            Verificar(p2.Jogador.LocalAtual.ID == localAntes, "estado intacto após save de versão incompatível");
        }
        finally
        {
            if (File.Exists(caminhoCorrompido))
                File.Delete(caminhoCorrompido);
        }
    }

    static void FalhasDeEscritaDoSave()
    {
        Cabecalho("Save: falhas de escrita não lançam exceção nem destroem o save anterior");

        string pasta = Path.Combine(Path.GetTempPath(), "motor_teste_save_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        try
        {
            var p = NovaPartida();

            Verificar(!p.Salvar(Path.Combine(pasta, "inexistente", "save.json")), "diretório inexistente => salvar falha");

            // O destino é um diretório: o sistema nega o acesso
            string ocupado = Path.Combine(pasta, "ocupado");
            Directory.CreateDirectory(ocupado);
            Verificar(!p.Salvar(ocupado), "acesso negado ao destino => salvar falha");

            // Escrita interrompida (o temporário não pode ser criado)
            string caminho = Path.Combine(pasta, "save.json");
            p.Jogador.Ouro = 42;
            Verificar(p.Salvar(caminho), "save inicial gravado");
            Verificar(!File.Exists(caminho + ".tmp"), "salvar não deixa arquivo temporário");
            Directory.CreateDirectory(caminho + ".tmp");
            p.Jogador.Ouro = 99;
            Verificar(!p.Salvar(caminho), "escrita interrompida => salvar falha");
            Verificar(p.Carregar(caminho) && p.Jogador.Ouro == 42, "o save anterior continua íntegro após a falha");
        }
        finally
        {
            Directory.Delete(pasta, true);
        }
    }

    static void RegrasDeLevelEAtributos()
    {
        Cabecalho("Level, atributos e estatísticas derivadas");

        var p = NovaPartida();
        var j = p.Jogador;
        var porrete = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);
        var faca = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA);

        bool curva = true;
        for (int level = 2; level <= 100; level++)
        {
            j.PontosExperiencia = Jogador.ExperienciaParaLevel(level) - 1;
            curva &= j.Level == level - 1;
            j.PontosExperiencia++;
            curva &= j.Level == level;
        }
        Verificar(curva, "o level muda exatamente na experiência prevista (levels 2 a 100)");
        Verificar(Jogador.ExperienciaParaLevel(2) == 50 && Jogador.ExperienciaParaLevel(3) == 150 && Jogador.ExperienciaParaLevel(4) == 300,
            "cada level custa 50 a mais que o anterior (50, 150, 300)");

        j.PontosExperiencia = 0;
        Verificar(j.PontosDisponiveis == 0, "level 1: nenhum ponto");
        p.DistribuirPonto(Atributo.Forca);
        Verificar(j.Forca == 5, "sem pontos, nada muda");

        j.PontosExperiencia = 150;   // level 3: 6 pontos
        Verificar(j.PontosDisponiveis == 6, "3 pontos por level acima do primeiro");
        Verificar(j.VidaMaximaEfetiva == 60, "vida máxima: +5 por level");

        var danoAntes = j.DanoCom(porrete);
        var danoFaca = j.DanoCom(faca);
        double ritmo = j.IntervaloCom(porrete);
        p.DistribuirPonto(Atributo.Forca);
        p.DistribuirPonto(Atributo.Forca);
        Verificar(j.DanoCom(porrete).Maximo > danoAntes.Maximo && j.DanoCom(faca) == danoFaca, "Força aumenta o dano do Porrete, não o da Faca");
        Verificar(j.IntervaloCom(porrete) == ritmo, "Força não muda o ritmo");

        int critico = j.CriticoCom(faca);
        p.DistribuirPonto(Atributo.Agilidade);
        p.DistribuirPonto(Atributo.Agilidade);
        Verificar(j.IntervaloCom(porrete) < ritmo && j.CriticoCom(faca) == critico + 2, "Agilidade acelera o golpe e aumenta o crítico");
        Verificar(j.CriticoCom(faca) == j.CriticoCom(porrete) + 10, "a Faca de Caça tem crítico próprio (+10%)");

        j.VidaAtual = 20;
        p.DistribuirPonto(Atributo.Vigor);
        Verificar(j.VidaMaximaEfetiva == 65 && j.VidaAtual == 25, "Vigor aumenta a vida máxima, e o ganho já vem cheio");
        p.DistribuirPonto(Atributo.Vigor);
        var msgs = p.DistribuirPonto(Atributo.Vigor);
        Verificar(j.Vigor == 7 && j.PontosDisponiveis == 0 && msgs.Any(m => m.Contains("não tem pontos")), "não se gasta mais do que se tem");

        // Subir de level enche a vida
        var p2 = NovaPartida();
        IrParaJardim(p2);
        p2.Jogador.PontosExperiencia = 45;
        p2.Jogador.VidaAtual = 3;
        p2.MonstrosAtuais[0].VidaAtual = 1;
        p2.AtaqueDoJogador(p2.ArmaSelecionada, p2.MonstrosAtuais[0]);
        Verificar(p2.Jogador.Level == 2 && p2.Jogador.VidaAtual == 55, "subir de level enche a vida (55)");
    }

    static void RegrasDeAlvosPorGolpe()
    {
        Cabecalho("Alvos por golpe: a arma limita quantos são atingidos");

        foreach (var (id, esperado) in new[] { (Mundo.ITEM_ID_FACA_DE_CACA, 1), (Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 2), (Mundo.ITEM_ID_PORRETE, 3) })
        {
            var p = NovaPartida();
            IrParaJardim(p);
            foreach (var m in p.MonstrosAtuais)
                m.VidaAtual = 1000;
            var alvos = p.MonstrosAtuais.ToArray();
            p.AtaqueDoJogador((Arma)Mundo.ItemPorID(id), alvos);
            Verificar(alvos.Count(m => m.VidaAtual < 1000) == esperado && alvos.Take(esperado).All(m => m.VidaAtual < 1000),
                $"{Mundo.ItemPorID(id).Nome}: atinge {esperado}, a partir do primeiro");
        }

        var p2 = NovaPartida();
        IrParaJardim(p2);
        foreach (var m in p2.MonstrosAtuais)
            m.VidaAtual = 1;
        p2.AtaqueDoJogador((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE), p2.MonstrosAtuais.ToArray());
        Verificar(p2.MonstrosAtuais.Count == 0 && p2.Jogador.PontosExperiencia == 24 && TemItem(p2, Mundo.ITEM_ID_CAUDA_DE_RATO, 3),
            "um golpe derruba os três, com XP e a cauda garantida de cada um");
    }

    static void RegrasDoComercio()
    {
        Cabecalho("Comércio: comprar, vender e redistribuir pontos");

        var p = NovaPartida();
        var j = p.Jogador;
        var pocao = Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
        var faca = Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA);
        var cauda = Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO);

        j.Ouro = 1000;
        p.Comprar(pocao);
        Verificar(j.Ouro == 1000 && !TemItem(p, pocao.ID, 1), "sem loja no local, nada se compra");

        IrParaCabana(p);
        p.Comprar(faca);
        Verificar(j.Ouro == 1000, "a alquimista não vende a Faca");
        p.Comprar(pocao);
        p.Comprar(pocao);
        Verificar(j.Ouro == 970 && TemItem(p, pocao.ID, 2), "duas poções por 30 de ouro");
        j.Ouro = 14;
        var msgs = p.Comprar(pocao);
        Verificar(j.Ouro == 14 && TemItem(p, pocao.ID, 2) && msgs.Any(m => m.Contains("Ouro insuficiente")), "ouro insuficiente => não compra");

        // Vender: a quest do Jardim está aberta e reserva 3 caudas
        for (int i = 0; i < 5; i++)
            j.AdicioneItemAoInventario(cauda);
        p.VenderLembrancas();
        Verificar(TemItem(p, cauda.ID, 5), "a alquimista não compra lembranças");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.VenderLembrancas();
        Verificar(TemItem(p, cauda.ID, 3) && j.Ouro == 18, "vende as que sobram e guarda as 3 da quest");
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        p.VenderLembrancas();
        Verificar(TemItem(p, cauda.ID, 3) && j.Ouro == 18, "as da quest não são vendidas");
        Verificar(TemItem(p, Mundo.ITEM_ID_PASSE_AVENTUREIRO, 1) && TemItem(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 1) && TemItem(p, pocao.ID, 2) && j.Ouro == 18,
            "passe, armas e poções não se vendem");

        j.Ouro = 200;
        p.Comprar(faca);
        msgs = p.Comprar(faca);
        Verificar(j.Ouro == 120 && TemItem(p, faca.ID, 1) && msgs.Any(m => m.Contains("já tem")), "a Faca se compra uma vez só");

        // Redistribuir: só na Cabana, por 10 de ouro por level
        j.PontosExperiencia = 50;
        p.DistribuirPonto(Atributo.Vigor);
        p.DistribuirPonto(Atributo.Vigor);
        j.VidaAtual = j.VidaMaximaEfetiva;
        p.RedistribuirPontos();
        Verificar(j.Vigor == 7 && j.Ouro == 120, "fora da Cabana os pontos não voltam");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS)); // com 3 caudas: conclui a quest
        int ouro = j.Ouro, preco = p.PrecoRedistribuicao, level = j.Level;
        p.RedistribuirPontos();
        Verificar(j.Vigor == 5 && j.PontosDisponiveis == (level - 1) * 3 && j.Ouro == ouro - preco && preco == 10 * level, "os pontos voltam pelo preço do level");
        Verificar(j.VidaAtual == j.VidaMaximaEfetiva, "a vida não passa da nova máxima");
        p.RedistribuirPontos();
        Verificar(j.Ouro == ouro - preco, "sem pontos distribuídos, nada é cobrado");
        p.DistribuirPonto(Atributo.Forca);
        j.Ouro = 1;
        p.RedistribuirPontos();
        Verificar(j.Forca == 6 && j.Ouro == 1, "sem ouro, os pontos ficam");
    }

    static void MigracaoDoSaveAlpha()
    {
        Cabecalho("Save: migração da v0.1.0-alpha, versões futuras e distribuição inválida");

        string pasta = Path.Combine(Path.GetTempPath(), "motor_teste_save_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        try
        {
            string caminho = Path.Combine(pasta, "save.json");
            // Como a v0.1.0-alpha gravava: sem versão nem atributos
            string alpha = "{\"LocalId\": 9, \"VidaAtual\": 9, \"VidaMaxima\": 15, \"Ouro\": 130, \"PontosExperiencia\": 150, " +
                "\"ArmaId\": 6, \"RecebeuRecompensaPorrete\": true, " +
                "\"Inventario\": [{\"ItemId\": 1, \"Quantidade\": 1}, {\"ItemId\": 6, \"Quantidade\": 1}, {\"ItemId\": 10, \"Quantidade\": 1}], " +
                "\"Quests\": [{\"QuestId\": 1, \"Completado\": true}, {\"QuestId\": 2, \"Completado\": true}], " +
                "\"Monstros\": [{\"MonstroId\": 3, \"VidaAtual\": 5}]}";
            File.WriteAllText(caminho, alpha);

            var p = NovaPartida();
            var j = p.Jogador;
            Verificar(p.Carregar(caminho), "save da alpha é aceito");
            Verificar(File.ReadAllText(caminho) == alpha, "carregar não altera o arquivo");
            Verificar(j.LocalAtual.ID == Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS && j.Ouro == 130 && p.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE
                && TemItem(p, Mundo.ITEM_ID_PASSE_AVENTUREIRO, 1) && j.Quests.Count(q => q.Completado) == 2, "local, ouro, arma, itens e quests mantidos");
            Verificar(j.Level == 3 && j.PontosDisponiveis == 6 && j.Forca == 5, "level não diminui, e os pontos dele ficam livres");
            Verificar(j.VidaMaximaEfetiva == 60 && j.VidaAtual == 32, "a vida mantém a proporção (9/17 => 32/60)");
            Verificar(p.MonstrosAtuais.Count == 1 && p.MonstrosAtuais[0].VidaAtual == 150, "a Aranha ferida mantém a proporção (5/10 => 150/300)");

            // Um level alto na regra antiga continua o mesmo na nova
            File.WriteAllText(caminho, alpha.Replace("\"PontosExperiencia\": 150", "\"PontosExperiencia\": 1000"));
            Verificar(p.Carregar(caminho) && j.Level == 11, "1000 de experiência (level 11 na alpha) continua level 11");

            // No teto de experiência, o que se salva continua carregando
            File.WriteAllText(caminho, alpha.Replace("\"PontosExperiencia\": 150", "\"PontosExperiencia\": 20000"));
            Verificar(p.Carregar(caminho) && p.Salvar(caminho) && p.Carregar(caminho) && j.Level == 200, "experiência altíssima da alpha: migra, salva e carrega");
            j.VidaAtual = j.VidaMaximaEfetiva;
            p.MonstrosAtuais[0].VidaAtual = 1;
            p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
            Verificar(j.PontosExperiencia == Jogador.ExperienciaMaxima && p.Salvar(caminho) && p.Carregar(caminho), "a experiência para no teto, e o save continua válido");
            File.Delete(caminho + ".v1");

            // Salvar por cima guarda uma cópia do arquivo antigo, uma vez só
            File.WriteAllText(caminho, alpha);
            p.Carregar(caminho);
            Verificar(p.Salvar(caminho) && File.ReadAllText(caminho + ".v1") == alpha, "salvar por cima guarda o save da alpha em .v1");
            p.DistribuirPonto(Atributo.Vigor);
            int vida = j.VidaAtual;
            Verificar(p.Salvar(caminho) && File.ReadAllText(caminho + ".v1") == alpha, "novos saves não mexem na cópia");
            Verificar(p.Carregar(caminho) && j.VidaAtual == vida && j.Vigor == 6 && j.PontosExperiencia == 150, "o save novo não é migrado de novo");

            string atual = File.ReadAllText(caminho);
            File.WriteAllText(caminho, atual.Replace("\"Versao\": 2", "\"Versao\": 3"));
            Verificar(!p.Carregar(caminho), "save de uma versão futura é recusado");
            File.WriteAllText(caminho, atual.Replace("\"PontosExperiencia\": 150", "\"PontosExperiencia\": -5"));
            Verificar(!p.Carregar(caminho) && j.Vigor == 6, "experiência negativa é recusada, sem alterar a partida");
            foreach (string vigor in new[] { "500", "-3", "2147483647" })
            {
                File.WriteAllText(caminho, atual.Replace("\"Vigor\": 6", "\"Vigor\": " + vigor));
                Verificar(p.Carregar(caminho) && j.Vigor == 5 && j.PontosDisponiveis == 6 && j.VidaAtual <= j.VidaMaximaEfetiva,
                    $"distribuição impossível (Vigor {vigor}) => os pontos voltam, o save abre");
            }
        }
        finally
        {
            Directory.Delete(pasta, true);
        }
    }

    // Fase 16-B: o menu precisa saber por que um save não abre
    static void SituacaoDoSave()
    {
        Cabecalho("Save: situação do arquivo e progresso não salvo");
        string pasta = Path.Combine(Path.GetTempPath(), "aventura_situacao_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        string caminho = Path.Combine(pasta, "save.json");
        Salvamento.Situacao Examina() => Salvamento.Examinar(caminho, out _);
        try
        {
            Verificar(Examina() == Salvamento.Situacao.Ausente, "sem arquivo => ausente");
            Verificar(Salvamento.Examinar(Path.Combine(pasta, "nao", "existe.json"), out _) == Salvamento.Situacao.Ausente, "sem a pasta => ausente");

            var p = new Partida();
            p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
            p.Salvar(caminho);
            Verificar(Salvamento.Examinar(caminho, out var estado) == Salvamento.Situacao.Valido && estado.LocalId == Mundo.LOCAL_ID_CASA, "save íntegro => válido, com o estado");

            string valido = File.ReadAllText(caminho);
            using (new FileStream(caminho, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Verificar(Examina() == Salvamento.Situacao.SemAcesso, "arquivo preso por outro programa => sem acesso");
            File.WriteAllText(caminho, valido.Replace("\"Versao\": 2", "\"Versao\": 99"));
            Verificar(Examina() == Salvamento.Situacao.VersaoFutura, "versão futura => reconhecida");
            foreach (string ruim in new[] { "", "null", "{", "[]", valido.Replace("\"Quests\": []", "\"Quests\": [null]"), valido.Replace("\"Monstros\": []", "\"Monstros\": [null]"), valido.Replace("\"Monstros\": []", "\"Monstros\": null") })
            {
                File.WriteAllText(caminho, ruim);
                Verificar(Salvamento.Examinar(caminho, out estado) == Salvamento.Situacao.Corrompido && estado == null && !p.Carregar(caminho), $"conteúdo estragado ({ruim.Length} letras) => corrompido, sem exceção");
            }

            string antes = Salvamento.ParaTexto(p);
            Verificar(antes == Salvamento.ParaTexto(p), "sem jogar, o texto do estado não muda");
            p.Jogador.Ouro++;
            Verificar(antes != Salvamento.ParaTexto(p), "qualquer progresso muda o texto do estado");
        }
        finally
        {
            Directory.Delete(pasta, true);
        }
    }

    static void RegrasDosProjeteis()
    {
        Cabecalho("Projéteis dos monstros");
        var p = NovaPartida();
        IrParaJardim(p);
        var rato = p.MonstrosAtuais[0];
        var outro = p.MonstrosAtuais[1];
        int vida = p.Jogador.VidaAtual;

        var disparo = p.Disparar(rato);
        Verificar(disparo != null && disparo.Autor == rato && p.Jogador.VidaAtual == vida, "disparar não causa dano por si");
        var msgs = p.AcertoDoDisparo(disparo);
        Verificar(vida - p.Jogador.VidaAtual is >= 4 and <= 6 && msgs.Count == 1 && msgs[0].Contains("Rato"), "o acerto causa o dano do autor");
        vida = p.Jogador.VidaAtual;
        Verificar(p.AcertoDoDisparo(disparo).Count == 0 && p.Jogador.VidaAtual == vida, "um disparo só acerta uma vez");

        disparo = p.Disparar(rato);
        p.DisparoPerdido(disparo);
        Verificar(p.AcertoDoDisparo(disparo).Count == 0 && p.Jogador.VidaAtual == vida, "disparo perdido não causa dano");

        disparo = p.Disparar(rato);
        rato.VidaAtual = 1;
        p.AtaqueDoJogador(p.ArmaSelecionada, rato);
        Verificar(!p.MonstrosAtuais.Contains(rato) && p.AcertoDoDisparo(disparo).Count == 1 && p.Jogador.VidaAtual < vida, "o que já foi lançado ainda fere depois que o autor morre");
        Verificar(p.Disparar(rato) == null && p.Disparar(null) == null, "quem está fora da luta não dispara");

        vida = p.Jogador.VidaAtual;
        disparo = p.Disparar(outro);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(p.AcertoDoDisparo(disparo).Count == 0 && p.Jogador.VidaAtual == vida, "trocar de local encerra os disparos");

        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        string caminho = Path.GetTempFileName();
        p.Salvar(caminho);
        disparo = p.Disparar(p.MonstrosAtuais[0]);
        Verificar(p.Carregar(caminho) && p.AcertoDoDisparo(disparo).Count == 0 && p.Jogador.VidaAtual == vida, "carregar encerra os disparos");
        File.Delete(caminho);

        disparo = p.Disparar(p.MonstrosAtuais[0]);
        var tardio = p.Disparar(p.MonstrosAtuais[1]);
        p.Jogador.VidaAtual = 1;
        p.Jogador.Ouro = 100;
        p.AcertoDoDisparo(disparo);
        Verificar(p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA && p.Jogador.Ouro == 75 && p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "um disparo mata pela mesma regra de morte");
        Verificar(p.AcertoDoDisparo(tardio).Count == 0 && p.Jogador.VidaAtual == p.Jogador.VidaMaximaEfetiva, "depois da morte, o disparo que sobrou não faz nada");
    }

    static void FeitoDaAranha()
    {
        Cabecalho("A vitória sobre a Aranha é do jogador, e não do saque");
        string caminho = Path.GetTempFileName();
        var p = NovaPartida();
        p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        foreach (int id in new[] { Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_POSTO_DE_GUARDA, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS })
            p.MoverPara(Mundo.LocalPorID(id));
        Verificar(!p.Jogador.DerrotouAranha, "antes da luta, nenhum feito");
        p.MonstrosAtuais[0].VidaAtual = 1;
        p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
        Verificar(p.Jogador.DerrotouAranha, "derrotar a Aranha fica registrado");
        p.Salvar(caminho);
        string comSaque = File.ReadAllText(caminho);

        foreach (int id in new[] { Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_POSTO_DE_GUARDA, Mundo.LOCAL_ID_PRACA })
            p.MoverPara(Mundo.LocalPorID(id));
        p.VenderLembrancas();
        Verificar(TemItem(p, Mundo.ITEM_ID_PRESA_DE_ARANHA, 0) && p.Jogador.DerrotouAranha, "vender a presa não apaga o feito");
        p.Salvar(caminho);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && q.Jogador.DerrotouAranha, "o feito volta com o save, sem o saque");

        string semCampo = comSaque.Replace("  \"DerrotouAranha\": true,", "");
        File.WriteAllText(caminho, semCampo);
        q = NovaPartida();
        Verificar(semCampo != comSaque && q.Carregar(caminho) && q.Jogador.DerrotouAranha, "save da v0.2.0-alpha com o saque: o feito é reconhecido");
        NovaPartida().Salvar(caminho);
        File.WriteAllText(caminho, File.ReadAllText(caminho).Replace("  \"DerrotouAranha\": false,", ""));
        Verificar(q.Carregar(caminho) && !q.Jogador.DerrotouAranha, "save da v0.2.0-alpha sem o saque: nenhum feito");
        File.Delete(caminho);
    }

    static void SorteioSemeado()
    {
        Cabecalho("Sorteio com semente");
        List<int> Sorteia() { GeradorNumeroAleatorio.Semear(7); return Enumerable.Range(0, 20).Select(_ => GeradorNumeroAleatorio.NumeroEntre(1, 1000)).ToList(); }
        Verificar(Sorteia().SequenceEqual(Sorteia()), "a mesma semente repete a sequência");
        GeradorNumeroAleatorio.Semear(null);
    }

    static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        CenarioPorreteOrdem1();
        CenarioPorreteOrdem2();
        CenarioPorreteParcial();
        RegrasIniciaisEGates();
        RegrasCombate();
        RegrasCritico();
        RegrasLootVazioEPoacao();
        RegrasMorte();
        RegrasAtaqueDoMonstro();
        RegrasArmaSelecionada();
        RegrasPocaoSemPoção();
        RegrasMultiplosMonstros();
        CenarioSalvamento();
        FalhasDeEscritaDoSave();
        RegrasDeLevelEAtributos();
        RegrasDeAlvosPorGolpe();
        RegrasDoComercio();
        MigracaoDoSaveAlpha();
        SituacaoDoSave();
        RegrasDosProjeteis();
        FeitoDaAranha();
        SorteioSemeado();

        Console.WriteLine();
        Console.WriteLine(_falhas == 0 ? "TODOS OS TESTES PASSARAM" : _falhas + " TESTE(S) FALHARAM");
        return _falhas == 0 ? 0 : 1;
    }
}
