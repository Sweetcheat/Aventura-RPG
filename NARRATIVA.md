# Aventura RPG — Referência narrativa

O que a história já disse, quem sabe o quê, e o que continua em aberto. Serve para que uma fase
nova não contradiga as anteriores nem responda sem querer a um mistério. Cobre o Prólogo, o Ato I
(Fases 1 a 20, jogado e aprovado pelo proprietário, que quer a sua coesão preservada por toda a
campanha) e o começo do Ato II: a Soleira, primeiro distrito da Cidade (Fase 21,
também jogada e aprovada). A Fase 21-B só acrescentou falas aos três artesãos do Pátio.

- A visão, o tom e as regras do mistério: [GAME_DESIGN.md](GAME_DESIGN.md), seções 1 a 5.
- **O texto do jogo é a fonte.** Achados, quests e lugares: `Motor/Mundo*.cs`. Falas nos balões:
  `Jogo.AtualizaInterface` e o `Reflete` de cada `World/Area*.cs`. Se este arquivo divergir do jogo,
  corrija-o.

**Contém toda a história até aqui.** Quem ainda vai jogar não deve lê-lo.

## 1. Como ler

Cada informação tem um grau. Nunca suba o grau de uma sem que o jogo o tenha feito.

| Marca | Significa | Pode ser mudado? |
|---|---|---|
| **[V] Verdade** | O jogo mostra: o jogador vê, faz ou lê o objeto. O cenário não mente | Não. Só se acrescenta |
| **[R] Relato** | Alguém disse ou escreveu. É verdade que *disse*; o conteúdo pode ser erro, mentira ou parte | O relato fica; o fato pode se revelar outro |
| **[I] Inferência** | O jogo sugere com força e não afirma. É leitura nossa | Sim, com cuidado: muitos jogadores terão concluído o mesmo |
| **[H] Hipótese** | Explicação possível, para nós. Não está no jogo | Sim |
| **[?] Em aberto** | Ninguém decidiu, e o jogo não responde | Só o proprietário decide |

Um documento encontrado no jogo é [V] como objeto (existe, diz aquilo) e [R] no que conta.

**Duas travas, até decisão expressa do proprietário:** a origem do Silêncio não é revelada nem
fixada aqui, e o papel do Círculo não é confirmado nem negado.

## 2. Geografia

    Jardim ⇄ Cabana ⇄ Praça ⇄ Casa
                        ├─ Posto ⇄ Ponte ⇄ Floresta ⇄ Estrada Velha ⇄ Pouso ⇄ Campanário ⇄ Ladeira ⇄ Farol
                        │    └────────── trilha da patrulha ─────────┘                              │
                        └─ Fazenda ⇄ Área dos Camponeses                                            │
    Estrada Velha ⇄ Brejo do Vau (ao sul)          Pouso ⇄ Farol (o canal, de bote)                 │
                                     Farol ⇄ Ribeira ⇄ Ponte dos Nove Arcos ⇄ Alto da Vigia ⇄ Soleira
    Soleira ⇄ Estalagem do Oitavo Prato            Soleira ⇄ Rua das Candeias ⇄ casa da janela
    Soleira ⇄ Pátio dos Ofícios ⇄ Farol (o rio, de bote)

A viagem é de oeste para leste. Da Cidade só se anda na Soleira: o resto se vê do mirante.

