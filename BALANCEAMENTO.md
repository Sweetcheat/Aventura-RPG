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
| Atributos iniciais | 5 em cada |
| Vida máxima | 50, +5 por nível, +5 por ponto de Vigor |
| Força | dano: +3% (Espada), +7% (Porrete) por ponto |
| Agilidade | +2% de ritmo, +1% de crítico; dano: +2% (Espada), +3% (Faca) |
| Crítico | 5% + Agilidade + bônus da arma; dano x2 |
| Poção | 40% da vida máxima, 15 de ouro |
| Redistribuir pontos | 10 de ouro por nível |
| Subir de nível | enche a vida |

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

Vitória contra a Aranha na primeira tentativa, chegando no nível 3:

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
bônus em 22/12/2026. Como dormir é de graça, perto de casa ele é quase permanente.

## A observar

- Vigor é a escolha mais segura no Prólogo e não cresce em dano: rever quando
  houver inimigos que punam lutas longas.
- A Agilidade soma ritmo, crítico e dano: a Lâmina veloz cresce mais rápido num
  alvo só. É o contrapeso aos três alvos do Porrete, mas pode disparar em níveis
  altos.
- Poções não têm limite de quantidade nem espera entre goles.
- O proprietário jogou e aprovou estes números e a esquiva por movimento em
  22/12/2026.
