# Fase 29-B — Resumo Noturno de Remessas — Relatório Final

**Data:** 22/12/2026
**Branch/HEAD de referência:** `main` / `918923d` (`phase-29`)
**SDK:** .NET 10.0.403, MonoGame DesktopGL 3.8.6
**Status técnico honesto:** **PASS** nos critérios técnicos automatizados e nas capturas
de runtime; **PARTIAL/NOT VERIFIED** apenas quanto à revisão visual/estética e manual do
proprietário (gamepad não existe no repositório e foi registrado como N/A/NOT VERIFIED).
A revisão estética final é exclusiva do proprietário. A Fase 29 permanece **ACCEPTED**
(tag `phase-29`, commit `918923d`); a Fase 30 permanece **NOT STARTED / NOT AUTHORIZED**.

> Lote isolado complementar à Fase 29, sem reabrir seu escopo nem alterar preços,
> balanceamento, lojas, pagamento D+1 ou o ledger existente. Nenhuma operação Git foi
> executada (sem add/commit/tag/push). As alterações da 29-B seguem não commitadas.

## 1. Escopo entregue

- Resumo noturno automático após sono ou colapso quando a transição canônica
  (`DayTransitionRunner`) termina, antes de devolver o controle ao jogador. A liquidação
  e o crédito D+1 continuam no fluxo já existente; a UI apenas lê o snapshot.
- Visão geral por categorias reais do CCChaos, com ícone, total da categoria, indicação
  de expansão, data de apresentação e botão de confirmação; sem categorias vazias ou
  fictícias.
- Detalhe por categoria com ícone/nome localizado, quantidade exibida uma única vez,
  qualidade/variante quando aplicável, preço unitário efetivamente aplicado (`por
  unidade`) e total da linha/pilha à direita. Itens iguais são agrupados por
  `(categoria, item, qualidade, preço unitário)`; preços diferentes do mesmo item
  permanecem separados.
- Layout adaptativo ao viewport real, com painel limitado (não ocupa telas grandes),
  paginação, rodapé protegido e hit testing idêntico aos retângulos desenhados.
- Input de mouse, teclado e roda; bloqueio de input de gameplay atrás do modal; sem
  duplo fechamento ou avanço duplicado de dia. Não há gamepad no repositório.
- Snapshot imutável reconciliado com o crédito D+1 no ledger/carteira, com estado
  persistido `Pending`/`Dismissed`; abrir, redesenhar, voltar, confirmar, recarregar ou
  repetir a venda não paga nem credita novamente.
- Taxonomia determinística do Game (`crops`, `seeds`, `fertilizers`, `sprinklers`,
  `saplings`, `materials`, `other`), extensível e fixada na liquidação; `Outros` apenas
  como fallback. Sem categorias de Pesca/Mineração/Coleta até existirem esses sistemas.
- Arte pixel-art original dedicada, gerador editável, integração por IDs estáveis no
  `Content.mgcb`, manifesto, validador e runtime; capturas reais e documentação da fase.

## 2. Ownership Engine × Game

**A Engine não foi alterada — classificação KEEP.** Foram examinados `ScrollWindow`,
`MenuFocus`, `SimulationClock`, gate modal, `CompositeInputSource`, save/`JsonSaveStore`
e renderização. Esses mecanismos já cobrem rolagem/paginação visual, pausa por modal e
persistência; a paginação e a geometria do resumo são política específica do Game.
Nenhuma API da Engine recebeu tipos ou conceitos do CCChaos, e nenhum mecanismo foi
duplicado.

| Responsabilidade | Dono | KEEP/EXTEND/NEW | Justificativa |
|---|---|---|---|
| Relógio, modal/input gate, save, render e scroll | Engine | KEEP | Já atendiam; nenhuma lacuna genérica real foi identificada |
| Taxonomia de categorias e classificação de itens | Game (`Gameplay/Economy/ShippingCategoryCatalog.cs`) | NEW | Regra de domínio/economia do CCChaos |
| Snapshot de remessa enriquecido, validação e liquidação | Game (`Gameplay/Economy/ShippingBin.cs`) | EXTEND | Evolução aditiva do save v1 existente; mantém `Wallet`, ledger e idempotência |
| Projeção imutável do relatório | Game (`Gameplay/Economy/ShippingSummaryReport.cs`) | NEW | Agrupa/reconcilia a partir do snapshot persistido, sem consultar preços atuais |
| Layout adaptativo e hit testing | Game (`Presentation/UI/ShippingSummaryLayout.cs`) | EXTEND/NEW | Geometria específica da UI do resumo |
| UI, input, paginação e dispensa persistida | Game (`Presentation/UI/DemoGame.Shipping.cs`, parciais) | EXTEND | Fluxo do jogo; lê snapshot e grava dispensa pelo save normal |
| Conteúdo, localização e validação | Game (`Content/`, `ContentValidator.cs`, `TitleText.cs`) | EXTEND | Integração de novo atlas e 14 chaves localizadas |
| Captura opt-in da fase | Game (`DemoGame.Phase29bCapture.cs`, `Program.cs`) | NEW | Evidência de runtime isolada, sem alterar modos existentes |
| Testes de domínio, layout e conteúdo | Testes | NEW/EXTEND | 10 novos casos líquidos (8 de domínio + layout reescrito); suíte 1.746 |

