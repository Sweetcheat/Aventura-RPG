# Aventura RPG — Contexto do projeto

Referência para sessões de desenvolvimento. Atualizado em 26/12/2026. O código e
o Git são a fonte de verdade: se algo aqui divergir, corrija este arquivo.

Versão atual: **v0.11.0-alpha**, os fundamentos da magia, os equipamentos arcanos e os conjuntos universais (Fases 22-B.1 e 22-B.1-B, com os
refinamentos finais). Anteriores: `v0.10.1-alpha`, os efeitos visuais do combate e a estabilidade da memória (Fase 22-B.0); `v0.10.0-alpha`,
os arcos e o combate à distância (Fase 22-A.2); `v0.9.0-alpha`, os escudos e a
defesa ativa (Fase 22-A.1); `v0.8.0-alpha`, o começo do Ato II:
a Cidade Partida, as oficinas e a fabricação, e a cura das poções revista (Fases 21 e 21-B); `v0.7.0-alpha`, a conclusão do Ato I, a recarga das poções e as vagas de
consumível (Fases 20 e 20-B); `v0.6.0-alpha`, as habilidades ativas e as
especializações de combate (Fase 19-C); `v0.5.0-alpha`, a identidade dos protagonistas e os fundamentos de
inventário, equipamentos e itemização (Fases 19-A e 19-B); `v0.4.0-alpha`, o
gerenciamento de aventuras, o descanso, os refúgios e a sobrevivência (Fase 18-B); `v0.3.0-alpha`, a evolução do combate e a
primeira expansão além do povoado (Fases 17 e 18); `v0.2.0-alpha`, as
fundações do ARPG e os menus (Fases 16 e 16-B); `v0.1.0-alpha`, o port. As versões
são tags anotadas do Git; não há executável publicado. A próxima etapa, **não iniciada**: a 22-B.2, magia
elemental (elementos e resistências); ver o roadmap em GAME_DESIGN.md.

- Regras de trabalho e de Git: [AGENTS.md](AGENTS.md)
- Arte, fontes editáveis e licenças: [ASSETS.md](ASSETS.md)
- Visão do jogo, narrativa e roadmap: [GAME_DESIGN.md](GAME_DESIGN.md)
- A história até aqui, quem sabe o quê e os mistérios em aberto: [NARRATIVA.md](NARRATIVA.md). **Ler
  antes de escrever qualquer texto do jogo, e atualizar no mesmo commit** (rotina na seção 11)
- As ideias de 2014/2015, e o que foi feito delas: [LEGADO.md](LEGADO.md)
- Números, simulações e medições: [BALANCEAMENTO.md](BALANCEAMENTO.md)

## Arquitetura

    Godot → Partida → Motor

| Camada | Responsável por |
|---|---|
| `Motor/` (.NET 8) | Combate, HP, XP, atributos, ouro, comércio, inventário, armas, quests, loot, morte, save/load. Não depende do Godot |
| `Motor/Partida.cs` | Fachada: toda ação de gameplay passa por ela e devolve as mensagens a exibir |
| `AventuraRPG.Godot/` | Cenários, física, colisões, input, câmera, HUD, sprites, animações |

O Godot lê o estado do Motor para exibir, mas nunca calcula nem altera regras.

- `Jogo.cs`: raiz. Dona da Partida, troca de área, trata input e contém o AutoTeste.
- `Jogo.Menus.cs`: tela de título, pausa, confirmações e o começo e o fim da
  partida. `Jogo.MenusTeste.cs`: os AutoTests disso; `Jogo.CombateTeste.cs`: os da
  Fase 17; `Jogo.EstradaTeste.cs`: os da Fase 18; `Jogo.PersonagemTeste.cs`: os da 19-A;
  `Jogo.EquipamentoTeste.cs`: os da 19-B; `Jogo.HabilidadeTeste.cs`: os da 19-C;
  `Jogo.ValeTeste.cs`: os da 20; `Jogo.EscudoTeste.cs`: os da 22-A.1; `Jogo.ArcoTeste.cs`: os da 22-A.2; `Jogo.EfeitosTeste.cs`: os da 22-B.0; `Jogo.MagiaTeste.cs`: os da 22-B.1; `Jogo.JanelasTeste.cs`: os das janelas e do sono. As regras da 22-B.1-B estão em `Motor.Tests/ConjuntosTestes.cs`.
- `Jogo.Apresenta` (em `Jogo.cs`): o efeito visual de cada momento do combate. `World/EfeitoVisual.cs`: toca uma folha de `assets/efeitos`.
- `Jogo.Arco.cs`: o arco e o cajado no mundo (puxar, soltar, a mira pelo mouse ou pelo teclado). `World/Flecha2D.cs`: a flecha, o dardo e o orbe em voo.
- `Jogo.Escudo.cs`: o escudo no mundo (tecla, para onde está virado, por onde cada golpe chega, o que se vê).
- `Jogo.Habilidades.cs`: as habilidades no mundo (tecla, mira, tempos, quem está ao alcance).
- `Player/Figurino.cs`: monta a aparência e o retrato do protagonista, em camadas.
- `Player/Boneco.cs`: o corpo com a arma na mão, no mundo e no inventário.
- `Config/`: `Preferencias` (áudio, tela) e `Controles` (teclas).
- `World/AreaLocal.cs`: base das áreas. Cada Local tem uma classe `Area*` que
  monta o cenário por código.
- `World/AreaAberta.cs`: base das áreas grandes (Fase 18), com `Terreno` (o chão),
  `PontoInteresse` (o que se examina) e `Caminho` (busca de caminho).
- `World/Inimigo2D.cs`: corpo de um `Monstro` específico. Persegue e sinaliza o
  ataque (aviso, golpe, recuperação); o dano é do Motor.
- `World/Grupo.cs`: a luta em grupo de uma área (espaço, papéis, ondas, rótulos).
- `World/Projetil2D.cs`: um `Disparo` do Motor em voo.
- `World/Camadas.cs`: as camadas de colisão.
- `World/SaidaLocal.cs`: saída de área (tecla E).

Mapa:

    Jardim ⇄ Cabana ⇄ Praça ⇄ Casa
                        ├─ Posto ⇄ Ponte ⇄ Floresta ⇄ Estrada Velha ⇄ Pouso ⇄ Campanário ⇄ Ladeira ⇄ Farol
                        │    └───────── atalho ──────────────────────┘
                        └─ Fazenda ⇄ Área dos Camponeses
    Estrada Velha ⇄ Brejo do Vau (ao sul)
    Farol ⇄ Ribeira dos Espelhos ⇄ Ponte dos Nove Arcos ⇄ Alto da Vigia
    Farol ⇄ Pouso (atalho: o canal, aberto pela comporta)

## Funcionalidades

18 locais, 7 quests, combate com vários inimigos por área (HP, ataque e cadência
próprios), armaduras, achados, loot, XP e nível, atributos, comércio, inventário, troca de arma,
poções e save/load.

### Regras de personagem e combate (Fase 16)

- **Atributos** (`Jogador`): Força, Agilidade, Vigor e Inteligência, 3 pontos por nível. Dano,
  ritmo, crítico e vida são derivados (`DanoCom`, `IntervaloCom`,
  `CriticoCom`, `VidaNatural`, `VidaMaximaEfetiva`, `CuraCom`); nível e pontos livres também, e não são
  salvos. Cada `Arma` diz quanto aproveita cada atributo.
- **Cadência**: o intervalo é do Motor; o relógio é do Godot
  (`Jogo._PhysicsProcess`). `AtacarInimigo` golpeia na hora, sem esperar: os
  AutoTests a chamam direto.
- **Alvos**: o Godot manda quem está ao alcance e do mesmo lado, do mais próximo
  ao mais distante; o Motor limita pela arma (`AlvosMaximos`).
- **Inimigos**: avisam (parados, com "!"), golpeiam e se recuperam. Quem sai do
  alcance durante o aviso não é atingido. Alcance, passo e aviso de cada um:
  `Inimigo2D.Folhas`.
- **Comércio**: `Local.Loja`. Na Cabana, poções e redistribuição de pontos; na
  Praça, a Faca de Caça e a venda de lembranças (nunca as que uma quest aberta
  pede). O ponto de cada mercador é `AreaLocal.PontoLoja`.
- **Pausa**: uma regra só, `Jogo.EmPausa` (ver Menus). O `Jogo` é `Always` e a
  área, `Pausable`. O que for de gameplay e viver no `Jogo` precisa perguntar
  `EmPausa`; o que viver na área para sozinho. Projéteis: criar na área.
- Painel novo: herda de `PainelJanela` e abre por `Jogo.AlternaPainel`. Se o texto depende do que se
  escolhe, ver "Janelas de tamanho fixo".

### Combate em grupo (Fase 17)

- **Defesa**: todo ataque ao jogador passa por `Jogo.AtingeJogador(origem, ataque)`,
  que pergunta se ele está intocável antes de chamar o Motor. Um bloqueio entra ali.
- **Esquiva** (`Jogador2D`): só espaço e tempo, sem regra no Motor. Um pedido feito
  até 0,15 s antes da hora é lembrado. Durante ela não se golpeia.
- **Grupo**: atualizado pela área antes dos inimigos. Com até 3 atentos, cada um age
  sozinho. Inimigo novo: uma linha em `Inimigo2D.Folhas`, com peso e raio.
- **Colisão**: inimigos comuns não bloqueiam ninguém (o `Grupo` os separa e o
  jogador anda mais devagar contra eles); os grandes, sim. Cenário novo fica na
  camada 1, a padrão, e detém também os projéteis.
- **Projétil**: `Partida.Disparar` registra, `AcertoDoDisparo` fere uma vez, mesmo
  morto quem disparou, e `DisparoPerdido` encerra. Vive na área: para na pausa e
  some na troca de área, na morte e ao carregar. Não é salvo.
- **Mensagens**: em grupo, o painel mostra 2 linhas em vez de 5, para não cobrir
  avisos.
- **Obstáculos**: sem passagem direta até o jogador, seguem o `Caminho` (Fase 18).
- **`Jogador.DerrotouAranha`**: feito narrativo, salvo entre os `Feitos`. Saves anteriores o deduzem
  da presa ou da seda no inventário; quem já vendeu as duas precisa vencê-la outra vez.
- **Sorteios**: `GeradorNumeroAleatorio.Semear` os torna repetíveis (só em testes e
  na arena).

### Além da Floresta (Fase 18)

Os dados da região estão todos em `Motor/Mundo.Estrada.cs`.

- **Feitos** (`Jogador.Feitos`): números salvos para sempre. Vencer a Aranha, chegar
  a um lugar e examinar um achado são feitos, e é deles que dependem passagens
  (`Passagem`), achados e quests (`Quest.Feitos`). Nunca reaproveitar um número.
- **Achados** (`Achado`): o que se examina uma vez, com texto, recompensa e condições
  (um feito, um encontro vencido, um item gasto). O Motor decide tudo; a área só diz
  onde fica (`Ponto`, `Bau`) e muda o desenho em `aoRefletir`.
- **Encontros** (`Local.Povoa`): grupos com nome. A área dá o centro e o raio, e o
  lugar de cada um desvia de objetos e água. Acordam juntos e desistem a 380 px.
- **Repovoamento**: `RepovoaNoDescanso`. O que se venceu continua vencido ao sair,
  voltar, salvar e carregar, até o descanso: no fogo do Pouso, numa cama, entrando
  na Casa ou morrendo. No Prólogo, segue por porta.
- **Armadura**: `Jogador.DanoRecebido`. Valor fixo, um terço sempre passa.
  `Monstro.IgnoraArmadura` a atravessa. Um escudo entra em `Jogo.AtingeJogador`.
- **Terreno**: o mapa é uma máscara de baixa resolução (estrada, terra, água, outro
  chão) pintada com faixas e manchas; um shader a desenha e a colisão da água sai
  dela. A camada 16 (`Camadas.Agua`) detém corpos, e não projéteis.
- **Caminho**: um mapa de distâncias a partir do jogador, em células de 16 px e até
  640 px, serve a todos os inimigos. Só é refeito quando alguém sem passagem direta
  pergunta e o jogador mudou de célula.
- **Ataques**: `Inimigo2D.Folhas` ganhou `Investida`, `Area` e `Leque`. Cada um tem o
  seu aviso desenhado no chão.
- **Leitura**: `UI/PainelLeitura`. Pausa o jogo, e E também a fecha.
- **Silêncio**: `AreaLocal.Abafada` passa os efeitos por um filtro, e a música vazia
  cala o tema. Em Campanário, até o sino tocar.

Lugar novo: `Local` e encontros no Motor, uma classe `AreaAberta`, uma linha em
`Jogo.CriaArea`. Os AutoTests conferem que se chega a pé a tudo.

### O vale e a Cidade (Fase 20)

Os dados estão todos em `Motor/Mundo.Vale.cs`. De Campanário (sino tocado) desce-se à Ladeira da
Névoa e ao Farol da Baixada, segundo refúgio do Ato I: cama, fogo, loja e três sobreviventes. A
Ribeira abre a Ponte quando Téo vira o espelho; o Alferes guarda o portão da Ponte; no Alto da
Vigia, o último espelho mostra a Cidade.

