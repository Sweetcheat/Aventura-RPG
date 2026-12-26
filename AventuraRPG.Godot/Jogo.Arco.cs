using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Motor;

/*  O arco no mundo (Fase 22-A.2): a mira, a puxada, o tiro e a recuperação. Quanto cada parte
    dura, quanto a flecha fere e a quem é do Motor (ArmaADistancia, Partida.Arco); o caminho
    dela é da Flecha2D. O cajado (22-B.1) segue o mesmo gesto, e solta um dardo no lugar dela.

    Atacar puxa a corda e solta assim que ela chega ao fim; segurar repete, como com toda arma.
    Segurar a tecla de bloquear puxa e espera: a flecha só sai com um toque no ataque. Até sair,
    esquivar, trocar de arma, usar uma habilidade ou ser ferido desfaz tudo, sem flecha. Depois
    dela, a recuperação corre como a de qualquer golpe, e trocar de arma não a encurta.

    A mira: com o mouse, o cursor, sem ajuda nenhuma. Com o teclado, um inimigo à vista, para o
    lado em que se anda, e o mesmo até a flecha sair; sem ninguém, em frente. A linha mostra por
    onde ela vai passar e em que vai bater. */
public partial class Jogo
{
    private const float PassoDepoisDoTiro = 0.5f;
    private const ulong MemoriaDoMouse = 2500; // ms: mexido há menos que isso, é com ele que se mira

    protected bool _puxando;
    protected double _puxada;          // há quanto tempo a corda se move
    private bool _soltaNoFim;          // o ataque foi pedido: sai assim que puder
    protected Vector2 _rumoDaMira;
    private Inimigo2D _alvoDaMira;     // só do teclado
    protected bool _miraComMouse;
    private ulong _mouseMexido;
    private bool _depoisDoTiro;        // a recuperação em curso é a de uma flecha
    private Node2D _linhaDaMira;
    // Onde está o cursor, no mundo (os testes e a arena, sem janela, põem o seu)
    protected Func<Vector2> _cursor;

    private bool Mirando => _puxando || _uso is { Habilidade.DeFlechas: true } && !_agiu;

    // Quem mira: o último aparelho usado. A tecla de atacar não tira a mira de um mouse em uso
    private void NotaAparelho(InputEvent evento)
    {
        if (evento is InputEventMouseMotion { Relative: var passo } && passo.LengthSquared() > 1f)
        {
            _mouseMexido = Time.GetTicksMsec();
            _miraComMouse = true;
        }
        else if (evento is InputEventMouseButton { Pressed: true })
            _miraComMouse = true;
        else if (!Mirando && new[] { "atacar", "bloquear", AcaoDoAtalho(0), AcaoDoAtalho(1) }.Any(a => evento.IsActionPressed(a)))
            _miraComMouse = _mouseMexido > 0 && Time.GetTicksMsec() - _mouseMexido < MemoriaDoMouse;
    }

    // A cada passo de física, com um arco ou um cajado na mão, no lugar do golpe
    private void CorreArco(ArmaADistancia arco, double delta)
    {
        var eu = _areaAtiva.Jogador;
        if (_uso != null || !eu.PodeGolpear)
        {
            AfrouxaCorda();
            _depoisDoTiro &= _uso == null; // a recuperação seguinte é a da habilidade
            return;
        }
        if (_recargaGolpe > 0)
        {
            if (_depoisDoTiro)
                eu.PassoDoArco = PassoDepoisDoTiro;
            return;
        }
        _depoisDoTiro = false;

        bool espera = Input.IsActionPressed(Controles.Bloquear);
        if (_golpePedido > 0 || Input.IsActionPressed(Controles.Atacar) && !espera)
            _soltaNoFim = true;
        _golpePedido = 0;
        if (!espera && !_soltaNoFim)
        {
            AfrouxaCorda();
            return;
        }
        if (!_puxando)
        {
            _puxando = true;
            _puxada = 0;
            ComecaMira(Pixels(arco.Alcance));
            Som.Toca(this, arco is Cajado ? "conjurar" : "puxar", arco is Cajado ? -17f : -13f, 0.06f);
        }
        double total = _partida.Jogador.PuxadaCom(arco);
        _puxada += delta;
        eu.PassoDoArco = (float)arco.Passo;
        SegueMira(Pixels(arco.Alcance), (float)Math.Min(1, _puxada / total), arco.ID, new[] { 0f }, arco.Largura);
        if (_puxada >= total && _soltaNoFim)
            Atira(arco);
    }