| Lugar | O que é [V] | O que impede ou abre a passagem |
|---|---|---|
| **Povoado** (Casa, Praça, Cabana, Jardim, Fazenda, Lavoura) | Vivo, quente, quase intacto. Sem nome próprio no jogo: "o povoado", "o povoado além da mata". Não tem sino | — |
| Cabana e Jardim dos Alquimistas | Um círculo desenhado no chão da Cabana; outro sinal luminoso, em pedra, no meio do Jardim. Ninguém os explica | — |
| Posto de Guarda | A muralha e o portão leste. Ao norte, uma portinhola | O Passe de Aventureiro. A portinhola é trancada **do lado de fora** |
| Ponte (do povoado) e Floresta | Escurece na travessia. Na mata, um acampamento abandonado e o covil da Aranha | A teia fecha o leste enquanto a Aranha viver |
| Estrada Velha | Depois do marco da légua, a grama perde a cor | — |
| Pouso da Légua | Abrigo de Dalva e Tomé. O fogo, a forja, camas | — |
| Brejo do Vau | A água subiu sobre a estrada do sul | — |
| Campanário | A vila sem som. A cancela caiu **para fora** | A névoa só deixa descer depois que o sino toca |
| Ladeira da Névoa | Uma corda com sininhos de badalo enrolado; pedreira, pedágio, ermida | — |
| Farol da Baixada | Quitéria, Anselmo, Ismênia e, depois, Téo. Fala-se baixo | — |
| Ribeira dos Espelhos | A vila dos vidreiros, alagada | Téo baixa a água da estrada do leste |
| Ponte dos Nove Arcos | A ponte da Cidade. As ameias olham **para ela** | O Alferes tem a chave do portão |
| Alto da Vigia | Um banco, um espelho e a vista | — |
| Cidade | Muralhas, torres partidas, telhados até onde a vista alcança. Mais janelas do que gente em todos os outros lugares. Tem muitos bairros: do mirante contam-se mais de treze torres | Só a Soleira é alcançável |
| **Soleira** | O primeiro bairro, habitado. O portão está aberto. A muralha tem, por dentro, os 400 espelhos, com um nome a giz sob cada um. Um largo com uma armação de sino vazia. No parapeito do sul, o bairro acaba e a Cidade não | A trilha do Alto só leva a ela depois de descoberto o último espelho |
| Estalagem do Oitavo Prato | Mesa para oito, com um lugar que ninguém ocupa. Cama de graça | — |
| Pátio dos Ofícios | Três oficinas e um cais. O rio sai por baixo da muralha | A grade do rio se ergue por dentro |
| Rua das Candeias | Interditada. Tudo arrumado, como quem conta voltar. Os apagadores fazem a ronda | O tapume da Partilha, até Baltazar tirar duas tábuas |
| Casa da janela | A mais alta da rua. A janela que ficou acesa | O Mestre da Ronda guarda a porta |
| **Bairro Alto** | Não se entra. Uma escadaria com grade fechada **por dentro** e a placa "Sobe quem for chamado". No primeiro degrau, muita cera derretida | [?] |

Há duas pontes. "A Ponte" é a do povoado; a do vale é sempre "a Ponte dos Nove Arcos".

## 3. Cronologia

Quase nada tem data. As únicas medidas de tempo firmes são os **nove anos** e as que as personagens
contam em dias. **A ordem entre blocos marcados "sem data" não está estabelecida**: não a afirme.

### Antes

| Quando | O que houve | Grau e fonte |
|---|---|---|
| Infância de Quitéria | Ela inventa a fala de luz, com um espelhinho, para conversar com a vizinha da frente, surda: Dalva | [R] as duas, em separado, e coincidem |
| Sem data | A luz do Farol ia de espelho em espelho, Ribeira, Ponte e Alto, e dali se via da Cidade | [R] Quitéria. [V] o caminho dos espelhos funciona |
| Sem data | A Cidade encomenda à Ribeira 400 espelhos do tamanho de um rosto, para as muralhas, voltados para dentro. Paga adiantado | [R] a encomenda na oficina |
| Sem data | A guarda da ponte pede cada vez mais pedra | [R] nota da pedreira |
| Sem data, uma semana | Pedágio: segunda, 41 entram e 38 saem; terça, 40 e 44; **quarta, saem 212 sem bagagem**; quinta, ninguém, "fechada para obras"; sexta, portão fechado, trancas do lado de cá | [R] caderno do pedágio |
| Sem data | Ordem ao Alferes: refazer as ameias voltadas para a Cidade; nada do que está dentro atravessa, "chame pelo nome de quem chamar". A troca da guarda viria em três dias. Mais de cem riscos na margem | [R] as ordens; [V] os riscos |
| Sem data | A Cidade recebe o dízimo de Campanário: "Não enviem mais mensageiros" | [R] recibo no celeiro |
| **Há nove anos** | O sino de Campanário para de soar, sem quebrar; os pássaros já foram. Irene escreve a **quarta** carta ao povoado | [R] a carta, datada |
| Depois da carta | O mensageiro morre na Floresta. A carta não chega | [V] o casulo, o uniforme vazio, o lacre inteiro |
| Há nove anos, num dia de festa | Todos somem de Campanário. As roupas ficam, a mesa continua posta. Dalva varria a cozinha e não percebeu; Tomé tinha ido buscar carvão | [V] o cenário; [R] os dois |
| Sem data | Irene conclui que o sino é *ouvido*, tira o badalo e promete não o largar | [R] diário |
| Sem data, antes de Lina | Alguém, no quarto da casa da janela, copia a fala de luz "das duas meninas dos espelhinhos", que nunca souberam. Num inverno, responde "apague" à luz do vale, por cuidado: "aqui, toda luz se paga" | [V] o caderno existe; [R] o que conta. Sem assinatura: quem foi, [?] |
| Sem data | Os sinos descem das torres da Soleira | [R] Zenóbia, o livro de hóspedes |
| Sem data, dez noites | A Rua das Candeias se recusa a apagar as luzes. "Nada veio", noite após noite. Na nona, os apagadores. Na décima decidem subir a escadaria, com as luzes na mão, e perguntar quem manda apagar. De manhã a rua está vazia | [V] a mesa posta, a cera no degrau; [R] o diário, o edital |
| Primeiro inverno do Farol | Única resposta em nove anos: "apague". Quitéria não apagou | [R] livro do farol |
| Sem data, dias 11 a 13 de uma viagem | A caravana de oito para na Estrada. Os bois "pararam de ouvir". Anselmo grita a noite inteira e ninguém o ouve; sete partem com o sino pequeno | [R] livro da caravana e Anselmo |
| Depois | Os sete dormem na Ladeira (deixam o lugar dele), amarram o sino à roda do moinho e entram na Cidade, avisados de que não se sai, "porque lá dentro havia luz" | [V] os sinais; [R] registro da ponte |
| Depois | Os sete pedem mesa para oito na Estalagem, e se separam. Lina, a mais nova, vê a luz do vale nas primeiras noites; ela some, e a menina passa a repeti-la, sem saber o que diz | [R] Serafim, Baltazar, Lina; [V] as sete assinaturas no livro de hóspedes |
| Há seis anos | Corvina chega "ontem". Continua a chegar ontem | [R] Serafim, por gestos |