## 3. Snapshot, datas e persistência

`ShippingSummarySaveData` foi estendido de forma **aditiva e compatível** com saves
legados (campos opcionais): `SummaryId`, `ShipmentDate`, `PresentationDate`,
`SettlementTransactionId`, `Categories` (totais por categoria) e `PresentationState`
(`Pending=0`, `Dismissed=1`). Cada linha ganhou `CategoryId` opcional. `Day` continua
sendo o dia de apresentação/manhã seguinte; os helpers resolvem:

- `ShipmentDate = max(0, day - 1)` e `PresentationDate = day`;
- `SummaryId = shipping-summary:{day}` e
  `SettlementTransactionId = shipping-payment:{day}` (mesma chave idempotente do
  crédito D+1 já existente no ledger);
- saves legados sem metadados/categorias continuam válidos e são classificados pelo
  catálogo na projeção, com identidade e datas padrão.

`ValidateSummaryStructure` rejeita estado inválido, IDs longos/com caracteres de
controle, datas incoerentes, categorias vazias, desconhecidas ou duplicadas, totais que
não reconciliam com as linhas/total geral, linhas sem categoria quando `Categories`
foi declarada, nulos e outros casos negativos. `SellAll` grava categoria por linha e
totais por categoria em ordem canônica; mantém overflow, retry idempotente e ausência
de novo crédito/summary em repetição.

`ShippingSummaryReport.Create` é uma projeção imutável que não recebe catálogo de
preços nem carteira e nunca recalcula valores com a tabela atual. A dispensa
(`DismissShippingSummary`) muda o estado persistido para `Dismissed`, sem pagar ou
creditar; a persistência usa `CaptureGameState`/`WriteSave`, com notificação de falha
quando aplicável. Reload de um relatório `Dismissed` permanece oculto; um relatório
`Pending` sobrevive a save/reload entre liquidação e dispensa. Vendas diretas, lojas,
itinerante, compras/débitos, recompensas e grants DevTools não entram no resumo.

## 4. UI, navegação e input

- **Visão geral:** cabeçalho com título, calendário e data de apresentação
  (`PresentationDate`, ex. "Primavera 6, ano 1"); linhas por categoria com ícone, total
  e chevron; total geral destacado no rodapé; botão `Confirmar` e fechamento `X`.
- **Detalhe:** nome localizado + qualidade quando aplicável, quantidade exibida uma
  única vez (`x{0} - {1} ouro por unidade`), total da linha à direita; `Voltar` retorna
  à visão geral no mesmo local. O tooltip do cursor mostra data de envio
  (`ShipmentDate`) e detalhes do item na visão de detalhe.
- **Paginação e adaptação:** `ShippingSummaryLayout` calcula painel centralizado de até
  420×206 unidades lógicas (`min(Size - 12, 420×206)`), linhas de 18/20 (overview, até
  6 por página) e 26/29 (detalhe, até 5 por página); botões e linhas permanecem dentro
  do painel e sem sobreposição em 320×200, 480×270, 800×600 e 1280×720. Em telas
  grandes o painel não se estica pelo viewport inteiro. `RowAt` usa exatamente os
  mesmos retângulos desenhados, rejeitando gaps e rodapé.
- **Mouse:** selecionar/abrir categoria, selecionar linha, páginas anterior/próxima,
  voltar, fechar, confirmar e roda do mouse para paginar.
- **Teclado:** setas/`MoveUp`/`MoveDown` navegam a seleção com wrap e acompanham a
  página; `Confirm` (`CheckAction`/`AdvanceDialogue`/`UseTool`) abre a categoria
  selecionada ou confirma no detalhe; `CancelDialogue`/`ToggleMenu` (`Esc`/`E`) voltam
  do detalhe à visão geral e fecham na visão geral; `HotbarNext`/`HotbarPrevious` e
  `MoveRight`/`MoveLeft` paginam. O foco/seleção é visível.