    private void Atira(ArmaADistancia arco)
    {
        var flecha = _partida.SoltarFlecha();
        double resta = _partida.Jogador.IntervaloCom(arco) - _partida.Jogador.PuxadaCom(arco);
        AfrouxaCorda();
        _recargaGolpe = _recargaTotal = resta;
        _depoisDoTiro = true;
        _areaAtiva.Jogador.PassoDoArco = PassoDepoisDoTiro;
        _areaAtiva.Jogador.MostraTiro(_rumoDaMira, arco.ID);
        Som.Toca(this, arco is Cajado ? "dardo" : "flecha", -9f, 0.08f);
        PoeEmVoo(flecha, _rumoDaMira, 140f * (float)arco.Intervalo * 0.8f);
    }

    protected virtual void PoeEmVoo(Flecha flecha, Vector2 rumo, float empurrao)
    {
        if (flecha == null)
            return;
        var area = _areaAtiva;
        area.AddChild(new Flecha2D(flecha, area.Jogador.Position, rumo, Pixels(flecha.Alcance), Pixels(flecha.Velocidade), Pixels(flecha.Largura) / 2f)
        {
            AoEncontrar = (f, inimigo) =>
            {
                if (_emTransicao || area != _areaAtiva || _partida?.Fere(f.Flecha, inimigo.Monstro) != true)
                    return false;
                bool arcano = f.Flecha.Arma.TipoDeDano == TipoDeDano.Arcano;
                Apresenta(!arcano ? Momento.Flecha : f.Flecha.Habilidade == null ? Momento.Dardo : Momento.Orbe, inimigo.Position, f.Direcao);
                Som.Toca(this, !arcano ? "flecha_corpo" : f.Flecha.Habilidade == null ? "dardo_corpo" : "orbe_corpo", -9f, 0.1f);
                ApresentaGolpe(new List<Inimigo2D> { inimigo }, () => _partida.AcertoDaFlecha(f.Flecha, inimigo.Monstro), empurrao, daFlecha: f);
                AoAcertarFlecha(f);
                return true;
            },
            AoSePerder = f => _partida?.FlechaPerdida(f.Flecha),
        });
    }

    // (a arena conta os acertos)
    protected virtual void AoAcertarFlecha(Flecha2D flecha) { }

    // Desiste do tiro, sem flecha e sem custo
    private void AfrouxaCorda()
    {
        _soltaNoFim = false;
        if (!_puxando)
            return;
        _puxando = false;
        _puxada = 0;
        LargaMira();
    }

    // Um golpe sofrido tira a corda dos dedos, menos com um arco firme
    private void SacodeCorda()
    {
        if (_puxando && _partida.ArmaSelecionada is not ArmaADistancia { Firme: true })
            AfrouxaCorda();
    }

    // ---- A mira ----

    private void ComecaMira(float alcance)
    {
        var eu = _areaAtiva.Jogador;
        _rumoDaMira = eu.Frente;
        _alvoDaMira = null;
        AtualizaMira(alcance);
    }

    private void LargaMira()
    {
        _alvoDaMira = null;
        if (_linhaDaMira != null && IsInstanceValid(_linhaDaMira))
            _linhaDaMira.QueueFree();
        _linhaDaMira = null;
        if (_areaAtiva == null)
            return;
        _areaAtiva.Jogador.LargaMira();
    }

