# Balanceamento (Fase 16)

Números do Prólogo e o que se mediu. As nove áreas são só o começo da jornada:
isto não é o balanceamento do jogo inteiro. A intenção por trás das regras está
em [GAME_DESIGN.md](GAME_DESIGN.md). A análise da v0.1.0-alpha está no histórico
do Git (commit `41cdf67`).

## Regras atuais

| Regra | Valor |
|---|---|
| Experiência total para o nível *n* | 25 · n · (n − 1): 50, 150, 300, 500... |
| Pontos por nível | 3 |
| Atributos iniciais | 5 em cada (Força, Agilidade, Vigor, Inteligência) |
| Vida máxima | 50, +5 por nível, +5 por ponto de Vigor |
| Força | dano: +3% (Espada), +7% (Porrete) por ponto |
| Agilidade | +2% de ritmo, +1% de crítico; dano: +2% (Espada), +3% (Faca) |
| Crítico | 5% + Agilidade + bônus da arma; dano x2 |
| Poção | 30% da vida natural (50, +5 por nível; sem Vigor nem peças), 15 de ouro; encorpada, 45% e uma carga de fôlego, 40 de ouro; 5 s entre uma e outra, de qualquer tipo (Fase 20-B) |
| Redistribuir pontos | 10 de ouro por nível |
| Mana máxima | 30, +1 por nível, +2 por ponto de Inteligência acima de 5 |
| Mana que volta | em paz, 12% da natural (sem a Inteligência) por segundo; em combate, só acertando dardos: 3% por segundo de golpe |
| Poção de mana | 50% da mana natural, 15 de ouro; 10 s entre uma e outra, à parte das de cura |
| Subir de nível | enche a vida, e não a mana |

| Arma | Dano | Intervalo | Alvos | Origem |
|---|---|---|---|---|
| Espada Enferrujada | 4–8 | 0,60 s | 2 | inicial |
| Porrete | 9–13 | 1,10 s | 3 | primeira quest concluída |
| Faca de Caça | 4–6, crítico +10% | 0,42 s | 1 | feirante, 80 de ouro |
| Mãos vazias | 1–3, Força +3%, Agilidade +2%, alcance 0,8 | 0,60 s | 1 | sem arma no conjunto em uso |

Trocar de conjunto (Fase 19-B) não custa tempo nem encurta a recarga do golpe já dado.

| Monstro | Vida | Dano | Intervalo | Aviso | XP | Ouro |
|---|---|---|---|---|---|---|
| Rato | 20 | 4–6 | 1,2 s | 0,45 s | 8 | 3 |
| Cobra | 36 | 7–11 | 1,6 s | 0,65 s | 14 | 6 |
| Aranha gigante | 300 | 16–24 | 1,8 s | 0,70 s | 120 | 60 |

O aviso, o alcance e a velocidade são do Godot (`Inimigo2D.Folhas`); o resto é do
Motor (`Mundo`, `Jogador`).

## Simulação

    dotnet run -c Release --project ferramentas/balanceamento

2.000 jornadas por linha com o Motor real: personagem novo, duas quests, até três
poções, sem inflar nada. "Esquiva" é a parte dos avisos a que o jogador reage a
tempo. É um modelo, com simplificações descritas no próprio programa: serve para
comparar opções, não para prever jogadores.

Vitória contra a Aranha na primeira tentativa, chegando no nível 3 (tabelas da Fase 16, com a cura de 40% e sem espera
entre poções; os números de hoje estão em "A cura das poções"):

| Build | sem esquivar | 30% | 60% | 80% |
|---|---|---|---|---|
| Sem gastar pontos | 0% | 36% | 95% | 100% |
| Esmagador (Força, Porrete) | 27% | 92% | 100% | 100% |
| Lâmina veloz (Agilidade, Faca) | 28% | 80% | 99% | 100% |
| Resistente (Vigor, Porrete) | 40% | 97% | 100% | 100% |
| Equilibrado (Espada) | 0% | 60% | 98% | 100% |

A luta dura de 12 a 20 s (eram 2 a 4 golpes).

Sem esquivar nada, um nível a mais muda tudo:

| Build | Nível 3 | Nível 4 | Nível 5 |
|---|---|---|---|
| Sem gastar pontos | 0% | 0% | 1% |
| Esmagador | 28% | 98% | 100% |
| Lâmina veloz (com 3 poções) | 67% | 100% | 100% |
| Resistente | 39% | 100% | 100% |
| Equilibrado | 0% | 31% | 99% |

Poder ao longo dos níveis (dano por segundo num alvo):

| Build | N1 | N3 | N5 | N8 | N12 |
|---|---|---|---|---|---|
| Esmagador (até 3 alvos) | 17 | 20 | 23 | 28 | 35 |
| Lâmina veloz (1 alvo) | 19 | 23 | 27 | 33 | 47 |
| Equilibrado (até 2 alvos) | 15 | 17 | 20 | 23 | 28 |

## No jogo real

Um roteiro jogou o Prólogo no Godot com teclas e física de verdade (só as
caminhadas entre saídas foram encurtadas), com Força e Vigor e o Porrete:

| Reação ao aviso | Jardim | Lavoura | Aranha |
|---|---|---|---|
| Nunca | vence, 37/50 | vence, 28/60 | perde 4 de 4 |
| 0,35 s | vence, 46/50 | vence, 60/60 | vence em 22 s, sem dano |
| 0,25 s | vence, 50/50 | vence, 60/60 | vence em 21 s, sem dano |

O roteiro reage sempre, e uma pessoa não: espere algo entre a primeira linha e as
outras. Os avisos eram mais curtos; com 0,35 s de reação não dava para escapar do
Rato nem da Cobra, e foram aumentados.

## Grupos grandes, antes da Fase 17

Cena experimental da Fase 16 (hoje, a Arena): nível 12, Porrete, três Ratos para
cada Cobra.

| Inimigos | Custo por quadro | Ao alcance (máx.) | Golpes sofridos por segundo |
|---|---|---|---|
| 3 | 0,3 ms | 1 | 0 |
| 10 | 0,3 ms | 7 | 1,3 |
| 25 | 1,0 ms | 17 | 10 |
| 50 | 1,9 ms | 18 | 12 |
| 100 | 3,0 ms | 17 | 11 |

- **Desempenho não é o limite**: 100 inimigos cabem com folga num quadro de
  16,7 ms (medido num PC potente; repetir numa máquina modesta).
- **O cerco é**: até 18 inimigos atacam ao mesmo tempo e bloqueiam a fuga. Acima
  de uns 8, esquivar deixa de existir.
- **A leitura também**: nomes, barras, números e avisos se cobrem.

Foi o que a Fase 17 resolveu: ondas de ataque, esquiva, corpos que não travam o
jogador e nomes só de quem importa.

## Combate em grupo (Fase 17)

### Parâmetros

| O quê | Valor | Onde |
|---|---|---|
| Esquiva | 88 px em 0,26 s, intocável por 0,22 s; 0,14 s de recuperação a 40% do passo; 1,4 s entre esquivas | `Jogador2D` |
| Contato com inimigo comum | anda a 50% contra ele | `Jogador2D` |
| Coordenação | a partir de 4 inimigos atentos | `Grupo` |
| Frente / onda / respiro | 5 inimigos / 3 golpes / 0,4 s | `Grupo` |
| Entre dois tiros do grupo | 0,6 s | `Grupo` |
| Projétil | 165 px/s, alcance de 330 px | `Projetil2D` |
| Empurrão de um golpe | proporcional ao intervalo da arma | `Jogo` |

Sapo cuspidor: vida 26, dano 6 a 9, um tiro a cada 2,6 s com aviso de 0,8 s, 16 de
XP e 7 de ouro. Rato, Cobra, Aranha, armas, poções e economia
não mudaram.

### Medições

Um piloto automático joga na Arena: reage 0,25 s depois de cada aviso, sem planejar
nem se cansar. Serve para comparar versões, não para prever uma pessoa. Seis
sementes por linha, nível 4 (Misto 8) e nível 12 (Misto 25), Esmagador com Porrete,
campo aberto. "Misto 8" são 4 Ratos, 2 Cobras e 2 Sapos.

Dano sofrido por segundo:

| Encontro | Tática | Cada um por si | Coordenados |
|---|---|---|---|
| Misto 8 | parado | 8,3 | 7,8 |
| Misto 8 | só anda | 1,4 | 2,4 |
| Misto 8 | só esquiva | 0,5 | 0,7 |
| Misto 25 | parado | 57,7 | 26,0 |
| Misto 25 | só anda | 2,3 | 4,5 |
| Misto 25 | só esquiva | 1,8 | 1,7 |

- A coordenação corta pela metade a surra de quem fica no meio de 25 e reduz os
  avisos de uns 4,2 para 2,7 por segundo: é o que os torna legíveis. Para o piloto
  que só anda, a onda é mais perigosa que ataques soltos, porque vem de vários
  lados.
- Parado, o Esmagador perde todas as lutas mistas; mexendo-se, vence todas até 25.
- A esquiva reduz o dano, mas a luta costuma demorar mais (18,8 s contra 14,4 s no
  Misto 8): não substitui andar.
- Três Ratos com o personagem inicial e três Cobras no nível 4: quem reage segue
  sem sofrer dano, como na Fase 16.
- Com 50 inimigos, um personagem de nível 4 perde sempre, de qualquer jeito.

### Alternativas

Oito sementes por variação, Misto 8 e Misto 14 (medidas antes dos últimos ajustes da
vez de atacar e da percepção do Sapo):

| Ideia | Resultado |
|---|---|
| Esquiva a cada 0,9 s | Descartada: quase nada acerta quem só esquiva, e as lutas ficam bem mais longas |
| Esquiva a cada 2,0 s | Sem ganho claro; 1,4 s responde melhor |
| Esquiva sem intocabilidade | O piloto quase não nota: o que salva é sair do lugar. Mantida, para atravessar um cerco ou um projétil sem injustiça |
| Tiro que antecipa o movimento | Descartada: fere mais quem anda no Misto 8 e deixa de ser óbvio para onde sair |
| Onda de 2 ou 5, frente de 3 ou 8, respiro de 0,2 ou 0,7 s | Diferenças dentro da variação entre sementes; ficaram os valores do meio |
| Onda preenchida por ordem de chegada | Descartada: em 12 s, um dos oito nunca atacava. Agora entra quem está pronto há mais tempo |
| Intocável por um tempo depois de apanhar | Não testada: ficar parado no meio do grupo passaria a valer a pena |

### Desempenho

Ryzen 7 5800X3D, RTX 4090, 32 GB, Windows 11, Godot 4.7.2. Só a simulação (sem
janela, um passo de física por quadro), com o jogador golpeando:

| Inimigos | Fase 16 | Fase 17 | Pior quadro |
|---|---|---|---|
| 25 | 0,9 ms | 0,7 ms | 3,3 ms |
| 50 | 1,7 ms | 1,2 ms | 6,5 ms |
| 100 | 2,8 ms | 2,3 ms | 6,5 ms |

