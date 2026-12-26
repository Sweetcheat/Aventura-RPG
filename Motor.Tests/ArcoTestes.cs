using System;
using System.IO;
using System.Linq;
using Motor;

// Fase 22-A.2: arcos, flechas e o terceiro conjunto
static partial class Program
{
    static Arco ArcoDe(int id) => (Arco)Mundo.ItemPorID(id);

    // Com este arco na mão, num campo com estes monstros, que não caem
    static Partida Arqueiro(int arco, params int[] monstros)
    {
        var p = Habil(monstros);
        p.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        p.Jogador.Agilidade = 20;
        Arma(p, arco);
        foreach (var m in p.MonstrosAtuais)
            m.VidaAtual = m.VidaMaxima = 100000;
        return p;
    }

    static int Perdeu(Monstro m) => m.VidaMaxima - m.VidaAtual;

    static void ArcosDoMundo()
    {
        Cabecalho("Os arcos");
        var arcos = Mundo.Itens.OfType<Arco>().ToList();
        Verificar(arcos.Count == 4 && arcos.All(a => a.Tipo == TipoDeArma.Arco && a.DuasMaos && Enumerable.Range(1, Conjuntos.Total).All(c => a.Cabe(Mao(c))) && a.AlvosMaximos == 1), "quatro arcos, de duas mãos, em qualquer conjunto");
        Verificar(arcos.All(a => a.Puxada > 0.2 && a.Puxada < a.Intervalo - 0.2 && a.Passo is > 0 and < 1 && a.Alcance is > 3 and < 7 && a.Velocidade > 6), "todos pedem preparo, prendem os pés e têm recuperação");
        Verificar(arcos.All(a => a.EscalaAgilidade > a.EscalaForca), "a Agilidade é o atributo principal de todos");
        double[] Virtudes(Arco a) => new[] { a.DanoMinimo + a.DanoMaximo, -a.Intervalo, -a.Puxada, a.Passo, a.Alcance, a.Velocidade, a.BonusCritico, a.Firme ? 1 : 0, -a.NivelExigido, a.Preco > 0 ? -a.Preco : -1000 };
        Verificar(arcos.All(a => arcos.All(b => a == b || Virtudes(a).Zip(Virtudes(b)).Any(v => v.First > v.Second))), "nenhum é melhor que outro em tudo");
        Verificar(arcos.All(a => Mundo.Achados.Any(x => x.Itens.Any(i => i.Detalhes == a)) || Mundo.Locais.Any(l => l.Lojas.Any(o => o.Itens.Contains(a))) || Mundo.Receitas.Any(r => r.Resultado == a)), "todos se conseguem em algum lugar");
        var curto = ArcoDe(Mundo.ITEM_ID_ARCO_CURTO);
        Verificar(NovaPartida().Jogador.PodeUsar(curto) && Mundo.AchadoPorID(Mundo.ACHADO_ID_ARCO_DA_PRACA).LocalID == Mundo.LOCAL_ID_PRACA, "o primeiro se ganha na Praça e não pede nada");
        var j = NovaPartida().Jogador;
        double Puxa(int agilidade) { j.Agilidade = agilidade; return j.PuxadaCom(curto); }
        Verificar(Puxa(5) > Puxa(20) && Math.Abs(j.PuxadaCom(curto) / j.IntervaloCom(curto) - curto.Puxada / curto.Intervalo) < 1e-9, "a Agilidade encurta a puxada e a recuperação por igual");
        // De graça não é: à queima-roupa, no mesmo inimigo, a Faca rende mais do que o primeiro arco
        foreach (int agilidade in new[] { 5, 12, 25 })
        {
            j.Agilidade = agilidade;
            Verificar(j.DanoPorSegundoCom(curto) < j.DanoPorSegundoCom((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA)) * 0.8, $"com Agilidade {agilidade}, a Faca ainda bate bem mais de perto");
        }
    }

