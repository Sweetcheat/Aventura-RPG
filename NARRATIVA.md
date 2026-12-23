# Aventura RPG — Referência narrativa

O que a história já disse, quem sabe o quê, e o que continua em aberto. Serve para que uma fase
nova não contradiga as anteriores nem responda sem querer a um mistério. Cobre o Prólogo, o Ato I
e a primeira visão da Cidade (Fases 1 a 20). O proprietário jogou e aprovou esta narrativa, e
quer a sua coesão preservada por toda a campanha.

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
                                     Farol ⇄ Ribeira ⇄ Ponte dos Nove Arcos ⇄ Alto da Vigia ─ ─ Cidade

A viagem é de oeste para leste. A Cidade só foi vista de longe: não há caminho até ela ainda.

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
| Cidade | Muralhas, torres partidas, telhados até onde a vista alcança. Mais janelas do que gente em todos os outros lugares | Ainda não se chega |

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
| Primeiro inverno do Farol | Única resposta em nove anos: "apague". Quitéria não apagou | [R] livro do farol |
| Sem data, dias 11 a 13 de uma viagem | A caravana de oito para na Estrada. Os bois "pararam de ouvir". Anselmo grita a noite inteira e ninguém o ouve; sete partem com o sino pequeno | [R] livro da caravana e Anselmo |
| Depois | Os sete dormem na Ladeira (deixam o lugar dele), amarram o sino à roda do moinho e entram na Cidade, avisados de que não se sai, "porque lá dentro havia luz" | [V] os sinais; [R] registro da ponte |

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

O que não é obrigatório **pode não ter acontecido** na aventura de um jogador. Texto futuro que dependa
disso consulta o feito (`Jogador.Fez`) e precisa ter uma versão para quem não o fez.

## 4. Personagens

### No povoado

| Quem | O que se sabe [V] | O que diz [R] | Cuidado |
|---|---|---|---|
| **Protagonista** | Morador comum, com casa própria. Masculino ou feminino, nome escolhido. Lenço vermelho | Não tem falas | Nenhum texto concorda com o gênero nem depende da aparência |
| **A alquimista** | Vende poções, devolve pontos, tem o círculo no chão. Sem nome no jogo | Agradece pelo jardim. Depois do sino: "Não ouvi sino algum. E se eu fosse você, também não" | Ela **nega o que o capitão confirma**. Por quê, não se diz. Não é vilã nem cúmplice de nada, por ora |
| **O fazendeiro** | Entrega o Passe | "Os camponeses fugiram" das cobras; depois eles voltam | — |
| **O capitão** (Posto) | Guarda o portão, ensina a primeira habilidade | "Além da ponte não há patrulha." Depois: "Ouvi um sino esta noite. Nós não temos sino" | Ver o mistério da tranca |
| **A sentinela** (Praça) e **o feirante** | Um confere o Passe, o outro compra e vende | — | — |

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
| **Os sete da caravana** | Seis nomes e uma marca de mão no moinho | "Se Anselmo passar, que ouça. Fomos pela ponte" | Entraram na Cidade. Destino: [?] |
| **Quem ficou na janela** | Uma luz acesa, que faz o sinal do Farol | — | [?] |

### As criaturas

| Quem | O que o jogo mostra [V] |
|---|---|
| Ratos, cobras, a Aranha, lobos, sapos | Bichos. Que estejam *fugindo* de algo é [H]: ninguém o disse |
| Ocos | Roupas que andam, sem ninguém dentro. Quando o sino toca, são só roupas |
| Ecos | Ondas de som. A armadura não as apara |
| Vigias ocos | Ocos com o uniforme da Guarda, na Ladeira, na Ribeira e na Ponte |
| Reflexos | Imitam com atraso, somem e reaparecem. O do espelho coberto mexe a boca: "pelo jeito dos lábios, é o seu nome" |
| Traças-da-luz | Viram-se para o Farol e piscam com ele |
| Acendedores | Devolvem vida aos outros. O que acendem, não se diz |

O que Ocos, Ecos e Reflexos **são** está em aberto.

## 5. Quem sabe o quê

Ninguém sabe a causa. Uma personagem só pode falar do que está na linha dela, ou do que o protagonista
lhe contou.

| Personagem | Sabe | Não sabe, ou erra |
|---|---|---|
| Alquimista | [?] Mais do que diz. Quanto, ninguém decidiu | — |
| Capitão | Que um sino tocou, e que o povoado não tem um | De onde veio |
| Dalva | O dia da festa; a fala de luz. Depois do recado, que a luz era Quitéria | O que levou as pessoas |
| Tomé | Como os Ocos lutam; que a Guarda não foi rendida | Que o povoado existia |
| Nilo | O ritmo da luz; depois, que o outro sino vem do mesmo lado | O que a luz diz |
| Quitéria | Que os espelhos foram virados; "apague"; que a Cidade respondeu | Quem virou, quem respondeu |
| Téo | Os hábitos dos Reflexos; que o céu "ficou amarelo, depois preto" | O que eles são |
| Anselmo | Que gritou e não foi ouvido. Se lhe contarem, que perguntaram por ele | Se os sete vivem |
| Ismênia | As três teorias, e que são só teorias | — |
| O jogador | Tudo o que leu. É o único que juntou o povoado, Campanário e o vale | — |

**No vale, ninguém sabe do círculo da Cabana.** Só o jogador pode ligar o marco da légua a ele.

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
- Quem tocou o sino que respondeu.
- Quem virou os espelhos da rota. O da Ponte foi mantido engraxado, mesmo virado para a parede.
- O que são os Reflexos, e por que um deles saberia o nome do protagonista.
- Quem na Cidade respondeu "apague". E como lia uma língua que Quitéria inventou quando menina.
- Quem mandou apagar as janelas. Quem ficou na última: um dos sete, outra pessoa, ou algo que só
  repete o que vê.
- Se a Cidade se protege do que há fora, ou se os de fora se protegem dela.

## 9. Hipóteses

As três do povoado (o Círculo, o Esquecido, a Semente) estão em
[GAME_DESIGN.md](GAME_DESIGN.md), seção 4, com forças e riscos. A recomendação que há lá é de design:
**não é um fato da história, e nenhuma foi escolhida.** O que o jogo mostrou serve às três.

As de dentro do jogo, ditas por Ismênia: um bicho com fome (Quitéria), um castigo (Anselmo), uma conta
de que sobrou o resto (ela mesma). Contradizem-se de propósito. Uma fase futura pode acrescentar
outras; nenhuma personagem deve apresentar a sua como certeza.

Ideias da seção 4 do GAME_DESIGN que **ainda não estão no jogo**, e por isso não contam como pista dada:
ninguém receber cartas na Praça; a guarda impedir que alguém saia e conte; os bichos fugirem de algo;
as três facções da Cidade.

## 10. Ganchos para os próximos atos

O que o jogador espera ver retomado. São promessas, e não um roteiro.

| Gancho | Quem espera |
|---|---|
| A janela que respondeu | O jogador e Quitéria: "Agora preciso pensar no que dizer" |
| Os sete da caravana, dentro da Cidade | Anselmo |
| O aviso do registro: "entrar pode, não se sai" | Quem entrar |
| Quem manda apagar as luzes | A Cidade |
| Os 400 espelhos voltados para dentro | A muralha, vista por dentro |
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
