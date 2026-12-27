# Aventura RPG — Game Design Document

Visão do jogo, para orientar as próximas sessões. Não é uma especificação: muda
quando o jogo mostrar algo melhor. Números ficam em
[BALANCEAMENTO.md](BALANCEAMENTO.md); arquitetura e estado do código, em
[PROJECT_CONTEXT.md](PROJECT_CONTEXT.md); o que a história já estabeleceu, quem sabe o quê e o que
segue em aberto, em [NARRATIVA.md](NARRATIVA.md).

Cada item traz o seu grau de certeza:

- **[D] Decidido**: vale até o proprietário mudar.
- **[E] Experimental**: proposta ou primeira versão; precisa ser jogada.
- **[F] Futuro**: planejado, sem código. Não construir antes da hora.

## 1. Identidade

**[D]** Action RPG 2D de fantasia medieval, com elementos de dark fantasy:
exploração, combate desafiador e builds livres. Um morador de um povoado pequeno
torna-se, aos poucos, alguém extraordinariamente poderoso, num mundo que caiu
enquanto a casa dele continuava de pé.

**[E]** Em uma frase: *você sai de casa para ajudar os vizinhos e descobre que
o seu povoado é a última coisa que não aconteceu.*

Path of Exile 2 é referência de filosofia (poder crescente, sinergias, grupos de
inimigos, recompensas), nunca de conteúdo, nomes, sistemas ou aparência.

O que nos diferencia:

- **Começo humilde de verdade.** O primeiro inimigo é um rato, e ele importa.
- **Um lar que permanece.** O povoado não é um tutorial descartável: o jogador
  volta, o povoado muda, e o mistério central está debaixo dele.
- **Acolhimento contra ruína.** O contraste entre a luz quente da Praça e o que
  há além da mata é o tom do jogo.

## 2. Experiência desejada

| Momento | O jogador deve sentir |
|---|---|
| Primeiros 10 minutos | "Sou frágil, mas entendi como lutar" |
| Fim do Prólogo | "Fiquei mais forte por escolhas minhas" |
| Ato I | "O mundo é maior e pior do que me contaram" |
| Ato II | "Minha build faz algo que outra não faria" |
| Depois | "Aquilo que me matava agora cai aos montes, e há algo pior à frente" |

## 3. Pilares

**[D]**

1. **Poder conquistado.** O personagem fica visivelmente mais forte. Inimigos
   não escalam com o nível dele; voltar a uma área antiga e dominá-la é prêmio.
2. **Habilidade conta.** Todo golpe inimigo é anunciado e pode ser evitado.
   Morrer deve parecer erro ou despreparo, não sorte.
3. **Escolhas que mudam o jogo.** Atributo ou item só entra se mudar como se
   joga, e não apenas um número.
4. **Mistério com paciência.** O cenário conta antes do diálogo. Cada resposta
   abre uma pergunta.
5. **Uma coisa nova de cada vez.** Profundidade vem com a jornada, não na
   primeira tela.

Quando dois pilares conflitarem, vale a ordem acima.

## 4. Premissa narrativa

**[D]** O protagonista é um morador comum. Ajuda a alquimista e os camponeses,
ganha o Passe de Aventureiro, cruza a Ponte e enfrenta a Aranha gigante. Depois
dela, uma estrada leva a regiões devastadas por algo que ninguém explica, e a uma
grande cidade meio viva, meio morta. O povoado ficou quase intacto, e isso é
estranho.

### Por que o povoado foi poupado

Pergunta central. Três respostas possíveis; **nenhuma está decidida**.

| Hipótese [E] | Ideia | Força | Risco |
|---|---|---|---|
| **A. O Círculo** (recomendada) | O círculo alquímico da Cabana protege o povoado, mas não anula a devastação: ele a *desvia* para os outros | Implica gente querida e o próprio jogador; usa o que já existe no cenário; cria uma escolha moral no fim | Exige semear pistas cedo |
| **B. O Esquecido** | A devastação segue nomes, mapas e memórias. O povoado foi apagado dos mapas de propósito | Mistério de investigação: arquivos rasgados, placas raspadas | Abstrata; difícil de mostrar em combate |
| **C. A Semente** | O povoado é intacto porque a origem está ali, dormindo | Virada forte | Previsível no gênero; transforma o lar em vilão |

Por que a A: a alquimista não seria vilã, e sim alguém que fez uma conta
terrível e nunca contou. O jogador, que começou limpando o jardim dela, cuidava
sem saber da manutenção do Círculo. B pode ser uma pista falsa dentro de A.

### Pistas que já cabem no Prólogo

**[E]** Nenhuma exige revelar a causa:

- O círculo no chão da Cabana, que ela nunca explica.
- A guarda do Posto: o Passe protege de quem entra ou impede que alguém saia e
  conte?
- Os bichos: ratos, cobras e a Aranha estão *chegando*. Fogem de alguma coisa.
- O acampamento abandonado da Floresta: alguém vinha **para** o povoado.
- Na Praça, ninguém recebe cartas há muito tempo, e todos têm uma desculpa.

### A devastação

**[E]** Nome popular: **o Silêncio**. Nos lugares atingidos os sinos não soam, a
água não corre, os animais não voltam. É uma ausência, e não fogo ou praga. Isso
nos serve: o som ambiente do jogo já é forte, e tirá-lo é barato e perturbador.
Criaturas do Silêncio seriam o que restou *sem* algo: sem sombra, sem voz, sem
rosto.

A referência completa, com o grau de certeza de cada fato e a rotina para manter a continuidade, é
[NARRATIVA.md](NARRATIVA.md).

### O que a Estrada já mostrou (Fase 18)

**[E]** Fatos do cenário. Servem às três hipóteses e não escolhem nenhuma:

- O Silêncio chega como ausência, sem fogo nem luta: a mesa de Campanário continua
  posta, e o pão, macio, nove anos depois. As roupas ficaram; as pessoas, não.
- Campanário pediu ajuda ao povoado quatro vezes. O mensageiro da quarta carta
  morreu na Floresta. Das outras três, nada se sabe.
- O povoado não está em mapa nenhum, e quem vive na estrada nunca ouviu falar dele.
- O marco da légua tem o desenho do círculo da Cabana, com um pedaço faltando. De um
  lado a grama é verde; do outro, não.
- A trilha da patrulha foi vigiada, por muito tempo, para **não** se abrir.
- A Cidade respondeu a Campanário: "não enviem mais mensageiros".
- Irene, a sineira, achava que o sino era *ouvido* por alguma coisa. Ela tirou o
  badalo. O jogador o devolve, toca, e outro sino responde do lado da Cidade.
- De longe se vê uma luz que pisca sempre no mesmo ritmo.
- O capitão ouviu o sino. A alquimista diz que não, e pede que o jogador também não.

**Em aberto de propósito:** a causa; quem respondeu; se tocar foi certo; o que a
alquimista sabe; o que são as outras três cartas. Irene pode estar errada.

### O que o vale mostrou (Fase 20)

**[E]** Mais fatos do cenário, e nenhuma resposta:

- A luz que pisca é o Farol da Baixada. Quitéria, a faroleira, diz há nove anos uma coisa só,
  curto, curto, comprido: "estou aqui". Os espelhos que a levavam até a Cidade foram virados.
- No primeiro inverno a Cidade respondeu "apague".
- A Cidade encomendou quatrocentos espelhos do tamanho de um rosto, para as muralhas, voltados
  para dentro. Na ponte, as ameias foram refeitas para o lado dela.
- Um dia saíram 212 pessoas sem bagagem; no seguinte, ninguém. As trancas ficam do lado de cá.
- A caravana da Estrada tinha oito pessoas. Sete seguiram o sino pequeno, atravessaram a ponte e
  entraram, "porque lá dentro havia luz". Anselmo, o oitavo, ficou.
- Do Alto da Vigia a Cidade responde com milhares de janelas, que se apagam depressa demais. Uma
  fica, e repete o sinal do Farol.

Os sobreviventes têm teorias que se contradizem (um bicho com fome; um castigo; uma conta de que
sobrou o resto), e o texto diz que nenhum deles sabe.

**Em aberto de propósito:** quem apagou as luzes; se a Cidade se protege de
algo ou protege os outros dela; o que são os Reflexos; o que foi feito de quatro dos sete. (Quem ficou na janela e que
fim levaram os outros três: ver a Fase 21.)

