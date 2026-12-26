using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* Raiz do jogo: dona da Partida (todas as regras estão no Motor), do mundo
   2D (a área ativa = apresentação visual do Local atual) e da UI. Os menus e o
   começo e o fim da partida estão em Jogo.Menus.cs.
   O Godot não decide nada de gameplay: apresenta o estado, recebe o Local de
   destino (das saídas de cada área 2D), delega a Partida.MoverPara e exibe
   o resultado. */
public partial class Jogo : Node2D
{
    // Alcance do ataque corpo a corpo (apresentação): fora dele o golpe não acontece
    private const float ALCANCE_ATAQUE = 50f;

    protected Partida _partida;

    protected AreaLocal _areaAtiva;

    // Ponto de entrada da próxima troca de área (informado pela saída usada);
    // nulo = spawn padrão da área
    private Vector2? _spawnDestino;

    // Cadência do jogador: o intervalo é do Motor (atributos e arma); aqui só
    // corre o relógio. Uma tecla apertada um pouco antes da hora não se perde
    private const double MemoriaDoGolpe = 0.25;
    protected double _recargaGolpe;
    private double _recargaTotal = 1; // a do golpe dado, para mostrar quanto falta
    private double _golpePedido;

    private Hud _hud;
    private CintaItens _cinta;
    private ShaderMaterial _vinheta;
    private PainelMensagens _mensagens;
    private PainelInventario _painelInventario;
    private PainelQuests _painelQuests;
    private PainelMapa _painelMapa;
    private PainelPersonagem _painelPersonagem;
    private PainelHabilidades _painelHabilidades;
    private PainelLoja _painelLoja;
    private PainelOficina _painelOficina;
    private PainelLeitura _painelLeitura;
    private PainelJanela _painelAberto; // no máximo um; com ele aberto, o jogo pausa
    private CanvasLayer _camadaVinheta;
    private CanvasLayer _camadaInterface;
    private Label _atalhos;
    private Control _canto;
    private DicaInteracao _dica;
    private readonly Ambiencia _ambiencia = new Ambiencia();
    private readonly Musica _musica = new Musica();

    public override void _Ready()
    {
        GetWindow().Title = "Aventura RPG";
        // A pausa (painel aberto) vale para a área, e não para a raiz
        ProcessMode = ProcessModeEnum.Always;
        RenderingServer.SetDefaultClearColor(new Color("0b0709")); // além do cenário, em telas largas
        GetWindow().MinSize = new Vector2I(960, 540); // abaixo disso o texto não se lê

        // Os AutoTests usam arquivos temporários, longe dos do jogador
        bool testa = AutoTesta && DisplayServer.GetName() == "headless";
        if (testa)
        {
            string temporario = Path.Combine(Path.GetTempPath(), $"aventura_autoteste_{Guid.NewGuid():N}");
            _aventuras = new Aventuras(_pastaDeTeste = temporario);
            _saveAntigo = null;
            Preferencias.Caminho = temporario + ".cfg";
        }

        Preferencias.Carrega();
        EfeitoVisual.Carrega();
        CriaInterface();
        CriaMenus();
        AddChild(_ambiencia);
        AddChild(_musica);
        TrazSaveAntigo();
        MostraTitulo();
        GetTree().AutoAcceptQuit = false; // fechar a janela passa por _Notification

        if (testa)
            _ = ExecutaAutoTeste();
    }

    // Cenas experimentais que herdam do Jogo não rodam os AutoTests
    protected virtual bool AutoTesta => true;

    // Ao encerrar, solta já os objetos do Godot que o C# não usa mais (quadros
    // de animação, tweens das áreas visitadas): se o coletor de lixo os
    // finalizar durante o desligamento do motor, o processo cai
    public override void _ExitTree()
    {
        Preferencias.Salva();
        Figurino.Esquece();
        Recursos.Esquece();
        Camadas.Esquece();
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    // Interface sobre o mundo 2D (Estilo): cartão de status no canto
    // superior esquerdo, registro de mensagens no inferior esquerdo, a cinta
    // (arma e poções) e os atalhos no inferior direito e a dica de interação acima do personagem; o
    // centro da tela fica livre para o mundo
    private void CriaInterface()
    {
        // Vinheta: escurece de leve as bordas da tela e concentra o olhar no
        // personagem (entre o mundo e a interface); com a vida baixa, pulsa
        // em vermelho
        _vinheta = new ShaderMaterial { Shader = new Shader { Code = ShaderVinheta } };
        _camadaVinheta = new CanvasLayer { Layer = 1 };
        _camadaVinheta.AddChild(new ColorRect
        {
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _vinheta,
        });
        AddChild(_camadaVinheta);

        _camadaInterface = new CanvasLayer { Layer = 2 };
        AddChild(_camadaInterface);

        var raiz = new Control
        {
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Theme = Estilo.CriaTema(),
        };
        _camadaInterface.AddChild(raiz);

        _hud = new Hud { Position = new Vector2(12f, 12f) };
        raiz.AddChild(_hud);

        _mensagens = new PainelMensagens
        {
            AnchorTop = 1f,
            AnchorBottom = 1f,
            OffsetLeft = 12f,
            OffsetRight = 552f,
            OffsetTop = -12f,
            OffsetBottom = -12f,
            GrowVertical = Control.GrowDirection.Begin,
        };
        raiz.AddChild(_mensagens);

        var canto = _canto = new VBoxContainer
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            AnchorTop = 1f,
            AnchorBottom = 1f,
            OffsetLeft = -12f,
            OffsetRight = -12f,
            OffsetTop = -12f,
            OffsetBottom = -12f,
            GrowHorizontal = Control.GrowDirection.Begin,
            GrowVertical = Control.GrowDirection.Begin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        raiz.AddChild(canto);
        _cinta = new CintaItens();
        canto.AddChild(_cinta);
        _atalhos = Estilo.RotuloSolto("", Estilo.TextoSuave);
        _atalhos.HorizontalAlignment = HorizontalAlignment.Right;
        canto.AddChild(_atalhos);

        _dica = new DicaInteracao();
        raiz.AddChild(_dica);

        // Nada disto se clica: um botão do mouse pode ser a tecla de atacar
        void IgnoraMouse(Node no)
        {
            if (no is Control controle)
                controle.MouseFilter = Control.MouseFilterEnum.Ignore;
            foreach (var filho in no.GetChildren())
                IgnoraMouse(filho);
        }
        IgnoraMouse(raiz);

        // Overlays: inventário (I), diário (Q), personagem (C) e loja (E perto
        // do mercador) — começam ocultos e ficam sobre a interface principal
        _painelInventario = new PainelInventario { Visible = false };
        _painelInventario.ConsumivelPedido += Consome;
        _painelInventario.VagaPedida += (vaga, escolha) =>
        {
            Som.Toca(this, _partida.DefinirConsumivel(vaga, escolha) ? "vestir" : "negado", -8f);
            AtualizaInterface();
        };
        _painelInventario.Equipado += (item, lugar) => Equipa(() => _partida.Equipar(item, lugar));
        _painelInventario.Guardado += item => Equipa(() => _partida.Guardar(item));
        _painelInventario.ConjuntoPedido += conjunto => Equipa(() => _partida.AtivarConjunto(conjunto));
        raiz.AddChild(_painelInventario);
        _painelQuests = new PainelQuests { Visible = false };
        raiz.AddChild(_painelQuests);
        _painelMapa = new PainelMapa { Visible = false };
        raiz.AddChild(_painelMapa);
        _painelPersonagem = new PainelPersonagem { Visible = false };
        _painelPersonagem.PontoGasto += atributo => Pede(() => _partida.DistribuirPonto(atributo));
        _painelPersonagem.HabilidadesPedidas += () => AlternaPainel(_painelHabilidades);
        raiz.AddChild(_painelPersonagem);
        _painelHabilidades = new PainelHabilidades { Visible = false };
        _painelHabilidades.AtalhoPedido += DefineAtalho;
        raiz.AddChild(_painelHabilidades);
        _painelLoja = new PainelLoja { Visible = false };
        _painelLoja.Comprado += item => Negocia(() => _partida.Comprar(item));
        _painelLoja.Vendido += () => Negocia(_partida.VenderLembrancas);
        _painelLoja.Avulso += (item, quantos) => Negocia(() => _partida.Vender(item, quantos));
        _painelLoja.OficinaPedida += AbreOficina;
        _painelLoja.Redistribuido += () => Negocia(_partida.RedistribuirPontos);
        _painelLoja.Aprendido += Aprende;
        raiz.AddChild(_painelLoja);
        _painelOficina = new PainelOficina { Visible = false };
        _painelOficina.Pedida += Fabrica;
        raiz.AddChild(_painelOficina);
        _painelLeitura = new PainelLeitura { Visible = false };
        raiz.AddChild(_painelLeitura);
        CriaAbrigo(raiz);
    }

    // Um pedido ao Motor feito num painel: registra as mensagens e reexibe
    protected List<string> Pede(Func<List<string>> pedido)
    {
        Arma ADistancia() => _partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, Conjuntos.ADistancia))?.Detalhes as Arma;
        bool TemCajado() => _partida.Jogador.Inventario.Any(ii => ii.Detalhes is Cajado);
        bool TemArco() => _partida.Jogador.Inventario.Any(ii => ii.Detalhes is Arco);
        bool tinha = ADistancia() != null, tinhaCajado = TemCajado(), tinhaArco = TemArco();
        var mensagens = pedido();
        foreach (var mensagem in mensagens)
            _mensagens.AdicionaMensagem(mensagem);
        // Comprado, achado, feito ou equipado
        if (ADistancia() is Cajado && !(tinha && tinhaCajado))
            _mensagens.AdicionaMensagem($"O cajado vai no conjunto {Conjuntos.ADistancia}, o mesmo dos arcos: {Controles.Texto("conjunto_3")} o traz à mão. O dardo não gasta mana e procura quem está à frente; atacar e segurar {Controles.Texto("bloquear")} valem como no arco.\n");
        else if (!tinhaCajado && TemCajado() || !tinhaArco && TemArco() && ADistancia() is Cajado)
            _mensagens.AdicionaMensagem($"Arcos e cajados dividem o conjunto {Conjuntos.ADistancia}: o {(tinhaCajado ? "arco" : "cajado")} ficou na mochila. {Controles.Texto("abrir_inventario")} para trocá-los.\n");
        else if (!tinha && ADistancia() != null)
            _mensagens.AdicionaMensagem($"O arco tem o seu próprio conjunto: {Controles.Texto("conjunto_3")} o traz à mão. Atira para onde o mouse aponta ou, só com o teclado, no inimigo do lado em que você anda. Segurar {Controles.Texto("bloquear")} segura a mira.\n");
        AtualizaInterface();
        return mensagens;
    }

    private void Negocia(Func<List<string>> pedido)
    {
        int ouroAntes = _partida.Jogador.Ouro;
        _painelLoja.Resposta = string.Concat(Pede(pedido)).Trim();
        Som.Toca(this, _partida.Jogador.Ouro != ouroAntes ? "moeda" : "negado", -8f);
    }

    private void AbreOficina(Oficina oficina)
    {
        _painelOficina.Reinicia(oficina);
        AlternaPainel(_painelOficina);
    }

    // Se entregou, quem diz é o inventário: o som e o brilho vêm depois do fato
    private void Fabrica(Receita receita, int vezes)
    {
        int antes = _partida.Quantidade(receita.Resultado);
        string resposta = string.Join("\n", Pede(() => _partida.Fabricar(receita, vezes)).Select(m => m.Trim()));
        bool entregou = _partida.Quantidade(receita.Resultado) > antes;
        _painelOficina.Responde(resposta, entregou);
        Som.Toca(this, !entregou ? "negado" : receita.Oficina == Mundo.Forja ? "forja" : receita.Oficina == Mundo.Caldeirao ? "caldeirao" : "lapidar", -6f, 0.04f);
        if (entregou && _areaAtiva is AreaOficios patio)
            patio.Trabalha(receita.Oficina);
    }

    // Um pedido que muda o equipamento: o que mudou de fato é que se vê e se ouve. A
    // recarga do golpe já dado continua a mesma: trocar não a encurta
    private void Equipa(Func<List<string>> pedido)
    {
        var (arma, conjunto) = (_partida.ArmaSelecionada, _partida.Jogador.ConjuntoAtivo);
        string Onde() => string.Join(' ', _partida.Jogador.Inventario.Select(ii => ii.Lugar));
        string antes = Onde();
        var escudo = _partida.Jogador.Escudo;
        Pede(pedido);
        if (escudo == null && _partida.Jogador.Escudo is { } novo && _partida.Jogador.ConjuntoAtivo == conjunto)
            _mensagens.AdicionaMensagem($"Segure {Controles.Texto("bloquear")}: {novo.Nome} se ergue para o lado em que você anda. Cada golpe seguro gasta fôlego.\n");
        if (_uso?.Habilidade.Arma != null && _partida.ArmaSelecionada != _uso.Arma)
        {
            TerminaHabilidade();
            _areaAtiva.Jogador.LargaPose();
        }
        if (_partida.ArmaSelecionada != arma)
        {
            _habilidadePedida = 0; // o atalho agora é de outra habilidade
            _golpePedido = 0;
            AfrouxaCorda();
        }
        if (_partida.ArmaSelecionada != arma || _partida.Jogador.ConjuntoAtivo != conjunto)
        {
            Som.Toca(this, "trocar", -8f, 0.05f);
            _areaAtiva?.Jogador.MostraTroca(_partida.ArmaSelecionada.ID);
        }
        else
            Som.Toca(this, Onde() != antes ? "vestir" : "negado", -8f, 0.05f);
    }

    private const string ShaderVinheta = @"
