using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/* Os menus do Jogo: tela de título, pausa, opções, confirmações, e o caminho
   entre eles e a partida.
   Sem partida (_partida nula), mostra-se a tela de título. Os menus formam uma
   pilha sobre o que estiver aberto (a partida, um painel dela ou o título): só o
   do alto aparece, e Esc fecha um de cada vez. A pausa tem uma regra só
   (EmPausa), aplicada a cada mudança: fechar uma janela nunca retoma o jogo com
   outra aberta. */
public partial class Jogo
{
    private readonly Stack<PainelJanela> _menus = new();
    private TelaTitulo _titulo;
    private PainelPausa _pausa;
    private PainelOpcoes _opcoes;
    private PainelConfirma _confirma;
    private PainelAventuras _salvas;
    private PainelCriacao _criacao;
    private PainelNome _nome;
    private int _espacoDaCriacao;
    private string _conteudoNaCriacao; // o que havia no espaço quando a criação abriu
    private Aviso _aviso;
    private ColorRect _cortina;
    private bool _emTransicao;
    private bool _confirmandoSaida;
    private ulong _perguntouEm; // quando a pergunta de saída apareceu (ms)

    // O estado no último salvamento (ou no início): diferente do atual, há
    // progresso não salvo
    private string _textoSalvo;
    // As aventuras salvas (Motor). A partida pertence a um espaço do começo ao fim:
    // salvar, carregar, F5 e F9 só mexem nele. Os AutoTests e a arena trocam a pasta
    protected Aventuras _aventuras = new(ProjectSettings.GlobalizePath("user://aventuras"));
    // O save único de antes da Fase 18-B, trazido uma vez para um espaço (nulo = não procurar)
    protected string _saveAntigo = ProjectSettings.GlobalizePath("user://save.json");
    private int _espaco = 1;
    private string _caminhoSave => _aventuras.Caminho(_espaco);
    // O arquivo do espaço é desta partida? Uma aventura nova só o ocupa ao salvar
    private bool _saveDestaPartida;
    // O que o arquivo tinha quando esta partida o viu: diferente, outro o mudou
    private string _conteudoVisto;
    private bool _pediuParaSair; // fecharam a janela no meio de uma transição

    private bool EmPausa => _partida == null || _painelAberto != null || _menus.Count > 0 || _emTransicao;
    private bool NaoSalvo => _partida != null && Salvamento.ParaTexto(_partida) != _textoSalvo;

    private void AtualizaPausa() => GetTree().Paused = EmPausa;

    private void CriaMenus()
    {
        var fundo = new CanvasLayer { Layer = 3 };
        AddChild(fundo);
        _titulo = new TelaTitulo { Theme = Estilo.CriaTema(), Visible = false };
        fundo.AddChild(_titulo);
        _titulo.Continuar += ContinuaDoTitulo;
        _titulo.Nova += PedeNovaAventura;
        _titulo.Carregar += () => AbreSalvas(PainelAventuras.Uso.Abrir);
        _titulo.Opcoes += AbreOpcoes;
        _titulo.Sair += PedeSair;

        var camada = new CanvasLayer { Layer = 4 };
        AddChild(camada);
        var raiz = new Control { AnchorRight = 1f, AnchorBottom = 1f, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = _titulo.Theme };
        camada.AddChild(raiz);
        _pausa = new PainelPausa { Visible = false, Situacao = () => (_espaco, _aventuras.Todas().Any(e => !e.Vazio), NaoSalvo) };
        _pausa.Continuar += FechaMenu;
        _pausa.Salvar += () => PedeSalvar();
        _pausa.Carregar += () => AbreSalvas(PainelAventuras.Uso.Trocar);
        _pausa.Opcoes += AbreOpcoes;
        _pausa.Titulo += PedeTitulo;
        _pausa.Sair += PedeSair;
        raiz.AddChild(_pausa);
        _opcoes = new PainelOpcoes { Visible = false };
        raiz.AddChild(_opcoes);
        _salvas = new PainelAventuras { Visible = false, Le = () => _aventuras.Todas(), EmJogo = () => _partida != null && _saveDestaPartida ? _espaco : 0 };
        _salvas.Escolhido += EscolheEspaco;
        _salvas.Excluido += PedeExcluir;
        raiz.AddChild(_salvas);
        _criacao = new PainelCriacao { Visible = false };
        _criacao.Criado += (nome, aparencia) => Transicao(() =>
        {
            NovaAventura(_espacoDaCriacao, nome, aparencia);
            _conteudoVisto = _conteudoNaCriacao; // outra janela pode ter salvado ali enquanto isso
        });
        _criacao.Cancelado += FechaMenu;
        raiz.AddChild(_criacao);
        _nome = new PainelNome { Visible = false };
        _nome.Cancelado += FechaMenu;
        _nome.Escolhido += nome =>
        {
            _partida.Renomear(nome);
            FechaMenu();
            Avisa($"Agora você se chama {_partida.Jogador.Nome}. Vale no próximo salvamento.");
        };
        raiz.AddChild(_nome);
        _painelPersonagem.NomePedido += () => AbreMenu(_nome);
        _confirma = new PainelConfirma { Visible = false };
        _confirma.Escolhido += acao =>
        {
            FechaMenu();
            acao?.Invoke();
        };
        raiz.AddChild(_confirma);

        _cortina = new ColorRect { Color = new Color("0b0709"), AnchorRight = 1f, AnchorBottom = 1f, Modulate = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };
        raiz.AddChild(_cortina);
        _telaMorte = new TelaMorte();
        raiz.AddChild(_telaMorte);
        _aviso = new Aviso();
        raiz.AddChild(_aviso);
    }

