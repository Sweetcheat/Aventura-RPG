using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  Habilidades: todas as que existem, as que se sabe, e que tecla chama cada uma em cada
    arma. À esquerda, a lista, separada por arma; à direita, a escolhida, com os números
    deste personagem e o desenho do que ela alcança. Quem ensina o que falta também está
    ali: não há segredo a adivinhar. Aberto com a tecla H (abrir_habilidades). */
public partial class PainelHabilidades : PainelJanela
{
    public event Action<TipoDeArma, int, Habilidade> AtalhoPedido;

    private Partida _partida;
    private VBoxContainer _lista, _ficha;
    private HBoxContainer _botoes;
    private Label _titulo, _estado;
    private TextureRect _icone;
    private Alcance _desenho;
    private Habilidade _escolhida;
    private int? _focoNoAtalho; // depois de escolher um atalho, o foco fica nele

    public override void _Ready()
    {
        var conteudo = CriaJanela("Habilidades", () => $"Setas e Enter, ou mouse: escolher     {Controles.Texto("abrir_habilidades")} fechar", 960);
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 16);
        conteudo.AddChild(linha);
        _lista = new VBoxContainer { CustomMinimumSize = new Vector2(330, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _lista.AddThemeConstantOverride("separation", 4);
        var rolagem = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(344, 0) };
        rolagem.AddChild(_lista);
        linha.AddChild(rolagem);

        var moldura = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 500) };
        var estilo = Estilo.Espaco(Estilo.LataoEscuro);
        estilo.SetContentMarginAll(14);
        moldura.AddThemeStyleboxOverride("panel", estilo);
        linha.AddChild(moldura);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        moldura.AddChild(coluna);
        var topo = new HBoxContainer();
        topo.AddThemeConstantOverride("separation", 12);
        coluna.AddChild(topo);
        topo.AddChild(_icone = Estilo.Icone("habilidades", 24, 0, 2));
        var titulos = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        topo.AddChild(titulos);
        titulos.AddChild(_titulo = Estilo.Rotulo("", Estilo.Latao));
        titulos.AddChild(_estado = Estilo.Rotulo("", Estilo.TextoSuave));
        topo.AddChild(_desenho = new Alcance { CustomMinimumSize = new Vector2(170, 110) });
        coluna.AddChild(_ficha = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill });
        _ficha.AddThemeConstantOverride("separation", 6);
        coluna.AddChild(_botoes = new HBoxContainer());
        _botoes.AddThemeConstantOverride("separation", 8);
    }

    // As de uma arma em uso vêm primeiro, com as que servem em toda arma
    public override void Atualizar(Partida partida)
    {
        _partida = partida;
        var jogador = partida.Jogador;
        var emUso = partida.ArmaSelecionada.Tipo;
        _escolhida ??= Mundo.Habilidades.OrderBy(h => !jogador.Sabe(h)).ThenBy(h => h.Arma != emUso).First();
        Esvazia(_lista);
        Button foco = null;
        foreach (var grupo in Mundo.Habilidades.GroupBy(h => h.Arma).OrderBy(g => g.Key == emUso ? 0 : g.Key == null ? 1 : 2))
        {
            string arma = grupo.Key is { } tipo ? Maiuscula(Partida.NomeDoTipo(tipo)) + (tipo == emUso ? " (em uso)" : "") : "Qualquer arma";
            _lista.AddChild(Estilo.Rotulo(arma, grupo.Key == emUso ? Estilo.Latao : Estilo.TextoSuave));
            foreach (var h in grupo)
            {
                var botao = Linha(h);
                _lista.AddChild(botao);
                if (h == _escolhida)
                    foco = botao;
            }
        }
        MostraFicha();
        if (_focoNoAtalho is { } vaga && vaga < _botoes.GetChildCount())
            _botoes.GetChild<Button>(vaga).GrabFocus();
        else
            foco?.GrabFocus();
        _focoNoAtalho = null;
    }

    private static string Maiuscula(string texto) => char.ToUpper(texto[0]) + texto[1..];

    private Button Linha(Habilidade h)
    {
        bool sabe = _partida.Jogador.Sabe(h);
        var botao = new Button { CustomMinimumSize = new Vector2(0, 34), Modulate = new Color(1f, 1f, 1f, sabe ? 1f : 0.5f) };
        var linha = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        linha.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (linha.OffsetLeft, linha.OffsetRight) = (8, -10);
        linha.AddThemeConstantOverride("separation", 10);
        botao.AddChild(linha);
        linha.AddChild(Estilo.Icone("habilidades", 24, h.ID - 1, 1));
        var nome = Estilo.Rotulo(h.Nome, Estilo.Pergaminho);
        nome.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        linha.AddChild(nome);
        int vaga = Vaga(h);
        linha.AddChild(Estilo.Rotulo(!sabe ? "" : vaga >= 0 ? Controles.Texto($"habilidade_{vaga + 1}") : "-", Estilo.Latao));
        botao.FocusEntered += () =>
        {
            if (_escolhida == h)
                return;
            _escolhida = h;
            MostraFicha();
        };
        botao.GuiInput += evento =>
        {
            if (evento is InputEventMouseMotion { Relative: var passo } && passo != Vector2.Zero && !botao.HasFocus())
                botao.GrabFocus();
        };
        // Enter leva aos atalhos dela
        botao.Pressed += () =>
        {
            if (_botoes.GetChildCount() > 0)
                _botoes.GetChild<Button>(0).GrabFocus();
        };
        return botao;
    }

    // A arma em que se mostra a habilidade: a em uso, se servir; senão, a melhor que o
    // jogador tiver do tipo; senão, a primeira que existe
    private Arma ArmaPara(Habilidade h)
    {
        if (h.Serve(_partida.ArmaSelecionada.Tipo))
            return _partida.ArmaSelecionada;
        return _partida.Jogador.Inventario.Where(ii => ii.Quantidade > 0).Select(ii => ii.Detalhes).OfType<Arma>().Where(a => h.Serve(a.Tipo)).MaxBy(a => _partida.Jogador.DanoPorSegundoCom(a))
            ?? Mundo.Itens.OfType<Arma>().First(a => h.Serve(a.Tipo));
    }

    private int Vaga(Habilidade h) => Enumerable.Range(0, Jogador.AtalhosPorArma).FirstOrDefault(v => _partida.Jogador.NoAtalho(ArmaPara(h).Tipo, v) == h, -1);

    private void MostraFicha()
    {
        var h = _escolhida;
        var jogador = _partida.Jogador;
        var arma = ArmaPara(h);
        var e = jogador.Com(h, arma);
        bool sabe = jogador.Sabe(h);
        _icone.Texture = Estilo.Recorte("habilidades", 24, h.ID - 1);
        _titulo.Text = h.Nome;
        _estado.Text = sabe ? (h.Serve(_partida.ArmaSelecionada.Tipo) ? "Pronta para a arma em uso" : $"Pede: {Partida.NomeDoTipo(h.Arma.Value)} na mão") : "Você ainda não aprendeu";
        _desenho.Mostra(h, e, arma);

        Esvazia(_ficha);
        Paragrafo(h.Descricao, Estilo.Pergaminho);
        Paragrafo(h.Quando, Estilo.TextoSuave);
        var numeros = new List<string>();
        if (h.Dano > 0)
            numeros.Add($"Dano: {e.DanoMinimo} a {e.DanoMaximo}" + (h.DeFlechas ? e.Cortes > 1 ? $", {e.Cortes} flechas, uma por inimigo" : e.Alvos == 1 ? ", no primeiro que tocar" : $", até {e.Alvos} inimigos em linha" : e.Cortes > 1 ? $", {e.Cortes} vezes" : ""));
        if (h.DanoPorAlvo > 0)
            numeros.Add($"+{100 * h.DanoPorAlvo / h.Dano}% por inimigo além do primeiro");
        if (h.DanoEmAberto > 0)
            numeros.Add($"+{h.DanoEmAberto}% em quem está aberto");
        if (h.Atordoa > 0)
            numeros.Add($"Atordoa por {e.Atordoa:0.0#} s (um chefe, por um terço)");
        if (h.Firmeza > 0)
            numeros.Add($"-{e.Apara}% de dano sofrido por {h.Firmeza:0} s");
        if (h.Absorve > 0)
            numeros.Add($"Absorve {e.Absorve} de dano, por até {h.TempoDaBarreira:0} s");
        numeros.Add((h.Mana > 0 ? $"Mana: {h.Mana} de {jogador.ManaMaxima}" : $"Fôlego: {h.Custo} de {Partida.FolegoMaximo}") + $"     Recarga: {h.Recarga:0} s" + (h.Preparo >= 0.2 ? $"     Preparo: {e.Preparo:0.0#} s" : ""));
        Paragrafo(string.Join("\n", numeros), Estilo.Latao);
        Paragrafo(h.Sinergia, Estilo.Cura);
        if (h.Arma != null || arma.ID != 0)
            Paragrafo($"Números com: {arma.Nome}.", Estilo.TextoSuave);

        Esvazia(_botoes);
        if (!sabe)
        {
            var mestre = Mundo.Locais.First(l => l.Loja?.Ensina.Contains(h) == true);
            Paragrafo($"Quem ensina: {mestre.Loja.Mercador}, em {mestre.Nome}." + (_partida.PrecoDe(h) == 0 ? (h.Mana > 0 ? " Não custa nada." : " A primeira lição é de graça.") : $" Custa {h.Preco} de ouro."), Estilo.Latao);
            return;
        }
        for (int v = 0; v < Jogador.AtalhosPorArma; v++)
        {
            int vaga = v;
            var atual = jogador.NoAtalho(arma.Tipo, v);
            var botao = Estilo.FocoComMouse(new Button { Text = $"{Controles.Texto($"habilidade_{v + 1}")}: {atual?.Nome ?? "vazio"}", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TooltipText = "Pôr aqui" });
            botao.Pressed += () =>
            {
                _focoNoAtalho = vaga;
                AtalhoPedido?.Invoke(arma.Tipo, vaga, h);
            };
            _botoes.AddChild(botao);
        }

        void Paragrafo(string texto, Color cor)
        {
            var rotulo = Estilo.Rotulo(texto, cor);
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            _ficha.AddChild(rotulo);
        }
    }

    // O que ela alcança, visto de cima, em escala: o ponto é o jogador; o arco apagado, o
    // golpe comum da mesma arma
    private partial class Alcance : Control
    {
        private Habilidade _h;
        private Execucao _e;
        private Arma _arma;

        public void Mostra(Habilidade h, Execucao e, Arma arma)
        {
            (_h, _e, _arma) = (h, e, arma);
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_h == null)
                return;
            bool frente = _h.Forma is Forma.Linha or Forma.Passagem or Forma.Tiro or Forma.Leque;
            // Tudo cabe: 1 = o alcance de uma espada
            float maior = Mathf.Max((float)_e.Alcance, (float)_arma.Alcance);
            float escala = frente ? Mathf.Min(44f, (Size.X - 30f) / maior) : Mathf.Min(44f, (Size.Y / 2f - 3f) / maior);
            var eu = frente ? new Vector2(16, Size.Y / 2f) : Size / 2f;
            var cheio = new Color(Estilo.Latao, 0.3f);
            float r = (float)_e.Alcance * escala, largura = (float)_e.Largura * escala;
            switch (_h.Forma)
            {
                case Forma.Linha or Forma.Passagem:
                    var faixa = new Rect2(eu.X, eu.Y - largura / 2f, r, largura);
                    DrawRect(faixa, cheio);
                    DrawRect(faixa, Estilo.Latao, false, 1.5f);
                    break;
                case Forma.EmVolta:
                    DrawCircle(eu, r, cheio);
                    DrawArc(eu, r, 0, Mathf.Tau, 48, Estilo.Latao, 1.5f);
                    break;
                case Forma.Alvo:
                    DrawLine(eu, eu + new Vector2(r, 0), Estilo.Latao, 1.5f);
                    DrawCircle(eu + new Vector2(r, 0), 6f, Estilo.Dano);
                    break;
                case Forma.Tiro or Forma.Leque: // uma linha por flecha; os pontos, quem ela atravessa
                    for (int i = 0; i < _e.Cortes; i++)
                    {
                        float meio = Mathf.DegToRad((float)_h.Abertura) / 2f;
                        var rumo = Vector2.FromAngle(_e.Cortes > 1 ? Mathf.Lerp(-meio, meio, i / (_e.Cortes - 1f)) : 0f);
                        DrawLine(eu, eu + rumo * r, Estilo.Latao, 2f);
                        for (int a = 1; a <= _e.Alvos; a++)
                            DrawCircle(eu + rumo * r * a / _e.Alvos, 4f, Estilo.Dano);
                    }
                    break;
                case Forma.Guarda or Forma.Si:
                    DrawArc(eu, 14f, 0, Mathf.Tau, 24, Estilo.Latao, 3f);
                    break;
            }
            if (_h.Forma is not (Forma.Guarda or Forma.Si) && !_h.DeFlechas && _arma is not ArmaADistancia)
                DrawArc(eu, (float)_arma.Alcance * escala, -1f, 1f, 16, new Color(Estilo.TextoSuave, 0.8f), 1.5f);
            DrawCircle(eu, 4f, Estilo.Pergaminho);
        }
    }
}
