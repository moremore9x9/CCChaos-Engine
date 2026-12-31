# Fase 32 — Validação de runtime (28/12/2026)

## Escopo e isolamento

- Execuções Release com `--frames 180` e `--save-directory` apontando para diretórios
  temporários novos em `/tmp/opencode/phase32-audit/` (`smoke-save`, `smoke-save-2`).
- Nenhum save pessoal foi lido ou gravado; os diretórios de save permaneceram vazios
  (nenhum `save.json` criado).
- Execuções sequenciais, não concorrentes.

## Resultados

| Execução | Resultado | Log |
|---|---|---|
| Smoke Release #1 | exit 0; `3738 updates, 180 frames`; descarte cenas=0, texturas=0, entidades=0; iluminação=0; save vazio | `smoke-release.log` |
| Smoke Release #2 (repetição isolada) | exit 0; `194 updates, 180 frames`; descarte 0/0/0; iluminação 0; save vazio | `smoke-release-repeat.log` |

Configuração observada no boot: 4 recursos próprios de iluminação; overlay de
diagnósticos visível; cena inicial Fazenda; escala inteira.

## Tempo de quadro e throttling

- **#1:** primeiros intervalos muito lentos — FPS 0.1 (intervalo 10.967,24 ms), depois
  FPS 1.9 (523,89 ms), FPS 1.0 (~1.000 ms, UPS 30), antes de subir para ~58–59 FPS
  (intervalos ~17 ms) na fase final. A sessão acumulou 3.738 updates para 180 frames
  (recuperação de atraso do MonoGame).
- **#2:** início em FPS 47,0/UPS 60,0 (21,29 ms) e ~59–60 FPS nos intervalos seguintes;
  sem o padrão de throttling observado em #1.
- **Conclusão:** o padrão inicial de #1 não se repetiu na repetição isolada; causa não
  atribuída. Registrado como `F32-006` (`NOT_VERIFIED`). Não há evidência suficiente
  para atribuir o evento ao código da Fase 32; o log inicial foi preservado.

## Alocações observadas (`FrameDiagnostics`, acumuladores zerados por intervalo)

| Execução | Intervalos (update/draw em bytes) |
|---|---|
| #1 | `3960/157824`, `40/148264`, `0/1648` (repetidos na fase lenta), depois `3840/19776`, `3872/75808` |
| #2 | `6744/233632`, `5760/243848`, `4064/98880`, `416/21424` |

- Os valores de draw são não nulos em estado estacionário; o guia do projeto assume
  alocação controlada/zero no desenho em estado estacionário. Fontes confirmadas por
  inspeção incluem `DrawForaging` (`F32-002`) e possível boxing em `GetAll()` (`F32-003`);
  a atribuição do total medido entre essas fontes e chamadas de `DrawString`/MonoGame
  não foi isolada (`PARTIAL`).
- `GC no intervalo (gen 0/1/2)` permaneceu `0/0/0` nos intervalos registrados.

## Descarte e recursos

- Após encerramento normal: cenas=0, texturas=0, entidades=0; recursos de iluminação=0
  nos dois smokes. Nenhuma cena pendente ao término.

## Limitações não verificadas

- **Visual/manual:** não houve inspeção visual nova nem percurso físico de gameplay nesta
  entrega; capturas existentes são da Fase 31. Aprovação estética é do proprietário;
  arte permanece provisória (`BLOCKED_OWNER_ASSET` para arte final).
- **Plataformas:** apenas Linux/DesktopGL executado; Windows/Android não validados.
- **Benchmark:** os smokes não são benchmark isolado de frame time; sem perfil dedicado
  (`--profile`) nesta primeira passagem.
- **Áudio/entrada física:** não exercitados nesta entrega.

## Atualização após Auto Run (28/12/2026)

- **Smoke Release isolado** `--frames 180` com save temporário em
  `/tmp/opencode/autorun-smoke-save-20261228` (diretório sem `save.json` criado, ausente
  após a prova): rc=0; `237 updates, 180 frames`; descarte cenas=0, texturas=0,
  entidades=0; iluminação=0 (`/tmp/opencode/autorun-smoke-release.log`).
