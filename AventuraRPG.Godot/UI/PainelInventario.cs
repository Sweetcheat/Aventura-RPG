using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  Inventário: o que o jogador tem, o que usa e o que muda se trocar. O Godot não guarda
    cópia de nada: tudo é relido do Motor a cada atualização, e cada gesto é um pedido
    ao Jogo.

    Três colunas. À esquerda, o personagem como está no mundo (Boneco), com os lugares do
    corpo em volta e os conjuntos de armas embaixo. No meio, a mochila, já em ordem. À
    direita, a peça escolhida: o que ela é, o que muda no personagem e o que se pode fazer.
    Os lugares vêm de Mundo.Lugares: um slot novo aparece sozinho.
    A janela tem sempre o mesmo tamanho: uma ficha comprida rola (roda do mouse, Page Up e
    Page Down), e os botões ficam embaixo dela, fora da rolagem.

    O mouse por cima mostra a peça; um clique a fixa, para se chegar aos botões. Enter, o
    clique duplo e o botão direito fazem a ação principal; 1, 2 e 3 põem a arma num
    conjunto, ou o consumível numa vaga; e tudo isso se arrasta. Embaixo da mochila, as
    vagas de consumível, com a tecla de cada uma. Aberto com a tecla I (abrir_inventario). */
public partial class PainelInventario : PainelJanela
{
    private const int Colunas = 5;
    private const int LinhasMinimas = 6;
    private const int AlturaDaFicha = 524; // com título e rodapé, cabe em 720
    private const int EscalaDoBoneco = 7;
    private static readonly string[] Voltas = { "idle_down", "idle_right", "idle_up", "idle_left" };

    // O que o jogador pediu: quem decide é o Motor, pelo Jogo
    public event Action<InventarioItem, Lugar> Equipado;
    public event Action<InventarioItem> Guardado;
    public event Action<int> ConjuntoPedido;
    public event Action<Consumivel> ConsumivelPedido;
    public event Action<int, int> VagaPedida; // a vaga e a escolha (Partida.DefinirConsumivel)

    private Partida _partida;
    private VBoxContainer _ladoEsquerdo, _ladoDireito;
    private Boneco _boneco;
    private Button _vira;
    private int _volta;
    private HBoxContainer _conjuntos;
    private GridContainer _grade;
    private HBoxContainer _vagas;
    private Label _ouro;
    private ScrollContainer _leitura;
    private VBoxContainer _detalhe;
    private VBoxContainer _comparacao;
    private HFlowContainer _acoes;
    private readonly List<string> _nomes = new();
    private readonly List<EspacoItem> _espacos = new();

    // O que a ficha mostra: uma peça, um lugar vazio ou uma vaga. Fixo: o mouse por cima de
    // outro espaço não o muda
    private InventarioItem _item;
    private Lugar? _lugar;
    private int? _vaga;
    private bool _fixo;
    private (InventarioItem, Lugar?, int?) _lida; // o que a ficha mostrou por último

    // Os itens do jogador (usado apenas pela validação automática em modo headless)
    public string TextoConteudo => string.Join("\n", _nomes);
    public Boneco Modelo => _boneco;

    public override void _Ready()
    {
        var conteudo = CriaJanela("Inventário", () => $"Enter ou botão direito: usar     1, 2, 3: pôr no conjunto ou na tecla rápida     Arraste para equipar     Roda ou Page Down: ler o resto     {Controles.Texto("abrir_inventario")} fechar", 1180);
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 16);
        conteudo.AddChild(linha);

        // O personagem
        var corpo = new VBoxContainer { CustomMinimumSize = new Vector2(372, 0) };
        corpo.AddThemeConstantOverride("separation", 10);
        linha.AddChild(corpo);
        var volta = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        volta.AddThemeConstantOverride("separation", 8);
        corpo.AddChild(volta);
        volta.AddChild(_ladoEsquerdo = Lateral());
        volta.AddChild(CriaPalco());
        volta.AddChild(_ladoDireito = Lateral());
        _conjuntos = new HBoxContainer();
        _conjuntos.AddThemeConstantOverride("separation", 8);
        corpo.AddChild(_conjuntos);

        // A mochila
        var mochila = new VBoxContainer();
        mochila.AddThemeConstantOverride("separation", 8);
        linha.AddChild(mochila);
        var topo = new HBoxContainer();
        topo.AddThemeConstantOverride("separation", 6);
        mochila.AddChild(topo);
        var titulo = Estilo.Rotulo("Mochila", Estilo.Latao);
        titulo.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        topo.AddChild(titulo);
        topo.AddChild(Estilo.Icone("icones_hud", 14, 2, 1));
        topo.AddChild(_ouro = Estilo.Rotulo("", Estilo.Latao));
        var rolagem = new ScrollContainer
        {
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(Colunas * (EspacoItem.Lado + 6) + 8, LinhasMinimas * (EspacoItem.Lado + 6)),
        };
        mochila.AddChild(rolagem);
        _grade = new GridContainer { Columns = Colunas };
        _grade.AddThemeConstantOverride("h_separation", 6);
        _grade.AddThemeConstantOverride("v_separation", 6);
        rolagem.AddChild(_grade);
        mochila.AddChild(_vagas = new HBoxContainer());
        _vagas.AddThemeConstantOverride("separation", 6);

