# Progresso

## Fase 7 implementada — UI e diálogo; aceite visual pendente

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou a Fase 6 e autorizou continuar. Aceite em `51866a6`, tag `phase-6`. Fase 7 implementada e verificada automaticamente; não iniciar a Fase 8 sem confirmação visual e nova autorização.

## Histórico e ambiente

- Fases concluídas: phase-0 `ec69179`, phase-1 `9fa0db9`, phase-2 `a238c01`, phase-3 `e2abbe4`, phase-4 `7b4b39f`, phase-5 `2540f50`, phase-6 `51866a6`. F2 integer/fit coincide em 960×540; 803×487 permite ver a diferença.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em global.json. Builds desta sessão executados com exports abaixo. A incompatibilidade da instalação Manjaro preservada e o levantamento de 01/11 estão em ARCHITECTURE.md.
- Referência registrada: Manjaro/i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2/Mesa 26.1.1; Wayland com janela X11/XWayland. MonoGame 3.8.6 e xUnit v3 4.0.2, versões mantidas.
- VS Code Microsoft nativo ao lado do Flatpak conforme aprovação anterior. Debug interativo, Windows, Android e editor Tiled ainda sem validação pelo agente. Sem remote/provedor de CI.

## Implementado na Fase 7

- `UI/TextWrapper`: lógica pura com medida de string completa, normalização de espaços/CR-LF, parágrafos e divisão de palavras longas por elementos Unicode completos; rejeita métricas inválidas/largura sem encaixe. Layout é calculado fora do loop estável.
- `UI/DialogueSession`: páginas copiadas/validadas, abertura na primeira, avanço linear, fechamento na última confirmação/cancelamento e liberação das referências. Sem NPC, gráficos ou input na sessão.
- `Input/GameplayInputGate`: bloqueio durante modal e até liberar todas as ações relevantes, incluindo frame de fechamento/liberação. Evita reabertura, movimento, Tab, F4 ou saída do jogo por tecla residual; rodapé instrui a liberar as teclas. Mantém input por ações da engine, sem outro caminho de teclado.
- `DialogueCatalog`/`DemoDialogue` no jogo: diálogo em `Data/dialogue.json`, referências dialogueId nos mapas e validação no carregamento. Speaker/lines normalizados para NFC; caracteres precisam existir na fonte Latin-1. Medidas reais de SpriteFont conferidas em XML instalado/compilação e no runtime. Corpo preparado/paginado por largura e altura; quatro páginas no pátio e três na sala. Cabeçalhos/indicadores/controles validados, sem truncamento.
- Caixa fixa no passe UI existente, com fundo/borda/speaker/contador/hints, usando SpriteFont e pixel emprestados. Corpo/geometria cacheados; indicador recalculado ao abrir/avançar. Nenhum asset, dependência, ContentManager ou recurso gráfico adicional.
- E/Enter abre; E/Enter/Espaço avança/encerra, Esc cancela com prioridade. A confirmação de abertura não avança. Host pausa SceneManager.Update durante conversa/barreira: mundo, NPCs, câmera, animação e temporizadores ficam parados. Draw, input, diagnósticos, F2/F3, resize e fechamento da janela continuam. Rodapé/contador da Fase 6 preservados, com três segundos de tempo de gameplay após fechar/liberar.
- Portal pendente tem prioridade; scene-cycles não abre conversa. Descarte fecha a sessão antes de cenas/renderer/Content. Sessão/foco são transitórios e não entram em snapshots. Sem widgets gerais, escolhas, pointer/touch, typewriter, áudio ou save/load antecipados. D023/D024 registradas; nenhuma API existente da engine quebrada.

## Verificações reais

