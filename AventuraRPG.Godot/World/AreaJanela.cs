using System.Collections.Generic;
using Godot;
using Motor;

/* O quarto do alto da casa: a janela que ficou acesa, e quem a acende. */
public partial class AreaJanela : AreaInterior
{
    public AreaJanela(Local local) : base(local) { }

    private static readonly Vector2 Lina = new(250, 72);

    protected override Vector2 Tamanho => new Vector2(512, 320);
    protected override Color Luz => new Color(0.66f, 0.62f, 0.80f);
    protected override float Lanterna => 0.3f;
    public override string Musica => "farol";
    private static readonly Dictionary<string, float> Sons = new() { ["vento"] = 0.25f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaSala()
    {
        Saida(new Vector2(Porta, 292), Local.LocalParaSul, new Vector2(600, 396));

        // A janela, e a frase: agora se vê de dentro
        Janela(286);
        Janela(322);
        AreaFarol.Pisca(this, new Vector2(322, -44), new Vector2(322, -90));
        Ambiente.Luz(this, new Vector2(300, 20), 260f, new Color(1f, 0.82f, 0.54f), 0.9f);
        Ponto(Mundo.ACHADO_ID_VIDRO, 340, 20, "Olhar a marca no vidro");

        Poe("cama", 60, 62, 28, 40);
        Poe("comoda", 120, 12, 40, 12);
        Poe("estante_livros", 440, 10, 52, 12);
        Ponto(Mundo.ACHADO_ID_CADERNO_DE_LUZ, 440, 26, "Ver o que há atrás da estante");
        Poe("mesa", 160, 170, 40, 14);
        Poe("cadeira", 160, 196, 14, 6, 20, 1);
        Vela(new Vector2(160, 146));
        Poe("sacos", 60, 280, 20, 8);
        Poe("caixote", 450, 280, 18, 8);
        CriaSprite(Arte + "tapete.png", new Rect2(0, 0, 136, 84), new Vector2(200, 130)).ZIndex = -2;

        Gente("lina", Lina, 40);
        CriaFala(Lina, 80);
        Ponto(Mundo.ACHADO_ID_LINA, Lina.X, Lina.Y + 14, "Falar com quem acende a janela", true);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        var j = partida.Jogador;
        DefineFala(!j.Fez(Mundo.ACHADO_ID_LINA) ? ""
            : j.Fez(Mundo.ACHADO_ID_QUITERIA_RESPONDE) ? "Uma noite ela mudou a frase! 'Eu vi.'\nViu quem? Eu?"
            : j.Fez(Mundo.ACHADO_ID_ANSELMO_LE) ? "Ele leu? Em voz alta?\nChorou e disse que era fumaça, não foi?"
            : "Anselmo vai chorar e dizer que é fumaça.\nDeixe ele dizer.");
    }
}
