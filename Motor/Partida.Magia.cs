using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  A mana e o que só a magia usa (Fase 22-B.1). Aprender, usar, recarregar e desistir são os
        mesmos das habilidades (Partida.Habilidades); o projétil, o das flechas (Partida.Arco).
        O fôlego volta sozinho, mesmo lutando; a mana, não. Numa luta ela é a que se trouxe, mais o
        que os dardos do cajado devolvem ao acertar e o que se bebe. Em paz, volta em segundos:
        cada luta começa inteira. Por que assim: BALANCEAMENTO.md. */
    public partial class Partida
    {
        // Parte da mana natural (a do nível, sem a Inteligência) que volta por segundo, em paz
        public const double ManaPorSegundoEmPaz = 0.12;
        // O mesmo, em combate, e o que devolve cada segundo de dardos que acertam. Só a arena os
        // muda, para comparar os modelos
        public double ManaPorSegundoEmCombate { get; set; } = 0;
        public double ManaPorSegundoGolpeando { get; set; } = 0.03;

        private double _mana;
        public double Mana
        {
            get => _mana;
            set => _mana = Math.Clamp(double.IsNaN(value) ? 0 : value, 0, Jogador.ManaMaxima);
        }

        // Quem tem um cajado num dos conjuntos vê a barra de mana e o que ela paga
        public bool UsaMagia => Jogador.Inventario.Any(ii => ii.Lugar != null && ii.Detalhes is Cajado);

        private void PassaTempoDaMagia(double segundos, bool emLuta)
        {
            Mana += Jogador.ManaNatural * (emLuta ? ManaPorSegundoEmCombate : ManaPorSegundoEmPaz) * segundos;
            RecargaDaPocaoDeMana = Math.Max(0, RecargaDaPocaoDeMana - segundos);
            TempoDaBarreira = Math.Max(0, TempoDaBarreira - segundos);
            if (TempoDaBarreira <= 0)
                Barreira = 0;
        }

        // ---- A Barreira arcana ----

        // Quanto dano ela ainda absorve, e por quanto tempo. É a última defesa: só recebe o que
        // passou da armadura, do escudo e do Brado
        public int Barreira { get; private set; }
        public double TempoDaBarreira { get; private set; }

        private void DesfazBarreira() => (Barreira, TempoDaBarreira) = (0, 0);

        private int AbsorveNaBarreira(int dano)
        {
            int absorvido = Math.Min(Barreira, dano);
            Barreira -= absorvido;
            if (Barreira == 0)
                TempoDaBarreira = 0;
            return absorvido;
        }

        // ---- Poções de mana ----

        // Uma espera só para todas as de mana, qualquer que seja a tecla; a das de cura é outra
        public double EsperaDaPocaoDeMana { get; set; } = 10;
        public double RecargaDaPocaoDeMana { get; private set; }

        // Como a de cura: cheia, sem nenhuma ou cedo demais, nada se gasta
        public List<string> UsarPocao(PocaoMana pocao)
        {
            var mensagens = new List<string>();
            var item = Jogador.Inventario.FirstOrDefault(ii => ii.Detalhes.ID == pocao.ID && ii.Quantidade > 0);
            if (Mana >= Jogador.ManaMaxima)
                mensagens.Add($"Sua mana já está cheia; a {pocao.Nome} não foi utilizada.{Environment.NewLine}");
            else if (item == null)
                mensagens.Add($"Você não tem uma {pocao.Nome} para usar.{Environment.NewLine}");
            else if (RecargaDaPocaoDeMana > 0)
                mensagens.Add($"Ainda é cedo para outra poção de mana: espere {Math.Ceiling(RecargaDaPocaoDeMana)} s.{Environment.NewLine}");
            else
            {
                Mana += Jogador.ManaCom(pocao);
                item.Quantidade--;
                RecargaDaPocaoDeMana = EsperaDaPocaoDeMana;
                mensagens.Add($"Você bebeu uma {pocao.Nome}{Environment.NewLine}");
            }
            return mensagens;
        }

        // Quem ganha a primeira a encontra na vaga em que nunca mexeu, se houver: a tecla já serve.
        // Uma vaga que o jogador escolheu, ou esvaziou, não se toca
        private void PreparaVagaDeMana(Item item)
        {
            if (item is PocaoMana && Array.IndexOf(Jogador.Consumiveis, Jogador.NuncaMexida) is var livre and >= 0
                && !Jogador.Consumiveis.Any(id => Mundo.ItemPorID(id) is PocaoMana))
                Jogador.Consumiveis[livre] = item.ID;
        }
    }
}