### Durante o jogo

| Ordem | O que o protagonista faz | Obrigatório? |
|---|---|---|
| Prólogo | Livra o Jardim dos ratos (a alquimista) e a lavoura das cobras (o fazendeiro). Ganha o Porrete e o Passe | A lavoura, sim: é dela que vem o Passe |
| Prólogo | Vence a Aranha gigante. Um casulo se abre | Sim. Ler a carta, não |
| Ato I | Estrada Velha; Pouso: Dalva, Tomé, a tranca da trilha | Só a passagem |
| Ato I | Resgata Nilo no Brejo | Não |
| Ato I | Em Campanário, vence a Sineira, prende o badalo e **toca o sino**. Os vazios param, um cachorro late, o vento volta, e outro sino responde do lado da Cidade | Sim |
| Ato I | Desce ao vale e chega ao Farol. Na véspera tinham ouvido dois sinos e chovido, pela primeira vez em anos [R] | Sim |
| Ato I | Encontra Téo e vira o espelho da Ribeira | Sim |
| Ato I | Segue os sete da caravana e conta a Anselmo | Não |
| Ato I | Leva o recado de Quitéria a Dalva | Não |
| Ato I | Vence o Alferes e vira o espelho da Ponte | O Alferes e o espelho, sim |
| Ato I, fim | Descobre o último espelho. **A Cidade se acende, um sino toca, e tudo se apaga depressa demais.** Uma janela fica: curto, curto, comprido | Sim |
| Ato II | Desce do Alto e entra na Soleira. Se falar com Bastiana ou abrir a grade, ouve de longe o sino de Campanário, que os outros não ouvem | A entrada, sim; o sino, não |
| Ato II | Pergunta a Amália; Baltazar conta dos sete e abre o tapume | Sim |
| Ato II | Vence o Mestre da Ronda. Os lampiões da rua se acendem | Sim |
| Ato II | **Encontra Lina na janela.** Ela fica sabendo o que vinha dizendo | Sim |
| Ato II | Leva a carta a Anselmo e a notícia a Quitéria, que por uma noite muda a frase: comprido, curto, comprido, "eu vi" | Não |
| Ato II | Leva a Eulália o diário da rua; leva a Abel a lanterna da filha | Não |
| Ato II | Ergue a grade do rio, do Pátio ao Farol | Não |

O que não é obrigatório **pode não ter acontecido** na aventura de um jogador. Texto futuro que dependa
disso consulta o feito (`Jogador.Fez`) e precisa ter uma versão para quem não o fez.

## 4. Personagens

### No povoado

| Quem | O que se sabe [V] | O que diz [R] | Cuidado |
|---|---|---|---|
| **Protagonista** | Morador comum, com casa própria. Masculino ou feminino, nome escolhido. Lenço vermelho | Não tem falas | Nenhum texto concorda com o gênero nem depende da aparência |
| **A alquimista** | Vende poções, devolve pontos, tem o círculo no chão. Sem nome no jogo | Agradece pelo jardim. Depois do sino: "Não ouvi sino algum. E se eu fosse você, também não". Deixa levar o cajado da parede e ensina os feitiços. Onde aprendeu? "Lendo rótulos" [R] | Ela **nega o que o capitão confirma**. Por quê, não se diz. Não é vilã nem cúmplice de nada, por ora. "Lendo rótulos" é evasiva, e não resposta: não ligar a magia ao círculo, ao Silêncio nem ao povoado poupado |
| **O fazendeiro** | Entrega o Passe | "Os camponeses fugiram" das cobras; depois eles voltam | — |
| **O capitão** (Posto) | Guarda o portão, ensina a primeira habilidade, deixa levar o escudo de tábuas | "Além da ponte não há patrulha." Do escudo: "não pensa por ninguém". Depois: "Ouvi um sino esta noite. Nós não temos sino" | Ver o mistério da tranca |
| **A sentinela** (Praça) e **o feirante** | Um confere o Passe e empresta o arco, o outro compra e vende | A sentinela: "Deram-me a lança, e o arco ficou para os pombos" | — |

