using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Inventário: overlay que apresenta o estado real do jogador
   (Partida -> Jogador -> Inventario, tudo do Motor). O Godot não guarda
   cópia do inventário: o conteúdo é relido do Motor a cada atualização.
   Aberto/fechado com a tecla I (ação abrir_inventario do Input Map,
   configurada no project.godot).
   Uma grade de ícones; o item em foco (mouse ou setas) aparece ao lado com o
   que ele faz, segundo o Motor. Somente visualização: armas e poções são
   usadas pelas teclas F e R. */
public partial class PainelInventario : PainelJanela
{
    private const int Colunas = 4;
    private const int EspacosMinimos = 12;

    private GridContainer _grade;
    private VBoxContainer _detalhe;
    private readonly List<string> _nomes = new List<string>();
    private int _itemEmFoco;
    private Control _focar;

    // Itens na grade (usado apenas pela validação automática em modo headless)
    public string TextoConteudo => string.Join("\n", _nomes);

    public override void _Ready()
    {
        var conteudo = CriaJanela("Inventário", "Setas ou mouse: ver item     F trocar arma     R beber poção     I fechar", 640);
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 20);
        conteudo.AddChild(linha);

        _grade = new GridContainer { Columns = Colunas };
        _grade.AddThemeConstantOverride("h_separation", 6);
        _grade.AddThemeConstantOverride("v_separation", 6);
        linha.AddChild(_grade);

        var ficha = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var estilo = Estilo.Espaco(Estilo.LataoEscuro);
        estilo.SetContentMarginAll(14);
        ficha.AddThemeStyleboxOverride("panel", estilo);
        linha.AddChild(ficha);
        _detalhe = new VBoxContainer();
        _detalhe.AddThemeConstantOverride("separation", 8);
        ficha.AddChild(_detalhe);
    }

    // Relê o estado real do Motor (nenhuma cópia do inventário fica aqui).
    // Só com o painel visível: o foco do teclado vai para o item
    public void Atualizar(Partida partida)
    {
        Esvazia(_grade);
        _nomes.Clear();

        // O Motor mantém na lista os itens que acabaram (quantidade 0)
        var itens = partida.Jogador.Inventario.Where(ii => ii.Quantidade > 0).ToList();
        if (itens.All(ii => ii.Detalhes.ID != _itemEmFoco))
            _itemEmFoco = itens.FirstOrDefault()?.Detalhes.ID ?? 0;

        for (int i = 0; i < Mathf.Max(EspacosMinimos, itens.Count); i++)
            _grade.AddChild(i < itens.Count ? CriaEspaco(partida, itens[i]) : CriaVazio());
        if (itens.Count > 0)
            _focar.GrabFocus();
        else
        {
            Esvazia(_detalhe);
            _detalhe.AddChild(Estilo.Rotulo("Inventário vazio.", Estilo.TextoSuave));
        }
    }

    private static PanelContainer CriaVazio()
    {
        var espaco = new PanelContainer { CustomMinimumSize = new Vector2(64, 64) };
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(new Color(Estilo.LataoEscuro, 0.45f)));
        return espaco;
    }

    private PanelContainer CriaEspaco(Partida partida, InventarioItem item)
    {
        _nomes.Add($"{item.Detalhes.Nome} x{item.Quantidade}");
        bool emUso = ReferenceEquals(item.Detalhes, partida.ArmaSelecionada);

        var espaco = CriaVazio();
        espaco.FocusMode = FocusModeEnum.All;
        espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.LataoEscuro));
        espaco.AddChild(Estilo.IconeItem(item.Detalhes.ID, 2));
        if (item.Quantidade > 1 || emUso)
        {
            var canto = Estilo.Rotulo(emUso ? "em uso" : $"{item.Quantidade}", emUso ? Estilo.Latao : Estilo.Pergaminho);
            canto.HorizontalAlignment = HorizontalAlignment.Right;
            canto.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            espaco.AddChild(canto);
        }

        espaco.MouseEntered += () => espaco.GrabFocus();
        espaco.FocusEntered += () =>
        {
            espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.Pergaminho));
            _itemEmFoco = item.Detalhes.ID;
            MostraDetalhe(item, emUso);
        };
        espaco.FocusExited += () => espaco.AddThemeStyleboxOverride("panel", Estilo.Espaco(Estilo.LataoEscuro));
        if (item.Detalhes.ID == _itemEmFoco)
        {
            MostraDetalhe(item, emUso);
            _focar = espaco;
        }
        return espaco;
    }

    private void MostraDetalhe(InventarioItem item, bool emUso)
    {
        Esvazia(_detalhe);
        _detalhe.AddChild(Estilo.IconeItem(item.Detalhes.ID, 4));

        void Linha(string texto, Color cor)
        {
            var rotulo = Estilo.Rotulo(texto, cor);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            _detalhe.AddChild(rotulo);
        }
        Linha(item.Detalhes.Nome, Estilo.Latao);
        Linha(Descricao(item.Detalhes), Estilo.Pergaminho);
        Linha(emUso ? "Arma em uso" : $"Quantidade: {item.Quantidade}", Estilo.TextoSuave);
    }

    // O que o item faz, lido dos dados do Motor
    private static string Descricao(Item item)
    {
        if (item is Arma arma)
            return $"Arma. Dano de {Mathf.Max(1, arma.DanoMinimo)} a {arma.DanoMaximo}.";
        if (item is PocaoCura pocao)
            return $"Recupera {pocao.QtdCura} de vida.";

        var local = Mundo.Locais.FirstOrDefault(l => l.ItemNecessarioEntrar?.ID == item.ID);
        if (local != null)
            return $"Abre o caminho: {local.Nome}.";
        var quest = Mundo.Quests.FirstOrDefault(q => q.QuestCompletadaItem.Any(qci => qci.Detalhes.ID == item.ID));
        if (quest != null)
            return $"Pedido em: {quest.Nome}.";
        return "Lembrança de uma caçada.";
    }
}
