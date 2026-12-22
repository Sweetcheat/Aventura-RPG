using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Base das áreas grandes, além da Floresta: um mapa maior que a tela, com chão
   pintado (Terreno), encontros espalhados e vegetação semeada por regra, para
   que cada área só descreva o que tem de próprio.
   Quem põe algo no mapa reserva o espaço; a vegetação respeita as reservas, as
   estradas e a água. */
public abstract partial class AreaAberta : AreaLocal
{
    protected const string Arte = "res://assets/arte/";
    private const float Margem = 110f; // cenário além dos limites, para a câmera não ver o vazio

    private readonly List<(Vector2 Centro, float Raio)> _reservas = new();

    protected Terreno Terreno { get; private set; }
    protected abstract Vector2 Tamanho { get; }
    // Onde fica cada encontro do Motor, e o quanto se espalha
    protected virtual Dictionary<string, (Vector2 Centro, float Raio)> Encontros => new();

    protected AreaAberta(Local local) : base(local) { }

    protected override Rect2 LimitesCamera => new Rect2(Vector2.Zero, Tamanho).Grow(70f);

    protected override string Superficie(Vector2 ponto) =>
        Terreno.Valor(Terreno.Canal.Estrada, ponto) > 0.5f ? "pedra"
        : Terreno.Valor(Terreno.Canal.Terra, ponto) > 0.5f ? "terra" : "grama";

    // Em espiral, a partir do centro, saltando o que está ocupado por objeto ou
    // água: a ordem é a do Motor
    public override Vector2 LugarNoEncontro(string encontro, int ordem)
    {
        var (centro, raio) = Encontros[encontro];
        int total = Local.Encontros.First(e => e.Nome == encontro).Quantidade;
        for (int volta = 0; ; volta++)
        {
            var lugar = (centro + Vector2.FromAngle(volta * 2.4f) * raio * Mathf.Sqrt((volta + 0.3f) / total)).Round();
            if (!Ocupado(lugar) && ordem-- == 0 || volta > 200)
                return lugar;
        }
    }

    private readonly List<Rect2> _solidos = new();

    private bool Ocupado(Vector2 p) => _solidos.Any(s => s.Grow(18f).HasPoint(p))
        || Enumerable.Range(0, 8).Any(i => Terreno.Valor(Terreno.Canal.Agua, p + Vector2.FromAngle(i * Mathf.Pi / 4) * 18f) > 0.45f);

    protected override void CriaCenario()
    {
        // Personagens e objetos são desenhados na ordem da posição Y
        YSortEnabled = true;
        Terreno = new Terreno(new Rect2(Vector2.Zero, Tamanho).Grow(Margem));
        foreach (var encontro in Local.Encontros)
            for (int i = 0; i < encontro.Quantidade; i++)
                Reserva(LugarNoEncontro(encontro.Nome, i), 26f);
        CriaMapa();

        var (t, meio) = (Tamanho, Tamanho / 2);
        Parede(new Vector2(meio.X, -20), new Vector2(t.X + 80, 40));
        Parede(new Vector2(meio.X, t.Y + 20), new Vector2(t.X + 80, 40));
        Parede(new Vector2(-20, meio.Y), new Vector2(40, t.Y + 80));
        Parede(new Vector2(t.X + 20, meio.Y), new Vector2(40, t.Y + 80));
    }

    // O que a área tem: formas do chão, saídas, pontos, construções, vegetação
    protected abstract void CriaMapa();

