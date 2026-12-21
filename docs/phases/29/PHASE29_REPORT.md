# Fase 29 — Economia, Remessas e Comércio — Relatório Final

**Data:** 21/12/2026
**Branch/HEAD de referência:** `main` / `4581f34` (`phase-28`), com as alterações da Fase 29 consolidadas em commit local nesta data
**SDK:** .NET 10.0.403, MonoGame DesktopGL 3.8.6
**Status final honesto:** **PARTIAL** — implementação e verificações técnicas automatizadas concluídas com sucesso; o aceite visual/manual do proprietário (`§13.9` do prompt da fase) permanece **NOT VERIFIED**. Não há bloqueio técnico conhecido, mas a fase não é declarada aceita pelo proprietário neste relatório. A Fase 28 foi aceita pelo proprietário em 18/12/2026 (registro real no repositório e tag `phase-28` em `4581f34`; o prompt da Fase 29 foi preparado antes desse aceite e sua menção a `PARTIAL / NOT ACCEPTED` está superada). A Fase 30 permanece **NOT STARTED / NOT AUTHORIZED**.

> Este relatório separa deliberadamente **compilação**, **teste unitário/de integração em processo**, **validação headless**, **smoke gráfico**, **perfil/medição** e **aceite do proprietário**. Nenhuma execução de build, teste ou smoke substitui a inspeção visual e manual.

---

## 1. Estado final

| Dimensão | Status | Evidência |
|---|---|---|
| Build Debug e Release | PASS | 0 warnings, 0 erros; logs e comandos na §12 |
| Suíte automatizada | PASS | 1719/1719 em Debug e 1719/1719 em Release, 0 falhas, 0 skips |
| Validação de conteúdo (headless) | PASS | `--validate-content src/CCChaos.Game`: 0 erros, 0 avisos, exit 0 |
| Smoke gráfico Release isolado | PASS (limitado) | exit 0, `257 updates, 180 frames`, descarte limpo; não prova visual, áudio nem FPS estáveis |
| Ciclos econômicos 28 e 112 dias | PASS | 2/2 testes reais com save/load e métricas nas §11 |
| Revisão visual/manual do proprietário | NOT VERIFIED | Nenhuma captura nova da UI da Fase 29 foi produzida; checklist em §13 |
| Aceite formal do proprietário | PENDENTE | Fora do alcance do agente |
| Fase 30 | NOT STARTED / NOT AUTHORIZED | Nenhum arquivo ou sistema da Fase 30 iniciado |

O status global é **PARTIAL** apenas pela pendência de aceite visual/manual; todos os critérios técnicos verificáveis nesta árvore passaram.

## 2. Matriz de sistemas implementados e fora do escopo

### Implementado nesta fase

| Sistema | Onde | Resumo |
|---|---|---|
| Transação de contêiner | Engine (`ContainerTransaction`) | Plano, revisão esperada, validação e commit atômico único; usado pelo baú, pela economia e pelo comércio |
| Aleatoriedade determinística | Engine (`DeterministicRandom`) | SplitMix64 com seed padrão, seed 0 normalizada e `NextBounded` estrito; usado para ofertas itinerantes |
| Preços e catálogo econômico | Game (`EconomyPricing`, `economy.json`) | 40 itens reais, preços de compra/venda, qualidade e categoria, limites e validação de conteúdo |
| Carteira e ledger | Game (`Wallet`) | Saldo inicial 500g, imutável, revisão, ledger de 64 lançamentos e 256 chaves de idempotência, `LifetimeEarnings` |
| Compra/venda atômica | Game (`EconomyTrading`) | Staging em `ItemContainer` com `ContainerTransaction`; publica inventário e carteira só após validação |
| Loja e compradores | Game (`CommerceCatalog`, `CommerceState`, `CommerceService`, `commerce.json`) | Três comércios reais: armazém, comprador NPC e comerciante itinerante |
| Horários, dias, estações e desbloqueios | Game (`CommerceCatalog.EvaluateAvailability`) | Janelas `[start,end)` inclusive virada de meia-noite, dias fechados, estações/anos, flags de desbloqueio |
| Estoque e reposição | Game (`CommerceState.Restock`) | Estoque diário por oferta, estoque infinito representado por `-1`, reposição idempotente por dia |
| Comerciante itinerante | Game (`CommerceState.EnsureItinerantOffer`) | Pool autoral, oferta determinística persistida, dias de visita, estoque limitado e preços 120–300% |
| Caixa de remessa | Game (`ShippingBin`, `ShippingSession`) | Lista ordenada sem slots fixos, retirada restrita ao último grupo homogêneo no mesmo dia, venda diária agregada |
| Pagamento e resumo | Game (`ShippingBin.SellAll`, `DayTransitionRunner`) | Preço fixado no envio, pagamento D+1 com chave idempotente `shipping-payment:{day}`, resumo persistido com saldo antes/depois, total, itens e vendas diretas do dia anterior |
| Save e migração | Game (`DemoSaveData`) | Campos opcionais/aditivos no envelope v1; saves legados restauram padrões; saves D095/D096 migram |
| UI/HUD do dinheiro e comércio | Game (`DemoHudLayout`, `DemoGame.Commerce`, `CommerceMenuLayout`, `PlayerMenu.View`) | HUD `{0}g` abaixo do relógio no topo direito; saldo no inventário com fazenda e data; modais de loja/comprador/itinerante; remoção de textos poluentes |
| Validação de conteúdo e mapas | Game (`ContentValidator`, `MapAssets`, `Farm.tmj`, `Farmhouse.tmj`) | `economy.json`/`commerce.json` estritos, bindings `commerceId` em props/NPCs reais |
| Ciclos econômicos | Testes | Simulações integradas de 28 e 112 dias com saves temporários |