Com janela, o desenho de 100 inimigos não passou de 0,9 ms por quadro. É um PC
potente: repetir numa máquina modesta. Capacidade não é qualidade: com 100, o anel de
espera vira uma multidão, e só a frente se lê bem.

Repetir:

    <godot> --headless --fixed-fps 60 --path AventuraRPG.Godot res://Experimentos/Arena.tscn -- --medir=desempenho
    <godot> --headless --fixed-fps 60 --path AventuraRPG.Godot res://Experimentos/Arena.tscn -- --medir=combate "--filtro=Misto 8+Campo+Esmagador, Porrete (4)"

`--sem-grupo` desliga a coordenação. As opções estão no topo de `Arena.cs`.

## A Estrada (Fase 18)

Nada do Prólogo mudou. O proprietário jogou e aprovou estes números em 22/12/2026.

| Inimigo | Vida | Dano | Intervalo | XP | Ouro |
|---|---|---|---|---|---|
| Lobo magro | 40 | 8 a 12 | 2,4 s | 15 | 7 |
| Loba Branca | 280 | 15 a 21 | 2,2 s | 110 | 70 |
| Oco | 85 | 16 a 22 | 3,0 s | 30 | 12 |
| Eco | 34 | 7 a 10 por onda | 3,2 s | 22 | 10 |
| Sineira | 520 | 22 a 30 | 2,8 s | 200 | 100 |

| Equipamento | Efeito | De onde vem |
|---|---|---|
| Gibão de couro | -2 por golpe | Tomé, 90 de ouro |
| Cota remendada | -5 por golpe, ritmo -12% | Tomé, 240 de ouro |
| Manto da Loba | -3 por golpe, crítico +8 | Loba Branca |
| Lança de pesca | 7 a 10, 0,8 s, 2 alvos, alcance 1,5x | Quest do brejo |
| Martelo das Horas | 15 a 21, 1,45 s, 4 alvos | Quest da quarta carta |

### Medições nos lugares de verdade

O mesmo piloto (reage em 0,25 s, não planeja, tem 3 poções), um encontro de cada vez,
4 sementes. "Vida" é o dano sofrido em barras cheias: acima de 1, só com poção. É a
tática mista; o nível 5 não tem armadura, e o 7 é o Equilibrado com Lança e Gibão.

| Encontro | Porrete (5) | Faca (5) | Lança e Gibão (7) |
|---|---|---|---|
| Carcaça: 2 Lobos | 0,00 | 0,03 | 0,00 |
| Campo: 5 Cobras, 3 Ratos | 0,00 | 0,00 | 0,04 |
| Praga: 12 Ratos | 0,00 | 0,01 | 0,00 |
| Açude: 2 Sapos, 3 Cobras | 0,15 | 0,11 | 0,03 |
| Caravana: 5 Lobos, 3 Ratos | 0,34 | 1,17 | 0,50 |
| Barreira: 5 Lobos, 2 Sapos | 1,26 | 1,16 | 0,20 |
| Capela: Loba, 5 Lobos (opcional) | 1,14 | 1,60 | 0,66 |

| Encontro | Porrete e Cota (7) | Faca e Gibão (7) | Lança e Gibão (7) |
|---|---|---|---|
| Brejo, entrada | 0,03 | 0,02 | 0,02 |
| Brejo, juncal | 0,29 | 0,37 | 0,47 |
| Brejo, carroça | 0,29 | 0,21 | 0,16 |
| Brejo, ilha: 3 Sapos, 6 Cobras | 0,40 | 0,50 | 0,23 |
| Campanário, rua: 2 Ocos | 0,00 | 0,00 | 0,00 |
| Campanário, casas | 0,35 | 0,40 | 0,11 |
| Campanário, festa: 5 Ocos, 2 Ecos | 0,73 | 0,33 | 0,26 |
| Campanário, celeiro: 3 Ocos, 4 Ecos | 1,30 | 1,63, vence 3 de 4 | 0,36 |
| Campanário, cancela | 0,24 | 0,23 | 0,18 |
| Campanário, torre: Sineira e 3 | 0,56 | 0,79 | 0,52 |

- Fora o celeiro com a Faca, todas foram vencidas em 4 de 4. Com quatro sementes, os
  valores altos variam uns 0,4 de uma medição a outra. A dificuldade sobe na
  Estrada, recua no Brejo e volta a subir em Campanário.
- A Faca, de um alvo só, sofre com matilhas e com o celeiro, e é a que mais depende de
  poção. O proprietário deve sentir se é estilo ou castigo.
- O alcance da Lança é a vantagem mais forte medida. Observar.
- O piloto não desiste nem foge: um jogador que recua para a estrada tem mais saída.

Desempenho com janela, sem sincronia vertical, na mesma máquina, com todos os
inimigos da área atentos ao mesmo tempo (pior que o jogo permite):

| Área | Inimigos | Média por quadro | Pior quadro | Abrir a área |
|---|---|---|---|---|
| Estrada Velha | 48 | 0,75 ms | 3,6 ms | 162 ms |
| Brejo do Vau | 29 | 0,64 ms | 2,0 ms | 92 ms |
| Campanário | 29 | 0,62 ms | 1,8 ms | 68 ms |

Repetir: `--medir=campanha "--filtro=Velha, capela" --sementes=4` e
`--medir=desempenho` (com janela e `--disable-vsync`), na Arena.

## Habilidades (Fase 19-C)

Nenhum número anterior mudou. O proprietário jogou e aprovou o balanceamento geral em 22/12/2026.

| Habilidade | Dano | Atordoa | Preparo + golpe + recuperação | Fôlego | Recarga | Lição |
|---|---|---|---|---|---|---|
| Corte giratório | 130%, todos em volta | — | 0,10 + 0,25 + 0,45 s | 1 | 4 s | 30 |
| Revide | 200% em quem golpeou | 1,0 s | guarda de 0,5 s | 1, devolvido ao aparar | 4 s | 60 |
| Pancada atordoante | 170%, um só | 1,8 s | 0,25 + 0 + 0,90 s | 1 | 5 s | 30 |
| Sequência de cortes | 4 x 65%, +60% em aberto | — | 0,05 + 0,50 + 0,35 s | 1 | 5 s | 30 |
| Passo cortante | 120%, no caminho | — | 0,05 + 0,18 + 0,30 s | 1, meio de volta por queda | 3 s | 60 |
| Estocada perfurante | 130%, +20% por alvo além do primeiro | — | 0,25 + 0 + 0,65 s | 1 | 4 s | 60 |
| Badalada | 100%, até 14 em volta | 0,8 s | 0,60 + 0 + 0,90 s | 2 | 7 s | 60 |
| Brado | não fere; -25% de dano sofrido por 4 s | 0,5 s | 0,15 s | 1 | 10 s | 30 |

O dano é uma porcentagem do golpe da arma. A primeira lição é de graça. A Agilidade encurta o
preparo e a recuperação, como faz com os golpes.

| Fôlego (3 cargas) | Por segundo |
|---|---|
| Em combate, ou perseguido | 0,07 |
| A mais, enquanto se acertam golpes comuns | 0,13, igual para todas as armas |
| Em paz | 0,6 |

Golpeando sem parar, duas cargas voltam em cerca de 10 s com qualquer arma.

**Atordoamento**: depois dele, o inimigo fica imune por um tempo, e os grandes se recuperam em um
terço. Nem com fôlego infinito se prende alguém: o Lobo passa 25% do tempo atordoado, e a Aranha, 2%.

### Medições

O mesmo piloto na Arena, campo aberto, 6 sementes: sem habilidades (Mista) e com as da arma na
mão (Hábil). Tempo até vencer e dano sofrido por segundo. Venceram todas, menos onde se diz.

| Encontro | Personagem | Sem | Com |
|---|---|---|---|
| Ratos 8 | Espada (4) | 11,1 s; 0,7 | 7,4 s; 0,7 |
| | Porrete (4) | 10,1 s; 0,3 | 11,2 s; 0,1 |
| | Faca (4) | 12,7 s; 0,3 | 11,7 s; 0,7 |
| 3 Cobras | Espada (4) | 10,7 s; 0 | 7,9 s; 0 |
| | Faca (4) | 7,5 s; 0 | 8,5 s; 0,3 |
| Misto 8 | Espada (4) | 16,0 s; 0,8 | 14,4 s; 0,6 |
| | Porrete (4) | 17,0 s; 1,9 | 13,9 s; 1,3 |
| | Faca (4) | 17,0 s; 1,1 | 16,5 s; 0,5 |
| | Porrete (12) | 12,6 s; 1,6 | 18,8 s; 1,2 |
| Misto 25 | Espada (4) | 48,1 s; 1,4 (4 de 6) | 36,4 s; 1,3 |
| | Porrete (4) | 41,1 s; 2,1 | 43,6 s; 1,1 |
| | Faca (4) | 56,9 s; 1,7 | 50,6 s; 1,4 |
| Aranha | Espada (4) | 21,4 s; 0 | 21,0 s; 0 |
| | Porrete (4) | 18,7 s; 0 | 16,2 s; 0 |
| | Faca (4) | 17,6 s; 0 | 14,7 s; 2,7 |
| Lobos 3 | Lança (7) | 5,5 s; 3,0 | 5,9 s; 1,8 |
| | Martelo (9) | 6,0 s; 0 | 2,2 s; 0 |
| Ocos e Ecos | Lança (7) | 14,5 s; 1,0 | 12,7 s; 2,2 |
| | Porrete (7) | 24,6 s; 2,3 | 15,4 s; 3,0 |
| | Faca (7) | 18,4 s; 2,3 | 25,4 s; 2,0 |
| | Martelo (9) | 13,1 s; 1,9 | 18,4 s; 1,6 |
| Loba Branca | Espada (7) | 23,6 s; 1,7 | 15,1 s; 0,5 |
| | Porrete (7) | 19,3 s; 1,3 | 14,3 s; 1,8 |
| | Faca (7) | 15,2 s; 2,2 | 15,1 s; 2,1 |
| | Lança (7) | 17,1 s; 1,8 | 12,9 s; 2,4 |
| Sineira | Espada (7) | 37,4 s; 0 | 37,3 s; 0 |
| | Porrete (7) | 28,7 s; 0 | 27,1 s; 0 |
| | Faca (7) | 24,9 s; 0 | 21,0 s; 1,2 |

Nos lugares de verdade, média dos encontros de cada área, 3 sementes ("vida" em barras cheias):

| Área | Personagem | Sem | Com |
|---|---|---|---|
| Estrada Velha (7 encontros) | Porrete (5) | 15,1 s; 0,38 | 14,4 s; 0,51 |
| | Faca (5) | 17,1 s; 0,59 | 16,5 s; 0,55 (20 de 21) |
| | Lança (7) | 10,4 s; 0,20 | 8,5 s; 0,09 |
| Brejo do Vau (4) | Porrete (7) | 16,7 s; 0,23 | 16,3 s; 0,28 |
| | Faca (7) | 14,2 s; 0,22 | 14,7 s; 0,33 |
| | Lança (7) | 9,0 s; 0,20 | 7,4 s; 0,07 |
| | Martelo (9) | 11,5 s; 0,14 | 5,9 s; 0,07 |
| Campanário (6) | Porrete (7) | 27,9 s; 0,56 | 23,2 s; 0,32 |
| | Faca (7) | 31,4 s; 0,58 (17 de 18) | 26,4 s; 0,44 |
| | Lança (7) | 17,2 s; 0,25 | 15,1 s; 0,26 |
| | Martelo (9) | 22,8 s; 0,40 | 14,9 s; 0,24 |

