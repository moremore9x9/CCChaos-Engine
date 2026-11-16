# Progresso

## Ajuste 16.1 — Diagnósticos sob demanda (F12), barra de dicas no topo e hotbar na base — 16/11/2026

O Ajuste 16.1 aplica ajustes ergonômicos pós-aceite da UI da Fase 16 solicitados pelo proprietário: a janela de diagnósticos não abre por padrão, passando a abrir somente sob demanda com `F12` (desvinculando `F3`), a barra de dicas (antigo rodapé) sobe para o topo da tela, e a hotbar é posicionada na base da tela (com tooltips abrindo acima da barra). O trabalho foi implementado em estágio único e documentado na decisão D062.

### Implementado no Ajuste 16.1

- **Diagnósticos sob demanda:** a visibilidade inicial no modo interativo passa a ser oculta por padrão (`DefaultDiagnosticsVisible = false`). A ação `DemoAction.ToggleDiagnostics` foi remapeada para a tecla `F12` em `settings.json`; a tecla `F3` tornou-se livre e desvinculada. `ToggleDiagnostics` continua classificada como ação de borda excluída da barreira e alterna a visibilidade sob qualquer estado, inclusive com menus modais ou diálogos abertos. Os modos scripted (`--frames`, `--profile`, `--scene-cycles`) mantêm explicitamente a baseline da Fase 16E (`ScriptedDiagnosticsVisible = true`), com suporte à variável `CCCHAOS_OVERLAY_VISIBLE` para testes isolados com overlay oculto. A visibilidade é transitória: não é salva em save nem altera o schema. O cabeçalho compacto de 68 px (título, instruções e áudio) permanece sempre visível quando o overlay de diagnósticos está oculto.
- **Fonte única de geometria (`DemoHudLayout`):** consolida todas as dimensões e retângulos do HUD na resolução interna 480×270 para desenho, hit testing e consumo de ponteiro:
  - **Barra de dicas:** retângulo `(4, 4, 472, 18)` no topo da tela, preservando cores, duração de três segundos de gameplay e consumo com cena ativa e diálogo fechado; oculta durante diálogo e menu modal.
  - **Cabeçalho:** retângulo `(4, 26, 472, H)` imediatamente abaixo da barra de dicas (`H = 68` compacto; `H = 180` com diagnósticos sob demanda).
  - **Hotbar:** 12 slots de 22×22, gap 2, padding 4, grade em `(97, 240, 286, 22)` e barra em `(93, 236, 294, 30)`, terminando em `y = 266` com margem de 4 px da base.
  - **Tooltips da hotbar acima da barra:** `DemoTooltipPlacement.CalculateAbove` posiciona o tooltip sobre o slot com borda inferior a 4 px do topo da barra (`y = barBounds.Top - 4 - height`), com clamp às margens da tela `[4, 476]` para todos os slots (inclusive o primeiro e o último). O menu preserva o posicionamento por offset do cursor `(8,8)` com inversão e clamp (`DemoTooltipPlacement.Calculate`).
- **Consumo de ponteiro reposicionado:** `DemoUiPointer` consome cliques no cabeçalho, na barra de dicas e na hotbar a partir de `DemoHudLayout`. Cliques na antiga posição do rodapé (`y = 248`) fora da hotbar alcançam o mundo normalmente.
- **Nomenclatura:** "rodapé" renomeado para "barra de dicas" (*hint strip*) nos identificadores e na documentação corrente em pt-BR.
- **Zero alocações novas:** desenho mantém **0 bytes de draw** nos quatro cenários do perfil; nenhuma nova textura, fonte, render target, dependência ou alteração de schema adicionados.

### Verificação automatizada do Ajuste 16.1

- Builds Debug e Release: **0 warnings e 0 erros** com `TreatWarningsAsErrors`.
- **521 testes aprovados** em Debug e **521** em Release (10 novos testes em relação aos 511 da Fase 16, cobrindo `DemoHudLayout`, invariants de layout sem sobreposição, bindings F12/F3, tooltips acima da barra e regras de consumo reposicionadas), 0 falhas, 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos** (código 0) na raiz de origem `src/CCChaos.Game` e nas saídas compiladas Debug e Release.
- Smoke `--frames 180` (save isolado em `/tmp/ccchaos-phase16-1-save`): primeira execução com 555 updates / 180 frames com breve throttling inicial registrado honestamente; repetição isolada encerrou com **187 updates / 180 frames**, encerramento normal e recursos de cena **0/0/0 após descarte**.
- Perfil Release `--profile 1800` (save isolado):
  - **Caso padrão scripted (overlay visível, baseline 16E):** encerrou com **1.822 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Update: 0 bytes em diálogo, 111.000 bytes em caminhada, 0 bytes em colisão e 55.472 bytes em câmera. FPS: diálogo 59,8, caminhada 59,6, colisão 59,8, câmera 59,8. Recursos 0/0/0 após descarte.
  - **Caso pontual com overlay oculto (`CCCHAOS_OVERLAY_VISIBLE=false`):** encerrou com **1.835 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Update: 0/111.000/0/55.472 bytes. FPS: diálogo 59,1, caminhada 59,6, colisão 59,1, câmera 58,2. Recursos 0/0/0 após descarte.
- 1000 ciclos de cena Release (`--scene-cycles 1000`, save isolado): **1.065 updates / 1.037 frames**, 1000 transições concluídas com sucesso, recursos 1/1/2 durante o teste e **0/0/0 após descarte**. Heap observado entre 2.411.008 e 2.432.928 bytes.

### Checklist manual recomendada para o proprietário (não executada pelo agente)

1. Ao abrir o jogo normalmente, a janela de diagnósticos não deve estar visível.
2. `F12` abre e fecha o overlay de diagnósticos; `F3` não faz nada e está desvinculado; `F12` funciona com diálogo e menu abertos e chega ao jogo nesta sessão do desktop (o agente não pode provar se o ambiente gráfico/terminal captura `F12`).
3. A barra preta de dicas está no topo: clique de inspeção, resposta de NPC e notificação aparecem nela por cerca de três segundos.
4. A hotbar está na parte inferior, com 4 px de margem em relação à borda da tela, e `Q`, `R` e clique continuam selecionando normalmente.
5. A dica (tooltip) do slot aparece acima da hotbar, inclusive no primeiro e no último slot, sem sair da tela.
6. Com `F12` ligado, o painel de diagnósticos fica abaixo da barra de dicas, sem sobreposição.
7. Clicar na barra de dicas ou na hotbar não inspeciona o mundo; clicar no restante da tela inspeciona normalmente, inclusive onde ficava a barra antiga.
8. `F2`, redimensionar a janela e clicar nas barras pretas continuam funcionando perfeitamente.
9. Menu aberto e diálogo aberto continuam funcionando e sem sobreposição com a hotbar.
10. Carregar com `F9` mantém o comportamento anterior.

---

## Fase 16 aceita e tagueada — 16/11/2026

O proprietário declarou a Fase 16 concluída e autorizou explicitamente a criação da tag anotada `phase-16`. A autorização é do proprietário e não equivale a afirmar que o agente executou as checklists manuais: F5/F9 interativos, inspeção visual e a UI da Fase 16 continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 16A–16D, a regressão 16E e os documentos atualizados; a tag `phase-16` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **511 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos**, código 0, na raiz de origem e nas saídas compiladas Debug e Release.
- Smoke `--frames 180`: **186 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0.
- Perfil Release válido de 1800 frames: **1.825 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0, **0 bytes de draw** nos quatro cenários e update de 0/111.000/0/55.472 bytes. A primeira execução foi descartada por throttling.
- 1000 ciclos de cena: **1.065 updates / 1.015 frames**, 1000 transições e recursos 0/0/0 após o descarte.
- A checklist manual da UI permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 16E — Regressão final e consolidação documental — 16/11/2026

A 16E encerra a Fase 16 com regressão automatizada e consolidação documental. Não há recurso novo, alteração de código de produção, asset, dependência, schema de save ou API pública. Na época da 16E, a Fase 16 permanecia pendente de aceite formal; `phase-15` era a última tag. O aceite posterior está registrado no topo.

### Documentação consolidada na 16E

- `README.md`: estado da Fase 16, controles `Q`/`R`/`I`, menu/tooltip, seção “UI de apresentação — Fase 16”, nota sobre o perfil e os números atuais de testes, smoke, ciclos e validação de conteúdo.
- `docs/ARCHITECTURE.md`: lista de documentos autoritativos com o guia e seção “UI de apresentação — Fase 16”, cobrindo `SlotGridLayout`/`SlotSelection`, `DemoUiState`, views, geometria, modalidade, consumo de ponteiro e limites.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: metadados para 16E/15, tabela 1.6, estrutura de projetos e namespace `CCChaos.Engine.UI`, classes da demo, comandos e contagem de testes, nova seção 13.5, capítulo 17 com as referências da 16E e capítulo 19 atualizado.
- `docs/DECISIONS.md`: D060 registra o encerramento da 16E e a pendência de aceite naquela etapa; D061 registra o aceite formal posterior e a tag.
- As seções históricas deste `PROGRESS.md` foram preservadas; as referências históricas da 15E no guia continuam identificadas como tais.

### Regressão automatizada da 16E

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- **511 testes aprovados** em Debug e **511** em Release, zero falhas e zero skips.
- CLI `--validate-content src/CCChaos.Game`, CLI sem caminho na saída compilada Debug e CLI sem caminho na saída compilada Release: **0 erros, 0 avisos**, código 0.
- Smoke `--frames 180`, com save isolado: **186 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte.
- Perfil Release `--profile 1800`, com save isolado: a primeira execução foi descartada por throttling (`inactiveUpdates=375`, picos próximos de 1 s, FPS entre 19,8 e 37,4 e uma coleta gen 0). A repetição válida encerrou com **1.825 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Por cenário: diálogo 182/181, caminhada 324/321 (111.000 bytes transitórios de update), colisão 82/82 e câmera 81/79 (55.472 bytes transitórios de update). O update mediu 0/111.000/0/55.472 bytes em diálogo/caminhada/colisão/câmera.
- 1000 ciclos de cena Release, com save isolado: **1.065 updates / 1.015 frames**, 1000 transições concluídas, recursos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.832 e 2.662.752 bytes; os intervalos incluíram stalls do ambiente e não são uma medição de desempenho.

### Limitações da 16E

- O perfil não abre o menu nem exibe tooltip; a prova de **0 bytes de draw** cobre somente os quatro cenários instrumentados e não representa zero alocação universal.
- As checklists manuais da 16C e da 16D permanecem pendentes de execução pelo proprietário; a regressão desta etapa é automatizada.
- A 16E não alterou código de produção; a regressão foi executada com o código da 16D.
- Na época da 16E, a Fase 16 não havia sido declarada aceita, nenhuma tag `phase-16` tinha sido criada e nada havia sido enviado ao remoto. O aceite posterior e a tag estão registrados no topo.

**Encerramento:** a 16E está concluída e verificada automaticamente. A Fase 16 parou aqui para revisão e aceite do proprietário; o aceite posterior e a tag `phase-16` estão registrados no topo.

## Fase 16D — Menu modal e tooltips — 16/11/2026

A 16D entrega o menu modal, `ToggleMenu` = `I`, o tooltip e o predicado modal único sobre a UI de apresentação da Fase 16. Não há inventário real, item persistente, asset novo ou alteração de schema; a consolidação documental continua na 16E.

### Implementado na 16D

- `DemoAction.ToggleMenu` foi adicionado no fim da enumeração e `toggleMenu` = `I` foi incluído em `settings.json`, com a linha de instruções atualizada. `DemoGameplayBarrier` classifica `ToggleMenu` como ação de borda excluída; Q/R continuam segurando a barreira.
- `DemoUiState` passou a manter a grade do menu, a seleção transitória e o hover da superfície ativa. O menu abre no primeiro slot, reinicia seleção e hover ao abrir, preserva a seleção da hotbar ao fechar e usa `Clamp`; a hotbar continua usando `Wrap` e só reseta no load bem-sucedido.
- A navegação do menu reutiliza as ações `Move`: o eixo horizontal para na borda da linha e o vertical preserva a coluna, sem wrap. Gaps não são atingíveis e as bordas esquerda/topo são inclusivas.
- `DemoGame` usa `dialogue.IsOpen || menu.IsOpen` como foco modal, mantendo também o frame de fechamento barrado. `Esc` fecha o menu antes de avaliar `Exit`; a barreira impede que a mesma borda de `Esc` encerre o jogo. `TryOpenDialogue` rejeita a abertura com o menu ativo, e `CreateScene` fecha o menu em qualquer rebuild/load.
- `DemoMenuView` desenha o painel e a grade 4×3 no passe de UI; `DemoTooltipView` desenha rótulo e quantidade pré-formatada sob o ponteiro; `DemoTooltipPlacement` concentra a geometria pura de inversão e clamp com margem de 4 px. Nenhum view cria textura, fonte, render target ou asset.
- `DemoUiPointer` preserva as regras da 16C para diálogo, `TryWindowToInternal`, cabeçalho e rodapé e adiciona o painel do menu. O painel inteiro consome cliques, inclusive gaps e padding; a hotbar continua consumindo cliques com o menu aberto, mas não altera a seleção; tooltips não participam do hit testing e não consomem nada.
- A hotbar permanece desenhada com o menu aberto, mas seus cliques ficam desabilitados enquanto o modal está ativo. O menu é desenhado depois da hotbar e o tooltip depois de ambos.

