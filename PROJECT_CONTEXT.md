# Aventura RPG — Contexto do projeto

Referência para sessões de desenvolvimento. Atualizado em 22/12/2026. O código e
o Git são a fonte de verdade: se algo aqui divergir, corrija este arquivo.

- Regras de trabalho e de Git: [AGENTS.md](AGENTS.md)
- Arte, licenças e instalação dos packs: [ASSETS.md](ASSETS.md)

## Arquitetura

    Godot → Partida → Motor

| Camada | Responsável por |
|---|---|
| `Motor/` (.NET 8) | Combate, HP, XP, ouro, inventário, armas, quests, loot, morte, save/load. Não depende do Godot |
| `Motor/Partida.cs` | Fachada: toda ação de gameplay passa por ela e devolve as mensagens a exibir |
| `AventuraRPG.Godot/` | Cenários, física, colisões, input, câmera, HUD, sprites, animações |

O Godot lê o estado do Motor para exibir, mas nunca calcula nem altera regras.

- `Jogo.cs`: raiz. Cria a Partida, troca de área, trata input e contém o AutoTeste.
- `World/AreaLocal.cs`: base das áreas. Cada Local tem uma classe `Area*` que
  monta o cenário por código.
- `World/Inimigo2D.cs`: corpo de um `Monstro` específico. Persegue e sinaliza o
  ataque; o dano é do Motor.
- `World/SaidaLocal.cs`: saída de área (tecla E).

Mapa:

    Jardim ⇄ Cabana ⇄ Praça ⇄ Casa
                        ├─ Posto ⇄ Ponte ⇄ Floresta
                        └─ Fazenda ⇄ Área dos Camponeses

## Funcionalidades (Fases 1–14)

9 locais, 2 quests, combate com vários inimigos por área (HP, ataque e cooldown
próprios), loot, XP e level, inventário, troca de arma, poções e save/load.

### Save/load

Um slot em `user://save.json` (F5 salva, F9 carrega), sem carregamento
automático. Guarda IDs e números; level, dados do Mundo e tudo que é visual são
reconstruídos. Um arquivo inválido não altera a partida. A escrita usa um
temporário e só então substitui o save anterior.

## Build e testes

    .\verificar.ps1        # usa GODOT_PATH ou -Godot <caminho>

Compila a solução (avisos contam como erro), roda Motor.Tests, importa os
recursos e roda os AutoTests. Use antes de cada commit.

- Motor.Tests: `dotnet run --project Motor.Tests` (128 checks).
- AutoTests: rodam sozinhos em modo headless (330 checks) e encerram com código
  0 ou 1. Preferir `--fixed-fps 60` (cerca de 2 s); em tempo real levam 25 s.
- Os AutoTests usam um save temporário e conferem que o save real não mudou.
- AutoTests não veem defeitos visuais: mudanças de arte exigem screenshot.

O editor do Godot (inclusive `--import`) convertia a indentação dos scripts
abertos. `[editor_overrides]` no `project.godot` impede isso: não remover.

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

## Fase 15 — Visual (em andamento)

Só apresentação: nenhuma mudança de gameplay. As 9 áreas têm arte (15-A a
15-E); falta a consolidação final e a aprovação do proprietário.

| Item | Estado |
|---|---|
| Jogador | Pixel art original (15-E): parado, andando, golpe com a arma em uso e ferido, em 4 direções; não depende mais do pack do Mixel |
| Casa | Pronta, com mobília original, fogo e luz; aguarda aprovação |
| Praça | Pronta, com pólen e água cintilando; aguarda aprovação |
| Rato | Pixel art original (andar em 2 quadros) |
| HUD e interface | Estilo próprio (madeira, latão, pergaminho) |
| Cabana dos Alquimistas | Pronta (15-C), toda em arte original: oficina com estantes, caldeirão, bancada, alquimista e círculo alquímico |
| Jardim dos Alquimistas | Pronto (15-C), toda em arte original: horto murado ao anoitecer, canteiros, poço, tocas, cogumelos e vaga-lumes |
| Casa de Fazenda | Pronta (15-D), toda em arte original: terreiro dourado, casa de palha com janelas acesas e fumaça, fazendeiro com fala conforme a quest, feno, carroça, horta, galinhas e trigal |
| Area dos Camponeses | Pronta (15-D), toda em arte original: lavoura cercada com a toca e os rastros da Cobra, plantas roídas e murchas; ferramentas largadas antes da quest e camponesas de volta depois |
| Cobra | Pixel art original (rastejar em 4 quadros) |
| Posto de Guarda | Pronto (15-E), todo em arte original: pátio ao pôr do sol, muralha, portão entre torres, braseiros, o capitão e o Passe apresentado na entrada; na Praça, uma sentinela guarda a estrada |
| Ponte | Pronta (15-E), toda em arte original: rio em shader, arcos, lampiões que se apagam; luz, lanterna e sons mudam com a travessia |
| Floresta | Pronta (15-E), toda em arte original: noite, lanterna, acampamento abandonado e o covil (teias, casulos, ovos) |
| Aranha gigante | Pixel art original: andar, aviso (ergue-se), bote e corpo caído; olhos que brilham no escuro |
| Sons | Sintetizados por código: efeitos e passos por superfície (`World/Som.cs`), vozes dos inimigos e som ambiente contínuo em todas as áreas (`World/Ambiencia.cs`) |
| Itens | Sem ícones (só o Passe tem arte) |