- O primeiro intervalo registrou lentidão inicial (FPS 0.2/UPS 4.3, 6.516,54 ms; draw
  6.019,964 ms) antes de ~59,6–59,8 FPS (~16,75 ms); mesmo padrão de F32-006, sem causa
  atribuída nesta entrega.
- Alocações observadas nos intervalos (update/draw): `3672/157824`,
  `8544/243848`, `2464/98880` e `1888/97232` bytes; GC `0/0/0`. Sem alegação de
  otimização; F32-002/F32-003 permanecem abertos.
- **Limitação mantida:** sem revisão visual/manual nem interação física do menu/`Shift`;
  o smoke prova inicialização/encerramento e descarte, não o comportamento visual nem a
  sensação de corrida/caminhada.

## Atualização após HUD vertical de estamina/vida (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros.
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos
  (`/tmp/opencode/stamina-validate-content.log`).
- **Smoke Release isolado** `--frames 180` com diretório de save novo em
  `/tmp/opencode/stamina-smoke-save-*`: rc=0; `243 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0; diretório de save permaneceu ausente;
  ~59,5–59,8 FPS nos intervalos finais (`/tmp/opencode/stamina-smoke-release.log`).
- **Captura Phase 31 isolada** em `/tmp/opencode/stamina-capture`: rc=0, 12 PNGs
  gerados; o quadro nativo `12-clareira-nativa-480x270.png` foi inspecionado e mostra a
  barra vertical de energia cheia (270/270) no canto inferior direito, com moldura
  âmbar, placa `E` e preenchimento verde. A vida não estava visível nesse quadro (fora
  de arena e com vida cheia); baixa energia, dano/guarda e escalas 75–150% não foram
  observados interativamente. Nenhuma captura rastreada da Fase 31 foi sobrescrita.
- **Limitação mantida:** revisão estética/manual do proprietário `NOT VERIFIED`.

## Atualização após leitura ao pairar sobre estamina/vida (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros.
- **Testes Debug/Release:** **1.907/1.907** em cada configuração, 0 falhas/0 skips.
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos
  (`/tmp/opencode/hover-validate-content.log`).
- **Smoke Release isolado** `--frames 180` com diretório de save temporário novo:
  rc=0; `192 updates, 180 frames`; descarte cenas/texturas/entidades 0/0/0;
  iluminação 0; diretório de save permaneceu ausente; ~59,8 FPS nos intervalos finais
  (`/tmp/opencode/hover-smoke-release.log`).
- **Sem nova captura/interação:** a leitura do hover não foi observada em execução
  interativa nem em captura nesta entrega (o PNG da captura anterior não tem ponteiro
  sobre as barras). Hit testing, posição e formatação foram verificados por testes
  puros; a confirmação visual/manual de energia/vida, valores baixos e escalas 75–150%
  permanece `NOT VERIFIED` e pertence ao proprietário.
- **`git diff --check`:** limpo.

## Atualização após colapso de energia e snapshot opcional (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros.
- **Testes Debug/Release:** **1.911/1.911** em cada configuração, 0 falhas/0 skips.
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos
  (`/tmp/opencode/collapse-validate-content.log`).
- **Smoke Release isolado** `--frames 180` com diretório de save temporário novo
  `/tmp/opencode/collapse-smoke-save-20261228`: rc=0; `229 updates, 180 frames`;
  descarte cenas/texturas/entidades 0/0/0; iluminação 0; diretório de save permaneceu
  ausente. O primeiro intervalo registrou 5.945,28 ms antes de ~59,5–60,1 FPS nos
  intervalos finais (`/tmp/opencode/collapse-smoke-release.log`), mesmo padrão inicial
  de F32-006 sem causa atribuída.
- **Sem prova interativa do colapso:** não houve captura nem direção física do
  personagem até energia ≤ -15 ou 26:00 nesta entrega; a correção foi verificada por
  testes puros do helper de snapshot e da transação do runner (remessa/resumo). A
  confirmação em `./play` de um único fade, avanço para 06:00 e exibição/dispensa do
  resumo noturno permanece `NOT VERIFIED` e pertence ao proprietário.
- **`git diff --check`:** limpo.

## Atualização após repetição contínua ao segurar UseTool (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros (Debug 16,87 s; Release 18,19 s).
- **Testes Debug/Release:** **1.916/1.916** em cada configuração, 0 falhas/0 skips
  (Debug 30 s 046 ms; Release 30 s 331 ms; logs `/tmp/opencode/hold-test-*.log`).
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos
  (`/tmp/opencode/hold-validate.log`).
- **Smoke Release isolado** `--frames 180` com diretório de save temporário novo:
  rc=0; `214 updates, 180 frames`; descarte cenas/texturas/entidades 0/0/0;
  iluminação 0; diretório de save permaneceu ausente (`/tmp/opencode/hold-smoke.log`).
- **Sem prova interativa do hold:** não houve clique/tecla segurados em árvore/recurso
  nem captura nesta entrega; a regra foi verificada por testes puros de
  `ToolUseHold` combinados a `ToolActionState`. A confirmação manual em `./play` do
  machado/picareta sobre árvore/recurso, da parada ao soltar/trocar item/modal/foco e
  do `C` segurado no alvo direcional permanece `NOT VERIFIED` e pertence ao
  proprietário.
- **`git diff --check`:** limpo.

## Atualização após janela de dicas apenas sob preferência (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros (Debug 13,37 s; Release 15,66 s).
- **Testes Debug/Release:** **1.917/1.917** em cada configuração, 0 falhas/0 skips
  (Debug 34 s 936 ms; Release 28 s 250 ms; logs `/tmp/opencode/hint-test-*.log`).
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos
  (`/tmp/opencode/hint-validate.log`).
- **Smoke Release isolado** `--frames 180` com diretório de save temporário novo:
  rc=0; `200 updates, 180 frames`; descarte cenas/texturas/entidades 0/0/0;
  iluminação 0; diretório de save permaneceu ausente (`/tmp/opencode/hint-smoke.log`).
- **Sem prova visual/interativa da ausência da faixa:** não houve captura nem interação
  física em `./play` nesta entrega; a regra foi verificada pela condição de estado e
  pelo teste puro de `DemoUiState`. A confirmação de que a janela preta não aparece ao
  usar ferramenta/coleta/pesca com **Dicas e diagnósticos** desligada permanece
  `NOT VERIFIED` e pertence ao proprietário.
- **`git diff --check`:** limpo.

## Atualização após hotbar dinâmica, Travar barra de ferramentas e HUD superior (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros (Debug 14,26 s; Release 11,96 s).
- **Testes Debug/Release:** **1.930/1.930** em cada configuração, 0 falhas/0 skips
  (Debug 39,01 s; Release 28,83 s).
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos.
- **Smoke Release isolado** `--frames 180`: rc=0 nas duas rodadas de verificação —
  `/tmp/opencode/smoke-32-11.log` (`337 updates, 180 frames`, descarte 0/0/0,
  iluminação 0) e `/tmp/opencode/smoke-32-11b.log` (`230 updates, 180 frames`,
  descarte 0/0/0, iluminação 0), com saves temporários isolados.
- **Sem prova visual/interativa:** não houve captura nem direção física em `./play` da
  subida da hotbar ao se aproximar da base, do topo real, da opção **Travar barra de
  ferramentas**, do fade atrás do personagem ou do deslocamento de relógio/ouro; a
  geometria, a transição e a opacidade foram verificadas por testes puros de
  `DemoHotbarPlacement`/`DemoUiState`/`DemoUiPointer`/`PlayerMenu`. A confirmação
  visual/manual permanece `NOT VERIFIED` e pertence ao proprietário.
- **`git diff --check`:** limpo.

## Atualização após saída automática de construções por contato (28/12/2026)

- **Builds Debug/Release:** 0 warnings, 0 erros (Debug 27,64 s; Release 20,47 s).
- **Testes Debug/Release:** **1.930/1.930** em cada configuração, 0 falhas/0 skips
  (Debug 33,191 s; Release 28,187 s).
- **`--validate-content src/CCChaos.Game` (Release):** 0 erros, 0 avisos.
- **Smoke Release isolado** `--frames 180` com save temporário isolado
  (`/tmp/opencode/ccchaos-exit-door-smoke`): rc=0; `1401 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0; `/tmp/opencode/exit-door-smoke.log`.
