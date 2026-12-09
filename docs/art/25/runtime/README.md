# Capturas de runtime — Fase 25

Todas as imagens abaixo foram capturadas da janela real do `CCChaos.Game` em Linux/DesktopGL, com save isolado. Nenhuma é uma ilustração gerada nem uma maquete de interface.

| Arquivo | Conteúdo | Origem/comando |
|---|---|---|
| `title.png` | Título com Novo/Carregar/Sair, sem Co-op | `./play -- --player-menu-tour --title-capture <dir> --save-root <vazio>` |
| `farm-runtime.png` | Exterior da Fazenda em primavera, com HUD, jogador, árvores, rocha e caminho | `./play --release -- --save-directory <isolado> --frames 40000` e captura única via X11 |
| `farmhouse-runtime.png` | Interior da casa com piso, tapete, móveis e HUD | continuação real do mesmo processo após atravessar a porta |
| `map-menu.png` | Aba Mapa do menu com terreno real da Fazenda, casa, lagos e marcador de posição | tour de menu, captura interna do jogo |
| `social-menu.png` | Aba Social com `farm.neighbor` | tour de menu |
| `inventory-menu.png` | Inventário real de 12 slots | tour de menu |

## Limitações de captura

- O roteiro X11 conseguiu movimentar o jogador até a casa e capturar exterior/interior, mas o `import`/XWayland não manteve foco estável para sequências longas de teclado, mouse e captura no mesmo processo.
- O modal de baú, a cama, a conversa do NPC, o combate e a sequência de sono têm prova automatizada; **capturas visuais desses estados não foram obtidas** e permanecem NOT VERIFIED. Não foram produzidas imagens substitutas.
- A inspeção estética, o áudio e o input físico também não fazem parte desta evidência.
- As prévias sem HUD e com legenda estão em `docs/art/25/farm_map*.png` e `docs/art/25/farmhouse_map*.png`; elas são geradas do `.tmj` real, não screenshots.