### Na estrada

| Quem | O que se sabe [V] | O que diz [R] | Ligações |
|---|---|---|---|
| **Dalva** | Cuida do fogo do Pouso. Surda de nascença, lê lábios e a fala de luz | Morava em Campanário. Achava que a luz do vale era uma estrela | Avó de Nilo; amiga de infância de Quitéria |
| **Tomé** | Ferreiro. Vende e ensina | Escapou por ter ido buscar carvão. Nunca lhe falaram do povoado. O pique do Alferes é obra da Guarda: "ninguém foi rendê-los" | Companheiro de abrigo de Dalva |
| **Nilo** | Três dias preso num barco, no Brejo | Viu a luz piscar "igual, igual, igual" | Neto de Dalva |
| **Irene** | Sineira de Campanário, autora da carta e do diário | A avó dela se lembrava do povoado | [I] A **Sineira** que se enfrenta é o que restou dela: traz o badalo que ela jurou não largar. O jogo não o afirma |
| **O mensageiro** | Uniforme vazio num casulo | — | Levava a quarta carta |

### No vale

| Quem | O que se sabe [V] | O que diz [R] | Ligações |
|---|---|---|---|
| **Quitéria** | Faroleira. Acende a luz há nove anos | "Estou aqui." Acha que o Silêncio é um bicho com fome (segundo Ismênia) | Mestra de Téo; amiga de Dalva |
| **Téo** | Aprendiz. Cinco dias na torre da Ribeira | Os Reflexos não sobem escada, e repetem o que você faz, atrasados | — |
| **Anselmo** | O oitavo da caravana. Fala como quem grita, e mal se ouve | Acha que é castigo (segundo Ismênia). Se souber dos sete: "não foi por raiva que foram" | Guardava a aliança de quem ainda não tinha com quem usá-la |
| **Ismênia** | Ourives. Vende e devolve pontos | "Alguém fez uma conta e nós ficamos no resto. Nenhum de nós sabe nada" | — |
| **O Alferes da Ponte** | Vencido pelo protagonista. Tinha a chave | "Ainda cumpre a última ordem que recebeu" | Ninguém foi rendê-lo |
| **Os sete da caravana** | Seis nomes e uma marca de mão no moinho | "Se Anselmo passar, que ouça. Fomos pela ponte" | Entraram na Cidade. Três vivem na Soleira: Baltazar, Odila e Lina |

### Na Soleira

| Quem | O que se sabe [V] | O que diz [R] | Ligações e cuidados |
|---|---|---|---|
| **Bastiana** | Porteira de um portão aberto | Ninguém sai: quem entra na bruma volta. "Só acha o caminho quem ouve alguém chamar do lado de fora" | A regra é a explicação *dela*. Funciona para o protagonista, que ouve o sino que tocou |
| **Amália** | Intendente da Partilha. Raciona, e nunca faltou | "O Silêncio vem à luz. Está nos meus livros." Depois: "Os livros continuam certos. Não mexa neles" | [I] Sabe quem leva o pão, e anota "ratos". Não é vilã |
| **Baltazar** | Da caravana. Carrega sacos para a Partilha e leva pão a Lina | Dois subiram a escadaria e não desceram; dois tentaram sair pela bruma até "só voltar o barulho dos passos" | Ronca, segundo Odila |
| **Odila** | Da caravana. Está com os Mudos e escreve numa lousa. "Não perdi a voz. Guardei" | Ouve passos, muitos, na Rua das Candeias. Duvida de que o Silêncio queira dizer algo | Os Mudos não são uma seita uniforme |
| **Lina** | A mais nova da caravana, a marca de mão do moinho. Fez o sinal todas as noites sem saber o que dizia | Antes de cada matraca pisca uma luz numa torre do alto, de onde veio o sino. "Pode ser a mesma pessoa" | Era dela a aliança que Anselmo guardava. É palpite, e ela o diz como palpite |
| **Zenóbia** | Dos Sineiros. Quer um sino de volta | A rua dormiu porque não havia sino. Na última tentativa o irmão perdeu a voz, e a rua de cima, o eco. **Não foram eles** que responderam ao sino de Campanário | O risco dos Sineiros é real |
| **Eulália** | Arquivista. Guarda versões, sem escolher | No mapa dela há "um branco do tamanho do meu polegar" onde fica o povoado | Ela não sabe o que é |
| **Abel** | Acende e apaga os lampiões. Tinha oficina na rua | A filha ficou lá na noite em que a rua sumiu | O nome da filha não foi dito |
| **Perpétua** | Fala com um espelhinho | O reflexo do marido ficou no espelho uma semana depois dele | Pode ser luto, pode ser verdade |
| **Zito** | Mensageiro. Entrega na grade as cartas dos outros bairros, e elas somem | Tem uma resposta antiga para Campanário: "Já não recebemos cartas. Não por não querermos" | De quem, [?] |
| **Serafim** | Estalajadeiro | Pôs o oitavo prato quando os sete pediram | Assinou no livro algo que não se lembra de ter escrito |
| **Corvina** | Viajante. Chegou "ontem" | Vinha comprar vidro para vender na Ribeira | Não sabe que a Ribeira se alagou. Os textos não lho contam |
| **Brites, Olavo, Mirela** | Ferreira, alquimista, joalheira | Olavo admira quem mediu as poções do protagonista, e não quer saber o nome. Mirela já contou 401 espelhos. Desde a 21-B a forja está acesa ("pegou depois da terceira ofensa"), o caldeirão ferve, e Mirela tira os desenhos da gaveta. Mirela faz o Manto das candeias com seis pavios da Rua: para ela é algodão que não acende, bom para uma bainha, e "contei duas vezes" [R] | Olavo **não** conhece a alquimista do povoado. O Escudo de cacos de Brites é só ofício: "o que vem de luz bate aí e se perde" [R], e não explica o que os espelhos fazem. Mirela monta o Colar de cacos com os cacos "virados para fora": é cisma dela, e não explica o espelho 401. O Cajado de espelhos também é ofício dela, e a poção de mana, de Olavo: "Violeta, e não me pergunte por quê" |
| **Custódio** | Feirante | — | — |
| **O último inquilino** | Um caderno, sem assinatura | Ver a cronologia | [?] Quem foi, e para onde foi |