    private void Avisa(string texto, bool falha = false) => _aviso.Mostra(texto, falha);

    // ---- Pilha de menus ----

    private void AbreMenu(PainelJanela menu)
    {
        MostraDeBaixo(false);
        _menus.Push(menu);
        _golpePedido = _habilidadePedida = 0;
        AfrouxaCorda();
        AtualizaPausa();
        menu.Mostra(_partida);
    }

    private void FechaMenu()
    {
        if (_menus.Count == 0)
            return;
        var fechado = _menus.Pop();
        fechado.Visible = false;
        _confirmandoSaida = false;
        if (fechado == _opcoes)
        {
            if (!Preferencias.Salva())
                Avisa("As opções valem agora, mas não puderam ser gravadas.", true);
            if (_partida != null)
                AtualizaInterface(); // as dicas mostram as teclas
        }
        MostraDeBaixo(true);
        AtualizaPausa();
    }

    // O que está logo abaixo do menu do alto: outro menu, o título ou um painel
    private void MostraDeBaixo(bool visivel)
    {
        var painel = _menus.Count > 0 ? _menus.Peek() : _painelAberto;
        if (painel == null && _partida == null)
        {
            if (visivel)
                ReleSaveNoTitulo();
            _titulo.MostraMenu(visivel);
        }
        else if (painel != null && visivel)
            painel.Mostra(_partida);
        else if (painel != null)
            painel.Visible = false;
    }

    // Esc: um passo para trás; sem nada aberto, pausa
    private void Volta()
    {
        if (_menus.Count > 0)
        {
            if (!_menus.Peek().Cancela())
                FechaMenu();
        }
        else if (_painelAberto != null)
            FechaPainelAberto();
        else if (_partida != null)
        {
            _pausa.Reinicia();
            AbreMenu(_pausa);
        }
    }

    private void AbreOpcoes()
    {
        AbreMenu(_opcoes);
        _opcoes.Abre(FechaMenu);
    }

    private void Confirma(string titulo, string texto, params (string Texto, Action Acao)[] opcoes)
    {
        if (_menus.Count > 0 && _menus.Peek() == _confirma)
            FechaMenu();
        _confirma.Pergunta(titulo, texto, opcoes);
        AbreMenu(_confirma);
    }

    // Com um painel da partida aberto, a tecla que o abriu o fecha antes de a
    // interface a interpretar (Tab, por exemplo, mudaria o foco). Um botão do
    // mouse não: dentro do painel ele clica
    public override void _Input(InputEvent evento)
    {
        if (_painelAberto == null || _menus.Count > 0 || _emTransicao || evento is InputEventMouseButton)
            return;
        string acao = _painelAberto == _painelInventario ? "abrir_inventario" : _painelAberto == _painelPersonagem ? "abrir_personagem"
            : _painelAberto == _painelQuests ? "abrir_quests" : _painelAberto == _painelHabilidades ? "abrir_habilidades" : _painelAberto == _painelMapa ? "abrir_mapa" : "interagir";
        if (!evento.IsActionPressed(acao) || new[] { "ui_accept", "ui_cancel", "ui_up", "ui_down", "ui_left", "ui_right" }.Any(ui => evento.IsAction(ui)))
            return;
        FechaPainelAberto();
        GetViewport().SetInputAsHandled();
    }