- **Barreiras:** `UpdateShippingSummary` roda antes do gameplay; o modal pausa o
  `SimulationClock` e entra no gate modal, bloqueando input de gameplay atrás. O retorno
  após a dispensa impede duplo fechamento/avanço de dia.
- **Estado vazio:** um bin vazio não gera snapshot (`SellAll` retorna `Summary=null`);
  `HasPendingShippingSummary` fica falso e o modal não abre. Defensivamente, a UI
  dispensa relatório sem categorias. Essa é uma decisão de produto; por isso não há
  captura de um modal vazio.
- **Gamepad:** o repositório não possui suporte a gamepad; não foi implementado nem
  verificado (N/A / NOT VERIFIED).

## 5. Arte e conteúdo

Arte original autorizada especificamente para a 29-B (pixel art assistida por
ferramentas/IA, inspirada no gênero Stardew Valley 1.6 PC, sem copiar/traçar
composição, paleta ou assets de terceiros):

- `src/CCChaos.Game/Content/Sprites/UI/ShippingSummary.png`: 128×64 RGBA 8-bit, 32
  células 16×16 (8×4, 22 cores), alfa binário `{0,255}`, sem texto/números/logos, sem
  blur/AA/bilinear; SHA-256 `78ca4d92ed902d88460bb2fd231121343b12ad6978803f53867afd8e5887898a`.
- Fonte editável: `docs/phases/29b/art/generate_shipping_summary_atlas.py`
  (Python/Pillow, matrizes ASCII autorais, paleta própria, validação de dimensões,
  32 frames e alfa binário). Reexecução verificada byte-idêntica ao PNG existente.
- Preview ampliado nearest-neighbor em
  `docs/phases/29b/art/ShippingSummary_preview_8x.png`.
- Contrato `ShippingSummaryAtlas` (32 frames 0–31: categorias, chevron, back, confirm,
  close, prev, next, lua, moeda, faísca, cantos/ornamentos, calendário, ledger,
  `NightTile`, crate, barn, wheat, star, seal).
- Integração: `Content/Content.mgcb` (`Sprites/UI/ShippingSummary.png`,
  `ColorKeyEnabled=False`); `Content/Manifests/assets.json`
  (`sprite.ui.shippingsummary`, state `provisional`, consumer runtime);
  `ContentValidator` valida referência e 128×64 e registra `AssetUsage.ShippingSummary`.
- Localização: 14 chaves novas `ShippingSummary*`/`ShippingCategory*` em pt-BR e en
  (`TitleText.cs` + `title-text.json`, 250 chaves por idioma); o fixture legado de
  `ContentValidatorTests` recebe as chaves novas.
- Nenhum PNG/atlas autoral existente foi editado; os geradores históricos bloqueados não
  foram executados. A aprovação estética é do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

## 6. Capturas de runtime

Modo opt-in `--phase29b-capture <diretório absoluto novo/vazio>`, com save temporário
isolado (`/tmp/ccchaos-phase29b-{pid}-{guid}`), sem anotações sobre o modal, usando
`renderer.CaptureFrame` no backbuffer efetivo e recusando conflitos com outros modos,
`--personal` e `--dev-tools`. Fixture real: dia 5 (apresentação "Primavera 6, ano 1"),
26 pilhas, `ShippingBin.SellAll` total **3118** (carteira 500→3618), categorias crops
1933/14 linhas, seeds 60/2, fertilizers 155/3, sprinklers 400/2, saplings 450/2,
materials 120/3. O pacote Release está em
[`captures/`](captures/README.md):

| Arquivo | Dimensão | Conteúdo |
|---|---|---|
| `01-overview-960x540.png` | 960×540 | Visão geral, UI 100%, 6 categorias |
| `02-detail-crops-page1-960x540.png` | 960×540 | Detalhe de colheitas, página 1/4, UI 100% |
| `03-detail-crops-page2-960x540.png` | 960×540 | Detalhe de colheitas, página 2/4, seleção de linha |
| `04-overview-480x270.png` | 480×270 | Visão geral compacta, UI 100% |
| `05-overview-ui150-page2-960x540.png` | 960×540 | Visão geral, UI 150%, página 2/2 |
| `06-detail-crops-ui150-page2-960x540.png` | 960×540 | Detalhe de colheitas, UI 150%, página 2/5 |
| `07-overview-ui75-960x540.png` | 960×540 | Visão geral, UI 75% |
| `08-detail-crops-ui75-page1-960x540.png` | 960×540 | Detalhe de colheitas, UI 75%, página 1/4 |

