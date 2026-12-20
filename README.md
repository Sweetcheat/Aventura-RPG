Aventura-RPG
============

Um jogo simples de RPG, com propósito estudantil e sem fins lucrativos, por
Lucas Barbosa. Começou em Windows Forms e hoje usa Godot 4.7 (C#) e .NET 8.

## Estrutura

- `Motor/` — regras do jogo, independentes de interface.
- `Motor.Tests/` — testes das regras.
- `AventuraRPG.Godot/` — apresentação: mundo 2D, input e interface.

## Como rodar

Requisitos: .NET SDK 8 ou mais novo e Godot 4.7 na versão .NET (Mono).
Abra `AventuraRPG.Godot/project.godot` no Godot e execute.

Um clone novo mostra formas simples no lugar da arte, porque os packs usados
não podem ser redistribuídos. Veja [ASSETS.md](ASSETS.md) para instalá-los e
para os créditos.

## Controles

| Tecla | Ação |
|---|---|
| WASD / setas | Mover |
| E | Usar a saída |
| Espaço | Atacar |
| R / F | Usar poção / trocar arma |
| I / Q / Esc | Inventário / quests / fechar |
| F5 / F9 | Salvar / carregar |

## Verificação

    .\verificar.ps1 -Godot caminho\do\Godot_mono.exe

Compila tudo, roda os testes do Motor e os AutoTests do Godot. O caminho também
pode vir da variável de ambiente `GODOT_PATH`.

Para o estado do projeto e as regras de desenvolvimento, veja
[PROJECT_CONTEXT.md](PROJECT_CONTEXT.md).
