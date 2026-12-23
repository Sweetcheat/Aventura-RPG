using System;
using System.Collections.Generic;

namespace Motor
{
    /*  O bloqueio (Fase 22-A.1). A apresentação diz se a tecla está segura e por onde cada
        golpe chega; se o escudo está de pé, o que ele segura e quanto custa é daqui.
        Ele gasta o mesmo fôlego das habilidades, que não volta enquanto está erguido: parar
        golpes tem fim, e quem só se defende fica sem o resto.
        Nada disto vai para o save: carregar, morrer ou viajar começa de escudo baixo. */
    public partial class Partida
    {
        // Segundos sem poder erguê-lo depois de a guarda se romper. Anda, golpeia e esquiva
        public const double DuracaoDaRuptura = 2;
        // Do dano sorteado, isto sempre passa pelo escudo (%), por mais que a armadura e o
        // Brado ajudem
        public const int PassaPeloEscudo = 15;

        private bool _seguraEscudo;
        // O próprio golpe o tira da frente: há quanto tempo foi, e quanto pedia o escudo de então.
        // Quem troca de conjunto espera pelo mais lento dos dois
        private double _desdeGolpe = double.PositiveInfinity, _aberturaDoGolpe;
        private bool GuardaAberta => _desdeGolpe < Math.Max(_aberturaDoGolpe, Jogador.Escudo?.Abertura ?? 0);

        public double Ruptura { get; private set; }
        public Defesa UltimaDefesa { get; private set; }

        // Por que ele não está (ou não ficaria) erguido agora; nulo = pode
        public string ImpedeEscudo =>
            Jogador.Escudo == null ? Jogador.Arma.DuasMaos ? "A arma ocupa as duas mãos." : "Sem escudo neste conjunto."
            : Ruptura > 0 ? "Guarda rompida."
            : GuardaAberta || EmUso != null ? "No meio de um golpe."
            : null;
        public bool EscudoErguido => _seguraEscudo && ImpedeEscudo == null;

        // A cada passo: a tecla está segura (e quem a segura não está rolando)
        public void SeguraEscudo(bool segura) => _seguraEscudo = segura;

        // Todo golpe do jogador abre a guarda, acerte ou não: chama-se também no vazio
        public void AbreGuarda() => (_desdeGolpe, _aberturaDoGolpe) = (0, Jogador.Escudo?.Abertura ?? 0);

        private void PassaTempoDoEscudo(double segundos)
        {
            Ruptura = Math.Max(0, Ruptura - segundos);
            _desdeGolpe += segundos;
        }

        private void BaixaEscudo()
        {
            _seguraEscudo = false;
            Ruptura = 0;
            _desdeGolpe = double.PositiveInfinity;
            UltimaDefesa = null;
        }

        // Quanto o escudo erguido tira deste dano (já descontada a armadura)
        private int SeguraNoEscudo(int dano, Natureza natureza, Chegada? chegada)
        {
            UltimaDefesa = null;
            if (!EscudoErguido || chegada is not { } por)
                return 0;
            if (!por.Bloqueavel || !Jogador.Escudo.Cobre(por.Angulo))
            {
                UltimaDefesa = new Defesa(por.Bloqueavel ? Desfecho.PeloFlanco : Desfecho.NaoSeBloqueia, 0, natureza);
                return 0;
            }
            var (seguro, custo, rompe) = Jogador.Escudo.Segura(dano, natureza, Folego);
            Folego -= custo;
            if (rompe)
                Ruptura = DuracaoDaRuptura;
            UltimaDefesa = new Defesa(rompe ? Desfecho.Rompeu : Desfecho.Segurou, seguro, natureza);
            return seguro;
        }
    }
}
