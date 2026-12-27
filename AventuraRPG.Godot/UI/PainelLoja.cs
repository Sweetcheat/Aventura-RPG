using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Loja: o que o mercador do Local (Local.Loja, do Motor) vende, compra e faz.
   Cada linha é um pedido ao Jogo, que chama a Partida; preços e regras são do
   Motor. Aberta com E perto do mercador. A altura é a das linhas que há ao abrir, e a descrição
   fica ao lado da lista: o mouse chega a ela sem passar por outra linha. */
public partial class PainelLoja : PainelJanela
{
    public event Action<Item> Comprado;
    public event Action Vendido;
    public event Action<Item, int> Avulso; // uma venda de propósito, item a item
    public event Action<Oficina> OficinaPedida;
    public event Action Redistribuido;
    public event Action<Habilidade> Aprendido;

    // Com quem se negocia, onde há mais de um (nulo: o mercador do Local)
    public Loja Loja { get; set; }

    private Label _titulo;
    private Label _ouro;
    private VBoxContainer _lista;
    private ScrollContainer _rolagem;
    private Label _descricao;
    private Label _resposta;
    private int _foco;
    private const int AlturaDaLinha = 46, MinimoDeLinhas = 5, LinhasAVista = 9, AlturaDoResto = 170; // nove linhas: 584, e cabe em 720
    private bool _medida; // a altura se decide uma vez a cada visita
    // O que se vende avulso nesta visita: uma linha esgotada fica, e o foco não escorrega
    private readonly List<Item> _avulsos = new();
    private readonly Dictionary<int, int> _quantos = new();