### Layout confirmado

- Hotbar inalterada: 12 slots de 22×22, gap 2, grade de 286×22 em `x=97`, `y=218`; barra em `(93, 214, 294, 30)`.
- Menu: 12 slots de 32×32, 4 colunas, gap 4 e padding 8; grade em `(170, 83, 140, 104)` e painel em `(162, 75, 156, 120)` na resolução interna 480×270.
- O painel do menu termina em `y=195`, acima da hotbar em `y=214`; não há sobreposição. O tooltip é posicionado a partir do ponteiro com offset `(8,8)` e clamp à tela interna.

### Testes automatizados

- **511 testes aprovados** em Debug e em Release, zero falhas e zero skips; eram 491 após a 16C, portanto **20 casos novos**.
- Cobertura nova: layout do menu; abertura no primeiro slot; reset da seleção do menu; preservação da hotbar; clique em slots, gaps e padding; navegação com clamp sem atravessar linhas; hover exclusivo da superfície ativa; `TooltipIndex`; cliques da hotbar bloqueados com o menu aberto; consumo do painel do menu; painel fechado e cliques fora do painel; tooltip com posição normal, inversão e clamp nas bordas; binding `I`; classificação da barreira; e ações novas liberadas no roteiro do perfil.
- Os testes continuam puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Verificação automatizada e gráfica

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- CLI `--validate-content src/CCChaos.Game`, CLI sem caminho na saída compilada Debug e CLI sem caminho na saída compilada Release: **0 erros, 0 avisos**, código 0.
- Smoke `--frames 180`, com save isolado: **242 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte.
- Perfil Release `--profile 1800`, com save isolado, executado sozinho: **1.849 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Por cenário: diálogo 182/181 (FPS 59,70), caminhada 324/313 (FPS 58,23; 111.000 bytes transitórios de update), colisão 82/82 (FPS 59,75) e câmera 81/80 (FPS 59,11; 55.472 bytes transitórios de update). Não houve execução descartada por throttling nesta etapa.
- O perfil não abre o menu nem exibe tooltip; a prova de **0 bytes de draw** cobre somente os quatro cenários instrumentados e não representa zero alocação universal.
- 1000 ciclos de cena Release, com save isolado: **1.078 updates / 966 frames**, 1000 transições concluídas, recursos ativos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.800 e 2.669.936 bytes. Os intervalos incluíram stalls do ambiente e não são uma medição de desempenho.

### Checklist manual da 16D (pendente)

1. **Abrir e fechar:** `I` abre o menu no primeiro slot e `I` novamente fecha; reabrir deve voltar ao primeiro slot e preservar a seleção anterior da hotbar.
2. **Exclusão com diálogo:** com o menu aberto, `E`/`Enter` não deve abrir diálogo; com diálogo aberto, `I` não deve abrir o menu.
3. **Esc:** com o menu aberto, `Esc` fecha o menu e não encerra o jogo; após liberar `Esc`, uma nova pressão deve encerrar normalmente.
4. **Navegação:** setas/WASD movem a seleção; o horizontal não cruza linhas; o vertical preserva a coluna; as bordas param por clamp; gaps não recebem seleção nem tooltip.
5. **Tooltip:** passar o ponteiro sobre slots da hotbar com o menu fechado e sobre slots do menu com ele aberto deve mostrar rótulo e quantidade; nas bordas direita/inferior o tooltip deve inverter ou deslocar sem ultrapassar a tela interna; clicar sobre o tooltip não deve selecionar nem inspecionar.
6. **Consumo:** clicar em slot, gap ou padding do menu não deve alcançar o mundo; a hotbar continua visível e consome cliques, mas não muda de seleção; clicar fora do painel não deve ser consumido pelo menu e a jogabilidade permanece suspensa pelo gate.
7. **Resize/F2/letterbox:** alternar escala inteira/ajustada e redimensionar a janela; menu, hotbar e tooltip devem permanecer alinhados, e os cliques devem acertar os slots após o frame de atualização do layout.
8. **Rebuild/load:** fechar o menu, carregar um save válido com F9 e confirmar que o menu continua fechado e a hotbar volta ao primeiro slot; um load ausente ou inválido não deve descartar a seleção corrente. Rebuilds de cena devem manter o menu fechado.

### Limitações da 16D

- As entradas continuam demonstrativas e não representam inventário, itens ou equipamento reais.
- O perfil não cobre menu nem tooltip; não há medição de alocação de draw para esses caminhos.
- A checklist manual acima não foi executada pelo agente; os resultados desta seção são automatizados.
- README, ARCHITECTURE e GAME_DEVELOPMENT_GUIDE ainda não foram atualizados para menu e tooltip; a consolidação documental pertence à 16E.
- As seções antigas do `PROGRESS.md` continuam preservadas sem correção, conforme instrução.
- Nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 16D está concluída e verificada automaticamente; a 16E não foi iniciada.

## Fase 16C — Hotbar de acesso rápido — 15/11/2026

A 16C entrega a hotbar fim a fim: estado transitório, bindings, consumo de ponteiro, seleção por clique, desenho no passe de UI e testes puros. O menu, o tooltip, o predicado modal e `ToggleMenu` permanecem fora desta etapa, conforme D058.

### Implementado na 16C

- `DemoUiPointer` extrai as regras de `DemoGame.IsMouseInputConsumedByUi` para uma função pura, sem `Game`/`GraphicsDevice`. O comportamento anterior foi preservado: diálogo aberto consome, falha de `TryWindowToInternal` consome, cabeçalho consome com altura 68 ou 180 conforme diagnósticos e o rodapé consome somente com cena ativa.
- A hotbar é uma região adicional de consumo: a barra inteira, incluindo slots, gaps e padding, não deixa o clique alcançar o mundo. Somente um ponteiro sobre um slot seleciona.
- `DemoUiState` é um estado coeso, pertencente a `DemoGame`, transitório e sem recursos gráficos. Mantém `SlotSelection` com `Wrap`, as 12 entradas de apresentação, o índice de hover e a barra. A seleção sobrevive à troca de área e `ResetHotbar` é chamado somente no caminho de load bem-sucedido.
- `DemoHotbarContent` é o tipo demo claramente marcado que concentra os 12 rótulos neutros em pt-BR e as quantidades pré-formatadas. Essa é a exceção aprovada em D058 até existirem itens reais; não há inventário, item persistente ou schema de save novo.
- `HotbarPrevious` = `Q` e `HotbarNext` = `R` foram adicionados no fim de `DemoAction` e em `settings.json`. `DemoConfiguration.Read` já exige binding para toda ação da enumeração e agora é coberto por testes específicos para as duas ações novas.
- `DemoGameplayBarrier` classifica explicitamente todas as ações entre “segura a barreira” e “excluída”. `AnyGameplayActionHeld` passou a percorrer essa classificação, eliminando a omissão silenciosa. Q/R seguram a barreira; F2/F3 e as ações de áudio continuam explicitamente excluídas.
- `DemoPerformanceRun` continua com máscara `ulong`; as ações novas cabem nos 64 bits, não foram adicionadas ao roteiro do perfil e permanecem liberadas. Um teste verifica o tipo da máscara, a faixa dos valores e a ausência de Q/R no script.
- `SlotGridLayout.Bounds` foi adicionado como propriedade pura e coberta por testes. `SlotSelection` continua sendo uma classe; um teste impede regressão para holder de struct mutável.
- `DemoHotbarView` desenha a barra no passe de UI com o mesmo `SlotGridLayout` usado na hit testing. Usa somente o pixel branco e a fonte existentes, com borda de seleção, tint de hover, rótulo e quantidade; não cria `Texture2D`, `SpriteFont`, render target, asset ou textura de cena.

### Layout confirmado

- 12 slots de 22×22, gap 2, `y=218` na resolução interna 480×270.
- Grade de 286×22 centralizada em `x=97`; barra com padding de 4 px em `(93, 214, 294, 30)`.
- A barra termina em `y=244`, acima do rodapé real em `y=248`; não há sobreposição.
- O diálogo ocupa uma região que se sobrepõe à hotbar, mas a hotbar não é desenhada enquanto o diálogo está aberto.

### Entradas da demonstração

As 12 entradas são apenas de apresentação: `Pedr/12`, `Made/3`, `Fibr/1`, `Seme/8`, `Água/24`, `Pão/5`, `Erva/2`, `Argi/16`, `Carv/7`, `Cogu/4`, `Ferr/1` e `Mapa/9`. Os rótulos têm no máximo quatro caracteres para caberem no slot; as quantidades já são strings formatadas. Nenhuma entrada é item real, equipamento ou estado salvo.

### Testes automatizados

- **491 testes aprovados** em Debug e em Release, zero falhas e zero skips; eram 464 antes da 16C, portanto **27 casos novos**.
- Cobertura nova: função de consumo com diálogo, letterbox, falha de conversão, cabeçalho com/sem diagnósticos e rodapé; hotbar em slots/gaps/padding; `Bounds`; seleção com `Wrap`; hover; clique que consome sem selecionar; reset; bindings Q/R; allow-list de teclas compartilhadas; classificação de todas as ações da barreira; máscara do perfil e Q/R liberadas no roteiro.
- Os testes não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Verificação automatizada e gráfica

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- CLI `--validate-content src/CCChaos.Game` e CLI sem caminho (saída compilada): **0 erros, 0 avisos**, código 0 em ambas.
- Smoke `--frames 180`, com save isolado: **264 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte. Os intervalos registrados mostraram 0/0 bytes de alocação em update/draw e FPS entre 58,1 e 60,2; a contagem de updates acima dos frames acompanha o catch-up do passo fixo e não representa trabalho de UI por frame.
- Perfil Release `--profile 1800`, com save isolado: a primeira execução foi **descartada por throttling** — os cenários registraram 5,6–11,2 FPS, p95 de aproximadamente 1 s e apenas 49–176 draws por cenário, sem valor probatório. A repetição sozinha terminou com **1.821 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0, recursos de cena 0/0/0 após o descarte e draw **0 bytes nos quatro cenários**. O cenário de diálogo manteve a hotbar oculta; caminhada, colisão e câmera a mantiveram visível.
- Perfil válido, por cenário: diálogo 182/182 (FPS 59,84; draw 0), caminhada 324/320 (FPS 59,41; draw 0; update com 111.000 bytes transitórios), colisão 82/80 (FPS 58,70; draw 0) e câmera 81/81 (FPS 59,74; draw 0; update com 55.472 bytes transitórios). A execução descartada foi mantida no registro acima para transparência; não houve throttle na repetição válida.
- O perfil não representa zero alocação universal: as alocações de update em caminhada/câmera já pertencem aos caminhos de navegação/cena, não à UI. A prova de alocação do draw é específica dos quatro cenários instrumentados.
- 1000 ciclos de cena Release, com save isolado: **1.065 updates / 1.052 frames**, 1000 transições concluídas, recursos ativos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.592 e 2.665.168 bytes. Os ciclos não são a prova de alocação do perfil; os logs de intervalo podem incluir reconstrução de cena.

### Checklist manual da 16C (pendente)

1. **Posição:** confirmar a hotbar centralizada, com 12 slots de 22×22 e gap 2, acima do rodapé e sem cobrir o cabeçalho.
2. **Q/R com wrap:** o primeiro slot começa selecionado; `Q` vai para o último e `R` retorna ao primeiro; manter a tecla não deve repetir a cada frame, pois a ação é de borda.
3. **Seleção por clique:** clicar em um slot deve mover a borda de seleção e aplicar o tint de hover sem executar ação de mundo.
4. **Clique na barra não inspeciona o mundo:** clicar em slot, gap ou padding não deve alterar o texto de alvo inspecionado; clicar fora da barra deve continuar inspecionando normalmente.
5. **Oculta no diálogo:** abrir conversa com `E`/`Enter`; a hotbar deve desaparecer. Fechar o diálogo deve revelar a hotbar com a seleção anterior.
6. **F2 e resize:** alternar escala inteira/ajustada e redimensionar a janela; a hotbar deve permanecer alinhada e os cliques devem continuar corretos após o frame de atualização do layout.
7. **Letterbox:** clicar nas barras pretas não deve selecionar nem inspecionar; clicar em um slot visível deve selecionar o slot correto.
8. **Seleção após Tab:** trocar de área com `Tab`; a seleção da hotbar deve permanecer.
9. **Seleção após F9:** carregar um save válido; a seleção deve voltar ao primeiro slot. Um load ausente/inválido não deve descartar a seleção corrente.

Essa checklist não foi executada pelo agente nesta etapa; os resultados acima são automatizados.

### Deferido para a 16D

- Menu modal, `ToggleMenu` = `I`, predicado único `dialogue.IsOpen || menu.IsOpen`, tooltip e prioridade do `Esc`.
- Testes puros de transições do menu, navegação 2D sem atravessar linhas, `Clamp`, tooltip com clamp nas bordas, binding `I` e consumo dos painéis do menu.
- Checklist manual da 16D: `I` abre/fecha, menu e diálogo mutuamente exclusivos, `Esc` fecha o menu antes de sair, navegação não cruza linhas, tooltip não ultrapassa bordas, clique fora do painel, resize/F2/letterbox e F9 fecha/reseta o menu.

