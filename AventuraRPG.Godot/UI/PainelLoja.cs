using System;
using System.Linq;
using Godot;
using Motor;

/* Loja: o que o mercador do Local (Local.Loja, do Motor) vende, compra e faz.
   Cada linha é um pedido ao Jogo, que chama a Partida; preços e regras são do
   Motor. Aberta com E perto do mercador. */
public partial class PainelLoja : PainelJanela
{
    public event Action<Item> Comprado;
    public event Action Vendido;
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

    // O que o mercador respondeu ao último pedido (mensagem do Motor)
    public string Resposta
    {
        get => _resposta.Text;
        set => _resposta.Text = value;
    }

    public override void _Ready()
    {
        var conteudo = CriaJanela("Loja", () => $"Setas e Enter, ou mouse: negociar     {Controles.Texto("interagir")} ou Esc fechar", 600);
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
        conteudo.AddChild(_rolagem);
        // O que faz o item em foco: cinco linhas, para a janela não mudar de tamanho
        _descricao = Estilo.Rotulo("", Estilo.TextoSuave);
        _descricao.CustomMinimumSize = new Vector2(0, 110);
        _descricao.AutowrapMode = TextServer.AutowrapMode.Word;
        conteudo.AddChild(_descricao);
        _resposta = Estilo.Rotulo("", Estilo.Cura);
        _resposta.AutowrapMode = TextServer.AutowrapMode.Word;
        _resposta.CustomMinimumSize = new Vector2(0, 20);
        conteudo.AddChild(_resposta);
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
        foreach (var h in loja.Ensina)
        {
            string impede = partida.ImpedeAprender(h);
            int preco = partida.PrecoDe(h);
            string pede = h.Arma is { } tipo ? $"Pede: {Partida.NomeDoTipo(tipo)}." : "Serve com qualquer arma.";
            Linha(null, jogador.Sabe(h) ? $"{h.Nome}: você já sabe" : $"Aprender {h.Nome}", jogador.Sabe(h) ? "" : preco == 0 ? "de graça" : $"-{preco}",
                impede == null, $"{h.Descricao}\n{h.Quando}\n{pede} {h.Sinergia}.", () => Aprendido?.Invoke(h), h);
        }
        if (loja.RedistribuiPontos)
            Linha(null, "Redistribuir os pontos de atributo", $"-{partida.PrecoRedistribuicao}",
                jogador.PontosDistribuidos > 0 && jogador.Ouro >= partida.PrecoRedistribuicao, $"Devolve todos os pontos gastos, para distribuir de novo (tecla {Controles.Texto("abrir_personagem")}).\nO preço cresce com o nível.", () => Redistribuido?.Invoke());
        if (loja.CompraLembrancas)
        {
            // Uma linha só, sempre presente: o foco não escorrega para uma compra
            var vendaveis = jogador.Inventario.Where(ii => jogador.QuantidadeVendavel(ii.Detalhes) > 0)
                .Select(ii => $"{jogador.QuantidadeVendavel(ii.Detalhes)} {(jogador.QuantidadeVendavel(ii.Detalhes) == 1 ? ii.Detalhes.Nome : ii.Detalhes.NomePlural)}").ToList();
            Linha(null, "Vender lembranças de caça", $"+{jogador.ValorDasLembrancas}", vendaveis.Count > 0,
                vendaveis.Count > 0 ? string.Join(", ", vendaveis) + "." : "Compra-se aqui o que nenhuma quest vá pedir.", () => Vendido?.Invoke());
        }

        _descricao.Text = "";
        // O foco continua na mesma linha depois de um pedido
        var linhas = _lista.GetChildren().OfType<Button>().ToList();
        _rolagem.CustomMinimumSize = new Vector2(0, Mathf.Min(linhas.Count, 7) * 46 - 6);
        if (linhas.Count > 0)
            linhas[Mathf.Clamp(_foco, 0, linhas.Count - 1)].GrabFocus();
    }

    // Uma linha apagada ainda recebe o foco: as setas percorrem a lista toda
    private void Linha(Item item, string texto, string preco, bool podeUsar, string descricao, Action aoUsar, Habilidade habilidade = null)
    {
        int indice = _lista.GetChildren().OfType<Button>().Count();
        var botao = new Button { CustomMinimumSize = new Vector2(0, 40), Modulate = new Color(1f, 1f, 1f, podeUsar ? 1f : 0.5f) };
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
            _foco = indice;
            _descricao.Text = descricao;
        };
        // Só com o mouse em movimento: parado, ele não rouba o foco do teclado quando a lista é refeita
        botao.GuiInput += evento =>
        {
            if (evento is InputEventMouseMotion { Relative: var passo } && passo != Vector2.Zero)
                botao.GrabFocus();
        };
        botao.Pressed += aoUsar; // sem ouro, quem recusa (e explica) é o Motor
        _lista.AddChild(botao);
    }

    // Uma visita nova começa do topo, sem a resposta anterior
    public void Reinicia()
    {
        _foco = 0;
        Resposta = "";
    }
}
