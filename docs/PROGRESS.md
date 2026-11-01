# Progresso

## Fase 4 implementada — assets e animação; aceite visual pendente

Sessão de 01/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou que tudo funciona na Fase 3 e autorizou continuar. Aceite registrado em `e2abbe4`, tag `phase-3`. Fase 4 implementada com as dependências já aprovadas; não iniciar a Fase 5 sem confirmação visual e nova autorização.

## Histórico e ambiente

- Fases concluídas: `phase-0` em `ec69179`, `phase-1` em `9fa0db9`, `phase-2` em `a238c01`, `phase-3` em `e2abbe4`. F2 confirmado: em 960×540, integer/fit coincidem; experimentar 803×487 para ver diferença.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em global.json. `/usr/bin/dotnet` Manjaro 10.0.111 preservado, mas seu runtime exige glibc 2.44 e o host tem 2.43. Usar os exports abaixo em cada terminal novo.
- Manjaro, i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado e Mesa 26.1.1. Wayland com demo acessível por X11/XWayland. MonoGame 3.8.6 e xUnit v3 4.0.2.
- VS Code Microsoft nativo 1.144.0 com extensões C# instalado ao lado do Flatpak. Debug interativo, Windows e Android ainda sem validação pelo agente. Sem remote/provedor de CI; proposta Linux/Windows preservada no README.

## Implementado na Fase 4

- `Rendering/SpriteSheet`: geometria regular sem recursos gráficos; valida tamanho, células completas, margem, espaçamento, índices e overflow. Retângulos em ordem de linhas, excluindo gutters.
- `Animation/AnimationClip`: sequência copiada e imutável, duração uniforme positiva e loop. `AnimationPlayer`: tempo por instância, avanço por ticks sem percorrer frames, reinício explícito e término sem loop mantendo o último frame. Sem alocações temporárias no avanço.
- `Content/Textures/Player.png`: original 54×72, quatro direções e três poses por direção, frames 16×16 com extrusão de um pixel. MGCB clássico processa com tamanho preservado, Color, alpha premultiplicado e sem mipmaps. Origem/hash no README; fonte DejaVu e seus avisos preservados.
- `Data/player-animation.json`: oito clips idle/walk e geometria, carregados fora do pipeline com System.Text.Json. Validação de dados e recortes contra textura; erros incluem caminho e encerram com código 1 durante LoadContent. Não há hot reload.
- `PlayerAssets` no jogo apenas agrupa textura emprestada, geometria e clips compartilhados; não é cache nem segundo ContentManager. `Game.Content` carrega uma vez e possui fonte/spritesheet até o encerramento. Cada cena possui apenas o estado de animação e sua textura procedural anterior; contadores mantêm o escopo da Fase 3.
- `DemoScene` escolhe direção e idle/walk; na diagonal, pose vertical. Câmera livre mantém idle na última orientação. Posição inicial, movimento, cenas, camadas, UI, reset, diagnósticos e controles anteriores preservados. Sem novas dependências, Entity, shader ou abstração de assets na engine.

## Verificações reais

- Builds Debug/Release: zero warnings e erros com TreatWarningsAsErrors.
- xUnit Debug/Release: **64 testes passaram**, zero falhas/skips. Os 17 casos novos cobrem recortes/margens, geometria inválida/overflow, cópia dos frames, limites de tempo, loop, saltos grandes, TimeSpan.MaxValue, término, reinício e independência das instâncias. Nenhum teste cria Game, GraphicsDevice ou SpriteBatch.
- MGCB processou Player.png e a demo carregou seu XNB e definições JSON no runtime 10. Smoke Debug `--frames 180`: saída 0, 186 updates/180 draws, contadores 1/1 durante execução e 0/0 no descarte. Após aquecimento, amostras de update/draw registraram 0/0 bytes; aproximadamente 60 FPS/UPS. Log `/tmp/ccchaos-phase4-smoke.log`.
- Prova gráfica separada em `/tmp/ccchaos-phase4-probe`: saída 0, 60 draws, todos os 12 frames; comparação de **61440 pixels** de recortes escalados em 2× e conferência das bordas extrudadas. Confirmou dimensões/mipmap único, ReferenceEquals em Load repetido, dois DeviceReset por resize, textura compartilhada preservada, renderer sem descartar asset emprestado, Content.Unload descartando textura, recarga e descarte final por Game. Log `/tmp/ccchaos-phase4-probe.log`. Experimento fora dos testes determinísticos e sem dependência nova no repositório.
- Regressão gráfica Release `--scene-cycles 1000`: saída 0, 1066 updates/1044 draws; 64 trocas de aquecimento e 1000 medidas, contadores 1/1 em cada checkpoint e 0/0 ao encerrar. Log `/tmp/ccchaos-phase4-scene-cycles.log`.
- Preview Release isolado em `/tmp/ccchaos-phase4-preview-20261101`, mesmos binários/dados com título próprio: saída 0 após 372 updates/360 draws. Captura `/tmp/ccchaos-phase4-preview.png` inspecionada: personagem, recorte, grade e textos visíveis no tamanho padrão. Não substitui o teste manual do movimento.
- Formatação `dotnet format whitespace --verify-no-changes` aprovada; diff, JSON UTF-8, links locais, fronteira Engine/Game e restrições dos testes conferidos. README copiado à saída Release idêntico ao original, com avisos da fonte preservados.
- Três cópias de dados inválidos no experimento `/tmp/ccchaos-phase4-invalid-data`: índice 12 fora do atlas, JSON truncado e asset ausente produziram diagnóstico com caminho e saída 1. Dados/saídas da produção não foram alterados para esses testes.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas |
|---|---|---|---|
| 0 | 1988360 | 187502592 | 1/1 |
| 250 | 1997848 | 191418368 | 1/1 |
| 500 | 1997848 | 190177280 | 1/1 |
| 750 | 1997848 | 190234624 | 1/1 |
| 1000 | 1997848 | 190291968 | 1/1 |

Heap variou 9488 bytes e ficou igual desde a amostra 250. Coletas completas são exclusivas desse diagnóstico; não é comparação de otimização com a Fase 3. Contadores excluem assets compartilhados e não medem memória de GPU. Medições curtas não garantem a meta representativa da Fase 9. A prova gráfica confirma descarte; julgamento de animação/nitidez em movimento continua com o proprietário.

## Conferência manual pendente

Na raiz, executar no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. Caminhar nas quatro direções: pernas/braços alternam; soltar mantém idle na direção anterior. Diagonal normalizada; câmera acompanha e UI fica fixa.
2. Repetir Tab: personagem reinicia corretamente, sem textura ausente; cenas/texturas continuam 1/1. F4 preserva câmera livre e personagem parado.
3. Conferir recortes em 960×540 e 803×487: sem pixels de frames vizinhos. F2/F3, resize, minimizar/restaurar e fechar continuam funcionando. Fit pode produzir pixels desiguais, como antes.
4. Opcional: mudar somente `walkDown.frameDurationMilliseconds` de 100 para 200 no JSON, executar com build e confirmar caminhada para baixo mais lenta; restaurar 100. O deslocamento continua com a mesma velocidade.

## Próximo passo

Aguardar o aceite visual da Fase 4, então registrar sua conclusão e tag `phase-4`. Só iniciar a Fase 5 (Tiled, mundo e colisão) após autorização. Não há nova dependência ou alteração de API existente para aprovar nesta fase.
