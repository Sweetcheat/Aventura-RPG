using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  As habilidades (Fase 19-C). Cada uma responde a uma situação; nenhuma é só um golpe
        mais forte. Os números e as medições estão em BALANCEAMENTO.md. */
    public static partial class Mundo
    {
        // Vão para o save: nunca reaproveitar um número
        public const int HABILIDADE_ID_CORTE_GIRATORIO     = 1;
        public const int HABILIDADE_ID_REVIDE              = 2;
        public const int HABILIDADE_ID_PANCADA_ATORDOANTE  = 3;
        public const int HABILIDADE_ID_SEQUENCIA_DE_CORTES = 4;
        public const int HABILIDADE_ID_PASSO_CORTANTE      = 5;
        public const int HABILIDADE_ID_ESTOCADA            = 6;
        public const int HABILIDADE_ID_BADALADA            = 7;
        public const int HABILIDADE_ID_BRADO               = 8;
        public const int HABILIDADE_ID_LEQUE               = 9;
        public const int HABILIDADE_ID_FLECHA_PERFURANTE   = 10;
        public const int HABILIDADE_ID_ORBE_ARCANO         = 11;
        public const int HABILIDADE_ID_PULSO_ARCANO        = 12;
        public const int HABILIDADE_ID_BARREIRA_ARCANA     = 13;

        // Na ordem em que a tela as mostra
        public static readonly List<Habilidade> Habilidades = new List<Habilidade>
        {
            new Habilidade(HABILIDADE_ID_CORTE_GIRATORIO, "Corte giratório", "Um giro completo, que corta todos em volta.")
            {
                Quando = "Num cerco. Contra um só, o golpe comum rende o mesmo.",
                Arma = TipoDeArma.Espada, Forma = Forma.EmVolta, Alcance = 1.25, Alvos = 10,
                Dano = 130, Empurra = 1.4, Preparo = 0.1, Duracao = 0.25, Recuperacao = 0.45, Recarga = 4, Passo = 0.6,
                Atributo = Atributo.Agilidade, AlcancePorPonto = 1, Sinergia = "Agilidade: +1% de alcance por ponto", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_REVIDE, "Revide", "Por um instante, apara qualquer golpe, de qualquer lado. Quem golpeou de perto recebe o troco e fica atordoado.")
            {
                Quando = "No fim do aviso de um inimigo. Aparar devolve o fôlego; errar a hora, não.",
                Arma = TipoDeArma.Espada, Forma = Forma.Guarda, Alvos = 1, Imediata = true,
                Dano = 200, Empurra = 0.6, Atordoa = 1.0, Duracao = 0.5, Recarga = 4, Passo = 0.4, Devolve = 1,
                Atributo = Atributo.Forca, AtordoaPorPonto = 0.05, Sinergia = "Força: +0,05 s de atordoamento por ponto", Preco = 60,
            },
            new Habilidade(HABILIDADE_ID_PANCADA_ATORDOANTE, "Pancada atordoante", "Todo o peso num inimigo só: interrompe o que ele fazia e o deixa atordoado.")
            {
                Quando = "Contra um inimigo perigoso, durante o aviso dele. Os grandes se recuperam antes.",
                Arma = TipoDeArma.Porrete, Forma = Forma.Alvo, Alcance = 1.15, Alvos = 1,
                Dano = 170, Empurra = 0.6, Atordoa = 1.8, Preparo = 0.25, Recuperacao = 0.9, Recarga = 5, Passo = 0.5,
                Atributo = Atributo.Forca, AtordoaPorPonto = 0.06, Sinergia = "Força: +0,06 s de atordoamento por ponto", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_SEQUENCIA_DE_CORTES, "Sequência de cortes", "Vários cortes seguidos no mesmo inimigo, cada um com a sua chance de crítico. Quem está tonto ou atordoado sofre muito mais.")
            {
                Quando = "Numa abertura: o Lobo que passou direto, o Oco de braços caídos, quem você atordoou.",
                Arma = TipoDeArma.Faca, Forma = Forma.Alvo, Alcance = 1.15, Alvos = 1,
                Dano = 65, Cortes = 4, DanoEmAberto = 60, Preparo = 0.05, Duracao = 0.5, Recuperacao = 0.35, Recarga = 5, Passo = 0.45,
                Atributo = Atributo.Agilidade, PontosPorCorte = 5, Sinergia = "Agilidade: um corte a mais a cada 5 pontos", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_PASSO_CORTANTE, "Passo cortante", "Um avanço através dos inimigos, que corta todos no caminho. Cada um que cai devolve meio fôlego.")
            {
                Quando = "Para sair de um cerco cortando, ou para alcançar quem atira. Não protege como a esquiva.",
                Arma = TipoDeArma.Faca, Forma = Forma.Passagem, Alcance = 2.2, Largura = 0.9, Alvos = 10,
                Dano = 120, Empurra = 0.3, Preparo = 0.05, Duracao = 0.18, Recuperacao = 0.3, Recarga = 3, Devolve = 0.5,
                Atributo = Atributo.Agilidade, AlcancePorPonto = 1, Sinergia = "Agilidade: +1% de distância por ponto", Preco = 60,
            },
            new Habilidade(HABILIDADE_ID_ESTOCADA, "Estocada perfurante", "A lança atravessa todos os que estiverem em linha. Quanto mais inimigos, mais dano em cada um.")
            {
                Quando = "Num corredor, ou depois de recuar até que eles se alinhem.",
                Arma = TipoDeArma.Lanca, Forma = Forma.Linha, Alcance = 1.9, Largura = 0.55, Alvos = 10,
                Dano = 130, DanoPorAlvo = 20, Empurra = 1.2, Preparo = 0.25, Recuperacao = 0.65, Recarga = 4, Passo = 0.35,
                Atributo = Atributo.Forca, AlcancePorPonto = 1, Sinergia = "Força: +1% de alcance por ponto", Preco = 60,
            },
            new Habilidade(HABILIDADE_ID_BADALADA, "Badalada", "O martelo desce no chão com tudo. Fere, afasta e atordoa quem estiver em volta.")
            {
                Quando = "No meio de um grupo, no respiro entre dois ataques: o preparo é longo.",
                Arma = TipoDeArma.Martelo, Forma = Forma.EmVolta, Alcance = 1.6, Alvos = 14, Custo = 2,
                Dano = 100, Empurra = 2.2, Atordoa = 0.8, Preparo = 0.6, Recuperacao = 0.9, Recarga = 7, Passo = 0.35,
                Atributo = Atributo.Forca, AlcancePorPonto = 2, Sinergia = "Força: +2% de alcance por ponto", Preco = 60,
            },
            new Habilidade(HABILIDADE_ID_BRADO, "Brado", "Um grito que interrompe e empurra todos em volta, sem ferir. Por 4 segundos, você sofre menos dano.")
            {
                Quando = "Quando vários avisam ao mesmo tempo e não há para onde sair.",
                Forma = Forma.EmVolta, Alcance = 1.7, Alvos = 30, Imediata = true,
                Empurra = 2.8, Atordoa = 0.5, Firmeza = 4, Apara = 25, Duracao = 0.15, Recarga = 10, Passo = 0.6,
                Atributo = Atributo.Vigor, AparaPorPonto = 2, Sinergia = "Vigor: -2% de dano sofrido por ponto", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_LEQUE, "Leque de flechas", "Várias flechas de uma vez, abertas à frente. Cada inimigo só é ferido por uma delas.")
            {
                Quando = "Contra vários que vêm juntos, de não muito longe. Contra um só, o tiro comum rende o mesmo.",
                Arma = TipoDeArma.Arco, Forma = Forma.Leque, Alcance = 0.75, Alvos = 1, Abertura = 60,
                Dano = 130, Cortes = 3, Empurra = 1.4, Preparo = 0.3, Recuperacao = 0.5, Recarga = 5, Passo = 0.5,
                Atributo = Atributo.Agilidade, PontosPorCorte = 5, Sinergia = "Agilidade: uma flecha a mais a cada 5 pontos", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_FLECHA_PERFURANTE, "Flecha perfurante", "Uma flecha pesada, que atravessa até quatro inimigos e corta o tiro que algum deles preparava. O cenário ainda a detém.")
            {
                Quando = "Contra quem atira de longe, durante o aviso dele, ou quando vários se alinham. O preparo é longo.",
                Arma = TipoDeArma.Arco, Forma = Forma.Tiro, Alcance = 1.1, Alvos = 4, Velocidade = 1.4,
                Dano = 190, Interrompe = true, Empurra = 1.2, Preparo = 0.6, Recuperacao = 0.6, Recarga = 5, Passo = 0.35,
                Atributo = Atributo.Agilidade, AlcancePorPonto = 1, Sinergia = "Agilidade: +1% de alcance por ponto", Preco = 60,
            },
            // Os feitiços: gastam mana, e nenhum fôlego
            new Habilidade(HABILIDADE_ID_ORBE_ARCANO, "Orbe arcano", "Uma esfera lenta e pesada, que gasta tudo no primeiro inimigo que tocar. Voa reta: não procura ninguém, como faz o dardo.")
            {
                Quando = "Contra um inimigo que vale a mana, com ele vindo na sua direção. O preparo prende os pés.",
                Arma = TipoDeArma.Cajado, Forma = Forma.Tiro, Alcance = 1.1, Alvos = 1, Velocidade = 0.85, Largura = 0.5, Custo = 0, Mana = 10,
                Dano = 260, Empurra = 1.6, Preparo = 0.5, Recuperacao = 0.5, Recarga = 4, Passo = 0.45,
                Atributo = Atributo.Inteligencia, AlcancePorPonto = 1, Sinergia = "Inteligência: +1% de alcance por ponto",
            },
            new Habilidade(HABILIDADE_ID_PULSO_ARCANO, "Pulso arcano", "Uma onda que sai de você e atinge todos em volta: fere, afasta e atordoa por um instante.")
            {
                Quando = "Quando chegam perto demais. Contra um só, o orbe rende mais.",
                Arma = TipoDeArma.Cajado, Forma = Forma.EmVolta, Alcance = 1.7, Alvos = 14, Custo = 0, Mana = 14,
                Dano = 130, Empurra = 2.6, Atordoa = 0.4, Preparo = 0.35, Recuperacao = 0.55, Recarga = 7, Passo = 0.5,
                Atributo = Atributo.Inteligencia, AtordoaPorPonto = 0.02, Sinergia = "Inteligência: +0,02 s de atordoamento por ponto", Preco = 30,
            },
            new Habilidade(HABILIDADE_ID_BARREIRA_ARCANA, "Barreira arcana", "Uma casca de luz à sua volta, que absorve o dano até se gastar ou se apagar. Continua com você se trocar de arma.")
            {
                Quando = "Antes do golpe que você não vai conseguir evitar. Não apara nem devolve nada: compra tempo.",
                Arma = TipoDeArma.Cajado, Forma = Forma.Si, Imediata = true, Custo = 0, Mana = 12,
                Absorve = 12, TempoDaBarreira = 6, Duracao = 0.15, Recarga = 14, Passo = 0.8,
                Atributo = Atributo.Inteligencia, AbsorvePorPonto = 1.5, Sinergia = "Inteligência: +1,5 de dano absorvido por ponto", Preco = 60,
            },
        };

        public static Habilidade HabilidadePorID(int id) // a cada passo, para cada atalho: sem criar nada
        {
            foreach (var h in Habilidades)
                if (h.ID == id)
                    return h;
            return null;
        }

        // Quem ensina o quê: perto de onde vai servir. A alquimista, os feitiços; o capitão, antes da mata; Tomé, para
        // o que se acha na Estrada
        private static void ColoqueMestres()
        {
            LocalPorID(LOCAL_ID_CABANA_DOS_ALQUIMISTAS).Loja.Ensina =
                new[] { HABILIDADE_ID_ORBE_ARCANO, HABILIDADE_ID_PULSO_ARCANO, HABILIDADE_ID_BARREIRA_ARCANA }.Select(HabilidadePorID).ToList();
            LocalPorID(LOCAL_ID_POSTO_DE_GUARDA).Loja = new Loja("Capitão da guarda", new List<Item>(), false, false)
            {
                Ensina = new[] { HABILIDADE_ID_CORTE_GIRATORIO, HABILIDADE_ID_PANCADA_ATORDOANTE, HABILIDADE_ID_SEQUENCIA_DE_CORTES, HABILIDADE_ID_LEQUE, HABILIDADE_ID_BRADO }.Select(HabilidadePorID).ToList(),
            };
            LocalPorID(LOCAL_ID_POUSO_DA_LEGUA).Loja.Ensina =
                new[] { HABILIDADE_ID_REVIDE, HABILIDADE_ID_PASSO_CORTANTE, HABILIDADE_ID_ESTOCADA, HABILIDADE_ID_BADALADA, HABILIDADE_ID_FLECHA_PERFURANTE }.Select(HabilidadePorID).ToList();
        }
    }
}