### O que a Soleira mostrou (Fase 21)

**[D]** Jogada e aprovada pelo proprietário. A Cidade não está destruída nem normal: sobreviveu mudando. Come todo dia,
apaga as luzes na hora, confere-se no espelho de manhã, e quase ninguém pergunta por quê.

- O portão está aberto, e não se sai: só acha o caminho quem ouve um som de fora. O protagonista ouve o
  sino que tocou. É a explicação da porteira, e a causa continua em aberto.
- A janela era de Lina, a mais nova da caravana. Repetia a frase do Farol sem saber o que dizia.
- Quem manda apagar e quem tocou o sino estariam no Bairro Alto, dizem Lina e Zenóbia. Ele não se alcança ainda.
- As três facções aparecem em pessoas, e não em bandeiras. Cada uma acerta em algo: a *Partilha*
  alimenta todo mundo e esconde o que não entende; os *Sineiros* têm coragem e já feriram gente com ela;
  os *Mudos* escutam o que ninguém mais ouve e se calam sobre isso. Sem reputação nem escolha.

**Forma dos mistérios [E]:** cada lugar responde a uma pergunta pequena e abre outra maior.

### Regras do mistério

**[D]** Não revelar a causa antes do Ato III. Personagens podem mentir, errar ou
se calar, mas o jogo não trapaceia: o que o cenário mostra é verdade.

## 5. Mundo e capítulos

Estrutura provisória **[E]**; existem o Prólogo, o Ato I e o começo do Ato II.

| Capítulo | Lugar | Pergunta que abre | Mecânica que apresenta |
|---|---|---|---|
| **Prólogo — O Povoado** | As nove áreas atuais | O que há além da mata? | Mover, golpear, esquivar, atributos, três armas, comércio |
| **Ato I — A Estrada Esquecida** | Estrada, aldeia vazia, posto queimado, ponte caída | Por que só nós ficamos? | Grupos, armaduras, inimigos à distância, primeira habilidade ativa |
| **Ato II — A Cidade Partida** | Cidade em distritos: vivos, ocupados e silenciosos | Quem lucra com o Silêncio? | Facções, artesãos, itens com propriedades, especialização |
| **Ato III — As Terras Perdidas** | Ruínas anteriores ao povoado | O que o Círculo fez? | Sinergias avançadas, inimigos especiais, chefes com fases |
| **Depois** | Novas terras | Desfazer o Círculo? | Desafios repetíveis para builds prontas |

- **Ato I**, primeira parte (Fase 18): Estrada Velha, Pouso da Légua, Brejo do Vau e
  Campanário, a vila sem som.
- **Ato I**, segunda parte (Fase 20, aprovada): Ladeira da Névoa, Farol da Baixada (o
  refúgio do vale), Ribeira dos Espelhos, Ponte dos Nove Arcos e Alto da Vigia. O fim do ato não é
  um chefe, e sim avistar a Cidade. O Alferes guarda a ponte, e não o desfecho.
- **Cidade**: três forças em tensão. Os *Sineiros* (querem devolver o som, custe
  o que custar), a *Partilha* (raciona e decide quem come) e os *Mudos* (dizem
  que o Silêncio é paz). Nenhuma está certa.
- **Ato II**, primeiro distrito (Fase 21): a Soleira, com a Estalagem, o Pátio dos Ofícios, a Rua das
  Candeias e a casa da janela. É centro de comércio, descanso e história, a um bote do Farol.
- **Dimensão realista [D]**: um ato entra em produção só quando o anterior
  estiver jogável do início ao fim. A Cidade começa com um distrito.

## 6. Combate

**[D]**

- Espacial e direto: alcance, posição e tempo. O Motor decide o resultado; o
  Godot, o espaço e o relógio.
- Todo ataque inimigo tem **aviso, golpe e recuperação**. Sair do alcance
  durante o aviso evita o dano; não há mais erro sorteado.
- O golpe do jogador tem **intervalo**, dado pela arma e pela Agilidade.
  Segurar a tecla ataca no ritmo; apertar rápido não dá vantagem.
- Com um painel ou menu aberto o jogo pausa por inteiro: decidir a build não deve
  custar vida.
- **Sair do alcance é defesa.** Um ataque inimigo falha se o jogador sai
  naturalmente do alcance antes do golpe. O proprietário testou e aprovou esse
  comportamento (Fase 16): preservar, mesmo depois da esquiva ativa.

**[E]**

- Cada inimigo tem um papel, e não só outros números: o Rato cerca, a Cobra
  alcança de longe, a Aranha castiga quem não sai da frente.
- Armas pesadas acertam vários alvos; armas leves, um só. É a base do combate
  contra grupos.
- Dificuldade de grupo vem de composição e terreno, não de quantidade pura. O
  experimento da Fase 16 confirmou: a máquina aguenta 100 inimigos, mas acima de
  uns 8 o jogador ficava cercado sem saída e os rótulos se cobriam.

**[F]** Outros efeitos de estado, inimigos especiais, chefes com fases.

### Habilidades (Fase 19-C)

**[D]** Implementadas, jogadas e aprovadas pelo proprietário em 22/12/2026:

- **Uma habilidade responde a uma situação**; nenhuma é só um golpe mais forte. Contra um inimigo
  comum e sozinho, o golpe comum basta.
- **A arma é a especialização.** Sem classes: cada tipo de arma tem as suas, e cada habilidade
  cresce com um atributo. Uma arma nova do mesmo tipo já as aproveita.
- **Fôlego**: três cargas para tudo, que voltam devagar na luta e mais depressa acertando golpes
  comuns. É o que obriga a escolher; a recarga só impede repetir.
- **O golpe comum continua sendo a base.** As habilidades cobram recuperação, e nenhuma o apressa.
- **Trocar de conjunto troca de habilidades**, sem renovar fôlego nem recarga: levar duas armas é
  levar mais respostas, e não mais usos.
- **Aprende-se com gente**: o capitão antes da mata, Tomé na Estrada. A primeira lição é de graça.

| Habilidade | Arma | Para quê | Cresce com |
|---|---|---|---|
| Corte giratório | Espada | Cercado | Agilidade: alcance |
| Revide | Espada | Ler o aviso e aparar | Força: atordoamento |
| Pancada atordoante | Porrete | Interromper um inimigo perigoso | Força: atordoamento |
| Sequência de cortes | Faca | Aproveitar uma abertura | Agilidade: mais cortes |
| Passo cortante | Faca | Sair do cerco, alcançar quem atira | Agilidade: distância |
| Estocada perfurante | Lança | Inimigos alinhados | Força: alcance |
| Badalada | Martelo | O meio de um grupo | Força: área |
| Brado | Qualquer | Vários avisos ao mesmo tempo | Vigor: menos dano sofrido |

| Orbe arcano | Cajado | Um inimigo que vale a mana | Inteligência: alcance |
| Pulso arcano | Cajado | Chegaram perto demais | Inteligência: atordoamento |
| Barreira arcana | Cajado | O golpe que não se vai evitar | Inteligência: dano absorvido |

O Revide é da Espada, e não um bloqueio: vale meio segundo e pede a hora certa. O bloqueio
direcional continua reservado ao escudo.

### Combate em grupo (Fase 17)

**[D]** O proprietário jogou e aprovou em 22/12/2026: a esquiva, o comportamento e a
coordenação dos inimigos e os grupos maiores da arena. Os avisos direcionais dos
ataques foram muito úteis: preservar, e dar um a todo ataque novo.

- **Ondas.** Os golpes de um grupo vêm juntos, até três por vez, com um respiro
  entre as ondas. Sair a tempo escapa da onda inteira, e o respiro é a hora de
  bater. Até três inimigos não há coordenação: o Prólogo continua como aprovado.
- **Frente e espera.** Cinco lutam de perto; os outros rondam em volta, ameaçam
  entrar e trocam de lugar com quem golpeou. Quem espera há mais tempo tem a vez.
- **Cercado não é preso.** Inimigos comuns atrasam o passo, mas não são parede.
  Só os grandes, como a Aranha, barram o caminho.
- **Não há número máximo de inimigos.** O encontro decide; o ritmo dos ataques é
  que se mantém legível.
