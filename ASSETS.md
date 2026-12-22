# Assets e licenças

Toda a arte, a fonte, os sons e a música do jogo são originais do Aventura RPG e
versionados. O jogo não usa nenhum asset de terceiros desde a Fase 15-F: a
aparência é a mesma em qualquer clone.

## Fontes editáveis

| O quê | Fonte | Gerador | Resultado |
|---|---|---|---|
| Sprites, tiles, ícones e retrato | `ferramentas/arte/*.txt` (pixel art como texto) | `ferramentas/gerar-arte.ps1` | `AventuraRPG.Godot/assets/arte/*.png` |
| Fonte Aventura | `ferramentas/fonte/aventura.txt` (alfabeto pixel como texto) | `ferramentas/gerar-fonte.ps1` | `AventuraRPG.Godot/assets/fonte/Aventura.ttf` |
| Efeitos e som ambiente | `World/Som.cs` | o próprio jogo, ao tocar | — |
| Música | `World/Musica.cs` (temas escritos como texto) | o próprio jogo, ao tocar | — |

Edite sempre o `.txt` e gere de novo (`gerar-arte.ps1 lobo*` gera só alguns); depois importe (`verificar.ps1` ou o
editor). Vários arquivos têm mais de um quadro, lado a lado; o comentário no
topo de cada um diz o que são.

## Componentes de terceiros no jogo distribuído

Godot Engine (MIT) e o runtime .NET 8 (MIT), com os componentes que trazem.
`exportar.ps1` põe os avisos exigidos junto do jogo: `LICENCAS.txt` (versionado;
atualizar ao mudar a versão do Godot) e `LICENCAS-DOTNET.txt` (copiado do .NET
instalado).

O repositório não declara uma licença para o código e a arte do projeto: é uma
decisão do proprietário, a tomar antes de distribuir.

## Packs antigos

Até a Fase 15-E, a Casa e a Praça usavam o *Summer Village* (schwarnhild) e a
interface usava a fonte *Adventurer* (Brian J Smith), do pack do Mixel. Nada
disso é carregado mais. As pastas em `AventuraRPG.Godot/assets/packs/` podem
continuar na máquina, mas:

- As licenças proíbem redistribuição: `assets/packs/` está no `.gitignore` e
  nunca deve ser incluída (`git add -f`), nem recortes ou versões editadas.
- `assets/tiles/floor_wood.png` existe só localmente, sem origem conhecida e sem
  uso: não publicar.
- As duas pastas também ficam fora da exportação (`export_presets.cfg`), e
  `exportar.ps1` só copia arquivos versionados.

Ao adotar qualquer asset novo de terceiros, registrar aqui origem, versão,
licença e créditos.
