using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Motor;

/*  Simula o Prólogo com as regras reais do Motor (BALANCEAMENTO.md): personagem
    novo, as duas quests e a Aranha, sem recursos inflados.
    Uso: dotnet run -c Release --project ferramentas/balanceamento [-- segundos entre poções [% da poção comum]]

    O tempo imita o combate do jogo: o jogador golpeia no intervalo da arma, e
    cada inimigo ataca no seu, com aviso. "Esquiva" é a parte dos avisos a que o
    jogador reage a tempo; sair do alcance custa 0,5 s sem golpear. Não simula
    deslocamento. No Jardim e na Lavoura, os três inimigos chegam com 1,5 s de
    diferença entre si, e um golpe largo pega os vizinhos em metade das vezes. */

const int Jornadas = 2000;
const double CustoDaEsquiva = 0.5;
double? espera = args.Length > 0 ? double.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : null;

var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
var porrete = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);
var faca = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA);
var pocao = (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
if (args.Length > 1)
    pocao.PorcentagemCura = int.Parse(args[1]);

var builds = new (string Nome, Arma Arma, Atributo[] Pontos)[]
{
    ("sem pontos", porrete, Array.Empty<Atributo>()),
    ("Esmagador", porrete, new[] { Atributo.Forca, Atributo.Forca, Atributo.Vigor }),
    ("Lâmina veloz", faca, new[] { Atributo.Agilidade, Atributo.Agilidade, Atributo.Vigor }),
    ("Resistente", porrete, new[] { Atributo.Vigor, Atributo.Vigor, Atributo.Vigor }),
    ("Equilibrado", espada, new[] { Atributo.Forca, Atributo.Agilidade, Atributo.Vigor }),
};

Console.WriteLine("Jornada (médias): mortes no Jardim e na Lavoura; na Aranha, level, ouro ganho e poções; vitória na 1ª tentativa e duração");
foreach (double esquiva in new[] { 0.0, 0.3, 0.6, 0.8 })
    foreach (var build in builds)
    {
        var r = Enumerable.Range(0, Jornadas).AsParallel().Select(_ => Jornada(build.Arma, build.Pontos, esquiva)).ToList();
        Console.WriteLine($"esquiva {esquiva * 100,3:0}% {build.Nome,-13}| {r.Average(x => x.Jardim):0.00} {r.Average(x => x.Lavoura):0.00} | visitas {r.Average(x => x.Visitas):0.0} | " +
            $"level {r.Average(x => x.Level):0.0} ouro {r.Average(x => x.Ouro):0} poções {r.Average(x => x.Pocoes):0.0} | " +
            $"{100.0 * r.Count(x => x.Aranha == 0) / Jornadas,3:0}% {r.Average(x => x.Duracao):0} s | level final {r.Average(x => x.LevelFinal):0.0}");
    }

Console.WriteLine("\nQuanto o farm resgata: vitória na Aranha (%) por nível, com 3 poções, sem esquivar e esquivando 30%");
foreach (var build in builds)
    Console.WriteLine($"{build.Nome,-13}" + string.Join("", new[] { 3, 4, 5, 6, 8 }.Select(level =>
        $"  L{level}: " + string.Join("/", new[] { 0.0, 0.3 }.Select(esquiva =>
        {
            int vitorias = Enumerable.Range(0, Jornadas).AsParallel().Count(_ =>
            {
                var partida = new Partida();
                Prepara(partida.Jogador, build.Pontos, level);
                partida.Jogador.VidaAtual = partida.Jogador.VidaMaximaEfetiva;
                partida.Jogador.AdicioneItemAoInventario(build.Arma);
                partida.SelecionarArma(build.Arma);
                for (int i = 0; i < 3; i++)
                    partida.Jogador.AdicioneItemAoInventario(pocao);
                partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS));
                return Luta(partida, esquiva, true, out double _);
            });
            return $"{100.0 * vitorias / Jornadas,3:0}";
        })))));

