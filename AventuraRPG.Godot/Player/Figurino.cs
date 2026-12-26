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
      1. o que a peça tem por trás do corpo (a queda de uma capa);
      2. a cabeça;
      3. o corpo, com as cores que as peças trocam;
      4. as peças, por baixo dos braços e do lenço: a cor do pixel do corpo diz o que ele
         é (Firme), então ninguém precisa redesenhar uma peça para cada gesto;
      5. o cabelo que passa por cima do corpo;
      6. o que a peça tem por cima de tudo (ombreiras).

    O resultado é uma folha comum, montada uma vez por combinação e guardada: o jogo anima
    um sprite só, e espelho, cor de dano, queda, vulto e luz valem sem saber de camadas.
    A arma fica fora: gira com a mão (Boneco).

    O retrato segue a mesma ideia: um rosto por protagonista e estado, e um traje por
    armadura (retrato_trajes), que serve em todos os rostos.

    Peça nova: um peca_*.txt, um quadro em retrato_trajes.txt e uma linha em Pecas (ver
    ASSETS.md). */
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
    // Nem uma capa, que desce sobre os braços
    private static readonly HashSet<uint> SoLenco = new(Lenco);

    // ---- As peças ----

    // Folha: trios de frente, costas e lado, nesta ordem: por baixo dos braços e do lenço;
    // por cima de tudo; por trás do corpo; por trás, em movimento; e o primeiro trio em
    // movimento. Só o primeiro é obrigatório.
    // Traje: o quadro de retrato_trajes (-1: não aparece no retrato).
    // Tintas: cores do corpo que a peça troca, nas mesmas posições
    private record Peca(string Folha, int Traje, params (uint[] De, uint[] Para)[] Tintas)
    {
        public bool SobreOsBracos { get; init; }
        // Só na esquiva, em que o corpo vai enrolado na peça
        public (uint[] De, uint[] Para)[] Rolando { get; init; } = Array.Empty<(uint[], uint[])>();
    }
    private const int PorCima = 1, PorTras = 2, PorTrasSolto = 3, Solto = 4; // trios

    // O que se veste, pelo ID do item, de baixo para cima. Sem linha aqui, não aparece
    private static readonly (int ItemId, Peca Peca)[] Pecas =
    {
        (Mundo.ITEM_ID_GIBAO_DE_COURO, new("peca_gibao", 0, (Colete, new uint[] { 0x5e3a20, 0x8f5a2c, 0xb67a40 }))),
        (Mundo.ITEM_ID_COTA_REMENDADA, new("peca_cota", 1,
            (Colete, new uint[] { 0x4a5060, 0x77808f, 0xa9b2bf }), (Camisa, new uint[] { 0x77808f, 0xa9b2bf }))),
        (Mundo.ITEM_ID_BRIGANDINA, new("peca_brigandina", 3,
            (Colete, new uint[] { 0x39424f, 0x55606e, 0x74808c }), (Camisa, new uint[] { 0x6b4a34, 0x8a6242 }))),
        (Mundo.ITEM_ID_CASACAO_DE_PELES, new("peca_casacao", 6,
            (Colete, new uint[] { 0x4a3428, 0x8a6642, 0xb08a5e }), (Camisa, new uint[] { 0x684a34, 0x8a6642 }))),
        (Mundo.ITEM_ID_CASACO_DE_ASAS, new("peca_asas", 4)
        {
            SobreOsBracos = true,
            Rolando = new[] { (Colete, new uint[] { 0x8f785e, 0xc4ad88, 0xe9dcbc }), (Camisa, new uint[] { 0xc4ad88, 0xe9dcbc }) },
        }),
        (Mundo.ITEM_ID_SOBRETUDO, new("peca_sobretudo", 5)
        {
            SobreOsBracos = true,
            Rolando = new[] { (Colete, new uint[] { 0x23243c, 0x363858, 0x4c5078 }), (Camisa, new uint[] { 0x363858, 0x8a90b4 }) },
        }),
        (Mundo.ITEM_ID_MANTO_DA_LOBA, new("peca_manto", 2)
        {
            SobreOsBracos = true,
            Rolando = new[] { (Colete, new uint[] { 0x8f93ab, 0xdfe2f0, 0xf4fbf6 }), (Camisa, new uint[] { 0xb4b8d0, 0xf4fbf6 }) },
        }),
        (Mundo.ITEM_ID_VESTE_DE_APRENDIZ, new("peca_aprendiz", 7, (Colete, new uint[] { 0x6d5c92, 0x9583b8, 0xb9a8d8 }))),
        (Mundo.ITEM_ID_MANTO_DO_PEREGRINO, new("peca_peregrino", 8,
            (Colete, new uint[] { 0x45355a, 0x5c4870, 0x7f668e }), (Camisa, new uint[] { 0x5e5068, 0x8a7a90 }))
        {
            SobreOsBracos = true,
            Rolando = new[] { (Colete, new uint[] { 0x5c4870, 0x7f668e, 0xd9a441 }) },
        }),
        // Sem mangas: a camisa toma a cor da pele
        (Mundo.ITEM_ID_VESTE_DO_VIDREIRO, new("peca_vidreiro", 9,
            (Colete, new uint[] { 0x302c68, 0x474392, 0x6a63b8 }), (Camisa, new uint[] { 0xbd7c5c, 0xeab58c }))),
        (Mundo.ITEM_ID_MANTO_DAS_CANDEIAS, new("peca_candeias", 10,
            (Colete, new uint[] { 0x45307a, 0x5f489c, 0x7d64bc }), (Camisa, new uint[] { 0xb8a4cc, 0xead9f4 }))
        {
            SobreOsBracos = true,
            Rolando = new[] { (Colete, new uint[] { 0x5a3790, 0x7a4fb0, 0xb48fe0 }), (Camisa, new uint[] { 0x7a4fb0, 0xffd98a }) },
        }),
    };
    public static bool Desenha(int itemId) => Pecas.Any(p => p.ItemId == itemId);

    // Cabeca: os 7 quadros de cabeca_ele, e mais 6 se há cabelo por cima do corpo.
    // Traje: a roupa de baixo, que uma armadura cobre
    private record Molde(string Cabeca, uint[] Cabelo, Peca Traje);

    private static readonly Dictionary<Aparencia, Molde> Moldes = new()
    {
        [Aparencia.Masculina] = new("cabeca_ele", Cabelo, null),
        [Aparencia.Feminina] = new("cabeca_ela", new uint[] { 0x48222a, 0x74382a, 0xa5583a }, new("peca_saiote", -1)),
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

    private static readonly Dictionary<(Aparencia, string), Roupa> _prontas = new();
    private static readonly Dictionary<(Aparencia, bool, string), Texture2D> _retratos = new();

    // Com os itens em uso (os que não se veem no corpo não mudam nada)
    public static Roupa De(Aparencia aparencia, IEnumerable<int> itens)
    {
        var pecas = Vestidas(itens);
        var chave = (aparencia, string.Join(' ', pecas.Select(p => p.Folha)));
        if (!_prontas.TryGetValue(chave, out var roupa))
            _prontas[chave] = roupa = Monta(Moldes[aparencia], pecas);
        return roupa;
    }

    public static Roupa De(Aparencia aparencia, params int[] itens) => De(aparencia, (IEnumerable<int>)itens);
    public static Roupa De(Jogador jogador) => De(jogador.Aparencia, jogador.EmUso.Select(e => e.ID));

    private static List<Peca> Vestidas(IEnumerable<int> itens) => Pecas.Where(p => itens.Contains(p.ItemId)).Select(p => p.Peca).ToList();

    // Ao encerrar: as folhas guardadas são do Godot, e ele vai primeiro
    public static void Esquece()
    {
        _prontas.Clear();
        _retratos.Clear();
    }

    // ---- O retrato (48x48) ----

    private const int LadoRetrato = 48;
    private const int Ombros = 33; // daqui para baixo o traje cobre; o lenço fica por cima
    private static readonly HashSet<uint> LencoDoRetrato = new() { 0xcf5a45, 0xa8352e, 0x7e2426 };

    // O rosto, bem ou com a vida baixa, com o que ele veste; o clássico (Opções) é
    // sempre o da roupa de partida
    public static Texture2D Retrato(Aparencia aparencia, IEnumerable<int> itens, bool ferido = false)
    {
        int quadro = (int)aparencia * 2 + (ferido ? 1 : 0);
        var trajes = Preferencias.RetratoClassico ? new List<int>() : Vestidas(itens).Where(p => p.Traje >= 0).Select(p => p.Traje).ToList();
        if (trajes.Count == 0)
            return Estilo.Recorte("retrato", LadoRetrato, quadro);

        var chave = (aparencia, ferido, string.Join(' ', trajes));
        if (!_retratos.TryGetValue(chave, out var retrato))
        {
            var rosto = Folha.Le("retrato", LadoRetrato);
            var pronto = new Folha(LadoRetrato, LadoRetrato, LadoRetrato);
            pronto.Desenha(0, rosto, quadro, (0, 0));
            foreach (int traje in trajes)
                pronto.Desenha(0, Folha.Le("retrato_trajes", LadoRetrato), traje, (0, 0), (x, y) => y >= Ombros && !LencoDoRetrato.Contains(rosto.Cor(quadro, x, y)));
            _retratos[chave] = retrato = pronto.Textura();
        }
        return retrato;
    }

    public static Texture2D Retrato(Jogador jogador, bool ferido) => Retrato(jogador.Aparencia, jogador.EmUso.Select(e => e.ID), ferido);

    // ---- O corpo ----

    private static Roupa Monta(Molde molde, List<Peca> vestidas)
    {
        var pecas = vestidas.Prepend(molde.Traje).Where(p => p != null).ToList();
        var tinta = Tinta(pecas.SelectMany(p => p.Tintas));
        var frames = new SpriteFrames();
        foreach (var vista in Vistas)
            Anima(frames, vista.Lado, MontaVista(molde, vista, pecas, tinta).Textura());

        tinta = Tinta(pecas.SelectMany(p => p.Tintas.Concat(p.Rolando)));
        for (int i = 0; i < Cabelo.Length; i++)
            tinta[Cabelo[i]] = molde.Cabelo[i];
        return new(frames, Folha.Le("heroi_rolando").Pinta(tinta).Textura());
    }

    // As trocas de cor de todas as peças; a de cima vence
    private static Dictionary<uint, uint> Tinta(IEnumerable<(uint[] De, uint[] Para)> trocas)
    {
        var tinta = new Dictionary<uint, uint>();
        foreach (var (de, para) in trocas)
            for (int i = 0; i < de.Length; i++)
                tinta[de[i]] = para[i];
        return tinta;
    }

    private static Folha MontaVista(Molde molde, Vista vista, List<Peca> pecas, Dictionary<uint, uint> tinta)
    {
        var corpo = Folha.Le(vista.Corpo);
        var vestido = corpo.Pinta(tinta);
        var cabeca = Folha.Le(molde.Cabeca);
        var roupas = pecas.Select(p => (Folha: Folha.Le(p.Folha).Pinta(tinta), Firme: p.SobreOsBracos ? SoLenco : Firme)).ToList();
        int lado = Array.IndexOf(Vistas, vista);
        var pronta = new Folha(corpo.Colunas, corpo.Linhas);
        for (int q = 0; q < QuadrosDoCorpo; q++)
        {
            int quadro = q;
            var ancora = vista.Ancoras[q];
            bool voa = Voa(vista, q);
            void Trio(Folha roupa, int trio, Func<int, int, bool> onde = null)
            {
                if (roupa.Quadros > trio * Vistas.Length)
                    pronta.Desenha(quadro, roupa, trio * Vistas.Length + lado, ancora, onde);
            }

            foreach (var (roupa, _) in roupas)
                Trio(roupa, voa ? PorTrasSolto : PorTras);
            pronta.Desenha(q, cabeca, q == QuadroPiscando ? vista.Piscando : q == QuadroFerido ? vista.Ferida : vista.Cabeca, ancora);
            pronta.Desenha(q, vestido, q, (0, 0));
            foreach (var (roupa, firme) in roupas)
                Trio(roupa, voa && roupa.Quadros > Solto * Vistas.Length ? Solto : 0, (x, y) => !AFrente(corpo, firme, quadro, x, y));
            if (cabeca.Quadros > CabeloSolto)
                pronta.Desenha(q, cabeca, CabeloSolto + lado * 2 + (voa ? 1 : 0), ancora);
            foreach (var (roupa, _) in roupas)
                Trio(roupa, PorCima);
        }
        return pronta;
    }

    // Braço, mão ou lenço (o que é firme para a peça), ou o contorno de um deles
    private static bool AFrente(Folha corpo, HashSet<uint> firme, int quadro, int x, int y)
    {
        uint cor = corpo.Cor(quadro, x, y);
        return firme.Contains(cor) || cor == Contorno
            && (firme.Contains(corpo.Cor(quadro, x + 1, y)) || firme.Contains(corpo.Cor(quadro, x - 1, y))
                || firme.Contains(corpo.Cor(quadro, x, y + 1)) || firme.Contains(corpo.Cor(quadro, x, y - 1)));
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
        private readonly int _lado; // largura de um quadro
        private readonly uint[] _pixels;

        public int Quadros => Colunas / _lado;

        public Folha(int colunas, int linhas, int lado = Largura)
        {
            (Colunas, Linhas, _lado) = (colunas, linhas, lado);
            _pixels = new uint[colunas * linhas];
        }

        public static Folha Le(string nome, int lado = Largura)
        {
            var imagem = Recursos.Carrega<Texture2D>(Arte + nome + ".png").GetImage();
            imagem.Convert(Image.Format.Rgba8);
            var dados = imagem.GetData();
            var folha = new Folha(imagem.GetWidth(), imagem.GetHeight(), lado);
            for (int i = 0; i < folha._pixels.Length; i++)
                if (dados[i * 4 + 3] != 0)
                    folha._pixels[i] = (uint)(dados[i * 4] << 16 | dados[i * 4 + 1] << 8 | dados[i * 4 + 2]);
            return folha;
        }

        public uint Cor(int quadro, int x, int y) =>
            x < 0 || x >= _lado || y < 0 || y >= Linhas ? 0 : _pixels[y * Colunas + quadro * _lado + x];

        public Folha Pinta(Dictionary<uint, uint> tinta)
        {
            var nova = new Folha(Colunas, Linhas, _lado);
            for (int i = 0; i < _pixels.Length; i++)
                nova._pixels[i] = tinta.GetValueOrDefault(_pixels[i], _pixels[i]);
            return nova;
        }

        // Copia um quadro de outra folha, deslocado, onde a máscara deixa
        public void Desenha(int quadro, Folha de, int qual, (int X, int Y) desvio, Func<int, int, bool> onde = null)
        {
            for (int y = 0; y < Linhas; y++)
                for (int x = 0; x < _lado; x++)
                    if (de.Cor(qual, x - desvio.X, y - desvio.Y) is var cor and not 0 && (onde == null || onde(x, y)))
                        _pixels[y * Colunas + quadro * _lado + x] = cor;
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
