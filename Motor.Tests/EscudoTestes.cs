using System;
using System.IO;
using System.Linq;
using Motor;

// Fase 22-A.1: escudos e o bloqueio direcional
static partial class Program
{
    static readonly Chegada DeFrente = new Chegada(0), PelasCostas = new Chegada(180);
    static Escudo EscudoDe(int id) => (Escudo)Mundo.ItemPorID(id);

    // Um monstro que fere sempre o mesmo, na frente de quem tem este escudo já erguido
    static (Partida, Monstro) EmGuarda(int escudo, int dano = 10, Natureza natureza = Natureza.Fisico, int armadura = 0)
    {
        var p = NovaPartida();
        var j = p.Jogador;
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        j.Vigor += 10;
        j.VidaAtual = j.VidaMaximaEfetiva;
        foreach (int id in new[] { escudo, armadura }.Where(i => i != 0))
        {
            j.AdicioneItemAoInventario(Mundo.ItemPorID(id));
            p.Vestir((Armadura)Mundo.ItemPorID(id));
        }
        IrParaJardim(p);
        var monstro = p.MonstrosAtuais[0];
        (monstro.DanoMinimo, monstro.DanoMaximo, monstro.Natureza) = (dano, dano, natureza);
        p.SeguraEscudo(true);
        return (p, monstro);
    }

    static int Fere(Partida p, Monstro m, Chegada? por)
    {
        int antes = p.Jogador.VidaAtual;
        p.AtaqueDoMonstro(m, por);
        return antes - p.Jogador.VidaAtual;
    }

    static void EscudosDoMundo()
    {
        Cabecalho("Os escudos");
        var escudos = Mundo.Itens.OfType<Escudo>().ToList();
        Verificar(escudos.Count == 4 && escudos.All(e => e.Slot == Slot.MaoSecundaria && !e.ADistancia && e.Protecao == 0), "quatro escudos, na outra mão, e nenhum protege parado");
        Verificar(escudos.All(e => e.Fisico is >= 40 and <= 80 && e.Magico is > 0 and <= 40 && e.Magico < e.Fisico && e.Angulo is >= 90 and <= 160 && e.Sustento > 0 && e.Passo is > 0 and < 1 && e.Abertura > 0), "seguram mais o que tem corpo, de um lado só, e prendem os pés");
        // Nenhum ganha de outro em tudo
        double[] Virtudes(Escudo e) => new[] { e.Fisico, e.Magico, e.Angulo, e.Sustento, e.Passo, -e.Abertura, e.Ritmo, -e.NivelExigido, -e.Preco };
        Verificar(escudos.All(a => escudos.All(b => a == b || Virtudes(a).Zip(Virtudes(b)).Any(v => v.First > v.Second))), "nenhum é melhor que outro em tudo");
        var primeiro = EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        Verificar(NovaPartida().Jogador.PodeUsar(primeiro) && Mundo.AchadoPorID(Mundo.ACHADO_ID_ARMEIRO_DO_POSTO).Itens.Single().Detalhes == primeiro, "o primeiro está no Posto, antes da mata, e não pede nada");
        Verificar(escudos.All(e => Mundo.Achados.Any(a => a.Itens.Any(i => i.Detalhes == e)) || Mundo.Locais.Any(l => l.Lojas.Any(o => o.Itens.Contains(e))) || Mundo.Receitas.Any(r => r.Resultado == e)), "todos se conseguem em algum lugar");
        Verificar(new[] { Mundo.MONSTRO_ID_ECO, Mundo.MONSTRO_ID_REFLEXO, Mundo.MONSTRO_ID_ACENDEDOR }.All(id => Mundo.MonstroPorID(id).Natureza == Natureza.Magico)
            && Mundo.MonstroPorID(Mundo.MONSTRO_ID_SAPO_CUSPIDOR).Natureza == Natureza.Fisico && Mundo.MonstroPorID(Mundo.MONSTRO_ID_SINEIRA) is { Natureza: Natureza.Fisico, NaturezaDeLonge: Natureza.Magico },
            "som e luz são mágicos; cuspe tem corpo; a Sineira bate com um e toca o outro");
    }