- **À distância, só com linha de tiro**, só na tela, um tiro de cada vez e com a
  mira parada no fim do aviso. O Sapo cuspidor mantém distância e muda de ângulo;
  chegar perto e acertá-lo durante o aviso cancela o tiro.
- **Ler antes de contar.** Em grupo, nome só do alvo e dos especiais, barra só de
  quem está ferido. Vermelho é o que ameaça ou fere o jogador; pergaminho, o que
  ele causa; magenta, projétil.

### Os encontros da Estrada (Fase 18)

**[D]** O proprietário jogou e aprovou em 22/12/2026. Cada bicho novo faz uma pergunta diferente, e toda pergunta tem uma resposta
com os pés:

| Inimigo | O que pergunta | A abertura |
|---|---|---|
| Lobo magro | Você sai da linha? Cerca, mira e corre reto | Passou direto, fica tonto; contra uma árvore, mais ainda |
| Loba Branca (opcional) | E duas vezes seguidas? | A segunda investida a deixa tonta |
| Oco | Você sai do círculo? Lento, resistente, bate em volta | Braços erguidos, saia; braços baixos, volte |
| Eco | Você acha o vão? Três ondas em leque, que a armadura não apara | Frágil, e flutua devagar |
| Sineira | Os dois juntos: círculo largo e ondas | A recuperação longa de cada badalada |

- Um encontro é um grupo com lugar próprio, que acorda junto e desiste se levado
  longe demais. Entre eles há silêncio: a distância faz parte do ritmo.
- O terreno participa: água que só os projéteis atravessam, carroças e bancos para
  se abrigar e para os lobos trombarem.
- Os mais duros (capela, ilha, celeiro) são opcionais e guardam os melhores achados.

### Três modos de se defender

**[D]** Complementares: nenhum torna os outros inúteis.

| Modo | Situação |
|---|---|
| Movimento e posição | Existe e está aprovado |
| Esquiva ativa | Existe e está aprovada (Fase 17) |
| Bloqueio com escudo | Existe e está aprovado (Fase 22-A.1) |

A esquiva cobre 88 px em 0,26 s, na direção do movimento (parado, para trás).
Atravessa inimigos e projéteis, nunca o cenário. Não deixa golpear e pede 1,4 s
entre uma e outra: é a resposta ao golpe que não dá para evitar andando, e não um
jeito melhor de andar.

### Escudos e bloqueio direcional

**[D]** como direção:

- O bloqueio considera de onde vem o ataque em relação a para onde o personagem
  está virado, com um ângulo de proteção coerente e previsível.
- Ataques físicos são reduzidos conforme as propriedades físicas do escudo.
  Ataques mágicos podem ser reduzidos em parte, conforme o equipamento.
- Escudos diferentes podem variar em ângulo, resistências, mobilidade e
  especialização.

**[D]** Implementado na Fase 22-A.1 e aprovado pelo proprietário (v0.9.0-alpha):

- **Três respostas a um golpe.** Andar não custa nada e pede espaço; esquivar atravessa tudo e pede 1,4 s; bloquear deixa ficar onde se
  está, ao alcance do troco, e custa fôlego e um pouco de vida. Quem reage na hora ainda sofre menos andando. O escudo
  vale para quem reage tarde, para quem está encurralado e para não largar o alvo.
- **É ativo.** Um escudo no braço não protege nada: só erguido, e só do lado para onde está virado.
- **Vira-se com os pés.** As teclas de mover viram o escudo, em oito direções. Recuar é dar as costas: ou se fica, ou se vai.
- **Gasta o fôlego das habilidades**, que não volta com ele erguido e volta mais depressa a golpear: esconder-se atrás dele tem fim,
  e lutar é o que o sustenta. Sem fôlego, a guarda se rompe por 2 s: perde-se o escudo, nunca o controle da personagem.
- **Atacar é sair da guarda.** Um toque golpeia, e o escudo demora um instante a voltar.
- **O que não se bloqueia** vem de baixo ou de cima (Reflexo, campânula), e a marca no chão o diz com um escudo riscado.
- **Físico e mágico**: só dois tipos. Mágico é hoje o que é som ou luz: o Eco, o Acendedor, a Sineira de longe. Não é um sistema de resistências (22-B).
- **Sem habilidade própria.** Consideradas e deixadas de fora: a pancada de escudo (repete a Pancada atordoante), o contra-ataque (é o
  Revide, que já funciona com escudo) e o bloqueio perfeito no último instante (faria do bloqueio um teste de reflexos, que já é o papel da
  esquiva).

| Escudo | Para quem | Onde |
|---|---|---|
| de tábuas | O primeiro: aprender | O armeiro do Posto, de graça, antes da Floresta |
| Broquel | Quem não para quieto: segura menos, quase não prende os pés, volta logo depois do golpe | Tomé, no Pouso |
| Pavês da Guarda | Quem quer ser uma parede: segura mais, por um arco maior, e atrasa tudo | Ponte dos Nove Arcos; nível 8, Vigor 12 |
| de cacos | Som e luz, que o ferro não apara | Brites, no Pátio; nível 10 |

**[F]** Magia inimiga que dê mais trabalho ao Escudo de cacos (22-B); propriedades em escudos (23); animação própria de golpe bloqueado.

### Arcos e combate à distância

**[D]** Implementado na Fase 22-A.2 e aprovado pelo proprietário (v0.10.0-alpha):

- **O arco escolhe a luta; não a evita.** Dá o primeiro golpe, alcança quem atira e quem cura, e guarda um corredor. Em troca, prende os
  pés, fere um de cada vez, e um golpe sofrido desfaz a puxada. Perto, uma lâmina rende mais.
- **A flecha é um objeto do mundo.** Leva tempo a chegar, o alvo pode sair, outro pode entrar na frente, e paredes a detêm. Errar é
  sempre explicável pelo que se vê.
- **Três tempos**: puxar, soltar, recuperar. Até soltar pode-se mudar de ideia de graça; depois, a recuperação é inteira, seja qual for a arma.
- **Sem munição a contar.** **[D]** do proprietário: as flechas básicas não acabam, não se compram e não se fabricam.
- **Sem recurso próprio**: as habilidades de arco gastam o mesmo fôlego que tudo o mais.
- **Quem é ferido de longe reage**: vem, com os vizinhos, ou sai da vista se não tem por onde. Não há lugar seguro de onde derrubar um a um.
- **Arma de um conjunto, não uma classe.** Cabe em qualquer dos três e acompanha qualquer build. Abrir com o arco e fechar com a espada e o escudo é um jeito
  de lutar tão bom quanto os outros.

| Arco | Para quem | Onde |
|---|---|---|
| curto | O primeiro: aprender. Puxada curta, anda-se quase bem | A sentinela da Praça o empresta (até a v0.10.1, o feirante o vendia) |
| de caça | O equilibrado: mais dano, mais alcance | Tomé, no Pouso |
| da Sentinela | Um tiro que pesa: puxada longa, quase parado, flecha rápida e distante | Achado na Ladeira; nível 8, Agilidade 12 |
| de seda | Atirar de perto e em movimento: um golpe não desfaz a puxada | Brites, no Pátio; nível 10, Agilidade 15 |

| Habilidade | Situação | Cresce com |
|---|---|---|
| Leque de flechas (o capitão) | Vários que vêm juntos | Agilidade: mais flechas |
| Flecha perfurante (Tomé) | Quem atira de longe, ou vários em fila | Agilidade: alcance |

**[F]** Munição especial, só como proposta: flechas incendiárias, perfurantes, envenenadas, explosivas e de controle, e a fabricação delas. Devem
acrescentar possibilidades, e nunca a obrigação de as colher.

### Magia: cajados, mana e feitiços

**[E]** Fase 22-B.1, aprovada pelo proprietário em 26/12/2026.

- **A magia é um jeito de lutar, e não uma classe.** Está à mão antes da primeira luta obrigatória: um cajado na parede da Cabana, e o
  primeiro feitiço de graça com a alquimista. Quem não o quiser perde um cajado, e mais nada.
- **O dardo é o golpe comum do cajado.** Não gasta mana, procura devagar quem está à frente e bate mais fraco que uma flecha. Sem mana ainda
  se luta. Não é um arco violeta: o arco pede pontaria e ritmo; o cajado, posição e escolha do que gastar.
