using System;
using System.Collections.Generic;
using System.Linq;

namespace Motor
{
    /*  Habilidades (Fase 19-C): aprender, escolher os atalhos, usar e acertar; o fôlego, as
        recargas e os efeitos que passam com o tempo.
        O relógio é da apresentação, que chama PassaTempo a cada passo (nada corre em
        pausa); o que ele muda é daqui. Quem está ao alcance também é ela que diz.
        Um uso, do começo ao fim: Usar cobra e devolve um UsoDeHabilidade; Acertar fere, uma
        vez por corte; Encerrar termina, ou desiste. Só há um uso de cada vez. */
    public partial class Partida
    {
        // ---- Fôlego: comum a todas as habilidades e a todos os conjuntos ----

        // É ele, e não a recarga, que obriga a escolher. Em combate volta devagar; mais
        // depressa acertando golpes comuns, na proporção do tempo que cada arma leva (a
        // Faca e o Martelo o recuperam no mesmo ritmo). Fora dele, em poucos segundos: cada
        // luta começa inteira
        public const int FolegoMaximo = 3;
        public const double FolegoPorSegundo = 0.07;
        public const double FolegoPorSegundoGolpeando = 0.13;
        public const double FolegoPorSegundoEmPaz = 0.6;

        private double _folego = FolegoMaximo;
        public double Folego
        {
            get => _folego;
            set => _folego = double.IsFinite(value) ? Math.Clamp(value, 0, FolegoMaximo) : FolegoMaximo;
        }

        // ---- O que passa com o tempo ----

        // Da habilidade, e não da arma nem do conjunto: trocar não reinicia nenhuma
        private readonly Dictionary<int, double> _recargas = new Dictionary<int, double>();
        public IReadOnlyDictionary<int, double> Recargas => _recargas;
        public double Recarga(Habilidade h) => _recargas.GetValueOrDefault(h.ID);

        public UsoDeHabilidade EmUso { get; private set; }
        // Segundos em que ainda se apara tudo (Revide) e se sofre menos dano (Brado)
        public double Guarda { get; private set; }
        public double Firmeza { get; private set; }
        private int _aparaDaFirmeza;
        // Golpes aparados pela guarda desde o começo, para a apresentação notar cada um
        public int Aparos { get; private set; }

        private void DefineRecarga(int id, double segundos)
        {
            _recargas.Remove(id);
            if (segundos > 0)
                _recargas[id] = segundos;
        }

        // perseguido: há quem venha atrás. Correr em círculos não é descansar
        public void PassaTempo(double segundos, bool perseguido = false)
        {
            bool emLuta = EmCombate || perseguido;
            if (!EscudoErguido)
                Folego += (emLuta ? FolegoPorSegundo : FolegoPorSegundoEmPaz) * segundos;
            PassaTempoDaMagia(segundos, emLuta);
            PassaTempoDoEscudo(segundos);
            if (_recargas.Count > 0)
                foreach (int id in _recargas.Keys.ToList())
                    DefineRecarga(id, _recargas[id] - segundos);
            RecargaDaPocao = Math.Max(0, RecargaDaPocao - segundos);
            EsperaDoSono = Math.Max(0, EsperaDoSono - segundos);
            Guarda = Math.Max(0, Guarda - segundos);
            Firmeza = Math.Max(0, Firmeza - segundos);
            _combate = Math.Max(0, _combate - segundos);
            foreach (var monstro in MonstrosAtuais)
                monstro.PassaTempo(segundos);
        }

        // ---- Usar ----

        // Por que não dá para usá-la agora (nulo = dá)
        public string Impedimento(Habilidade h) =>
            !Jogador.Sabe(h) ? "Você ainda não aprendeu."
            : !h.Serve(ArmaSelecionada.Tipo) ? $"Pede: {NomeDoTipo(h.Arma.Value)}."
            : EmUso != null ? "Uma de cada vez."
            : Recarga(h) > 0 ? "Recarregando."
            : Folego < h.Custo ? "Sem fôlego."
            : Mana < h.Mana ? "Sem mana."
            : null;