- **O ganho é real e desigual.** A Espada é a que mais ganha, sobretudo em grupo. Há perdas: a Faca
  com Ocos e Ecos e com Cobras, o Porrete de nível 12 e o Martelo em alguns grupos demoram mais.
- O piloto usa a habilidade assim que a condição serve, e não planeja: mede o uso razoável, não o
  bom. As perdas podem ser dele (parar para um preparo que o golpe comum dispensava) ou da
  habilidade. Só jogar diz.
- O Martelo de nível 9 vence três Lobos em 2,2 s: o caso mais forte medido. Contra a Sineira, o
  tempo dele não muda (19,8 e 19,7 s).
- Diversão, clareza e som não se medem assim.

### Alternativas

| Tentada | O que se viu |
|---|---|
| Recargas de 4 a 9 s, com o fôlego voltando a 0,1 + 0,15 por segundo | O fôlego não decidia nada: infinito, os resultados eram quase idênticos. As recargas encurtaram e o fôlego ficou mais lento, para a escolha ser qual usar |
| Fôlego igual na luta e em paz | Pelas contas, cada luta começaria sem ele, ou se esperaria parado. Em paz volta em 5 s |
| Badalada a 180% e a 120% do golpe | Três Lobos caem em 2,2 s com qualquer dos valores. Ficou em 100%: já soma atordoamento e área |
| Fôlego em paz mesmo com inimigos no encalço | Correr em círculos rendia mais que lutar (achado da revisão) |

Pensadas e não construídas: mana ou barra própria de cada arma (mais uma conta, sem decisão nova);
exigir atributo mínimo para aprender (um personagem já feito poderia não ter como usar nenhuma).

Repetir: `--medir=combate "--filtro=Loba Branca+Habil;Loba Branca+Mista" --sementes=6`, na Arena.

## O vale (Fase 20)

Números aprovados pelo proprietário em 23/12/2026. Os personagens são os que chegam naturalmente: nível 8 ao sair
de Campanário, com as armas antigas, e 10 na Ponte, com as peças achadas ou compradas no caminho e
joias. Cada encontro no seu lugar, com 3 poções, 4 sementes, tática mista. "Vida" é o dano sofrido
em barras cheias.

O piloto antigo recuava de uma estocada, em linha reta, e apanhava de todas; agora sai de lado,
como já fazia com as investidas. Um segundo, que reage em 0,6 s (`--reacao=36`), serve de jogador
distraído. Em cada casa, 0,25 s / 0,6 s:

| Encontro | Lança e Gibão (8) | Porrete e Cota (8) | Faca e Gibão (8) |
|---|---|---|---|
| Ladeira, curva: 4 Traças | 0,00 / 0,30 | 0,00 / 0,31 | 0,00 / 0,44 |
| Ladeira, terraço: 2 Vigias, 3 Traças | 0,21 / 0,26 | 0,10 / 0,23 | 0,13 / 0,43 |
| Ladeira, acampamento: 4 Lobos, 3 Traças | 0,61 / 0,64 | 0,31 / 0,58 | 0,55 / 0,99 |
| Ladeira, pedreira: 3 Vigias, 2 Ecos | 0,26 / 0,48 | 0,48 / 0,61 | 0,53 / 0,57 |
| Ladeira, ermida: 9 Traças | 0,13 / 1,01 | 0,00 / 0,74 | 0,42 / 1,37 |
| Ladeira, pedágio: 3 Vigias, Acendedor | 0,00 / 0,29 | 0,16 / 0,00 | 0,04 / 0,00 |
| Ribeira, cais: 2 Reflexos, 2 Sapos | 0,10 / 0,00 | 0,14 / 0,27 | 0,36 / 0,07 |
| Ribeira, oficinas: 4 Reflexos | 0,56 / 0,21 | 0,46 / 0,47 | 0,21 / 0,31 |
| Ribeira, moinho: 3 Sapos, 5 Traças | 0,08 / 0,35 | 0,10 / 0,44 | 0,25 / 0,47 |
| Ribeira, largo: 3 Vigias, 2 Reflexos, Acendedor | 0,34 / 0,03 | 0,99 / 0,63 | 1,17 / 0,41 |
| Ribeira, torre: 2 Reflexos, 4 Traças, Acendedor | 0,34 / 0,70 | 0,50 / 1,01 | 0,55 / 1,11 |

| Encontro | Espada da Patrulha (10) | Maça da Guarda (10) | Punhal de vidro (10) |
|---|---|---|---|
| Ponte, cabeceira: 4 Vigias | 0,00 / 0,00 | 0,29 / 0,00 | 0,00 / 0,00 |
| Ponte, fila: 5 Vigias, Acendedor | 0,03 / 0,10 | 0,03 / 0,11 | 0,00 / 0,22 |
| Ponte, vão: 8 Traças, 2 Reflexos | 0,07 / 0,72 | 0,00 / 0,09 | 0,03 / 0,93 |
| Ponte, guarita: 3 Vigias, 2 Acendedores, 2 Reflexos | 0,58 / 0,10 | 0,51 / 0,11 | 0,44 / 0,00 |
| Ponte, portão: Alferes, 2 Vigias, Acendedor | 0,04 / 0,58 | 0,00 / 0,75 | 0,26 / 0,59 |

- Todas vencidas em 4 de 4, menos a pedreira com o Porrete (2 de 4): o piloto não chega aos últimos
  60 px da borda, e um Eco foi parar lá. O jogador chega.
- Com poucas sementes, diferenças de 0,3 são ruído: é por isso que o distraído às vezes sai melhor.
- O Alferes leva de 21 a 50 s, conforme a arma e o piloto.
- Com as habilidades, a perda é igual ou menor na maioria dos encontros. Nenhuma é exigida.

O que as medições mudaram: os Vigias passaram de 110 para 90 de vida e o Alferes de 780 para 640; o
pedágio perdeu um Vigia; a torre, obrigatória, tinha 3 Reflexos e matava em 5 s quem levava a Faca
e reagia devagar. Vigia e Alferes ficaram fáceis demais com o piloto corrigido, e ganharam tempo em
vez de vida: aviso mais curto (0,75 e 0,9 s), mira travada mais tarde, e o Vigia ataca a cada 2,6 s.

**O que o piloto não diz**: os encontros só de Vigias continuam quase sem dano, porque sair de lado
sempre funciona para quem nunca se confunde. Só jogando se sabe se são fáceis demais.

Desempenho com janela, sem sincronia vertical, num PC potente, todos os inimigos da área atentos:

| Área | Inimigos | Média por quadro | Pior quadro | Abrir a área |
|---|---|---|---|---|
| Ladeira da Névoa | 34 | 0,77 ms | 2,0 ms | 113 ms |
| Ribeira dos Espelhos | 29 | 0,65 ms | 2,0 ms | 140 ms |
| Ponte dos Nove Arcos | 31 | 0,66 ms | 1,9 ms | 165 ms |

Com as duas habilidades pedidas sem parar (o que faltava medir na 19-C), a média não muda: entre 0,64
e 0,84 ms nas seis áreas. O pior quadro vai de 3,0 a 4,9 ms, e a 17,9 ms, uma vez, na Estrada Velha.
É um computador só, e potente: não diz como corre num modesto.

Repetir: `--medir=campanha "--filtro=Arcos+Mista+(10)" --sementes=4 [--reacao=36]`, na Arena.

## A recarga das poções (Fase 20-B)

**5 segundos entre uma poção e outra**, comum ou encorpada, por qualquer das duas teclas ou pela
mochila. As medições abaixo recomendavam 4 s, e foi com 4 que o proprietário validou o sistema. Aprovado
o funcionamento, ele escolheu 5, em 23/12/2026: prefere uma experiência mais desafiadora, que valorize
posicionamento, esquiva e decisões defensivas. Armas, inimigos e preços não mudaram com isso; o custo
previsto para as armas leves e para quem não esquiva está na coluna de 5 s. Antes não havia espera nenhuma: com a mochila aberta, e o jogo parado, bebiam-se
várias seguidas. A cura (40% e 70%), o fôlego da encorpada e os preços (15 e 40 de ouro) não mudaram.

Comparou-se nenhuma poção, o comportamento anterior (0 s) e esperas de 3, 4 e 5 s, com dois pilotos:

- **Teimosa**: só bate e bebe, nunca sai da frente. É quem compra a vitória. 10 poções, bebe abaixo de
  50% da vida.
- **Mista**, reagindo em 0,6 s: o jogador distraído, mas que tenta sair.

Vitórias da Teimosa (Prólogo: 12 sementes; os outros: 4), somando armas e encontros:

| Onde | Sem poção | 0 s | 3 s | **4 s** | 5 s |
|---|---|---|---|---|---|
| Prólogo, Ratos e Cobras | 100% | 100% | 100% | **100%** | 100% |
| Aranha, Espada | 0/12 | 12/12 | 12/12 | **4/12** | 1/12 |
| Aranha, Porrete | 0/12 | 12/12 | 12/12 | **11/12** | 2/12 |
| Aranha, Faca | 0/12 | 12/12 | 12/12 | **10/12** | 9/12 |
| Estrada Velha | 56% | 100% | — | **85%** | 79% |
| Campanário | 51% | 100% | 100% | **94%** | 82% |
| Ladeira da Névoa | 57% | 100% | 100% | **100%** | 97% |
| Ribeira dos Espelhos | 52% | 100% | 100% | **98%** | 80% |
| Ponte dos Nove Arcos | 55% | 100% | 100% | **100%** | 100% |
| Só o Alferes (12 sementes) | 0/36 | 36/36 | — | **36/36** | 36/36 |

A Mista distraída, com 10 poções, vence tudo de Campanário à Ponte com 0 e com 4 s, e gasta quase o mesmo.
Com só 3 poções, bebendo abaixo de um terço da vida:

| Onde | 0 s | **4 s** |
|---|---|---|
| Estrada Velha | 94% | **85%** |
| Campanário | 100% | **100%** |
| Ladeira da Névoa | 100% | **97%** |
| Ribeira e Ponte | 100% | **100%** |

A diferença da Estrada está nos grupos que cercam. Com 12 sementes, bebendo abaixo de um terço / de
metade da vida (nível 5, 3 poções):

| Encontro | 0 s | 3 s | **4 s** | 5 s |
|---|---|---|---|---|
| Caravana, Porrete | 12 / 12 | 10 / 12 | **7 / 10** | 7 / 7 |
| Caravana, Faca | 12 / 12 | 10 / 12 | **7 / 11** | 6 / 7 |
| Praga, Faca | 12 / 12 | 12 / 12 | **6 / 12** | 2 / 6 |
| Campo, barreira e Praga com Porrete | 12 / 12 | 12 / 12 | **12 / 12** | 12 / 12 |

