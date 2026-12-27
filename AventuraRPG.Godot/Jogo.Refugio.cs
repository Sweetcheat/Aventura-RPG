using System.Linq;
using Godot;
using Motor;

/* Cair, acordar e dormir: a apresentação do refúgio. O que acontece (penalidade,
   cura, repovoamento, bônus) é tudo da Partida. */
public partial class Jogo
{
    private TelaMorte _telaMorte;
    private PainelAbrigo _painelAbrigo;

    // A arena experimental mede lutas em sequência: lá, cair só troca o Local
    protected virtual bool ApresentaMorte => true;

    /*  O Motor já derrubou, cobrou e levou o jogador ao refúgio, uma vez só. A
        cena da luta fica parada na tela enquanto escurece; até a volta, é uma
        transição: nada se move, e nenhuma tecla do jogo vale. */
    private void Cai(Morte morte, int levelAntes, int concluidasAntes)
    {
        _golpePedido = _habilidadePedida = 0;
        AfrouxaCorda();
        if (!ApresentaMorte)
        {
            // Sai do _PhysicsProcess do inimigo: liberar a área agora seria inseguro
            CallDeferred(nameof(Acorda));
            return;
        }
        FechaTudo();
        _emTransicao = true;
        AtualizaPausa();
        _camadaInterface.Visible = false; // ela já diria a vida de quem acordou
        // Os inimigos se apagam: o corpo no chão não fica escondido entre eles
        _areaAtiva.Jogador.ZIndex = 3;
        _areaAtiva.Jogador.Cai(this);
        foreach (var inimigo in _areaAtiva.Inimigos)
            CreateTween().TweenProperty(inimigo, "modulate:a", 0.2f, 0.4);
        Som.Toca(this, "queda", -5f);
        _telaMorte.Conta(_partida.Jogador.Nome, morte, Acorda, () =>
        {
            FimDaTransicao();
            // Acordar também é chegar: uma quest pode se concluir ali
            if (_partida.Jogador.Quests.Count(q => q.Completado) > concluidasAntes)
                Som.Toca(this, "quest", -4f);
            ApresentaNivel(levelAntes);
        });
    }

    // Uma área nova, junto à cama, mesmo que a queda tenha sido no próprio Local
    private void Acorda()
    {
        if (_partida == null)
            return; // chamada adiada, já na tela de título
        RetiraArea();
        _spawnDestino = null;
        _recargaGolpe = 0;
        _acordaNaCama = true;
        AtualizaInterface();
        _acordaNaCama = false;
        _camadaInterface.Visible = true;
    }

    private bool _acordaNaCama;

    private void CriaAbrigo(Control raiz)
    {
        _painelAbrigo = new PainelAbrigo { Visible = false };
        _painelAbrigo.Dormir += Dorme;
        _painelAbrigo.Refugio += () =>
        {
            Pede(_partida.DefinirRefugio);
            Som.Toca(this, "selo", -8f);
            Avisa($"Seu refúgio agora é: {_partida.Refugio.Nome}");
        };
        _painelAbrigo.Salvar += () => PedeSalvar();
        _painelAbrigo.Sair += FechaPainelAberto;
        raiz.AddChild(_painelAbrigo);
    }

    private void AbreAbrigo()
    {
        AlternaPainel(_painelAbrigo);
        _painelAbrigo.Reinicia();
    }

    private void Dorme()
    {
        if (_partida.ImpedeDormir is { } impede)
        {
            Avisa(impede, true);
            Som.Toca(this, "negado", -8f);
            return;
        }
        FechaPainelAberto();
        Transicao(() =>
        {
            Pede(_partida.Dormir);
            Som.Toca(this, "descanso", -8f);
            Avisa($"Você dormiu bem: +{Jogador.BonusDoDescanso}% de experiência em combate");
        });
    }

    // O que a tecla E faz numa saída: seguir, abrir o atalho ou nada
    private string DicaDaSaida(SaidaLocal saida)
    {
        string destino = saida.Destino.Nome;
        return _partida.TrancaDaqui(saida.Destino) != null ? $"Destrancar o atalho: {destino}"
            : _partida.Bloqueio(saida.Destino)?.Tranca != null ? $"Atalho trancado do outro lado: {destino}"
            : "Ir para " + destino;
    }
}