- **A mana é o que se trouxe para a luta.** O fôlego volta sozinho, mesmo lutando; a mana, não. Acertar dardos devolve um pouco, e a poção, metade
  da natural. Em paz, volta em segundos: cada luta começa inteira, e ninguém espera sentado. Fugir não a devolve depressa; bater, sim.
- **Três feitiços, três perguntas**: vale gastar neste (Orbe)? chegaram perto (Pulso)? este golpe vai entrar (Barreira)?
- **O feitiço é do cajado.** Só se conjura com ele na mão. A Barreira já erguida acompanha quem troca de arma: é a ponte para as híbridas.

| Cajado | Para quem | Onde |
|---|---|---|
| de aprendiz | O primeiro: leve, anda-se quase bem | Cabana dos Alquimistas, de graça |
| ferrado | Um dardo pesado, lento, que quase não se desvia | Tomé, no Pouso |
| Cana do vidreiro | Dardo fraco, feitiços 45% mais fortes | Achada na Ribeira; nível 8, Inteligência 12 |
| de espelhos | Cada dardo passa de um inimigo ao seguinte | Mirela, no Pátio; nível 10, Inteligência 15 |

**Tipos de dano.** O Motor diz de que é feito cada golpe do jogador: físico ou arcano. Hoje a diferença é só do que se vê e ouve: nenhum monstro
resiste a nada. É o alicerce da 22-B.2, e a tela nunca o deduz da cor.

**[F]** Varinhas, grimórios e focos (magia de uma mão, que caberia com um escudo), fogo, gelo e eletricidade, resistências e condições.

### Preparação para o que vem

**[D]** O mundo apresenta equipamentos, ferramentas e mecânicas pensando nos
desafios das próximas regiões, para o jogador entender o perigo e escolher com que
enfrentá-lo. O Porrete antes da Aranha é o exemplo que já existe.

**[F]** Possibilidades:

- armas contundentes melhores contra certas criaturas, e cortantes em outros casos;
- magia com vantagem contra certos inimigos;
- escudos especialmente úteis onde há projéteis ou golpes físicos difíceis de evitar;
- elementos, resistências e habilidades que ampliem as estratégias.

**[D]** Vantagem situacional nunca vira exigência: nenhuma build inteira deve ficar
inválida numa região.

## 7. Atributos e builds

**[D]** Três pontos por nível, distribuídos livremente. Poucos atributos, todos
úteis já no Prólogo. Um atributo novo só entra junto com a mecânica que o usa.

| Atributo | O que faz hoje |
|---|---|
| **Força** | Dano, sobretudo com armas pesadas |
| **Agilidade** | Ritmo do golpe, chance de crítico e dano com armas leves |
| **Vigor** | Vida máxima. Não muda quanto uma poção cura |
| **Inteligência** (22-B.1) | Mana máxima, e a força dos cajados e dos feitiços. Não muda custos, recargas, poções nem quanta mana volta |

**[E]**

- Cada arma declara o quanto aproveita Força e Agilidade. A sinergia nasce da
  arma, sem lista de classes.
- Redistribuir os pontos é possível, pagando à alquimista. Experimentar deve ser
  barato no começo e uma decisão depois.
- Builds do Prólogo: **Esmagador** (Força e Porrete), **Lâmina veloz**
  (Agilidade e Faca de Caça), **Resistente** (Vigor e poções), e misturas.

**Liberdade desde o Prólogo** (Fase 22-B.1). **[D]** do proprietário: sem classes nem árvores que prendam.

- **Todo estilo começa no povoado**: a espada em Casa, o arco e a Faca na Praça, o cajado na Cabana, o Porrete na primeira quest, o escudo no Posto. O
  arco passou a ser emprestado, e não vendido: custava as duas primeiras quests, e o cajado é de graça.
- **Misturar não rende bônus nem castigo.** O preço é o natural: os pontos de um atributo não estão no outro. Uma híbrida de nível 10
  leva mais tempo numa luta, de um quinto a mais ao dobro da melhor arma dela, e em troca responde de perto e de longe (BALANCEAMENTO.md).
- **Trocar de arma não é truque.** Não devolve mana nem fôlego, não apressa recargas e não muda o que já está no ar.
- **Três conjuntos universais.** **[D]** do proprietário (Fase 22-B.1-B): exatamente três, e qualquer arma em qualquer um. Três cajados, arco e cajado e espada,
  ou nenhum arco: quem joga decide. Substitui a regra da 22-B.1, em que arcos e cajados dividiam o terceiro. Um quarto conjunto continua recusado.
- **Trocar é resposta, e não atalho.** As recargas são dos feitiços e não dos cajados: três cajados não são três orbes.

**[F]** Builds "quebradas" são bem-vindas se exigirem montagem; multiplicadores que se
somam sozinhos, não.

### Força e Agilidade: dois caminhos para o poder

**[D]** Retorno do proprietário na validação da Fase 20. As habilidades do Martelo são bastante fortes,
e é assim que deve ser: arma pesada transmite potência. As armas de Agilidade devem poder chegar a uma
eficiência **semelhante pelas suas próprias especializações**, em dano, mobilidade e controle de
grupos. O objetivo não é igualar as armas: é que os dois caminhos levem a builds poderosas, cada um
do seu jeito.

**[F]** A considerar quando houver mais equipamentos e estilos (a revisão ampla é dessa hora, e não
antes):

| Ideia para armas ágeis | O que faria diferente do Martelo |
|---|---|
| Cortes encadeados | O poder cresce enquanto não se para de acertar |
| Sangramento | O dano continua enquanto se sai do alcance |
| Críticos | O golpe certo na hora certa, e não o golpe grande |
| Mobilidade ofensiva | Atravessar o grupo ferindo, em vez de o esperar |
| Interrupções | Cortar o aviso de um inimigo, e não atordoar todos |
| Sinergias entre golpes rápidos | Um golpe prepara o seguinte |
| Controle de grupos ágil | Espalhar, atrair ou marcar vários, em vez de derrubá-los juntos |

Até lá os números atuais ficam, inclusive os da Faca de Caça e do Martelo das Horas.

### Filosofia de progressão

**[D]**

- Complexidade introduzida aos poucos; o Prólogo é essa introdução.
- Combate justo e legível.
- Liberdade de builds.
- Habilidade do jogador e poder do personagem contam juntos.
- Farm opcional, mas que recompensa.
- Equipamentos com diferenças mecânicas que importam.
- Fantasia de poder: uma build bem construída pode ficar extremamente forte.
- Os desafios evoluem em variedade, e não só em vida e dano.

## 8. Equipamentos e loot

**[D]** Um item bom muda uma decisão. Preferimos poucas armas distintas a muitas
parecidas.

**[E]** Itens de quest caem sempre: a sorte decide o extra, não o avanço.
Lembranças de caça têm preço, então nenhum saque é lixo.

**[D]** Armadura (Fase 18, aprovada): tira um valor fixo de cada golpe físico, e um terço
sempre passa. Protege muito de ratos e pouco de um Oco; não apara o Sapo nem o Eco. Cada uma é
uma escolha: o Gibão não cobra nada, a Cota protege mais e atrasa os golpes, o Manto
da Loba dá crítico. A Lança alcança mais longe e o Martelo acerta quatro, devagar.
Nenhuma peça é exigida.

**[D]** Todo equipamento visualmente representável deve possuir integração com a
aparência do personagem como parte de sua implementação. Vale para o corpo no mundo, em
todos os gestos e nos dois protagonistas, e para o retrato, se aparece nele. Uma peça que
não se vê (um anel, um amuleto sob a roupa) é uma exceção, e fica declarada aqui e no
AutoTest que confere a regra. **Exceções hoje: os anéis e os amuletos (treze, com o Anel de âmbar).**
Um anel teria menos de um pixel na mão de 32 px, e o amuleto fica sob o lenço, que é a marca do
protagonista. Os dois aparecem nos seus lugares do inventário.

**[D]** Requisitos (Fase 20, aprovada): só o equipamento do vale os tem, e cada um pede o
que a sua build já tem. Contam os atributos do personagem, sem as joias: um anel não abre a porta
de outra peça. Comprar ou achar antes da hora é permitido, e a peça espera na mochila; o que falta
aparece em vermelho na mochila, na comparação e na loja. Se a redistribuição tira o requisito, a
peça volta à mochila, nunca se perde. Nada que já existia ganhou requisito.

