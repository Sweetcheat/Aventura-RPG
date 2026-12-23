using Godot;
using Motor;

/* Base dos interiores da Cidade: uma sala do tamanho pedido, com a parede do norte vista
   por dentro, os lados de cima e a fachada ao sul, onde fica a porta. Os ladrilhos são os
   da Casa do protagonista; cada interior põe só a mobília. */
public abstract partial class AreaInterior : AreaAberta
{
    protected AreaInterior(Local local) : base(local) { }

    protected virtual float Porta => Tamanho.X / 2;
    protected override Vector2 PosicaoSpawn => new Vector2(Porta, Tamanho.Y - 44);
    protected override Rect2 LimitesCamera => new Rect2(-32, -96, Tamanho.X + 64, Tamanho.Y + 192);
    protected override string Superficie(Vector2 ponto) => "madeira";

    protected override void CriaMapa()
    {
        var tabuas = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0) };
        var piso = CriaCamada("Piso", Arte + "piso_casa.png", tabuas);
        piso.ZIndex = -3;
        int colunas = Mathf.CeilToInt(Tamanho.X / 32), linhas = Mathf.CeilToInt(Tamanho.Y / 32);
        for (int x = 0; x < colunas; x++)
            for (int y = 0; y < linhas; y++)
                piso.SetCell(new Vector2I(x, y), 0, tabuas[Variacao(x, y, 3)]);

        // Topo, reboco, reboco com esteio, lambri e pedra, como na folha
        var tile = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0), new Vector2I(3, 0), new Vector2I(4, 0) };
        var parede = CriaCamada("Parede", Arte + "parede_casa.png", tile);
        parede.ZIndex = -1;
        for (int x = -1; x <= colunas; x++)
            foreach (var (y, rodape) in new[] { (-3, 3), (linhas, 4) })
            {
                parede.SetCell(new Vector2I(x, y), 0, tile[0]);
                parede.SetCell(new Vector2I(x, y + 1), 0, tile[(x + 1) % 5 == 0 ? 2 : 1]);
                parede.SetCell(new Vector2I(x, y + 2), 0, tile[rodape]);
            }
        for (int y = -2; y < linhas; y++)
            foreach (int x in new[] { -1, colunas })
                parede.SetCell(new Vector2I(x, y), 0, tile[0]);
        CriaSprite(Arte + "porta_casa.png", new Rect2(0, 0, 40, 58), new Vector2(Porta - 20, Tamanho.Y + 38)).ZIndex = -1;
        CriaSala();
    }

    protected abstract void CriaSala();

    // Na ordem das paredes, atrás de quem passa. Lá fora é o anoitecer da Cidade
    protected void Janela(float x) => CriaSprite(Arte + "janela_casa.png", new Rect2(0, 0, 36, 32), new Vector2(x, -62)).Modulate = new Color(0.5f, 0.52f, 0.95f);

    protected void Vela(Vector2 onde, float raio = 120f)
    {
        Ambiente.Brilho(this, onde, raio * 0.4f, new Color(1f, 0.75f, 0.35f, 0.35f), true);
        Ambiente.Luz(this, onde, raio, new Color(1f, 0.78f, 0.48f), 0.7f);
    }
}
