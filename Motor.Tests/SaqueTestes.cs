using System;
using System.IO;
using System.Linq;
using Motor;

// O saque da Aranha gigante, de onde vem a seda das receitas
static partial class Program
{
    static void SaqueDaAranha()
    {
        Cabecalho("O saque da Aranha");
        var saque = Mundo.MonstroPorID(Mundo.MONSTRO_ID_ARANHA_GIGANTE).LootTable;
        Verificar(saque.Count == 2 && saque.Single(l => l.Detalhes.ID == Mundo.ITEM_ID_PRESA_DE_ARANHA).PorcentagemDrop == 100
            && saque.Single(l => l.Detalhes.ID == Mundo.ITEM_ID_SEDA_DE_ARANHA) is { PorcentagemDrop: 60, EItemComum: false }, "a presa cai sempre; a seda, em 60% das vezes");

        // Indo e voltando à Floresta, como se joga, com três armas diferentes
        const int Vezes = 400;
        GeradorNumeroAleatorio.Semear(22);
        try
        {
            foreach (int arma in new[] { Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_ARCO_DE_CACA })
            {
                var p = NovaPartida();
                var j = p.Jogador;
                Arma(p, arma);
                j.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
                Vai(p, AteFloresta);
                int comSeda = 0, depoisDaPrimeira = 0, avisos = 0;
                bool sempre = true, umaPorVez = true;
                for (int i = 0; i < Vezes; i++)
                {
                    sempre &= p.MonstrosAtuais.Count == 1 && p.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_ARANHA_GIGANTE && j.DerrotouAranha == i > 0;
                    int sedas = Tem(p, Mundo.ITEM_ID_SEDA_DE_ARANHA);
                    p.MonstrosAtuais[0].VidaAtual = 1;
                    var alvo = p.MonstrosAtuais[0];
                    var msgs = p.ArmaSelecionada is Arco ? p.AcertoDaFlecha(p.SoltarFlecha(), alvo) : p.AtaqueDoJogador(p.ArmaSelecionada, alvo);
                    int ganhou = Tem(p, Mundo.ITEM_ID_SEDA_DE_ARANHA) - sedas;
                    umaPorVez &= ganhou is 0 or 1 && Tem(p, Mundo.ITEM_ID_PRESA_DE_ARANHA) == i + 1;
                    comSeda += ganhou;
                    depoisDaPrimeira += sedas > 0 ? ganhou : 0;
                    avisos += msgs.Count(m => m.StartsWith("Seu saque: 1 Seda de aranha"));
                    Vai(p, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
                }
                string nome = Mundo.ItemPorID(arma).Nome;
                Verificar(sempre && j.DerrotouAranha, $"{nome}: ela volta a cada visita, também depois da primeira vitória");
                Verificar(umaPorVez && avisos == comSeda, $"{nome}: a presa vem sempre, e cada seda anunciada chega à mochila");
                Verificar(comSeda is > Vezes * 50 / 100 and < Vezes * 70 / 100 && depoisDaPrimeira == comSeda - 1, $"{nome}: {comSeda} sedas em {Vezes}, e continuam a cair a quem já tem uma");
            }
        }
        finally
        {
            GeradorNumeroAleatorio.Semear(null);
        }

        // Do saque ao arco, passando por um save entre uma seda e outra
        var c = NovaPartida();
        Arma(c, Mundo.ITEM_ID_PORRETE);
        c.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        Vai(c, AteFloresta);
        string caminho = Path.Combine(Path.GetTempPath(), "aventura_saque_" + Guid.NewGuid().ToString("N") + ".json");
        bool guardou = true;
        for (int i = 0; i < 200 && Tem(c, Mundo.ITEM_ID_SEDA_DE_ARANHA) < 2; i++)
        {
            c.MonstrosAtuais[0].VidaAtual = 1;
            c.AtaqueDoJogador(c.ArmaSelecionada, c.MonstrosAtuais[0]);
            int tinha = Tem(c, Mundo.ITEM_ID_SEDA_DE_ARANHA);
            c.Salvar(caminho);
            c = NovaPartida();
            guardou &= c.Carregar(caminho) && Tem(c, Mundo.ITEM_ID_SEDA_DE_ARANHA) == tinha && c.Jogador.DerrotouAranha;
            Vai(c, Mundo.LOCAL_ID_PONTE, Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
        }
        File.Delete(caminho);
        Verificar(guardou && Tem(c, Mundo.ITEM_ID_SEDA_DE_ARANHA) == 2, "salvar e carregar depois de cada luta não perde seda, e as duas se juntam");
        var receita = Mundo.Receitas.Single(r => r.ID == Mundo.RECEITA_ID_ARCO_DE_SEDA);
        Verificar(receita.Ingredientes.Single(i => i.Detalhes.ID == Mundo.ITEM_ID_SEDA_DE_ARANHA).Quantidade == 2, "a receita continua a pedir duas");
        var oficina = NoPatio();
        foreach (var i in receita.Ingredientes)
            Da(oficina, i.Detalhes.ID, i.Detalhes.ID == Mundo.ITEM_ID_SEDA_DE_ARANHA ? Tem(c, i.Detalhes.ID) : i.Quantidade);
        oficina.Fabricar(receita);
        Verificar(Tem(oficina, Mundo.ITEM_ID_ARCO_DE_SEDA) == 1 && Tem(oficina, Mundo.ITEM_ID_SEDA_DE_ARANHA) == 0, "e com elas Brites faz o arco");
    }
}