### Limitações da 16C

- As entradas são demonstrativas e não representam inventário, itens ou equipamento reais; não há slots desabilitados.
- A hotbar não tem tooltip; o tooltip continua na 16D.
- O atraso de um frame entre Update e Draw após resize/F2 permanece documentado, mas não foi alterado nesta etapa.
- README, ARCHITECTURE e GAME_DEVELOPMENT_GUIDE ainda não foram atualizados para a hotbar; a consolidação documental pertence à 16E.
- As seções antigas do `PROGRESS.md` continuam preservadas sem correção, conforme instrução.
- Nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 16C está concluída e verificada automaticamente; a 16D não foi iniciada.

## Fase 16B — Geometria e seleção puras de slots — 15/11/2026

A 16B implementa a fundação pura da UI de apresentação da Fase 16: geometria de grade de slots e seleção linear, sem conteúdo, input, renderização, `Game`/`GraphicsDevice`, assets ou schema de save. A integração com a demo permanece nas etapas 16C–16E.

### Implementado na 16B

- `CCChaos.Engine.UI.SlotGridLayout` define origem, tamanho do slot, gap, colunas e contagem; calcula linhas e expõe `GetBounds`/`TryGetBounds`. A construção valida dimensões, gap, colunas, contagem e limites de `Rectangle`, falhando rápido em argumentos inválidos.
- `SlotGridLayout.TryHitTest` rejeita pontos fora da grade, gaps e células vazias da última linha; `HitTest` retorna `-1` quando nenhum slot é atingido. As bordas esquerda/topo são inclusivas e direita/baixo são exclusivas. Não há alocação por chamada nem acesso fora da contagem.
- `CCChaos.Engine.UI.SlotSelection` mantém contagem e índice, oferece seleção direta validada e movimento por `Clamp` ou `Wrap` por meio de `SlotSelectionPolicy`. Contagem zero usa índice `-1`; pedidos inválidos preservam a seleção; deltas extremos usam aritmética larga.
- **22 casos novos** de testes puros cobrem layout vazio, um slot, múltiplas linhas, bounds, bordas, gaps, última linha parcial, ponteiros dentro/fora, composição com `PresentationLayout.TryWindowToInternal` nos modos inteiro e ajustado com rejeição de letterbox, layout antigo, seleção vazia/única/múltipla, seleção direta válida/inválida, `Clamp`, `Wrap`, deltas extremos e políticas inválidas.
- D056 registra que o Plano 3.0 é externo e que a especificação da Fase 16 é a autoridade de escopo; D057 registra a arquitetura e as políticas aprovadas. Nenhum arquivo de `DemoGame`, `DemoScene`, `settings.json`, `DemoAction`, assets, rendering ou save foi alterado.

### Verificação da 16B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **464 aprovados** em cada configuração, zero falhas e zero skips.
- CLI `--validate-content` com a raiz de origem `src/CCChaos.Game`: **0 erros, 0 avisos**, código 0.
- CLI sem caminho, usando a saída compilada: **0 erros, 0 avisos**, código 0.
- Nenhuma execução gráfica foi necessária nesta etapa: a 16B não alterou `DemoGame`, `DemoScene`, rendering, assets ou input de runtime. Smoke, `--scene-cycles` e `--profile` não foram executados e não são usados como evidência da 16B.
- Os testes não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Limites da 16B

- `DemoUiState`, bindings, gate modal, desenho de hotbar/menu/tooltip e consumo de ponteiro continuam para 16C–16E.
- `SlotSelection` é linear; a navegação 2D do menu deve ser mapeada pelo jogo usando `SlotGridLayout.Columns`, sem antecipar essa integração na engine.
- Não há slots desabilitados, conteúdo de slot, tooltip, ícones novos ou persistência de seleção. A seleção é estado transitório por decisão D057.
- O atraso de um frame entre Update e Draw após resize/F2 está documentado por teste, mas não foi corrigido nesta etapa.
- Não há checagem global de teclas duplicadas; os novos bindings de 16C deverão ser testados contra os existentes.
- Não há prova visual nem alegação de desempenho da UI; a 16B não mede caminhos gráficos.

### Achados para a 16C

- `DemoGame.IsMouseInputConsumedByUi` já consome cliques no diálogo, no cabeçalho e no rodapé, e rejeita conversões fora da área interna. A 16C deve estender esse ponto central para slots e painéis do menu, mantendo tooltips não interativos.
- `DemoGame` usa hoje `_dialogue.IsOpen` como `modalActive`; a 16C deve trocar pelo predicado único `dialogue.IsOpen || menu.IsOpen` e revisar `AnyGameplayActionHeld` para as novas ações.
- `DemoPerformanceRun` usa uma máscara de 19 bits e um script de perfil; novos valores de `DemoAction` no fim do enum exigem revisão para não quebrar `--profile` ou `--scene-cycles`.

**Encerramento:** a 16B está concluída e verificada automaticamente. A 16C não foi iniciada; nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

## Fase 15 aceita e tagueada — 15/11/2026

O proprietário declarou a Fase 15 concluída e autorizou explicitamente a criação da tag anotada `phase-15`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos e a inspeção visual continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 15B–15D, a regressão 15E e os documentos atualizados; a tag `phase-15` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **442 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos**, código 0, na raiz de origem e na saída compilada.
- Smoke `--frames 180`: **237 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0.
- Os 1000 ciclos de cena e o perfil Release de 1800 frames estão registrados na seção 15E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 15E — Regressão final e documentação — 14/11/2026

A 15E revalidou a solução completa com a validação de conteúdo e a CLI da Fase 15 ativas e encerrou a documentação da fase. Nenhum código de produção, asset, configuração de build, dependência ou schema de save foi alterado nesta etapa. README, arquitetura e guia passaram a documentar o validador headless, a CLI e seus limites.

### Documentação da 15E

- `README.md`: estado da Fase 15 na época (pendente de aceite), **442 testes**, comandos `--validate-content` e seção de validação de conteúdo.
- `docs/ARCHITECTURE.md`: ownership da validação no jogo, semântica compartilhada com o runtime, fluxo do relatório, contrato da CLI e limites.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: metadados da 15E, **442 testes em 33 arquivos**, status, comandos, seção 17.9 e referências da regressão 15E.
- `docs/DECISIONS.md`: D054 registra o encerramento da 15E e a pendência de aceite.
- Referências históricas da 14E mantêm **359 testes**; apenas o estado atual da suíte foi atualizado para **442**.

### Verificação da 15E

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **442 aprovados** em cada configuração, zero falhas e zero skips.
- CLI `--validate-content` com a raiz de origem `src/CCChaos.Game`: **0 erros, 0 avisos**, código 0.
- CLI sem caminho, usando a saída compilada: **0 erros, 0 avisos**, código 0.
- Smoke Debug `--frames 180 --save-directory /tmp/opencode/ccchaos-phase15-15e-smoke-save`: encerramento normal com **237 updates / 180 frames**, código 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- `--scene-cycles 1000` Release: **1.065 updates / 1.055 frames**, código 0, recursos 0/0/0 no descarte e heap observado de **2.556.936 a 2.561.848 bytes**.
- `--profile 1800` Release: encerramento normal com **1.825 updates / 1.800 frames**, código 0, recursos 0/0/0, GC 0/0/0 e `inactiveUpdates=0`. O draw mediu **0 bytes nos quatro cenários**; o update mediu **0/111.000/0/55.472 bytes** em diálogo/caminhada/colisão/câmera, compatíveis com arrays transitórios do BFS ao replanejar. `managedBytes=5.011.944` e `workingSetBytes=134.184.960`.
- A execução de perfil completou sem throttling problemático. Não há alegação de zero alocação universal nem garantia para conteúdos ou máquinas futuras.

### Limites da 15E

- F5/F9 interativos, inspeção visual e aceite manual não foram executados pelo agente.
- A CLI não valida assets fixos no código, o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG, o caminho `image` do tileset, glifos ou paginação de diálogo.
- Não há integração de CI, saída legível por máquina ou teste de pixels/áudio.
- Na época da 15E, a Fase 15 permanecia implementada e verificada automaticamente, mas **não havia sido aceita formalmente**. Nenhuma tag `phase-15` foi criada naquela etapa e nada foi enviado ao remoto.

**Encerramento:** a 15E está concluída. A Fase 15 parou aqui para revisão e aceite do proprietário; o aceite posterior e a tag `phase-15` estão registrados no topo.

## Fase 15D — CLI de validação de conteúdo — 14/11/2026

A 15D expõe o núcleo headless da 15C como uma entrada de linha de comando, sem abrir janela nem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. A validação continua sendo a mesma função usada pelos testes; a CLI apenas seleciona a raiz, imprime o relatório e traduz o resultado em código de saída.

### Implementado na 15D

- `ContentValidationCommand.Run(contentRoot, output, error)` executa `ContentValidator.Validate`, escreve o relatório, retorna `0` quando não há erros e `1` quando há erros de conteúdo. Avisos não fazem a validação falhar.
- `Program` reconhece `--validate-content` antes de carregar a configuração ou inicializar `DemoGame`. Sem caminho, a raiz é `AppContext.BaseDirectory`; com um argumento, a raiz informada é repassada ao validador. Caminhos relativos e absolutos são aceitos; a normalização e as regras de contenção de assets continuam no validador.
- Códigos de saída: `0` para conteúdo válido, `1` para erros de conteúdo e `2` para uso inválido da CLI. Os modos existentes (`--frames`, `--scene-cycles`, `--profile`, `--save-directory`) preservam seus códigos e comportamento.
- `--validate-content` não pode ser combinado com os modos existentes. Argumentos extras ou um caminho iniciado por `--` exibem o uso e retornam `2`.
- Diagnósticos e resumo são escritos em stdout no mesmo formato do relatório da 15B/15C; quando há erros, uma linha concisa também é escrita em stderr.
- Não foram adicionadas dependências, entradas do MGCB, assets, alterações de schema de save ou APIs públicas.

### Verificação da 15D

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **442 aprovados** em cada configuração, zero falhas e zero skips. Os **3 casos novos** cobrem sucesso com resumo, falha com diagnósticos e rejeição de raiz em branco.
- CLI com a raiz de origem `src/CCChaos.Game`: **0**, com `0 erros, 0 avisos`.
- CLI sem caminho, usando a saída compilada: **0**, com `0 erros, 0 avisos`.
- CLI com uma raiz vazia: **1**, com diagnóstico `Data` e mensagem de falha.
- CLI com argumento extra: **2**, com o texto de uso.
- Smoke Debug `--frames 180 --save-directory /tmp/opencode/ccchaos-phase15-15d-save`: encerramento normal com **185 updates / 180 frames**, saída 0 e recursos de cena 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- Os testes permanecem puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`; a CLI é exercitada sem inicializar gráficos.

### Limites da 15D

- Não há integração em build/CI, saída legível por máquina ou tratamento diferenciado para avisos; a CLI usa o relatório textual existente.
- Permanecem fora do escopo as limitações herdadas da 15C: assets fixos no código, manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG e caminho `image` do tileset.
- `README.md` e `docs/GAME_DEVELOPMENT_GUIDE.md` ainda não documentam a CLI; a atualização final pertence à 15E.
- F5/F9 interativos e inspeção visual não foram executados. Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 15D está implementada e verificada automaticamente. A 15E depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 15C — Referências semânticas e existência de assets — 14/11/2026

A 15C estende a validação headless da 15B com referências cruzadas entre mapas, diálogos e assets, sem CLI e sem código de saída. A interpretação semântica dos objetos de mapa foi extraída de `MapAssets` para que validação e runtime compartilhem a mesma fonte. Nenhuma dependência, entrada do MGCB, asset, schema de save ou API pública existente foi alterada.

### Implementado na 15C

- `MapAssets.Definition.Read` concentra a leitura e a validação dos objetos visíveis do mapa: spawns, transições, NPCs e props. `MapAssets.Load` passou a chamar essa definição depois de carregar as texturas, preservando a ordem de erro do runtime, e `MapAssets.ValidateLinks` usa a mesma semântica de vínculos.
- `MapAssets.Definition.FindLinkErrors` reúne os vínculos entre mapas: `mapId` único, `initialSpawn` presente em todos os mapas, `entityId` globalmente único e diferente de `player`, `targetMap` registrado em `mapFiles` e `targetSpawn` existente no destino. O runtime continua lançando o primeiro erro formatado; a validação acumula todos.
- A validação semântica reutiliza as regras reais de spawn obstruído ou sobreposto a gatilho, retângulo de transição, alinhamento e corredor de patrulha de NPC, footprint sólido e área visual de prop, além da correspondência entre `tileSize` do mapa e `settings.json`.
- Referências de textura declaradas em dados são verificadas em `Content/`: `textureAsset` de `props.json`, `textureAsset` de `player-animation.json` e `contentAsset` de cada tileset. O asset pode existir como fonte (`.png`, `.jpg`, `.jpeg`, `.bmp`, `.tga`, `.dds`) ou como `.xnb`. Caminhos absolutos ou com travessia são rejeitados. Se `Content/` não existir e houver referências, um único erro `Content` é emitido em vez de repetir o problema por asset.
- Para PNGs de origem, as dimensões são lidas diretamente do cabeçalho IHDR, sem `GraphicsDevice` ou `ContentManager`. A validação confronta a geometria real dos quadros e os frames usados pelos clipes de `player-animation.json`, os recortes de `props.json` e as dimensões declaradas pelo atlas de cada tileset.
- NPCs com `dialogueId` são conferidos contra os ids de `Data/dialogue.json`. A validação de forma e unicidade dos diálogos permanece independente; a checagem de referência depende apenas da leitura bem-sucedida dos mapas e das definições de props/player.
- A extração semântica dos mapas é adiada quando `props.json` ou `player-animation.json` falham, evitando cascatas. As checagens de vínculo entre mapas só rodam quando todos os mapas listados foram lidos e têm o `tileSize` esperado.

### Verificação da 15C

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **439 aprovados** em cada configuração, zero falhas e zero skips. Os **23 casos novos** incluem 22 testes do validador e 1 teste direto de extração semântica de mapa sem gráficos.
- O conteúdo atual passa com **0 erros e 0 avisos**.
- Smoke Debug `--frames 180 --save-directory /tmp/ccchaos-phase15-15c-save`: encerramento normal com **214 updates / 180 frames**, saída 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160 bytes no update e 154.776 no draw; os intervalos posteriores observados registraram 0/0. Não há alegação de zero alocação universal.
- Os testes permanecem puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`. O smoke confirma que o carregamento de mapas continua funcionando após a extração.

