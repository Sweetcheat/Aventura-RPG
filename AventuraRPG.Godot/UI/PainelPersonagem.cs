using System;
using System.Collections.Generic;
using Godot;
using Motor;

/* Personagem: overlay com o nível, os atributos (e os pontos para distribuir) e
   as estatísticas que resultam deles. Todos os números e efeitos vêm do Motor
   (Jogador); gastar um ponto é pedido ao Jogo, que chama a Partida.
   Aberto/fechado com a tecla C (ação abrir_personagem). */
public partial class PainelPersonagem : PainelJanela
{
    public event Action<Atributo> PontoGasto;
    public event Action NomePedido;
    public event Action HabilidadesPedidas;

    private TextureRect _retrato;
    private Label _nome;
    private Label _nivel;
    private Label _pontos;
    private GridContainer _estatisticas;
    private readonly Dictionary<Atributo, (Label Valor, Label Efeito, Button Mais)> _linhas = new();

    public override void _Ready()
    {
        var conteudo = CriaJanela("Personagem", () => $"Setas e Enter, ou mouse: gastar ponto     {Controles.Texto("abrir_personagem")} fechar", 680);

        var quem = new HBoxContainer();
        quem.AddThemeConstantOverride("separation", 14);
        conteudo.AddChild(quem);
        quem.AddChild(_retrato = Estilo.Icone("retrato", 48, 0, 2));
        var identidade = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        quem.AddChild(identidade);
        var linhaDoNome = new HBoxContainer();
        identidade.AddChild(linhaDoNome);
        _nome = Estilo.Rotulo("", Estilo.Latao, Estilo.Titulo);
        _nome.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        linhaDoNome.AddChild(_nome);
        var topo = new HBoxContainer();
        identidade.AddChild(topo);
        _nivel = Estilo.Rotulo("", Estilo.Pergaminho);
        _nivel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        topo.AddChild(_nivel);
        _pontos = Estilo.Rotulo("", Estilo.Cura);
        topo.AddChild(_pontos);

        foreach (var (atributo, nome) in new[] { (Atributo.Forca, "Força"), (Atributo.Agilidade, "Agilidade"), (Atributo.Vigor, "Vigor"), (Atributo.Inteligencia, "Inteligência") })
        {
            var ficha = new PanelContainer();
            var estilo = Estilo.Espaco(Estilo.LataoEscuro);
            estilo.SetContentMarginAll(10);
            ficha.AddThemeStyleboxOverride("panel", estilo);
            conteudo.AddChild(ficha);
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 12);
            ficha.AddChild(linha);

            var titulo = Estilo.Rotulo(nome, Estilo.Latao);
            titulo.CustomMinimumSize = new Vector2(100, 0);
            linha.AddChild(titulo);
            var valor = Estilo.Rotulo("", Estilo.Pergaminho, Estilo.Titulo);
            valor.CustomMinimumSize = new Vector2(48, 0);
            valor.HorizontalAlignment = HorizontalAlignment.Right;
            linha.AddChild(valor);
            var efeito = Estilo.Rotulo("", Estilo.TextoSuave);
            efeito.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            efeito.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            efeito.AutowrapMode = TextServer.AutowrapMode.Word;
            linha.AddChild(efeito);
            var mais = new Button { Text = "+", CustomMinimumSize = new Vector2(44, 40), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            mais.Pressed += () => PontoGasto?.Invoke(atributo);
            linha.AddChild(mais);
            _linhas[atributo] = (valor, efeito, mais);
        }

        _estatisticas = new GridContainer { Columns = 4 };
        _estatisticas.AddThemeConstantOverride("h_separation", 16);
        _estatisticas.AddThemeConstantOverride("v_separation", 6);
        conteudo.AddChild(_estatisticas);

        var mudar = Estilo.FocoComMouse(new Button { Text = "Mudar o nome", SizeFlagsVertical = SizeFlags.ShrinkCenter });
        mudar.Pressed += () => NomePedido?.Invoke();
        linhaDoNome.AddChild(mudar);
        var habilidades = Estilo.FocoComMouse(new Button { Text = "Habilidades", SizeFlagsVertical = SizeFlags.ShrinkCenter });
        habilidades.Pressed += () => HabilidadesPedidas?.Invoke();
        linhaDoNome.AddChild(habilidades);
        // Sem pontos a gastar, é o que resta ao teclado. Só ao abrir: gasto o último
        // ponto, mais um Enter não deve mudar o nome
        VisibilityChanged += () => Callable.From(() =>
        {
            if (IsVisibleInTree() && GetViewport().GuiGetFocusOwner() is not Button)
                mudar.GrabFocus();
        }).CallDeferred();
    }