As capturas foram geradas na Release (`91 updates, 8 frames`) e inspecionadas pelo
agente: o botão `Confirmar` aparece completo nas escalas 100/150/75 e em 480×270, sem
clipping ou sobreposição. A revisão estética/manual do proprietário permanece
`NOT VERIFIED`.

## 7. Verificações executadas

Baseline anterior à 29-B: 1.736 testes aprovados em Debug e Release (Fase 29 aceita).
Após a 29-B:

| Verificação | Resultado |
|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | 0 warnings, 0 erros |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | 0 warnings, 0 erros |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | **1746/1746 passed**, 0 failed, 0 skipped |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | **1746/1746 passed**, 0 failed, 0 skipped |
| `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game` | exit 0, 0 erros, 0 avisos |
| Smoke Release isolado (`--frames 180 --save-directory <tmp>`, `SDL_AUDIODRIVER=dummy`) | exit 0, `239 updates, 180 frames`, descarte limpo |
| Captura Release `--phase29b-capture /tmp/opencode/phase29b-capture-release` | exit 0, `91 updates, 8 frames`, 8 PNGs |
| `git diff --check` | limpo |

Logs temporários: `/tmp/opencode/phase29b_release_build.log`,
`phase29b_release_tests.log`, `phase29b_validate.log`, `phase29b_smoke.log`,
`phase29b_capture_release.log`; captura Debug em `/tmp/opencode/phase29b-capture-debug`.

Testes novos/atualizados:

- `tests/CCChaos.Engine.Tests/ShippingSummaryTests.cs` (8 casos): catálogo
  determinístico; `SellAll` categorizado/reconciliado; dia 0; snapshot preserva preços
  persistidos mesmo com `EconomyPricing` alterado e separa mesmo item/qualidade com
  preços diferentes; fallback legado; validações negativas de metadados/categorias/
  estados; retry idempotente sem duplicar crédito/summary; round-trip JSON real
  `Pending`/`Dismissed` sem alterar carteira/ledger.
- `tests/CCChaos.Engine.Tests/ShippingSummaryLayoutTests.cs` (reescrito, 6 métodos):
  paginação overview/detalhe, adaptação em 320×200/480×270/800×600/1280×720, contenção
  de controles, não sobreposição de linhas/rodapé, `RowAt` idêntico ao desenho com
  rejeição de gaps/rodapé e painel limitado em viewport grande.
- `ContentValidatorTests` e `TitleIntegrationTests` atualizados pelas 14 chaves novas.

## 8. Matriz de aceite A–P

