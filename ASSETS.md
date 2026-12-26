# Assets e licenças

A arte, a fonte, os sons e a música do jogo são originais do Aventura RPG e versionados: a aparência é a mesma em
qualquer clone. **A exceção são sete folhas de efeitos visuais** (corte, crítico, martelo, bloqueio e cura), desenhadas
para o jogo com o PixelFX (MIT) e derivadas dele, desde a Fase 22-B.0: ver "Os efeitos visuais". Nenhum pack de arte de
terceiros é usado desde a Fase 15-F.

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

Os ícones das habilidades estão em `habilidades.txt`, um quadro por habilidade, na ordem dos IDs. As
marcas no chão, os riscos e os anéis são desenhados pelo jogo (`World/Efeitos.cs`), do tamanho da área
verdadeira. A Cidade ao longe (`World/VistaDaCidade.cs`) e o mapa (`UI/PainelMapa.cs`) também são
desenhados por código, sem imagem.

## Os protagonistas e o que eles vestem

`Player/Figurino.cs` monta o personagem ao abrir o jogo, a partir destas folhas de
quadros de 32x36:

| Folha | Quadros |
|---|---|
| `corpo_frente`, `corpo_costas`, `corpo_lado` | 14 cada, sem cabeça: 4 parado, 6 andando, 3 golpe, 1 ferido. Um só para todos |
| `cabeca_ele`, `cabeca_ela` | 7: frente, piscando, ferido; costas; lado, piscando, ferido. A dela tem mais 6: o cabelo por cima do corpo, parado e voando, em cada vista |
| `peca_*` | Trios de frente, costas e lado, nesta ordem; só o primeiro é obrigatório: 1. por baixo dos braços e do lenço; 2. por cima de tudo (ombreiras); 3. por trás do corpo (a queda de uma capa); 4. por trás, em movimento; 5. o primeiro trio em movimento |
| `heroi_rolando` | A esquiva: as cores mudam com o personagem e a roupa |
| `retrato` (48x48) | 4: ele bem e ferido, ela bem e ferida |
| `retrato_trajes` (48x48) | 1 por armadura, para os quatro rostos: gibão, cota, manto, brigandina, casaco de asas, sobretudo, casacão de peles, veste de aprendiz, manto do peregrino, veste do vidreiro, manto das candeias |
| `armas` (36x36) | 8 por arma, a girar no sentido horário a partir do leste, com o punho no centro |
| `escudos` (20x26) | 3 por escudo: de frente, de lado (voltado para a direita) e por dentro |
| `arcos` (36x36) | 16 por arco: 8 em repouso e 8 com a corda puxada e a flecha nela, a girar no sentido horário a partir do leste, com o punho no centro |
| `cajados` (36x36) | 16 por cajado, como os arcos: 8 em repouso e 8 com a ponta acesa |
| `flecha` (20x7) | 2, voltadas para o leste: a comum e a pesada, da Flecha perfurante. O jogo as gira |

### Um equipamento novo, do começo ao fim

1. **O item**: um ID e uma linha em `Mundo` (`Arma` ou `Armadura`). Fora do comum: `Slot` (elmo,
   escudo, anel são `Armadura`), `DuasMaos`, `Alcance`. E de onde ele vem: loja, saque,
   quest ou achado. O lugar na tela, a comparação e o save já o aceitam.
2. **O ícone**: um quadro 24x24 em `itens.txt`, na ordem dos IDs.
3. **No corpo**: armadura, uma peça (abaixo); arma, 8 quadros em `armas.txt` e uma linha em
   `Boneco.Folhas`.
4. **No retrato**: um quadro em `retrato_trajes.txt`, e o número dele em `Figurino.Pecas`. Desenhe por
   cima do tronco: o jogo guarda o rosto e o lenço (nada acima da linha 33 aparece). O que não
   chega ao retrato usa -1.
5. **No inventário**: nada a fazer; o modelo é o mesmo do mundo.
6. **Testes**: os AutoTests já conferem sozinhos o ícone, a folha da arma, a peça nos 42 quadros dos
   dois protagonistas, a mão que golpeia livre e o retrato. Uma peça que não se vê entra em
   `invisiveis` (`Jogo.EquipamentoTeste.cs`) e na lista de exceções do GAME_DESIGN.md. Números novos
   passam pelo simulador.

### Um escudo

O escudo não entra no `Figurino`: é uma imagem à parte, que o `Boneco` põe no braço contrário ao da arma. Servem os mesmos três
quadros aos dois protagonistas.

