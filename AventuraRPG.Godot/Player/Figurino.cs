using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  A aparência dos protagonistas, montada em camadas a partir de folhas pequenas
    (ferramentas/arte). Só apresentação: nada aqui muda uma regra, um alcance ou uma
    duração.

    O corpo (corpo_frente, corpo_costas, corpo_lado) é um só para todos: 14 quadros por
    vista, sem cabeça. É dele que vêm os gestos, e por isso dois protagonistas nunca
    comunicam golpes diferentes. A cabeça e as peças são desenhadas UMA vez por vista,
    na pose de repouso, e levadas a cada quadro pela âncora dele (Vista.Ancoras).

    De baixo para cima, em cada quadro:
      1. a cabeça;
      2. o corpo, com as cores que as peças trocam;
      3. as peças, por baixo dos braços e do lenço: a cor do pixel do corpo diz o que ele
         é (Firme), então ninguém precisa redesenhar uma peça para cada gesto;
      4. o cabelo que passa por cima do corpo;
      5. o que a peça tem por cima de tudo (ombreiras).

    O resultado é uma folha comum, montada uma vez por combinação e guardada: o jogo anima
    um sprite só, e espelho, cor de dano, queda, vulto e luz valem sem saber de camadas.
    A arma fica fora: gira com a mão (Jogador2D).

    Peça nova: um peca_*.txt e uma linha em Pecas (ver ASSETS.md). */
public static class Figurino
{
    public const int Largura = 32;
    public const int Altura = 36;
    private const int QuadrosDoCorpo = 14;
    private const string Arte = "res://assets/arte/";

    // O que o jogo usa: as animações do corpo e a folha da esquiva
    public record Roupa(SpriteFrames Corpo, Texture2D Rolando);

    // ---- As cores do corpo: cada uma pertence a um material (RRGGBB) ----

    private const uint Contorno = 0x2b1e24;
    private static readonly uint[] Pele = { 0xeab58c, 0xbd7c5c };
    private static readonly uint[] Camisa = { 0xb9a78a, 0xece0c4 };           // sombra, luz
    private static readonly uint[] Colete = { 0x1f4b50, 0x2f716b, 0x459488 }; // sombra, meio, luz
    private static readonly uint[] Lenco = { 0x8c2532, 0xc93c36, 0xea6a4c };
    private static readonly uint[] Cabelo = { 0x5c3020, 0x8f4e2b, 0xbd7638 }; // na folha da esquiva

    // O que as peças não cobrem: passa à frente do tronco
    private static readonly HashSet<uint> Firme = new(Pele.Concat(Camisa).Concat(Lenco));

    // ---- As peças ----

    // Folha: 3 quadros (frente, costas, lado) ou 6 (e o que vai por cima de tudo).
    // Tintas: cores do corpo que a peça troca, nas mesmas posições
    private record Peca(string Folha, params (uint[] De, uint[] Para)[] Tintas);

    // A armadura vestida, pelo ID do item. Sem linha aqui, não aparece no corpo
    private static readonly Dictionary<int, Peca> Pecas = new()
    {
        [Mundo.ITEM_ID_COTA_REMENDADA] = new("peca_cota",
            (Colete, new uint[] { 0x4a5060, 0x77808f, 0xa9b2bf }), (Camisa, new uint[] { 0x77808f, 0xa9b2bf })),
    };

    // Cabeca: os 7 quadros de cabeca_ele, e mais 6 se há cabelo por cima do corpo.
    // Traje: a roupa de baixo, que uma armadura cobre
    private record Molde(string Cabeca, uint[] Cabelo, Peca Traje);

    private static readonly Dictionary<Aparencia, Molde> Moldes = new()
    {
        [Aparencia.Masculina] = new("cabeca_ele", Cabelo, null),
        [Aparencia.Feminina] = new("cabeca_ela", new uint[] { 0x48222a, 0x74382a, 0xa5583a }, new("peca_saiote")),
    };

    // ---- As vistas ----

    // Ancoras: quanto a cabeça e o tronco se deslocam da pose de repouso, quadro a quadro.
    // Cabeca, Piscando, Ferida: os quadros da folha da cabeça
    private record Vista(string Lado, string Corpo, int Cabeca, int Piscando, int Ferida, (int X, int Y)[] Ancoras);

