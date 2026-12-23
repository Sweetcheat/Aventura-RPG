using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* O mapa da região: um esquema, como quem o risca num papel. Mostra só o que o jogador
   sabe: os lugares onde esteve, os caminhos que saem deles (o que há do outro lado, sem
   ter ido, é "?"), onde está, o refúgio, os atalhos abertos e para onde vai cada
   aventura. Tudo é relido do Motor; daqui, só as posições no papel.
   Aberto com a tecla N (ação abrir_mapa). */
public partial class PainelMapa : PainelJanela
{
    private Folha _folha;

    // O que está desenhado (usado apenas pela validação automática)
    public string TextoConteudo => _folha.Texto;

    public override void _Ready()
    {
        var conteudo = CriaJanela("Mapa", () => $"{Controles.Texto("abrir_quests")} diário     {Controles.Texto("abrir_mapa")} fechar", 1140);
        conteudo.AddChild(_folha = new Folha { CustomMinimumSize = new Vector2(1108, 452), ClipContents = true });
        var legenda = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        legenda.AddThemeConstantOverride("separation", 26);
        conteudo.AddChild(legenda);
        foreach (var (texto, cor) in new[] { ("Você", Estilo.Dano), ("Refúgio", Estilo.Cura), ("! Aventura", Estilo.Latao), ("- - Fechado", Estilo.TextoSuave), ("? Ainda não visto", Estilo.TextoSuave) })
            legenda.AddChild(Estilo.Rotulo(texto, cor));
    }

    public override void Atualizar(Partida partida)
    {
        _folha.Partida = partida;
        _folha.QueueRedraw();
    }

    private partial class Folha : Control
    {
        public Partida Partida;

        // No papel, o oeste à esquerda. O povoado cabe num canto: a estrada é que é longa
        private static readonly Dictionary<int, Vector2> Lugares = new()
        {
            [Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS] = new(196, 44),
            [Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS] = new(196, 104),
            [Mundo.LOCAL_ID_PRACA] = new(196, 164),
            [Mundo.LOCAL_ID_CASA] = new(196, 224),
            [Mundo.LOCAL_ID_CASA_DA_FAZENDA] = new(72, 164),
            [Mundo.LOCAL_ID_AREA_DOS_CAMPONESES] = new(72, 224),
            [Mundo.LOCAL_ID_POSTO_DE_GUARDA] = new(324, 164),
            [Mundo.LOCAL_ID_PONTE] = new(324, 104),
            [Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS] = new(452, 104),
            [Mundo.LOCAL_ID_ESTRADA_VELHA] = new(580, 104),
            [Mundo.LOCAL_ID_POUSO_DA_LEGUA] = new(580, 176),
            [Mundo.LOCAL_ID_BREJO_DO_VAU] = new(452, 236),
            [Mundo.LOCAL_ID_CAMPANARIO] = new(716, 176),
            [Mundo.LOCAL_ID_LADEIRA] = new(800, 252),
            [Mundo.LOCAL_ID_FAROL] = new(716, 336),
            [Mundo.LOCAL_ID_RIBEIRA] = new(860, 336),
            [Mundo.LOCAL_ID_PONTE_DOS_ARCOS] = new(1000, 336),
            [Mundo.LOCAL_ID_ALTO_DA_VIGIA] = new(1000, 252),
            [Mundo.LOCAL_ID_SOLEIRA] = new(1000, 164),
            [Mundo.LOCAL_ID_ESTALAGEM] = new(1064, 100),
            [Mundo.LOCAL_ID_PATIO_DOS_OFICIOS] = new(860, 84),
            [Mundo.LOCAL_ID_RUA_DAS_CANDEIAS] = new(950, 64),
            [Mundo.LOCAL_ID_CASA_DA_JANELA] = new(1030, 44),
        };

        // O que é da Cidade só entra no papel depois de avistada
        private IEnumerable<Local> NoPapel => Mundo.Locais.Where(l => Lugares.ContainsKey(l.ID) && (l.ID < Mundo.LOCAL_ID_SOLEIRA || Partida.Jogador.Fez(Mundo.ACHADO_ID_CIDADE)));

        private static IEnumerable<Local> Vizinhos(Local l) => new[] { l.LocalParaNorte, l.LocalParaLeste, l.LocalParaSul, l.LocalParaOeste }.Where(v => v != null);

        // Fechado para quem está em a, ou em b
        private bool Fechado(Local a, Local b) => a.Passagens.Any(p => p.Destino == b && !Partida.Jogador.Fez(p.Feito)) || b.Passagens.Any(p => p.Destino == a && !Partida.Jogador.Fez(p.Feito));

        private HashSet<Local> Destinos => Partida.Jogador.Quests.Select(Partida.DestinoDe).Where(l => l != null).ToHashSet();

        public string Texto => string.Join("\n", NoPapel.Select(l =>
        {
            bool esteve = Partida.Jogador.Visitados.Contains(l.ID), avistou = Vizinhos(l).Any(v => Partida.Jogador.Visitados.Contains(v.ID));
            if (!esteve && !avistou)
                return null;
            return (esteve ? l.Nome : "?") + (l == Partida.Jogador.LocalAtual ? " [aqui]" : "") + (l == Partida.Refugio ? " [refúgio]" : "") + (Destinos.Contains(l) ? " [aventura]" : "");
        }).Where(t => t != null));

