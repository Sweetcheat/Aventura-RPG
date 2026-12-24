using System.Collections.Generic;
using System.Linq;
using Godot;

/* A luta em grupo de uma área: o que um inimigo sozinho não sabe decidir. A cada
   passo de física, antes dos inimigos agirem:
   - Espaço: afasta quem está um sobre o outro (os inimigos não se bloqueiam nem
     bloqueiam o jogador como paredes).
   - Papéis: os mais próximos lutam na frente; os demais rondam em volta, à
     espera de vaga, e quem golpeou cede o lugar.
   - Ritmo: os golpes de um grupo vêm em ondas, com um respiro entre elas. Quem
     sai a tempo escapa da onda inteira.
   - Leitura: só mostra nome e vida de quem importa agora.
   Até três inimigos, cada um luta por si: é o combate do Prólogo.
   Só espaço e tempo; o dano é sempre do Motor. */
public class Grupo
{
    // Distância em que os inimigos percebem o jogador
    public float Percepcao { get; set; } = Inimigo2D.Percepcao;

    // Desligada (só na arena), cada um ataca quando quer, como na v0.2.0-alpha
    public bool Coordena { get; set; } = true;

    // Quantos lutam corpo a corpo ao mesmo tempo, e o peso de uma onda (Rato e
    // Cobra pesam 1; a Aranha, sozinha, enche uma)
    public int Frente { get; set; } = 5;
    public int PesoDaOnda { get; set; } = 3;
    public double Respiro { get; set; } = 0.4;
    private const double Adesao = 0.25;      // para entrar numa onda já aberta
    private const double EntreDisparos = 0.6;
    private const int Independentes = 3;     // até aqui, sem coordenação

    // Onde rondam os que esperam vaga
    public const float AnelDaEspera = 92f;

    // Mais inimigos na luta do que o jogador acompanha um a um
    public bool Numeroso { get; private set; }
    public bool HaEspera { get; private set; }
    public Inimigo2D Alvo { get; private set; }

    // A quem um monstro acudiria agora (o Motor responde, pelo Jogo)
    public System.Func<Motor.Monstro, Motor.Monstro> QuemSocorrer { get; set; }

    // O caminho em volta dos obstáculos da área
    public Caminho Caminho { get; init; }

    // Nas áreas grandes, os monstros formam encontros (Monstro.Encontro): quando
    // um percebe o jogador, todos os do encontro acordam, e só desistem quando ele
    // está longe de todos
    private const float DistanciaDaDesistencia = 380f;
    private readonly HashSet<string> _despertos = new();

    private Inimigo2D _golpeado;     // o último que o jogador acertou
    private double _lembraGolpeado;
    private double _onda;            // há quanto tempo a onda abriu
    private int _pesoDaOnda;
    private double _descanso;        // respiro em andamento
    private double _entreDisparos;
    private Vector2[] _posicoes = System.Array.Empty<Vector2>();
    private readonly List<Inimigo2D> _perto = new();

    private List<Inimigo2D> _todos = new();

    public void Atualiza(List<Inimigo2D> inimigos, Jogador2D jogador, double delta)
    {
        _todos = inimigos;
        int n = inimigos.Count;
        if (_posicoes.Length < n)
            _posicoes = new Vector2[n * 2];
        for (int i = 0; i < n; i++)
        {
            _posicoes[i] = inimigos[i].Position;
            inimigos[i].Separacao = Vector2.Zero;
        }

        var centro = jogador.Position;
        Separa(inimigos, centro);

        Acorda(inimigos, centro);

        _perto.Clear();
        int atentos = 0, peso = 0;
        for (int i = 0; i < n; i++)
        {
            var inimigo = inimigos[i];
            if (inimigo.Distancia > inimigo.AlcanceDaPercepcao)
                continue;
            atentos++;
            if (inimigo.AtacaDeLonge)
                continue;
            peso += inimigo.Avisando ? inimigo.Peso : 0;
            if (!inimigo.Recuando)
                _perto.Add(inimigo);
        }
        Numeroso = atentos > Independentes;
        jogador.DestacaBase(Numeroso);

        // Quem já está na frente tem preferência: sem isso, dois inimigos à
        // mesma distância trocariam de papel a cada quadro. E quem espera há
        // mais tempo vai ganhando a vez: ninguém fica só assistindo
        static double Vez(Inimigo2D i) => i.Distancia - (i.NaFrente ? 25 : 0) - i.Espera * 15;
        _perto.Sort((a, b) => Vez(a).CompareTo(Vez(b)));
        for (int i = 0; i < _perto.Count; i++)
        {
            _perto[i].NaFrente = !Coordena || i < Frente;
            _perto[i].Espera = _perto[i].NaFrente ? 0 : _perto[i].Espera + delta;
        }
        HaEspera = Coordena && _perto.Count > Frente;

        // A onda abre com o primeiro aviso e acaba com o último golpe
        if (peso > 0)
        {
            _onda += delta;
            _descanso = Respiro;
        }
        else
        {
            _onda = 0;
            _descanso -= delta;
        }
        _pesoDaOnda = peso;
        _entreDisparos -= delta;

        _lembraGolpeado -= delta;
        DefineLeitura(inimigos, atentos);
    }