### Limites da 15C

- Apenas texturas referenciadas por dados são verificadas. Fontes e sons carregados diretamente pelo código (`Fonts/Diagnostics`, `Audio/Music` e `Audio/Interact`) continuam fora do escopo, assim como a validação do manifesto `.mgcb`.
- Assets disponíveis somente como `.xnb` são aceitos, mas suas dimensões não são inspecionadas; a checagem de dimensão exige um PNG de origem. Formatos de origem diferentes de PNG são aceitos sem leitura de dimensões.
- O caminho `image` do tileset não é validado; a verificação usa `contentAsset` e confronta `imagewidth`/`imageheight` declarados com o PNG correspondente quando disponível.
- Cobertura de glifos, paginação de diálogo e validação de fonte continuam no runtime. Não há CLI `--validate-content`, código de saída dedicado, integração de build ou relatório público de validação.
- F5/F9 interativos, inspeção visual e as etapas 15D–15E não foram executados. Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 15C está implementada e verificada automaticamente. A 15D depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 15B — Núcleo de validação estrutural headless — 14/11/2026

A 15B implementa o núcleo de diagnóstico e a validação estrutural de conteúdo sem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. A CLI `--validate-content`, o mapeamento de códigos de saída e as referências cruzadas semânticas continuam fora desta etapa. O runtime preserva os mesmos carregadores e o mesmo comportamento; as partes puras foram extraídas para que a validação e o carregamento compartilhem uma única semântica.

### Implementado na 15B

- `CCChaos.Game.ContentValidation` contém `ContentDiagnostic`, `ContentValidationReport` e `ContentValidator`. O relatório separa `erro` e `aviso`, expõe `HasErrors` e ordena os diagnósticos por caminho, localização, nome, mensagem e requisito em ordem ordinal determinística.
- `ContentValidator.Validate(contentRoot)` valida `Data/settings.json`, `Data/props.json`, `Data/player-animation.json`, `Data/dialogue.json` e somente os mapas listados em `mapFiles`. Um `settings.json` inválido não dispara validação de mapas, evitando cascatas; os demais JSON são validados independentemente.
- Caminhos de mapa precisam ser relativos, sem `.`/`..` e contidos em `Data/`; violações são diagnosticadas sem abrir o arquivo. Mapas não listados são ignorados, como no runtime. A leitura de mapas reutiliza `TiledMapReader.Read(Stream, sourceName)`, sem um segundo parser Tiled.
- Diagnósticos usam caminhos relativos com `/`, localização opcional `linha N, byte M` (1-based a partir de `JsonException`) e mensagens em pt-BR com o detalhe da exceção quando aplicável. O conteúdo atual passa sem erros nem avisos.
- `SpriteSheet.ValidateFrameGeometry` foi extraído como helper público da engine e é usado pelo construtor de `SpriteSheet` e por `PlayerAssets.BuildClips`.
- `DemoConfiguration.Read(Stream)`, `PropAssets.ReadDocument(Stream)`/`BuildDefinitions(Definition, Point?)`, `PlayerAssets.ReadDocument(Stream)`/`BuildClips(Definition, int?)` e `DialogueCatalog.ReadDocument(Stream)`/`ValidateShape(Definition)` foram extraídos dos carregadores. `Load`/`LoadContent` continuam chamando esses mesmos caminhos.
- `BuildDefinitions` com `textureSize: null` valida dimensões, footprint e recortes não negativos, mas adia o limite real da textura. `BuildClips` com `frameCount: null` rejeita frames negativos, mas adia o limite do atlas. O runtime passa as dimensões reais da textura e `sheet.FrameCount`.
- `ValidateShape` valida id, falante e lista de falas sem medir glifos ou paginar; cobertura de fonte, quebra de linha e páginas continuam dependentes de `SpriteFont` no runtime.
- Nenhuma dependência, entrada do MGCB, asset, schema de save ou API pública existente foi alterada; o único acréscimo público é `SpriteSheet.ValidateFrameGeometry`.