    // ---- Transição ----

    // A tela escurece, a ação acontece no escuro e a tela volta. O jogo fica
    // parado até o fim: ninguém é atacado por trás da cortina
    private void Transicao(Action acao)
    {
        if (_emTransicao)
            return;
        _emTransicao = true;
        AtualizaPausa();
        GetViewport().GuiReleaseFocus();
        _cortina.MouseFilter = Control.MouseFilterEnum.Stop;
        var tween = CreateTween();
        tween.TweenProperty(_cortina, "modulate:a", 1f, 0.35);
        tween.TweenCallback(Callable.From(acao));
        tween.TweenInterval(0.1);
        tween.TweenProperty(_cortina, "modulate:a", 0f, 0.45);
        tween.TweenCallback(Callable.From(FimDaTransicao));
    }

    private void FimDaTransicao()
    {
        _emTransicao = false;
        _cortina.MouseFilter = Control.MouseFilterEnum.Ignore;
        AtualizaPausa();
        if (_partida == null && _menus.Count == 0)
            _titulo.MostraMenu(true);
        if (_pediuParaSair)
        {
            _pediuParaSair = false;
            PedeSair();
        }
    }

    // ---- Título e partida ----

    private void MostraTitulo()
    {
        FechaTudo();
        RetiraArea();
        _partida = null;
        _camadaInterface.Visible = _camadaVinheta.Visible = false;
        _titulo.Visible = true;
        _titulo.Reinicia();
        ReleSaveNoTitulo();
        _titulo.MostraMenu(true);
        AtualizaPausa();
    }

    private void ReleSaveNoTitulo()
    {
        var todas = _aventuras.Todas();
        int? ultima = _aventuras.Ultima;
        var recente = Aventuras.MaisRecente(todas, ultima);
        var problema = todas.FirstOrDefault(e => e.Numero == ultima && !e.Vazio && !e.Abre) ?? (recente == null ? todas.FirstOrDefault(e => !e.Vazio) : null);
        _titulo.DefineSave(todas.Any(e => !e.Vazio), recente != null,
            string.Join("\n", new[] { problema, recente }.Where(e => e != null).Select(PainelAventuras.Descreve)), problema != null);
        _titulo.MostraProtagonista(recente?.Estado.Aparencia ?? Aparencia.Masculina, recente?.Estado.EmUso() ?? Enumerable.Empty<int>());
    }

    private void TrazSaveAntigo()
    {
        switch (_aventuras.Migrar(_saveAntigo, out int numero))
        {
            case Aventuras.Migracao.Feita:
                Avisa($"Seu save anterior agora é a aventura {numero}.");
                break;
            case Aventuras.Migracao.SemEspaco:
                Avisa("Há um save anterior para trazer. Libere um espaço em Aventuras salvas.", true);
                break;
            case Aventuras.Migracao.Falhou:
                Avisa("Seu save anterior não pôde ser trazido. Ele continua intacto.", true);
                break;
        }
    }

    private void FechaTudo()
    {
        while (_menus.Count > 0)
            _menus.Pop().Visible = false;
        _confirmandoSaida = false;
        if (_painelAberto != null)
            _painelAberto.Visible = false;
        _painelAberto = null;
    }

    // Uma partida pronta (nova ou carregada) toma o lugar do que houver, sem
    // nada da anterior: área, golpe pendente, mensagens, janelas
    protected void ComecaPartida(Partida partida, int espaco, bool salva)
    {
        FechaTudo();
        AfrouxaCorda();
        RetiraArea();
        _spawnDestino = null;
        TerminaHabilidade();
        _recargaGolpe = _golpePedido = _habilidadePedida = 0;
        _mensagens.Limpa();
        _titulo.Visible = false;
        _camadaInterface.Visible = _camadaVinheta.Visible = true;
        _partida = partida;
        _espaco = espaco;
        _saveDestaPartida = salva;
        _conteudoVisto = _aventuras.Conteudo(espaco);
        _textoSalvo = Salvamento.ParaTexto(partida);
        if (salva)
            _aventuras.MarcaUso(espaco);
        AtualizaInterface();
        AtualizaPausa();
    }

