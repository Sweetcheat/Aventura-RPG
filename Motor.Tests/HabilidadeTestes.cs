using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 19-C: habilidades, fôlego, atordoamento, trava do equipamento e save 7
static partial class Program
{
    static Habilidade H(int id) => Mundo.HabilidadePorID(id);

    // Com todas as armas e todas as habilidades, num campo com estes monstros
    static Partida Habil(params int[] monstros)
    {
        var p = ComTudo();
        foreach (var h in Mundo.Habilidades)
            p.Jogador.Aprende(h);
        NoCampo(p, monstros);
        return p;
    }

    static void NoCampo(Partida p, params int[] monstros) =>
        p.MoverPara(new Local(-5, "Campo", "Teste.", null, null, monstros.Select(Mundo.MonstroPorID).ToList()));

    // O arco ou o cajado vai no conjunto 3, para não tirar a arma que os testes têm noutro
    static void Arma(Partida p, int id)
    {
        if (Mundo.ItemPorID(id) is ArmaADistancia arma && p.Jogador.Tem(arma) && Da(p, id).Lugar == null)
            p.Equipar(Da(p, id), Mao(3));
        p.SelecionarArma((Arma)Mundo.ItemPorID(id));
    }

    static int ArmaDe(Habilidade h) => Mundo.Itens.OfType<Arma>().First(a => h.Serve(a.Tipo)).ID;

    // Usa e acerta todos os cortes, em todos
    static UsoDeHabilidade Solta(Partida p, Habilidade h, params Alvo[] alvos)
    {
        var uso = p.Usar(h);
        while (uso is { Restam: > 0 } && h.Forma != Forma.Guarda && !h.DeFlechas)
            p.Acertar(uso, alvos);
        p.Encerrar(uso);
        return uso;
    }

    static Alvo[] Todos(Partida p) => p.MonstrosAtuais.Select(m => new Alvo(m)).ToArray();

    static void CatalogoDeHabilidades()
    {
        Cabecalho("Catálogo de habilidades");
        var todas = Mundo.Habilidades;
        Verificar(todas.Select(h => h.ID).Distinct().Count() == todas.Count && todas.Select(h => h.Nome).Distinct().Count() == todas.Count, "cada habilidade tem número e nome próprios");
        Verificar(todas.All(h => h.Descricao.Length > 0 && h.Quando.Length > 0 && h.Sinergia.Length > 0), "e diz o que faz, quando serve e com que atributo cresce");
        Verificar(todas.All(h => (h.Mana > 0 ? h.Custo == 0 && h.Mana <= Jogador.ManaInicial / 2 && h.Arma == TipoDeArma.Cajado : h.Custo is >= 1 and <= Partida.FolegoMaximo && h.Preco > 0) && h.Recarga > 0 && h.Alvos >= 1), "todas custam fôlego, ou mana, e recarga possíveis");
        foreach (var arma in Mundo.Itens.OfType<Arma>())
            Verificar(arma.Tipo != TipoDeArma.Nenhum && todas.Any(h => h.Arma == arma.Tipo), $"há habilidade própria para: {arma.Nome}");
        foreach (var h in todas)
            Verificar(Mundo.Locais.Count(l => l.Loja?.Ensina.Contains(h) == true) == 1, $"há um mestre para: {h.Nome}");
        Verificar(Enum.GetValues<Atributo>().All(a => todas.Any(h => h.Atributo == a)), "os quatro atributos têm habilidades que crescem com eles");
    }

