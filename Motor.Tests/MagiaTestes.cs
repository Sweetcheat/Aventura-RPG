using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 22-B.1: Inteligência, mana, cajados e feitiços
static partial class Program
{
    // Com este cajado na mão, num campo com estes monstros, que não caem
    static Partida Mago(int cajado, params int[] monstros)
    {
        var p = Habil(monstros);
        p.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        p.Jogador.Inteligencia = 20;
        Arma(p, cajado);
        p.Mana = p.Jogador.ManaMaxima;
        foreach (var m in p.MonstrosAtuais)
            m.VidaAtual = m.VidaMaxima = 100000;
        return p;
    }

    static bool Quase(double a, double b) => Math.Abs(a - b) < 1e-6;

    static void InteligenciaEMana()
    {
        Cabecalho("Inteligência e mana");
        var p = NovaPartida();
        var j = p.Jogador;
        Verificar(j.Inteligencia == Jogador.AtributoInicial && j.PontosDistribuidos == 0 && j.PontosDisponiveis == 0 && j.ManaMaxima == 30 && p.Mana == 30, "começa como os outros atributos, com 30 de mana, cheia");
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(4);
        Verificar(j.PontosDisponiveis == 9 && j.ManaMaxima == 33 && p.Mana == 30, "são os mesmos 3 pontos por nível; o nível dá mana máxima, e não a enche");
        var espada = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        var cajado = (Cajado)Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ);
        var pocao = (PocaoMana)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
        var antes = (j.DanoCom(espada), j.IntervaloCom(cajado), j.CriticoCom(cajado), j.VidaMaximaEfetiva, j.ManaCom(pocao), j.ManaNatural, j.DanoCom(cajado));
        for (int i = 0; i < 9; i++)
            p.DistribuirPonto(Atributo.Inteligencia);
        p.DistribuirPonto(Atributo.Inteligencia);
        Verificar(j.Inteligencia == 14 && j.PontosDisponiveis == 0 && j.ManaMaxima == 33 + 18 && p.Mana == 30, "9 pontos dão 18 de mana máxima, sem encher nada, e o décimo não existe");
        Verificar(antes.Item1 == j.DanoCom(espada) && antes.Item2 == j.IntervaloCom(cajado) && antes.Item3 == j.CriticoCom(cajado) && antes.VidaMaximaEfetiva == j.VidaMaximaEfetiva && antes.Item5 == j.ManaCom(pocao) && antes.ManaNatural == j.ManaNatural,
            "não muda espada, ritmo, crítico, vida, nem o que a poção e o descanso devolvem");
        Verificar(j.DanoCom(cajado).Item2 > antes.Item7.Item2, "aumenta o dano do cajado");
        j.Ouro = 1000;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        p.Mana = j.ManaMaxima;
        p.RedistribuirPontos();
        Verificar(j.Inteligencia == 5 && j.PontosDisponiveis == 9 && j.Ouro == 1000 - 40 && p.Mana == j.ManaMaxima, "redistribuir devolve também estes, e a mana cabe na máxima nova");
        p.DistribuirPonto(Atributo.Inteligencia);
        Verificar(p.Mana == 33 && j.ManaMaxima == 35, "ir e voltar com os pontos não cria mana");