### Verificação da 15B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **416 aprovados** em cada configuração, zero falhas e zero skips. Os **57 casos novos** cobrem a validação do conteúdo atual, ausência de `Data`/`settings.json`, JSON malformado com localização, erros independentes, determinismo, travessia de caminho, recursos Tiled não suportados, flags de GID, quantidade de GIDs, mapas não listados, campos opcionais, id de diálogo repetido, leitura sem alterar arquivos, ordenação do relatório e as extrações puras de props, animação, diálogo, configuração e geometria de `SpriteSheet`.
- Smoke Debug `--frames 180 --save-directory /tmp/ccchaos-phase15-15b-save`: encerramento normal com **189 updates / 180 frames**, saída 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0. Não há alegação de zero alocação universal.
- Os testes são puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`; o smoke confirma que o carregamento de runtime continua funcionando após as extrações. F5/F9 interativos, inspeção visual e a CLI de validação não foram executados nesta etapa.

### Limites da 15B

- Não há CLI, código de saída dedicado, integração de build ou relatório de validação para consumidores externos. O núcleo expõe `HasErrors`, `ErrorCount`, `WarningCount` e a coleção de diagnósticos, sem um contrato público de linha de comando.
- Validações semânticas e de existência cruzada ficam para a 15C: por exemplo, `contentAsset` de tileset, `targetMap`/`targetSpawn`, spawns, NPCs, props, ids de diálogo referenciados e alinhamento/colisão de objetos do mapa.
- O limite de recorte dos props e o limite de frames da animação só são verificados quando a textura real está disponível. Cobertura de glifos e paginação de diálogo continuam no runtime.
- Não foram alterados o schema de save, o clock, o scheduler, a navegação, a colisão, o MGCB ou os assets. As etapas 15C–15E não foram iniciadas e nenhuma tag `phase-15` foi criada.

**Encerramento:** a 15B está implementada e verificada automaticamente. A 15C depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 14 aceita e tagueada — 13/11/2026

O proprietário declarou a Fase 14 concluída e autorizou explicitamente a criação da tag anotada `phase-14`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos, a inspeção visual de desvios e a validação visual do marcador continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 14B–14D, a regressão 14E e os documentos atualizados; a tag `phase-14` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **359 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- Smoke `--frames 180`: 186 updates/180 frames, encerramento normal e recursos de cena 0/0/0.
- Os 1000 ciclos de cena e o perfil Release de 1800 frames estão registrados na seção 14E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 14E — Regressão automatizada e documentação final — 12/11/2026

A 14E revalidou a solução completa com a navegação da Fase 14 ativa e encerrou a documentação da fase. Nenhum código de produção, asset, configuração de build ou schema de save foi alterado nesta etapa. A Fase 14 permanece implementada e verificada automaticamente, sem aceite formal, sem tag `phase-14` e sem envio ao remoto.

### Verificação da 14E

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **359 aprovados** em cada configuração, zero falhas e zero skips.
- Smoke Debug `--frames 180` com diretório isolado: encerramento normal, **186 updates / 180 frames**, recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- `--scene-cycles 1000` Release: **1000 transições**, encerramento normal com **1.065 updates / 1.049 frames**, recursos 0/0/0 e heap observado de 2.081.784 a 2.561.752 bytes.
- `--profile 1800` Release: encerramento normal com **2.880 updates / 1.800 frames** e recursos 0/0/0. O draw mediu **0 bytes nos quatro cenários**; o update alocou arrays transitórios do BFS ao replanejar. `inactiveUpdates=342`; GC 1/0/0; `managedBytes=3.563.728`; `workingSetBytes=136.290.304`.

| Cenário | Updates/draws | Bytes update/draw | p95 frame (ms) | Máximo (ms) |
|---|---:|---:|---:|---:|
| Diálogo | 273/214 | 40/0 | 16,96 | 1.023,50 |
| Caminhada | 486/328 | 166.472/0 | 17,02 | 1.011,72 |
| Colisão | 82/42 | 0/0 | 33,53 | 1.001,45 |
| Câmera | 162/81 | 110.944/0 | 17,07 | 1.000,66 |

- A primeira tentativa de `--profile 1800` foi descartada: a janela ficou limitada a 1 FPS e o roteiro falhou com `O roteiro do perfil não produziu movimento livre.` A segunda execução completou, mas registrou stalls de cerca de 1 s nos máximos de frame. Os números acima são uma amostra desta máquina e não uma garantia de cadence.
- Não há alegação de zero alocação universal: a referência de 0 bytes vale para o draw e para o caminho estável; o replanejamento BFS aloca arrays transitórios no update.

### Documentação encerrada na 14E

- `README.md`: estado da Fase 14, 359 testes, navegação transitória, invalidação P/X e ressalva de alocações do perfil.
- `docs/ARCHITECTURE.md`: seção de navegação da Fase 14, semântica de restauração e limites de alocação.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: status 14E, API de navegação, comandos e referências de smoke/ciclos/perfil, matriz de limitações e não-promessas.
- `docs/PROGRESS.md` e `docs/DECISIONS.md`: este registro e a decisão D049.

### Checklist manual recomendada para o aceite da Fase 14

Esta checklist não foi executada pelo agente; ela permanece como regressão manual recomendada antes do aceite formal.

1. **Patrulha:** iniciar a demo e observar os greeters do Pátio e do Quarto entre os extremos autorados, com parada perto do jogador e retomada após a resposta. Os corredores atuais são retos por proteção da Fase 11; não espere desvios visuais no conteúdo existente.
2. **P/X:** colocar e remover props fora do corredor protegido; a cena não deve falhar nem deixar NPCs presos. Desvios e replanejamento são exercitados por testes que alteram a grade diretamente, sem enfraquecer a proteção.
3. **Diálogo e pausa:** abordar um NPC, abrir/fechar o diálogo e confirmar que ele não se move durante a resposta e que a barreira de input evita movimento residual.
4. **Save/load e transições:** executar F5/F9 e Tab/portal; a posição do NPC e a rota são transitórias, o save continua na versão 1 e nenhum campo de navegação deve aparecer no JSON.
5. **Regressão visual:** conferir F2/F3/F4, resize, colisão do jogador, targeting do mouse, props/ordenação, áudio, HUD e encerramento com recursos 0/0/0.
6. **Diagnóstico:** esperar alocações transitórias no update quando o BFS replanejar; zero bytes no draw não implica zero no update.

**Encerramento:** a 14E está concluída como regressão e documentação final da fase. A Fase 14 está implementada e verificada automaticamente, mas não foi aceita nem tagueada; a tag `phase-14` não foi criada e nada foi enviado ao remoto. O aceite e a tag dependem de autorização explícita do proprietário.

## Fase 14D implementada — 12/11/2026

A 14D integra a navegação em grade ao patrulhamento dos NPCs. A cena passa a fornecer o `DynamicObstacleGrid`, valida o próximo waypoint antes do movimento e invalida as rotas após P/X. A tag `phase-14` não foi criada e a 14E não foi iniciada.

### Implementado na 14D

- `NpcPatrolNavigator` (jogo): compõe `GridPathfinder`, `GridPathFollower`, `TileCollision` e a fonte de colisão recebida. Planeja sob demanda para o extremo atual da patrulha, valida a célula do próximo waypoint antes de mover e aplica no máximo um segmento cardinal por atualização. Não mantém mapa de colisão paralelo nem altera `DynamicObstacleGrid`.
- `DemoNpc`: substitui o avanço horizontal direto pelo navegador, mantém a pausa para interação/resposta e expõe `InvalidateNavigation`. O snapshot continua sendo somente `EntityState` + `InteractionCount`; rota, orientação e temporizadores são transitórios.
- `DemoScene`: passa `_collisionGrid` aos NPCs e invalida todas as rotas após colocação (P) ou remoção (X) bem-sucedida. A validação de colocação continua rejeitando interseção com a AABB atual do NPC e com o corredor reto de patrulha.
- `NpcPlacementProtection`: extrai a checagem da Fase 11 para uma função pura, preservando exatamente a área protegida e permitindo regressão sem instanciar `Game`/`GraphicsDevice`.
- `MapAssets`: exige origem e `patrolDistance` alinhadas à grade de tiles para que os extremos da patrulha sejam células exatas. Os mapas atuais já satisfazem a condição.
- Save: nenhum campo ou versão foi alterado. Um teste verifica que o JSON de `DemoNpc.State` continua expondo apenas `entity` e `interactionCount`, e que `EntityState` continua com `id`, `x` e `y`.

### Verificação da 14D

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **359 aprovados** em cada configuração, zero falhas e zero skips. Os **38 casos novos** cobrem patrulha reta e reversão, desvio BFS sem diagonais, limite de um segmento por atualização, validação do próximo waypoint, invalidação P/X com adição e remoção, destinos inalcançável/sólido, alinhamento a partir de posição fora do canto do tile, AABB atual bloqueada, determinismo, tamanho de tile configurado, proteção do corredor e schema do save.
- Smoke automatizado `--frames 180` com diretório de save isolado: encerramento normal, **213 updates / 180 frames**, recursos de cena descartados 0/0/0. O intervalo final registrou 0/0 bytes em update/draw, mas o BFS aloca arrays transitórios ao replanejar; não há alegação de zero alocação universal.
- Não foram executados F5/F9 interativos, conferência visual de desvios ou validação manual. Os greeters atuais têm corredor reto de um tile e a proteção da Fase 11 impede P/X dentro dele; por isso o caminho visível da demo continua reto. O replanejamento é exercitado pelos testes com mudanças diretas na grade, sem enfraquecer a proteção.

**Encerramento:** a 14D está implementada e verificada automaticamente. A 14E (regressão completa e documentação final da fase) não foi iniciada; nenhuma tag `phase-14` foi criada e nada foi enviado ao remoto.

## Fase 14C implementada — 12/11/2026

A 14C adiciona somente o seguimento puro de rotas na engine. A integração com `DemoNpc`/`DemoScene`, a validação de colisão durante o movimento e a invalidação por mudanças P/X continuam fora desta etapa.

- `CCChaos.Engine.Navigation.GridPathFollower` copia waypoints ortogonalmente adjacentes e os converte para pixels usando o tamanho de tile configurado. A posição é interpretada como canto superior esquerdo de uma pegada de 1×1 tile.
- `Advance(position, maxDistance)` percorre a rota em um eixo por segmento, consome waypoints ao alcançá-los exatamente e nunca ultrapassa o destino final. O resultado informa posição, movimento total, direção do último eixo, se algum waypoint foi alcançado e se a rota terminou.
- A rota é copiada na construção, então mutações no array original não alteram o seguidor. Waypoints diagonais, repetidos ou com saltos são rejeitados. Posição fora ou além do segmento cardinal atual gera `InvalidOperationException`; distância ou posição não finita/negativa é rejeitada.
- O seguidor não consulta colisão e não decide replanejamento. O chamador deve validar a fonte de colisão e limitar o avanço ao segmento atual antes de aplicar o movimento.

### Verificação da 14C

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **321 aprovados** em cada configuração, zero falhas e zero skips. Os 23 casos novos cobrem rota vazia, avanço parcial, consumo de múltiplos waypoints, curvas, tamanho de tile configurado, quatro direções, entrada inválida, posição fora ou além do segmento, cópia defensiva e estado restante.
- Os testes são puros e não criam `Game`, `GraphicsDevice` ou `SpriteBatch`. Smoke gráfico, perfil, F5/F9 e conferência manual não foram executados nesta etapa porque o seguidor ainda não está integrado ao loop do jogo; não há alegação de zero alocações universais.

**Encerramento:** a 14C está implementada e verificada automaticamente. A integração com NPCs, a validação de colisão no movimento e o replanejamento por P/X pertencem à 14D e não foram iniciados.

## Fase 14B implementada — 12/11/2026

A auditoria 14A foi concluída e aprovada sem alterações de código. A 14B adiciona somente a busca de caminho determinística na engine; não inicia a 14C e não cria a tag `phase-14`.

- `CCChaos.Engine.Navigation.GridPathfinder` executa BFS em quatro direções sobre `ICollisionSource`, com ordem fixa de vizinhos: norte, leste, sul e oeste. Não há diagonais nem cache de traversabilidade entre buscas.
- O resultado usa `GridPathStatus` (`Found`, `AlreadyAtDestination`, `Unreachable`, `InvalidStart`, `InvalidDestination`) e `Point[]` de waypoints. Em `Found`, os pontos começam no primeiro passo após a origem e terminam no destino; falhas retornam waypoints vazios, sem rota parcial.
- A expansão é limitada pelo número de células da grade. Arrays de visitados, pais e fila são transitórios e pertencem a cada busca; obstruções são consultadas na fonte no momento da busca.
- A sobrecarga com pegada aceita somente 1×1 tile; dimensões diferentes são rejeitadas com `NotSupportedException`, e dimensões não positivas com `ArgumentOutOfRangeException`.
- Nenhuma alteração foi feita em `DemoNpc`, `DemoScene`, `DynamicObstacleGrid`, `TileCollision`, `DemoSaveData`, assets ou schema de save. O estado de navegação continua transitório e não foi integrado ao jogo.

### Verificação da 14B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **298 aprovados** em cada configuração, zero falhas e zero skips. Os 15 testes novos cobrem caminhos retos, desvio de parede, rotas equivalentes com ordem fixa, origem/destino bloqueados ou fora dos limites, destino inalcançável sem rota parcial, corredor de um tile, inserção/remoção dinâmica, bloqueadores independentes, pegada não suportada, determinismo e preservação do estado de colisão.
- Os testes são puros e não criam `Game`, `GraphicsDevice` ou `SpriteBatch`. Smoke gráfico, perfil, F5/F9 e conferência manual não foram executados nesta etapa porque a pathfinding ainda não está integrada ao loop do jogo; não há alegação de zero alocações universais.

**Encerramento:** a 14B está implementada e verificada automaticamente. A integração com NPCs, o seguimento de rota e a invalidação dinâmica pertencem às etapas seguintes e não foram iniciados.

## Fase 13 aceita e tagueada — 12/11/2026

O proprietário declarou a Fase 13 concluída e autorizou explicitamente a criação da tag anotada `phase-13`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos e a validação visual do marcador continuam sem execução registrada pelo agente.

- O commit de aceite contém as etapas 13B–13D, a regressão 13E e os documentos atualizados; a tag `phase-13` aponta para esse commit.
- Builds Debug/Release revalidados em 12/11/2026: 0 warnings e 0 erros; **283 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- Smoke `--frames 180` revalidado em 12/11/2026: 217 updates/180 draws, encerramento normal e recursos de cena 0/0/0.
- O perfil Release de 1800 draws, os ciclos de cena e o round-trip temporal estão registrados na seção 13E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 13E — Regressão automatizada — 10/11/2026

Os componentes das etapas 13B–13D foram revalidados como solução. A validação manual interativa não foi realizada pelo agente neste registro; o aceite do proprietário e a tag estão documentados na seção superior de 12/11/2026.

- Solução Debug/Release: builds sem warnings/erros; **283 testes aprovados** em cada configuração.
- Smoke Debug de 180 frames: encerramento normal e recursos de cena 0/0/0. Os intervalos mostraram uma alocação isolada de 40 bytes em update e zeros nos demais intervalos pós-aquecimento observados; não alegar zero alocações universal.
- `--scene-cycles 1000` Release: 1000 transições concluídas, encerramento com recursos 0/0/0. O heap oscilou entre checkpoints com coletas; não há conclusão de ganho ou estabilidade baseada somente nessas leituras.
- `--profile 1800` Release: 1822 updates/1800 draws; quatro cenários com **0 bytes** em update/draw, GC 0/0/0, `inactiveUpdates=0` e recursos 0/0/0. FPS observado 58,39–59,81; o maior frame registrado foi 35,34 ms. É uma amostra desta máquina, não uma garantia de cadence.

| Cenário | Updates/draws | FPS | p95 frame (ms) | Máximo (ms) | Bytes update/draw |
|---|---:|---:|---:|---:|---:|
| Diálogo | 182/182 | 59,80 | 17,03 | 20,81 | 0/0 |
| Movimento | 324/323 | 59,62 | 17,43 | 31,76 | 0/0 |
| Colisão | 82/81 | 59,81 | 17,04 | 18,08 | 0/0 |
| Câmera | 81/79 | 58,39 | 19,41 | 35,34 | 0/0 |

O pico de 35,34 ms não teve causa isolada; não foi observado aumento de alocações estáveis ou GC nos trechos medidos.

- Save v1 foi exercitado com fixtures antigos, round-trip do `SimulationClockState` e `LastProcessedWorldTicks`, estado multiárea, rejeição de tempo/cursor inválidos e JSON corrompido, em diretórios temporários. O caminho F5/F9 da janela não foi executado interativamente.
- A fronteira diagnóstica e o marcador por área foram verificados por testes e smoke; a exibição visual do rodapé e a sequência completa de navegação/save/restart permanecem como conferência manual recomendada, sem execução registrada pelo agente.

### Checklist manual para o aceite da Fase 13

1. **Clock:** iniciar a demo e observar a notificação após uma hora simulada; o ritmo configurado é dez minutos simulados por sete segundos reais.
2. **Pausa:** abrir/avançar diálogo antes de uma fronteira; o mundo/clock deve pausar enquanto UI e diálogo continuam. Após fechar, a barreira de liberação deve impedir avanço até soltar as ações.
3. **Transições:** alternar Courtyard/Room antes e depois do marco; o tempo global não reinicia na troca de cena.
4. **Progressão inativa:** sair do Courtyard antes de duas horas simuladas, deixar o tempo avançar no Room e voltar. O status do Pátio deve mostrar o marcador avançado; sair e voltar sem novo tempo não deve repetir a mudança.
5. **Save/load:** no diretório isolado (`--save-directory /tmp/ccchaos-phase13-manual-save`), avançar tempo e estado, F5, alterar a área/estado, então F9 ou reiniciar. Conferir relógio, objetos e marcador por área. Também testar uma save v1 antiga sem campos temporais, que deve começar em zero.
6. **Regressão visual/gameplay:** conferir movimento/animação, P/X, NPC/diálogo, targeting do mouse, UI, resize/câmera, colisão e transições; nenhum recurso de cena deve sobreviver ao encerramento.

O perfil Release de 1800 frames foi concluído com os resultados acima. O proprietário autorizou o aceite e a tag `phase-13` em 12/11/2026; a checklist acima permanece como regressão manual recomendada, sem alegar que o agente a executou.

## Fase 13D implementada — 10/11/2026

Stage 13C foi implementada e verificada. A 13D acrescenta persistência temporal mínima e reconciliação sob demanda de uma área, sem autosave, calendário ou simulação de áreas descarregadas.

- `SimulationClockState` é gravado em `DemoSaveData.WorldTime`, incluindo ticks, taxa e resto de conversão. O envelope permanece na versão 1; saves antigos sem `worldTime` recebem zero e taxa atual por inicialização compatível.
- `AreaWorldState.LastProcessedWorldTicks` guarda o limite temporal já processado pela área, dentro do `WorldState` existente. `AreaSaveData` persiste o cursor e inclui áreas com objetos ou progresso temporal.
- `DemoTemporalProgression` contém a regra de demonstração: o marcador do Pátio muda uma vez após duas horas simuladas. Só a área ativa é reconciliada; ao voltar para ela, o estado é atualizado e mostrado no rodapé. Entradas repetidas sem avanço não repetem o efeito.
- F5 salva tempo e estado multiárea no mesmo slot existente; F9/startup valida o DTO inteiro, prepara `WorldState` e clock candidatos e só então solicita a transição e troca o estado da sessão. O scheduler é recriado a partir do clock; callbacks não são salvos.
- Saves v1 antigos sem `worldTime` e sem `lastProcessedWorldTicks` carregam com valores zero. Dados temporais negativos, taxa/remainder incompatíveis e cursor de área à frente do clock são rejeitados antes de substituir a sessão.

### Verificação da 13D

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **283 aprovados**, zero falhas/skips. Testes novos cobrem fixture legado da `DemoSaveData`, round-trip através de `JsonSaveStore`, restauração do clock/áreas, tempo inválido, JSON corrompido, reconciliação de área inativa e idempotência.
- Smoke Debug de 180 frames: encerramento normal e recursos de cena 0/0/0. As amostras incluíram um intervalo com 40 bytes em update e os demais intervalos pós-aquecimento observados registraram zero; não se afirma zero alocações em todo o smoke.
- Os testes salvaram e reconstruíram DTOs em store temporário, sem tocar o save pessoal. Não executei a sequência F5/F9 interativamente nem conferi visualmente o rodapé.
- `--scene-cycles 1000`: mil transições concluídas após aquecimento; encerramento com recursos 0/0/0. O heap reportado variou durante o processo e não é usado aqui como alegação de tendência ou ganho.
- O perfil Release de 1800 frames continua inconclusivo, conforme registrado na 13B.

**Encerramento:** 13D está implementada e verificada automaticamente; não iniciei 13E. O round-trip foi exercitado com o DTO/store real e reconstrução de um novo estado, mas não executei F5/F9 interativamente nem reiniciei a aplicação gráfica. A validação manual e a regressão integrada final permanecem para a etapa 13E.

## Fase 13C implementada — 10/11/2026

Stage 13B estava implementada e aprovada antes desta etapa. A 13C acrescenta somente observabilidade de fronteiras e agendamento one-shot; não iniciei a 13D.

- `SimulationScheduler` agenda callbacks runtime com vencimento futuro, ordena por tick e sequência de registro, e processa o intervalo `(anterior, atual]`, inclusive quando o update aterrissa exatamente no vencimento.
- O scheduler processa no máximo 256 eventos por chamada e limita a 4096 eventos pendentes. O retorno sinaliza backlog sem descartar eventos. Callbacks são removidos antes de executar; exceções propagam e eventos posteriores permanecem na fila.
- `DemoGame` agenda uma única fronteira após uma hora simulada (aproximadamente 42 segundos reais na taxa 600/7). Ao cruzá-la, muda um flag transitório e chama a notificação do jogo. O código e o smoke produziram a mensagem uma vez; não observei manualmente a apresentação visual no rodapé.
- Não há calendário/dia, recorrência, cancelamento, serialização de callbacks, save temporal, evento de sono ou progressão em área inativa. O estado do marcador não é persistido.

### Verificação da 13C

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **270 aprovados**, zero falhas/skips (9 novos testes do scheduler).
- Smoke Debug de 180 frames: encerramento normal e recursos 0/0/0.
- Execução de 2700 draws: evento diagnóstico apareceu uma vez no log; encerramento normal com recursos 0/0/0. MonoGame executou 7297 updates fixos, demonstrando que o clock acompanha updates, não draws.
- Os testes cobrem limite exato, eventos múltiplos e simultâneos, reconsulta sem repetição, salto grande, backlog limitado, ordem estável, entrada inválida, pausa e propagação de exceções.

**Encerramento:** 13C está implementada e verificada; não iniciei 13D. O perfil Release de 1800 frames segue inconclusivo conforme registrado na 13B.

## Fase 13B implementada — 10/11/2026

Stage 13A foi read-only e concluiu que não havia bloqueio crítico da Fase 12. O proprietário autorizou a 13B. A implementação fica restrita ao clock autoritativo; não inclui scheduler, calendário, persistência de save ou progressão inativa.

- `SimulationClock` guarda ticks inteiros de `TimeSpan`, usa razão racional configurável, preserva o resto e rejeita tempo negativo, taxas inválidas, snapshots incompatíveis e overflow sem mutação parcial.
- `DemoGame` possui o clock pela duração da sessão e o avança uma vez junto do `SceneManager.Update`. A taxa usada na demo é 600/7 (dez minutos simulados por sete segundos); não há dependência de `Draw` nem reset em transições de cena.
- O gate de diálogo pausa o clock durante o bloqueio de gameplay sem interromper UI/renderização. A política de foco não mudou: como antes, quando MonoGame atualiza a janela inativa, o mundo também pode receber updates.
- Snapshot serializável contém ticks, taxa e resto fracionário. Não foi integrado ao save nesta etapa; `DemoSaveData` e a versão do slot permanecem inalterados.

### Verificação da 13B

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **261 aprovados**, zero falhas/skips (17 novos casos/instâncias do clock).
- Smoke Debug de 180 frames: encerramento normal, recursos de cena 0/0/0 e 0 bytes nos trechos estáveis de update/draw.
- `git diff --check` e status conferidos; nenhum dado de save pessoal foi acessado ou modificado.

**Encerramento:** 13B está implementada e verificada; não iniciei 13C. Uma tentativa do perfil Release de 1800 frames não terminou nem gerou relatório após mais de quatro minutos; o processo foi encerrado, portanto o perfil do clock permanece inconclusivo.

## Fase 12 implementada e aceita — 10/11/2026

As etapas 12A–12E implementam a infraestrutura de ações contextuais, targeting espacial e integração mínima na demo. O proprietário confirmou a Fase 12 e autorizou sua tag anotada `phase-12`, atualmente em `005fa43`. A confirmação explícita registrada sobre interação manual foi a inspeção básica por mouse; isso não afirma que cada item da checklist tenha sido reproduzido independentemente nesta auditoria.

### Implementado

- `PresentationLayout` e `Camera2D` convertem coordenadas de cursor da janela para o mundo sem divergência com o desenho, rejeitando letterboxing, bordas e posições fora do mapa.
- `TargetResolver` resolve alvos por direção ou cursor na área ativa; tile, entidade e objeto colocado mantêm candidatos separados. Alcance, direção cardinal e desempates são determinísticos. A identidade retornada pelos caminhos direcional e cursor é coberta por teste.
- `CompositeInputSource` une teclado e mouse antes do rastreamento de bordas. Entrada é bloqueada até a liberação completa após foco/resize; diálogo e regiões de UI consomem ações de gameplay.
- P/X conservam suas validações e mutações autoritativas existentes. A inspeção pelo clique esquerdo é não mutável, mostra tile/IDs no rodapé e não mantém referências após troca de cena. O texto de inspeção é cacheado no clique, evitando formatação por frame.
- Save continua sem migração; `WorldState`/`AreaWorldState` permanecem autoritativos. Props Tiled e seus bloqueadores estáticos continuam não removíveis. Nenhum sistema de farming, mining, combate ou inventário foi adicionado.

### Evidências automatizadas

- Solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors`.
- xUnit Debug e Release: **244 aprovados**, zero falhas/skips. A cobertura inclui limites/escala/câmera, letterboxing, range inválido, resolução determinística, identidade direcional/cursor, bordas de input, supressão modal, estado de mundo, colisão, round-trip de `PlacedObjectState` e contratos genéricos de save.
- Smoke Debug de 180 frames: saída normal e descarte 0/0/0.
- Perfil Release de 1800 draws: 1826 updates/1800 draws; **0 bytes em update/draw nas quatro janelas estáveis**, GC 0/0/0 e recursos descartados 0/0/0.
- `--scene-cycles 1000`: 1000 transições concluídas; heap observado de 2.541.600 a 2.546.512 bytes, sem crescimento contínuo; recursos 0/0/0 no encerramento.
- A suíte e o perfil não simulam cliques reais nem executam `DemoSaveData` por F5/F9 interativamente. A checklist abaixo serve como regressão manual recomendada; não foi usada como evidência automatizada. O schema de save não mudou.

