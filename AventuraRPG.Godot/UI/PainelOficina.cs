using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  Oficina: as receitas de um artesão. À esquerda, a lista; à direita, a escolhida: o que
    sai, o que muda em quem usa, o que gasta, quanto há de cada coisa e por que ainda não dá.
    Só mostra e pede: quem confere e fabrica é a Partida (Fabricar), na hora do pedido.
    Aberta com E junto à forja, ao caldeirão ou à bancada, ou pela loja do artesão. */
public partial class PainelOficina : PainelJanela
{
    public event Action<Receita, int> Pedida;

    public Oficina Oficina { get; set; }

    private const float LarguraLista = 250, LarguraFicha = 470, Altura = 680; // cabe em 720
    private const float DuasLinhas = 40;
    private VBoxContainer _lista, _ficha;
    private HBoxContainer _acoes;
    private Label _ouro, _resposta, _impede;
    private (Receita, Partida) _lida;
    private Partida _partida;
    private Receita _receita;
    private int _vezes = 1;
    private Button _fabricar;
    private Control _icone;

    // O que o artesão respondeu ao último pedido (mensagem do Motor)
    public string Resposta => _resposta.Text;

    public override void _Ready()
    {
        var conteudo = CriaJanela("Oficina", () => $"Setas: receita e quantidade     Enter: fabricar     {Controles.Texto("interagir")} ou Esc fechar     Page Down: ler o resto", LarguraLista + LarguraFicha + 48, Altura);
        var topo = new HBoxContainer();
        topo.AddThemeConstantOverride("separation", 6);
        conteudo.AddChild(topo);
        topo.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        topo.AddChild(Estilo.Icone("icones_hud", 14, 2, 1));
        _ouro = Estilo.Rotulo("", Estilo.Latao);
        topo.AddChild(_ouro);

        var colunas = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        colunas.AddThemeConstantOverride("separation", 16);
        conteudo.AddChild(colunas);
        _lista = new VBoxContainer { CustomMinimumSize = new Vector2(LarguraLista, 0) };
        _lista.AddThemeConstantOverride("separation", 6);
        colunas.AddChild(_lista);
        // A receita rola; o que impede e os botões ficam sempre no mesmo lugar
        var direita = new VBoxContainer { CustomMinimumSize = new Vector2(LarguraFicha, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        direita.AddThemeConstantOverride("separation", 6);
        colunas.AddChild(direita);
        _ficha = CriaLeitura(direita, 6);
        _impede = Estilo.Rotulo("", Estilo.Dano);
        _impede.AutowrapMode = TextServer.AutowrapMode.Word;
        _impede.VerticalAlignment = VerticalAlignment.Bottom;
        _impede.CustomMinimumSize = new Vector2(0, DuasLinhas);
        direita.AddChild(_impede);
        _acoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, CustomMinimumSize = new Vector2(0, 38) };
        _acoes.AddThemeConstantOverride("separation", 8);
        direita.AddChild(_acoes);

        _resposta = Estilo.Rotulo("", Estilo.Cura);
        _resposta.AutowrapMode = TextServer.AutowrapMode.Word;
        _resposta.CustomMinimumSize = new Vector2(LarguraLista + LarguraFicha, DuasLinhas);
        conteudo.AddChild(_resposta);
    }

    // Uma visita nova começa da primeira receita, sem a resposta anterior
    public void Reinicia(Oficina oficina)
    {
        (Oficina, _receita, _vezes) = (oficina, null, 1);
        _resposta.Text = "";
    }

    // O artesão respondeu: se entregou, o resultado brilha por um instante
    public void Responde(string texto, bool entregou)
    {
        _resposta.Text = texto;
        _resposta.AddThemeColorOverride("font_color", entregou ? Estilo.Cura : Estilo.Dano);
        if (!entregou || _icone == null)
            return;
        var tween = _icone.CreateTween();
        tween.TweenProperty(_icone, "modulate", Colors.White, 0.45).From(new Color(3f, 2.6f, 1.8f));
    }

    public override void Atualizar(Partida partida)
    {
        _partida = partida;
        Esvazia(_lista);
        if (Oficina == null)
            return;
        Cabeca.Text = Oficina.Nome;
        _ouro.Text = $"{partida.Jogador.Ouro}";
        var receitas = partida.ReceitasConhecidas.Where(r => r.Oficina == Oficina).ToList();
        if (!receitas.Contains(_receita))
            (_receita, _vezes) = (receitas.FirstOrDefault(), 1);
        Button emFoco = null;
        foreach (var receita in receitas)
        {
            var botao = Entrada(receita);
            _lista.AddChild(botao);
            if (receita == _receita)
                emFoco = botao;
        }
        Mostra(_receita);
        emFoco?.GrabFocus();
    }

    private Button Entrada(Receita receita)
    {
        int vezes = _partida.VezesPossiveis(receita);
        var botao = Estilo.FocoComMouse(new Button { CustomMinimumSize = new Vector2(LarguraLista, 44), Modulate = new Color(1f, 1f, 1f, vezes > 0 ? 1f : 0.6f) });
        var linha = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        linha.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (linha.OffsetLeft, linha.OffsetRight) = (10, -10);
        linha.AddThemeConstantOverride("separation", 10);
        botao.AddChild(linha);
        linha.AddChild(Estilo.IconeItem(receita.Resultado.ID, 1));
        var nome = Estilo.Rotulo(receita.Resultado.Nome + (receita.Rende > 1 ? $" x{receita.Rende}" : ""), Estilo.Pergaminho);
        nome.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        linha.AddChild(nome);
        if (vezes > 0)
            linha.AddChild(Estilo.Rotulo("pronta", Estilo.Cura));
        botao.FocusEntered += () =>
        {
            if (_receita == receita)
                return;
            (_receita, _vezes) = (receita, 1);
            _resposta.Text = "";
            Mostra(receita);
        };
        // Clicar só escolhe: quem fabrica é o Enter ou o botão da ficha
        botao.GuiInput += evento =>
        {
            if (evento.IsActionPressed("ui_accept"))
            {
                botao.AcceptEvent();
                Pede();
                return;
            }
            int passo = evento.IsActionPressed("ui_right", true) ? 1 : evento.IsActionPressed("ui_left", true) ? -1 : 0;
            if (passo == 0)
                return;
            Muda(passo);
            botao.AcceptEvent();
        };
        return botao;
    }

    private void Pede() => Pedida?.Invoke(_receita, _vezes);

    // De uma em uma; antes da primeira, vai ao que dá para fazer
    private void Muda(int passo)
    {
        if (_receita == null || Partida.EhEquipamento(_receita.Resultado))
            return;
        int pode = Math.Max(1, _partida.VezesPossiveis(_receita)), nova = _vezes + passo;
        _vezes = nova < 1 ? pode : nova > pode ? 1 : nova;
        Som.Toca(this, "toque", -16f, 0.05f);
        Mostra(_receita);
    }

    private Label Texto(string texto, Color cor)
    {
        var rotulo = Estilo.Rotulo(texto, cor);
        rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
        _ficha.AddChild(rotulo);
        return rotulo;
    }

    private void Mostra(Receita receita)
    {
        // Outra receita se lê do começo; a mesma, em outra quantidade, fica onde estava
        if (_lida != (receita, _partida))
            Leitura.ScrollVertical = 0;
        _lida = (receita, _partida);
        Esvazia(_ficha);
        Esvazia(_acoes);
        (_fabricar, _icone, _impede.Text) = (null, null, "");
        if (receita == null)
            return;
        var jogador = _partida.Jogador;
        bool equipamento = Partida.EhEquipamento(receita.Resultado);
        _vezes = Math.Clamp(_vezes, 1, equipamento ? 1 : Math.Max(1, _partida.VezesPossiveis(receita)));

        var cabeca = new HBoxContainer();
        cabeca.AddThemeConstantOverride("separation", 12);
        _ficha.AddChild(cabeca);
        var espaco = new PanelContainer();
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.Latao));
        espaco.AddChild(_icone = Estilo.IconeItem(receita.Resultado.ID, 2));
        cabeca.AddChild(espaco);
        var titulo = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cabeca.AddChild(titulo);
        int tem = _partida.Quantidade(receita.Resultado);
        titulo.AddChild(Estilo.Rotulo(receita.Resultado.Nome + (receita.Rende * _vezes > 1 ? $" x{receita.Rende * _vezes}" : ""), Estilo.Latao));
        titulo.AddChild(Estilo.Rotulo(equipamento ? tem > 0 ? "Você já tem" : PainelInventario.Nome(((Equipamento)receita.Resultado).Slot) : $"Você tem {tem}", Estilo.TextoSuave));

