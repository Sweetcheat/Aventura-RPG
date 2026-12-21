using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Base das áreas 2D: cada área é a representação visual de um Local
   existente do Motor. A área monta o próprio cenário (chão, paredes,
   portas), cria o jogador no spawn e cria as saídas (SaidaLocal) com o
   destino resolvido no grafo do Motor.
   Novos Locais = novas classes pequenas (AreaCasa, AreaPraca, ...); o Jogo
   apenas orquestra (troca a área quando o Motor muda o Local). */
public abstract partial class AreaLocal : Node2D
{
    // O Local do Motor que esta área representa
    public Local Local { get; }
    // O jogador (apresentação) desta área
    public Jogador2D Jogador { get; private set; }
    // As saídas da área
    public List<SaidaLocal> Saidas { get; } = new List<SaidaLocal>();
    // Os inimigos (apresentação) desta área: a representação visual de cada
    // monstro da Partida.MonstrosAtuais (uma área pode ter vários)
    public List<Inimigo2D> Inimigos { get; private set; } = new List<Inimigo2D>();
    // Repassa o sinal do inimigo (estava em posição de atacar, com a fonte)
    // para o Jogo, que pergunta ao Motor as regras de dano/morte
    public event Action<Inimigo2D> InimigoAtacou;

    protected AreaLocal(Local local)
    {
        Local = local;
    }

    // Ponto de spawn do jogador nesta área
    protected abstract Vector2 PosicaoSpawn { get; }

    // O cenário da área (chão, paredes, portas)
    protected abstract void CriaCenario();

    // Onde os inimigos aparecem nesta área (lista vazia = a área não tem
    // inimigo; a i-ésima posição é do i-ésimo monstro do local)
    protected virtual List<Vector2> PosicoesInimigos => new List<Vector2>();

    // Zoom da câmera do jogador. Casa, Praça, Cabana e Jardim usam 2 (escala
    // inteira, sem distorcer a pixel art, mesmo sem os packs); as demais ficam em 1
    protected virtual float ZoomCamera => 1f;

    // Cor da luz ambiente da área (CanvasModulate): branco = sem efeito
    protected virtual Color Luz => Colors.White;

    // Região do mundo que a câmera pode mostrar: o cenário desenhado, sem o
    // vazio além dele (vazia = sem limites)
    protected virtual Rect2 LimitesCamera => new Rect2();

    // Monta a área completa (cenário + jogador + saídas).
    // Chamada pelo Jogo antes de a área entrar na cena. Se spawnDestino é
    // informado (entrada contextual vinda de uma saída), o jogador aparece
    // lá; senão, no ponto padrão da área.
    public void Cria(Vector2? spawnDestino = null)
    {
        CriaCenario();
        if (Luz != Colors.White)
            AddChild(new CanvasModulate { Color = Luz });

        Jogador = new Jogador2D
        {
            Position = spawnDestino ?? PosicaoSpawn,
            ZoomCamera = ZoomCamera,
            LimitesCamera = LimitesCamera,
        };
        AddChild(Jogador);
    }

    // Camada de tiles 32x32 de uma folha, com os tiles (coordenadas no atlas)
    // que a área vai usar
    protected TileMapLayer CriaCamada(string nome, string textura, params Vector2I[] tiles)
    {
        var fonte = new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(textura),
            TextureRegionSize = new Vector2I(32, 32),
        };
        foreach (var tile in tiles)
            fonte.CreateTile(tile);

        var tileSet = new TileSet { TileSize = new Vector2I(32, 32) };
        tileSet.AddSource(fonte, 0);

        var camada = new TileMapLayer
        {
            Name = nome,
            TileSet = tileSet,
            // pixel art: filtro nearest, local ao node (sem mudança global)
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(camada);
        return camada;
    }