    static void BloqueioDirecional()
    {
        Cabecalho("O lado protegido");
        var tabuas = EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        foreach (var (angulo, cobre) in new[] { (0.0, true), (45, true), (-45, true), (59.9, true), (60, true), (-60, true), (60.1, false), (90, false), (-90, false), (135, false), (180, false) })
        {
            var (p, m) = EmGuarda(tabuas.ID);
            int dano = Fere(p, m, new Chegada(angulo));
            Verificar(dano == (cobre ? 4 : 10) && p.UltimaDefesa.Desfecho == (cobre ? Desfecho.Segurou : Desfecho.PeloFlanco), $"a {angulo} graus, {(cobre ? "segura" : "passa inteiro")}");
        }
        foreach (var e in Mundo.Itens.OfType<Escudo>())
            Verificar(e.Cobre(e.Angulo / 2.0) && !e.Cobre(e.Angulo / 2.0 + 0.5), $"{e.Nome}: a borda é a dos seus {e.Angulo} graus");

        var (q, rato) = EmGuarda(tabuas.ID);
        double folego = q.Folego;
        Verificar(Fere(q, rato, new Chegada(0, false)) == 10 && q.UltimaDefesa.Desfecho == Desfecho.NaoSeBloqueia && q.Folego == folego, "o que vem de cima não se bloqueia, nem custa fôlego");
        Verificar(Fere(q, rato, null) == 10 && q.UltimaDefesa == null, "sem lado de onde venha, o escudo não o encontra");
        Verificar(Fere(q, rato, PelasCostas) == 10 && q.Folego == folego, "pelas costas também não custa nada");
        q.SeguraEscudo(false);
        Verificar(Fere(q, rato, DeFrente) == 10 && q.UltimaDefesa == null, "baixo, o escudo não vale nada");

        // Projéteis: o lado é o da chegada, e uma vez só
        var (r, sapo) = EmGuarda(tabuas.ID);
        var (gota, outra) = (r.Disparar(sapo), r.Disparar(sapo));
        int vida = r.Jogador.VidaAtual;
        r.AcertoDoDisparo(gota, DeFrente);
        r.AcertoDoDisparo(gota, DeFrente);
        Verificar(r.Jogador.VidaAtual == vida - 4, "um projétil de frente é seguro, uma vez só");
        r.AcertoDoDisparo(outra, PelasCostas);
        Verificar(r.Jogador.VidaAtual == vida - 14, "e outro, pelas costas, passa");
    }

    static void MitigacaoDoEscudo()
    {
        Cabecalho("Quanto ele segura");
        foreach (var e in Mundo.Itens.OfType<Escudo>())
            foreach (var natureza in Enum.GetValues<Natureza>())
            {
                var (p, m) = EmGuarda(e.ID, 20, natureza);
                Verificar(Fere(p, m, DeFrente) == 20 - (int)Math.Round(20 * e.Contra(natureza) / 100.0), $"{e.Nome}: {e.Contra(natureza)}% do {(natureza == Natureza.Magico ? "mágico" : "físico")}");
            }

        // A armadura primeiro, o escudo sobre o que ela deixou
        var (c, rato) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 20, armadura: Mundo.ITEM_ID_COTA_REMENDADA);
        double antes = c.Folego;
        Verificar(Fere(c, rato, DeFrente) == 6 && Math.Abs(antes - c.Folego - 9 / 12.0) < 1e-9, "a cota apara 5, o escudo 60% dos 15, e a armadura poupa fôlego");
        rato.IgnoraArmadura = true;
        Verificar(Fere(c, rato, DeFrente) == 8, "o que ignora a armadura não ignora o escudo");
        Verificar(c.AtaqueDoMonstro(rato, DeFrente).Single().Contains("o escudo segurou 12"), "a mensagem diz quanto");

