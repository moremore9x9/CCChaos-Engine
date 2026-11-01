# Progresso

## Fase 5 implementada — mapas, colisão e áreas; aceite visual pendente

Sessão de 01/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou todos os itens da Fase 4 e autorizou continuar. Aceite registrado em `7b4b39f`, tag `phase-4`. Fase 5 implementada e verificada automaticamente; não iniciar a Fase 6 sem aceite visual e nova autorização.

## Histórico e ambiente

- Fases concluídas: `phase-0` em `ec69179`, `phase-1` em `9fa0db9`, `phase-2` em `a238c01`, `phase-3` em `e2abbe4`, `phase-4` em `7b4b39f`. F2 confirmado: integer/fit coincidem em 960×540; experimentar 803×487 para ver diferença.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em global.json. `/usr/bin/dotnet` Manjaro 10.0.111 preservado, mas seu runtime exige glibc 2.44 e o host tem 2.43. Usar os exports abaixo em cada terminal novo.
- Manjaro, i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado e Mesa 26.1.1. Wayland com demo acessível por X11/XWayland. MonoGame 3.8.6 e xUnit v3 4.0.2.
- VS Code Microsoft nativo 1.144.0 com extensões C# instalado ao lado do Flatpak. Debug interativo, Windows e Android ainda sem validação pelo agente. Sem remote/provedor de CI; proposta Linux/Windows preservada no README. Tiled não está instalado; não foi alegado teste do editor.

## Implementado na Fase 5

- `Maps/`: definições imutáveis de mapa, tileset, tile layer e objeto; `TiledMapReader` com arquivo/stream, validação estrita, propriedades primitivas preservadas e mensagens com origem/contexto. Subset finito/orthogonal/right-down, atlas embutidos, GIDs numéricos, pontos/retângulos. Rejeita flags, recursos não implementados, campos desconhecidos/duplicados e referências inválidas.
- `TileMapRenderer`: texturas emprestadas, recortes de atlas e culling incluindo bordas parciais, agrupados em Background/World/Foreground com ordem estável. Fonte, SpriteBatch/target e ownership anteriores preservados. Nenhuma alteração de API existente da engine.
- `Collision/TileCollision`: AABB contra a união dos tiles solid de todas as camadas, inclusive ocultas; exterior sólido. Varredura de X antes de Y, contato permitido e deslizamento. Cálculo em double e arredondamento conservador na saída evitam penetração de corpos fracionários ao converter para float. Sem substeps/coleções temporárias no runtime.
- `Data/Maps/Courtyard.tmj` e `Room.tmj`: originais, 96×64 tiles, com chão, obstáculos, foreground, spawn e portal. `Terrain.png` original com margem extrudada, PointClamp e nenhum mipmap; fonte e personagem da Fase 4 preservados. Hash/origem no README.
- `MapAssets` do jogo: carrega mapas uma vez e empresta atlas do Game.Content; valida mapId, destinos, entradas livres e spawns fora dos portais. mapFiles corresponde a sceneNames, e metadados dos tiles conferem com tileSize. Portal pede troca no próximo Update; Tab/scene-cycles tem prioridade sobre pedido pendente.
- Demo preserva animação, câmera livre/follow, UI, controles, marcadores e contadores 1/1. Sprite usa o mesmo arredondamento da câmera no draw. Fonte de input alternativa do host é emprestada pela interface existente para diagnóstico com rota controlada; nenhuma simulação de teclas no desktop.
- Dados .tmj fora do pipeline; só o PNG passa pelo MGCB. EditorConfig cobre a extensão JSON do Tiled. Sem biblioteca externa nova, shader, física genérica, Entity, ECS, NPC ou sistema de interação antecipado. Decisões D018–D020 registradas.

## Verificações reais