    // Recorte de uma folha, posicionado pelo canto superior esquerdo
    protected Sprite2D CriaSprite(string textura, Rect2 regiao, Vector2 posicao)
    {
        var sprite = new Sprite2D
        {
            Texture = GD.Load<Texture2D>(textura),
            RegionEnabled = true,
            RegionRect = regiao,
            Centered = false,
            Position = posicao,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(sprite);
        return sprite;
    }

    // Objeto com volume (móvel, canteiro, árvore), posicionado pela base
    // (centro do pé) e ordenado por Y com os personagens; a colisão fica no
    // pé (Vector2.Zero = sem colisão). Numa folha com vários quadros lado a
    // lado, largura e quadro escolhem o recorte
    protected Sprite2D Movel(string textura, Vector2 baseMovel, Vector2 colisao, int largura = 0, int quadro = 0)
    {
        var folha = GD.Load<Texture2D>(textura);
        if (largura == 0)
            largura = folha.GetWidth();
        var sprite = new Sprite2D
        {
            Texture = folha,
            RegionEnabled = true,
            RegionRect = new Rect2(quadro * largura, 0, largura, folha.GetHeight()),
            Centered = false,
            Position = baseMovel,
            Offset = new Vector2(-Mathf.Floor(largura / 2f), -folha.GetHeight()),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(sprite);
        if (colisao != Vector2.Zero)
        {
            var corpo = new StaticBody2D { Position = baseMovel - new Vector2(0, colisao.Y / 2) };
            corpo.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = colisao } });
            AddChild(corpo);
        }
        return sprite;
    }

    // Animação com os quadros de uma folha (lado a lado, da largura dada)
    protected static SpriteFrames Quadros(string textura, int largura, float fps = 5f)
    {
        var folha = GD.Load<Texture2D>(textura);
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", fps);
        for (int x = 0; x < folha.GetWidth(); x += largura)
            quadros.AddFrame("default", new AtlasTexture { Atlas = folha, Region = new Rect2(x, 0, largura, folha.GetHeight()) });
        return quadros;
    }

    // Variação estável de um tile (a mesma célula sempre escolhe a mesma)
    protected static int Variacao(int coluna, int linha, int opcoes)
    {
        return (int)((uint)(coluna * 73856093 ^ linha * 19349663) % (uint)opcoes);
    }

    // A arte vem de packs de terceiros que não são versionados (ver
    // ASSETS.md): quem usa um pack confere aqui se todos os arquivos existem
    // e, se faltar algum, desenha formas simples no lugar
    public static bool ArteDisponivel(params string[] caminhos)
    {
        string ausente = caminhos.FirstOrDefault(caminho => !ResourceLoader.Exists(caminho));
        if (ausente != null)
            GD.Print($"[Arte] usando formas simples: falta {ausente}");
        return ausente == null;
    }

    // Cria uma saída para um Local vizinho do grafo (ex.: Local.LocalParaNorte)
    // e devolve a saída criada (para a área definir o ponto de entrada no destino)
    protected SaidaLocal CriaSaida(Vector2 posicao, Local destino)
    {
        if (destino == null)
            return null;

        var saida = new SaidaLocal
        {
            Area = Local,
            Destino = destino,
            Position = posicao,
        };
        AddChild(saida);
        Saidas.Add(saida);
        return saida;
    }

    // Sincroniza os inimigos visuais com o estado real do Motor (a identidade
    // é a referência da instância Monstro, a mesma que o Motor altera):
    // cada monstro vivo => um inimigo presente (barra de HP atualizada);
    // monstro morto/ausente => inimigo removido (os demais continuam).
    public void AtualizaInimigos(List<Monstro> monstros)
    {
        // Remove os inimigos cujo monstro saiu da luta (morreu ou o local
        // mudou). O Free é adiado em timer (fora do passo de física):
        // liberar um CharacterBody2D durante a física deixa o corpo fantasma
        // no espaço físico e novos corpos colidem com ele
        for (int i = Inimigos.Count - 1; i >= 0; i--)
        {
            var inimigo = Inimigos[i];
            if (monstros == null || !monstros.Contains(inimigo.Monstro))
            {
                Inimigos.RemoveAt(i);
                inimigo.ProcessMode = Node.ProcessModeEnum.Disabled;
                GetTree().CreateTimer(0.2f).Timeout += inimigo.Free;
            }
        }

        if (monstros == null)
            return;

        // Cria um inimigo para cada monstro vivo ainda sem representação
        var posicoes = PosicoesInimigos;
        int proximaPosicao = 0;
        foreach (var monstro in monstros)
        {
            if (Inimigos.Any(i => ReferenceEquals(i.Monstro, monstro)))
                continue;

            if (proximaPosicao >= posicoes.Count)
                break; // esta área não tem ponto para mais inimigos

            var inimigo = new Inimigo2D(monstro, Jogador) { Position = posicoes[proximaPosicao] };
            inimigo.AtaqueSolicitado += i => InimigoAtacou?.Invoke(i);
            AddChild(inimigo);
            Inimigos.Add(inimigo);
            proximaPosicao++;
        }

        foreach (var inimigo in Inimigos)
            inimigo.AtualizarHp();
    }
}