    // Nada é gravado até o jogador salvar
    protected void NovaAventura(int espaco = 1, string nome = null, Aparencia aparencia = Aparencia.Masculina)
    {
        var partida = new Partida(nome, aparencia);
        var mensagens = partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        ComecaPartida(partida, espaco, false);
        foreach (var mensagem in mensagens)
            _mensagens.AdicionaMensagem(mensagem);
    }

    // No primeiro espaço vazio; sem nenhum, o jogador escolhe qual substituir
    private void PedeNovaAventura()
    {
        if (_aventuras.Todas().FirstOrDefault(e => e.Vazio) is { } vazio)
            AbreCriacao(vazio.Numero);
        else
            AbreSalvas(PainelAventuras.Uso.Substituir);
    }

    // Quem vai viver a aventura. Desistir volta para onde se estava: até confirmar,
    // não há partida nem espaço tomado
    private void AbreCriacao(int espaco)
    {
        _espacoDaCriacao = espaco;
        _conteudoNaCriacao = _aventuras.Conteudo(espaco);
        _criacao.Prepara();
        AbreMenu(_criacao);
    }

    private void ContinuaDoTitulo()
    {
        if (Aventuras.MaisRecente(_aventuras.Todas(), _aventuras.Ultima) is { } recente)
            Abre(recente);
        else
            ReleSaveNoTitulo();
    }

    // Outra aventura toma o lugar do que houver, numa partida nova: nada se mistura
    private void Abre(Aventuras.Espaco espaco)
    {
        Transicao(() =>
        {
            var partida = new Partida();
            if (partida.Carregar(_aventuras.Caminho(espaco.Numero)))
                ComecaPartida(partida, espaco.Numero, true);
            else
            {
                Avisa(PainelAventuras.Descreve(_aventuras.Examinar(espaco.Numero)), true);
                if (_partida == null)
                    ReleSaveNoTitulo();
            }
        });
    }

    // ---- As aventuras salvas ----

    private void AbreSalvas(PainelAventuras.Uso uso)
    {
        if (_saveAntigo != null && uso == PainelAventuras.Uso.Abrir)
            TrazSaveAntigo(); // pode ter surgido um espaço para ele
        _salvas.Prepara(uso, _partida != null ? _espaco : _aventuras.Ultima ?? 1);
        AbreMenu(_salvas);
    }

    private void EscolheEspaco(Aventuras.Espaco espaco)
    {
        if (_partida == null && _salvas.UsoAtual == PainelAventuras.Uso.Substituir)
            Confirma($"Substituir a aventura {espaco.Numero}?", $"{PainelAventuras.Descreve(espaco)}\n\nEla dará lugar à nova na primeira vez que você salvar. Até lá, continua guardada.",
                ("Substituir", () => AbreCriacao(espaco.Numero)), ("Cancelar", null));
        else if (espaco.Vazio)
            AbreCriacao(espaco.Numero);
        else if (!espaco.Abre)
            Confirma($"Aventura {espaco.Numero}", $"Não é possível abrir: {PainelAventuras.Problema(espaco.Situacao)}\n\nO arquivo não foi alterado, e as outras aventuras não são afetadas.", ("Voltar", null));
        else if (_partida != null && _saveDestaPartida && espaco.Numero == _espaco)
            PedeCarregar();
        else if (NaoSalvo)
            Confirma($"Abrir a aventura {espaco.Numero}?", $"{PainelAventuras.Descreve(espaco)}\n\nO que você fez na aventura atual desde o último salvamento será perdido.",
                ("Abrir", () => Abre(espaco)), ("Cancelar", null));
        else
            Abre(espaco);
    }

    private void PedeExcluir(Aventuras.Espaco espaco)
    {
        Confirma($"Excluir a aventura {espaco.Numero}?", $"{PainelAventuras.Descreve(espaco)}\n\nNão será mais possível continuá-la. As outras não são afetadas.",
            ("Excluir", () =>
            {
                bool excluiu = _aventuras.Excluir(espaco.Numero);
                Avisa(excluiu ? $"Aventura {espaco.Numero} excluída." : "A aventura não pôde ser excluída: o arquivo está em uso.", !excluiu);
                if (excluiu && _saveAntigo != null)
                    TrazSaveAntigo(); // se esperava por um espaço
                _salvas.Atualizar(_partida);
            }), ("Cancelar", null));
    }