- **Quests**: "A luz no fundo do vale" (principal, do Campanário ao Alto), "Quem levou o sino
  pequeno" (Ladeira, Ribeira, Ponte, e de volta ao Farol) e "Um recado que se vê" (do Farol ao
  Pouso, pelo canal). `Quest.ConcluiSozinha` encerra no último feito, sem entrega.
- **Inimigos** (`Inimigo2D.Folhas`): Traça (`Foge`: morde e se afasta, cruza a água), Vigia
  (`Linha`: estocada reta, que o cenário detém), Reflexo (`Surge`: some e reaparece na marca),
  Acendedor (`Socorre`: atira, ou devolve vida a um aliado; um golpe interrompe) e Alferes
  (`Linha` e `Area`; abaixo da metade da vida, emenda duas estocadas).
- **Socorro**: `Partida.QuemSocorrer` escolhe e `Partida.Socorrer` cura quem foi escolhido, só no
  mesmo encontro.
- **Requisitos**: `Equipamento.NivelExigido`, `ForcaExigida`, `AgilidadeExigida`,
  `VigorExigido`, comparados com os atributos sem joias. Valem ao equipar, ao redistribuir e ao
  carregar: a peça que deixa de caber volta à mochila.
- **Joias**: `Armadura` com `Slot` de anel ou amuleto. Somam atributo, vida, ritmo, crítico ou cura
  das poções; não têm desenho no corpo.
- **Vagas de consumível** (Fase 20-B, `Partida.Consumiveis`): duas (`Jogador.VagasDeConsumivel`), cada uma
  com 0 (esvaziada), `Jogador.NuncaMexida` (livre), `Jogador.MelhorCura` (automática: `PocaoIndicada` escolhe pelo que falta de vida) ou o
  ID de um `Consumivel`. A vaga guarda a escolha, nunca o item: mexer nela não gasta nem cria nada, e
  acabado o item ela continua. Uma escolha nunca se repete nas duas: elas trocam. Vão para o save
  (`Consumiveis`, campo novo do save 8; ausente = automática e vazia, o jogo de sempre). As teclas são
  globais (`Controles.Consumiveis`): a primeira continua sendo a ação `usar_pocao`, para respeitar quem
  já a trocou; a segunda, `usar_consumivel_2`, é T ou, se ocupada, a primeira livre de uma lista. Na
  tela, `CintaItens`; escolhe-se em `PainelInventario` (arrastar, 1 e 2 sobre o item, ou os botões).
- **Consumível novo** (mana, elixir, pergaminho): uma classe que herda de `Consumivel` e um caso em
  `UsarConsumivel`, `RecargaDe` e `EsperaDe`. Teclas, cinta, mochila e save já o aceitam; recarga
  própria que precise sobreviver ao save pede um campo, como `RecargaDaPocao`.
- **Recarga das poções** (Fase 20-B): `Partida.EsperaDaPocao` (5 s) e `RecargaDaPocao`, uma só para
  todas, conferida em `UsarPocao`. Corre em `PassaTempo`, como as das habilidades: em pausa, não. Vai
  para o save (campo novo do save 8; ausente vale 0) e não conta como mudança não salva. `Descansa`
  a zera, e por isso a Casa, a cama, o fogo e a morte também; mudar de lugar, não. A cinta mostra a
  sombra e os segundos (`CintaItens.MostraEsperas`). Poção de cura nova: nada a fazer.
- **Mapa** (tecla N, `UI/PainelMapa`): lugares visitados pelo nome, vizinhos como "?", passagens
  fechadas tracejadas, refúgio e destino das aventuras. Um lugar novo pede uma posição em `Lugares`.
- **A cena da Cidade**: `AreaAlto.Revela` move a câmera e `VistaDaCidade`, toda desenhada por código,
  acende e apaga. O jogo não para. O feito é registrado no começo dela.
- `Jogo.VendoAntes`: enquanto algo acontece antes do texto, E e as saídas esperam, só naquela área.

### A Cidade Partida (Fase 21)

Dados em `Motor/Mundo.Cidade.cs`; áreas em `World/AreaSoleira`, `AreaEstalagem`, `AreaOficios`,
`AreaCandeias` e `AreaJanela`. A história está em NARRATIVA.md.

- **Caminhos**: do Alto da Vigia (visto o último espelho) à Soleira, e dela à Estalagem, ao Pátio dos Ofícios
  e à Rua das Candeias. Do Pátio, um bote até o Farol: a grade se abre do lado da Cidade.
- **Quests**: "A janela que não se apagou" (principal; começa na trilha do Alto ou ao entrar), "Notícias
  para o Farol", "Quatro jeitos de contar" e "Uma luz a mais". Todas `ConcluiSozinha`.
- **Vários balcões num Local**: `Local.Lojas`. `Local.Loja` continua sendo a primeira, e nada mudou para quem
  tem uma só. A `Partida` procura em todas; `AreaLocal.LojaPerto` diz com quem se fala, e a área com mais de
  um balcão a sobrescreve.
- **Campânula** (`World/Campanula2D`): um `Disparo` que não voa. Cai onde o jogador estava, e a sombra no
  chão mostra quando. `Cobre` em `Inimigo2D.Folhas` a escolhe: o Apagador larga uma; o Mestre da Ronda, uma
  no meio e quatro em volta. No Motor é um disparo como os outros.
- **Interiores**: `AreaInterior` monta sala, paredes e porta com os ladrilhos da Casa. Um interior novo diz o
  tamanho e põe a mobília.
- **Gente na rua**: `Passante`, só apresentação; não barra o jogador nem conversa.
- **Descanso**: a Estalagem tem fogo, cama e refúgio, de graça.
- **Save**: versão 9. Só entraram IDs novos, sem migração; a versão muda para que a v0.7.0-alpha reconheça
  um save futuro em vez de o dar por corrompido, e para guardar o original (`.v8`). Um save do fim do Ato I abre no Alto com a trilha.
- **As áreas por código bastaram** para um distrito de 2200x1430: abre em 0,14 s e custa o mesmo por quadro
  que as do vale. O que cresceu foi o tamanho dos arquivos, e não a complexidade.

### Oficinas e fabricação (Fase 21-B)

Dados em `Motor/Mundo.Oficinas.cs`, regras em `Motor/Partida.Oficina.cs`, tela em `UI/PainelOficina.cs`.

- **Receita** (`Motor/Receita.cs`): ID, oficina, resultado e quanto rende, ouro, ingredientes e, se for o caso, o
  `FeitoExigido` com o `Aviso` de quem ainda não o tem. Determinística.
- **Oficina**: nome, artesão, verbo e o achado da conversa que a abre. Está em `Loja.Oficina`: comprar e fabricar são
  coisas separadas, na mesma pessoa. No Pátio, E junto à forja, ao caldeirão ou à bancada; ou pela loja.
- **`Partida.Fabricar(receita, vezes)`** é tudo ou nada: `ImpedeFabricar` confere (receita do `Mundo`, oficina neste
  Local, quantidade de 1 a 99, molde, material livre, ouro) e só então gasta e entrega por `Recebe`. A tela usa a
  mesma `ImpedeFabricar` para explicar, e não decide nada. Equipamento: um por vez, e só quem não o tem.
- **Livre** (`Jogador.QuantidadeLivre`) é o que não está em uso nem reservado por uma quest aberta. Vale para
  fabricar e para vender.
- **Categorias** (`Mundo.CategoriaDe`): equipamento, consumível, item de quest (sem preço), **material** (ingrediente
  de alguma receita) e lembrança. Ninguém marca um material: basta entrar numa receita. "Vender lembranças" leva só
  as lembranças; material se vende um a um (`Partida.Vender`), de propósito. A mochila diz para que cada um serve.
- **De onde vem** (`Partida.OndeObter`): os monstros que o deixam, só nos lugares já visitados.
- **Diário**: a aba Receitas (setas para os lados) aparece depois da primeira conversa com um artesão.
- **Save**: nada novo. Uma receita é conhecida por causa de feitos que o save já guarda; a versão continua 9.

#### Uma receita nova

1. Um `RECEITA_ID_*` (nunca reaproveitar) e um `Receitas.Add(new Receita(...).Com(item, quantos))` em
   `ColoqueReceitas`. Se o resultado já existe, **acabou**: a tela, o diário, a mochila, a proteção da venda e os
   testes gerais a pegam sozinhos. Só a contagem de receitas em `ReceitasDoMundo` muda.
2. Resultado novo: o item em `ColoqueItensDasOficinas` e a arte (ASSETS.md, "Um equipamento novo").
3. Se depende de algo achado: `FeitoExigido` e `Aviso`, na voz do artesão (NARRATIVA.md, seção 11).
4. Ingredientes: só do que volta. `ReceitasDoMundo` recusa item de quest, item sem fonte renovável, chance abaixo
   de 30%, resultado que vira ingrediente e poção que saia mais cara que na loja.
5. Meça e anote em BALANCEAMENTO.md.

Oficina nova: um `static readonly Oficina`, o `Loja.Oficina` do mercador e um ponto na área (`AreaOficios.Oficinas`).

### Escudos e bloqueio (Fase 22-A.1)

Dados em `Motor/Mundo.Escudos.cs`, a peça em `Motor/Escudo.cs`, regras em `Motor/Partida.Escudo.cs`, o mundo em
`Jogo.Escudo.cs`.

- **Quem decide o quê**: o Godot diz se a tecla está segura (`SeguraEscudo`), que houve um golpe (`AbreGuarda`) e por
  onde cada ataque chega (`Chegada`: o ângulo entre a frente do jogador e a origem dele, medido no instante em que
  chega, e se é bloqueável). O resto é do Motor: se o escudo está de pé (`EscudoErguido`, `ImpedeEscudo`), quanto segura,
  quanto custa e se a guarda se rompe. O resultado fica em `UltimaDefesa`, um objeto novo por golpe, e a apresentação o lê.
- **A conta**, em `Partida.FereJogador`: Revide, armadura, escudo, Brado. O escudo tira a sua porcentagem do que
  passou pela armadura, conforme a `Natureza` do dano (`Fisico` ou `Magico`; está no `Monstro`). Pelo menos 15% do dano sorteado
  sempre passa por ele.
- **O preço é o fôlego** das habilidades: uma carga segura `Sustento` pontos de dano (mínimo de 0,1 por golpe), e ele não
  volta com o escudo erguido. Sem fôlego para o golpe, segura o que der e a guarda se rompe por 2 s; ainda se anda,
  golpeia e esquiva.
- **O próprio golpe abre a guarda** por `Escudo.Abertura`, acerte ou não. Habilidade em curso, esquiva e avanço
  também a baixam. Segurar o ataque com o escudo seguro não golpeia: é preciso um toque.
- **Para onde ele aponta** (`Jogador2D.Frente`): oito direções, pelas teclas de mover. Erguido parado, vira-se para quem está
  prestes a golpear, ou para o inimigo mais próximo; depois não persegue ninguém. Soltar uma tecla da diagonal 0,07 s antes da outra não o vira.
- **De onde vem o golpe** (`Inimigo2D.RumoDoGolpe`): da posição do inimigo; numa investida, do lado de onde ele correu;
  num projétil, do rumo dele. `Bloqueavel` é falso no que surge debaixo dos pés (Reflexo) e no que cai do alto (campânula),
  e um escudo riscado sob a marca o diz a quem leva escudo. Uma investida segura de frente para ali.
- **Nada disso vai para o save**: carregar, morrer e trocar de área começam de escudo baixo. O fôlego vai, e por isso
  carregar não o devolve. A versão continua 9. Uma versão anterior do jogo não abre um save que tenha estes itens: diz que está
  corrompido, sem estragar o arquivo.
- **Tecla**: `bloquear`, Ctrl ou botão do meio. Se o jogador já os usava, a ação procura outra livre. Perder o foco da janela a solta.

#### Um escudo novo

1. **O item**: um ID e um `new Escudo` em `ColoqueEscudos`, com `Fisico`, `Magico`, `Angulo`, `Sustento`, `Passo`, `Abertura` e
   `Material` (o som do bloqueio). Requisitos e bônus são os de qualquer peça. O lugar (a outra mão, com arma de uma mão)
   e a comparação já o aceitam. E de onde ele vem: loja, achado ou receita.
2. **A arte**: três vistas em `escudos.txt`, o ícone em `itens.txt` e uma linha em `Boneco.FolhasDosEscudos` ([ASSETS.md](ASSETS.md)).
3. **Os testes**: `EscudosDoMundo` confere as faixas dos números; os AutoTests, as vistas, a ficha e a janela.
4. **Medir**: `--escudo=<ID>` na Arena, com as táticas Muralha, Escuda e Alterna, e anotar em BALANCEAMENTO.md. `--variante` experimenta
   números sem mexer no item.

