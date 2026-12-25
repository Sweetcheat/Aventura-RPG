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
    // Um inimigo lançou um projétil: o Jogo pede o Disparo ao Motor e o lança
    public event Action<Inimigo2D, Vector2> InimigoDisparou;
    // Um inimigo completou o socorro a outro: quem cura é o Motor
    public event Action<Inimigo2D, Monstro> InimigoSocorreu;

    // A luta em grupo desta área
    public Grupo Grupo { get; }

    protected AreaLocal(Local local)
    {
        Local = local;
        Grupo = new Grupo { Caminho = new Caminho(this) };
    }

    // Ponto de spawn do jogador nesta área
    protected abstract Vector2 PosicaoSpawn { get; }

    // O cenário da área (chão, paredes, portas)
    protected abstract void CriaCenario();

    // Onde os inimigos aparecem nesta área (lista vazia = a área não tem
    // inimigo; a i-ésima posição é do i-ésimo monstro do local)
    protected virtual List<Vector2> PosicoesInimigos => new List<Vector2>();

    // Onde aparece cada monstro de um encontro (áreas grandes), pelo nome do
    // encontro e a ordem dentro dele
    public virtual Vector2 LugarNoEncontro(string encontro, int ordem) => throw new KeyNotFoundException(encontro);

    // Onde fica o inimigo de uma vaga do Local (nulo = sem lugar no mapa)
    private Vector2? Lugar(Monstro monstro, int ordem)
    {
        if (Local.EncontroDaVaga(monstro.Vaga) is { } encontro)
            return LugarNoEncontro(encontro.Nome, monstro.Vaga - encontro.Inicio);
        return ordem < PosicoesInimigos.Count ? PosicoesInimigos[ordem] : null;
    }

    // O que se examina nesta área (ver PontoInteresse)
    public List<PontoInteresse> Pontos { get; } = new List<PontoInteresse>();
    public PontoInteresse PontoPerto // a dica pergunta a cada quadro: sem criar nada
    {
        get
        {
            var onde = Jogador.Position;
            PontoInteresse perto = null;
            foreach (var p in Pontos)
                if (p.Perto(onde) && (perto == null || p.Position.DistanceSquaredTo(onde) < perto.Position.DistanceSquaredTo(onde)))
                    perto = p;
            return perto;
        }
    }

    protected PontoInteresse CriaPonto(int achadoId, Vector2 posicao, string dica, bool pessoa = false, Action<bool> aoRefletir = null)
    {
        var ponto = new PontoInteresse { Achado = Mundo.AchadoPorID(achadoId), Position = posicao, Dica = dica, Pessoa = pessoa, AoRefletir = aoRefletir };
        AddChild(ponto);
        Pontos.Add(ponto);
        return ponto;
    }

    // Algo que se usa e não é um achado (o fogo, a cama)
    protected PontoInteresse CriaGesto(Vector2 posicao, string dica, Action gesto)
    {
        var ponto = new PontoInteresse { Position = posicao, Dica = dica, Gesto = gesto };
        AddChild(ponto);
        Pontos.Add(ponto);
        return ponto;
    }

    // Onde se dorme (Local.TemCama) e, sendo o refúgio, onde se acorda
    private Vector2? _cama;
    public event Action UsouCama;

    protected void CriaCama(Vector2 posicao, string dica)
    {
        _cama = posicao;
        CriaGesto(posicao, dica, () => UsouCama?.Invoke());
    }

    // A área reflete o que o Motor sabe (chamado a cada mudança): baús abertos,
    // passagens, quem voltou
    public virtual void Reflete(Partida partida)
    {
        foreach (var ponto in Pontos)
            ponto.Reflete(partida);
    }

    // Aqui os sons chegam abafados (Som.Abafa)
    public virtual bool Abafada => false;

    // Zoom da câmera do jogador: 2 em todas as áreas (escala inteira, sem
    // distorcer a pixel art)
    protected const float ZoomCamera = 2f;

    // Cor da luz ambiente da área (CanvasModulate): branco = sem efeito
    protected virtual Color Luz => Colors.White;

    // Região do mundo que a câmera pode mostrar: o cenário desenhado, sem o
    // vazio além dele (vazia = sem limites)
    protected virtual Rect2 LimitesCamera => new Rect2();

    // Chão sob um ponto, para o som dos passos (Som: passo_*): grama, terra,
    // pedra ou madeira
    protected virtual string Superficie(Vector2 ponto) => "grama";

    // Laços de som ambiente da área (Som.Lacos) e o volume de cada um (0 a 1)
    public virtual IReadOnlyDictionary<string, float> SonsAmbiente => SemSons;
    private static readonly Dictionary<string, float> SemSons = new();

    // Tema musical da região (Musica.Temas)
    public virtual string Musica => "povoado";

    // Onde se negocia com o mercador do Local (Local.Loja; nulo = não há)
    protected virtual Vector2? PontoLoja => null;
    private const float DistanciaLoja = 50f;
    protected bool PertoDe(Vector2 balcao) => Jogador.Position.DistanceTo(balcao) < DistanciaLoja;
    // O mercador que está ao alcance (nulo = nenhum)
    public virtual Loja LojaPerto => PontoLoja is { } ponto && PertoDe(ponto) ? Local.Loja : null;

    // Força da luz que o jogador carrega (áreas escuras)
    protected virtual float Lanterna => 0f;

    protected CanvasModulate LuzAmbiente { get; private set; }

    // Monta a área completa (cenário + jogador + saídas).
    // Chamada pelo Jogo antes de a área entrar na cena. Se spawnDestino é
    // informado (entrada contextual vinda de uma saída), o jogador aparece
    // lá; senão, no ponto padrão da área ou, acordando, junto à cama.
    public void Cria(Vector2? spawnDestino = null, bool acordando = false)
    {
        CriaCenario();
        if (Luz != Colors.White)
            AddChild(LuzAmbiente = new CanvasModulate { Color = Luz });

        Jogador = new Jogador2D
        {
            Position = (acordando ? _cama : null) ?? spawnDestino ?? PosicaoSpawn,
            ZoomCamera = ZoomCamera,
            LimitesCamera = LimitesCamera,
            Superficie = Superficie,
            Lanterna = Lanterna,
            Vizinhos = () => Inimigos,
        };
        AddChild(Jogador);
    }

    // Camada de tiles 32x32 de uma folha, com os tiles (coordenadas no atlas)
    // que a área vai usar
    protected TileMapLayer CriaCamada(string nome, string textura, params Vector2I[] tiles)
    {
        var fonte = new TileSetAtlasSource
        {
            Texture = Recursos.Carrega<Texture2D>(textura),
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
            Texture = Recursos.Carrega<Texture2D>(textura),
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
        var folha = Recursos.Carrega<Texture2D>(textura);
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

    // Objeto animado, posicionado pela base como Movel (sem colisão)
    protected AnimatedSprite2D MovelAnimado(string textura, Vector2 baseMovel, int largura, float fps, int total = 0)
    {
        var quadros = Quadros(textura, largura, fps, total);
        var animado = new AnimatedSprite2D
        {
            SpriteFrames = quadros,
            Centered = false,
            Position = baseMovel,
            Offset = new Vector2(-largura / 2, -quadros.GetFrameTexture("default", 0).GetHeight()),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        AddChild(animado);
        animado.Play();
        return animado;
    }

    // Animação com os quadros de uma folha (lado a lado, da largura dada);
    // total: só os primeiros quadros (0 = todos)
    public static SpriteFrames Quadros(string textura, int largura, float fps = 5f, int total = 0)
    {
        var folha = Recursos.Carrega<Texture2D>(textura);
        int fim = total == 0 ? folha.GetWidth() : total * largura;
        var quadros = new SpriteFrames();
        quadros.SetAnimationSpeed("default", fps);
        for (int x = 0; x < fim; x += largura)
            quadros.AddFrame("default", new AtlasTexture { Atlas = folha, Region = new Rect2(x, 0, largura, folha.GetHeight()) });
        return quadros;
    }

    // Cerca de madeira em volta (fora dos limites, sem colisão), aberta no
    // caminho (a linha dele e as duas seguintes; a oeste, só se a área tem
    // saída para lá), e o trigal além da cerca norte. Usada pela Fazenda e
    // pela Area dos Camponeses
    protected void CercaETrigal(Vector2 tamanho, int linhaCaminho, bool oeste = true)
    {
        var horizontal = new Vector2I(0, 0);
        var vertical = new Vector2I(1, 0);
        TileMapLayer Cerca(Vector2 posicao)
        {
            var camada = CriaCamada("Cerca", "res://assets/arte/cerca.png", horizontal, vertical);
            camada.ZIndex = -1;
            camada.Position = posicao;
            return camada;
        }

        int colunas = Mathf.CeilToInt(tamanho.X / 32);
        var norte = Cerca(new Vector2(0, -28));
        var sul = Cerca(new Vector2(0, tamanho.Y - 20));
        for (int coluna = 0; coluna < colunas; coluna++)
        {
            norte.SetCell(new Vector2I(coluna, 0), 0, horizontal);
            sul.SetCell(new Vector2I(coluna, 0), 0, horizontal);
        }
        foreach (float x in new[] { -16f, tamanho.X - 16f })
        {
            var lateral = Cerca(new Vector2(x, -16));
            for (int linha = 0; linha <= (int)(tamanho.Y / 32); linha++)
                if (linha < linhaCaminho || linha > linhaCaminho + 2 || (x < 0 && !oeste))
                    lateral.SetCell(new Vector2I(0, linha), 0, vertical);
        }

        // Trigal maduro balançando além da cerca norte
        var quadrosTrigo = Quadros("res://assets/arte/trigo.png", 18, 1.1f);
        for (int fila = 0; fila < 3; fila++) // bases em y = -40, -28 e -16
            for (float x = -48 + fila % 2 * 7; x < tamanho.X + 62; x += 14)
            {
                var trigo = new AnimatedSprite2D
                {
                    SpriteFrames = quadrosTrigo,
                    Centered = false,
                    Position = new Vector2(x, -40 + fila * 12),
                    Offset = new Vector2(-9, -32),
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    ZIndex = -2,
                };
                AddChild(trigo);
                trigo.Play();
                trigo.Frame = Variacao((int)x, fila, 2);
            }
    }

    // Variação estável de um tile (a mesma célula sempre escolhe a mesma)
    protected static int Variacao(int coluna, int linha, int opcoes)
    {
        return (int)((uint)(coluna * 73856093 ^ linha * 19349663) % (uint)opcoes);
    }

    // Fala de quem entrega a quest da área (decoração): o Jogo escolhe o
    // texto pelo estado da quest no Motor (vazio = nada a dizer); aparece
    // acima do personagem com o jogador perto
    private const float DistanciaFala = 120f;
    private readonly List<(Label Rotulo, Vector2 Falante, float Altura)> _falas = new();

    public string Fala => _falas.Count > 0 ? _falas[0].Rotulo.Text : "";
    public bool FalaVisivel => _falas.Any(f => f.Rotulo.Visible);
    // Há um balão no espaço acima do jogador (quem fala pode estar ao sul dele)
    public bool FalaAcima => _falas.Any(f => f.Rotulo.Visible && f.Rotulo.Position.Y < Jogador.Position.Y);

    // quem: a ordem em que a área criou as falas
    public void DefineFala(string fala, int quem = 0)
    {
        if (quem < _falas.Count)
            _falas[quem].Rotulo.Text = fala;
    }

    protected void CriaFala(Vector2 falante, float altura)
    {
        // Num balão com o painel da interface: legível sobre qualquer fundo.
        // Mais largo que o rótulo padrão, para a fala caber centrada
        const float largura = 280f;
        var fala = Estilo.RotuloMundo("", Estilo.Pergaminho, ZoomCamera);
        fala.Size = new Vector2(largura, 0f);
        fala.Position = falante + new Vector2(-largura / 2f / ZoomCamera, -altura);
        fala.AddThemeStyleboxOverride("normal", Estilo.Painel(0.85f, 6));
        fala.GrowHorizontal = Control.GrowDirection.Both; // fala longa cresce centrada
        fala.ZIndex = 10;
        fala.Visible = false;
        AddChild(fala);
        _falas.Add((fala, falante, altura));
    }

    public override void _Process(double delta)
    {
        if (_falas.Count == 0)
            return;
        // Uma por vez: a de quem está mais perto
        var perto = _falas.Where(f => f.Rotulo.Text != "" && Jogador.Position.DistanceTo(f.Falante) < DistanciaFala)
            .OrderBy(f => Jogador.Position.DistanceSquaredTo(f.Falante)).Select(f => f.Rotulo).FirstOrDefault();
        float topo = (GetCanvasTransform().AffineInverse() * Vector2.Zero).Y + 6f; // de quem fala do alto, o balão não sai da tela
        foreach (var (rotulo, falante, altura) in _falas)
        {
            rotulo.Visible = rotulo == perto;
            rotulo.Position = new Vector2(rotulo.Position.X, Mathf.Max(falante.Y - altura, topo));
        }
    }

    // Antes dos inimigos (os filhos vêm depois do pai): o grupo decide quem age
    public override void _PhysicsProcess(double delta) => Grupo.Atualiza(Inimigos, Jogador, delta);

    public void Lanca(Projetil2D projetil) => AddChild(projetil);
    public void LimpaProjeteis()
    {
        foreach (var projetil in Projeteis.ToList())
            projetil.QueueFree();
        foreach (var flecha in GetChildren().OfType<Flecha2D>())
            flecha.QueueFree();
        foreach (var campanula in GetChildren().OfType<Campanula2D>())
            campanula.QueueFree();
        foreach (var efeito in GetChildren().Concat(Jogador.GetChildren()).OfType<EfeitoVisual>())
            efeito.QueueFree();
    }
    public IEnumerable<Projetil2D> Projeteis => GetChildren().OfType<Projetil2D>().Where(p => !p.IsQueuedForDeletion());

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
        int proximaPosicao = 0;
        foreach (var monstro in monstros)
        {
            if (Inimigos.Any(i => ReferenceEquals(i.Monstro, monstro)))
                continue;

            if (Lugar(monstro, proximaPosicao) is not { } lugar)
                break; // esta área não tem ponto para mais inimigos

            var inimigo = new Inimigo2D(monstro, Jogador, Grupo) { Position = lugar, Ordem = proximaPosicao };
            inimigo.AtaqueSolicitado += i => InimigoAtacou?.Invoke(i);
            inimigo.DisparoSolicitado += (i, direcao) => InimigoDisparou?.Invoke(i, direcao);
            inimigo.SocorroSolicitado += (i, ferido) => InimigoSocorreu?.Invoke(i, ferido);
            AddChild(inimigo);
            Inimigos.Add(inimigo);
            proximaPosicao++;
        }

        foreach (var inimigo in Inimigos)
            inimigo.AtualizarHp();
    }
}