É o efeito procurado: beber cedo e sair continua a vencer, e deixar para a última hora passa a custar.

**O iniciante.** No simulador, vencer a Aranha na primeira tentativa, no nível 3 ou 4, com 3 poções, sem
esquivar / evitando 30% dos golpes:

| Build | 0 s | 3 s | **4 s** | 5 s |
|---|---|---|---|---|
| Esmagador | 25 / 90% | 26 / 91% | **20 / 84%** | 1 / 75% |
| Lâmina veloz | 28 / 80% | 27 / 78% | **20 / 77%** | 4 / 72% |
| Resistente | 37 / 97% | 39 / 96% | **39 / 96%** | 30 / 92% |
| Equilibrado | 1 / 61% | 1 / 62% | **0 / 58%** | 0 / 52% |

Com 60% dos golpes evitados, 4 s dão de 89 a 100%.

**O que pesou a favor de 4 s** (a escolha final foi 5, ver acima). Com 3, quase nada muda: quem bebe em sequência ainda vence tudo. Com 5, a conta cai nas
armas leves, que lutam coladas: na Praga, a Faca cai para 2 e 6 em 12, e em Campanário as derrotas da
Teimosa triplicam. Com 4, parar de pensar deixa de bastar em alguns lugares, e quem aprendeu a sair da
frente mal nota.

**O que ela não resolve.** O Alferes ainda cede a quem só bate e bebe, com cerca de 3 poções, em qualquer
das esperas medidas: os golpes dele são espaçados, e a espera cabe entre eles. No fim do ato, com peças
novas, o mesmo vale para quase tudo. Se isso incomodar, o caminho é o ritmo dos golpes dele, ou
quantas poções se carrega, e não uma espera maior.

**Economia.** Gasta-se um pouco menos (a Teimosa, de 2,2 para 1,9 poções por encontro em Campanário; a
Mista, o mesmo), e portanto sobra um pouco mais de ouro. Não há motivo medido para mexer nos preços. A
encorpada ganha um lugar próprio: com espera, curar mais por gole vale mais do que antes.

Os pilotos não aprendem nem planejam, bebem na hora exata, e 4 sementes dão só a ordem de grandeza.

Repetir: `--medir=campanha "--filtro=Velha, caravana+(5)+Mista" --pocoes=3 --espera=0 --gole=50
--reacao=36 --sementes=12`, na Arena (`--espera=0` é o comportamento anterior; sem ela, o do jogo); o
simulador recebe a espera como argumento: `dotnet run --project ferramentas/balanceamento -- 4`.

## O que mudou em relação aos achados da 15-F

| Achado | Situação |
|---|---|
| Quase não se subia de nível | Nível 3 na Aranha, 4 depois dela |
| Uma única poção | A alquimista vende |
| Ouro sem uso | Poções, Faca, redistribuição; o feirante compra lembranças |
| Porrete tarde demais | Vem na primeira quest |
| Golpe sem intervalo | Intervalo da arma e da Agilidade |
| Aranha curta e aleatória | 300 de vida, dano de 16 a 24, golpe evitável |
| Segunda quest mais fácil | Três Cobras, mais fortes e de alcance maior |
| Sair e voltar cura a Aranha | Mantido de propósito: chefe se vence numa tentativa |

## Bônus de descanso (Fase 18-B)

Dormir enche uma reserva de um quinto da experiência que o nível pede: 10 no nível 1,
40 no 4, 70 no 7. Cada inimigo derrotado rende 25% a mais (para cima), tirados dela.

| | Nível 1, Rato (8) | Nível 5, Lobo (15) |
|---|---|---|
| Extra por inimigo | 2 | 4 |
| Reserva | 10 | 50 |
| Dura | 5 inimigos | 13 inimigos |

O teto é 20% de um nível por noite, e só para quem luta o bastante para gastá-lo. Quem
dorme sempre que pode sobe no máximo 25% mais rápido no combate; as quests não mudam.
As medições acima foram feitas sem o bônus. É um cálculo sobre as regras, não uma
medição de jogo. O proprietário jogou e aprovou o
bônus em 22/12/2026. Como dormir é de graça, perto de casa ele era quase permanente.

### A espera do sono (refinamentos da 22-B.1-B, aprovados pelo proprietário em 26/12/2026)

Cinco minutos de jogo entre um sono e outro, e só com a reserva gasta. O bônus em si não mudou.

- **Por que cinco.** Lutando sem parar, a reserva acaba em um ou dois minutos: na jornada simulada, 90 s de Estrada Velha dão de 20 a 26 derrotados, e ela
  dura de 5 a 13. Com menos de dois minutos a espera quase não se notaria. Uma saída a uma região, com caminho, leitura e loja, leva mais do que
  isso: quem volta de uma costuma achar o sono de volta. É um cálculo sobre medições do piloto; quanto dura uma saída de verdade, só quem joga diz.
- **O que muda.** Antes, indo e voltando da cama, até 25% a mais em toda luta. Agora, no máximo um quinto de nível a cada cinco minutos.
- **O que não muda.** Cura, repovoamento, morte, poções e refúgio. Curar-se de graça junto ao fogo ou entrando em casa continua sem espera nenhuma.
  Fica registrado como questão à parte: não se mexeu nisso.
- **Definitivo**: o proprietário jogou com os cinco minutos e os aprovou. O número é `Partida.EntreSonos`.

## A Soleira (Fase 21)

Jogada e aprovada pelo proprietário em 23/12/2026. Só a Rua das Candeias tem luta. Quem faz tudo no Ato I chega no nível 11, e sai da
rua no 14 se limpar todos os encontros. Mesma régua do vale: 4 sementes, 3 poções, tática mista, dano
sofrido em barras cheias, reagindo em 0,25 s / 0,6 s.

| Encontro | Espada da Patrulha (10) | Maça (10) | Punhal (10) | Cutelo (11) | Vara (11) |
|---|---|---|---|---|---|
| entrada: Apagador, 3 Traças | 0,00 / 0,06 | 0,00 / 0,06 | 0,00 / 0,08 | 0,00 / 0,06 | 0,00 / 0,04 |
| oficinas: 2 Apagadores, 2 Ocos | 0,00 / 0,00 | 0,00 / 0,03 | 0,00 / 0,00 | 0,00 / 0,04 | 0,00 / 0,00 |
| pátio: 3 Reflexos, 3 Traças | 0,42 / 0,68 | 0,70 / 0,70 | 0,24 / 0,26 | 0,39 / 0,61 | 0,05 / 0,01 |
| beco: 2 Apagadores, Reflexo | 0,05 / 0,05 | 0,00 / 0,00 | 0,00 / 0,00 | 0,00 / 0,00 | 0,00 / 0,00 |
| arcada: 3 Apagadores, 3 Ocos | 0,19 / 0,11 | 0,12 / 0,11 | 0,03 / 0,04 | 0,07 / 0,05 | 0,00 / 0,00 |
| largo: Mestre da Ronda, 2 Apagadores | 0,00 / 0,78 | 0,00 / 0,64 | 0,00 / 0,49 | 0,00 / 0,67 | 0,00 / 0,57 |

- Ninguém morreu. Na arcada, 4 de 40 lutas acabaram no tempo: o piloto não chega aos últimos metros da
  borda, onde um Apagador se encosta. O jogador chega.
- O Mestre leva de 22 a 62 s. A Teimosa, que não sai da frente, medida antes do ajuste abaixo, gastava de 2 a
  3 poções e perdia de 1,3 a 1,7 barras.
- **O que mudou com as medições**, só nos inimigos novos: o Apagador ataca a cada 2,6 s (era 3,2) e o Mestre a
  cada 2,4 (era 2,8), com um pouco mais de dano. A vida ficou.
- **O que o piloto não diz:** ele sai de toda campânula, porque nunca se distrai com outro inimigo. Contra um
  jogador, os Apagadores devem pesar mais do que a tabela mostra. É o que mais pede a mão do proprietário.

Desempenho com janela, sem sincronia vertical, no mesmo PC potente: Soleira 0,65 ms por quadro (abre em
140 ms), Rua das Candeias 0,72 ms com 26 inimigos atentos (113 ms); a Ribeira, na mesma hora, 0,68 ms.
O pior quadro foi de 5,5 a 15 ms nas duas, e de 10,7 a 16,2 na Ribeira.

Repetir: `--medir=campanha "--filtro=Candeias, largo+Mista" --sementes=4 [--reacao=36]` e
`--medir=desempenho --filtro=Soleira`, na Arena.

## Oficinas (Fase 21-B)

Jogada e aprovada pelo proprietário em 23/12/2026. Nenhum número anterior mudou com ela; a cura das poções caiu
depois (seção seguinte), e as medições daqui são de antes disso.

### Receitas

| Resultado | Ingredientes | Ouro | Materiais, se vendidos | Comprar seria |
|---|---|---|---|---|
| Garra da Mata | 2 presas de aranha, 8 presas de cobra, 2 peles de lobo | 160 | 96 | — (Espada da Patrulha 320, Cutelo 460) |
| Casacão de peles | 8 peles de lobo, 4 peles de cobra, 3 fivelas | 180 | 122 | — |
| Poção de cura x2 | 1 glândula, 2 caudas de rato | 8 | 12 | 30 |
| Poção encorpada | 1 glândula, 2 pós de asa | 6 | 24 | 40 |
| Anel de escamas | 3 peles de cobra, 6 pelos de rato | 90 | 36 | — |
| Colar de cacos | 6 cacos, 1 seda | 100 | 118 | — |

- **Poções**: contando o que o material renderia na loja, a comum sai a 10 (e não 15) e a encorpada a 30 (e não 40). É
  desconto para quem já caçou, e não motivo para caçar: a glândula é a mesma nas duas, e só o sapo a tem. A loja
  continua a resposta de quem está com pressa ou voltou de mãos vazias.
- **Sem ciclo de ouro**: nada do que se fabrica se vende, e nenhum resultado é ingrediente. Um teste confere.
- **Economia**: a venda em conjunto rende menos, porque poupa os materiais. Quem precisa de ouro os vende um a um pelo
  mesmo preço de antes. O simulador do Prólogo faz isso, e dá os mesmos resultados.

### Quantas idas

Material médio por ida, com tudo de volta depois do descanso. Nada pede muito mais do que três idas a um lugar bem escolhido:

| Material | Melhor lugar | Por ida |
|---|---|---|
| Presa de aranha / seda | Floresta | 1 / 0,6 (uma seda, menos de 2 idas; as duas do Arco de seda, 3,3 em média; ainda o material mais raro) |
| Presa / pele de cobra | Brejo do Vau | 15 / 7,5 |
| Pele de lobo, cauda e pelo de rato | Estrada Velha | 18, 18 e 9 |
| Glândula de sapo | Brejo do Vau | 10 |
| Pó de asa | Ladeira da Névoa | 19 |
| Fivela de guarda / caco de espelho | Ponte dos Nove Arcos / Ribeira | 14 / 12 |

