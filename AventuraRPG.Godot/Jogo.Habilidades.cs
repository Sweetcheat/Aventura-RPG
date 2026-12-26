using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  As habilidades no mundo (Fase 19-C): a tecla, a mira, o tempo de cada parte e o que se
    vê. Quem pode, quanto custa, quanto fere e por quanto tempo atordoa é do Motor
    (Partida.Habilidades); daqui sai só quem está ao alcance.
    Um uso: o preparo (esquivar desiste), o golpe (um ou vários cortes) e a recuperação,
    que é a mesma recarga do golpe comum: nenhuma habilidade o apressa.
    Habilidade nova, de uma Forma que já existe: nada a fazer aqui além do som. */
public partial class Jogo
{
    private static readonly Dictionary<int, string> SonsDasHabilidades = new()
    {
        [Mundo.HABILIDADE_ID_CORTE_GIRATORIO] = "giro",
        [Mundo.HABILIDADE_ID_REVIDE] = "trocar",
        [Mundo.HABILIDADE_ID_PANCADA_ATORDOANTE] = "impacto",
        [Mundo.HABILIDADE_ID_PASSO_CORTANTE] = "esquiva",
        [Mundo.HABILIDADE_ID_ESTOCADA] = "estocada",
        [Mundo.HABILIDADE_ID_BADALADA] = "badalada",
        [Mundo.HABILIDADE_ID_BRADO] = "brado",
        [Mundo.HABILIDADE_ID_LEQUE] = "leque",
        [Mundo.HABILIDADE_ID_FLECHA_PERFURANTE] = "perfurante",
        [Mundo.HABILIDADE_ID_ORBE_ARCANO] = "orbe",
        [Mundo.HABILIDADE_ID_PULSO_ARCANO] = "pulso",
        [Mundo.HABILIDADE_ID_BARREIRA_ARCANA] = "barreira",
    };

    protected UsoDeHabilidade _uso;     // nulo: nenhuma em curso
    private bool _agiu;               // o preparo acabou
    private double _fase;             // até acabar o preparo, vir o próximo corte ou terminar
    private Vector2 _rumoDoUso;
    private Vector2 _origemDoUso;     // de onde o avanço saiu
    private Inimigo2D _alvoDoUso;
    private Node2D _marcaDoUso;       // a área, no chão, durante o preparo
    private EfeitoVisual _conjuro;    // a luz que se junta, no preparo de um feitiço
    private EfeitoVisual _casca;      // a Barreira arcana
    private int _vagaPedida;
    private double _habilidadePedida; // uma tecla um pouco antes da hora não se perde

    private static string AcaoDoAtalho(int vaga) => $"habilidade_{vaga + 1}";

    // A tecla. O que não vai se resolver num instante é dito na hora
    protected void PedeHabilidade(int vaga)
    {
        var h = _partida.NoAtalho(vaga);
        string motivo = h == null ? "atalho vazio" : _partida.Impedimento(h);
        if (motivo == null || h != null && (_uso != null || _partida.Recarga(h) is > 0 and < MemoriaDoGolpe && _partida.Folego >= h.Custo && _partida.Mana >= h.Mana))
        {
            // No meio da recuperação de um golpe, sai logo depois dela
            (_vagaPedida, _habilidadePedida) = (vaga, MemoriaDoGolpe + (h.Imediata ? 0 : _recargaGolpe));
            return;
        }
        _habilidadePedida = 0;
        Recusa(motivo);
    }

    private void Recusa(string motivo)
    {
        Efeitos.Texto(_areaAtiva, _areaAtiva.Jogador.Position, motivo.TrimEnd('.').ToLowerInvariant(), Estilo.TextoSuave, _areaAtiva.Jogador.ZoomCamera);
        Som.Toca(this, "negado", -16f);
    }

