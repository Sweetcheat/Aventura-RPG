# Análise de balanceamento (Fase 15-F)

Análise da progressão normal: personagem novo, as duas quests e a Floresta. Nada
foi alterado no Motor; as propostas ficam para decisão do proprietário.

## Método

Simulação de 4.000 jornadas por linha com o Motor real (`Partida`), em
`ferramentas/balanceamento` (`dotnet run -c Release --project
ferramentas/balanceamento`, alguns segundos), sem inflar
vida, equipamento ou poções: 15 de vida, Espada Enferrujada, 0 poções. O jogador
volta à Casa para se curar quando está fraco e enfrenta a Aranha com o Porrete e
a poção da quest. Cadência de combate igual à do jogo: cada inimigo ataca 1 s
depois de o jogador entrar no alcance e depois a cada 1 s; o jogador dá um golpe
por tecla.

Limites do modelo: não simula deslocamento nem fuga; no Jardim, os três Ratos
atacam ao mesmo tempo (o pior caso); o Rato da Praça é evitado. São estimativas
para comparar situações, não a experiência medida de jogadores reais.

## Resultados

"Hesitação" é o tempo entre entrar no alcance e dar o primeiro golpe.

| Hesitação | Golpes/s | Mortes no Jardim | Mortes na Lavoura | Vence a Aranha na 1ª tentativa |
|---|---|---|---|---|
| 0,15 s | 1,0 | 0,96 | 0,01 | 75% |
| 0,15 s | 2,5 | 0,01 | 0,00 | 100% |
| 0,15 s | 4,0 | 0,00 | 0,00 | 100% |
| 0,5 s | 1,0 | 1,01 | 0,01 | 75% |
| 0,5 s | 1,5 | 0,37 | 0,00 | 79% |
| 0,5 s | 2,5 | 0,05 | 0,00 | 96% |
| 1,1 s | 1,0 | 2,77 | 0,12 | 45% |
| 1,1 s | 2,5 | 0,28 | 0,00 | 75% |

Ao chegar à Aranha, em média: 66 de XP (de 58 a 103), nível 1 em quase todas as
jornadas, cerca de 115 de ouro e 1 poção. São umas 6 visitas a áreas de combate.

## Achados

1. **Progressão de nível: quase não existe.** Um nível pede 100 de XP; o caminho
   completo rende perto de 66, e 86 com a Aranha. O jogador termina o conteúdo
   no nível 1. Subir antes exigiria mais 12 Ratos ou Cobras (3 de XP cada).
2. **Cura: uma poção no jogo inteiro.** Só a primeira quest dá poção; nenhum
   monstro a derruba e não há loja. Ela cura 5. A Casa cura tudo, de graça, e
   vira a única cura prática, ao custo de caminhada.
3. **O ouro não tem uso.** Acumula sem nada para comprar, então perder 25% ao
   morrer não pesa.
4. **Dano das armas.** A Espada (0 a 5, mínimo 1) derruba um Rato ou uma Cobra
   em 1,6 golpe e a Aranha em 3,9. O Porrete (3 a 10) derruba os pequenos em 1
   golpe e a Aranha em 2. Ele só chega depois das duas quests, quando resta
   apenas a Aranha.
5. **O golpe do jogador não tem intervalo.** Vale um por tecla: apertar mais
   rápido vence tudo. É o fator que mais pesa nos números acima.
6. **A Aranha é frágil e letal ao mesmo tempo.** Tem 10 de vida, e quem ataca
   primeiro costuma vencê-la antes do primeiro bote. Mas o bote causa de 0 a 20:
   com a vida cheia no nível 1 (15), cada um tem 26% de chance de matar (17% no
   nível 2, 9% no 3, zero a partir do 4). A luta se decide por sorte e pressa,
   não por tática, e a poção quase não muda o resultado.
7. **O Jardim é mais perigoso que a Lavoura.** Três Ratos juntos podem tirar 15
   por segundo; a Cobra tem os mesmos números de um Rato e está sozinha. A
   segunda quest é mais fácil que a primeira.
8. **Respawn.** Os monstros voltam a cada troca de área, sem limite. Isso evita
   que o jogador fique preso, mas sair e voltar também restaura a vida do
   inimigo ferido, o que impede recuar da Aranha para se curar.

A Aranha é vencível em jogo normal. O problema não é ela ser difícil demais: é a
luta ser curta e aleatória.

## Propostas para a Fase 16

Em ordem de prioridade; todas mudam o Motor ou o ritmo do combate e pedem
aprovação. Os valores são pontos de partida, ainda não simulados.

1. **Intervalo entre golpes** (cerca de 0,4 s, na apresentação): sem ele,
   nenhum outro ajuste de vida ou dano se sustenta.
2. **Aranha:** vida de 10 para 30 a 40 e dano de "0 a 20" para "3 a 8". A luta
   passa a durar vários botes, e o aviso (ela se ergue) vira algo a que reagir.
3. **XP:** as quests passam de 20 para 40, ou o primeiro nível custa 50, para o
   jogador chegar à Floresta no nível 2.
4. **Cura:** a alquimista vende poções (por exemplo, 15 de ouro). Resolve a
   falta de cura e o ouro sem uso de uma vez.
5. **Cobra:** 5 ou 6 de vida e dano até 6, para a segunda quest ser um degrau.
6. **Porrete** ao concluir a primeira quest que o jogador terminar, para ser
   usado antes do fim.

Depois de cada mudança, repetir a simulação e jogar o percurso inteiro.
Compatibilidade: o save guarda só IDs e a vida atual dos monstros. Uma Aranha
salva com a vida antiga continua válida.