    static void AprenderHabilidades()
    {
        Cabecalho("Aprender e escolher os atalhos");
        var p = NovaPartida();
        var j = p.Jogador;
        var giro = H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO);
        Verificar(j.Habilidades.Count == 0 && p.NoAtalho(0) == null && p.NoAtalho(1) == null, "começa sem nenhuma");
        Verificar(p.Aprender(giro).Single().Contains("Ninguém aqui") && !j.Sabe(giro), "longe do mestre não se aprende");
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        j.Ouro = 0;
        var pancada = H(Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE);
        Verificar(p.Aprender(pancada).Single().Contains("porrete") && !j.Sabe(pancada), "sem a arma, o mestre diz qual falta");
        Verificar(p.PrecoDe(giro) == 0 && p.Aprender(giro).Single().Contains("aprendeu") && j.Sabe(giro), "a primeira lição é de graça");
        Verificar(p.NoAtalho(0) == giro && j.NoAtalho(TipoDeArma.Faca, 0) == null, "e já ocupa o primeiro atalho da arma dela");
        Verificar(p.Aprender(giro).Single().Contains("já sabe") && j.Habilidades.Count == 1, "não se aprende duas vezes");
        var brado = H(Mundo.HABILIDADE_ID_BRADO);
        Verificar(p.Aprender(brado).Single().Contains("insuficiente") && !j.Sabe(brado), "a segunda custa ouro");
        j.Ouro = brado.Preco;
        p.Aprender(brado);
        Verificar(j.Sabe(brado) && j.Ouro == 0 && p.NoAtalho(1) == brado && j.NoAtalho(TipoDeArma.Martelo, 0) == brado && j.NoAtalho(TipoDeArma.Nenhum, 0) == brado, "a que serve em toda arma entra no atalho livre de cada uma");
        var revide = H(Mundo.HABILIDADE_ID_REVIDE);
        Verificar(p.Aprender(revide).Single().Contains("Ninguém aqui"), "cada mestre ensina as suas");

