using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Motor;

/* AutoTests da Fase 17: esquiva, grupos, ataques à distância e projéteis.
   Correm num campo de teste próprio, com as mesmas regras das áreas do jogo; os
   de save e de troca de área usam a Praça. Só em modo headless. */
public partial class Jogo
{
    // Um campo cercado, com um bloco no meio. Só os testes criam um Local com
    // este ID (ver CriaArea)
    private const int LocalDeTeste = -17;

    private partial class CampoDeTeste : AreaLocal
    {
        public static readonly Vector2 Tamanho = new(1000, 800);
        public static readonly Rect2 Bloco = new(480, 380, 40, 40);

        public CampoDeTeste(Local local) : base(local) { }

        protected override Vector2 PosicaoSpawn => new(300, 400);
        protected override List<Vector2> PosicoesInimigos => Local.MonstrosVivosAqui
            .Select((_, i) => PosicaoSpawn + Vector2.FromAngle(i * 2.4f) * (60f + 14f * Mathf.Sqrt(i))).ToList();

        protected override void CriaCenario()
        {
            foreach (var r in new[] { new Rect2(-40, 0, 40, Tamanho.Y), new Rect2(Tamanho.X, 0, 40, Tamanho.Y), new Rect2(0, -40, Tamanho.X, 40), new Rect2(0, Tamanho.Y, Tamanho.X, 40), Bloco })
            {
                var corpo = new StaticBody2D { Position = r.GetCenter() };
                corpo.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
                AddChild(corpo);
            }
        }
    }

    private async Task<int> TestaCombate()
    {
        _falhasMenus = 0;
        _prefixo = "F17";
        await TestaEsquiva();
        await TestaGrupo();
        await TestaSapo();
        await TestaProjeteis();
        await TestaCombateESave();
        TestaTeclaDaEsquiva();
        return _falhasMenus;
    }

    private async Task<Jogador2D> NoCampo(params int[] monstros)
    {
        SoltaTudo();
        _partida.Jogador.VidaAtual = 100000; // muita vida: quem conta são os golpes
        _partida.MoverPara(new Local(LocalDeTeste, "Campo", "Teste.", null, null, monstros.Select(Mundo.MonstroPorID).ToList()));
        AtualizaInterface();
        await Quadros(3);
        return _areaAtiva.Jogador;
    }

    private static void SoltaTudo()
    {
        foreach (string acao in new[] { "mover_direita", "mover_esquerda", "mover_cima", "mover_baixo", "atacar" })
            Input.ActionRelease(acao);
    }

    private void Aciona(string acao) => _UnhandledInput(new InputEventAction { Action = acao, Pressed = true });

    private async Task<bool> Ate(Func<bool> condicao, int limite)
    {
        for (int i = 0; i < limite && !condicao(); i++)
            await Quadros(1);
        return condicao();
    }

    // ---- Esquiva ----

