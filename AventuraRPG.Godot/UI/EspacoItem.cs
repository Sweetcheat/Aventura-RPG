using System;
using Godot;
using Motor;

/*  Um espaço do inventário: da mochila (Lugar nulo), do corpo ou uma vaga de consumível.
    Mostra a peça ou, vazio, a silhueta do que serve ali. Recebe o foco, o clique e o que se
    arrasta; o que fazer com isso é do PainelInventario. */
public partial class EspacoItem : PanelContainer
{
    public const int Lado = 60;
    public const int LadoNoConjunto = 52; // três conjuntos de dois lugares, na largura da coluna

    public InventarioItem Item { get; }
    public Lugar? Lugar { get; }
    public int? Vaga { get; private init; }
    private Consumivel _naVaga; // o que ela usaria agora (nulo = vazia)

    public event Action Apontado;                 // o mouse passa (parado, ele não rouba o foco do teclado)
    public event Action Escolhido;                // clique
    public event Action Usado;                    // Enter, clique duplo ou botão direito
    public event Action<int> PedidoNoConjunto;    // as teclas 1, 2... numa arma
    public event Action<int> PedidoNaVaga;        // e num consumível
    public event Action<EspacoItem> Recebido;     // soltaram aqui o que saiu do outro

    private readonly Color _borda;

    public EspacoItem(InventarioItem item, Lugar? lugar, Color borda, int silhueta = 0)
    {
        (Item, Lugar, _borda) = (item, lugar, borda);
        CustomMinimumSize = new Vector2(Lado, Lado);
        Contorna(borda);
        if (item == null && silhueta == 0)
            return; // vazio da mochila: só recebe o que se solta
        FocusMode = FocusModeEnum.All;
        var icone = Estilo.IconeItem(item?.Detalhes.ID ?? silhueta, 2);
        if (item == null)
            icone.Modulate = new Color(0f, 0f, 0f, 0.4f);
        AddChild(icone);
        if (item is { Quantidade: > 1 })
            Conta(item.Quantidade);
        FocusEntered += () => Contorna(Estilo.Pergaminho);
        FocusExited += () => Contorna(_borda);
    }

    // A vaga guarda uma escolha, e não o item: quantos há vem da mochila
    public static EspacoItem DaVaga(int vaga, Consumivel item, int quantidade)
    {
        var espaco = new EspacoItem(null, null, Estilo.Latao, item?.ID ?? Mundo.ITEM_ID_POCAO_DE_CURA) { Vaga = vaga, _naVaga = item };
        if (item != null)
        {
            espaco.GetChild<Control>(0).Modulate = new Color(1f, 1f, 1f, quantidade > 0 ? 1f : 0.4f);
            espaco.Conta(quantidade);
        }
        return espaco;
    }

    private void Conta(int quantidade)
    {
        var canto = Estilo.Rotulo($"{quantidade}", Estilo.Pergaminho);
        canto.HorizontalAlignment = HorizontalAlignment.Right;
        canto.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        canto.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(canto);
    }

    private void Contorna(Color cor) => AddThemeStyleboxOverride("panel", Estilo.Espaco(cor));

    public override void _GuiInput(InputEvent evento)
    {
        if (Item == null && Lugar == null && Vaga == null)
            return;
        switch (evento)
        {
            case InputEventMouseMotion { Relative: var passo } when passo != Vector2.Zero && !HasFocus():
                Apontado?.Invoke();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left, DoubleClick: false }:
                GrabFocus();
                Escolhido?.Invoke();
                break; // sem AcceptEvent: o arrasto começa daqui
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right }:
                AcceptEvent();
                Usado?.Invoke();
                break;
            case InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.Key1 and < Key.Key1 + Conjuntos.Total } tecla when Item?.Detalhes is Equipamento { Slot: Slot.MaoPrincipal or Slot.MaoSecundaria }:
                AcceptEvent();
                PedidoNoConjunto?.Invoke((int)(tecla.Keycode - Key.Key0));
                break;
            case InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.Key1 and < Key.Key1 + Jogador.VagasDeConsumivel } tecla when Item?.Detalhes is Consumivel:
                AcceptEvent();
                PedidoNaVaga?.Invoke((int)(tecla.Keycode - Key.Key1));
                break;
            default:
                if (evento.IsActionPressed("ui_accept"))
                {
                    AcceptEvent();
                    Usado?.Invoke();
                }
                break;
        }
    }

    // ---- Arrastar ----

    public override Variant _GetDragData(Vector2 onde)
    {
        var item = _naVaga ?? Item?.Detalhes;
        if (item is not (Equipamento or Consumivel))
            return default;
        var icone = Estilo.IconeItem(item.ID, 2);
        icone.Position = -icone.CustomMinimumSize / 2f;
        var mao = new Control();
        mao.AddChild(icone);
        SetDragPreview(mao);
        return this;
    }

    // Na mochila cai o que está em uso: a peça, ou a escolha de uma vaga
    private bool Aceita(EspacoItem de) => de != null && de != this
        && (Vaga != null ? de.Vaga != null || de.Item?.Detalhes is Consumivel
            : Lugar is { } lugar ? de.Item?.Detalhes is Equipamento peca && peca.Cabe(lugar)
            : de.Lugar != null || de.Vaga != null);

    public override bool _CanDropData(Vector2 onde, Variant dado) => Aceita(dado.AsGodotObject() as EspacoItem);
    public override void _DropData(Vector2 onde, Variant dado) => Recebido?.Invoke(dado.AsGodotObject() as EspacoItem);

    // Enquanto se arrasta, onde a peça serve se acende
    public override void _Notification(int o)
    {
        if (o == NotificationDragBegin && (Lugar != null || Vaga != null) && Aceita(GetViewport().GuiGetDragData().AsGodotObject() as EspacoItem))
            Contorna(Estilo.Cura);
        else if (o == NotificationDragEnd)
            Contorna(HasFocus() ? Estilo.Pergaminho : _borda);
    }
}
