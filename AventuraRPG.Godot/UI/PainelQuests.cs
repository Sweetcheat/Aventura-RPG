using System.Linq;
using System.Text;
using Godot;
using Motor;

/* Diário de quests: overlay que apresenta o estado real do jogador
   (Partida -> Jogador -> Quests, tudo do Motor). O Motor decide quais
   quests foram recebidas e completadas; o Godot apenas apresenta o objetivo,
   os itens já reunidos e a recompensa.
   Aberto/fechado com a tecla Q (ação abrir_quests do Input Map,
   configurada no project.godot). */
public partial class PainelQuests : PainelJanela
{
    private const float AlturaMaxima = 460;
    private VBoxContainer _lista;
    private ScrollContainer _rolagem;

    // Conteúdo completo (usado apenas pela validação automática em modo headless)
    public string TextoConteudo
    {
        get
        {
            var texto = new StringBuilder();
            void Junta(Node no)
            {
                if (no is Label rotulo)
                    texto.Append(rotulo.Text).Append('\n');
                foreach (var filho in no.GetChildren())
                    Junta(filho);
            }
            if (_lista != null)
                Junta(_lista);
            return texto.ToString();
        }
    }

    public override void _Ready()
    {
        var conteudo = CriaJanela("Diário de quests", () => $"{Controles.Texto("abrir_mapa")} mapa     {Controles.Texto("abrir_quests")} fechar", 680);
        // Sete aventuras não cabem na janela menor: rola com a roda ou com as setas
        _rolagem = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        conteudo.AddChild(_rolagem);
        _lista = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _lista.AddThemeConstantOverride("separation", 8);
        _rolagem.AddChild(_lista);
        _lista.MinimumSizeChanged += () => _rolagem.CustomMinimumSize = new Vector2(0, Mathf.Min(_lista.GetCombinedMinimumSize().Y, AlturaMaxima));
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!IsVisibleInTree() || !evento.IsAction("ui_down") && !evento.IsAction("ui_up") || !evento.IsPressed())
            return;
        _rolagem.ScrollVertical += evento.IsAction("ui_down") ? 60 : -60;
        GetViewport().SetInputAsHandled();
    }

    // Relê o estado real do Motor (nenhuma cópia das quests fica aqui)
    public override void Atualizar(Partida partida)
    {
        var jogador = partida.Jogador;
        Esvazia(_lista);
        if (jogador.Quests.Count == 0)
        {
            _lista.AddChild(Estilo.Rotulo("Você ainda não tem quests.\nVisite a Cabana dos Alquimistas e a Casa de Fazenda.", Estilo.TextoSuave));
            return;
        }

        // Primeiro o que falta fazer
        foreach (var quest in jogador.Quests.OrderBy(q => q.Completado))
            _lista.AddChild(CriaFicha(jogador, quest));
    }

    private static PanelContainer CriaFicha(Jogador jogador, JogadorQuest quest)
    {
        var ficha = new PanelContainer();
        var estilo = Estilo.Espaco(quest.Completado ? Estilo.LataoEscuro : Estilo.Latao);
        estilo.SetContentMarginAll(12);
        ficha.AddThemeStyleboxOverride("panel", estilo);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 6);
        ficha.AddChild(coluna);

        HBoxContainer Linha()
        {
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 8);
            coluna.AddChild(linha);
            return linha;
        }

        var cabeca = Linha();
        cabeca.AddChild(Estilo.Icone("icones_hud", 14, quest.Completado ? 4 : 3, 1));
        cabeca.AddChild(Estilo.Rotulo(quest.Detalhes.Nome, Estilo.Latao));

        if (quest.Completado)
        {
            coluna.AddChild(Estilo.Rotulo("Recompensa recebida", Estilo.TextoSuave));
            return ficha;
        }

        var objetivo = Estilo.Rotulo("Objetivo: " + quest.Detalhes.Descricao, Estilo.Pergaminho);
        objetivo.AutowrapMode = TextServer.AutowrapMode.Word;
        coluna.AddChild(objetivo);

        // Itens pedidos: quantos o jogador já tem
        foreach (var pedido in quest.Detalhes.QuestCompletadaItem)
        {
            int tem = jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == pedido.Detalhes.ID)?.Quantidade ?? 0;
            bool completo = tem >= pedido.Quantidade;
            var linha = Linha();
            linha.AddChild(Estilo.IconeItem(pedido.Detalhes.ID, 1));
            linha.AddChild(Estilo.Rotulo($"{pedido.Detalhes.Nome}  {tem}/{pedido.Quantidade}", completo ? Estilo.Cura : Estilo.Pergaminho));
            if (completo)
                linha.AddChild(Estilo.Rotulo("Volte para entregar!", Estilo.Cura));
        }

        // Feitos: os cumpridos e o próximo. O que vem depois, o jogador descobre
        foreach (var feito in quest.Detalhes.Feitos)
        {
            bool fez = jogador.Fez(feito.Feito);
            Linha().AddChild(Estilo.Rotulo(fez ? $"{feito.Texto}: feito" : $"- {feito.Texto}", fez ? Estilo.Cura : Estilo.Pergaminho));
            if (!fez)
                break;
        }
        if (quest.Detalhes.Feitos.Count > 0 && !quest.Detalhes.ConcluiSozinha && jogador.CumpriuQuest(quest.Detalhes))
            Linha().AddChild(Estilo.Rotulo("Volte para contar!", Estilo.Cura));
        return ficha;
    }
}
