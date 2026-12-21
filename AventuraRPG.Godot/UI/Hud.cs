using System.Linq;
using Godot;
using Motor;

/* HUD: mostra o estado real do jogador (vem da Partida/Jogador do Motor);
   o Godot não guarda cópia independente de estado.
   Cartão compacto no canto superior esquerdo (Estilo): Local, barra de
   vida, nível e XP, ouro e poções, arma. */
public partial class Hud : PanelContainer
{
	private Label _labelLocal;
	private ProgressBar _barraVida;
	private Label _labelVida;
	private Label _labelExperiencia;
	private Label _labelLevel;
	private Label _labelOuro;
	private Label _labelArma;
	private Label _labelPocoes;

	public override void _Ready()
	{
		CustomMinimumSize = new Vector2(270, 0);
		AddThemeStyleboxOverride("panel", Estilo.Painel(0.86f, 10));

		var coluna = new VBoxContainer();
		coluna.AddThemeConstantOverride("separation", 4);
		AddChild(coluna);

		_labelLocal = CriaRotulo(coluna, 20, Estilo.Latao);

		var linhaVida = CriaLinha(coluna);
		_barraVida = new ProgressBar
		{
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(130, 12),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
		};
		_barraVida.AddThemeStyleboxOverride("background", Barra(Estilo.VidaFundo));
		_barraVida.AddThemeStyleboxOverride("fill", Barra(Estilo.Vida));
		linhaVida.AddChild(_barraVida);
		_labelVida = CriaRotulo(linhaVida, 16, Estilo.Pergaminho);

		var linhaNivel = CriaLinha(coluna);
		_labelLevel = CriaRotulo(linhaNivel, 16, Estilo.Pergaminho);
		_labelExperiencia = CriaRotulo(linhaNivel, 16, Estilo.TextoSuave);

		var linhaBolsa = CriaLinha(coluna);
		_labelOuro = CriaRotulo(linhaBolsa, 16, Estilo.Latao);
		_labelPocoes = CriaRotulo(linhaBolsa, 16, Estilo.Cura);

		_labelArma = CriaRotulo(coluna, 16, Estilo.TextoSuave);
	}

	private static HBoxContainer CriaLinha(VBoxContainer coluna)
	{
		var linha = new HBoxContainer();
		linha.AddThemeConstantOverride("separation", 14);
		coluna.AddChild(linha);
		return linha;
	}

	private static Label CriaRotulo(Container pai, int tamanho, Color cor)
	{
		var rotulo = new Label { Text = " " };
		rotulo.AddThemeFontSizeOverride("font_size", tamanho);
		rotulo.AddThemeColorOverride("font_color", cor);
		pai.AddChild(rotulo);
		return rotulo;
	}

	private static StyleBoxFlat Barra(Color cor)
	{
		var caixa = new StyleBoxFlat { BgColor = cor, BorderColor = Estilo.LataoEscuro };
		caixa.SetBorderWidthAll(1);
		return caixa;
	}

	// Texto do rótulo de Local (usado apenas pela validação automática em modo headless)
	public string TextoLocal => _labelLocal != null ? _labelLocal.Text : "";

	// Texto do rótulo de vida (usado apenas pela validação automática em modo headless)
	public string TextoVida => _labelVida != null ? _labelVida.Text : "";

	// Texto do rótulo de arma selecionada (usado apenas pela validação automática em modo headless)
	public string TextoArma => _labelArma != null ? _labelArma.Text : "";

	// Texto do rótulo de poções (usado apenas pela validação automática em modo headless)
	public string TextoPocoes => _labelPocoes != null ? _labelPocoes.Text : "";

	public void Atualizar(Partida partida)
	{
		var jogador = partida.Jogador;

		_labelLocal.Text       = jogador.LocalAtual.Nome;
		_barraVida.MaxValue    = jogador.VidaMaximaEfetiva;
		_barraVida.Value       = jogador.VidaAtual;
		_labelVida.Text        = $"HP: {jogador.VidaAtual}/{jogador.VidaMaximaEfetiva}";
		_labelLevel.Text       = $"Nível {jogador.Level}";
		_labelExperiencia.Text = $"XP {jogador.PontosExperiencia}";
		_labelOuro.Text        = $"Ouro: {jogador.Ouro}";
		_labelArma.Text        = $"Arma: {partida.ArmaSelecionada?.Nome ?? "-"}";

		// Quantidade real de poções no inventário do Motor (0 quando não tem)
		var itemPocao = jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA);
		_labelPocoes.Text = $"Poções: {itemPocao?.Quantidade ?? 0}";
	}
}