    // A cada passo de física, antes do golpe comum: com os dois pedidos, vale a habilidade
    private void CorreHabilidades(double delta)
    {
        _partida.PassaTempo(delta, _areaAtiva.Inimigos.Any(i => i.Percebeu));
        _habilidadePedida -= delta;
        var eu = _areaAtiva.Jogador;
        if (_uso != null)
            Conduz(delta);
        if (eu.Esquivando)
            _habilidadePedida = 0; // quem esquiva mudou de ideia
        else if (_uso == null && _habilidadePedida > 0 && eu.PodeGolpear && _partida.NoAtalho(_vagaPedida) is { } h
            && (h.Imediata || _recargaGolpe <= 0) && _partida.Impedimento(h) == null)
            Comeca(h);
        eu.ArmaEmPunho = _partida.EmCombate ? _partida.ArmaSelecionada.ID : 0;
        eu.Firme = _partida.Firmeza > 0;
        MostraBarreira();
        _hud.MostraMana(_partida);
        _cinta.MostraHabilidades(_partida);
        _cinta.MostraEsperas(_partida);
    }

    // A casca dura o que o Motor diz: some sozinha quando se gasta ou se apaga
    private void MostraBarreira()
    {
        bool viva = _casca != null && IsInstanceValid(_casca) && !_casca.IsQueuedForDeletion() && _casca.GetParent() == _areaAtiva.Jogador;
        if (_partida.Barreira > 0)
        {
            if (!viva)
                _areaAtiva.Jogador.AddChild(_casca = Efeito("arcano_barreira", Vector2.Zero));
            // Pisca quando está para acabar
            _casca.Visible = _partida.TempoDaBarreira > 1 || Preferencias.MenosClaroes || (int)(_partida.TempoDaBarreira * 8) % 2 == 0;
        }
        else if (viva)
        {
            _casca.QueueFree();
            _casca = null;
        }
    }

    private static float Pixels(double alcance) => ALCANCE_ATAQUE * (float)alcance;

    private void Comeca(Habilidade h)
    {
        _habilidadePedida = 0;
        var eu = _areaAtiva.Jogador;
        var alcance = Pixels(_partida.Jogador.Com(h, _partida.ArmaSelecionada).Alcance);
        _alvoDoUso = h.Forma switch
        {
            Forma.Alvo => Preferidos(alcance).FirstOrDefault(Avista),
            Forma.Linha => MelhorLinha(alcance, Pixels(h.Largura)),
            Forma.Passagem => Preferidos(alcance * 1.4f).FirstOrDefault(Avista),
            _ => null,
        };
        if (h.Forma == Forma.Alvo && _alvoDoUso == null)
        {
            Recusa("ninguém ao alcance"); // sem cobrar nada
            return;
        }

        AfrouxaCorda();
        _uso = _partida.Usar(h);
        _agiu = false;
        _fase = _uso.Execucao.Preparo;
        // O avanço vai para onde se anda; parado, até o inimigo
        _rumoDoUso = h.Forma == Forma.Passagem && eu.DirecaoPedida != Vector2.Zero ? eu.DirecaoPedida
            : _alvoDoUso != null ? (_alvoDoUso.Position - eu.Position).Normalized() : eu.Direcao;
        eu.Passo = (float)h.Passo;
        if (h.DeFlechas)
        {
            ComecaMira(alcance);
            Som.Toca(this, h.Mana > 0 ? "conjurar" : "puxar", -11f, 0.06f);
            MiraDoUso();
        }
        else if (_fase > 0)
            eu.MostraPose(_rumoDoUso, _uso.Arma.ID, 0, _fase + 0.1);
        if (h.Mana > 0 && _fase > 0)
            eu.AddChild(_conjuro = Efeito("arcano_conjura", Vector2.Zero));
        if (_fase > 0.1 && h.Forma is Forma.EmVolta or Forma.Linha)
        {
            _marcaDoUso = Efeitos.Marca(eu, alcance, h.Forma == Forma.Linha ? Pixels(h.Largura) : 0f);
            _marcaDoUso.Rotation = _rumoDoUso.Angle();
        }
        if (_fase <= 0)
            Age();
    }