### Fora do escopo (não implementado)

- Fase 30 em diante (pesca, mineração, crafting, culinária, amizade, profissões, etc.).
- Remessa por NPC, profissões, habilidades, animais, missões, ferramentas de upgrade, clima novo ou festival.
- Nova arte autoral. A Fase 29 não gerou nem editou PNGs; a caixa de remessa veio da correção D096 já registrada e aprovada apenas tecnicamente.
- Multiplayer/co-op, Android, macOS, publicação/upload, commits, tags ou push.

## 3. Auditoria de ownership (KEEP / EXTEND / NEW)

| Responsabilidade | Dono | Classificação | Justificativa |
|---|---|---|---|
| `ContainerTransaction` (plano transacional, revisão, commit único) | `CCChaos.Engine/Containers/ContainerTransfer.cs`, `ItemContainer.cs` | EXTEND | Mecanismo genérico de contêineres reutilizável pelo baú, economia e comércio; 9 testes Engine-only em Contracts |
| `DeterministicRandom` (SplitMix64) | `CCChaos.Engine/Randomness/DeterministicRandom.cs` | NEW | Gerador determinístico genérico e testável sem Game; consumido pela oferta itinerante |
| Preços, categorias, qualidade, catálogo econômico | Game (`Gameplay/Economy/EconomyPricing.cs`, `economy.json`) | NEW | Regras de jogo; contêm conceitos exclusivos de CCChaos/Stardew |
| Carteira, ledger, idempotência, ganhos vitalícios | Game (`Gameplay/Economy/Wallet.cs`) | NEW | Política econômica do jogo; não pertence à Engine |
| Compra/venda direta, lojas, agenda, estoque, itinerante | Game (`EconomyTrading.cs`, `CommerceCatalog.cs`, `CommerceState.cs`, `CommerceService.cs`) | NEW | Regras de gameplay e catálogo específicos |
| Remessa, retirada do último grupo, pagamento D+1 e resumo | Game (`ShippingBin.cs`, `ShippingSession.cs`, `DayTransitionRunner.cs`) | EXTEND (Fase 29 anterior) + NEW | Reutiliza `Wallet`/`ContainerTransaction`; toda a política fica no Game |
| Save, validação de conteúdo e bindings de mapa | Game (`DemoSaveData.cs`, `ContentValidator.cs`, `MapAssets.cs`) | EXTEND | Evolução compatível do envelope v1 e validação compartilhada |
| UI/HUD do dinheiro, menus de comércio e layout | Game (`Presentation/UI/DemoHudLayout.cs`, `DemoGame.Commerce.cs`, `CommerceMenuLayout.cs`, `PlayerMenu.View.cs`) | EXTEND / NEW | Geometria de layout e composição de HUD pertencem ao Game conforme arquitetura existente |
| `JsonSaveStore`, `SimulationClock`, `ItemContainer`, `Inventory`, `SpriteBatch`/MonoGame | Engine / MonoGame | KEEP | Já atendiam; não foram duplicados nem substituídos |

**Engine não referencia Game.** O projeto `CCChaos.Engine.Contracts.Tests` referencia somente `CCChaos.Engine` e cobre `ContainerTransaction` e `DeterministicRandom`.

## 4. Melhoria real da Engine, testes Engine-only e call sites no Game

### APIs adicionadas/estendidas

