Aventura-RPG
============

Um jogo simples de RPG, com propósito estudantil e sem fins lucrativos, por
Lucas Barbosa. Começou em Windows Forms e hoje usa Godot 4.7 (C#) e .NET 8.

Versão atual: **v0.11.0-alpha**. Traz a magia, desde o Prólogo: um quarto atributo, a Inteligência; mana e poções de mana; quatro cajados, três
feitiços arcanos e quatro vestimentas; e nenhuma classe, com misturas à vontade. Os três conjuntos de armas aceitam qualquer arma, uma tecla rápida
esvaziada fica vazia, as janelas de lojas e oficinas não mudam de tamanho, e o sono tem uma espera de cinco minutos de jogo. Os saves anteriores
abrem todos; um save gravado nesta versão não abre nas anteriores.

Da v0.10.1-alpha vêm os efeitos visuais do corte, do crítico, do martelo (no golpe e em área), do bloqueio e da cura, e
menos pausas no meio das lutas; da v0.10.0-alpha, os arcos: quatro, com flechas de verdade, que se miram, se puxam e podem errar, um terceiro
conjunto de armas e duas habilidades de arqueiro. O inventário passou a ter tamanho fixo. Das versões anteriores vêm os escudos e o bloqueio
ativo, que só protege do lado para onde se vira e gasta fôlego; a Soleira, o primeiro distrito da Cidade, que abre o Ato II, e as suas
oficinas, que fabricam armas, armaduras, joias e poções com o que os monstros deixam; as poções que curam pelo
nível, e não pelo Vigor; o vale além de Campanário, que conclui o
Ato I, com requisitos de equipamento, joias, mapa, recarga entre poções e duas teclas de consumível à
escolha; as oito habilidades ativas, ligadas às armas e aos atributos,
que se aprendem com mestres e gastam fôlego; a criação do
personagem, com dois protagonistas e nome à escolha; o inventário com conjuntos de armas,
comparação e armaduras que aparecem no corpo e no retrato; seis aventuras salvas e
independentes, refúgios (onde se acorda ao cair em combate) e camas com bônus de descanso. A campanha vai do povoado à Estrada Velha, ao Pouso da Légua, ao Brejo
do Vau e a Campanário, com combate em grupo e esquiva ativa, e dali ao vale e à Cidade. É uma versão alfa, sem
executável publicado; as limitações estão em [PROJECT_CONTEXT.md](PROJECT_CONTEXT.md).

## Estrutura

- `Motor/` — regras do jogo, independentes de interface.
- `Motor.Tests/` — testes das regras.
- `AventuraRPG.Godot/` — apresentação: mundo 2D, input e interface.

## Como rodar

Requisitos: .NET SDK 8 ou mais novo e Godot 4.7 na versão .NET (Mono).
Abra `AventuraRPG.Godot/project.godot` no Godot e execute (F5 no editor), ou, no
PowerShell, a partir da raiz do repositório e com `GODOT_PATH` apontando para o
executável do Godot:

    dotnet build AventuraRPG.Godot/AventuraRPG.Godot.csproj
    & $env:GODOT_PATH --path AventuraRPG.Godot

Num clone novo, abra o projeto no editor uma vez (ou rode `verificar.ps1`) para o
Godot importar os recursos.

A arte, a fonte, os sons e a música são originais e já vêm no repositório. A exceção são as folhas de efeitos visuais, derivadas do
[PixelFX](https://github.com/patch-gg/pixelfx) (MIT), que também já vêm prontas: para jogar não é preciso instalar nada dele.
Veja [ASSETS.md](ASSETS.md) para as fontes editáveis e as licenças.

## Controles

Estes são os padrões. As teclas do jogo mudam em Opções > Controles, e cada ação
aceita uma alternativa, inclusive botões do mouse. Setas, Enter e Esc sempre
funcionam nos menus.

| Tecla | Ação |
|---|---|
| WASD / setas | Mover |
| E | Usar a saída / examinar / conversar / descansar / dormir / negociar / fabricar |
| Mouse esquerdo / J | Atacar (segure para manter o ritmo) |
| Espaço / mouse direito | Esquivar, na direção do movimento; parado, para trás |
| Ctrl / botão do meio | Bloquear, com um escudo na outra mão; com um arco ou cajado, segurar o tiro pronto (segure) |
| 1 / 2, ou K / L | Usar as habilidades da arma na mão |
| R, T / F | Usar o consumível de cada vaga / trocar de conjunto de armas |
| Z / X / V | Passar direto ao conjunto 1, 2 ou 3 |
| C | Personagem: distribuir pontos de atributo, mudar o nome |
| I / Q | Inventário / diário de quests |
| N | Mapa dos lugares conhecidos |
| H | Habilidades: o que cada uma faz e em que tecla fica |
| Esc | Fechar a janela aberta; sem nenhuma, menu de pausa |
| F5 / F9 | Salvar / carregar |
| M | Ligar / desligar a música |

No inventário, o mouse por cima (ou as setas) mostra a peça e o que ela muda em você; um
clique a fixa, para alcançar os botões. Enter, clique duplo ou botão direito a usa, e as peças
também se arrastam. Se a ficha for comprida, a roda do mouse ou Page Up e Page Down a rolam. Com uma arma escolhida, 1, 2 ou 3 a põe nesse conjunto: qualquer arma cabe em qualquer um; com uma poção, na tecla R ou T. As duas vagas ficam embaixo da
mochila: arraste até elas, ou escolha-as para trocar, esvaziar ou deixar automática (bebe a poção
mais fraca que baste). Entre uma poção de cura e outra passam 5 segundos; quanto cada uma
devolve está na mochila e na ficha do personagem. Opções > Tela tem o
retrato clássico, que não muda com a armadura.

Um escudo vai na outra mão, com uma arma de uma mão só; o primeiro está no armeiro do Posto de Guarda. Só protege erguido,
e só pela frente: as teclas de mover o viram, e parado ele se ergue para a ameaça mais próxima. Cada golpe seguro gasta
fôlego; sem fôlego, a guarda se rompe por dois segundos. Um toque no ataque golpeia e abre a guarda por um instante. O que
traz um escudo riscado não se bloqueia: saia de lá.

Os três conjuntos levam o que se quiser, arcos e cajados incluídos. A sentinela da Praça empresta o primeiro arco. Segurar o ataque puxa a corda e solta a flecha,
uma atrás da outra. Com o mouse, ela vai para onde está o cursor; só com o teclado, para um inimigo à vista, de preferência o da direção
em que se anda, e a linha mostra onde ela vai bater. A flecha voa de verdade: o alvo pode sair da frente, outro pode entrar, e paredes a
detêm. Puxando, anda-se devagar; esquivar, trocar de arma ou levar um golpe desfaz a puxada. As flechas não acabam.

A magia começa na Cabana dos Alquimistas: um cajado na parede, e o primeiro feitiço de graça com a alquimista. O ataque do cajado é um dardo que não
gasta nada e procura quem está à frente. Os feitiços (1 e 2, com o cajado na mão) gastam mana, a barra violeta, que na luta só volta acertando
dardos ou bebendo, e em paz se refaz em segundos. A Inteligência aumenta a mana e a força dos cajados.

Habilidades se aprendem com o capitão, no Posto, e com Tomé, no Pouso da Légua; a primeira lição é de
graça. Elas gastam fôlego (as três cargas acima da cinta), que volta com o tempo e, na luta, mais
depressa acertando golpes comuns.

Na Cidade, os três artesãos do Pátio dos Ofícios fabricam. Depois da primeira conversa, E junto à forja, ao caldeirão
ou à bancada abre as receitas: setas escolhem a receita e, nas poções, a quantidade; Enter fabrica. No diário (Q), a seta
para o lado mostra as receitas conhecidas, o que falta e de quem se tira. "Vender lembranças de caça" poupa tudo o que
serve às oficinas; um material se vende na linha dele, na quantidade escolhida.

Nova aventura começa pela criação do personagem: o protagonista (só a aparência muda) e
o nome. Nada é gravado até o primeiro salvamento.

O jogo guarda até seis aventuras, em Aventuras salvas, no menu principal. F5 e F9
valem só para a que está em jogo. Um save de versão anterior entra sozinho num dos
espaços na primeira abertura, e o arquivo original não é alterado.

Numa cama (em casa, no Pouso da Légua, no Farol da Baixada ou na Estalagem), E permite dormir, salvar e escolher onde
acordar se cair em combate. O sono volta depois de gasto o bônus e de cinco minutos de jogo; a pausa não conta.

## Arena experimental

Para montar encontros à parte da aventura:

    & $env:GODOT_PATH --path AventuraRPG.Godot res://Experimentos/Arena.tscn

Tab abre o painel (encontro, mapa, personagem, coordenação, ritmo); F1 repete. Para
ir direto a um lugar da aventura, com um personagem pronto (13 é Campanário, 14 a 18 são o vale, 19 a 23 a Cidade):

    & $env:GODOT_PATH --path AventuraRPG.Godot res://Experimentos/Arena.tscn -- --ir=13,9

Os personagens de 27 a 32 levam arcos (curto, de caça, da sentinela e de seda); `--ir=14,31` abre a Ladeira com o da sentinela.

Com `--ela` a mais no fim, é a protagonista. Na arena todas as habilidades já estão aprendidas; o
painel, ou `--sem-habilidades`, as desliga para comparar. A
arena não toca no save e não vai na exportação.

## Laboratório de efeitos visuais

Experimental (Fase 22-B.0): os efeitos do jogo, os de antes deles e os ainda em estudo, feitos no
[PixelFX](https://github.com/patch-gg/pixelfx), parados ou no meio de uma luta. A magia que se vê ali não fere: o jogo ainda não tem magia.

    & $env:GODOT_PATH --path AventuraRPG.Godot res://Experimentos/LaboratorioVFX.tscn

F2 e F3 passam os efeitos, F4 toca, F7 alterna entre os novos e os de antes, F8 troca o fundo, F10 vai ao combate; o resto está no
painel. Não toca no save nem nas preferências, e não vai na exportação. Como os efeitos são feitos: [ASSETS.md](ASSETS.md).

## Verificação

    .\verificar.ps1 -Godot caminho\do\Godot_mono.exe

Compila tudo, roda os testes do Motor e os AutoTests do Godot. O caminho também
pode vir da variável de ambiente `GODOT_PATH`.

## Exportação para Windows

    .\exportar.ps1

Exige os modelos de exportação do Godot (no editor: Editor > Gerenciar Modelos de
Exportação). O jogo sai em `exportado/`, que o Git ignora.

A visão do jogo, a narrativa e o roadmap estão em [GAME_DESIGN.md](GAME_DESIGN.md).
As ideias originais, de 2014/2015, estão em [LEGADO.md](LEGADO.md).

Para o estado do projeto e as regras de desenvolvimento, veja
[PROJECT_CONTEXT.md](PROJECT_CONTEXT.md).