    // ---- Salvar, carregar e sair, com as perguntas necessárias ----

    // depois: o que fazer se o jogo foi mesmo salvo
    private void PedeSalvar(Action depois = null)
    {
        void Salva()
        {
            if (SalvarJogo())
                depois?.Invoke();
        }
        // Substituir uma aventura já foi confirmado ao começar esta. Aqui, só se
        // o arquivo mudou por fora: outra janela do jogo, uma cópia restaurada
        string agora = _aventuras.Conteudo(_espaco);
        if (agora == null || agora == _conteudoVisto)
            Salva();
        else
            Confirma("Substituir a aventura salva?", $"{PainelAventuras.Descreve(_aventuras.Examinar(_espaco))}\n\nEste espaço mudou fora desta partida. Salvar agora substitui o que está nele.",
                ("Substituir", Salva), ("Cancelar", null));
    }

    // Volta ao último salvamento desta aventura (F9)
    private void PedeCarregar()
    {
        var espaco = _aventuras.Examinar(_espaco);
        if (!_saveDestaPartida || !espaco.Abre)
        {
            string motivo = MotivoDeNaoCarregar();
            _mensagens.AdicionaMensagem(motivo + "\n");
            Avisa(motivo, true);
        }
        else if (NaoSalvo)
            Confirma("Carregar jogo", $"{PainelAventuras.Descreve(espaco)}\n\nO que você fez desde o último salvamento será perdido.",
                ("Carregar", () => Transicao(CarregarJogo)), ("Cancelar", null));
        else
            Transicao(CarregarJogo);
    }

    // Uma aventura nova nunca carrega a que ainda ocupa o seu espaço
    private string MotivoDeNaoCarregar() => _saveDestaPartida ? PainelAventuras.Descreve(_aventuras.Examinar(_espaco)) : "Esta aventura ainda não foi salva.";

    private void PedeTitulo() => PedeDeixar("Voltar ao menu principal", "Salvar e voltar", "Voltar sem salvar", () => Transicao(MostraTitulo));

    private void PedeSair()
    {
        PedeDeixar("Sair do jogo", "Salvar e sair", "Sair sem salvar", SaiDoJogo);
        _confirmandoSaida = _menus.Count > 0 && _menus.Peek() == _confirma;
        _perguntouEm = Time.GetTicksMsec();
    }

    private void PedeDeixar(string titulo, string salvando, string semSalvar, Action deixa)
    {
        if (NaoSalvo)
            Confirma(titulo, "Há progresso não salvo nesta aventura.", (salvando, () => PedeSalvar(deixa)), (semSalvar, deixa), ("Cancelar", null));
        else
            deixa();
    }

    private void SaiDoJogo()
    {
        Preferencias.Salva();
        GetTree().Quit();
    }

    // Fechar a janela do sistema também pergunta; insistir fecha, mas não num
    // clique duplo: é preciso tempo para ler a pergunta
    public override void _Notification(int aviso)
    {
        // Noutra janela, a tecla que se solta não chega aqui
        if (aviso == NotificationApplicationFocusOut)
            Input.ActionRelease("bloquear");
        if (aviso != NotificationWMCloseRequest)
            return;
        if (_emTransicao)
        {
            // A cortina cobriria a pergunta: ela espera a tela voltar
            _pediuParaSair = true;
            _telaMorte.Apressa();
        }
        else if (!_confirmandoSaida)
            PedeSair();
        else if (Time.GetTicksMsec() > _perguntouEm + 1500)
            SaiDoJogo();
    }

    private void AlternaMusica()
    {
        Preferencias.AlternaMudo(Canal.Musica);
        Avisa(Preferencias.Mudo(Canal.Musica) ? "Música desligada"
            : Preferencias.Audivel(Canal.Geral) ? "Música ligada" : "Música ligada, mas o volume geral está calado");
        if (_menus.Count > 0 && _menus.Peek() == _opcoes)
            _opcoes.Atualizar(_partida); // grava ao fechar
        else
            Preferencias.Salva();
    }
}