    private async Task TestaEsquiva()
    {
        var jogador = await NoCampo();
        var inicio = jogador.Position;
        Input.ActionPress("mover_baixo");
        await Quadros(1);
        Aciona("esquivar");
        await Quadros(3);
        Confere(jogador.Esquivando && jogador.Intocavel && !jogador.PodeGolpear, "esquivar começa na hora, intocável e sem poder golpear");
        Input.ActionRelease("mover_baixo");
        await Quadros(8);
        Aciona("esquivar");
        Confere(await Ate(() => !jogador.Esquivando, 60), "a esquiva termina sozinha");
        float percorrido = jogador.Position.DistanceTo(inicio);
        Confere(Mathf.Abs(percorrido - Jogador2D.DistanciaEsquiva) < 12f && Mathf.Abs(jogador.Position.X - inicio.X) < 0.5f, $"vai na direção do movimento, pela distância certa ({percorrido:0} px)");
        Confere(_cinta.RecargaEsquiva is > 0.05f and < 1f, "a cinta mostra a recarga da esquiva");
        Confere(jogador.PodeGolpear && jogador.FracaoDaEspera > 0f, "depois, golpeia; esquivar de novo espera");
        var parado = jogador.Position;
        Aciona("esquivar");
        await Quadros(20);
        Confere(jogador.Position == parado, "na espera, o botão não esquiva nem fica guardado para depois");
        Confere(await Ate(() => jogador.FracaoDaEspera <= 0f, 120), "a espera acaba");

        // Parado: para trás do que ele encara (agora, para baixo)
        Aciona("esquivar");
        await Quadros(30);
        Confere(jogador.Position.Y < parado.Y - 70f, "parado, a esquiva recua");

        // Contra a parede, o canto e o bloco
        foreach (var (de, acoes, nome) in new[]
        {
            (new Vector2(20, 400), new[] { "mover_esquerda" }, "a borda"),
            (new Vector2(18, 18), new[] { "mover_esquerda", "mover_cima" }, "o canto"),
            (new Vector2(460, 400), new[] { "mover_direita" }, "um obstáculo"),
            (new Vector2(440, 372), new[] { "mover_direita", "mover_baixo" }, "a quina de um obstáculo"),
        })
        {
            await Ate(() => jogador.FracaoDaEspera <= 0f, 120);
            jogador.Position = de;
            foreach (string acao in acoes)
                Input.ActionPress(acao);
            await Quadros(1);
            Aciona("esquivar");
            await Quadros(30);
            SoltaTudo();
            var p = jogador.Position;
            Confere(new Rect2(Vector2.Zero, CampoDeTeste.Tamanho).Grow(-8f).HasPoint(p) && !CampoDeTeste.Bloco.Grow(6f).HasPoint(p)
                && (nome != "um obstáculo" || p.X < CampoDeTeste.Bloco.Position.X), $"a esquiva não atravessa {nome}");
        }

        // Um golpe durante a esquiva: intocável no começo, vulnerável no fim
        await Ate(() => jogador.FracaoDaEspera <= 0f, 120);
        jogador.Position = new Vector2(300, 400);
        int ataques = 0;
        List<string> Golpe()
        {
            ataques++;
            return new List<string>();
        }
        Aciona("esquivar");
        await Quadros(4);
        Confere(!AtingeJogador(Vector2.Zero, Golpe) && ataques == 0, "o golpe que chega no meio da esquiva não acerta");
        await Ate(() => !jogador.Intocavel, 30);
        Confere(jogador.Esquivando && AtingeJogador(Vector2.Zero, Golpe) && ataques == 1, "o que chega na recuperação, sim");

        // Atravessa a Aranha, sem ficar preso nela
        jogador = await NoCampo(Mundo.MONSTRO_ID_ARANHA_GIGANTE);
        var aranha = _areaAtiva.Inimigos[0];
        jogador.Position = aranha.Position + new Vector2(-34, 0);
        await Quadros(2);
        Input.ActionPress("mover_direita");
        await Quadros(1);
        Aciona("esquivar");
        await Quadros(60);
        SoltaTudo();
        Confere(jogador.Position.X > aranha.Position.X + 20f, "a esquiva atravessa a Aranha e o jogador segue andando do outro lado");

        // Pausa no meio
        await Ate(() => jogador.FracaoDaEspera <= 0f, 120);
        Aciona("esquivar");
        await Quadros(5);
        float espera = jogador.FracaoDaEspera;
        var meio = jogador.Position;
        Tecla(Key.Escape);
        await Quadros(60);
        Confere(jogador.Position == meio && jogador.Esquivando && jogador.FracaoDaEspera == espera, "a pausa congela a esquiva e a recarga");
        Tecla(Key.Escape);
        await Quadros(30);
        Confere(!jogador.Esquivando && jogador.Position != meio, "ao retomar, a esquiva termina");
    }

    // ---- Grupo ----