Por estas contas, quem limpou a Estrada, o Brejo e o vale no caminho já juntou quase tudo, se não vendeu. Só a Garra
(2 presas) e o Colar (seda) mandam de volta à Floresta. Todo lugar da tabela já foi vencido por quem chega ao Pátio.

### No combate

6 sementes, campo aberto, 3 poções, tática mista. Tempo em segundos; ninguém morreu.

| Encontro | Punhal de vidro | Garra da Mata | Maça + Brigandina | Maça + Casacão |
|---|---|---|---|---|
| 5 Traças | 4,2 | 4,0 | 4,4 | 5,3 |
| 3 Vigias | 6,1 | 7,5 | 9,2 | 8,6 |
| 2 Reflexos | 3,4 | 3,1 | 4,4 | 4,2 |
| Vale misto (8) | 13,9 | **11,2** | 14,1 | 13,2 |
| Apagadores e Ocos (6) | 12,9 | 14,2 | 18,3 | 19,3 |
| Alferes, sozinho | **18,2** | 22,1 | 25,7 | 24,9 |

- **Garra** (4 a 6, 0,40 s, 2 alvos, crítico +8, alcance 1,15): no bando grande e misturado leva 20% menos tempo que o
  Punhal; contra poucos inimigos de muita vida, de 10% a 23% mais. É a resposta das armas ágeis ao grupo pelo próprio
  jeito (dois cortes rápidos), sem tocar no Punhal nem nas pesadas.
- **Casacão** (proteção 4, vida +20, ritmo -4%): com o piloto que não desvia, sofre de 7% a 50% mais dano por segundo que a Brigandina
  (proteção 7, ritmo -8%), conforme quanto do dano ela apara, e gasta as mesmas poções: a vida a mais paga a diferença.
  Pede nível 10 e Vigor 12; a Brigandina, 8 e 10.
- **O que o piloto não diz**: se segurar dois inimigos no alcance de uma faca é divertido ou só perigoso.

Repetir: `--medir=combate "--filtro=Vale misto+aberto+Garra+Mista" --sementes=6`, na Arena.

## A cura das poções (depois da Fase 21-B)

| Poção | Antes | Agora |
|---|---|---|
| De cura | 40% da vida máxima | **30%** |
| Encorpada | 70% e uma carga de fôlego | **45%** e uma carga de fôlego |

**Por quê.** O proprietário aprovou a 21-B e notou que, mesmo com os 5 s de espera, as duas ainda curavam demais; e a
fabricação dá mais poções. Quem desvia deve seguir como antes, e ignorar os golpes deve deixar de bastar. Espera,
fôlego, preços, receitas, armas e inimigos não mudaram. O proprietário aprovou os dois valores; as medições desta seção
são de quando a porcentagem era da vida máxima, conta que mudou logo depois (próxima seção).

Três pilotos na Arena: a **Teimosa** só bate e bebe (abaixo de metade da vida; 10 comuns ou, na Ponte e na Rua das
Candeias, 5 e 5). A **distraída** tenta sair, mas reage em 0,6 s, e a **atenta** em 0,25 s; as duas levam 3 comuns e bebem
abaixo de um terço. Vitórias, antes → agora, somando as builds (Aranha 12 sementes, os outros 6):

| Encontro | Teimosa | Distraída | Atenta |
|---|---|---|---|
| Aranha, nível 4 | 24 → **10** de 48 | 48 → 48 | 48 → 48 |
| Estrada Velha: caravana, praga e barreira | 63 → **57** de 72 | 61 → **55** | 72 → 72 |
| Campanário, a festa | 22 → 22 de 30 | 30 → 30 | 30 → 30 |
| Campanário, a torre (Sineira) | 20 → **12** de 30 | 30 → 30 | 30 → 30 |
| Ponte, o portão (Alferes) | 50 → **42** de 54 | 48 → 48 | 45 → 45 |
| Rua das Candeias, o largo (Mestre da Ronda) | 48 → 47 de 48 | 42 → 42 | 42 → 42 |

O que falta à distraída e à atenta nas duas últimas linhas é o tempo de 90 s da medição, e não morte: com o Porrete
inicial, desviando, o piloto não acaba a tempo.

Por build, a Teimosa:

| Build | Onde pesa |
|---|---|
| Força | Aranha 2 → 0 de 12; torre, Porrete 6 → 0 de 6 (com o Martelo, nível 9, 6 → 6); Alferes com o Porrete 3 → 1 |
| Agilidade | Aranha 9 → 1 de 12; praga 3 → 0 e caravana 3 → 1 de 6; com Punhal ou Garra, no fim do ato, quase nada |
| Vigor | Aranha 12 → 9 de 12; vence tudo em Campanário, com 0,5 a 1,5 poção a mais; Alferes só com o Porrete inicial 5 → 0 de 6 |

**O caso mais sensível** é a Faca nível 5 na Estrada, com 3 poções. Com 12 sementes, vitórias na caravana / na praga:

| Reação e hora de beber | 40/70 | 35/50 | **30/45** |
|---|---|---|---|
| 0,4 s, abaixo de metade | 12 / 12 | 12 / 12 | **12 / 12** |
| 0,6 s, abaixo de metade | 7 / 6 | 6 / 3 | **5 / 0** |
| 0,6 s, abaixo de um terço | 6 / 2 | 5 / 1 | **3 / 0** |

**O iniciante.** No simulador, vencer a Aranha na primeira tentativa, evitando 0 / 30 / 60 / 80% dos golpes:

| Build | 40% | **30%** | Nível 5, evitando 30%: 40% → 30% |
|---|---|---|---|
| Esmagador | 1 / 77 / 99 / 100 | **0 / 49 / 94 / 100** | 100 → 96 |
| Lâmina veloz | 4 / 73 / 98 / 100 | **0 / 47 / 94 / 100** | 100 → 100 |
| Resistente | 30 / 93 / 100 / 100 | **1 / 71 / 99 / 100** | 100 → 100 |
| Equilibrado | 0 / 52 / 96 / 100 | **0 / 26 / 88 / 99** | 97 → 86 |

Quem evita três golpes em dez passa a perder a primeira luta com frequência. Um ou dois níveis a mais resolvem: o farm
continua a ser um caminho. Com 35%, essa coluna do meio iria a 62, 60, 86 e 40%. Ficou a proposta do proprietário,
porque quem reage não perde nada, e é quem só bebe que se quer desencorajar.

**A escolha automática** compara a cura de cada poção, com o bônus das joias, com o que falta. Bebe a comum enquanto
faltar até 30% (eram 40%), e a encorpada daí em diante: quem leva as duas gasta encorpadas um pouco mais cedo.

**O que não resolvia** (a seção seguinte muda isto). Com peças do vale, só bater e beber ainda vence o Alferes e o Mestre da Ronda; custa, em
média, de 0,1 a 1 poção a mais. Os golpes deles são espaçados. Se incomodar, o caminho é o ritmo desses golpes, e não menos cura.

A encorpada cura 1,5 vez a comum (era 1,75) por 2,7 vezes o preço: na loja, vale pelo fôlego e por curar mais em cada
espera. Se ninguém a comprar, é o preço dela o primeiro número a rever.

Repetir: `--medir=campanha "--filtro=Campanário, torre+Teimosa" --cura=40,70 --gole=50 --pocoes=10 --sementes=6`, na Arena (sem
`--cura`, a do jogo); o simulador recebe a espera e a cura: `dotnet run --project ferramentas/balanceamento -- 5 40`.

## A cura e o Vigor: a vida natural (aprovada)

| | Conta |
|---|---|
| Antes | vida máxima x 30% ou 45% x (1 + cura das joias) |
| Agora | **vida natural** x 30% ou 45% x (1 + cura das joias), para cima |

O proprietário jogou e aprovou esta conta em 23/12/2026, incluídos os chefes sem esquiva e a build de Vigor. Vale na v0.8.0-alpha.

Vida natural: 50, +5 por nível após o primeiro. A máxima soma a ela +5 por ponto de Vigor e o que as peças dão. O proprietário notou, com um
personagem avançado de Vigor, que o atributo contava duas vezes: mais vida, e mais vida por gole. Os 30% e 45% ficam.

| Nível | Pontos em Vigor | Vida máxima | Comum: antes → agora | Encorpada: antes → agora |
|---|---|---|---|---|
| 1 | 0 | 50 | 15 → 15 | 23 → 23 |
| 4 | 0 | 65 | 20 → 20 | 30 → 30 |
| 4 | 9 (todos) | 110 | 33 → **20** | 50 → **30** |
| 7 | 6 | 110 | 33 → **24** | 50 → **36** |
| 7 | 18 (todos) | 170 | 51 → **24** | 77 → **36** |
| 12 | 0 | 105 | 32 → 32 | 48 → 48 |
| 12 | 33 (todos) | 270 | 81 → **32** | 122 → **48** |
| 12 | 33, com a Aliança (vida +10, cura +30%) | 280 | 110 → **41** | 164 → **62** |

Os pilotos são os da seção anterior, com os mesmos golpes, sementes e poções. Vitórias, antes → agora:

| Encontro | Teimosa | Distraída | Atenta |
|---|---|---|---|
| Aranha, nível 4 | 10 → **1** de 48 | 48 → 48 | 48 → 48 |
| Estrada Velha: caravana e barreira | 39 → 37 de 48 | 37 → 36 | 47 → 47 |
| Campanário, a festa | 22 → **14** de 30 | 30 → 30 | 30 → 30 |
| Campanário, a torre (Sineira) | 12 → **6** de 30 | 30 → 29 | 30 → 30 |
| Ponte, o portão (Alferes) | 48 → **36** de 60 | 54 → 54 | 51 → 51 |
| Rua das Candeias, o largo (Mestre da Ronda) | 53 → **23** de 54 | 48 → 48 | 48 → 48 |

De novo, o que falta à distraída e à atenta na torre, na Ponte e no largo é o tempo de 90 s, e não morte.

- **Todas as builds sentem**, e não só a de Vigor: quase todas põem um ponto dele por nível. É o que muda o fim do ato, onde
  só bater e beber vencia sempre o Mestre da Ronda.
- **Vigor continua a valer.** É a build que mais aguenta antes do primeiro gole. No nível 12, com Maça e Brigandina,
  vence o Alferes e o Mestre mesmo sem desviar (6 de 6 nos dois), com cerca de 5 poções em vez de 3. O que perde é a
  torre só bebendo, no nível 7 (6 → 0 de 6); tentando sair, não morre nenhuma vez (a distraída estoura o tempo uma vez em 6).
- **O iniciante**, no simulador, vencendo a Aranha na primeira tentativa (30 / 60% dos golpes evitados): Esmagador 47 / 95 →
  41 / 91%; Lâmina 45 / 93 → 41 / 92%; **Resistente 72 / 99 → 39 / 93%**; Equilibrado 24 / 89 → 21 / 83%. Quem pôs tudo em Vigor
  perde a folga que tinha e fica igual aos outros. No nível 5, evitando 30%, vence 91%.