### As criaturas

| Quem | O que o jogo mostra [V] |
|---|---|
| Ratos, cobras, a Aranha, lobos, sapos | Bichos. Que estejam *fugindo* de algo é [H]: ninguém o disse |
| Ocos | Roupas que andam, sem ninguém dentro. Quando o sino toca, são só roupas |
| Ecos | Ondas de som. A armadura não as apara |
| Vigias ocos | Ocos com o uniforme da Guarda, na Ladeira, na Ribeira e na Ponte |
| Reflexos | Imitam com atraso, somem e reaparecem. O do espelho coberto mexe a boca: "pelo jeito dos lábios, é o seu nome" |
| Traças-da-luz | Viram-se para o Farol e piscam com ele |
| Apagadores e o Mestre da Ronda | Sobretudos de ofício, sem ninguém dentro. Apagam lampiões. O armário deles tem um cabide por nome |
| Acendedores | Devolvem vida aos outros. O que acendem, não se diz |

O que Ocos, Ecos, Reflexos e apagadores **são** está em aberto.

## 5. Quem sabe o quê

Ninguém sabe a causa. Uma personagem só pode falar do que está na linha dela, ou do que o protagonista
lhe contou.

| Personagem | Sabe | Não sabe, ou erra |
|---|---|---|
| Alquimista | [?] Mais do que diz. Quanto, ninguém decidiu. Ensina magia, e não conta com quem aprendeu | — |
| Capitão | Que um sino tocou, e que o povoado não tem um | De onde veio |
| Dalva | O dia da festa; a fala de luz. Depois do recado, que a luz era Quitéria | O que levou as pessoas |
| Tomé | Como os Ocos lutam; que a Guarda não foi rendida | Que o povoado existia |
| Nilo | O ritmo da luz; depois, que o outro sino vem do mesmo lado | O que a luz diz |
| Quitéria | Que os espelhos foram virados; "apague"; que a Cidade respondeu | Quem virou, quem respondeu |
| Téo | Os hábitos dos Reflexos; que o céu "ficou amarelo, depois preto" | O que eles são |
| Anselmo | Que gritou e não foi ouvido. Se lhe contarem, que perguntaram por ele | Se os sete vivem |
| Bastiana | Que ninguém sai, e que o protagonista sai | O motivo; ela tem uma explicação |
| Amália | Quanto pão há | O que houve na rua. A Partilha manda apagar, mas o edital diz que ela "também perguntou" por quê |
| Zenóbia | Que não foram os Sineiros que responderam | Quem foi |
| Odila | Que se ouvem passos na rua vazia | De quem |
| Lina | Depois do protagonista, o que a luz diz; que há alguém na torre do Bairro Alto | Quem; que fim levaram os outros quatro |
| Anselmo e Quitéria, se avisados | Que Lina, Baltazar e Odila vivem; quem respondia | Como tirá-los de lá |
| Ismênia | As três teorias, e que são só teorias | — |
| O jogador | Tudo o que leu. É o único que juntou o povoado, Campanário e o vale | — |

