using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Motor;

// Fase 22-B.1-B: três conjuntos iguais, as vestimentas arcanas e as vagas de consumível
partial class Program
{
    static Lugar Outra(int conjunto) => new Lugar(Slot.MaoSecundaria, conjunto);

    static void ConjuntosUniversais()
    {
        Cabecalho("Qualquer arma em qualquer conjunto");
        var p = ComTudo();
        p.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(20);
        (p.Jogador.Forca, p.Jogador.Agilidade, p.Jogador.Vigor, p.Jogador.Inteligencia) = (20, 20, 12, 20);
        var j = p.Jogador;
        string posses = Posses(p);
        // Uma de cada tipo, em cada um dos três
        foreach (var arma in Mundo.Itens.OfType<Arma>().DistinctBy(a => a.Tipo))
            for (int c = 1; c <= Conjuntos.Total; c++)
            {
                p.Equipar(Da(p, arma.ID), Mao(c));
                p.AtivarConjunto(c);
                Verificar(j.ConjuntoAtivo == c && j.Arma == arma && Coerentes(p), $"{arma.Nome} no conjunto {c}, e em uso");
            }
        Verificar(Posses(p) == posses, "e nada se perdeu nem se duplicou pelo caminho");

        // As combinações que a fase pede: (arma, outra mão)
        var (espada, porrete, lanca, faca, punhal) = (Mundo.ITEM_ID_ESPADA_ENFERRUJADA, Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_LANCA_DE_PESCA, Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_PUNHAL_DE_VIDRO);
        var (arco, aprendiz, ferrado, espelhos) = (Mundo.ITEM_ID_ARCO_CURTO, Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.ITEM_ID_CAJADO_FERRADO, Mundo.ITEM_ID_CAJADO_DE_ESPELHOS);
        int broquel = Mundo.ITEM_ID_BROQUEL;
        foreach (var (nome, trio) in new (string, (int Arma, int Escudo)[])[]
        {
            ("espada e escudo, martelo, lança", new[] { (espada, broquel), (Mundo.ITEM_ID_MARTELO_DAS_HORAS, 0), (lanca, 0) }),
            ("arco, cajado, adaga", new[] { (arco, 0), (aprendiz, 0), (faca, 0) }),
            ("três cajados", new[] { (aprendiz, 0), (ferrado, 0), (espelhos, 0) }),
            ("espada e escudo, cajado, arco", new[] { (espada, broquel), (aprendiz, 0), (arco, 0) }),
            ("adaga, adaga, espada e escudo", new[] { (faca, 0), (punhal, 0), (espada, broquel) }),
            ("três corpo a corpo", new[] { (espada, 0), (porrete, broquel), (faca, 0) }),
        })
        {
            foreach (var ii in j.Inventario.Where(ii => ii.Lugar is { NaMao: true }).ToList())
                p.Guardar(ii);
            for (int c = 1; c <= 3; c++)
            {
                p.Equipar(Da(p, trio[c - 1].Arma), Mao(c));
                if (trio[c - 1].Escudo != 0)
                    p.Equipar(Da(p, trio[c - 1].Escudo), Outra(c));
            }
            p.AtivarConjunto(1);
            bool certo = Coerentes(p) && Posses(p) == posses;
            for (int volta = 0; volta < 6; volta++)
            {
                var (arma, escudo) = trio[j.ConjuntoAtivo - 1];
                certo &= j.Arma.ID == arma && (j.Escudo?.ID ?? 0) == escudo;
                p.TrocarConjunto();
            }
            Verificar(certo && j.ConjuntoAtivo == 1, $"{nome}: a tecla passa pelos três, e cada um tem o seu");
        }

        // A mesma peça, num só; duas iguais são duas peças
        p.Equipar(Da(p, espada), Mao(1));
        p.Equipar(Da(p, espada), Mao(3));
        Verificar(Da(p, espada).Lugar == Mao(3) && j.Em(Mao(1))?.Detalhes.ID != espada, "a mesma espada não fica em dois conjuntos");
        j.AdicioneItemAoInventario(Mundo.ItemPorID(aprendiz));
        j.AdicioneItemAoInventario(Mundo.ItemPorID(aprendiz));
        var iguais = j.Inventario.Where(ii => ii.Detalhes.ID == aprendiz).ToList();
        for (int c = 1; c <= 3; c++)
            p.Equipar(iguais[c - 1], Mao(c));
        Verificar(iguais.Select(ii => ii.Lugar).SequenceEqual(new Lugar?[] { Mao(1), Mao(2), Mao(3) }) && Coerentes(p) && p.UsaMagia, "três cajados iguais são três peças, uma em cada");

        // Só o conjunto em uso vale: armas, escudo, e as contas do cajado
        var limpo = NovaPartida();
        foreach (int id in new[] { broquel, aprendiz })
            limpo.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        limpo.Equipar(Da(limpo, aprendiz), Mao(2));
        limpo.Equipar(Da(limpo, broquel), Outra(1));
        Verificar(limpo.Jogador.Escudo != null && limpo.Jogador.Estatisticas.ADistancia == null, "a espada com o escudo, e nada do cajado");
        limpo.TrocarConjunto();
        limpo.SeguraEscudo(true);
        Verificar(limpo.Jogador.Escudo == null && !limpo.EscudoErguido && limpo.Jogador.Estatisticas.ADistancia is Cajado, "o cajado, e nada do escudo");

        // A mana se vê com o cajado em qualquer um dos três; só na mochila, não
        for (int c = 1; c <= 3; c++)
        {
            limpo.Equipar(Da(limpo, aprendiz), Mao(c));
            Verificar(limpo.UsaMagia, $"cajado no conjunto {c}: a mana aparece");
        }
        limpo.Guardar(Da(limpo, aprendiz));
        Verificar(!limpo.UsaMagia, "na mochila, não");

        // Onde vai a que se ganha, e a que se equipa sem dizer onde
        var novo = NovaPartida();
        IrParaCabana(novo);
        novo.Examinar(Achado(Mundo.ACHADO_ID_CAJADO_DA_CABANA));
        Verificar(Da(novo, aprendiz).Lugar == Mao(2) && novo.Jogador.ConjuntoAtivo == 1, "o cajado da Cabana ocupa o primeiro conjunto vazio, sem mudar o que está na mão");
        novo.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        novo.Examinar(Achado(Mundo.ACHADO_ID_ARCO_DA_PRACA));
        Verificar(Da(novo, arco).Lugar == Mao(3), "e o arco, o seguinte");
        novo.Jogador.Ouro = 1000;
        novo.Comprar(Mundo.ItemPorID(faca));
        Verificar(Da(novo, faca).Lugar == null && Coerentes(novo), "com os três ocupados, a arma nova espera na mochila");
        Verificar(novo.LugarPadrao((Arma)Mundo.ItemPorID(faca)) == Mao(1), "e entra no conjunto em uso, se ele a escolhe");
        novo.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(broquel));
        novo.Equipar(Da(novo, broquel), Outra(1));
        novo.Guardar(Da(novo, arco));
        Verificar(novo.LugarPadrao((Arma)Mundo.ItemPorID(arco)) == Mao(3) && novo.LugarPadrao((Arma)Mundo.ItemPorID(faca)) == Mao(1), "uma arma de duas mãos não desarma o escudo se houver conjunto vazio; a de uma, não precisa");
        novo.Equipar(Da(novo, faca), Mao(3));
        Verificar(novo.LugarPadrao((Arma)Mundo.ItemPorID(arco)) == Mao(1), "sem nenhum vazio, vai para o que está em uso");