        public static string NomeDoTipo(TipoDeArma tipo) => tipo switch
        {
            TipoDeArma.Espada => "espada",
            TipoDeArma.Porrete => "porrete",
            TipoDeArma.Faca => "faca",
            TipoDeArma.Lanca => "lança",
            TipoDeArma.Martelo => "martelo",
            TipoDeArma.Arco => "arco",
            TipoDeArma.Cajado => "cajado",
            _ => "nenhuma arma",
        };

        /*  Começa a usar: o fôlego, a mana e a recarga são cobrados já, e quem desiste não os
            tem de volta. Nulo (e nada muda) se há um Impedimento. */
        public UsoDeHabilidade Usar(Habilidade h)
        {
            if (Impedimento(h) != null)
                return null;
            Folego -= h.Custo;
            Mana -= h.Mana;
            DefineRecarga(h.ID, h.Recarga);
            EmUso = new UsoDeHabilidade(h, ArmaSelecionada, Jogador.Com(h, ArmaSelecionada));
            if (h.Forma == Forma.Guarda)
                Guarda = EmUso.Execucao.Duracao;
            return EmUso;
        }

        // O uso ainda vale: é o atual, e a arma com que começou continua na mão
        private bool Vale(UsoDeHabilidade uso) => uso != null && uso == EmUso && (uso.Habilidade.Arma == null || uso.Arma == ArmaSelecionada);

        /*  Um corte (ou a pancada, ou o grito) alcança estes inimigos, do mais próximo ao
            mais distante. Um uso só fere tantas vezes quantos são os seus cortes. */
        public List<string> Acertar(UsoDeHabilidade uso, params Alvo[] alvos)
        {
            _golpes = new List<Golpe>();
            var mensagens = new List<string>();
            if (!Vale(uso) || uso.Restam <= 0 || uso.Habilidade.Forma == Forma.Guarda || uso.Habilidade.DeFlechas)
                return mensagens;
            uso.Restam--;
            var h = uso.Habilidade;
            if (h.Firmeza > 0)
                (Firmeza, _aparaDaFirmeza) = (h.Firmeza, uso.Execucao.Apara);
            if (h.Absorve > 0)
                (Barreira, TempoDaBarreira) = (uso.Execucao.Absorve, h.TempoDaBarreira);

            var atingidos = alvos.Where(a => MonstrosAtuais.Contains(a.Monstro)).DistinctBy(a => a.Monstro).Take(uso.Execucao.Alvos).ToList();
            int dano = uso.Execucao.Percentual + h.DanoPorAlvo * Math.Max(0, atingidos.Count - 1);
            foreach (var alvo in atingidos)
            {
                bool aberto = alvo.Aberto || alvo.Monstro.EstaAtordoado;
                if (dano > 0)
                    GolpeiaMonstro(uso.Arma, alvo.Monstro, mensagens, dano * (100 + (aberto ? h.DanoEmAberto : 0)) / 100);
                else
                    _combate = TempoDeCombate;
                if (alvo.Monstro.VidaAtual <= 0)
                    Folego += h.Devolve;
                else
                    alvo.Monstro.Atordoa(uso.Execucao.Atordoa);
            }
            return mensagens;
        }

        // Terminou, ou foi interrompido (a esquiva, a troca de arma): nada mais sai dele
        public void Encerrar(UsoDeHabilidade uso)
        {
            if (uso == null || uso != EmUso)
                return;
            EmUso = null;
            Guarda = 0;
            if (!uso.Habilidade.Imediata)
                AbreGuarda();
        }