**No vale e na Soleira, ninguém sabe do círculo da Cabana.** Só o jogador pode ligar o marco da légua a ele.

## 6. Pistas

| Pista | Onde | Aponta para | Situação |
|---|---|---|---|
| O círculo no chão da Cabana | Cabana | O segredo da alquimista | Sem explicação |
| O mesmo desenho, **com um pedaço faltando**; verde de um lado, sem cor do outro | Marco da légua | Alguma ligação entre o desenho e o alcance do Silêncio | Sem explicação. Ligação não é causa |
| O povoado não está em mapa nenhum | Carta; Tomé | Foi esquecido, ou escondido | [?] |
| "Esta é a quarta carta" | Floresta | Três pedidos anteriores | [?] Se chegaram, e a quem |
| Um lugar à mesa: "Para quem vier do povoado" | Campanário | Esperavam alguém | [?] |
| A trilha da patrulha foi vigiada **para não se abrir**, do lado do Pouso | Tranca | Alguém isolava o povoado, ou protegia os outros dele | [?] |
| Os bois, a caravana, o caderno: "pararam de ouvir", "a mamãe falou mas eu não escutei" | Estrada, Campanário | O Silêncio atinge primeiro o *ouvir* | [I] |
| O pão macio, a sopa nem quente nem fria | Campanário | O tempo também parou ali | [I] |
| O sino é ouvido por outra coisa | Diário de Irene | Algo que escuta | [R]. Ela pode estar errada |
| Espelhos virados para baixo na carroça; para dentro nas muralhas; cobertos na Ribeira; virados na rota | Brejo, Ribeira, Ponte | Todos temem o que o espelho mostra, ou o que passa por ele | [I] |
| Trancas e ameias do lado de cá | Pedágio, Ponte | A Cidade não se fechou: *foi fechada* | [I] |
| 212 pessoas sem bagagem | Pedágio | Fuga. Para onde, não se sabe | [?] |
| "Apague" | Livro do farol | Alguém na Cidade entendia a luz, e a temia ou a protegia | [?] |
| As janelas se apagam depressa: "alguém mandou" | Alto da Vigia | A Cidade tem quem mande | [I] |
| O portão está aberto, e não se sai | Soleira | Sair depende de ser chamado por um som, e não de uma tranca | [R] Bastiana. O protagonista sai [V] |
| "Quem está no espelho está na Cidade": a Contagem | Muralha | Os espelhos servem para conferir quem existe | [R] o costume; [?] a função para que foram encomendados |
| O reflexo do protagonista "para junto. Desta vez" | Muralha | Os Reflexos da Ribeira imitavam com atraso | [?] |
| A cera no degrau de baixo, do lado de lá da grade | Escadaria | A gente da rua chegou à escadaria, e **passou da grade** | [I] |
| "Por que lá em cima ninguém disse que chegaram?" | Eulália | O Bairro Alto esconde algo | [I] |
| Um hóspede que saiu "antes de chegar" | Livro de hóspedes | O tempo não anda direito ali | [?] |
| A ordem de apagar e o sino, da mesma torre | Lina | Quem manda calar também respondeu | [R] |
| O pavês escorado, com a escala a carvão: "o último turno não tem nome" | Ponte dos Nove Arcos | Mais um sinal de que ninguém foi render a Guarda | [V] o objeto; [?] de quem era o turno |
| Um arco sem corda, com a corda enrolada ao lado, e três estacas na encosta: "Espere chegar à terceira estaca" | Ladeira da Névoa | Alguém da Guarda esperava voltar àquele posto | [V] o objeto; [?] por que o deixou |
| "Já não sei de que lado estou olhando" | Banco do vigia | A dúvida sobre quem está preso | [?] |

## 7. Verdades estabelecidas

O que uma fase futura **não pode** contradizer:

1. O Silêncio chega como ausência. Não houve fogo, peste nem guerra em Campanário.
2. As pessoas de Campanário sumiram; as roupas e a festa ficaram.
3. O sino de Campanário voltou a tocar, e os Ocos dali caíram. O som e o vento voltaram. (No jogo, um
   descanso ainda repovoa a vila: é regra do farm, e não um fato da história.)
4. Outro sino respondeu, do lado da Cidade. Mais de uma pessoa o ouviu.
5. A luz do vale era Quitéria, e a frase é "estou aqui": curto, curto, comprido.
6. Quitéria e Dalva se conhecem desde meninas e voltaram a conversar (se o recado foi levado).
7. Os sete da caravana chegaram à ponte e entraram na Cidade.
8. A rota dos espelhos está completa: do Farol ao Alto, a luz chega à Cidade.
9. A Cidade está de pé, tem luz e um sino, e respondeu. Uma janela ficou acesa.
10. O povoado continua quase intacto, e o porquê não foi dito.
11. A Cidade é habitada. Há gente, comércio, ofício e regras na Soleira.
12. Quem ficou na janela é Lina, a sétima da caravana. Baltazar e Odila também vivem.
13. O protagonista entra e sai da Cidade, pelo morro e pelo rio.
14. A Rua das Candeias acendeu tudo por dez noites, e nas anotações da rua "nada veio".
15. *(Só um caderno sem assinatura o conta [R].)* Quem escreveu "apague" morava no quarto da janela, antes de Lina, e aprendera a língua vendo as duas
    meninas. Quem era não se sabe.