- **Sem prova visual/interativa em `./play`:** não houve captura nem caminhada física
  até o vão de saída da casa/estufa nesta entrega. A confirmação manual da saída
  automática com fade out/fade in e da entrada externa por `CheckAction` permanece
  `NOT VERIFIED` e pertence ao proprietário.
- **`git diff --check`:** limpo.

## Atualização após casa compacta 12×11, arte provisória e revisão `phase32-1` (28/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e `-c Release`
  terminaram com 0 warnings/0 erros (`/tmp/opencode/farmhouse-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **1.935/1.935** em ambas, 0 falhas/0 skips (`/tmp/opencode/farmhouse-tests-debug4.log`,
  `/tmp/opencode/farmhouse-tests-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/farmhouse-validate.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/ccchaos-farmhouse-smoke`: rc=0; `426 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0 (`/tmp/opencode/farmhouse-smoke.log`).
  Nenhum save pessoal foi tocado.
- **Sem prova visual/interativa em `./play`:** a nova planta compacta, o enquadramento
  dos móveis, a arte provisória de `Props.png` e a caminhada até a saída `(3..4,9)` não
  foram capturados nem inspecionados manualmente nesta entrega; permanecem
  `OWNER_VISUAL_REVIEW = NOT VERIFIED`.
- **`git diff --check`:** limpo.

## Atualização após cartão superior do HUD (28/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (13,97 s) e
  `-c Release` (21,55 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/hud-build-debug.log`, `/tmp/opencode/hud-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` (44 s 744 ms) e
  Release (25 s 367 ms): **1.940/1.940** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/hud-test-debug.log`, `/tmp/opencode/hud-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/hud-validate-content.log`).
- **Captura runtime Release isolada:** `--phase31-capture
  /tmp/opencode/hud-capture-20261228` rc=0; 12 PNGs (`225 updates, 12 frames; recursos
  descartados`; `/tmp/opencode/hud-capture.log`). O cartão foi inspecionado
  tecnicamente em capturas de 960×540 e 480×270 nativa (primavera, verão, outono,
  inverno, chuva): data/horário/ouro, medalhão de estação e ícones de clima legíveis.
  Três imagens representativas foram copiadas para `docs/phases/32/art/`
  (`hud-card-runtime-960x540.png`, `hud-card-runtime-escala-960x540.png`,
  `hud-card-runtime-nativa-480x270.png`). Isso não é aceite estético:
  `OWNER_VISUAL_REVIEW = NOT VERIFIED`.
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/hud-smoke-20261228`: rc=0; `189 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0 (`/tmp/opencode/hud-smoke.log`).
  Nenhum save pessoal foi tocado; o diretório de save permaneceu isolado.
- **Sem prova visual/interativa em `./play`:** não houve revisão manual do proprietário
  nem teste de interação/áudio nesta entrega; permanecem `NOT VERIFIED` e são
  exclusivos do proprietário.
- **`git diff --check`:** limpo.

## Atualização após itens do inventário jogados no chão (29/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (29,83 s) e
  `-c Release` (14,20 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/drop-build-release.log`; Debug registrado no fluxo da sessão).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **1.985/1.985** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/drop-test-debug.log`, `/tmp/opencode/drop-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Debug 0 erros/0
  avisos (`/tmp/opencode/drop-validate-content.log`).
- **Smokes Release isolados:** `--frames 60` rc=0 (`109 updates, 60 frames`; primeiro
  intervalo registrou throttling de 6.905,11 ms e depois estabilizou em ~58,6 FPS;
  descarte 0/0/0, iluminação 0) e `--frames 180` rc=0 (`189 updates, 180 frames`,
  ~59 FPS ao final, descarte 0/0/0, iluminação 0), ambos com save temporário novo
  (`/tmp/opencode/drop-smoke-release.log`,
  `/tmp/opencode/drop-smoke-release-180.log`). Nenhum save pessoal foi tocado.
- **Sem prova visual/interativa em `./play`:** não houve captura nem direção física do
  arrastar/soltar do inventário, do ícone 8×8 com sombra/salto, da coleta automática
  ou do aviso de inventário cheio nesta entrega; permanecem `NOT VERIFIED` e são do
  proprietário. O throttling inicial do smoke de 60 frames foi registrado e não
  atribuído (F32-006 continua aberto).
- **`git diff --check`:** limpo.

## Atualização após notificações de item recebido no HUD (29/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (42,40 s) e
  `-c Release` (11,35 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/pickup-build-debug.log`, `/tmp/opencode/pickup-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **2.007/2.007** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/pickup-test-debug.log`, `/tmp/opencode/pickup-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/pickup-validate-content.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/pickup-smoke-20261229` rc=0; `240 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0 (`/tmp/opencode/pickup-smoke-release.log`).
  Nenhum save pessoal foi tocado; o diretório de save permaneceu isolado.
- **Sem prova visual/interativa em `./play`:** não houve captura nem coleta física de
  itens para inspecionar as caixas do canto inferior esquerdo, o sprite, a quantidade,
  a escala de entrada, o empilhamento ou o fade nesta entrega; permanecem
  `NOT VERIFIED` e são do proprietário. O smoke não exercita aquisição de itens nem
  valida a aparência das notificações.
- **`git diff --check`:** limpo (0 erros; 98 caminhos no `git status --short`, sem
  commit/tag/push).

## Atualização após itens no chão sem sobreposição e texto das notificações nítido (29/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (8,41 s) e
  `-c Release` (10,43 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/drop-visual-build-debug.log`,
  `/tmp/opencode/drop-visual-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **2.008/2.008** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/drop-visual-test-debug.log`,
  `/tmp/opencode/drop-visual-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/drop-visual-validate-content.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/drop-visual-smoke-20261229` rc=0; `217 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0
  (`/tmp/opencode/drop-visual-smoke-release.log`). Nenhum save pessoal foi tocado; o
  diretório de save permaneceu isolado.
- **Sem prova visual/interativa em `./play`:** não houve captura nem direção física de
  dois drops consecutivos para inspecionar os sprites separados no chão, nem inspeção
  visual do nome das notificações após a remoção da sombra deslocada; permanecem
  `NOT VERIFIED` e são do proprietário. O smoke não exercita drops nem aquisição de
  itens.
- **`git diff --check`:** limpo (0 erros; 98 caminhos no `git status --short`, sem
  commit/tag/push).

## Atualização após janela de compra no estilo do Stardew Valley (29/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (2,94 s) e
  `-c Release` (2,70 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/commerce-build-debug.log`,
  `/tmp/opencode/commerce-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **2.014/2.014** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/commerce-test-debug.log`,
  `/tmp/opencode/commerce-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/commerce-validate-content.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0; `189 updates, 180 frames`;
  descarte cenas/texturas/entidades 0/0/0; iluminação 0
  (`/tmp/opencode/commerce-smoke-release.log`). Nenhum save pessoal foi tocado; o
  diretório de save permaneceu isolado.
- **Sem prova visual/interativa em `./play`:** não houve captura nem abertura do modal
  de compra para inspecionar aba única, painel de ofertas, inventário no rodapé, caixa
  de ouro, ajuda contextual, repetição do botão direito ou venda; permanecem
  `NOT VERIFIED` e são do proprietário. O smoke não exercita o modal.
- **`git diff --check`:** limpo (0 erros; 13 caminhos no `git status --short` — 4 de
  código/testes + 9 documentos —, sem commit/tag/push).

## Atualização após refino do modal de compra (29/12/2026)

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` (34,19 s) e
  `-c Release` (20,33 s) terminaram com 0 warnings/0 erros
  (`/tmp/opencode/commerce-refine-build-debug.log`,
  `/tmp/opencode/commerce-refine-build-release.log`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` (35,75 s) e
  Release (33,42 s): **2.020/2.020** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/commerce-refine-test-debug.log`,
  `/tmp/opencode/commerce-refine-test-release.log`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/commerce-refine-validate-content.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0; `275 updates, 180 frames`;
  descarte cenas/texturas/entidades 0/0/0; iluminação 0
  (`/tmp/opencode/commerce-refine-smoke-release.log`). Nenhum save pessoal foi tocado; o
  diretório de save permaneceu isolado.
- **Sem prova visual/interativa em `./play`:** não houve captura nem abertura do modal
  de compra para inspecionar o painel compacto sem abas/legenda, ausência de
  estoque/limite, ofertas esgotadas omitidas, tooltip, feedback no cabeçalho,
  inventário no rodapé, caixa de ouro, repetição do botão direito ou venda; permanecem
  `NOT VERIFIED` e são do proprietário. O smoke não exercita o modal.
- **`git diff --check`:** limpo (0 erros; `git status --short` mantém 13 caminhos
  modificados — 4 de código/testes + 9 documentos —, sem commit/tag/push).

## Atualização após lançamento de pesca com barra de carga e mordida (29/12/2026)

- **Builds:** Debug (15,58 s) e Release (12,71 s) concluídos com 0 warnings/0 erros
  (`/tmp/opencode/fishing-final-build-release.log`; build Debug observado no log da
  execução de testes).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **2.031/2.031** em ambas, 0 falhas/0 skips
  (`/tmp/opencode/fishing-final-test-release.log` e saída Debug da sessão).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos (`/tmp/opencode/fishing-final-validate.log`).
- **Smoke Release isolado:** `--frames 180 --save-directory
  /tmp/opencode/fishing-final-smoke-QMIOEJ` rc=0; `193 updates, 180 frames`; descarte
  cenas/texturas/entidades 0/0/0; iluminação 0; nenhum save pessoal acessado
  (`/tmp/opencode/fishing-final-smoke.log`).
- **Captura Phase 30 isolada:** `--phase30-capture
  /tmp/opencode/fishing-final-capture-I3zQFK` rc=0; `92 updates, 9 frames`; 9 PNGs
  gravados e copiados para `docs/phases/30/captures/`, incluindo
  `09-carregamento-lancamento-960x540.png`
  (`/tmp/opencode/fishing-final-capture.log`).
- **Inspeção de imagens estáticas:** a captura 09 exibe a barra cheia (verde) com
  `Máx` acima da cabeça no Grande Lago; a 02 exibe a bóia com `!` sobre o jogador no
  Lago Leste e nenhum painel preto de diagnóstico. Não houve teste interativo em
  `./play`, entrada física, áudio ou aceite estético; permanecem `NOT VERIFIED`.
- **`git diff --check`:** limpo (sem commit/tag/push).

## Atualização de encerramento da Fase 32 (31/12/2026)

- **Builds:** Debug e Release concluídos com 0 warnings/0 erros.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release:
  **2.036/2.036** em ambas, 0 falhas/0 skips.
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos.
- **Captura Release isolada:** `--phase31-capture /tmp/opencode/phase31-capture-visual`
  rc=0; 15 PNGs, 446 updates/15 frames, descarte cenas/texturas/entidades 0/0/0;
  nenhum save pessoal acessado.
- **`git diff --check`:** limpo. A Fase 32 foi encerrada por solicitação explícita do
  proprietário com commit, tag anotada `phase-32` e push de `main`/tag para `origin`;
  revisão manual/interativa permanece `NOT VERIFIED`; Fases 33+ não iniciadas.