    private void Acorda(List<Inimigo2D> inimigos, Vector2 centro)
    {
        _despertos.Clear();
        for (int i = 0; i < inimigos.Count; i++)
        {
            var inimigo = inimigos[i];
            inimigo.Distancia = _posicoes[i].DistanceTo(centro);
            if (inimigo.Monstro.Encontro != null && !inimigo.Desistiu
                && (inimigo.Provocado || inimigo.Distancia <= (inimigo.Alerta ? DistanciaDaDesistencia : inimigo.AlcanceDaPercepcao)))
                _despertos.Add(inimigo.Monstro.Encontro);
        }
        foreach (var inimigo in inimigos)
            inimigo.Alerta = inimigo.Monstro.Encontro != null && !inimigo.Desistiu && _despertos.Contains(inimigo.Monstro.Encontro);
    }

    // Afastamento entre os corpos: cada um empurra o vizinho conforme o quanto
    // se cobrem. Comparar todos com todos custa menos de 0,1 ms com 100
    private void Separa(List<Inimigo2D> inimigos, Vector2 centro)
    {
        for (int i = 0; i < inimigos.Count; i++)
        {
            var a = inimigos[i];
            for (int j = i + 1; j < inimigos.Count; j++)
            {
                float raio = a.Raio + inimigos[j].Raio;
                var d = _posicoes[i] - _posicoes[j];
                if (Mathf.Abs(d.X) >= raio || Mathf.Abs(d.Y) >= raio)
                    continue;
                float distancia = d.Length();
                if (distancia >= raio)
                    continue;
                // Um sobre o outro: qualquer direção serve, desde que estável
                var lado = distancia > 0.1f ? d / distancia : Vector2.FromAngle(i * 2.4f);
                var empurrao = lado * (1f - distancia / raio);
                a.Separacao += empurrao;
                inimigos[j].Separacao -= empurrao;
            }

            // O jogador abre caminho entre eles
            var dj = _posicoes[i] - centro;
            float ate = dj.Length();
            if (ate < Jogador2D.RaioDeContato && ate > 0.1f)
                a.Separacao += dj / ate * (1.6f * (1f - ate / Jogador2D.RaioDeContato));
        }
    }

    // Um inimigo pronto para golpear pergunta se é a vez dele. Numa onda entra
    // primeiro quem está pronto há mais tempo
    public bool PodeAvisar(Inimigo2D inimigo)
    {
        if (!Coordena || !Numeroso)
            return true;
        int antes = _pesoDaOnda + _perto.Where(i => !i.Avisando && i.Pronto > inimigo.Pronto).Sum(i => i.Peso);
        bool cabe = (_pesoDaOnda == 0 ? _descanso <= 0 : _onda <= Adesao) && (antes == 0 || antes + inimigo.Peso <= PesoDaOnda);
        if (cabe)
            _pesoDaOnda += inimigo.Peso;
        return cabe;
    }

    // Os disparos têm um ritmo próprio: nunca dois quase juntos
    public bool PodePreparar()
    {
        if (!Coordena)
            return true;
        if (_entreDisparos > 0)
            return false;
        _entreDisparos = EntreDisparos;
        return true;
    }

    private const float VizinhosDoFerido = 130f;

    // De longe, quem foi ferido e os que estão junto dele vêm atrás de quem atirou
    public void Golpeou(Inimigo2D inimigo, bool deLonge = false)
    {
        _golpeado = inimigo;
        _lembraGolpeado = 2.5;
        if (!deLonge)
            return;
        inimigo.Provoca();
        foreach (var vizinho in _todos)
            if (GodotObject.IsInstanceValid(vizinho) && vizinho.Monstro.Encontro == inimigo.Monstro.Encontro && vizinho.Position.DistanceTo(inimigo.Position) <= VizinhosDoFerido)
                vizinho.Provoca();
    }

    // Nome e barra: de todos quando são poucos; em grupo, do alvo (o último
    // golpeado ou o mais próximo ao alcance), e a barra de quem está ferido
    private void DefineLeitura(List<Inimigo2D> inimigos, int atentos)
    {
        if (_lembraGolpeado <= 0 || !inimigos.Contains(_golpeado))
            _golpeado = null;
        Alvo = _golpeado ?? inimigos.Where(i => i.Distancia <= Inimigo2D.DistanciaAtaque).MinBy(i => i.Distancia);
        bool poucos = inimigos.Count <= Independentes || atentos <= Independentes;
        foreach (var inimigo in inimigos)
            inimigo.MostraInfo(poucos || inimigo.Especial || inimigo == Alvo,
                poucos || inimigo.Especial || inimigo == Alvo || inimigo.Ferido);
    }
}