**[D]** Joias (Fase 20, aprovada): um anel e um amuleto de cada vez, cada um com um efeito
que se lê numa linha. Sem raridade nem sorteio.

**[D]** Lugares e conjuntos (Fase 19-B, aprovada):

- Uma peça ocupa um lugar do corpo e está em um só lugar. Vestir outra devolve a primeira
  à mochila; nada se perde nem vale duas vezes.
- Lugares previstos: cabeça, corpo, mãos, pés, costas, amuleto, anel, arma e outra mão. Na
  tela só existem os que alguma peça do jogo ocupa; hoje, corpo, arma, outra mão, anel e amuleto.
- Três conjuntos de armas, um em uso de cada vez, e qualquer arma em qualquer um (até a 22-B.1, dois
  corpo a corpo e um à distância). O que está num conjunto parado não vale nada.
- Uma tecla (F) troca de conjunto, na hora e a qualquer momento, até no meio da luta. Trocar
  não encurta a recarga do golpe já dado: a arma pesada cobra o seu preço mesmo guardada.
- A tecla nunca leva a um conjunto vazio. Quem guarda a própria arma luta de mãos vazias:
  pior que qualquer arma, mas nunca sem resposta.
- Uma arma nova ocupa um conjunto vazio, sem mudar a que está na mão.
- A comparação mostra o que muda no personagem, número a número, e não diz qual é melhor:
  o Martelo perde da Faca em ritmo e ganha em grupo, e quem decide é o jogador.
- Sem peso, tamanho nem limite de mochila.

**As famílias do que se veste** (Fase 22-B.1-B). **[D]** do proprietário: são um guia para desenhar peças. Não são classes, não restringem ninguém e não há bônus por usar o conjunto.

| Família | O que promete | O que cobra | Hoje |
|---|---|---|---|
| Pesados | Aguentar: a maior proteção | Ritmo, e às vezes Força | Cota remendada, Brigandina, Casacão de peles |
| Leves | Ritmo, crítico, versatilidade | Menos proteção, e às vezes Agilidade | Gibão, Manto da Loba, Casaco de asas, Sobretudo |
| Arcanos | Mana, feitiços, resguardo contra som e luz | Quase nada contra ferro e dentes | As quatro abaixo |

**[E]** As vestimentas arcanas. Depois da primeira, nenhuma é melhor que outra em tudo:

| Vestimenta | Para quem | Onde |
|---|---|---|
| Veste de aprendiz | Quem começa: um pouco mais de mana, desde o Prólogo, por 30 de ouro | A alquimista |
| Manto do peregrino | Quem mistura: proteção de gibão, mana e algum resguardo, sem pedir atributo nenhum | Tomé, no Pouso |
| Veste do vidreiro | O especialista: feitiços mais fortes, e o corpo quase nu | Achada na Ribeira; nível 8, Inteligência 12 |
| Manto das candeias | Quem fica na luta: aguenta mais, sobretudo som e luz, e recupera mana batendo | Mirela, no Pátio; nível 10, Inteligência 10 |

- **O que elas não fazem**: não baixam custos nem recargas, não mexem nas poções e não multiplicam o bônus do cajado (somam-se a ele). Nenhuma paga feitiços sem fim.
- **O ferro continua a valer**: contra quem bate, a Brigandina é melhor escolha para um mago do que qualquer uma delas (BALANCEAMENTO.md).
- **O resguardo não é resistência a elementos.** É a mesma distinção físico e mágico dos escudos. As resistências são da 22-B.2.

**[E]** O equipamento da Soleira (Fase 21) é alternativa, e não degrau: o Cutelo fere mais que a Espada da
Patrulha, e um só de cada vez; a Vara da Ronda alcança mais que o Pique, e fere menos; o Sobretudo fica
entre a Brigandina e o Casaco. Quem chega com as peças do vale não precisa trocar nada.

**[F]** Propriedades aleatórias em
faixas curtas (Ato II), itens únicos com regra própria. Limite deliberado: sem
chuva de itens. O jogador lê o que caiu.

## 9. Economia

**[D]** O ouro precisa sempre ter um próximo uso visível.

| Entra | Sai |
|---|---|
| Caça, venda de lembranças (e de materiais, um a um), quests | Equipamento, poções, lições, o trabalho das oficinas, redistribuir pontos, 25% ao morrer |

**[E]** Três comerciantes com papéis diferentes: a alquimista cuida do corpo
(poções e pontos), o feirante negocia coisas, e Tomé, o ferreiro do Pouso, vende
armaduras. Na Soleira (Fase 21) o Pátio tem três balcões, um por ofício: Brites (armas), Olavo
(poções e pontos) e Mirela (joias, e compra materiais); no largo, Custódio. Desde a 21-B os três também fabricam (abaixo). Os de antes seguem úteis:
as habilidades e as peças do povoado, do Pouso e do Farol só se acham lá. **[F]** Melhoria de
armas, preços por facção.

Risco: poções compráveis sem limite podem comprar a vitória. Aconteceu: o proprietário notou, na
validação da Fase 20, que bebê-las em sequência leva pelos combates com facilidade demais.

**[D]** Recarga das poções (Fase 20-B): 5 segundos entre uma e outra, comum ou encorpada, pelas teclas
ou pela mochila. O proprietário aprovou o funcionamento com 4 e escolheu 5: prefere uma experiência mais
desafiadora, que valorize posicionamento, esquiva e decisões defensivas. A poção cobre um erro, e não uma sequência deles: entre um
gole e outro é preciso sair da frente. O fôlego da encorpada e os preços não mudaram. O
tempo só corre com o jogo correndo; trocar de arma, mudar de lugar, salvar e carregar não o encurtam.
Descansar, dormir, chegar em casa e cair o zeram, porque já devolvem a vida inteira. Limitar a
quantidade ou encarecer ficam para quando houver motivo medido.

**[D]** Cura menor (depois da 21-B, valores aprovados): 30% na comum (eram 40%) e 45% na encorpada
(eram 70%). Pedido do proprietário: mesmo com a espera, e agora com poções fabricadas, ainda se avançava ignorando os
golpes. A poção ajuda quem se defende; não substitui a defesa. Farmar e ficar forte continuam a valer.

**[D]** A porcentagem é da **vida natural**, a base mais o que o nível dá, e não da vida máxima (aprovado). Vigor e peças
dão vida; só o que diz "cura das poções" dá cura. Antes o Vigor contava duas vezes: mais vida, e mais vida por gole.
Assim, dois personagens do mesmo nível são curados no mesmo tanto, e cada propriedade faz só o que diz.

**[D]** Vagas de consumível (Fase 20-B, aprovada): duas teclas, R e T, e em cada uma o jogador
põe o que quiser beber, na mochila. A primeira começa **automática**, como a tecla R sempre foi: bebe a
poção mais fraca que baste. Uma vaga fixa obedece: acabada a poção, a tecla não gasta outra no lugar.
A segunda só aparece na tela quando há o que escolher, e recebe sozinha a primeira poção de mana, se nunca se mexeu nela. O que se
escolheu à mão, vaga vazia incluída, só muda à mão (Fase 22-B.1-B). As escolhas são da aventura; as teclas, do
jogador.

**[E]** Poção de mana (Fase 22-B.1): metade da mana natural, 15 de ouro, nas mesmas vagas. Espera 10 segundos entre uma e outra, à parte da
espera das de cura: beber uma não atrasa a outra. Não cresce com a Inteligência, pelo mesmo motivo por que a de cura não cresce com o Vigor. Não
se revende, como as outras poções: fabricar para vender não dá lucro.

**[F]** Elixires e pergaminhos entram pelas mesmas vagas, cada categoria com a sua espera, dividindo uma ou sem nenhuma.

### Fabricação: a filosofia

**[D]** Pedida pelo proprietário na Fase 21. A primeira versão está no jogo (21-B), **aprovada** em 23/12/2026.

O ciclo: explorar, lutar, juntar, descobrir uma receita, caçar o que falta, fabricar, mudar a build, enfrentar outra coisa.
O jogador decide o que caçar porque a oficina e o diário dizem o que falta e de quem se tira.

**[E]** As seis primeiras receitas, cada uma por um motivo:

| Fabrica-se | Com quem | Por que querer |
|---|---|---|
| Garra da Mata (faca, 2 alvos) | Brites | A primeira arma ágil que fere dois. Perde do Punhal num chefe, ganha num bando grande |
| Casacão de peles (corpo) | Brites | Vida em vez de placa: ajuda contra o cuspe, o som e a luz, que o ferro não apara |
| Poção de cura x2 e Poção encorpada | Olavo | Mais baratas que na loja para quem voltou da caça; a loja serve a quem não voltou |
| Anel de escamas | Mirela | Agilidade e crítico, para a build ágil |
| Colar de cacos | Mirela | Proteção e vida. Só depois de ver o molde no cofre do vidreiro, na Ribeira: a exploração abre a receita |

Um equipamento de cada, por aventura, e nada do que se fabrica se revende: não há ciclo que dê ouro.

- **Primeira versão determinística** (21-B): receita conhecida e materiais certos dão sempre o mesmo item.
  Sem chance de falha, sem sorteio.
- **Depois** (24): modificar propriedades, encantar, especializar-se num ofício.
- **Material de monstro serve para algo.** Doze dos treze já servem: o pavio entra no Manto das candeias. Falta o retalho sem cor,
  que espera uma receita que só ele permita. Também há o que se acha explorando.
- **Voltar vale a pena.** As receitas misturam materiais do povoado, da Floresta, da Estrada, do Vale e da
  Cidade, para que nenhuma região morra ao ser vencida.
- **Caçar compensa e nunca é obrigatório** na campanha principal: o que se fabrica é alternativa ao que se
  acha e se compra.
- Quem fabrica são pessoas, em lugares: Brites, Olavo e Mirela, no Pátio.

## 10. Dificuldade, morte, respawn e farm

**[D]**

- Inimigos têm nível fixo por região. Nada escala com o jogador.
- Morrer devolve à Casa e custa 25% do ouro. Não se perde experiência, item nem
  ponto.
- Monstros do Prólogo voltam quando se sai e volta à área. Farmar é livre.
- Farm é opção: quem faz as quests e luta bem chega ao fim do Prólogo sem
  repetir área por obrigação. A experiência por nível cresce, então área antiga
  rende cada vez menos sem que ninguém proíba nada.

**[E]** Sair da Floresta restaura a vida da Aranha: um chefe se vence numa
tentativa só.

**[D]** Aprovado na Fase 18. Além da Floresta, os caminhos só se repovoam no **descanso** junto ao fogo do
Pouso, que também cura de graça, ou na Casa, aonde a morte leva. Numa área grande, a porta como
gatilho faria do ir e voltar um castigo; assim, abrir caminho vale até o jogador
decidir parar. O descanso é ao mesmo tempo o custo e o convite ao farm. A Loba e a
Sineira caem uma vez: a Loba volta no descanso, a Sineira nunca.

**[D]** Aprovado na Fase 18-B:

- **Refúgio**: o jogador escolhe em que cama acorda se cair (Casa ou Pouso). É uma
  escolha declarada, nunca efeito de chegar ou de dormir. A penalidade é a mesma em
  qualquer refúgio, e os caminhos se repovoam: o ganho é só de caminhada.
- **A queda** é contada em poucos segundos: o corpo tomba, a cena se apaga e a tela
  diz o último golpe, o ouro perdido e onde se acorda. Sem piada nem castigo extra.
- **Dormir bem** rende 25% a mais de experiência por inimigo derrotado, até uma
  reserva que vale um quinto do nível. É um convite a passar na cama antes de sair, e
  não um dever: quem ignora joga com os números de sempre. A reserva só se gasta
  lutando, então não há pressa nem fadiga. Não há fome.
- **O sono tem espera.** **[D]** do proprietário (refinamentos da 22-B.1-B): dorme-se de novo só depois de gasto o
  bônus e de cinco minutos de jogo, os mesmos em qualquer cama. A pausa não conta. É para o bônus ser o prêmio de uma
  saída, e não um estado permanente. Só vale para dormir: curar-se junto ao fogo ou em casa continua livre, e a cama diz
  por que ainda não dá.
- Salvar, descansar, dormir e definir refúgio são quatro escolhas, com o efeito de
  cada uma escrito ao lado.

## 11. Ritmo das mecânicas

**[D]** Uma ideia nova por área, sem telas de tutorial.

| Onde | O que se aprende |
|---|---|
| Casa | Mover, sair, curar-se |
| Praça | Um rato sozinho: golpe e aviso. O feirante mostra a Faca, o primeiro objetivo de ouro; a sentinela empresta um arco |
| Cabana | Quest, comércio, círculo. O cajado na parede e o primeiro feitiço |
| Jardim | Três ratos: posição importa |
| Primeiro nível | Pontos (o HUD avisa enquanto houver algum) |
| Primeira quest entregue | Porrete: a primeira troca real de estilo |
| Lavoura | Cobras alcançam mais longe: recuar no tempo certo |
| Posto e Ponte | Calma. O mundo escurece. O capitão ensina a primeira habilidade e dá o primeiro escudo |
| Floresta | A Aranha: tudo junto, com preparo |
| Estrada Velha | Lobos: sair da linha. Desvios que recompensam |
| Pouso da Légua | Descanso, armadura, gente. Tomé ensina outras habilidades. O atalho para casa |
| Brejo do Vau | Inimigos à distância e água entre você e eles |
| Campanário | Sem som, os avisos são só para os olhos. Círculos e vãos |
| Ladeira da Névoa | A faixa do Vigia: sai-se de lado, não para trás. Quem cura vem primeiro |
| Farol da Baixada | Calma. Requisitos, joias e a poção encorpada, na mesma loja |
| Ribeira dos Espelhos | O inimigo some: vale a marca no chão, não o corpo |
| Ponte dos Nove Arcos | Tudo junto, num lugar estreito. O Alferes soma faixa e círculo |
| Alto da Vigia | Nada a vencer. Olhar |

## 12. Identidade visual e sonora

**[D]** Pixel art original de 32 px, contornos arroxeados, interface de madeira e
latão, som e música sintetizados. Detalhes em PROJECT_CONTEXT.md.

**[E]** A cor conta a distância de casa: ouro no povoado, azul na mata, e cores
que *faltam* no Silêncio. O lenço vermelho do herói é o ponto quente que resta.

**[E]** São dois protagonistas do mesmo povoado, e a escolha é só de aparência: nenhuma
regra, fala ou recompensa depende dela. O lenço, o colete e as botas são os mesmos, e
corpo e gestos também, para um golpe se ler igual nos dois.
Em grupos, a leitura vem primeiro: avisos de ataque acima de enfeites, nomes só
quando ajudam.

### Os efeitos da magia: recomendações da Fase 22-B.0

**[D]** Decidido pelo proprietário, ao avaliar o laboratório:

- **No jogo**: corte, crítico, martelo, martelo em área, bloqueio e cura. A flecha fica com o efeito que tinha.
- **O violeta é a cor da magia arcana do jogador.** Como o Sapo ameaça em magenta, ela tem de se distinguir também por forma, contorno,
  luz e movimento, e nunca só pela cor: o orbe do jogador tem contorno escuro, miolo claro e cauda; a ameaça é um pingo cheio, sem rastro de luz.
- **Os efeitos de magia continuam experimentais** até a 22-B. O brilho de item raro espera a Fase 23.

**[E]** O arcano entrou no jogo na 22-B.1: dardo, estalo, orbe, impacto, conjuração, pulso e barreira. Fogo, gelo e raio continuam no laboratório.

**[F]** Do laboratório, para a Fase 22-B. As que a 22-B.1 seguiu valem agora para o que vier.

- **De quem é, à primeira vista.** O perigo já é vermelho no chão e magenta, azul-claro ou âmbar no ar. O gelo chega perto da onda azul, como o
  violeta do magenta: a cauda e a ponta têm de dizer o que a cor não diz.
- **O símbolo já existe.** O círculo de conjuração é o sigilo do piso da Cabana. Se a magia vem dos Alquimistas é decisão de história, e não está tomada.
- **Preparar, voar, acertar.** Três efeitos pequenos lêem-se melhor do que um grande. O círculo sob os pés dá o tempo de preparo que uma magia
  forte deve ter, como a marca de latão já faz com a pancada do Martelo.