    private void Conduz(double delta)
    {
        // Esquivou, trocou de arma, mudou de área ou carregou: o que faltava não acontece
        if (_areaAtiva.Jogador.Esquivando || _partida.EmUso != _uso || _uso.Habilidade.Arma != null && _uso.Arma != _partida.ArmaSelecionada)
        {
            TerminaHabilidade();
            return;
        }
        var eu = _areaAtiva.Jogador;
        _fase -= delta;
        if (!_agiu)
        {
            // A mira segue o alvo até o golpe sair
            if (_uso.Habilidade.DeFlechas)
                MiraDoUso();
            else if (_uso.Habilidade.Forma != Forma.Passagem && _alvoDoUso != null && _areaAtiva.Inimigos.Contains(_alvoDoUso))
                _rumoDoUso = (_alvoDoUso.Position - eu.Position).Normalized();
            if (_marcaDoUso != null)
                _marcaDoUso.Rotation = _rumoDoUso.Angle();
            if (_fase <= 0)
                Age();
            return;
        }
        if (_fase > 0)
            return;
        if (_uso.Restam > 0 && _uso.Habilidade.Forma is Forma.Alvo or Forma.Passagem)
            Corta();
        if (_uso.Restam > 0 && _uso.Habilidade.Forma == Forma.Alvo)
            _fase = _uso.Execucao.Duracao / _uso.Execucao.Cortes;
        else
            TerminaHabilidade();
    }

    private void MiraDoUso()
    {
        var e = _uso.Execucao;
        SegueMira(Pixels(e.Alcance), 1f - (float)Math.Max(0, _fase / e.Preparo), _uso.Arma.ID, Leque(e.Cortes, _uso.Habilidade.Abertura), _uso.Habilidade.Largura > 0 ? _uso.Habilidade.Largura : ((ArmaADistancia)_uso.Arma).Largura);
    }

    // Acabou o preparo
    private void Age()
    {
        _agiu = true;
        var (h, e) = (_uso.Habilidade, _uso.Execucao);
        var eu = _areaAtiva.Jogador;
        _fase = e.Cortes > 1 ? e.Duracao / e.Cortes : e.Duracao;
        ApagaMarca();
        ApagaConjuro();
        Som.Toca(this, SonsDasHabilidades.GetValueOrDefault(h.ID, "golpe"), -6f, 0.05f);
        switch (h.Forma)
        {
            case Forma.Passagem:
                _origemDoUso = eu.Position;
                eu.MostraPose(_rumoDoUso, _uso.Arma.ID, 1, e.Duracao + 0.12);
                eu.Avanca(_rumoDoUso, Pixels(e.Alcance), e.Duracao);
                break; // corta no fim, tudo o que atravessou
            case Forma.Guarda:
                eu.MostraPose(eu.TemEscudo ? eu.Frente : eu.Direcao, _uso.Arma.ID, 1, e.Duracao);
                _marcaDoUso = Efeitos.Guarda(eu, e.Duracao);
                break;
            case Forma.Tiro or Forma.Leque:
                SoltaFlechas();
                break;
            default:
                Corta();
                break;
        }
    }

    private void Corta()
    {
        var eu = _areaAtiva.Jogador;
        var h = _uso.Habilidade;
        var alvos = AlvosDoUso();
        float alcance = Pixels(_uso.Execucao.Alcance), largura = Pixels(_uso.Execucao.Largura);
        switch (h.Forma)
        {
            case Forma.EmVolta when h.Mana > 0: // a onda para onde a habilidade acaba
                eu.MostraAtaque(Vector2.Down, _uso.Arma.ID);
                Apresenta(Momento.Pulso, eu.Position, Vector2.Zero, alcance);
                eu.Treme(0.8f);
                break;
            case Forma.EmVolta when h.Dano == 0: // um grito
                Efeitos.Anel(_areaAtiva, eu.Position, alcance, 0.3, Estilo.Pergaminho, 3f);
                Efeitos.Anel(_areaAtiva, eu.Position, alcance * 0.7f, 0.4, new Color(Estilo.Cura, 0.8f), 3f);
                break;
            case Forma.EmVolta when h.Atordoa > 0: // uma pancada no chão
                eu.MostraAtaque(Vector2.Down, _uso.Arma.ID);
                Apresenta(Momento.Pancada, eu.Position, Vector2.Down, alcance);
                eu.Treme(1.6f);
                break;
            case Forma.EmVolta:
                eu.MostraAtaque(_rumoDoUso, _uso.Arma.ID);
                Efeitos.Giro(eu, alcance, _uso.Execucao.Duracao);
                break;
            case Forma.Linha:
                eu.MostraAtaque(_rumoDoUso, _uso.Arma.ID);
                Efeitos.Risco(_areaAtiva, eu.Position + _rumoDoUso * 10f, eu.Position + _rumoDoUso * alcance, largura, new Color(Estilo.Pergaminho, 0.85f));
                break;
            case Forma.Passagem:
                Efeitos.Risco(_areaAtiva, _origemDoUso, eu.Position + _rumoDoUso * 6f, largura * 0.6f, new Color(Estilo.Pergaminho, 0.8f));
                break;
            case Forma.Alvo:
                eu.MostraAtaque(_rumoDoUso, _uso.Arma.ID);
                foreach (var alvo in alvos)
                    if (h.Cortes > 1)
                        Efeitos.Corte(_areaAtiva, alvo.Position + new Vector2(0, -10), _uso.Restam);
                    else
                    {
                        Efeitos.Anel(_areaAtiva, alvo.Position, alvo.Raio + 16f, 0.2, Estilo.Latao, 5f);
                        eu.Treme(0.7f);
                    }
                if (h.Cortes > 1)
                    Som.Toca(this, "golpe", -8f, 0.12f);
                break;
        }
        ApresentaGolpe(alvos, () => _partida.Acertar(_uso, alvos.Select(i => new Alvo(i.Monstro, i.Aberto)).ToArray()), 140f * (float)h.Empurra, h.Dano == 0);
    }