    private void AtualizaMira(float alcance)
    {
        var eu = _areaAtiva.Jogador;
        if (_miraComMouse)
        {
            // O cursor aponta para a flecha, que voa acima do chão
            var ate = (_cursor?.Invoke() ?? _areaAtiva.GetGlobalMousePosition()) + new Vector2(0, Flecha2D.Altura) - eu.Position;
            if (ate.Length() > 8f)
                _rumoDaMira = ate.Normalized();
            _alvoDaMira = null;
            return;
        }
        bool Serve(Inimigo2D i) => i != null && _areaAtiva.Inimigos.Contains(i) && eu.Position.DistanceTo(i.Position) <= alcance + i.Raio && Avista(i);
        if (!Serve(_alvoDaMira) || !NoRumo(_alvoDaMira) && Preferidos(alcance).Any(i => i.Percebeu && NoRumo(i) && Avista(i)))
            // Quem já vem para a luta, do lado em que se anda; depois, qualquer um; por fim, quem ainda não viu nada
            _alvoDaMira = Preferidos(alcance).Where(Avista).OrderBy(i => i.Percebeu || i.Ferido ? 0 : 1).FirstOrDefault();
        if (_alvoDaMira != null)
            _rumoDaMira = (_alvoDaMira.Position - eu.Position).Normalized();
        else if (eu.DirecaoPedida != Vector2.Zero)
            _rumoDaMira = eu.DirecaoPedida;
        if (_rumoDaMira == Vector2.Zero)
            _rumoDaMira = eu.Direcao; // um sobre o outro
    }

    // Vira o corpo e redesenha a linha: por onde cada flecha passaria se saísse agora
    private void SegueMira(float alcance, float andamento, int arcoId, float[] desvios, double grossura)
    {
        AtualizaMira(alcance);
        var eu = _areaAtiva.Jogador;
        eu.Mira(_rumoDaMira, arcoId);
        if (_linhaDaMira == null || !IsInstanceValid(_linhaDaMira) || _linhaDaMira.GetChildCount() != desvios.Length * 2)
        {
            if (_linhaDaMira != null && IsInstanceValid(_linhaDaMira))
                _linhaDaMira.QueueFree();
            eu.AddChild(_linhaDaMira = Efeitos.Mira(desvios.Length));
        }
        for (int i = 0; i < desvios.Length; i++)
        {
            var rumo = _rumoDaMira.Rotated(desvios[i]);
            var (ate, _, quem) = Flecha2D.Varre(_areaAtiva, eu.Position, eu.Position, eu.Position + rumo * alcance, Pixels(grossura) / 2f);
            var fim = quem.Count > 0 ? quem[0].Onde : ate;
            float longe = Mathf.Max(18f, eu.Position.DistanceTo(fim));
            var linha = _linhaDaMira.GetChild<Line2D>(i * 2);
            linha.Points = new[] { rumo * 16f, rumo * longe };
            linha.DefaultColor = andamento >= 1f ? new Color(Estilo.Latao, 0.85f) : new Color(Estilo.Pergaminho, 0.15f + 0.35f * andamento);
            // Um anel em quem está no caminho
            var anel = _linhaDaMira.GetChild<Line2D>(i * 2 + 1);
            anel.Visible = quem.Count > 0;
            if (quem.Count > 0)
            {
                anel.Position = quem[0].Inimigo.Position - eu.Position + new Vector2(0, Flecha2D.Altura + 4f);
                anel.Scale = Vector2.One * (quem[0].Inimigo.Raio / 11f);
                anel.DefaultColor = new Color(Estilo.Latao, 0.35f + 0.5f * andamento);
            }
        }
    }

    // ---- As habilidades de flecha ----

    // Uma vai sempre reta; as outras se abrem para os dois lados
    private static float[] Leque(int flechas, double abertura)
    {
        float passo = Mathf.DegToRad((float)abertura) / Math.Max(1, flechas / 2 * 2);
        return Enumerable.Range(0, flechas).Select(i => (i + 1) / 2 * (i % 2 == 0 ? -passo : passo)).ToArray();
    }

    private void SoltaFlechas()
    {
        var eu = _areaAtiva.Jogador;
        var h = _uso.Habilidade;
        LargaMira();
        eu.MostraTiro(_rumoDaMira, _uso.Arma.ID);
        var flechas = _partida.SoltarFlechas(_uso);
        var desvios = Leque(flechas.Count, h.Abertura);
        for (int i = 0; i < flechas.Count; i++)
            PoeEmVoo(flechas[i], _rumoDaMira.Rotated(desvios[i]), 140f * (float)h.Empurra);
        if (h.Alvos > 1 || h.Mana > 0)
            eu.Treme(0.5f);
    }
}