Console.WriteLine("\nPoder: dano por segundo num alvo e golpes para derrubar um Rato e uma Cobra, com os pontos da build");
foreach (var build in builds)
    Console.WriteLine($"{build.Nome,-13}" + string.Join("", new[] { 1, 3, 5, 8, 12 }.Select(level =>
    {
        var jogador = new Partida().Jogador;
        Prepara(jogador, build.Pontos, level);
        var (minimo, maximo) = jogador.DanoCom(build.Arma);
        double Golpes(int id) => Math.Ceiling(Mundo.MonstroPorID(id).VidaMaxima / ((minimo + maximo) / 2.0));
        return $"  L{level}: {jogador.DanoPorSegundoCom(build.Arma),4:0} {Golpes(Mundo.MONSTRO_ID_RATO)}/{Golpes(Mundo.MONSTRO_ID_COBRA)} vida {jogador.VidaMaximaEfetiva}";
    })));

// A longo prazo, com 2 pontos de 3 no atributo da arma (ou 1 em cada, nas misturas) e o resto em Vigor. Os
// feitiços: quanto somam por segundo enquanto há mana, e por quantos segundos ela os paga
Console.WriteLine("\nNíveis altos: dano por segundo num alvo (com o Orbe, enquanto dura a mana) e vida");
foreach (var (nome, id, pontos) in new[]
{
    ("Força, Maça da guarda", Mundo.ITEM_ID_MACA_DA_GUARDA, new[] { Atributo.Forca, Atributo.Forca, Atributo.Vigor }),
    ("Agilidade, Punhal de vidro", Mundo.ITEM_ID_PUNHAL_DE_VIDRO, new[] { Atributo.Agilidade, Atributo.Agilidade, Atributo.Vigor }),
    ("Agilidade, Arco da Sentinela", Mundo.ITEM_ID_ARCO_DA_SENTINELA, new[] { Atributo.Agilidade, Atributo.Agilidade, Atributo.Vigor }),
    ("Inteligência, Cajado de espelhos", Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, new[] { Atributo.Inteligencia, Atributo.Inteligencia, Atributo.Vigor }),
    ("Inteligência, Cana do vidreiro", Mundo.ITEM_ID_CANA_DO_VIDREIRO, new[] { Atributo.Inteligencia, Atributo.Inteligencia, Atributo.Vigor }),
    ("Int. e Vigor, Cana", Mundo.ITEM_ID_CANA_DO_VIDREIRO, new[] { Atributo.Inteligencia, Atributo.Vigor, Atributo.Vigor }),
    ("Força e Int., Cana", Mundo.ITEM_ID_CANA_DO_VIDREIRO, new[] { Atributo.Inteligencia, Atributo.Forca, Atributo.Vigor }),
    ("Força e Int., Maça", Mundo.ITEM_ID_MACA_DA_GUARDA, new[] { Atributo.Inteligencia, Atributo.Forca, Atributo.Vigor }),
    ("Agi. e Int., Cana", Mundo.ITEM_ID_CANA_DO_VIDREIRO, new[] { Atributo.Inteligencia, Atributo.Agilidade, Atributo.Vigor }),
    ("Agi. e Int., Punhal", Mundo.ITEM_ID_PUNHAL_DE_VIDRO, new[] { Atributo.Inteligencia, Atributo.Agilidade, Atributo.Vigor }),
})
    Tabela(nome, id, pontos);

Console.WriteLine();
Console.WriteLine("As vestimentas (Fase 22-B.1-B): Inteligência, Cana do vidreiro, com cada uma");
foreach (var veste in Mundo.Itens.OfType<Armadura>().Where(a => a.Slot == Slot.Torso && a.ForcaExigida + a.AgilidadeExigida == 0))
    Tabela(veste.Nome, Mundo.ITEM_ID_CANA_DO_VIDREIRO, new[] { Atributo.Inteligencia, Atributo.Inteligencia, Atributo.Vigor }, veste);