- `ContainerTransaction` (`src/CCChaos.Engine/Containers/ContainerTransfer.cs`, `ItemContainer.cs`): `Begin`, `Add`, `Remove`, `Transfer`, `Validate`, `Commit`; revisão esperada, recusa de plano obsoleto e commit atômico único.
- `DeterministicRandom` (`src/CCChaos.Engine/Randomness/DeterministicRandom.cs` ou caminho efetivo em `src/CCChaos.Engine/Randomness/DeterministicRandom.cs`): SplitMix64, `DefaultSeed = 0x9E3779B97F4A7C15UL`, seed zero normaliza ao padrão, `NextBounded(int)` rejeita `<= 0`.

### Testes Engine-only

- `tests/CCChaos.Engine.Contracts.Tests/ContainerTransactionContractTests.cs` — 9 testes de contrato.
- `tests/CCChaos.Engine.Contracts.Tests/DeterministicRandomContractTests.cs` — contrato de determinismo e entradas inválidas.

### Call sites reais no Game

- `ChestSession` (baú) usa `ContainerTransaction`.
- `EconomyTrading` e `CommerceService`/`CommercePlan` usam `ContainerTransaction` para inventário e `Wallet.TryRecord`/`TryApply` para carteira.
- `CommerceState.EnsureItinerantOffer` usa `DeterministicRandom` para gerar ofertas itinerantes estáveis e persistíveis.

## 5. Modelo econômico: carteira, ledger, preços, transações e idempotência

- **Carteira imutável:** `Wallet.Gold`, `Revision`, `MaximumGold = int.MaxValue`, `LifetimeEarnings`, `Entries`, `ProcessedKeys`. Operações retornam nova instância; nunca decrementam abaixo de zero; overflow e limites são bloqueados.
- **Ledger limitado:** até 64 lançamentos recentes e 256 chaves de idempotência persistidos; tipos incluem `StartingCapital`, `Purchase`, `DirectSale`, `ShippingDeposit`, `ShippingPayment`, `ReversalRecovery` e `AdministrativeAdjustment`.
- **Ganhos vitalícios:** soma apenas de `DirectSale` positivos e `ShippingPayment`; não inclui capital inicial, depósitos de remessa (que são transferência para pagamento futuro) nem estornos.
- **Saldo inicial:** 500g (confirmado em `economy.json`).
- **Preços:** `GetBuyPrice` aplica `base × buyPricePercent × progressão` com truncamento e piso de 1 por etapa; `GetSellPrice` aplica `base × qualidade × categoria × sell × progressão` na mesma regra sequencial. Qualidade diferente de `Normal` só é aceita em `ItemCategory.Produce`.
- **Transações atômicas:** `CommerceService.PrepareBuy`, `PrepareSell`, `TryBuy`, `TrySell` validam comércio, horário/dia/estação/desbloqueio, oferta/aceitação, preço, quantidade, qualidade, estoque, limite por transação, saldo, espaço e overflow antes de publicar. `CommercePlan.Commit` revalida identidades e revisões de inventário, carteira e estado; divergência devolve `StaleState` sem mutação parcial.
- **Idempotência padrão do comércio:** chaves `commerce-buy:{commerceId}:{itemId}:{worldTicks}:{inventory.Revision}:{state.Revision}` e `commerce-sell:{commerceId}:{itemId}:{quality}:{worldTicks}:{inventory.Revision}:{state.Revision}`, com possibilidade de chave explícita; chave repetida devolve `Duplicate` sem mutação.
- **Remessa:** agrupamento por `(itemId, qualidade, preço unitário fixado)`, cálculo em `Int128`, pagamento com chave `shipping-payment:{day}`; repetição devolve `Summary=null` sem alterar saldo/ledger.

## 6. Catálogo econômico atual

### Regras gerais

- **Compra:** base × 200% (`buyPricePercent=200`).
- **Venda:** base × 100% × multiplicador de qualidade (Normal 100, Prata 125, Ouro 150, Irídio 200), categorias 100%.
- **Itens:** 40 entradas em `Content/Data/economy.json`; preços unitários crescem por etapa sem promoções sazonais especiais.

### Itens e preços de referência

