using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  O que muda no personagem com uma peça: antes e depois, número a número, segundo o
    Motor (Jogador.Compara). Verde ganha, vermelho perde, e a diferença vai escrita. Não
    há veredito: a arma que bate mais num inimigo pode bater menos num grupo.
    Uma propriedade nova é uma linha em Linhas. */
public static class Comparacao
{
    // Valor: o que se compara (mais é sempre melhor). Texto: como se lê
    private record Propriedade(string Nome, Func<Estatisticas, double> Valor, Func<Estatisticas, string> Texto, string Formato = "0.0")
    {
        public bool DoEscudo { get; init; } // só aparece quando há um
        public bool DoArco { get; init; }   // idem: um arco, ou um cajado
        public bool DaMagia { get; init; }  // só com um cajado, ou se muda
        public bool SoDoCajado { get; init; } // idem, e contra outra arma não se compara
        public bool SeHouver { get; init; } // só aparece quando não é zero
        public bool MenosEMelhor { get; init; }
    }

    private static readonly Propriedade[] Linhas =
    {
        new("Dano", e => (e.DanoMinimo + e.DanoMaximo) / 2.0, e => $"{e.DanoMinimo} a {e.DanoMaximo}"),
        new("Golpes por segundo", e => e.GolpesPorSegundo, e => $"{e.GolpesPorSegundo:0.00}", "0.00"),
        new("Crítico", e => e.Critico, e => $"{e.Critico}%", "0"),
        new("Alcance", e => Math.Round(e.Alcance * 100), e => $"{e.Alcance * 100:0}%", "0"),
        new("Inimigos por golpe", e => e.Alvos, e => $"{e.Alvos}", "0"),
        new("Dano por segundo", e => e.DanoPorSegundo, e => $"{e.DanoPorSegundo:0.0}"),
        new("   em grupo", e => e.DanoPorSegundoEmGrupo, e => $"{e.DanoPorSegundoEmGrupo:0.0}"),
        new("Proteção", e => e.Protecao, e => $"{e.Protecao}", "0"),
        new("Contra som e luz", e => e.Resguardo, e => $"{e.Resguardo:+0;-0;0}", "0") { SeHouver = true },
        new("Mana máxima", e => e.Mana, e => $"{e.Mana}", "0") { DaMagia = true },
        new("Dano dos feitiços", e => e.Feitico, e => $"{e.Feitico:+0;-0;0}%", "0") { DaMagia = true, SoDoCajado = true },
        new("Mana de cada acerto", e => e.Retorno, e => $"{e.Retorno:+0;-0;0}%", "0") { SeHouver = true, DaMagia = true, SoDoCajado = true },
        new("Vida máxima", e => e.Vida, e => $"{e.Vida}", "0"),
        new("Cura das poções", e => e.Cura, e => $"{e.Cura:+0;-0;0}%", "0"),
        new("Bloqueio físico", e => e.Escudo?.Fisico ?? 0, e => $"{e.Escudo?.Fisico ?? 0}%", "0") { DoEscudo = true },
        new("Bloqueio de som e luz", e => e.Escudo?.Magico ?? 0, e => $"{e.Escudo?.Magico ?? 0}%", "0") { DoEscudo = true },
        new("Dano seguro por fôlego", e => e.Escudo?.Sustento ?? 0, e => $"{e.Escudo?.Sustento ?? 0}", "0") { DoEscudo = true },
        new("Preparo do tiro", e => e.Puxada, e => e.ADistancia == null ? "-" : $"{e.Puxada:0.00} s", "0.00") { DoArco = true, MenosEMelhor = true },
        new("Passo ao mirar", e => (e.ADistancia?.Passo ?? 0) * 100, e => e.ADistancia == null ? "-" : $"{e.ADistancia.Passo * 100:0}%", "0") { DoArco = true },
        new("Velocidade do tiro", e => e.ADistancia?.Velocidade ?? 0, e => e.ADistancia == null ? "-" : $"{e.ADistancia.Velocidade:0.0}") { DoArco = true },
    };

    // A diferença como se lê ("" = nenhuma que apareça)
    private static string Diferenca(Propriedade p, Estatisticas antes, Estatisticas depois)
    {
        // Com arco dos dois lados, ou nenhum: contra uma espada, a puxada não se compara
        if (p.DoArco && (antes.ADistancia == null || depois.ADistancia == null))
            return "";
        if (p.SoDoCajado && (antes.ADistancia is not Cajado || depois.ADistancia is not Cajado))
            return "";
        double valor = p.Valor(depois) - p.Valor(antes);
        string texto = Math.Abs(valor).ToString(p.Formato);
        return texto.All(c => !char.IsDigit(c) || c == '0') ? "" : (valor > 0 ? "+" : "-") + texto;
    }

    // A tabela; sem depois, só como está
    public static GridContainer Tabela(Estatisticas antes, Estatisticas depois = null)
    {
        var tabela = new GridContainer { Columns = depois == null ? 2 : 5 };
        tabela.AddThemeConstantOverride("h_separation", 8);
        tabela.AddThemeConstantOverride("v_separation", 2);
        foreach (var p in Linhas.Where(p => !p.DoEscudo || antes.Escudo != null || depois?.Escudo != null).Where(p => !p.DoArco || (depois ?? antes).ADistancia != null)
            .Where(p => !p.DaMagia || (depois ?? antes).ADistancia is Cajado || depois != null && !p.SoDoCajado && p.Valor(antes) != p.Valor(depois))
            .Where(p => !p.SeHouver || p.Valor(antes) != 0 || depois != null && p.Valor(depois) != 0))
        {
            string diferenca = depois == null ? "" : Diferenca(p, antes, depois);
            var cor = diferenca == "" ? Estilo.TextoSuave : diferenca[0] == '+' != p.MenosEMelhor ? Estilo.Cura : Estilo.Dano;
            void Celula(string texto, Color c, bool direita = true, bool estica = false)
            {
                var rotulo = Estilo.Rotulo(texto, c);
                rotulo.HorizontalAlignment = direita ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                if (estica)
                    rotulo.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                tabela.AddChild(rotulo);
            }
            Celula(p.Nome, Estilo.TextoSuave, false, true);
            Celula(p.Texto(antes), Estilo.Pergaminho);
            if (depois == null)
                continue;
            Celula(">", Estilo.TextoSuave);
            Celula(p.Texto(depois), diferenca == "" ? Estilo.Pergaminho : cor);
            Celula(diferenca, cor);
        }
        return tabela;
    }

    // Só o que muda, numa linha (a loja)
    public static string Resumo(Estatisticas antes, Estatisticas depois)
    {
        var mudancas = Linhas.Select(p => (p.Nome, Texto: Diferenca(p, antes, depois))).Where(m => m.Texto != "").Select(m => $"{m.Nome.Trim().ToLower()} {m.Texto}").ToList();
        return mudancas.Count == 0 ? "Não muda nada em você." : "Em você: " + string.Join(", ", mudancas) + ".";
    }
}