static void Tabela(string nome, int id, Atributo[] pontos, Armadura veste = null) =>
    Console.WriteLine($"{nome,-33}" + string.Join("", new[] { 10, 15, 20, 30 }.Select(level =>
    {
        var (arma, orbe) = ((Arma)Mundo.ItemPorID(id), Mundo.HabilidadePorID(Mundo.HABILIDADE_ID_ORBE_ARCANO));
        var partida = new Partida();
        var jogador = partida.Jogador;
        Prepara(jogador, pontos, level);
        if (veste != null)
        {
            jogador.AdicioneItemAoInventario(veste);
            partida.Vestir(veste);
        }
        double dps = jogador.DanoPorSegundoCom(arma);
        string feitico = "";
        if (arma is Cajado)
        {
            var e = jogador.Com(orbe, arma);
            double ciclo = orbe.Recarga, gasto = orbe.Mana - jogador.ManaNatural * new Partida().ManaPorSegundoGolpeando * (100 + jogador.Retorno) / 100 * (ciclo - e.Preparo - e.Recuperacao);
            double soma = (e.DanoMinimo + e.DanoMaximo) / 2.0 * (1 + jogador.CriticoCom(arma) / 100.0) / ciclo + dps * (1 - (e.Preparo + e.Recuperacao) / ciclo);
            feitico = $"/{soma:0} por {(gasto > 0 ? $"{jogador.ManaMaxima / gasto * ciclo:0} s" : "sempre")}";
        }
        return $"  L{level}: {dps:0}{feitico} vida {jogador.VidaMaximaEfetiva}";
    })));

static void Prepara(Jogador jogador, Atributo[] pontos, int level)
{
    jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(level);
    for (int i = 0; pontos.Length > 0 && jogador.PontosDisponiveis > 0; i++)
        Soma(jogador, pontos[i % pontos.Length]);
}

static void Soma(Jogador jogador, Atributo atributo)
{
    if (atributo == Atributo.Forca) jogador.Forca++;
    else if (atributo == Atributo.Agilidade) jogador.Agilidade++;
    else if (atributo == Atributo.Inteligencia) jogador.Inteligencia++;
    else jogador.Vigor++;
}

