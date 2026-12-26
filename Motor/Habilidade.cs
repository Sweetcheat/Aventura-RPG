namespace Motor
{
    // O jeito de lutar de uma arma: diz que habilidades servem nela. Uma espada nova é do
    // tipo Espada e já aproveita todas as da Espada. O número vai para o save (atalhos):
    // nunca reaproveitar um
    public enum TipoDeArma { Nenhum = 0, Espada = 1, Porrete = 2, Faca = 3, Lanca = 4, Martelo = 5, Arco = 6, Cajado = 7 }

    // Onde a habilidade age. Quem está dentro é a apresentação que diz (o espaço é dela)
    public enum Forma
    {
        EmVolta,  // um círculo em torno do jogador
        Alvo,     // um inimigo só, à frente
        Linha,    // uma faixa reta à frente
        Passagem, // o caminho de um avanço do próprio jogador
        Guarda,   // ninguém: espera o golpe que vier
        Tiro,     // uma flecha, que atravessa tantos quantos são os Alvos
        Leque,    // várias flechas abertas à frente, tantas quantos são os Cortes
        Si,       // ninguém: age em quem a usa
    }

    /*  Uma habilidade ativa: só dados, iguais para todos. O que ela vira nas mãos de um
        personagem (dano, área, cortes) é Jogador.Com; usar, acertar e recarregar são da
        Partida (Partida.Habilidades.cs). O dano parte sempre do golpe da arma, e por isso
        os atributos, a armadura e o crítico já contam.
        Habilidade nova: uma entrada em Mundo.Habilidades.cs e quem a ensina; se age de um
        jeito que ainda não existe, uma propriedade aqui e quem a lê.
        Distâncias: 1 é o alcance de uma espada. Tempos: segundos. */
    public class Habilidade
    {
        public int ID { get; }
        public string Nome { get; }
        // O que faz, e quando vale a pena
        public string Descricao { get; }
        public string Quando { get; init; }
        // Nulo: com qualquer arma, e mesmo sem nenhuma
        public TipoDeArma? Arma { get; init; }
        public Forma Forma { get; init; }
        // De graça, se é a primeira que se aprende (os feitiços, não: Partida.PrecoDe)
        public int Preco { get; init; }

        // ---- O que custa ----
        public int Custo { get; init; } = 1;      // cargas de fôlego
        public int Mana { get; init; }            // os feitiços gastam mana, e nenhum fôlego
        public double Recarga { get; init; }
        // Preparo: ainda dá para desistir esquivando. Duração: a dos cortes, do avanço ou da
        // guarda. Recuperação: até o próximo golpe. O ritmo do personagem encurta o
        // preparo e a recuperação, como faz com os golpes
        public double Preparo { get; init; }
        public double Duracao { get; init; }
        public double Recuperacao { get; init; }
        // Não é um golpe: não espera a recarga da arma, nem a encurta
        public bool Imediata { get; init; }
        // Quanto se anda durante ela (1 = o passo normal)
        public double Passo { get; init; } = 1;

        // ---- O que alcança ----
        public double Alcance { get; init; } = 1; // com arma, multiplica o alcance dela
        public double Largura { get; init; }      // da Linha, da Passagem e do Tiro (0 = a da arma)
        public int Guia { get; init; }            // do Tiro: como em ArmaADistancia
        public int Alvos { get; init; } = 1;
        // Das flechas: quanto o leque se abre (graus) e quanto correm mais que as comuns
        public double Abertura { get; init; }
        public double Velocidade { get; init; } = 1;
        public bool DeFlechas => Forma is Forma.Tiro or Forma.Leque;

        // ---- O que causa ----
        public int Dano { get; init; }            // % do golpe da arma, em cada corte
        public int Cortes { get; init; } = 1;
        public int DanoEmAberto { get; init; }    // % a mais em quem está tonto ou atordoado
        public int DanoPorAlvo { get; init; }     // % a mais por inimigo além do primeiro
        public double Atordoa { get; init; }
        public bool Interrompe { get; init; }     // a flecha: quem preparava um tiro o perde
        public double Empurra { get; init; }      // 1 = o golpe de um Porrete
        public double Firmeza { get; init; }      // por quanto tempo se sofre menos dano...
        public int Apara { get; init; }           // ...e quanto (%)
        public double Absorve { get; init; }      // uma barreira: tanto dano...
        public double TempoDaBarreira { get; init; } // ...durante este tempo
        // Fôlego de volta: por inimigo derrubado ou, na Guarda, pelo primeiro golpe aparado
        public double Devolve { get; init; }

        // ---- O que o atributo faz crescer, por ponto acima do inicial ----
        public Atributo Atributo { get; init; }
        public int AlcancePorPonto { get; init; }      // %
        public double AtordoaPorPonto { get; init; }
        public int AparaPorPonto { get; init; }        // %
        public double AbsorvePorPonto { get; init; }
        public int PontosPorCorte { get; init; }       // a cada tantos, um corte a mais
        // O que isso quer dizer, em palavras
        public string Sinergia { get; init; }

        public Habilidade(int id, string nome, string descricao)
        {
            ID = id;
            Nome = nome;
            Descricao = descricao;
        }

        public bool Serve(TipoDeArma tipo) => Arma == null || Arma == tipo;
    }

    // Uma habilidade nas mãos de alguém: os números de verdade
    public record Execucao(int Percentual, int DanoMinimo, int DanoMaximo, int Cortes, int Alvos, double Alcance, double Largura,
        double Preparo, double Duracao, double Recuperacao, double Atordoa, int Apara, int Absorve);

    // Um inimigo alcançado. Aberto: a apresentação o vê sem defesa (o Lobo que trombou, o
    // Oco de braços caídos); o atordoado o Motor já conhece
    public readonly record struct Alvo(Monstro Monstro, bool Aberto = false);

    /*  Uma habilidade em curso, do começo ao fim: com que arma começou e quantos cortes
        ainda deve. Só a Partida a cria, e só a última vale. */
    public class UsoDeHabilidade
    {
        public Habilidade Habilidade { get; }
        public Arma Arma { get; }
        public Execucao Execucao { get; }
        public int Restam { get; internal set; }

        internal UsoDeHabilidade(Habilidade habilidade, Arma arma, Execucao execucao)
        {
            Habilidade = habilidade;
            Arma = arma;
            Execucao = execucao;
            Restam = execucao.Cortes;
        }
    }
}