        var so = NovaPartida();
        so.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(aprendiz));
        so.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(broquel));
        so.Equipar(Da(so, aprendiz), Mao(1));
        so.Equipar(Da(so, broquel), so.LugarPadrao((Equipamento)Mundo.ItemPorID(broquel)));
        Verificar(so.Jogador.Arma.ID == aprendiz && Da(so, broquel).Lugar == Outra(2), "só com um cajado, equipar um escudo não o tira da mão");

        // Em combate só se alterna
        NoCampo(novo, Mundo.MONSTRO_ID_RATO);
        novo.AtaqueDoMonstro(novo.MonstrosAtuais[0]);
        string antes = string.Join(" ", novo.Jogador.Inventario.Select(ii => ii.Lugar));
        novo.Equipar(Da(novo, arco), Mao(2));
        novo.Guardar(Da(novo, aprendiz));
        Verificar(novo.EquipamentoTravado && antes == string.Join(" ", novo.Jogador.Inventario.Select(ii => ii.Lugar)), "em combate nada muda de lugar");
        Verificar(novo.TrocarConjunto().Single().Contains("Conjunto 2") && novo.TrocarConjunto().Single().Contains("Conjunto 3"), "e os três continuam ao alcance da tecla");
    }

    static void TrocaEntreIguais()
    {
        Cabecalho("Trocar entre conjuntos parecidos não dá nada de graça");
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.MONSTRO_ID_RATO, Mundo.MONSTRO_ID_RATO);
        var j = p.Jogador;
        p.Equipar(Da(p, Mundo.ITEM_ID_CAJADO_FERRADO), Mao(1));
        p.Equipar(Da(p, Mundo.ITEM_ID_CANA_DO_VIDREIRO), Mao(2));
        var orbe = H(Mundo.HABILIDADE_ID_ORBE_ARCANO);
        var barreira = H(Mundo.HABILIDADE_ID_BARREIRA_ARCANA);
        var alvo = p.MonstrosAtuais[0];
        p.Acertar(p.Usar(barreira), Array.Empty<Alvo>());
        p.Encerrar(p.EmUso);
        var uso = p.Usar(orbe);
        var bola = p.SoltarFlechas(uso).Single();
        p.Encerrar(uso);
        p.AcertoDaFlecha(p.SoltarFlecha(), p.MonstrosAtuais[1]); // em combate
        var dardo = p.SoltarFlecha();
        double devolve = j.ManaNatural * p.ManaPorSegundoGolpeando * j.IntervaloCom(p.ArmaSelecionada);
        j.VidaAtual -= 7;
        string Medidas() => $"{j.VidaAtual} {p.Mana} {p.Folego} {p.Recarga(orbe)} {p.Recarga(barreira)} {p.Barreira} {p.TempoDaBarreira} {p.RecargaDaPocao} {p.RecargaDaPocaoDeMana}";
        string antes = Medidas();
        for (int i = 0; i < 7; i++)
            p.TrocarConjunto();
        Verificar(Medidas() == antes && j.ConjuntoAtivo == 1, "três cajados, sete trocas: vida, mana, fôlego, recargas e Barreira como estavam");
        Verificar(p.Impedimento(orbe) != null && p.Usar(orbe) == null, "o orbe recarrega em todos: outro cajado não é outro orbe");
        p.Mana = 0;
        p.AcertoDaFlecha(dardo, alvo);
        Verificar(Quase(p.Mana, devolve) && dardo.Arma.ID == Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, "o dardo no ar devolve a mana do cajado que o soltou");
        int perdeu = Perdeu(alvo);
        p.AcertoDaFlecha(bola, alvo);
        Verificar(Perdeu(alvo) - perdeu >= uso.Execucao.DanoMinimo && Perdeu(alvo) - perdeu <= uso.Execucao.DanoMaximo * 2 + 1, "e o orbe fere como saiu");

        // Arco e cajado: cada um gasta e devolve o seu
        p.PassaTempo(60);
        p.Equipar(Da(p, Mundo.ITEM_ID_ARCO_DE_CACA), Mao(1));
        p.AtivarConjunto(1);
        p.PassaTempo(60);
        (p.Mana, p.Folego) = (10, 1);
        p.AcertoDaFlecha(p.SoltarFlecha(), alvo);
        Verificar(p.Mana == 10 && p.Folego > 1, "a flecha devolve fôlego, e não mana");
        p.AtivarConjunto(2);
        double folego = p.Folego;
        p.AcertoDaFlecha(p.SoltarFlecha(), alvo);
        Verificar(p.Mana > 10 && p.Folego == folego, "o dardo, mana, e não fôlego");

        // A guarda: nem rompida se conserta, nem aberta se fecha, passando por três escudos
        var g = ComTudo();
        NoCampo(g, Mundo.MONSTRO_ID_RATO);
        var escudos = new[] { Mundo.ITEM_ID_ESCUDO_DE_TABUAS, Mundo.ITEM_ID_BROQUEL, Mundo.ITEM_ID_ESCUDO_DE_CACOS };
        g.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(20);
        (g.Jogador.Forca, g.Jogador.Agilidade, g.Jogador.Vigor) = (20, 20, 20);
        var armas = new[] { Mundo.ITEM_ID_ESPADA_ENFERRUJADA, Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_FACA_DE_CACA };
        for (int c = 1; c <= 3; c++)
        {
            g.Equipar(Da(g, armas[c - 1]), Mao(c));
            g.Equipar(Da(g, escudos[c - 1]), Outra(c));
        }
        g.SeguraEscudo(true);
        Verificar(Enumerable.Range(1, 3).All(c => { g.AtivarConjunto(c); return g.EscudoErguido; }), "um escudo em cada conjunto, e cada um se ergue no seu");
        g.AbreGuarda();
        Verificar(Enumerable.Range(1, 3).All(c => { g.AtivarConjunto(c); return !g.EscudoErguido; }), "depois de um golpe, nenhum dos três cobre a abertura");
        g.PassaTempo(3);
        g.Folego = 0;
        g.AtaqueDoMonstro(g.MonstrosAtuais[0], new Chegada(0, true));
        double ruptura = g.Ruptura;
        Verificar(ruptura > 0 && Enumerable.Range(1, 3).All(c => { g.AtivarConjunto(c); return g.Ruptura == ruptura && !g.EscudoErguido; }), "rompida num, está rompida nos três");
    }

    static void VestimentasArcanas()
    {
        Cabecalho("As vestimentas arcanas");
        int[] ids = { Mundo.ITEM_ID_VESTE_DE_APRENDIZ, Mundo.ITEM_ID_MANTO_DO_PEREGRINO, Mundo.ITEM_ID_VESTE_DO_VIDREIRO, Mundo.ITEM_ID_MANTO_DAS_CANDEIAS };
        var vestes = ids.Select(id => (Armadura)Mundo.ItemPorID(id)).ToList();
        Verificar(vestes.All(v => v.Slot == Slot.Torso && v.Mana + v.Feitico + v.Retorno + v.Resguardo > 0 && v.Descricao != null), "quatro, de corpo, e cada uma com algo de arcano");
        int[] Virtudes(Armadura a) => new[] { a.Protecao, a.Ritmo, a.Critico, a.Vida, a.Mana, a.Feitico, a.Retorno, a.Resguardo, -a.NivelExigido, -a.InteligenciaExigida };
        Verificar(vestes.Skip(1).All(a => vestes.Skip(1).All(b => a == b || Virtudes(a).Zip(Virtudes(b)).Any(v => v.First > v.Second))), "depois da de aprendiz, nenhuma é melhor que outra em tudo");
        var antigas = Mundo.Itens.OfType<Armadura>().Where(a => a.Slot == Slot.Torso && !ids.Contains(a.ID)).ToList();
        Verificar(antigas.All(a => vestes.All(v => Virtudes(a).Take(4).Append(-a.NivelExigido).Zip(Virtudes(v).Take(4).Append(-v.NivelExigido)).Any(n => n.First > n.Second)) || a.Preco > 0 && a.Preco < vestes.Where(v => v.Protecao > a.Protecao).Min(v => v.Preco == 0 ? int.MaxValue : v.Preco)),
            "e nenhuma torna inútil uma armadura que já havia: ou perde em algo, ou custa mais");
        Verificar(antigas.Max(a => a.Protecao) > vestes.Max(v => v.Protecao) + 2 && vestes.All(v => v.Feitico <= 25 && v.Retorno <= 50 && v.Mana <= 10), "o ferro continua a proteger bem mais, e o que elas dão é contido");

        // O que cada número faz
        var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.MONSTRO_ID_RATO);
        var j = p.Jogador;
        var orbe = H(Mundo.HABILIDADE_ID_ORBE_ARCANO);
        int cheia = j.ManaMaxima;
        double devolve = Devolve(p);
        var nu = j.Com(orbe, j.Arma);
        var pocao = (PocaoMana)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
        var cura = (PocaoCura)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
        var (bebe, curado) = (j.ManaCom(pocao), j.CuraCom(cura));
        p.Mana = 20;
        foreach (var v in vestes)
        {
            p.Equipar(Da(p, v.ID), Torso);
            var com = j.Com(orbe, j.Arma);
            Verificar(j.ManaMaxima == cheia + v.Mana && p.Mana == 20 && com.Percentual == orbe.Dano * (100 + v.Feitico) / 100 && Quase(Devolve(p), devolve * (100 + v.Retorno) / 100),
                $"{v.Nome}: mana máxima {v.Mana:+0;-0;0}, sem a encher; feitiços {v.Feitico:+0;-0;0}%; retorno {v.Retorno:+0;-0;0}%");
            Verificar(j.ManaCom(pocao) == bebe && j.CuraCom(cura) == curado && orbe.Mana == 10 && j.DanoCom(j.Arma) == (nu.Percentual == 0 ? default : NuDano(j)), "as poções, o custo e o dardo continuam os mesmos");
        }
        static double Devolve(Partida q)
        {
            double antes = q.Mana;
            q.Mana = 0;
            q.AcertoDaFlecha(q.SoltarFlecha(), q.MonstrosAtuais[0]);
            double ganhou = q.Mana;
            q.PassaTempo(Partida.TempoDeCombate + 1);
            q.Mana = antes;
            return ganhou;
        }
        static (int, int) NuDano(Jogador j)
        {
            var outro = new Jogador(1, 50, 0, j.PontosExperiencia) { Forca = j.Forca, Agilidade = j.Agilidade, Vigor = j.Vigor, Inteligencia = j.Inteligencia };
            return outro.DanoCom(j.Arma);
        }

        // Tirar a veste leva a mana dela; pô-la de volta não a devolve
        p.Equipar(Da(p, Mundo.ITEM_ID_VESTE_DO_VIDREIRO), Torso);
        p.Mana = j.ManaMaxima;
        for (int i = 0; i < 5; i++)
        {
            p.Guardar(Da(p, Mundo.ITEM_ID_VESTE_DO_VIDREIRO));
            p.Equipar(Da(p, Mundo.ITEM_ID_VESTE_DO_VIDREIRO), Torso);
        }
        Verificar(p.Mana == cheia && j.ManaMaxima == cheia + 10, "vestir e despir não enche a mana");

        // Soma-se ao cajado, e só com um na mão
        p.Equipar(Da(p, Mundo.ITEM_ID_CANA_DO_VIDREIRO), Mao(2));
        p.AtivarConjunto(2);
        Verificar(j.FeiticoCom(j.Arma) == 65 && j.Com(orbe, j.Arma).Percentual == orbe.Dano * 165 / 100, "com a Cana, os dois bônus se somam, e não se multiplicam");
        Verificar(j.FeiticoCom((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_ESPADA_ENFERRUJADA)) == 0 && j.EstatisticasDo(1).Feitico == 0, "com uma espada, não vale nada");
        var (sem, comEla) = j.Compara((Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_MANTO_DAS_CANDEIAS), Torso);
        Verificar(sem.Feitico == 65 && comEla.Feitico == 45 && comEla.Retorno == 35 && comEla.Resguardo == 5 && comEla.Mana == cheia && comEla.Protecao == 4, "e a comparação mostra tudo isso");

        // Quem não usa magia também as veste, e quem usa veste ferro
        Verificar(p.Equipar(Da(p, Mundo.ITEM_ID_COTA_REMENDADA), Torso).Single().Contains("vestiu"), "um mago veste a Cota");
        var g = ComTudo();
        Verificar(g.Equipar(Da(g, Mundo.ITEM_ID_MANTO_DO_PEREGRINO), Torso).Single().Contains("vestiu") && g.Jogador.Protecao == 3, "um guerreiro veste o Manto");
        Verificar(g.Equipar(Da(g, Mundo.ITEM_ID_VESTE_DO_VIDREIRO), Torso).Single().Contains("exige") && g.Equipar(Da(g, Mundo.ITEM_ID_MANTO_DAS_CANDEIAS), Torso).Single().Contains("exige"), "as avançadas pedem Inteligência, como as outras pedem o seu");

        // O resguardo: só contra som e luz, atravesse ou não a armadura, e um terço passa sempre
        g.Jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        g.Jogador.Inteligencia = 12;
        g.Equipar(Da(g, Mundo.ITEM_ID_MANTO_DAS_CANDEIAS), Torso);
        var d = g.Jogador;
        Verificar(d.DanoRecebido(20) == 16 && d.DanoRecebido(20, true) == 20 && d.DanoRecebido(20, true, Natureza.Magico) == 15 && d.DanoRecebido(20, false, Natureza.Magico) == 11 && d.DanoRecebido(6, true, Natureza.Magico) == 2,
            "ferro: a proteção; cuspe: nada; som que atravessa a armadura: o resguardo; luz que não atravessa: os dois");
        int Sofre(Partida q, int monstro)
        {
            NoCampo(q, monstro);
            int soma = 0;
            for (int i = 0; i < 40; i++)
            {
                q.Jogador.VidaAtual = q.Jogador.VidaMaximaEfetiva;
                q.AtaqueDoMonstro(q.MonstrosAtuais[0]);
                soma += q.Jogador.VidaMaximaEfetiva - q.Jogador.VidaAtual;
            }
            return soma;
        }
        GeradorNumeroAleatorio.Semear(7);
        int eco = Sofre(g, Mundo.MONSTRO_ID_ECO), sapo = Sofre(g, Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        g.PassaTempo(100);
        g.Guardar(Da(g, Mundo.ITEM_ID_MANTO_DAS_CANDEIAS));
        GeradorNumeroAleatorio.Semear(7);
        Verificar(eco < Sofre(g, Mundo.MONSTRO_ID_ECO) && sapo == Sofre(g, Mundo.MONSTRO_ID_SAPO_CUSPIDOR), "um Eco fere menos quem a veste; um sapo, o mesmo");

        // De onde vêm
        Verificar(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS).Lojas.Any(l => l.Itens.Contains(vestes[0])) && Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA).Lojas.Any(l => l.Itens.Contains(vestes[1])), "a de aprendiz está na Cabana; o Manto do peregrino, no Pouso");
        var c = NovaPartida();
        IrParaCabana(c);
        c.Jogador.Ouro = 30;
        c.Comprar(vestes[0]);
        Verificar(c.Jogador.Tem(vestes[0]) && c.Jogador.Ouro == 0 && c.Vestir(vestes[0]).Single().Contains("vestiu") && c.Jogador.Protecao == 1 && c.Jogador.ManaMaxima == 36, "trinta moedas, sem nível nem atributo, e já se veste");
        var veste = Achado(Mundo.ACHADO_ID_VESTE_DO_VIDREIRO);
        c.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_RIBEIRA));
        c.Examinar(veste);
        Verificar(!c.Jogador.Tem(vestes[2]) && !c.Jogador.Fez(veste.ID), "a do vidreiro, só com o pátio das oficinas livre");
        c.MonstrosAtuais.RemoveAll(m => m.Encontro == "oficinas");
        c.Examinar(veste);
        c.Examinar(veste);
        Verificar(c.Jogador.Inventario.Count(ii => ii.Detalhes == vestes[2]) == 1 && c.Vestir(vestes[2]).Single().Contains("exige"), "vencido o encontro, uma vez só; e espera pelo nível");
        var receita = Mundo.ReceitaPorID(Mundo.RECEITA_ID_MANTO_DAS_CANDEIAS);
        Verificar(receita.Resultado == vestes[3] && receita.Oficina == Mundo.Bancada && receita.Ingredientes.Count == 3, "a das candeias, só com Mirela");
        bool Larga(int local, int item) => Mundo.LocalPorID(local).MonstrosVivosAqui.Any(m => Mundo.MonstroPorID(m.ID).LootTable.Any(l => l.Detalhes.ID == item));
        Verificar(receita.Ingredientes.Select(i => i.Detalhes.ID).Order().SequenceEqual(new[] { Mundo.ITEM_ID_SEDA_DE_ARANHA, Mundo.ITEM_ID_PO_DE_ASA, Mundo.ITEM_ID_PAVIO }.Order())
            && Larga(Mundo.LOCAL_ID_LADEIRA, Mundo.ITEM_ID_PO_DE_ASA) && Larga(Mundo.LOCAL_ID_RUA_DAS_CANDEIAS, Mundo.ITEM_ID_PAVIO) && !Larga(Mundo.LOCAL_ID_LADEIRA, Mundo.ITEM_ID_PAVIO), "com seda do Prólogo, pó da Ladeira e pavio da Cidade");
    }

    static void VagasEEscolhas()
    {
        Cabecalho("A vaga que ele esvaziou fica vazia");
        var mana = Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
        var cura = Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA);
        Partida NaCabana()
        {
            var q = NovaPartida();
            q.Jogador.Ouro = 500;
            IrParaCabana(q);
            return q;
        }
        string Vagas(Partida q) => $"{q.EscolhaDaVaga(0)},{q.EscolhaDaVaga(1)}";
        int auto = Jogador.MelhorCura;

        var p = NaCabana();
        Verificar(p.VagaIntocada(1) && !p.VagaIntocada(0) && Vagas(p) == $"{auto},0", "a segunda nasce livre, e a primeira, automática");
        p.Comprar(mana);
        Verificar(Vagas(p) == $"{auto},{mana.ID}" && !p.VagaIntocada(1), "a primeira poção de mana ocupa a que nunca se mexeu");
        p.DefinirConsumivel(1, 0);
        for (int i = 0; i < 3; i++)
            p.Comprar(mana);
        Verificar(Vagas(p) == $"{auto},0" && !p.VagaIntocada(1), "esvaziada, comprar mais não a preenche");
        p.Jogador.Inventario.First(ii => ii.Detalhes == mana).Quantidade = 0;
        p.Comprar(mana);
        Verificar(Vagas(p) == $"{auto},0", "nem ganhar outra depois de acabarem todas: era o defeito da 22-B.1");

        p = NaCabana();
        Verificar(p.DefinirConsumivel(1, 0) && !p.VagaIntocada(1), "esvaziar a que já está vazia também é uma escolha");
        p.Comprar(mana);
        Verificar(Vagas(p) == $"{auto},0", "e vale desde a primeira poção");

        p = NaCabana();
        p.DefinirConsumivel(0, 0);
        p.Comprar(cura);
        p.Comprar(mana);
        Verificar(Vagas(p) == $"0,{mana.ID}", "a primeira, esvaziada, fica vazia; a segunda, em que não se mexeu, recebe a de mana");
        p = NaCabana();
        p.DefinirConsumivel(1, auto); // a automática passa à segunda, e a primeira fica com o que lá havia
        p.Comprar(mana);
        Verificar(Vagas(p) == $"0,{auto}" && !p.VagaIntocada(0), "quem passou a cura para a outra tecla deixou a primeira vazia, e ela fica assim");

        // Específica: acaba, espera e volta a servir
        p = NaCabana();
        p.Comprar(cura);
        p.DefinirConsumivel(0, cura.ID);
        p.Jogador.Inventario.First(ii => ii.Detalhes == cura).Quantidade = 0;
        p.Comprar(mana);
        Verificar(p.EscolhaDaVaga(0) == cura.ID && p.ConsumivelDaVaga(0) == cura && p.EscolhaDaVaga(1) == mana.ID, "acabada a poção, a vaga continua dela");
        p.Comprar(cura);
        p.Jogador.VidaAtual = 1;
        p.UsarConsumivel(p.ConsumivelDaVaga(0));
        Verificar(p.Jogador.VidaAtual > 1 && p.Quantidade(cura) == 0, "e com outra na mochila a tecla serve de novo");
        Verificar(!p.DefinirConsumivel(0, -2) && !p.DefinirConsumivel(1, -3), "números que não são escolha nenhuma não entram");

        // No save, as quatro situações voltam como estavam; e cada aventura tem as suas
        string caminho = Path.GetTempFileName();
        try
        {
            var livre = NaCabana();
            var vazia = NaCabana();
            vazia.DefinirConsumivel(1, 0);
            var dita = NaCabana();
            dita.Comprar(cura);
            dita.DefinirConsumivel(1, cura.ID);
            foreach (var (q, espera) in new[] { (livre, mana.ID), (vazia, 0), (dita, cura.ID) })
            {
                q.Salvar(caminho);
                var r = NaCabana();
                r.DefinirConsumivel(0, 0); // o que esta aventura tinha não pode ficar
                Verificar(r.Carregar(caminho) && Vagas(r) == Vagas(q) && r.VagaIntocada(1) == q.VagaIntocada(1) && r.EscolhaDaVaga(0) == auto, "a situação das vagas volta com o save");
                r.Comprar(mana);
                Verificar(r.EscolhaDaVaga(1) == espera, "e continua a valer depois dele");
            }
        }
        finally { File.Delete(caminho); }
    }

    // O que a v0.11 em testes gravava: arco ou cajado no terceiro conjunto, e 0 para qualquer vaga vazia
    static void SaveDaVersao11()
    {
        Cabecalho("Da versão 11: os conjuntos e as vagas");
        string pasta = Directory.CreateTempSubdirectory().FullName, caminho = Path.Combine(pasta, "a.json");
        void Como11(Action<JsonObject> muda = null)
        {
            var json = JsonNode.Parse(File.ReadAllText(caminho)).AsObject();
            json["Versao"] = 11;
            var vagas = json["Consumiveis"].AsArray();
            for (int i = 0; i < vagas.Count; i++)
                if ((int)vagas[i] < -1)
                    vagas[i] = 0;
            muda?.Invoke(json);
            File.WriteAllText(caminho, json.ToJsonString());
        }
        try
        {
            foreach (int deLonge in new[] { Mundo.ITEM_ID_CAJADO_DE_APRENDIZ, Mundo.ITEM_ID_ARCO_DE_CACA })
                for (int ativo = 1; ativo <= 3; ativo++)
                {
                    var p = Mago(Mundo.ITEM_ID_CAJADO_DE_APRENDIZ);
                    p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POUSO_DA_LEGUA));
                    p.Jogador.Visitados.Remove(-5);
                    p.Equipar(Da(p, Mundo.ITEM_ID_ESPADA_ENFERRUJADA), Mao(1));
                    p.Equipar(Da(p, Mundo.ITEM_ID_BROQUEL), Outra(1));
                    p.Equipar(Da(p, Mundo.ITEM_ID_MARTELO_DAS_HORAS), Mao(2));
                    p.Equipar(Da(p, deLonge), Mao(3));
                    p.AtivarConjunto(ativo);
                    p.DefinirAtalho(TipoDeArma.Cajado, 0, H(Mundo.HABILIDADE_ID_PULSO_ARCANO));
                    p.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
                    p.DefinirConsumivel(1, Mundo.ITEM_ID_POCAO_FORTE);
                    p.AtivarConjunto(3);
                    if (deLonge == Mundo.ITEM_ID_CAJADO_DE_APRENDIZ)
                        p.Encerrar(p.Usar(H(Mundo.HABILIDADE_ID_ORBE_ARCANO)));
                    p.AtivarConjunto(ativo);
                    (p.Mana, p.Folego, p.Jogador.VidaAtual) = (13, 1.5, 31);
                    Verificar(p.Salvar(caminho), "salva");
                    Como11();
                    string original = File.ReadAllText(caminho);
                    var q = NovaPartida();
                    Verificar(q.Carregar(caminho) && Salvamento.ParaTexto(q) == Salvamento.ParaTexto(p) && q.Mana == 13 && q.Folego == 1.5 && q.Jogador.VidaAtual == 31 && q.Jogador.ConjuntoAtivo == ativo
                        && q.Jogador.Em(Mao(3)).Detalhes.ID == deLonge && q.Jogador.Em(Outra(1)).Detalhes.ID == Mundo.ITEM_ID_BROQUEL && Math.Abs(q.Recarga(H(Mundo.HABILIDADE_ID_ORBE_ARCANO)) - p.Recarga(H(Mundo.HABILIDADE_ID_ORBE_ARCANO))) < 0.01,
                        $"{Mundo.ItemPorID(deLonge).Nome} no terceiro, conjunto {ativo} em uso: tudo no lugar, com vida, mana, fôlego e recargas");
                    q.Salvar(caminho);
                    Verificar(File.ReadAllText(caminho + ".v11") == original, "e o original fica guardado ao salvar");
                    File.Delete(caminho + ".v11");
                }

            // As vagas: 0 queria dizer duas coisas
            var mana = Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA);
            Partida Volta(Action<Partida> prepara, Action<JsonObject> muda = null)
            {
                var p = NovaPartida();
                IrParaCabana(p);
                p.Jogador.Ouro = 200;
                prepara(p);
                p.Salvar(caminho);
                Como11(muda);
                var q = NovaPartida();
                Verificar(q.Carregar(caminho), "abre");
                q.Jogador.Ouro = 200;
                q.Comprar(mana);
                File.Delete(caminho);
                return q;
            }
            Verificar(Volta(p => { }).EscolhaDaVaga(1) == mana.ID, "quem nunca teve poção de mana ainda a encontra na vaga livre");
            Verificar(Volta(p => { p.Comprar(mana); p.DefinirConsumivel(1, 0); }).EscolhaDaVaga(1) == 0, "quem já teve e tem a vaga vazia, esvaziou-a: fica vazia");
            Verificar(Volta(p => { p.Comprar(mana); p.DefinirConsumivel(1, 0); p.Jogador.Inventario.First(ii => ii.Detalhes == mana).Quantidade = 0; }).EscolhaDaVaga(1) == 0, "mesmo que tenham acabado");
            var primeira = Volta(p => p.DefinirConsumivel(0, 0));
            Verificar(primeira.EscolhaDaVaga(0) == 0 && primeira.EscolhaDaVaga(1) == mana.ID, "a primeira vazia só pode ter sido ele");
            Verificar(Volta(p => { }, json => json["Consumiveis"] = new JsonArray(-1)) is var curta && curta.EscolhaDaVaga(0) == Jogador.MelhorCura, "uma lista curta não estraga nada");
            Verificar(Volta(p => { }, json => json.Remove("Consumiveis")).EscolhaDaVaga(1) == mana.ID, "sem lista nenhuma, como numa aventura nova");
        }
        finally { Directory.Delete(pasta, true); }
    }
}
