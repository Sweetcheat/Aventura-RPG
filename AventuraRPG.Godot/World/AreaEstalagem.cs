using System.Collections.Generic;
using Godot;
using Motor;

/* A Estalagem do Oitavo Prato: o refúgio da Cidade. Uma mesa posta para oito, com um lugar
   que ninguém ocupa, a lareira e as camas, que aqui são direito de quem chega. */
public partial class AreaEstalagem : AreaInterior
{
    public AreaEstalagem(Local local) : base(local) { }

    private static readonly Vector2 Serafim = new(560, 96), Corvina = new(590, 300), Fogo = new(352, 14);

    protected override Vector2 Tamanho => new Vector2(704, 416);
    protected override Color Luz => new Color(0.90f, 0.78f, 0.70f);
    public override string Musica => "estalagem";
    private static readonly Dictionary<string, float> Sons = new() { ["fogo"] = 0.4f, ["gente"] = 0.18f };
    public override IReadOnlyDictionary<string, float> SonsAmbiente => Sons;

    protected override void CriaSala()
    {
        Saida(new Vector2(Porta, 388), Local.LocalParaNorte, new Vector2(590, 1124));
        foreach (float x in new[] { 90f, 210f, 460f })
            Janela(x);

        // A lareira, onde se descansa
        Poe("lareira", Fogo.X, Fogo.Y, 48, 24);
        MovelAnimado(Arte + "fogo.png", Fogo + new Vector2(0, 1), 16, 8f);
        Ambiente.Brilho(this, Fogo - new Vector2(0, 8), 120f, new Color(1f, 0.55f, 0.2f, 0.45f), true);
        Ambiente.Luz(this, Fogo + new Vector2(0, 20), 260f, new Color(1f, 0.74f, 0.44f), 0.7f);
        CriaGesto(Fogo + new Vector2(0, 28), "Descansar junto à lareira", PedeDescanso);
        CriaSprite(Arte + "tapete.png", new Rect2(0, 0, 136, 84), new Vector2(284, 60)).ZIndex = -2;

        // As camas, em fila
        foreach (float x in new[] { 34f, 110f, 186f })
            Poe("cama", x, 62, 28, 40);
        CriaCama(new Vector2(72, 66), "Usar a cama");
        Poe("comoda", 250, 12, 40, 12);

        // O balcão de Serafim
        Poe("mesa_posta", 560, 142, 68, 22);
        Poe("barril", 640, 60, 18, 8);
        Poe("barril", 664, 66, 18, 8);
        Poe("estante_livros", 600, 10, 52, 12);
        Vela(new Vector2(560, 116));

        // A mesa de oito: sete cadeiras puxadas, e uma encostada
        Poe("mesa_posta", 190, 268, 68, 24);
        Poe("mesa_posta", 258, 268, 68, 24);
        foreach (var (x, y, q) in new[] { (160f, 232f, 0), (206f, 232f, 0), (250f, 232f, 0), (292f, 232f, 0), (138f, 266f, 1), (312f, 266f, 1), (190f, 300f, 1), (246f, 300f, 1) })
            Poe("cadeira", x, y, 12, 6, 20, q);
        Vela(new Vector2(224, 246));

        Gente("serafim", Serafim, 40);
        CriaFala(Serafim, 82);
        Ponto(Mundo.ACHADO_ID_SERAFIM, Serafim.X - 40, Serafim.Y + 12, "Falar com o estalajadeiro", true);
        Gente("corvina", Corvina, 40);
        CriaFala(Corvina, 82);
        Ponto(Mundo.ACHADO_ID_CORVINA, Corvina.X, Corvina.Y + 12, "Falar com a hóspede", true);
        Poe("mesa", 460, 76, 40, 14);
        Ponto(Mundo.ACHADO_ID_LIVRO_DE_HOSPEDES, 460, 92, "Ler o livro de hóspedes");
        Poe("caixote", 640, 300, 18, 8);
        MovelAnimado(Arte + "gato.png", new Vector2(404, 46), 20, 0.8f);
    }

    public override void Reflete(Partida partida)
    {
        base.Reflete(partida);
        var j = partida.Jogador;
        DefineFala(!j.Fez(Mundo.ACHADO_ID_SERAFIM) ? ""
            : j.Fez(Mundo.ACHADO_ID_ANSELMO_LE) ? "O oitavo existe? Tem nome?\nVou lavar melhor o prato."
            : "A sopa é de nabo. Ontem também era.\nAmanhã é surpresa: nabo.");
        DefineFala(!j.Fez(Mundo.ACHADO_ID_CORVINA) ? "" : "Amanhã eu vou.\nAlguém sabe que dia é hoje?", 1);
    }
}