Inimigo novo: se o dano é de som ou de luz, `Natureza = Natureza.Magico`; o resto não pede nada.

### Arcos e combate à distância (Fase 22-A.2)

Dados em `Motor/Mundo.Arcos.cs`, a peça e a flecha em `Motor/Arco.cs`, regras em `Motor/Partida.Arco.cs`, o mundo em
`Jogo.Arco.cs` e `World/Flecha2D.cs`.

- **Quem decide o quê**: o Godot conta o tempo da puxada, sabe para onde se mira e por onde a flecha passa. O Motor faz a flecha
  (`SoltarFlecha`, `SoltarFlechas`), diz se ela ainda pode ferir alguém (`Fere`) e quanto dói (`AcertoDaFlecha`).
- **A flecha guarda os números do instante em que saiu** (arma, dano, crítico, porcentagem). Trocar de arma, de armadura ou de
  atributo com ela no ar não muda nada nela. Só fere quem ainda não feriu e enquanto lhe restarem alvos: um, na comum; as de um
  Leque dividem a lista de feridos.
- **O voo** (`Flecha2D.Varre`): cada passo varre o trecho inteiro, a começar do corpo de quem atira, e por isso nada é pulado por
  uma flecha rápida nem por um alvo encostado. Acerta o primeiro do caminho, seja quem for. O cenário a detém; a água, não. A linha
  de mira usa a mesma conta: o que ela mostra é o que aconteceria agora.
- **Puxar, soltar, recuperar.** Um toque no ataque já é um tiro inteiro; segurar repete. A Agilidade apressa a puxada e o
  intervalo. Durante a puxada anda-se à fração `Passo` do arco; depois do tiro, à metade. Segurar `bloquear` deixa a corda puxada até se
  querer soltar. A recuperação é a própria `_recargaGolpe`, comum a todas as armas: trocar nunca a encurta.
- **O que desfaz a puxada**, sem flecha e sem custo: esquivar, trocar de conjunto, usar uma habilidade, abrir um painel, carregar,
  mudar de área e sofrer dano (menos num arco `Firme`).
- **Mira** (`AtualizaMira`): vale o último aparelho usado para apontar. Mouse: o cursor, sem ajuda nenhuma. Teclado: um inimigo à vista e ao
  alcance, primeiro os que já notaram o jogador e os da direção apertada; escolhido, não muda durante a puxada. Sem ninguém, para a frente.
- **Flechas e áreas**: vivem na área e param com a pausa. Mudar de lugar, morrer e carregar as descartam, nos dois lados.
- **Inimigos feridos de longe** (`Inimigo2D.Provoca`): por 6 s percebem quem atirou a até 700 px, e chamam os vizinhos do mesmo
  encontro. Quem não tem caminho até lá recua para fora da vista, em vez de servir de alvo. Uma flecha comum não corta o aviso de quem
  ataca de longe; a perfurante corta.

**Os três conjuntos são iguais** (Fase 22-B.1-B, por decisão do proprietário): qualquer arma cabe em qualquer um, com escudo ou não
(`Equipamento.Cabe`). Até a 22-B.1, o terceiro era só de arcos e cajados. F passa pelos conjuntos que têm arma; `conjunto_1`, `conjunto_2` e `conjunto_3` (Z, X e V) vão direto, e dizem quando
o conjunto está vazio. Todo arco é de duas mãos. Os benefícios são só os do conjunto em uso, e a trava em combate é a de sempre.

| Trocar de conjunto... | O que acontece |
|---|---|
| puxando a corda | A puxada se desfaz, sem flecha |
| com flechas no ar | Seguem, com os números do arco |
| na recuperação de um tiro | A recuperação continua inteira com a outra arma |
| durante a esquiva | Troca; a esquiva segue |
| de escudo erguido | A guarda baixa: o arco não leva escudo |
| no preparo de uma habilidade | Interrompe-a, sem devolver fôlego nem recarga |
| com recargas e fôlego a meio | Não mexe em nenhum dos dois |

#### Um arco novo

1. **O item**: um ID e um `new Arco` em `ColoqueArcos`, com `Puxada`, `Passo`, `Alcance` (1 = 50 px), `Velocidade` (da flecha, na mesma medida
   por segundo) e, se for o caso, `Firme`. O resto é de qualquer arma. E de onde ele vem: loja, achado ou receita.
2. **A arte**: [ASSETS.md](ASSETS.md), "Um arco".
3. **Os testes**: `ArcosDoMundo` confere as faixas; os AutoTests, a folha, o ícone e a ficha.
4. **Medir**: um personagem com ele em `Arena.Personagens`, nas táticas Arqueira, Fixa e Hibrida. `--arco=...` experimenta números sem mexer no
   item.

#### Um projétil ou uma habilidade à distância

- Uma habilidade de flechas é uma `Habilidade` com `Forma.Tiro` (uma flecha, até `Alvos` inimigos) ou `Forma.Leque` (várias, abertas em
  `Abertura` graus). `Interrompe` corta o aviso de quem ela fere. O resto é como em qualquer habilidade (abaixo).
- Outra arma que solte projéteis é uma `ArmaADistancia`: `Flecha2D` escolhe o desenho pelo tipo de dano dela.

### Magia (Fase 22-B.1)

Dados em `Motor/Mundo.Magia.cs` (itens) e `Mundo.Habilidades.cs` (feitiços); a peça em `Motor/Cajado.cs`, sobre `Motor/ArmaADistancia.cs`, que
o `Arco` também usa; a mana, a Barreira e a poção em `Motor/Partida.Magia.cs`. No mundo, os mesmos `Jogo.Arco.cs`, `Jogo.Habilidades.cs` e `Flecha2D`.

- **Inteligência** começa em 5, como os outros. Dá mana máxima (`Jogador.ManaMaxima`) e dano a quem a declara (`Arma.EscalaInteligencia`; o feitiço é uma
  porcentagem do golpe do cajado, mais `Cajado.Feitico`). Não toca em custo, recarga, regeneração, poção nem defesa.
- **Mana**: máxima de 30, +1 por nível e +2 por ponto de Inteligência acima de 5. A *natural* é a mesma conta sem a Inteligência, e é dela que se tiram
  a regeneração e a poção. Em combate não volta sozinha; o dardo que acerta devolve 3% da natural por segundo do seu intervalo; em paz, 12% por segundo.
  Descansar, dormir e acordar depois de cair a enchem. Subir de nível e vestir um anel aumentam o máximo, e não a enchem.
- **O dardo** é uma `Flecha` com `Guia` (graus por segundo que corrige). Só procura quem está à frente e à vista; atrás de um muro, não. O mouse mira
  como no arco, e no teclado o alvo é o mesmo.
- **Feitiço** é uma `Habilidade` com `Mana` e `Custo = 0`: aprender, atalhos, recarga, preparo, interrupção e save são os de sempre. A mana é cobrada
  ao usar; interromper não a devolve.
- **Barreira** (`Forma.Si`): absorve o que passou da armadura, do escudo e do Brado. Não se soma a outra, acompanha a troca de arma e de lugar, e não vai para
  o save: carregar a desfaz, e a recarga continua.
- **A barra de mana** só existe para quem tem um cajado num conjunto, seja qual for dos três (`Partida.UsaMagia`).
- **As vestimentas** (Fase 22-B.1-B) são `Armadura` com quatro propriedades novas, todas do Motor: `Mana` (máxima; vestir não a enche), `Feitico` (% de dano,
  que se soma ao do cajado em `Jogador.FeiticoCom`, e só vale com um na mão), `Retorno` (% a mais da mana que o dardo devolve) e `Resguardo` (proteção só contra golpes de
  `Natureza.Magico`, valha ou não a armadura contra eles; um terço do golpe passa sempre). Custo, recarga e poções não dependem de peça nenhuma.
- **Tipo do dano**: `Arma.TipoDeDano` (`Fisico` ou `Arcano`) vai na `Flecha` e no `Golpe`, com o dano, o crítico e o efetivo. A tela escolhe o efeito por ele.
- **Save 11**: Inteligência, mana e a espera da poção de mana. Uma aventura anterior abre com 5 de Inteligência, a mana cheia, os mesmos pontos e, se já os
  tinha distribuído, uma redistribuição de graça (`FEITO_ID_PODE_REPENSAR`).

| Trocar de conjunto... | O que acontece |
|---|---|
| com dardo ou orbe no ar | Seguem, com os números do cajado |
| no preparo de um feitiço | Interrompe-o, sem devolver a mana nem a recarga |
| com a Barreira erguida | Continua, com o que lhe resta |
| com mana, fôlego ou recargas a meio | Não mexe em nenhum |

**Um cajado novo**: um ID e um `new Cajado` em `Mundo.Magia.cs`, com `Puxada`, `Passo`, `Alcance`, `Velocidade` e, se fizer diferença, `Guia`, `Largura` e
`Feitico`; de onde ele vem; 16 quadros em `cajados.txt`, a linha em `Boneco` e o ícone (ASSETS.md); um personagem em `Arena.Personagens`, e medir.

**Uma vestimenta nova**: um ID e uma `Armadura` em `Mundo.Magia.cs`, com `InteligenciaExigida` se for avançada; de onde ela vem; a arte (ASSETS.md); e medir, com
`--armadura=<ID>` na Arena e a tabela do simulador.

**Um feitiço novo**: os passos de uma habilidade (abaixo), com `Arma = TipoDeArma.Cajado`, `Custo = 0` e `Mana`. O efeito visual entra em `Jogo.Apresenta`.

**Para a 22-B.2**: um elemento é um valor em `TipoDeDano`, dito pela arma ou, se o feitiço tiver o seu, por uma propriedade em `Habilidade`. A resistência do
monstro entra num só ponto, `Partida.GolpeiaMonstro`, que já recebe o tipo; o que foi mitigado e a condição deixada vão no `Golpe`. Os golpes dos
monstros têm outra classificação (`Natureza`, físico ou mágico), que é a dos escudos: não convém juntar as duas antes de haver defesa por elemento.

### Menus, preferências e teclas (Fase 16-B)

- **Título**: `_partida` nula = tela de título (`UI/TelaTitulo.cs`). `ComecaPartida`
  recebe uma partida pronta e limpa tudo da anterior; `MostraTitulo` faz o inverso.
- **Pilha de menus** (`_menus`): só o do alto aparece; Esc fecha um de cada vez
  (`Volta`) e, sem nada aberto, pausa. O jogo só corre sem menu, sem painel, fora
  de uma transição e com partida. Menu novo: herda de `PainelJanela` e abre por
  `AbreMenu`.
- **Preferências**: `user://preferencias.cfg`, separado do save. Valem na hora e
  são gravadas ao fechar as opções. Valor inválido vira o padrão, um a um.
- **Áudio**: canais `Musica`, `Efeitos` e `Ambiente` (`default_bus_layout.tres`)
  sob o `Master`. Todo tocador novo escolhe um canal. M é o mesmo "Calado" do menu.
- **Teclas**: o padrão é o `project.godot`; `Controles` aplica as escolhas sobre o
  Input Map. Ação nova: entrada no `project.godot` e uma linha em
  `Controles.Acoes`. Texto que cita uma tecla usa `Controles.Texto(acao)`, nunca a
  letra. As ações `ui_*` (setas, Enter, Esc) não são configuráveis, para os menus
  nunca ficarem inacessíveis. Uma tecla serve a uma ação só, e o menu não deixa
  uma ação perder a última. Exceção: uma ação criada depois, cuja tecla padrão o
  jogador já deu a outra, começa vazia ("-") até ele escolher; a esquiva, o bloqueio e a segunda vaga de consumível procuram
  outra tecla livre. Eventos de controle no `project.godot` são preservados.
- **Tela**: janela ou tela cheia, tamanhos em que a arte fica uniforme (1280x720,
  1920x1080, 2560x1440, 3840x2160), tremor da câmera, clarões reduzidos e retrato
  dinâmico ou clássico.

### Refúgio, morte e descanso (Fase 18-B)

Cinco coisas separadas, cada uma com o seu método na `Partida`:

| Ação | Onde | O que faz |
|---|---|---|
| Salvar | F5, pausa, cama | Grava a aventura. Mais nada |
| `Descansar` | Fogo do Pouso (`Local.TemDescanso`) | Cura e repovoa |
| `Dormir` | Cama da Casa, hospedagem do Pouso (`TemCama`) | O mesmo, e enche o descanso. Só com sono (abaixo) |
| `DefinirRefugio` | As mesmas camas (`PodeSerRefugio`) | Muda onde se acorda. Mais nada |
| Entrar na Casa | Porta | Cura e repovoa, como sempre |

- **Refúgio** (`Partida.Refugio`, o checkpoint): começa na Casa e só muda quando o
  jogador pede. Ausente ou inválido no save, vale a Casa. Aparece na ficha (C), no
  painel da cama e na tela da morte.