### Checklist manual de regressão

Execute a demo com um diretório de save isolado (`--save-directory /tmp/ccchaos-phase12-manual-save`) e confira:

1. **Alvo direcional:** mover o personagem, observar a prioridade cardinal em movimento diagonal e pressionar P/X uma vez; alvo válido coloca/remove o objeto esperado sem repetição por tecla mantida.
2. **Seleção por mouse:** o proprietário confirmou que a ação básica de inspecionar funciona. Para ampliar a regressão, clicar em NPC e objeto runtime dentro do alcance, verificando tile/IDs e que tiles vazios ou fora do alcance não selecionam outro objeto.
3. **Coordenadas mundo/tela:** mover a câmera com F4 e selecionar alvos conhecidos; o tile/ID deve acompanhar a posição desenhada, sem deslocamento de câmera.
4. **Resize/letterboxing:** redimensionar a janela (por exemplo, 803×487), alternar F2 entre escala inteira e `fit`, e confirmar que barras/cliques fora da viewport não selecionam.
5. **P/X e integridade:** confirmar colocação inválida bloqueada, remoção somente de objeto runtime, colisão/renderização imediatas e que prop autorado no Tiled permanece intacto.
6. **Diálogo e UI:** clicar/segurar ações durante diálogo e sobre HUD/rodapé; nada deve interagir com o mundo. Após fechar modal, gameplay só retorna depois de soltar as ações mantidas.
7. **Transições:** selecionar alvo, atravessar portal ou usar Tab, e confirmar que a seleção antiga não aparece e que a área nova resolve seus próprios alvos.
8. **Save/load:** com o diretório isolado, criar objetos nas duas áreas, salvar com F5, alterar estado, carregar com F9 e conferir restauração, colisão e renderização; também confirmar que a versão do save permanece compatível.

## Aceite da Fase 11 — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental. O proprietário **confirmou que a Fase 11 está testada e funcionando** ("Tudo testado e funcionando. Continue"). A decisão está registrada em D038.

- A tag `phase-11` é criada no commit deste registro. O aceite cobre:
  - Abstração e composição de colisão (`ICollisionSource`, `DynamicObstacleGrid`, extensão de `TileCollision`).
  - Colocação e remoção de objetos em tempo de execução via teclas P e X com validação atômica e estrita.
  - Atualização imediata de colisão dinâmica e ordenação de profundidade sem corromper o terreno estático do mapa Tiled.
  - Diferimento seguro da remoção de props autorados.
  - Persistência multi-área isolada através de `WorldState` e `AreaWorldState` com IDs estáveis e determinação da sequência.
  - Persistência em disco via `DemoSaveData` (versão 1 estendida com `Areas`), validação estrita de integridade e compatibilidade retroativa total com saves de fases anteriores.
  - Zero alocações por frame em estado estável (`Array.Sort` em fatia com `IComparable<DrawItem>`), verificado em benchmarks de 1800 frames e 1000 transições de cenas.
- Na data deste registro, a próxima fase aguardava um prompt revisado individualmente; a Fase 12 posterior está documentada no topo deste arquivo.

## Fase 11 implementada (Mundos Mutáveis e Objetos Persistentes) — 08/11/2026

Sessão de 08/11/2026. Modo: implementação incremental da Fase 11 cobrindo os Estágios 11A, 11B, 11C, 11D e 11E. Conforme a regra de governança, a tag `phase-11` **não foi criada**, aguardando verificação e aprovação do proprietário.

### Implementado na Fase 11

- **Engine (`CCChaos.Engine.Collision`):**
  - `ICollisionSource`: interface desacoplada expondo `TileSize`, `PixelSize` e `IsSolid(int column, int row)`. Implementada por `TileMap` e `DynamicObstacleGrid`.
  - `TileCollision`: métodos estendidos para operar sobre `ICollisionSource`, preservando sobrecargas originais de `TileMap`.
  - `DynamicObstacleGrid`: decorador de colisão dinâmica com contagem de bloqueadores independentes por célula (`int[] _dynamicBlockers`), permitindo adicionar e remover obstáculos sem desobstruir terreno permanente ou bloqueadores sobrepostos. Fornece `IsSolid`, `IsOccupied`, `CanPlace`, `AddObstacle`, `RemoveObstacle` e `ClearDynamicObstacles`.
- **Engine (`CCChaos.Engine.World`):**
  - `PlacedObjectState`: DTO imutável puro contendo `Id`, `DefinitionId`, `TileX` e `TileY`.
  - `AreaWorldState`: gerenciador persistente por área indexando objetos por ID e por posição `Point`. Gera IDs estáveis (`placed.{AreaId}.{X}.{Y}.{Seq}`) e previne colisões de identificadores em restaurações.
  - `WorldState`: repositório raiz multi-área de propriedade do jogo.
- **Jogo (`CCChaos.Game`):**
  - `DemoCharacter`: rastreia `FacingDirection` (`Point`) baseando-se na direção de movimento e aceita `ICollisionSource` em `Move`.
  - `DemoAction`: adicionadas as ações `PlaceObject` (P) e `RemoveObject` (X), com bindings em `settings.json` e atualização do texto de instruções.
  - `MapAssets`: expõe `Spawns` de forma somente leitura para proteção de áreas de surgimento.
  - `DemoScene`:
    - Constrói `DynamicObstacleGrid` sobre o mapa base e hidrata com os objetos da `AreaWorldState`.
    - Validação atômica ao colocar objetos: limites, colisão do terreno base, ocupação dinâmica, AABB do jogador (evita prender o personagem), AABBs e corredores de patrulha de NPCs, portais de transição e spawns protegidos.
    - Atualização imediata de colisão dinâmica e do buffer de desenho ordenado.
    - Buffer de desenho dinâmico com crescimento controlado (`Array.Resize`) e ordenação da fatia ativa com `Array.Sort(_drawOrder, 0, _drawCount)` e `IComparable<DrawItem>`, mantendo zero alocações por frame em estado estável.
    - Diferimento seguro da remoção de props autorados para proteger o terreno permanente do mapa.
  - `DemoSaveData` & `DemoGame`:
    - Adicionada propriedade opcional `Areas` (versão 1), mantendo compatibilidade retroativa total com saves da Fase 10.
    - Validação minuciosa de objetos salvos contra mapas, definições de props, limites, colisão estática, sobreposições mútuas e colisão com a posição salva do jogador.
    - Restauração atômica do `WorldState` e reconstrução completa de cenas ao carregar.

### Evidências executadas

- **Builds Debug e Release:** compilação limpa, **zero warnings e zero erros**, `TreatWarningsAsErrors` estritamente preservado.
- **Testes xUnit:** **201 passaram** em Debug e Release (25 testes novos: 12 em `DynamicObstacleGridTests` e 13 em `WorldStateTests`), zero falhas, zero skips.
- **Smoke gráfico:** `--frames 180`, saída 0, 185 updates / 180 draws, recursos descartados 0/0/0, **0 bytes alocados em estado estável**.
- **Perfil Release (`--profile 1800`):** 1816 updates / 1800 draws, código 0. **Zero alocações** em update e draw em todos os 4 cenários (diálogo, caminhada, colisão, câmera); GC 0/0/0; recursos descartados 0/0/0.
- **Regressão de ciclo de cenas (`--scene-cycles 1000`):** 1000 trocas completadas, saída 0, heap estável (2.520.776 B a 2.525.688 B), recursos descartados 0/0/0.

