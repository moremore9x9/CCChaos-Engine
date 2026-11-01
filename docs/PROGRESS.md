# Progresso

## Fase 2 concluída — renderização e câmera

Sessão de 01/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou a execução da Fase 1 com sucesso e autorizou continuar; encerramento registrado no commit `9fa0db9`, tag `phase-1`. O proprietário confirmou que a Fase 2 funciona e autorizou continuar em 01/11/2026; este checkpoint registra o aceite e a conclusão da fase.

## Histórico e ambiente

- Fase 0: plano aprovado em `5665135`, validação em `ec69179`, tag `phase-0`. Fase 1: implementação em `16400a1`, 11 testes, Debug/Release limpos e smoke de 120 draws, posteriormente aceitos pelo proprietário.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em `global.json`. Usar exports do README; o SDK Manjaro 10.0.111 original foi preservado, mas exige GLIBC_2.44 no host com glibc 2.43.
- Manjaro, i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado e Mesa 26.1.1. Sessão Wayland; a demo foi encontrada por `xprop` e capturada por `import`, confirmando janela X11/XWayland nesta execução.
- VS Code Microsoft nativo 1.144.0 com extensões C# instalado ao lado do Flatpak. O agente não executou debug interativo no editor. Windows e Android ainda não executados. Nenhum remote ou provedor de CI configurado.

## Implementado na Fase 2

- `RenderingSettings`, `DisplayMetrics`, `PresentationLayout` e `Camera2D`, separando configuração, display físico, layout e mundo. A seam de display é um valor fornecido pelo host a cada frame.
- `SpriteRenderer` com target fixo 480×270 por padrão, `PointClamp`, escala inteira e letterboxing, `fit` opcional e conversões que excluem barras. Dimensões ímpares e limites da área visível tratados explicitamente.
- Camadas `Background`, `World`, `Foreground` com ordem previsível, passe UI interno sem câmera e composição final no backbuffer. Recursos próprios têm limpeza em falha parcial, tratamento de reset, evento removido no descarte e `Dispose` idempotente.
- Host desktop corrige janela abaixo da resolução interna com proteção contra reentrada; display sem área não cria target zero. Alteração de tamanho não altera resolução interna.
- Câmera contínua com arredondamento somente no desenho e nas conversões correspondentes. Testes verificam posição negativa/fracionária e identidade com a matriz.
- Demo com grade de um pixel, checkerboard, sprites procedurais e marcador frontal. Setas/WASD movem a câmera, F2 alterna escala, F3 alterna diagnósticos. UI e fonte ajustadas à resolução interna; dados e textos permanecem em JSON UTF-8.
- Nenhum sistema de input por ações, cena, entidade, mapa ou animação foi antecipado. Nenhuma nova biblioteca: MonoGame 3.8.6 aprovado foi explicitado nos testes para seus tipos matemáticos.

## Verificações observadas

- Restore concluído. Builds Debug e Release: zero warnings, zero erros, com `TreatWarningsAsErrors` habilitado.
- xUnit: 34 testes passaram, sem falhas/skips, incluindo execução final em Release. Incluem escala inteira/fit, dimensões ímpares/zero/insuficientes, barras/bordas, round-trip mundo↔interno↔backbuffer, câmera fracionária/negativa e rejeição de valores inválidos. Nenhum teste xUnit cria objetos gráficos.
- Smoke Debug: saída 0 após 180 draws e 184 updates. Amostras após aquecimento próximas de 60 FPS/UPS e zero bytes nos trechos medidos. Criação inicial de batches/recursos alocou; não interpretar o smoke como validação representativa da Fase 9.
- Prova gráfica separada em `/tmp/ccchaos-rendering-probe-20261101`: 90 draws, dois resets e seis leituras de pixels aprovadas. Exercitou resize para 803×487 e 1280×720, alternância inteira/fit, descarte duplo seguro e criação de novo renderer 320×180, display sem área, cor da UI independente, câmera arredondada, camada frontal e barras pretas. Código experimental ficou fora da produção e dos testes determinísticos.
- Preview Release: saída 0 após 360 draws e 363 updates. Captura `/tmp/ccchaos-phase2-preview.png` inspecionada: grade, sprites, acentos e UI visíveis no tamanho padrão; não substitui avaliação do movimento pelo proprietário.
- Fonte e APIs verificadas nos XML docs/pacotes MonoGame instalados e pelo compilador. Formatação aplicada; UTF-8, JSON, links locais, direção das referências e diff conferidos. Somente os quatro Markdown autorizados são versionados; artefatos de build permanecem ignorados.

## Conferência aceita pelo proprietário

O proprietário informou que quase tudo funcionou e, ao investigar F2, confirmou que o indicador muda entre `inteira` e `ajustada` na janela padrão. Em 960×540, os dois modos resultam no mesmo retângulo 960×540; esse comportamento não caracteriza falha no atalho. O texto do controle passou a dizer “modo de escala”, e o README explica a coincidência. A alteração de texto foi carregada em smoke com saída 0 após um draw; o mecanismo de input e o cálculo de escala foram preservados. Após o esclarecimento, o proprietário confirmou funcionamento e autorizou continuar; aceite manual recebido.

Em cada terminal novo, configurar o SDK e executar:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

A instrução de execução da última entrega omitiu esses exports e o proprietário encontrou somente o SDK 10.0.111 de `/usr/share/dotnet`. O SDK isolado 10.0.403 foi novamente localizado e executado; o pin permanece igual. A sequência corrigida foi testada com `--frames 1`: SDK 10.0.403 selecionado, saída 0 após um draw e descarte normal. O ambiente global do shell não foi alterado. Confirmar visualmente:

1. Modo inteiro em 480×270, 960×540, 1280×720 e 803×487: grade/sprites nítidos, barras centralizadas até um pixel, sem borrão ou frestas inesperadas. Para tamanho exato, alterar `window.width`/`window.height` no JSON e executar com build.
2. Câmera movida por setas/WASD: movimento adequado e UI fixa. F3 permite observar toda a grade.
3. F2 em janela não múltipla: `fit` ocupa mais espaço e pode ter pixels de espessuras desiguais; retornar a `integer` para uniformidade estrita. A dimensão dependente em `fit` é quantizada ao pixel físico, conforme D010.
4. Resize repetido, minimizar/restaurar e tentativa de reduzir abaixo do mínimo não causam erro; acentos, diagnósticos, marcador amarelo frontal, F3 e encerramento continuam funcionando.

## Próximo passo autorizado

Fase 3: input por ações, personagem controlável e duas cenas com ciclo de vida previsível; repetir transições com memória e recursos monitorados. Não iniciar a Fase 4 sem nova autorização.