    static void FlechasEAlvos()
    {
        Cabecalho("A flecha e quem ela encontra");
        GeradorNumeroAleatorio.Semear(5);
        var p = Arqueiro(Mundo.ITEM_ID_ARCO_DE_CACA, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        var (a, b) = (p.MonstrosAtuais[0], p.MonstrosAtuais[1]);
        var arco = ArcoDe(Mundo.ITEM_ID_ARCO_DE_CACA);
        var flecha = p.SoltarFlecha();
        Verificar(Perdeu(a) == 0 && p.FlechasNoAr == 1 && flecha.Alcance == arco.Alcance && flecha.Velocidade == arco.Velocidade, "soltar a corda não fere ninguém: a flecha é que tem de chegar");
        Verificar(!p.EmCombate, "nem começa a luta");
        var (min, max) = p.Jogador.DanoCom(arco);
        p.AcertoDaFlecha(flecha, a);
        int perda = Perdeu(a);
        Verificar(perda >= min && perda <= max * 2 && p.EmCombate, "quem ela encontra sofre o golpe do arco");
        Verificar(p.AcertoDaFlecha(flecha, a).Count == 0 && p.AcertoDaFlecha(flecha, b).Count == 0 && Perdeu(a) == perda && Perdeu(b) == 0 && flecha.Restam == 0 && p.FlechasNoAr == 0, "uma vez só, e não atravessa");

        flecha = p.SoltarFlecha();
        p.FlechaPerdida(flecha);
        Verificar(p.AcertoDaFlecha(flecha, a).Count == 0 && p.FlechasNoAr == 0, "a que se perdeu não fere mais");
        Verificar(p.AcertoDaFlecha(null, a).Count == 0 && p.AcertoDaFlecha(p.SoltarFlecha(), null).Count == 0, "sem flecha ou sem alvo, nada");
        p.AcertoDaFlecha(p.SoltarFlecha(), Mundo.MonstroPorID(Mundo.MONSTRO_ID_RATO));
        Verificar(Perdeu(b) == 0, "só vale quem está ali");

        // Fôlego: quem acerta o recupera, quem erra não
        p.Folego = 1;
        p.FlechaPerdida(p.SoltarFlecha());
        Verificar(p.Folego == 1, "errar não devolve fôlego, e atirar não o gasta");
        p.AcertoDaFlecha(p.SoltarFlecha(), a);
        Verificar(Math.Abs(p.Folego - 1 - Partida.FolegoPorSegundoGolpeando * p.Jogador.IntervaloCom(arco)) < 1e-9, "acertar devolve o mesmo que com as outras armas");

        // Derrotar
        a.VidaAtual = 1;
        int xp = p.Jogador.PontosExperiencia;
        var (morre, tarde) = (p.SoltarFlecha(), p.SoltarFlecha());
        p.AcertoDaFlecha(morre, a);
        Verificar(!p.MonstrosAtuais.Contains(a) && p.Jogador.PontosExperiencia > xp, "quem cai por uma flecha rende o mesmo");
        Verificar(!p.Fere(tarde, a) && p.AcertoDaFlecha(tarde, a).Count == 0 && p.Fere(tarde, b), "a seguinte passa por quem já caiu, e segue");
        p.PassaTempo(Partida.TempoDeCombate + 1);
        Arma(p, Mundo.ITEM_ID_PORRETE);
        Verificar(p.SoltarFlecha() == null, "sem arco na mão, não há flecha");
    }

    static void FlechasJaSoltas()
    {
        Cabecalho("A flecha é de quem a soltou, como era");
        GeradorNumeroAleatorio.Semear(9);
        var p = Arqueiro(Mundo.ITEM_ID_ARCO_CURTO, Mundo.MONSTRO_ID_RATO);
        var m = p.MonstrosAtuais[0];
        var j = p.Jogador;
        var (min, max) = j.DanoCom(ArcoDe(Mundo.ITEM_ID_ARCO_CURTO));
        p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(1));
        bool certo = true;
        for (int i = 0; i < 60; i++)
        {
            Arma(p, Mundo.ITEM_ID_ARCO_CURTO);
            j.Agilidade = 20;
            var flecha = p.SoltarFlecha();
            Arma(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS);
            j.Agilidade = 60;
            int antes = Perdeu(m);
            p.AcertoDaFlecha(flecha, m);
            certo &= Perdeu(m) - antes >= min && Perdeu(m) - antes <= max * 2;
        }
        Verificar(certo, "trocada a arma e mudados os atributos, ela fere com o que valia ao sair");

        // Atirar abre a guarda de quem troca para o escudo
        j.Agilidade = 20;
        p.PassaTempo(Partida.TempoDeCombate + 1);
        p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), Mao(1));
        p.Equipar(Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS), new Lugar(Slot.MaoSecundaria, 1));
        Arma(p, Mundo.ITEM_ID_ARCO_CURTO);
        p.SeguraEscudo(true);
        Verificar(!p.EscudoErguido && p.ImpedeEscudo.Contains("duas mãos"), "com o arco na mão não há escudo");
        p.PassaTempo(1);
        p.SoltarFlecha();
        double folego = p.Folego = 1;
        p.AtivarConjunto(1);
        Verificar(!p.EscudoErguido && p.Folego == folego, "soltar e trocar não ergue o escudo na hora, nem devolve fôlego");
        p.PassaTempo(0.36);
        Verificar(p.EscudoErguido, "ele vem depois da abertura");

        // O que voa não sobrevive à luta
        Arma(p, Mundo.ITEM_ID_ARCO_CURTO);
        var velha = p.SoltarFlecha();
        NoCampo(p, Mundo.MONSTRO_ID_RATO);
        Verificar(p.FlechasNoAr == 0 && p.AcertoDaFlecha(velha, p.MonstrosAtuais[0]).Count == 0, "mudar de lugar apaga as flechas");
        velha = p.SoltarFlecha();
        j.VidaAtual = 1;
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(p.UltimaMorte != null && p.FlechasNoAr == 0, "cair também");
    }

    static void HabilidadesDeArco()
    {
        Cabecalho("Leque e Flecha perfurante");
        GeradorNumeroAleatorio.Semear(3);
        var p = Arqueiro(Mundo.ITEM_ID_ARCO_DE_CACA, Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 8).ToArray());
        var j = p.Jogador;
        var (leque, perfurante) = (H(Mundo.HABILIDADE_ID_LEQUE), H(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE));
        var uso = p.Usar(leque);
        Verificar(p.Folego == Partida.FolegoMaximo - 1 && p.Acertar(uso, Todos(p)).Count == 0 && p.MonstrosAtuais.All(m => Perdeu(m) == 0), "gasta o fôlego de todas, e não fere sem que uma flecha chegue");
        var flechas = p.SoltarFlechas(uso);
        Verificar(flechas.Count == 6 && uso.Restam == 0 && p.SoltarFlechas(uso).Count == 0, "com Agilidade 20, seis flechas, uma vez só");
        p.Encerrar(uso);
        foreach (var f in flechas)
            p.AcertoDaFlecha(f, p.MonstrosAtuais[0]);
        var (min, max) = (uso.Execucao.DanoMinimo, uso.Execucao.DanoMaximo);
        Verificar(Perdeu(p.MonstrosAtuais[0]) >= min && Perdeu(p.MonstrosAtuais[0]) <= max * 2 + 1, "à queima-roupa, um inimigo só sofre uma delas");
        Verificar(flechas.Skip(1).All(f => f.Restam == 1), "as outras passam por ele");
        for (int i = 1; i < flechas.Count; i++)
            p.AcertoDaFlecha(flechas[i], p.MonstrosAtuais[i]);
        Verificar(p.MonstrosAtuais.Count(m => Perdeu(m) > 0) == 6, "e ainda ferem outros");
        Verificar(p.Folego == Partida.FolegoMaximo - 1, "a habilidade não se paga acertando");

        p.PassaTempo(20);
        uso = p.Usar(perfurante);
        var pesada = p.SoltarFlechas(uso).Single();
        p.Encerrar(uso);
        int[] antes = p.MonstrosAtuais.Select(Perdeu).ToArray();
        for (int volta = 0; volta < 2; volta++)
            foreach (var m in p.MonstrosAtuais.ToList())
                p.AcertoDaFlecha(pesada, m);
        Verificar(p.MonstrosAtuais.Select(Perdeu).Zip(antes).Count(x => x.First > x.Second) == 4 && pesada.Restam == 0, "a perfurante atravessa quatro, cada um uma vez");
        Verificar(perfurante.Interrompe && !leque.Interrompe, "só ela corta o tiro de quem o preparava");

        // Desistir e trocar
        p.PassaTempo(20);
        uso = p.Usar(leque);
        p.Encerrar(uso);
        Verificar(p.SoltarFlechas(uso).Count == 0, "quem desiste no preparo não solta nada");
        p.PassaTempo(20);
        uso = p.Usar(leque);
        Arma(p, Mundo.ITEM_ID_FACA_DE_CACA);
        Verificar(p.SoltarFlechas(uso).Count == 0 && p.Recarga(leque) > 0, "trocar de arma no preparo também não, e a recarga continua");
        p.Encerrar(uso);
        Verificar(p.Impedimento(leque) == "Pede: arco.", "sem arco, diz o que falta");
    }

    static void TerceiroConjunto()
    {
        Cabecalho("O terceiro conjunto");
        var p = NovaPartida();
        var j = p.Jogador;
        j.Ouro = 1000;
        p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        p.Examinar(Achado(Mundo.ACHADO_ID_ARCO_DA_PRACA));
        Verificar(Da(p, Mundo.ITEM_ID_ARCO_CURTO).Lugar == Mao(2) && j.ConjuntoAtivo == 1 && j.Ouro == 1000, "ganho da sentinela, o arco vai para o primeiro conjunto vazio, e nada muda na mão");
        p.Equipar(Da(p, Mundo.ITEM_ID_ARCO_CURTO), Mao(3));
        Verificar(p.AtivarConjunto(2).Single().Contains("vazio") && j.ConjuntoAtivo == 1, "um conjunto vazio é recusado, e diz-se");
        p.TrocarConjunto();
        Verificar(j.ConjuntoAtivo == 3 && j.Arma.ID == Mundo.ITEM_ID_ARCO_CURTO, "a tecla de trocar pula o vazio e chega ao arco");
        p.TrocarConjunto();
        Verificar(j.ConjuntoAtivo == 1, "e dá a volta");
        p.Comprar(Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        Verificar(string.Join("", Enumerable.Range(0, 4).Select(_ => { p.TrocarConjunto(); return j.ConjuntoAtivo; })) == "2312", "com os três prontos, 1, 2, 3");

        // O arco em qualquer um, e nenhum com escudo
        var arco = Da(p, Mundo.ITEM_ID_ARCO_CURTO);
        p.Equipar(arco, Mao(1));
        Verificar(arco.Lugar == Mao(1) && Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA).Lugar == Mao(3) && Coerentes(p), "o arco e a espada trocam de conjunto");
        p.Equipar(arco, Mao(3));
        j.AdicioneItemAoInventario(EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS));
        p.Equipar(Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS), new Lugar(Slot.MaoSecundaria, 3));
        Verificar(arco.Lugar == null && !p.Pronto(3), "o escudo não divide as mãos com o arco: um guarda o outro");
        p.Equipar(arco, Mao(3));
        Verificar(arco.Lugar == Mao(3) && Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS).Lugar == null, "nos dois sentidos");

        // Com o arco em uso, onde vai o resto se não se diz
        p.AtivarConjunto(3);
        Verificar(p.LugarPadrao(EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS)) == new Lugar(Slot.MaoSecundaria, 1), "com o arco em uso, o escudo vai para um conjunto que o aceite");
        j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_LANCA_DE_PESCA));
        p.Equipar(Da(p, Mundo.ITEM_ID_LANCA_DE_PESCA), Mao(1));
        Verificar(p.LugarPadrao(EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS)) == new Lugar(Slot.MaoSecundaria, 2), "e não desarma quem usa a Lança");
        p.Guardar(Da(p, Mundo.ITEM_ID_FACA_DE_CACA));
        Verificar(p.LugarPadrao((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA)) == Mao(3), "uma arma vai para o conjunto em uso, seja o que for que esteja nele");

        // Só o que está em uso vale
        var outro = Da(p, Mundo.ITEM_ID_ARCO_CURTO);
        Verificar(j.Estatisticas.ADistancia == outro.Detalhes && j.Estatisticas.Puxada > 0 && j.EstatisticasDo(1).ADistancia == null, "a ficha mostra a puxada só com o arco");
        NoCampo(p, Mundo.MONSTRO_ID_RATO);
        p.MonstrosAtuais[0].VidaAtual = p.MonstrosAtuais[0].VidaMaxima = 1000;
        p.AcertoDaFlecha(p.SoltarFlecha(), p.MonstrosAtuais[0]);
        Verificar(p.EquipamentoTravado && p.Guardar(outro).Single().Contains("Em combate") && p.AtivarConjunto(1).Single().Contains("Conjunto 1"), "em combate não se rearruma, mas se troca de conjunto");
    }

    static void ArcoNoSave()
    {
        Cabecalho("O arco no save");
        string caminho = Path.GetTempFileName();
        try
        {
            var p = Arqueiro(Mundo.ITEM_ID_ARCO_DE_SEDA, Mundo.MONSTRO_ID_RATO);
            p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
            p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(2));
            p.DefinirAtalho(TipoDeArma.Arco, 0, H(Mundo.HABILIDADE_ID_FLECHA_PERFURANTE));
            p.Jogador.Visitados.Remove(-5); // o campo de teste
            p.SoltarFlecha();
            Verificar(p.Salvar(caminho), "salva com uma flecha no ar");
            var q = NovaPartida();
            Verificar(q.Carregar(caminho) && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p) && q.Jogador.ConjuntoAtivo == 3 && q.Jogador.Arma.ID == Mundo.ITEM_ID_ARCO_DE_SEDA, "os três conjuntos, o ativo e os atalhos do arco voltam");
            Verificar(q.FlechasNoAr == 0 && q.NoAtalho(0).ID == Mundo.HABILIDADE_ID_FLECHA_PERFURANTE, "a flecha, não");
            var velha = p.SoltarFlecha();
            p.Carregar(caminho);
            Verificar(p.FlechasNoAr == 0 && !p.Fere(velha, null), "carregar por cima apaga as que voavam");

            // Uma aventura da v0.9.0-alpha: a mesma, sem arco nenhum
            var antiga = NovaPartida();
            antiga.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE));
            antiga.Jogador.AdicioneItemAoInventario(EscudoDe(Mundo.ITEM_ID_BROQUEL));
            antiga.Equipar(Da(antiga, Mundo.ITEM_ID_PORRETE), Mao(2));
            antiga.Equipar(Da(antiga, Mundo.ITEM_ID_BROQUEL), new Lugar(Slot.MaoSecundaria, 2));
            antiga.AtivarConjunto(2);
            antiga.Salvar(caminho);
            string v9 = File.ReadAllText(caminho).Replace($"\"Versao\": {Salvamento.VersaoAtual}", "\"Versao\": 9");
            File.WriteAllText(caminho, v9);
            File.Delete(caminho + ".v9");
            var r = NovaPartida();
            Verificar(r.Carregar(caminho) && Salvamento.ParaTexto(r) == Salvamento.ParaTexto(antiga) && !r.Pronto(3) && r.ProximoConjunto == 1, "uma aventura da versão 9 abre igual, com o terceiro conjunto vazio");
            r.Salvar(caminho);
            Verificar(File.ReadAllText(caminho + ".v9") == v9 && File.ReadAllText(caminho).Contains($"\"Versao\": {Salvamento.VersaoAtual}"), "e o original fica guardado ao salvar");

            // Editado: conjunto 3 em uso sem nada nele, e uma espada lá
            File.WriteAllText(caminho, v9.Replace("\"ConjuntoAtivo\": 2", "\"ConjuntoAtivo\": 3").Replace("\"Conjunto\": 1", "\"Conjunto\": 3"));
            var e = NovaPartida();
            Verificar(e.Carregar(caminho) && Coerentes(e) && e.Jogador.ConjuntoAtivo == 3 && Da(e, Mundo.ITEM_ID_ESPADA_ENFERRUJADA).Lugar == Mao(3), "uma espada no terceiro fica lá: é um conjunto como os outros");
        }
        finally
        {
            File.Delete(caminho);
            File.Delete(caminho + ".v9");
        }
    }
}