        // A ficha
        var ficha = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, AlturaDaFicha) };
        var estilo = Estilo.Espaco(Estilo.LataoEscuro);
        estilo.SetContentMarginAll(14);
        ficha.AddThemeStyleboxOverride("panel", estilo);
        linha.AddChild(ficha);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        ficha.AddChild(coluna);
        // O espaço da barra é reservado: a largura do texto não muda quando ela aparece
        _leitura = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        coluna.AddChild(_leitura);
        var folga = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        folga.AddThemeConstantOverride("margin_right", 6);
        _leitura.AddChild(folga);
        var texto = new VBoxContainer();
        texto.AddThemeConstantOverride("separation", 10);
        folga.AddChild(texto);
        texto.AddChild(_detalhe = new VBoxContainer());
        _detalhe.AddThemeConstantOverride("separation", 8);
        texto.AddChild(_comparacao = new VBoxContainer());
        _comparacao.AddThemeConstantOverride("separation", 4);
        coluna.AddChild(_acoes = new HFlowContainer());
        _acoes.AddThemeConstantOverride("h_separation", 8);
        _acoes.AddThemeConstantOverride("v_separation", 8);

        // Fechado, nem a escolha nem o arrasto ficam presos
        VisibilityChanged += () =>
        {
            _fixo = false;
            _leitura.ScrollVertical = 0;
            SoltaArrasto();
        };
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!IsVisibleInTree() || !evento.IsPressed() || !evento.IsAction("ui_page_down") && !evento.IsAction("ui_page_up"))
            return;
        if (Controles.Acoes.Any(a => evento.IsAction(a.Id))) // a tecla que o jogador deu a uma ação continua dela
            return;
        _leitura.ScrollVertical += (int)_leitura.Size.Y / 2 * (evento.IsAction("ui_page_down") ? 1 : -1);
        GetViewport().SetInputAsHandled();
    }

    // O que se arrasta é um espaço da grade, que está para ser refeita
    private void SoltaArrasto()
    {
        if (GetViewport().GuiIsDragging())
            GetViewport().GuiCancelDrag();
    }

    private static VBoxContainer Lateral()
    {
        var lado = new VBoxContainer { CustomMinimumSize = new Vector2(EspacoItem.Lado, 0), Alignment = BoxContainer.AlignmentMode.Center };
        lado.AddThemeConstantOverride("separation", 8);
        return lado;
    }

    // O personagem de pé, num nicho escuro, com o botão que o vira
    private Control CriaPalco()
    {
        var nicho = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true }; // a haste comprida não sai da moldura
        nicho.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.LataoEscuro));
        var palco = new Control { CustomMinimumSize = new Vector2(0, 260), MouseFilter = MouseFilterEnum.Ignore };
        nicho.AddChild(palco);
        var sombra = Efeitos.Sombra(9f, 3f, 2f);
        sombra.ZIndex = 0;
        palco.AddChild(sombra);
        _boneco = new Boneco();
        palco.AddChild(_boneco);
        sombra.Scale = _boneco.Scale = Vector2.One * EscalaDoBoneco;
        palco.Resized += () =>
        {
            var pes = new Vector2(Mathf.Round(palco.Size.X / 2f) - 26, palco.Size.Y - 52); // a arma pende à direita
            sombra.Position = pes;
            _boneco.Position = pes - new Vector2(16, 33) * EscalaDoBoneco;
        };

        _vira = Estilo.FocoComMouse(new Button { Text = "Virar", SizeFlagsHorizontal = SizeFlags.ShrinkEnd, SizeFlagsVertical = SizeFlags.ShrinkEnd });
        _vira.Pressed += () => _boneco.Mostra(Voltas[_volta = (_volta + 1) % Voltas.Length]);
        nicho.AddChild(_vira);
        return nicho;
    }

    // Relê o estado real do Motor. Só com o painel visível: o foco do teclado vai para a
    // peça que a ficha mostra, onde ela estiver agora
    public override void Atualizar(Partida partida)
    {
        SoltaArrasto();
        _partida = partida;
        var jogador = partida.Jogador;
        // Bebida a última, o Enter seguinte não pode cair numa arma e guardá-la
        bool acabou = _item is { Quantidade: <= 0 } && jogador.Inventario.Contains(_item);
        _boneco.Veste(Figurino.De(jogador));
        _boneco.Empunha(partida.ArmaSelecionada.ID);
        _boneco.Embraca(jogador.Escudo?.ID ?? 0, false);
        _ouro.Text = $"{jogador.Ouro}";

        // O Motor mantém na lista os itens que acabaram (quantidade 0)
        var itens = jogador.Inventario.Where(ii => ii.Quantidade > 0).ToList();
        _nomes.Clear();
        _nomes.AddRange(itens.Select(ii => $"{ii.Detalhes.Nome} x{ii.Quantidade}"));
        if (!itens.Contains(_item))
            _item = null;
        if (_item == null && _lugar is { } vago)
            _item = jogador.Em(vago);
        if (_item == null && _lugar == null && _vaga == null)
            _item = itens.OrderBy(Ordem).ThenBy(ii => ii.Lugar == null).FirstOrDefault();

        _espacos.Clear();
        foreach (var pai in new Node[] { _ladoEsquerdo, _ladoDireito, _conjuntos, _grade, _vagas })
            Esvazia(pai);
        foreach (var lugar in Mundo.Lugares.Where(l => !l.NaMao))
            (lugar.Slot is Slot.Costas or Slot.Amuleto or Slot.Anel ? _ladoDireito : _ladoEsquerdo).AddChild(CriaLugar(lugar));
        _ladoDireito.Visible = _ladoDireito.GetChildCount() > 0;
        foreach (var conjunto in Mundo.Lugares.Where(l => l.NaMao).GroupBy(l => l.Conjunto).OrderBy(g => g.Key))
            _conjuntos.AddChild(CriaConjunto(conjunto.Key, conjunto));

        var guardados = itens.Where(ii => ii.Lugar == null).OrderBy(Ordem).ThenBy(ii => ii.Detalhes.ID).ToList();
        int espacos = Mathf.Max(LinhasMinimas * Colunas, Mathf.CeilToInt(guardados.Count / (float)Colunas) * Colunas);
        for (int i = 0; i < espacos; i++)
            _grade.AddChild(Cria(i < guardados.Count ? guardados[i] : null, null, i < guardados.Count ? Estilo.LataoEscuro : new Color(Estilo.LataoEscuro, 0.45f)));

        for (int vaga = 0; vaga < Jogador.VagasDeConsumivel; vaga++)
            _vagas.AddChild(CriaVaga(vaga));

        MostraFicha();
        if (acabou)
            _vira.GrabFocus();
        else if (_espacos.Find(e => _vaga != null ? e.Vaga == _vaga : e.Vaga == null && _item != null ? e.Item == _item : e.Lugar == _lugar) is { } foco)
        {
            foco.GrabFocus();
            _fixo = false; // feito o que se queria, o mouse volta a mostrar
        }
    }

    // A mochila se arruma sozinha: armas, o que se veste, o que se bebe, o que abre
    // caminho e as lembranças
    private static int Ordem(InventarioItem item) => item.Detalhes switch
    {
        Arma => 0,
        Equipamento => 1,
        Consumivel => 2,
        { Preco: 0 } => 3,
        _ => Mundo.CategoriaDe(item.Detalhes) == Categoria.Material ? 4 : 5,
    };

    private EspacoItem Cria(InventarioItem item, Lugar? lugar, Color borda)
    {
        // A silhueta: a primeira peça do Mundo que serve ali
        int silhueta = item == null && lugar is { } vazio ? Mundo.Itens.OfType<Equipamento>().First(e => e.Cabe(vazio)).ID : 0;
        return Liga(new EspacoItem(item, lugar, borda, silhueta));
    }

    private EspacoItem Liga(EspacoItem espaco)
    {
        var (item, lugar, vaga) = (espaco.Item, espaco.Lugar, espaco.Vaga);
        void Mostra(bool fixa)
        {
            _fixo = fixa;
            if (_item == item && _lugar == lugar && _vaga == vaga)
                return;
            (_item, _lugar, _vaga) = (item, lugar, vaga);
            MostraFicha();
        }
        espaco.Recebido += de => Callable.From(() =>
        {
            if (vaga is { } esta)
                PoeNaVaga(esta, de.Vaga is { } outra ? _partida.EscolhaDaVaga(outra) : de.Item.Detalhes.ID);
            else if (lugar is { } aqui)
                Equipa(de.Item, aqui);
            else if (de.Vaga is { } solta)
                PoeNaVaga(solta, 0);
            else
                Guardado?.Invoke(de.Item);
        }).CallDeferred(); // depois do arrasto: a grade é refeita
        if (item == null && lugar == null && vaga == null)
            return espaco;

        _espacos.Add(espaco);
        espaco.FocusEntered += () => Mostra(_fixo);
        espaco.Escolhido += () => Mostra(true);
        espaco.Apontado += () =>
        {
            if (!_fixo && !GetViewport().GuiIsDragging())
                espaco.GrabFocus();
        };
        espaco.Usado += () =>
        {
            if ((vaga is { } v ? AcoesDaVaga(v) : Acoes(item)).Select(a => a.Fazer).FirstOrDefault() is { } fazer)
                fazer();
        };
        espaco.PedidoNaVaga += v => VagaPedida?.Invoke(v, item.Detalhes.ID); // a ficha continua na poção
        espaco.PedidoNoConjunto += conjunto =>
        {
            var destino = new Lugar(((Equipamento)item.Detalhes).Slot, conjunto);
            if (((Equipamento)item.Detalhes).Cabe(destino) && item.Lugar != destino)
                Equipa(item, destino);
        };
        return espaco;
    }

    private Control CriaLugar(Lugar lugar)
    {
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 2);
        var nome = Estilo.Rotulo(Nome(lugar.Slot), Estilo.TextoSuave);
        nome.HorizontalAlignment = HorizontalAlignment.Center;
        coluna.AddChild(nome);
        coluna.AddChild(Cria(_partida.Jogador.Em(lugar), lugar, Estilo.Latao));
        return coluna;
    }

    public static string Nome(Slot slot) => slot switch
    {
        Slot.Cabeca => "Cabeça",
        Slot.Torso => "Corpo",
        Slot.Maos => "Mãos",
        Slot.Pes => "Pés",
        Slot.Costas => "Costas",
        Slot.MaoPrincipal => "Arma",
        Slot.MaoSecundaria => "Outra mão",
        Slot.Amuleto => "Amuleto",
        _ => "Anel",
    };

    // A placa de um conjunto: o que está em uso tem a moldura acesa; o outro, o botão que
    // passa a usá-lo
    private Control CriaConjunto(int numero, IEnumerable<Lugar> lugares)
    {
        bool ativo = numero == _partida.Jogador.ConjuntoAtivo;
        var placa = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var estilo = Estilo.Espaco(ativo ? Estilo.Latao : Estilo.LataoEscuro);
        if (ativo)
            estilo.BgColor = new Color("3a2a17");
        estilo.SetContentMarginAll(4);
        placa.AddThemeStyleboxOverride("panel", estilo);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 6);
        placa.AddChild(coluna);
        var titulo = Estilo.Rotulo($"Conjunto {numero}", ativo ? Estilo.Latao : Estilo.TextoSuave);
        coluna.AddChild(titulo);
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 4);
        coluna.AddChild(linha);
        foreach (var lugar in lugares)
        {
            var espaco = Cria(_partida.Jogador.Em(lugar), lugar, ativo ? Estilo.Latao : Estilo.LataoEscuro);
            espaco.CustomMinimumSize = new Vector2(EspacoItem.LadoNoConjunto, EspacoItem.LadoNoConjunto);
            linha.AddChild(espaco);
        }
        if (ativo)
        {
            var emUso = Estilo.Rotulo("Em uso", Estilo.Latao);
            emUso.HorizontalAlignment = HorizontalAlignment.Center;
            emUso.SizeFlagsVertical = SizeFlags.ExpandFill;
            emUso.VerticalAlignment = VerticalAlignment.Center;
            coluna.AddChild(emUso);
        }
        else
        {
            var usar = Estilo.FocoComMouse(new Button { Text = $"Usar ({Controles.Texto($"conjunto_{numero}")})", ClipText = true });
            Estilo.Habilita(usar, _partida.Pronto(numero));
            usar.Pressed += () => ConjuntoPedido?.Invoke(numero);
            coluna.AddChild(usar);
        }
        return placa;
    }

    // Uma vaga de consumível: o espaço, a tecla e o que está nela
    private Control CriaVaga(int vaga)
    {
        var linha = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        linha.AddThemeConstantOverride("separation", 8);
        var item = _partida.ConsumivelDaVaga(vaga);
        linha.AddChild(Liga(EspacoItem.DaVaga(vaga, item, item == null ? 0 : _partida.Quantidade(item))));
        var textos = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        textos.AddThemeConstantOverride("separation", 2);
        textos.AddChild(Estilo.Rotulo(NomeDaVaga(vaga), Estilo.Latao));
        textos.AddChild(Estilo.Rotulo(_partida.EscolhaDaVaga(vaga) switch { 0 => _partida.VagaIntocada(vaga) ? "Livre" : "Vazia", Jogador.MelhorCura => "Automática", _ => "Fixa" }, Estilo.TextoSuave));
        linha.AddChild(textos);
        return linha;
    }

    private static string NomeDaVaga(int vaga) => $"Tecla {Controles.Texto(Controles.Consumiveis[vaga])}";

    // ---- A ficha ----

    // Depois de equipar, a ficha segue a peça
    private void Equipa(InventarioItem item, Lugar lugar)
    {
        (_item, _lugar, _vaga) = (item, null, null);
        Equipado?.Invoke(item, lugar);
    }

    // E, mexida uma vaga, fica nela
    private void PoeNaVaga(int vaga, int escolha)
    {
        (_item, _lugar, _vaga) = (null, null, vaga);
        VagaPedida?.Invoke(vaga, escolha);
    }

    // O que se pode fazer com uma vaga: usar o que está nela, como a tecla faria; escolher
    // outra coisa (primeiro o que ainda não está na outra vaga); ou esvaziá-la
    private List<(string Texto, Lugar? Onde, Action Fazer)> AcoesDaVaga(int vaga)
    {
        var acoes = new List<(string, Lugar?, Action)>();
        int escolha = _partida.EscolhaDaVaga(vaga);
        if (_partida.ConsumivelDaVaga(vaga) is { } usa)
            acoes.Add((Verbo(usa), null, () => ConsumivelPedido?.Invoke(usa)));
        bool NaOutra(int id) => Enumerable.Range(0, Jogador.VagasDeConsumivel).Any(v => _partida.EscolhaDaVaga(v) == id);
        foreach (var item in _partida.Jogador.Inventario.Where(ii => ii.Quantidade > 0).Select(ii => ii.Detalhes).OfType<Consumivel>().Where(i => i.ID != escolha).OrderBy(i => NaOutra(i.ID)).ThenBy(i => i.ID))
            acoes.Add(($"Pôr {item.Nome}", null, () => PoeNaVaga(vaga, item.ID)));
        if (escolha != Jogador.MelhorCura)
            acoes.Add(("Deixar automática", null, () => PoeNaVaga(vaga, Jogador.MelhorCura)));
        if (escolha != 0 || _partida.VagaIntocada(vaga))
            acoes.Add((escolha != 0 ? "Esvaziar" : "Manter vazia", null, () => PoeNaVaga(vaga, 0)));
        return acoes;
    }

    private static string Verbo(Consumivel item) => item is PocaoCura or PocaoMana ? "Beber" : "Usar";

    // O que se pode fazer com a peça; a primeira é a ação principal. Onde: o lugar que a
    // ação mudaria, para comparar
    private List<(string Texto, Lugar? Onde, Action Fazer)> Acoes(InventarioItem item)
    {
        var acoes = new List<(string, Lugar?, Action)>();
        if (item?.Detalhes is Consumivel consumivel)
        {
            acoes.Add((Verbo(consumivel), null, () => ConsumivelPedido?.Invoke(consumivel)));
            for (int i = 0; i < Jogador.VagasDeConsumivel; i++)
            {
                int vaga = i;
                bool nela = _partida.EscolhaDaVaga(vaga) == consumivel.ID;
                acoes.Add(($"{(nela ? "Tirar da" : "Pôr na")} tecla {Controles.Texto(Controles.Consumiveis[vaga])}", null, () => VagaPedida?.Invoke(vaga, nela ? 0 : consumivel.ID)));
            }
        }
        if (item?.Detalhes is not Equipamento peca)
            return acoes;

        if (item.Lugar is { NaMao: true } mao && mao.Conjunto != _partida.Jogador.ConjuntoAtivo && _partida.Pronto(mao.Conjunto))
            acoes.Add(("Usar agora", null, () => ConjuntoPedido?.Invoke(mao.Conjunto)));
        var padrao = _partida.LugarPadrao(peca);
        foreach (var lugar in Mundo.Lugares.Where(peca.Cabe).Where(l => l != item.Lugar).OrderBy(l => l != padrao))
            acoes.Add((lugar.NaMao ? $"Pôr no conjunto {lugar.Conjunto}" : lugar.Slot is Slot.Anel or Slot.Amuleto ? "Usar" : "Vestir", lugar, () => Equipa(item, lugar)));
        if (item.Lugar != null)
        {
            var guardar = (item.Lugar.Value.NaMao ? "Guardar" : "Tirar", (Lugar?)null, (Action)(() => Guardado?.Invoke(item)));
            // Vestida ou na mão, o gesto que a pôs a tira
            acoes.Insert(item.Lugar.Value is { NaMao: true } l && l.Conjunto != _partida.Jogador.ConjuntoAtivo ? acoes.Count : 0, guardar);
        }
        return acoes;
    }

    private void MostraFicha()
    {
        // Outra peça se lê do começo; a mesma, relida, fica onde estava
        var agora = (_item, _item == null ? _lugar : null, _vaga);
        if (agora != _lida)
            _leitura.ScrollVertical = 0;
        _lida = agora;
        Esvazia(_detalhe);
        Esvazia(_acoes);
        Esvazia(_comparacao);
        if (_vaga is { } vaga)
        {
            _detalhe.AddChild(Estilo.Rotulo(NomeDaVaga(vaga), Estilo.Latao));
            var usa = _partida.ConsumivelDaVaga(vaga);
            int escolha = _partida.EscolhaDaVaga(vaga);
            Paragrafo(escolha switch
            {
                0 when _partida.VagaIntocada(vaga) => "Livre: a primeira poção de mana que você ganhar vem para cá. Escolha o que esta tecla usa, ou arraste um consumível da mochila até aqui.",
                0 => "Vazia, porque você quis assim: nada entra aqui sozinho. Escolha o que esta tecla usa, ou arraste um consumível da mochila até aqui.",
                Jogador.MelhorCura => "Automática: bebe a poção de cura mais fraca que baste para o que falta de vida ou, se nenhuma basta, a mais forte.",
                _ => $"{usa.Nome}: {(_partida.Quantidade(usa) is > 0 and var quantas ? $"você tem {quantas}." : "acabou. A escolha fica, à espera da próxima.")}",
            }, Estilo.Pergaminho);
            if (escolha > 0)
                Paragrafo(Descricao(_partida, usa), Estilo.TextoSuave);
            bool cedo = usa != null && _partida.RecargaDe(usa) > 0;
            if (cedo)
                Paragrafo(Espera(usa), Estilo.Latao);
            var daVaga = AcoesDaVaga(vaga);
            foreach (var (texto, _, fazer) in daVaga)
            {
                var botao = Estilo.FocoComMouse(new Button { Text = texto });
                if (usa != null && fazer == daVaga[0].Fazer && (cedo || _partida.Quantidade(usa) == 0)) // apagado, e o Motor recusa
                    botao.Modulate = new Color(1f, 1f, 1f, 0.5f);
                botao.Pressed += fazer;
                _acoes.AddChild(botao);
            }
            return;
        }
        if (_item == null)
        {
            if (_lugar is not { } vago)
            {
                _detalhe.AddChild(Estilo.Rotulo("Inventário vazio.", Estilo.TextoSuave));
                return;
            }
            _detalhe.AddChild(Estilo.Rotulo(Nome(vago.Slot) + (vago.NaMao ? $", conjunto {vago.Conjunto}" : ""), Estilo.Latao));
            Paragrafo(vago.Slot == Slot.MaoPrincipal && vago.Conjunto == _partida.Jogador.ConjuntoAtivo ? "Mãos vazias: ainda batem, mas pouco." : "Nada aqui.", Estilo.Pergaminho);
            var servem = _partida.Jogador.Inventario.Where(ii => ii.Quantidade > 0 && ii.Detalhes is Equipamento e && e.Cabe(vago)).Select(ii => ii.Detalhes.Nome).Distinct().ToList();
            Paragrafo(servem.Count > 0 ? "Você tem: " + string.Join(", ", servem) + "." : "Você não tem nada que sirva.", Estilo.TextoSuave);
            return;
        }

        var item = _item.Detalhes;
        var topo = new HBoxContainer();
        topo.AddThemeConstantOverride("separation", 12);
        _detalhe.AddChild(topo);
        topo.AddChild(Estilo.IconeItem(item.ID, 2));
        var titulos = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        topo.AddChild(titulos);
        var nome = Estilo.Rotulo(item.Nome, Estilo.Latao);
        nome.AutowrapMode = TextServer.AutowrapMode.Word;
        titulos.AddChild(nome);
        titulos.AddChild(Estilo.Rotulo(Estado(_item), Estilo.TextoSuave));
        Paragrafo(Descricao(_partida, item), Estilo.Pergaminho);

        if (item is Equipamento exigente && Exigencia(_partida.Jogador, exigente) is { } exige)
            Paragrafo(exige, _partida.Jogador.PodeUsar(exigente) ? Estilo.TextoSuave : Estilo.Dano);
        if (item is Equipamento && _partida.EquipamentoTravado)
            Paragrafo(Partida.AvisoDaTrava, Estilo.Latao);

        bool espera = item is Consumivel usado && _partida.RecargaDe(usado) > 0;
        if (espera)
            Paragrafo(Espera((Consumivel)item), Estilo.Latao);

        var acoes = Acoes(_item);
        if (item is Equipamento)
            Compara(acoes.Where(a => a.Onde != null).Select(a => a.Onde).FirstOrDefault());
        foreach (var (texto, onde, fazer) in acoes)
        {
            var botao = Estilo.FocoComMouse(new Button { Text = texto });
            if (onde != null)
            {
                botao.FocusEntered += () => Compara(onde);
                if (!_partida.Jogador.PodeUsar((Equipamento)item)) // apagado, mas com foco: quem recusa e explica é o Motor
                    botao.Modulate = new Color(1f, 1f, 1f, 0.5f);
            }
            if (espera && fazer == acoes[0].Fazer) // beber: apagado, e o Motor recusa
                botao.Modulate = new Color(1f, 1f, 1f, 0.5f);
            botao.Pressed += fazer;
            _acoes.AddChild(botao);
        }

        void Paragrafo(string texto, Color cor)
        {
            var rotulo = Estilo.Rotulo(texto, cor);
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            _detalhe.AddChild(rotulo);
        }
    }

    private string Espera(Consumivel item) => $"Ainda é cedo: a próxima, só daqui a {Math.Ceiling(_partida.RecargaDe(item))} s de jogo.";

    private string Estado(InventarioItem item) => item.Lugar switch
    {
        null when item.Detalhes is Equipamento => "Na mochila",
        null => $"Quantidade: {item.Quantidade}",
        { NaMao: false } => "Em uso",
        { } lugar => $"Conjunto {lugar.Conjunto}" + (lugar.Conjunto == _partida.Jogador.ConjuntoAtivo ? ", em uso" : ""),
    };

    // Como o personagem fica: com a peça no lugar dado ou, em uso, como está
    private void Compara(Lugar? onde)
    {
        Esvazia(_comparacao);
        var jogador = _partida.Jogador;
        var peca = (Equipamento)_item.Detalhes;
        if (_item.Lugar is { NaMao: true } mao && mao.Conjunto != jogador.ConjuntoAtivo)
        {
            Titulo($"Você: conjunto {jogador.ConjuntoAtivo} > conjunto {mao.Conjunto}");
            _comparacao.AddChild(Comparacao.Tabela(jogador.Estatisticas, jogador.EstatisticasDo(mao.Conjunto)));
        }
        else if (_item.Lugar != null || onde is not { } lugar)
        {
            Titulo("Você, agora");
            _comparacao.AddChild(Comparacao.Tabela(jogador.Estatisticas));
        }
        else
        {
            var sai = jogador.Disputados(peca, lugar).Select(ii => ii.Detalhes.Nome).ToList();
            if (jogador.Em(lugar) is { } ocupante)
                sai.Insert(0, ocupante.Detalhes.Nome);
            string troca = sai.Count > 0 ? string.Join(" e ", sai) : lugar.Slot == Slot.MaoPrincipal ? "mãos vazias" : "nada";
            Titulo((lugar.NaMao ? $"Você, no conjunto {lugar.Conjunto}" : "Você") + $", em troca de: {troca}");
            var (antes, depois) = jogador.Compara(peca, lugar);
            _comparacao.AddChild(Comparacao.Tabela(antes, depois));
        }

        void Titulo(string texto)
        {
            var rotulo = Estilo.Rotulo(texto, Estilo.Latao);
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            _comparacao.AddChild(rotulo);
        }
    }

    // O que a peça pede de quem a usa, com o que ele já tem (nulo: nada)
    public static string Exigencia(Jogador jogador, Equipamento peca)
    {
        var pede = jogador.Requisitos(peca).ToList();
        return pede.Count == 0 ? null : "Exige " + string.Join(" e ", pede.Select(r => $"{r.Nome} {r.Exige}" + (r.Tem < r.Exige ? $" (você tem {r.Tem})" : ""))) + ".";
    }

    // O que o item é, lido dos dados do Motor. O que ele faz pelo personagem, com os
    // atributos dele, é da Comparacao
    public static string Descricao(Partida partida, Item item)
    {
        if (item is Arma arma)
        {
            string arco = arma is Cajado c ? $"\nConjurar leva {c.Puxada:0.0#} s, a {c.Passo * 100:0}% do passo. O dardo não gasta mana, devolve um pouco ao acertar e procura quem está à frente. Segurar {Controles.Texto("bloquear")} segura a mira." + (c.Feitico != 0 ? $" Dano dos feitiços: {c.Feitico:+0;-0}%." : "")
                : arma is not Arco a ? "" : $"\nPuxar a corda leva {a.Puxada:0.0#} s, a {a.Passo * 100:0}% do passo; {(a.Firme ? "um golpe sofrido não a tira dos dedos" : "um golpe sofrido a desfaz")}. Segurar {Controles.Texto("bloquear")} segura a mira. As flechas não acabam.";
            string escala = string.Join(" e ", new[] { (arma.EscalaForca, "Força"), (arma.EscalaAgilidade, "Agilidade"), (arma.EscalaInteligencia, "Inteligência") }
                .Where(e => e.Item1 > 0).Select(e => $"{e.Item2} (+{e.Item1}%)"));
            return $"A arma: dano {(arma.TipoDeDano == TipoDeDano.Arcano ? "arcano " : "")}{arma.DanoMinimo} a {arma.DanoMaximo}, um golpe a cada {arma.Intervalo:0.0#} s{(arma.BonusCritico != 0 ? $", crítico {arma.BonusCritico:+0;-0}%" : "")}, até {arma.AlvosMaximos} {(arma.AlvosMaximos == 1 ? "inimigo" : "inimigos")} por golpe."
                + (arma.DuasMaos ? " Ocupa as duas mãos." : "") + $"{arco}\nCada ponto conta: {escala}.";
        }
        if (item is Escudo escudo)
            return $"Erguido (segure {Controles.Texto("bloquear")}), segura {escudo.Fisico}% do golpe físico e {escudo.Magico}% de som e luz, só pela frente: {escudo.Angulo} graus. Cada carga de fôlego segura {escudo.Sustento} de dano; sem fôlego, a guarda se rompe."
                + $"\nCom ele erguido, anda-se a {escudo.Passo * 100:0}% do passo; depois de um golpe seu, volta em {escudo.Abertura:0.0#} s."
                + (escudo.Ritmo != 0 ? $" Ritmo dos golpes: {escudo.Ritmo:+0;-0}%." : "") + " Pede uma arma de uma mão.";
        if (item is Armadura { Slot: Slot.Anel or Slot.Amuleto } joia)
        {
            string soma = string.Join(", ", new[] { (joia.Forca, " de Força"), (joia.Agilidade, " de Agilidade"), (joia.Vigor, " de Vigor"), (joia.Inteligencia, " de Inteligência"), (joia.Protecao, " de proteção"), (joia.Vida, " de vida máxima"), (joia.Mana, " de mana máxima"),
                (joia.Ritmo, "% de ritmo"), (joia.Critico, "% de crítico"), (joia.Cura, "% de cura das poções") }.Where(b => b.Item1 != 0).Select(b => $"{b.Item1:+0;-0}{b.Item2}"));
            return (item.Descricao != null ? item.Descricao + "\n" : "") + $"Enquanto se usa: {soma}.";
        }
        if (item is Armadura armadura)
            return (item.Descricao != null ? item.Descricao + "\n" : "") + $"Cada golpe fere {armadura.Protecao} a menos (um terço sempre passa)."
                + (armadura.Ritmo != 0 ? $" Ritmo dos golpes: {armadura.Ritmo:+0;-0}%." : "")
                + (armadura.Critico != 0 ? $" Chance de crítico: {armadura.Critico:+0;-0}%." : "")
                + (armadura.Vida != 0 ? $" Vida máxima: {armadura.Vida:+0;-0}." : "")
                + (armadura.Mana != 0 ? $" Mana máxima: {armadura.Mana:+0;-0}." : "")
                + (armadura.Feitico != 0 ? $" Dano dos feitiços: {armadura.Feitico:+0;-0}%." : "")
                + (armadura.Retorno != 0 ? $" Mana que os dardos devolvem: {armadura.Retorno:+0;-0}%." : "")
                + (armadura.Resguardo != 0 ? $" Som e luz ferem mais {armadura.Resguardo} a menos, mesmo os que atravessam armadura. Não apara cuspe." : " Não apara cuspe nem som.");
        if (item.Descricao != null)
            return item.Descricao;
        if (item is PocaoCura pocao)
            return $"Recupera {partida.Jogador.CuraCom(pocao)} de vida{(pocao.Folego > 0 ? $" e {pocao.Folego} de fôlego" : "")}. Cresce com o nível{(partida.Jogador.Cura != 0 ? $"; {partida.Jogador.Cura:+0;-0}% pelas joias" : "")}. Entre uma poção e outra, {partida.EsperaDaPocao:0.#} s.";

        if (item is PocaoMana mana)
            return $"Recupera {partida.Jogador.ManaCom(mana)} de mana. Cresce com o nível, e não com a Inteligência. Entre uma poção de mana e outra, {partida.EsperaDaPocaoDeMana:0.#} s; as de cura não contam.";

        var local = Mundo.Locais.FirstOrDefault(l => l.ItemNecessarioEntrar?.ID == item.ID);
        if (local != null)
            return $"Abre o caminho: {local.Nome}.";
        var quest = Mundo.Quests.FirstOrDefault(q => !partida.Jogador.QuestEstaCompletada(q) && q.QuestCompletadaItem.Any(qci => qci.Detalhes.ID == item.ID));
        if (quest != null)
            return $"Pedido em: {quest.Nome}. Os mercadores pagam {item.Preco}.";
        if (Mundo.CategoriaDe(item) == Categoria.Material)
        {
            var usos = partida.ReceitasConhecidas.Where(r => r.Ingredientes.Any(i => i.Detalhes == item)).Select(r => r.Resultado.Nome).ToList();
            return $"Material de oficina. {(usos.Count > 0 ? "Serve para: " + string.Join(", ", usos) : "Algum artesão saberá o que fazer com isto")}. Os mercadores pagam {item.Preco}.";
        }
        return $"Lembrança de uma caçada. Os mercadores pagam {item.Preco}.";
    }
}