    private async Task TestaGrupo()
    {
        // Oito atacantes e um jogador parado no meio, por 12 s
        var jogador = await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 8).ToArray());
        var inimigos = _areaAtiva.Inimigos.ToList();
        var avisaram = new HashSet<Inimigo2D>();
        int maisAvisos = 0, golpes = 0, semAviso = 0, vida = _partida.Jogador.VidaAtual, ultimoAviso = -999;
        float maisPerto = float.MaxValue;
        for (int i = 0; i < 720; i++)
        {
            bool avisava = inimigos.Any(x => x.Avisando);
            await Quadros(1);
            maisAvisos = Math.Max(maisAvisos, inimigos.Count(x => x.Avisando));
            foreach (var x in inimigos.Where(x => x.Avisando))
                avisaram.Add(x);
            if (avisava)
                ultimoAviso = i;
            if (_partida.Jogador.VidaAtual < vida)
            {
                golpes++;
                if (i - ultimoAviso > 1)
                    semAviso++;
            }
            vida = _partida.Jogador.VidaAtual;
            if (i > 120)
                maisPerto = Math.Min(maisPerto, inimigos.SelectMany((a, n) => inimigos.Skip(n + 1).Select(b => a.Position.DistanceTo(b.Position))).Min());
        }
        Confere(maisAvisos >= 2 && maisAvisos <= _areaAtiva.Grupo.PesoDaOnda, $"em grupo, os ataques vêm em ondas ({maisAvisos} juntos no máximo)");
        Confere(golpes >= 8 && semAviso == 0, $"parado, o jogador apanha, e nenhum golpe vem sem aviso ({golpes} em 12 s)");
        Confere(avisaram.Count == inimigos.Count, $"ninguém fica só assistindo: os {avisaram.Count} atacaram");
        Confere(maisPerto > 6f, $"os inimigos não se empilham (menor distância {maisPerto:0.0} px)");
        Confere(_areaAtiva.Grupo.Numeroso && inimigos.Count(NomeVisivel) <= 1, "em grupo, só o alvo mostra o nome");

        // Cercado, sai andando
        jogador = await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_COBRA, 14).ToArray());
        await Quadros(120);
        var antes = jogador.Position;
        Input.ActionPress("mover_esquerda");
        await Quadros(90);
        SoltaTudo();
        Confere(antes.X - jogador.Position.X > 100f, $"cercado por 14, o jogador abre caminho andando ({antes.X - jogador.Position.X:0} px em 1,5 s)");

        // Poucos: cada um por si, como no Prólogo
        await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 3).ToArray());
        await Quadros(30);
        Confere(!_areaAtiva.Grupo.Numeroso && _areaAtiva.Inimigos.All(x => x.NaFrente && NomeVisivel(x)), "até três inimigos, todos lutam e mostram o nome");

        // A Aranha no meio de um grupo continua em destaque
        await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 6).Append(Mundo.MONSTRO_ID_ARANHA_GIGANTE).ToArray());
        await Quadros(10);
        Confere(NomeVisivel(_areaAtiva.Inimigos.Last()), "a Aranha mostra o nome mesmo num grupo");

        // Contorna um obstáculo entre os dois
        jogador = await NoCampo(Mundo.MONSTRO_ID_RATO);
        jogador.Position = new Vector2(440, 400);
        _areaAtiva.Inimigos[0].Position = new Vector2(560, 400);
        Confere(await Ate(() => _areaAtiva.Inimigos[0].Position.DistanceTo(jogador.Position) < 45f, 360), "um inimigo contorna o obstáculo até o jogador");

        // Cem na área: o quadro cabe com folga (o limite é generoso: as máquinas variam)
        await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_RATO, 90).Concat(Enumerable.Repeat(Mundo.MONSTRO_ID_SAPO_CUSPIDOR, 10)).ToArray());
        _areaAtiva.Grupo.Percepcao = 1000f;
        await Quadros(60);
        ulong inicio = Time.GetTicksUsec();
        await Quadros(120);
        double ms = (Time.GetTicksUsec() - inicio) / 120000.0;
        Confere(ms < 14, $"cem inimigos atentos: {ms:0.0} ms por quadro");
    }

    private static bool NomeVisivel(Inimigo2D inimigo) =>
        inimigo.GetChildren().OfType<Label>().Any(l => l.Text == inimigo.Monstro.Nome && l.Visible);

    // ---- Sapo cuspidor ----

    private async Task TestaSapo()
    {
        var jogador = await NoCampo(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        var sapo = _areaAtiva.Inimigos[0];
        sapo.Position = jogador.Position + new Vector2(0, 60);
        Confere(await Ate(() => sapo.Distancia > 100f, 240), "o Sapo se afasta de quem chega perto");
        Confere(await Ate(() => sapo.Avisando, 400) && !_areaAtiva.Projeteis.Any(), "bem colocado, ele enche o papo antes de cuspir");
        int vida = _partida.Jogador.VidaAtual;
        Confere(await Ate(() => _areaAtiva.Projeteis.Any(), 80) && _partida.Jogador.VidaAtual == vida, "e só então cospe; o dano espera o projétil chegar");
        Confere(await Ate(() => _partida.Jogador.VidaAtual < vida, 150) && vida - _partida.Jogador.VidaAtual is >= 6 and <= 9 && !_areaAtiva.Projeteis.Any(), "parado, o jogador é atingido uma vez, e o projétil some");

        // Andando de lado
        await Ate(() => _areaAtiva.Projeteis.Any(), 400);
        vida = _partida.Jogador.VidaAtual;
        var gota = _areaAtiva.Projeteis.First();
        var lado = (sapo.Position - jogador.Position).Normalized().Orthogonal();
        Input.ActionPress(Mathf.Abs(lado.X) > Mathf.Abs(lado.Y) ? "mover_direita" : "mover_baixo");
        bool acabou = await Ate(() => !IsInstanceValid(gota) || gota.IsQueuedForDeletion(), 200);
        SoltaTudo();
        Confere(acabou && _partida.Jogador.VidaAtual == vida, "andando de lado, o projétil passa e se perde sozinho");

        // Um golpe interrompe o aviso
        Confere(await Ate(() => sapo.Avisando, 400), "o Sapo volta a preparar");
        sapo.MostraGolpe(Vector2.Down, 0f);
        await Quadros(50);
        Confere(!sapo.Avisando && !_areaAtiva.Projeteis.Any(), "golpeado, ele engasga e perde o tiro");

        // Atrás do bloco ele não atira: procura ângulo
        jogador = await NoCampo(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        sapo = _areaAtiva.Inimigos[0];
        jogador.Position = new Vector2(455, 400);
        sapo.Position = new Vector2(570, 400);
        bool cego = false;
        for (int i = 0; i < 400; i++)
        {
            await Quadros(1);
            var raio = PhysicsRayQueryParameters2D.Create(sapo.Position, jogador.Position, Camadas.Cenario);
            if (sapo.Avisando && !cego && GetWorld2D().DirectSpaceState.IntersectRay(raio).Count > 0)
                cego = true;
            if (_areaAtiva.Projeteis.Any())
                break;
        }
        Confere(!cego && _areaAtiva.Projeteis.Any(), "com um obstáculo no caminho, o Sapo procura ângulo antes de cuspir");

        // Vários: nunca dois avisos começando juntos
        await NoCampo(Enumerable.Repeat(Mundo.MONSTRO_ID_SAPO_CUSPIDOR, 6).ToArray());
        int juntos = 0, disparos = 0, noAr = 0;
        for (int i = 0; i < 600; i++)
        {
            var avisando = _areaAtiva.Inimigos.Where(x => x.Avisando).ToHashSet();
            await Quadros(1);
            juntos = Math.Max(juntos, _areaAtiva.Inimigos.Count(x => x.Avisando && !avisando.Contains(x)));
            int agora = _areaAtiva.Projeteis.Count();
            disparos += Math.Max(0, agora - noAr);
            noAr = agora;
        }
        Confere(juntos == 1 && disparos >= 8, $"seis Sapos cospem um de cada vez ({disparos} em 10 s)");
    }

    // ---- Projéteis ----

    private Projetil2D Lanca(Inimigo2D de, Vector2 origem, Vector2 direcao)
    {
        de.Position = origem - direcao * 12f;
        AoInimigoDisparou(de, direcao);
        return _areaAtiva.Projeteis.Last();
    }

    private async Task TestaProjeteis()
    {
        var jogador = await NoCampo(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        var sapo = _areaAtiva.Inimigos[0];
        sapo.ProcessMode = ProcessModeEnum.Disabled; // só os tiros do teste
        int vida = _partida.Jogador.VidaAtual;

        // Obstáculo entre os dois
        jogador.Position = new Vector2(440, 400);
        var gota = Lanca(sapo, new Vector2(620, 400), Vector2.Left);
        await Quadros(120);
        Confere(!IsInstanceValid(gota) && _partida.Jogador.VidaAtual == vida, "um obstáculo detém o projétil");

        // Alcance
        gota = Lanca(sapo, new Vector2(100, 100), Vector2.Right);
        await Quadros(110);
        Confere(IsInstanceValid(gota), "o projétil voa até o alcance");
        await Quadros(20);
        Confere(!IsInstanceValid(gota) && !_areaAtiva.Projeteis.Any(), "e some no fim dele");

        // Esquiva através do projétil: passa e não acerta depois
        jogador.Position = new Vector2(300, 600);
        await Ate(() => jogador.FracaoDaEspera <= 0f, 120);
        gota = Lanca(sapo, new Vector2(400, 600), Vector2.Left);
        await Quadros(22);
        Input.ActionPress("mover_direita");
        await Quadros(1);
        Aciona("esquivar");
        await Quadros(24);
        SoltaTudo();
        Confere(IsInstanceValid(gota) && gota.Position.X < jogador.Position.X && _partida.Jogador.VidaAtual == vida, "esquivando, o jogador atravessa o projétil, que segue");
        await Quadros(120);

        // Quem disparou morre: o que já voa continua valendo
        jogador.Position = new Vector2(300, 600);
        gota = Lanca(sapo, new Vector2(400, 600), Vector2.Left);
        sapo.Monstro.VidaAtual = 1;
        _partida.AtaqueDoJogador((Arma)Mundo.ItemPorID(Mundo.ITEM_ID_PORRETE), sapo.Monstro);
        AtualizaInterface();
        vida = _partida.Jogador.VidaAtual;
        await Quadros(60);
        Confere(!_areaAtiva.Inimigos.Contains(sapo) && _partida.Jogador.VidaAtual < vida, "morto quem disparou, o projétil no ar ainda acerta");

        // Pausa pelo menu e por um painel
        jogador = await NoCampo(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        sapo = _areaAtiva.Inimigos[0];
        sapo.ProcessMode = ProcessModeEnum.Disabled;
        gota = Lanca(sapo, jogador.Position + new Vector2(100, 0), Vector2.Left);
        await Quadros(5);
        foreach (var tecla in new[] { Key.Escape, Key.I })
        {
            Tecla(tecla);
            var onde = gota.Position;
            vida = _partida.Jogador.VidaAtual;
            await Quadros(120);
            Confere(gota.Position == onde && _partida.Jogador.VidaAtual == vida, $"com {(tecla == Key.I ? "o inventário aberto" : "o jogo em pausa")}, o projétil para no ar");
            Tecla(tecla);
            await Quadros(3);
            Confere(gota.Position.X < onde.X && gota.Position.X > onde.X - 12f, "e, ao retomar, segue de onde estava");
        }
        await Quadros(60);
        Confere(_partida.Jogador.VidaAtual < vida, "o projétil retomado ainda acerta");

        // Encostado num bloco, o tiro não nasce do outro lado
        jogador.Position = new Vector2(440, 400);
        gota = Lanca(sapo, new Vector2(519, 400), Vector2.Left);
        vida = _partida.Jogador.VidaAtual;
        await Quadros(60);
        Confere(!IsInstanceValid(gota) && _partida.Jogador.VidaAtual == vida, "um tiro que nasce dentro de um obstáculo morre ali");
        jogador.Position = new Vector2(300, 400);

        // Trocar de área
        gota = Lanca(sapo, jogador.Position + new Vector2(60, 0), Vector2.Left);
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        vida = _partida.Jogador.VidaAtual;
        await Quadros(90);
        Confere(!IsInstanceValid(gota) && !_areaAtiva.Projeteis.Any() && _partida.Jogador.VidaAtual == vida, "trocar de área leva os projéteis embora");
    }

    // ---- Save, morte e capitão ----

    private async Task TestaCombateESave()
    {
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(3);
        var sapo = Mundo.MonstroPorID(Mundo.MONSTRO_ID_SAPO_CUSPIDOR);
        Projetil2D Contra(int distancia)
        {
            var alvo = _areaAtiva.Jogador;
            _partida.MonstrosAtuais.Add(sapo); // na Praça só há um ponto de inimigo: ele não aparece
            var autor = new Inimigo2D(sapo, alvo, _areaAtiva.Grupo) { Position = alvo.Position + new Vector2(distancia + 12, 0) };
            AoInimigoDisparou(autor, Vector2.Left);
            autor.Free();
            _partida.MonstrosAtuais.Remove(sapo);
            return _areaAtiva.Projeteis.LastOrDefault();
        }
        _areaAtiva.Jogador.Position = new Vector2(200, 480);
        _partida.Jogador.VidaAtual = 40;
        SalvarJogo();
        var gota = Contra(80);
        Confere(gota != null, "há um projétil no ar na Praça");
        CarregarJogo();
        await Quadros(60);
        Confere(!IsInstanceValid(gota) && _partida.Jogador.VidaAtual == 40, "carregar um save na mesma área apaga os projéteis");

        // Morte por um projétil: volta para Casa, inteiro, e nada o segue
        _areaAtiva.Jogador.Position = new Vector2(200, 480);
        _partida.Jogador.VidaAtual = 1;
        Contra(40);
        Contra(70);
        bool emCasa = await Ate(() => _partida.Jogador.LocalAtual.ID == Mundo.LOCAL_ID_CASA, 90);
        await EsperaTransicao();
        await Quadros(60);
        Confere(emCasa && _areaAtiva is AreaCasa && _partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva && !_areaAtiva.Projeteis.Any(), "morrer por um projétil leva para Casa, sem nada no ar");
        Confere(!_areaAtiva.Jogador.Esquivando && _areaAtiva.Jogador.FracaoDaEspera == 0f, "e a esquiva recomeça pronta");

        // Dois golpes no mesmo quadro, o primeiro mortal
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(3);
        _partida.Jogador.VidaAtual = 1;
        int golpes = 0;
        List<string> Mata()
        {
            golpes++;
            return _partida.AtaqueDoMonstro(_partida.MonstrosAtuais[0]);
        }
        AtingeJogador(Vector2.Zero, Mata);
        Confere(!AtingeJogador(Vector2.Zero, Mata) && golpes == 1, "depois do golpe mortal, os outros do mesmo quadro não contam");
        await EsperaTransicao();
        await Quadros(3);
        Confere(_areaAtiva is AreaCasa && _partida.Jogador.VidaAtual == _partida.Jogador.VidaMaximaEfetiva, "e o jogador acorda inteiro em Casa");

        // Recompensas: juntas somam; separadas, cada uma tem o seu rótulo
        string[] Ganhos() => _areaAtiva.GetChildren().OfType<Label>().Where(l => l.Text.EndsWith(" ouro") && !l.IsQueuedForDeletion()).Select(l => l.Text).ToArray();
        Efeitos.Recompensa(_areaAtiva, Vector2.Zero, "ouro", 3, 2f);
        await Quadros(30);
        Efeitos.Recompensa(_areaAtiva, Vector2.Zero, "ouro", 3, 2f);
        Confere(Ganhos().SequenceEqual(new[] { "+6 ouro" }), "ganhos quase juntos se somam");
        await Quadros(78);
        Efeitos.Recompensa(_areaAtiva, Vector2.Zero, "ouro", 3, 2f);
        Confere(Ganhos().Contains("+3 ouro"), "um ganho que chega quando o anterior se apaga tem rótulo próprio");

        // O capitão se lembra da Aranha depois de vendidas as lembranças
        _partida.Jogador.Feitos.Add(Mundo.FEITO_ID_ARANHA);
        foreach (int id in new[] { Mundo.ITEM_ID_PRESA_DE_ARANHA, Mundo.ITEM_ID_SEDA_DE_ARANHA })
            _partida.Jogador.Inventario.RemoveAll(ii => ii.Detalhes.ID == id);
        if (!_partida.Jogador.Inventario.Any(ii => ii.Detalhes.ID == Mundo.ITEM_ID_PASSE_AVENTUREIRO))
            _partida.Jogador.AdicioneItemAoInventario(Mundo.ItemPorID(Mundo.ITEM_ID_PASSE_AVENTUREIRO));
        SalvarJogo();
        _partida.Jogador.Feitos.Remove(Mundo.FEITO_ID_ARANHA);
        CarregarJogo();
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_POSTO_DE_GUARDA));
        await Quadros(2);
        Confere(_partida.Jogador.DerrotouAranha && _areaAtiva is AreaPosto && _areaAtiva.Fala.Contains("Respeito"), "sem as lembranças, e depois de um save, o capitão ainda reconhece o feito");
        MoverPara(Mundo.LocalPorID(Mundo.LOCAL_ID_PRACA));
        await Quadros(2);
    }

    // ---- Teclas ----

    private void TestaTeclaDaEsquiva()
    {
        // As preferências da v0.2.0-alpha traziam Espaço em atacar, sem esquivar
        File.WriteAllText(Preferencias.Caminho, "[controles]\natacar=\"tecla:32,\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("atacar") == "Mouse esq." && Controles.Texto("esquivar") == "Espaço", "preferências antigas com o ataque padrão recebem os novos padrões");
        File.WriteAllText(Preferencias.Caminho, "[controles]\natacar=\"tecla:75,\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("atacar") == "K" && Controles.Texto("esquivar") == "Espaço", "um ataque personalizado é respeitado");
        File.WriteAllText(Preferencias.Caminho, "[controles]\natacar=\"tecla:32,mouse:2\"\n");
        Preferencias.Carrega();
        Confere(Controles.Texto("atacar") == "Espaço" && Controles.Texto("esquivar") is not ("-" or "Espaço"), $"com os dois padrões ocupados, a esquiva recebe outra tecla ({Controles.Texto("esquivar")})");
        File.Delete(Preferencias.Caminho);
        Preferencias.Carrega();
        Confere(_atalhos.Text.Contains("Espaço esquivar"), "a tela mostra a tecla da esquiva");
    }
}