    // O que o mercador respondeu ao último pedido (mensagem do Motor)
    public string Resposta
    {
        get => _resposta.Text;
        set => _resposta.Text = string.Join(' ', value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    public override void _Ready()
    {
        var conteudo = CriaJanela("Loja", () => $"Setas e Enter, ou mouse: negociar     {Controles.Texto("interagir")} ou Esc fechar     Page Down: ler o resto", 960, LinhasAVista * AlturaDaLinha + AlturaDoResto);
        var topo = new HBoxContainer();
        topo.AddThemeConstantOverride("separation", 6);
        conteudo.AddChild(topo);
        _titulo = Estilo.Rotulo("", Estilo.Pergaminho);
        _titulo.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        topo.AddChild(_titulo);
        topo.AddChild(Estilo.Icone("icones_hud", 14, 2, 1));
        _ouro = Estilo.Rotulo("", Estilo.Latao);
        topo.AddChild(_ouro);

        _lista = new VBoxContainer();
        _lista.AddThemeConstantOverride("separation", 6);
        _lista.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // Quem vende e ensina tem mais linhas do que cabem: a lista rola
        _rolagem = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _rolagem.AddChild(_lista);
        var colunas = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        colunas.AddThemeConstantOverride("separation", 16);
        conteudo.AddChild(colunas);
        colunas.AddChild(_rolagem);
        // O que faz o item em foco
        var direita = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        colunas.AddChild(direita);
        CriaLeitura(direita, 6).AddChild(_descricao = Estilo.Rotulo("", Estilo.TextoSuave));
        // O que o mercador respondeu, até o próximo pedido: duas linhas, sempre reservadas
        conteudo.AddChild(_resposta = Estilo.Rotulo("", Estilo.Cura));
        _resposta.CustomMinimumSize = new Vector2(0, 40);
        _resposta.AutowrapMode = _descricao.AutowrapMode = TextServer.AutowrapMode.Word;
        VisibilityChanged += () => _medida &= Visible;
    }

    public override void Atualizar(Partida partida)
    {
        var jogador = partida.Jogador;
        var loja = jogador.LocalAtual.Lojas.Contains(Loja) ? Loja : jogador.LocalAtual.Loja;
        Esvazia(_lista);
        if (loja == null)
            return;

        Cabeca.Text = loja.Itens.Count > 0 ? "Loja" : "Treino";
        _titulo.Text = loja.Mercador;
        _ouro.Text = $"{jogador.Ouro}";

        // Vestida, ou na mão no conjunto em uso
        string Resumo(Equipamento peca)
        {
            var (antes, depois) = jogador.Compara(peca, partida.LugarPadrao(peca));
            string exige = PainelInventario.Exigencia(jogador, peca);
            return (exige != null ? exige + "\n" : "") + Comparacao.Resumo(antes, depois);
        }
        int Tem(Item item) => jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == item.ID)?.Quantidade ?? 0;
        foreach (var item in loja.Itens)
        {
            bool unico = Partida.EhEquipamento(item) && Tem(item) > 0;
            Linha(item, unico ? $"{item.Nome}: você já tem" : Partida.EhEquipamento(item) ? $"Comprar {item.Nome}" : $"Comprar {item.Nome}  (tem {Tem(item)})", $"-{item.Preco}",
                !unico && jogador.Ouro >= item.Preco, PainelInventario.Descricao(partida, item) + (item is Equipamento peca && !unico ? "\n" + Resumo(peca) : ""), () => Comprado?.Invoke(item));
        }
        // Só aparece a quem já conversou com o artesão
        if (loja.Oficina is { } oficina && jogador.Fez(oficina.FeitoDoArtesao))
            Linha(null, $"{oficina.Nome}: fabricar", "", true, "Consulte as receitas: o que cada uma pede, o que falta e o que sai.", () => OficinaPedida?.Invoke(oficina));
        foreach (var h in loja.Ensina)
        {
            string impede = partida.ImpedeAprender(h);
            int preco = partida.PrecoDe(h);
            string custa = h.Mana > 0 ? $" Gasta {h.Mana} de mana." : "";
            string pede = h.Arma is { } tipo ? $"Pede: {Partida.NomeDoTipo(tipo)}." : "Serve com qualquer arma.";
            Linha(null, jogador.Sabe(h) ? $"{h.Nome}: você já sabe" : $"Aprender {h.Nome}", jogador.Sabe(h) ? "" : preco == 0 ? "de graça" : $"-{preco}",
                impede == null, $"{h.Descricao}\n{h.Quando}\n{pede}{custa} {h.Sinergia}.", () => Aprendido?.Invoke(h), h);
        }
        if (loja.RedistribuiPontos)
            Linha(null, "Redistribuir os pontos de atributo", partida.PrecoRedistribuicao == 0 && jogador.PontosDistribuidos > 0 ? "de graça" : $"-{partida.PrecoRedistribuicao}",
                jogador.PontosDistribuidos > 0 && jogador.Ouro >= partida.PrecoRedistribuicao, $"Devolve todos os pontos gastos, para distribuir de novo (tecla {Controles.Texto("abrir_personagem")}).\n{(partida.PrecoRedistribuicao == 0 ? "Uma vez de graça: a Inteligência chegou depois de você ter escolhido." : "O preço cresce com o nível.")}", () => Redistribuido?.Invoke());
        if (loja.CompraLembrancas)
        {
            // Uma linha só, sempre presente: o foco não escorrega para uma compra
            string Quantos(Item item) => $"{jogador.QuantidadeVendavel(item)} {(jogador.QuantidadeVendavel(item) == 1 ? item.Nome : item.NomePlural)}";
            var vendaveis = jogador.Lembrancas.Select(Quantos).ToList();
            var materiais = jogador.Inventario.Select(ii => ii.Detalhes).Distinct().Where(i => Mundo.CategoriaDe(i) == Categoria.Material && jogador.QuantidadeVendavel(i) > 0).ToList();
            Linha(null, "Vender lembranças de caça", $"+{jogador.ValorDasLembrancas}", vendaveis.Count > 0,
                (vendaveis.Count > 0 ? string.Join(", ", vendaveis) + "." : "Nada para vender de uma vez.")
                + (materiais.Count > 0 ? "\nFicam com você, porque servem às oficinas: " + string.Join(", ", materiais.Select(Quantos)) + "." : ""), () => Vendido?.Invoke());

            _avulsos.AddRange(materiais.Except(_avulsos).OrderBy(i => i.ID).ToList());
            foreach (var item in _avulsos)
                LinhaAvulsa(partida, item);
        }

        _descricao.Text = "";
        // O foco continua na mesma linha depois de um pedido, e a lista onde estava: as linhas
        // acabam de nascer, ainda sem lugar, e segui-las a levaria ao topo
        var linhas = _lista.GetChildren().OfType<Button>().ToList();
        if (!_medida)
        {
            _medida = true;
            _rolagem.ScrollVertical = 0;
            _rolagem.CustomMinimumSize = new Vector2(540, 0);
            FixaAltura(Mathf.Clamp(linhas.Count, MinimoDeLinhas, LinhasAVista) * AlturaDaLinha + AlturaDoResto);
        }
        _rolagem.FollowFocus = false;
        if (linhas.Count > 0)
            linhas[Mathf.Clamp(_foco, 0, linhas.Count - 1)].GrabFocus();
        _rolagem.FollowFocus = true;
    }

    // Um material, na quantidade escolhida para os lados (antes de uma, todas)
    private void LinhaAvulsa(Partida partida, Item item)
    {
        int pode = partida.Jogador.QuantidadeVendavel(item);
        int quantos = Math.Clamp(_quantos.GetValueOrDefault(item.ID, 1), 1, Math.Max(1, pode));
        _quantos[item.ID] = quantos;
        var botao = Linha(item, pode == 0 ? $"{item.Nome}: {(partida.Quantidade(item) > 0 ? "o resto é de uma quest" : "acabou")}" : $"Vender {quantos} de {pode}: {item.Nome}", pode == 0 ? "" : $"+{quantos * item.Preco}", pode > 0,
            PainelInventario.Descricao(partida, item) + (pode > 1 ? "\nPara os lados: quantos vender." : ""), () =>
            {
                _quantos.Remove(item.ID); // a próxima venda começa de um: insistir não leva o resto
                Avulso?.Invoke(item, quantos);
            });
        botao.GuiInput += evento =>
        {
            int passo = evento.IsActionPressed("ui_right", true) ? 1 : evento.IsActionPressed("ui_left", true) ? -1 : 0;
            if (passo == 0 || pode == 0)
                return;
            botao.AcceptEvent();
            _quantos[item.ID] = quantos + passo < 1 ? pode : quantos + passo > pode ? 1 : quantos + passo;
            Atualizar(partida);
        };
    }

    // Uma linha apagada ainda recebe o foco: as setas percorrem a lista toda
    private Button Linha(Item item, string texto, string preco, bool podeUsar, string descricao, Action aoUsar, Habilidade habilidade = null)
    {
        int indice = _lista.GetChildren().OfType<Button>().Count();
        var botao = Estilo.FocoComMouse(new Button { CustomMinimumSize = new Vector2(0, AlturaDaLinha - 6), Modulate = new Color(1f, 1f, 1f, podeUsar ? 1f : 0.5f) });
        var linha = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        linha.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        linha.OffsetLeft = 10;
        linha.OffsetRight = -10;
        linha.AddThemeConstantOverride("separation", 10);
        botao.AddChild(linha);
        linha.AddChild(item != null ? Estilo.IconeItem(item.ID, 1) : habilidade != null ? Estilo.Icone("habilidades", 24, habilidade.ID - 1, 1) : new Control { CustomMinimumSize = new Vector2(24, 24), MouseFilter = MouseFilterEnum.Ignore });
        var nome = Estilo.Rotulo(texto, Estilo.Pergaminho);
        nome.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        linha.AddChild(nome);
        linha.AddChild(Estilo.Rotulo(preco, preco.StartsWith('+') ? Estilo.Cura : Estilo.Latao));
        botao.FocusEntered += () =>
        {
            if (_foco != indice)
                Leitura.ScrollVertical = 0; // outra linha se lê do começo
            _foco = indice;
            _descricao.Text = descricao;
        };
        botao.Pressed += aoUsar; // sem ouro, quem recusa (e explica) é o Motor
        _lista.AddChild(botao);
        return botao;
    }

    // Uma visita nova começa do topo, sem a resposta anterior
    public void Reinicia()
    {
        _foco = 0;
        _avulsos.Clear();
        _quantos.Clear();
        Resposta = "";
    }
}
