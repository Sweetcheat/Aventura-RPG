using System;
using System.Collections.Generic;
using System.Linq;
using Motor;

/*  Simula a jornada normal com as regras reais do Motor (BALANCEAMENTO.md):
    personagem novo, as duas quests e a Aranha, sem recursos inflados.
    Uso: dotnet run -c Release --project ferramentas/balanceamento

    O tempo imita o combate do jogo: cada inimigo ataca 1 s depois de o jogador
    entrar no alcance e a cada 1 s (Inimigo2D.AtaqueCooldown); o jogador dá o
    primeiro golpe após a hesitação e segue no seu ritmo. Sem deslocamento nem
    fuga; no Jardim, os três Ratos atacam juntos (o pior caso). */

const int Jornadas = 4000;
double[] ritmos = { 1.0, 1.5, 2.5, 4.0 };
double[] hesitacoes = { 0.15, 0.5, 1.1 };

Console.WriteLine("hesitação golpes/s | mortes: Jardim Lavoura | visitas XP (mín-máx) nível 1 ouro poções | Aranha: 1ª tentativa, mortes");
foreach (double hesitacao in hesitacoes)
    foreach (double ritmo in ritmos)
        Console.WriteLine(Jornada(hesitacao, ritmo));

Console.WriteLine("\nSó a Aranha, com a vida cheia: vitórias (%) por ritmo, hesitação de 0,5 s");
foreach (var (nivel, arma, pocoes) in new[] { (1, Mundo.ITEM_ID_ESPADA_ENFERRUJADA, 0), (1, Mundo.ITEM_ID_PORRETE, 0),
        (1, Mundo.ITEM_ID_PORRETE, 1), (2, Mundo.ITEM_ID_PORRETE, 1), (3, Mundo.ITEM_ID_PORRETE, 1), (5, Mundo.ITEM_ID_PORRETE, 1) })
{
    var vitorias = ritmos.Select(ritmo => 100.0 * Enumerable.Range(0, Jornadas).Count(_ =>
    {
        var partida = new Partida();
        partida.Jogador.PontosExperiencia = (nivel - 1) * 100;
        partida.Jogador.VidaAtual = partida.Jogador.VidaMaximaEfetiva;
        partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        for (int i = 0; i < pocoes; i++)
            partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        partida.SelecionarArma((Arma)Mundo.ItemPorID(arma));
        partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS));
        return Luta(partida, 0.5, ritmo, true);
    }) / Jornadas);
    Console.WriteLine($"nível {nivel}, {Mundo.ItemPorID(arma).Nome}, {pocoes} poção: {string.Join("  ", vitorias.Select(v => $"{v:0}"))}");
}

static string Jornada(double hesitacao, double ritmo)
{
    var linhas = new List<(int Jardim, int Lavoura, int Visitas, int Xp, int Nivel, int Ouro, int Pocoes, int Aranha)>();
    for (int n = 0; n < Jornadas; n++)
    {
        var partida = new Partida();
        var jogador = partida.Jogador;
        void Vai(params int[] locais) { foreach (int id in locais) partida.MoverPara(Mundo.LocalPorID(id)); }
        int visitas = 0;

        // Vai e volta entre quem dá a quest e a área dos monstros até concluir;
        // passa na Casa para se curar quando morre ou está fraco
        int Quest(int questId, int doador, int area, int vidaMinima)
        {
            int mortes = 0;
            Vai(Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, doador);
            while (!jogador.QuestEstaCompletada(Mundo.QuestPorID(questId)))
            {
                Vai(area);
                visitas++;
                if (!Luta(partida, hesitacao, ritmo, false))
                    mortes++;
                else
                {
                    Vai(doador);
                    if (jogador.VidaAtual > vidaMinima)
                        continue;
                    Vai(Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA);
                }
                Vai(Mundo.LOCAL_ID_PRACA, doador);
            }
            return mortes;
        }

        int jardim = Quest(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, 9);
        int lavoura = Quest(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES, Mundo.LOCAL_ID_CASA_DA_FAZENDA, Mundo.LOCAL_ID_AREA_DOS_CAMPONESES, 5);
        partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
        int pocoes = jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0;
        var antes = (jogador.PontosExperiencia, jogador.Level, jogador.Ouro);

        int aranha = -1;
        do
        {
            aranha++;
            Vai(Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_POSTO_DE_GUARDA, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
        } while (!Luta(partida, hesitacao, ritmo, true));
        linhas.Add((jardim, lavoura, visitas, antes.PontosExperiencia, antes.Level, antes.Ouro, pocoes, aranha));
    }

    return $"{hesitacao,8:0.00}s {ritmo,8:0.0} | {linhas.Average(l => l.Jardim),14:0.00} {linhas.Average(l => l.Lavoura),7:0.00} | " +
           $"{linhas.Average(l => l.Visitas):0.0} {linhas.Average(l => l.Xp):0} ({linhas.Min(l => l.Xp)}-{linhas.Max(l => l.Xp)}) " +
           $"{100.0 * linhas.Count(l => l.Nivel == 1) / Jornadas:0}% {linhas.Average(l => l.Ouro):0} {linhas.Average(l => l.Pocoes):0} | " +
           $"{100.0 * linhas.Count(l => l.Aranha == 0) / Jornadas:0}% {linhas.Average(l => l.Aranha):0.00}";
}

// Luta contra todos os monstros do local; falso = o jogador morreu
static bool Luta(Partida partida, double hesitacao, double ritmo, bool usaPocao)
{
    var local = partida.Jogador.LocalAtual;
    double golpe = hesitacao, bote = 1.0;
    while (partida.MonstrosAtuais.Count > 0)
    {
        if (golpe <= bote)
        {
            partida.AtaqueDoJogador(partida.ArmaSelecionada, partida.MonstrosAtuais[0]);
            golpe += 1 / ritmo;
            continue;
        }

        bote += 1.0;
        foreach (var monstro in partida.MonstrosAtuais.ToList())
        {
            partida.AtaqueDoMonstro(monstro);
            if (!ReferenceEquals(partida.Jogador.LocalAtual, local))
                return false;
            if (usaPocao && partida.Jogador.VidaAtual <= 5)
                partida.UsarPocao((PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        }
    }
    return true;
}