        /*  A guarda do Revide apara este golpe? De perto, o autor recebe o troco; de um
            projétil, só se escapa. */
        private bool Apara(Monstro autor, bool dePerto, List<string> mensagens)
        {
            if (Guarda <= 0 || !Vale(EmUso))
                return false;
            var uso = EmUso;
            Aparos++;
            mensagens.Add($"Você aparou o golpe do(a) {autor.Nome}.{Environment.NewLine}");
            if (uso.Restam > 0) // o primeiro paga o esforço
            {
                uso.Restam = 0;
                Folego += uso.Habilidade.Devolve;
            }
            if (dePerto && MonstrosAtuais.Contains(autor))
            {
                GolpeiaMonstro(uso.Arma, autor, mensagens, uso.Habilidade.Dano);
                if (autor.VidaAtual > 0)
                    autor.Atordoa(uso.Execucao.Atordoa);
            }
            return true;
        }

        // ---- Em combate ----

        /*  Aprovada na Fase 19-C: quem feriu ou foi ferido há pouco não troca de roupa nem
            rearruma os conjuntos; passar de um conjunto pronto a outro continua livre. Sem
            inimigos vivos no Local, não há combate. Falso desliga a regra. */
        public bool TravaEmCombate { get; set; } = true;
        public const double TempoDeCombate = 5;
        private double _combate;
        public double RestoDoCombate => EmCombate ? _combate : 0;
        public bool EmCombate => _combate > 0 && MonstrosAtuais.Count > 0;
        public bool EquipamentoTravado => TravaEmCombate && EmCombate;
        public static readonly string AvisoDaTrava = $"Em combate, só se troca de conjunto. Afaste-se da luta por {TempoDeCombate:0} segundos.";

        private bool Travado(List<string> mensagens)
        {
            if (EquipamentoTravado)
                mensagens.Add(AvisoDaTrava + Environment.NewLine);
            return EquipamentoTravado;
        }

        // ---- Aprender e escolher ----

        // A primeira lição é de graça. Os feitiços ficam de fora: o primeiro deles já não custa nada,
        // e aprendê-lo por curiosidade não tira a ninguém a lição do capitão
        public int PrecoDe(Habilidade h) => h.Mana == 0 && Jogador.Habilidades.All(id => Mundo.HabilidadePorID(id).Mana > 0) ? 0 : h.Preco;

        // Por que o mestre daqui não a ensina agora (nulo = ensina)
        public string ImpedeAprender(Habilidade h) =>
            Jogador.LocalAtual?.Lojas.Any(l => l.Ensina.Contains(h)) != true ? "Ninguém aqui ensina isso."
            : Jogador.Sabe(h) ? "Você já sabe."
            : h.Arma is { } tipo && !Jogador.Inventario.Any(ii => ii.Quantidade > 0 && ii.Detalhes is Arma a && a.Tipo == tipo) ? $"Volte com uma arma do tipo {NomeDoTipo(tipo)}."
            : Jogador.Ouro < PrecoDe(h) ? $"Ouro insuficiente: a lição custa {PrecoDe(h)}."
            : null;

        /*  Aprende com o mestre do Local. A habilidade nova ocupa o primeiro atalho livre de
            cada arma em que serve; nunca o lugar de outra. */
        public List<string> Aprender(Habilidade h)
        {
            if (ImpedeAprender(h) is { } motivo)
                return new List<string> { motivo + Environment.NewLine };
            Jogador.Ouro -= PrecoDe(h);
            Jogador.Aprende(h);
            return new List<string> { $"Você aprendeu: {h.Nome}.{Environment.NewLine}" };
        }

        // Põe a habilidade num atalho desta arma. Se ela estava no outro, os dois trocam
        public bool DefinirAtalho(TipoDeArma tipo, int vaga, Habilidade h)
        {
            if (vaga is < 0 or >= Jogador.AtalhosPorArma || !Jogador.Sabe(h) || !h.Serve(tipo))
                return false;
            var atalhos = Jogador.Atalhos(tipo);
            int antes = Array.IndexOf(atalhos, h.ID);
            if (antes >= 0)
                atalhos[antes] = atalhos[vaga];
            atalhos[vaga] = h.ID;
            return true;
        }

        // A do atalho com a arma em uso (nula = vazio)
        public Habilidade NoAtalho(int vaga) => Mundo.HabilidadePorID(Jogador.Atalhos(ArmaSelecionada.Tipo)[vaga]);
    }
}