shader_type canvas_item;
uniform float perigo = 0.0;
uniform float ritmo = 0.25;
void fragment() {
    vec2 d = (UV - 0.5) * vec2(1.0, 0.72);
    float pulso = perigo * (0.75 + ritmo * sin(TIME * 5.0));
    COLOR = vec4(mix(vec3(0.07, 0.04, 0.03), vec3(0.5, 0.05, 0.03), pulso), smoothstep(0.30, 0.75, length(d)) * (0.55 + 0.25 * pulso));
}";

    // O som ambiente e a música da área, e a dica "E  Ir para ...", que acompanha o personagem enquanto há uma saída
    // utilizável (SaidaLocal.PodeInteragir, que reflete o Local do Motor)
    public override void _Process(double delta)
    {
        _ambiencia.Atualiza(_areaAtiva?.SonsAmbiente ?? TelaTitulo.Sons, delta);
        _musica.Atualiza(_areaAtiva?.Musica ?? TelaTitulo.Musica, delta);
        Som.Abafa(_areaAtiva is { Abafada: true } || _telaMorte.Visible);
        if (!EmPausa)
            _partida.TempoDeJogo += delta;

        // Diante da Cidade, nada mais na tela
        bool cena = _areaAtiva is AreaAlto { EmCena: true };
        _hud.Modulate = _canto.Modulate = cena ? Colors.Transparent : Colors.White;
        if (cena)
            _mensagens.Visible = false; // volta sozinha com a próxima mensagem

        var saida = _areaAtiva?.Saidas.FirstOrDefault(s => s.PodeInteragir);
        string dica = EmPausa || cena ? null
            : saida != null ? DicaDaSaida(saida)
            : _areaAtiva.PontoPerto is { } ponto ? ponto.Dica
            : PodeNegociar ? (_areaAtiva.LojaPerto.Itens.Count > 0 ? "Negociar: " : "Treinar: ") + _areaAtiva.LojaPerto.Mercador
            : null;
        if (dica == null)
            _dica.Esconde();
        else
            _dica.Mostra(dica, _areaAtiva.Jogador.GetGlobalTransformWithCanvas().Origin, _areaAtiva.FalaAcima || _areaAtiva.PontoPerto != null);
    }

    // Golpes no ritmo do Motor: segurar a tecla repete; apertar mais rápido
    // que o intervalo não ataca mais
    public override void _PhysicsProcess(double delta)
    {
        if (EmPausa)
            return;

        _recargaGolpe = Math.Max(0, _recargaGolpe - delta);
        _golpePedido -= delta;
        _areaAtiva.Jogador.PassoDoArco = 1f; // quem o reduz é o CorreArco, a cada passo
        _cinta.MostraEsquiva(_areaAtiva.Jogador.FracaoDaEspera);
        _mensagens.MaximoDeLinhas = _areaAtiva.Grupo.Numeroso ? 2 : 5; // em grupo, o chão importa mais
        CorreHabilidades(delta);
        CorreEscudo();
        if (_partida.ArmaSelecionada is ArmaADistancia arco)
            CorreArco(arco, delta);
        else if (_uso == null && _recargaGolpe <= 0 && _areaAtiva.Jogador.PodeGolpear && (_golpePedido > 0 || Input.IsActionPressed(Controles.Atacar) && !SegurandoEscudo))
        {
            _golpePedido = 0;
            _recargaGolpe = _recargaTotal = IntervaloGolpe;
            _depoisDoTiro = false;
            AtacarInimigo();
        }
        _cinta.MostraRecarga((float)(_recargaGolpe / _recargaTotal));
    }

    private double IntervaloGolpe => _partida.Jogador.IntervaloCom(_partida.ArmaSelecionada);

    // Perto do mercador do Local, sem uma saída disputando a tecla E
    private bool PodeNegociar => _areaAtiva is { LojaPerto: not null }
        && _areaAtiva.PontoPerto == null && !_areaAtiva.Saidas.Any(s => s.PodeInteragir);

    // Os Locais que já têm mapa 2D. Novos Locais = nova classe de área +
    // uma linha aqui.
    protected virtual AreaLocal CriaArea(Local local)
    {
        return local.ID switch
        {
            Mundo.LOCAL_ID_CASA                   => new AreaCasa(local),
            Mundo.LOCAL_ID_PRACA                  => new AreaPraca(local),
            Mundo.LOCAL_ID_POSTO_DE_GUARDA        => new AreaPosto(local),
            Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS => new AreaCabana(local),
            Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS => new AreaJardim(local),
            Mundo.LOCAL_ID_CASA_DA_FAZENDA        => new AreaFazenda(local),
            Mundo.LOCAL_ID_AREA_DOS_CAMPONESES    => new AreaCamponeses(local),
            Mundo.LOCAL_ID_PONTE                  => new AreaPonte(local),
            Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS      => new AreaFloresta(local),
            Mundo.LOCAL_ID_ESTRADA_VELHA          => new AreaEstrada(local),
            Mundo.LOCAL_ID_POUSO_DA_LEGUA         => new AreaPouso(local),
            Mundo.LOCAL_ID_BREJO_DO_VAU           => new AreaBrejo(local),
            Mundo.LOCAL_ID_CAMPANARIO             => new AreaCampanario(local),
            Mundo.LOCAL_ID_LADEIRA                => new AreaLadeira(local),
            Mundo.LOCAL_ID_FAROL                  => new AreaFarol(local),
            Mundo.LOCAL_ID_RIBEIRA                => new AreaRibeira(local),
            Mundo.LOCAL_ID_PONTE_DOS_ARCOS        => new AreaPonteArcos(local),
            Mundo.LOCAL_ID_ALTO_DA_VIGIA          => new AreaAlto(local),
            Mundo.LOCAL_ID_SOLEIRA                => new AreaSoleira(local),
            Mundo.LOCAL_ID_ESTALAGEM              => new AreaEstalagem(local),
            Mundo.LOCAL_ID_PATIO_DOS_OFICIOS      => new AreaOficios(local),
            Mundo.LOCAL_ID_RUA_DAS_CANDEIAS       => new AreaCandeias(local),
            Mundo.LOCAL_ID_CASA_DA_JANELA         => new AreaJanela(local),
            LocalDeTeste                          => new CampoDeTeste(local),
            _ => null, // Local sem área 2D
        };
    }

    // Troca a área visual quando o Motor muda o Local. O estado de RPG
    // (Partida/Jogador) nunca é recriado: só a apresentação muda.
    private void TrocaArea()
    {
        var local = _partida.Jogador.LocalAtual;

        if (ReferenceEquals(_areaAtiva?.Local, local))
            return; // já está na área correta (evita remontar a cena à toa)

        var nova = CriaArea(local);
        if (nova == null)
            return; // Local sem área 2D: mantém a área visual atual

        RetiraArea();
        nova.ProcessMode = ProcessModeEnum.Pausable;
        nova.Cria(_spawnDestino, _acordaNaCama);
        nova.Jogador.Veste(_partida.Jogador);
        _spawnDestino = null;
        _areaAtiva = nova;
        AddChild(nova);

        foreach (var saida in nova.Saidas)
            saida.SaidaUsada += MoverPara;

        // O inimigo da área sinaliza quando está em posição de atacar;
        // as regras (dano, morte, respawn) são todas do Motor
        nova.InimigoAtacou += AoInimigoAtacou;
        nova.InimigoDisparou += AoInimigoDisparou;
        nova.InimigoSocorreu += AoInimigoSocorreu;
        nova.Grupo.QuemSocorrer = m => _partida?.QuemSocorrer(m);
        nova.UsouCama += AbreAbrigo;
        if (nova is AreaOficios oficios)
            oficios.Fabrica += AbreOficina;
        if (nova is AreaAberta aberta)
            aberta.Descanso += Descansa;
    }

    // A área antiga (jogador e inimigos são CharacterBody2D) vai para longe e
    // para de ser processada; o Free acontece em timer (fora do passo de
    // física): liberar um corpo físico durante a física deixa o corpo fantasma
    // no espaço físico e novos corpos colidem com ele
    protected void RetiraArea()
    {
        if (_areaAtiva == null)
            return;
        AfrouxaCorda();
        var antiga = _areaAtiva;
        _areaAtiva = null;
        antiga.Visible = false;
        antiga.Position = new Vector2(0f, -100000f);
        antiga.ProcessMode = Node.ProcessModeEnum.Disabled;
        GetTree().CreateTimer(1f).Timeout += antiga.Free;
    }

    // O inimigo (apresentação) sinalizou que está em posição de atacar.
    // O Godot não aplica dano: o Motor (Partida.AtaqueDoMonstro com o Monstro
    // desse inimigo) decide dano, morte, ouro e respawn, e a interface
    // apresenta o resultado (a morte: ver Jogo.Refugio).
    private void AoInimigoAtacou(Inimigo2D inimigo)
    {
        var defesaAntes = _partida.UltimaDefesa;
        if (!AtingeJogador(inimigo.Position, () => _partida.AtaqueDoMonstro(inimigo.Monstro, Chega(inimigo.RumoDoGolpe, inimigo.Bloqueavel))))
            return;
        if (_partida?.UltimaDefesa is { Desfecho: Desfecho.Segurou } defesa && !ReferenceEquals(defesa, defesaAntes))
            inimigo.Detem();
        else if (inimigo.Morde && _areaAtiva != null)
            Efeitos.Mordida(_areaAtiva, _areaAtiva.Jogador.Position);
    }

    // Um inimigo terminou de acudir outro: quem ganha vida, e quanta, é do Motor
    private void AoInimigoSocorreu(Inimigo2D inimigo, Monstro ferido)
    {
        var feridos = _areaAtiva.Inimigos.ToDictionary(i => i.Monstro, i => i.Monstro.VidaAtual);
        if (_partida.Socorrer(inimigo.Monstro, ferido) is { } curado && _areaAtiva.Inimigos.Find(i => i.Monstro == curado) is { } visual)
            visual.MostraSocorro(curado.VidaAtual - feridos[curado]);
    }

    // O inimigo lançou um projétil: o Motor registra o Disparo, e a área o põe
    // em voo. O que ele causar, o Motor decide quando chegar
    private void AoInimigoDisparou(Inimigo2D inimigo, Vector2 direcao)
    {
        var disparo = _partida.Disparar(inimigo.Monstro);
        if (disparo == null)
            return;
        if (inimigo.Cobre)
        {
            // Em volta de onde ele está agora; sem direção, bem em cima
            _areaAtiva.AddChild(new Campanula2D(disparo, _areaAtiva.Jogador, inimigo.Position, _areaAtiva.Jogador.Position + direcao * 78f)
            {
                AoFechar = c =>
                {
                    if (!AtingeJogador(c.Origem, () => _partida.AcertoDoDisparo(c.Disparo, Chega(Vector2.Up, false))))
                        _partida?.DisparoPerdido(c.Disparo);
                },
                AoSePerder = c => _partida?.DisparoPerdido(c.Disparo),
            });
            return;
        }
        _areaAtiva.Lanca(new Projetil2D(disparo, _areaAtiva.Jogador, inimigo.Position + direcao * 12f, direcao)
        {
            Folha = inimigo.FolhaDoProjetil,
            Cor = new Color(inimigo.FolhaDoProjetil switch { "onda" => "8fd8ff", "faisca" => "ffc85a", _ => "ff7ad8" }),
            AoEncontrar = p =>
            {
                int aparos = _partida.Aparos; // aparado, também acaba ali
                return AtingeJogador(_areaAtiva.Jogador.Position - p.Direcao * 40f, () => _partida.AcertoDoDisparo(p.Disparo, Chega(-p.Direcao))) || _partida?.Aparos > aparos;
            },
            AoSePerder = p => _partida?.DisparoPerdido(p.Disparo),
        });
    }

    // Todo ataque que alcança o jogador passa por aqui, com o ponto de onde veio.
    // Falso: ele não foi atingido (a esquiva, ou o Revide, que apara)
    private bool AtingeJogador(Vector2 origem, Func<List<string>> ataque)
    {
        // Outro golpe deste mesmo quadro já o derrubou: a área está de saída
        if (_emTransicao || _areaAtiva.Local.ID != _partida.Jogador.LocalAtual.ID)
            return false;
        if (_areaAtiva.Jogador.Intocavel)
        {
            Efeitos.Esquivou(_areaAtiva, _areaAtiva.Jogador.Position, _areaAtiva.Jogador.ZoomCamera);
            return false;
        }

        var morteAntes = _partida.UltimaMorte;
        int levelAntes = _partida.Jogador.Level, concluidasAntes = _partida.Jogador.Quests.Count(q => q.Completado);
        int vidaAntes = _partida.Jogador.VidaAtual, barreiraAntes = _partida.Barreira;
        var defesaAntes = _partida.UltimaDefesa;

        // Em guarda, quem golpeia pode sair ferido, ou cair
        int aparosAntes = _partida.Aparos;
        if (_partida.Guarda > 0)
        {
            ApresentaGolpe(_areaAtiva.Inimigos.ToList(), ataque, 90f);
            if (_partida.Aparos > aparosAntes)
            {
                var eu = _areaAtiva.Jogador;
                Som.Toca(this, "aparo", -4f, 0.05f);
                Efeitos.Faiscas(_areaAtiva, eu.Position + new Vector2(0, -14) + (origem - eu.Position).Normalized() * 12f, (origem - eu.Position).Normalized());
                Efeitos.Texto(_areaAtiva, eu.Position + new Vector2(0, -8), "aparou", Estilo.Latao, eu.ZoomCamera);
                return false;
            }
        }
        else
            foreach (var mensagem in ataque())
                _mensagens.AdicionaMensagem(mensagem);

        if (!ReferenceEquals(_partida.UltimaMorte, morteAntes))
        {
            Cai(_partida.UltimaMorte, levelAntes, concluidasAntes);
            return true;
        }

        var jogador2d = _areaAtiva.Jogador;
        int dano = vidaAntes - _partida.Jogador.VidaAtual;
        bool segurou = _partida.UltimaDefesa is { } defesa && !ReferenceEquals(defesa, defesaAntes) && MostraDefesa(defesa, origem, dano);
        if (barreiraAntes > _partida.Barreira)
        {
            Efeitos.Defendeu(_areaAtiva, jogador2d.Position, $"absorveu {barreiraAntes - _partida.Barreira}", Estilo.ManaClara, jogador2d.ZoomCamera);
            Som.Toca(this, _partida.Barreira > 0 ? "bloqueio_magico" : "barreira_quebra", -7f, 0.05f);
            if (_partida.Barreira == 0)
                _areaAtiva.AddChild(Efeito("arcano_estalo", jogador2d.Position));
        }
        if (dano > 0 && !segurou)
        {
            Som.Toca(this, "dano", -6f, 0.08f);
            SacodeCorda();
            jogador2d.MostraDano();
            Efeitos.DanoSofrido(_areaAtiva, jogador2d.Position, origem, dano, jogador2d.ZoomCamera);
        }
        AtualizaInterface();
        return true;
    }

    // Painéis e ações por tecla, via Input Map (project.godot) e as escolhas do
    // jogador (Controles). ESC é a ação embutida ui_cancel, que não muda. Com um
    // menu aberto ou durante uma transição, as teclas do jogo não valem.
    // Vale o próprio evento (e não Input.IsActionJustPressed, que continua
    // verdadeiro para os outros eventos do mesmo quadro, como o do mouse)
    public override void _UnhandledInput(InputEvent evento)
    {
        NotaAparelho(evento);
        if (_emTransicao)
        {
            if (_telaMorte.Visible && (evento.IsActionPressed("interagir") || evento.IsActionPressed("ui_accept") || evento.IsActionPressed("ui_cancel")))
                _telaMorte.Apressa();
            return;
        }
        if (evento.IsActionPressed("alternar_musica"))
            AlternaMusica();
        else if (evento.IsActionPressed("ui_cancel"))
            Volta();
        else if (_partida == null || _menus.Count > 0)
            return;
        else if (evento.IsActionPressed("abrir_inventario"))
            AlternaPainel(_painelInventario);
        else if (evento.IsActionPressed("abrir_personagem"))
            AlternaPainel(_painelPersonagem);
        else if (evento.IsActionPressed("abrir_habilidades"))
            AlternaPainel(_painelHabilidades);
        else if (evento.IsActionPressed("abrir_quests"))
            AlternaPainel(_painelQuests);
        else if (evento.IsActionPressed("abrir_mapa"))
            AlternaPainel(_painelMapa);
        else if (evento.IsActionPressed("interagir"))
            Interage();
        else if (evento.IsActionPressed("atacar") && _painelAberto == null)
            _golpePedido = MemoriaDoGolpe;
        else if (evento.IsActionPressed("esquivar") && _painelAberto == null)
            _areaAtiva.Jogador.PedeEsquiva();
        else if (evento.IsActionPressed("bloquear") && _painelAberto == null)
        {
            if (_partida.ArmaSelecionada is not ArmaADistancia && (_partida.Jogador.Escudo == null || _partida.Ruptura > 0))
                Recusa(_partida.ImpedeEscudo);
        }
        else if (evento.IsActionPressed(AcaoDoAtalho(0)) && _painelAberto == null)
            PedeHabilidade(0);
        else if (evento.IsActionPressed(AcaoDoAtalho(1)) && _painelAberto == null)
            PedeHabilidade(1);
        else if (evento.IsActionPressed("usar_pocao"))
            UsaVaga(0);
        else if (evento.IsActionPressed("usar_consumivel_2"))
            UsaVaga(1);
        else if (evento.IsActionPressed("trocar_arma"))
            TrocarConjunto();
        else if (Enumerable.Range(1, Conjuntos.Total).FirstOrDefault(c => evento.IsActionPressed($"conjunto_{c}")) is > 0 and var conjunto)
            UsaConjunto(conjunto);
        else if (evento.IsActionPressed("salvar_jogo"))
            PedeSalvar();
        else if (evento.IsActionPressed("carregar_jogo"))
            PedeCarregar();
    }

    // Abre/fecha o painel pedido (ao abrir, fecha o que estiver aberto) e
    // relê o conteúdo do estado real do Motor. O jogo fica parado enquanto há
    // um painel: ler e decidir não custa vida
    private void AlternaPainel(PainelJanela painel)
    {
        bool abre = _painelAberto != painel;
        FechaPainelAberto();
        if (!abre)
            return;

        _painelAberto = painel;
        painel.Mostra(_partida);
        _golpePedido = _habilidadePedida = 0;
        AfrouxaCorda();
        AtualizaPausa();
    }

    protected void FechaPainelAberto()
    {
        if (_painelAberto == null)
            return;

        _painelAberto.Visible = false;
        _painelAberto = null;
        AtualizaPausa();
    }

    // A tecla E: fecha o que ela abriu ou, perto de algo, usa. As saídas cuidam
    // de si (SaidaLocal) e têm a preferência
    protected void Interage()
    {
        if (_painelAberto == _painelLeitura || _painelAberto == _painelOficina)
            FechaPainelAberto();
        else if (_painelAberto == null && _areaAtiva.PontoPerto is { } ponto && !_areaAtiva.Saidas.Any(s => s.PodeInteragir))
            Examina(ponto);
        else
            AlternaLoja();
    }

    // O que está ali, o que impede e o que entrega, tudo é do Motor
    // Nesta área algo acontece, e as palavras vêm depois. Trocada a área, nada espera
    private AreaLocal _areaDaEspera;
    private bool VendoAntes => _areaDaEspera != null && _areaDaEspera == _areaAtiva;

    private void Examina(PontoInteresse ponto)
    {
        if (VendoAntes)
            return;
        if (ponto.Achado is not { } achado)
        {
            ponto.Gesto();
            return;
        }
        string texto = _partida.TextoDe(achado);
        bool impedido = _partida.Impedido(achado);
        if (impedido && achado.ItemExigido == null)
        {
            Avisa(texto, true);
            Som.Toca(this, "negado", -8f);
            return;
        }

        bool novo = !impedido && !_partida.Jogador.Fez(achado.ID);
        int concluidasAntes = _partida.Jogador.Quests.Count(q => q.Completado), levelAntes = _partida.Jogador.Level;
        string ganhos = string.Join("\n", string.Concat(Pede(() => _partida.Examinar(achado))).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        _painelLeitura.Escreve(achado.Titulo, texto, ganhos);
        if (_partida.Jogador.Quests.Count(q => q.Completado) > concluidasAntes)
            Som.Toca(this, "quest", -4f);
        ApresentaNivel(levelAntes);

        void LeDepois(double espera)
        {
            var area = _areaAtiva;
            _areaDaEspera = area;
            GetTree().CreateTimer(espera, false).Timeout += () =>
            {
                if (_areaDaEspera == area)
                    _areaDaEspera = null;
                if (_areaAtiva == area && !EmPausa)
                    AlternaPainel(_painelLeitura);
            };
        }
        if (novo && _areaAtiva.Local.Passagens.FirstOrDefault(p => p.Tranca == achado) is { } atalho)
        {
            // Vê-se a passagem se abrir antes de ler o que ela é
            Som.Toca(this, "tranca", -5f);
            foreach (int lado in new[] { -1, 1 })
                Efeitos.PoeiraDoChao(_areaAtiva, ponto.Position + new Vector2(lado * 22, -6), new Vector2(lado, 0));
            Avisa($"Atalho aberto: {_areaAtiva.Local.Nome} e {atalho.Destino.Nome}");
            LeDepois(1.1);
            return;
        }
        if (novo && _areaAtiva is AreaCampanario vila && achado.ID == Mundo.ACHADO_ID_SINO)
        {
            // Primeiro o som; as palavras vêm quando ele assenta, e a resposta, depois delas
            vila.Soa();
            LeDepois(3.2);
            GetTree().CreateTimer(7.5).Timeout += () =>
            {
                if (_areaAtiva == vila)
                    Som.Toca(this, "sino_longe", -7f);
            };
            return;
        }
        if (novo && achado.ID == Mundo.ACHADO_ID_TEO && _areaAtiva is AreaRibeira ribeira)
        {
            ribeira.ViraEspelho();
            LeDepois(2.2);
            return;
        }
        if (novo && achado.ID == Mundo.ACHADO_ID_ESPELHO_DA_PONTE && _areaAtiva is AreaPonteArcos ponte)
        {
            ponte.ViraEspelho();
            LeDepois(1.6);
            return;
        }
        if (novo && achado.ID == Mundo.ACHADO_ID_CIDADE && _areaAtiva is AreaAlto alto)
        {
            alto.Revela();
            LeDepois(AreaAlto.Duracao);
            return;
        }
        Som.Toca(this, novo && achado.Ouro > 0 ? "bau" : "papel", -8f);
        AlternaPainel(_painelLeitura);
    }

    // Junto ao fogo: a tela escurece por um instante e o mundo se refaz
    private void Descansa()
    {
        Pede(_partida.Descansar);
        Som.Toca(this, "descanso", -8f);
        Avisa("Você descansou. A estrada voltou a ter passos.");
        if (_emTransicao)
            return;
        var tween = _cortina.CreateTween();
        tween.TweenProperty(_cortina, "modulate", Colors.White, 0.35);
        tween.TweenProperty(_cortina, "modulate", Colors.Transparent, 0.7).SetDelay(0.25);
    }

    private void AlternaLoja()
    {
        if (_painelAberto == _painelLoja)
            FechaPainelAberto();
        else if (_painelAberto == null && PodeNegociar)
        {
            _painelLoja.Reinicia();
            _painelLoja.Loja = _areaAtiva.LojaPerto;
            AlternaPainel(_painelLoja);
        }
    }

    // Entrada de movimento vinda de uma saída da área 2D: registra o ponto de
    // entrada (spawn contextual) e segue o fluxo normal.
    private void MoverPara(SaidaLocal saida)
    {
        if (VendoAntes)
            return; // o texto do que acaba de se abrir ainda vem
        // Um atalho fechado deste lado se abre dali mesmo
        if (_partida.TrancaDaqui(saida.Destino) is { } tranca)
        {
            Examina(_areaAtiva.Pontos.First(p => p.Achado == tranca));
            return;
        }
        _spawnDestino = saida.PosicaoEntradaDestino;
        MoverPara(saida.Destino);
    }

    // Única entrada de movimento, independente de quem originou a solicitação
    // (as saídas de cada área 2D). As regras (gate, cura, quests, monstros)
    // são todas da Partida.
    private void MoverPara(Local destino)
    {
        if (destino == null)
            return;

        var origem = _partida.Jogador.LocalAtual;
        var bloqueio = _partida.Bloqueio(destino);
        int concluidasAntes = _partida.Jogador.Quests.Count(q => q.Completado);
        int levelAntes = _partida.Jogador.Level;
        foreach (var mensagem in _partida.MoverPara(destino))
            _mensagens.AdicionaMensagem(mensagem);
        if (_partida.Jogador.Quests.Count(q => q.Completado) > concluidasAntes)
            Som.Toca(this, "quest", -4f);

        if (ReferenceEquals(origem, _partida.Jogador.LocalAtual))
            _spawnDestino = null; // a saída recusada não vale para a próxima
        if (bloqueio != null)
        {
            Avisa(bloqueio.Aviso, true);
            Som.Toca(this, "negado", -5f);
        }
        AtualizaInterface();
        // Entre uma área e outra a tela muda toda, e uma pausa de 20 ms não se vê: melhor recolher o lixo aqui do que
        // deixar o .NET juntar dezenas de MB e parar por 50 ms no meio de uma luta
        if (!ReferenceEquals(origem, _partida.Jogador.LocalAtual))
            GC.Collect(0, GCCollectionMode.Forced, true);
        ApresentaPasse(origem, destino);
        ApresentaNivel(levelAntes);
    }

    // O jogador subiu de nível (decisão do Motor): fanfarra e aviso sobre ele
    private void ApresentaNivel(int levelAntes)
    {
        if (_partida.Jogador.Level <= levelAntes)
            return;

        var jogador2d = _areaAtiva.Jogador;
        Som.Toca(this, "nivel", -6f);
        Efeitos.Ganho(_areaAtiva, jogador2d.Position, $"Nível {_partida.Jogador.Level}!", jogador2d.ZoomCamera, 3); // acima do loot
        Ambiente.Brilho(jogador2d, new Vector2(0, -12), 46f, new Color(1f, 0.85f, 0.4f, 0f), false)
            .CreateTween().TweenProperty(jogador2d.GetChild(-1), "modulate:a", 0f, 1.4).From(0.7f);
    }

    // Chegando do povoado a um Local que exige um item (o Posto e o Passe de
    // Aventureiro), o passe é mostrado: aceito, se o Motor deixou entrar;
    // recusado, se o jogador continua onde estava
    private void ApresentaPasse(Local origem, Local destino)
    {
        if (destino.ItemNecessarioEntrar == null || ReferenceEquals(origem, destino) || !ReferenceEquals(origem, destino.LocalParaOeste))
            return;

        bool aceito = ReferenceEquals(_partida.Jogador.LocalAtual, destino);
        Som.Toca(this, aceito ? "selo" : "negado", -5f);
        Efeitos.Passe(_areaAtiva, _areaAtiva.Jogador.Position, aceito);
        if (_areaAtiva is AreaPosto posto)
            posto.Continencia();
    }

    // Ataque corpo a corpo: o Godot decide quem está na frente e ao alcance; o
    // Motor (Partida.AtaqueDoJogador) limita quantos a arma atinge e aplica
    // dano, crítico, morte, XP, ouro e loot. O ritmo é de _PhysicsProcess
    private void AtacarInimigo()
    {
        var arma = _partida.ArmaSelecionada;
        if (_areaAtiva == null)
            return;
        _partida.AbreGuarda(); // também o golpe no vazio

        // Além do primeiro, só quem está do mesmo lado que ele
        var jogador2d = _areaAtiva.Jogador;
        var alvos = Preferidos(Pixels(arma.Alcance));

        // O golpe aparece sempre (resposta imediata à tecla): na direção do
        // alvo ou, no vazio, para onde o personagem está virado
        var direcaoGolpe = alvos.Count > 0 ? (alvos[0].Position - jogador2d.Position).Normalized() : jogador2d.TemEscudo ? jogador2d.Frente : jogador2d.Direcao;
        Efeitos.Golpe(_areaAtiva, jogador2d.Position, direcaoGolpe, (float)arma.Alcance);
        jogador2d.MostraAtaque(direcaoGolpe, arma.ID);
        Som.Toca(this, "golpe", -8f, 0.1f);

        if (alvos.Count == 0)
            return;

        alvos.RemoveAll(i => i != alvos[0] && (i.Position - jogador2d.Position).Dot(direcaoGolpe) <= 0f);
        // Arma mais lenta, empurrão maior
        ApresentaGolpe(alvos, () => _partida.AtaqueDoJogador(arma, alvos.Select(i => i.Monstro).ToArray()), 140f * (float)arma.Intervalo);
    }

    // Os momentos do combate que têm um efeito visual. Sempre depois de o Motor decidir: aqui só
    // se mostra. O laboratório (Experimentos/LaboratorioVFX) troca alguns, para comparar
    protected enum Momento { Corte, Critico, Impacto, Pancada, Bloqueio, BloqueioMagico, Flecha, Dardo, Orbe, Pulso, Cura, Mana }

    protected virtual EfeitoVisual Efeito(string nome, Vector2 onde, Vector2 rumo = default, double dura = 0) => new(nome, onde, rumo) { Dura = dura };

    // onde: os pés de quem recebe. rumo: para onde vai o golpe ou, no bloqueio, de onde ele veio
    protected virtual void Apresenta(Momento momento, Vector2 onde, Vector2 rumo, float alcance = 0f)
    {
        var eu = _areaAtiva.Jogador;
        switch (momento)
        {
            case Momento.Corte:
                _areaAtiva.AddChild(Efeito("corte", onde, rumo));
                break;
            case Momento.Critico:
                _areaAtiva.AddChild(Efeito("corte_critico", onde, rumo));
                if (_uso is not { Habilidade: { Atordoa: > 0, Forma: Forma.EmVolta or Forma.Alvo } }) // estas já tremem, e mais
                    eu.Treme(0.6f);
                break;
            case Momento.Impacto:
                _areaAtiva.AddChild(Efeito("martelo", onde));
                break;
            case Momento.Pancada: // a folha tem dois tamanhos; até onde o golpe vai, quem diz é o anel
                Efeitos.Anel(_areaAtiva, onde, alcance, 0.25, Estilo.Latao, 4f);
                _areaAtiva.AddChild(Efeito(alcance < 98f ? "martelo_area" : "martelo_area_maior", onde));
                break;
            case Momento.Bloqueio or Momento.BloqueioMagico:
                _areaAtiva.AddChild(Efeito("bloqueio", onde, rumo));
                if (momento == Momento.BloqueioMagico)
                    Efeitos.Respingo(_areaAtiva, onde + new Vector2(0, -12) + rumo * 14f, new Color("b9e2ff"));
                break;
            case Momento.Flecha:
                Efeitos.Lascas(_areaAtiva, onde + new Vector2(0, -Flecha2D.Altura), -rumo);
                break;
            case Momento.Dardo:
                _areaAtiva.AddChild(Efeito("arcano_estalo", onde));
                break;
            case Momento.Orbe:
                _areaAtiva.AddChild(Efeito("arcano_impacto_violeta", onde));
                eu.Treme(0.6f);
                break;
            case Momento.Pulso: // a folha é do tamanho dele; se um dia mudar, o anel ainda diz até onde vai
                Efeitos.Anel(_areaAtiva, onde, alcance, 0.25, Estilo.ManaClara, 3f);
                _areaAtiva.AddChild(Efeito("arcano_pulso", onde));
                break;
            case Momento.Mana:
                eu.AddChild(Efeito("arcano_conjura", Vector2.Zero, dura: 0.6));
                break;
            case Momento.Cura: // acompanha quem bebeu
                eu.AddChild(Efeito("cura", Vector2.Zero));
                break;
        }
    }

    // O impacto de cada golpe corpo a corpo, conforme a arma. O crítico, só quando o Motor diz
    private void ApresentaImpactos(IEnumerable<(Golpe Golpe, Vector2 Onde, Vector2 Rumo)> golpes)
    {
        var tipo = _partida.ArmaSelecionada.Tipo;
        // O que é de peso bate uma vez só, por mais que atinja; e, na pancada em área, já bateu
        bool bateu = _uso is { Habilidade: { Forma: Forma.EmVolta, Atordoa: > 0 } };
        foreach (var (golpe, onde, rumo) in golpes)
        {
            // Uma onda já se mostrou inteira: em cada um, só umas centelhas
            if (golpe.Tipo == TipoDeDano.Arcano)
            {
                Efeitos.Respingo(_areaAtiva, onde + new Vector2(0, -12), golpe.Critico ? Estilo.Pergaminho : Estilo.ManaClara);
                continue;
            }
            if (!bateu && tipo is (TipoDeArma.Martelo or TipoDeArma.Porrete))
            {
                bateu = true;
                Apresenta(Momento.Impacto, onde, rumo);
            }
            if (golpe.Critico)
                Apresenta(Momento.Critico, onde, rumo);
            else if (tipo is TipoDeArma.Espada or TipoDeArma.Faca or TipoDeArma.Lanca)
                Apresenta(Momento.Corte, onde, rumo);
        }
    }

    // Um golpe do jogador, comum ou de uma habilidade: o Motor resolve, e aqui se mostra o
    // que mudou. semFerir: empurra mesmo quem não sofreu dano
    private void ApresentaGolpe(List<Inimigo2D> alvos, Func<List<string>> golpe, float empurrao, bool semFerir = false, Flecha2D daFlecha = null)
    {
        var jogador2d = _areaAtiva.Jogador;
        int ouroAntes = _partida.Jogador.Ouro;
        int levelAntes = _partida.Jogador.Level;
        var itensAntes = _partida.Jogador.Inventario.GroupBy(ii => ii.Detalhes.ID).ToDictionary(g => g.Key, g => g.Sum(ii => ii.Quantidade));
        foreach (var mensagem in golpe())
            _mensagens.AdicionaMensagem(mensagem);

        // Apresentação do resultado decidido pelo Motor
        var golpes = _partida.Golpes;
        float zoom = jogador2d.ZoomCamera;
        if (golpes.Any(g => g.Dano > 0))
            Som.Toca(this, "acerto", -6f, 0.1f);
        Inimigo2D derrotado = null;
        var impactos = new List<(Golpe, Vector2, Vector2)>();
        foreach (var alvo in alvos)
        {
            var levou = golpes.FirstOrDefault(g => g.Alvo == alvo.Monstro);
            int dano = levou?.Dano ?? 0;
            var lado = daFlecha?.Direcao ?? (alvo.Position - jogador2d.Position).Normalized();
            if (dano <= 0)
            {
                if (semFerir)
                    alvo.MostraGolpe(lado, empurrao);
                continue; // além do que a arma alcança
            }

            // Claro o que ele causa, vermelho o que ele sofre
            Efeitos.Texto(_areaAtiva, alvo.PontoDano, $"-{dano}", Estilo.Pergaminho, zoom);
            if (daFlecha == null)
                impactos.Add((levou, alvo.Position, lado));
            if (alvo.Monstro.VidaAtual > 0)
                alvo.MostraGolpe(lado, empurrao, daFlecha == null || daFlecha.Flecha.Habilidade is { Interrompe: true }, daFlecha != null);
            else // derrotado, ele some na poeira
            {
                derrotado ??= alvo;
                Efeitos.Poeira(_areaAtiva, alvo.Position);
                alvo.MostraQueda();
                if (daFlecha != null) // quem estava ao lado viu de onde ela veio
                    _areaAtiva.Grupo.Golpeou(alvo, true);
            }
        }

        ApresentaImpactos(impactos);

        if (derrotado != null)
        {
            Som.Toca(this, "derrota", -8f);

            // A recompensa que o Motor creditou (diferença de ouro e de
            // inventário) sobe de onde o inimigo caiu
            if (_partida.Jogador.Ouro > ouroAntes)
                Efeitos.Recompensa(_areaAtiva, derrotado.Position, "ouro", _partida.Jogador.Ouro - ouroAntes, zoom);
            foreach (var item in _partida.Jogador.Inventario.GroupBy(ii => ii.Detalhes))
            {
                int ganho = item.Sum(ii => ii.Quantidade) - itensAntes.GetValueOrDefault(item.Key.ID);
                if (ganho > 0)
                    Efeitos.Recompensa(_areaAtiva, derrotado.Position, item.Key.Nome, ganho, zoom, item.Key.ID);
            }
            if (_partida.Jogador.Ouro > ouroAntes)
                Som.Toca(this, "moeda", -10f);
        }

        AtualizaInterface();
        ApresentaNivel(levelAntes);
    }

    // A tecla de uma vaga de consumível: o que ela usa agora é do Motor
    private void UsaVaga(int vaga)
    {
        if (_partida.ConsumivelDaVaga(vaga) is { } item)
            Consome(item);
        else if (_painelAberto == null)
            Recusa("vaga vazia");
    }

    // Usa um consumível, por uma tecla ou pela mochila: as regras (cura, teto na vida
    // máxima, consumo, vida cheia, nenhum, cedo demais) são todas do Motor.
    // Não consome turno: o monstro não contra-ataca
    private void Consome(Consumivel item)
    {
        int vidaAntes = _partida.Jogador.VidaAtual;
        double manaAntes = _partida.Mana;
        bool precisa = item is PocaoMana ? manaAntes < _partida.Jogador.ManaMaxima : vidaAntes < _partida.Jogador.VidaMaximaEfetiva;
        bool acabou = _partida.Quantidade(item) == 0;
        double falta = _partida.RecargaDe(item);
        foreach (var mensagem in _partida.UsarConsumivel(item))
            _mensagens.AdicionaMensagem(mensagem);

        int cura = _partida.Jogador.VidaAtual - vidaAntes;
        if (cura > 0 && _areaAtiva != null)
        {
            var jogador2d = _areaAtiva.Jogador;
            Som.Toca(this, "gole", -8f);
            Efeitos.Texto(_areaAtiva, jogador2d.Position, $"+{cura}", Estilo.Cura, jogador2d.ZoomCamera);
            Apresenta(Momento.Cura, jogador2d.Position, Vector2.Zero);
        }
        else if (_partida.Mana > manaAntes && _areaAtiva != null)
        {
            var jogador2d = _areaAtiva.Jogador;
            Som.Toca(this, "gole", -8f);
            Efeitos.Texto(_areaAtiva, jogador2d.Position, $"+{Math.Round(_partida.Mana - manaAntes)} de mana", Estilo.ManaClara, jogador2d.ZoomCamera);
            Apresenta(Momento.Mana, jogador2d.Position, Vector2.Zero);
        }
        else if (precisa && _painelAberto == null && (acabou || falta > 0)) // na mochila, a ficha já diz
            Recusa(acabou ? $"sem {item.Nome}" : $"poção em {Math.Ceiling(falta)} s");

        AtualizaInterface();
    }

    // Passa ao próximo conjunto de armas pronto (o Motor diz qual, ou que não há)
    private void TrocarConjunto() => Equipa(_partida.TrocarConjunto);

    // Direto a um conjunto; o que já está em uso não é troca nenhuma
    private void UsaConjunto(int conjunto)
    {
        if (conjunto == _partida.Jogador.ConjuntoAtivo)
            return;
        if (_partida.Pronto(conjunto))
            Equipa(() => _partida.AtivarConjunto(conjunto));
        else if (_painelAberto == null)
        {
            Recusa($"conjunto {conjunto} vazio");
            _mensagens.AdicionaMensagem($"Conjunto {conjunto} vazio."); // o texto que sobe pode ficar atrás de uma dica
        }
    }

    // O Jogo só reexibe o resultado do save/load: o conteúdo é todo estado do
    // Motor (Salvamento). Aqui não se pergunta nada: ver PedeSalvar e PedeCarregar
    private bool SalvarJogo()
    {
        // O que está no arquivo não é desta partida: fica guardado antes de sair
        bool substitui = !_saveDestaPartida || _aventuras.Conteudo(_espaco) != _conteudoVisto;
        bool salvou = _aventuras.Salvar(_partida, _espaco, substitui);
        if (salvou)
        {
            _textoSalvo = Salvamento.ParaTexto(_partida);
            _conteudoVisto = _aventuras.Conteudo(_espaco);
            _saveDestaPartida = true;
        }
        string resultado = salvou ? $"Jogo salvo na aventura {_espaco}." : "Falha ao salvar: o arquivo não pôde ser gravado.";
        _mensagens.AdicionaMensagem(resultado + "\n");
        Avisa(resultado, !salvou);
        if (_menus.Count > 0)
            _menus.Peek().Atualizar(_partida); // a pausa diz se há o que salvar
        return salvou;
    }

    private void CarregarJogo()
    {
        if (_saveDestaPartida && _partida.Carregar(_caminhoSave))
        {
            _textoSalvo = Salvamento.ParaTexto(_partida);
            _conteudoVisto = _aventuras.Conteudo(_espaco);
            _aventuras.MarcaUso(_espaco);
            TerminaHabilidade();
            AfrouxaCorda();
            _recargaGolpe = _golpePedido = _habilidadePedida = 0;
            _mensagens.AdicionaMensagem("Jogo carregado.\n");
            Avisa("Jogo carregado.");
            FechaTudo(); // o painel podia ser a loja de outro Local
            // Nas áreas grandes volta-se à entrada, longe dos encontros refeitos
            if (_areaAtiva is AreaAberta)
                RetiraArea();
            _areaAtiva?.LimpaProjeteis(); // no mesmo Local, as outras continuam
            AtualizaPausa();
            // Reexibe a interface a partir do estado restaurado: HUD e
            // painéis relêem o Motor; a área troca se o Local mudou (senão os
            // inimigos são reconstruídos a partir dos MonstrosAtuais novos)
            AtualizaInterface();
        }
        else
        {
            string motivo = MotivoDeNaoCarregar();
            _mensagens.AdicionaMensagem(motivo + "\n");
            Avisa(motivo, true);
        }
    }

    // O que diz quem entrega cada quest: com ela em andamento e concluída
    private static readonly Dictionary<int, (string EmAndamento, string Concluida)> FalasQuest = new()
    {
        [Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS] = ("Ratos no meu jardim!\nTraga-me as caudas.", "O jardim respira de novo.\nObrigada!"),
        [Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES] = ("Cobras na lavoura! Os camponeses fugiram.\nTraga-me 3 presas de cobra.", "A lavoura voltou a viver!\nMostre o passe ao guarda do Posto."),
    };

    protected void AtualizaInterface()
    {
        if (_partida == null)
            return; // chamada adiada, já na tela de título
        _atalhos.Text = $"{Controles.Texto("atacar")} atacar   {Controles.Texto("esquivar")} esquivar   {(_partida.Jogador.Escudo != null ? $"{Controles.Texto("bloquear")} bloquear   " : _partida.ArmaSelecionada is ArmaADistancia ? $"{Controles.Texto("bloquear")} segurar a mira   " : "")}{Controles.Texto("abrir_inventario")} inventário   " +
            $"{Controles.Texto("abrir_personagem")} personagem   {Controles.Texto("abrir_quests")} diário   {Controles.Texto("abrir_mapa")} mapa   Esc menu";
        _vinheta.SetShaderParameter("ritmo", Preferencias.MenosClaroes ? 0f : 0.25f);
        var jogador = _partida.Jogador;
        _hud.Atualizar(_partida);
        _cinta.Atualizar(_partida);
        _vinheta.SetShaderParameter("perigo", Hud.VidaBaixa(jogador) ? 1f : 0f);
        TrocaArea();

        // As saídas da área sempre refletem o Local atual do Motor
        if (_areaAtiva != null)
            foreach (var saida in _areaAtiva.Saidas)
                saida.Atualizar(jogador.LocalAtual);

        // Os inimigos visuais refletem os MonstrosAtuais do Motor (aparecem,
        // perdem HP ou desaparecem conforme o estado real)
        _areaAtiva?.AtualizaInimigos(_partida.MonstrosAtuais);

        _areaAtiva?.Jogador.Veste(jogador);
        _areaAtiva?.Reflete(_partida);

        // Quem entrega a quest do Local (a alquimista, o fazendeiro) comenta
        // conforme o estado dela no Motor
        var quest = _areaAtiva?.Local.QuestDisponivelAqui;
        if (quest != null && FalasQuest.TryGetValue(quest.ID, out var fala))
            _areaAtiva.DefineFala(jogador.QuestEstaCompletada(quest) ? fala.Concluida
                : jogador.TemEstaQuest(quest) ? fala.EmAndamento : "");

        // Na Cabana, o sino de Campanário não passou despercebido
        if (_areaAtiva is AreaCabana && jogador.Fez(Mundo.ACHADO_ID_SINO))
            _areaAtiva.DefineFala("Um sino? Não ouvi sino algum.\nE se eu fosse você, também não.");

        // A guarda comenta o passe que o jogador carrega e o que ele já fez
        bool Tem(int itemId) => jogador.Inventario.Any(ii => ii.Detalhes.ID == itemId && ii.Quantidade > 0);
        if (_areaAtiva is AreaPraca)
            _areaAtiva.DefineFala(Tem(Mundo.ITEM_ID_PASSE_AVENTUREIRO)
                ? "Passe em ordem.\nO capitão guarda o portão."
                : "Alto! Daqui em diante,\nsó com o Passe de Aventureiro.");
        else if (_areaAtiva is AreaPosto)
            _areaAtiva.DefineFala(jogador.Fez(Mundo.ACHADO_ID_SINO)
                ? "Ouvi um sino esta noite.\nNós não temos sino."
                : jogador.DerrotouAranha
                ? "Você enfrentou a Aranha\ne voltou andando? Respeito."
                : "Além da ponte não há patrulha.\nSe vir teias, volte.");

        // A lavoura mostra se os camponeses já voltaram (quest concluída)
        if (_areaAtiva is AreaCamponeses lavoura)
            lavoura.DefineLavouraLivre(jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES)));

        // Mantém o painel aberto sincronizado com o estado real do Motor
        _painelAberto?.Atualizar(_partida);
    }

    // Roda o AutoTeste isolado do save real do jogador e encerra o processo com
    // o código dos checks (uma exceção conta como falha: sem isto o processo
    // headless ficaria aberto para sempre)
    private string _pastaDeTeste;

    private async Task ExecutaAutoTeste()
    {
        // Tudo o que é do jogador: preferências, o save antigo e as aventuras
        static List<(string Caminho, string Conteudo)> Reais()
        {
            string raiz = ProjectSettings.GlobalizePath("user://"), pasta = Path.Combine(raiz, "aventuras");
            if (!Directory.Exists(raiz))
                return new();
            return Directory.GetFiles(raiz, "save.json*").Concat(Directory.GetFiles(raiz, "preferencias.cfg"))
                .Concat(Directory.Exists(pasta) ? Directory.GetFiles(pasta) : Array.Empty<string>())
                .OrderBy(c => c).Select(c => (c, Convert.ToHexString(File.ReadAllBytes(c)))).ToList();
        }
        var reais = Reais();

        int falhas;
        try
        {
            // --so=N corre só uma das partes (ao mexer nela)
            var partes = new Func<Task<int>>[] { TestaTitulo, AutoTeste, TestaMenus, TestaCombate, TestaEstrada, TestaAventuras, TestaPersonagem, TestaEquipamento, TestaHabilidades, TestaVale, TestaCidade, TestaOficinas, TestaEscudos, TestaArcos, TestaEfeitos, TestaMagia };
            string so = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--so="));
            falhas = 0;
            if (so != null && so != "--so=0")
            {
                // As outras partes contam com a partida que o título deixa pronta
                Directory.CreateDirectory(_pastaDeTeste);
                NovaAventura();
            }
            foreach (var parte in so == null ? partes : new[] { partes[int.Parse(so[5..])] })
                falhas += await parte();
        }
        catch (Exception e)
        {
            GD.PrintErr($"[AutoTeste] exceção: {e}");
            falhas = 1;
        }
        finally
        {
            if (Directory.Exists(_pastaDeTeste))
                Directory.Delete(_pastaDeTeste, true);
            File.Delete(Preferencias.Caminho);
        }

        bool saveIntacto = Reais().SequenceEqual(reais);
        GD.Print($"[AutoTeste] {(saveIntacto ? "OK   " : "FALHA")} save e preferências reais do jogador intocados pelos testes");
        if (!saveIntacto)
            falhas++;

        GD.Print(falhas == 0 ? "[AutoTeste] TODOS OS CHECKS OK" : $"[AutoTeste] {falhas} CHECK(S) FALHARAM");
        GetTree().Quit(falhas == 0 ? 0 : 1);
    }

    // Validação automática (apenas em modo headless): percorre os fluxos de
    // navegação, os painéis e o mundo 2D (movimento, colisão, transição
    // Casa <-> Praça) pela mesma rota da apresentação e confere as decisões
    // do Motor. Devolve o número de falhas.
    private async Task<int> AutoTeste()
    {
        int falhas = 0;

        void Verificar(bool ok, string nome)
        {
            GD.Print($"[AutoTeste] {(ok ? "OK   " : "FALHA")} {nome}");
            if (!ok)
                falhas++;
        }

        // Um corpo do tamanho do jogador cabe em cada ponto (e nas saídas da
        // área ativa) sem tocar em paredes nem objetos com colisão
        bool PontosLivres(Vector2[] pontos)
        {
            var consulta = new PhysicsShapeQueryParameters2D { Shape = new CircleShape2D { Radius = 10f } };
            return pontos.Concat(_areaAtiva.Saidas.Select(s => s.Position)).All(ponto =>
            {
                consulta.Transform = new Transform2D(0f, ponto);
                return GetWorld2D().DirectSpaceState.IntersectShape(consulta)
                    .All(c => c["collider"].As<GodotObject>() is not StaticBody2D);
            });
        }

        async Task Frames(int n)
        {
            // PhysicsFrame (e não ProcessFrame): em headless o loop de processo
            // não acompanha a física (60 ticks/s); contar frames de processo
            // tornava o teste dependente da velocidade da máquina
            for (int i = 0; i < n; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        var jogador = _partida.Jogador;

        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "início na Casa");
        Verificar(jogador.VidaAtual == 50 && jogador.VidaMaximaEfetiva == 50, "HP 50/50");
        Verificar(jogador.Ouro == 0, "Ouro 0");
        Verificar(jogador.PontosExperiencia == 0, "XP 0");
        Verificar(jogador.Level == 1, "Level 1");

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "Casa -> Praça");

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "Posto bloqueado sem o Passe (fica na Praça)");
        Verificar(_mensagens.Texto.Contains("Passe de Aventureiro"), "mensagem de gate vem do Motor");

        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA, "Posto liberado com o Passe");

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "Casa -> Praça -> Cabana dos Alquimistas");
        Verificar(_mensagens.Texto.Contains("quest"), "mensagem da quest dos Alquimistas vem do Motor");

        Verificar(Hud.VidaBaixa(new Jogador(5, 15, 0, 0)) && !Hud.VidaBaixa(new Jogador(6, 15, 0, 0)), "F15-F: aviso de vida baixa a partir de um terço");

        // Input Map: ações e teclas configuradas (project.godot)
        Verificar(InputMap.HasAction("abrir_inventario") && InputMap.HasAction("abrir_quests")
                && InputMap.HasAction("interagir")
                && InputMap.HasAction("atacar")
                && InputMap.HasAction("usar_pocao") && InputMap.HasAction("trocar_arma")
                && InputMap.HasAction("mover_cima") && InputMap.HasAction("mover_baixo")
                && InputMap.HasAction("mover_esquerda") && InputMap.HasAction("mover_direita"),
            "Input Map: todas as ações existem");
        Verificar(ConteemTecla("abrir_inventario", Key.I), "tecla I mapeada para abrir_inventario");
        Verificar(ConteemTecla("abrir_personagem", Key.C), "tecla C mapeada para abrir_personagem");
        Verificar(ConteemTecla("abrir_quests", Key.Q), "tecla Q mapeada para abrir_quests");
        Verificar(ConteemTecla("interagir", Key.E), "tecla E mapeada para interagir");
        Verificar(ConteemTecla("atacar", Key.J) && InputMap.ActionGetEvents("atacar").OfType<InputEventMouseButton>().Any(b => b.ButtonIndex == MouseButton.Left), "botão esquerdo do mouse e J mapeados para atacar");
        Verificar(ConteemTecla("esquivar", Key.Space) && InputMap.ActionGetEvents("esquivar").OfType<InputEventMouseButton>().Any(b => b.ButtonIndex == MouseButton.Right), "Espaço e botão direito mapeados para esquivar");
        Verificar(ConteemTecla("usar_pocao", Key.R), "tecla R mapeada para usar_pocao");
        Verificar(ConteemTecla("alternar_musica", Key.M), "tecla M mapeada para alternar_musica");
        Verificar(ConteemTecla("trocar_arma", Key.F), "tecla F mapeada para trocar_arma");
        Verificar(ConteemTecla("mover_cima", Key.W) && ConteemTecla("mover_cima", Key.Up), "mover_cima mapeia W + seta cima");
        Verificar(ConteemTecla("mover_baixo", Key.S) && ConteemTecla("mover_baixo", Key.Down), "mover_baixo mapeia S + seta baixo");
        Verificar(ConteemTecla("mover_esquerda", Key.A) && ConteemTecla("mover_esquerda", Key.Left), "mover_esquerda mapeia A + seta esquerda");
        Verificar(ConteemTecla("mover_direita", Key.D) && ConteemTecla("mover_direita", Key.Right), "mover_direita mapeia D + seta direita");

        Verificar(!_painelInventario.Visible && !_painelQuests.Visible, "painéis começam ocultos");

        AlternaPainel(_painelInventario);
        Verificar(_painelInventario.Visible && !_painelQuests.Visible, "I abre o inventário");
        Verificar(_painelInventario.TextoConteudo.Contains("Espada Enferrujada")
                && _painelInventario.TextoConteudo.Contains("Passe de Aventureiro"),
            "inventário mostra o estado real do jogador (Espada + Passe)");

        AlternaPainel(_painelQuests);
        Verificar(_painelQuests.Visible && !_painelInventario.Visible, "Q troca diretamente para o diário de quests");
        Verificar(_painelQuests.TextoConteudo.Contains("Limpe o Jardim dos Alquimistas")
                && _painelQuests.TextoConteudo.Contains("Objetivo:"),
            "diário mostra a quest recebida do Motor");

        AlternaPainel(_painelQuests);
        Verificar(!_painelQuests.Visible && !_painelInventario.Visible, "Q fecha o diário");

        AlternaPainel(_painelInventario);
        FechaPainelAberto();
        Verificar(!_painelInventario.Visible && !_painelQuests.Visible, "ESC fecha o painel aberto");

        // Uma tecla e o mouse no mesmo quadro: a ação vale uma vez só
        Input.ActionPress("abrir_inventario");
        _UnhandledInput(new InputEventAction { Action = "abrir_inventario", Pressed = true });
        _UnhandledInput(new InputEventMouseMotion());
        Input.ActionRelease("abrir_inventario");
        Verificar(_painelInventario.Visible, "F15-F: mover o mouse junto com a tecla não fecha o inventário");
        FechaPainelAberto();

        // ---- Mundo 2D: movimento, colisão e a transição Casa <-> Praça ----
        // O jogador (estado do Motor) está na Cabana por causa dos checks de
        // quest acima; a área da Casa só é válida com o Motor na Casa
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));

        await Frames(3);

        Verificar(_areaAtiva != null && _areaAtiva.Local.ID == Mundo.LOCAL_ID_CASA, "área visual inicial = Casa");

        // Os móveis da Casa não podem bloquear spawn, entrada nem saída
        Verificar(PontosLivres(new[] { new Vector2(300, 200), new Vector2(455, 300) }),
            "Casa: spawn, entrada e saída livres de obstáculos");

        var jogador2d = _areaAtiva.Jogador;
        Vector2 posicaoInicial = jogador2d.Position;
        Verificar(jogador2d != null && posicaoInicial.IsFinite(), "jogador 2D existe com posição inicial válida");

        Input.ActionPress("mover_direita");
        await Frames(20);
        Input.ActionRelease("mover_direita");
        Verificar(jogador2d.Position.X > posicaoInicial.X + 10f, "WASD move o personagem (mover_direita)");
        await Frames(2);
        Verificar(jogador2d.Animacao == "idle_right", "parado, o personagem mantém a última direção");

        Input.ActionPress("mover_esquerda");
        Input.ActionPress("mover_cima");
        await Frames(2);
        Verificar(jogador2d.Animacao == "run_left", "na diagonal, a animação segue a direção horizontal");
        Input.ActionRelease("mover_esquerda");
        Input.ActionRelease("mover_cima");

        Input.ActionPress("mover_baixo");
        await Frames(100);
        Input.ActionRelease("mover_baixo");
        Verificar(jogador2d.Position.Y < 400f, "colisão impede atravessar as paredes/limites");

        // Manipulação de teste: coloca o jogador dentro da área da saída
        var saidaCasa = _areaAtiva.Saidas[0];
        jogador2d.Position = saidaCasa.Position;
        await Frames(10);
        Verificar(saidaCasa.NaProximidade, "proximidade da saída ativa a interação");
        Verificar(_dica.Visible, "a dica \"E  Ir para ...\" aparece perto da saída");

        saidaCasa.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "E chama Partida.MoverPara(Praça) e o Motor muda o Local");
        Verificar(_areaAtiva != null && _areaAtiva.Local.ID == Mundo.LOCAL_ID_PRACA, "representação visual troca para a Praça");
        Verificar(_hud.TextoLocal.Contains("Praça"), "HUD reflete o novo Local");
        Verificar(_areaAtiva.Jogador != null && _areaAtiva.Jogador.Position.IsFinite(), "jogador aparece na Praça");
        Verificar(_areaAtiva.IsAncestorOf(GetViewport().GetCamera2D()), "câmera passa para a nova área imediatamente");

        // O texto existir no componente não basta: precisa estar na tela
        await Frames(2); // o layout da UI é recalculado no quadro seguinte
        Verificar(_mensagens.IsVisibleInTree() && _mensagens.LinhasVisiveis >= 4
                && GetViewport().GetVisibleRect().Encloses(_mensagens.GetGlobalRect()),
            "painel de mensagens visível na tela (4 linhas ou mais)");

        // A decoração da Praça não pode bloquear spawn, entradas, saídas nem
        // o ponto do Rato: um corpo do tamanho do jogador cabe em cada um
        Verificar(PontosLivres(new[]
        {
            new Vector2(400, 300), new Vector2(400, 740), new Vector2(550, 80),
            new Vector2(700, 400), new Vector2(100, 400), new Vector2(550, 450),
        }), "Praça: spawn, entradas, saídas e o Rato livres de obstáculos");

        // ---- Combate espacial: o Rato da Praça (MonstrosAtuais do Motor) ----
        // Manipulação de teste: posiciona o jogador em relação ao inimigo
        await Frames(3);

        Verificar(_areaAtiva.Inimigos.Count == 1, "um inimigo existe na Praça");
        Verificar(_partida.MonstrosAtuais.Count == 1 && _partida.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_RATO, "MonstrosAtuais do Motor = Rato da Praça");

        // Manipulação de teste: drop determinístico (100%) para o check de loot
        _partida.MonstrosAtuais[0].LootTable.Clear();
        _partida.MonstrosAtuais[0].LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));

        var jogadorPraca = _areaAtiva.Jogador;
        var inimigo = _areaAtiva.Inimigos[0];

        // ---- Perseguição: o Rato detecta o jogador e o acompanha ----
        Verificar(jogadorPraca.Position.DistanceTo(inimigo.Position) > Inimigo2D.Percepcao,
            "jogador e Rato começam separados (fora da percepção)");

        Vector2 ratoParado = inimigo.Position;
        await Frames(30);
        Verificar(inimigo.Position == ratoParado, "Rato permanece parado com o jogador fora da percepção");

        jogadorPraca.Position = inimigo.Position + new Vector2(-100f, 0f);
        await Frames(40);
        Verificar(jogadorPraca.Position.DistanceTo(inimigo.Position) < 100f,
            "jogador na percepção: Rato se aproxima (distância diminui)");

        await Frames(60);
        float distParada = jogadorPraca.Position.DistanceTo(inimigo.Position);
        Verificar(distParada < Inimigo2D.DistanciaParada + 15f && distParada > Inimigo2D.DistanciaParada - 10f,
            "Rato para na distância mínima (não fica sobreposto ao jogador)");

        Vector2 posJogadorAntes = jogadorPraca.Position;
        Input.ActionPress("mover_direita");
        await Frames(10);
        Input.ActionRelease("mover_direita");
        Verificar(jogadorPraca.Position.X > posJogadorAntes.X + 5f,
            "jogador continua se movendo com o Rato por perto");

        // O Rato persegue o jogador no canto da Praça: deve permanecer na sala
        jogadorPraca.Position = new Vector2(760f, 760f);
        inimigo.Position = new Vector2(660f, 660f); // fora da fonte e ao alcance da percepção
        await Frames(120);
        Verificar(inimigo.Position.X > 0f && inimigo.Position.X < 800f
                && inimigo.Position.Y > 0f && inimigo.Position.Y < 800f,
            "Rato respeita os limites da Praça (colisão com as paredes)");

        int hpAntes = _partida.MonstrosAtuais[0].VidaAtual;

        // Fora do alcance: o ataque não faz nada
        jogadorPraca.Position = inimigo.Position + new Vector2(-200f, 0f);
        await Frames(3);
        AtacarInimigo();
        Verificar(_partida.MonstrosAtuais[0].VidaAtual == hpAntes, "ataque fora do alcance não causa dano");

        // No alcance: o Motor aplica o dano
        jogadorPraca.Position = inimigo.Position + new Vector2(-40f, 0f);
        await Frames(3);
        AtacarInimigo();
        Verificar(_partida.MonstrosAtuais.Count == 0 || _partida.MonstrosAtuais[0].VidaAtual < hpAntes, "ataque dentro do alcance causa dano");
        Verificar(_areaAtiva.Inimigos.Count > 0 || _partida.MonstrosAtuais.Count == 0, "HP visual acompanha o Motor (o inimigo só some se o Motor o matou)");

        // Derrota: ataca até o Motor zerar o HP
        int golpes = 0;
        while (_partida.MonstrosAtuais.Count > 0 && golpes < 10)
        {
            AtacarInimigo();
            golpes++;
        }
        Verificar(_partida.MonstrosAtuais.Count == 0, "inimigo morre quando o HP chega a zero (Motor)");
        Verificar(_areaAtiva.Inimigos.Count == 0, "representação visual do inimigo é removida");
        Verificar(jogador.PontosExperiencia == 8 && jogador.Ouro == 3, "XP (8) e ouro (3) da morte creditados pelo Motor");
        Verificar(jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PELO_DE_RATO && ii.Quantidade > 0), "loot da morte vai para o inventário (garantia do item comum)");
        // O Rato ataca durante a perseguição acima (Fase 11): o dano é do
        // Motor e o jogador sobrevive
        Verificar(jogador.VidaAtual < 50 && jogador.VidaAtual > 0, "Rato ataca durante a perseguição (dano do Motor) e o jogador sobrevive");

        // Volta: Praça -> Casa pela saída da Praça
        var saidaPraca = _areaAtiva.Saidas[0];
        _areaAtiva.Jogador.Position = saidaPraca.Position;
        await Frames(10);
        Verificar(saidaPraca.NaProximidade, "saída da Praça detecta o jogador");

        saidaPraca.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "E na Praça devolve o Local para a Casa");
        Verificar(_areaAtiva != null && _areaAtiva.Local.ID == Mundo.LOCAL_ID_CASA, "representação visual volta para a Casa");
        Verificar(_areaAtiva.Jogador != null && _areaAtiva.Jogador.Position.IsFinite(), "jogador aparece na Casa");

        // Os painéis continuam funcionando sobre o mundo 2D
        Vector2 posComPainel = _areaAtiva.Jogador.Position;
        AlternaPainel(_painelInventario);
        Verificar(_painelInventario.Visible, "inventário continua abrindo sobre o mundo 2D");
        Input.ActionPress("mover_direita");
        await Frames(10);
        Input.ActionRelease("mover_direita");
        Verificar(_areaAtiva.Jogador.Position == posComPainel, "jogador bloqueado com o painel aberto");
        AlternaPainel(_painelQuests); // troca para o diário de quests
        Verificar(_painelQuests.Visible && !_painelInventario.Visible, "quests continuam abrindo sobre o mundo 2D");

        AlternaPainel(_painelQuests);
        Verificar(!_painelInventario.Visible && !_painelQuests.Visible, "teclas continuam fechando os painéis");

        // ---- Fase 9: expansão do mundo (Praça <-> Cabana <-> Jardim) e a quest
        // "Limpe o Jardim dos Alquimistas" (entrega e conclusão são do Motor) ----

        // Os 4 Locais com representação 2D (os demais ainda não têm, nesta fase)
        var areaTesteCasa = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        Verificar(areaTesteCasa is AreaCasa, "Casa tem representação 2D válida (AreaCasa)");
        areaTesteCasa?.Free();
        var areaTestePraca = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        Verificar(areaTestePraca is AreaPraca, "Praça tem representação 2D válida (AreaPraca)");
        areaTestePraca?.Free();
        var areaTesteCabana = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(areaTesteCabana is AreaCabana, "Cabana tem representação 2D válida (AreaCabana)");
        areaTesteCabana?.Free();
        var areaTesteJardim = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        Verificar(areaTesteJardim is AreaJardim, "Jardim tem representação 2D válida (AreaJardim)");
        areaTesteJardim?.Free();

        // Praça -> Cabana (saída norte da Praça)
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Frames(3);
        Verificar(_areaAtiva is AreaPraca, "área visual = Praça");

        SaidaLocal saidaPraçaNorte = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        _areaAtiva.Jogador.Position = saidaPraçaNorte.Position;
        await Frames(10);
        Verificar(saidaPraçaNorte.NaProximidade, "saída norte da Praça detecta o jogador");
        saidaPraçaNorte.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "E na Praça leva o jogador à Cabana (Motor)");
        Verificar(_areaAtiva is AreaCabana, "representação visual troca para a Cabana");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 300f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 345f) < 1f,
            "spawn contextual: jogador aparece no ponto de entrada da Cabana");

        // Os móveis da Cabana não podem bloquear spawn, entradas nem saídas
        await Frames(3);
        Verificar(PontosLivres(new[] { new Vector2(300, 200), new Vector2(300, 100), new Vector2(300, 345) }),
            "Cabana: spawn, entradas e saídas livres de obstáculos");
        var cameraCabana = GetViewport().GetCamera2D();
        // Os limites cobrem o cenário da Cabana (x -32..632, y -96..496) e o
        // mantêm centralizado quando a vista é maior que ele (o tamanho da
        // vista depende da janela; em headless é outro)
        Verificar(cameraCabana.LimitLeft <= -32 && cameraCabana.LimitRight >= 632
                && cameraCabana.LimitTop <= -96 && cameraCabana.LimitBottom >= 496
                && cameraCabana.LimitLeft + cameraCabana.LimitRight == 600
                && cameraCabana.LimitTop + cameraCabana.LimitBottom == 400,
            "Cabana: a câmera se limita ao cenário (limites)");
        Verificar(((AreaCabana)_areaAtiva).Fala.Contains("caudas"), "Cabana: a alquimista pede as caudas (quest em andamento no Motor)");

        // Quest: já recebida ao entrar na Cabana (fluxo anterior do teste); estado no Motor
        var questJardim = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS);
        Verificar(_partida.Jogador.TemEstaQuest(questJardim) && !_partida.Jogador.QuestEstaCompletada(questJardim),
            "quest 'Limpe o Jardim' recebida e em andamento (estado do Motor)");

        // Cabana -> Jardim (saída norte da Cabana)
        SaidaLocal saidaCabanaJardim = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS);
        _areaAtiva.Jogador.Position = saidaCabanaJardim.Position;
        await Frames(10);
        Verificar(saidaCabanaJardim.NaProximidade, "saída norte da Cabana detecta o jogador");
        saidaCabanaJardim.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS, "E na Cabana leva o jogador ao Jardim (Motor)");
        Verificar(_areaAtiva is AreaJardim, "representação visual troca para o Jardim");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 400f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 520f) < 1f,
            "spawn contextual: jogador aparece no ponto de entrada do Jardim");

        // Os 3 Ratos do Jardim: o Motor os recria na entrada; a apresentação os exibe
        Verificar(_partida.MonstrosAtuais.Count == 3 && _partida.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_RATO,
            "MonstrosAtuais do Motor = 3 Ratos do Jardim");
        Verificar(_areaAtiva.Inimigos.Count == 3, "3 Ratos aparecem no Jardim (representação visual)");

        // A decoração do Jardim não pode bloquear spawn, entrada, saída, os
        // Ratos nem os pontos onde os testes posicionam o jogador e os Ratos
        await Frames(3);
        Verificar(PontosLivres(new[]
        {
            new Vector2(400, 300), new Vector2(400, 520),
            new Vector2(550, 300), new Vector2(620, 340), new Vector2(480, 340),
            new Vector2(510, 300), new Vector2(580, 340), new Vector2(440, 340),
            new Vector2(200, 200), new Vector2(260, 260),
        }), "Jardim: spawn, entrada, saída, Ratos e pontos de teste livres de obstáculos");

        // Quest: derrota os 3 Ratos do Jardim (drop determinístico de cauda de
        // rato em cada um) e volte à Cabana. Manipulação de teste: HP alto para
        // o jogador sobreviver aos 3 Ratos atacando (comportamento da Fase 11)
        _partida.Jogador.VidaAtual = 200;
        foreach (var monstro in _partida.MonstrosAtuais)
        {
            monstro.LootTable.Clear();
            monstro.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_CAUDA_DE_RATO), 100, true));
        }

        var inimigoJardim = _areaAtiva.Inimigos[0];
        _areaAtiva.Jogador.Position = inimigoJardim.Position + new Vector2(-40f, 0f);
        await Frames(3);
        int golpesJardim = 0;
        while (_partida.MonstrosAtuais.Count > 0 && golpesJardim < 300)
        {
            AtacarInimigo();
            golpesJardim++;
            if (_partida.MonstrosAtuais.Count > 0)
                await Frames(30); // os demais Ratos perseguem o jogador até o alcance
        }
        Verificar(_partida.MonstrosAtuais.Count == 0, "Ratos do Jardim derrotados (Motor)");
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS,
            "jogador sobreviveu à luta (sem respawn no meio)");

        Verificar(_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_CAUDA_DE_RATO && ii.Quantidade >= 3),
            "3 caudas de rato no inventário (loot do Motor)");
        Verificar(_areaAtiva.GetChildren().OfType<Label>().Any(l => l.Text.Contains("Cauda")),
            "loot do Motor aparece no mundo onde o Rato caiu (Efeitos.Ganho)");

        // Jardim -> Cabana: voltar com as 3 caudas completa a quest (Motor)
        int ouroAntesQuest = _partida.Jogador.Ouro;
        int xpAntesQuest = _partida.Jogador.PontosExperiencia;
        SaidaLocal saidaJardimFim = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS);
        _areaAtiva.Jogador.Position = saidaJardimFim.Position;
        await Frames(10);
        Verificar(saidaJardimFim.NaProximidade, "saída sul do Jardim detecta o jogador");
        saidaJardimFim.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS, "E no Jardim leva o jogador de volta à Cabana (Motor)");
        Verificar(_areaAtiva is AreaCabana, "representação visual volta para a Cabana");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 300f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 100f) < 1f,
            "spawn contextual: jogador aparece no ponto de entrada da Cabana");

        Verificar(_partida.Jogador.QuestEstaCompletada(questJardim), "quest completada ao voltar à Cabana com as caudas (Motor)");
        Verificar(((AreaCabana)_areaAtiva).Fala.Contains("Obrigada"), "Cabana: a alquimista agradece (quest completada no Motor)");
        Verificar(_mensagens.Texto.Contains("completou 'Limpe o Jardim dos Alquimistas'"), "mensagem de conclusão da quest vem do Motor");
        Verificar(_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA && ii.Quantidade > 0),
            "recompensa da quest: poção de cura (Motor)");
        Verificar(!_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_CAUDA_DE_RATO && ii.Quantidade > 0),
            "itens da quest removidos do inventário (Motor)");
        Verificar(_partida.Jogador.Ouro == ouroAntesQuest + 25, "recompensa da quest: 25 de ouro (Motor)");
        Verificar(_partida.Jogador.PontosExperiencia == xpAntesQuest + 50, "recompensa da quest: 50 de XP (Motor)");

        // O diário mostra a quest concluída com o estado real do Motor
        AlternaPainel(_painelQuests);
        Verificar(_painelQuests.TextoConteudo.Contains("Limpe o Jardim dos Alquimistas")
                && _painelQuests.TextoConteudo.Contains("Recompensa recebida"),
            "diário de quests mostra a quest concluída (estado real do Motor)");
        AlternaPainel(_painelQuests);

        // Cabana -> Praça (saída sul da Cabana)
        SaidaLocal saidaCabanaPraça = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_PRACA);
        _areaAtiva.Jogador.Position = saidaCabanaPraça.Position;
        await Frames(10);
        Verificar(saidaCabanaPraça.NaProximidade, "saída sul da Cabana detecta o jogador");
        saidaCabanaPraça.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "E na Cabana leva o jogador à Praça (Motor)");
        Verificar(_areaAtiva is AreaPraca, "representação visual volta para a Praça");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 550f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 80f) < 1f,
            "spawn contextual: jogador aparece no ponto de entrada da Praça");

        // ---- Fase 10: mundo completo — os 5 Locais restantes do grafo do
        // Motor (Posto de Guarda, Casa de Fazenda, Area dos Camponeses, Ponte
        // e Floresta) e suas conexões pelas saídas 2D ----

        // Todos os Locais do Motor agora possuem representação 2D
        bool todosLocaisComArea = true;
        foreach (var local in Mundo.Locais)
        {
            var area = CriaArea(local);
            if (area == null)
                todosLocaisComArea = false;
            area?.Free();
        }
        Verificar(todosLocaisComArea, "todos os Locais do Motor possuem representação 2D");

        var areaTestePosto = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        Verificar(areaTestePosto is AreaPosto, "Posto de Guarda tem representação 2D válida (AreaPosto)");
        areaTestePosto?.Free();
        var areaTesteFazenda = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));
        Verificar(areaTesteFazenda is AreaFazenda, "Casa de Fazenda tem representação 2D válida (AreaFazenda)");
        areaTesteFazenda?.Free();
        var areaTesteCamponeses = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_AREA_DOS_CAMPONESES));
        Verificar(areaTesteCamponeses is AreaCamponeses, "Area dos Camponeses tem representação 2D válida (AreaCamponeses)");
        areaTesteCamponeses?.Free();
        var areaTestePonte = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_PONTE));
        Verificar(areaTestePonte is AreaPonte, "Ponte tem representação 2D válida (AreaPonte)");
        areaTestePonte?.Free();
        var areaTesteFloresta = CriaArea(Mundo.LocalPorID(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS));
        Verificar(areaTesteFloresta is AreaFloresta, "Floresta tem representação 2D válida (AreaFloresta)");
        areaTesteFloresta?.Free();

        // O jogador está na Praça (fim da Fase 9). O gate do Posto é do Motor:
        // sem o Passe, usar a saída não faz nada (o jogador fica na Praça) e a
        // mensagem vem do Motor
        var passe = jogador.Inventario.First(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PASSE_AVENTUREIRO);
        passe.Quantidade = 0;

        SaidaLocal saidaPraçaPosto = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        _areaAtiva.Jogador.Position = saidaPraçaPosto.Position;
        await Frames(10);
        Verificar(saidaPraçaPosto.NaProximidade, "saída do Posto da Praça detecta o jogador");
        string textoAntesGate = _mensagens.Texto;
        saidaPraçaPosto.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "Posto: sem o Passe o Motor bloqueia (fica na Praça)");
        Verificar(_areaAtiva is AreaPraca, "Posto bloqueado: a representação visual permanece na Praça");
        Verificar(_mensagens.Texto.Length > textoAntesGate.Length
                && _mensagens.Texto.Substring(textoAntesGate.Length).Contains("Passe de Aventureiro"),
            "mensagem de gate do Posto vem do Motor");

        passe.Quantidade = 1;
        saidaPraçaPosto.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA, "Posto: com o Passe o Motor libera a entrada");
        Verificar(_areaAtiva is AreaPosto, "representação visual troca para o Posto");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 100f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 200f) < 1f,
            "spawn contextual: jogador entra no Posto pela porta oeste");

        // Posto -> Ponte (saída leste do Posto)
        SaidaLocal saidaPostoPonte = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_PONTE);
        _areaAtiva.Jogador.Position = saidaPostoPonte.Position;
        await Frames(10);
        Verificar(saidaPostoPonte.NaProximidade, "saída da Ponte do Posto detecta o jogador");
        saidaPostoPonte.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PONTE, "E no Posto leva o jogador à Ponte (Motor)");
        Verificar(_areaAtiva is AreaPonte, "representação visual troca para a Ponte");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 100f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 150f) < 1f,
            "spawn contextual: jogador entra na Ponte pela extremidade oeste");

        // Ponte -> Floresta (saída leste da Ponte)
        SaidaLocal saidaPonteFloresta = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
        _areaAtiva.Jogador.Position = saidaPonteFloresta.Position;
        await Frames(10);
        Verificar(saidaPonteFloresta.NaProximidade, "saída da Floresta da Ponte detecta o jogador");
        saidaPonteFloresta.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS, "E na Ponte leva o jogador à Floresta (Motor)");
        Verificar(_areaAtiva is AreaFloresta, "representação visual troca para a Floresta");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 100f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 300f) < 1f,
            "spawn contextual: jogador entra na Floresta pela porta oeste");

        // A Aranha da Floresta: o Motor a recria na entrada; a apresentação a exibe
        Verificar(_partida.MonstrosAtuais.Count == 1 && _partida.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_ARANHA_GIGANTE,
            "MonstrosAtuais do Motor = Aranha da Floresta");
        Verificar(_areaAtiva.Inimigos.Count == 1 && _areaAtiva.Inimigos[0] is Inimigo2D, "Aranha aparece na Floresta (representação visual Inimigo2D)");

        // Floresta -> Ponte (saída oeste da Floresta)
        SaidaLocal saidaFlorestaPonte = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_PONTE);
        _areaAtiva.Jogador.Position = saidaFlorestaPonte.Position;
        await Frames(10);
        Verificar(saidaFlorestaPonte.NaProximidade, "saída da Ponte da Floresta detecta o jogador");
        saidaFlorestaPonte.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PONTE, "E na Floresta leva o jogador de volta à Ponte (Motor)");
        Verificar(_areaAtiva is AreaPonte, "representação visual volta para a Ponte");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 700f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 150f) < 1f,
            "spawn contextual: jogador entra na Ponte pela extremidade leste");

        // Ponte -> Posto (saída oeste da Ponte)
        SaidaLocal saidaPontePosto = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        _areaAtiva.Jogador.Position = saidaPontePosto.Position;
        await Frames(10);
        Verificar(saidaPontePosto.NaProximidade, "saída do Posto da Ponte detecta o jogador");
        saidaPontePosto.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA, "E na Ponte leva o jogador de volta ao Posto (Motor)");
        Verificar(_areaAtiva is AreaPosto, "representação visual volta para o Posto");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 500f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 200f) < 1f,
            "spawn contextual: jogador entra no Posto pela porta leste");

        // Posto -> Praça (saída oeste do Posto)
        SaidaLocal saidaPostoPraça = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_PRACA);
        _areaAtiva.Jogador.Position = saidaPostoPraça.Position;
        await Frames(10);
        Verificar(saidaPostoPraça.NaProximidade, "saída da Praça do Posto detecta o jogador");
        saidaPostoPraça.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_PRACA, "E no Posto leva o jogador de volta à Praça (Motor)");
        Verificar(_areaAtiva is AreaPraca, "representação visual volta para a Praça");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 700f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 400f) < 1f,
            "spawn contextual: jogador entra na Praça pela porta leste");

        // Praça -> Casa de Fazenda (saída oeste da Praça)
        SaidaLocal saidaPraçaFazenda = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_CASA_DA_FAZENDA);
        _areaAtiva.Jogador.Position = saidaPraçaFazenda.Position;
        await Frames(10);
        Verificar(saidaPraçaFazenda.NaProximidade, "saída da Fazenda da Praça detecta o jogador");
        saidaPraçaFazenda.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA_DA_FAZENDA, "E na Praça leva o jogador à Casa de Fazenda (Motor)");
        Verificar(_areaAtiva is AreaFazenda, "representação visual troca para a Fazenda");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 500f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 200f) < 1f,
            "spawn contextual: jogador entra na Fazenda pela porta leste");

        var questCamponeses = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES);
        Verificar(_partida.Jogador.TemEstaQuest(questCamponeses) && !_partida.Jogador.QuestEstaCompletada(questCamponeses),
            "quest 'Limpar a area dos camponeses' recebida ao entrar na Fazenda (Motor)");

        // Fazenda -> Area dos Camponeses (saída oeste da Fazenda)
        SaidaLocal saidaFazendaCamponeses = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_AREA_DOS_CAMPONESES);
        _areaAtiva.Jogador.Position = saidaFazendaCamponeses.Position;
        await Frames(10);
        Verificar(saidaFazendaCamponeses.NaProximidade, "saída dos Camponeses da Fazenda detecta o jogador");
        saidaFazendaCamponeses.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_AREA_DOS_CAMPONESES, "E na Fazenda leva o jogador à Area dos Camponeses (Motor)");
        Verificar(_areaAtiva is AreaCamponeses, "representação visual troca para a Area dos Camponeses");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 700f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 300f) < 1f,
            "spawn contextual: jogador entra na Area pela porta leste");

        // A Cobra da Area: o Motor a recria na entrada; a apresentação a exibe
        Verificar(_partida.MonstrosAtuais.Count == 3 && _partida.MonstrosAtuais.All(m => m.ID == Mundo.MONSTRO_ID_COBRA),
            "MonstrosAtuais do Motor = 3 Cobras da Area dos Camponeses");
        Verificar(_areaAtiva.Inimigos.Count == 3, "as Cobras aparecem na Area dos Camponeses (representação visual Inimigo2D)");

        // Area dos Camponeses -> Fazenda (saída leste da Area)
        SaidaLocal saidaCamponesesFazenda = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_CASA_DA_FAZENDA);
        _areaAtiva.Jogador.Position = saidaCamponesesFazenda.Position;
        await Frames(10);
        Verificar(saidaCamponesesFazenda.NaProximidade, "saída da Fazenda da Area detecta o jogador");
        saidaCamponesesFazenda.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA_DA_FAZENDA, "E na Area leva o jogador de volta à Fazenda (Motor)");
        Verificar(_areaAtiva is AreaFazenda, "representação visual volta para a Fazenda");
        Verificar(Mathf.Abs(_areaAtiva.Jogador.Position.X - 100f) < 1f
                && Mathf.Abs(_areaAtiva.Jogador.Position.Y - 200f) < 1f,
            "spawn contextual: jogador entra na Fazenda pela porta oeste");

        // ---- Fase 11: ataque espacial do inimigo (cooldown) e morte do
        // jogador (as regras de dano/morte/respawn são todas do Motor) ----

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Frames(3);
        Verificar(_areaAtiva is AreaPraca, "F11: área visual = Praça");
        Verificar(_areaAtiva.Inimigos.Count == 1 && _partida.MonstrosAtuais.Count == 1 && _partida.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_RATO,
            "F11: Rato recriado ao voltar à Praça (Motor)");

        var inimigoF11 = _areaAtiva.Inimigos[0];
        var jogadorF11 = _areaAtiva.Jogador;

        // Manipulação de teste: dano observável e HP alto para a amostra
        _partida.MonstrosAtuais[0].DanoMaximo = 10;
        _partida.Jogador.VidaAtual = 200;

        // O Rato detecta o jogador e o persegue até o alcance de ataque
        jogadorF11.Position = inimigoF11.Position + new Vector2(-200f, 0f);
        await Frames(30);
        Vector2 ratoParadoF11 = inimigoF11.Position;
        await Frames(30);
        Verificar(inimigoF11.Position == ratoParadoF11, "F11: fora da percepção o Rato permanece parado");

        int hpAntesF11 = _partida.Jogador.VidaAtual;
        jogadorF11.Position = inimigoF11.Position + new Vector2(-100f, 0f);
        await Frames(120);
        Verificar(jogadorF11.Position.DistanceTo(inimigoF11.Position) < Inimigo2D.DistanciaAtaque,
            "F11: Rato persegue o jogador até o alcance de ataque");

        // O Rato ataca no intervalo dele (Motor), que também aplica o dano
        hpAntesF11 = _partida.Jogador.VidaAtual;
        for (int i = 0; i < 300 && _partida.Jogador.VidaAtual == hpAntesF11; i++)
            await Frames(1);
        Verificar(_partida.Jogador.VidaAtual < hpAntesF11, "F11: Rato causa dano no jogador (Motor aplica)");
        Verificar(_hud.TextoVida.Contains($"{_partida.Jogador.VidaAtual}/"), "F11: HUD reflete o HP após o dano");
        Verificar(_mensagens.Texto.Contains("causou a você"),
            "F11: mensagem do ataque do Rato vem do Motor");

        // Cooldown: em 0,5s (menos que o intervalo) não há novo ataque
        int hpPósAtaque = _partida.Jogador.VidaAtual;
        await Frames(30);
        Verificar(_partida.Jogador.VidaAtual == hpPósAtaque, "F11: cooldown impede ataque a cada frame");

        // Fuga: o jogador sai da percepção e o Rato interrompe a perseguição
        jogadorF11.Position = inimigoF11.Position + new Vector2(-300f, 0f);
        await Frames(30);
        Vector2 ratoFugiu = inimigoF11.Position;
        int hpFuga = _partida.Jogador.VidaAtual;
        await Frames(120);
        Verificar(inimigoF11.Position == ratoFugiu, "F11: fugindo (fora da percepção) o Rato para de perseguir");
        Verificar(_partida.Jogador.VidaAtual == hpFuga, "F11: fugindo, o jogador não recebe dano");

        // Re-engajamento: o Rato persegue de novo
        jogadorF11.Position = inimigoF11.Position + new Vector2(-100f, 0f);
        await Frames(120);
        Verificar(jogadorF11.Position.DistanceTo(inimigoF11.Position) < Inimigo2D.DistanciaAtaque,
            "F11: o Rato volta a perseguir quando o jogador se aproxima");

        // Morte: HP 1 => o próximo acerto mata; o Motor aplica a regra
        // existente (Casa, 25% do ouro, respawn com vida cheia)
        _partida.Jogador.VidaAtual = 1;
        _partida.Jogador.Ouro = 100;
        int ciclosMorte = 0;
        while (_partida.Jogador.LocalAtual.ID != Mundo.LOCAL_ID_CASA && ciclosMorte < 20)
        {
            await Frames(60);
            ciclosMorte++;
        }
        await EsperaTransicao();
        await Frames(3);
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "F11: morte => o Motor teletransporta para a Casa");
        Verificar(_partida.MonstrosAtuais.Count == 0, "F11: monstro limpo após a morte");
        Verificar(_partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva, "F11: respawn com vida cheia");
        Verificar(_partida.Jogador.Ouro == 75, "F11: morte perde 25% do ouro (100 -> 75)");
        Verificar(_areaAtiva is AreaCasa, "F11: representação visual volta para a Casa");
        Verificar(_areaAtiva.Jogador != null && _areaAtiva.Jogador.Position.IsFinite(), "F11: jogador aparece no spawn da Casa");
        Verificar(_hud.TextoLocal.Contains("Casa"), "F11: HUD reflete a Casa após a morte");
        Verificar(_hud.TextoVida.Contains($"{_partida.Jogador.VidaMaximaEfetiva}/"), "F11: HUD mostra HP cheio após o respawn");
        Verificar(_mensagens.Texto.Contains("matou você"), "F11: mensagem de morte vem do Motor");
        Verificar(_mensagens.Texto.Contains("perdeu 25 de ouro"), "F11: mensagem da perda de ouro vem do Motor");

        // O combate do jogador continua funcionando após a morte (Rato da Praça)
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Frames(3);
        Verificar(_areaAtiva is AreaPraca && _areaAtiva.Inimigos.Count == 1, "F11: Rato recriado na Praça após o respawn");
        _partida.MonstrosAtuais[0].VidaAtual = 1;
        _partida.MonstrosAtuais[0].LootTable.Clear();
        _partida.MonstrosAtuais[0].LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));
        int xpAntesF11 = _partida.Jogador.PontosExperiencia;
        int ouroAntesF11 = _partida.Jogador.Ouro;
        _areaAtiva.Jogador.Position = _areaAtiva.Inimigos[0].Position + new Vector2(-40f, 0f);
        await Frames(3);
        AtacarInimigo();
        Verificar(_partida.MonstrosAtuais.Count == 0, "F11: Rato morre pelo ataque do jogador (combate da Fase 9 intacto)");
        Verificar(_partida.Jogador.PontosExperiencia == xpAntesF11 + 8 && _partida.Jogador.Ouro == ouroAntesF11 + 3,
            "F11: XP (8) e ouro (3) da morte creditados pelo Motor");
        Verificar(_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PELO_DE_RATO && ii.Quantidade > 0),
            "F11: loot do Rato vai para o inventário");

        // O mapa continua funcionando após o respawn
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        Verificar(_areaAtiva is AreaCabana, "F11: mapa continua funcionando (Praça -> Cabana)");

        // ---- Fase 12: poção de cura e seleção de arma (regras do Motor) ----

        // Estado inicial: a espada do inventário já vem selecionada (Partida)
        Verificar(_partida.ArmaSelecionada != null
                && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA,
            "F12: arma inicial selecionada = Espada Enferrujada (estado da Partida)");
        Verificar(_cinta.TextoArma.Contains("Espada Enferrujada"), "F12: HUD mostra a arma selecionada");
        Verificar(_cinta.TextoPocoes == "1", "F12: HUD mostra a quantidade de poções (1 da quest)");

        // Arma fora do inventário não pode ser selecionada (regra do Motor)
        var porrete = (Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE);
        foreach (var mensagem in _partida.SelecionarArma((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA)))
            _mensagens.AdicionaMensagem(mensagem);
        Verificar(_partida.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA,
            "F12: arma inválida (fora do inventário) não é selecionada (Motor)");
        Verificar(_mensagens.Texto.Contains("não tem Faca de Caça no inventário"),
            "F12: mensagem do Motor para arma inválida");

        // Seleção: o Porrete veio da primeira quest; a tecla F (trocar_arma) o seleciona
        TrocarConjunto();
        Verificar(_partida.ArmaSelecionada != null && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE,
            "F12: trocar_arma seleciona o Porrete (Motor)");
        Verificar(_cinta.TextoArma.Contains("Porrete"), "F12: HUD reflete a nova arma selecionada");
        Verificar(jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PORRETE && ii.Quantidade == 1)
                && jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA && ii.Quantidade == 1),
            "F12: seleção não altera o inventário (sem duplicar armas)");

        // Combate no Jardim: o ataque usa a arma selecionada (Porrete)
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        await Frames(3);
        Verificar(_partida.MonstrosAtuais.Count == 3 && _partida.MonstrosAtuais[0].ID == Mundo.MONSTRO_ID_RATO,
            "F12: 3 Ratos do Jardim recriados pelo Motor");

        // Manipulação de teste: HP alto do jogador e o alvo da amostra não morre
        _partida.Jogador.VidaAtual = 200;
        _partida.MonstrosAtuais[0].VidaAtual = 100000;
        _areaAtiva.Jogador.Position = _areaAtiva.Inimigos[0].Position + new Vector2(-40f, 0f);
        await Frames(3);

        int golpesF12 = 0;
        bool danoSempreNoMinimo = true;
        for (int i = 0; i < 50; i++)
        {
            int vidaAntes = _partida.MonstrosAtuais[0].VidaAtual;
            AtacarInimigo();
            golpesF12++;
            if (_partida.MonstrosAtuais.Count > 0
                    && _partida.MonstrosAtuais[0].VidaAtual < vidaAntes
                    && vidaAntes - _partida.MonstrosAtuais[0].VidaAtual < jogador.DanoCom(porrete).Minimo)
                danoSempreNoMinimo = false;
        }
        Verificar(golpesF12 == 50, "F12: 50 ataques executados no combate");
        Verificar(danoSempreNoMinimo, "F12: dano sempre a partir do mínimo do Porrete => o ataque usa a arma selecionada (Porrete)");

        // Poção durante o combate: cura e consome; o combate continua (sem perda de turno)
        _partida.Jogador.VidaAtual = 5;
        int pocoesAntesF12 = jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0;
        UsaVaga(0);
        int curadaF12 = 5 + (jogador.VidaNatural * 30 + 99) / 100;
        Verificar(_partida.Jogador.VidaAtual == curadaF12, $"F12: poção durante o combate cura 30% da vida natural (5 => {curadaF12})");
        Verificar((jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0) == pocoesAntesF12 - 1,
            "F12: poção consumida pelo Motor");
        Verificar(_partida.MonstrosAtuais.Count > 0, "F12: usar a poção não encerra o combate (sem perda de turno)");
        Verificar(_hud.TextoVida.Contains($"{curadaF12}/"), "F12: HUD reflete a cura");

        // Derrota de um inimigo específico com a arma selecionada: o ataque
        // derrota o monstro certo (XP, ouro e loot dele); os demais continuam
        var alvoF12 = _partida.MonstrosAtuais[0];
        var inimigoAlvoF12 = _areaAtiva.Inimigos.First(i => i.Monstro == alvoF12);
        // Longe (no meio aberto do Jardim, afastados das paredes e um do
        // outro): fora da percepção e do alcance do alvo do teste
        Vector2[] pontosF12 = { new Vector2(200f, 200f), new Vector2(260f, 260f) };
        int pontoF12 = 0;
        foreach (var inimigoOutro in _areaAtiva.Inimigos.Where(i => i.Monstro != alvoF12).ToList())
            inimigoOutro.Position = pontosF12[pontoF12++];
        _areaAtiva.Jogador.Position = inimigoAlvoF12.Position + new Vector2(-40f, 0f);
        await Frames(3);
        alvoF12.VidaAtual = 1;
        alvoF12.LootTable.Clear();
        alvoF12.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));
        int xpAntesF12 = _partida.Jogador.PontosExperiencia;
        int ouroAntesF12 = _partida.Jogador.Ouro;
        AtacarInimigo();
        Verificar(!_partida.MonstrosAtuais.Contains(alvoF12), "F12: o ataque com a arma selecionada derrota o alvo específico");
        Verificar(_partida.MonstrosAtuais.Count == 2, "F12: os demais inimigos continuam vivos");
        Verificar(_partida.Jogador.PontosExperiencia == xpAntesF12 + 8 && _partida.Jogador.Ouro == ouroAntesF12 + 3,
            "F12: XP (8) e ouro (3) do inimigo morto creditados pelo Motor");

        // Sem poção: o Motor trata (sem cura, com mensagem)
        int vidaSemPocao = _partida.Jogador.VidaAtual;
        UsaVaga(0);
        Verificar(_partida.Jogador.VidaAtual == vidaSemPocao, "F12: sem poção o Motor não cura");
        Verificar(_mensagens.Texto.Contains("não tem uma Poção de cura para usar"),
            "F12: mensagem do Motor para uso sem poção");

        // Vida cheia: a poção não é consumida (regra existente do Motor)
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        _partida.Jogador.VidaAtual = _partida.Jogador.VidaMaximaEfetiva;
        UsaVaga(0);
        Verificar(_partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva,
            "F12: vida cheia => poção não utilizada");
        Verificar(jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA && ii.Quantidade > 0),
            "F12: poção não consumida com vida cheia");

        // Teto: a cura não excede a vida máxima
        _partida.Jogador.VidaAtual = _partida.Jogador.VidaMaximaEfetiva - 3;
        _partida.PassaTempo(_partida.EsperaDaPocao);
        UsaVaga(0);
        Verificar(_partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva,
            "F12: cura não excede a vida máxima");
        Verificar(_cinta.TextoPocoes == "0", "F12: HUD mostra 0 poções ao final");
        Verificar(_cinta.TextoArma.Contains("Porrete"), "F12: HUD continua mostrando a arma selecionada (Porrete)");

        // ---- Fase 13: múltiplos inimigos por área (regras do Motor) ----
        // O Jardim tem 3 Ratos: spawn, identidade independente, dano no alvo
        // certo, morte de um sem afetar os demais e respawn do jogador

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        await Frames(3);
        Verificar(_partida.MonstrosAtuais.Count == 3, "F13: o Jardim spawna 3 monstros (Motor)");
        Verificar(_areaAtiva.Inimigos.Count == 3, "F13: 3 inimigos independentes na área (apresentação)");
        Verificar(_areaAtiva.Inimigos.Distinct().Count() == 3
                && _areaAtiva.Inimigos.All(i => _partida.MonstrosAtuais.Contains(i.Monstro)),
            "F13: cada inimigo corresponde a um Monstro do Motor (identidade independente)");

        // Manipulação de teste: o alvo da amostra não morre; isola os demais
        _partida.MonstrosAtuais[0].VidaAtual = 100000;
        _partida.MonstrosAtuais[0].LootTable.Clear();
        _partida.MonstrosAtuais[0].LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));
        _partida.Jogador.VidaAtual = 200;
        var alvoF13 = _partida.MonstrosAtuais[0];
        var inimigoAlvoF13 = _areaAtiva.Inimigos.First(i => i.Monstro == alvoF13);
        // Longe (no meio aberto do Jardim, afastados das paredes e um do
        // outro): fora da percepção e do alcance do alvo do teste
        Vector2[] pontosF13 = { new Vector2(200f, 200f), new Vector2(260f, 260f) };
        int pontoF13 = 0;
        foreach (var inimigoOutro in _areaAtiva.Inimigos.Where(i => i.Monstro != alvoF13).ToList())
            inimigoOutro.Position = pontosF13[pontoF13++];
        _areaAtiva.Jogador.Position = inimigoAlvoF13.Position + new Vector2(-40f, 0f);
        await Frames(3);

        // Ataque a um inimigo específico: o dano vai só para o alvo
        int vidaAlvoAntesF13 = alvoF13.VidaAtual;
        int vidaOutrosAntesF13 = _partida.MonstrosAtuais[1].VidaAtual;
        AtacarInimigo();
        Verificar(_partida.MonstrosAtuais[0].VidaAtual < vidaAlvoAntesF13, "F13: o dano é aplicado ao inimigo alvo");
        Verificar(_partida.MonstrosAtuais[1].VidaAtual == vidaOutrosAntesF13, "F13: os demais inimigos não recebem o dano");

        // Morte de um inimigo: os demais continuam vivos e a apresentação remove só o morto
        int xpAntesF13 = jogador.PontosExperiencia;
        int ouroAntesF13 = jogador.Ouro;
        alvoF13.VidaAtual = 1;
        AtacarInimigo();
        Verificar(!_partida.MonstrosAtuais.Contains(alvoF13), "F13: inimigo derrotado sai da luta (Motor)");
        Verificar(_partida.MonstrosAtuais.Count == 2, "F13: matar um inimigo não remove os demais");
        Verificar(_areaAtiva.Inimigos.Count == 2, "F13: a apresentação remove só o inimigo morto");
        Verificar(jogador.PontosExperiencia == xpAntesF13 + 8 && jogador.Ouro == ouroAntesF13 + 3,
            "F13: XP (8) e ouro (3) do inimigo morto");
        Verificar(jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PELO_DE_RATO && ii.Quantidade > 0),
            "F13: loot do inimigo morto no inventário");

        // Os inimigos restantes continuam atacando, cada um com seu cooldown
        _partida.MonstrosAtuais[0].DanoMaximo = 10; // manipulação: dano observável
        int hpAntesF13 = jogador.VidaAtual;
        _areaAtiva.Jogador.Position = _areaAtiva.Inimigos[0].Position + new Vector2(-40f, 0f);
        int ciclosF13 = 0;
        while (jogador.VidaAtual == hpAntesF13 && ciclosF13 < 10)
        {
            await Frames(60);
            ciclosF13++;
        }
        Verificar(jogador.VidaAtual < hpAntesF13, "F13: inimigo restante ataca o jogador (cooldown próprio)");

        // Morte do jogador com inimigos restantes: respawn correto, sem corromper o estado
        jogador.VidaAtual = 1;
        jogador.Ouro = 100;
        int ciclosMorteF13 = 0;
        while (jogador.LocalAtual.ID != Mundo.LOCAL_ID_CASA && ciclosMorteF13 < 20)
        {
            await Frames(60);
            ciclosMorteF13++;
        }
        await EsperaTransicao();
        await Frames(3);
        Verificar(jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, "F13: morte => o Motor teletransporta para a Casa");
        Verificar(_partida.MonstrosAtuais.Count == 0, "F13: monstros limpos após a morte do jogador");
        Verificar(jogador.VidaAtual == jogador.VidaMaximaEfetiva, "F13: respawn com vida cheia");
        Verificar(jogador.Ouro == 75, "F13: morte perde 25% do ouro (100 -> 75)");
        Verificar(_areaAtiva is AreaCasa, "F13: representação visual volta para a Casa");

        // O mundo continua consistente: voltar ao Jardim recria os 3 monstros
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS));
        await Frames(3);
        Verificar(_areaAtiva is AreaJardim && _partida.MonstrosAtuais.Count == 3 && _areaAtiva.Inimigos.Count == 3,
            "F13: o Jardim recria os 3 monstros (Motor) com 3 inimigos (apresentação)");

        // ---- Fase 14: save/load (estado do Motor em JSON; aqui em um arquivo
        // temporário, ver ExecutaAutoTeste) ----

        Verificar(InputMap.HasAction("salvar_jogo") && InputMap.HasAction("carregar_jogo"),
            "F14: Input Map tem as ações de save/load");
        Verificar(ConteemTecla("salvar_jogo", Key.F5), "F14: tecla F5 mapeada para salvar_jogo");
        Verificar(ConteemTecla("carregar_jogo", Key.F9), "F14: tecla F9 mapeada para carregar_jogo");

        string caminhoSave = _caminhoSave;

        // Estado a ser salvo (fim da F13: Jardim, 3 Ratos): derrota um Rato e
        // marca o primeiro sobrevivente como ferido — o save deve guardar os
        // monstros vivos com o HP individual de cada um
        var alvoF14 = _partida.MonstrosAtuais[0];
        alvoF14.VidaAtual = 1;
        alvoF14.LootTable.Clear();
        alvoF14.LootTable.Add(new ItemLoot(Mundo.ItemPorID(Mundo.ITEM_ID_PELO_DE_RATO), 100, true));
        var inimigoAlvoF14 = _areaAtiva.Inimigos.First(i => i.Monstro == alvoF14);
        _areaAtiva.Jogador.Position = inimigoAlvoF14.Position + new Vector2(-40f, 0f);
        await Frames(3);
        AtacarInimigo();
        Verificar(_partida.MonstrosAtuais.Count == 2, "F14: um Rato derrotado antes do save");

        _partida.MonstrosAtuais[0].VidaAtual = 2;   // o Rato ferido do save
        _partida.Jogador.VidaAtual = 9;
        _partida.Jogador.Ouro = 55;
        _partida.Jogador.PontosExperiencia = 150;   // level 3
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));
        _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA));

        SalvarJogo();
        Verificar(File.Exists(caminhoSave), "F14: salvar (F5) cria o arquivo de save");

        // Muda o estado de verdade: sai do Jardim (monstros limpos, cura na Casa)
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA
                && _partida.MonstrosAtuais.Count == 0,
            "F14: estado alterado após o save (Casa, sem monstros)");

        CarregarJogo();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS,
            "F14: carregar (F9) restaura a localização (Jardim)");
        Verificar(_areaAtiva is AreaJardim, "F14: a área correta é reconstruída (Jardim)");
        Verificar(_partida.Jogador.VidaAtual == 9, "F14: HP restaurado (9)");
        Verificar(_partida.Jogador.Ouro == 55, "F14: ouro restaurado (55)");
        Verificar(_partida.Jogador.PontosExperiencia == 150, "F14: XP restaurado (150)");
        Verificar(_partida.Jogador.Level == 3, "F14: level restaurado (3)");
        Verificar(_partida.ArmaSelecionada != null && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE,
            "F14: arma selecionada restaurada (Porrete)");
        Verificar(_partida.Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade == 2,
            "F14: quantidade de poções restaurada (2)");
        Verificar(_partida.MonstrosAtuais.Count == 2, "F14: monstros vivos restaurados (2 Ratos)");
        Verificar(_partida.MonstrosAtuais[0].VidaAtual == 2, "F14: HP individual do monstro ferido restaurado");
        Verificar(_partida.MonstrosAtuais[1].VidaAtual == 20, "F14: monstro intacto restaurado com vida cheia");
        Verificar(_areaAtiva.Inimigos.Count == 2, "F14: a apresentação reconstrói os 2 inimigos");
        Verificar(_partida.Jogador.QuestEstaCompletada(Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_JARDIM_DOS_ALQUIMISTAS)),
            "F14: quest concluída restaurada");
        Verificar(_hud.TextoLocal.Contains("Jardim"), "F14: HUD reflete o Local restaurado");
        Verificar(_hud.TextoVida.Contains($"9/{_partida.Jogador.VidaMaximaEfetiva}"), "F14: HUD reflete o HP restaurado");
        Verificar(_cinta.TextoArma.Contains("Porrete"), "F14: HUD reflete a arma restaurada");
        Verificar(_cinta.TextoPocoes == "2", "F14: HUD reflete as poções restauradas");
        AlternaPainel(_painelInventario);
        Verificar(_painelInventario.TextoConteudo.Contains("Poção de cura"), "F14: inventário reflete o estado restaurado");
        AlternaPainel(_painelQuests);
        Verificar(_painelQuests.TextoConteudo.Contains("Limpe o Jardim dos Alquimistas")
                && _painelQuests.TextoConteudo.Contains("Recompensa recebida"),
            "F14: diário de quests reflete o progresso salvo");
        AlternaPainel(_painelQuests);

        // Load no mesmo Local: a área não é trocada; os inimigos visuais são
        // reconstruídos a partir das novas instâncias do Motor
        CarregarJogo();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS
                && _areaAtiva is AreaJardim, "F14: load no mesmo Local mantém a área");
        Verificar(_partida.MonstrosAtuais.Count == 2 && _partida.MonstrosAtuais[0].VidaAtual == 2,
            "F14: load no mesmo Local restaura os monstros (mesmos HP)");
        Verificar(_areaAtiva.Inimigos.Count == 2, "F14: inimigos reconstruídos no mesmo Local");

        // Sem arquivo: o estado não muda
        File.Delete(caminhoSave);
        CarregarJogo();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS
                && _partida.MonstrosAtuais.Count == 2,
            "F14: sem arquivo o estado não muda");
        Verificar(_mensagens.Texto.Contains("nenhum save"), "F14: mensagem de ausência de save");

        // Arquivo corrompido: o estado não muda
        File.WriteAllText(caminhoSave, "isto não é um save válido {");
        CarregarJogo();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_JARDIM_DOS_ALQUIMISTAS
                && _partida.MonstrosAtuais.Count == 2 && _partida.MonstrosAtuais[0].VidaAtual == 2,
            "F14: arquivo corrompido não altera o estado");

        // ---- Fase 15-D: a jornada da segunda quest pela apresentação —
        // Fazenda, Area dos Camponeses, combate com a Cobra, loot, recompensa,
        // Passe e o Posto de Guarda (regras todas do Motor) ----

        // O pico de cada som: audível e sem estourar
        static float Pico(AudioStreamWav som)
        {
            byte[] dados = som.Data; // cada leitura da propriedade copia tudo
            return Enumerable.Range(0, dados.Length / 2).Max(i => Mathf.Abs((float)BitConverter.ToInt16(dados, i * 2))) / 32768f;
        }
        foreach (var nome in Som.Duracoes.Keys.Concat(Som.Lacos.Keys))
            Verificar(Pico(Som.Obtem(nome)) is > 0.05f and < 0.915f, $"F15-D: som '{nome}' audível e sem estourar ({Pico(Som.Obtem(nome)):0.00})");
        Verificar(Som.Lacos.Keys.All(n => Som.Obtem(n).LoopMode == AudioStreamWav.LoopModeEnum.Forward), "F15-E: os sons de ambiente se repetem");

        // ---- Fase 15-F: música, fonte e independência dos packs ----
        foreach (var tema in Musica.Nomes)
        {
            byte[] dados = Musica.Sintetiza(tema);
            int pico = Enumerable.Range(0, dados.Length / 2).Max(i => Math.Abs((int)BitConverter.ToInt16(dados, i * 2)));
            Verificar(pico is > 8000 and < 28000 && dados.Length > 4 * 22050 * 20, $"F15-F: tema '{tema}' audível, sem estourar e com mais de 20 s ({dados.Length / 88200} s)");
        }
        foreach (var local in Mundo.Locais)
        {
            var area = CriaArea(local);
            Verificar(Musica.Nomes.Contains(area.Musica) || area is AreaCampanario && area.Musica == "", $"F15-F: '{local.Nome}' tem música ({area.Musica})");
            area.Free();
        }
        Verificar(Recursos.Carrega<Texture2D>("res://assets/arte/itens.png").GetWidth() / 24 == Mundo.Itens.Max(i => i.ID), "F15-F: há um ícone para cada item do Motor");
        const string caracteres = "ABCÇDEFGHIJKLMNOPQRSTUVWXYZabcçdefghijklmnopqrstuvwxyzÁÀÂÃÉÊÍÓÔÕÚáàâãéêíóôõú0123456789.,;:!?()+-/'\"";
        Verificar(caracteres.All(c => Estilo.Fonte.HasChar(c)), "F15-F: a fonte original tem todos os caracteres do português");
        Verificar(Mundo.Itens.SelectMany(i => i.Nome).Concat(Mundo.Quests.SelectMany(q => q.Nome + q.Descricao)).Concat(Mundo.Locais.SelectMany(l => l.Nome))
            .Concat(Mundo.Achados.SelectMany(a => a.Titulo + a.Texto + a.TextoDepois + a.Aviso)).Where(c => c != '\n')
            .All(c => Estilo.Fonte.HasChar(c)), "F15-F: a fonte cobre os textos do Motor");

        var questLavoura = Mundo.QuestPorID(Mundo.QUEST_ID_LIMPAR_AREA_DOS_CAMPONESES);
        Verificar(_partida.Jogador.TemEstaQuest(questLavoura) && !_partida.Jogador.QuestEstaCompletada(questLavoura),
            "F15-D: a segunda quest está em andamento (Motor)");
        // Sem o Passe: ele deve vir da recompensa da quest
        _partida.Jogador.Inventario.RemoveAll(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PASSE_AVENTUREIRO);
        _partida.Jogador.VidaAtual = 200; // a Cobra ataca durante a amostra

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));
        await Frames(3);
        Verificar(_areaAtiva is AreaFazenda, "F15-D: área visual = Fazenda");
        Verificar(PontosLivres(new[] { new Vector2(300, 200), new Vector2(500, 200), new Vector2(100, 200) }),
            "F15-D: Fazenda: spawn, entradas e saídas livres de colisão");
        Verificar(_areaAtiva.Fala.Contains("presas"), "F15-D: o fazendeiro pede as presas (quest em andamento no Motor)");

        _areaAtiva.Jogador.Position = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_AREA_DOS_CAMPONESES).Position;
        await Frames(10);
        _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_AREA_DOS_CAMPONESES).Interagir();
        Verificar(_areaAtiva is AreaCamponeses lavoura && !lavoura.LavouraLivre, "F15-D: lavoura abandonada enquanto a quest não termina");
        Verificar(PontosLivres(new[] { new Vector2(400, 300), new Vector2(270, 160), new Vector2(290, 440), new Vector2(700, 300) }),
            "F15-D: Lavoura: pontos das Cobras e entrada livres de colisão");
        Verificar(_areaAtiva.Inimigos.Count == 3 && _areaAtiva.Inimigos[0].GetChildren().OfType<AnimatedSprite2D>().Any(),
            "F15-D: a Cobra aparece com a arte original");

        // Combate de verdade: golpes até a Cobra cair; sai e volta (o Motor a
        // recria) até juntar 3 presas; na Fazenda o Motor conclui a quest
        int ouroAntesLavoura = _partida.Jogador.Ouro;
        int cobrasDerrotadas = 0;
        for (int visita = 0; visita < 25 && !_partida.Jogador.QuestEstaCompletada(questLavoura); visita++)
        {
            for (int golpe = 0; golpe < 40 && _partida.MonstrosAtuais.Count > 0; golpe++)
            {
                var cobra2d = _areaAtiva.Inimigos[0];
                _areaAtiva.Jogador.Position = cobra2d.Position + new Vector2(-30f, 0f);
                await Frames(1);
                int vivas = _partida.MonstrosAtuais.Count;
                AtacarInimigo();
                cobrasDerrotadas += vivas - _partida.MonstrosAtuais.Count;
            }
            MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));
            if (!_partida.Jogador.QuestEstaCompletada(questLavoura))
                MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_AREA_DOS_CAMPONESES));
            await Frames(2);
        }
        Verificar(cobrasDerrotadas >= 3, $"F15-D: Cobras derrotadas em combate ({cobrasDerrotadas})");
        Verificar(_partida.Jogador.QuestEstaCompletada(questLavoura), "F15-D: quest concluída ao voltar à Fazenda com 3 presas (Motor)");
        Verificar(_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PASSE_AVENTUREIRO && ii.Quantidade > 0),
            "F15-D: o Passe de Aventureiro foi recebido como recompensa");
        Verificar(_partida.Jogador.Ouro >= ouroAntesLavoura + 40, "F15-D: o ouro da recompensa foi creditado");
        Verificar(_areaAtiva is AreaFazenda && _areaAtiva.Fala.Contains("passe"), "F15-D: o fazendeiro agradece e lembra do passe");

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_AREA_DOS_CAMPONESES));
        Verificar(_areaAtiva is AreaCamponeses { LavouraLivre: true }, "F15-D: as camponesas voltam à lavoura");

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Frames(3);
        var saidaPosto = _areaAtiva.Saidas.First(s => s.Destino.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        _areaAtiva.Jogador.Position = saidaPosto.Position;
        await Frames(10);
        saidaPosto.Interagir();
        Verificar(_partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_POSTO_DE_GUARDA && _areaAtiva is AreaPosto,
            "F15-D: com o Passe da quest, o Posto de Guarda libera a entrada");

        // ---- Fase 15-E: além dos portões — Posto, Ponte, Floresta, combate
        // com a Aranha, save/load e volta (regras todas do Motor) ----

        AnimatedSprite2D Corpo(Node2D dono) => dono.GetChildren().OfType<AnimatedSprite2D>().First();
        Sprite2D PasseVisto() => _areaAtiva.GetChildren().OfType<Sprite2D>().FirstOrDefault(s => s.Texture?.ResourcePath.EndsWith("passe.png") == true);
        bool PasseNaTela() => PasseVisto() != null;
        bool PasseRiscado() => PasseVisto()?.GetChildren().OfType<Line2D>().Count() == 2;
        async Task Usa(int destinoId)
        {
            var saida = _areaAtiva.Saidas.First(s => s.Destino.ID == destinoId);
            _areaAtiva.Jogador.Position = saida.Position;
            await Frames(10);
            saida.Interagir();
            await Frames(3);
        }

        Verificar(PasseNaTela() && !PasseRiscado(), "F15-E: o passe aceito é mostrado ao chegar ao Posto");
        Verificar(_areaAtiva.Fala.Contains("teias"), "F15-E: o capitão avisa sobre a mata");
        Verificar(PontosLivres(new[] { new Vector2(300, 200), new Vector2(100, 200), new Vector2(500, 200) }),
            "F15-E: Posto: spawn, entradas e saídas livres de colisão");

        // Sem o passe (retirado só para o teste), a sentinela barra na Praça
        await Usa(Mundo.LOCAL_ID_PRACA);
        Verificar(_areaAtiva.Fala.Contains("em ordem"), "F15-E: a sentinela reconhece o passe (inventário do Motor)");
        Verificar(PontosLivres(new[] { new Vector2(700, 400), new Vector2(400, 300) }), "F15-E: a sentinela não bloqueia a entrada da Praça");
        var itemPasse = _partida.Jogador.Inventario.First(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PASSE_AVENTUREIRO);
        _partida.Jogador.Inventario.Remove(itemPasse);
        await Usa(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        Verificar(_areaAtiva is AreaPraca && PasseRiscado() && _areaAtiva.Fala.Contains("Alto"),
            "F15-E: sem o passe, a recusa aparece na Praça (passe riscado e sentinela)");
        Verificar(_spawnDestino == null, "F15-E: a saída recusada não muda o próximo ponto de entrada");
        _partida.Jogador.Inventario.Add(itemPasse);
        await Usa(Mundo.LOCAL_ID_POSTO_DE_GUARDA);

        // A travessia: a luz escurece e os sons mudam com o jogador
        await Usa(Mundo.LOCAL_ID_PONTE);
        Verificar(_areaAtiva is AreaPonte, "F15-E: do Posto à Ponte");
        Verificar(!PasseNaTela(), "F15-E: o passe só é mostrado na entrada do Posto");
        Verificar(PontosLivres(new[] { new Vector2(400, 150), new Vector2(100, 150), new Vector2(700, 150) }),
            "F15-E: Ponte: spawn, entradas e saídas livres de colisão");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var luzPonte = _areaAtiva.GetChildren().OfType<CanvasModulate>().First();
        float claridadeOeste = luzPonte.Color.Luminance;
        _areaAtiva.Jogador.Position = new Vector2(100, 150);
        Input.ActionPress("mover_direita");
        await Frames(270);
        Input.ActionRelease("mover_direita");
        await Frames(2);
        Verificar(_areaAtiva.Jogador.Position.X > 700f, "F15-E: o jogador atravessa a Ponte a pé, sem obstáculos");
        Verificar(luzPonte.Color.Luminance < claridadeOeste - 0.2f && _areaAtiva.Jogador.Lanterna > 0.4f,
            "F15-E: a noite cai durante a travessia e a lanterna se acende");
        _areaAtiva.Jogador.Position = new Vector2(400, 150);
        Input.ActionPress("mover_cima");
        await Frames(60);
        Input.ActionRelease("mover_cima");
        Verificar(_areaAtiva.Jogador.Position.Y > 86f, "F15-E: o parapeito impede cair no rio");
        Verificar(_ambiencia.Volume("agua") > 0.3f, "F15-E: ouve-se o rio na Ponte");

        await Usa(Mundo.LOCAL_ID_CAMPO_DAS_ARANHAS);
        Verificar(_areaAtiva is AreaFloresta, "F15-E: da Ponte à Floresta");
        Verificar(PontosLivres(new[] { new Vector2(400, 300), new Vector2(100, 300), new Vector2(500, 300) }),
            "F15-E: Floresta: spawn, entrada e ponto da Aranha livres de colisão");

        // A Aranha: percebe, persegue, avisa, ataca e se vira para o jogador
        var aranha2d = _areaAtiva.Inimigos[0];
        var corpoAranha = Corpo(aranha2d);
        Verificar(corpoAranha.SpriteFrames.HasAnimation("aviso"), "F15-E: a Aranha aparece com a arte original e seus gestos");
        _partida.Jogador.VidaAtual = 500;
        aranha2d.Monstro.VidaAtual = 1000; // não morre durante a amostra
        aranha2d.Position = new Vector2(500, 300);
        _areaAtiva.Jogador.Position = new Vector2(420, 300);
        await Frames(20);
        Verificar(aranha2d.Position.X < 495f && corpoAranha.FlipH, "F15-E: a Aranha persegue, virada para o jogador (esquerda)");
        var gestos = new HashSet<string>();
        for (int i = 0; i < 150; i++)
        {
            await Frames(1);
            gestos.Add(corpoAranha.Animation);
        }
        Verificar(gestos.Contains("aviso") && gestos.Contains("bote"), "F15-E: ela se ergue antes de atacar e dá o bote");
        _areaAtiva.Jogador.Position = aranha2d.Position + new Vector2(25f, 0f);
        await Frames(3);
        Verificar(!corpoAranha.FlipH, "F15-E: parada, ela se vira se o jogador passa para o outro lado");

        // O jogador: golpe, arma em uso e ferimento
        var corpoJogador = Corpo(_areaAtiva.Jogador);
        _areaAtiva.Jogador.MostraDano();
        Verificar(corpoJogador.Animation.ToString().StartsWith("ferido"), "F15-E: o jogador reage ao dano");
        AtacarInimigo();
        Verificar(corpoJogador.Animation == "ataque_right" && corpoJogador.FlipH && corpoJogador.GetChildren().OfType<Sprite2D>().First().Visible,
            "F15-E: o jogador golpeia virado para o alvo, com a arma na mão");
        await Frames(20);
        Verificar(_areaAtiva.Jogador.Animacao == "idle_left" && corpoJogador.Animation == "idle_right"
                && corpoJogador.GetChildren().OfType<Sprite2D>().First().Visible,
            "F15-E: depois do golpe, volta a ficar parado, com a arma na mão enquanto há luta");

        // Save/load no meio do combate
        _partida.MonstrosAtuais[0].VidaAtual = 6;
        _partida.Jogador.VidaAtual = 7;
        SalvarJogo();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PONTE));
        CarregarJogo();
        await Frames(3);
        Verificar(_areaAtiva is AreaFloresta && _partida.MonstrosAtuais.Count == 1 && _partida.MonstrosAtuais[0].VidaAtual == 6
                && _partida.Jogador.VidaAtual == 7 && _areaAtiva.Inimigos.Count == 1,
            "F15-E: save/load na Floresta mantém a Aranha ferida e a vida do jogador");

        // Combate até o fim, com o loot e a progressão do Motor
        _partida.Jogador.VidaAtual = 500;
        int xpAntesAranha = _partida.Jogador.PontosExperiencia, ouroAntesAranha = _partida.Jogador.Ouro;
        for (int golpe = 0; golpe < 40 && _partida.MonstrosAtuais.Count > 0; golpe++)
        {
            _areaAtiva.Jogador.Position = _areaAtiva.Inimigos[0].Position + new Vector2(-30f, 0f);
            await Frames(2);
            AtacarInimigo();
        }
        Verificar(_partida.MonstrosAtuais.Count == 0 && _areaAtiva.Inimigos.Count == 0, "F15-E: a Aranha gigante é derrotada");
        Verificar(_partida.Jogador.PontosExperiencia == xpAntesAranha + 120 && _partida.Jogador.Ouro == ouroAntesAranha + 60,
            "F15-E: XP (120) e ouro (60) da Aranha creditados pelo Motor");
        Verificar(_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID is Mundo.ITEM_ID_PRESA_DE_ARANHA or Mundo.ITEM_ID_SEDA_DE_ARANHA),
            "F15-E: loot da Aranha no inventário");
        Verificar(_areaAtiva.GetChildren().OfType<Sprite2D>().Any(s => s.Texture is AtlasTexture a && a.Atlas.ResourcePath.EndsWith("aranha.png")),
            "F15-E: o corpo da Aranha fica no chão");

        // De volta ao povoado
        await Usa(Mundo.LOCAL_ID_PONTE);
        await Usa(Mundo.LOCAL_ID_POSTO_DE_GUARDA);
        Verificar(_areaAtiva is AreaPosto && _areaAtiva.Fala.Contains("Respeito"), "F15-E: na volta, o capitão reconhece o feito");
        Verificar(!PasseNaTela(), "F15-E: voltando da Ponte, o passe não é pedido de novo");
        await Usa(Mundo.LOCAL_ID_PRACA);
        Verificar(_areaAtiva is AreaPraca, "F15-E: de volta à Praça");

        // Fase 15-F: a música da área toca, cala com a tecla M e cruza na troca;
        // o nível novo (decisão do Motor) é anunciado
        async Task<bool> Espera(Func<bool> condicao)
        {
            for (int i = 0; i < 900 && !condicao(); i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return condicao();
        }
        Verificar(await Espera(() => _musica.Volume("povoado") > 0.5f && _musica.Volume("vigia") == 0f), "F15-F: na Praça toca o tema do povoado, e o do Posto se cala");
        _UnhandledInput(new InputEventAction { Action = "alternar_musica", Pressed = true });
        Verificar(await Espera(() => _musica.Volume("povoado") == 0f), "F15-F: M cala a música");
        _UnhandledInput(new InputEventAction { Action = "alternar_musica", Pressed = true });
        ApresentaNivel(_partida.Jogador.Level - 1);
        Verificar(_areaAtiva.GetChildren().OfType<Label>().Any(l => l.Text == $"Nível {_partida.Jogador.Level}!"), "F15-F: o nível novo é anunciado sobre o jogador");

        // Pendências da Fase 15-D: save/load na Fazenda e orientação da Cobra
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA_DA_FAZENDA));
        SalvarJogo();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        CarregarJogo();
        await Frames(3);
        Verificar(_areaAtiva is AreaFazenda && _partida.Jogador.QuestEstaCompletada(questLavoura) && _areaAtiva.Fala.Contains("passe"),
            "F15-E: save/load na Fazenda restaura a área, a quest e a fala");
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_AREA_DOS_CAMPONESES));
        await Frames(3);
        foreach (int lado in new[] { 1, -1 })
        {
            var cobra = _areaAtiva.Inimigos[0];
            _areaAtiva.Jogador.Position = cobra.Position + new Vector2(100f * lado, 0f);
            await Frames(5);
            Verificar(Corpo(cobra).FlipH == lado < 0, $"F15-E: a Cobra se vira para o jogador ({(lado > 0 ? "direita" : "esquerda")})");
        }

        // ---- Fase 16: cadência, aviso e esquiva, pausa, atributos e comércio ----

        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Frames(3);
        var rato = _areaAtiva.Inimigos[0];
        rato.Monstro.VidaAtual = 1000000;
        jogador.VidaAtual = 100000;

        // Golpes dados em n quadros, pela vida do Rato
        async Task<int> ContaGolpes(int quadros, Action<int> porQuadro)
        {
            int golpesDados = 0;
            for (int i = 0; i < quadros; i++)
            {
                int vida = rato.Monstro.VidaAtual;
                _areaAtiva.Jogador.Position = rato.Position + new Vector2(-35f, 0f);
                porQuadro(i);
                await Frames(1);
                if (rato.Monstro.VidaAtual < vida)
                    golpesDados++;
            }
            return golpesDados;
        }
        void Aperta() => _UnhandledInput(new InputEventAction { Action = "atacar", Pressed = true });

        await Frames(90);
        int esperados = Mathf.CeilToInt(3.0 / IntervaloGolpe);
        Input.ActionPress("atacar");
        int segurando = await ContaGolpes(180, _ => { });
        Input.ActionRelease("atacar");
        Verificar(Mathf.Abs(segurando - esperados) <= 1, $"F16: segurar a tecla golpeia no intervalo do Motor ({segurando} em 3 s)");
        await Frames(90);
        int apertando = await ContaGolpes(180, i => { if (i % 2 == 0) Aperta(); });
        Verificar(Mathf.Abs(apertando - esperados) <= 1, $"F16: apertar sem parar não golpeia mais rápido ({apertando} em 3 s)");
        await Frames(90);
        int umToque = await ContaGolpes(90, i => { if (i == 0) Aperta(); });
        Verificar(umToque == 1, "F16: um toque, um golpe");

        // Aviso: o golpe só acerta quem fica
        bool Avisando() => rato.GetChildren().OfType<Label>().Any(l => l.Text == "!" && l.Visible);
        async Task EsperaAviso()
        {
            for (int i = 0; i < 300 && !Avisando(); i++)
            {
                _areaAtiva.Jogador.Position = rato.Position + new Vector2(-35f, 0f);
                await Frames(1);
            }
        }
        await EsperaAviso();
        int vidaNoAviso = jogador.VidaAtual;
        Verificar(Avisando(), "F16: o Rato avisa antes de atacar");
        _areaAtiva.Jogador.Position = rato.Position + new Vector2(-80f, 0f);
        await Frames(30);
        Verificar(jogador.VidaAtual == vidaNoAviso, "F16: sair do alcance durante o aviso evita o golpe");
        await EsperaAviso();
        vidaNoAviso = jogador.VidaAtual;
        await Frames(30);
        Verificar(jogador.VidaAtual < vidaNoAviso, "F16: quem fica no alcance é atingido");

        // Com um painel aberto, nada se move nem ataca, mesmo depois de carregar
        AlternaPainel(_painelPersonagem);
        int vidaPausada = jogador.VidaAtual;
        Vector2 ratoPausado = rato.Position;
        _areaAtiva.Jogador.Position = rato.Position + new Vector2(-60f, 0f);
        Aperta();
        await Frames(150);
        Verificar(jogador.VidaAtual == vidaPausada && rato.Position == ratoPausado && _golpePedido <= 0 && _areaAtiva.Jogador.Position.DistanceTo(ratoPausado) > 59f, "F16: com um painel aberto, o jogo pausa");
        SalvarJogo();
        CarregarJogo();
        Verificar(_painelAberto == null && !GetTree().Paused, "F16: carregar um save fecha o painel e retoma o jogo");
        await Frames(3);

        // Atributos: o painel pede, o Motor decide, o HUD lembra
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(4);
        jogador.Forca = jogador.Agilidade = jogador.Vigor = Jogador.AtributoInicial;
        AtualizaInterface();
        Verificar(_hud.TextoPontos.Contains("9"), "F16: o HUD avisa que há pontos para distribuir (9)");
        AlternaPainel(_painelPersonagem);
        List<Button> Botoes(Node no) => no.GetChildren().SelectMany(Botoes).Concat(no is Button b ? new[] { b } : Array.Empty<Button>()).ToList();
        var mais = Botoes(_painelPersonagem).Where(b => b.Text == "+").ToList();
        Verificar(mais.Count == 4 && mais.All(b => !b.Disabled) && mais[0].HasFocus(), "F16: quatro atributos, com o foco no primeiro");
        for (int i = 0; i < 12; i++)
            mais[i % 3].EmitSignal(BaseButton.SignalName.Pressed);
        Verificar(jogador.Forca == 8 && jogador.Agilidade == 8 && jogador.Vigor == 8 && mais.All(b => b.Disabled), "F16: os botões gastam os pontos, e só os que existem");
        Verificar(_painelPersonagem.Textos.Contains($"{jogador.DanoCom(_partida.ArmaSelecionada).Minimo} a ") && _hud.TextoPontos == "", "F16: painel e HUD mostram o resultado");
        AlternaPainel(_painelPersonagem);

        // Save/load com atributos
        SalvarJogo();
        jogador.Forca = 5;
        CarregarJogo();
        Verificar(jogador.Forca == 8 && jogador.PontosDisponiveis == 0, "F16: os atributos voltam com o save");
        await Frames(3);

        // Comércio na Praça: a Faca, e as lembranças
        await Frames(2);
        Verificar(!PodeNegociar, "F16: longe do feirante não se negocia");
        _areaAtiva.Jogador.Position = new Vector2(320, 270);
        await Frames(3);
        Verificar(PodeNegociar && _dica.Visible, "F16: perto do feirante aparece a dica de negociar");
        Verificar(PontosLivres(new[] { new Vector2(320, 270) }), "F16: o ponto do feirante é livre de colisão");
        jogador.Ouro = 100;
        void Interage() => _UnhandledInput(new InputEventAction { Action = "interagir", Pressed = true });
        Interage();
        Verificar(_painelAberto == _painelLoja && _painelLoja.Textos.Contains("Feirante"), "F16: E abre a loja do feirante");
        Botoes(_painelLoja)[0].EmitSignal(BaseButton.SignalName.Pressed);
        Verificar(jogador.Ouro == 20 && jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_FACA_DE_CACA) && _painelLoja.Resposta.Contains("comprou"),
            "F16: a Faca de Caça é comprada por 80 de ouro");
        // O arco já não está à venda aqui: a sentinela o empresta
        int valor = jogador.ValorDasLembrancas;
        // O que se caça no povoado serve às oficinas: a venda em conjunto não leva
        int caudas = jogador.Inventario.Where(ii => Mundo.CategoriaDe(ii.Detalhes) == Categoria.Material).Sum(ii => ii.Quantidade);
        Botoes(_painelLoja)[1].EmitSignal(BaseButton.SignalName.Pressed);
        Verificar(valor == 0 && jogador.Ouro == 20 && caudas == jogador.Inventario.Where(ii => Mundo.CategoriaDe(ii.Detalhes) == Categoria.Material).Sum(ii => ii.Quantidade) && _painelLoja.Textos.Contains("Vender 1 de"), $"F16: vender as lembranças poupa os {caudas} materiais, que têm linha própria");
        Botoes(_painelLoja)[2].GrabFocus();
        Botoes(_painelLoja)[2].EmitSignal(BaseButton.SignalName.Pressed);
        Verificar(jogador.Ouro > 20 && jogador.Inventario.Where(ii => Mundo.CategoriaDe(ii.Detalhes) == Categoria.Material).Sum(ii => ii.Quantidade) == caudas - 1, "F16: e ali se vende um, de propósito");
        Verificar(Botoes(_painelLoja)[2].HasFocus(), "F16: depois de vender, o foco não passa para outra linha");
        Interage();
        Verificar(_painelAberto == null, "F16: E fecha a loja");

        // Inventário: escolher uma arma a empunha (fora de combate: Fase 19-C)
        _partida.PassaTempo(Partida.TempoDeCombate);
        AlternaPainel(_painelInventario);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        Verificar(_partida.ArmaSelecionada.ID == Mundo.ITEM_ID_FACA_DE_CACA && _cinta.TextoArma.Contains("Faca"), "F16: usar a Faca no inventário a empunha");
        AlternaPainel(_painelInventario);

        // Na Cabana: poções e redistribuição
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CABANA_DOS_ALQUIMISTAS));
        await Frames(3);
        _areaAtiva.Jogador.Position = new Vector2(416, 142);
        await Frames(3);
        Verificar(PodeNegociar && _areaAtiva.FalaVisivel && PontosLivres(new[] { new Vector2(416, 142) }), "F16: diante da alquimista se negocia");
        jogador.Ouro = 100;
        int pocoesAntes = jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA)?.Quantidade ?? 0;
        Interage();
        Botoes(_painelLoja)[0].EmitSignal(BaseButton.SignalName.Pressed);
        Botoes(_painelLoja).Last().EmitSignal(BaseButton.SignalName.Pressed); // depois das poções e das lições
        Verificar(jogador.Inventario.First(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA).Quantidade == pocoesAntes + 1
                && jogador.PontosDisponiveis == 9 && jogador.Ouro == 100 - 15 - 40,
            "F16: a alquimista vende a poção e devolve os pontos (level 4: 40 de ouro)");
        FechaPainelAberto();

        return falhas;
    }

    private static bool ConteemTecla(string acao, Key tecla)
    {
        // O Godot normaliza teclas especiais (setas) para PhysicalKeycode ao
        // carregar o Input Map; letras chegam como Keycode virtual
        foreach (var evento in InputMap.ActionGetEvents(acao))
        {
            if (evento is InputEventKey teclaEvento &&
                (teclaEvento.Keycode == tecla || teclaEvento.PhysicalKeycode == tecla))
                return true;
        }

        return false;
    }
}