    private void ApagaConjuro()
    {
        if (_conjuro != null && IsInstanceValid(_conjuro))
            _conjuro.QueueFree();
        _conjuro = null;
    }

    private void ApagaMarca()
    {
        _marcaDoUso?.QueueFree();
        _marcaDoUso = null;
    }

    // Acabou, ou foi interrompida. Se já tinha golpeado, a recuperação é cobrada inteira
    private void TerminaHabilidade()
    {
        if (_uso == null)
            return;
        if (_agiu && !_uso.Habilidade.Imediata)
            _recargaGolpe = _recargaTotal = _uso.Execucao.Recuperacao;
        if (IsInstanceValid(_marcaDoUso))
            ApagaMarca();
        _marcaDoUso = null;
        ApagaConjuro();
        if (_uso.Habilidade.DeFlechas && !_agiu)
            LargaMira();
        if (_areaAtiva != null)
            _areaAtiva.Jogador.Passo = 1f;
        _partida?.Encerrar(_uso);
        _uso = null;
    }

    // ---- Quem está ao alcance ----

    /*  Do mais próximo ao mais distante, começando por quem está para onde o jogador anda:
        cercado, ele escolhe por onde abrir caminho. Vale também para o golpe comum */
    private List<Inimigo2D> Preferidos(float alcance)
    {
        var eu = _areaAtiva.Jogador;
        return _areaAtiva.Inimigos
            .Where(i => eu.Position.DistanceTo(i.Position) <= alcance)
            .OrderBy(i => NoRumo(i) ? 0 : 1)
            .ThenBy(i => eu.Position.DistanceSquaredTo(i.Position))
            .ToList();
    }

    private bool NoRumo(Inimigo2D i)
    {
        var rumo = _areaAtiva.Jogador.DirecaoPedida;
        return rumo == Vector2.Zero || (i.Position - _areaAtiva.Jogador.Position).Normalized().Dot(rumo) > 0.5f;
    }

    // Para onde a lança pega mais gente, entre os do lado preferido
    private Inimigo2D MelhorLinha(float alcance, float largura)
    {
        var eu = _areaAtiva.Jogador.Position;
        var perto = Preferidos(alcance).Where(Avista).ToList();
        if (perto.Any(NoRumo))
            perto.RemoveAll(i => !NoRumo(i));
        return perto.MaxBy(a => _areaAtiva.Inimigos.Count(i => NaLinha(i, eu, (a.Position - eu).Normalized(), alcance, largura))); // empate: o primeiro
    }

    // O corpo encosta na faixa
    private static bool NaLinha(Inimigo2D i, Vector2 de, Vector2 rumo, float alcance, float largura) =>
        Geometry2D.GetClosestPointToSegment(i.Position, de, de + rumo * alcance).DistanceTo(i.Position) <= largura / 2f + i.Raio
        && (i.Position - de).Dot(rumo) > 0f;