        // Joias
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_ANEL_DE_AMBAR));
        p.Equipar(Da(p, Mundo.ITEM_ID_ANEL_DE_AMBAR), Anel);
        Verificar(j.InteligenciaTotal == 9 && j.ManaMaxima == 41 && p.Mana == 33 && j.PontosDisponiveis == 8, "o anel de âmbar dá Inteligência na luta, e não mexe nos pontos");
        p.Mana = 48;
        p.Guardar(Da(p, Mundo.ITEM_ID_ANEL_DE_AMBAR));
        p.Equipar(Da(p, Mundo.ITEM_ID_ANEL_DE_AMBAR), Anel);
        Verificar(p.Mana == 35, "tirar e pôr o anel não devolve mana");

        // O tempo
        NoCampo(p, Mundo.MONSTRO_ID_RATO);
        p.Mana = 0;
        p.PassaTempo(3, true);
        Verificar(p.Mana == 0, "perseguido, a mana não volta sozinha");
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        p.PassaTempo(4);
        Verificar(p.EmCombate && p.Mana == 0, "em combate também não");
        p.PassaTempo(2);
        p.PassaTempo(1);
        double umSegundo = p.Mana;
        Verificar(umSegundo > 0 && !p.EmCombate, "acabada a luta, volta");
        p.PassaTempo(60);
        Verificar(p.Mana == j.ManaMaxima, "até ficar cheia, e não mais");
        p.Mana = 0;
        p.Folego = 0;
        p.PassaTempo(1);
        double folego = p.Folego;
        p.Mana = 10;
        Verificar(p.Folego == folego && folego > 0, "mana e fôlego não se misturam");

        // Descansar, dormir, cair
        p.Mana = 0;
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais.FirstOrDefault() ?? Mundo.MonstroPorID(Mundo.MONSTRO_ID_RATO));
        while (p.UltimaMorte == null && p.MonstrosAtuais.Count > 0)
        {
            j.VidaAtual = 1;
            p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        }
        Verificar(p.UltimaMorte != null && p.Mana == j.ManaMaxima, "quem cai acorda com a mana cheia");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.Mana = 0;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        Verificar(p.Mana == j.ManaMaxima, "chegar em Casa a enche");
        p.Mana = 5;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(p.Mana == 5, "mudar de lugar, não");
    }

    static void PocaoDeMana()
    {
        Cabecalho("A poção de mana");
        var p = NovaPartida();
        var j = p.Jogador;
        var pocao = (PocaoMana)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
        j.Ouro = 200;
        IrParaCabana(p);
        Verificar(p.EscolhaDaVaga(1) == 0, "a segunda vaga começa vazia");
        for (int i = 0; i < 4; i++)
            p.Comprar(pocao);
        p.Comprar(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        Verificar(p.Quantidade(pocao) == 4 && p.EscolhaDaVaga(1) == pocao.ID && p.EscolhaDaVaga(0) == Jogador.MelhorCura, "a alquimista a vende, e a primeira ocupa a vaga livre");
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(1)).Single().Contains("cheia") && p.Quantidade(pocao) == 4, "de mana cheia, nada se gasta");
        p.Mana = 0;
        j.VidaAtual = 1;
        p.UsarConsumivel(p.ConsumivelDaVaga(1));
        Verificar(p.Mana == 15 && p.Quantidade(pocao) == 3 && p.RecargaDe(pocao) == p.EsperaDaPocaoDeMana, "devolve metade da mana do nível");
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(0)).Any(m => m.Contains("Poção")) && j.VidaAtual > 1 && p.RecargaDaPocaoDeMana == p.EsperaDaPocaoDeMana, "a de cura não espera por ela");
        p.DefinirConsumivel(0, pocao.ID);
        Verificar(p.UsarConsumivel(p.ConsumivelDaVaga(0)).Single().Contains("cedo") && p.Quantidade(pocao) == 3, "nas duas teclas, a espera é a mesma");
        p.PassaTempo(p.EsperaDaPocaoDeMana);
        p.Mana = 0;
        p.UsarConsumivel(p.ConsumivelDaVaga(0));
        Verificar(p.Mana == 15, "e passa com o tempo");
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(8);
        j.Inteligencia = 26;
        Verificar(j.ManaCom(pocao) == (j.ManaNatural + 1) / 2 && j.ManaMaxima == j.ManaNatural + 42, "com muita Inteligência a poção devolve o mesmo: só o nível a faz render mais");
        j.Inventario.First(i => i.Detalhes == pocao).Quantidade = 0;
        p.PassaTempo(100);
        p.Mana = 0;
        Verificar(p.UsarPocao(pocao).Single().Contains("não tem"), "sem nenhuma, diz-se");

        // Quem já escolheu o que leva nas teclas fica como estava
        var q = NovaPartida();
        q.Jogador.Ouro = 100;
        q.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        q.DefinirConsumivel(1, Mundo.ITEM_ID_POCAO_FORTE);
        IrParaCabana(q);
        q.Comprar(pocao);
        Verificar(q.EscolhaDaVaga(1) == Mundo.ITEM_ID_POCAO_FORTE, "não toma o lugar do que se escolheu");
    }

    static void CajadosDoMundo()
    {
        Cabecalho("Os cajados");
        var cajados = Mundo.Itens.OfType<Cajado>().ToList();
        Verificar(cajados.Count == 4 && cajados.All(c => c.Tipo == TipoDeArma.Cajado && c.DuasMaos && Enumerable.Range(1, Conjuntos.Total).All(n => c.Cabe(Mao(n))) && c.TipoDeDano == TipoDeDano.Arcano && c.EscalaInteligencia > 0 && c.EscalaForca + c.EscalaAgilidade == 0), "quatro, de duas mãos, em qualquer conjunto, que só a Inteligência fortalece");
        Verificar(Mundo.Itens.OfType<Arma>().Where(a => a is not Cajado).All(a => a.TipoDeDano == TipoDeDano.Fisico && a.EscalaInteligencia == 0), "as outras armas continuam como eram");
        double[] Virtudes(Cajado c) => new double[] { c.DanoMinimo + c.DanoMaximo, -c.Intervalo, -c.Puxada, c.Passo, c.Alcance, c.Velocidade, c.Guia, c.Feitico, c.AlvosMaximos, -c.NivelExigido, -c.InteligenciaExigida };
        Verificar(cajados.All(a => cajados.All(b => a == b || Virtudes(a).Zip(Virtudes(b)).Any(v => v.First > v.Second))), "nenhum é melhor que outro em tudo");
        Verificar(cajados.All(c => Mundo.Achados.Any(x => x.Itens.Any(i => i.Detalhes == c)) || Mundo.Locais.Any(l => l.Lojas.Any(o => o.Itens.Contains(c))) || Mundo.Receitas.Any(r => r.Resultado == c)), "todos se conseguem em algum lugar");
        var arcos = Mundo.Itens.OfType<Arco>().ToList();
        Verificar(cajados.All(c => c.Velocidade < arcos.Min(a => a.Velocidade) && c.Largura > arcos.Max(a => a.Largura) && c.Guia > 0) && arcos.All(a => a.Guia == 0), "o dardo é mais lento, mais largo e procura o alvo; a flecha, não");
        // A par das outras: num alvo só, com os mesmos pontos, abaixo da Faca e perto do arco
        foreach (int pontos in new[] { 5, 12, 25 })
        {
            var j = NovaPartida().Jogador;
            j.Inteligencia = j.Agilidade = pontos;
            double mago = j.DanoPorSegundoCom(cajados[0]), arqueiro = j.DanoPorSegundoCom(ArcoDe(Mundo.ITEM_ID_ARCO_CURTO)), faca = j.DanoPorSegundoCom((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
            Verificar(mago < faca * 0.85 && mago > arqueiro * 0.7 && mago < arqueiro * 1.2, $"com {pontos} pontos, o dardo rende perto da flecha e menos que a Faca ({mago:0.0}, {arqueiro:0.0}, {faca:0.0})");
        }
    }

    static void DardosDoCajado()
    {
        Cabecalho("O dardo arcano");
        GeradorNumeroAleatorio.Semear(5);
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        var j = p.Jogador;
        var (a, b) = (p.MonstrosAtuais[0], p.MonstrosAtuais[1]);
        p.Mana = 0;
        p.Folego = 1;
        var dardo = p.SoltarFlecha();
        Verificar(dardo != null && p.Mana == 0 && dardo.Guia > 0 && Perdeu(a) == 0, "sem mana nenhuma, o cajado ainda ataca");
        var (min, max) = j.DanoCom(p.ArmaSelecionada);
        p.AcertoDaFlecha(dardo, a);
        var golpe = p.Golpes.Single();
        Verificar(golpe.Tipo == TipoDeDano.Arcano && golpe.Efetivo == golpe.Dano && golpe.Dano == Perdeu(a) && golpe.Dano >= min && golpe.Dano <= max * 2, "o resultado diz que o dano é arcano, e quanto tirou");
        Verificar(Quase(p.Mana, j.ManaNatural * p.ManaPorSegundoGolpeando * j.IntervaloCom(p.ArmaSelecionada)) && p.Folego == 1, "acertar devolve um pouco de mana, e nenhum fôlego");
        double mana = p.Mana;
        p.FlechaPerdida(p.SoltarFlecha());
        Verificar(p.Mana == mana, "errar não devolve nada");
        a.VidaAtual = 1;
        p.AcertoDaFlecha(p.SoltarFlecha(), a);
        golpe = p.Golpes.Single();
        Verificar(golpe.Efetivo == 1 && golpe.Dano > 1, "no golpe que derruba, o efetivo é só a vida que restava");
        p.PassaTempo(Partida.TempoDeCombate + 1);
        Arma(p, Mundo.ITEM_ID_PORRETE);
        p.AtaqueDoJogador(p.ArmaSelecionada, b);
        Verificar(p.Golpes.All(g => g.Tipo == TipoDeDano.Fisico), "o do porrete é físico");

        p = Mago(Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        p.Mana = 0;
        dardo = p.SoltarFlecha();
        foreach (var m in p.MonstrosAtuais.ToList())
            p.AcertoDaFlecha(dardo, m);
        Verificar(p.MonstrosAtuais.Count(m => Perdeu(m) > 0) == 2 && dardo.Restam == 0, "o de espelhos fere dois, uma vez cada");
        Verificar(Quase(p.Mana, p.Jogador.ManaNatural * p.ManaPorSegundoGolpeando * p.Jogador.IntervaloCom(p.ArmaSelecionada)), "e devolve mana por um só");

        // Os críticos existem
        int criticos = 0;
        for (int i = 0; i < 400; i++)
        {
            p.AcertoDaFlecha(p.SoltarFlecha(), p.MonstrosAtuais[0]);
            criticos += p.Golpes.Count(g => g.Critico);
        }
        Verificar(criticos is > 5 and < 60, $"o dardo também tem acerto crítico ({criticos} em 400)");
    }

    static void Feiticos()
    {
        Cabecalho("Orbe e Pulso");
        GeradorNumeroAleatorio.Semear(8);
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 5).ToArray());
        var j = p.Jogador;
        var (orbe, pulso) = (H(Mundo.HABILIDADE_ID_ORBE_ARCANO), H(Mundo.HABILIDADE_ID_PULSO_ARCANO));
        p.Folego = 0;
        double mana = p.Mana;
        var uso = p.Usar(orbe);
        Verificar(uso != null && p.Mana == mana - orbe.Mana && p.Folego == 0 && Quase(p.Recarga(orbe), orbe.Recarga), "sem fôlego nenhum, o orbe sai: gasta só mana");
        var bola = p.SoltarFlechas(uso).Single();
        p.Encerrar(uso);
        Verificar(bola.Largura == orbe.Largura && bola.Guia == 0 && bola.Velocidade < ((Cajado)p.ArmaSelecionada).Velocidade, "é maior e mais lento que o dardo, e voa reto");
        p.AcertoDaFlecha(bola, p.MonstrosAtuais[0]);
        var golpe = p.Golpes.Single();
        foreach (var m in p.MonstrosAtuais.ToList())
            p.AcertoDaFlecha(bola, m);
        Verificar(golpe.Dano >= uso.Execucao.DanoMinimo && golpe.Dano <= uso.Execucao.DanoMaximo * 2 + 1 && golpe.Tipo == TipoDeDano.Arcano, "fere com o dano que a tela anuncia");
        Verificar(p.MonstrosAtuais.Count(m => Perdeu(m) > 0) == 1, "e um só");
        Verificar(p.Mana == mana - orbe.Mana, "um feitiço que acerta não se paga");

        mana = p.Mana;
        uso = p.Usar(pulso);
        p.Acertar(uso, Todos(p));
        p.Encerrar(uso);
        var golpes = p.Golpes;
        Verificar(golpes.Count == 5 && golpes.All(g => g.Tipo == TipoDeDano.Arcano) && p.Mana == mana - pulso.Mana && p.MonstrosAtuais.All(m => m.EstaAtordoado), "o pulso fere e atordoa todos em volta");

        // Sem mana
        p.PassaTempo(60);
        p.Mana = orbe.Mana - 0.5;
        Verificar(p.Impedimento(orbe) == "Sem mana." && p.Usar(orbe) == null && p.Mana == orbe.Mana - 0.5 && p.Recarga(orbe) == 0, "sem mana que chegue, não sai, não gasta e diz-se");
        p.Mana = orbe.Mana;
        uso = p.Usar(orbe);
        p.Encerrar(uso);
        Verificar(p.Mana == 0 && p.SoltarFlechas(uso).Count == 0 && p.Recarga(orbe) > 0, "desistir no preparo não devolve a mana nem a recarga");
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        p.Mana = 100;
        Verificar(p.Impedimento(orbe) == "Pede: cajado." && p.Usar(pulso) == null, "sem o cajado na mão, não há feitiço");

        // A Cana do vidreiro
        var (cana, ferrado) = ((Cajado)Mundo.ItemPorID(Mundo.ITEM_ID_CANA_DO_VIDREIRO), (Cajado)Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_FERRADO));
        Verificar(j.DanoCom(cana).Item2 < j.DanoCom(ferrado).Item2 && j.Com(orbe, cana).DanoMaximo > j.Com(orbe, ferrado).DanoMaximo, "a Cana tem o dardo mais fraco que o ferrado, e o orbe mais forte");
        Arma(p, Mundo.ITEM_ID_CANA_DO_VIDREIRO);
        p.PassaTempo(60);
        uso = p.Usar(pulso);
        p.Acertar(uso, Todos(p));
        golpes = p.Golpes;
        Verificar(golpes.All(g => g.Dano >= uso.Execucao.DanoMinimo && g.Dano <= uso.Execucao.DanoMaximo * 2 + 1) && uso.Execucao.DanoMinimo > j.DanoCom(cana).Item1 * 1.5, "e o pulso com ela também fere o que a tela anuncia");
        p.Encerrar(uso);
    }

    static void BarreiraArcana()
    {
        Cabecalho("A Barreira arcana");
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.MONSTRO_ID_ARANHA_GIGANTE);
        var j = p.Jogador;
        var barreira = H(Mundo.HABILIDADE_ID_BARREIRA_ARCANA);
        void Poe()
        {
            p.PassaTempo(100);
            p.Mana = j.ManaMaxima;
            var uso = p.Usar(barreira);
            p.Acertar(uso, Array.Empty<Alvo>());
            p.Encerrar(uso);
        }
        Poe();
        int inteira = p.Barreira;
        Verificar(inteira == j.Com(barreira, p.ArmaSelecionada).Absorve && inteira > 30 && p.Mana == j.ManaMaxima - barreira.Mana && p.TempoDaBarreira == barreira.TempoDaBarreira, $"absorve {inteira}, com Inteligência 20");
        Verificar(p.Golpes.Count == 0, "e não fere ninguém");
        int vida = j.VidaAtual;
        while (p.Barreira > 0 && vida == j.VidaAtual)
            p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(p.Barreira == 0 && p.TempoDaBarreira == 0, "gasta-se com os golpes");

        // Um golpe de dano certo, com tudo o que o jogador pode ter à frente: a Barreira só recebe o que passou do resto
        var aranha = p.MonstrosAtuais[0];
        (int Vida, int Barreira) Leva(int dano)
        {
            (int v, int b) = (j.VidaAtual, p.Barreira);
            (aranha.DanoMinimo, aranha.DanoMaximo) = (dano, dano);
            p.AtaqueDoMonstro(aranha);
            return (v - j.VidaAtual, b - p.Barreira);
        }
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        j.VidaAtual = j.VidaMaximaEfetiva;
        Poe();
        Verificar(Leva(inteira + 7) == (7, inteira), "o que passa dela fere");
        Poe();
        Verificar(Leva(10) == (0, 10) && Leva(4) == (0, 4), "sem armadura, recebe o golpe inteiro");
        var cota = (Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA);
        j.AdicioneItemAoInventario(cota);
        p.PassaTempo(100);
        p.Equipar(j.Inventario.First(i => i.Detalhes == cota), new Lugar(Slot.Torso));
        Poe();
        int depoisDaCota = j.DanoRecebido(20);
        Verificar(depoisDaCota < 20 && Leva(20) == (0, depoisDaCota), "a armadura apara primeiro");
        var brado = H(Mundo.HABILIDADE_ID_BRADO);
        var grito = p.Usar(brado);
        p.Acertar(grito, Array.Empty<Alvo>());
        p.Encerrar(grito);
        int depoisDoBrado = depoisDaCota - depoisDaCota * j.Com(brado, p.ArmaSelecionada).Apara / 100;
        Verificar(p.Firmeza > 0 && depoisDoBrado < depoisDaCota && Leva(20) == (0, depoisDoBrado), "e o Brado também");
        Poe();
        p.PassaTempo(barreira.TempoDaBarreira - 0.1);
        Verificar(p.Barreira == inteira, "dura o seu tempo");
        p.PassaTempo(0.2);
        Verificar(p.Barreira == 0, "e se apaga");
        Poe();
        Poe();
        Verificar(p.Barreira == inteira, "duas não se somam");
        Arma(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA);
        Verificar(p.Barreira == inteira, "trocar de arma não a desfaz nem a renova");
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(p.Barreira == inteira, "mudar de lugar também não a renova");
        NoCampo(p, Mundo.MONSTRO_ID_ARANHA_GIGANTE);
        p.PassaTempo(100);
        j.VidaAtual = 1;
        Arma(p, Mundo.ITEM_ID_CAJADO_DE_APRENDIZ);
        Poe();
        for (int i = 0; i < 200 && p.UltimaMorte == null; i++)
        {
            j.VidaAtual = 1;
            p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        }
        Verificar(p.UltimaMorte != null && p.Barreira == 0, "cair a desfaz");
    }

    static void ManaETrocaDeArma()
    {
        Cabecalho("Magia e aço na mesma luta");
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.MONSTRO_ID_RATO);
        var j = p.Jogador;
        p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), Mao(1));
        p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(2));
        var orbe = H(Mundo.HABILIDADE_ID_ORBE_ARCANO);
        var m = p.MonstrosAtuais[0];
        var uso = p.Usar(orbe);
        var bola = p.SoltarFlechas(uso).Single();
        p.Encerrar(uso);
        double mana = p.Mana, folego = p.Folego, recarga = p.Recarga(orbe);
        for (int i = 0; i < 9; i++)
            p.TrocarConjunto();
        Verificar(p.Mana == mana && p.Folego == folego && p.Recarga(orbe) == recarga && j.ConjuntoAtivo == 3, "dar três voltas nos conjuntos não devolve mana, fôlego nem recarga");
        var (min, max) = (uso.Execucao.DanoMinimo, uso.Execucao.DanoMaximo);
        p.AtivarConjunto(2);
        (j.Forca, j.Inteligencia) = (60, 5);
        p.AcertoDaFlecha(bola, m);
        Verificar(Perdeu(m) >= min && Perdeu(m) <= max * 2 + 1, "o orbe já solto fere como saiu, seja o que for que se tenha na mão");
        (j.Forca, j.Inteligencia) = (5, 20);
        p.Mana = 10;
        for (int i = 0; i < 5; i++)
        {
            p.AtaqueDoJogador(p.ArmaSelecionada, m);
            p.PassaTempo(1);
        }
        Verificar(p.EmCombate && p.Mana == 10, "lutar com a arma física não faz a mana voltar");
        p.Folego = 1;
        p.AtaqueDoJogador(p.ArmaSelecionada, m);
        Verificar(p.Folego > 1, "o fôlego, sim, como sempre");

        // Escolher o dardo ou o porrete no meio do preparo
        p.AtivarConjunto(3);
        p.PassaTempo(20);
        p.Mana = 50;
        uso = p.Usar(orbe);
        p.AtivarConjunto(1);
        Verificar(p.SoltarFlechas(uso).Count == 0 && p.Mana < 50 && p.Recarga(orbe) > 0, "trocar no preparo perde o feitiço, e o que ele custou");
        p.Encerrar(uso);

        // Escudo com cajado, não; mas no outro conjunto, sim
        p.PassaTempo(20);
        p.Equipar(Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS), new Lugar(Slot.MaoSecundaria, 1));
        p.AtivarConjunto(3);
        p.SeguraEscudo(true);
        Verificar(!p.EscudoErguido, "com o cajado na mão não há escudo");
        p.AtivarConjunto(1);
        Verificar(p.EscudoErguido, "com a espada do outro conjunto, há");
        p.SeguraEscudo(false);
        p.PassaTempo(20);
        p.Equipar(Da(p, Mundo.ITEM_ID_CAJADO_FERRADO), Mao(1));
        Verificar(Da(p, Mundo.ITEM_ID_CAJADO_FERRADO).Lugar == Mao(1) && Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS).Lugar == null, "e um segundo cajado, no lugar da espada, guarda o escudo dela");

        // Um pouco de cada atributo: quem reparte tem menos de cada um, e nada mais
        var h = NovaPartida().Jogador;
        var porrete = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);
        var cajado = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ);
        (h.Forca, h.Inteligencia) = (14, 14);
        double hibrido = h.DanoPorSegundoCom(porrete) + h.DanoPorSegundoCom(cajado);
        (h.Forca, h.Inteligencia) = (23, 5);
        double puroForca = h.DanoPorSegundoCom(porrete);
        (h.Forca, h.Inteligencia) = (5, 23);
        double puroMente = h.DanoPorSegundoCom(cajado);
        Verificar(hibrido / 2 > (puroForca + puroMente) / 2 * 0.7 && hibrido / 2 < (puroForca + puroMente) / 2, "quem divide fica atrás de quem se dedica, mas perto");
    }

    static void ComecoDeCadaEstilo()
    {
        Cabecalho("Do começo, com o estilo que se quiser");
        var p = NovaPartida();
        var j = p.Jogador;
        int ouro = j.Ouro;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.Examinar(Achado(Mundo.ACHADO_ID_ARCO_DA_PRACA));
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(p.Aprender(H(Mundo.HABILIDADE_ID_ORBE_ARCANO)).Single().Contains("cajado"), "sem cajado, a alquimista diz o que falta");
        p.Examinar(Achado(Mundo.ACHADO_ID_CAJADO_DA_CABANA));
        Verificar(j.Tem(ArcoDe(Mundo.ITEM_ID_ARCO_CURTO)) && j.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ)) && j.Ouro == ouro, "arco e cajado se ganham antes da primeira luta obrigatória, de graça");
        p.Equipar(Da(p, Mundo.ITEM_ID_CAJADO_DE_APRENDIZ), Mao(3));
        p.Aprender(H(Mundo.HABILIDADE_ID_ORBE_ARCANO));
        Verificar(j.Sabe(H(Mundo.HABILIDADE_ID_ORBE_ARCANO)) && j.Ouro == ouro && p.UsaMagia, "e o primeiro feitiço também");
        Verificar(p.PrecoDe(H(Mundo.HABILIDADE_ID_PULSO_ARCANO)) > 0 && p.PrecoDe(H(Mundo.HABILIDADE_ID_CORTE_GIRATORIO)) == 0, "o segundo se paga, e a lição de graça do capitão continua de pé");
        p.Examinar(Achado(Mundo.ACHADO_ID_CAJADO_DA_CABANA));
        Verificar(j.Inventario.Count(i => i.Detalhes is Cajado) == 1, "só há um");

        // Quem comprou o arco antes desta versão não ganha um segundo
        var q = NovaPartida();
        q.Jogador.AdicioneItemAoInventario(ArcoDe(Mundo.ITEM_ID_ARCO_CURTO));
        q.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        q.Examinar(Achado(Mundo.ACHADO_ID_ARCO_DA_PRACA));
        Verificar(q.Jogador.Inventario.Where(i => i.Detalhes is Arco).Sum(i => i.Quantidade) == 1, "quem já tinha o arco não fica com dois");
        Verificar(!q.UsaMagia, "e quem não tem cajado não vê a mana");
    }

    static void MagiaNoSave() => NumaPasta(pasta =>
    {
        Cabecalho("A magia no save");
        string caminho = Path.Combine(pasta, "a.json");
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_ESPELHOS, Mundo.MONSTRO_ID_RATO);
        var pocao = (PocaoMana)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
        p.Jogador.AdicioneItemAoInventario(pocao);
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.Jogador.Visitados.Remove(-5);
        p.Mana = 3;
        p.UsarPocao(pocao);
        p.Acertar(p.Usar(H(Mundo.HABILIDADE_ID_BARREIRA_ARCANA)), Array.Empty<Alvo>());
        p.Encerrar(p.EmUso);
        Verificar(p.Barreira > 0, "de pé ao salvar");
        p.Salvar(caminho);
        var q = NovaPartida();
        Verificar(q.Carregar(caminho) && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p) && q.Jogador.Inteligencia == 20 && Math.Abs(q.Mana - p.Mana) < 0.01 && q.Mana < q.Jogador.ManaMaxima, "Inteligência e mana voltam como estavam");
        Verificar(Math.Abs(q.RecargaDaPocaoDeMana - p.RecargaDaPocaoDeMana) < 0.01 && q.RecargaDaPocaoDeMana > 0 && q.Recarga(H(Mundo.HABILIDADE_ID_BARREIRA_ARCANA)) > 0 && q.Barreira == 0, "as esperas também: salvar e abrir não as apaga");

        // Uma aventura da v0.10.1-alpha
        var json = JsonNode.Parse(File.ReadAllText(caminho)).AsObject();
        int distribuidos = 0;
        void Antiga(int forca)
        {
            json["Versao"] = 10;
            (json["Forca"], json["Agilidade"], json["Vigor"]) = (forca, 5, 5);
            distribuidos = forca - 5;
            foreach (string campo in new[] { "Inteligencia", "Mana", "RecargaDaPocaoDeMana" })
                json.Remove(campo);
            File.WriteAllText(caminho, json.ToJsonString());
        }
        Antiga(17);
        string original = File.ReadAllText(caminho);
        var r = NovaPartida();
        Verificar(r.Carregar(caminho) && r.Jogador.Forca == 17 && r.Jogador.Inteligencia == 5 && r.Jogador.PontosDistribuidos == distribuidos && r.Jogador.PontosDisponiveis == 33 - distribuidos, "da versão 10: nenhum ponto se perde nem se ganha");
        Verificar(r.Mana == r.Jogador.ManaMaxima && r.RecargaDaPocaoDeMana == 0, "a mana começa cheia");
        r.Salvar(caminho);
        Verificar(File.ReadAllText(caminho + ".v10") == original, "e o original fica guardado ao salvar");
        r.Jogador.Ouro = 0;
        IrParaCabana(r);
        Verificar(r.PrecoRedistribuicao == 0 && r.RedistribuirPontos().Count > 0 && r.Jogador.PontosDisponiveis == 33, "quem já tinha pontos pode refazê-los uma vez sem pagar");
        r.DistribuirPonto(Atributo.Inteligencia);
        Verificar(r.PrecoRedistribuicao == 10 * r.Jogador.Level, "e só uma");
        r.Salvar(caminho);
        var s = NovaPartida();
        Verificar(s.Carregar(caminho) && s.PrecoRedistribuicao > 0, "nem carregando de novo");
        Antiga(5);
        var t = NovaPartida();
        Verificar(t.Carregar(caminho) && t.PrecoRedistribuicao == 10 * t.Jogador.Level, "quem não tinha gasto nenhum não precisa dela");

        // Editados
        foreach (var (campo, valor) in new (string, double)[] { ("Mana", 1e9), ("Mana", -5), ("RecargaDaPocaoDeMana", 1e9) })
        {
            json[campo] = valor;
            File.WriteAllText(caminho, json.ToJsonString());
            var e = NovaPartida();
            Verificar(e.Carregar(caminho) && e.Mana >= 0 && e.Mana <= e.Jogador.ManaMaxima && e.RecargaDaPocaoDeMana <= e.EsperaDaPocaoDeMana, $"{campo} = {valor} num arquivo não passa do possível");
        }
        json["Versao"] = Salvamento.VersaoAtual;
        json["Inteligencia"] = 500;
        File.WriteAllText(caminho, json.ToJsonString());
        var x = NovaPartida();
        Verificar(x.Carregar(caminho) && x.Jogador.Inteligencia == 5 && x.Jogador.PontosDisponiveis == 33, "Inteligência além dos pontos do nível: os pontos voltam, como com a Força");
    });
}