        public override void _Draw()
        {
            if (Partida == null)
                return;
            var jogador = Partida.Jogador;
            var destinos = Destinos;
            bool Esteve(Local l) => jogador.Visitados.Contains(l.ID);
            var tinta = new Color("4a3322");

            // O papel, com a borda gasta e as manchas
            DrawRect(new Rect2(Vector2.Zero, Size), new Color("cdb68a"));
            for (int i = 0; i < 90; i++)
            {
                float a = i * 137.5f % Size.X, b = i * 71.3f % Size.Y;
                DrawRect(new Rect2(Mathf.Floor(a / 4) * 4, Mathf.Floor(b / 4) * 4, 4 + i % 5 * 4, 4), new Color("bfa676"));
            }
            for (float x = 0; x < Size.X; x += 8)
                foreach (float y in new[] { 0f, Size.Y - 8 })
                    DrawRect(new Rect2(x, y, 8, (int)(x / 8) * 7 % 3 * 4 + 2), new Color("9c8055"));
            DrawRect(new Rect2(Vector2.Zero, Size), tinta, false, 4);

            // A Cidade, no canto, só para quem a viu. De dentro, é o fundo do que se conhece dela
            if (jogador.Fez(Mundo.ACHADO_ID_CIDADE))
            {
                bool dentro = Esteve(Mundo.LocalPorID(Mundo.LOCAL_ID_SOLEIRA));
                foreach (var (x, largura, alto) in new[] { (930, 20, 26), (948, 14, 44), (960, 26, 34), (984, 18, 70), (1000, 24, 96), (1022, 16, 60), (1036, 28, 40), (1062, 14, 52), (1074, 20, 28) })
                    DrawRect(new Rect2(x, 150 - alto, largura, alto), new Color(tinta, dentro ? 0.16f : 0.75f));
                DrawRect(new Rect2(916, 146, 176, 14), new Color(tinta, dentro ? 0.3f : 1f));
                DrawRect(new Rect2(1008, 90, 4, 6), new Color("ffe08a"));
                if (!dentro)
                    Escreve("A Cidade", new Vector2(1004, 44), tinta);
            }

            // Os caminhos
            foreach (var a in NoPapel)
                foreach (var b in Vizinhos(a).Where(v => NoPapel.Contains(v) && a.ID < v.ID && (Esteve(a) || Esteve(v))))
                {
                    var (de, ate) = (Lugares[a.ID], Lugares[b.ID]);
                    if (Fechado(a, b))
                        DrawDashedLine(de, ate, new Color(tinta, 0.55f), 4, 10);
                    else
                        DrawLine(de, ate, new Color(tinta, 0.85f), 4);
                }

            foreach (var local in NoPapel)
            {
                var p = Lugares[local.ID];
                bool esteve = Esteve(local);
                if (!esteve && !Vizinhos(local).Any(Esteve))
                    continue;
                bool aqui = local == jogador.LocalAtual, refugio = local == Partida.Refugio;
                var marca = new Rect2(p - new Vector2(10, 10), new Vector2(20, 20));
                DrawRect(marca, esteve ? tinta : new Color("cdb68a"));
                DrawRect(marca.Grow(-4), refugio ? new Color("5fae4d") : esteve ? new Color("e6d3a8") : new Color("cdb68a"));
                DrawRect(marca, tinta, false, 2);
                if (aqui)
                {
                    DrawRect(marca.Grow(6), new Color("c8352a"), false, 4);
                    DrawRect(marca.Grow(-6), new Color("c8352a"));
                }
                if (destinos.Contains(local))
                {
                    DrawRect(new Rect2(p + new Vector2(16, -26), new Vector2(16, 22)), tinta);
                    DrawRect(new Rect2(p + new Vector2(22, -22), new Vector2(4, 8)), new Color("ffcf4a"));
                    DrawRect(new Rect2(p + new Vector2(22, -12), new Vector2(4, 4)), new Color("ffcf4a"));
                }
                Escreve(esteve ? local.Nome : "?", p + new Vector2(0, 32), esteve ? tinta : new Color(tinta, 0.7f));
            }
        }

        // Centrado; em duas linhas quando o nome é comprido. O papel por trás separa das linhas
        private void Escreve(string texto, Vector2 onde, Color cor)
        {
            var linhas = new List<string> { "" };
            foreach (var palavra in texto.Split(' '))
                if (linhas[^1].Length > 0 && linhas[^1].Length + palavra.Length > 11)
                    linhas.Add(palavra);
                else
                    linhas[^1] = (linhas[^1] + " " + palavra).Trim();
            for (int i = 0; i < linhas.Count; i++)
            {
                float largura = Estilo.Fonte.GetStringSize(linhas[i], fontSize: 16).X;
                var canto = (onde + new Vector2(-largura / 2, i * 15)).Round();
                DrawRect(new Rect2(canto + new Vector2(-3, -13), new Vector2(largura + 6, 16)), new Color("cdb68a", 0.85f));
                DrawString(Estilo.Fonte, canto, linhas[i], fontSize: 16, modulate: cor);
            }
        }
    }
}
