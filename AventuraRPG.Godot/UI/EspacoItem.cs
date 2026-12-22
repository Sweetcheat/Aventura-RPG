using System;
using Godot;
using Motor;

/*  Um espaço do inventário: da mochila (Lugar nulo) ou do corpo. Mostra a peça ou, no
    corpo, a silhueta do que serve ali. Recebe o foco, o clique e o que se arrasta; o que
    fazer com isso é do PainelInventario. */
public partial class EspacoItem : PanelContainer
{
    public const int Lado = 60;

    public InventarioItem Item { get; }
    public Lugar? Lugar { get; }

    public event Action Apontado;                 // o mouse passa (parado, ele não rouba o foco do teclado)
    public event Action Escolhido;                // clique
    public event Action Usado;                    // Enter, clique duplo ou botão direito
    public event Action<int> PedidoNoConjunto;    // as teclas 1, 2...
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
        {
            var canto = Estilo.Rotulo($"{item.Quantidade}", Estilo.Pergaminho);
            canto.HorizontalAlignment = HorizontalAlignment.Right;
            canto.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            canto.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(canto);
        }
        FocusEntered += () => Contorna(Estilo.Pergaminho);
        FocusExited += () => Contorna(_borda);
    }

    private void Contorna(Color cor) => AddThemeStyleboxOverride("panel", Estilo.Espaco(cor));

    public override void _GuiInput(InputEvent evento)
    {
        if (Item == null && Lugar == null)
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
        if (Item?.Detalhes is not Equipamento)
            return default;
        var icone = Estilo.IconeItem(Item.Detalhes.ID, 2);
        icone.Position = -icone.CustomMinimumSize / 2f;
        var mao = new Control();
        mao.AddChild(icone);
        SetDragPreview(mao);
        return this;
    }

    private bool Aceita(EspacoItem de) => de?.Item != null && de != this
        && (Lugar is { } lugar ? ((Equipamento)de.Item.Detalhes).Cabe(lugar) : de.Lugar != null);

    public override bool _CanDropData(Vector2 onde, Variant dado) => Aceita(dado.AsGodotObject() as EspacoItem);
    public override void _DropData(Vector2 onde, Variant dado) => Recebido?.Invoke(dado.AsGodotObject() as EspacoItem);

    // Enquanto se arrasta, onde a peça serve se acende
    public override void _Notification(int o)
    {
        if (o == NotificationDragBegin && Lugar != null && Aceita(GetViewport().GuiGetDragData().AsGodotObject() as EspacoItem))
            Contorna(Estilo.Cura);
        else if (o == NotificationDragEnd)
            Contorna(HasFocus() ? Estilo.Pergaminho : _borda);
    }
}
