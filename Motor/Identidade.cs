using System;
using System.Linq;
using System.Text;

namespace Motor
{
    // Quem o jogador escolheu ser. Só a apresentação a consulta: nenhuma regra
    // pergunta por ela. O número vai para o save: nunca reaproveitar um
    public enum Aparencia { Masculina = 0, Feminina = 1 }

    // As regras do nome: o que se pode escrever e como fica guardado
    public static class Identidade
    {
        public const int TamanhoMaximo = 16;

        // As letras que a fonte do jogo sabe desenhar, além de A a Z
        private const string Acentuadas = "áàâãéêíóôõúüçñ";

        // De quem ainda não tem nome: as aventuras de antes da versão 5
        public static string NomePadrao(Aparencia aparencia) => aparencia == Aparencia.Feminina ? "Aventureira" : "Aventureiro";

        public static bool Letra(char c) => char.IsAsciiLetter(c) || Acentuadas.Contains(char.ToLowerInvariant(c));
        private static bool Permitido(char c) => Letra(c) || char.IsAsciiDigit(c) || c is ' ' or '-' or '\'';

        // O texto só com o que um nome aceita (acentos soltos se juntam às letras)
        public static string Filtra(string texto)
        {
            // Primeiro sai o que não serve: Normalize lança exceção com caracteres inválidos
            var limpo = (texto ?? "").Select(c => char.IsWhiteSpace(c) ? ' ' : c == '’' ? '\'' : c).Where(c => Permitido(c) || c is >= '\u0300' and <= '\u036F');
            return string.Concat(string.Concat(limpo).Normalize(NormalizationForm.FormC).Where(Permitido));
        }

        // Como o nome fica guardado: filtrado, com espaços repetidos virando um e o
        // excesso cortado. Pode sobrar vazio
        public static string Limpa(string texto)
        {
            string nome = string.Join(' ', Filtra(texto).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return nome.Length <= TamanhoMaximo ? nome : nome[..TamanhoMaximo].TrimEnd();
        }

        // Por que o texto não serve de nome (nulo = serve, como Limpa o devolve)
        public static string Problema(string texto)
        {
            string nome = Limpa(texto);
            return nome == "" ? "Escreva um nome."
                : !Letra(nome[0]) ? "O nome precisa começar com uma letra."
                : null;
        }
    }
}