- Builds Debug/Release: zero warnings/erros com TreatWarningsAsErrors.
- xUnit Debug/Release: **145 testes passaram**, sem falhas/skips. Os 15 casos novos verificam wrapping com palavras/acentos/CR-LF/whitespace, graphemes/surrogates/emoji unido, métricas não aditivas, erros de medição, páginas copiadas/ciclo de sessão/rejeições e barreira de foco/liberação. Nenhum teste cria Game/GraphicsDevice/SpriteBatch.
- Smoke Debug inicial `--frames 180`: saída 0, 230 updates/180 draws. Smoke final Release com os textos longos: saída 0, **222 updates/180 draws**, contadores 1/1/2 e 0/0/0 no descarte; amostras após aquecimento com **0/0 bytes em update/draw**. Últimos intervalos aproximadamente 59 FPS/UPS; houve recuperação de updates num intervalo (88,5 UPS), sem confundir UPS/FPS. Logs `/tmp/ccchaos-phase7-smoke.log` e `/tmp/ccchaos-phase7-smoke-final.log`; não são perfil representativo da Fase 9.
- Prova do host em `/tmp/ccchaos-phase7-probe`, mesmos fontes do jogo com input controlado: saída 0, **654 polls, 7 páginas distintas nos dois diálogos e 12 verificações de página**, dois portais. Conferiu largura/altura e preservação da sequência completa de texto, primeira página não consumida pela abertura, hold por 240 polls sem avançar, mundo/câmera/Tab/F4 congelados, avanço até fechar, barreira contra ações residuais, retomada, reabertura, Esc sem sair mesmo mantido por 30 polls, conteúdo da outra área e descarte 0/0/0. Observação temporária por reflection fora da produção; fonte controlada não simula teclas no desktop. Log `/tmp/ccchaos-phase7-probe.log`.
- A prova também fez resize para 803×487 durante diálogo. Capturas `/tmp/ccchaos-phase7-dialogue.png` e `/tmp/ccchaos-phase7-dialogue-resize.png` inspecionadas após resize: caixa/página/acentos/hints legíveis, sem texto fora da borda, letterboxing preservado. Amostras modais após aquecimento/reset registraram **0/0 bytes**; abrir/avançar e observação podem alocar. Não extrapolar isso para outros conteúdos/hardware.
- Quatro erros em cópia isolada `/tmp/ccchaos-phase7-invalid-data`: referência missing, ID de diálogo duplicado, glyph U+1F680 ausente e JSON truncado produziram diagnóstico com caminho e código 1. Logs `/tmp/ccchaos-phase7-{missing-reference,duplicate-dialogue,missing-glyph,malformed-json}.log`. Dados de produção preservados.
- Formatação `dotnet format whitespace --verify-no-changes`, diff, UTF-8, quatro Markdown, links locais, JSON/TMJ/referências, fronteira Engine/Game e restrições dos testes conferidos. README copiado à saída Release idêntico; avisos da fonte preservados sem alteração.
- Regressão Release `--scene-cycles 1000`: saída 0, **1078 updates/1036 draws**, 64 trocas de aquecimento e 1000 medidas, contadores 1/1/2 em cada checkpoint e 0/0/0 no fim. Log `/tmp/ccchaos-phase7-scene-cycles.log`.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas/entidades |
|---|---|---|---|
| 0 | 2387928 | 137789440 | 1/1/2 |
| 250 | 2392744 | 139247616 | 1/1/2 |
| 500 | 2392744 | 137519104 | 1/1/2 |
| 750 | 2396856 | 138362880 | 1/1/2 |
| 1000 | 2397080 | 139288576 | 1/1/2 |

Heap variou 9152 bytes, sem alegar otimização ou atribuir a variação a uma causa não medida. Coletas completas alteram o timing; contadores não inventariam todos os objetos/memória de GPU. A UI não cria recursos gráficos próprios, mas modelos/string pages são gerenciados. A aprovação de legibilidade, sensação de foco e nitidez permanece humana.

## Conferência manual pendente

Na raiz, no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. E/Enter perto do NPC abre a primeira página; conferir speaker, acentos, contador e controles. Segurar não avança. Soltar/pressionar E/Enter/Espaço percorre e encerra a conversa.
2. Durante conversa, testar movimento, Tab e F4: nada no mundo/câmera deve mudar. F2/F3, resize e fechar a janela continuam disponíveis. Conferir caixa em 960×540 e 803×487, sem palavras cortadas ou texto ultrapassando a borda.
3. Esc fecha sem sair; manter Esc/movimento/confirmar ao fechar não gera ação residual. Soltar todas as teclas permite retomar. Rodapé breve reaparece e conta tempo após a retomada do gameplay.
4. Reabrir/cancelar e visitar a outra área: conteúdo correto, nenhum diálogo antigo/NPC duplicado. Conferir portais, colisão, animação, minimizar/restaurar, contadores 1/1/2 e encerramento.

## Próximo passo

Aguardar aceite visual da Fase 7; então registrar conclusão e tag `phase-7`. Somente depois de nova autorização iniciar a Fase 8 (áudio e persistência). Nenhuma dependência nova ou quebra de API existente para aprovar.