- Builds Debug/Release: zero warnings/erros com TreatWarningsAsErrors. MGCB processou Terrain.png e a demo carregou XNB e mapas em runtime 10.
- xUnit Debug/Release: **113 testes passaram**, zero falhas/skips. Os 49 casos novos cobrem GIDs/firstgid, propriedades, camadas/objetos, stream/ownership, campos e recursos inválidos, culling parcial/extremo e colisão. Incluem quatro direções, deslocamentos grandes, bordas, subpixels, corpos fracionários, células não quadradas e corpos maiores que tiles. Comparação independente em 100 mapas determinísticos contra referência lenta de AABBs com passos de 0,25 pixel. Nenhum teste cria Game, GraphicsDevice ou SpriteBatch.
- Smoke normal Debug `--frames 180`: saída 0, 186 updates/180 draws, contadores 1/1 durante execução e 0/0 no descarte. Após aquecimento, amostras de update/draw com 0/0 bytes e aproximadamente 60 FPS/UPS. Log `/tmp/ccchaos-phase5-smoke.log`.
- Rota gráfica do host real com fonte de input controlada, compilando os mesmos fontes do jogo fora da produção em `/tmp/ccchaos-phase5-world-probe`: saída 0, **6 portais e 1094 polls**. Verificou bloqueio repetido na parede, contorno, entrada na área alvo, spawn correto, contadores 1/1, reutilização do mesmo Terrain e descarte final com 0/0 e textura IsDisposed. Reflection apenas no observador externo para conferir estado privado; não entrou no runtime do repositório. Suas alocações de observação não são medição de desempenho da engine. Log `/tmp/ccchaos-phase5-world-probe.log`.
- Prova gráfica independente em `/tmp/ccchaos-phase5-graphics-probe`: saída 0, 5 vistas e **61440 pixels** comparados, incluindo recortes, camadas, UI, câmera arredondada, borda parcial e vista fora do mapa. Faixa do chão de 12/20/12/12/0 células contra 6144 do mapa inteiro. Dois DeviceReset observados, atlas preservado e descartado pelo Content, sem descarte indevido pelo renderer. Log `/tmp/ccchaos-phase5-graphics-probe.log`.
- Regressão Release `--scene-cycles 1000`: saída 0, 1065 updates/1057 draws; 64 trocas de aquecimento mais 1000 medidas, contadores 1/1 em todos os checkpoints e 0/0 no encerramento. Log `/tmp/ccchaos-phase5-scene-cycles.log`.
- Formatação `dotnet format whitespace --verify-no-changes`, diff, UTF-8, links, JSON/TMJ, imagens referenciadas, fronteira dos projetos e restrições dos testes conferidos. README copiado à saída Release idêntico; avisos originais da fonte preservados sem alteração.
- Dados inválidos em cópia isolada `/tmp/ccchaos-phase5-invalid-data`: mapa alvo ausente, spawn alvo ausente, spawn na parede e spawn sobre portal produziram diagnóstico com caminho e saída 1. Dados de produção preservados.
- Preview Release isolado `/tmp/ccchaos-phase5-preview-20261101`, mesmos binários/dados com título próprio: saída 0, 383 updates/360 draws; após aquecimento, amostras com 0/0 bytes em update/draw. Captura `/tmp/ccchaos-phase5-preview.png` inspecionada: personagem, chão, paredes, caixas, foreground, portais e textos visíveis. Conferência em movimento e sensação de colisão permanecem manuais.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas |
|---|---|---|---|
| 0 | 2332720 | 194686976 | 1/1 |
| 250 | 2337560 | 195878912 | 1/1 |
| 500 | 2337560 | 194416640 | 1/1 |
| 750 | 2341672 | 195366912 | 1/1 |
| 1000 | 2341672 | 196321280 | 1/1 |

Heap variou 8952 bytes; últimas duas amostras iguais. Coletas completas são exclusivas desse diagnóstico e alteram o timing. Contadores excluem Content/renderer compartilhados e não medem memória de GPU. Não é comparação de otimização com fases anteriores nem garantia do perfil representativo da Fase 9.

## Conferência manual pendente

Na raiz, executar no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. A partir do início, caminhar para a direita contra o bloco de pedra: deve bloquear. Tentar diagonais e contornar por baixo, sem atravessar/prender o personagem. AABB é o frame inteiro de 16×16, não apenas os pés.
2. Após contornar, subir sobre os tiles azuis à direita: mudar para Sala de teste e reaparecer na entrada. Repetir para voltar; nenhuma troca imediata de retorno sem alcançar novamente o portal.
3. Testar caixas, limites do mundo, animação, follow/F4, UI e camadas. Conferir nitidez/ausência de seams em 960×540 e 803×487, F2/F3, resize, minimizar/restaurar e fechamento.
4. Repetir Tab e portais; contadores de cenas/texturas próprias devem permanecer 1/1. Atlas de terreno, personagem e fonte são compartilhados e ficam fora desses contadores.

## Próximo passo

Aguardar aceite visual da Fase 5, então registrar conclusão e tag `phase-5`. Somente depois de autorização iniciar a Fase 6 (entidades e interações). Nenhuma nova dependência ou quebra de API existente exige aprovação nesta fase.
