using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 16-B: título, pausa, preferências, teclas e as perguntas em
   volta do save. Rodam antes (TestaTitulo) e depois (TestaMenus) dos demais, só
   em modo headless e com arquivos temporários (ver _Ready). */
public partial class Jogo
{
    private int _falhasMenus;
    private string _prefixo = "F16-B";

    private void Confere(bool ok, string nome)
    {
        GD.Print($"[AutoTeste] {(ok ? "OK   " : "FALHA")} {_prefixo}: {nome}");
        if (!ok)
            _falhasMenus++;
    }

    private async Task Quadros(int n)
    {
        for (int i = 0; i < n; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    // Uma tecla pelo caminho completo: _Input, interface e _UnhandledInput
    private void Tecla(Key tecla)
    {
        foreach (bool apertada in new[] { true, false })
            GetViewport().PushInput(new InputEventKey { Keycode = tecla, PhysicalKeycode = tecla, Pressed = apertada });
    }

    private async Task EsperaTransicao()
    {
        for (int i = 0; i < 600 && _emTransicao; i++)
            await Quadros(1);
    }

    private void Escolhe(string texto)
    {
        Button Acha(Node no) => no is Button { Disabled: false } botao && botao.Text == texto && botao.IsVisibleInTree() ? botao
            : no.GetChildren().Select(Acha).FirstOrDefault(b => b != null);
        var botao = Acha(this);
        Confere(botao != null, $"há o botão \"{texto}\"");
        botao?.GrabFocus();
        botao?.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private bool NoAlto(PainelJanela menu) => _menus.Count > 0 && _menus.Peek() == menu && menu.IsVisibleInTree() && GetTree().Paused;

    private async Task<int> TestaTitulo()
    {
        _falhasMenus = 0;
        await Quadros(2);
        Confere(_partida == null && _titulo.MenuVisivel && !_camadaInterface.Visible && _areaAtiva == null, "o jogo abre na tela de título, sem partida nem HUD");
        Confere(EfeitoVisual.Folhas.All(f => f.Value.Camadas.Keys.All(c => Recursos.Tem($"{f.Value.Pasta}{f.Key}_{c}.png"))), "F22-B.0: as folhas dos efeitos já estão carregadas, antes da primeira luta");
        Confere(!_titulo.PodeContinuar && !_titulo.PodeCarregar && _titulo.Resumo == "", "sem save, não há o que continuar nem carregar");
        Confere((GetViewport().GuiGetFocusOwner() as Button)?.Text == "Nova aventura", "sem save, o foco começa em Nova aventura");
        foreach (var tecla in new[] { Key.I, Key.C, Key.Q, Key.E, Key.R, Key.F, Key.F5, Key.F9, Key.Escape })
            Tecla(tecla);
        await Quadros(2);
        Confere(_partida == null && _menus.Count == 0 && _painelAberto == null && !File.Exists(_caminhoSave), "as teclas do jogo não fazem nada no título");
        for (int i = 0; i < 400 && _musica.Volume("titulo") < 0.3f; i++)
        {
            await Task.Delay(25); // a síntese corre em outra thread, em tempo real
            await Quadros(1);
        }
        Confere(_musica.Volume("titulo") >= 0.3f && _ambiencia.Volume("vento") > 0.2f, "o título tem música e som ambiente próprios");

        Directory.CreateDirectory(Path.GetDirectoryName(_caminhoSave));
        File.WriteAllText(_caminhoSave, "{ quebrado");
        ReleSaveNoTitulo();
        Confere(!_titulo.PodeContinuar && _titulo.PodeCarregar && _titulo.Resumo.Contains("corrompido"), "save corrompido: não continua, e o título diz por quê");
        Escolhe("Aventuras salvas");
        Tecla(Key.Enter);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("corrompido") && !_titulo.MenuVisivel, "carregar um save corrompido explica o problema");
        Tecla(Key.Escape);
        Confere(NoAlto(_salvas), "Esc volta às aventuras");
        Tecla(Key.Escape);
        Confere(_menus.Count == 0 && _titulo.MenuVisivel && File.ReadAllText(_caminhoSave) == "{ quebrado", "Esc volta ao título, e o arquivo não muda");

        // Uma aventura salva: continuar e carregar
        var salva = new Partida();
        salva.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        salva.Jogador.Ouro = 77;
        salva.Salvar(_caminhoSave);
        ReleSaveNoTitulo();
        Confere(_titulo.PodeContinuar && _titulo.Resumo.Contains("Praça") && _titulo.Resumo.Contains("77"), "com save, o título diz de que aventura é");
        Escolhe("Continuar");
        await Quadros(2);
        Confere(_emTransicao && GetTree().Paused, "a transição mantém o jogo parado");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 77 && _areaAtiva is AreaPraca && !_titulo.Visible && _camadaInterface.Visible && !GetTree().Paused && !NaoSalvo,
            "Continuar restaura a aventura e o jogo corre");

        // De volta ao título sem progresso novo: nada a perguntar
        _pausa.Reinicia();
        Tecla(Key.Escape);
        Escolhe("Voltar ao menu principal");
        await EsperaTransicao();
        Confere(_partida == null && _titulo.MenuVisivel && _areaAtiva == null && !_camadaInterface.Visible, "tudo salvo: volta ao título sem perguntar");

        // Nova aventura com outra salva: vai para um espaço vazio, e a salva não muda
        byte[] arquivo = File.ReadAllBytes(_caminhoSave);
        string primeira = _caminhoSave;
        bool Intacto() => File.ReadAllBytes(primeira).SequenceEqual(arquivo);
        Escolhe("Nova aventura");
        CriaPersonagem("Teste");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 0 && _areaAtiva is AreaCasa && _espaco == 2 && Intacto(), "a nova aventura começa do zero, noutro espaço, e a salva continua guardada");
        Tecla(Key.F5);
        Confere(Intacto() && !NaoSalvo && _aviso.Texto == "Jogo salvo na aventura 2.", "F5 salva no espaço dela, sem tocar na outra");

        // O arquivo do espaço mudou por fora (outra janela do jogo)
        File.Copy(primeira, _caminhoSave, true);
        Tecla(Key.F5);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("77 de ouro"), "F5 por cima do que outro gravou ali pede confirmação");
        Escolhe("Cancelar");
        Confere(!GetTree().Paused && File.ReadAllBytes(_caminhoSave).SequenceEqual(arquivo), "cancelar não salva, e o jogo segue");
        Tecla(Key.F5);
        Escolhe("Substituir");
        Confere(!File.ReadAllBytes(_caminhoSave).SequenceEqual(arquivo) && !NaoSalvo && File.ReadAllBytes(_caminhoSave + ".excluida").SequenceEqual(arquivo), "confirmar substitui, e guarda o que estava ali");
        _partida.Jogador.Ouro = 5;
        Tecla(Key.F5);
        Confere(_menus.Count == 0 && !NaoSalvo && Intacto(), "depois disso, F5 salva direto");

