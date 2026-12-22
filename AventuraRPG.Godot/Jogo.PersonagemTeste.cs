using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 19-A: a criação do personagem, a identidade em cada tela e as
   camadas do Figurino. As regras do nome e do save estão em Motor.Tests. */
public partial class Jogo
{
    // Pela tela de criação, como o jogador faria
    private void CriaPersonagem(string nome, Aparencia aparencia = Aparencia.Masculina)
    {
        Confere(NoAlto(_criacao), "Nova aventura abre a criação do personagem");
        if (aparencia == Aparencia.Feminina)
            Tecla(Key.Right);
        Escreve(nome);
        Tecla(Key.Enter);
    }

    private void Escreve(string texto)
    {
        foreach (char c in texto)
            foreach (bool apertada in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Unicode = c, Keycode = c == ' ' ? Key.Space : Key.None, Pressed = apertada });
    }

    private async Task<int> TestaPersonagem()
    {
        _falhasMenus = 0;
        _prefixo = "F19-A";
        TestaFigurino();
        await TestaCriacao();
        await TestaIdentidadeNasTelas();
        await TestaIgualdade();
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    // ---- As camadas ----

    private static Image Folha(Figurino.Roupa roupa, string animacao) =>
        ((AtlasTexture)roupa.Corpo.GetFrameTexture(animacao, 0)).Atlas.GetImage();

    private void TestaFigurino()
    {
        // As folhas inteiras do protagonista de antes das camadas (v0.4.0-alpha)
        var aprovadas = new Dictionary<string, string>
        {
            ["idle_down"] = "1ef9154c4a2af72dfa2bb9ea22ee82cb480c1e1c392e29d2478b6081b131239f",
            ["idle_up"] = "7c1489c214e5ab2a3483d109eb10b3ad5379dfdab420207059ec894f68610693",
            ["idle_right"] = "ca2143bee8e1d0cd28f3effb4696a9898b660f00e110c49a762d112566bd3216",
        };
        var ele = Figurino.De(Aparencia.Masculina, 0);
        var ela = Figurino.De(Aparencia.Feminina, 0);
        Confere(aprovadas.All(a => Convert.ToHexString(SHA256.HashData(Folha(ele, a.Key).GetData())).Equals(a.Value, StringComparison.OrdinalIgnoreCase)),
            "o protagonista montado em camadas é, pixel por pixel, o que foi aprovado");

        bool Iguais(Func<SpriteFrames, string, object> medida) => ele.Corpo.GetAnimationNames().OrderBy(n => n).SequenceEqual(ela.Corpo.GetAnimationNames().OrderBy(n => n))
            && ele.Corpo.GetAnimationNames().All(n => medida(ele.Corpo, n).Equals(medida(ela.Corpo, n)));
        Confere(Iguais((f, n) => f.GetFrameCount(n)) && Iguais((f, n) => f.GetAnimationSpeed(n)) && Iguais((f, n) => f.GetAnimationLoopMode(n))
            && Iguais((f, n) => string.Join(' ', Enumerable.Range(0, f.GetFrameCount(n)).Select(i => $"{f.GetFrameDuration(n, i):0.00} {f.GetFrameTexture(n, i).GetSize()}"))),
            "os dois têm os mesmos gestos, com os mesmos quadros e durações");

        // Braços, mãos e botas dizem até onde vai um golpe: nenhum pixel pode mudar (as
        // botas, junto ao chão: o saiote passa à frente de um pé erguido)
        var bota = new Color("7a4c2b");
        var firmes = new HashSet<Color> { new("eab58c"), new("bd7c5c"), new("ece0c4"), new("b9a78a"), bota };
        bool gestos = true, muda = true;
        foreach (string vista in aprovadas.Keys)
        {
            var (a, b) = (Folha(ele, vista), Folha(ela, vista));
            int diferentes = 0;
            for (int y = 0; y < a.GetHeight(); y++)
                for (int x = 0; x < a.GetWidth(); x++)
                {
                    if (a.GetPixel(x, y) != b.GetPixel(x, y))
                        diferentes++;
                    // Abaixo da cabeça, que é de cada um (o cabelo passa por cima do tronco, não dos braços)
                    if (y >= 20 && firmes.Contains(a.GetPixel(x, y)) && (y >= 30 || a.GetPixel(x, y) != bota) && a.GetPixel(x, y) != b.GetPixel(x, y))
                        gestos = false;
                }
            muda &= diferentes > 14 * 60;
        }
        Confere(gestos, "braços, mãos e botas estão no mesmo lugar nos dois, em todos os quadros");
        Confere(muda, "e os dois se distinguem em todas as vistas");

        // Uma peça, desenhada uma vez por vista, chega aos 42 quadros dos dois
        var malha = new HashSet<Color> { new("77808f"), new("a9b2bf"), new("4a5060") };
        foreach (var (quem, limpa) in new[] { (Aparencia.Masculina, ele), (Aparencia.Feminina, ela) })
        {
            var cota = Figurino.De(quem, Mundo.ITEM_ID_COTA_REMENDADA);
            Confere(aprovadas.Keys.All(vista =>
            {
                var folha = Folha(cota, vista);
                return Enumerable.Range(0, 14).All(q => Enumerable.Range(0, 32 * 36).Count(i => malha.Contains(folha.GetPixel(q * 32 + i % 32, i / 32))) >= 20);
            }), $"a cota aparece nos 42 quadros ({quem})");
            Confere(cota != limpa && cota == Figurino.De(quem, Mundo.ITEM_ID_COTA_REMENDADA) && Figurino.De(quem, Mundo.ITEM_ID_GIBAO_DE_COURO) == limpa,
                $"cada combinação é montada uma vez, e armadura sem peça não muda nada ({quem})");
        }
        Confere(Enum.GetValues<Aparencia>().All(a => GD.Load<Texture2D>("res://assets/arte/retrato.png").GetWidth() >= 48 * (Figurino.Retrato(a, true) + 1)), "há retrato, bem e ferido, para cada aparência");
    }

    // ---- A criação ----

    private async Task TestaCriacao()
    {
        LimpaAventuras();
        Escolhe("Nova aventura");
        Confere(NoAlto(_criacao) && !_titulo.MenuVisivel && _partida == null && _criacao.Escolhida == Aparencia.Masculina, "a criação abre sobre o título, sem partida nenhuma");
        var campo = _criacao.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().First();
        CampoNome CampoDe(Node no) => (CampoNome)no.GetParent();
        Tecla(Key.Right);
        Confere(_criacao.Escolhida == Aparencia.Feminina, "a seta escolhe a protagonista");
        Tecla(Key.Left);
        Confere(_criacao.Escolhida == Aparencia.Masculina, "e volta ao protagonista");
        Tecla(Key.Right);
        Tecla(Key.Down);
        Confere(campo.HasFocus() && _criacao.Escolhida == Aparencia.Feminina, "para baixo está o nome, e a escolha continua");
        Tecla(Key.Enter);
        Confere(NoAlto(_criacao) && !_emTransicao && CampoDe(campo).Recado == "Escreva um nome.", "sem nome, não começa e diz por quê");
        bool musica = Preferencias.Mudo(Canal.Musica);
        Escreve("  Mí@☺");
        await Quadros(2); // o campo avisa da mudança no quadro seguinte
        Confere(campo.Text == "  Mí" && Preferencias.Mudo(Canal.Musica) == musica && _menus.Count == 1, $"as letras são do nome, e não atalhos; o que não serve não entra (\"{campo.Text}\")");
        Escreve(new string('a', 60));
        Confere(campo.Text.Length == Identidade.TamanhoMaximo, "o nome para no tamanho máximo");
        campo.Clear();
        Tecla(Key.Up);
        Confere(_criacao.Escolhida == Aparencia.Feminina && !campo.HasFocus() && _criacao.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.HasFocus()), "para cima volta a quem estava escolhido");
        Tecla(Key.Down);
        Tecla(Key.Down);
        Confere((GetViewport().GuiGetFocusOwner() as Button)?.Text == "Começar", "e abaixo do nome está Começar");
        Tecla(Key.Up);
        Tecla(Key.Up);
        Escreve("Mel");
        Confere(campo.HasFocus() && campo.Text == "Mel", "escrever sem ir ao campo já escreve nele");
        Tecla(Key.Escape);
        await Quadros(2);
        Confere(_menus.Count == 0 && _partida == null && _titulo.MenuVisivel && !_emTransicao && !_aventuras.Todas().Any(e => !e.Vazio), "Esc desiste com um toque só, e nada foi criado");
        Escolhe("Nova aventura");
        Confere(campo.Text == "" && _criacao.Escolhida == Aparencia.Masculina, "abrir de novo começa do zero");
        Escolhe("Voltar");
        Confere(_menus.Count == 0 && _titulo.MenuVisivel, "e Voltar também desiste");

        // Tab passa do cartão ao nome sem trocar a escolha
        Escolhe("Nova aventura");
        await Quadros(3);
        Tecla(Key.Tab);
        Confere(campo.HasFocus() && _criacao.Escolhida == Aparencia.Masculina, "Tab leva ao nome sem trocar o protagonista");
        Escreve("ab☺");
        campo.InsertTextAtCaret("😀");
        await Quadros(2);
        Confere(campo.Text == "ab" && campo.CaretColumn == 2, "um emoji não desloca o cursor");
        var comeca = _criacao.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.Text == "Começar");
        var meio = comeca.GetGlobalTransformWithCanvas() * (comeca.Size / 2);
        GetViewport().PushInput(new InputEventMouseMotion { Position = meio, GlobalPosition = meio, Relative = new Vector2(3, 0) }, true);
        Escreve(" c");
        Confere(campo.HasFocus() && campo.Text == "ab c" && !_emTransicao, "o mouse de passagem não tira o campo de quem escreve");
        campo.Clear();
        Tecla(Key.F5);
        Tecla(Key.F9);
        Confere(NoAlto(_criacao) && _partida == null && !_aventuras.Todas().Any(e => !e.Vazio), "F5 e F9 não fazem nada na criação");

        // Com o mouse: um clique em cada coisa
        void Clica(Control onde)
        {
            var p = onde.GetGlobalTransformWithCanvas() * (onde.Size / 2);
            foreach (bool apertado in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = apertado, Position = p, GlobalPosition = p, ButtonMask = apertado ? MouseButtonMask.Left : 0 }, true);
        }
        var cartoes = _criacao.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.Text == "").ToList();
        Clica(cartoes[1]);
        Confere(_criacao.Escolhida == Aparencia.Feminina, "um clique escolhe a protagonista");
        Clica(campo);
        Escreve("José Lú");
        Clica(_criacao.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.Text == "Começar"));
        Confere(_emTransicao, "e outro começa");
        Tecla(Key.Enter); // ansiedade: não cria duas
        await EsperaTransicao();
        Confere(_partida.Jogador.Nome == "José Lú" && _partida.Jogador.Aparencia == Aparencia.Feminina && _espaco == 1 && _areaAtiva is AreaCasa && !_aventuras.Todas().Any(e => !e.Vazio),
            "a aventura nasce com quem foi criado, e só ocupa o espaço ao salvar");
        Tecla(Key.F5);

        void SalvaNo(int n, string nome)
        {
            var p = new Partida(nome, (Aparencia)(n % 2));
            p.MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_CASA));
            p.Salvar(_aventuras.Caminho(n));
        }

        // Outra janela salva no espaço enquanto se cria
        PedeTitulo();
        await EsperaTransicao();
        Escolhe("Nova aventura");
        SalvaNo(2, "Da outra janela");
        CriaPersonagem("Eva");
        await EsperaTransicao();
        Tecla(Key.F5);
        Confere(_espaco == 2 && NoAlto(_confirma) && _aventuras.Examinar(2).Estado.Nome == "Da outra janela", "o que outra janela salvou durante a criação não é substituído sem perguntar");
        Tecla(Key.Escape);
        await Quadros(2);

        // Com tudo ocupado, desistir em qualquer ponto não muda nada
        for (int n = 2; n <= Aventuras.Total; n++)
            SalvaNo(n, $"Dono {n}");
        string Tudo() => string.Concat(Directory.GetFiles(_pastaDeTeste).OrderBy(f => f).Select(f => f + File.ReadAllText(f)));
        PedeTitulo();
        await EsperaTransicao();
        string antes = Tudo();
        Escolhe("Nova aventura");
        Confere(NoAlto(_salvas) && _salvas.Textos.Contains("José Lú") && _salvas.Textos.Contains("Dono 6"), "sem espaço, os cartões dizem de quem é cada aventura");
        Tecla(Key.Enter);
        Confere(NoAlto(_confirma) && _confirma.Textos.Contains("José Lú"), "a pergunta diz quem seria substituído");
        Escolhe("Substituir");
        Confere(NoAlto(_criacao), "e só então se cria outro");
        Escreve("Rita");
        Tecla(Key.Escape);
        await Quadros(2);
        Confere(NoAlto(_salvas) && _partida == null && Tudo() == antes, "desistir volta à lista, com os arquivos intactos");
        Tecla(Key.Enter);
        Escolhe("Substituir");
        CriaPersonagem("Rita", Aparencia.Feminina);
        await EsperaTransicao();
        Confere(_partida.Jogador.Nome == "Rita" && _aventuras.Examinar(1).Estado.Nome == "José Lú", "a antiga continua guardada até o primeiro salvamento");
        Tecla(Key.F5);
        Confere(_aventuras.Examinar(1).Estado.Nome == "Rita" && _aventuras.Examinar(2).Estado.Nome == "Dono 2" && File.Exists(_aventuras.Caminho(1) + ".excluida"), "e então dá o lugar, sozinha, com uma cópia");
    }

    // ---- Quem é, em cada tela ----

    private async Task TestaIdentidadeNasTelas()
    {
        LimpaAventuras();
        NovaAventura(1, "Bento", Aparencia.Masculina);
        SalvarJogo();
        NovaAventura(2, "Iara", Aparencia.Feminina);
        var corpo = _areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First();
        Confere(corpo.SpriteFrames == Figurino.De(Aparencia.Feminina, 0).Corpo, "a protagonista está na Casa");
        float X(Node no) => no.FindChildren("*", "TextureRect", true, false).OfType<TextureRect>().Select(t => t.Texture).OfType<AtlasTexture>().First(t => t.Atlas.ResourcePath.EndsWith("retrato.png")).Region.Position.X;
        Confere(X(_hud) == 96, "o retrato do HUD é o dela");
        _partida.Jogador.VidaAtual = 5;
        AtualizaInterface();
        Confere(X(_hud) == 144, "e muda com a vida baixa");
        AlternaPainel(_painelPersonagem);
        Confere(_painelPersonagem.Textos.Contains("Iara") && X(_painelPersonagem) == 144, "a ficha diz quem é");

        // Mudar o nome
        await Quadros(1);
        Confere((GetViewport().GuiGetFocusOwner() as Button)?.Text == "Mudar o nome", "sem pontos a gastar, o teclado alcança Mudar o nome");
        Tecla(Key.Enter);
        Confere(NoAlto(_nome) && !_painelPersonagem.Visible, "da ficha se muda o nome");
        Escreve("Caci"); // a letra C fecharia a ficha
        Tecla(Key.Escape);
        Confere(_menus.Count == 0 && _painelAberto == _painelPersonagem && _painelPersonagem.Visible && _partida.Jogador.Nome == "Iara", "Esc volta à ficha sem mudar nada");
        Escolhe("Mudar o nome");
        Tecla(Key.F5);
        Tecla(Key.F9);
        Confere(NoAlto(_nome) && _aventuras.Examinar(2).Vazio, "F5 e F9 não fazem nada enquanto se muda o nome");
        Escreve("Jaci"); // o nome atual vem selecionado
        Tecla(Key.Enter);
        Confere(_menus.Count == 0 && _partida.Jogador.Nome == "Jaci" && _painelPersonagem.Textos.Contains("Jaci") && NaoSalvo && EmPausa, "o nome novo vale na hora, e há o que salvar");
        FechaPainelAberto();
        Tecla(Key.F5);
        _partida.Renomear("Outra");
        Tecla(Key.F9);
        Escolhe("Carregar");
        await EsperaTransicao();
        Confere(_partida.Jogador.Nome == "Jaci" && _partida.Jogador.Aparencia == Aparencia.Feminina, "F5 guarda a identidade, e F9 a traz");
        Tecla(Key.Escape);
        Confere(_pausa.Textos.Contains("Jaci"), "a pausa diz de quem é a aventura");
        Tecla(Key.Escape);

        // A armadura no corpo, com a arma e o gesto em curso
        var jogador = _partida.Jogador;
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        _areaAtiva.Jogador.MostraAtaque(Vector2.Right, Mundo.ITEM_ID_PORRETE);
        corpo = _areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First();
        corpo.SetFrameAndProgress(1, 0.5f);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        corpo = _areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First();
        Confere(corpo.SpriteFrames == Figurino.De(jogador).Corpo && corpo.SpriteFrames != Figurino.De(Aparencia.Feminina, 0).Corpo && corpo.Animation == "ataque_right" && corpo.IsPlaying() && corpo.Frame == 1 && corpo.FrameProgress == 0.5f,
            "vestir a cota aparece na hora, sem interromper o golpe");
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(2);
        corpo = _areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First();
        Confere(corpo.SpriteFrames == Figurino.De(jogador).Corpo, "e acompanha a troca de área");
        Tecla(Key.F5);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        Confere(corpo.SpriteFrames == Figurino.De(Aparencia.Feminina, 0).Corpo, "despir também aparece");

        // A queda e a volta
        jogador.VidaAtual = 1;
        AtingeJogador(Vector2.Zero, () => _partida.AtaqueDoMonstro(_partida.MonstrosAtuais[0]));
        Confere(_telaMorte.Texto.StartsWith("Jaci caiu"), "a tela da morte diz quem caiu");
        await EsperaTransicao();
        Confere(_areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First().SpriteFrames == Figurino.De(Aparencia.Feminina, 0).Corpo, "e é ela quem acorda");

        // Alternar entre as duas
        _espaco = 2;
        Tecla(Key.F5);
        Abre(_aventuras.Examinar(1));
        await EsperaTransicao();
        Confere(_partida.Jogador.Nome == "Bento" && X(_hud) == 0 && _areaAtiva.Jogador.GetChildren().OfType<AnimatedSprite2D>().First().SpriteFrames == Figurino.De(Aparencia.Masculina, 0).Corpo,
            "abrir a outra aventura troca o protagonista, mesmo na mesma área");
        PedeTitulo();
        await EsperaTransicao();
        Confere(_titulo.Resumo.StartsWith("Aventura 1: Bento"), "o título diz com quem se continua");
    }

    // A mesma sequência de teclas, com um e com outro
    private async Task TestaIgualdade()
    {
        var medidas = new List<string>();
        foreach (var aparencia in Enum.GetValues<Aparencia>())
        {
            NovaAventura(1, "Alguém", aparencia);
            await Quadros(2);
            var jogador = _areaAtiva.Jogador;
            var medida = new List<string>();
            var forma = jogador.GetChildren().OfType<CollisionShape2D>().Single();
            medida.Add($"{((CircleShape2D)forma.Shape).Radius} {forma.Position} {jogador.CollisionLayer} {jogador.CollisionMask}");
            foreach (string acao in new[] { "mover_direita", "mover_baixo", "mover_esquerda", "mover_cima" })
            {
                Input.ActionPress(acao);
                await Quadros(25);
                medida.Add($"{acao} {jogador.Position} {jogador.Animacao}");
                jogador.PedeEsquiva();
                for (int i = 0; i < 30; i++)
                {
                    await Quadros(1);
                    medida.Add($"{jogador.Position} {jogador.Esquivando} {jogador.Intocavel} {jogador.PodeGolpear}");
                }
                Input.ActionRelease(acao);
                await Quadros(60);
            }
            foreach (int arma in Mundo.Itens.OfType<Arma>().Select(a => a.ID))
                foreach (var direcao in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
                {
                    jogador.MostraAtaque(direcao, arma);
                    var sprite = jogador.GetChildren().OfType<AnimatedSprite2D>().First();
                    var lamina = sprite.GetChildren().OfType<Sprite2D>().First();
                    medida.Add($"{arma} {sprite.Animation} {sprite.FlipH} {lamina.Position} {lamina.RegionRect} {lamina.Visible}");
                }
            medidas.Add(string.Join('\n', medida));
        }
        Confere(medidas[0] == medidas[1], "passos, esquiva, colisão e as cinco armas são idênticos nos dois");
    }
}