| Item | Base | Compra | Venda Normal | Categoria | Compra? | Venda? |
|---|---:|---:|---:|---|---|---|
| `cropASeed` | 10 | 20 | 10 | seed | sim | sim |
| `cropBSeed` | 15 | 30 | 15 | seed | sim | sim |
| `cropAProduce` | 35 | — | 35 (Prata 43, Ouro 52, Irídio 70) | produce | não | sim |
| `cropBProduce` | 50 | — | 50 (Prata 62, Ouro 75, Irídio 100) | produce | não | sim |
| `wood` | 10 | 20 | 10 | produce | sim | sim |
| `stone` | 20 | 40 | 20 | produce | sim | sim |
| `slime` | 10 | — | 10 | produce | não | sim |
| `fertilizerQualityBasic` | 30 | 60 | 30 | fertilizer | sim | sim |
| `fertilizerSpeedBasic` | 25 | 50 | 25 | fertilizer | sim | sim |
| `fertilizerQualityQuality` / `SpeedQuality` | 60 / 50 | 120 / 100 | 60 / 50 | fertilizer | sim | sim |
| `fertilizerQualityDeluxe` / `SpeedDeluxe` | 100 / 80 | 200 / 160 | 100 / 80 | fertilizer | sim | sim |
| `sprinklerBasic` / `Quality` / `Iridium` | 100 / 300 / 900 | 200 / 600 / 1800 | 100 / 300 / 900 | sprinkler | sim | sim |
| `apricotSapling` | 200 | 400 | 200 | sapling | sim | sim |
| `cherrySapling` | 250 | 500 | 250 | sapling | sim | sim |
| `apricot` | 50 | — | 50 | produce | não | sim |
| `cherry` | 80 | — | 80 | produce | não | sim |
| Frutas variadas (`banana`, `mango`, `orange`, `peach`, `apple`, `pomegranate`) | 100–150 | — | base | produce | não | sim |
| Ferramentas (`hoe`, `wateringCan`, `axe`, `pickaxe`, `starterSword`) | 1 | — | — | tool/weapon | não | não |

### Comércios reais (`Content/Data/commerce.json`)

| Comércio | Tipo / ponto | Horário | Dias/condição | Ofertas ou aceitação |
|---|---|---|---|---|
| `farm.store` — Armazém da Fazenda | `building` / `rack.farm` | 06:00–18:00 | fechado aos domingos (`day % 7 == 6`) | vende `cropASeed` (12/dia, máx. 5), `cropBSeed` (8/dia, máx. 5), `fertilizerQualityBasic` (6/dia, máx. 3), `fertilizerSpeedBasic` (4/dia, máx. 2), `sprinklerBasic` (2/dia, máx. 1), `wood` (infinito, máx. 10); aceita `produce` e madeira/pedra/gosma, 100%, máx. 99 |
| `farm.buyer` — Vizinho da Fazenda | `npc` / `farm.neighbor` | 06:00–20:00 | — | aceita `produce` + madeira/pedra/gosma, 100%, máx. 99 |
| `farm.itinerant` — Comerciante Itinerante | `itinerant` / `table.farmhouse` | 08:00–20:00 | sextas e domingos (`day % 7` 4 e 6) | 3 ofertas/dia de pool de 10 itens, estoque 2 por oferta, preço 120–300%, máx. 1 por transação, oferta persistida e determinística |

Pool itinerante: `cropASeed`, `cropBSeed`, `fertilizerQualityBasic`, `fertilizerSpeedBasic`, `sprinklerBasic`, `sprinklerQuality`, `apricotSapling`, `cherrySapling`, `wood`, `stone`.

Exemplos determinísticos confirmados (seed `0xC0FFEE29`): dia 4 — `cherrySapling` 377, `sprinklerBasic` 222, `fertilizerQualityBasic` 73; dia 6 — `fertilizerSpeedBasic` 57, `apricotSapling` 284, `cropBSeed` 36; dia 11 — `stone` 33, `cherrySapling` 720, `cropBSeed` 44; dia 13 — `fertilizerSpeedBasic` 69, `stone` 38, `sprinklerQuality` 600; dia 20 — `fertilizerSpeedBasic` 55, `cropBSeed` 33, `wood` 16; dia 25 — `apricotSapling` 380, `fertilizerQualityBasic` 51, `stone` 48; dia 27 — `sprinklerBasic` 274, `cherrySapling` 670, `cropBSeed` 40.

## 7. Provas de atomicidade

- **Sucesso:** compras e vendas publicam inventário, carteira e estado comercial somente após `CommercePlan.Commit`; a revisão avança e o ledger registra o lançamento.
- **Falhas:** `UnknownCommerce`, `ClosedDay`, `ClosedSeason`, `ClosedYear`, `ClosedSchedule`, `Locked`, `InvalidItem`, `NotOffered`, `NotAccepted`, `InvalidQuantity`, `InvalidQuality`, `LimitExceeded`, `OutOfStock`, `InsufficientGold`, `InsufficientItems`, `InsufficientSpace`, `GoldLimitExceeded`, `AlreadyOwned`, `Duplicate` e `InvalidState` são cobertas por testes e não geram mutação parcial.
- **Concorrência lógica/estado obsoleto:** plano com revisão divergente falha com `StaleState` sem mutar inventário, carteira ou estoque.
- **Engine:** `ContainerTransaction` recusa plano obsoleto e publica uma única vez; os 9 testes de contrato comprovam isso sem Game.
- **Remessa:** falha de validação/overflow/limite no `SellAll` não muta caixa nem carteira; duplicata não paga duas vezes; na transição diária o candidato é validado antes de gravar/publicar.
- **Idempotência de chaves:** repetição de compra, venda ou pagamento devolve `Duplicate`/`Summary=null`, mantendo saldo e ledger.