- **Morte** (`Partida.MorreuNaMaoDo`): o Motor resolve tudo de uma vez (25% do ouro,
  cura, repovoamento, chegada ao refúgio) e deixa o relato em `UltimaMorte`. O
  `Jogo.Cai` só conta: é uma transição, com a cena parada, os painéis fechados e as
  teclas mortas, e a área nova nasce no escuro, junto à cama. Detectar a morte pela
  `UltimaMorte`, nunca pela troca de Local. A arena dispensa a cena
  (`ApresentaMorte`).
- **Descanso** (`Jogador.Descanso`): uma reserva de experiência. Cada inimigo
  derrotado rende 25% a mais, tirados dela, até acabar. Enche ao dormir (um quinto do
  que o nível pede), nunca soma, não passa com o tempo, não se perde ao morrer e é
  salva. Quests e achados não a usam.
- **Espera do sono** (`Partida.EsperaDoSono`): dormir pede a reserva gasta e `Partida.EntreSonos` (300 s) desde o último sono. É da aventura, e não da cama.
  Passa em `PassaTempo`, que só corre com o jogo andando: nem em pausa, nem com uma janela aberta, nem no título. Morrer, viajar, salvar e carregar não a
  mudam. `Partida.ImpedeDormir` diz por que não dá; um pedido recusado não muda nada. Só vale para dormir: o fogo, o refúgio, salvar e entrar em casa são
  os de sempre, e onde há cama há sempre uma dessas curas. No save é `EsperaDoSono`, campo novo e opcional da versão 12: ausente vale 0, e por isso a
  versão do formato não mudou.
- **Atalho** (`Passagem.Tranca`): uma passagem cujo feito é um `Achado` se destranca
  pela própria saída, do lado onde o achado fica (`Partida.TrancaDaqui`); do outro, a
  dica diz que está trancada. Atalho novo: a `Passagem` nos dois Locais, o `Achado`
  de um lado e um `Ponto` na área.

Lugar seguro novo: as marcas no `Local` e `CriaCama` na área.

### Aventuras salvas (Fase 18-B)

`Motor/Aventuras.cs`: seis espaços, um arquivo por aventura, em
`user://aventuras/` (`%APPDATA%\Godot\app_userdata\AventuraRPG.Godot\aventuras`).

| Arquivo | O que é |
|---|---|
| `aventuraN.json` | A aventura do espaço N |
| `aventuraN.json.v1` a `.v8` | O original de uma versão anterior, antes do primeiro salvamento por cima |
| `aventuraN.json.excluida` | A última aventura excluída ou substituída ali. O jogo não a lista; para recuperá-la, tirar o `.excluida` do nome com o espaço vazio |
| `ultima.txt` | A última usada, que Continuar abre. Sem ele, vale a data do salvamento |
| `migrada.txt` | A impressão digital do save único já trazido, e para onde |

- **A partida pertence a um espaço** (`Jogo._espaco`) do começo ao fim. F5, F9,
  salvar na pausa e na cama só mexem nele. Abrir outra cria uma `Partida` nova.
- **Nova aventura** ocupa o primeiro espaço vazio. Sem nenhum, o jogador escolhe qual
  substituir e confirma. Depois vem a criação do personagem; a antiga só sai no primeiro salvamento da nova. Até lá, F9
  não a carrega (`_saveDestaPartida`).
- **Arquivo mudado por fora** (`_conteudoVisto`): outra janela do jogo ou uma cópia
  restaurada. Salvar pergunta antes.
- **Isolamento**: cada espaço é examinado sozinho. Corrompido, de versão futura ou
  preso por outro programa, ele mostra o motivo e os outros abrem.
- **Preferências** continuam globais, em `preferencias.cfg`.

**Migração**: ao abrir, `Aventuras.Migrar` copia o antigo `user://save.json` para um
espaço livre. O original nunca é alterado nem apagado, e continua servindo às versões
antigas. A impressão digital é anotada antes de a cópia aparecer: interrompida em
qualquer ponto, a próxima abertura termina ou recomeça, sem duplicar, e uma aventura
migrada e excluída não volta. Se uma versão antiga salvar de novo, o save novo entra
como outra aventura.

`SalvarJogo` e `CarregarJogo` agem; `PedeSalvar` e `PedeCarregar` perguntam antes, se
algo se perderia. `Salvamento.Examinar` distingue save ausente, corrompido, de versão
futura e sem acesso. Não há salvamento nem carregamento automático.

O arquivo guarda IDs e números; level, dados do Mundo e tudo que é visual são
reconstruídos. Um arquivo inválido não altera a partida. A escrita vai para um
temporário, é forçada ao disco e só então substitui o save anterior.

O formato tem versão (`Salvamento.VersaoAtual`, hoje 12). A 12 separa a vaga de consumível em que nunca se mexeu da que se esvaziou (abaixo) e
traz as vestimentas; as peças ficam nos conjuntos em que estavam. A 11 trouxe a magia; a 10, os arcos e o terceiro conjunto, que num save anterior começa vazio; a 9, só os
itens, lugares e quests da Cidade; a 8, os lugares visitados, para o mapa, e as joias; a 7, as habilidades; a 6, o
lugar de cada peça e o conjunto em uso; a 5, nome e aparência; a 4, refúgio,
descanso, tempo de jogo e data do salvamento; a 3, feitos, armadura, objetivos de
quest e o encontro de cada monstro. Todas as anteriores são lidas sem perda. Saves da
v0.1.0-alpha (sem versão) são convertidos ao carregar: o nível nunca diminui, a vida
mantém a proporção e os pontos dos níveis ganhos ficam livres. Versão futura é
recusada. O tempo de jogo não conta como progresso (`ParaTexto`). Se a
distribuição de pontos ficar impossível (regra mudou), os pontos voltam para o
jogador em vez de o save ser recusado.

### Criação e identidade do personagem (Fase 19-A)

- **Criação** (`UI/PainelCriacao.cs`): Nova aventura abre a escolha do protagonista e
  do nome. A `Partida` só nasce ao confirmar, e o arquivo, só ao salvar: desistir (Esc
  ou Voltar), em qualquer ponto, não muda nada.
- **Nome** (`Motor/Identidade.cs`): até 16 caracteres, começando por letra; letras
  latinas com acento, números, espaço, hífen e apóstrofo, que é o que a fonte Aventura
  desenha. `UI/CampoNome.cs` é o campo, na criação e em Mudar o nome (na ficha, C),
  que serve também às aventuras antigas. O nome novo vai ao arquivo no próximo
  salvamento.
- **Aparência** (`Jogador.Aparencia`): só aparência. Nenhuma regra a consulta; testes
  conferem luta, passos, esquiva, colisão e armas iguais nos dois.
- **Onde aparece**: cartões das aventuras, título (quem olha a cidade é quem Continuar
  traz), HUD, ficha, pausa, tela da morte e ícone da esquiva.
- **Saves antigos**: viram "Aventureiro", com a aparência de sempre. Nome ou aparência
  inválidos num arquivo valem o padrão, sem recusar a aventura.
- **Textos**: evitar concordância com o gênero do protagonista ("pelo descanso", e não
  "descansado"). "Passe de Aventureiro" é o nome de um item.

**Camadas** (`Player/Figurino.cs`, comentado no topo): um corpo sem cabeça para todos
(14 quadros em 3 vistas; a esquerda é a direita espelhada), uma cabeça por aparência e
peças desenhadas uma vez por vista, na pose de repouso, e levadas a cada quadro por uma
âncora. A cor do pixel do corpo diz o material, e por isso a peça passa sozinha por
baixo dos braços e do lenço. O resultado é uma folha comum, montada uma vez por
combinação: espelho, dano, queda, vulto da esquiva e luz não sabem de camadas. A arma
continua um sprite à parte, que gira com a mão. O protagonista de sempre, montado assim,
é idêntico ao anterior pixel por pixel, e um AutoTest confere.

Todas as armaduras têm peça desde a 19-B. Como desenhar uma: [ASSETS.md](ASSETS.md).

### Equipamentos e conjuntos de armas (Fase 19-B)

- **Definição e peça**: `Equipamento` (`Arma`, `Armadura`) é a definição, no `Mundo`, igual
  para todos. `InventarioItem` é a peça que o jogador possui, e só ela sabe onde está
  (`Lugar`; nulo = mochila). Não há outra lista do que está equipado, e por isso uma peça não
  tem como estar em dois lugares nem equipada sem ser do jogador. Equipamento não se empilha.
- **Lugares** (`Slot`, `Lugar`): os números dos slots vão para o save; nunca reaproveitar um. O
  que vai nas mãos pertence a um conjunto (1 a 3). `Equipamento.Cabe` é a única regra de
  compatibilidade. `Mundo.Lugares` lista os que alguma peça ocupa, e a tela segue a lista.
- **Elmo, escudo, anel**: uma `Armadura` com outro `Slot`. Tudo o que está em uso se soma
  (`Jogador.EmUso`: o corpo e o conjunto ativo; o conjunto parado não conta).
- **Ações** (`Partida`): `Equipar`, `Guardar`, `AtivarConjunto`, `TrocarConjunto`;
  `SelecionarArma` e `Vestir` são atalhos por definição. Quem sai do lugar vai para onde a outra
  estava, se servir, ou para a mochila. Duas mãos e outra mão se excluem.
- **Sem arma**: `Mundo.MaosVazias` (ID 0, fora de `Mundo.Itens`): `ArmaSelecionada` nunca é nula.
- **Tudo que entra** passa por `Partida.Recebe`: uma arma nova ocupa um conjunto vazio que não
  seja o ativo.
- **Equipar sem dizer onde** (`Partida.LugarPadrao`): no conjunto em uso; se isso tiraria algo da outra mão (uma arma de duas mãos
  sobre um escudo, ou o contrário), num que não perca nada, se houver; o escudo prefere um conjunto com arma.
- **Vagas de consumível** (`Partida.Consumiveis`): uma vaga guarda um item, `Jogador.MelhorCura` (automática), 0 (esvaziada) ou `Jogador.NuncaMexida`. Só
  esta última, e só na segunda vaga, recebe sozinha a primeira poção de mana. O que se escolhe à mão nunca muda sozinho, nem quando a poção acaba. Num save
  da versão 11 o 0 dizia as duas coisas: a segunda vaga vazia de quem já teve poção de mana passa por esvaziada; a de quem nunca teve, por livre.
- **Troca no Godot** (`Jogo.Equipa`): não toca em `_recargaGolpe`. A arma nova aparece na mão por
  0,45 s, com som, sem interromper golpe nem esquiva. A ação continua se chamando
  `trocar_arma`, para não perder a tecla que o jogador escolheu.
- **Comparação**: `Jogador.Compara` faz as contas do combate num jogador de mentira com as peças
  de antes e de depois; um teste confere que a promessa é igual ao resultado de equipar.
  `UI/Comparacao.cs` a mostra: propriedade nova é uma linha em `Linhas`.

**Inventário** (`UI/PainelInventario.cs`, `UI/EspacoItem.cs`): o personagem (`Boneco`, 7x) com os
lugares e os conjuntos; a mochila, sempre em ordem (armas, armaduras, poções, itens de quest,
lembranças) e com rolagem; e a ficha, com o que a peça é, o que muda no personagem e os botões.
O mouse mostra, um clique fixa, o clique duplo e o botão direito usam, e as peças se
arrastam. No teclado, setas, Enter, e 1, 2 ou 3 para pôr a arma num conjunto. Não há filtros:
com 21 itens no jogo, a ordem basta.
**A janela não muda de tamanho** com o que se escolhe (1180 x 628, em qualquer resolução: a tela tem sempre 720 de altura lógica
em 16:9 e nas mais largas). A ficha tem altura fixa (`AlturaDaFicha`), a leitura rola (roda, Page Up e Page Down) e os botões ficam fora da rolagem.
Outra peça se lê do começo; a mesma, relida, fica onde estava. Uma lista de propriedades de qualquer tamanho cabe assim.

**Janelas de tamanho fixo** (`UI/PainelJanela.cs`): aberta, uma janela não muda de tamanho nem tira nada do lugar. Um `PanelContainer` cresce com o que tem dentro,
e o `CenterContainer` o recentraliza: por isso uma linha a mais de texto movia a janela inteira. Quem mostra algo que depende da escolha usa:
- `CriaJanela(..., altura)`: a caixa é um `Control`, que não cresce com o conteúdo. `FixaAltura` muda a altura só ao abrir (a loja: uma linha por mercadoria, de cinco a nove).
- `CriaLeitura(pai, separação)`: a coluna que rola, com a largura da barra já reservada. Page Up e Page Down vêm da base, e a tecla que o jogador deu a uma ação continua dela.
- Botões, preços e a resposta do mercador ficam fora da leitura. Ela fica ao lado da lista, nunca embaixo: a caminho dela, o mouse escolheria outra linha.
- `Estilo.FocoComMouse`: o mouse escolhe sem rolar a lista; só o teclado a leva atrás do foco.

Usam-na a loja (e o treino), as oficinas, a cama e o inventário. O diário tem altura única quando há as duas abas. Habilidades, leitura e perguntas já não se mexiam.
`Jogo.JanelasTeste.cs` percorre todas, pelo foco e pelo mouse, com uma peça de 40 propriedades, e acusa o que sair do lugar ou não couber.