    protected void Parede(Vector2 centro, Vector2 tamanho)
    {
        var corpo = new StaticBody2D { Position = centro };
        corpo.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = tamanho } });
        AddChild(corpo);
    }

    protected void Reserva(Vector2 centro, float raio) => _reservas.Add((centro, raio));

    // Um objeto do cenário, com o espaço dele reservado
    protected Sprite2D Poe(string folha, float x, float y, float colisaoX = 0, float colisaoY = 0, int largura = 0, int quadro = 0, bool espelha = false)
    {
        var sprite = Movel(Arte + folha + ".png", new Vector2(x, y), new Vector2(colisaoX, colisaoY), largura, quadro);
        sprite.FlipH = espelha;
        if (colisaoX > 0)
            _solidos.Add(new Rect2(x - colisaoX / 2, y - colisaoY, colisaoX, colisaoY));
        Reserva(new Vector2(x, y - 6), Mathf.Max(sprite.RegionRect.Size.X * 0.5f, 18f) + 6f);
        return sprite;
    }

    protected SaidaLocal Saida(Vector2 posicao, Local destino, Vector2 entrada)
    {
        var saida = CriaSaida(posicao, destino);
        saida.PosicaoEntradaDestino = entrada;
        Reserva(posicao, 74f);
        return saida;
    }

    protected PontoInteresse Ponto(int achadoId, float x, float y, string dica, bool pessoa = false, Action<bool> aoRefletir = null)
    {
        Reserva(new Vector2(x, y), 40f);
        return CriaPonto(achadoId, new Vector2(x, y), dica, pessoa, aoRefletir);
    }

    // Um baú que se abre
    protected void Bau(int achadoId, float x, float y, string dica, int solido = 26)
    {
        var bau = Poe("bau_estrada", x, y, solido, 8, 34);
        Ponto(achadoId, x, y + 14, dica, aoRefletir: feito => bau.RegionRect = new Rect2(feito ? 34 : 0, 0, 34, 30));
    }

    // Semeia de "passo" em "passo", com desvio e chance por ponto (0 a 1). Só
    // onde há espaço: longe de reservas, estrada, trilha e água
    protected void Semeia(int semente, float passo, float espaco, Func<Vector2, float> chance, Action<Vector2, int> planta, bool naTrilha = false)
    {
        var sorteio = new Random(semente);
        for (float y = 24; y < Tamanho.Y + 30; y += passo)
            for (float x = 10; x < Tamanho.X; x += passo)
            {
                var p = new Vector2(x + (float)sorteio.NextDouble() * passo, y + (float)sorteio.NextDouble() * passo).Round();
                int escolha = sorteio.Next(1000);
                if (sorteio.NextDouble() >= chance(p) || _reservas.Any(r => r.Centro.DistanceSquaredTo(p) < (r.Raio + espaco) * (r.Raio + espaco)))
                    continue;
                if (!naTrilha && new[] { Terreno.Canal.Estrada, Terreno.Canal.Terra, Terreno.Canal.Agua }
                        .Any(c => new[] { p, p + new Vector2(espaco, 0), p - new Vector2(espaco, 0), p + new Vector2(0, espaco), p - new Vector2(0, espaco) }.Any(q => Terreno.Valor(c, q) > 0.38f)))
                    continue;
                planta(p, escolha);
            }
    }

    // Mata fechada além dos limites, aberta onde há uma saída
    protected void Borda(Func<Vector2, (string Folha, int Largura, int Quadro)> arvore, float passo)
    {
        void Arvore(float x, float y)
        {
            if (Saidas.Any(s => s.Position.DistanceTo(new Vector2(Mathf.Clamp(x, 0, Tamanho.X), Mathf.Clamp(y - 20, 0, Tamanho.Y))) < 105f)
                || Terreno.Valor(Terreno.Canal.Estrada, new Vector2(x, y)) > 0.4f || Terreno.Valor(Terreno.Canal.Agua, new Vector2(x, y)) > 0.4f)
                return;
            int sorte = Variacao((int)x, (int)y, 97);
            var (folha, largura, quadro) = arvore(new Vector2(x, y));
            Movel(Arte + folha + ".png", new Vector2(x + sorte % 17 - 8, y + sorte % 13 - 6).Round(), Vector2.Zero, largura, (quadro + sorte) % 2).FlipH = sorte % 3 == 0;
        }
        for (float x = -60; x < Tamanho.X + 80; x += passo)
        {
            Arvore(x, -14);
            Arvore(x + passo / 2, 16);
            Arvore(x, Tamanho.Y + 66);
            Arvore(x + passo / 2, Tamanho.Y + 104);
        }
        for (float y = 60; y < Tamanho.Y + 40; y += passo * 0.8f)
        {
            Arvore(-26, y);
            Arvore(Tamanho.X + 26, y);
        }
    }

    protected static (string, int, int) ArvoreRala(Vector2 _) => ("arvore_rala", 112, 0);
    protected static (string, int, int) ArvoreMorta(Vector2 _) => ("arvore_morta", 140, 0);

    // Um tufo que balança
    protected void Tufo(string folha, Vector2 p, int largura, float ritmo)
    {
        var tufo = MovelAnimado(Arte + folha + ".png", p, largura, ritmo);
        tufo.Frame = Variacao((int)p.X, (int)p.Y, 2);
    }
}
