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

## Os protagonistas e o que eles vestem

`Player/Figurino.cs` monta o personagem ao abrir o jogo, a partir destas folhas de
quadros de 32x36:

| Folha | Quadros |
|---|---|
| `corpo_frente`, `corpo_costas`, `corpo_lado` | 14 cada, sem cabeça: 4 parado, 6 andando, 3 golpe, 1 ferido. Um só para todos |
| `cabeca_ele`, `cabeca_ela` | 7: frente, piscando, ferido; costas; lado, piscando, ferido. A dela tem mais 6: o cabelo por cima do corpo, parado e voando, em cada vista |
| `peca_*` | 3 (frente, costas, lado) ou 6 (e o que fica por cima de tudo, como ombreiras) |
| `heroi_rolando` | A esquiva: as cores mudam com o personagem e a roupa |
| `retrato` (48x48) | 4: ele bem e ferido, ela bem e ferida |

Uma peça nova de armadura, para os dois protagonistas e todos os gestos:

1. Copie `ferramentas/arte/peca_cota.txt` e desenhe as 3 vistas sobre a pose de repouso
   (o primeiro quadro de cada corpo). Não recorte os braços nem o lenço: o jogo os deixa
   à frente. Use os quadros 4 a 6 só para o que cobre os braços.
2. Gere (`gerar-arte.ps1 peca_*`) e importe.
3. Acrescente uma linha em `Figurino.Pecas`: o ID do item, a folha e as cores do corpo
   que ela troca (mangas e colete, por exemplo; também tingem a esquiva).
4. Veja as 4 direções, o golpe e a esquiva com os dois na arena (`--ela`).

As cores do corpo são o que diz o material de cada pixel (pele, camisa, colete, lenço):
ao editar um corpo, use só as da paleta dele. Uma peça que mude a silhueta de um gesto
(uma capa comprida, por exemplo) pede quadros próprios, que a técnica ainda não tem.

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
