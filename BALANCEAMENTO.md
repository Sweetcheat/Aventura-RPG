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

## Grupos grandes

Cena experimental `AventuraRPG.Godot/Experimentos/Horda.tscn`: nível 12, Porrete,
três Ratos para cada Cobra.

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

Antes de usar grupos com mais de 8: limitar quantos avisam ao mesmo tempo, dar ao
jogador uma saída (esquiva ativa ou empurrão) e esconder nomes em grupo.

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

## A observar

- Vigor é a escolha mais segura no Prólogo e não cresce em dano: rever quando
  houver inimigos que punam lutas longas.
- A Agilidade soma ritmo, crítico e dano: a Lâmina veloz cresce mais rápido num
  alvo só. É o contrapeso aos três alvos do Porrete, mas pode disparar em níveis
  altos.
- Poções não têm limite de quantidade nem espera entre goles.
- O proprietário jogou e aprovou estes números e a esquiva por movimento em
  22/12/2026.