### Conferência manual recomendada para o proprietário

Executar a demo interativamente:
```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```
1. **Colocar objeto (P):** posicionar o personagem voltado para uma célula livre e pressionar `P`. Uma árvore será imediatamente colocada à frente do jogador.
2. **Colisão imediata:** tentar andar em direção à árvore colocada. O movimento é imediatamente bloqueado pelo footprint de 1 tile.
3. **Ordenação imediata de profundidade:** caminhar logo acima da copa da árvore colocada (o personagem fica atrás da copa) e caminhar logo abaixo da base (o personagem fica na frente da base).
4. **Remover objeto (X):** posicionar o personagem de frente para a árvore colocada e pressionar `X`. A árvore é removida, sua renderização cessa e a colisão é imediatamente liberada, permitindo andar sobre o tile.
5. **Tentativa de remover prop autorado:** posicionar o personagem de frente para a árvore original do mapa e pressionar `X`. A árvore NÃO é removida e a colisão permanente permanece intacta (remoção de props autorados diferida com segurança).
6. **Persistência multi-área (Tab):** colocar uma árvore no Pátio, pressionar `Tab` para ir para a Sala de Teste, colocar uma árvore na Sala de Teste, e pressionar `Tab` para retornar ao Pátio. A árvore do Pátio permanece lá com colisão e ordenação corretas. Retornar à Sala de Teste e verificar que a sua árvore também permanece intacta.
7. **Persistência de Save/Load (F5/F9):** colocar árvores em ambas as áreas, pressionar `F5` para salvar. Mover-se ou fechar o jogo, reabrir a demo e pressionar `F9` (ou reiniciar o jogo). As árvores em ambas as áreas são totalmente restauradas com colisão e renderização perfeitas.

## Aceite da Fase 10 e autorização da Fase 11 — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental. O proprietário **confirmou que a Fase 10 está testada e funcionando** e **autorizou a continuidade para a Fase 11 (Mundos Mutáveis e Objetos Persistentes)**. A decisão está registrada em D036.

- A tag `phase-10` é criada no commit deste registro. O aceite cobre a ordenação determinística de profundidade por Y dos pés (`FeetY`), desempate ordinal estável (`Id`, `PartIndex`, `Sequence`), props altos com footprint separado da área visual (`Props.png`, `props.json`, árvore 16×48), oclusão estática/dinâmica e ausência de alocações por frame no desenho.
- A Fase 11 está autorizada com o escopo: separação conceitual e estrutural entre dados autorados de mapa, runtime de mundo e estado persistente; colocação e remoção de objetos com identidades estáveis; consultas de ocupação de células e atualização dinâmica de colisão; persistência entre transições de cena e reinicializações de aplicação (save/load) sem corrupção das definições de mapa.

## Fase 10 implementada — 08/11/2026

Sessão de 08/11/2026. Modo: implementação incremental da Fase 10 autorizada em D034, com testes reais, perfil, smoke e publicação. Nenhuma fase posterior foi implementada; a tag `phase-10` **não foi criada**, aguardando verificação visual do proprietário conforme o plano.

### Implementado na Fase 10

- **Engine (`CCChaos.Engine.Rendering`):**
  - `DepthSortKey`: chave de profundidade por `FeetY`, `Id` (string ordinal), `PartIndex` e `Sequence`. Implementa `IComparable<DepthSortKey>`, `IEquatable<DepthSortKey>` e operadores `<, <=, >, >=, ==, !=`. Rejeita valores não finitos ou negativos de parte/sequência.
  - `DepthSort`: comparação pura e determinística `Compare(in DepthSortKey left, in DepthSortKey right)` sem dependências externas.
- **Jogo (`CCChaos.Game`):**
  - Asset original `Content/Textures/Props.png` (16×48, árvore de diagnóstico original criada para esta fase) e processado via MGCB em `Props.xnb`.
  - `props.json`: define o prop `tree` com recorte 16×48 e footprint 16×16 na base (`VisualOffset = (0, -32)`).
  - `PropAssets`: carrega a textura de props e suas definições tipadas, validando dimensões e recortes.
  - `MapAssets`: interpreta objetos Tiled de type `prop`, validando que sejam retângulos alinhados à grade, contidos no mapa, com área visual válida e cujo footprint esteja integralmente marcado como sólido na camada de colisão.
  - `DemoScene`: unifica o desenho de jogador, NPCs e props em um único buffer pré-alocado `DrawItem[] _drawOrder`, com chave atualizada a cada frame e ordenado com `DepthSort.Compare`, sem alocações por frame.
  - Mapas: árvore adicionada em `Courtyard.tmj` (x=208, y=160) e em `Room.tmj` (x=368, y=208), com footprint sólido na camada `Obstacles`. O posicionamento no pátio permite passagem livre nas quatro direções (atrás da copa e na frente da base) e não obstrui o roteiro do perfil da Fase 9.

### Evidências executadas

- **Builds Debug e Release:** compilação limpa, **zero warnings e zero erros**, `TreatWarningsAsErrors` preservado.
- **Testes xUnit:** **176 passaram** em Debug e Release (7 testes novos de `DepthSortKey` e `DepthSort`), zero falhas, zero skips. Nenhum teste cria Game/device/áudio.
- **Smoke gráfico:** `--frames 180 --save-directory /tmp/ccchaos-phase10-smoke-save`, saída 0, 199 updates / 180 draws, recursos descartados 0/0/0, 0 bytes alocados em estado estável.
- **Perfil Release (`--profile 1800`):** 1816 updates / 1800 draws, código 0. Zero alocações em update e draw nos 4 cenários (diálogo, caminhada, colisão, câmera); GC 0/0/0; recursos descartados 0/0/0.
- **Regressão de ciclo de cenas (`--scene-cycles 1000`):** 1000 trocas completadas, saída 0, recursos descartados 0/0/0.
- **Publicação:** `scripts/publish.sh` validado com sucesso para `linux-x64` e `win-x64`. Smoke da versão publicada Linux executou com código 0 e recursos descartados 0/0/0.

### Conferência manual recomendada para o proprietário

Executar a demo interativamente:
```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```
1. **Passagem por trás da árvore:** mover o personagem até a posição acima do tronco (ex.: Y ≈ 140–150 na coluna X ≈ 208). O personagem deve ficar visualmente atrás da copa da árvore (a copa oclui o corpo do personagem).
2. **Passagem na frente da árvore:** mover o personagem para logo abaixo da base (ex.: Y ≈ 176–190 na coluna X ≈ 208). O personagem deve ficar visualmente na frente do tronco (o personagem oclui a base da árvore).
3. **Colisão:** tentar andar diretamente sobre a base (X=208, Y=160). O movimento deve ser bloqueado pelo footprint sólido.
4. **Oclusão estática (Foreground):** caminhar sob os beirais/overhangs do mapa (ex.: X=192–224, Y=176). A camada foreground continua ocluindo o personagem e props.

## Aceite da Fase 9 com limitação Windows — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental; nenhuma implementação nova nesta etapa. O proprietário **aceitou a Fase 9 com a limitação Windows documentada** e **autorizou explicitamente o escopo mínimo da Fase 10** proposto na auditoria. A decisão está registrada em D034.

- A tag `phase-9` é criada no commit deste registro. O aceite cobre o que foi realmente verificado: builds/testes Debug e Release, perfis Linux e da pasta publicada, smoke publicado, inspeção de manifestos/avisos e o pacote `win-x64` apenas como build/cross-publish.
- Execução Windows, janela/DPI/driver, áudio, save e descarte naquele OS **não foram realizados e não são alegados**. A checklist do README permanece como validação futura recomendada, mas não bloqueia mais o aceite.
- A Fase 10 está autorizada com o escopo mínimo: ordenação determinística de profundidade, um sprite alto/multi-tile de prova, oclusão por foreground, testes puros, smoke e checklist visual. Sem ECS, física, shader, render graph, dependência nova ou Android.
- A Fase 10 não recebe a tag `phase-10` antes da verificação visual do proprietário; o trabalho deve parar antes da Fase 11.

## Auditoria de compatibilidade com o Plano 3.0 — 08/11/2026

Sessão de 08/11/2026. Modo: inspeção do repositório, leitura de fontes/documentação, builds/testes reais e smoke gráfico; nenhuma fase nova foi implementada. O estado de partida é o commit `b9833ff`, árvore limpa e tags `phase-0` a `phase-8`; a Fase 9 continuava sem tag/aceite (decisão posterior registrada no topo). O Plano 3.0 consolidado foi adotado e substitui a proposta anterior de um segundo jogo consumidor.

### Evidência executada

- SDK real 10.0.403/runtime 10.0.14; MonoGame 3.8.6; nenhuma dependência nova.
- Builds Debug e Release da solução: **zero warnings/erros**, `TreatWarningsAsErrors` mantido. Logs `/tmp/ccchaos-plan3-audit-build-{debug,release}.log`.
- xUnit em Debug e Release: **169 passaram**, zero falhas/skips; nenhum teste cria Game/device/áudio. Logs `/tmp/ccchaos-plan3-audit-test-{debug,release}.log`.
- Smoke gráfico real: `--frames 180 --save-directory /tmp/ccchaos-plan3-audit-save`, saída 0; **213 updates/180 draws**, cenas/texturas/entidades 1/1/2 e 0/0/0 no descarte, 0 bytes nos trechos medidos. Log `/tmp/ccchaos-plan3-audit-smoke.log`.

### Resultado

- **Fronteiras:** `CCChaos.Engine` não referencia `CCChaos.Game`; o jogo consome somente API pública; MonoGame continua responsável por lifecycle, timing, device, SpriteBatch, Content, input, áudio e matemática. Nenhuma duplicação de framework foi encontrada.
- **Fases 0–8:** os sistemas aceitos permanecem compatíveis com os requisitos gerais do Plano 3.0. Persistência versionada/atômica, subset Tiled estrito, entidades por composição, input por ações, diálogo modal e separação engine/jogo continuam válidos. As ausências de mundo persistente multiárea, relógio de simulação, pipeline genérico de ações, navegação, UI de slots e validação headless correspondem às fases 11–16 e não são regressões da fundação.
- **Fase 9:** implementação e evidência de perfil/publicação existem; a execução Windows e a conferência manual do proprietário continuam pendentes. O Plano 3.0 admite validação Windows "where possible"; portanto a lacuna é de aceite humano, não de código já conhecido. A decisão posterior do proprietário (aceite com limitação) está no topo e em D034.
- **Fase 10:** a lacuna real é de renderização avançada. A demo ordena personagens por Y dos pés + ID e usa passes Background/World/Foreground, mas a ordenação é local ao jogo; não há sprite alto/multi-tile de objeto nem um caso que prove personagem atrás/na frente de um objeto alto. O alvo da Fase 10 não está implementado.
- **Riscos para a Fase 10:** separar bounds visuais, colisão e oclusão; manter o renderer/SpriteBatch atuais; não introduzir sorting instável, shader, render graph, ECS ou dependência nova; preservar as fases 1–9 e o save atual.

### Proposta para a Fase 10 (aguardando autorização)

1. Introduzir na engine apenas uma estrutura pequena de ordenação determinística de sprites de mundo por Y dos pés e desempate estável (ID + parte), reutilizando `SpriteBatch`/`SpriteRenderer`; sem novo backend, shader ou render graph.
2. Provar composição multi-tile com um objeto alto original (por exemplo, árvore 16×48) desenhado como frame regular ou partes com a mesma chave de profundidade; colisão restrita ao footprint, distinta da área visual.
3. Colocar personagens e objetos altos no mesmo fluxo ordenado; manter as camadas de tiles Background/World/Foreground e usar o foreground/parte superior para oclusão quando o personagem estiver atrás.
4. Testes determinísticos de ordenação/empate e geometria; smoke gráfico e checklist visual de "atrás/na frente"; atualizar os quatro documentos e os avisos de assets.
5. Não implementar mundo persistente, relógio, navegação, ferramentas ou inventário nesta fase.

**Aceite proposto:** personagens passam corretamente na frente e atrás de objetos altos, a ordem é determinística inclusive em empates, a composição multi-tile não altera colisão/ocupação, e as fases anteriores continuam com build/testes/smoke sem regressão. A aprovação do escopo e a decisão sobre a pendência da Fase 9 eram do proprietário; ambas foram respondidas e estão no topo e em D034.

## Fase 9 preparada — aceita com limitação Windows em 08/11/2026

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou todos os testes e funcionamento da Fase 8 e autorizou continuar. Aceite registrado em `e80d6d0`, tag `phase-8`; implementação de áudio/save em `31a3b16`. A Fase 9 possui perfil e publicação no checkpoint `a7fbd65`. O proprietário adiou a conferência manual e autorizou continuar; depois escolheu definir o próximo marco da engine. Na sessão de 08/11/2026, aceitou a Fase 9 **com a limitação Windows documentada**, sem alegar execução naquele OS; o registro e a tag `phase-9` estão no topo deste documento e em D034.

## Histórico e ambiente