- **A escolha automática** compara vida com vida: a comum enquanto ela cobrir o que falta, senão a encorpada. Com muito
  Vigor, a comum cobre uma parte menor da barra, e a encorpada sai mais cedo; quem quiser decidir fixa cada uma numa tecla.
- **As joias de cura** (Aliança +30%, Vidro da janela +20%) passam a ser o único jeito de ser mais curado, além do nível.

O prejuízo ao Vigor não é excessivo nestas medições, e não se propôs compensação. Se jogando ele parecer pouco, o caminho
que já existe é uma peça com cura que peça Vigor para vestir, e não outra conta.

Repetir: os comandos da seção anterior; a coluna "antes" é o commit `5fdecc1`.

## Escudos (Fase 22-A.1, aprovada)

O proprietário jogou e aprovou os quatro escudos em 23/12/2026, incluídos o equilíbrio entre eles e a competitividade de quem joga
sem escudo. Vale na v0.9.0-alpha. Nenhum número de monstro, arma, armadura ou poção mudou. O piloto da Arena
serve para comparar: tem reflexos perfeitos ou sempre atrasados, não planeja, e não diz se bloquear é bom de jogar. A última
palavra é de quem joga.

| Escudo | Físico | Mágico | Arco | Dano por fôlego | Passo | Volta do golpe | Mais |
|---|---|---|---|---|---|---|---|
| de tábuas | 60% | 15% | 120° | 12 | 55% | 0,35 s | — |
| Broquel | 50% | 10% | 100° | 13 | 80% | 0,20 s | 170 de ouro |
| Pavês da Guarda | 78% | 25% | 150° | 20 | 40% | 0,50 s | ritmo -10%; nível 8, Vigor 12 |
| de cacos | 52% | 40% | 120° | 15 | 55% | 0,35 s | nível 10; 190 de ouro, 8 cacos, 3 peles de lobo, 4 fivelas |

A porcentagem é do que passa pela armadura; 15% do dano sorteado sempre passa pelo escudo. Guarda rompida: 2 s. São três cargas de fôlego, que em
combate voltam a 0,07 por segundo mais 0,13 por segundo de golpes, e nada com o escudo erguido.

### Seis jeitos de lutar

Campo aberto, 3 poções, 6 sementes, piloto que reage em 0,25 s. **Dano sofrido na luta inteira** (e vitórias, se não
foram todas). *Sem defesa* só golpeia, com escudo no braço ou sem ele: dá o mesmo. *Muralha* nunca o baixa, e golpeia por toques. *Escuda* ergue-o a cada aviso, sem
sair do lugar. *Alterna* ergue-o para o que vem de frente e sai do resto.

| Encontro (Espada, escudo de tábuas) | Sem defesa | Muralha | Escuda | Alterna | Anda e esquiva | Só esquiva |
|---|---|---|---|---|---|---|
| 3 Cobras (nível 4) | 54 | 58 | 22 | 20 | 0 | 0 |
| 8 Ratos (4) | 71 | 57 | 66 | 27 | 8 | 10 |
| Misto 8 (4) | 84 | 86 | 60 | 42 | 13 | 13 |
| 6 Sapos (4) | 24 | 100 (0/6) | 39 | 39 | 29 | 15 |
| Aranha (4) | 106 (0/6) | 113 (0/6) | 117 (0/6) | 49 | 0 | 0 |
| 3 Lobos (7) | 41 | 37 | 26 | 20 | 18 | 27 |
| 2 Ocos (7) | 65 | 35 | 31 | 31 | 0 | 0 |
| Ocos e Ecos (7) | 112 | 124 | 127 | 81 | 59 | 11 |
| Loba Branca (7) | 166 (0/6) | 142 | 137 | 91 | 40 | 110 |
| Sineira (7) | 177 (0/6) | 172 (3/6) | 164 (5/6) | 89 | 0 | 0 |

- **Só bloquear não basta**: contra grupos, a Muralha sofre quase o mesmo que quem não se defende; contra os Sapos, que a mantêm longe, perde. O
  escudo vale quando se escolhe o golpe.
- **Alternar corta o dano para perto de metade** de quem só fica atrás dele, e vence tudo.
- **Mover-se continua a sofrer menos** para quem reage na hora. O bloqueio ganha em tempo: 6,5 s contra 10,7 s nas Cobras, porque não larga o alvo.
- **Com reação de 0,6 s**, bloquear chega a valer mais que sair: na Loba Branca, 120 de dano e 6/6 contra 158 e 4/6 (Mista). Nos Ratos, cujo aviso é mais
  curto que isso, nenhuma defesa ativa chega a tempo.
- **Guardas rompidas** por luta (Muralha, Escuda, Alterna): Misto 8, 1,3, 0,8 e 0; Aranha, 2,7, 2,8 e 1,5; Sineira, 7,3, 7,2 e 4,3. Contra um chefe pesado, o escudo é
  um recurso que se gasta, e não uma posição em que se fica.
- **Fôlego**: de 1 a 3 cargas num grupo, de 5 a 8 num chefe, onde golpear é o que o devolve.
- **Pelas costas**: 2 a 3 golpes por luta passam por fora da Muralha nos grupos, e quase nenhum de quem alterna.

### Os quatro, no vale e na Cidade

Espada da Patrulha e Brigandina (10) ou, nos três últimos, Cutelo e Sobretudo (11); 4 sementes, reação de 0,25 s, dano na luta, Escuda / Alterna.

| Encontro | Sem defesa | Tábuas | Broquel | Pavês | Cacos |
|---|---|---|---|---|---|
| 3 Vigias | 92 | 70 / 30 | 72 / 46 | 49 / 46 | 63 / 58 |
| Vigias e Acendedor | 126 | 78 / 42 | 77 / 70 | 62 / 51 | 69 / 69 |
| 2 Reflexos | 33 | 33 / 0 | 33 / 0 | 34 / 13 | 33 / 0 |
| Vale misto | 177 | 158 / 75 | 170 / 101 | 132 / 75 | 157 / 80 |
| Alferes | 171 | 154 / 76 | 144 / 85 | 94 / 40 | 131 / 82 |
| 2 Apagadores | 5 | 5 / 0 | 5 / 0 | 8 / 0 | 5 / 0 |
| Apagadores e Ocos | 119 | 111 / 44 | 115 / 52 | 112 / 36 | 115 / 50 |
| Mestre da Ronda | 166 | 117 / 56 | 110 / 78 | 67 / 34 | 97 / 76 |

- **O Pavês é o mais forte de frente**, e paga em tempo: o Vale misto leva 16,5 s, contra 14,6 s com o de tábuas.
- **O Reflexo ignora todos**, como deve ser.
- **O de cacos segura o dobro do dano mágico**, mas há pouco dele no jogo de hoje (8 pontos contra 3, com o Acendedor). O seu lugar é ficar
  entre os outros dois até a 22-B. É o número mais fraco desta fase.
- **O Broquel perde na régua do piloto**, que não aproveita o passo nem a volta rápida: cabe ao jogador dizer se compensa.
- **Builds**, contra o Alferes, sem defesa e alternando com o Pavês: Maça, 136 e 37; Punhal, 106 e 26; Espada, 171 e 40. No nível 4, o Misto 8 matava sempre a Lâmina que não se
  defendia, e ela o vence com 48 de dano alternando. Vigor rende mais tempo atrás do escudo; Força e Agilidade acabam antes a luta.

### Alternativas

Com o escudo de tábuas, 4 sementes, antes do último ajuste de para onde ele se vira (que mudou pouco as outras tabelas).

| Ideia | Resultado |
|---|---|
| Arco de 90°, 180° ou 360° | Quase nada muda contra um só; contra grupos, 360° tira a única razão para se virar. Ficou 120°, de 100° a 150° conforme o escudo |
| 8 de dano por fôlego | Guarda rompida cedo demais: o Misto 8 rompe a Muralha 3,3 vezes |
| 20 no primeiro escudo | A Aranha passa a cair a quem só bloqueia (4/4). Ficou para o Pavês |
| 80% no primeiro escudo | Com 16 por fôlego, alternar na Aranha custa 23 de vida em vez de 49: fácil demais para a primeira grande luta |
| Fôlego que volta com o escudo erguido | Pouca diferença na luta, mas ficar parado atrás dele sairia de graça |
| Uma barra só do escudo | Não se experimentou: outra barra na tela, e bloquear deixaria de competir com as habilidades |

Repetir: `--medir=combate "--filtro=Aranha | Campo+Espada (4)+Alterna" --sementes=6 --escudo=53 [--reacao=36] [--variante=60,15,120,12]`, na Arena.

## Arcos (Fase 22-A.2, aprovada)

O proprietário jogou e aprovou os quatro arcos em 24/12/2026, com as diferenças de mobilidade e ritmo entre eles, e a seda a 60%. Vale na v0.10.0-alpha.
Nenhum número de arma, escudo, monstro ou poção que já existia mudou. A régua é o piloto da Arena, que não se cansa nem erra a tecla: compara, e não diz
se atirar é bom de jogar.

| Arco | Dano | Intervalo | Puxada | Passo | Alcance | Flecha | Mais |
|---|---|---|---|---|---|---|---|
| curto | 4 a 7 | 0,85 s | 0,45 s | 60% | 4,4 | 8,5 | 90 de ouro |
| de caça | 7 a 11 | 1,05 s | 0,6 s | 50% | 5,4 | 9,5 | 260 de ouro |
| da Sentinela | 14 a 20 | 1,6 s | 1,0 s | 30% | 6,2 | 12 | achado; nível 8, Agilidade 12 |
| de seda | 8 a 11 | 0,9 s | 0,5 s | 75% | 4,6 | 9,5 | crítico +8, Firme; nível 10, Agilidade 15; 180 de ouro, 2 sedas, 6 presas, 3 peles |

Alcance 1 = 50 px; a flecha anda esse tanto por segundo. Depois do tiro, o passo é 50%. Leque: 130% por flecha, 3 flechas e mais uma a cada 5 de Agilidade,
uma por inimigo, preparo 0,3 s, recarga 5 s. Perfurante: 190%, até 4 inimigos, preparo 0,6 s, recarga 5 s.

### Ao lado das outras builds

Mesma distribuição de pontos da Faca ou do Punhal, só com outra arma; todos com habilidades, 3 poções, 4 sementes, reação de 0,25 s. Todos venceram todas.
**Tempo (s) / dano sofrido na luta.** *Arqueiro* só usa o arco e recua atirando; *Híbrido* abre com ele e, a menos de 100 px, passa à Faca ou ao Punhal.
O arco é o curto no nível 4, o de caça no 7 e o da Sentinela no 10. A pesada é o Porrete e, no 10, a Maça.