    private static readonly Vista[] Vistas =
    {
        //                                       parado                          andando                                            golpe                    ferido
        new("down", "corpo_frente", 0, 1, 2, new[] { (0, 0), (0, 0), (0, 1), (0, 1), (0, 0), (0, -1), (0, 0), (0, 0), (0, -1), (0, 0), (0, 0), (0, 1), (0, 1), (0, 1) }),
        new("up", "corpo_costas", 3, 3, 3, new[] { (0, 0), (0, 0), (0, 1), (0, 1), (0, 0), (0, -1), (0, 0), (0, 0), (0, -1), (0, 0), (0, 0), (0, -1), (0, 0), (0, 1) }),
        new("right", "corpo_lado", 4, 5, 6, new[] { (0, 0), (0, 0), (0, 1), (0, 1), (0, 0), (0, -1), (0, 0), (0, 0), (0, -1), (0, 0), (-1, 0), (2, 1), (2, 1), (-1, 1) }),
    };
    private const int QuadroPiscando = 3, QuadroFerido = 13, CabeloSolto = 7;

    // Os quadros em que o cabelo voa: um passo sim, outro não, e nos gestos bruscos.
    // De lado, correndo, voa sempre
    private static bool Voa(Vista vista, int quadro) => quadro >= 10 || quadro >= 4 && (vista.Lado == "right" || quadro % 3 != 0);

    // ---- Montagem ----

    private static readonly Dictionary<(Aparencia, Peca), Roupa> _prontas = new();

    public static Roupa De(Aparencia aparencia, int armaduraId)
    {
        var peca = Pecas.GetValueOrDefault(armaduraId);
        if (!_prontas.TryGetValue((aparencia, peca), out var roupa))
            _prontas[(aparencia, peca)] = roupa = Monta(Moldes[aparencia], peca);
        return roupa;
    }

    // Ao encerrar: as folhas guardadas são do Godot, e ele vai primeiro
    public static void Esquece() => _prontas.Clear();

    public static Roupa De(Jogador jogador) => De(jogador.Aparencia, jogador.Armadura?.ID ?? 0);

    // O quadro de retrato.png (48x48): dois por protagonista, bem e com a vida baixa
    public static int Retrato(Aparencia aparencia, bool ferido = false) => (int)aparencia * 2 + (ferido ? 1 : 0);

    private static Roupa Monta(Molde molde, Peca armadura)
    {
        var pecas = new[] { molde.Traje, armadura }.Where(p => p != null).ToList();
        var tinta = Tinta(pecas);
        var frames = new SpriteFrames();
        foreach (var vista in Vistas)
            Anima(frames, vista.Lado, MontaVista(molde, vista, pecas, tinta).Textura());

        for (int i = 0; i < Cabelo.Length; i++)
            tinta[Cabelo[i]] = molde.Cabelo[i];
        return new(frames, Folha.Le("heroi_rolando").Pinta(tinta).Textura());
    }

    // As trocas de cor de todas as peças; a de cima vence
    private static Dictionary<uint, uint> Tinta(List<Peca> pecas)
    {
        var tinta = new Dictionary<uint, uint>();
        foreach (var (de, para) in pecas.SelectMany(p => p.Tintas))
            for (int i = 0; i < de.Length; i++)
                tinta[de[i]] = para[i];
        return tinta;
    }

    private static Folha MontaVista(Molde molde, Vista vista, List<Peca> pecas, Dictionary<uint, uint> tinta)
    {
        var corpo = Folha.Le(vista.Corpo);
        var vestido = corpo.Pinta(tinta);
        var cabeca = Folha.Le(molde.Cabeca);
        var roupas = pecas.Select(p => Folha.Le(p.Folha).Pinta(tinta)).ToList();
        int lado = Array.IndexOf(Vistas, vista);
        var pronta = new Folha(corpo.Colunas, corpo.Linhas);
        for (int q = 0; q < QuadrosDoCorpo; q++)
        {
            int quadro = q;
            var ancora = vista.Ancoras[q];
            pronta.Desenha(q, cabeca, q == QuadroPiscando ? vista.Piscando : q == QuadroFerido ? vista.Ferida : vista.Cabeca, ancora);
            pronta.Desenha(q, vestido, q, (0, 0));
            foreach (var roupa in roupas)
                pronta.Desenha(q, roupa, lado, ancora, (x, y) => !AFrente(corpo, quadro, x, y));
            if (cabeca.Quadros > CabeloSolto)
                pronta.Desenha(q, cabeca, CabeloSolto + lado * 2 + (Voa(vista, q) ? 1 : 0), ancora);
            foreach (var roupa in roupas.Where(r => r.Quadros > Vistas.Length))
                pronta.Desenha(q, roupa, Vistas.Length + lado, ancora);
        }
        return pronta;
    }

