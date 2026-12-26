using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  As vagas de consumível (Fase 20-B): o que cada tecla usa. A vaga guarda só a escolha:
        os itens continuam na mochila, e por isso pôr, tirar ou trocar nunca gasta nem cria
        nada. Acabado o item, a escolha fica, à espera do próximo. */
    public partial class Partida
    {
        // O que há na vaga: 0 (vazia), Jogador.MelhorCura ou o ID do consumível
        public int EscolhaDaVaga(int vaga) => VagaIntocada(vaga) ? 0 : Jogador.Consumiveis[vaga];
        // Vazia, e o jogador nunca mexeu nela
        public bool VagaIntocada(int vaga) => Jogador.Consumiveis[vaga] == Jogador.NuncaMexida;

        // O que a tecla usaria agora (nulo = vaga vazia)
        public Consumivel ConsumivelDaVaga(int vaga) => EscolhaDaVaga(vaga) switch
        {
            Jogador.MelhorCura => PocaoIndicada ?? (Consumivel)Mundo.ItemPorID(Mundo.ITEM_ID_POCAO_DE_CURA),
            var id => Mundo.ItemPorID(id) as Consumivel,
        };

        public int Quantidade(Item item) => Jogador.Inventario.Where(ii => ii.Detalhes.ID == item.ID).Sum(ii => ii.Quantidade);

        // Só entra o que ele tem. Se a escolha já estava na outra vaga, as duas trocam. Vazia por
        // este caminho é uma escolha como as outras: fica vazia até ele dizer o contrário
        public bool DefinirConsumivel(int vaga, int escolha)
        {
            if (vaga is < 0 or >= Jogador.VagasDeConsumivel || escolha < Jogador.MelhorCura)
                return false;
            int antes = escolha == 0 ? -1 : Array.IndexOf(Jogador.Consumiveis, escolha);
            if (antes < 0 && escolha is not (0 or Jogador.MelhorCura) && !(Mundo.ItemPorID(escolha) is Consumivel item && Quantidade(item) > 0))
                return false;
            if (antes >= 0)
                Jogador.Consumiveis[antes] = EscolhaDaVaga(vaga);
            Jogador.Consumiveis[vaga] = escolha;
            return true;
        }

        public List<string> UsarConsumivel(Consumivel item) => item switch
        {
            PocaoCura pocao => UsarPocao(pocao),
            PocaoMana pocao => UsarPocao(pocao),
            _ => throw new ArgumentException($"{item.Nome}: ninguém disse o que faz."),
        };

        // Quanto falta para poder usá-lo, e a espera inteira. As poções de cura dividem uma
        // só; as de mana, outra; uma categoria nova pode ter a sua, ou nenhuma
        public double RecargaDe(Consumivel item) => item switch { PocaoCura => RecargaDaPocao, PocaoMana => RecargaDaPocaoDeMana, _ => 0 };
        public double EsperaDe(Consumivel item) => item switch { PocaoCura => EsperaDaPocao, PocaoMana => EsperaDaPocaoDeMana, _ => 0 };
    }
}