| ID | Critério | Status | Evidência |
|---|---|---|---|
| A | Exibição automática após sono/colapso na transição canônica; UI só lê snapshot; sem pagar/criar ledger | PASS | `DayTransitionRunner` + `DemoGame.Shipping.cs`; testes de domínio e integração; crédito D+1 preservado |
| B | Visão geral com data, categorias reais, ícone/total/expansão, total geral e confirmação; sem categorias vazias | PASS | `ShippingSummaryLayout`, capturas 01/04/05/07; `ShippingCategoryCatalog` |
| C | Detalhe com nome localizado, quantidade única, qualidade, preço unitário efetivo e total; agrupamento e preços distintos separados | PASS | `ShippingSummaryReport`; `ShippingSummaryTests.ReportPreservesPersistedPrices...`; capturas 02/03/06/08 |
| D | Taxonomia Game determinística/extensível; `Outros` apenas fallback; sem categorias fictícias | PASS | `ShippingCategoryCatalog`, teste de classificação real; `materials` cobre madeira/pedra/slime |
| E | Snapshot imutável reconciliado com crédito D+1; não recalcula com catálogo atual; exclui vendas diretas/lojas/compras/grants | PASS | `ShippingSummaryReport`, `ShippingBin.ValidateSummaryStructure`, teste de preço alterado 9999 e retry idempotente |
| F | Persistência Pending/Dismissed, reload seguro, legado compatível, sem duplo crédito, migração aditiva | PASS | Campos opcionais v1 + helpers; teste de round-trip JSON real e validação negativa |
| G | Layout adaptativo, painel limitado em tela grande, sem clipping/sobreposição, hit testing fiel e paginação | PASS | `ShippingSummaryLayoutTests`; capturas 480×270 e UI 100/150/75 |
| H | Mouse: selecionar/abrir categoria, rolar, confirmar/voltar | PASS (implementação/testes de layout) | `UpdateShippingSummary`; `RowAt`/botões no layout; validação manual física pelo proprietário NOT VERIFIED |
| I | Teclado: seleção, confirmação, Escape volta do detalhe ao overview | PASS (implementação/testes) | Ações `Confirm`/`CancelDialogue`/`ToggleMenu`/setas/roda; validação manual física pelo proprietário NOT VERIFIED |
| J | Gamepad | NOT VERIFIED / N/A | Repositório não possui suporte a gamepad; nada implementado |
| K | Foco/seleção visível, bloqueio de gameplay atrás, sem duplo fechamento/avanço de dia | PASS | Gate modal/pausa do clock; despacho antes do gameplay; dispensa única com persistência |
| L | Estado vazio: preferencialmente não abrir; sem dados antigos | PASS | `SellAll` vazio retorna `Summary=null`; `HasPendingShippingSummary=false`; dispensa defensiva de relatório sem categorias |
| M | Fronteira Engine/Game e auditoria de reutilização | PASS | Engine inalterada (KEEP); nenhuma API recebe domínio do CCChaos; documentação de ownership |
| N | Arte original 29-B, sprites separados, RGBA/alfa binário, sem texto/logos, integração Content/MGCB/manifesto/validador e proveniência | PASS (técnico) | PNG 128×64, 22 cores, hash e preview; fonte editável; manifesto `provisional`; **aprovação estética do proprietário NOT VERIFIED** |
| O | Conteúdo, validação headless, localização e ausência de regressão de `TitleText` | PASS | `--validate-content` 0/0; 250 chaves/idioma; testes de conteúdo/título |
| P | Testes automatizados, smoke, captura runtime, documentação e escopo isolado | PASS | 1746/1746 Debug/Release; builds 0/0; smoke exit 0; 8 capturas reais; docs 29-B; `git diff --check` limpo |

## 9. Limitações e itens NOT VERIFIED

- **Aprovação visual/estética do proprietário:** `NOT VERIFIED`. As capturas são
  evidência de runtime e foram inspecionadas pelo agente, mas não substituem o aceite
  visual/humano; o atlas permanece `provisional` no manifesto.
- **Gamepad:** não suportado no repositório; não implementado e não verificado.
- **Interação física manual:** cliques/teclas reais em sono/colapso, reload e dispensa
  devem ser conferidos no roteiro manual (`PHASE29B_TEST_PLAN.md`); os testes cobrem
  domínio, persistência, geometria e conteúdo, e a captura exercita o caminho de
  desenho real, sem provar o input físico humano.
- **Estado vazio sem captura:** por decisão de produto o modal não abre sem remessas
  com valor; não existe tela vazia a capturar.
- **Plataformas:** execução em Windows/Android não foi testada; apenas Linux/DesktopGL
  foi executado. Nenhum benchmark de desempenho foi prometido.
- **Sem commit/tag/push:** as alterações 29-B permanecem no working tree; a tag
  `phase-29` e o histórico da Fase 29 não foram modificados.

## 10. Próximo passo permitido

Revisão visual/manual do proprietário sobre as 8 capturas e o roteiro de testes, com
eventual aprovação estética e consolidação Git somente se expressamente autorizada.
**Nenhuma fase posterior foi iniciada; a Fase 30 permanece NOT STARTED / NOT
AUTHORIZED.**

## 11. Adendo — correção pós-relato: resumo bloqueado ao dormir (23/12/2026)

Após o relato do proprietário (“Eu acabei de dormir e não apareceu a tela”),
identificou-se que `DemoGame.CaptureGameState` atribuía `ShippingSummary = null` ao
DTO. O init setter rejeita `null` explícito para reservar o caso a JSON inválido; com
DevTools ativo, a captura do snapshot de desenvolvimento lançava `JsonException` antes
da transição, bloqueando o sono sem gravar save e sem publicar o resumo. A correção
usa `DemoGame.AttachOptionalShippingSummary`, que omite o campo quando ausente e o
anexa quando presente, sem enfraquecer o contrato do DTO. O teste
`OptionalSummaryCaptureSkipsNullAndPreservesPendingSnapshot` cobre a regressão.
Verificação atualizada: builds Debug/Release 0/0, **1.747/1.747** testes em Debug e
Release, `--validate-content` 0/0 e `git diff --check` limpo. As demais seções deste
relatório permanecem como registro histórico do lote original.