| Encontro (nível) | Arqueiro | Híbrido | Faca ou Punhal | Pesada |
|---|---|---|---|---|
| Aranha (4) | 25,7 / 21 | 17,8 / 48 | 15,4 / 42 | 16,1 / 0 |
| Misto 8 (4) | 17,6 / 23 | 18,1 / 11 | 16,8 / 7 | 13,9 / 19 |
| 3 Lobos (7) | 7,9 / 20 | 4,3 / 8 | 7,5 / 20 | 7,0 / 0 |
| Loba Branca (7) | 13,5 / 0 | 12,5 / 33 | 15,2 / 30 | 14,4 / 26 |
| Sineira (7) | 28,9 / 116 | 28,9 / 116 | 21,2 / 23 | 27,1 / 0 |
| Ocos e Ecos, com pedras (7) | 13,9 / 10 | 13,9 / 8 | 13,7 / 10 | 25,8 / 80 |
| Vale misto (10) | 12,7 / 39 | 14,5 / 17 | 13,6 / 23 | 15,2 / 50 |
| Alferes (10) | 15,4 / 55 | 15,4 / 55 | 12,2 / 0 | 22,5 / 0 |
| Alferes e guarda (10) | 23,7 / 59 | 22,3 / 58 | 21,5 / 17 | 32,9 / 0 |
| Mestre da Ronda (10) | 17,1 / 21 | 14,3 / 0 | 13,1 / 0 | 22,0 / 0 |

- **Contra um chefe o arco rende menos que a lâmina e apanha mais**: puxar prende os pés na hora em que se devia sair. Perde para o Punhal no Alferes e no Mestre da Ronda; contra a
  Maça ganha tempo e paga em vida.
- **Brilha contra quem atira e quem cura** (Ocos e Ecos, Vale misto) e contra quem vem de longe em linha reta.
- **O de seda**, no lugar do da Sentinela: Alferes 17,6 / 65, Vale misto 16,0 / 18, Mestre 24,2 / 27. Mais fraco num alvo só, mais seguro em grupo: é o do híbrido (Vale misto 11,2 / 2).
- **O curto envelhece**: na Sineira leva 44,4 s, contra 28,9 s do de caça. Quem não investiu em Agilidade (1, 1, 1) leva de 20% a 30% mais tempo com o de caça (Loba Branca 17,6 s, Sineira 35,2).
- **Reação de 0,6 s**: Loba Branca, arco 14,3 / 94 e Faca 15,3 / 109; Alferes, 17,4 / 82 e 10,7 / 80. A distância não dispensa de reagir.
- **Arco, espada e Broquel** (Hibrida com `--escudo=54`): 3 Lobos 4,7 / 2, Misto 8 13,6 / 52, Loba Branca 17,5 / 75. Vence tudo, sem ser o melhor em nada.
- **Sem as habilidades**: Misto 8 28,2 s, em vez de 17,6; Vale misto 19,0 em vez de 12,7; Alferes 18,8 em vez de 15,4. O golpe comum basta para vencer.
- **Acerto**: de 58% a 86% em grupos (o Leque solta mais flechas do que há alvos) e 100% em chefes. Perto de metade do tempo é puxando e 40% recuperando.
- **Campanha** (os encontros de verdade da Estrada, da Ladeira e da Rua, 2 sementes): vence todos. A única luta sem fim foi o piloto preso atrás de um
  tronco com a Loba Branca do outro lado, sem linha de tiro para nenhum dos dois; o piloto passou a sair dali.

### Alternativas

| Tentativa | Resultado |
|---|---|
| Arco curto com passo 70%, de seda com 80%, e 70% depois do tiro | Recuar atirando custava pouco: baixados para 60%, 75% e 50%. O tempo mal muda, e a fuga fica mais cara |
| Puxada de 0,4 s no de caça | Atira cedo e erra: Loba Branca 25,8 s em vez de 15,1, com 58% de acerto |
| Puxada de 0,8 s no de caça | 20,3 s na Loba Branca; é o lugar do da Sentinela |
| Flecha a 6 ou a 14, em vez de 9,5 | Quase igual (3 Lobos 8,4 e 6,9 s): a 9,5 vê-se voar e ainda acerta |
| Alcance 8, em vez de 5,4 | Não ajuda: a essa distância o alvo já saiu do lugar, e fica fora da tela |
| Passo livre ao puxar | O piloto não tira proveito; um jogador tiraria. Ficou preso |
| Mira com o cursor à frente do alvo (`--mouse`) | Igual ao teclado para o piloto, dentro da variação |
| Puxar enquanto se segura e soltar ao largar a tecla | Descartada sem medir: segurar é "repetir" em todas as outras armas. Quem quer esperar segura o bloqueio |

Todas com o Arco de caça, 4 sementes, sem a perfurante no atalho.

### Desempenho

Muito além do que um arco solta (o de seda, menos de 2 por segundo). Sem janela, em ms por quadro:

| Inimigos | Flechas por quadro | ms | Flechas vivas na área | 3 s depois |
|---|---|---|---|---|
| 8 | 0 | 0,81 | 0 | 0 |
| 8 | 1 | 1,30 | 72 | 0 |
| 8 | 5 | 3,90 | 344 | 0 |
| 25 | 5 | 4,46 | 344 | 0 |
| 25 | 20 | 13,38 | 1375 | 0 |

Cabe em 16,6 ms até com 1375 flechas; o pior quadro isolado chegou a 102 ms nesse caso. Medido num PC potente.

### A seda da Aranha: de 35% para 60%

O proprietário venceu umas cinco Aranhas sem ver uma seda, e não chegou a fabricar o Arco de seda. Não era defeito: com 35%, cinco
seguidas sem nada acontecem em 11,6% das vezes. O teste `SaqueDaAranha` confere, com porrete, faca e arco, que ela volta a cada visita, que a
seda continua a cair depois da primeira vitória e a quem já tem uma, que tudo o que se anuncia chega à mochila e que o save a guarda.
Com 35%, saíram 403 em 1200 vitórias; com 60%, 694.

O que mudou desde que os 35% foram escolhidos: a seda entrou em duas receitas, uma delas a pedir duas, e só cai de uma Aranha por ida.

| | 35% | 60% |
|---|---|---|
| Idas para uma seda, em média | 2,9 | 1,7 |
| Idas para as duas do arco, em média | 5,7 | 3,3 |
| Cinco idas sem nenhuma | 11,6% | 1,0% |
| Cinco idas sem chegar às duas | 42,8% | 8,7% |

Continua ao acaso e a pedir viagem. Presa, preço, receitas e os outros saques não mudaram.

## Magia (Fase 22-B.1, aprovada pelo proprietário em 26/12/2026)

Nenhum número de arma, escudo, monstro ou poção de cura mudou. O piloto da Arena compara; não diz se conjurar é bom de jogar.

| Cajado | Dano | Intervalo | Preparo | Passo | Alcance | Dardo | Mais |
|---|---|---|---|---|---|---|---|
| de aprendiz | 4 a 8 | 1,05 s | 0,35 s | 75% | 4 | 5,5 | de graça, na Cabana |
| ferrado | 9 a 14 | 1,35 s | 0,6 s | 50% | 4,6 | 6,5 | quase não se desvia; 260 de ouro |
| Cana do vidreiro | 6 a 10 | 1,05 s | 0,35 s | 75% | 4,2 | 6 | feitiços +45%; nível 8, Inteligência 12 |
| de espelhos | 9 a 13 | 1,05 s | 0,4 s | 65% | 5 | 6,5 | 2 alvos; nível 10, Inteligência 15; 180 de ouro, 8 cacos, 3 peles, 1 seda |

Todos: +5% de dano por ponto de Inteligência. Agilidade dá a eles o que dá a qualquer arma, ritmo e crítico.

| Feitiço | Mana | Preparo | Recarga | O que faz |
|---|---|---|---|---|
| Orbe | 10 | 0,5 s | 4 s | 260% num inimigo |
| Pulso | 14 | 0,35 s | 7 s | 130% em todos a 85 px, afasta e atordoa 0,4 s |
| Barreira | 12 | nenhum | 14 s | absorve 12, +1,5 por ponto de Inteligência, por 6 s |

### Os modelos de mana

Quatro, no mesmo combate, com 4 sementes. **A**: 4% da natural por segundo, sempre. **B**: nada em combate. **C**: nada, salvo acertando dardos (3%).
**P**: C, com 3 poções de mana. Tempo (s) e feitiços por luta:

| Encontro | A | B | C | P |
|---|---|---|---|---|
| Misto 14, mago nível 1 | 37,1 / 6,3 (3 vitórias de 4) | 50,2 / 2,0 | 43,6 / 5,0 | 35,4 / 8,3 |
| Misto 14, mago nível 4 | 33,9 / 7,5 | 43,1 / 4,0 | 35,8 / 5,5 | 30,2 / 8,5 |
| Aranha e 6, mago nível 1 | 48,2 / 8,0 | 56,8 / 2,0 | 50,8 / 5,0 | 45,9 / 8,8 |
| Aranha e 6, mago nível 4 | 36,5 / 7,8 | 38,0 / 4,0 | 35,0 / 6,0 | 31,6 / 9,5 |

No Prólogo inteiro (`--medir=jornada`), 90 s de Estrada dão 10 a 16 feitiços em A, 4 ou 5 em B e 10 ou 11 em C.

**Ficou C.** B seca justamente quem está a aprender: dois feitiços e um cajado. A paga também a quem foge e espera, e o melhor jeito de ter mana passa a ser não
lutar. C rende quase o mesmo que A a quem continua a bater, e nada a quem se afasta. A poção é o que dá um feitiço a mais na hora certa.

A primeira versão dava 3 de mana por ponto e 2 por nível: no nível 10 ela nunca acabava, e os três modelos davam o mesmo resultado. Com 2 e 1, uma
barra cheia (perto de 80 no nível 10) paga uma luta difícil, que gasta de 45 a 80.

### Ao lado das outras builds

Tempo (s), 4 sementes, reação de 0,25 s, 3 poções de cura; todas venceram todas. A armadura é a do nível.

| Encontro (nível) | De perto | Arqueiro | Mago | Híbrido (cajado e arma) |
|---|---|---|---|---|
| Misto 5 (4) | 9,6 | 11,1 | 9,9 | 9,6 a 10,6 |
| Aranha (4) | 15 a 26 | 25,7 | 24,5 | 19,8 a 21,6 |
| Loba Branca (7) | 13,2 a 14,4 | 13,5 | 9,6 | — |
| Ocos e Ecos (7) | 12,9 a 29 | 15,3 | 12,9 | — |
| Vale misto (10) | 11,5 a 13,6 | 12,7 | 17,7 a 20,5 | 16,1 a 21,6 |
| Alferes (10) | 12,2 a 22,5 | 15,4 | 19,1 a 20,8 | 20,9 a 25,9 |
| Mestre da Ronda (10) | 13,1 a 23,6 | 14,3 a 17,1 | 21,4 a 23,0 | 25,7 a 36,0 |

- **Vigor puro** continua o mais lento e o mais seguro: 29 s na Loba, 51 no Vale misto. Um mago de Vigor (dois terços nele) faz a Loba em 11,9.
- **O Alferes no portão**, com os guardas e sem espaço, é o pior caso. No nível 10: Maça, Punhal e arqueiros, 4 de 4; Cana e Maça, 2; Cana e Punhal, 3; magos, 2 e 3.
  O piloto não ergue a Barreira nem bebe mana, que são as respostas do mago a isso.
