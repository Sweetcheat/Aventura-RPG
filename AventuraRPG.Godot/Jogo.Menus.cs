using System;
using System.Collections.Generic;
using System.IO;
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
    private Aviso _aviso;
    private ColorRect _cortina;
    private bool _emTransicao;
    private bool _confirmandoSaida;
    private ulong _perguntouEm; // quando a pergunta de saída apareceu (ms)

    // O estado no último salvamento (ou no início): diferente do atual, há
    // progresso não salvo
    private string _textoSalvo;
    // O arquivo de save é desta aventura? Se não, salvar pede confirmação
    private bool _saveDestaPartida;

    private bool EmPausa => _partida == null || _painelAberto != null || _menus.Count > 0 || _emTransicao;
    private bool NaoSalvo => _partida != null && Salvamento.ParaTexto(_partida) != _textoSalvo;

    private void AtualizaPausa() => GetTree().Paused = EmPausa;

    private void CriaMenus()
    {
        var fundo = new CanvasLayer { Layer = 3 };
        AddChild(fundo);
        _titulo = new TelaTitulo { Theme = Estilo.CriaTema(), Visible = false };
        fundo.AddChild(_titulo);
        _titulo.Continuar += () => CarregaDoTitulo();
        _titulo.Nova += PedeNovaAventura;
        _titulo.Carregar += PedeCarregar;
        _titulo.Opcoes += AbreOpcoes;
        _titulo.Sair += PedeSair;

        var camada = new CanvasLayer { Layer = 4 };
        AddChild(camada);
        var raiz = new Control { AnchorRight = 1f, AnchorBottom = 1f, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = _titulo.Theme };
        camada.AddChild(raiz);
        _pausa = new PainelPausa { Visible = false, Situacao = () => (Salvamento.Examinar(_caminhoSave, out _) != Salvamento.Situacao.Ausente, NaoSalvo) };
        _pausa.Continuar += FechaMenu;
        _pausa.Salvar += () => PedeSalvar();
        _pausa.Carregar += PedeCarregar;
        _pausa.Opcoes += AbreOpcoes;
        _pausa.Titulo += PedeTitulo;
        _pausa.Sair += PedeSair;
        raiz.AddChild(_pausa);
        _opcoes = new PainelOpcoes { Visible = false };
        raiz.AddChild(_opcoes);
        _confirma = new PainelConfirma { Visible = false };
        _confirma.Escolhido += acao =>
        {
            FechaMenu();
            acao?.Invoke();
        };
        raiz.AddChild(_confirma);

        _cortina = new ColorRect { Color = new Color("0b0709"), AnchorRight = 1f, AnchorBottom = 1f, Modulate = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };
        raiz.AddChild(_cortina);
        _aviso = new Aviso();
        raiz.AddChild(_aviso);
    }

    private void Avisa(string texto, bool falha = false) => _aviso.Mostra(texto, falha);

    // ---- Pilha de menus ----

    private void AbreMenu(PainelJanela menu)
    {
        MostraDeBaixo(false);
        _menus.Push(menu);
        _golpePedido = 0;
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
            : _painelAberto == _painelQuests ? "abrir_quests" : "interagir";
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
        tween.TweenCallback(Callable.From(() =>
        {
            _emTransicao = false;
            _cortina.MouseFilter = Control.MouseFilterEnum.Ignore;
            AtualizaPausa();
            if (_partida == null && _menus.Count == 0)
                _titulo.MostraMenu(true);
        }));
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
        var situacao = Salvamento.Examinar(_caminhoSave, out var estado);
        bool existe = situacao != Salvamento.Situacao.Ausente;
        _titulo.DefineSave(existe, estado != null, existe ? estado != null ? Descreve(estado) : Motivo(situacao) : "");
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
    protected void ComecaPartida(Partida partida, bool salva)
    {
        FechaTudo();
        RetiraArea();
        _spawnDestino = null;
        _recargaGolpe = _golpePedido = 0;
        _mensagens.Limpa();
        _titulo.Visible = false;
        _camadaInterface.Visible = _camadaVinheta.Visible = true;
        _partida = partida;
        _saveDestaPartida = salva;
        _textoSalvo = Salvamento.ParaTexto(partida);
        AtualizaInterface();
        AtualizaPausa();
    }

    protected void NovaAventura()
    {
        var partida = new Partida();
        var mensagens = partida.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        ComecaPartida(partida, false);
        foreach (var mensagem in mensagens)
            _mensagens.AdicionaMensagem(mensagem);
    }

    private void PedeNovaAventura()
    {
        var situacao = Salvamento.Examinar(_caminhoSave, out var estado);
        if (situacao == Salvamento.Situacao.Ausente)
            Transicao(NovaAventura);
        else
            Confirma("Nova aventura", $"Já existe uma aventura salva:\n{(estado != null ? Descreve(estado) : Motivo(situacao))}\n\nEla continua guardada até você salvar a nova.",
                ("Começar outra", () => Transicao(NovaAventura)), ("Voltar", null));
    }

    private void CarregaDoTitulo()
    {
        Transicao(() =>
        {
            var partida = new Partida();
            if (partida.Carregar(_caminhoSave))
                ComecaPartida(partida, true);
            else
            {
                Avisa(Motivo(Salvamento.Examinar(_caminhoSave, out _)), true);
                ReleSaveNoTitulo();
            }
        });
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
        var situacao = Salvamento.Examinar(_caminhoSave, out var estado);
        if (_saveDestaPartida || situacao == Salvamento.Situacao.Ausente)
            Salva();
        else
            Confirma("Substituir a aventura salva?", $"{(estado != null ? Descreve(estado) : Motivo(situacao))}\n\nSalvar agora apaga essa aventura e guarda a atual no lugar.",
                ("Substituir", Salva), ("Cancelar", null));
    }

    private void PedeCarregar()
    {
        var situacao = Salvamento.Examinar(_caminhoSave, out var estado);
        if (estado == null)
        {
            if (_partida == null)
                Confirma("Carregar jogo", Motivo(situacao) + "\n\nO arquivo não foi alterado.", ("Voltar", null));
            else
            {
                _mensagens.AdicionaMensagem(Motivo(situacao) + "\n");
                Avisa(Motivo(situacao), true);
            }
        }
        else if (_partida == null)
            Confirma("Carregar jogo", Descreve(estado), ("Carregar", CarregaDoTitulo), ("Voltar", null));
        else if (NaoSalvo)
            Confirma("Carregar jogo", $"{Descreve(estado)}\n\nO que você fez desde o último salvamento será perdido.",
                ("Carregar", () => Transicao(() => CarregarJogo())), ("Cancelar", null));
        else
            Transicao(() => CarregarJogo());
    }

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
        if (aviso != NotificationWMCloseRequest)
            return;
        if (!_confirmandoSaida)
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

    // ---- Textos sobre o save ----

    private string Descreve(Salvamento.EstadoJogo estado)
    {
        int nivel = new Jogador(0, estado.VidaMaxima, 0, estado.PontosExperiencia).Level;
        return $"{Mundo.LocalPorID(estado.LocalId).Nome}, nível {nivel}, {estado.Ouro} de ouro\nSalvo em {File.GetLastWriteTime(_caminhoSave):dd/MM/yyyy HH:mm}";
    }

    private static string Motivo(Salvamento.Situacao situacao) => situacao switch
    {
        Salvamento.Situacao.Ausente => "Nenhum save encontrado.",
        Salvamento.Situacao.SemAcesso => "O save existe, mas o sistema não deixa abri-lo.",
        Salvamento.Situacao.VersaoFutura => "O save é de uma versão mais nova do jogo.",
        _ => "O save está corrompido e não pode ser aberto.",
    };
}