1. Em `escudos.txt`, mais três quadros de 20x26, com o centro do escudo no centro do quadro: **de frente** (erguido, com a
   personagem virada para baixo), **de lado**, voltado para a direita (pendendo no braço, e erguido para os lados; o jogo o espelha) e
   **por dentro**, com as correias (erguido, com ela de costas).
2. Uma linha em `Boneco.FolhasDosEscudos`: o ID do item e o número do primeiro quadro.
3. O ícone em `itens.txt`; `gerar-arte.ps1 escudos` e `gerar-arte.ps1 itens`; importar.
4. Ver na arena (`--escudo=<ID>`, e com `--ela`): as quatro direções, em repouso e erguido, têm de se distinguir pela silhueta. As posições estão em `Boneco.Braco`
   e valem para todos.

### Um arco

Também é uma imagem à parte, na mão do `Boneco`, a mesma para os dois protagonistas.

1. Em `arcos.txt`, mais 16 quadros (acima). Os 8 puxados têm de se distinguir dos 8 em repouso pela silhueta: é como se vê que a flecha está para sair.
2. Uma linha em `Boneco.FolhasDosArcos`: o ID do item e o número do primeiro quadro.
3. O ícone em `itens.txt`; `gerar-arte.ps1 arcos` e `gerar-arte.ps1 itens`; importar.
4. Ver na arena, com `--ela` e sem: as oito direções, em repouso e puxado.

### Um cajado

Como um arco: 16 quadros em `cajados.txt` (8 em repouso, 8 com a ponta acesa), uma linha em `Boneco.FolhasDosCajados`, o ícone em `itens.txt`. A ponta acesa tem de
se distinguir da apagada também pelo tamanho do brilho. `cajado_parede.txt` e `cavalete_arco.txt` são os dois achados do Prólogo.

A linha de mira e as lascas são desenhadas por código (`World/Efeitos.cs`); os sons `puxar`, `flecha`, `flecha_corpo`, `cravou`, `leque` e `perfurante`, sintetizados em `World/Som.cs`.

O som do bloqueio vem do `Material` (madeira, metal, vidro), em `World/Som.cs`; o arco e o escudo riscado são desenhados por código.

### A peça de armadura, para os dois protagonistas e todos os gestos

1. Copie `ferramentas/arte/peca_cota.txt` e desenhe as 3 vistas sobre a pose de repouso
   (o primeiro quadro de cada corpo). Não recorte os braços nem o lenço: o jogo os deixa
   à frente. Os outros trios só se a peça precisar; `peca_manto.txt` usa quase todos.
2. Gere (`gerar-arte.ps1 peca_*`) e importe.
3. Acrescente uma linha em `Figurino.Pecas`: o ID do item, a folha, o quadro do
   retrato e as cores do corpo que ela troca (mangas e colete, por exemplo; também tingem a
   esquiva). `SobreOsBracos` para o que desce sobre eles, como uma capa. A ordem das linhas é a
   das camadas, de baixo para cima.
4. Veja as 4 direções, o golpe e a esquiva com os dois na arena (`--ela`).

As cores do corpo são o que diz o material de cada pixel (pele, camisa, colete, lenço):
ao editar um corpo, use só as da paleta dele. Uma peça muda a silhueta com
os trios de trás e de movimento, como o Manto; quadros próprios para cada gesto a técnica não
tem. A esquiva só muda de cor: a das `Tintas` ou,
se a peça não tinge o corpo, a de `Rolando`.

## Os efeitos visuais

Três grupos, que não se confundem:

- **Arte original do Aventura RPG**: os efeitos desenhados por código em `World/Efeitos.cs` (o arco do golpe, os anéis, as lascas da
  flecha, as faíscas do Revide, a poeira). Não devem nada ao PixelFX.
- **Do jogo, derivados do PixelFX** (aprovados pelo proprietário na Fase 22-B.0): `corte`, `corte_critico`, `martelo`, `martelo_area`,
  `martelo_area_maior`, `bloqueio` e `cura`. Adaptados especificamente para o projeto: o desenho e o movimento são nossos, feitos com o
  pintor e as receitas de partículas dele. Ficam em `assets/efeitos` e vão na exportação. Desde a 22-B.1, também o arcano: `arcano_dardo`,
  `arcano_estalo`, `arcano_orbe_violeta`, `arcano_impacto_violeta`, `arcano_conjura`, `arcano_pulso` (raio de 85 px, o alcance exato) e `arcano_barreira`.
- **Experimentais, derivados do PixelFX**: fogo, gelo, raio, a flecha e o item raro. Ficam em `Experimentos/vfx`, só o laboratório
  (`Experimentos/LaboratorioVFX.tscn`) os usa, e não vão na exportação. A flecha não foi adotada: o jogo mantém as lascas. O item raro
  está reservado para a Fase 23.