        // Tudo junto não faz ninguém invulnerável
        var (t, alferes) = EmGuarda(Mundo.ITEM_ID_PAVES_DA_GUARDA, 30, armadura: Mundo.ITEM_ID_BRIGANDINA);
        var brado = Mundo.HabilidadePorID(Mundo.HABILIDADE_ID_BRADO);
        t.Jogador.Aprende(brado);
        var uso = t.Usar(brado);
        t.Acertar(uso);
        t.Encerrar(uso);
        t.Folego = Partida.FolegoMaximo;
        Verificar(t.Firmeza > 0 && t.EscudoErguido && Fere(t, alferes, DeFrente) == 5, "pavês, brigandina e Brado juntos: 15% do golpe ainda passa");
        alferes.DanoMinimo = alferes.DanoMaximo = 1;
        Verificar(Fere(t, alferes, DeFrente) == 1, "e nunca menos de 1");

        // Sem escudo nada mudou
        var (s, m2) = EmGuarda(0, 20, armadura: Mundo.ITEM_ID_COTA_REMENDADA);
        Verificar(!s.EscudoErguido && Fere(s, m2, DeFrente) == 15 && s.Folego == Partida.FolegoMaximo && s.UltimaDefesa == null, "sem escudo, segurar a tecla não muda nada");
    }

    static void FolegoDoEscudo()
    {
        Cabecalho("O fôlego e a guarda rompida");
        var (p, m) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 20);
        Fere(p, m, DeFrente);
        Verificar(Math.Abs(p.Folego - 2) < 1e-9, "cada carga segura 12 de dano");
        p.PassaTempo(1);
        Verificar(Math.Abs(p.Folego - 2) < 1e-9, "erguido, o fôlego não volta");
        p.SeguraEscudo(false);
        p.PassaTempo(1);
        Verificar(p.Folego > 2, "baixo, volta");
        p.SeguraEscudo(true);
        p.Folego = 0.5;
        Verificar(Fere(p, m, DeFrente) == 14 && p.Folego == 0 && p.Ruptura == Partida.DuracaoDaRuptura && p.UltimaDefesa is { Desfecho: Desfecho.Rompeu, Seguro: 6 }, "sem fôlego para o golpe inteiro, segura o que dá e se rompe");
        Verificar(!p.EscudoErguido && Fere(p, m, DeFrente) == 20 && p.Ruptura == Partida.DuracaoDaRuptura, "rompida, não protege, e outro golpe não prolonga a espera");
        int vida = m.VidaAtual;
        p.AtaqueDoJogador(p.ArmaSelecionada, m);
        Verificar(m.VidaAtual < vida || !p.MonstrosAtuais.Contains(m), "rompida a guarda, ainda se golpeia");
        p.PassaTempo(Partida.DuracaoDaRuptura + 0.01);
        Verificar(p.EscudoErguido, "e ela volta sozinha, com a tecla ainda segura");

        // Golpes fracos também cansam
        var (r, rato) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 1);
        Fere(r, rato, DeFrente);
        Verificar(Math.Abs(r.Folego - (3 - Escudo.CustoMinimo)) < 1e-9, "nem o golpe mais fraco se segura de graça");
        // Vários no mesmo instante: cada um paga o seu
        var (g, lobo) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 20);
        int sofrido = Enumerable.Range(0, 4).Sum(_ => Fere(g, lobo, DeFrente));
        Verificar(sofrido == 8 * 3 + 20 && g.Ruptura > 0, "quatro golpes juntos: três seguros, e o quarto rompe a guarda");

        // Trocar de conjunto não a refaz
        var (t, m3) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 20);
        t.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_MARTELO_DAS_HORAS));
        t.Jogador.Forca += 20;
        t.PassaTempo(Partida.TempoDeCombate + 1);
        t.Equipar(Da(t, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
        t.Folego = 0.1;
        Fere(t, m3, DeFrente);
        t.TrocarConjunto();
        Verificar(t.Jogador.Escudo == null && !t.EscudoErguido && t.ImpedeEscudo.Contains("duas mãos"), "com o Martelo na mão não há escudo");
        t.TrocarConjunto();
        Verificar(t.Ruptura > 0 && !t.EscudoErguido && t.Folego == 0, "trocar e voltar não devolve o fôlego nem a guarda");
        // Nem esconde a recuperação do golpe: o Martelo golpeia, e o escudo do outro conjunto espera
        t.TrocarConjunto();
        t.PassaTempo(5);
        t.AbreGuarda();
        t.TrocarConjunto();
        t.SeguraEscudo(true);
        Verificar(!t.EscudoErguido, "golpear com o Martelo e trocar não ergue o escudo na hora");
        t.PassaTempo(0.36);
        Verificar(t.EscudoErguido, "ele vem depois da abertura");
    }

    static void EscudoEOsGolpes()
    {
        Cabecalho("Golpear abre a guarda");
        var (p, m) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        p.AtaqueDoJogador(p.ArmaSelecionada);
        Verificar(!p.EscudoErguido && Fere(p, m, DeFrente) == 10, "o golpe, mesmo no vazio, tira o escudo da frente");
        p.PassaTempo(0.34);
        Verificar(!p.EscudoErguido, "por 0,35 s, com o de tábuas");
        p.PassaTempo(0.02);
        Verificar(p.EscudoErguido, "e ele volta com a tecla segura");
        var (b, _) = EmGuarda(Mundo.ITEM_ID_BROQUEL);
        b.AbreGuarda();
        b.PassaTempo(0.21);
        Verificar(b.EscudoErguido, "o broquel volta antes");

        // O Revide e o escudo são coisas diferentes
        var (r, rato) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        var revide = Mundo.HabilidadePorID(Mundo.HABILIDADE_ID_REVIDE);
        r.Jogador.Aprende(revide);
        var uso = r.Usar(revide);
        double folego = r.Folego;
        Verificar(!r.EscudoErguido && Fere(r, rato, PelasCostas) == 0 && r.Aparos == 1 && r.Folego >= folego, "o Revide apara tudo, de qualquer lado, sem o escudo");
        r.Encerrar(uso);
        Verificar(r.EscudoErguido, "e o escudo volta quando ele acaba");
    }

    static void EscudoNasMaos()
    {
        Cabecalho("O escudo e as duas mãos");
        var p = ComTudo();
        var j = p.Jogador;
        j.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        (j.Forca, j.Agilidade, j.Vigor) = (30, 30, 30);
        string posses = Posses(p);
        var outra = new Lugar(Slot.MaoSecundaria, 1);
        var tabuas = Da(p, Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        foreach (var arma in Mundo.Itens.OfType<Arma>().Where(a => a.ID != 0))
        {
            p.Equipar(tabuas, outra);
            var mensagens = p.Equipar(Da(p, arma.ID), Mao(1));
            if (Da(p, arma.ID).Lugar != Mao(1))
                continue; // já estava ali
            Verificar((tabuas.Lugar == outra) == !arma.DuasMaos && (!arma.DuasMaos || mensagens.Any(m => m.Contains("Não cabem") && m.Contains("Escudo de tábuas"))), $"{arma.Nome}: {(arma.DuasMaos ? "pede as duas mãos, e isso é dito" : "deixa uma livre")}");
        }
        Verificar(p.Equipar(tabuas, new Lugar(Slot.MaoSecundaria, 3)).Single().Contains("não serve") && p.Equipar(tabuas, Mao(1)).Single().Contains("não serve"), "nem no conjunto à distância, nem na mão da arma");
        Verificar(Posses(p) == posses && Coerentes(p), "nada se perde");

        // Cada peça num conjunto só; o parado não protege
        p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), Mao(1));
        p.Equipar(Da(p, Mundo.ITEM_ID_PORRETE), Mao(2));
        p.Equipar(tabuas, outra);
        p.Equipar(tabuas, new Lugar(Slot.MaoSecundaria, 2));
        Verificar(j.Em(outra) == null && tabuas.Lugar.Value.Conjunto == 2 && j.Escudo == null, "o mesmo escudo não fica em dois conjuntos, e o do parado não conta");
        double ritmo = j.IntervaloCom(p.ArmaSelecionada);
        p.Equipar(Da(p, Mundo.ITEM_ID_PAVES_DA_GUARDA), new Lugar(Slot.MaoSecundaria, 2));
        Verificar(j.IntervaloCom(p.ArmaSelecionada) == ritmo, "nem o peso dele");
        p.TrocarConjunto();
        Verificar(j.Escudo.ID == Mundo.ITEM_ID_PAVES_DA_GUARDA && j.Pecas().Contains(j.Escudo), "em uso, sim");

        // Sem que se diga onde, não desarma ninguém
        p.Guardar(Da(p, Mundo.ITEM_ID_PAVES_DA_GUARDA));
        p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
        Verificar(p.LugarPadrao(EscudoDe(Mundo.ITEM_ID_BROQUEL)) == outra, "com o Martelo em uso, o escudo vai para o outro conjunto");
        var (antes, depois) = j.Compara(EscudoDe(Mundo.ITEM_ID_BROQUEL), outra);
        Verificar(antes.Escudo == null && depois.Escudo.ID == Mundo.ITEM_ID_BROQUEL, "a comparação mostra o escudo");

        // A trava do combate vale para ele
        var (t, m) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS);
        Fere(t, m, DeFrente);
        Verificar(t.EquipamentoTravado && t.Guardar(Da(t, Mundo.ITEM_ID_ESCUDO_DE_TABUAS)).Single().Contains("Em combate") && t.Jogador.Escudo != null, "em combate, ninguém troca de escudo");
    }

    // Para ler o que está em uso
    static System.Collections.Generic.List<Equipamento> Pecas(this Jogador j) => j.EmUso.ToList();

    static void EscudoNoSave()
    {
        Cabecalho("Escudo, morte, viagem e save");
        string caminho = Path.GetTempFileName();
        try
        {
            var (p, m) = EmGuarda(Mundo.ITEM_ID_ESCUDO_DE_TABUAS, 20);
            p.Folego = 0.1;
            Fere(p, m, DeFrente);
            Verificar(p.Ruptura > 0 && p.Salvar(caminho), "salva no meio de uma luta, com a guarda rompida");
            var q = NovaPartida();
            q.SeguraEscudo(true);
            Verificar(q.Carregar(caminho) && Salvamento.VersaoAtual == 9 && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p) && q.Jogador.Escudo?.ID == Mundo.ITEM_ID_ESCUDO_DE_TABUAS, "carregar traz o escudo no lugar, sem versão nova");
            Verificar(!q.EscudoErguido && q.Ruptura == 0 && q.UltimaDefesa == null && q.Folego == 0, "mas de escudo baixo, e com o fôlego que tinha");

            p.PassaTempo(3);
            p.SeguraEscudo(true);
            p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
            Verificar(!p.EscudoErguido, "viajar baixa o escudo");
            IrParaJardim(p);
            p.SeguraEscudo(true);
            p.Jogador.VidaAtual = 1;
            p.AtaqueDoMonstro(p.MonstrosAtuais[0], PelasCostas);
            Verificar(p.UltimaMorte != null && !p.EscudoErguido && p.Ruptura == 0 && p.Jogador.Escudo != null, "morrer também, e ele continua no braço");

            // Um arquivo editado: escudo e arma de duas mãos no mesmo conjunto
            File.WriteAllText(caminho, File.ReadAllText(caminho).Replace($"\"ItemId\": {Mundo.ITEM_ID_ESPADA_ENFERRUJADA},", $"\"ItemId\": {Mundo.ITEM_ID_LANCA_DE_PESCA},"));
            var e = NovaPartida();
            Verificar(e.Carregar(caminho) && Coerentes(e) && !(e.Jogador.Escudo != null && e.Jogador.Arma.DuasMaos) && e.Jogador.Tem(EscudoDe(Mundo.ITEM_ID_ESCUDO_DE_TABUAS)), "um save editado com os dois na mesma mão se arruma, sem perder o escudo");
        }
        finally
        {
            File.Delete(caminho);
        }
    }
}
