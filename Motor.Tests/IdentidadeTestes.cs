using System;
using System.IO;
using System.Linq;
using Motor;

// Fase 19-A: o nome e a aparência do protagonista
static partial class Program
{
    static void NomesPossiveis()
    {
        Cabecalho("O nome: o que se aceita e como fica");
        foreach (var (texto, fica) in new[]
            {
                ("Lia", "Lia"), ("José Antônio", "José Antônio"), ("ÇÃÕÉÜñ", "ÇÃÕÉÜñ"), ("  Ana   Clara ", "Ana Clara"), ("D'Ávila", "D'Ávila"), ("D’Ávila", "D'Ávila"),
                ("Ana-Lú 2", "Ana-Lú 2"), ("Jose\u0301", "José"), ("Lia\t\nMar", "Lia Mar"), ("L<b>i</b>a", "Lbiba"), ("Lia\u0000☺\uD83D\uDE00", "Lia"),
                (new string('a', 500), new string('a', Identidade.TamanhoMaximo)), ("Maria Aparecida dos Santos", "Maria Aparecida"),
            })
            Verificar(Identidade.Problema(texto) == null && Identidade.Limpa(texto) == fica, $"\"{fica}\" ({texto.Length} caracteres escritos)");
        foreach (string texto in new[] { null, "", "   ", "\t\n", "☺", "\uFFFE", "\uD83D", "\u0301", "Жанна", "123", "- Lia", "'" })
            Verificar(Identidade.Problema(texto) != null, $"recusa \"{texto?.Trim() ?? "nada"}\"");

        var p = new Partida("  Lia  do Vau ", Aparencia.Feminina);
        Verificar(p.Jogador.Nome == "Lia do Vau" && p.Jogador.Aparencia == Aparencia.Feminina, "a aventura nasce com quem foi criado");
        Verificar(!p.Renomear("   ") && p.Jogador.Nome == "Lia do Vau" && p.Renomear("Íris") && p.Jogador.Nome == "Íris", "um nome inválido não apaga o que havia");
        Verificar(new Partida("", Aparencia.Feminina).Jogador.Nome == "Aventureira" && new Partida().Jogador.Nome == "Aventureiro", "sem nome, há um padrão");
    }