| O quê | Fonte | Gerador | Resultado |
|---|---|---|---|
| Folhas de quadros | `ferramentas/vfx/efeitos.mjs` (o catálogo) e `ferramentas/vfx/efeitos/*.js` | `ferramentas/gerar-vfx.ps1` | `*.png` e `efeitos.json`, em `AventuraRPG.Godot/assets/efeitos` (os que têm `jogo: true` no catálogo) ou `Experimentos/vfx` |
| Raio em cadeia, projétil de mostra | `Experimentos/MagiaVisual.cs` | o próprio laboratório | — |

O [PixelFX](https://github.com/patch-gg/pixelfx) é uma biblioteca JavaScript que desenha efeitos em pixel art. Aqui é só
ferramenta: o jogo recebe PNG. O gerador precisa de Node 18 ou mais novo e do Git, e de mais nada (nem npm). Na primeira vez
ele baixa a revisão `5294518ce7c72e48b6100a744596e0acf57f2826` (0.3.1) para `ferramentas/vfx/pixelfx`, que o Git ignora, e
recusa outra revisão ou uma cópia alterada. O mesmo comando dá sempre as mesmas imagens.

    .\ferramentas\gerar-vfx.ps1                      # todos
    .\ferramentas\gerar-vfx.ps1 gelo_*               # alguns
    .\ferramentas\gerar-vfx.ps1 cura -Amostras       # mais uma folha para olhar e um GIF, em ferramentas/vfx/amostras

### Origem de cada um

- **Do PixelFX, com as nossas cores, medidas e recorte da cauda**: `fogo_projetil` (*Fireball*), `gelo_lanca` (*Ice lance*).
- **Nossos, com partes do PixelFX**: `raio_queda` (o traço do raio é dele), `gelo_nova` e `gelo_impacto` (o cristal é dele), `arcano_orbe`
  e `arcano_orbe_violeta` (o vidro do orbe segue o *Arcane orb*).
- **Nossos, desenhados com o pintor e as receitas de partículas dele**: todos os outros. São obra derivada, e não arte original como o
  resto do jogo.

Licença MIT, © 2026 Patch e © 2026 Hugo Duprez. Várias receitas vêm dos efeitos do Sprite Fusion, por meio dele. O aviso completo
acompanha o código e as imagens (`LICENCA-PIXELFX.txt`, em `ferramentas/vfx` e nas duas pastas de imagens). A fonte Patch Pixel, da galeria dele, **não** é MIT e não se
usa. O aviso está também em `LICENCAS.txt`, que acompanha o jogo exportado: enquanto houver um efeito destes no jogo, não o tire dali.

### Um efeito novo, do começo ao fim

1. `ferramentas/vfx/efeitos/nome.js`: exporta `meta` (duração, laço, opções) e `draw(p, t, o)`, para um laço, ou `create(o)`, para o que
   nasce e acaba. A origem (0, 0) são os pés; para cima é negativo. `_nosso.js` tem as cores (`COR`) e as partículas que correm pelo
   chão. O que está deitado no chão vai em `drawBack`.
2. Uma linha em `efeitos.mjs`: título, família, origem, quadros por segundo e a cor da luz. Para passar ao jogo um já aprovado, `jogo: true`,
   gerar de novo, apagar as imagens da pasta antiga e tocá-lo em `Jogo.Apresenta`.
3. `gerar-vfx.ps1 nome -Amostras`, e olhar a folha: cada quadro sobre relva de dia e sobre a mata à noite.
4. Importar (`verificar.ps1` ou o editor) e ver no laboratório, primeiro parado e depois no meio de um grupo.
5. Direcional: o gerador faz nove rumos, e o espelho dá os outros sete. Um impacto recebe o rumo em `o.rumo` e não gira, para as faíscas
   continuarem caindo para baixo.

O que a experiência ensinou:

- **O chão é um círculo de verdade.** Os efeitos de área do PixelFX são vistos de lado, com anéis achatados e um chão em linha: não servem aqui.
- **Curto.** Lá duram de 2 a 5 s; aqui, até 1,1 s, e os golpes, um terço de segundo.
- **O meio vazio.** Uma área cheia esconde quem está nela e o aviso de quem vai golpear.
- **Três camadas**: chão, cor e luz. A exportação pronta do PixelFX junta a luz à cor e, sobre um chão claro, ela vira um véu cinzento.
- **Nada de escala nem giro no Godot**: entortam os pixels. Outro tamanho é outra folha.

## Componentes de terceiros no jogo distribuído

Godot Engine (MIT) e o runtime .NET 8 (MIT), com os componentes que trazem, e as folhas de efeitos derivadas do PixelFX (MIT).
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