## 8. Mistérios em aberto

**Nenhum tem resposta, nem aqui.** Não escolha uma ao escrever um texto; se ele a exigir, pergunte ao
proprietário.

- O que é o Silêncio e de onde vem.
- Por que o povoado foi poupado, e o que são os círculos.
- O que a alquimista sabe, e por que nega o sino.
- O que foi feito das outras três cartas, e quem as recebeu.
- Quem vigiava a trilha da patrulha, e para proteger quem.
- Para onde foram as pessoas de Campanário, e as 212.
- Se alguma coisa ouve o sino. Se tocá-lo foi certo, e que preço teve.
- Quem tocou o sino que respondeu. Não foram os Sineiros [R]; veio do Bairro Alto [R].
- Quem virou os espelhos da rota. O da Ponte foi mantido engraxado, mesmo virado para a parede.
- O que são os Reflexos, e por que um deles saberia o nome do protagonista.
- Quem era o inquilino que respondeu "apague", e que fim levou.
- Quem mandou apagar as janelas, e desde quando se apagam. A Partilha faz cumprir a regra, e pelo edital também perguntou por quê.
  Amália: "Veio a ordem, e fiz apagar" [R].
- Por que não se sai, e por que um som de fora abre o caminho. Bastiana só conhece o costume.
- Para onde foi a Rua das Candeias. Há quatro versões, e nenhuma foi escolhida.
- O que foi feito dos outros quatro da caravana: dois no Bairro Alto, dois na bruma.
- Quem vive no Bairro Alto, e quem lê as cartas da grade.
- Se a Cidade se protege do que há fora, ou se os de fora se protegem dela.

- Com quem a alquimista aprendeu, de quem era o cajado da parede, e o que a magia é. **A magia não explica o Silêncio**, nem o contrário.

## 9. Hipóteses

As três do povoado (o Círculo, o Esquecido, a Semente) estão em
[GAME_DESIGN.md](GAME_DESIGN.md), seção 4, com forças e riscos. A recomendação que há lá é de design:
**não é um fato da história, e nenhuma foi escolhida.** O que o jogo mostrou serve às três.

As de dentro do jogo, ditas por Ismênia: um bicho com fome (Quitéria), um castigo (Anselmo), uma conta
de que sobrou o resto (ela mesma). Contradizem-se de propósito. Uma fase futura pode acrescentar
outras; nenhuma personagem deve apresentar a sua como certeza.

As da Soleira, sobre a Rua das Candeias: a luz chamou o Silêncio (Partilha); faltou um sino que os
acordasse (Sineiros); ninguém sumiu, só não os escutamos (Mudos); subiram para perguntar (o diário).
Cada facção vê ali a prova do que já pensava. O diário enfraquece a primeira, sem desmenti-la: na décima
noite algo aconteceu.

Ideias da seção 4 do GAME_DESIGN que **ainda não estão no jogo**, e por isso não contam como pista dada:
ninguém receber cartas na Praça; a guarda impedir que alguém saia e conte; os bichos fugirem de algo.

## 10. Ganchos para os próximos atos

O que o jogador espera ver retomado. São promessas, e não um roteiro.

| Gancho | Quem espera |
|---|---|
| **A torre do Bairro Alto**: o sino e a ordem de apagar teriam vindo dela [R] | Lina, Zenóbia, o jogador |
| A escadaria, e a gente da Rua das Candeias que a subiu | Abel, Eulália |
| Os outros quatro da caravana | Anselmo, Baltazar |
| Tirar Lina da Cidade: "Quando a porta deixar, eu vou" | Anselmo, que pôs o prato |
| O espelho 401 | Mirela |
| A resposta a Campanário, que Zito não consegue entregar | O protagonista |
| O branco no mapa de Eulália | O povoado |
| O que fazer com o que o Silêncio deixa (retalho, pavio) | Os três artesãos: nenhum disse saber. Desde a 22-B.1-B Mirela costura pavios numa bainha, como algodão que não pega fogo: usa-os, e não sabe o que são. O gancho continua |
| O Reflexo que diz o seu nome | O protagonista |
| O sino da Cidade | Irene; quem tocou o de Campanário |
| Voltar à alquimista sabendo mais | O povoado. É o lar: precisa continuar importando |
| As outras três cartas | O povoado, o Posto |
| O círculo incompleto do marco | O Ato III. Não antes |