    public override void Atualizar(Partida partida)
    {
        var jogador = partida.Jogador;
        var arma = partida.ArmaSelecionada;
        int inicio = Jogador.ExperienciaParaLevel(jogador.Level);
        int proximo = Jogador.ExperienciaParaLevel(jogador.Level + 1);
        _nome.Text = jogador.Nome;
        _retrato.Texture = Figurino.Retrato(jogador, Hud.VidaBaixa(jogador));
        _nivel.Text = $"Nível {jogador.Level}     Experiência {jogador.PontosExperiencia - inicio}/{proximo - inicio}";
        _pontos.Text = jogador.PontosDisponiveis > 0 ? $"Pontos para distribuir: {jogador.PontosDisponiveis}" : "";

        // O efeito de cada ponto, com a arma em uso
        string DanoPorPonto(int escala) => escala > 0 ? $"+{escala}% de dano com: {arma.Nome}" : $"Sem efeito no dano com: {arma.Nome}";
        Linha(Atributo.Forca, jogador.Forca, DanoPorPonto(arma.EscalaForca));
        Linha(Atributo.Agilidade, jogador.Agilidade,
            $"+{Jogador.RitmoPorAgilidade}% de ritmo, +{Jogador.CriticoPorAgilidade}% de crítico\n{DanoPorPonto(arma.EscalaAgilidade)}");
        Linha(Atributo.Vigor, jogador.Vigor, $"+{Jogador.VidaPorVigor} de vida máxima");
        Linha(Atributo.Inteligencia, jogador.Inteligencia, $"+{Jogador.ManaPorInteligencia} de mana máxima. {DanoPorPonto(arma.EscalaInteligencia)}");

        void Linha(Atributo atributo, int valor, string efeito)
        {
            var linha = _linhas[atributo];
            int joias = atributo switch { Atributo.Forca => jogador.ForcaTotal, Atributo.Agilidade => jogador.AgilidadeTotal, Atributo.Inteligencia => jogador.InteligenciaTotal, _ => jogador.VigorTotal } - valor;
            linha.Valor.Text = joias == 0 ? $"{valor}" : $"{valor}{joias:+0;-0}";
            linha.Efeito.Text = efeito;
            linha.Mais.Disabled = jogador.PontosDisponiveis == 0;
            linha.Mais.FocusMode = linha.Mais.Disabled ? FocusModeEnum.None : FocusModeEnum.All;
        }
        if (jogador.PontosDisponiveis > 0 && GetViewport().GuiGetFocusOwner() is not Button)
            _linhas[Atributo.Forca].Mais.GrabFocus();

        Esvazia(_estatisticas);
        void Estatistica(string nome, string valor)
        {
            _estatisticas.AddChild(Estilo.Rotulo(nome, Estilo.TextoSuave));
            var rotulo = Estilo.Rotulo(valor, Estilo.Pergaminho);
            rotulo.CustomMinimumSize = new Vector2(150, 0);
            _estatisticas.AddChild(rotulo);
        }
        var (minimo, maximo) = jogador.DanoCom(arma);
        Estatistica("Arma", arma.Nome);
        Estatistica("Vida", $"{jogador.VidaAtual}/{jogador.VidaMaximaEfetiva}");
        Estatistica("Mana", $"{Math.Floor(partida.Mana)}/{jogador.ManaMaxima}");
        Estatistica("Dano", $"{minimo} a {maximo}");
        Estatistica("Golpes por segundo", $"{1 / jogador.IntervaloCom(arma):0.0}");
        Estatistica("Chance de crítico", $"{jogador.CriticoCom(arma)}% (dano x2)");
        Estatistica("Inimigos por golpe", $"{arma.AlvosMaximos}");
        Estatistica("Dano por segundo", $"{jogador.DanoPorSegundoCom(arma):0.0} num inimigo");
        Estatistica("Ouro", $"{jogador.Ouro}");
        Estatistica("Armadura", jogador.Armadura?.Nome ?? "nenhuma");
        Estatistica("Proteção", $"-{jogador.Protecao} por golpe");
        Estatistica("Refúgio", partida.Refugio.Nome);
        Estatistica("Descanso", jogador.Descanso > 0 ? $"+{Jogador.BonusDoDescanso}% de exp., rende mais {jogador.Descanso}" : "nenhum");
        int Cura(int id) => jogador.CuraCom((PocaoCura)Mundo.ItemPorID(id));
        Estatistica("Cura das poções", $"{Cura(Mundo.ITEM_ID_POCAO_DE_CURA)} e {Cura(Mundo.ITEM_ID_POCAO_FORTE)} de vida");
        Estatistica("Poção de mana", $"{jogador.ManaCom((PocaoMana)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_MANA))} de mana");
    }
}