## 8. Horário, calendário, reposição e itinerante

- `CommerceCatalog.EvaluateAvailability` cruza minutos do mundo (`360 + ticksIntoDay / TicksPerMinute`), janela `[start,end)` com suporte a virada de meia-noite, `closedDays` por `day % 7`, `closedSeasons`, `closedYears`, `requiresFlag` e dias de visita do itinerante.
- Dia 0 = segunda-feira, Primavera ano 1 dia 1 (`GameDate(1,0,1)`); dia 28 = Verão ano 1; dia 56 = Outono ano 1; dia 84 = Inverno ano 1; dia 112 = Primavera ano 2 (`GameDate(2,0,1)`).
- `CommerceState.Restock` é idempotente por `LastRestockDay`; estoque de loja é diário; `wood` tem estoque infinito (`-1`) com limite por transação 10.
- A oferta itinerante é criada uma vez por dia de visita com `EnsureItinerantOffer`, persistida em `CommerceState` (itens, estoque restante, preço unitário, máximo por transação) e restaurada por save/load sem recálculo divergente; consumo reduz o estoque.
- `DayTransitionRunner.TryRun` executa `SellAll`, `Restock` e `EnsureItinerantOffer` no candidato, exigindo `Pricing` para remessa e `Pricing + Weather` para comércio; valida tudo antes de publicar/gravar.

## 9. Remessas: depósito, recuperação, pagamento e resumo

- Envio por clique esquerdo (pilha inteira) ou clique direito (1 unidade); `ShippingSession`/`ShippingBin` mantêm sequência ordenada sem teto fixo de slots.
- `RetrievableCount` delimita o último grupo homogêneo (mesmo item/qualidade) recuperável no mesmo dia; retirar devolve o grupo agregado se couber no inventário e bloqueia todos os envios anteriores.
- Envios antigos continuam pendentes para venda, mas irrecuperáveis; UI avisa com `ShippingOldHint`/`ShippingOldRecovery`.
- Preço de venda é fixado no envio/pagamento e agrupado por item/qualidade/preço; `SellAll` agrega todos os pendentes, usa `Int128` e credita `Wallet.TryApply(total, "shipping", ...)`.
- Pagamento ocorre na manhã seguinte (D+1), uma única vez por dia (`shipping-payment:{day}`), mesmo em retry/relaod; `ShippingSummarySaveData` guarda dia, total, itens agregados, `BalanceBefore`, `BalanceAfter` e `DirectSaleGold` do dia anterior.
- Modal de resumo pagina 9 linhas; dispensar limpa apenas a memória e recarregar antes de novo save reexibe o resumo sem pagar novamente.
- Save v1 preserva `ShippingBin`, `RetrievableCount` e `ShippingSummary`; saves D095/D096 são inferidos/migrados; `Slots` legado de 36 posições migra para a lista.

## 10. Save/load e migrações (isolados)

- Saves de teste sempre em diretórios temporários sob `/tmp/opencode/ccchaos-29-*`, apagados no `Dispose`; nenhum save pessoal foi acessado.
- `DemoSaveData` mantém envelope v1 com campos opcionais/aditivos `Wallet`, `ShippingBin`, `ShippingSummary` e `Commerce`; ausência restaura padrões (500g, caixa vazia, sem resumo, comércio inicial) e `null` explícito é inválido.
- Validações de `Wallet`, `ShippingBin`, `ShippingSummary`, `CommerceState` e bindings `commerceId` em mapas são exercitadas por testes de persistência e pelo `ContentValidator`.
- Round-trip real de save/load foi exercitado diariamente nos ciclos de 28/112 dias via `JsonSaveStore<DemoSaveData>` e em testes de persistência específicos.

## 11. Resultados dos ciclos de 28 e 112 dias

Arquivo: `tests/CCChaos.Engine.Tests/EconomyCycleSimulationTests.cs` (2 testes; execução real com farming, árvores, estufa, clima, lojas, remessas, carteira e save/load). Resultado: **2/2 passaram, 0 falhas, 0 skips (~2,5 s)** via runner direto em Debug.

### Ciclo de 28 dias (Primavera → Verão, ano 1)