**Retrato**: `Figurino.Retrato` põe o traje da armadura (`retrato_trajes`) sobre o rosto certo, por
baixo do lenço. HUD, ficha e cartões das aventuras usam o mesmo. A opção Retrato (Opções > Tela)
é global, em `preferencias.cfg` (`RetratoClassico`), e não muda o corpo.

**Migração do save 5**: a arma em uso vai para o conjunto 1, a armadura para o corpo, e a próxima
arma na ordem antiga da tecla F para o conjunto 2, para a tecla continuar servindo. Peças
repetidas viram entradas separadas. `ArmaId` e `ArmaduraId` só são lidos. Num arquivo editado, um
lugar impossível ou repetido manda a peça para a mochila, sem recusar a aventura
(`Salvamento.ArrumaEquipamento`).

**Equipamento novo**, do começo ao fim: [ASSETS.md](ASSETS.md).

### Habilidades (Fase 19-C)

- **Definição** (`Motor/Habilidade.cs`): só dados. O catálogo é `Mundo.Habilidades.cs`. O dano é
  uma porcentagem do golpe da arma, e por isso atributos, armadura e crítico já contam.
  `Jogador.Com(habilidade, arma)` dá os números de verdade; a tela e o combate usam os mesmos.
- **Regras** (`Partida.Habilidades.cs`): `Impedimento` (por que não dá), `Usar` (cobra o fôlego e
  a recarga), `Acertar` (um corte), `Encerrar`. Só há um uso de cada vez, e um uso só fere
  tantas vezes quantos são os seus cortes.
- **Relógio**: o Godot chama `Partida.PassaTempo` a cada passo de física. Em pausa nada corre.
- **Espaço** (`Jogo.Habilidades.cs`): o Godot diz quem está ao alcance, sem parede no meio. A
  recuperação de uma habilidade é a própria `_recargaGolpe`: nenhuma apressa o golpe comum. As
  imediatas (Revide, Brado) não esperam essa recarga nem a encurtam.
- **Fôlego**: 3 cargas, comuns a todas as habilidades e conjuntos. Volta depressa em paz, e devagar
  em combate ou com alguém no encalço (o Godot diz se há). **Recarga**: de cada
  habilidade. Trocar de conjunto não mexe em nenhum dos dois; interrompe a habilidade em curso,
  sem devolver o que ela custou.
- **Atalhos**: dois por `TipoDeArma`. A cinta mostra os da arma em uso.
- **Atordoar** (`Monstro.Atordoa`): depois de um atordoamento o inimigo fica imune por um tempo, e os
  grandes (`Resistente`) se recuperam antes. Ninguém fica preso para sempre.
- **Mestres**: `Loja.Ensina`. O capitão, no Posto, e Tomé, no Pouso; a primeira lição é de graça.
  Quem já passou por lá aprende voltando. Não há requisito de nível nem de atributo.
- **Save 7**: habilidades, atalhos, fôlego, recargas e o que resta da luta (carregar não destrava
  o equipamento). Um save anterior abre sem habilidades, com o fôlego cheio. O que só passa com o
  tempo não conta como mudança não salva.
- **Trava do equipamento** (`Partida.TravaEmCombate`): até 5 s depois de ferir ou ser
  ferido, com inimigos vivos no Local, não se troca armadura nem se rearrumam os conjuntos.
  Passar de um conjunto pronto a outro continua livre. `false` desliga a regra.
- **Lança e Martelo** são de duas mãos (`DuasMaos`): não se levam com um escudo.
- **A arma na mão**: aparece enquanto há combate, e não só no golpe.

**Habilidade nova, do começo ao fim:**

1. `Mundo.Habilidades.cs`: um ID novo (nunca reaproveitado: vai para o save) e uma entrada na
   lista, com `Quando` (a situação que a justifica) e `Sinergia` (o atributo, em palavras).
2. `ColoqueMestres`: quem a ensina.
3. `ferramentas/arte/habilidades.txt`: o ícone, na posição do ID; `gerar-arte.ps1 habilidades`.
4. `SonsDasHabilidades`, em `Jogo.Habilidades.cs`: o som (opcional; sem ele, o do golpe).
5. Medir na Arena, com e sem ela, e anotar em BALANCEAMENTO.md.

Tela, atalhos, cinta, lições, save e desenho da área saem dos dados. Só um jeito de agir que
ainda não existe pede código: um valor em `Forma`, tratado em `Corta` e `AlvosDoUso`, ou uma
propriedade em `Habilidade` e quem a lê. Um tipo de arma novo é um valor em `TipoDeArma` e o seu
nome em `Partida.NomeDoTipo`.

## Build e testes

    .\verificar.ps1        # usa GODOT_PATH ou -Godot <caminho>

Compila a solução (avisos contam como erro), roda Motor.Tests, importa os
recursos e roda os AutoTests. Use antes de cada commit.

- Motor.Tests: `dotnet run --project Motor.Tests` (1349 checks).
- AutoTests: rodam sozinhos em modo headless (1811 checks, contados pelas linhas `[AutoTeste] OK`; a v0.10.0-alpha publicou 1632 por engano de contagem: eram 1619) e encerram com código
  0 ou 1. Preferir `--fixed-fps 60` (cerca de 15 s); em tempo real levam
  3 minutos, e o teste de desempenho não vale. `-- --so=4` corre só uma das partes.
- Os AutoTests usam save e preferências temporários e conferem que os reais não
  mudaram. Em modo headless o jogo os roda sozinho, passando pela tela de título.
- Roteiros com janela (`.claude/scripts/testar.ps1 -Cenario`) começam no título:
  `process_mode = PROCESS_MODE_ALWAYS`, esperar 90 quadros, Enter (Nova aventura),
  escrever um nome, Enter e mais 90 da transição. O modelo está em `rpg-tester.md`.
- AutoTests não veem defeitos visuais: mudanças de arte exigem screenshot.

O editor do Godot (inclusive `--import`) convertia a indentação dos scripts
abertos. `[editor_overrides]` no `project.godot` impede isso: não remover.

Ferramentas de medição: `ferramentas/balanceamento` (simulador, no Motor) e
`Experimentos/Arena.tscn` (encontros montados na hora, para jogar ou medir; fora da
exportação e do menu do jogo). Instruções no topo de `Arena.cs`. Para os efeitos visuais,
`Experimentos/LaboratorioVFX.tscn` (ver "Fase 22-B.0").

## Exportação (Windows)

    .\exportar.ps1             # exportado/AventuraRPG.exe
    .\exportar.ps1 -SoPacote   # só o .pck, sem precisar dos templates

- Exige os templates de exportação da versão exata do Godot (.NET). O script
  recusa com o caminho esperado se faltarem.
- Exporta uma cópia temporária com os arquivos versionados: packs, MCP e
  arquivos locais nem chegam ao Godot. O preset (`export_presets.cfg`) os exclui
  de novo, para quem exportar pelo editor.
- O exportador .NET exige uma solução com o nome do projeto na pasta dele; o
  script a cria na cópia. Pelo editor, é preciso criá-la antes.
- O save fica em `%APPDATA%\Godot\app_userdata\AventuraRPG.Godot`, o mesmo do
  editor. A pasta vem de `config/name`: mudar esse nome perde os saves (o título
  da janela é definido no `Jogo.cs`).
- Em modo `--headless`, o jogo exportado também roda os AutoTests.

## Godot MCP (opcional, só desenvolvimento)

Permite ao Claude Code rodar o jogo, inspecionar a cena e tirar screenshots.
Usa o `godot-mcp` 3.1.0 (github.com/tugcantopaloglu/godot-mcp), instalado fora
do repositório. Registro, só para este projeto e este usuário:

    claude mcp add godot --scope local -e GODOT_PATH=<Godot_mono.exe> -e GODOT_MCP_ALLOWED_DIRS=<repo>\AventuraRPG.Godot -- node <godot-mcp>\build\index.js

Desativar: `claude mcp remove godot -s local`.

- `run_project` injeta um autoload e `mcp_interaction_server.gd` no projeto;
  `stop_project` os remove. Enquanto o jogo roda, há um servidor em
  `127.0.0.1:9090` que executa código arbitrário, sem autenticação.
- Pare sempre com `stop_project`. Sobra uma seção `[autoload]` vazia no
  `project.godot`: descarte-a antes de commitar.
- Se o servidor MCP for morto com o jogo aberto, o autoload fica no projeto.
  `verificar.ps1` falha nesse caso; remova a linha `McpInteractionServer`. O
  script é ignorado pelo Git. **Não exporte o jogo sem essa verificação.**
- `GODOT_MCP_ALLOWED_DIRS` só restringe `run_project`. As outras ferramentas
  aceitam qualquer caminho: mantenha a aprovação manual do Claude Code.

## Fase 15 — Visual e som (concluída e aprovada)

O proprietário validou o jogo manualmente e aprovou a fase em 22/12/2026. A tag
`v0.1.0-alpha` marca o port completo do Aventura RPG original para o Godot.

Só apresentação: nenhuma mudança de gameplay. As 9 áreas, a interface, a fonte,
os sons e a música são originais.

| Item | Estado |
|---|---|
| Jogador | Pixel art original (15-E): parado, andando, golpe com a arma em uso e ferido, em 4 direções; não depende mais do pack do Mixel |
| Casa | Pronta (15-F), toda em arte original: lareira, cantos de dormir, de leitura e da cozinha, tapete tecido, pôr do sol nas janelas e o gato perto do fogo |
| Praça | Pronta (15-F), toda em arte original: calçamento, fonte com água correndo, três casas e a estalagem, feira com feirante, carvalhos (verdes e dourados), lampiões, placas com símbolo do destino e pombos que voam |
| Rato | Pixel art original (andar em 2 quadros) |
| HUD e interface | Estilo próprio (madeira, latão, pergaminho): retrato que muda com a vida baixa, barras de vida e de experiência, cinta com a arma e as poções (`UI/CintaItens.cs`), vinheta vermelha com um terço da vida, avisos de cura e de nível |
| Inventário e diário | Grade de ícones com a ficha do item em foco; diário com a contagem dos itens pedidos |
| Fonte | Aventura, original: pixel de 16 px, cobre o português. Usar 16 px ou múltiplos |
| Música | Sete temas sintetizados (`World/Musica.cs`): título, povoado, lar, campo, alquimia, vigia e mata; cruzam na troca de região; M liga e desliga |
| Cabana dos Alquimistas | Pronta (15-C), toda em arte original: oficina com estantes, caldeirão, bancada, alquimista e círculo alquímico |
| Jardim dos Alquimistas | Pronto (15-C), toda em arte original: horto murado ao anoitecer, canteiros, poço, tocas, cogumelos e vaga-lumes |
| Casa de Fazenda | Pronta (15-D), toda em arte original: terreiro dourado, casa de palha com janelas acesas e fumaça, fazendeiro com fala conforme a quest, feno, carroça, horta, galinhas e trigal |
| Área dos Camponeses | Pronta (15-D), toda em arte original: lavoura cercada com a toca e os rastros da Cobra, plantas roídas e murchas; ferramentas largadas antes da quest e camponesas de volta depois |
| Cobra | Pixel art original (rastejar em 4 quadros) |
| Posto de Guarda | Pronto (15-E), todo em arte original: pátio ao pôr do sol, muralha, portão entre torres, braseiros, o capitão e o Passe apresentado na entrada; na Praça, uma sentinela guarda a estrada |
| Ponte | Pronta (15-E), toda em arte original: rio em shader, arcos, lampiões que se apagam; luz, lanterna e sons mudam com a travessia |
| Floresta | Pronta (15-E), toda em arte original: noite, lanterna, acampamento abandonado e o covil (teias, casulos, ovos) |
| Aranha gigante | Pixel art original: andar, aviso (ergue-se), bote e corpo caído; olhos que brilham no escuro |
| Sons | Sintetizados por código: efeitos e passos por superfície (`World/Som.cs`), vozes dos inimigos e som ambiente contínuo em todas as áreas (`World/Ambiencia.cs`) |
| Itens | Um ícone de 24 px por item do Motor (`itens.png`, na ordem dos IDs); aparecem também no loot |

## Fase 16 — Atributos, combate e comércio (concluída e aprovada)

O proprietário jogou a fase e aprovou o balanceamento e as mecânicas de combate em
22/12/2026, inclusive a esquiva por movimento: o ataque falha se o jogador sai do
alcance durante o aviso. Não alterar esses números sem pedido.

## Fase 16-B — Menus e opções (concluída e aprovada)

Tela de título, pausa, opções, teclas configuráveis e gerência do save. O
proprietário testou à mão e aprovou em 22/12/2026: jogabilidade, balanceamento,
menu principal, pausa, áudio, teclas, persistência das preferências, salvamento,
carregamento e tela cheia. A tag `v0.2.0-alpha` marca as Fases 16 e 16-B.

