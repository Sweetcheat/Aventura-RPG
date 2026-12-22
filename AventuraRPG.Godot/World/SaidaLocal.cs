using System;
using Godot;
using Motor;

/* Uma saída no cenário 2D: a área onde o jogador pode interagir (tecla E,
   ação "interagir" do Input Map) para ir a outro Local. O destino é o Local
   REAL do grafo do Motor (a apresentação não duplica o mundo) e a decisão
   do movimento é sempre da Partida.MoverPara (Motor).
   A dica "E  Ir para ..." (DicaInteracao, na interface) só aparece quando o
   jogador está perto E o Local atual do Motor é a área desta saída. */
public partial class SaidaLocal : Area2D
{
    // O Local da área onde esta saída está (ex.: a Casa)
    public Local Area { get; set; }
    // O destino, resolvido no grafo do Motor (ex.: a Praça)
    public Local Destino { get; set; }
    // Onde o jogador deve aparecer na área de destino ao usar esta saída
    // (spawn contextual: informação espacial da apresentação, não do Motor)
    public Vector2? PosicaoEntradaDestino { get; set; }

    // A apresentação solicita o movimento (mesmo fluxo dos antigos botões:
    // a saída — com destino e ponto de entrada — vai para o Jogo/Partida)
    public event Action<SaidaLocal> SaidaUsada;

    private Local _localAtual;
    private bool _jogadorProximo;

    public bool NaProximidade => _jogadorProximo;
    public bool PodeInteragir => _jogadorProximo && ReferenceEquals(_localAtual, Area);

    public override void _Ready()
    {
        CollisionMask = Camadas.Jogador;
        var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(90, 70) } };
        AddChild(forma);

        BodyEntered += _AoEntrarCorpo;
        BodyExited += _AoSairDoCorpo;
    }

    private void _AoEntrarCorpo(Node2D corpo)
    {
        if (corpo is Jogador2D)
            _jogadorProximo = true;
    }

    private void _AoSairDoCorpo(Node2D corpo)
    {
        if (corpo is Jogador2D)
            _jogadorProximo = false;
    }

    // O Local atual vem do Motor (a apresentação atualiza após cada movimento)
    public void Atualizar(Local local)
    {
        _localAtual = local;
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!evento.IsActionPressed("interagir") || !PodeInteragir)
            return;
        // A tecla já serviu: não vale também para algo da área de chegada
        GetViewport().SetInputAsHandled();
        Interagir();
    }

    // Única entrada da saída: só o Motor decide o movimento
    public void Interagir()
    {
        if (!PodeInteragir)
            return;

        SaidaUsada?.Invoke(this);
    }
}