    static string Versao4(string save)
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(save).AsObject();
        ComoAVersao5(json);
        json["Versao"] = 4;
        foreach (string campo in DaVersao5)
            json.Remove(campo);
        return json.ToJsonString();
    }

    static void IdentidadeNoSave() => NumaPasta(raiz =>
    {
        Cabecalho("A identidade é de cada aventura, e os saves antigos continuam");
        var aventuras = new Aventuras(raiz);
        var ela = new Partida("Zoé D'Ávila", Aparencia.Feminina);
        var ele = new Partida("João", Aparencia.Masculina);
        foreach (var p in new[] { ela, ele })
            Vai(p, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA);
        Verificar(aventuras.Salvar(ela, 1) && aventuras.Salvar(ele, 2), "duas aventuras salvas");
        var (um, dois) = (Abre(aventuras, 1).Jogador, Abre(aventuras, 2).Jogador);
        Verificar(um.Nome == "Zoé D'Ávila" && um.Aparencia == Aparencia.Feminina && dois.Nome == "João" && dois.Aparencia == Aparencia.Masculina, "cada uma volta com quem é");
        string antes = Salvamento.ParaTexto(ela);
        ela.Renomear("Zoé");
        Verificar(Salvamento.ParaTexto(ela) != antes, "mudar o nome é progresso a salvar");
        Verificar(ela.Carregar(aventuras.Caminho(2)) && ela.Jogador.Nome == "João" && ela.Jogador.Aparencia == Aparencia.Masculina, "carregar outra não deixa nada da anterior");

        // Uma aventura cheia da versão 4 (v0.4.0-alpha)
        var v = DepoisDaAranha();
        v.Jogador.Ouro = 321;
        v.TempoDeJogo = 5000;
        v.DistribuirPonto(Atributo.Vigor);
        v.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        v.Vestir((Armadura)Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        Vai(v, Mundo.LOCAL_ID_ESTRADA_VELHA);
        Derrota(v, m => m.Encontro == "carcaça");
        Vai(v, Mundo.LOCAL_ID_POUSO_DA_LEGUA);
        v.DefinirRefugio();
        v.Dormir();
        v.Salvar(aventuras.Caminho(3));
        string v4 = Versao4(File.ReadAllText(aventuras.Caminho(3)));
        File.WriteAllText(aventuras.Caminho(3), v4);
        string vizinhas = aventuras.Conteudo(1) + aventuras.Conteudo(2);
        var espaco = aventuras.Examinar(3);
        Verificar(espaco.Abre && espaco.Estado.Nome == "Aventureiro" && espaco.Estado.Aparencia == Aparencia.Masculina, "da versão 4: o protagonista de sempre, com um nome padrão");
        Verificar(aventuras.Conteudo(3) == v4, "olhar para ela não a altera");
        var aberta = Abre(aventuras, 3);
        v.Jogador.Visitados.UnionWith(Enumerable.Range(1, 9)); // quem passou da Floresta conhece o povoado
        v.Jogador.Feitos.Add(Mundo.FEITO_ID_PODE_REPENSAR); // e, de antes da Inteligência, pode refazer os pontos
        Verificar(Salvamento.ParaTexto(aberta) == Salvamento.ParaTexto(v) && aberta.TempoDeJogo == 5000, "e todo o resto volta igual: itens, armadura, pontos, feitos, refúgio, descanso, regiões");
        aberta.Renomear("Tomás");
        Verificar(aventuras.Salvar(aberta, 3) && File.ReadAllText(aventuras.Caminho(3) + ".v4") == v4 && Abre(aventuras, 3).Jogador.Nome == "Tomás", "ganha um nome ao salvar, e o original da versão 4 fica guardado");
        Verificar(aventuras.Conteudo(1) + aventuras.Conteudo(2) == vizinhas, "sem tocar nas outras");
        Verificar(aventuras.Excluir(3) && !File.Exists(aventuras.Caminho(3) + ".v4"), "excluída, a cópia da versão 4 vai junto");

        // Arquivos mexidos à mão
        void Troca(string de, string para) => File.WriteAllText(aventuras.Caminho(2), aventuras.Conteudo(2).Replace(de, para));
        string bom = aventuras.Conteudo(2);
        string nome = bom.Split('\n').First(l => l.Contains("\"Nome\"")).Trim();
        foreach (var (para, fica) in new[] { ("\"Nome\": \"\",", "Aventureiro"), ("\"Nome\": null,", "Aventureiro"), ("\"Nome\": \"\\u263a\\n\",", "Aventureiro"), ($"\"Nome\": \"{new string('W', 9000)}\",", new string('W', 16)) })
        {
            Troca(nome, para);
            Verificar(Abre(aventuras, 2)?.Jogador.Nome == fica, $"um nome impossível no arquivo não tira a aventura ({fica})");
            File.WriteAllText(aventuras.Caminho(2), bom);
        }
        Troca("\"Aparencia\": 0", "\"Aparencia\": 77");
        Verificar(Abre(aventuras, 2)?.Jogador.Aparencia == Aparencia.Masculina, "nem uma aparência desconhecida");
    });

    static void MesmasRegras()
    {
        Cabecalho("Quem o jogador escolheu não muda regra nenhuma");
        string Joga(Aparencia aparencia)
        {
            GeradorNumeroAleatorio.Semear(7);
            var p = new Partida("Alguém", aparencia);
            var relato = new System.Text.StringBuilder();
            Vai(p, Mundo.LOCAL_ID_CASA, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
            for (int i = 0; i < 60; i++)
            {
                if (p.MonstrosAtuais.Count == 0)
                    Vai(p, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
                relato.AppendLine(string.Concat(p.Atacar(p.ArmaSelecionada)));
                if (p.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA)
                    Vai(p, Mundo.LOCAL_ID_PRACA, Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
            }
            foreach (var arma in Mundo.Itens.OfType<Arma>())
                relato.AppendLine($"{p.Jogador.DanoCom(arma)} {p.Jogador.IntervaloCom(arma)} {p.Jogador.CriticoCom(arma)}");
            p.Jogador.Aparencia = Aparencia.Masculina; // a única diferença permitida no save
            return relato + Salvamento.ParaTexto(p);
        }
        Verificar(Joga(Aparencia.Masculina) == Joga(Aparencia.Feminina), "a mesma semente dá a mesma aventura: golpes, danos, loot, experiência e save");
    }
}
