using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  Fabricação (Fase 21-B). Fabricar confere tudo no inventário de verdade, na hora do pedido,
        e só depois gasta e entrega: ou acontece inteiro, ou nada muda. O que a tela mostra vem
        das mesmas perguntas (ImpedeFabricar), mas não decide nada. */
    public partial class Partida
    {
        public const int MaximoPorVez = 99;

        public bool Conhece(Receita receita) => Jogador.Fez(receita.Oficina.FeitoDoArtesao);
        // Conhecida, mas ainda falta algo que não é material
        public bool Fechada(Receita receita) => receita.FeitoExigido != 0 && !Jogador.Fez(receita.FeitoExigido);
        public IEnumerable<Receita> ReceitasConhecidas => Mundo.Receitas.Where(Conhece);

        // Quantas vezes o que ele tem livre e o ouro dariam para fazê-la agora
        public int VezesPossiveis(Receita receita)
        {
            if (Fechada(receita) || EhEquipamento(receita.Resultado) && Jogador.Tem(receita.Resultado))
                return 0;
            int vezes = EhEquipamento(receita.Resultado) ? 1 : MaximoPorVez;
            if (receita.Preco > 0)
                vezes = Math.Min(vezes, Jogador.Ouro / receita.Preco);
            return receita.Ingredientes.Aggregate(vezes, (v, i) => Math.Min(v, Jogador.QuantidadeLivre(i.Detalhes) / i.Quantidade));
        }

        // Por que não dá (nulo = dá), para mostrar e para recusar
        public string ImpedeFabricar(Receita receita, int vezes = 1)
        {
            if (receita == null || !Mundo.Receitas.Contains(receita) || !Conhece(receita) || Jogador.LocalAtual?.Lojas.Any(l => l.Oficina == receita.Oficina) != true)
                return "Isso não se faz aqui.";
            if (vezes < 1 || vezes > (EhEquipamento(receita.Resultado) ? 1 : MaximoPorVez))
                return "Quantidade inválida.";
            if (Fechada(receita))
                return receita.Aviso;
            if (EhEquipamento(receita.Resultado) && Jogador.Tem(receita.Resultado))
                return $"Você já tem: {receita.Resultado.Nome}.";
            var faltam = receita.Ingredientes.Select(i => (i.Detalhes, Falta: i.Quantidade * vezes - Jogador.QuantidadeLivre(i.Detalhes))).Where(f => f.Falta > 0)
                .Select(f => $"{f.Falta} {(f.Falta == 1 ? f.Detalhes.Nome : f.Detalhes.NomePlural)}").ToList();
            if (faltam.Count > 0)
                return $"Falta: {string.Join(", ", faltam)}.";
            return Jogador.Ouro < receita.Preco * vezes ? $"Ouro insuficiente: o trabalho custa {receita.Preco * vezes}." : null;
        }

        /*  Fabrica a receita tantas vezes. Um pedido, uma fabricação: repetir o pedido só
            repete se ainda houver com quê. */
        public List<string> Fabricar(Receita receita, int vezes = 1)
        {
            if (ImpedeFabricar(receita, vezes) is { } impede)
                return new List<string> { impede + Environment.NewLine };

            foreach (var ingrediente in receita.Ingredientes)
                Jogador.Gasta(ingrediente.Detalhes, ingrediente.Quantidade * vezes);
            Jogador.Ouro -= receita.Preco * vezes;
            int total = receita.Rende * vezes;
            var mensagens = new List<string> { $"{receita.Oficina.Artesao} entrega: {(total == 1 ? "" : $"{total} ")}{(total == 1 ? receita.Resultado.Nome : receita.Resultado.NomePlural)} ({receita.Preco * vezes} de ouro).{Environment.NewLine}" };
            for (int i = 0; i < total; i++)
                Recebe(receita.Resultado, mensagens);
            return mensagens;
        }

        // De quem se tira este item, e onde, pelos lugares em que ele já esteve
        public string OndeObter(Item item)
        {
            var fontes = Mundo.Monstros.Where(m => !m.Unico && m.LootTable.Any(l => l.Detalhes.ID == item.ID))
                .Select(m => (m.Nome, Onde: Mundo.Locais.Where(l => Jogador.Visitados.Contains(l.ID) && l.MonstrosVivosAqui.Any(v => v.ID == m.ID)).Select(l => l.Nome).ToList()))
                .Where(f => f.Onde.Count > 0).Select(f => $"{f.Nome} ({string.Join(", ", f.Onde)})").ToList();
            return fontes.Count > 0 ? string.Join("; ", fontes) : "De algo que você ainda não encontrou";
        }
    }
}
