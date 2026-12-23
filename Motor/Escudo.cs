using System;

namespace Motor
{
    // De que é feito um dano: o escudo segura melhor o que tem corpo
    public enum Natureza { Fisico, Magico }

    // O que se ouve e se vê quando ele segura um golpe
    public enum Material { Madeira, Metal, Vidro }

    /*  O que vai na outra mão, com uma arma de uma mão só. Parado, não vale nada: só protege
        erguido (Partida.Escudo), e só do lado para onde está virado.
        Escudo novo: um item no Mundo com estes números, três vistas em escudos.txt e uma
        linha no Boneco, e o ícone em itens.txt. */
    public class Escudo : Armadura
    {
        // Quanto do golpe ele segura (%), do que passou pela armadura
        public int Fisico { get; init; }
        public int Magico { get; init; }
        // A abertura do lado protegido, em graus (metade para cada lado da frente)
        public int Angulo { get; init; } = 120;
        // Pontos de dano que uma carga de fôlego segura
        public int Sustento { get; init; }
        // Fração do passo normal com ele erguido
        public double Passo { get; init; } = 0.55;
        // Segundos até ele voltar à frente depois de um golpe de quem o usa
        public double Abertura { get; init; } = 0.35;
        public Material Material { get; init; }

        public Escudo(int id, string nome, string nomePlural, int preco = 0) : base(id, nome, nomePlural, 0, 0, 0, preco) => Slot = Slot.MaoSecundaria;

        public int Contra(Natureza natureza) => natureza == Natureza.Magico ? Magico : Fisico;

        // O golpe vem do lado protegido? A borda ainda é dele
        public bool Cobre(double angulo) => Math.Abs(angulo) <= Angulo / 2.0 + 0.001;

        // Nem o golpe mais fraco se segura de graça
        public const double CustoMinimo = 0.1;

        /*  Quanto ele segura deste dano com este fôlego, e quanto gasta. Sem fôlego para o
            golpe inteiro, segura o que der, e a guarda se rompe. */
        public (int Seguro, double Custo, bool Rompe) Segura(int dano, Natureza natureza, double folego)
        {
            int seguro = (int)Math.Round(dano * Contra(natureza) / 100.0);
            double custo = Math.Max(CustoMinimo, seguro / (double)Sustento);
            return custo <= folego + 1e-9 ? (seguro, custo, false)
                : (Math.Min(seguro, (int)(folego * Sustento + 1e-9)), folego, true);
        }
    }

    /*  Por onde um golpe chega, visto por quem o recebe, no instante em que chega: quem mede é
        a apresentação. Angulo: entre a frente dele e a origem do golpe, em graus (0 = de
        frente, 180 = pelas costas). Bloqueavel: falso para o que vem de cima ou de baixo. */
    public readonly record struct Chegada(double Angulo, bool Bloqueavel = true);

    public enum Desfecho { Segurou, Rompeu, PeloFlanco, NaoSeBloqueia }

    // O que o escudo erguido fez com o último golpe. Um objeto novo a cada vez, para a
    // apresentação notar cada um
    public record Defesa(Desfecho Desfecho, int Seguro, Natureza Natureza);
}
