using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    public class Jogador : SerVivo
    {
        public int Ouro { get; set; }
        public int PontosExperiencia { get; set; }

        public const int VidaInicial = 50;
        public const int AtributoInicial = 5;
        public const int PontosPorLevel = 3;
        public const int VidaPorLevel = 5;
        public const int VidaPorVigor = 5;
        public const int RitmoPorAgilidade = 2;    // % de golpes por segundo
        public const int CriticoPorAgilidade = 1;  // % de chance
        private const int CriticoBase = 5;
        // A Inteligência dá mana e força aos cajados e feitiços, e mais nada: o que a mana volta e
        // o que as poções devolvem contam só o level
        public const int ManaInicial = 30;
        public const int ManaPorLevel = 1;
        public const int ManaPorInteligencia = 2;

        public const int ExperienciaMaxima = 1_000_000; // level 200: o cálculo não estoura, e o save aceita

        // Experiência total em que o level começa: cada level custa 50 a mais
        // que o anterior (50, 100, 150...)
        public static int ExperienciaParaLevel(int level) => 25 * level * (level - 1);

        // O level não é guardado: é a inversa de ExperienciaParaLevel
        public int Level => (int)((25 + Math.Sqrt(625 + 100L * PontosExperiencia)) / 50);

        // ---- Atributos e estatísticas derivadas ----

        public int Forca { get; set; } = AtributoInicial;
        public int Agilidade { get; set; } = AtributoInicial;
        public int Vigor { get; set; } = AtributoInicial;
        public int Inteligencia { get; set; } = AtributoInicial;

        // Pontos ainda não distribuídos: derivados do level, não guardados
        public int PontosDisponiveis => (Level - 1) * PontosPorLevel - PontosDistribuidos;
        public int PontosDistribuidos => Forca + Agilidade + Vigor + Inteligencia - 4 * AtributoInicial;

        // Os pontos mais o que as joias em uso dão: é o que vale na luta
        public int ForcaTotal => Forca + Soma(p => p.Forca);
        public int AgilidadeTotal => Agilidade + Soma(p => p.Agilidade);
        public int VigorTotal => Vigor + Soma(p => p.Vigor);
        public int InteligenciaTotal => Inteligencia + Soma(p => p.Inteligencia);
        // Quanto as poções curam a mais (%)
        public int Cura => Soma(p => p.Cura);
        // Quanta vida a poção devolve a este jogador: só o level e a Cura a mudam, e não o Vigor
        public int CuraCom(PocaoCura pocao) => (int)Math.Ceiling(VidaNatural * pocao.PorcentagemCura * (100L + Cura) / 10000.0);

        // A base e o que o level dá: a vida que todos do mesmo level têm. É a conta das poções
        public int VidaNatural => VidaMaxima + (Level - 1) * VidaPorLevel;

        // O Vigor e as peças somam por cima
        public int VidaMaximaEfetiva =>
            VidaNatural + (VigorTotal - AtributoInicial) * VidaPorVigor + Soma(p => p.Vida);

        // Como a vida: a natural é a do level, e a conta das poções e do que volta com o tempo
        public int ManaNatural => ManaInicial + (Level - 1) * ManaPorLevel;
        public int ManaMaxima => ManaNatural + (InteligenciaTotal - AtributoInicial) * ManaPorInteligencia + Soma(p => p.Mana);
        public int ManaCom(PocaoMana pocao) => (int)Math.Ceiling(ManaNatural * pocao.PorcentagemMana / 100.0);

        // Quanto os feitiços ferem a mais com esta arma: o cajado e o que ele veste se somam, e não se
        // multiplicam. Sem cajado, nada (%)
        public int FeiticoCom(Arma arma) => arma is Cajado cajado ? cajado.Feitico + Soma(p => p.Feitico) : 0;
        // Quanto a mais os dardos devolvem de mana (%), e a proteção só contra som e luz
        public int Retorno => Soma(p => p.Retorno);
        public int Resguardo => Soma(p => p.Resguardo);

        // Dano de um golpe, já com os atributos (antes do crítico)
        public (int Minimo, int Maximo) DanoCom(Arma arma)
        {
            double escala = 1 + (arma.EscalaForca * ForcaTotal + arma.EscalaAgilidade * AgilidadeTotal + arma.EscalaInteligencia * InteligenciaTotal) / 100.0;
            return ((int)Math.Round(arma.DanoMinimo * escala), (int)Math.Round(arma.DanoMaximo * escala));
        }

        // Segundos entre golpes
        public double IntervaloCom(Arma arma) => arma.Intervalo / (1 + (RitmoPorAgilidade * AgilidadeTotal + Soma(p => p.Ritmo)) / 100.0);

        // A parte dele em que se puxa a corda, ou se conjura; o resto é a recuperação
        public double PuxadaCom(ArmaADistancia arco) => IntervaloCom(arco) * arco.Puxada / arco.Intervalo;

        // Chance de crítico (em %)
        public int CriticoCom(Arma arma) => Math.Min(100, CriticoBase + CriticoPorAgilidade * AgilidadeTotal + arma.BonusCritico + Soma(p => p.Critico));

        // Dano médio por segundo contra um alvo, contando o crítico (dano x2)
        public double DanoPorSegundoCom(Arma arma)
        {
            var (minimo, maximo) = DanoCom(arma);
            return (minimo + maximo) / 2.0 * (1 + CriticoCom(arma) / 100.0) / IntervaloCom(arma);
        }

        // ---- Habilidades: quem ensina e usa é a Partida ----

        public const int AtalhosPorArma = 2;
        private readonly SortedSet<int> _habilidades = new SortedSet<int>();
        public IReadOnlyCollection<int> Habilidades => _habilidades;
        public bool Sabe(Habilidade h) => _habilidades.Contains(h.ID);

        // Os atalhos são de cada tipo de arma, onde quer que ela esteja: trocar a arma de
        // conjunto não os desarruma. 0 = vazio
        private readonly Dictionary<TipoDeArma, int[]> _atalhos = new Dictionary<TipoDeArma, int[]>();
        internal int[] Atalhos(TipoDeArma tipo) => _atalhos.TryGetValue(tipo, out var vagas) ? vagas : _atalhos[tipo] = new int[AtalhosPorArma];
        public Habilidade NoAtalho(TipoDeArma tipo, int vaga) => Mundo.HabilidadePorID(Atalhos(tipo)[vaga]);

        public void Aprende(Habilidade h)
        {
            if (!_habilidades.Add(h.ID))
                return;
            foreach (var tipo in Enum.GetValues<TipoDeArma>().Where(h.Serve))
                if (Array.IndexOf(Atalhos(tipo), 0) is var livre and >= 0)
                    Atalhos(tipo)[livre] = h.ID;
        }

        internal void EsqueceHabilidades()
        {
            _habilidades.Clear();
            _atalhos.Clear();
        }

        // ---- As vagas de consumível: o que cada uma quer dizer é da Partida ----

        public const int VagasDeConsumivel = 2;
        // A poção de cura que melhor servir na hora (Partida.PocaoIndicada)
        public const int MelhorCura = -1;
        // Vazia porque nunca se mexeu nela: a primeira poção de mana a ocupa. A que o jogador
        // esvaziou é 0, e nada entra nela sozinho
        internal const int NuncaMexida = -2;
        internal int[] Consumiveis { get; } = { MelhorCura, NuncaMexida };

        // Uma porcentagem de um golpe: nunca menos de 1, salvo se não fere
        internal static int Parte(int dano, int percentual) =>
            percentual <= 0 ? 0 : Math.Max(1, (int)Math.Round(dano * percentual / 100.0));

        // O que uma habilidade faz nas mãos deste personagem, com esta arma. É a única
        // conta: a que se mostra e a que se usa
        public Execucao Com(Habilidade h, Arma arma)
        {
            var (minimo, maximo) = DanoCom(arma);
            int pontos = Math.Max(0, (h.Atributo switch { Atributo.Forca => ForcaTotal, Atributo.Agilidade => AgilidadeTotal, Atributo.Inteligencia => InteligenciaTotal, _ => VigorTotal }) - AtributoInicial);
            double ritmo = arma.Intervalo / IntervaloCom(arma);
            int percentual = h.Mana > 0 ? h.Dano * (100 + FeiticoCom(arma)) / 100 : h.Dano;
            // Em volta de quem conjura, até onde o cajado atira não conta
            bool alcanceDaArma = h.Arma != null && (arma is not ArmaADistancia || h.DeFlechas);
            return new Execucao(percentual, Parte(minimo, percentual), Parte(maximo, percentual),
                h.Cortes + (h.PontosPorCorte > 0 ? Math.Min(h.Cortes, pontos / h.PontosPorCorte) : 0), h.Alvos,
                h.Alcance * (alcanceDaArma ? arma.Alcance : 1) * (1 + Math.Min(60, pontos * h.AlcancePorPonto) / 100.0), h.Largura,
                h.Preparo / ritmo, h.Duracao, h.Recuperacao / ritmo,
                h.Atordoa > 0 ? h.Atordoa + Math.Min(1.2, pontos * h.AtordoaPorPonto) : 0,
                h.Apara > 0 ? Math.Min(60, h.Apara + pontos * h.AparaPorPonto) : 0,
                h.Absorve > 0 ? (int)Math.Round(h.Absorve + Math.Min(45, pontos * h.AbsorvePorPonto)) : 0);
        }

        // ---- Descansado: o que uma noite de sono ainda rende ----

        // Cada inimigo derrotado dá este tanto a mais de experiência, até a reserva
        // acabar. Ela só se gasta lutando: andar, ler e esperar não custam nada
        public const int BonusDoDescanso = 25; // %
        public int Descanso { get; set; }
        // A reserva cheia: um quinto do que o nível atual pede
        public int DescansoCheio => (ExperienciaParaLevel(Level + 1) - ExperienciaParaLevel(Level)) / 5;

        // ---- Equipamento: quem equipa, guarda e troca é a Partida ----

        // O que a peça pede e o que ele tem. Contam os pontos dados, e não os das joias:
        // tirar um anel nunca derruba uma arma
        public IEnumerable<(string Nome, int Exige, int Tem)> Requisitos(Equipamento peca) =>
            new[] { ("nível", peca.NivelExigido, Level), ("Força", peca.ForcaExigida, Forca), ("Agilidade", peca.AgilidadeExigida, Agilidade), ("Vigor", peca.VigorExigido, Vigor), ("Inteligência", peca.InteligenciaExigida, Inteligencia) }
                .Where(r => r.Item2 > 0);
        public bool PodeUsar(Equipamento peca) => Requisitos(peca).All(r => r.Tem >= r.Exige);
        // Por que não pode usá-la, para mostrar (nulo = pode)
        public string Falta(Equipamento peca) => PodeUsar(peca) ? null
            : "exige " + string.Join(" e ", Requisitos(peca).Where(r => r.Tem < r.Exige).Select(r => $"{r.Nome} {r.Exige} (você tem {r.Tem})"));

        // O conjunto de armas em uso (1 a Conjuntos.Total)
        public int ConjuntoAtivo { get; internal set; } = 1;

        // A peça que está ali (nula = nada)
        public InventarioItem Em(Lugar lugar) => Inventario.Find(ii => ii.Lugar == lugar);

        // O que vale agora: o que está no corpo e nas mãos do conjunto ativo
        public IEnumerable<Equipamento> EmUso => ComConjunto(ConjuntoAtivo);
        private IEnumerable<Equipamento> ComConjunto(int conjunto) =>
            Inventario.Where(ii => ii.Lugar is { } l && (!l.NaMao || l.Conjunto == conjunto)).Select(ii => (Equipamento)ii.Detalhes);

        // As contas abaixo se fazem várias vezes por quadro: percorrem a mochila sem criar nada
        private bool NoCorpo(InventarioItem ii) => ii.Lugar is { } l && (!l.NaMao || l.Conjunto == ConjuntoAtivo);
        private T Primeira<T>() where T : Equipamento
        {
            foreach (var ii in Inventario)
                if (ii.Detalhes is T peca && NoCorpo(ii))
                    return peca;
            return null;
        }
        private int Soma(Func<Armadura, int> valor)
        {
            int soma = 0;
            foreach (var ii in Inventario)
                if (ii.Detalhes is Armadura peca && NoCorpo(ii))
                    soma += valor(peca);
            return soma;
        }

        // A arma em uso; sem nenhuma, as mãos (nunca nula)
        public Arma Arma => Primeira<Arma>() ?? Mundo.MaosVazias;
        // O da outra mão (nulo = nenhum)
        public Escudo Escudo => Primeira<Escudo>();
        // Tudo que protege, somado
        public int Protecao => Soma(p => p.Protecao);
        // A do corpo (nula = nenhuma)
        public Armadura Armadura => Em(new Lugar(Slot.Torso))?.Detalhes as Armadura;

        // O que sobra de um golpe depois da armadura e, se é de som ou de luz, do resguardo: nunca
        // menos de um terço
        public int DanoRecebido(int dano, bool ignoraArmadura = false, Natureza natureza = Natureza.Fisico)
        {
            int defesa = (ignoraArmadura ? 0 : Protecao) + (natureza == Natureza.Magico ? Resguardo : 0);
            return defesa == 0 ? dano : Math.Max((dano + 2) / 3, dano - defesa);
        }

        public Estatisticas Estatisticas => EstatisticasDo(ConjuntoAtivo);
        // Se o conjunto em uso fosse este
        public Estatisticas EstatisticasDo(int conjunto) => EstatisticasCom(ComConjunto(conjunto).ToList());

        // Se só estas peças estivessem em uso. As contas são as de sempre, num jogador
        // de mentira, para o que se mostra nunca divergir do que se luta
        private Estatisticas EstatisticasCom(List<Equipamento> pecas)
        {
            var outro = new Jogador(1, VidaMaxima, 0, PontosExperiencia) { Forca = Forca, Agilidade = Agilidade, Vigor = Vigor, Inteligencia = Inteligencia };
            foreach (var peca in pecas)
                outro.Inventario.Add(new InventarioItem(peca, 1) { Lugar = new Lugar(peca.Slot, peca.Slot is Slot.MaoPrincipal or Slot.MaoSecundaria ? 1 : 0) });
            var arma = outro.Arma;
            var (minimo, maximo) = outro.DanoCom(arma);
            return new Estatisticas(minimo, maximo, 1 / outro.IntervaloCom(arma), outro.CriticoCom(arma), arma.AlvosMaximos, arma.Alcance, outro.Protecao, outro.VidaMaximaEfetiva, outro.Cura, outro.Escudo, arma as ArmaADistancia, arma is ArmaADistancia arco ? outro.PuxadaCom(arco) : 0, outro.ManaMaxima,
                outro.FeiticoCom(arma), outro.Retorno, outro.Resguardo);
        }

        /*  O antes e o depois de pôr a peça no lugar. Para o que vai nas mãos, compara-se
            o conjunto daquele lugar, como se estivesse em uso; para o resto, o que está
            em uso agora. */
        public (Estatisticas Antes, Estatisticas Depois) Compara(Equipamento peca, Lugar lugar)
        {
            var antes = ComConjunto(lugar.NaMao ? lugar.Conjunto : ConjuntoAtivo).ToList();
            var depois = antes.Where(p => p.Slot != lugar.Slot && !Disputam(p, peca)).Append(peca).ToList();
            return (EstatisticasCom(antes), EstatisticasCom(depois));
        }

        // Uma arma de duas mãos e o que iria na outra mão
        internal static bool Disputam(Equipamento a, Equipamento b) =>
            a is Arma { DuasMaos: true } && b.Slot == Slot.MaoSecundaria || b is Arma { DuasMaos: true } && a.Slot == Slot.MaoSecundaria;

        // O que está nas mãos daquele conjunto e teria de sair para a peça entrar
        public IEnumerable<InventarioItem> Disputados(Equipamento peca, Lugar lugar) => !lugar.NaMao ? Enumerable.Empty<InventarioItem>()
            : Inventario.Where(ii => ii.Lugar is { NaMao: true } l && l.Conjunto == lugar.Conjunto && Disputam((Equipamento)ii.Detalhes, peca));

        public Local LocalAtual { get; set; }
        public List<InventarioItem> Inventario { get; set; }
        public List<JogadorQuest> Quests { get; set; }
        // Marca se a recompensa do Porrete (concluir a primeira quest) já foi entregue
        public bool RecebeuRecompensaPorrete { get; set; }
        // O que o jogador já fez e o mundo não esquece (Mundo.FEITO_ID_* e os IDs
        // dos Achados): não depende de guardar o saque
        public HashSet<int> Feitos { get; } = new HashSet<int>();
        public bool Fez(int feito) => Feitos.Contains(feito);
        // Os Locais em que já esteve: o que o mapa mostra
        public HashSet<int> Visitados { get; } = new HashSet<int>();
        public bool DerrotouAranha => Fez(Mundo.FEITO_ID_ARANHA);

        public bool Tem(Item item) => Inventario.Any(ii => ii.Detalhes.ID == item.ID && ii.Quantidade > 0);

        // Quem ele é: nenhuma regra depende disto
        public string Nome { get; set; } = Identidade.NomePadrao(Aparencia.Masculina);
        public Aparencia Aparencia { get; set; }

        public Jogador(int vidaAtual, int vidaMaxima, int ouro, int pontosExperiencia)
            : base(vidaAtual, vidaMaxima)
        {
            Ouro = ouro;
            PontosExperiencia = pontosExperiencia;
            Inventario = new List<InventarioItem>();
            Quests = new List<JogadorQuest>();
            RecebeuRecompensaPorrete = false;
        }

        public bool TemItemNecessarioParaEntrarNesteLocal(Local local)
        {
            // Se não há item necessário para entrar, libera acesso direto
            if (local.ItemNecessarioEntrar == null)
                return true;

            // Verifica se o jogador tem o item necessário no inventário
            return Inventario.Any(ii => ii.Detalhes.ID == local.ItemNecessarioEntrar.ID && ii.Quantidade > 0);
        }

        public bool TemEstaQuest(Quest quest)
        {
            return Quests.Any(jq => jq.Detalhes.ID == quest.ID);
        }

        public bool QuestEstaCompletada(Quest quest)
        {
            var jogadorQuest = Quests.FirstOrDefault(jq => jq.Detalhes.ID == quest.ID);
            return jogadorQuest != null && jogadorQuest.Completado;
        }

        public bool CumpriuQuest(Quest quest)
        {
            // Todos os itens pedidos, na quantidade certa, e todos os feitos
            foreach (var qci in quest.QuestCompletadaItem)
            {
                var itemNoInventario = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == qci.Detalhes.ID);

                if (itemNoInventario == null || itemNoInventario.Quantidade < qci.Quantidade)
                    return false;
            }

            return quest.Feitos.All(f => Fez(f.Feito));
        }

        public void RemovaItensDeQuestCompletada(Quest quest)
        {
            foreach (var qci in quest.QuestCompletadaItem)
            {
                var itemNoInventario = Inventario.FirstOrDefault(ii => ii.Detalhes.ID == qci.Detalhes.ID);

                if (itemNoInventario != null)
                    itemNoInventario.Quantidade -= qci.Quantidade;
            }
        }

        public void AdicioneItemAoInventario(Item itemParaAdicionar)
        {
            // Equipamento não se empilha: cada peça é uma
            var itemExistente = itemParaAdicionar is Equipamento ? null : Inventario.FirstOrDefault(ii => ii.Detalhes.ID == itemParaAdicionar.ID);

            if (itemExistente != null)
            {
                // O jogador já tem o item: apenas incrementa a quantidade
                itemExistente.Quantidade++;
            }
            else
            {
                // Item novo: adiciona ao inventário com quantidade 1
                Inventario.Add(new InventarioItem(itemParaAdicionar, 1));
            }
        }

        // Quantos deste item uma quest ainda não concluída vai pedir: não se vendem nem se
        // gastam numa oficina
        public int Reservado(Item item) => Mundo.Quests.Where(q => !QuestEstaCompletada(q))
            .SelectMany(q => q.QuestCompletadaItem)
            .Where(qci => qci.Detalhes.ID == item.ID)
            .Sum(qci => qci.Quantidade);

        // Quantos ele pode gastar: nem o que está equipado, nem o reservado
        public int QuantidadeLivre(Item item) =>
            Math.Max(0, Inventario.Where(ii => ii.Detalhes.ID == item.ID && ii.Lugar == null && ii.Quantidade > 0).Sum(ii => ii.Quantidade) - Reservado(item));

        // Quem chama já conferiu a QuantidadeLivre
        internal void Gasta(Item item, int quantidade)
        {
            foreach (var pilha in Inventario.Where(ii => ii.Detalhes.ID == item.ID && ii.Lugar == null && ii.Quantidade > 0))
            {
                int tira = Math.Min(quantidade, pilha.Quantidade);
                pilha.Quantidade -= tira;
                quantidade -= tira;
            }
        }

        // Quantos deste item podem ser vendidos: só materiais e lembranças de caça
        public int QuantidadeVendavel(Item item) =>
            Mundo.CategoriaDe(item) is Categoria.Material or Categoria.Lembranca ? QuantidadeLivre(item) : 0;

        // O que se vende de uma vez: o que nenhuma oficina usa
        public IEnumerable<Item> Lembrancas => Inventario.Select(ii => ii.Detalhes).Distinct()
            .Where(i => Mundo.CategoriaDe(i) == Categoria.Lembranca && QuantidadeVendavel(i) > 0);
        public int ValorDasLembrancas => Lembrancas.Sum(i => QuantidadeVendavel(i) * i.Preco);

        public void MarqueQuestCompletada(Quest quest)
        {
            var jogadorQuest = Quests.FirstOrDefault(jq => jq.Detalhes.ID == quest.ID);

            if (jogadorQuest != null)
                jogadorQuest.Completado = true;
        }
    }
}