## Fase 17 — Combate em grupo (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação e aprovou em 22/12/2026: a esquiva
ativa, o comportamento e a coordenação dos inimigos, os avisos direcionais (muito
úteis: preservar) e o desafio dos grupos maiores da arena. A tag `v0.3.0-alpha` marca
as Fases 17 e 18.

Esquiva ativa, grupos coordenados, Sapo cuspidor, projéteis e arena experimental.
O Prólogo, seus números e a defesa por movimento não mudaram, a não ser por: a
esquiva; o empurrão nos golpes; Ratos e Cobras que não barram mais o jogador; e
Espaço, que passou de atacar para esquivar (atacar é o botão esquerdo ou J; quem
tinha personalizado o ataque mantém a tecla).

## Fase 18 — A Estrada (concluída e aprovada, com ressalvas de usabilidade)

O proprietário cumpriu todo o roteiro de validação e aprovou em 22/12/2026: áreas e
conexões, inimigos e chefes, quests, exploração e narrativa, armaduras e armas,
respawn mediante descanso, salvamento e carregamento, e o funcionamento geral. As
ressalvas de usabilidade do atalho e da cancela foram resolvidas na Fase 18-B.

Quatro áreas além da Floresta, cinco inimigos novos (e o Sapo, enfim, em casa), duas
quests, 19 achados, armaduras, duas armas, descanso e um atalho para o povoado.

| Área | O que é |
|---|---|
| Estrada Velha | 2400x1500, a maior. A grama perde a cor no marco da légua. Caravana, covas, capela, açude, lavoura de espantalhos, barreira |
| Pouso da Légua | Abrigo: fogo, Dalva, Tomé (loja) e a tranca do atalho |
| Brejo do Vau | Água, passarelas e sapos. Nilo no barco |
| Campanário | A vila sem som. Festa posta, torre e a Sineira; a cancela dá para a Cidade |

Não alterar os números aprovados sem pedido. Futuro: o que há depois da cancela.

## Fase 18-B — Descanso, sobrevivência e aventuras (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação manual e aprovou em 22/12/2026: os
seis espaços independentes, a migração do save existente, criar, alternar e excluir
aventuras, o isolamento de cada personagem, salvar e carregar, os refúgios, a
apresentação visual e sonora da morte, o renascimento no refúgio escolhido, as camas,
o bônus de experiência, o atalho do Pouso e a persistência entre sessões. A tag
`v0.4.0-alpha` marca esta fase.

Seis aventuras independentes e a migração do save único; refúgio, tela de morte,
camas e bônus de descanso; o atalho do Pouso destrancado pela própria saída, com
placa e luz; a cancela de Campanário sob os pés do jogador; o AutoTest da pausa
corrigido.

O AutoTest intermitente: em `TestaPausa`, o golpe do teste podia ser um crítico de 10
de dano, que mata o Rato (20 de vida), e o resto do teste lia o nó já liberado. A
chance era de cerca de 1,7% (crítico de 10% e 1 em 6 no dano). Provado com uma
semente que sorteia esse golpe: a exceção se repete sempre. No teste, o Rato agora
tem vida para o golpe não o matar, e as asserções continuam as mesmas.

## Fase 19-A — Identidade e criação do personagem (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação manual, fez testes além dele e
aprovou em 22/12/2026: a criação do personagem, os protagonistas masculino e feminino, os
nomes, a igualdade mecânica, a identidade visual, as animações, os retratos, a aparência
modular, a integração às aventuras salvas e a migração dos saves.

Protagonista masculino ou feminino, com nome, criado em Nova aventura; save 5; aparência
em camadas, pronta para os equipamentos da 19-B; a protagonista, original, com retrato
bem e ferido. A tira de parede solta da Casa em ultrawide foi corrigida: a fachada tinha
21 ladrilhos inteiros, 8 px além da sala.

## Fase 19-B — Inventário e equipamentos (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação manual, fez testes além dele e
aprovou em 22/12/2026: o inventário novo, por teclado e mouse; equipar, desequipar e
arrastar; a comparação; o personagem no inventário; todas as armaduras e armas atuais
visíveis; os dois conjuntos de armas e a troca rápida; os retratos dinâmico e clássico; o
comércio; a persistência e a migração para o save 6; e a fundação técnica para novos
equipamentos. A tag `v0.5.0-alpha` marca as Fases 19-A e 19-B.

Lugares do corpo e conjuntos de armas no Motor; troca rápida; inventário refeito, com o
personagem, a comparação e o arrastar; Gibão, Cota e Manto visíveis nos dois protagonistas;
retrato dinâmico, com o clássico como opção; save 6. Nenhum equipamento novo e nenhum número
de combate mudou: dano, ritmo, crítico, dano sofrido e golpes semeados são idênticos aos da 19-A nas
180 combinações de arma, armadura e atributos comparadas.

## Fase 19-C — Habilidades e especializações (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação manual, com todos os itens aprovados, em
22/12/2026: as oito habilidades ativas; o aprendizado com mestres; o fôlego, as recargas e a
recuperação; a especialização por armas e atributos; a integração com os conjuntos de armas e a
troca rápida; a interface e os controles configuráveis; os efeitos visuais e sonoros; o combate
individual e coletivo; a persistência e a compatibilidade dos saves; e o balanceamento geral. O
roteiro incluiu a trava temporária da armadura em combate, as trocas de conjunto e a arma à vista
durante a luta: aprovadas, com as regras atuais. A única observação foi sobre a Faca de Caça, sem
mudança pedida (ver BALANCEAMENTO.md). A tag `v0.6.0-alpha` marca a fase.

Oito habilidades ativas ligadas às cinco armas, fôlego e recargas, dois atalhos por arma, mestres,
tela de habilidades, atordoamento, save 7. Nenhum número anterior mudou: vida, dano e ritmo de
inimigos e armas são os da 19-B, e quem não aprende nada joga o mesmo jogo. Medições e
alternativas: [BALANCEAMENTO.md](BALANCEAMENTO.md).

## Fase 20 — Conclusão do Ato I (concluída e aprovada)