| Métrica | Valor |
|---|---:|
| Dia/data final | dia 28, `GameDate { Year=1, SeasonIndex=1, Day=1 }` |
| Ouro final | 3774 |
| Ganhos vitalícios | 3938 |
| Compras (total / transações) | 664 / 5 |
| Vendas diretas (total / transações) | 288 / 3 |
| Remessas pagas (total / dias) | 3650 / 12 |
| Depósitos totais | 15 |
| Colheitas | 80 |
| Frutos coletados (coletas) | 0 (0) |
| Perdas no inverno | 0 |
| Ledger (usados / disponíveis) | 36 / 36 |
| Revisão da carteira | 36 |
| Culturas por tipo | `cropA:8`, `cropB:72` |

Identidades conferidas: `500 - 664 + 288 + 3650 = 3774`; `ganhos 288 + 3650 = 3938`.

Cenário cobre compras iniciais (2 `cropASeed` + 2 `fertilizerQualityBasic` = 160g), `LimitExceeded`, `ClosedSchedule` às 18:00, plantio 3 `cropA` + 4 `cropB` com fertilizante em `(13,20)`, colheita dia 4 com qualidade Ouro fertilizada/Normal não fertilizada, ofertas itinerantes do dia 4, venda direta de `cropA`, envio/retirada do último grupo, bloqueio de retirada em sessão do dia seguinte, envio de `cropB`, `SellAll` D+1/idempotência, compras/plantio nos dias 5 e 12, domingo `ClosedDay`, compra de `apricotSapling` por 284 (estoque 2→1; `LimitExceeded` qty 2), save/load no meio do dia 6 preservando oferta/estoque, plantio de árvore na estufa `(5,0)`, verificação final no dia 28 (árvore `GrowthProgress=22`, não madura, 0 frutos) e auditoria contábil.

### Ciclo de 112 dias (Primavera ano 1 → Primavera ano 2)

| Métrica | Valor |
|---|---:|
| Dia/data final | dia 112, `GameDate { Year=2, SeasonIndex=0, Day=1 }` |
| Ouro final | 19591 |
| Ganhos vitalícios | 20139 |
| Compras (total / transações) | 1048 / 6 |
| Vendas diretas (total / transações) | 2305 / 15 |
| Remessas pagas (total / dias) | 17834 / 53 |
| Depósitos totais | 67 |
| Colheitas | 367 |
| Frutos coletados (coletas) | 36 (14) |
| Perdas no inverno | 12 |
| Ledger (usados / disponíveis) | 64 / 141 |
| Revisão da carteira | 141 |
| Culturas por tipo | `cropA:3`, `cropB:364` |

Identidades conferidas: `500 - 1048 + 2305 + 17834 = 19591`; `ganhos 2305 + 17834 = 20139`.

Cenário cobre compras iniciais (4 `cropBSeed` + 2 fertilizantes = 240g), plantio de 3 `cropA` + 4 `cropB` externas + 4 `cropB` na estufa, colheita de 11 no dia 4, venda/remessa, colheita de 8 `cropB` no dia 6, compra de 2 `apricotSapling` a 284 (estoque 2→0; terceira compra `OutOfStock`), árvores na estufa `(5,0)` e em sítio 3×3 livre da Farm, save/load; viradas do dia 28 Verão, dia 56 Outono e dia 84 Inverno (4 culturas externas maduras morrem na fronteira sazonal, estufa sobrevive; fertilizante externo limpo; `_deadCropLosses == 12`); replantio nos dias 28/56; árvores crescem até maturidade no dia 34; estufa produz e é coletada semanalmente nos dias 34..111 (36 frutos em 14 coletas); árvore externa não produz em Verão/Outono/Inverno; dia 112 Primavera ano 2 com crescimento 106, ambas com 1 fruto acumulado, coleta/venda de `apricot` e auditoria final.

### Balanceamento e decisões

- O saldo inicial de 500g cobre as compras iniciais (160–240g) e mantém fluxo positivo com vendas diretas e remessas, sem duplicação de ouro nem lucro infinito nos ciclos.
- Venda direta e remessa permanecem separadas no resumo e nos ganhos vitalícios; somente `DirectSale` e `ShippingPayment` entram em `LifetimeEarnings`.
- Ofertas itinerantes limitadas (estoque 2, máx. 1 por transação, preços 120–300%) evitam arbitragem ilimitada e mantêm estabilidade determinística por seed/dia.
- As métricas são evidência de simulação em processo, não benchmark de desempenho nem validação visual.

## 12. Compilação, testes, validação e smoke — comandos e resultados

Ambiente: `export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"; export PATH="$DOTNET_ROOT:$PATH"`. SDK 10.0.403.

