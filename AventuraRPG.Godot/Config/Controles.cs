using System.Collections.Generic;
using System.Linq;
using Godot;

/* As ações do jogador e as teclas (ou botões do mouse) de cada uma. O padrão é
   o Input Map do project.godot; o que o jogador escolhe é aplicado sobre ele, e
   o resto do jogo continua perguntando só pela ação. Cada ação tem duas vagas:
   a principal, que as dicas mostram, e a alternativa.
   Ação nova: a entrada no project.godot e uma linha em Acoes.
   As teclas da interface (setas, Enter, Esc: ações ui_* do Godot) não mudam:
   nenhuma configuração tira do jogador o acesso aos menus. */
public static class Controles
{
    public const int Vagas = 2;
    // As ações das vagas de consumível, na ordem delas (a primeira guarda o nome antigo: quem a trocou continua com a sua tecla)
    public static readonly string[] Consumiveis = { "usar_pocao", "usar_consumivel_2" };

    public static readonly (string Id, string Nome)[] Acoes =
    {
        ("mover_cima", "Mover para cima"), ("mover_baixo", "Mover para baixo"),
        ("mover_esquerda", "Mover à esquerda"), ("mover_direita", "Mover à direita"),
        ("atacar", "Atacar"), ("esquivar", "Esquivar"), ("bloquear", "Bloquear / segurar a mira"), ("interagir", "Interagir"), ("usar_pocao", "Consumível 1"), ("usar_consumivel_2", "Consumível 2"),
        ("trocar_arma", "Trocar conjunto de armas"), ("conjunto_1", "Conjunto 1"), ("conjunto_2", "Conjunto 2"), ("conjunto_3", "Conjunto 3 (arco)"), ("habilidade_1", "Habilidade 1"), ("habilidade_2", "Habilidade 2"),
        ("abrir_inventario", "Inventário"), ("abrir_personagem", "Personagem"), ("abrir_habilidades", "Habilidades"), ("abrir_quests", "Diário"), ("abrir_mapa", "Mapa"),
        ("salvar_jogo", "Salvar"), ("carregar_jogo", "Carregar"), ("alternar_musica", "Música"),
    };

    // As que se perguntam a cada passo, já no formato do Godot: de um texto, cada pergunta criaria um objeto a recolher
    public static readonly StringName Cima = "mover_cima", Baixo = "mover_baixo", Esquerda = "mover_esquerda", Direita = "mover_direita",
        Atacar = "atacar", Bloquear = "bloquear";

    // Uma tecla ou um botão do mouse; Codigo 0 = vaga livre
    public readonly record struct Entrada(bool Mouse, long Codigo)
    {
        public bool Vazia => Codigo == 0;
    }

    private static Dictionary<string, Entrada[]> _padrao;
    private static readonly Dictionary<string, Entrada[]> _atual = new();

    // As teclas do project.godot, lidas antes da primeira mudança
    private static Dictionary<string, Entrada[]> Padrao => _padrao ??= Acoes.ToDictionary(a => a.Id, a =>
        InputMap.ActionGetEvents(a.Id).Select(De).Where(e => !e.Vazia).Concat(new Entrada[Vagas]).Take(Vagas).ToArray());

    public static Entrada Vaga(string acao, int vaga) => _atual[acao][vaga];
    public static string NomeDa(string acao) => Acoes.First(a => a.Id == acao).Nome;