O proprietário cumpriu todo o roteiro de validação manual, com todos os itens aprovados, em 23/12/2026:
a narrativa, o ritmo, a exploração, a progressão e o funcionamento geral da expansão. Duas
observações: as habilidades do Martelo são bastante fortes, o que combina com arma pesada (ver "Força e
Agilidade", GAME_DESIGN, seção 7), e as poções em sequência facilitavam demais os combates (Fase 20-B).

Cinco lugares, cinco inimigos, três quests, quatro armas, duas armaduras, sete joias, uma poção,
requisitos de equipamento, mapa, seis temas de música e a primeira visão da Cidade. Save 8. Nenhum
número anterior de arma, inimigo ou região mudou. No livro da caravana, o sino pequeno já não está
na carroça: os sete o levaram. Medições em [BALANCEAMENTO.md](BALANCEAMENTO.md).

## Fase 20-B — Refinamento do Ato I (concluída e aprovada)

A recarga compartilhada das poções e a referência narrativa, com o checklist cumprido e aprovado pelo
proprietário em 23/12/2026. Depois dele, dois refinamentos: a espera passou de 4 para 5 segundos, a
pedido dele (mais desafio: posicionamento, esquiva e defesa), e as duas vagas de consumível. O
proprietário cumpriu o roteiro dos dois, com todos os itens aprovados, na mesma data. Nenhum texto,
mapa, arma, inimigo, preço ou cura mudou. A tag `v0.7.0-alpha` marca as Fases 20 e 20-B. Medições em [BALANCEAMENTO.md](BALANCEAMENTO.md).

A revisão independente das correções da Fase 20 achou um defeito, já corrigido: carregar um save em que
o jogador guardara a arma da mão, com outra no segundo conjunto, abria com o segundo em uso. Na Arena,
o socorro do Acendedor deixou de contar como aviso de ataque: os "avisos/s" dos encontros com ele,
medidos na Fase 20, estão um pouco altos.

## Fase 21 — A Cidade Partida (concluída e aprovada)

O primeiro distrito da Cidade: cinco lugares, quinze habitantes com história e um feirante, quatro quests, dois
inimigos, duas armas, uma armadura, três joias, quatro temas de música. Nenhum número de antes mudou.
Medições em [BALANCEAMENTO.md](BALANCEAMENTO.md). O proprietário jogou a fase inteira, cumpriu todo o checklist
manual e aprovou a experiência, a narrativa, o funcionamento e o ritmo em 23/12/2026. Fora, de propósito: crafting,
raridades, escudos, arcos, magia, reputação e os outros bairros.

## Fase 21-B — Oficinas e fabricação (concluída e aprovada)

As três oficinas do Pátio passam a fabricar: seis receitas, uma arma, uma armadura e duas joias novas, e as duas poções que
já existiam. Os materiais de caça ganham destino e deixam de ser vendidos por engano. Nenhum número de antes mudou.
Corrigida a quest do sino pequeno, que contradizia a carta de Lina já entregue. Medições em
[BALANCEAMENTO.md](BALANCEAMENTO.md). O proprietário cumpriu os 27 itens do checklist manual e aprovou tudo
em 23/12/2026: fabricação, interface, coleta, equipamentos, economia, persistência e a experiência.
Fora, de propósito: raridades, afixos, melhoria, desmontagem, mineração, profissões, escudos, arcos e magia.

**Refinamento da cura:** a poção de cura passa de 40% para 30% e a encorpada de 70% para 45% (valores **aprovados**).
Com a fabricação sobram poções, e bebê-las ainda dispensava desviar. Depois, a
porcentagem passa a ser da vida natural: `Jogador.VidaNatural` é a base mais o nível, sem Vigor nem peças, e
`Jogador.CuraCom(pocao)` é a única conta da cura, com a `Cura` das joias. `UsarPocao`, a escolha automática
(`PocaoIndicada`, em vida e não em porcentagem), a mochila, a loja, a oficina e a ficha leem dali. Descanso, cama e morte
não mudam. Nada muda no save.

Valores definitivos: comum, 30% da vida natural; encorpada, 45% e um ponto de fôlego; vida natural, 50 mais 5 por nível após
o primeiro; 5 segundos de recarga para as duas. Vigor e bônus de vida não aumentam a cura; os bônus de cura das joias, sim.
O proprietário cumpriu os nove itens do último checklist, com todos aprovados, em 23/12/2026: os números na ficha, na mochila,
nas lojas e nas oficinas, a independência do Vigor, os bônus das joias, os chefes com e sem esquiva, a escolha automática
e o gosto de jogar com Vigor. A tag `v0.8.0-alpha` marca as Fases 21 e 21-B e estes refinamentos.

## Fase 22-A.1 — Escudos e defesa ativa (concluída e aprovada)

A Fase 22-A foi dividida em duas: esta, e a 22-A.2 (arcos, combate à distância e o terceiro conjunto).
Quatro escudos, o bloqueio direcional com fôlego, a distinção entre dano físico e mágico e a tecla `bloquear`. Nenhum número
de monstro, arma ou poção mudou, e sem escudo o combate é o mesmo. Medições em [BALANCEAMENTO.md](BALANCEAMENTO.md). Fora, de propósito:
arcos, terceiro conjunto, magia do jogador, resistências por elemento, raridades e habilidades de escudo.

O proprietário cumpriu os 30 itens do checklist manual, com todos aprovados, em 23/12/2026: os quatro escudos e onde se obtêm, o
bloqueio direcional, a mitigação física e mágica, o que não se bloqueia, o fôlego e a quebra de guarda, a abertura da guarda ao
atacar, o passo de cada escudo, a incompatibilidade com armas de duas mãos, os conjuntos de armas, os controles configuráveis,
menus, perda de foco e mudanças de área, a persistência, a arte e o som nos dois protagonistas, e a competitividade de quem joga
sem escudo. A tag `v0.9.0-alpha` marca esta fase.

## Fase 22-A.2 — Arcos e combate à distância (concluída e aprovada)

Quatro arcos, flechas de verdade, mira pelo mouse ou pelo teclado, o terceiro conjunto, teclas diretas para cada conjunto e duas
habilidades (Leque de flechas e Flecha perfurante). As flechas básicas não acabam, por decisão do proprietário. Nenhum número de arma, escudo, monstro ou
poção que já existia mudou; o que mudou nos inimigos é só o que fazem quando feridos de longe. Medições em
[BALANCEAMENTO.md](BALANCEAMENTO.md). Fora, de propósito: munição especial, magia, cajados, raridades e suporte a controle.

Em 24/12/2026 o proprietário aprovou 34 dos 37 itens do checklist manual. Os outros três eram do Arco de seda, que não conseguia
fabricar por não lhe cair a seda. Daí saíram dois refinamentos:

- **A seda da Aranha** cai em 60% das vitórias, e não mais em 35%. O saque não tinha defeito (ver BALANCEAMENTO.md).
- **O inventário** já não cresce nem encolhe com o item escolhido. A ficha da direita empurrava a janela; agora rola por dentro.

No mesmo dia aprovou esses três itens e os dez do checklist dos refinamentos: **a fase está aprovada por inteiro**. Ficam aprovados os quatro
arcos; os projéteis, a mira, a preparação e a recuperação; as flechas básicas sem limite; as habilidades de arqueiro; o terceiro
conjunto; a convivência com os escudos e os outros estilos; a passagem do save à versão 10; a seda a 60%, obtida em combate, e o
Arco de seda fabricado, que não se interrompe na puxada e volta equipado do save; o inventário de tamanho estável, com rolagem própria e a
mochila reorganizada; e as regras de fabricação e a economia, preservadas. As limitações estão em "Pendências conhecidas". A tag
`v0.10.0-alpha` marca esta fase.

## Fase 22-B.0 — Efeitos visuais com o PixelFX (concluída e aprovada)

O laboratório comparou os efeitos, e o proprietário aprovou seis para a campanha: corte, crítico, martelo, martelo em área, bloqueio e cura. A flecha
fica como era; a magia continua experimental até a 22-B, em violeta; o item raro espera a 23. Só apresentação: regras, números e saves são os
mesmos. Origem, licença e como fazer um efeito: [ASSETS.md](ASSETS.md).

Em 25/12/2026 o proprietário concluiu os 12 itens do checklist manual, dos efeitos e da revisão de estabilidade, sem notar regressão no jogo, na
legibilidade nem na fluidez: **a fase está aprovada por inteiro**. Ficam aprovados os seis efeitos; o impacto de flecha original, preservado; o
crítico dito pelo Motor, e não deduzido pela tela; o violeta como preferência para a futura magia arcana; os recursos guardados até o fim; e a
coleta de lixo pedida só ao trocar de área, no lugar da forçada a cada 2 MB. Antes de publicar, o gerador, num clone limpo e com o PixelFX baixado de
novo na revisão fixada, refez as 50 folhas idênticas, byte a byte. A tag `v0.10.1-alpha` marca esta fase. Os riscos que restam estão em "A
coleta de lixo".

- **O caminho**: PixelFX (Node, só ferramenta) → PNG e `efeitos.json` → `EfeitoVisual` (um `Node2D` com até três `Sprite2D`). Os do jogo em
  `assets/efeitos`, os experimentais em `Experimentos/vfx`, fora da exportação; só o laboratório os inclui (`EfeitoVisual.Inclui`).
- **O que o Motor diz**: `Partida.Golpes`, a lista de `Golpe(Alvo, Dano, Critico)` da última ação do jogador (ataque, corte de habilidade, flecha,
  troco do Revide). A tela já não deduz nada da vida perdida. O tipo do dano, a mitigação e os efeitos aplicados entram ali quando existirem.
- **O que se mostra**: `Jogo.ApresentaImpactos` escolhe pela arma. Lâminas e lança: um corte em cada atingido. Martelo e porretes: um impacto no
  chão por golpe, por mais que atinja. Badalada: uma folha só, em dois tamanhos (raio 80 e 108), e o anel no alcance exato. Crítico: em quem o
  levou. Mãos vazias: nada além do arco. O escudo que não segurou nada não mostra bloqueio. A cura acompanha quem bebeu.
- **O gancho**: `Jogo.Apresenta(Momento, ...)`, depois de o Motor resolver. `LaboratorioVFX` o troca para mostrar os efeitos de antes.
- **Camadas**: chão em -2, sob os avisos dos inimigos (-1); cor e luz em 6, sob projéteis (7 e 8), alertas (9) e números (10).
- **Preferências**: clarões reduzidos baixam a camada de luz a 35% e apagam a que cai no cenário; o tremor do crítico obedece ao ajuste.
- **Memória**: as folhas são lidas ao abrir o jogo (`EfeitoVisual.Carrega`) e ficam em `Recursos`; do disco, cada uma levaria de 2 a 10 ms no meio da luta.
- **Limite**: a folha é desenhada na frente de todos, sem se ordenar por Y com quem está nela.

### A coleta de lixo

**O problema.** O pico de 24 ms não vinha dos efeitos. O .NET decide quanto lixo juntar pelo tamanho da cache do processador (96 MB neste): juntava dezenas
de MB, com muitos objetos do Godot a finalizar, e parava o jogo de 35 a 60 ms, umas 20 vezes em meia hora de luta. Os limites que o projeto poderia pôr no
`.csproj` (`System.GC.Gen0Size`, `GCgen0size`) o .NET 8 ignora.

**A corrida.** Um recurso que ninguém segura em C# morre na coleta. Se um `GD.Load` o pede de novo enquanto o finalizador, noutra linha de execução, ainda o
solta, o Godot 4.7.2 erra (`Handle is not initialized`) ou cai: a troca de referência em `CSharpLanguage::_instance_binding_reference_callback`
(`csharp_script.cpp`) não tem trava. Só acontece com o que sai do cache de recursos. No jogo eram as folhas pedidas a cada uso: ícones, retratos, armas,
projéteis, inimigos.

**A solução**, três coisas:

1. `Recursos.Carrega` guarda cada folha, material e fonte até o fim. O que não morre não entra na corrida. Tudo junto soma uns 37 MB.
2. Menos lixo: dois terços a menos. Ações de teclado já em `StringName`, um raio de física reaproveitado (`Camadas.Raio`), inimigos que não perguntam ao Godot
   a própria animação, e contas do Motor (`Arma`, `Escudo`, `PocaoIndicada`) que percorrem a mochila sem LINQ.
3. A coleta é do .NET, e o jogo pede só uma, ao trocar de área (`Jogo.MoverPara`): a tela muda toda, e 20 ms não se veem.

Antes disso o jogo forçou por um tempo uma coleta a cada 2 MB, esperando os finalizadores. Também tirava os trancos, mas parava o jogo a cada 3 ou 4 segundos,
dava à corrida mais ocasiões, relia folhas do disco e promovia objetos à toa. `LaboratorioVFX.tscn -- --vfx=coletas,longa` (e `,trocas`, `,forcada`), com
`--headless --fixed-fps 60`, meia hora de luta; a primeira e a segunda no código anterior:

| | Pausas na luta | Pior | Acima de 16,7 ms | Tempo parado na luta | Alocado | Memória (pico) |
|---|---|---|---|---|---|---|
| Original, automática | 20 a 23 | 45 a 52 ms | 18 a 19 | 745 a 797 ms | 1000 MB | 358 MB |
| Forçada a cada 2 MB | 500 | 4 a 5 ms | 0 | 1294 a 1334 ms | 1137 MB | 285 MB |
| Nova, só automática | 8 | 60 ms | 6 | 313 a 327 ms | 324 MB | 383 MB |
| **Nova, e uma a cada troca de área (dois minutos)** | 3 | 20 ms | 1 | 43 ms | 325 MB | 341 MB |
| Nova, forçada a cada 2 MB | 152 | 6 ms | 0 | 478 ms | 380 MB | 287 MB |

Na adotada, as pausas ao trocar de área têm 18 ms em média e 28 no pior caso. Em janela, meia hora: nenhuma pausa na luta (a original, 24, a pior de 52 ms).
A mediana (0,24 ms, ou 0,71 em janela) e os 99% (1,6 e 2,2) são quase os mesmos em todas: a diferença está nos picos.

A corrida, num caso mínimo (pedir, largar, coletar e pedir de novo), 24 processos de cada: com `GD.Load`, 13 com erro e 4 quedas em 3,3 milhões de voltas; com
`Recursos`, nenhum em 35 milhões. Pelo jogo inteiro ela é rara demais para comparar versões: as duas passaram nos testes de estresse.

**O que continua em aberto:**

- O defeito é do Godot e continua nele. Um `GD.Load` novo fora de `Recursos`, ou um recurso carregado por uma cena e largado, abriria a corrida de novo.
- Quem lutar mais de uns quatro minutos sem trocar de área ainda pode levar um tranco de até 60 ms. Com menos cache de processador, o .NET recolhe mais vezes
  e por menos tempo; só foi medido aqui (Ryzen 7 5800X3D).
- A medição que deu 24 ms não registrava as coletas: atribuí-la a uma é o mais provável, e não uma prova. E em 120 séries de `--vfx=primeira` houve um quadro
  de 28 ms sem coleta nem desenho a preparar, na segunda vez de um efeito; não se repetiu, e a causa não foi achada.

A primeira vez de um efeito também custa (`--vfx=primeira`): uns 4 ms no primeiro de todos, entre compilar o C# e preparar dois desenhos na placa. Cabe num quadro.

### Custo

`LaboratorioVFX.tscn -- --vfx=medir`, em janela de 1280x720 sem limite de quadros, com 25 inimigos parados. Milissegundos por quadro:

| Efeitos vivos | Mediana | 99% | Pior | GPU | Desenhos | Nós |
|---|---|---|---|---|---|---|
| nenhum | 0,61 | 1,49 | 2,3 | 0,05 | 154 | 1766 |
| 10 de antes (arco do golpe) | 0,56 | 1,61 | 2,4 | 0,05 | 164 | 1776 |
| 50 de antes | 0,58 | 0,96 | 3,8 | 0,05 | 203 | 1816 |
| 10 novos | 0,59 | 0,97 | 1,7 | 0,05 | 180 | 1799 |
| 25 novos | 0,69 | 1,10 | 4,9 | 0,06 | 218 | 1854 |
| 50 novos | 0,82 | 1,15 | 2,9 | 0,06 | 281 | 1941 |
| 100 novos | 1,11 | 1,56 | 3,2 | 0,07 | 403 | 2112 |
| 50, com luz no cenário (até 8) | 0,82 | 1,22 | 2,5 | 0,12 | 281 | 1949 |

Três segundos depois de cada linha não sobra nenhum nó. É um PC potente (Ryzen 7 5800X3D, RTX 4090): a proporção vale em outros, os milissegundos não. A
janela tem de ficar à vista: coberta, o Windows a segura. As folhas do jogo somam cerca de 28 MB de textura.
## Fase 22-B.1 — Fundamentos da magia (concluída e aprovada)

O proprietário jogou e aprovou tudo em 26/12/2026: a lista de validação inteira, o equilíbrio e a experiência.

Regras em "Magia", acima; filosofia em GAME_DESIGN.md, seções 6 e 7; números e modelos de mana comparados em BALANCEAMENTO.md. O que mudou no que já
existia: o Arco curto deixou de ser vendido e está com a sentinela da Praça; o feirante vende só a Faca; o Vidro da primeira lente dá também
Inteligência; a tela de habilidades rola. Nenhum número de arma, escudo, monstro ou poção de cura mudou.

O que o piloto da Arena mostra e o que não mostra: uma aventura nova, com cada um de seis estilos, vai da Casa à Estrada Velha pelas portas, lojas,
lições e quests de verdade (`--medir=jornada`). Que a magia seja *agradável* de jogar, só uma pessoa pode dizer.

## Fase 22-B.1-B — Equipamentos arcanos e conjuntos universais (concluída e aprovada)

- **Três conjuntos universais**, e só três: decisão do proprietário. Regras em "Os três conjuntos são iguais" e "Equipamentos e conjuntos de armas".
- **Quatro vestimentas arcanas**: Veste de aprendiz (Cabana), Manto do peregrino (Pouso), Veste do vidreiro (Ribeira) e Manto das candeias (Mirela). Regras em
  "Magia"; a filosofia das famílias em GAME_DESIGN.md, seção 8; números e medições em BALANCEAMENTO.md.
- **O defeito das vagas**: na 22-B.1, a segunda vaga, esvaziada de propósito, voltava a encher-se com a poção de mana seguinte. Corrigido como acima.
- **O que mudou no que já existia**: o pavio apagado passou de lembrança a material, porque entra no Manto das candeias, e "vender as lembranças" já não o
  leva; o inventário mostra os três conjuntos sempre, com espaços um pouco menores. Nenhum número de arma, escudo, monstro, feitiço ou poção mudou.
- **Aprovação**: o proprietário concluiu o checklist manual em 26/12/2026, com os 41 itens aprovados.

### Refinamentos finais (concluídos e aprovados)

- **Janelas paradas**: a loja, as oficinas e o diário mudavam de altura com o texto escolhido e, por ficarem centralizados, levavam tudo junto. Regra e solução em
  "Janelas de tamanho fixo".
- **Espera do sono**: cinco minutos de jogo entre um sono e outro, e não se dorme com o bônus ainda a render. Regra em "Refúgio, morte e descanso".

### A aprovação e a versão

Em 26/12/2026 o proprietário aprovou por inteiro as duas fases e os refinamentos: os 41 itens do checklist da 22-B.1-B e os 19 dos refinamentos passaram,
e nenhum ajuste de balanceamento foi pedido. A tag `v0.11.0-alpha` marca tudo isto. **Decisões definitivas**:

- Inteligência e mana, e a progressão como mago desde o Prólogo, com cajados, feitiços e poções de mana. Builds puras e híbridas, sem classes.
- Quatro vestimentas arcanas; três conjuntos universais, e só três; a vaga de consumível que obedece ao que se escolheu.
- Janelas que não mudam de tamanho, com a descrição a rolar à parte, e listas que ficam onde estavam depois de comprar ou vender.
- Cinco minutos de jogo entre um sono e outro, que a morte, a viagem, o salvar e o carregar não mudam; e nada de renovar o bônus antes de o gastar.
- Dormir, descansar, salvar e definir refúgio continuam quatro coisas separadas.

**Testes da versão**: 1349 verificações em Motor.Tests e 1811 nos AutoTests, sem falhas.

**Limitações conhecidas**:

- O portão da Ponte continua duro para magos: com a Cana, o piloto da Arena venceu 1 vez em 4, sem usar a Barreira nem poções de mana.
- A mana que o Manto das candeias devolve quase não se nota nas lutas de hoje, que acabam antes dela; e as vestimentas pouco mudam o tempo de luta dos híbridos.
- Num save da versão 11, a segunda vaga esvaziada por quem nunca teve poção de mana conta como livre, e recebe a primeira.
- A espera do sono corre com o jogador parado no mapa, sem pausar. Curar-se junto ao fogo ou em casa não tem espera.
- Os números de luta são do piloto, e não de partidas de verdade.

## Direção de arte

Um povoado medieval acolhedor ao entardecer: pixel art de 32 px, luz quente,
contornos escuros arroxeados (2b1e24) e uma interface de madeira escura com
moldura de latão e texto cor de pergaminho (`UI/Estilo.cs`). O combate é
legível por feedback imediato: arco do golpe, número de dano, clarão e tremor.

- Arte original: `ferramentas/arte/*.txt` (pixel art escrita como texto) é
  convertida em PNG por `ferramentas/gerar-arte.ps1`, que grava em
  `assets/arte/` (versionado). Depois de gerar,
  importar (`verificar.ps1` ou o editor).
- Tela de título: o contraste do jogo numa imagem. Povoado aceso à esquerda, mata
  à direita e o herói de costas, olhando a cidade em ruínas sob a lua (o campanário
  não tem sino). Usa a arte do jogo; céu, montanhas, cidade e lua são desenhados por
  código, pixel a pixel. O tema `titulo` é o motivo do povoado em tom menor.
- Atmosfera por código (`World/Ambiente.cs`): halo de luz somado, feixes,
  partículas, vaga-lumes e o círculo alquímico (símbolo da região dos
  Alquimistas); luz ambiente por área (`AreaLocal.Luz`); vinheta na tela.
- Região dos Alquimistas: verde-azulado (caldeirão, alambique, círculo) e roxo
  (manto, lavanda) contra o laranja da Casa. A Cabana é fria e iluminada pelos
  objetos; o Jardim, atrás dela, é azulado ao anoitecer, com a luz quente das
  janelas da Cabana. A alquimista vende poções e devolve pontos (Fase 16); a fala (`AreaLocal.DefineFala`)
  é escolhida pelo Jogo a partir do estado da quest no Motor.
- Região Agrícola (Fazenda e Área dos Camponeses): ouro do trigo e da palha,
  madeira e terracota sob uma luz de fim de tarde mais quente que a da Praça.
  Cercas e trigal (`AreaLocal.CercaETrigal`) unem as duas áreas. O problema
  da quest aparece no cenário: rastros e toca da Cobra, plantas estragadas perto
  dela e a lavoura abandonada; concluída a quest (estado do Motor, informado
  pelo Jogo em `AreaCamponeses.DefineLavouraLivre`), as camponesas voltam.
- Além dos portões (Posto, Ponte, Floresta): a luz conta a viagem, do ouro ao
  azul. O Posto é o último lugar quente (pedra e fogo, azul e latão da
  guarda); a Ponte escurece conforme o jogador avança (`AreaPonte.Travessia`);
  a Floresta é noite, e o jogador só vê bem o que a própria lanterna alcança
  (`AreaLocal.Lanterna`). Teias, ossos e a placa avisam do perigo antes dele.
- O que precisa brilhar no escuro (olhos) usa material `Unshaded`: ignora a luz
  ambiente. Luz que ilumina o cenário é `Ambiente.Luz`; `Brilho` só soma cor.
- Som ambiente: a área declara os laços e volumes (`AreaLocal.SonsAmbiente`) e
  o chão sob os pés (`AreaLocal.Superficie`); o Jogo cruza os volumes na troca.
- A Cidade: ardósia arroxeada e um fim de tarde que não acaba (`Luz` lilás), com o âmbar das janelas e dos
  lampiões. A Rua das Candeias é a mesma pedra sem o âmbar, até o Mestre cair.
- O protagonista: cabelo castanho, lenço vermelho e colete verde. O vermelho
  do lenço o destaca em todos os cenários, inclusive à noite.
- A protagonista: do mesmo povoado, com o mesmo lenço, colete e botas. Distinguem-na o
  cabelo ruivo-escuro preso de lado, que voa ao correr, a fita verde e o saiote.
- Quem entrega uma quest fala num balão (`AreaLocal.CriaFala`); o texto vem de
  `Jogo.FalasQuest` conforme o estado da quest no Motor. A guarda (Praça e
  Posto) usa o mesmo balão e comenta o passe e a vitória sobre a Aranha.
- Texto no mundo usa `Estilo.RotuloMundo` (fonte de 16 px com escala 1/zoom:
  nítido). Dicas e HUD ficam na interface, em pixels da tela.
- Efeitos de combate (`World/Efeitos.cs`, `World/EfeitoVisual.cs`) só mostram o que o Motor diz que houve
  (`Partida.Golpes`, `Partida.UltimaDefesa`).

Convenções em uso:

- O que mora em `assets/` se pede a `Recursos.Carrega`, nunca a `GD.Load`: é o que evita uma queda do Godot
  (ver "A coleta de lixo"). Um AutoTest confere.
- Tiles de 32x32, filtro nearest por node, sem escala. Janela de 1280x720.
- Câmera com zoom 2 em todas as áreas (`AreaLocal.ZoomCamera`): escala inteira,
  personagem de 64 px na tela.
- Limites da câmera em todas as áreas (`AreaLocal.LimitesCamera`): a vista
  não passa do cenário desenhado; se o cenário é menor que a vista, fica
  centralizado.
- Nas áreas com arte, objetos com volume (casas, árvores, bancas) são posicionados pela
  base e ordenados por Y com o jogador e os inimigos; o chão usa ZIndex
  negativo. Decoração fora dos limites não tem colisão; a de dentro tem uma
  colisão pequena na base, e AutoTests conferem que spawn, entradas, saídas
  e o ponto do Rato continuam livres.
- `AreaLocal.CriaCamada`, `CriaSprite`, `Movel` (objeto pela base, com colisão
  no pé e quadro da folha), `Quadros` e `Variacao` (variação estável de tile)
  são compartilhados pelas áreas com arte.
- Com `YSortEnabled`, camadas de tiles no mesmo ZIndex também são ordenadas por
  Y: camada deslocada para cima precisa de um ZIndex maior que a de baixo.
- No Jardim o meio fica sem colisões: é onde os Ratos perseguem o jogador.
- Ao derrotar um inimigo, o ouro e o loot que o Motor creditou sobem do ponto
  onde ele caiu (`Efeitos.Ganho`, pela diferença no estado do jogador).
- Câmera vista do sul: parede norte mostra a face interna, laterais só o topo,
  parede sul a fachada. A borda interna da parede coincide com a colisão.
- A origem dos personagens fica nos pés; sprites em posições inteiras.
- Calçamento da Praça: textura contínua de 64x64 (tile pela paridade da célula) e
  uma camada de beira de grama escolhida pelos lados vizinhos (`CriaChao`).
- Item novo no Motor: acrescentar o quadro em `itens.txt` (um AutoTest confere).
- Música nova: um registro em `Musica.Temas`; a área escolhe em `AreaLocal.Musica`.

## Pendências conhecidas

- Nomes e barras de inimigos juntos podem se cruzar.
- Carregar um save numa área grande devolve o jogador à entrada dela.
- Desempenho medido só num PC potente.
- A corrida do Godot entre o finalizador e `GD.Load` continua no motor gráfico: o jogo só a evita. E uma luta longa sem trocar de área ainda
  pode dar um tranco de até 60 ms (ver "A coleta de lixo").
- As folhas de efeitos são desenhadas na frente de todos, sem se ordenar por Y com quem está nelas.
- A Estrada Velha leva uns 0,16 s para abrir num PC potente, sob a cortina da troca.
- Inimigo sem encontro (Prólogo e arena) esquece o jogador a 150 px, mesmo a meio de
  um contorno.
- A porta da Casa é vista pela fachada; de dentro, a saída é indicada pela
  dica "E  Ir para Praça".
- Com 50 inimigos ou mais, só a frente se lê bem (ver BALANCEAMENTO.md). O maior
  encontro das áreas tem 12.
- Números de dano podem se cobrir quando um golpe acerta três alvos juntos, ou cobrir o "!" e
  o nome de um inimigo, e a
  interface ainda pode encobrir um inimigo na borda da tela.
- O retalho sem cor ainda não entra em receita nenhuma: é uma lembrança, e a venda em conjunto o leva.
- Num save da versão 11 em que a segunda vaga foi esvaziada por quem já teve poção de mana, ela fica vazia; quem apenas a tinha trocado de lugar volta a escolhê-la à mão.
- A mana devolvida pelo Manto das candeias só se nota em lutas de um minuto ou mais: nas de hoje, quase sempre acabam antes dela.
- Das oficinas, só o que se fabrica tem som próprio: o trabalho em si não tem animação do artesão.
- As portas das casas da Praça são só decoração.
- O executável independente ainda não foi gerado nem validado: faltam os templates de exportação na
  máquina. O pacote (.pck) foi validado fora do projeto com o binário do Godot.
- O repositório não declara licença para o código e a arte do projeto, por decisão
  pendente do proprietário.
- Aventuras excluídas ou substituídas só se recuperam à mão, pelo arquivo
  `.excluida`, e só a última de cada espaço.
- Fora de combate, a arma só aparece na mão ao golpear e ao trocar; no inventário, sempre. Ela
  some no quadro de ferido, e de frente e de costas fica do mesmo lado da tela.
- Projéteis são aparados pelo Revide, mas quem atirou não recebe o troco.
- Sair para o título durante a cena da Cidade encurta o texto dela: ao voltar, lê-se só o resumo.
- Anéis e amuletos não aparecem no corpo nem no retrato (GAME_DESIGN, seção 8).
- Erguido para cima, o escudo fica quase todo atrás da cabeça; em repouso, virado à direita, mal se vê; e o Pavês erguido
  de frente cobre parte do rosto. O arco no chão mostra sempre a direção.
- Um save com escudos (ou com qualquer item que a versão não conheça) aberto numa versão anterior do jogo aparece como
  corrompido. O arquivo não é alterado: volta a abrir na versão atual.
- O escudo não aparece no retrato, e some durante o rolamento da esquiva. Um elmo já funcionaria, mas o desenho no corpo está por testar.
- O dano mágico dos monstros é pouco (Eco, Acendedor, Sineira de longe): o Escudo de cacos rende menos do que renderá quando houver mais.
- O dardo e os feitiços são "arcanos", mas nenhum monstro resiste ou é fraco a isso: a diferença, por ora, é só do que se vê.
- O portão da Ponte dos Nove Arcos é a luta mais apertada para quem luta de longe: no nível 10, o piloto mago ou híbrido vence de metade a três
  quartos das vezes, e o arqueiro e quem luta de perto, sempre. O piloto não usa a Barreira nem bebe mana.
- O Cajado ferrado derruba a Loba Branca mais depressa do que as outras armas do nível 7. Os orbes bem gastos num só alvo; fica a observar.
- A barreira não se vê no retrato nem na barra de vida: só em volta do corpo, e nos números que sobem.
- O piloto da Arena não substitui quem joga: se mirar e puxar é agradável, só uma pessoa pode dizer.
- Com o teclado, a flecha vai para onde o alvo está, e não para onde estará: contra quem corre de lado, erra. O mouse resolve, e é de propósito.
- De costas, o arco em repouso fica quase todo atrás do corpo. A linha de mira mostra sempre a direção.
- Um tronco ou a quina de uma casa detém a flecha pela base que tem no chão, e não pelo desenho da copa ou do telhado.
- Um save da versão 12 aberto numa versão anterior do jogo é recusado como de versão futura, sem ser alterado.
- Sem arma no conjunto em uso, guardá-la é permitido: luta-se de mãos vazias.
- A aparência não muda depois da criação; o nome, sim.
- Em janelas fora dos tamanhos oferecidos, a fonte e a arte ficam com pixels
  desiguais. A 1920x1080 a arte é uniforme, mas a fonte de 16 px fica a 1,5x.
- Sem suporte a controle: as ações aceitam eventos de controle no `project.godot`,
  mas o menu de teclas só mostra teclado e mouse.

## Princípios

YAGNI: menor mudança necessária, sem dependências, sistemas genéricos ou
refatorações sem motivo concreto. Não alterar gameplay para facilitar arte.
Assets ou serviços pagos exigem decisão do proprietário.