- **O alcance se mostra.** Uma área desenhada numa folha tem um tamanho só; o anel diz até onde ela de fato vai. Se a Inteligência aumentar o
  alcance, convém fazê-lo em poucos degraus, com uma folha para cada.
- **Sempre abaixo do perigo.** Chão da magia sob os avisos; o corpo dela sob projéteis, alertas e números.
- **Menos em grupo.** Num acerto em vários inimigos, um efeito só, no centro, e não um por inimigo.
- **O Motor diz o que houve** (`Partida.Golpes`: em quem, quanto e se foi crítico). O tipo de dano da magia, o que se resistiu e os efeitos aplicados entram ali.
- **A pausa de impacto** (congelar um instante no acerto) ficou de fora: pararia também os avisos e as esquivas.

## 13. Princípios de expansão

**[D]**

1. Mecânica antes de região: nenhuma área nova existe só para ter mapa.
2. Dado antes de código: monstro, item e loja novos devem ser linhas no `Mundo`.
3. `Godot → Partida → Motor`: regra no Motor, espaço e tempo no Godot.
4. YAGNI: nada de sistema genérico à espera de conteúdo.
5. Toda mudança de número passa pelo simulador; toda mudança de sensação, pelo
   jogo aberto.
6. Save antigo continua abrindo.

## 14. Contradições e riscos

| Tensão | Posição atual |
|---|---|
| Poder enorme × desafio | Regiões fixas: o desafio está à frente, não atrás |
| Mistério × jogador que esquece a história | Pistas no cenário, revistas no Diário **[F]** |
| Builds livres × iniciante perdido | Três atributos, efeito escrito, redistribuição barata |
| Povoado acolhedor × dark fantasy | O contraste é o tom: escurecer com a distância, não o povoado |
| Hordas × controle atual (um golpe) | Com esquiva e ondas, até uns 25 se lê e se joga na arena; acima disso, nem as habilidades de área (19-C) bastam para ler a tela |
| Ambição × um desenvolvedor | Uma região jogável por vez |
| Áreas montadas em C# × mundo grande | Serviu às quatro áreas da Estrada, com formas de terreno e semeadura; reavaliar antes da Cidade |
| Descanso que cura de graça × poções | Curar exige voltar e repovoa o caminho. Observar |

## 15. Roadmap

| Etapa | Entrega | Pronta quando |
|---|---|---|
| **Fase 16** (aprovada) | Atributos, níveis, cadência, comércio, painel de personagem | O Prólogo é jogável com builds diferentes |
| **16-B — Menus** (aprovada, v0.2.0-alpha) | Título, pausa, opções, teclas configuráveis, gerência do save | Do abrir ao sair, a experiência é coerente |
| **17 — Combate de grupo** (aprovada, v0.3.0-alpha) | Esquiva ativa, um inimigo à distância, limite de ataques simultâneos, papéis e rótulos em grupo | Oito inimigos mistos são justos e legíveis |
| **18 — A Estrada** (aprovada, v0.3.0-alpha) | Quatro áreas do Ato I, primeiro lugar em Silêncio, armadura, descanso, atalho para casa | Sair do povoado muda o tom e a build |
| **18-B — Descanso, sobrevivência e aventuras** (aprovada, v0.4.0-alpha) | Seis aventuras independentes, refúgios, morte apresentada, camas e bônus de descanso, atalho à vista | Cada aventura está segura, e cair ou descansar tem sentido claro |
| **19-A — Identidade do personagem** (aprovada, v0.5.0-alpha) | Criação com dois protagonistas e nome, identidade nas telas e no save, aparência em camadas | O jogador reconhece o personagem como seu |
| **19-B — Inventário e equipamentos** (aprovada, v0.5.0-alpha) | Lugares do corpo, conjuntos de armas, comparação, armaduras visíveis, retrato dinâmico | Um equipamento novo se integra de modo previsível, e escolher entre dois é claro |
| **19-C — Habilidades e especializações** (aprovada, v0.6.0-alpha) | Oito habilidades ativas, mestres, fôlego e recargas, atalhos por arma, atordoamento | Armas e atributos mudam o jeito de lutar, e uma habilidade nova não pede reescrita |
| **20 — Conclusão do Ato I** (aprovada, v0.7.0-alpha) | Cinco lugares, cinco inimigos, três quests, requisitos, joias, poção encorpada, mapa, a primeira visão da Cidade | Dá para sair de Campanário, atravessar o vale e ver a Cidade |

A Fase 20-B (aprovada, v0.7.0-alpha) acrescenta a recarga das poções, a referência narrativa e as
duas vagas de consumível.

### Fase 18-B: o que foi pedido e entregue

- Atalhos fáceis de identificar e de usar, sem contornar a barricada para achar a
  tranca.
- Morte com apresentação visual e consequências comunicadas.
- Checkpoints de renascimento configuráveis pelo jogador.
- Salvar, descansar, dormir e definir checkpoint como conceitos separados.
- Descanso em camas autorizadas.
- Primeiro bônus de descanso, temporário.
- Múltiplos slots de salvamento independentes (abaixo).
- Investigar e corrigir o AutoTest intermitente da pausa.

Diretrizes dos slots:

- Cada slot é uma aventura independente. Narrativa, personagem, inventário,
  equipamentos, atributos, checkpoints, bônus de descanso e demais estados da
  partida pertencem só a ele.
- Áudio, vídeo, acessibilidade e controles são globais, fora dos slots.
- O menu principal seleciona aventuras existentes e começa novas sem destruir as
  anteriores. Continuar carrega a aventura válida usada mais recentemente.
- F5 e F9 agem só sobre o slot ativo.
- Cada aventura se reconhece por nível, localização e data do salvamento e,
  futuramente, por nome e aparência do personagem.
- Excluir ou substituir um slot é seguro e pede confirmação explícita.
- O save único atual migra com segurança, com uma cópia do original preservada.
  Saves de versões anteriores continuam compatíveis.
- Um slot corrompido ou com falha não impede o acesso aos demais.
- Proteção contra mistura de progresso, falha de escrita e perda involuntária.
- O gerenciamento fica preparado para a criação de personagens da Fase 19-A.

São seis espaços; o layout e a persistência estão em PROJECT_CONTEXT.md.

### Próximas fases

**[D]** Direção aprovada pelo proprietário em 22/12/2026, nesta ordem. As
Fases 19-A, 19-B, 19-C e 20 foram entregues e aprovadas; implementação e balanceamento se definem na
missão de cada fase.

**Fase 19-A — Identidade do personagem**

- Criação de personagem integrada ao menu de nova aventura e aos slots.
- Protagonista masculino ou feminino, com igualdade mecânica.
- Nome personalizável.
- Sprites, retratos e animações originais.
- Migração segura das aventuras existentes.
- Arquitetura visual modular, preparada para equipamentos, armas e armaduras.
- Compatível com o combate, a esquiva, a morte e os efeitos que já existem.

**Fase 19-B — Inventário e equipamentos**

- Inventário reformulado, com slots de equipamento e comparação de itens.
- Dois conjuntos de armas corpo a corpo, preparação para um à distância e troca
  rápida entre eles.
- Armas e armaduras visíveis no personagem.
- Preparação para escudos, arcos e cajados.

Entregue assim, e o que ainda falta para cada um:

| Futuro | Já pronto | Falta |
|---|---|---|
| Elmo, luvas, botas, capa, anel, amuleto | Lugar, soma de proteção, ritmo e crítico, save, tela, comparação | O item, o ícone e o desenho no corpo |
| Escudo | Lugar da outra mão em cada conjunto, proteção só no conjunto em uso | O bloqueio direcional (seção 6) e o escudo na mão, no desenho |
| Arma de duas mãos | `DuasMaos`: guarda o que estava na outra mão. A Lança e o Martelo (19-C) | Algo para a outra mão |
| Cajado | Entregue na 22-B.1 | — |
| Peças com propriedades próprias (Ato II) | Cada peça possuída já é uma entrada própria no save | Guardar as propriedades nela e somá-las em `Jogador` |

**Fase 19-C — Habilidades e especializações** (aprovada, v0.6.0-alpha)

- Primeiras habilidades ativas.
- Sinergias entre atributos, equipamentos e habilidades; estilos de combate
  diferentes.