- Fases aceitas: phase-0 `ec69179`, phase-1 `9fa0db9`, phase-2 `a238c01`, phase-3 `e2abbe4`, phase-4 `7b4b39f`, phase-5 `2540f50`, phase-6 `51866a6`, phase-7 `0172421`, phase-8 `e80d6d0`, phase-9 no commit do aceite de 08/11/2026 (limitação Windows documentada).
- .NET SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`; global.json sem roll-forward. SDK do sistema 10.0.111/runtime 10.0.11 exige GLIBC_2.44 e foi preservado. Usar exports abaixo. MonoGame 3.8.6, xUnit v3 4.0.2, MTP 2.5.1 mantidos.
- Referência: Manjaro/i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, Mesa 26.1.1/OpenGL 4.2; Wayland com janela X11/XWayland. Levantamento detalhado em ARCHITECTURE.md. VS Code Microsoft nativo ao lado do Flatpak aprovado; debug interativo, Tiled e Android não executados pelo agente. Sem remote/provedor CI configurado.
- Nenhuma dependência nova, atualização de pacote, shader, workload, pooling, threading ou mudança de timestep. Runtime packs oficiais .NET 10.0.14 dos dois RIDs foram baixados no restore para self-contained; versão conferida nos BundledVersions.props do SDK e runtimeconfig das publicações.

## Implementado na Fase 9

- `DemoPerformanceRun`, somente no jogo, implementa a fonte de ações existente. --profile N aceita 1800–36000 draws, exclusivo com --frames/--scene-cycles. Ignora teclado e saves locais; não grava. Roteiro de 1200 polls alterna área, conversa, movimento, contato com parede, câmera livre e retorno. Valida movimento/contato reais, diálogo aberto, câmera e contadores de recursos. Dados/defaults alterados podem exigir adaptar o roteiro; não é um benchmark genérico.
- Janelas estáveis excluem eventos/aquecimento (diálogo 140–230, movimento 270–350/390–470, colisão 560–600, câmera 750–830). Cronômetros/alocações existentes reutilizados; buffers de intervalos por cenário são alocados antes do jogo. Relatório após Dispose calcula média, p95 nearest-rank e máximo, separa FPS/UPS, CPU e bytes. GC/memória são capturados antes da formatação final; memória inclui buffers retidos e não força coleta. Interromper antes do limite retorna 1; argumentos inválidos, 2.
- Release usa Optimize/Deterministic do SDK. scripts/publish.sh produz linux-x64 e win-x64 self-contained, runtime fixado 10.0.14, sem trimming/single-file/AOT/ReadyToRun, mantendo JIT/tiered defaults medidos. Exige saída nova e não remove diretórios. Manifestos SHA-256 ordenam caminhos relativos e ficam fora das pastas publicadas. Nenhuma promessa de hashes iguais entre commits distintos: versão informativa inclui SourceRevisionId.
- Content/Data/README e DEPENDENCY-NOTICES.txt acompanham cada pacote. Avisos originais de MonoGame, SDL, NVorbis e OpenAL Soft, inclusive LGPL v2 e referência ao commit da fonte usada, foram preservados. O SDK não copiou automaticamente LICENSE.TXT/THIRD-PARTY-NOTICES.TXT do runtime pack nesta versão; script consulta NuGetPackageRoot e copia como DOTNET-LICENSE.txt/DOTNET-NOTICES.txt. Avisos da fonte continuam no README, sem alteração de TTF.
- Plano Android em ARCHITECTURE.md: projeto/Activity próprios, recompilar fontes contra pacote Android, input touch/gamepad, métricas físicas/área útil/rotação, storage privado, JSON por streams de assets, XNB para o target, lifecycle/surface loss e linker/reflection. As três seams existem; loaders da demo ainda usam paths desktop e precisam de abertura compatível com assets no host móvel. Nenhum projeto ou abstração móvel antecipada. D028–D030 registradas.

## Verificações reais

- Builds Debug/Release: **zero warnings/erros**, TreatWarningsAsErrors mantido. xUnit em ambos: **164 passaram**, zero falhas/skips; engine/lógica anteriores preservadas. Nenhum teste xUnit cria Game/device/áudio. O novo diagnóstico pertence ao jogo e verifica seus invariantes no runtime gráfico.
- --profile 0, 1799 e 36001 retornaram 2; combinar --profile/--frames retornou 2. Script recusou saída existente com código 2 antes de publicar, preservando-a. Bash -n e formatação/diff conferidos.
- Perfil Release de **3600 draws/3654 updates**, saída 0, sem debugger nem outra prova gráfica simultânea. Contadores conferidos durante todos os updates, 0/0/0 no descarte. Janelas medidas abaixo; não incluir eventos/primeiros frames nas conclusões de estado estável. Log `/tmp/ccchaos-phase9-profile.log`.

| Cenário | Updates/draws | FPS / UPS | Frame médio / p95 / máximo (ms) | CPU update / draw média (ms) | Bytes update/draw |
|---|---|---|---|---|---|
| Diálogo | 273/271 | 59,60 / 60,04 | 16,778 / 17,134 / 35,690 | 0,0072 / 0,5494 | 0/0 |
| Movimento | 486/485 | 59,82 / 59,95 | 16,716 / 17,018 / 20,146 | 0,0243 / 0,5347 | 0/0 |
| Colisão | 123/122 | 59,80 / 60,29 | 16,722 / 17,139 / 17,355 | 0,0269 / 0,5879 | 0/0 |
| Câmera | 243/242 | 59,83 / 60,08 | 16,715 / 17,126 / 18,834 | 0,0270 / 0,5469 | 0/0 |

- Perfil inicial: zero updates medidos sem foco e GC 0/0/0 na execução. Máximo CPU update 0,0919 ms; draw 3,8981 ms. A cadência teve picos maiores que 16,67 ms, sem causa isolada; isso não comprova gargalo em callback nem garante todos os frames dentro do orçamento. Nenhuma otimização foi proposta/alegada. Fonte da medição inclui startup/transições fora das janelas e buffers, logo não comparar heap diretamente com scene-cycles como se fosse ganho/regressão da engine.
- Primeira publicação dos dois RIDs concluiu, com apphost ELF/PE x64 e runtime coreclr da arquitetura correta. Cinco XNB e cinco arquivos de dados em cada; MonoGame/NVorbis e SDL/OpenAL presentes. Runtimeconfig confirma includedFrameworks Microsoft.NETCore.App 10.0.14. ldd de SDL/OpenAL Linux não apontou dependência ausente. Isso não testa execução Windows nem todas as dependências/carregamentos opcionais do sistema.
- Smoke publicado Linux, executado a partir de `/tmp` com DOTNET_ROOT/DOTNET_ROOT_X64 removidos do processo: **184 updates/180 draws**, saída 0 e descarte 0/0/0. Amostras estáveis 0/0 bytes; log `/tmp/ccchaos-phase9-published-smoke.log`. Não usou diretório de trabalho do checkout nem o SDK para iniciar o apphost.
- Segunda publicação com avisos completos em `/tmp/ccchaos-phase9-verified-release`: todos os avisos .NET comparados byte a byte aos packs resolvidos, README idêntico ao checkout, dados/Content conferidos. Tamanho dos arquivos da pasta: linux-x64 89163018 bytes; win-x64 86263197 bytes. Pastas com runtime, não instaladores; não incluem driver OpenGL/serviços/bibliotecas do OS.

- Perfil da pasta publicada, com os campos finais do relatório, **1844 updates/1800 draws**, saída 0. Quatro cenários com zero bytes em update/draw; FPS 59,64–59,82, p95 17,00–17,18 ms, máximo 32,25 ms (movimento). Zero updates medidos sem foco, GC 0/0/0; snapshot após Dispose e antes da formatação com 4236536 bytes gerenciados/RSS 140095488 bytes. O slot de teste continha JSON inválido; `cmp` confirmou que foi ignorado/preservado. Log `/tmp/ccchaos-phase9-published-profile.log`.
- Regressão da pasta publicada --scene-cycles 1000: **1065 updates/1056 draws**, saída 0; 64 trocas de aquecimento e 1000 medidas. Cenas/texturas/entidades em 1/1/2 nos cinco checkpoints, 0/0/0 no descarte. Heap gerenciado: 2369256, 2373088, 2373088, 2373088 e 1889008 bytes; RSS 145436672–147312640 bytes. A queda final não foi atribuída a otimização; coletas forçadas/caches e timing tornam esse modo impróprio como benchmark de FPS. Log `/tmp/ccchaos-phase9-published-cycles.log`.
- Publicação repetida em `/tmp/ccchaos-phase9-reproduced-release`, sem mudar inputs/commit/toolchain: `cmp` dos dois manifestos confirmou **212 arquivos idênticos em cada RID**, incluindo DLL/PDB, executável, runtime, Content/Data/README/avisos. Logs `/tmp/ccchaos-phase9-{verified,reproduced}-publish.log`. Artefatos finais são novamente publicados após o commit do checkpoint, para incorporar seu SourceRevisionId.

## Limites e evidência preservada

As Fases 0–9 estão aceitas. A Fase 8 verificou round-trip real entre processos, F5/F9/modal, contador saturado, arquivos corrompidos/versões desconhecidas preservados e áudio nativo/disposal; o proprietário confirmou audição e comportamento. A Fase 9 foi aceita com a execução Windows documentada como não realizada. Save continua sendo um snapshot da área ativa, sem autosave nem estado de todas as áreas.

O bloqueio inicial de ~17,7 s da Fase 8 ocorreu com provas gráficas simultâneas, não reapareceu no smoke isolado; não foi atribuída causa. A Fase 9 executa uma prova gráfica por vez. Picos reais de apresentação continuam documentados; CPU medido não é GPU e não inclui todo o loop. Não prometer jitter zero, desempenho de mundos maiores ou outras máquinas. Perfil é uma medição representativa da demo existente, não de todos os sistemas futuros. Publicar Windows não valida janela, DPI, driver, som, saves ou descarte naquele OS. Android é plano de compatibilidade, sem build/runtime.

## Conferência manual da Fase 9 — limitação documentada

A Fase 9 foi aceita sem a execução Windows. O README contém a checklist completa, mantida como validação futura recomendada. Artefatos do checkpoint de revisão: `artifacts/release-review/linux-x64` e `artifacts/release-review/win-x64`, com manifestos ao lado. Para desenvolvimento nesta máquina:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

No Linux, executar a pasta publicada e conferir controles/renderização/áudio/save e ausência de pausa perceptível depois do aquecimento. No Windows compatível, copiar a pasta win-x64 inteira e executar no PowerShell:

```powershell
.\CCChaos.Game.exe --frames 180 --save-directory "$env:TEMP\CCChaos-Phase9-Save"
$LASTEXITCODE
.\CCChaos.Game.exe --save-directory "$env:TEMP\CCChaos-Phase9-Save"
```

Confirmar código 0/recursos 0/0/0, janela e diagnósticos; movimento/colisão/portais/Tab; animação/NPC/diálogo/acentos; F2 em 803×487, F3/F4, resize/minimizar/foco/DPI; áudio/F6–F8; F5/F9 e persistência após reiniciar; bloqueio durante diálogo e encerramento sem exceção. Informar versão de Windows, CPU/GPU/driver e escala do desktop. Runtime .NET já acompanha o pacote.

## Revisão posterior ao checkpoint

- Encontrado e reproduzido um erro de ownership no SceneManager: nos callbacks Enter/Exit/Dispose era possível aceitar novamente a instância em ativação/liberação ou o destino já reservado, gerando reativação após descarte. Três casos falharam antes da correção; dois casos de transição legítima passaram.
- Corrigido com reservas temporárias de referências e limpeza em finally. Sem nova API pública nem mudança de ordem/Current. Pedidos para outra cena dentro de callbacks continuam deferidos, preservando D014. D031 registra a correção.
- Após a correção: builds Debug/Release sem warnings/erros; **169 testes passaram em ambos**, sem falhas/skips. Cinco casos novos de lifecycle. Logs `/tmp/ccchaos-review-scenes-{before,after}.log`.
- Regressão nativa Release após a correção: --scene-cycles 1000 terminou com código 0, **1065 updates/1043 draws**, contadores de cena/textura/entidade em 1/1/2 e 0/0/0 no descarte. Heap observado 2255712–2260624 bytes, sem alegação de otimização. Log `/tmp/ccchaos-scenes-review-cycles.log`.
- Validação manual Windows permanecia adiada pelo proprietário (D032). O aceite posterior com limitação está registrado no topo deste documento e em D034; nenhum resultado de build/test foi usado para alegar execução Windows.

## Proposta anterior — superada pelo Plano 3.0

A proposta de um segundo jogo consumidor (`samples/CCChaos.SampleGame`), registrada em 02/11/2026, foi substituída pelo Plano 3.0. Ela não está autorizada e não deve ser implementada; o próximo marco é a Fase 10 descrita acima. O histórico completo permanece no Git.

## Próximo passo

Implementar somente a Fase 10 autorizada, de forma incremental e com evidência: helper determinístico de ordenação, sprite alto/multi-tile de prova, personagens e objetos no mesmo fluxo, oclusão por foreground, testes, smoke e checklist visual. Parar antes da Fase 11 e não criar `phase-10` antes do aceite visual do proprietário. Sem instalação Android, sem o marco anterior de segundo jogo e sem alegar execução Windows.
