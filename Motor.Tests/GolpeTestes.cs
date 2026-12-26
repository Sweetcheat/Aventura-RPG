using System;
using System.Collections.Generic;
using System.Linq;
using Motor;

// Fase 22-B.0: o que o Motor conta à tela sobre cada golpe (Partida.Golpes)
static partial class Program
{
    static void GolpesContados()
    {
        Cabecalho("O que cada golpe fez, dito pelo Motor");
        GeradorNumeroAleatorio.Semear(11);
        var p = Habil(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 5).ToArray());
        p.Jogador.VidaAtual = 100000;
        foreach (var m in p.MonstrosAtuais)
            m.VidaAtual = m.VidaMaxima = 1000000;
        Verificar(p.Golpes.Count == 0, "antes do primeiro golpe, nada");

        // Todos os caminhos: a conta bate com a vida perdida e com o texto, crítico a crítico
        int criticos = 0, normais = 0;
        bool Confere(Func<List<string>> acao)
        {
            var antes = p.MonstrosAtuais.ToDictionary(m => m, m => m.VidaAtual);
            var ditos = acao().Where(m => m.StartsWith("Você acertou")).ToList();
            var golpes = p.Golpes;
            criticos += golpes.Count(g => g.Critico);
            normais += golpes.Count(g => !g.Critico);
            return golpes.Count == ditos.Count && golpes.Count == antes.Count(a => a.Key.VidaAtual != a.Value)
                && golpes.Zip(ditos).All(par => par.First.Dano == antes[par.First.Alvo] - par.First.Alvo.VidaAtual
                    && par.Second.Contains($" {par.First.Dano} ponto(s)") && par.Second.Contains("(CRÍTICO!)") == par.First.Critico);
        }
        foreach (var arma in Mundo.Itens.OfType<Arma>().Where(a => a is not ArmaADistancia))
        {
            p.PassaTempo(100);
            Arma(p, arma.ID);
            Verificar(Enumerable.Range(0, 40).All(_ => Confere(() => p.AtaqueDoJogador(arma, p.MonstrosAtuais.ToArray())) && p.Golpes.Count == Math.Min(5, arma.AlvosMaximos)), $"golpe comum: {arma.Nome}");
        }
        foreach (var h in Mundo.Habilidades.Where(h => h.Forma != Forma.Guarda && !h.DeFlechas))
        {
            bool certo = true;
            for (int i = 0; i < 20; i++)
            {
                p.PassaTempo(100); // em combate, não se troca de arma
                Arma(p, ArmaDe(h));
                p.Mana = p.Jogador.ManaMaxima;
                var uso = p.Usar(h);
                while (uso.Restam > 0)
                    certo &= Confere(() => p.Acertar(uso, Todos(p))) && p.Golpes.Count == (h.Dano > 0 ? Math.Min(5, uso.Execucao.Alvos) : 0);
                p.Encerrar(uso);
            }
            Verificar(certo, $"habilidade: {h.Nome}");
        }
        p.PassaTempo(100);
        Arma(p, Mundo.ITEM_ID_ARCO_CURTO);
        Verificar(Enumerable.Range(0, 60).All(_ => Confere(() => p.AcertoDaFlecha(p.SoltarFlecha(), p.MonstrosAtuais[1])) && p.Golpes.Count == 1), "flecha");
        Verificar(criticos > 50 && normais > 200, $"com críticos e normais na amostra ({criticos} e {normais})");

        // O troco do Revide é um golpe do jogador; o golpe sofrido, não
        var revide = H(Mundo.HABILIDADE_ID_REVIDE);
        p.PassaTempo(100);
        Arma(p, ArmaDe(revide));
        var guarda = p.Usar(revide);
        Verificar(Confere(() => p.AtaqueDoMonstro(p.MonstrosAtuais[2])) && p.Golpes.Single().Alvo == p.MonstrosAtuais[2], "o troco do Revide também conta");
        p.Encerrar(guarda);
        p.AtaqueDoMonstro(p.MonstrosAtuais[0]);
        Verificar(p.Golpes.Count == 0, "e o que o jogador sofre não fica com o golpe anterior");
        p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
        p.AtaqueDoJogador(p.ArmaSelecionada);
        Verificar(p.Golpes.Count == 0, "golpear o vazio também não");
        p.AtaqueDoJogador(p.ArmaSelecionada, p.MonstrosAtuais[0]);
        var solta = p.SoltarFlecha();
        p.AcertoDaFlecha(solta, p.MonstrosAtuais[0]);
        Verificar(p.Golpes.Count == 0, "nem uma flecha que não existe");

        // O que passa da vida que restava também é dano
        p.MonstrosAtuais[0].VidaAtual = 1;
        var fraco = p.MonstrosAtuais[0];
        p.AtaqueDoJogador(p.ArmaSelecionada, fraco);
        Verificar(p.Golpes.Single().Dano > 1 && !p.MonstrosAtuais.Contains(fraco) && p.Golpes.Single().Alvo == fraco, "o golpe que derruba conta inteiro, e diz em quem foi");
    }

    // O tamanho do dano não diz se foi crítico: só o Motor sabe
    static void CriticoFracoENormalForte()
    {
        Cabecalho("Crítico fraco e golpe normal forte");
        GeradorNumeroAleatorio.Semear(3);
        var p = Habil(Mundo.MONSTRO_ID_RATO);
        p.MonstrosAtuais[0].VidaAtual = 100000000;
        var larga = new Arma(0, "Larga", "Largas", 3, 60, 1, 1, 3, 2, 30);
        var (minimo, maximo) = p.Jogador.DanoCom(larga);
        var golpes = Enumerable.Range(0, 2000).Select(_ => { p.AtaqueDoJogador(larga, p.MonstrosAtuais[0]); return p.Golpes.Single(); }).ToList();
        int fraco = golpes.Where(g => g.Critico).Min(g => g.Dano), forte = golpes.Where(g => !g.Critico).Max(g => g.Dano);
        Verificar(fraco < forte && fraco <= maximo, $"um crítico de {fraco} e um normal de {forte}: cada um dito como é");
        Verificar(golpes.Where(g => g.Critico).All(g => g.Dano % 2 == 0 && g.Dano >= 2 * minimo) && golpes.Where(g => !g.Critico).All(g => g.Dano >= minimo && g.Dano <= maximo), "o crítico é o dobro do sorteado, como sempre");
        double chance = golpes.Count(g => g.Critico) / 20.0;
        Verificar(Math.Abs(chance - p.Jogador.CriticoCom(larga)) < 4, $"na chance de sempre ({chance:0.0}% de {p.Jogador.CriticoCom(larga)}%)");
        GeradorNumeroAleatorio.Semear(null);
    }
}