Pela regra do mistério [D], a causa não se revela antes do Ato III.

## 11. Rotina de continuidade

**Antes de escrever** um texto, uma personagem, um lugar ou uma quest:

1. Ler as seções 5, 7 e 8 e a linha das personagens envolvidas.
2. Procurar no jogo o nome ou o tema (`Motor/Mundo*.cs`, `World/Area*.cs`): o texto manda.
3. Responder a três perguntas: quem fala *poderia saber* disto? Contradiz a seção 7? Responde a
   algo da seção 8? Se a última for sim, parar e perguntar ao proprietário.
4. Se depende de algo opcional, escrever também a versão de quem não o fez.

**Depois**, na mesma mudança (o texto e este arquivo vão no mesmo commit):

1. Registrar o fato na seção certa, com o grau e a fonte.
2. Atualizar "Quem sabe o quê" se alguém aprendeu algo.
3. Se um mistério foi respondido, por decisão do proprietário, tirá-lo da seção 8, levá-lo à 7 e
   anotar abaixo.
4. Se um texto antigo mudou, dizer aqui qual e por quê: quem já jogou leu a versão anterior.

**Ao fechar uma fase**, reler este arquivo contra os textos novos e rever os ganchos.

### Decisões e retificações

| Data | O quê |
|---|---|
| Fase 20 | No livro da caravana, o sino pequeno deixou de estar na carroça: ficou só o gancho, porque os sete o levaram. Quem jogou até a v0.6.0-alpha leu a versão anterior |
| 23/12/2026 | O proprietário aprova a narrativa do Ato I. Este arquivo é criado (Fase 20-B). Nenhum texto do jogo mudou com ele |
| Fase 21 | Três respostas locais, **por confirmar pelo proprietário**: quem ficou na janela (Lina), que parte dos sete vive, e de onde veio o "apague" (sem dizer quem o escreveu). Nasceram da missão, que pedia usar a janela e admitia sobreviventes. Origem do Silêncio, papel do Círculo, povoado poupado e responsabilidade da alquimista continuam como estavam |
| 23/12/2026 | O proprietário aprova a Fase 21, narrativa incluída: as três respostas acima deixam de ser provisórias |
| Fase 21-B | **Textos mudados**: o fim da primeira conversa com Brites, Olavo e Mirela, e os balões de Brites e de Olavo. Diziam que a forja, o caldeirão e o desenho ainda esperavam; agora fabricam. Quem jogou a Fase 21 leu a versão anterior |
| Fase 21-B | **Contradição corrigida**: a quest "O sino pequeno" dizia que Anselmo "nunca soube" dos sete mesmo depois de ele ler a carta de Lina. Com a carta entregue, o diário diz que ele já sabe dela, e que lhe falta o caminho dos sete. Vale nas duas ordens, e não muda a quest |
| Fase 21-B | O cofre do vidreiro (Ribeira) passa a servir ao Colar de cacos: Mirela pede para ver um molde de vidreiro. O texto do cofre não mudou |
| Fase 22-A.1 | Dois achados novos (o armeiro do Posto e o pavês da Ponte) e uma fala de receita de Brites. Nenhum texto antigo mudou, e nenhum mistério foi tocado |
| Fase 22-A.2 | Um achado novo (o arco da sentinela, na Ladeira) e uma fala de receita de Brites, sobre a corda de seda. O capitão e Tomé ensinam a usar o arco, sem fala nova. Nenhum texto antigo mudou, e nenhum mistério foi tocado: o achado não diz quem era a sentinela nem o que ela esperava |
| Fase 22-B.1 | A magia entra na história (confirmada: ver abaixo). Três achados novos: o cajado na parede da Cabana, o arco que a sentinela da Praça empresta (antes, o feirante o vendia) e a cana de soprar vidro, na Ribeira. Duas falas de receita, de Olavo e de Mirela. Nenhum texto antigo mudou, e nenhum mistério foi respondido: a alquimista desconversa, a magia não explica o Silêncio, e de quem era o cajado fica em aberto (seção 8) |
| 26/12/2026 | O proprietário aprova a Fase 22-B.1 inteira, narrativa incluída: o que estava por confirmar deixa de ser provisório |
| 26/12/2026 | O proprietário aprova a Fase 22-B.1-B inteira. Os refinamentos que a seguem não têm texto de história |
| Fase 22-B.1-B | Um achado novo, a veste no cabide da Ribeira, entre as duas oficinas: alguém trabalhava com vidro e cortou as mangas; de quem era não se diz, e não há nome nenhum nela. Uma fala de receita de Mirela, para o Manto das candeias, e quatro descrições de peças. O pavio passa a servir para alguma coisa sem que se saiba o que é. Nenhum texto antigo mudou, e nenhum mistério foi tocado |