        Texto(receita.Descricao, Estilo.TextoSuave);
        Texto(PainelInventario.Descricao(_partida, receita.Resultado), Estilo.Pergaminho);
        if (receita.Resultado is Equipamento peca && tem == 0)
        {
            if (PainelInventario.Exigencia(jogador, peca) is { } exige)
                Texto(exige, jogador.PodeUsar(peca) ? Estilo.TextoSuave : Estilo.Dano);
            var (antes, depois) = jogador.Compara(peca, _partida.LugarPadrao(peca));
            Texto(Comparacao.Resumo(antes, depois), Estilo.TextoSuave);
        }

        foreach (var ingrediente in receita.Ingredientes)
            _ficha.AddChild(Ingrediente(_partida, ingrediente.Detalhes, ingrediente.Quantidade * _vezes));
        // O preço fica à vista, ao lado do botão
        int preco = receita.Preco * _vezes;
        _acoes.AddChild(Estilo.Icone("icones_hud", 14, 2, 1));
        var ouro = Estilo.Rotulo($"Trabalho: {preco} de ouro", jogador.Ouro >= preco ? Estilo.Cura : Estilo.Dano);
        ouro.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _acoes.AddChild(ouro);

        string impede = _partida.ImpedeFabricar(receita, _vezes);
        if (impede != null && !(equipamento && tem > 0)) // isso o título já diz
            _impede.Text = impede;
        // O mouse muda a quantidade e fabrica aqui; o teclado faz o mesmo da lista
        Button Botao(string texto, float largura, Action aoUsar, bool pode)
        {
            var botao = new Button { Text = texto, CustomMinimumSize = new Vector2(largura, 38), FocusMode = FocusModeEnum.None, Disabled = !pode };
            botao.Pressed += aoUsar;
            _acoes.AddChild(botao);
            return botao;
        }
        if (!equipamento)
        {
            bool varias = _partida.VezesPossiveis(receita) > 1;
            Botao("<", 38, () => Muda(-1), varias);
            var quantas = Estilo.Rotulo(_vezes == 1 ? "1 vez" : $"{_vezes} vezes", Estilo.Pergaminho);
            quantas.CustomMinimumSize = new Vector2(80, 0);
            quantas.HorizontalAlignment = HorizontalAlignment.Center;
            _acoes.AddChild(quantas);
            Botao(">", 38, () => Muda(1), varias);
        }
        _fabricar = Botao(Oficina.Verbo, 130, Pede, impede == null);
    }

    // Um ingrediente: quanto há, de quanto precisa, e de quem se tira (também no diário)
    public static Control Ingrediente(Partida partida, Item item, int precisa)
    {
        var jogador = partida.Jogador;
        int livre = jogador.QuantidadeLivre(item), guardado = partida.Quantidade(item) - livre;
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 8);
        linha.AddChild(Estilo.IconeItem(item.ID, 1));
        var textos = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        textos.AddThemeConstantOverride("separation", 0);
        linha.AddChild(textos);
        textos.AddChild(Estilo.Rotulo($"{item.Nome}  {livre}/{precisa}" + (guardado > 0 ? $"  (mais {guardado} para uma quest)" : ""), livre >= precisa ? Estilo.Cura : Estilo.Pergaminho));
        if (livre < precisa)
        {
            var onde = Estilo.Rotulo(partida.OndeObter(item), Estilo.TextoSuave);
            onde.AutowrapMode = TextServer.AutowrapMode.Word;
            textos.AddChild(onde);
        }
        return linha;
    }
}