    // Nenhuma parede no meio
    protected bool Avista(Inimigo2D i) =>
        !Camadas.Raio(this, _areaAtiva.Jogador.GlobalPosition, i.GlobalPosition, Camadas.Cenario, false, out _);

    // Quem a habilidade toca agora: o corpo encosta na área desenhada, sem parede no meio
    private List<Inimigo2D> AlvosDoUso()
    {
        var eu = _areaAtiva.Jogador.Position;
        float alcance = Pixels(_uso.Execucao.Alcance), largura = Pixels(_uso.Execucao.Largura);
        if (_uso.Habilidade.Forma == Forma.Alvo)
        {
            // Ele pode ter recuado um passo; caído ou longe, o corte seguinte vai no próximo
            if (_alvoDoUso == null || !_areaAtiva.Inimigos.Contains(_alvoDoUso) || eu.DistanceTo(_alvoDoUso.Position) > alcance * 1.25f)
                _alvoDoUso = Preferidos(alcance).FirstOrDefault(Avista);
            if (_alvoDoUso == null)
                return new List<Inimigo2D>();
            _rumoDoUso = (_alvoDoUso.Position - eu).Normalized();
        }
        bool Toca(Inimigo2D i) => _uso.Habilidade.Forma switch
        {
            Forma.Alvo => i == _alvoDoUso,
            Forma.Si => false,
            Forma.Linha => NaLinha(i, eu, _rumoDoUso, alcance, largura),
            Forma.Passagem => Geometry2D.GetClosestPointToSegment(i.Position, _origemDoUso, eu).DistanceTo(i.Position) <= largura / 2f + i.Raio,
            _ => eu.DistanceTo(i.Position) - i.Raio <= alcance,
        };
        return _areaAtiva.Inimigos.Where(Toca).Where(Avista)
            .OrderBy(i => eu.DistanceSquaredTo(i.Position)).ToList();
    }

    // ---- Aprender e escolher ----

    private void Aprende(Habilidade h)
    {
        int antes = _partida.Jogador.Habilidades.Count;
        bool primeira = _partida.Jogador.Habilidades.All(id => Mundo.HabilidadePorID(id).Mana > 0); // a primeira que gasta fôlego
        _painelLoja.Resposta = string.Concat(Pede(() => _partida.Aprender(h))).Trim();
        bool aprendeu = _partida.Jogador.Habilidades.Count > antes;
        Som.Toca(this, aprendeu ? "quest" : "negado", -8f);
        if (!aprendeu)
            return;
        int vaga = Enumerable.Range(0, Jogador.AtalhosPorArma).FirstOrDefault(v => _partida.Jogador.NoAtalho(h.Arma ?? _partida.ArmaSelecionada.Tipo, v) == h, -1);
        _painelLoja.Resposta += vaga >= 0 ? $" Tecla {Controles.Texto(AcaoDoAtalho(vaga))}{(h.Arma is { } tipo && tipo != _partida.ArmaSelecionada.Tipo ? $", com {Partida.NomeDoTipo(tipo)} na mão" : "")}."
            : $" Os dois atalhos estão ocupados: escolha na tela de habilidades ({Controles.Texto("abrir_habilidades")}).";
        if (h.Mana > 0 && _partida.Jogador.Habilidades.Count(id => Mundo.HabilidadePorID(id).Mana > 0) == 1)
            _mensagens.AdicionaMensagem("Feitiços gastam mana. Lutando, ela não volta sozinha: os dardos do cajado, que não gastam nada, devolvem um pouco ao acertar. Em paz, volta em segundos.\n");
        else if (primeira)
            _mensagens.AdicionaMensagem($"Habilidades gastam fôlego: ele volta com o tempo, e mais depressa acertando golpes. {Controles.Texto("abrir_habilidades")} mostra as que você sabe.\n");
    }

    private void DefineAtalho(TipoDeArma tipo, int vaga, Habilidade h)
    {
        Som.Toca(this, _partida.DefinirAtalho(tipo, vaga, h) ? "vestir" : "negado", -8f);
        AtualizaInterface();
    }
}