    // Braço, mão ou lenço, ou o contorno de um deles
    private static bool AFrente(Folha corpo, int quadro, int x, int y)
    {
        uint cor = corpo.Cor(quadro, x, y);
        return Firme.Contains(cor) || cor == Contorno
            && (Firme.Contains(corpo.Cor(quadro, x + 1, y)) || Firme.Contains(corpo.Cor(quadro, x - 1, y))
                || Firme.Contains(corpo.Cor(quadro, x, y + 1)) || Firme.Contains(corpo.Cor(quadro, x, y - 1)));
    }

    // Os 14 quadros de cada folha: 4 parado, 6 andando, 3 golpe, 1 ferido
    private static void Anima(SpriteFrames frames, string lado, Texture2D textura)
    {
        int quadro = 0;
        foreach (var (gesto, quadros, fps) in new[] { ("idle", 4, 3f), ("run", 6, 11f), ("ataque", 3, 14f), ("ferido", 1, 1f) })
        {
            string animacao = gesto + "_" + lado;
            frames.AddAnimation(animacao);
            frames.SetAnimationSpeed(animacao, fps);
            frames.SetAnimationLoopMode(animacao, gesto is "idle" or "run" ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
            for (int i = 0; i < quadros; i++, quadro++)
            {
                // Parado, respira devagar e pisca rápido (o último quadro)
                float duracao = gesto != "idle" ? 1f : i == quadros - 1 ? 0.4f : i % 2 == 0 ? 2.5f : 1f;
                frames.AddFrame(animacao, new AtlasTexture { Atlas = textura, Region = new Rect2(quadro * Largura, 0, Largura, Altura) }, duracao);
            }
        }
    }

    // Uma folha de quadros na memória. Cor: 0 = transparente (nenhuma cor do jogo é o
    // preto puro)
    private class Folha
    {
        public readonly int Colunas, Linhas;
        private readonly uint[] _pixels;

        public int Quadros => Colunas / Largura;

        public Folha(int colunas, int linhas)
        {
            (Colunas, Linhas) = (colunas, linhas);
            _pixels = new uint[colunas * linhas];
        }

        public static Folha Le(string nome)
        {
            var imagem = GD.Load<Texture2D>(Arte + nome + ".png").GetImage();
            imagem.Convert(Image.Format.Rgba8);
            var dados = imagem.GetData();
            var folha = new Folha(imagem.GetWidth(), imagem.GetHeight());
            for (int i = 0; i < folha._pixels.Length; i++)
                if (dados[i * 4 + 3] != 0)
                    folha._pixels[i] = (uint)(dados[i * 4] << 16 | dados[i * 4 + 1] << 8 | dados[i * 4 + 2]);
            return folha;
        }

        public uint Cor(int quadro, int x, int y) =>
            x < 0 || x >= Largura || y < 0 || y >= Linhas ? 0 : _pixels[y * Colunas + quadro * Largura + x];

        public Folha Pinta(Dictionary<uint, uint> tinta)
        {
            var nova = new Folha(Colunas, Linhas);
            for (int i = 0; i < _pixels.Length; i++)
                nova._pixels[i] = tinta.GetValueOrDefault(_pixels[i], _pixels[i]);
            return nova;
        }

        // Copia um quadro de outra folha, deslocado, onde a máscara deixa
        public void Desenha(int quadro, Folha de, int qual, (int X, int Y) desvio, Func<int, int, bool> onde = null)
        {
            for (int y = 0; y < Linhas; y++)
                for (int x = 0; x < Largura; x++)
                    if (de.Cor(qual, x - desvio.X, y - desvio.Y) is var cor and not 0 && (onde == null || onde(x, y)))
                        _pixels[y * Colunas + quadro * Largura + x] = cor;
        }

        public Texture2D Textura()
        {
            var dados = new byte[_pixels.Length * 4];
            for (int i = 0; i < _pixels.Length; i++)
                if (_pixels[i] is var cor and not 0)
                    (dados[i * 4], dados[i * 4 + 1], dados[i * 4 + 2], dados[i * 4 + 3]) = ((byte)(cor >> 16), (byte)(cor >> 8), (byte)cor, 255);
            return ImageTexture.CreateFromImage(Image.CreateFromData(Colunas, Linhas, false, Image.Format.Rgba8, dados));
        }
    }
}
