# Assets de terceiros

Os packs de arte **não são versionados**: as licenças proíbem redistribuição e
este repositório é público. Sem eles o jogo funciona normalmente, com formas
simples no lugar da arte (o console mostra `[Arte] usando formas simples`).

## Packs usados

| | Summer Village | Free Top-Down RPG 32x32 |
|---|---|---|
| Autor | schwarnhild | Mixel (MixelSlime) |
| Versão | 1.0 | 1.7 (distribuição "Godot Ready") |
| Origem | https://schwarnhild.itch.io/summer-village | https://mixelslime.itch.io/free-top-down-rpg-32x32-tile-set |
| Uso no jogo | Casa: grama, piso, paredes, porta, janelas. Praça: grama, pedra cinza, água, balaustrada de mármore, cerca de corda, casas, árvores, arbustos, flores, bancos, placas e feira (`assets/houses.png`, `nature_assets.png`, `market_assets.png`) | Só a fonte Adventurer, na interface (o jogador é arte original desde a 15-E) |
| Uso comercial | Permitido | Permitido |
| Modificar | Permitido | Não publicar sob outro nome |
| Redistribuir | **Proibido** | **Proibido**, com ou sem modificação (exceto dentro do jogo compilado) |
| Crédito | Pedido pelo autor | Opcional |
| Outras restrições | — | Proibido em NFT e treino de IA |

O texto completo está no `license.txt` / `LICENSE.txt` de cada pack.

A licença do Summer Village não menciona o jogo compilado. Ela permite usar os
assets em projetos comerciais, o que pressupõe distribuí-los no jogo; na dúvida,
confirmar com o autor antes de publicar um executável.

O pack do Mixel inclui a fonte Adventurer, de Brian J Smith (CC BY 3.0, crédito
obrigatório). O jogo a usa na interface quando o pack está instalado; sem ele,
usa a fonte padrão do Godot.

## Arte original do projeto

Rato, móveis da Casa (cama, baú, mesa, vela, lareira e fogo), toda a Cabana
e o Jardim dos Alquimistas (piso, paredes, porta, janela, estantes, ervas,
caldeirão, bancada, alquimista, vasos, barril, sacos, caixote, frascos, grama,
muro, lajes, canteiros, poço, árvore, tocas, cogumelos, regador), a Cobra, a
região Agrícola (casa de fazenda, fazendeiro, camponesa, galinha, grama,
caminho, solo arado, plantas, trigo, espantalho, feno, cerca, carroça e
utensílios), o protagonista e suas armas, o Posto de Guarda, a Ponte e a
Floresta inteiros (guardas, passe, muralha, torre, rio, árvores, teias, covil),
a Aranha gigante, os efeitos de luz e partículas e os sons (sintetizados por código
em `World/Som.cs`, inclusive o som ambiente) foram feitos para o Aventura RPG e são versionados. Fonte em
`ferramentas/arte/*.txt`, PNGs gerados em `AventuraRPG.Godot/assets/arte/` por
`ferramentas/gerar-arte.ps1`.

## Instalação

Extrair em `AventuraRPG.Godot/assets/packs/`, mantendo estes caminhos:

    summer_village_v1.0/tiles/*.png
    Godot 4.2.2 Ready Top-Down RPG 32x32 by Mixel v1.7/Top-Down RPG 32x32 by Mixel v1.7/MainCharacter v.1.0/*

Depois, abrir o projeto no Godot (ou rodar `verificar.ps1`) para importar.

## Regras

- `assets/packs/` está no `.gitignore`. Nunca forçar a inclusão (`git add -f`).
- Recortes e versões editadas dos packs também não podem ser versionados.
- `assets/tiles/floor_wood.png` existe só localmente: origem desconhecida e sem
  uso no jogo. Não publicar sem confirmar a autoria.
- Ao adotar um pack novo, registrar aqui origem, versão, licença e créditos.

## Créditos

- *Summer Village*, por schwarnhild
- *Free Top-Down RPG 32x32*, por Mixel
- Fonte *Adventurer*, por Brian J Smith (CC BY 3.0)
