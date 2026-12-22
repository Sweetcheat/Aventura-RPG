using System;
using System.Collections.Generic;
using Godot;

/* O caminho até o jogador em volta dos obstáculos: a distância de cada célula
   de 16x16 até ele, espalhada a partir dele (Dijkstra). Um cálculo serve a todos
   os inimigos da área, e só se refaz quando alguém sem passagem direta pergunta
   e o jogador mudou de célula. O que é parede sai da própria física. */
public class Caminho
{
    private const int Celula = 16;
    private const int Alcance = 40; // células para cada lado do jogador
    private const int Lado = 2 * Alcance + 1;
    private const ulong Validade = 9; // quadros de física entre um cálculo e outro

    private static readonly Vector2I[] Vizinhas = { new(1, 0), new(0, 1), new(-1, 0), new(0, -1), new(1, 1), new(-1, 1), new(-1, -1), new(1, -1) };

    private readonly Node2D _area;
    private readonly PhysicsShapeQueryParameters2D _corpo = new() { Shape = new CircleShape2D { Radius = 10.5f }, CollisionMask = Camadas.Barreiras };
    private readonly Dictionary<Vector2I, bool> _livre = new();
    private readonly int[] _custo = new int[Lado * Lado];
    private readonly PriorityQueue<Vector2I, int> _fila = new();
    private Vector2I _centro = new(int.MinValue, 0);
    private ulong _feito;

    public Caminho(Node2D area) => _area = area;

    // Quantas vezes calculou (medições)
    public int Calculos { get; private set; }

    // Para onde andar, de um ponto até o alvo; zero se não há caminho por perto
    public Vector2 Direcao(Vector2 de, Vector2 alvo)
    {
        var centro = Em(alvo);
        ulong agora = Engine.GetPhysicsFrames();
        if (centro != _centro && (Calculos == 0 || agora - _feito >= Validade))
        {
            _feito = agora;
            Calcula(centro);
        }

        var aqui = Em(de);
        // Duas células adiante: o passo não fica em ziguezague
        for (int passo = 0; passo < 2; passo++)
        {
            var melhor = aqui;
            int menor = Custo(aqui);
            foreach (var v in Vizinhas)
                if (Custo(aqui + v) < menor && (v.X == 0 || v.Y == 0 || Livre(aqui + new Vector2I(v.X, 0)) && Livre(aqui + new Vector2I(0, v.Y))))
                    (melhor, menor) = (aqui + v, Custo(aqui + v));
            if (melhor == aqui)
                break;
            aqui = melhor;
        }
        return aqui == Em(de) ? Vector2.Zero : (Meio(aqui) - de).Normalized();
    }

    private void Calcula(Vector2I centro)
    {
        Calculos++;
        _centro = centro;
        Array.Fill(_custo, int.MaxValue);
        _fila.Clear();
        _custo[Indice(centro)] = 0;
        _fila.Enqueue(centro, 0);
        while (_fila.TryDequeue(out var c, out int custo))
        {
            if (custo > Custo(c))
                continue;
            foreach (var v in Vizinhas)
            {
                var n = c + v;
                bool diagonal = v.X != 0 && v.Y != 0;
                int novo = custo + (diagonal ? 14 : 10);
                if (novo >= Custo(n) || !Dentro(n) || !Livre(n) || diagonal && !(Livre(c + new Vector2I(v.X, 0)) && Livre(c + new Vector2I(0, v.Y))))
                    continue;
                _custo[Indice(n)] = novo;
                _fila.Enqueue(n, novo);
            }
        }
    }

    private bool Dentro(Vector2I c) => Math.Abs(c.X - _centro.X) <= Alcance && Math.Abs(c.Y - _centro.Y) <= Alcance;
    private int Indice(Vector2I c) => (c.Y - _centro.Y + Alcance) * Lado + c.X - _centro.X + Alcance;
    private int Custo(Vector2I c) => Dentro(c) ? _custo[Indice(c)] : int.MaxValue;
    private static Vector2I Em(Vector2 p) => new(Mathf.FloorToInt(p.X / Celula), Mathf.FloorToInt(p.Y / Celula));
    private static Vector2 Meio(Vector2I c) => (c + new Vector2(0.5f, 0.5f)) * Celula;

    // O cenário não muda: cada célula se pergunta à física uma vez
    private bool Livre(Vector2I c)
    {
        if (!_livre.TryGetValue(c, out bool livre))
        {
            _corpo.Transform = new Transform2D(0f, _area.ToGlobal(Meio(c)));
            _livre[c] = livre = _area.GetWorld2D().DirectSpaceState.IntersectShape(_corpo, 1).Count == 0;
        }
        return livre;
    }
}