    // A entrada de um evento (vazia: nada que se possa configurar). A roda do
    // mouse não serve: não dá para segurar
    public static Entrada De(InputEvent evento) => evento switch
    {
        InputEventKey tecla => new Entrada(false, (long)(tecla.Keycode != Key.None ? tecla.Keycode : tecla.PhysicalKeycode)),
        InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle or MouseButton.Xbutton1 or MouseButton.Xbutton2 } botao
            => new Entrada(true, (long)botao.ButtonIndex),
        _ => default,
    };

    // Esc é a saída de emergência de qualquer tela; a tecla do sistema não chega
    // ao jogo de forma confiável
    public static bool Reservada(Entrada entrada) => !entrada.Mouse && (Key)entrada.Codigo is Key.Escape or Key.Meta or Key.Print;

    // Quem usa a entrada hoje
    public static (string Acao, int Vaga)? Dono(Entrada entrada)
    {
        foreach (var (acao, vagas) in _atual)
            for (int i = 0; i < Vagas; i++)
                if (!entrada.Vazia && vagas[i] == entrada)
                    return (acao, i);
        return null;
    }

    // Coloca a entrada na vaga. Se ela já tem dono, os dois trocam. Falso (e
    // nada muda) quando a troca deixaria o outro sem nenhuma tecla
    public static bool Define(string acao, int vaga, Entrada entrada)
    {
        if (entrada.Vazia || Reservada(entrada))
            return false;
        var antiga = _atual[acao][vaga];
        if (Dono(entrada) is { } dono)
        {
            if (antiga.Vazia && _atual[dono.Acao][1 - dono.Vaga].Vazia)
                return false;
            _atual[dono.Acao][dono.Vaga] = antiga;
        }
        _atual[acao][vaga] = entrada;
        Aplica();
        return true;
    }

    // Esvazia a vaga, se a ação continua com a outra
    public static bool Limpa(string acao, int vaga)
    {
        if (_atual[acao][vaga].Vazia || _atual[acao][1 - vaga].Vazia)
            return false;
        _atual[acao][vaga] = default;
        Aplica();
        return true;
    }

    public static void RestauraPadrao() => Le(new ConfigFile());

    // Só troca teclado e mouse: outros eventos da ação (um controle, no futuro)
    // ficam como estão no project.godot
    private static void Aplica()
    {
        foreach (var (acao, vagas) in _atual)
        {
            Input.ActionRelease(acao);
            foreach (var evento in InputMap.ActionGetEvents(acao))
                if (evento is InputEventKey or InputEventMouseButton)
                    InputMap.ActionEraseEvent(acao, evento);
            foreach (var entrada in vagas.Where(e => !e.Vazia))
                InputMap.ActionAddEvent(acao, entrada.Mouse
                    ? new InputEventMouseButton { ButtonIndex = (MouseButton)entrada.Codigo }
                    : new InputEventKey { Keycode = (Key)entrada.Codigo });
        }
    }

    // ---- Persistência (seção "controles" das Preferencias) ----

    public static void Grava(ConfigFile arquivo)
    {
        foreach (var (acao, vagas) in _atual)
            arquivo.SetValue("controles", acao, string.Join(",", vagas.Select(e => e.Vazia ? "" : (e.Mouse ? "mouse:" : "tecla:") + e.Codigo)));
    }

    // As escolhas do jogador valem primeiro; ação sem escolha válida fica com o
    // padrão que sobrar. Uma tecla nunca serve a duas ações
    public static void Le(ConfigFile arquivo)
    {
        var padrao = Padrao;
        var usadas = new HashSet<Entrada>();
        Entrada[] Livres(IEnumerable<Entrada> entradas) =>
            entradas.Select(e => e.Vazia || Reservada(e) || !usadas.Add(e) ? default : e).Concat(new Entrada[Vagas]).Take(Vagas).ToArray();

        // Até a v0.2.0-alpha, Espaço atacava e não havia esquiva. Quem nunca
        // mexeu no ataque passa para o padrão novo; quem mexeu fica com o seu
        bool ataqueAntigo = !arquivo.HasSectionKey("controles", "esquivar")
            && arquivo.GetValue("controles", "atacar", "").ToString() == $"tecla:{(long)Key.Space},";

        _atual.Clear();
        foreach (var (acao, _) in Acoes)
        {
            var valor = acao == "atacar" && ataqueAntigo ? "" : arquivo.GetValue("controles", acao, "");
            var lidas = Livres((valor.VariantType == Variant.Type.String ? valor.AsString() : "").Split(',').Take(Vagas).Select(Interpreta));
            if (lidas.Any(e => !e.Vazia))
                _atual[acao] = lidas;
        }
        foreach (var (acao, _) in Acoes)
            if (!_atual.ContainsKey(acao))
                _atual[acao] = Livres(padrao[acao]);
        // Sem a esquiva o combate em grupo fica injusto, e sem a tecla o segundo consumível não
        // serve: se os padrões já são de outras ações, vale a primeira destas que estiver livre
        Reserva("esquivar", Key.Shift, Key.L, Key.K, Key.O);
        Reserva("bloquear", Key.V, Key.X, Key.Z, Key.Alt, Key.B, Key.G);
        Reserva("usar_consumivel_2", Key.G, Key.V, Key.X, Key.Z, Key.B);
        Aplica();

        void Reserva(string acao, params Key[] teclas)
        {
            foreach (var tecla in teclas)
                if (_atual[acao].All(e => e.Vazia))
                    _atual[acao] = Livres(new[] { new Entrada(false, (int)tecla) });
        }
    }

    private static Entrada Interpreta(string texto)
    {
        var partes = texto.Split(':');
        if (partes.Length != 2 || partes[0] is not ("tecla" or "mouse") || !int.TryParse(partes[1], out int codigo) || codigo <= 0)
            return default;
        return partes[0] == "tecla" ? new Entrada(false, codigo) : De(new InputEventMouseButton { ButtonIndex = (MouseButton)codigo });
    }

    // ---- Nomes para a tela ----

    // A tecla que as dicas mostram para a ação
    public static string Texto(string acao) => Nome(_atual[acao].FirstOrDefault(e => !e.Vazia));

    public static string Nome(Entrada entrada)
    {
        if (entrada.Vazia)
            return "-";
        if (entrada.Mouse)
            return (MouseButton)entrada.Codigo switch
            {
                MouseButton.Left => "Mouse esq.",
                MouseButton.Right => "Mouse dir.",
                MouseButton.Middle => "Mouse meio",
                MouseButton.Xbutton1 => "Mouse 4",
                _ => "Mouse 5",
            };
        return (Key)entrada.Codigo switch
        {
            Key.Space => "Espaço",
            Key.Up => "Seta cima",
            Key.Down => "Seta baixo",
            Key.Left => "Seta esq.",
            Key.Right => "Seta dir.",
            Key.Pageup => "Page Up",
            Key.Pagedown => "Page Down",
            Key.Capslock => "Caps Lock",
            Key.KpEnter => "Enter num.",
            var tecla => OS.GetKeycodeString(tecla).Replace("Kp ", "Num "),
        };
    }
}