| Verificação | Comando | Resultado |
|---|---|---|
| Build Debug | `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | exit 0, 0 warnings, 0 erros |
| Testes Debug | `dotnet test --solution CCChaos.sln -c Debug --no-build` | **1719 total, 1719 succeeded, 0 failed, 0 skipped** (~32 s; Contracts e Engine) |
| Build Release | `dotnet build CCChaos.sln -c Release --no-restore -m:1` | exit 0, 0 warnings, 0 erros (37,74 s; log `/tmp/opencode/phase29_release_build.log`) |
| Testes Release | `dotnet test --solution CCChaos.sln -c Release --no-build` | **1719 total, 1719 succeeded, 0 failed, 0 skipped** (18,526 s; log `/tmp/opencode/phase29_release_test.log`) |
| Ciclos 28/112 Debug | runner direto de `EconomyCycleSimulationTests` com saída `ITestOutputHelper` | 2/2 passed, 0 failed/skipped (~2,5 s) |
| Validação de conteúdo Release | `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game` | exit 0, `Validação de conteúdo: 0 erros, 0 avisos.` (log `/tmp/opencode/phase29_validate_content.log`) |
| Smoke Release isolado | `SDL_AUDIODRIVER=dummy timeout 90 dotnet run --project src/CCChaos.Game -c Release --no-build -- --frames 180 --save-directory /tmp/opencode/ccchaos-29-smoke-6bRCC1` | exit 0, `Encerramento normal: 257 updates, 180 frames; recursos descartados.`, cena Fazenda, descarte cena/texturas/entidades 0 (log `/tmp/opencode/phase29_smoke_release.log`; sem save gerado) |

Observações:

- O smoke usa `SDL_AUDIODRIVER=dummy` e diretório temporário vazio; não prova saída de áudio, renderização visual correta nem FPS estáveis (o FPS exibido ~59–60 não é benchmark).
- `--validate-content` é validação headless; não prova carregamento de XNB, glifos, áudio ou todos os recursos em runtime.
- O projeto `CCChaos.Engine.Contracts.Tests` referencia apenas a Engine; no filtro isolado de um teste de outro projeto a ferramenta pode retornar “Zero tests ran”, mas a suíte completa executou 1719 testes.

## 13. Inspeção visual e itens que dependem do proprietário

Nenhuma captura nova foi gerada para a Fase 29 e nenhuma imagem foi editada. As 15 capturas da Fase 28/D096 existentes não enquadram HUD de ouro, inventário com saldo, modais de loja/comprador/itinerante nem o novo layout comercial. Portanto:

- **Revisão visual da Fase 29:** `NOT VERIFIED` (não executada pelo agente).
- **Aceite estético/visual e manual:** pendente do proprietário.

Lista objetiva para o aceite manual em save isolado:

1. **HUD do dinheiro:** conferir `{0}g` no topo direito abaixo do relógio/calendário, sem cobrir hotbar, energia ou saúde, e sem textos de Remessa/Ganhos.
2. **Menu de inventário:** conferir saldo atual no canto inferior direito com nome da fazenda e data; sem textos de pendência/ganhos poluindo o layout.
3. **Loja (`farm.store`):** abrir com `CheckAction` no prop `rack.farm`; confirmar janela 06:00–18:00, fechamento aos domingos, ofertas, preços, estoque diário, limites e compra real de sementes/fertilizantes/aspersores/madeira.
4. **Erros de compra:** saldo insuficiente, estoque zerado, limite por transação, item não ofertado e inventário sem espaço.
5. **Comprador (`farm.buyer`):** abrir conversando com o NPC `farm.neighbor` via `CheckAction`; vender produção com qualidade e confirmar preço/aceitação (incluindo madeira/pedra/gosma) e bloqueios.
6. **Remessa:** depositar com clique esquerdo (pilha) e direito (unidade), acumular grupo, recuperar somente o último grupo no mesmo dia, bloquear envios antigos e conferir tooltips/avisos.
7. **Resumo e pagamento D+1:** dormir, acordar, conferir resumo paginado (dia, itens, total, saldo antes/depois, vendas diretas), saldo atualizado e ausência de pagamento duplicado ao recarregar/repetir.
8. **Comerciante itinerante (`farm.itinerant`):** comparecer à mesa da casa (`table.farmhouse`) em sexta/domingo entre 08:00 e 20:00, conferir três ofertas determinísticas, preço 120–300%, estoque 2, limite 1, persistência da oferta/estoque e fechamento fora do dia/horário.
9. **Save/load:** salvar/carregar (F5/F9 e sono), trocar de cena e reiniciar; conferir saldo, ledger, estoque, oferta itinerante, caixa/contador recuperável e resumo preservados.
10. **Regressão visual:** conferir que os ajustes do dinheiro/UI não afetaram HUD do relógio, hotbar, menus existentes nem a estética da caixa de remessa D096.

## 14. Documentação alterada

- `docs/phases/29/PHASE29_REPORT.md` — este relatório.
- `docs/PROGRESS.md` — nova seção datada da Fase 29 no topo, preservando o histórico D096/D095/Lotes e Fase 28.
- `docs/ARCHITECTURE.md` — snapshot atualizado, ownership, comércio, UI de ouro e persistência da Fase 29.
- `docs/GAME_DEVELOPMENT_GUIDE.md` — metadados, seções 16.18 e 16.19 (comércio, UI/persistência), atualização da seção 16.17, capítulo 17 (1.719 testes) e capítulo 19.
- `README.md` — estado, recursos, controles, roteiro de aceite manual e tabela de documentação.
- `docs/DECISIONS.md` — D097 (decisão de UI do dinheiro e arquitetura comercial/econômica; ver entrada).
- `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md` — nota de status atual sem alterar o escopo histórico proposto.
- `.omo/state.md` — estado atual da sessão.

## 15. Git, restrições e preservação de arquivos

- **Branch:** `main`; **HEAD anterior à consolidação:** `4581f34` (`tag: phase-28`); as alterações da Fase 29 foram consolidadas em um **commit local** em 21/12/2026, a pedido explícito do proprietário.
- **Mutações Git realizadas:** somente `git add` dos caminhos da Fase 29 e o commit local autorizado; sem `tag`, `push`, `reset`, `clean`, `checkout`, `switch`, `rebase`, `merge` ou `cherry-pick`; sem edição de `AGENTS.md` ou `global.json`.
- **Status antes do commit:** 35 arquivos modificados e 40 não rastreados (novos arquivos da Engine, Game, conteúdo, testes e documentação); `git diff --check` exit 0. Os arquivos modificados, novos e a documentação desta fase entraram no mesmo commit local.
- **PNGs de referência:** `CCChaos_Farm_Map_Current_Minimap_Reference.png` e `CCChaos_Farm_Map_Current_Screen_Reference.png` estão ausentes do working tree (removidos pelo proprietário); não foram restaurados nem tocados.
- **Arte:** nenhuma arte nova foi gerada/editada nesta fase; o recorte D096 de `Props.png` permanece como registrado em `docs/ART_PRODUCTION.md`, com aprovação estética reservada ao proprietário.
- **Saves:** apenas diretórios temporários em `/tmp/opencode`; nenhum save pessoal acessado.
- **Privacidade:** `.obsidian`, segredos e saves pessoais não foram acessados.

## 16. Pendências e próximos passos permitidos

| Pendência | Status | Impacto | Próxima ação |
|---|---|---|---|
| Aceite visual/manual do proprietário para HUD do dinheiro, inventário, lojas, comprador, itinerante, remessa/resumo e erros | NOT VERIFIED / PENDENTE | Impede declarar a Fase 29 aceita; não bloqueia funcionalidade técnica | Proprietário executar o roteiro da §13 em save isolado e aprovar/rejeitar visual e manualmente |
| Capturas de tela da UI comercial/HUD de ouro | Não produzidas | Não há evidência visual nova da Fase 29 | Gerar capturas reais em etapa autorizada, se o proprietário desejar |
| Teste em Windows ou Android | Não executado / fora do escopo | Publicação Windows não prova runtime; Android nem iniciado | Não iniciar sem autorização específica |
| Arte final/estética de assets da Fase 28 e caixa D096 | BLOCKED_OWNER_ASSET / aprovação pendente | Sem impacto técnico desta fase | Decisão do proprietário |
| Fases 30–35 | NOT STARTED / NOT AUTHORIZED | Nenhum sistema iniciado | Aguardar autorização explícita de lote/fase |

**Próximo passo permitido:** revisão e aceite do proprietário; eventual correção de UI/visual apontada por ele ou outro lote somente com autorização explícita. A Fase 30 não está iniciada nem autorizada.

## 17. Status da Fase 28 e da Fase 30

- **Fase 28:** **aceita pelo proprietário em 18/12/2026** (registro no repositório e tag `phase-28` em `4581f34`). O prompt da Fase 29 foi preparado antes desse aceite e mencionava `PARTIAL / NOT ACCEPTED`; o estado real atual é aceite, não havendo regressão da fase. Permanecem registros técnicos não relacionados (por exemplo, centro da estufa `NOT VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, revisão visual/manual).
- **Fase 30:** **NOT STARTED / NOT AUTHORIZED**. Nenhum código, conteúdo, teste ou documentação de implementação da Fase 30 foi criado.
