using System;
using System.Linq;
using Godot;
using Motor;

/*  O escudo no mundo (Fase 22-A.1): a tecla, para onde ele está virado, por onde cada golpe
    chega e o que se vê e se ouve. Se ele está de pé, quanto segura e quanto custa é do Motor
    (Partida.Escudo).
    Segurar a tecla ergue o escudo para o lado em que se anda; parado, para a ameaça mais
    próxima. Dali em diante quem o vira são as teclas de mover, e mais ninguém. */
public partial class Jogo
{
    private const float DistanciaDaAmeaca = 180f;
    private bool _seguravaEscudo, _viraParaAmeaca;

    // Com o escudo a postos, segurar o ataque não golpeia: só um toque novo sai da guarda
    private bool SegurandoEscudo => _partida.Jogador.Escudo != null && _partida.Ruptura <= 0 && Input.IsActionPressed("bloquear");

    // A cada passo de física, antes de qualquer golpe
    private void CorreEscudo()
    {
        var eu = _areaAtiva.Jogador;
        bool segura = Input.IsActionPressed("bloquear");
        // Ao apertar, e ao sair de uma esquiva; mas só quando ele de fato se ergue
        _viraParaAmeaca = segura && (_viraParaAmeaca || !_seguravaEscudo || eu.Esquivando);
        _seguravaEscudo = segura;
        _partida.SeguraEscudo(segura && eu.PodeGolpear); // quem rola ou avança não o tem à frente
        if (_viraParaAmeaca && _partida.EscudoErguido)
        {
            _viraParaAmeaca = false;
            if (eu.DirecaoPedida == Vector2.Zero && Ameaca() is { } ameaca)
                eu.Encara(ameaca.Position - eu.Position);
        }

        var escudo = _partida.Jogador.Escudo;
        bool erguido = _partida.EscudoErguido;
        if (erguido && !eu.EmGuarda)
            Som.Toca(this, "erguer", -14f, 0.06f);
        eu.MostraGuarda(erguido ? escudo : null, (float)Math.Min(1, _partida.Folego));
        _cinta.MostraEscudo(_partida);
    }

    // Quem está para golpear; se ninguém, quem está mais perto
    private Inimigo2D Ameaca()
    {
        var eu = _areaAtiva.Jogador.Position;
        return _areaAtiva.Inimigos.Where(i => i.Percebeu && i.Position.DistanceTo(eu) <= DistanciaDaAmeaca)
            .OrderBy(i => i.Avisando ? 0 : 1).ThenBy(i => i.Position.DistanceSquaredTo(eu)).FirstOrDefault();
    }

    // Por onde o golpe chega, medido agora: rumo é do jogador para a origem dele
    private Chegada Chega(Vector2 rumo, bool bloqueavel = true) =>
        new(Mathf.RadToDeg(Mathf.Abs(_areaAtiva.Jogador.Frente.AngleTo(rumo))), bloqueavel);

    // O que o escudo fez com o golpe que acaba de chegar. Verdadeiro: segurou algum
    protected virtual bool MostraDefesa(Defesa defesa, Vector2 origem, int dano)
    {
        var eu = _areaAtiva.Jogador;
        float zoom = eu.ZoomCamera;
        if (defesa.Desfecho is Desfecho.PeloFlanco or Desfecho.NaoSeBloqueia)
        {
            Efeitos.Defendeu(_areaAtiva, eu.Position, defesa.Desfecho == Desfecho.PeloFlanco ? "pelo flanco" : "não se bloqueia", Estilo.Dano, zoom);
            return false;
        }
        bool rompeu = defesa.Desfecho == Desfecho.Rompeu;
        var rumo = origem == eu.Position ? eu.Frente : (origem - eu.Position).Normalized();
        var onde = eu.Position + new Vector2(0, -12) + rumo * 14f;
        if (defesa.Natureza == Natureza.Magico)
        {
            Som.Toca(this, "bloqueio_magico", -7f, 0.05f);
            if (!ApresentaOutro(Momento.BloqueioMagico, eu.Position, rumo, defesa.Seguro))
                Efeitos.Respingo(_areaAtiva, onde, new Color("b9e2ff"));
        }
        else if (!ApresentaOutro(Momento.Bloqueio, eu.Position, rumo, defesa.Seguro))
            Efeitos.Faiscas(_areaAtiva, onde, rumo);
        Som.Toca(this, _partida.Jogador.Escudo?.Material switch { Motor.Material.Metal => "bloqueio_metal", Motor.Material.Vidro => "bloqueio_vidro", _ => "bloqueio_madeira" }, defesa.Seguro >= 10 ? -3f : -8f, 0.06f);
        eu.SenteOBloqueio(rumo, rompeu);
        if (rompeu)
        {
            Som.Toca(this, "guarda_rompida", -3f);
            Efeitos.Defendeu(_areaAtiva, eu.Position, "guarda rompida", Estilo.Dano, zoom);
        }
        else
            Efeitos.Segurou(_areaAtiva, eu.Position, defesa.Seguro, zoom);
        if (dano > 0)
            Efeitos.DanoSofrido(_areaAtiva, eu.Position, eu.Position, dano, zoom); // sem o risco: ele diria que passou por ali
        return true;
    }
}
