using System.Linq;
using Godot;
using Motor;

/* HUD: mostra o estado real do jogador (vem da Partida/Jogador do Motor);
   o Godot não guarda cópia independente de estado.
   Cartão compacto no canto superior esquerdo (Estilo): retrato (muda com a
   vida baixa e com a armadura), Local, vida, nível e experiência até o próximo, e ouro. A arma e
   as poções ficam na CintaItens, com as teclas que as usam. */
public partial class Hud : PanelContainer
{
	private TextureRect _retrato;
	private Label _labelLocal;
	private ProgressBar _barraVida;
	private Label _labelVida;
	private ProgressBar _barraMana; // só de quem tem um cajado num dos conjuntos
	private Label _labelMana;
	private ProgressBar _barraExperiencia;
	private Label _labelExperiencia;
	private Label _labelLevel;
	private Label _labelOuro;
	private Label _labelPontos;
	private Label _labelMestre;

	// Vida baixa: até um terço da máxima
	public static bool VidaBaixa(Jogador jogador) => jogador.VidaAtual * 3 <= jogador.VidaMaximaEfetiva;

	public override void _Ready()
	{
		AddThemeStyleboxOverride("panel", Estilo.Painel(0.86f, 8));

		var linha = new HBoxContainer();
		linha.AddThemeConstantOverride("separation", 10);
		AddChild(linha);

		var moldura = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
		var estilo = Estilo.Espaco(Estilo.LataoEscuro);
		estilo.SetContentMarginAll(2);
		moldura.AddThemeStyleboxOverride("panel", estilo);
		linha.AddChild(moldura);
		_retrato = Estilo.Icone("retrato", 48, 0, 2);
		moldura.AddChild(_retrato);

		var coluna = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
		coluna.AddThemeConstantOverride("separation", 3);
		linha.AddChild(coluna);

		_labelLocal = CriaRotulo(coluna, Estilo.Latao);

		_barraVida = CriaBarra(coluna, 0, 18, Estilo.VidaFundo, Estilo.Vida);
		_labelVida = CriaRotulo(_barraVida, Estilo.Pergaminho);
		_labelVida.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_labelVida.HorizontalAlignment = HorizontalAlignment.Center;
		_labelVida.VerticalAlignment = VerticalAlignment.Center;

		_barraMana = CriaBarra(coluna, 5, 14, Estilo.ManaFundo, Estilo.Mana);
		_labelMana = Estilo.Rotulo("", Estilo.Pergaminho, 13);
		_barraMana.AddChild(_labelMana);
		_labelMana.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_labelMana.HorizontalAlignment = HorizontalAlignment.Center;
		_labelMana.VerticalAlignment = VerticalAlignment.Center;

		_barraExperiencia = CriaBarra(coluna, 1, 8, new Color("3a2c14"), Estilo.Latao);

		var rodape = new HBoxContainer();
		rodape.AddThemeConstantOverride("separation", 6);
		coluna.AddChild(rodape);
		_labelLevel = CriaRotulo(rodape, Estilo.Pergaminho);
		_labelExperiencia = CriaRotulo(rodape, Estilo.TextoSuave);
		_labelExperiencia.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		rodape.AddChild(Estilo.Icone("icones_hud", 14, 2, 1));
		_labelOuro = CriaRotulo(rodape, Estilo.Latao);
		_labelPontos = CriaRotulo(coluna, Estilo.Cura);
		_labelMestre = CriaRotulo(coluna, Estilo.Latao);
		_labelMestre.Text = "O capitão, no Posto, ensina a lutar";
	}

	private static Label CriaRotulo(Control pai, Color cor)
	{
		var rotulo = Estilo.Rotulo(" ", cor);
		pai.AddChild(rotulo);
		return rotulo;
	}

	// Ícone e barra lado a lado
	private static ProgressBar CriaBarra(VBoxContainer coluna, int icone, int altura, Color fundo, Color cor)
	{
		var linha = new HBoxContainer();
		linha.AddThemeConstantOverride("separation", 6);
		coluna.AddChild(linha);
		linha.AddChild(Estilo.Icone("icones_hud", 14, icone, 1));

		var barra = new ProgressBar
		{
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(168, altura),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
		};
		foreach (var (parte, preenche) in new[] { ("background", fundo), ("fill", cor) })
		{
			var caixa = new StyleBoxFlat { BgColor = preenche, BorderColor = Estilo.LataoEscuro };
			caixa.SetBorderWidthAll(1);
			barra.AddThemeStyleboxOverride(parte, caixa);
		}
		linha.AddChild(barra);
		return barra;
	}

	// Textos na tela (usados apenas pela validação automática em modo headless)
	public string TextoLocal => _labelLocal != null ? _labelLocal.Text : "";
	public string TextoPontos => _labelPontos is { Visible: true } ? _labelPontos.Text : "";
	public string TextoExperiencia => _labelExperiencia != null ? _labelExperiencia.Text : "";
	public string TextoMana => _barraMana != null && _barraMana.GetParent<Control>().Visible ? _labelMana.Text : "";
	public string TextoVida => _labelVida != null ? _labelVida.Text : "";

	// A cada passo: em paz, ela volta à vista
	public void MostraMana(Partida partida)
	{
		_barraMana.MaxValue = partida.Jogador.ManaMaxima;
		_barraMana.Value = partida.Mana;
		string texto = $"{Mathf.FloorToInt((float)partida.Mana)}/{partida.Jogador.ManaMaxima}";
		if (_labelMana.Text != texto)
			_labelMana.Text = texto;
	}

	public void Atualizar(Partida partida)
	{
		var jogador = partida.Jogador;

		_retrato.Texture = Figurino.Retrato(jogador, VidaBaixa(jogador));
		_labelLocal.Text = jogador.LocalAtual.Nome;
		_barraVida.MaxValue = jogador.VidaMaximaEfetiva;
		_barraVida.Value = jogador.VidaAtual;
		_labelVida.Text = $"{jogador.VidaAtual}/{jogador.VidaMaximaEfetiva}";
		_barraMana.GetParent<Control>().Visible = partida.UsaMagia;
		MostraMana(partida);
		// Experiência dentro do nível atual
		int inicio = Jogador.ExperienciaParaLevel(jogador.Level);
		_barraExperiencia.MaxValue = Jogador.ExperienciaParaLevel(jogador.Level + 1) - inicio;
		_barraExperiencia.Value = jogador.PontosExperiencia - inicio;
		// Descansado, o combate rende mais (Motor)
		_labelExperiencia.Text = $"{_barraExperiencia.Value}/{_barraExperiencia.MaxValue}{(jogador.Descanso > 0 ? $" +{Jogador.BonusDoDescanso}%" : "")}";
		_labelExperiencia.AddThemeColorOverride("font_color", jogador.Descanso > 0 ? Estilo.Cura : Estilo.TextoSuave);
		// Lembra dos pontos enquanto houver algum
		_labelPontos.Visible = jogador.PontosDisponiveis > 0;
		_labelPontos.Text = $"{Controles.Texto("abrir_personagem")}  Distribuir pontos: {jogador.PontosDisponiveis}";
		// Quem já pode ir ao Posto e não aprendeu nada, venha de um save antigo ou não
		_labelMestre.Visible = jogador.Habilidades.Count == 0 && jogador.Tem(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
		_labelLevel.Text = $"Nível {jogador.Level}";
		_labelOuro.Text = $"{jogador.Ouro}";
	}
}