## Direção de arte

Um povoado medieval acolhedor ao entardecer: pixel art de 32 px, luz quente,
contornos escuros arroxeados (2b1e24) e uma interface de madeira escura com
moldura de latão e texto cor de pergaminho (`UI/Estilo.cs`). O combate é
legível por feedback imediato: arco do golpe, número de dano, clarão e tremor.

- Arte original: `ferramentas/arte/*.txt` (pixel art escrita como texto) é
  convertida em PNG por `ferramentas/gerar-arte.ps1`, que grava em
  `assets/arte/` (versionado, presente mesmo sem os packs). Depois de gerar,
  importar (`verificar.ps1` ou o editor).
- Atmosfera por código (`World/Ambiente.cs`): halo de luz somado, feixes,
  partículas, vaga-lumes e o círculo alquímico (símbolo da região dos
  Alquimistas); luz ambiente por área (`AreaLocal.Luz`); vinheta na tela.
- Região dos Alquimistas: verde-azulado (caldeirão, alambique, círculo) e roxo
  (manto, lavanda) contra o laranja da Casa. A Cabana é fria e iluminada pelos
  objetos; o Jardim, atrás dela, é azulado ao anoitecer, com a luz quente das
  janelas da Cabana. A alquimista é decoração: a fala (`AreaLocal.DefineFala`)
  é escolhida pelo Jogo a partir do estado da quest no Motor.
- Região Agrícola (Fazenda e Area dos Camponeses): ouro do trigo e da palha,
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
- O protagonista: cabelo castanho, lenço vermelho e colete verde. O vermelho
  do lenço o destaca em todos os cenários, inclusive à noite.
- Quem entrega uma quest fala num balão (`AreaLocal.CriaFala`); o texto vem de
  `Jogo.FalasQuest` conforme o estado da quest no Motor. A guarda (Praça e
  Posto) usa o mesmo balão e comenta o inventário (passe, loot da Aranha).
- Texto no mundo usa `Estilo.RotuloMundo` (fonte de 16 px com escala 1/zoom:
  nítido). Dicas e HUD ficam na interface, em pixels da tela.
- Efeitos de combate (`World/Efeitos.cs`) só mostram a diferença de HP que o
  Motor produziu.

Convenções em uso:

- Tiles de 32x32, filtro nearest por node, sem escala. Janela de 1280x720.
- Câmera com zoom 2 em todas as áreas (`AreaLocal.ZoomCamera`): escala inteira,
  personagem de 64 px na tela (também sem os packs).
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
- Quem usa um pack chama `AreaLocal.ArteDisponivel` e tem alternativa simples.

## Pendências conhecidas

- A porta da Casa é vista pela fachada; de dentro, a saída é indicada pela
  dica "E  Ir para Praça".
- A Aranha causa de 0 a 20 de dano e o jogador tem 15 de vida no nível 1: um
  único bote pode matar. É regra do Motor, mantida; rever no balanceamento.
- Casa e Praça ainda dependem do Summer Village (sem ele, formas simples).
- As portas das casas da Praça são só decoração.
- Sem o pack do Mixel, a interface usa a fonte padrão (menos personalidade).
- Não há preset de exportação.
- Sem música.

## Princípios

YAGNI: menor mudança necessária, sem dependências, sistemas genéricos ou
refatorações sem motivo concreto. Não alterar gameplay para facilitar arte.
Assets ou serviços pagos exigem decisão do proprietário.