- **Com um escudo**, a híbrida segura o Vale misto e perde para o Alferes com guardas (1 e 0 de 4). O piloto troca o cajado pela guarda e fica parado; não se conclui
  mais do que isso.
- Nos encontros da Estrada, do Campanário, da Ladeira e da Ponte, fora o portão, os magos venceram todos (2 sementes), no tempo dos arqueiros.
- Com reação de 0,6 s no lugar de 0,25, os magos ainda vencem os cinco encontros medidos, gastando até três poções.

### Níveis altos

Simulador, 2 pontos de 3 no atributo da arma. Dano por segundo num alvo parado; nos cajados, sem feitiço e com o Orbe sempre que volta:

| Build | 10 | 15 | 20 | 30 |
|---|---|---|---|---|
| Força, Maça | 41 | 53 | 64 | 86 |
| Agilidade, Punhal de vidro | 54 | 78 | 104 | 181 |
| Agilidade, Arco da Sentinela | 36 | 51 | 70 | 121 |
| Inteligência, Cajado de espelhos | 27 / 38 | 33 / 46 | 40 / 55 | 52 / 73 |
| Inteligência, Cana | 20 / 34 | 24 / 40 | 29 / 49 | 39 / 64 |
| Força e Inteligência, Maça na mão | 32 | 37 | 43 | 54 |
| Agilidade e Inteligência, Cana na mão | 20 / 31 | 26 / 40 | 32 / 48 | 48 / 69 |

A Inteligência cresce em linha reta, como a Força: não dispara. Quem dispara é a Agilidade, como já se sabia (abaixo). Uma barra cheia paga 47 s de Orbes no
nível 10 e 155 no 30: em níveis altos a mana deixa de apertar em lutas curtas.

### A poção

15 de ouro, o preço da de cura. Olavo faz 2 com 8 de ouro, 1 pó de asa e 2 presas de cobra. Como nenhuma poção se revende, fabricá-las só serve a quem as bebe (há um
teste). Ela não cresce com a Inteligência: 15 de mana no nível 1, 20 no 10, um Orbe e meio a dois.

### A jornada

Seis estilos, de uma aventura nova à Estrada Velha, com 4 sementes cada: 24 de 24 chegaram. O mago tem o cajado e o Orbe antes de qualquer luta, vence os três ratos em
6 a 9 s e chega à Aranha no nível 3. Quem luta de longe cai em média uma vez para ela antes de vencer; quem luta de perto, quase nunca. Nos 90 s de Estrada,
o mago derruba de 18 a 23; o arqueiro, de 9 a 23; a espada, de 7 a 39; as híbridas, de 15 a 35.

### Desempenho

Dardos, com 8 inimigos: 0,8 ms por quadro sem nenhum, 1,3 com um novo por quadro (42 no ar), 3,9 com cinco (204 no ar). Com 25 inimigos e vinte por quadro (818 no
ar), 15 ms. Uma flecha custa um pouco menos. Três segundos depois de parar não resta nenhum.

## Vestimentas e conjuntos universais (Fase 22-B.1-B, aprovada pelo proprietário em 26/12/2026)

Nenhum número de arma, escudo, monstro, feitiço ou poção mudou. Tudo abaixo é simulação ou piloto; se vestir isto é bom, só quem joga diz.

| Vestimenta | Proteção | Mana | Feitiços | Mana do dardo | Som e luz | Pede | Custa |
|---|---|---|---|---|---|---|---|
| Veste de aprendiz | 1 | +6 | | | | nada | 30 de ouro, na Cabana |
| Manto do peregrino | 3 | +8 | | | 2 | nada | 180 de ouro, no Pouso |
| Veste do vidreiro | 1 | +10 | +20% | | | nível 8, Inteligência 12 | achada, na Ribeira |
| Manto das candeias | 4 | | | +35% | 5 | nível 10, Inteligência 10 | 200 de ouro, 6 pavios, 8 pós de asa, 2 sedas |

### Cinco lutas do nível 10

Vale misto, Reflexos 4, Alferes e guarda, Apagadores e Ocos, Mestre da Ronda; 4 sementes, campo aberto, 2 poções de mana. Média das cinco; todas venceram todas.

| Veste | Mago, Cana: tempo / sofre por s / causa por s | Mago, espelhos |
|---|---|---|
| nenhuma | 19,3 s / 5,4 / 31,6 | 17,7 s / 5,4 / 33,8 |
| Brigandina | 19,8 / 4,9 / 30,2 | 16,9 / 5,2 / 36,2 |
| de aprendiz | 19,3 / 5,3 / 31,6 | 17,6 / 5,3 / 33,9 |
| do peregrino | 19,3 / 4,5 / 31,6 | 17,6 / 4,8 / 34,2 |
| do vidreiro | 17,8 / 4,4 / 34,5 | 15,0 / 5,0 / 40,6 |
| das candeias | 19,6 / 4,0 / 31,3 | 17,3 / 4,1 / 34,9 |

- **Cada uma no seu lugar.** A do vidreiro causa 10 a 20% a mais. Contra o Mestre, que só bate, a Brigandina deixa passar 1,0 por segundo, e qualquer arcana, 2,3 ou mais.
  A das candeias é a melhor quando há Reflexos e Acendedores.
- **Nas híbridas quase não mudam o tempo**: o piloto passa a maior parte da luta com a arma de perto e lança 1 a 3 feitiços. O que elas ganham é a proteção.
- **No portão da Ponte**, a luta mais apertada, nenhuma muda o quadro (4 sementes): com a Cana, 1 de 4 seja qual for a roupa; com os espelhos, 4 com a Brigandina e 3 com as arcanas.
- **No Campanário**, no nível 7, Gibão, aprendiz e peregrino dão o mesmo: 12 de 12, perto de 16,5 s por luta.

### A mana numa luta comprida

O simulador, com a Cana e o Orbe sempre que volta, diz por quantos segundos uma barra o paga:

| | 10 | 15 | 20 | 30 |
|---|---|---|---|---|
| Brigandina | 46 s | 67 | 90 | 150 |
| de aprendiz | 51 | 72 | 96 | 160 |
| do vidreiro | 53 | 74 | 99 | 163 |
| das candeias | 59 | 89 | 129 | 268 |

Com o Pulso junto acaba muito antes. Na Arena, com inimigos de quatro vezes a vida (`--vida=4`), o Manto das candeias lança uns 6% mais feitiços do que o do peregrino.
Nas lutas de hoje, quase nada: acabam antes da mana. **Por que 35%, e não 50**: com 50, a partir do nível 20 o dardo pagaria o Orbe quase sozinho.

### Dois conjuntos à distância

A tática Reveza traz a Cana à mão só para o Orbe e volta ao outro conjunto. As mesmas cinco lutas, sem poção de mana:

| Quem | Tempo | Sofre por s | Causa por s |
|---|---|---|---|
| Maça e Brigandina (Força) | 18,8 s | 2,1 | 32,2 |
| Punhal e Casaco (Agilidade) | 14,2 | 0,5 | 40,3 |
| Vigor, Maça e Escudo de cacos, nível 12 | 25,1 | 3,4 | 25,6 |
| Arco da Sentinela (arqueiro) | 15,3 | 5,2 | 39,6 |
| Cajado de espelhos (mago) | 17,0 | 5,2 | 36,1 |
| Cana e Maça (Força e Inteligência) | 27,7 | 1,0 | 22,6 |
| Cana e Punhal (Agilidade e Inteligência) | 21,6 | 0,4 | 29,1 |
| Arco e Cana, a revezar | 17,3 | 2,8 | 33,9 |
| o mesmo, só com o arco | 24,6 (18 de 20) | 5,6 | 23,9 |
| Espelhos e Cana, a revezar | 18,4 | 1,7 | 31,8 |

- **Revezar dois cajados não é truque**: causa menos do que ficar com um. As recargas são do feitiço, e a troca custa o tempo dela.
- **Arco e cajado** é a mistura que os conjuntos universais abriram. Rende perto dos especialistas sem os passar, e só com os dois: com os mesmos pontos e só o arco, perde.

### A jornada, outra vez

Os seis estilos, uma semente cada, foram de uma aventura nova à Estrada Velha; o mago comprou a Veste de aprendiz. As lutas do vale e da Cidade foram vencidas por mago, arco com cajado
e as duas híbridas, menos o portão pelo mago (uma semente).

## A observar

- **Manto das candeias**: a mana que devolve pouco se nota hoje. Se ninguém o vestir por ela, é o retorno o primeiro número a rever, e nunca acima de 50%.
- **Veste do vidreiro com os espelhos**: a maior soma de dano mágico. Se virar a única roupa de mago, são os 20% o primeiro número a rever.

- **Cajado ferrado**: a Loba Branca cai em 9,6 s, a melhor marca do nível 7. São orbes num alvo só, e em grupo ele não se destaca. Se destacar, o primeiro número a rever é o Orbe.
- **Mago nas lutas do nível 10**: um pouco atrás das outras builds, sobretudo com a Cana. Se quem joga também o sentir, é o dano dela o primeiro a rever.

- **Escudos**: se só bloquear bastar contra algum chefe, o primeiro número a rever é o sustento; se ninguém o usar, o passo e a volta do golpe.

- **Garra da Mata**: se virar a única arma ágil que se usa, é o alcance (1,15) o primeiro número a rever.

- **Faca de Caça** (retorno do proprietário na validação da 19-C): um pouco fraca, pela proximidade
  que exige e pela efetividade das suas habilidades. É aceitável numa arma inicial, e ela fica
  como está: o espaço acima dela é de outras facas e adagas, que podem se distinguir em alcance,
  velocidade, crítico e sinergias. As armas iniciais não precisam ser igualmente fortes em toda
  situação; o que se preserva é a liberdade de builds e a vantagem situacional.
- **Martelo e armas ágeis** (retorno do proprietário na validação da Fase 20): as habilidades do Martelo
  são bastante fortes, e isso combina com arma pesada, que deve transmitir potência. No futuro, as armas de
  Agilidade devem chegar a uma eficiência semelhante pelas próprias especializações (dano, mobilidade,
  controle de grupos), sem que as armas fiquem mecanicamente iguais. **Nenhum número muda agora**, nem os
  do Martelo nem os da Faca de Caça: a revisão ampla vem quando houver mais equipamentos e estilos. As
  ideias a considerar estão em GAME_DESIGN, seção 7.
- Vigor é a escolha mais segura no Prólogo e não cresce em dano: rever quando
  houver inimigos que punam lutas longas.
- A Agilidade soma ritmo, crítico e dano: a Lâmina veloz cresce mais rápido num
  alvo só. É o contrapeso aos três alvos do Porrete, mas pode disparar em níveis
  altos.
- Poções não têm limite de quantidade. A espera entre goles é da Fase 20-B, e a cura foi reduzida depois da 21-B,
  duas vezes: a porcentagem, e a vida de que ela é tirada.
- O proprietário jogou e aprovou estes números e a esquiva por movimento em
  22/12/2026.
