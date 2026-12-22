using System;


namespace Motor
{
    // Sorteios do jogo. Por padrão, imprevisíveis (Random.Shared, que também
    // serve a várias threads)
    public static class GeradorNumeroAleatorio
    {
        private static Random _sorteio = Random.Shared;

        // Com uma semente, a mesma sequência se repete (arena experimental e
        // testes); nulo volta ao normal. Semeado, usar numa thread só
        public static void Semear(int? semente) =>
            _sorteio = semente is { } s ? new Random(s) : Random.Shared;

        // CORREÇÃO: valorMaximo + 1 para que o valor máximo seja inclusivo.
        // Random.Next(min, max) é exclusivo no max, então sem o +1 o dano máximo nunca seria atingido.
        public static int NumeroEntre(int valorMinimo, int valorMaximo)
        {
            if (valorMinimo > valorMaximo)
                throw new ArgumentOutOfRangeException("valorMinimo", "O valor mínimo não pode ser maior que o valor máximo.");

            return _sorteio.Next(valorMinimo, valorMaximo + 1);
        }
    }
}