- Novas possibilidades ofensivas e defensivas, introduzidas aos poucos.

Parte dos fundamentos aprovados, que continuam valendo: liberdade de builds (seção 7),
preparação para o que vem e vantagem situacional que nunca vira exigência (seção 6), e
combate espacial, em que a posição conta.

**[D]** Propostas avaliadas na 19-C, validadas e mantidas:

- Em combate (até 5 s depois de ferir ou ser ferido), não se troca armadura nem se rearrumam
  os conjuntos. A troca rápida entre conjuntos prontos continua livre.
- A Lança e o Martelo atuais são armas de duas mãos.
- Tratar a quantidade de mãos como propriedade de cada equipamento, e não como restrição de
  toda a categoria: pode haver lança de uma mão e martelo de duas.
- A arma aparece na mão durante toda a luta; em paz, não.
- As habilidades acompanham o conjunto de armas em uso.

**Fase 20 — Conclusão do Ato I** (aprovada, v0.7.0-alpha)

- A campanha continua além de Campanário, com novas regiões e desafios.
- Descida ao vale.
- Progressão narrativa, dentro das regras do mistério (seção 4).
- Encontros que aproveitem habilidades, equipamentos e combate coletivo.
- Primeira visão da Cidade.

Entregue assim: a jornada em PROJECT_CONTEXT.md, os números em BALANCEAMENTO.md. Ficaram de fora,
de propósito: contratos, magia, escudos, arcos, crafting, raridades e a própria Cidade.

### Direção aprovada para os próximos sistemas (2026)

Decidida com o proprietário, a partir também das ideias de 2014/2015 ([LEGADO.md](LEGADO.md)).

- **[D] Requisitos de equipamento**: por nível e por atributos, definidos item a item e sempre
  explicados ao jogador. Existem para incentivar especialização, nunca como restrição arbitrária.
  As armas iniciais não pedem nada.
- **[D] Acesso às regiões**: evitar portas que só leem o nível. Preferir a dificuldade natural, os
  avisos, o nível recomendado, as condições da história, as passagens conquistadas e os feitos
  permanentes.
- **[D] Joalheria**: anéis e colares, com uma primeira versão simples, sem raridades nem
  propriedades sorteadas.
- **[D] Contratos** no lugar de quests repetitivas: opcionais e variados (caça, investigação,
  recuperação, exploração, encontros especiais).
- **[F] Magia sem classes**: Inteligência como quarto atributo, cajados, habilidades mágicas e recurso
  próprio entraram na 22-B.1; elementos e resistências, na 22-B.2.
- **[F] Animais, companheiros e invocações** são três sistemas distintos: o cosmético, o que luta
  ao lado e o que se conjura. Nenhum agora.
- **[F] Crafting** só depois da itemização, com artesãos do mundo.
- **[F] Pergaminhos**: a escolher entre consumíveis, magia de uso limitado, conhecimento, receitas
  e ferramentas de uma situação.

### De agora em diante

Um rumo, não um contrato: cada fase é revista quando a anterior é jogada. Os objetivos narrativos
dos Atos II e III (seção 5) continuam os mesmos.

| Fase | Conteúdo |
|---|---|
| **20 — Conclusão do Ato I** | A descida ao vale, novas regiões e quests, primeiros requisitos, joias e poção superior, a primeira visão da Cidade |
| **21 — A Cidade Partida** (aprovada, v0.8.0-alpha) | O primeiro distrito: chegada, habitantes, facções, comércio, hospedagem, a janela acesa, histórias locais, artesãos apresentados |
| **21-B — Oficinas e fabricação** (aprovada, v0.8.0-alpha) | O primeiro crafting funcional: receitas, materiais de monstros e de exploração, fabricação determinística, interface, integração com inventário, comércio e save, nas oficinas da 21 |
| **22-A.1 — Escudos e defesa ativa** (aprovada, v0.9.0-alpha) | Escudos, bloqueio direcional, mitigação física e mágica por equipamento |
| **22-A.2 — Combate à distância** (aprovada, v0.10.0-alpha) | Arcos, combate à distância do jogador, o terceiro conjunto de armas |
| **22-B.0 — Efeitos visuais e PixelFX** (aprovada, v0.10.1-alpha) | Um laboratório com efeitos feitos no [PixelFX](https://github.com/patch-gg/pixelfx); seis deles no jogo, sem mudar regra nenhuma. As decisões e o que se aprendeu estão na seção 12 |
| **22-B.1 — Fundamentos da magia** (aprovada, v0.11.0-alpha por publicar) | Inteligência, mana e a sua poção, quatro cajados, três feitiços arcanos, o tipo de dano no Motor, todo estilo desde o Prólogo |
| **22-B.1-B — Equipamentos arcanos e conjuntos universais** (aprovada em 26/12/2026; os refinamentos finais, à espera) | Quatro vestimentas arcanas, três conjuntos para qualquer arma, as vagas de consumível corrigidas. Refinamentos: janelas que não mudam de tamanho e a espera do sono |
| **22-B.2 — Elementos** (o próximo passo, não iniciada) | Fogo, gelo e eletricidade, resistências dos monstros e das peças, condições. O alicerce está em PROJECT_CONTEXT, "Magia" |
| **23 — Itemização avançada** | Raridades, propriedades individuais, loot variado, sinergias, builds |
| **24 — Artesanato avançado** | Modificar equipamentos, alquimia avançada, elixires, pergaminhos, contratos opcionais, economia de materiais |
| **25 em diante** | Companheiros, animais, invocações, especializações avançadas, a continuação da campanha |

### Ideias aprovadas como conceito, sem data

Pedidas pelo proprietário em 23/12/2026. Nada disto está no jogo, e nenhuma muda a ordem da tabela acima.

**[F] Pesca.** Uma atividade opcional de exploração, descanso e economia. Nunca é obrigação para avançar na campanha.

- Pontos de pesca pelas regiões, no que já existe de água: açude, brejo, ribeira, rio sob a ponte.
- Varas, iscas e espécies; peixes de valor e raridade diferentes.
- Um minigame simples e agradável.
- Ligada ao resto: vendedores, quests, alquimia, fabricação e, talvez, culinária.

*Posição sugerida:* a primeira das atividades secundárias e profissões, **depois da 24**. Aproveita o que vem antes dela:
algo que se colhe no mapa e volta com o descanso (abaixo), as raridades da 23, e a alquimia e os elixires da 24, que
dão destino ao peixe. Antes disso, seria só mais uma lembrança para vender. A decidir então: como o peixe
conversa com as poções sem devolver a cura fácil, e quanto rende por minuto ao lado da caça.

**[F] Modo de arena, à moda dos roguelites.** Um modo à parte da campanha, para se divertir, experimentar builds e jogar de novo.

- Partidas independentes; ondas cada vez mais fortes, chefes e desafios especiais.
- Escolhas de melhoria durante a partida; equipamentos e habilidades obtidos aos poucos.
- Builds experimentais que podem chegar a um poder extremo, que a campanha não comportaria.
- Talvez um modo infinito; recordes e dificuldades; talvez desbloqueios permanentes só dele.

*Condições:* só quando combate, magia (22-B), itemização (23) e progressão estiverem maduros, portanto num futuro mais
distante que o da pesca. **Nenhum poder ou recurso passa para a campanha** sem uma decisão de design própria. A
arena de testes (`Experimentos/Arena.cs`) pode servir de referência técnica, e continua a ser só a ferramenta de medir;
o limite de inimigos que se leem na tela (seção 14) vale aqui em dobro.

### O que a 21-B deixou para as próximas

- **O que se colhe no mapa**: um `Achado` que volte com o descanso. Hoje todo material vem de monstro.
- **Receita aprendida** com alguém, e não derivada de um feito: pede um campo opcional no save, como `Consumiveis`.
- **Propriedades próprias (23)**: cada equipamento possuído já é uma entrada própria; falta guardar nela as propriedades.
- **Aprimorar (24)**: uma receita que gaste um equipamento precisa escolher qual, e nunca o que está em uso.

## Decisões que cabem ao proprietário


- Qual hipótese para o povoado poupado (recomendo A).
- "O Silêncio" como nome e natureza da devastação.
- Tom: até onde vai o dark fantasy (violência, morte de personagens queridos)?
