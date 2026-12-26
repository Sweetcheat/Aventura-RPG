using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 19-B: o que cada armadura mostra, o retrato, o inventário pelo
   teclado e pelo mouse, e a troca de conjuntos. As regras estão em Motor.Tests. */
public partial class Jogo
{
    private async Task<int> TestaEquipamento()
    {
        _falhasMenus = 0;
        _prefixo = "F19-B";
        TestaRepresentacao();
        await TestaRetrato();
        await TestaInventario();
        await TestaFichaFixa();
        await TestaTroca();
        LimpaAventuras();
        NovaAventura();
        return _falhasMenus;
    }

    private Boneco CorpoNoMundo => _areaAtiva.Jogador.GetChildren().OfType<Boneco>().Single();
    private static bool ArmaAVista(Boneco boneco) => boneco.GetChildren().OfType<Sprite2D>().First().Visible;
    private static string Impressao(Texture2D textura) => Convert.ToHexString(SHA256.HashData(textura.GetImage().GetData()));
    private static TextureRect RetratoDe(Node no) => no.FindChildren("*", "TextureRect", true, false).OfType<TextureRect>().First(t => t.Texture?.GetSize() == new Vector2(48, 48));

    private void Tem(params int[] itens)
    {
        foreach (int id in itens)
            _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(id));
        AtualizaInterface();
    }

    // Arma se empunha, armadura se veste ou se tira
    private void UsaItem(Item item) => Equipa(() => item is Arma arma ? _partida.SelecionarArma(arma) : _partida.Vestir((Armadura)item));

    private InventarioItem Peca(int id) => _partida.Jogador.Inventario.First(ii => ii.Detalhes.ID == id);

    // ---- A diretriz: todo equipamento visível aparece ----

    private void TestaRepresentacao()
    {
        // Uma peça sem desenho é uma exceção a declarar aqui e em GAME_DESIGN.md: anéis e
        // amuletos não chegam a um pixel no corpo
        var joias = Mundo.Itens.OfType<Armadura>().Where(a => a.Slot is Slot.Anel or Slot.Amuleto).ToList();
        var escudos = Mundo.Itens.OfType<Escudo>().ToList();
        var armaduras = Mundo.Itens.OfType<Armadura>().Except(joias).Except(escudos).ToList();
        Confere(escudos.Count > 0 && escudos.All(e => Boneco.DesenhaEscudo(e.ID) && !Figurino.Desenha(e.ID)), "todo escudo tem as suas vistas, no braço");
        Confere(armaduras.All(a => Figurino.Desenha(a.ID)), "toda armadura tem peça de figurino");
        Confere(joias.Count == 13 && joias.All(j => !Figurino.Desenha(j.ID)), "só as joias não se veem no corpo");
        Confere(Mundo.Itens.OfType<Arma>().All(a => Boneco.Desenha(a.ID)), "toda arma tem folha de golpe");
        Confere(Figurino.De(Aparencia.Masculina, 0, 999, Mundo.ITEM_ID_PORRETE) == Figurino.De(Aparencia.Masculina), "o que não tem peça não muda o corpo");

        foreach (var quem in Enum.GetValues<Aparencia>())
        {
            var nu = Figurino.De(quem);
            var vistos = new HashSet<string>();
            bool todos = true, gestos = true;
            foreach (var armadura in armaduras)
            {
                var roupa = Figurino.De(quem, armadura.ID);
                foreach (string vista in new[] { "idle_down", "idle_up", "idle_right" })
                {
                    var (a, b) = (Folha(nu, vista), Folha(roupa, vista));
                    // Em cada um dos 14 quadros, e não só parado
                    todos &= Enumerable.Range(0, 14).All(q => Enumerable.Range(0, 32 * 36).Count(i => a.GetPixel(q * 32 + i % 32, i / 32) != b.GetPixel(q * 32 + i % 32, i / 32)) >= 20);
                    vistos.Add(vista + Convert.ToHexString(SHA256.HashData(b.GetData())));
                    // A mão da arma diz até onde vai o golpe: nada a cobre
                    for (int q = 0; vista != "idle_up" && q < 3; q++)
                        for (int i = 0; i < 81; i++)
                        {
                            var onde = (Vector2I)Boneco.Mao(vista[5..], q) + new Vector2I(i % 9 - 4, i / 9 - 4);
                            var cor = onde.X is >= 0 and < 32 ? a.GetPixel((10 + q) * 32 + onde.X, onde.Y) : default;
                            gestos &= cor != new Color("eab58c") || b.GetPixel((10 + q) * 32 + onde.X, onde.Y) == cor;
                        }
                }
                gestos &= roupa.Corpo.GetAnimationNames().All(n => roupa.Corpo.GetFrameCount(n) == nu.Corpo.GetFrameCount(n) && roupa.Corpo.GetAnimationSpeed(n) == nu.Corpo.GetAnimationSpeed(n));
            }
            Confere(todos && vistos.Count == armaduras.Count * 3, $"cada armadura muda os 42 quadros, e nenhuma se confunde com outra ({quem})");
            Confere(armaduras.Select(a => Impressao(Figurino.De(quem, a.ID).Rolando)).Append(Impressao(nu.Rolando)).Distinct().Count() == armaduras.Count + 1, $"e todas aparecem na esquiva ({quem})");
            Confere(gestos, $"sem mudar os gestos nem cobrir a mão que golpeia ({quem})");
        }
    }

    // ---- O retrato ----

    private async Task TestaRetrato()
    {
        var nada = Array.Empty<int>();
        var armaduras = Mundo.Itens.OfType<Armadura>().Where(a => Figurino.Desenha(a.ID)).Select(a => a.ID).ToList();
        var todos = (from quem in Enum.GetValues<Aparencia>() from ferido in new[] { false, true } from itens in armaduras.Select(a => new[] { a }).Append(nada)
                     select Impressao(Figurino.Retrato(quem, itens, ferido))).ToList();
        Confere(todos.Distinct().Count() == 4 * (armaduras.Count + 1), "cada armadura muda o retrato dos dois, bem e com a vida baixa");
        Confere(Figurino.Retrato(Aparencia.Feminina, armaduras.Take(1)) == Figurino.Retrato(Aparencia.Feminina, armaduras.Take(1)), "montado uma vez só");
        bool rosto = true;
        foreach (int id in armaduras)
        {
            var (a, b) = (Figurino.Retrato(Aparencia.Feminina, nada).GetImage(), Figurino.Retrato(Aparencia.Feminina, new[] { id }).GetImage());
            for (int i = 0; i < 48 * 33; i++)
                rosto &= a.GetPixel(i % 48, i / 48) == b.GetPixel(i % 48, i / 48);
        }
        Confere(rosto, "e o rosto é sempre o dela");

        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        Tem(Mundo.ITEM_ID_COTA_REMENDADA);
        string classico = Impressao(RetratoDe(_hud).Texture);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        string dinamico = Impressao(RetratoDe(_hud).Texture);
        Confere(dinamico != classico, "vestir a cota aparece no retrato do HUD");
        AlternaPainel(_painelPersonagem);
        Confere(Impressao(RetratoDe(_painelPersonagem).Texture) == dinamico, "e no da ficha");
        FechaPainelAberto();
        SalvarJogo();

        // A opção vale na hora, para o jogo todo, e só no retrato
        var corpo = CorpoNoMundo.SpriteFrames;
        Tecla(Key.Escape);
        Escolhe("Opções");
        Escolhe("Tela");
        Escolhe("Dinâmico");
        Confere(Preferencias.RetratoClassico && _opcoes.Textos.Contains("Clássico"), "Opções: retrato clássico");
        Tecla(Key.Escape);
        Tecla(Key.Escape);
        Confere(!EmPausa && Impressao(RetratoDe(_hud).Texture) == classico && CorpoNoMundo.SpriteFrames == corpo, "o HUD mostra o clássico, e o corpo continua com a cota");
        _partida.Jogador.VidaAtual = 1;
        AtualizaInterface();
        Confere(Impressao(RetratoDe(_hud).Texture) == Impressao(Estilo.Recorte("retrato", 48, 3)), "que também sente a vida baixa");
        Preferencias.RetratoClassico = false;
        Preferencias.Carrega();
        Confere(Preferencias.RetratoClassico, "a escolha fica gravada");
        NovaAventura(2, "Bento", Aparencia.Masculina);
        Tem(Mundo.ITEM_ID_COTA_REMENDADA);
        UsaItem(Mundo.ItemPorID(Mundo.ITEM_ID_COTA_REMENDADA));
        Confere(Impressao(RetratoDe(_hud).Texture) == Impressao(Estilo.Recorte("retrato", 48, 0)), "e é de todas as aventuras");
        Preferencias.RetratoClassico = false;
        Preferencias.Salva();
        AtualizaInterface();
        Confere(Impressao(RetratoDe(_hud).Texture) != Impressao(Estilo.Recorte("retrato", 48, 0)), "de volta ao dinâmico");
        PedeTitulo();
        if (_menus.Count > 0)
            Escolhe("Voltar sem salvar");
        await EsperaTransicao();
        Escolhe("Aventuras salvas");
        Confere(_salvas.FindChildren("*", "TextureRect", true, false).OfType<TextureRect>().Any(t => t.Texture?.GetSize() == new Vector2(48, 48) && Impressao(t.Texture) == dinamico), "o cartão da aventura mostra o que ela veste");
        Tecla(Key.Escape);
    }

    // ---- O inventário ----

    private async Task TestaInventario()
    {
        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        var jogador = _partida.Jogador;
        Tem(Mundo.ITEM_ID_PORRETE, Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_MARTELO_DAS_HORAS, Mundo.ITEM_ID_GIBAO_DE_COURO, Mundo.ITEM_ID_COTA_REMENDADA,
            Mundo.ITEM_ID_MANTO_DA_LOBA, Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_PELO_DE_RATO);
        Tecla(Key.I);
        await Quadros(2);
        List<EspacoItem> Espacos() => _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().ToList();
        EspacoItem De(int id) => Espacos().First(e => e.Item?.Detalhes.ID == id);
        EspacoItem No(Lugar lugar) => Espacos().First(e => e.Lugar == lugar);
        EspacoItem EmFoco() => GetViewport().GuiGetFocusOwner() as EspacoItem;
        var (torso, mao1, mao2) = (new Lugar(Slot.Torso), new Lugar(Slot.MaoPrincipal, 1), new Lugar(Slot.MaoPrincipal, 2));

        Confere(_painelInventario.Visible && Espacos().Count(e => e.Lugar != null) == Mundo.Lugares.Count(), "o inventário tem um espaço para cada lugar que existe");
        Confere(EmFoco() == No(mao1) && _painelInventario.Textos.Contains("Conjunto 1, em uso"), "abre na arma em uso");
        Confere(Espacos().Count(e => e.Item?.Detalhes.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA) == 1 && Espacos().Where(e => e.Item != null).Select(e => e.Item).Distinct().Count() == Espacos().Count(e => e.Item != null), "cada peça aparece uma vez só");
        Confere(_painelInventario.Modelo.SpriteFrames == CorpoNoMundo.SpriteFrames && ArmaAVista(_painelInventario.Modelo), "o personagem é o do mundo, com a arma na mão");
        Confere(GetViewport().GetVisibleRect().Encloses(_painelInventario.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect()), "a janela cabe na tela de 1280x720");

        // Pelo teclado
        De(Mundo.ITEM_ID_COTA_REMENDADA).GrabFocus();
        Confere(_painelInventario.Textos.Contains("em troca de: nada") && _painelInventario.Textos.Contains("+5"), "em foco, a ficha compara: +5 de proteção");
        Confere(_painelInventario.Textos.Contains("-0.") || _painelInventario.Textos.Contains("-0,"), "e o que se perde em ritmo, sem escolher por ninguém");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.Armadura?.ID == Mundo.ITEM_ID_COTA_REMENDADA && EmFoco() == No(torso), "Enter veste, e o foco segue a peça");
        Confere(_painelInventario.Modelo.SpriteFrames == Figurino.De(jogador).Corpo && CorpoNoMundo.SpriteFrames == Figurino.De(jogador).Corpo, "o modelo e o mundo mudam na hora");
        De(Mundo.ITEM_ID_MANTO_DA_LOBA).GrabFocus();
        Confere(_painelInventario.Textos.Contains("em troca de: Cota remendada") && _painelInventario.Textos.Contains("-2") && _painelInventario.Textos.Contains("+8"), "vestida, compara com a que sai");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.Armadura?.ID == Mundo.ITEM_ID_MANTO_DA_LOBA && De(Mundo.ITEM_ID_COTA_REMENDADA).Lugar == null, "substituir devolve a outra à mochila");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.Armadura == null && EmFoco() == De(Mundo.ITEM_ID_MANTO_DA_LOBA), "Enter outra vez tira");
        De(Mundo.ITEM_ID_PORRETE).GrabFocus();
        Tecla(Key.Key2);
        await Quadros(2);
        Confere(Peca(Mundo.ITEM_ID_PORRETE).Lugar == mao2 && jogador.ConjuntoAtivo == 1 && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "2 põe a arma no conjunto 2, sem trocar a que está em uso");
        De(Mundo.ITEM_ID_FACA_DE_CACA).GrabFocus();
        Tecla(Key.Key3);
        await Quadros(2);
        Confere(Peca(Mundo.ITEM_ID_FACA_DE_CACA).Lugar == new Lugar(Slot.MaoPrincipal, 3) && jogador.ConjuntoAtivo == 1, "3, no terceiro, que é um conjunto como os outros");
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.ConjuntoAtivo == 3 && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_FACA_DE_CACA, "e Enter a traz à mão");
        _partida.AtivarConjunto(1);
        _partida.Guardar(Peca(Mundo.ITEM_ID_FACA_DE_CACA));
        AtualizaInterface();
        await Quadros(2);
        De(Mundo.ITEM_ID_MARTELO_DAS_HORAS).GrabFocus();
        Confere(_painelInventario.Textos.Contains("em grupo") && _painelInventario.Textos.Contains("no conjunto 1, em troca de: Espada Enferrujada"), "uma arma se compara com a do conjunto em uso");
        _painelInventario.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Pôr no conjunto 2").GrabFocus();
        Confere(_painelInventario.Textos.Contains("no conjunto 2, em troca de: Porrete"), "e, na ação de pôr no 2, com a do 2");
        Tecla(Key.F);
        await Quadros(2);
        Confere(jogador.ConjuntoAtivo == 2 && _painelInventario.Textos.IndexOf("Usar (Z)") is > 0 and var usar && usar < _painelInventario.Textos.IndexOf("Conjunto 2") && _cinta.TextoArma == "Porrete", "a tecla de trocar vale com o inventário aberto");
        int vida = jogador.VidaAtual = 10;
        De(Mundo.ITEM_ID_POCAO_DE_CURA).GrabFocus();
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(jogador.VidaAtual > vida && EmFoco()?.Item?.Detalhes.ID == Mundo.ITEM_ID_POCAO_DE_CURA, "Enter bebe a poção, e o foco fica nela");

        jogador.VidaAtual = 10;
        _partida.PassaTempo(_partida.EsperaDaPocao);
        Tecla(Key.Enter);
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(_partida.ArmaSelecionada.ID == Mundo.ITEM_ID_PORRETE && Peca(Mundo.ITEM_ID_POCAO_DE_CURA).Quantidade == 0, "bebida a última, repetir Enter não guarda a arma");

        // Pelo mouse
        var tela = GetViewport().GetScreenTransform();
        void Rato(InputEventMouse evento, Vector2 onde)
        {
            evento.Position = evento.GlobalPosition = tela * onde;
            GetViewport().PushInput(evento);
        }
        void Move(Vector2 onde, Vector2 passo, bool apertado = false) => Rato(new InputEventMouseMotion { Relative = passo, ButtonMask = apertado ? MouseButtonMask.Left : 0 }, onde);
        void Botao(Vector2 onde, bool aperta, MouseButton qual = MouseButton.Left, bool duplo = false) =>
            Rato(new InputEventMouseButton { ButtonIndex = qual, Pressed = aperta, DoubleClick = duplo, ButtonMask = aperta ? qual == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right : 0 }, onde);
        Vector2 Centro(Control c) => c.GetGlobalRect().GetCenter();
        async Task Arrasta(Control de, Control para)
        {
            var (a, b) = (Centro(de), Centro(para));
            Botao(a, true);
            for (int i = 1; i <= 8; i++)
            {
                Move(a.Lerp(b, i / 8f), (b - a) / 8f, true);
                await Quadros(1);
            }
            Botao(b, false);
            await Quadros(3);
        }

        Move(Centro(De(Mundo.ITEM_ID_GIBAO_DE_COURO)), new Vector2(3, 0));
        Confere(EmFoco() == De(Mundo.ITEM_ID_GIBAO_DE_COURO), "o mouse por cima mostra a peça");
        Botao(Centro(De(Mundo.ITEM_ID_GIBAO_DE_COURO)), true);
        Botao(Centro(De(Mundo.ITEM_ID_GIBAO_DE_COURO)), false);
        Move(Centro(De(Mundo.ITEM_ID_COTA_REMENDADA)), new Vector2(3, 0));
        Confere(_painelInventario.Textos.Contains("Vestir") && EmFoco() == De(Mundo.ITEM_ID_GIBAO_DE_COURO) && jogador.Armadura == null, "um clique a fixa, sem usar nada: dá para chegar aos botões");
        var vestir = _painelInventario.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Vestir");
        Move(Centro(vestir), new Vector2(3, 0));
        Botao(Centro(vestir), true);
        Botao(Centro(vestir), false);
        await Quadros(2);
        Confere(jogador.Armadura?.ID == Mundo.ITEM_ID_GIBAO_DE_COURO, "o botão veste");
        Botao(Centro(No(torso)), true, MouseButton.Right);
        Botao(Centro(No(torso)), false, MouseButton.Right);
        await Quadros(2);
        Confere(jogador.Armadura == null, "o botão direito tira");
        await Arrasta(De(Mundo.ITEM_ID_COTA_REMENDADA), No(torso));
        Confere(jogador.Armadura?.ID == Mundo.ITEM_ID_COTA_REMENDADA, "arrastar até o corpo veste");
        await Arrasta(De(Mundo.ITEM_ID_FACA_DE_CACA), No(torso));
        Confere(jogador.Armadura?.ID == Mundo.ITEM_ID_COTA_REMENDADA && Peca(Mundo.ITEM_ID_FACA_DE_CACA).Lugar == null, "onde não serve, nada acontece");
        await Arrasta(No(mao1), No(mao2));
        Confere(Peca(Mundo.ITEM_ID_ESPADA_ENFERRUJADA).Lugar == mao2 && Peca(Mundo.ITEM_ID_PORRETE).Lugar == mao1, "entre conjuntos, as armas trocam de lugar");
        await Arrasta(No(torso), De(Mundo.ITEM_ID_FACA_DE_CACA));
        Confere(jogador.Armadura == null, "arrastar para a mochila guarda");
        Confere(jogador.Inventario.Count(ii => ii.Detalhes is Equipamento) == 7, "e, no fim, as peças são as mesmas");

        // As vagas de consumível, arrastando
        EspacoItem Vaga(int v) => _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().First(e => e.Vaga == v);
        jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE));
        _painelInventario.Atualizar(_partida);
        await Quadros(2);
        await Arrasta(De(Mundo.ITEM_ID_POCAO_FORTE), Vaga(1));
        Confere(_partida.EscolhaDaVaga(1) == Mundo.ITEM_ID_POCAO_FORTE && _partida.EscolhaDaVaga(0) == Jogador.MelhorCura, "a poção arrastada até a vaga fica nela");
        await Arrasta(Vaga(1), Vaga(0));
        Confere(_partida.EscolhaDaVaga(0) == Mundo.ITEM_ID_POCAO_FORTE && _partida.EscolhaDaVaga(1) == Jogador.MelhorCura, "entre vagas, trocam");
        await Arrasta(De(Mundo.ITEM_ID_FACA_DE_CACA), Vaga(1));
        await Arrasta(De(Mundo.ITEM_ID_POCAO_FORTE), No(torso));
        Confere(_partida.EscolhaDaVaga(1) == Jogador.MelhorCura && jogador.Armadura == null, "arma não entra em vaga, nem poção no corpo");
        await Arrasta(Vaga(0), De(Mundo.ITEM_ID_FACA_DE_CACA));
        Confere(_partida.EscolhaDaVaga(0) == 0 && _partida.Quantidade(Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_FORTE)) == 1, "arrastada para a mochila, a vaga se esvazia e a poção continua lá");
        _partida.DefinirConsumivel(1, 0);
        _partida.DefinirConsumivel(0, Jogador.MelhorCura);
        jogador.Inventario.RemoveAll(ii => ii.Detalhes.ID == Mundo.ITEM_ID_POCAO_FORTE);
        _painelInventario.Atualizar(_partida);
        await Quadros(2);

        // Trocar ou fechar no meio de um arrasto
        async Task Interrompe(Key tecla)
        {
            var a = Centro(De(Mundo.ITEM_ID_GIBAO_DE_COURO));
            Botao(a, true);
            for (int i = 1; i <= 4; i++)
                Move(a + new Vector2(i * 8, 0), new Vector2(8, 0), true);
            Confere(GetViewport().GuiIsDragging(), "o arrasto começou");
            Tecla(tecla);
            await Quadros(2);
            Move(Centro(No(torso)), new Vector2(8, 0), true);
            Botao(Centro(No(torso)), false);
            await Quadros(2);
        }
        await Interrompe(Key.F);
        Confere(!GetViewport().GuiIsDragging() && jogador.Armadura == null && _painelInventario.Visible, "trocar de conjunto no meio de um arrasto o cancela");
        await Interrompe(Key.I);
        Confere(!GetViewport().GuiIsDragging() && jogador.Armadura == null && !_painelInventario.Visible, "fechar o inventário também");
        Tecla(Key.I);
        await Quadros(2);

        // Um lugar vazio, e muito mais do que cabe
        No(torso).GrabFocus();
        Confere(_painelInventario.Textos.Contains("Você tem: Gibão de couro"), "um lugar vazio diz o que serve nele");
        for (int i = 0; i < 40; i++)
            jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_FACA_DE_CACA));
        AtualizaInterface();
        await Quadros(3);
        Confere(GetViewport().GetVisibleRect().Encloses(_painelInventario.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0).GetGlobalRect()), "com 45 peças, a mochila rola e a janela não cresce");
        FechaPainelAberto();

        // O que ainda não existe aparece com o primeiro item
        var elmo = new Armadura(901, "Elmo", "Elmos", 2) { Slot = Slot.Cabeca };
        var arco = new Arma(903, "Arco", "Arcos", 5, 9, 1, 1, 0, 4);
        Mundo.Itens.AddRange(new Item[] { elmo, arco });
        jogador.AdicioneItemAoInventario(elmo);
        jogador.AdicioneItemAoInventario(arco);
        Tecla(Key.I);
        await Quadros(2);
        Confere(_painelInventario.Textos.Contains("Cabeça") && _painelInventario.Textos.Contains("Conjunto 3") && Espacos().Any(e => e.Item?.Detalhes == arco) && Espacos().Any(e => e.Lugar?.Slot == Slot.Cabeca), "um elmo e uma arma, só com dados, ganham os seus lugares na tela");
        Mundo.Itens.RemoveAll(i => i == elmo || i == arco);
        jogador.Inventario.RemoveAll(ii => ii.Detalhes == elmo || ii.Detalhes == arco);
        FechaPainelAberto();
    }

    // ---- A janela não muda de tamanho com o que se escolhe ----

    private async Task TestaFichaFixa()
    {
        LimpaAventuras();
        NovaAventura(1, "Iara", Aparencia.Feminina);
        var jogador = _partida.Jogador;
        jogador.PontosExperiencia = Jogador.ExperienciaParaLevel(12);
        jogador.Agilidade = 20;
        int[] pecas = { Mundo.ITEM_ID_POCAO_DE_CURA, Mundo.ITEM_ID_FACA_DE_CACA, Mundo.ITEM_ID_ANEL_DE_JUNCO, Mundo.ITEM_ID_ESCUDO_DE_CACOS, Mundo.ITEM_ID_ARCO_DE_SEDA };
        Tem(pecas);
        // Como virão as peças com muitas propriedades: nome e texto que não cabem
        var longa = new Armadura(902, "Colar de propriedades sem fim, com um nome que não cabe numa linha só da ficha", "Colares", 2)
            { Slot = Slot.Amuleto, Descricao = string.Join("\n", Enumerable.Range(1, 40).Select(i => $"Propriedade {i}: +{i}%")) };
        Mundo.Itens.Add(longa);
        jogador.AdicioneItemAoInventario(longa);
        Tecla(Key.I);
        await Quadros(3);

        List<EspacoItem> Espacos() => _painelInventario.FindChildren("*", "PanelContainer", true, false).OfType<EspacoItem>().ToList();
        EspacoItem De(int id) => Espacos().First(e => e.Item?.Detalhes.ID == id && e.Vaga == null);
        Button Botao(string texto) => _painelInventario.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == texto);
        var janela = _painelInventario.GetChildren().OfType<CenterContainer>().Single().GetChild<Control>(0);
        var leitura = _painelInventario.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().Single(s => !s.FollowFocus);
        // Onde está tudo o que não é a ficha
        string Lugares() => janela.GetGlobalRect() + string.Join(";", Espacos().Select(e => e.GetGlobalRect())) + _painelInventario.Modelo.GlobalPosition + leitura.GlobalPosition;
        int Fim() => (int)(leitura.GetVScrollBar().MaxValue - leitura.GetVScrollBar().Page);
        var tela = GetViewport().GetScreenTransform();
        void Rato(InputEventMouse evento, Vector2 onde)
        {
            evento.Position = evento.GlobalPosition = tela * onde;
            GetViewport().PushInput(evento);
        }
        void Aponta(Control c) => Rato(new InputEventMouseMotion { Relative = new Vector2(3, 0) }, c.GetGlobalRect().GetCenter());
        void Aperta(Control c, MouseButton qual)
        {
            Rato(new InputEventMouseButton { ButtonIndex = qual, Pressed = true, Factor = 1f }, c.GetGlobalRect().GetCenter());
            Rato(new InputEventMouseButton { ButtonIndex = qual, Pressed = false }, c.GetGlobalRect().GetCenter());
        }

        string antes = Lugares();
        bool firme = true, comBotoes = true;
        for (int volta = 0; volta < 2; volta++)
            foreach (int id in pecas.Append(longa.ID))
            {
                if (volta == 0)
                    De(id).GrabFocus();
                else
                    Aponta(De(id));
                await Quadros(2);
                firme &= Lugares() == antes && GetViewport().GuiGetFocusOwner() == De(id);
                comBotoes &= _painelInventario.FindChildren("*", "Button", true, false).OfType<Button>().All(b => janela.GetGlobalRect().Encloses(b.GetGlobalRect()));
            }
        Confere(firme, "poção, faca, joia, escudo, arco e uma peça de 40 propriedades, por foco e pelo mouse: nada sai do lugar");
        Confere(comBotoes && GetViewport().GetVisibleRect().Encloses(janela.GetGlobalRect()), "e os botões ficam sempre à vista, na janela que cabe na tela");
        foreach (var espaco in Espacos().Where(e => e.Item != null || e.Lugar != null || e.Vaga != null))
        {
            espaco.GrabFocus();
            await Quadros(1);
            firme &= Lugares() == antes;
        }
        Confere(firme, "nem com os lugares vazios, os conjuntos e as vagas");

        // A leitura rola pela roda e pelo teclado, e nada mais acontece
        Aponta(De(longa.ID));
        Aperta(De(longa.ID), MouseButton.Left);
        await Quadros(2);
        string estado = Salvamento.ParaTexto(_partida);
        Confere(leitura.ScrollVertical == 0 && Fim() > 200, "a ficha comprida começa do alto, e há o que rolar");
        Aperta(leitura, MouseButton.WheelDown);
        await Quadros(1);
        int pela = leitura.ScrollVertical;
        for (int i = 0; i < 60; i++)
            Aperta(leitura, MouseButton.WheelDown);
        await Quadros(1);
        Confere(pela > 0 && leitura.ScrollVertical == Fim(), "a roda do mouse leva até o fim");
        Confere(Botao("Usar").GetGlobalRect().Position.Y >= leitura.GetGlobalRect().End.Y && Lugares() == antes, "com o botão parado embaixo da leitura");
        _painelInventario.Atualizar(_partida);
        await Quadros(3);
        Confere(leitura.ScrollVertical == Fim(), "relida a mesma peça, a leitura não volta ao começo");
        Tecla(Key.Pageup);
        await Quadros(1);
        int acima = leitura.ScrollVertical;
        Tecla(Key.Pagedown);
        await Quadros(1);
        Confere(acima < Fim() && leitura.ScrollVertical == Fim(), "Page Up e Page Down também rolam");
        Confere(Salvamento.ParaTexto(_partida) == estado && _painelInventario.Visible, "rolar não ataca, não usa e não fecha nada");
        De(Mundo.ITEM_ID_ARCO_DE_SEDA).GrabFocus();
        await Quadros(2);
        Confere(leitura.ScrollVertical == 0, "outra peça se lê do começo");

        // E tudo continua funcionando
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Peca(Mundo.ITEM_ID_ARCO_DE_SEDA).Lugar == new Lugar(Slot.MaoPrincipal, jogador.ConjuntoAtivo) && janela.GetGlobalRect().ToString() == antes[..janela.GetGlobalRect().ToString().Length], "Enter põe o arco no conjunto em uso, na mesma janela");
        Botao("Guardar").GrabFocus();
        Tecla(Key.Enter);
        await Quadros(2);
        Confere(Peca(Mundo.ITEM_ID_ARCO_DE_SEDA).Lugar == null && Lugares() == antes, "o botão o guarda, e tudo volta ao que era");

        var minha = new InputEventKey { PhysicalKeycode = Key.Pagedown };
        InputMap.ActionAddEvent("abrir_inventario", minha);
        Tecla(Key.Pagedown);
        await Quadros(1);
        InputMap.ActionEraseEvent("abrir_inventario", minha);
        Confere(!_painelInventario.Visible, "Page Down, se o jogador a deu a uma ação, continua dela");
        FechaPainelAberto();
        Mundo.Itens.Remove(longa);
        jogador.Inventario.RemoveAll(ii => ii.Detalhes == longa);
    }

    // ---- A troca de conjuntos ----

    private async Task TestaTroca()
    {
        LimpaAventuras();
        NovaAventura(1, "Bento", Aparencia.Masculina);
        await Quadros(3);
        var jogador = _partida.Jogador;
        Tecla(Key.F);
        Confere(jogador.ConjuntoAtivo == 1 && _mensagens.Texto.Contains("Não há arma em outro conjunto.") && !ArmaAVista(CorpoNoMundo), "sem outra arma pronta, a tecla diz por quê e nada muda");
        Tem(Mundo.ITEM_ID_MARTELO_DAS_HORAS);
        _partida.Equipar(Peca(Mundo.ITEM_ID_MARTELO_DAS_HORAS), new Lugar(Slot.MaoPrincipal, 2));
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(3);
        Tecla(Key.F);
        Confere(_cinta.TextoArma == "Martelo das Horas" && ArmaAVista(CorpoNoMundo) && !EmPausa, "F troca no mesmo instante, com a arma à vista na mão");
        await Quadros(40);
        Confere(!ArmaAVista(CorpoNoMundo), "que depois se recolhe");

        // Trocar não apressa o golpe seguinte, nem atrasa
        var martelo = _partida.ArmaSelecionada;
        int golpes = 0;
        double recarga = 0;
        void Golpeia()
        {
            _golpePedido = MemoriaDoGolpe;
            golpes++;
        }
        Golpeia();
        await Quadros(2);
        recarga = _recargaGolpe;
        Confere(recarga > jogador.IntervaloCom(martelo) - 0.1, "o golpe do Martelo cobra a recarga dele");
        for (int i = 0; i < 6; i++)
            Tecla(Key.F);
        Confere(_recargaGolpe == recarga && jogador.ConjuntoAtivo == 2, "trocar seis vezes não muda a recarga");
        Tecla(Key.F);
        await Quadros(10);
        Confere(_recargaGolpe > recarga - 0.25 && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "com a Espada na mão, ainda se espera pelo Martelo");
        await Quadros((int)(recarga * 60));
        Tecla(Key.F);
        _areaAtiva.Jogador.MostraAtaque(Vector2.Right, martelo.ID);
        Tecla(Key.F);
        Confere(CorpoNoMundo.Animation == "ataque_right", "no meio de um golpe, a troca não o interrompe");

        // Trocar esquivando e cair
        await Quadros(30);
        _areaAtiva.Jogador.PedeEsquiva();
        await Quadros(3);
        Tecla(Key.F);
        Confere(_areaAtiva.Jogador.Esquivando && !ArmaAVista(CorpoNoMundo) && jogador.ConjuntoAtivo == 2, "nem a esquiva");
        await Quadros(40);

        // Uma aventura salva volta com o conjunto que estava em uso
        Tecla(Key.F5);
        Tecla(Key.F);
        Confere(jogador.ConjuntoAtivo == 1 && NaoSalvo, "trocar é progresso a salvar");
        CarregarJogo();
        await Quadros(3);
        Confere(_partida.Jogador.ConjuntoAtivo == 2 && _cinta.TextoArma == "Martelo das Horas" && _partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, 1))?.Detalhes.ID == Mundo.ITEM_ID_ESPADA_ENFERRUJADA, "F9 a traz com o conjunto que estava em uso");
        _partida.Jogador.VidaAtual = 1;
        AtingeJogador(Vector2.Zero, () => _partida.AtaqueDoMonstro(_partida.MonstrosAtuais[0]));
        await EsperaTransicao();
        Confere(_partida.Jogador.ConjuntoAtivo == 2 && _partida.ArmaSelecionada.ID == Mundo.ITEM_ID_MARTELO_DAS_HORAS && !ArmaAVista(CorpoNoMundo), "e cair não mexe nos conjuntos");

        // Mãos vazias
        Equipa(() => _partida.Guardar(_partida.Jogador.Em(new Lugar(Slot.MaoPrincipal, 2))));
        _areaAtiva.Jogador.MostraAtaque(Vector2.Down, _partida.ArmaSelecionada.ID);
        Confere(_cinta.TextoArma == "Mãos vazias" && !ArmaAVista(CorpoNoMundo) && CorpoNoMundo.Animation == "ataque_down", "de mãos vazias, o golpe não mostra arma nenhuma");
        await Quadros(3);
    }
}