Resultado Jornada(Arma armaDaBuild, Atributo[] pontos, double esquiva)
{
    var partida = new Partida();
    var jogador = partida.Jogador;
    var resultado = new Resultado();
    int gastos = 0;

    void Vai(params int[] locais)
    {
        foreach (int id in locais)
        {
            partida.MoverPara(Mundo.LocalPorID(id));
            while (pontos.Length > 0 && jogador.PontosDisponiveis > 0)
                partida.DistribuirPonto(pontos[gastos++ % pontos.Length]);
            // Na Praça: vende as lembranças e compra a arma da build
            if (id == Mundo.LOCAL_ID_PRACA)
            {
                // Quem precisa de ouro vende também os materiais, item a item
                int antes = jogador.Ouro;
                partida.VenderLembrancas();
                foreach (var item in jogador.Inventario.Select(ii => ii.Detalhes).Where(i => jogador.QuantidadeVendavel(i) > 0).ToList())
                    partida.Vender(item, jogador.QuantidadeVendavel(item));
                resultado.Ouro += jogador.Ouro - antes;
                if (armaDaBuild.Preco > 0)
                    partida.Comprar(armaDaBuild);
            }
            if (jogador.Inventario.Any(ii => ii.Detalhes.ID == armaDaBuild.ID))
                partida.SelecionarArma(armaDaBuild);
        }
    }

    // Vai e volta entre quem dá a quest e os monstros até concluir; passa na
    // Casa quando morre ou está com menos de metade da vida
    int Quest(int questId, int doador, int area)
    {
        int mortes = 0;
        Vai(Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, doador);
        while (!jogador.QuestEstaCompletada(Mundo.QuestPorID(questId)))
        {
            Vai(area);
            resultado.Visitas++;
            int antes = jogador.Ouro;
            if (!Luta(partida, esquiva, false, out _))
                mortes++;
            else
            {
                resultado.Ouro += jogador.Ouro - antes;
                Vai(doador);
                if (jogador.VidaAtual * 2 > jogador.VidaMaximaEfetiva)
                    continue;
                Vai(Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA);
            }
            Vai(Mundo.LOCAL_ID_PRACA, doador);
        }
        resultado.Ouro += Mundo.QuestPorID(questId).OuroRecompensa;
        return mortes;
    }

    resultado.Jardim = Quest(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
    resultado.Lavoura = Quest(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES, Mundo.LOCAL_ID_CASA_DA_FAZENDA, Mundo.LOCAL_ID_AREA_DOS_CAMPONESES);

    resultado.Aranha = -1;
    double duracao;
    bool venceu;
    do
    {
        // Prepara-se: vende, gasta o que sobrou em poções (até 3) e se cura
        Vai(Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        while (Pocoes(jogador) < 3 && jogador.Ouro >= pocao.Preco)
            partida.Comprar(pocao);
        if (++resultado.Aranha == 0)
            (resultado.Level, resultado.Pocoes) = (jogador.Level, Pocoes(jogador));
        Vai(Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_POSTO_DE_GUARDA, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
        venceu = Luta(partida, esquiva, true, out duracao);
        if (resultado.Aranha == 0)
            resultado.Duracao = duracao;
    } while (!venceu && resultado.Aranha < 50);
    resultado.LevelFinal = jogador.Level;
    return resultado;
}

static int Pocoes(Jogador jogador) => jogador.Inventario.FirstOrDefault(ii => ii.Detalhes is PocaoCura)?.Quantidade ?? 0;

// Luta contra todos os monstros do local; falso = o jogador morreu
bool Luta(Partida partida, double esquiva, bool usaPocao, out double tempo)
{
    var jogador = partida.Jogador;
    var local = jogador.LocalAtual;
    double golpe = 0.3, relogio = 0;
    tempo = 0;
    partida.EsperaDaPocao = espera ?? partida.EsperaDaPocao;
    partida.PassaTempo(60); // a caminhada até aqui
    var ataques = partida.MonstrosAtuais.Select((m, i) => (Monstro: m, Chega: i * 1.5)).ToDictionary(x => x.Monstro, x => x.Chega + x.Monstro.IntervaloAtaque * 0.5);
    var chegada = partida.MonstrosAtuais.Select((m, i) => (m, i * 1.5)).ToDictionary(x => x.m, x => x.Item2);
    while (partida.MonstrosAtuais.Count > 0)
    {
        var agressor = partida.MonstrosAtuais.MinBy(m => ataques[m]);
        double agora = Math.Min(golpe, ataques[agressor]);
        partida.PassaTempo(Math.Max(0, agora - relogio));
        relogio = Math.Max(relogio, agora);
        if (usaPocao && partida.EsperaDaPocao > 0 && jogador.VidaAtual * 2 < jogador.VidaMaximaEfetiva) // a que a espera adiou
            partida.UsarPocao(pocao);
        if (golpe <= ataques[agressor])
        {
            tempo = golpe;
            var perto = partida.MonstrosAtuais.Where(m => chegada[m] <= golpe).ToList();
            if (perto.Count == 0)
            {
                golpe = partida.MonstrosAtuais.Min(m => chegada[m]) + 0.1;
                continue;
            }
            var alvos = perto.Where((m, i) => i == 0 || Random.Shared.NextDouble() < 0.5).ToArray();
            partida.AtaqueDoJogador(partida.ArmaSelecionada, alvos);
            golpe += jogador.IntervaloCom(partida.ArmaSelecionada);
            continue;
        }

        tempo = ataques[agressor];
        ataques[agressor] += agressor.IntervaloAtaque;
        if (Random.Shared.NextDouble() < esquiva)
        {
            golpe = Math.Max(golpe, tempo + CustoDaEsquiva);
            continue;
        }
        partida.AtaqueDoMonstro(agressor);
        if (!ReferenceEquals(jogador.LocalAtual, local))
            return false;
        if (usaPocao && jogador.VidaAtual * 2 < jogador.VidaMaximaEfetiva)
            partida.UsarPocao(pocao);
    }
    return true;
}

class Resultado
{
    public int Jardim, Lavoura, Visitas, Level, LevelFinal, Ouro, Pocoes, Aranha;
    public double Duracao;
}