        j.Aprende(revide);
        Verificar(p.NoAtalho(0) == giro && p.NoAtalho(1) == brado, "sem atalho livre, a nova não expulsa nenhuma");
        Verificar(p.DefinirAtalho(TipoDeArma.Espada, 1, revide) && p.NoAtalho(1) == revide, "o jogador escolhe");
        Verificar(p.DefinirAtalho(TipoDeArma.Espada, 0, revide) && p.NoAtalho(0) == revide && p.NoAtalho(1) == giro, "a que já estava no outro atalho troca de lugar");
        Verificar(!p.DefinirAtalho(TipoDeArma.Faca, 0, giro) && !p.DefinirAtalho(TipoDeArma.Espada, 2, giro) && !p.DefinirAtalho(TipoDeArma.Espada, -1, giro) && !p.DefinirAtalho(TipoDeArma.Porrete, 0, pancada),
            "nem arma errada, nem atalho que não existe, nem o que não se sabe");
    }

    static void UsarHabilidades()
    {
        Cabecalho("Custo, recarga e impedimentos");
        var p = Habil(Mundo.MONSTRO_ID_RATO);
        var j = p.Jogador;
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var (giro, badalada, brado) = (H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO), H(Mundo.HABILIDADE_ID_BADALADA), H(Mundo.HABILIDADE_ID_BRADO));
        Verificar(p.Folego == Partida.FolegoMaximo && p.Impedimento(giro) == null, "começa com o fôlego cheio");
        Verificar(p.Usar(badalada) == null && p.Impedimento(badalada).Contains("martelo") && p.Folego == 3, "com a arma errada, nada acontece nem se gasta");
        Verificar(NovaPartida().Usar(giro) == null, "nem se usa o que não se aprendeu");
        var uso = p.Usar(giro);
        Verificar(uso != null && p.Folego == 2 && p.Recarga(giro) == giro.Recarga && p.EmUso == uso, "usar cobra o fôlego e a recarga na hora");
        Verificar(p.Usar(brado) == null && p.Folego == 2, "uma de cada vez");
        p.Encerrar(uso);
        Verificar(p.EmUso == null && p.Folego == 2 && p.Recarga(giro) > 0, "desistir não os devolve");
        Verificar(p.Usar(giro) == null && p.Impedimento(giro) == "Recarregando.", "recarregando, não se repete");
        p.PassaTempo(giro.Recarga - 0.1);
        Verificar(p.Usar(giro) == null, "nem um instante antes");
        p.PassaTempo(0.2);
        Verificar(p.Impedimento(giro) == null && p.Recargas.Count == 0, "passada a recarga, sim");

        p.PassaTempo(1000);
        Verificar(p.Folego == Partida.FolegoMaximo, "o fôlego volta sozinho, até o máximo");
        foreach (var arma in Mundo.Itens.OfType<Arma>())
        {
            Arma(p, arma.ID);
            p.Folego = 0;
            double tempo = 0;
            while (tempo < 60 && p.Folego < 2)
            {
                p.MonstrosAtuais[0].VidaAtual = 100000;
                p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
                tempo += j.IntervaloCom(p.ArmaSelecionada);
                p.PassaTempo(j.IntervaloCom(p.ArmaSelecionada));
            }
            Verificar(tempo is > 8.9 and < 11.6, $"golpeando, duas cargas voltam em cerca de 10 s com: {arma.Nome} ({tempo:0.0} s)");
        }
        p.Folego = 0;
        p.PassaTempo(1);
        double lutando = p.Folego;
        p.PassaTempo(Partida.TempoDeCombate);
        p.Folego = 0;
        p.PassaTempo(1);
        Verificar(lutando < 0.1 && p.Folego > 0.5, "parado no meio da luta, volta devagar; fora dela, depressa");
        p.Folego = 0;
        p.PassaTempo(1, perseguido: true);
        Verificar(p.Folego < 0.1, "fugir de quem persegue não é descansar");
        double antes = p.Folego = 1;
        p.AtaqueDoJogador(p.ArmaSelecionada);
        Verificar(p.Folego == antes, "golpear o ar não devolve fôlego");
        p.Folego = 0.9;
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        Verificar(p.Usar(giro) == null && p.Impedimento(giro) == "Sem fôlego.", "sem fôlego, não se usa");
        p.Folego = double.NaN;
        Verificar(p.Folego == Partida.FolegoMaximo, "o fôlego é sempre um número");
    }

    static void AcertarComHabilidades()
    {
        Cabecalho("Dano, alvos e cortes");
        GeradorNumeroAleatorio.Semear(7);
        var p = Habil(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 16).ToArray());
        var j = p.Jogador;
        void Cheios()
        {
            NoCampo(p, Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 16).ToArray());
            foreach (var m in p.MonstrosAtuais)
                m.VidaMaxima = m.VidaAtual = 100000;
            p.PassaTempo(100);
        }
        int[] Perdas() => p.MonstrosAtuais.Select(m => 100000 - m.VidaAtual).ToArray();

        foreach (var h in Mundo.Habilidades.Where(h => h.Forma != Forma.Guarda && !h.DeFlechas)) // as de flechas: ArcoTestes
        {
            Cheios();
            Arma(p, ArmaDe(h));
            var uso = Solta(p, h, Todos(p));
            var e = j.Com(h, p.ArmaSelecionada);
            Verificar(Perdas().Count(d => d > 0) == (h.Dano > 0 ? Math.Min(16, h.Alvos) : 0), $"{h.Nome}: fere {(h.Dano > 0 ? Math.Min(16, h.Alvos) : 0)} de 16");
            int bonus = 100 + 100 * h.DanoPorAlvo * (Math.Min(16, h.Alvos) - 1) / Math.Max(1, h.Dano);
            Verificar(Perdas().Where(d => d > 0).All(d => d >= e.DanoMinimo * e.Cortes && d <= (e.DanoMaximo + 1) * e.Cortes * 2 * bonus / 100), $"{h.Nome}: o dano é o que a ficha diz");
            var perdas = Perdas();
            Verificar(p.Acertar(uso, Todos(p)).Count == 0 && Perdas().SequenceEqual(perdas), $"{h.Nome}: encerrada, não fere mais");
        }

        // Um uso, tantos cortes: a apresentação não consegue ferir a mais
        var sequencia = H(Mundo.HABILIDADE_ID_SEQUENCIA_DE_CORTES);
        Cheios();
        Arma(p, Mundo.ITEM_ID_FACA_DE_CACA);
        var corte = p.Usar(sequencia);
        for (int i = 0; i < 50; i++)
            p.Acertar(corte, new Alvo(p.MonstrosAtuais[0]), new Alvo(p.MonstrosAtuais[0]));
        Verificar(corte.Restam == 0 && Perdas()[0] <= corte.Execucao.DanoMaximo * 2 * 4 + 8, "cinquenta pedidos, só quatro cortes; o mesmo alvo duas vezes conta uma");
        p.Encerrar(corte);

        // Aberto
        double Media(bool aberto)
        {
            double soma = 0;
            for (int i = 0; i < 300; i++)
            {
                Cheios();
                Solta(p, sequencia, new Alvo(p.MonstrosAtuais[0], aberto));
                soma += Perdas()[0];
            }
            return soma / 300;
        }
        double razao = Media(true) / Media(false);
        Verificar(razao is > 1.45 and < 1.75, $"em quem está aberto, a Sequência fere 60% mais ({razao:0.00}x)");

        // Os atributos mudam a habilidade, e não só o dano
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        foreach (var h in Mundo.Habilidades)
        {
            var arma = (Arma)Mundo.ItemPorID(ArmaDe(h));
            j.Forca = j.Agilidade = j.Vigor = j.Inteligencia = Jogador.AtributoInicial;
            var antes = j.Com(h, arma);
            (j.Forca, j.Agilidade, j.Vigor, j.Inteligencia) = (h.Atributo == Atributo.Forca ? 20 : 5, h.Atributo == Atributo.Agilidade ? 20 : 5, h.Atributo == Atributo.Vigor ? 20 : 5, h.Atributo == Atributo.Inteligencia ? 20 : 5);
            var depois = j.Com(h, arma);
            Verificar(depois.Alcance > antes.Alcance || depois.Atordoa > antes.Atordoa || depois.Cortes > antes.Cortes || depois.Apara > antes.Apara || depois.Absorve > antes.Absorve, $"{h.Nome} cresce com {h.Atributo}");
            j.Forca = j.Agilidade = j.Vigor = j.Inteligencia = 500;
            var exagero = j.Com(h, arma);
            Verificar(exagero.Alcance <= antes.Alcance * 1.61 && exagero.Atordoa <= h.Atordoa + 1.21 && exagero.Cortes <= h.Cortes * 2 && exagero.Apara <= 60 && exagero.Absorve <= h.Absorve + 45 && exagero.Preparo > 0 == h.Preparo > 0, $"{h.Nome} tem limite, por mais pontos que haja");
        }
        j.Forca = j.Agilidade = j.Vigor = j.Inteligencia = Jogador.AtributoInicial;

        // Derrotar com uma habilidade vale como com um golpe
        NoCampo(p, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        p.PassaTempo(100);
        foreach (var m in p.MonstrosAtuais)
            m.VidaAtual = 1;
        int xp = j.PontosExperiencia;
        var passo = H(Mundo.HABILIDADE_ID_PASSO_CORTANTE);
        Arma(p, Mundo.ITEM_ID_FACA_DE_CACA);
        Solta(p, passo, Todos(p));
        Verificar(p.MonstrosAtuais.Count == 0 && j.PontosExperiencia == xp + 2 * Mundo.MonstroPorID(Mundo.MONSTRO_ID_RATO).PontosExperienciaRecompensa, "quem cai por uma habilidade rende o mesmo");
        Verificar(p.Folego == 3, "e o Passo cortante devolve meio fôlego por derrubado");
    }

    static void AtordoamentoEGuarda()
    {
        Cabecalho("Atordoar, aparar e resistir");
        var p = Habil(Mundo.MONSTRO_ID_LOBO, Mundo.MONSTRO_ID_ARANHA_GIGANTE);
        var j = p.Jogador;
        j.VidaAtual = 100000;
        var (lobo, aranha) = (p.MonstrosAtuais[0], p.MonstrosAtuais[1]);
        lobo.VidaAtual = lobo.VidaMaxima = aranha.VidaAtual = aranha.VidaMaxima = 100000;
        Arma(p, Mundo.ITEM_ID_PORRETE);
        var pancada = H(Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE);
        Solta(p, pancada, new Alvo(lobo));
        p.PassaTempo(1.7);
        Verificar(lobo.EstaAtordoado, "a Pancada atordoa");
        p.PassaTempo(0.2);
        Verificar(!lobo.EstaAtordoado, "e passa");
        Solta(p, H(Mundo.HABILIDADE_ID_BRADO), new Alvo(lobo));
        Verificar(!lobo.EstaAtordoado, "quem acaba de se refazer não é atordoado de novo");
        p.PassaTempo(60);
        Solta(p, pancada, new Alvo(aranha));
        p.PassaTempo(0.55);
        bool tonta = aranha.EstaAtordoado;
        p.PassaTempo(0.1);
        Verificar(tonta && !aranha.EstaAtordoado, "um chefe se recupera em um terço do tempo");
        Verificar(new[] { Mundo.MONSTRO_ID_ARANHA_GIGANTE, Mundo.MONSTRO_ID_LOBA_BRANCA, Mundo.MONSTRO_ID_SINEIRA }.All(id => Mundo.MonstroPorID(id).Resistente), "os três chefes resistem");

        // Nenhuma combinação mantém alguém atordoado
        foreach (var (quem, limite) in new[] { (lobo, 0.55), (aranha, 0.12) })
        {
            p.PassaTempo(60);
            double atordoado = 0;
            for (int i = 0; i < 6000; i++)
            {
                p.Folego = 3;
                foreach (var h in new[] { pancada, H(Mundo.HABILIDADE_ID_BRADO), H(Mundo.HABILIDADE_ID_BADALADA) })
                    Solta(p, h, new Alvo(quem));
                p.TrocarConjunto();
                p.PassaTempo(0.02);
                atordoado += quem.EstaAtordoado ? 0.02 : 0;
            }
            Verificar(atordoado / 120 < limite, $"nem com fôlego infinito se prende: {quem.Nome} ({atordoado / 1.2:0}% do tempo)");
        }

        // Revide
        p.PassaTempo(60);
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var revide = H(Mundo.HABILIDADE_ID_REVIDE);
        int vida = j.VidaAtual, vidaLobo = lobo.VidaAtual;
        var uso = p.Usar(revide);
        p.AtaqueDoMonstro(lobo);
        Verificar(j.VidaAtual == vida && lobo.VidaAtual < vidaLobo && lobo.EstaAtordoado && p.Aparos == 1 && p.Folego == 3, "o Revide apara, devolve o golpe, atordoa e paga o próprio fôlego");
        vidaLobo = lobo.VidaAtual;
        p.AtaqueDoMonstro(aranha);
        Verificar(j.VidaAtual == vida && p.Folego == 3 && p.Aparos == 2, "um segundo golpe também é aparado, sem devolver mais fôlego");
        p.PassaTempo(0.51);
        p.AtaqueDoMonstro(lobo);
        Verificar(j.VidaAtual < vida, "passado o instante, o golpe entra");
        p.Encerrar(uso);
        p.PassaTempo(60);
        uso = p.Usar(revide);
        p.Encerrar(uso);
        vida = j.VidaAtual;
        p.AtaqueDoMonstro(lobo);
        Verificar(j.VidaAtual < vida && p.Folego == 2, "sair da guarda a encerra, e errar a hora custa");

        // Um projétil: aparado, sem troco
        var s = Habil(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        Arma(s, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var sapo = s.MonstrosAtuais[0];
        var disparo = s.Disparar(sapo);
        s.Usar(revide);
        vida = s.Jogador.VidaAtual;
        s.AcertoDoDisparo(disparo);
        Verificar(s.Jogador.VidaAtual == vida && sapo.VidaAtual == sapo.VidaMaxima && !sapo.EstaAtordoado, "de longe, o Revide só apara");

        // Brado
        int Pior()
        {
            int pior = 0;
            for (int i = 0; i < 300; i++)
            {
                j.VidaAtual = 1000;
                p.AtaqueDoMonstro(lobo);
                pior = Math.Max(pior, 1000 - j.VidaAtual);
            }
            return pior;
        }
        p.PassaTempo(60);
        int normal = Pior();
        Solta(p, H(Mundo.HABILIDADE_ID_BRADO), Todos(p));
        Verificar(normal == 12 && Pior() == 9, "firme, sofre-se 25% a menos (12 vira 9)");
        p.PassaTempo(4.01);
        Verificar(Pior() == 12, "por quatro segundos");
    }

    static void HabilidadesETroca()
    {
        Cabecalho("Habilidades e conjuntos de armas");
        var p = Habil(Mundo.MONSTRO_ID_COBRA);
        var j = p.Jogador;
        var cobra = p.MonstrosAtuais[0];
        cobra.VidaAtual = cobra.VidaMaxima = 100000;
        p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), Mao(1));
        p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
        p.AtivarConjunto(1);
        var giro = H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO);
        Verificar(p.NoAtalho(0) == giro, "o atalho é o da arma na mão");
        Solta(p, giro, Todos(p));
        double recarga = p.Recarga(giro), folego = p.Folego;
        for (int i = 0; i < 7; i++)
            p.TrocarConjunto();
        Verificar(p.Recarga(giro) == recarga && p.Folego == folego, "trocar não mexe em recargas nem no fôlego");
        Verificar(p.NoAtalho(0) == H(Mundo.HABILIDADE_ID_BADALADA), "e traz os atalhos da outra arma");
        p.PassaTempo(giro.Recarga);
        Verificar(p.Recarga(giro) == 0, "a recarga corre com a arma guardada");

        // Trocar no meio: o golpe não sai com a outra arma
        p.AtivarConjunto(2);
        p.PassaTempo(60);
        var uso = p.Usar(H(Mundo.HABILIDADE_ID_BADALADA));
        p.TrocarConjunto();
        int vida = cobra.VidaAtual;
        Verificar(p.Acertar(uso, Todos(p)).Count == 0 && cobra.VidaAtual == vida && uso.Restam == 1, "trocada a arma no preparo, a habilidade não acerta");
        p.Encerrar(uso);
        p.PassaTempo(60);
        uso = p.Usar(H(Mundo.HABILIDADE_ID_REVIDE));
        p.TrocarConjunto();
        vida = j.VidaAtual;
        p.AtaqueDoMonstro(cobra);
        Verificar(uso != null && j.VidaAtual < vida, "nem a guarda da Espada vale com o Martelo na mão");
        p.Encerrar(uso);
        p.PassaTempo(60);
        uso = p.Usar(H(Mundo.HABILIDADE_ID_BRADO));
        p.TrocarConjunto();
        p.Acertar(uso, Todos(p));
        Verificar(cobra.EstaAtordoado, "o Brado, que é de qualquer arma, continua");

        // Mudar de Local interrompe
        p.Encerrar(uso);
        p.PassaTempo(60);
        uso = p.Usar(H(Mundo.HABILIDADE_ID_BRADO));
        NoCampo(p, Mundo.MONSTRO_ID_RATO);
        Verificar(p.EmUso == null && p.Acertar(uso, Todos(p)).Count == 0, "sair do Local a interrompe");

        // Cair em combate
        p.Usar(H(Mundo.HABILIDADE_ID_BRADO));
        p.MonstrosAtuais.Add(cobra);
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(cobra);
        Verificar(p.UltimaMorte != null && p.EmUso == null && p.Folego == 3 && p.Recargas.Count == 0 && p.Firmeza == 0 && j.Habilidades.Count == Mundo.Habilidades.Count, "quem cai acorda descansado e não esquece nada");
    }

    static void TravaDoEquipamento()
    {
        Cabecalho("Trocar de equipamento em combate");
        var p = Habil(Mundo.MONSTRO_ID_COBRA);
        var j = p.Jogador;
        var cobra = p.MonstrosAtuais[0];
        cobra.VidaAtual = cobra.VidaMaxima = 100000;
        var (gibao, cota) = (Da(p, Mundo.ITEM_ID_GIBAO_DE_COURO), Da(p, Mundo.ITEM_ID_COTA_REMENDADA));
        p.Equipar(gibao, Torso);
        p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
        Verificar(gibao.Lugar == Torso && !p.EmCombate, "perto de inimigos, mas sem lutar, tudo se troca");
        p.AtaqueDoJogador(p.ArmaSelecionada, cobra);
        Verificar(p.EquipamentoTravado && p.Equipar(cota, Torso).Single().Contains("Em combate") && gibao.Lugar == Torso && p.Guardar(gibao).Count == 1 && gibao.Lugar == Torso, "depois de um golpe, a armadura fica");
        Verificar(p.Equipar(Da(p, Mundo.ITEM_ID_FACA_DE_CACA), Mao(1)).Count == 1 && Da(p, Mundo.ITEM_ID_FACA_DE_CACA).Lugar == null, "nem se tira outra arma da mochila");
        int conjunto = j.ConjuntoAtivo;
        p.TrocarConjunto();
        Verificar(j.ConjuntoAtivo != conjunto, "passar ao outro conjunto continua livre");
        p.PassaTempo(4.9);
        bool ainda = p.EquipamentoTravado;
        p.PassaTempo(0.2);
        Verificar(ainda && !p.EquipamentoTravado && p.Equipar(cota, Torso).Count == 1 && cota.Lugar == Torso, "cinco segundos longe da luta, e destrava");
        j.VidaAtual = 1000;
        p.AtaqueDoMonstro(cobra);
        Verificar(p.EquipamentoTravado, "ser ferido também conta");
        cobra.VidaAtual = 1;
        p.AtaqueDoJogador(p.ArmaSelecionada, cobra);
        Verificar(p.MonstrosAtuais.Count == 0 && !p.EquipamentoTravado, "vencida a luta, destrava na hora");
        NoCampo(p, Mundo.MONSTRO_ID_COBRA);
        p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
        p.TravaEmCombate = false;
        Verificar(p.EmCombate && !p.EquipamentoTravado, "desligada, a regra não vale");

        // Nem carregar nem mudar de Local viram atalho, ou castigo
        p.TravaEmCombate = true;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
        p.PassaTempo(1);
        string caminho = Path.GetTempFileName(), texto = Salvamento.ParaTexto(p);
        p.Salvar(caminho);
        var q = NovaPartida();
        q.Carregar(caminho);
        Verificar(q.EquipamentoTravado && Math.Abs(q.RestoDoCombate - 4) < 0.01, "salvar e carregar no meio da luta não destrava");
        p.PassaTempo(1);
        Verificar(Salvamento.ParaTexto(p) == texto, "e o tempo da luta não é progresso a salvar");
        q.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(q.RestoDoCombate == 0, "mudar de Local deixa a luta para trás");
        File.Delete(caminho);
    }

    static void HabilidadesNoSave()
    {
        Cabecalho("Habilidades no save (versão 7)");
        string caminho = Path.GetTempFileName();
        var p = Habil();
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.DefinirAtalho(TipoDeArma.Espada, 0, H(Mundo.HABILIDADE_ID_BRADO));
        string limpo = Salvamento.ParaTexto(p);
        Solta(p, H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO));
        Verificar(Salvamento.ParaTexto(p) == limpo, "gastar fôlego não é progresso a salvar");
        p.PassaTempo(1);
        double folego = p.Folego, recarga = p.Recarga(H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO));
        p.Salvar(caminho);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && q.Jogador.Habilidades.SequenceEqual(p.Jogador.Habilidades), "as aprendidas voltam");
        Verificar(Enum.GetValues<TipoDeArma>().All(t => Enumerable.Range(0, 2).All(v => q.Jogador.NoAtalho(t, v) == p.Jogador.NoAtalho(t, v))), "com os atalhos escolhidos, arma por arma");
        Verificar(Math.Abs(q.Folego - folego) < 0.01 && Math.Abs(q.Recarga(H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO)) - recarga) < 0.01 && folego < 3 && recarga > 0, "salvar e carregar não devolve fôlego nem recarga");
        p.Usar(H(Mundo.HABILIDADE_ID_BRADO));
        Verificar(p.Carregar(caminho) && p.EmUso == null && p.Firmeza == 0, "carregar no meio de uma habilidade a encerra");
        var outra = NovaPartida();
        Verificar(outra.Jogador.Habilidades.Count == 0 && outra.Folego == 3, "outra aventura não herda nada");

        // Um arquivo estranho
        string bom = File.ReadAllText(caminho);
        void Mexe(string nome, string valor, Func<Partida, bool> certo, string texto)
        {
            var json = JsonNode.Parse(bom).AsObject();
            json[nome] = JsonNode.Parse(valor);
            File.WriteAllText(caminho, json.ToJsonString());
            var r = NovaPartida();
            Verificar(r.Carregar(caminho) && certo(r), texto);
        }
        Mexe("Habilidades", "[1, 1, 999, -3]", r => r.Jogador.Habilidades.SequenceEqual(new[] { 1 }) && r.Jogador.NoAtalho(TipoDeArma.Espada, 0) == null, "uma habilidade desconhecida é ignorada, e some dos atalhos");
        Mexe("Habilidades", "null", r => r.Jogador.Habilidades.Count == 0, "sem a lista, nada aprendido");
        Mexe("Atalhos", "[{\"Tipo\":1,\"Habilidades\":[7,1,2,8]},{\"Tipo\":77,\"Habilidades\":[8]},{\"Tipo\":1,\"Habilidades\":[2]},null,{\"Tipo\":2,\"Habilidades\":[8,8]},{\"Tipo\":3,\"Habilidades\":null}]",
            r => r.Jogador.NoAtalho(TipoDeArma.Espada, 0) == null && r.Jogador.NoAtalho(TipoDeArma.Espada, 1)?.ID == 1 && r.Jogador.NoAtalho(TipoDeArma.Porrete, 0)?.ID == 8 && r.Jogador.NoAtalho(TipoDeArma.Porrete, 1) == null, "atalhos impossíveis ficam vazios");
        Mexe("Folego", "9999", r => r.Folego == 3, "o fôlego não passa do máximo");
        Mexe("Folego", "-5", r => r.Folego == 0, "nem fica negativo");
        Mexe("Recargas", "[{\"HabilidadeId\":1,\"Segundos\":99999},{\"HabilidadeId\":55,\"Segundos\":3},null,{\"HabilidadeId\":2,\"Segundos\":-4}]", r => r.Recargas.Count == 1 && r.Recarga(H(1)) == H(1).Recarga, "nem uma recarga dura mais do que pode");

        // Da versão 6, como a v0.5.0-alpha a deixou
        var antigo = JsonNode.Parse(bom).AsObject();
        foreach (string novo in new[] { "Habilidades", "Atalhos", "Folego", "Recargas" })
            antigo.Remove(novo);
        antigo["Versao"] = 6;
        File.WriteAllText(caminho, antigo.ToJsonString());
        var v6 = NovaPartida();
        Verificar(v6.Carregar(caminho) && v6.Jogador.Habilidades.Count == 0 && v6.Folego == 3 && Posses(v6) == Posses(p) && v6.ArmaSelecionada == p.ArmaSelecionada && v6.Jogador.ConjuntoAtivo == p.Jogador.ConjuntoAtivo,
            "um save da versão 6 abre com tudo o que tinha, sem habilidades");
        v6.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        v6.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        v6.Aprender(H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO));
        Verificar(v6.Jogador.Habilidades.Count == 1, "e quem já terminou a campanha aprende sem recomeçar");
        File.Delete(caminho);
    }
}