        // Os demais testes partem de uma aventura nova, sem save
        Directory.Delete(_pastaDeTeste, true);
        NovaAventura();
        return _falhasMenus;
    }

    private async Task<int> TestaMenus()
    {
        _falhasMenus = 0;
        await TestaPausa();
        await TestaPreferencias();
        await TestaTeclas();
        await TestaSaveNosMenus();
        return _falhasMenus;
    }

    private async Task TestaPausa()
    {
        File.Delete(_caminhoSave);
        NovaAventura();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(3);
        var jogador = _partida.Jogador;
        var rato = _areaAtiva.Inimigos[0];
        // O Rato não pode morrer neste teste, que acompanha o aviso dele. Com a vida
        // normal (20), o golpe abaixo o matava em cerca de 2% das vezes: um crítico
        // que sorteasse 10 de dano. O teste então lia um inimigo já liberado
        rato.Monstro.VidaAtual = 1000;
        bool Avisando() => rato.GetChildren().OfType<Label>().Any(l => l.Text == "!" && l.Visible);
        for (int i = 0; i < 300 && !Avisando(); i++)
        {
            _areaAtiva.Jogador.Position = rato.Position + new Vector2(-35f, 0f);
            await Quadros(1);
        }
        AtacarInimigo();
        Confere(rato.Monstro.VidaAtual < 1000, "o golpe acerta o Rato durante o aviso");
        _recargaGolpe = 0.5;
        await Quadros(3);

        // No meio do aviso
        Tecla(Key.Escape);
        Confere(NoAlto(_pausa), "Esc pausa durante o combate");
        double recarga = _recargaGolpe;
        int vida = jogador.VidaAtual, vidaRato = rato.Monstro.VidaAtual;
        var posicoes = (rato.Position, _areaAtiva.Jogador.Position);
        Input.ActionPress("mover_direita");
        Input.ActionPress("atacar");
        foreach (var tecla in new[] { Key.R, Key.F, Key.I, Key.C, Key.Q, Key.E, Key.F5, Key.F9 })
            Tecla(tecla);
        await Quadros(300);
        Input.ActionRelease("mover_direita");
        Input.ActionRelease("atacar");
        Confere(NoAlto(_pausa) && _painelAberto == null && !File.Exists(_caminhoSave), "com o menu aberto, as teclas do jogo não valem");
        Confere(jogador.VidaAtual == vida && rato.Monstro.VidaAtual == vidaRato && Avisando() && _recargaGolpe == recarga
            && posicoes == (rato.Position, _areaAtiva.Jogador.Position), "5 s de pausa: ninguém se move, golpeia nem recupera, e o aviso continua de onde estava");
        Tecla(Key.Escape);
        Confere(!GetTree().Paused && _menus.Count == 0, "Esc retoma");
        await Quadros(2);
        Confere(jogador.VidaAtual == vida && Avisando(), "ao retomar, o golpe não cai de imediato");
        await Quadros(40);
        Confere(jogador.VidaAtual < vida, "e o ataque termina no tempo certo para quem fica");

        // Pausa e painéis
        Tecla(Key.I);
        Confere(_painelAberto == _painelInventario && GetTree().Paused, "I abre o inventário");
        Tecla(Key.Escape);
        Confere(_painelAberto == null && _menus.Count == 0 && !GetTree().Paused, "Esc fecha o painel sem abrir a pausa");
        Tecla(Key.C);
        Confirma("Teste", "Sobre um painel", ("Sim", null), ("Não", null));
        Confere(NoAlto(_confirma) && !_painelPersonagem.Visible, "uma pergunta cobre o painel");
        Tecla(Key.Escape);
        Confere(_painelAberto == _painelPersonagem && _painelPersonagem.Visible && GetTree().Paused, "fechar a pergunta volta ao painel, ainda em pausa");
        Tecla(Key.C);
        Confere(!GetTree().Paused, "fechar o último painel retoma o jogo");

        // Submenus
        Tecla(Key.Escape);
        Escolhe("Opções");
        Confere(NoAlto(_opcoes) && !_pausa.Visible, "Opções cobre a pausa");
        Tecla(Key.Escape);
        Confere(NoAlto(_pausa) && (GetViewport().GuiGetFocusOwner() as Button)?.Text == "Opções", "Esc volta à pausa, com o foco onde estava");
        Escolhe("Continuar");
        Confere(!GetTree().Paused, "Continuar retoma");
    }

    private async Task TestaPreferencias()
    {
        float Db(Canal canal) => AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(Preferencias.Barramentos[(int)canal]));
        bool Calado(Canal canal) => AudioServer.IsBusMute(AudioServer.GetBusIndex(Preferencias.Barramentos[(int)canal]));

        Confere(Preferencias.Barramentos.All(b => AudioServer.GetBusIndex(b) >= 0), "os quatro canais de áudio existem");
        Som.Toca(this, "moeda");
        Confere(GetChildren().OfType<AudioStreamPlayer>().Last().Bus == "Efeitos"
            && _musica.GetChildren().OfType<AudioStreamPlayer>().All(t => t.Bus == "Musica")
            && _ambiencia.GetChildren().OfType<AudioStreamPlayer>().All(t => t.Bus == "Ambiente"), "cada som sai pelo seu canal");

        Preferencias.DefineVolume(Canal.Efeitos, 0.5f);
        Confere(Mathf.Abs(Db(Canal.Efeitos) + 12.04f) < 0.1f && Mathf.Abs(Db(Canal.Musica)) < 0.01f, "o volume vale na hora, só no canal mexido");
        Preferencias.AlternaMudo(Canal.Ambiente);
        Confere(Calado(Canal.Ambiente) && !Calado(Canal.Geral), "calar um canal não cala os outros");

        // M, o menu e o canal dizem a mesma coisa
        Tecla(Key.M);
        Confere(Preferencias.Mudo(Canal.Musica) && Calado(Canal.Musica) && _aviso.Texto == "Música desligada", "M cala a música e avisa");
        AbreOpcoes();
        Confere(_opcoes.Textos.Contains("Calado"), "o menu mostra o que M fez");
        Tecla(Key.M);
        Confere(!Preferencias.Mudo(Canal.Musica), "M funciona dentro das opções");
        Preferencias.DefineVolume(Canal.Musica, 0f);
        Tecla(Key.M);
        Confere(Preferencias.Audivel(Canal.Musica) && Preferencias.Volume(Canal.Musica) == 0.5f, "com o volume em zero, M devolve a música");
        // Só com as setas: da aba ao modo de exibição, e linha a linha até Voltar
        _opcoes.MostraAba(2);
        string Foco() => GetViewport().GuiGetFocusOwner() is Button b ? b.Text : GetViewport().GuiGetFocusOwner()?.GetType().Name;
        var passos = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 5; i++)
        {
            Tecla(Key.Down);
            passos.Add(Foco());
        }
        Confere(string.Join(" ", passos) == "Janela HSlider Normais Dinâmico Voltar", $"as setas passam por todas as opções de tela ({string.Join(" ", passos)})");
        Preferencias.Tremor = 0.25f;
        Preferencias.MenosClaroes = true;
        Tecla(Key.Escape);
        Confere(File.Exists(Preferencias.Caminho), "fechar as opções grava o arquivo");

        void Muda()
        {
            Preferencias.DefineVolume(Canal.Efeitos, 1f);
            Preferencias.DefineVolume(Canal.Ambiente, 1f);
            Preferencias.Tremor = 1f;
            Preferencias.MenosClaroes = false;
        }
        Muda();
        Preferencias.Carrega();
        Confere(Preferencias.Volume(Canal.Efeitos) == 0.5f && Preferencias.Mudo(Canal.Ambiente) && Preferencias.Tremor == 0.25f && Preferencias.MenosClaroes
            && Mathf.Abs(Db(Canal.Efeitos) + 12.04f) < 0.1f, "as preferências voltam na próxima sessão");

        // Arquivos ruins: valem os padrões, valor a valor
        File.WriteAllText(Preferencias.Caminho, "[audio]\nEfeitos=\"alto\"\nMusica=7.5\nAmbiente=0.4\n[controles]\natacar=12\ninteragir=\"tecla:4194305,xis:3\"\nusar_pocao=\"tecla:75,mouse:4\"\ntrocar_arma=\"tecla:75\"\n");
        Preferencias.Carrega();
        Confere(Preferencias.Volume(Canal.Efeitos) == 1f && Preferencias.Volume(Canal.Musica) == 1f && Preferencias.Volume(Canal.Ambiente) == 0.4f, "valor inválido vira o padrão; o válido fica");
        Confere(Controles.Texto("atacar") == "Mouse esq." && Controles.Texto("interagir") == "E" && Controles.Texto("usar_pocao") == "K" && Controles.Texto("trocar_arma") == "F",
            "tecla inválida, reservada ou repetida no arquivo volta ao padrão");
        File.WriteAllText(Preferencias.Caminho, $"[controles]\nusar_pocao=\"tecla:{(long)Key.X},\"\nabrir_mapa=\"tecla:{(long)Key.T},\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("usar_pocao") == "X" && Controles.Texto("abrir_mapa") == "T" && Controles.Texto("usar_consumivel_2") == "G", "teclas de antes da segunda vaga ficam como estavam, e ela acha uma livre");
        File.WriteAllText(Preferencias.Caminho, "\u0000\u0001 [[[ lixo");
        Preferencias.Carrega();
        Confere(Preferencias.Volume(Canal.Geral) == 1f && Controles.Texto("usar_pocao") == "R", "arquivo ilegível: valem os padrões");
        await Quadros(1);
    }

    private async Task TestaTeclas()
    {
        AbreOpcoes();
        _opcoes.MostraAba(1);
        Button Vaga(string acao, int coluna)
        {
            // rótulo da ação, e as vagas logo depois dele
            Label Acha(Node no) => no is Label rotulo && rotulo.Text == Controles.NomeDa(acao) ? rotulo : no.GetChildren().Select(Acha).FirstOrDefault(r => r != null);
            var nome = Acha(_opcoes);
            return (Button)nome.GetParent().GetChild(nome.GetIndex() + 1 + coluna);
        }
        void Pede(string acao, int coluna) => Vaga(acao, coluna).EmitSignal(BaseButton.SignalName.Pressed);

        Confere(Controles.Acoes.All(a => InputMap.HasAction(a.Id)) && Vaga("atacar", 0).Text == "Mouse esq." && Vaga("mover_cima", 1).Text == "Seta cima", "o menu mostra as teclas atuais");
        Pede("atacar", 0);
        Confere(_opcoes.Capturando, "escolher uma vaga espera a tecla");
        Tecla(Key.Escape);
        Confere(!_opcoes.Capturando && NoAlto(_opcoes) && Controles.Texto("atacar") == "Mouse esq.", "Esc cancela a troca e fica nas opções");

        Pede("atacar", 0);
        Tecla(Key.J);
        Confere(Controles.Texto("atacar") == "J" && ConteemTecla("atacar", Key.J) && Controles.Texto("esquivar") == "Espaço", "a tecla nova vale no lugar da antiga");
        Pede("atacar", 1);
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(5, 5) });
        GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = new Vector2(5, 5) });
        Confere(Vaga("atacar", 1).Text == "Mouse esq.", "um botão do mouse serve de alternativa");
        Pede("usar_pocao", 0);
        Tecla(Key.M);
        Confere(!Preferencias.Mudo(Canal.Musica) && _opcoes.TextoEstado.Contains("Música") && Controles.Texto("usar_pocao") == "R", "durante a captura, M não liga a música: aponta o conflito");
        Tecla(Key.Escape);
        Confere(NoAlto(_opcoes) && Controles.Texto("usar_pocao") == "R" && Controles.Texto("alternar_musica") == "M", "Esc desiste do conflito, e nada muda");
        Pede("usar_pocao", 0);
        Tecla(Key.F);
        Escolhe("Trocar entre si");
        Confere(Controles.Texto("usar_pocao") == "F" && Controles.Texto("trocar_arma") == "R", "confirmada, a troca é entre as duas ações");
        Pede("usar_pocao", 1);
        Tecla(Key.I);
        Escolhe("Trocar entre si");
        Confere(Controles.Texto("abrir_inventario") == "I" && Controles.Vaga("usar_pocao", 1).Vazia, "nenhuma ação perde a única tecla");
        Confere(!Controles.Limpa("abrir_quests", 0) && Controles.Limpa("mover_cima", 1) && !ConteemTecla("mover_cima", Key.Up), "esvaziar só a vaga que sobra");
        Pede("abrir_inventario", 0);
        Tecla(Key.Tab);
        Tecla(Key.Escape);
        Confere(_menus.Count == 0 && !GetTree().Paused, "Esc fecha as opções");

        // As dicas acompanham, e a tecla antiga não faz mais nada
        await Quadros(2);
        Confere(_atalhos.Text.Contains("J atacar") && _atalhos.Text.Contains("Tab inventário") && _cinta.TextoTeclas == "R F", "os atalhos na tela mostram as teclas novas");
        Tecla(Key.I);
        Confere(_painelAberto == null, "a tecla antiga não abre mais o inventário");
        Tecla(Key.Tab);
        Confere(_painelAberto == _painelInventario && _painelInventario.Textos.Contains("Tab fechar"), "a nova abre, e o rodapé a mostra");
        Tecla(Key.Tab);
        Confere(_painelAberto == null, "e fecha, mesmo sendo uma tecla de navegação");
        // Botão do mouse como tecla de painel: abre, e lá dentro volta a clicar
        var direito = new Controles.Entrada(true, (long)MouseButton.Right);
        Controles.Define("abrir_quests", 1, direito);
        void Clica() => GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = new Vector2(640, 360) });
        Clica();
        Confere(_painelAberto == _painelQuests, "um botão do mouse abre o diário");
        Clica();
        Confere(_painelAberto == _painelQuests, "e, com ele aberto, clicar não o fecha");
        Tecla(Key.Q);
        Controles.Limpa("abrir_quests", 1);
        Controles.Define("interagir", 0, new Controles.Entrada(false, (long)Key.G));
        _areaAtiva.Jogador.Position = _areaAtiva.Saidas[0].Position;
        await Quadros(5);
        Confere(_dica.Visible && _dica.Texto.StartsWith("G "), "a dica de interação mostra a tecla nova");

        Preferencias.ControlesMudaram();
        Preferencias.Salva();
        Controles.RestauraPadrao();
        Confere(Controles.Texto("interagir") == "E" && Controles.Texto("atacar") == "Mouse esq." && ConteemTecla("mover_cima", Key.Up), "restaurar devolve o padrão");
        Preferencias.Carrega();
        Confere(Controles.Texto("interagir") == "G" && Controles.Texto("atacar") == "J" && Controles.Vaga("atacar", 1).Mouse && Controles.Vaga("mover_cima", 1).Vazia, "as teclas voltam na próxima sessão");
        AbreOpcoes();
        _opcoes.MostraAba(1);
        Escolhe("Restaurar padrão");
        Confere(Controles.Texto("interagir") == "G", "restaurar pede um segundo toque");
        Escolhe("Restaurar mesmo?");
        Confere(Controles.Texto("interagir") == "E" && Vaga("atacar", 0).Text == "Mouse esq.", "e então restaura");
        Tecla(Key.Escape);
    }

    private async Task TestaSaveNosMenus()
    {
        File.Delete(_caminhoSave);
        Tecla(Key.Escape);
        Confere(_pausa.Textos.Contains("Aventura 1: há progresso não salvo"), "a pausa diz que há o que salvar");
        Escolhe("Salvar jogo");
        Confere(NoAlto(_pausa) && File.Exists(_caminhoSave) && _aviso.Texto.StartsWith("Jogo salvo") && _pausa.Textos.Contains("tudo salvo"), "salvar pela pausa avisa e continua em pausa");
        _partida.Jogador.Ouro = 123;
        Escolhe("Carregar jogo");
        Confere(NoAlto(_salvas) && _salvas.Textos.Contains("em jogo"), "carregar pela pausa mostra as aventuras e qual está em jogo");
        Tecla(Key.Enter);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("será perdido"), "carregar com progresso não salvo pede confirmação");
        Escolhe("Cancelar");
        Tecla(Key.Escape);
        Confere(NoAlto(_pausa) && _partida.Jogador.Ouro == 123, "cancelar volta à pausa");
        Escolhe("Carregar jogo");
        Tecla(Key.Enter);
        Escolhe("Carregar");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 0 && !GetTree().Paused && _menus.Count == 0, "carregar pela pausa restaura e retoma o jogo");
        _partida.Jogador.Ouro = 9;
        Tecla(Key.F9);
        Confere(NoAlto(_confirma), "F9 com progresso não salvo pede confirmação");
        Escolhe("Carregar");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 0, "e carrega");
        Tecla(Key.F9);
        Confere(_emTransicao && _menus.Count == 0, "F9 sem nada a perder carrega direto");
        await EsperaTransicao();

        // Falha ao gravar: avisa, e nada se perde
        var aventuras = _aventuras;
        _partida.Jogador.Ouro = 10;
        _aventuras = new Aventuras(Path.Combine(_caminhoSave, "nao_e_uma_pasta"));
        Tecla(Key.F5);
        Confere(NaoSalvo && _aviso.Texto.Contains("Falha"), "falha ao salvar é avisada");
        PedeTitulo();
        Escolhe("Salvar e voltar");
        await Quadros(5);
        Confere(_partida != null && !_emTransicao && NaoSalvo, "sem conseguir salvar, não sai da partida");
        _aventuras = aventuras;

        // Fechar a janela com progresso não salvo pergunta antes
        _Notification((int)NotificationWMCloseRequest);
        Confere(NoAlto(_confirma) && _confirmandoSaida && _confirma.Textos.Contains("Salvar e sair"), "fechar a janela com progresso não salvo pergunta antes");
        _Notification((int)NotificationWMCloseRequest);
        Confere(NoAlto(_confirma) && _confirmandoSaida, "um segundo pedido em seguida não descarta o progresso");
        Tecla(Key.Escape);
        Confere(!_confirmandoSaida && !GetTree().Paused, "Esc desiste de sair");

        // Ao título e a outra aventura, sem restos da anterior
        _partida.Jogador.PontosExperiencia = 60;
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
        _areaAtiva.Jogador.Position = new Vector2(200, 200);
        Tecla(Key.Escape);
        Escolhe("Voltar ao menu principal");
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("não salvo"), "voltar ao título com progresso não salvo pede confirmação");
        Escolhe("Voltar sem salvar");
        await EsperaTransicao();
        Confere(_partida == null && _titulo.MenuVisivel && _areaAtiva == null, "volta ao título");
        Escolhe("Nova aventura");
        CriaPersonagem("Teste");
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 0 && _partida.Jogador.Level == 1 && _areaAtiva is AreaCasa && _areaAtiva.Jogador.Position != new Vector2(200, 200)
            && !_mensagens.Texto.Contains("Praça") && _hud.TextoVida == "50/50", "outra aventura começa limpa, mesmo na mesma área");
        await Quadros(70);
        Confere(GetChildren().OfType<AreaLocal>().Count() == 1, "a área anterior foi liberada");

        // Save da alpha pelo menu
        _espaco = 1;
        File.WriteAllText(_caminhoSave, "{\"LocalId\":2,\"VidaAtual\":10,\"VidaMaxima\":10,\"Ouro\":31,\"PontosExperiencia\":100,\"ArmaId\":1,\"Inventario\":[{\"ItemId\":1,\"Quantidade\":1}],\"Quests\":[],\"Monstros\":[]}");
        CallDeferred(nameof(AtualizaInterface)); // como na morte do jogador
        MostraTitulo();
        await Quadros(2);
        Confere(_partida == null && _areaAtiva == null, "uma atualização atrasada não ressuscita a partida no título");
        Confere(_titulo.PodeContinuar && _titulo.Resumo.Contains("nível 2"), "o título reconhece um save da alpha");
        Escolhe("Aventuras salvas");
        Tecla(Key.Enter);
        await EsperaTransicao();
        Confere(_partida.Jogador.Ouro == 31 && _partida.Jogador.PontosDisponiveis == 3 && !NaoSalvo, "e o carrega, convertido");
        Tecla(Key.F5);
        Confere(File.Exists(_caminhoSave + ".v1") && _menus.Count == 0, "salvar por cima guarda o original da alpha");
        File.Delete(_caminhoSave + ".v1");
    }
}
