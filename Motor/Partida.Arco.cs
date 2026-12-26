using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  As flechas do jogador (Fase 22-A.2) e, pelas mesmas regras, os dardos e orbes dos
        cajados (22-B.1). A apresentação puxa a corda, mira e diz quem cada
        flecha encontrou; se ela ainda vale, quanto fere e a quem é daqui.
        A munição é infinita: nenhuma flecha comum se compra, se recolhe ou acaba. */
    public partial class Partida
    {
        private readonly List<Flecha> _flechas = new List<Flecha>();
        public int FlechasNoAr => _flechas.Count;

        /*  A corda se solta: uma flecha com os números deste instante. Nula se o que está em uso
            não é um arco nem um cajado. É um golpe como os outros: abre a guarda de quem trocar para o escudo. */
        public Flecha SoltarFlecha()
        {
            if (ArmaSelecionada is not ArmaADistancia arco)
                return null;
            AbreGuarda();
            var flecha = Solta(arco, null, arco.Alcance, arco.Velocidade, arco.Largura, arco.Guia, arco.AlvosMaximos, 100, new HashSet<Monstro>());
            if (arco is Cajado)
                flecha.Mana = Jogador.ManaNatural * ManaPorSegundoGolpeando * Jogador.IntervaloCom(arco) * (100 + Jogador.Retorno) / 100;
            else
                flecha.Folego = FolegoPorSegundoGolpeando * Jogador.IntervaloCom(arco);
            return flecha;
        }

        /*  As flechas de uma habilidade, uma vez por uso. As de um Leque dividem os feridos:
            juntas, acertam vários, mas nunca o mesmo duas vezes. */
        public List<Flecha> SoltarFlechas(UsoDeHabilidade uso)
        {
            var flechas = new List<Flecha>();
            if (!Vale(uso) || uso.Restam <= 0 || !uso.Habilidade.DeFlechas || uso.Arma is not ArmaADistancia arco)
                return flechas;
            uso.Restam = 0;
            var (h, e, feridos) = (uso.Habilidade, uso.Execucao, new HashSet<Monstro>());
            for (int i = 0; i < e.Cortes; i++)
                flechas.Add(Solta(arco, h, e.Alcance, arco.Velocidade * h.Velocidade, h.Largura > 0 ? h.Largura : arco.Largura, h.Guia, e.Alvos, e.Percentual, feridos));
            return flechas;
        }

        private Flecha Solta(ArmaADistancia arco, Habilidade h, double alcance, double velocidade, double largura, int guia, int alvos, int percentual, HashSet<Monstro> feridos)
        {
            var (minimo, maximo) = Jogador.DanoCom(arco);
            var flecha = new Flecha(arco, h, alcance, velocidade, largura, alvos)
                { DanoMinimo = minimo, DanoMaximo = maximo, Critico = Jogador.CriticoCom(arco), Percentual = percentual, Feridos = feridos, Guia = guia };
            _flechas.Add(flecha);
            return flecha;
        }

        // Esta flecha feriria este inimigo? Falso: passa por ele
        public bool Fere(Flecha flecha, Monstro monstro) =>
            _flechas.Contains(flecha) && MonstrosAtuais.Contains(monstro) && !flecha.Feridos.Contains(monstro);

        /*  A flecha encontrou este inimigo. Sem efeito se ela já não vale ou se ele já foi
            ferido por ela; ao ferir o último que podia, acaba (Restam 0). */
        public List<string> AcertoDaFlecha(Flecha flecha, Monstro monstro)
        {
            _golpes = new List<Golpe>();
            var mensagens = new List<string>();
            if (!Fere(flecha, monstro))
                return mensagens;
            flecha.Feridos.Add(monstro);
            if (--flecha.Restam <= 0)
                _flechas.Remove(flecha);
            GolpeiaMonstro(monstro, flecha.DanoMinimo, flecha.DanoMaximo, flecha.Critico, mensagens, flecha.Percentual, flecha.Arma.TipoDeDano);
            // Acertar devolve o fôlego, como com as outras armas (ou a mana); errar, não
            Folego += flecha.Folego;
            Mana += flecha.Mana;
            flecha.Folego = flecha.Mana = 0;
            return mensagens;
        }

        // Bateu no cenário ou chegou ao fim do alcance
        public void FlechaPerdida(Flecha flecha) => _flechas.Remove(flecha);

        // Mudou-se de lugar, caiu-se ou carregou-se: nada do que voava existe mais
        private void LimpaDisparos()
        {
            _disparos.Clear();
            _flechas.Clear();
        }
    }
}
