# Arquitetura

## Snapshot atual (atualizado em 01/01/2027)

Este documento descreve a arquitetura implementada e preserva o histórico de decisões de cada fase. O snapshot abaixo orienta a leitura; os capítulos seguintes detalham contratos e a evolução.

- **Estado atual (atualizado em 01/01/2027):** versão **0.3.2**, correspondente à **Fase 32 aceita e encerrada** (commit `9cbd1d9`, tag anotada `phase-32`, `main`/tag no `origin`); a **Fase 33 — Auditoria técnica, evolução compatível da Engine e amostra independente**, executada em 31/12/2026 e **aceita e encerrada formalmente pelo proprietário em 01/01/2027**, está consolidada no commit de encerramento marcado com a tag anotada `phase-33` (`main` e tag no `origin`). Registro da auditoria da Fase 33 (31/12/2026): **2.083/2.083** testes em Debug e Release (47 novos sobre 2.036), builds 0/0, `--validate-content` 0/0, smoke Release do Game rc=0, `--profile 1800`/`--scene-cycles 2` rc=0 após `F33-004` e amostra Release isolada em duas execuções com save/load e PNG 768×448. Os pacotes locais em `artifacts/release/0.3.2/` (Linux x64/Windows x64, `SHA256SUMS`, `release_package.py verify` rc=0; `release.json` dirty) continuam os da versão 0.3.2 aceita. Revisão manual/visual/estética, áudio, input físico e Windows permanecem `NOT VERIFIED`; a Fase 34 não está autorizada. No encerramento de 01/01/2027, a agenda autorada do `farm.neighbor` foi ampliada com rotina de Fazenda/casa e variante `winter:1`, sem alteração de código de runtime ou API da Engine; o corte final registrou **2.086/2.086** testes em Debug e Release (2.083 da auditoria + 3 novos) e a adoção da **The Unlicense** (`LICENSE`), com exceções de terceiros preservadas.
- **Fase 33 — Auditoria da Engine, evolução compatível e amostra independente (31/12/2026; aceita e encerrada em 01/01/2027 com a tag anotada `phase-33`):** sobre a HEAD `8aecbef`, auditoria em `docs/phases/33/` com dois `EXTEND` genéricos e compatíveis: `AreaWorldState.Enumerate()`/`struct Enumerator` sem boxing em `src/CCChaos.Engine/World/WorldState.cs` (`GetAll()` preservado; 4 call sites quentes do Game adotados) e escrita limitada durante a serialização em `JsonSaveStore<T>` via `BoundedWriteStream` privado (`src/CCChaos.Engine/Persistence/JsonSaveStore.cs`), mantendo status, mensagem de limite, flush e publicação atômica. Nenhum módulo de gameplay compartilhado foi criado (F33-003): mecanismos ficam na Engine e regras/dados em cada jogo. Remediações no Game: cache por revisão em `ForagingSession` (`F32-002`: 2.752 B/frame → 0 B/1.000 chamadas; caches invalidados em `AdvanceDay`/`CollectAt`/`PlantWildSeed`/`ChopWildTree`) e expectativa `Textures == 0` nos diagnósticos com remoção de `TextureCreated()/TextureDisposed()` mortos (`F33-004`; `--profile 1800` e `--scene-cycles 2` voltaram a rc=0). Nova amostra independente **Lumen Drift Portability Sample 1.0.0** em `src/CCChaos.Engine.PortabilitySample/` (somente `CCChaos.Engine` + MonoGame; mapas Tiled `courtyard.json`/`terrace.json` 24×14 próprios, texturas procedurais sem PNG, `SampleWorldSession` pura, host `PortabilitySampleGame : Game`, save próprio `drift-save.json` schema v1 e CLI `--version`/`--frames`/`--save-directory`/`--capture`) e 25 testes em `tests/CCChaos.Engine.PortabilitySample.Tests/` (16 de comportamento + 5 de `SampleArchitectureTests` + 4 de `SolutionArchitectureTests`: grafo/feche sem `CCChaos.Game`) + 18 contratos Engine-only novos em `tests/CCChaos.Engine.Contracts.Tests/` (inclui `EnginePublicApiBoundaryTests`, `RenderingSettingsContractTests`, `ParticlePoolContractTests`; 105 casos no projeto) + 4 testes de forragem em `tests/CCChaos.Engine.Tests/`. Verificação: builds Debug/Release 0/0; **2.083/2.083** testes em Debug e Release (0 falhas/0 skips; 47 novos sobre 2.036); `--validate-content` 0/0; smoke Release do Game rc=0; `--profile 1800` e `--scene-cycles 2` Release rc=0 (descarte 0/0/0; `Cenas/texturas 1/0`); amostra Release isolada rc=0 em 1ª execução (`load=Missing`, save próprio) e 2ª execução no mesmo save (`load=Loaded`, estado determinístico, PNG 768×448, descarte 1/1 renderer, 2/2 texturas, 4 luzes próprias, 0 entidades ativas). `F32-006` (throttling inicial em Wayland) observado em 3 runs controlados como variância de aquecimento/compositor (primeiro intervalo 39,7/33,5/36,4 FPS; depois 59,5–59,8 estáveis), `NOT VERIFIED` como defeito da Engine. `F32-005` (Minas) permanece decisão futura do proprietário. Revisão visual/manual/áudio/HiDPI/Windows `NOT VERIFIED`; Fases 34+ não iniciadas. Detalhes em `ENGINE_REUSE_AUDIT.md`, `ENGINE_CAPABILITY_PARITY.md`, `NEW_GAME_GUIDE.md` e `PHASE33_REPORT.md` em `docs/phases/33/`.
- **Fase 31 — Coleta Silvestre e Ecologia Sazonal (27/12/2026; aceita em 27/12/2026 com tag `phase-31`):** **1.895/1.895** testes em Debug e Release, builds 0/0, `--validate-content` 0/0, smoke Release isolado de 180 frames exit 0 e captura Release isolada com 12 PNGs byte-idênticos; corte consolidado em commit local sobre `33dcbb5` (`phase-30`) e marcado com a tag anotada `phase-31`, sem push. A Engine estendeu `TileGridQuery` com `GridReachability`, `Reachable` e `SelectCandidates` (3 testes Engine-only em Contracts.Tests, call sites reais em `ForagingSession`); `DeterministicRandom`, `ContainerTransaction`, `ScreenFade`, relógio/save/render/input permaneceram **KEEP**. O Game recebeu `foraging.json` v1 (19 itens `Forage` + `sap`, 9 pools, 3 arbustos, 3 árvores silvestres, evento `amberBloom`), `Gameplay/Foraging/*` (catálogo, validador, sessão, transação, persistência aditiva em `DemoSaveData`, atlas), integração em `DayTransitionRunner`/`DemoGame`/`DemoScene`/economia/UI, o mapa original jogável `EcologyGrove.tmj` (60×42, 7 zonas, retorno interativo `toFarm`) com acesso pela trilha sul da `Farm` por contato (`toEcologyGrove` em (60,74), `requiresInteraction: false`) e fade out/fade in de área via `ScreenFade` (`_areaFade`) em `DemoGame`, e arte provisória original (`ForagingIcons.png`, `ForagingSprites.png`, `EcologyTerrain*.png`, manifesto `provisional`). A Fase 31 foi **aceita formalmente pelo proprietário em 27/12/2026** (tag `phase-31`) com arte provisória e 12 capturas; a arte final segue exclusiva do proprietário (`BLOCKED_OWNER_ASSET`), os registros técnicos do agente (Gate O `PARTIAL`, percurso físico manual e observação manual do fade `NOT VERIFIED`) permanecem históricos. Em 28/12/2026 foi iniciada a **Fase 32 — Revisão estrutural e técnica abrangente**, contínua, com linha de base e auditoria inicial em `docs/phases/32/`. Na mesma data, a pedido do proprietário, o menu Opções recebeu **Corrida automática** (`TitleKey.MenuAutoRun`/`PlayerMenuPreferences.AutoRun`, padrão ligado, persistida em `title-options.json` e compatível com catálogos antigos): correr é o movimento normal e `Shift` desacelera para caminhada; desligada, `Shift` volta a correr. O HUD de estamina/vida passou a usar barras verticais originais desenhadas em código no canto inferior direito (energia 12×72, vida 12×54, gap de 2 px, sem número em repouso, subindo acima da hotbar em escalas altas) e, ao pairar o ponteiro sobre uma barra visível, `DemoPlayerMeterTooltipView` mostra `atual/máximo` sem caixa à esquerda das barras. O colapso obrigatório de energia (≤ -15) ou às 26:00 deixou de ser bloqueado pelo snapshot opcional de `--dev-tools`, conclui a transação canônica do `DayTransitionRunner`, desperta às 06:00 do dia seguinte e publica o resumo noturno de remessas pendente; sono voluntário e avanço explícito do painel continuam exigindo snapshot válido. Também em 28/12/2026, a repetição contínua ao segurar `UseTool` passou a iniciar o próximo golpe de ferramenta após um impacto repetível enquanto o botão continua pressionado e o alvo permanece danificável (`ToolUseHold`; soltar, trocar item, cancelar, abrir modal ou perder foco encerram). Também em 28/12/2026, a janela preta de dicas deixou de ser forçada por feedback de ferramenta/coleta/pesca/combate ou aviso de liberação quando `ShowDiagnosticsAndHints` está desligada; `DemoUiState.ShouldShowHintStrip` centraliza a regra e só a exibe com a preferência ativa e sem menu/prompt de sono/painel de desenvolvedor. Também em 28/12/2026, a pedido do proprietário, a hotbar passou a subir ao topo da tela quando o personagem se aproxima da borda inferior (ou fica atrás dela), com a opção **Travar barra de ferramentas** (`Lock Toolbar`, `PlayerMenuPreferences.LockToolbar`, default `false`) mantendo-a fixa na base e reduzindo a opacidade quando o personagem fica atrás; sem HUD superior visível a barra elevada ocupa `y = 4` em 480×270, e com dicas/cabeçalho visíveis fica logo abaixo dele; o cartão superior do HUD (data/estação/clima/horário e ouro) desce junto (`TopHudOffsetY = 17` em 480×270 desde o redesenho do cartão em 28/12/2026) quando a barra ocupa o topo. Em 28/12/2026, a pedido do proprietário, as saídas internas `toFarm` da casa (`(15..16,20)`) e da estufa (`(9..10,14)`) deixaram de exigir `CheckAction` (`requiresInteraction:false`) e passaram a sair automaticamente por contato com o mesmo fade out/fade in de `_areaFade`; as entradas externas `toFarmhouse`/`toGreenhouse` seguem interativas, `TransitionInteraction.TriggersOnContact` centraliza o teste de contato usado por `DemoScene.Update` e `TransitionInteractionTests` foi atualizado. Todas essas mudanças foram **Game EXTEND** e a Engine permaneceu **KEEP**; suíte em **1.930/1.930** testes em Debug e Release. Ainda em 28/12/2026, a pedido do proprietário, a casa padrão foi compactada ao padrão sem expansões (**12×11**, interior útil 10×7), com cama vertical no canto inferior direito, TV/previsão no canto superior esquerdo, mesa/cadeira, planta, tapete e saída automática em `(3..4,9)`; quatro props de `Props.png` foram redesenhados como arte provisória original (preview em `docs/phases/32/art/`, `OWNER_VISUAL_REVIEW = NOT VERIFIED`), a revisão de conteúdo passou a `phase32-1` e a migração reconcilia atores e objetos colocados na casa (Game **EXTEND**, Engine **KEEP**; **1.935/1.935** testes em Debug e Release). Ainda em 28/12/2026, a barra superior do HUD foi redesenhada como cartão original compacto com data/estação/ano, horário, clima (`HudCardAtlas` + `DemoHudCardView`, arte provisória original `HudCard.png` 128×32) e ouro no rodapé, com geometria dinâmica `GetHudCardBounds`, recuo para não sobrepor as barras em 150% e offset 17 da hotbar elevada (**1.940/1.940** testes em Debug e Release, Game **EXTEND**, Engine **KEEP**, `OWNER_VISUAL_REVIEW = NOT VERIFIED`). **Revisão pós-aceite da Fase 31 em 31/12/2026:** o mapa ecológico único foi substituído por sete mapas focados (`phase31-2`, hub `ecologyMeadow` + seis satélites), `foraging.json` passou a 7 mapas/11 pools com budgets próprios, árvores silvestres reutilizam `Sprites/Objects/FarmProps` via `WildTreeAtlas` (frames 0–11 de `ForagingSprites` aposentados em runtime), `WildTreeAtlas` e suíte completa em **2.032/2.032** testes Debug/Release, `--validate-content` 0/0 e 15 capturas Release/Debug byte-idênticas; Engine **KEEP**. Em 31/12/2026 a Fase 32 foi encerrada por solicitação explícita do proprietário, consolidada em commit, marcada com a tag anotada `phase-32` e enviada ao remoto (`main` e tag), com suíte final **2.036/2.036** testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0 (15 PNGs, 446 updates/15 frames, descarte 0/0/0); revisão manual/interativa e aprovação estética permanecem `NOT VERIFIED`; Fases 33+ não foram iniciadas à época (a Fase 33 foi executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com tag phase-33).
- **Fase 30 — Pesca (25/12/2026; aceita em 26/12/2026 com tag `phase-30`):** implementada e verificada tecnicamente (**1.825/1.825** testes em Debug e Release no corte final, `--validate-content` 0/0, smoke Release isolado de 180 frames, captura Release isolada com 8 PNGs), consolidada em commit local e marcada com a tag anotada `phase-30`, sem push; a pesca teve 1.796/1.796 testes no fechamento original e o corte final inclui as correções de comércio. A Engine recebeu `DeterministicRandom` estendido (`Restore`, `Derive`, `DeriveSeed`, `NextInt`, `NextDouble`, `NextBool`), `HoldInputTracker<T>`, `FixedStepTimeline`, `SimulationPauseController<T>` e `TileGridQuery` (componentes, `Depth` e `CanPlace`), com testes Engine-only e call sites reais; o Game recebeu `fishing.json` (19 espécies, 2 regiões, 3 varas, 3 iscas, 2 acessórios, covos), minijogo determinístico, coleção, HUD/feedback textual, integração com economia/remessa/save e transição diária. Sob D104/D105, os 30 itens de pesca ganharam o atlas provisório original `Sprites/Fishing/FishingIcons.png` (128×64, frames 0–29, manifesto `provisional`) e `iconTextureAsset` opcional por item (global de farming preservado), com fonte/preview e 8 capturas runtime em `docs/phases/30/captures/`; a Engine permaneceu **KEEP** nessa etapa de arte/captura. Arte final pendente do proprietário (`BLOCKED_OWNER_ASSET`), revisão visual/estética/manual do proprietário `NOT VERIFIED` e gate E `PARTIAL` (interação física gráfica não exercitada). A Fase 30 foi **aceita formalmente pelo proprietário em 26/12/2026** (tag `phase-30`) com arte provisória (`FishingIcons.png`) e 8 capturas runtime; a arte final segue exclusiva do proprietário (`BLOCKED_OWNER_ASSET`), a Fase 31 foi iniciada posteriormente, em 27/12/2026, e os registros técnicos do agente (Gate N `NOT VERIFIED`, Gate E `PARTIAL`) permanecem históricos.
- **Estado local:** o runtime está no encerramento da Fase 33 (executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com a tag anotada `phase-33`; `main` e tag no `origin`), sucedendo o corte final aceito da Fase 32 (`9cbd1d9`, tag `phase-32`, versão 0.3.2, `main`/tag enviados ao `origin`, que incorporou a revisão pós-aceite da Fase 31), e as fases 27–31 (F28 aceita em 18/12/2026, `phase-28`/`4581f34`; F29 aceita em 22/12/2026, `phase-29`; F30 aceita em 26/12/2026, `phase-30`; F31 aceita em 27/12/2026, `phase-31`). O runtime deixou de se limitar aos assets da Fase 25; os assets atuais incluem os de 28–33 (incluindo a amostra independente, seus mapas e texturas procedurais) registrados em `docs/ART_PRODUCTION.md`.
- **Produtos:** `CCChaos.Engine` é a biblioteca de mecanismos reutilizáveis; `CCChaos.Game` é o jogo DesktopGL que a exercita; `CCChaos.Engine.PortabilitySample` (“Lumen Drift”) é a amostra independente que prova a portabilidade da API pública sem referenciar o Game. Engine e Game evoluem juntos; a amostra é consumidor de prova, não um terceiro jogo de produção.
- **Runtime:** .NET 10 (`net10.0`) e MonoGame DesktopGL 3.8.6. A Engine referencia o pacote MonoGame para compilação; o Game seleciona e inicializa o backend.
- **Dependências:** `Game → Engine`, `Tests → Engine` e `Tests → Game`; `CCChaos.Engine.Contracts.Tests → Engine` somente; a partir da Fase 33, `CCChaos.Engine.PortabilitySample → Engine` (+ MonoGame) e `CCChaos.Engine.PortabilitySample.Tests → PortabilitySample + Engine` (+ MonoGame + xunit.v3), ambos sem referência direta ou transitiva ao Game. A Engine **não referencia** o Game. Testes usam xUnit v3/Microsoft Testing Platform e são executáveis, não pacotes redistribuíveis.
- **Fase 29 (Lotes A, B, C e D):** o proprietário aceitou a Fase 28 em 18/12/2026. O Lote A concluiu a auditoria/baseline e o Lote B adicionou `ContainerTransaction` à Engine (`Begin`, `Add`, `Remove`, `Transfer`, `Validate`, `Commit`; revisão esperada, recusa de plano obsoleto e commit atômico único), com call site `ChestSession` no Game e 9 testes Engine-only. O Lote C adicionou no Game a fundação de economia (`EconomyPricing`/`economy.json`, `Wallet` e `EconomyTrading` atômico sobre o inventário e a carteira, com integração a save, validação de conteúdo e transição diária) e 61 testes novos; a Engine permaneceu **KEEP**. O Lote D acrescentou no Game a remessa diária, pagamento via `Wallet` motivo "shipping", resumo persistido/modal paginado e o prop `shipping.farm`/`farmhouse.shipping`. A correção D095 substituiu a grade de 36 slots por uma sequência ordenada sem limite fixo, sessão `ShippingSession`, retirada somente do último envio no mesmo dia e migração do save anterior; acrescentou pixel art própria no atlas; a correção D096 refinou retirada/contagem/posição/arte. A Fase 29 foi então completada (Lotes E–H): `Content/Data/economy.json` (40 itens), `Wallet` imutável com ledger e idempotência, `CommerceCatalog`/`commerce.json`, `CommerceState`/`CommerceService` transacionais (loja com horário/dia/estoque/limites, comprador NPC e comerciante itinerante determinístico persistido), UI/HUD do dinheiro conforme o Stardew Valley, save v1 aditivo/migrável, validação de conteúdo/bindings em `Farm.tmj`/`Farmhouse.tmj`, ciclos econômicos de 28/112 dias e documentação. A Fase 30 foi autorizada e implementada depois, em 25/12/2026, e aceita em 26/12/2026; o trabalho da Fase 29 foi consolidado em commit local em 21/12/2026, a pedido do proprietário, e fechado em novo commit local marcado com a tag anotada `phase-29` após o aceite formal de 22/12/2026, sem push.
- **Estado automatizado (22/12/2026, Fase 29 aceita + extração Engine):** **1.736 testes** aprovados em Debug e Release, 0 falhas/0 skips; validação de conteúdo Release 0 erros/0 avisos; smoke Release isolado exit 0 (`854 updates, 180 frames`, descarte limpo); a revisão Engine × Game promoveu `TileCollision.HasLineOfSight` e `CCChaos.Engine.UI.TooltipPlacement`, acrescentou `DeterministicRandom.NextSingle()` e fez `DeveloperPanelState` reutilizar `ScrollWindow`, com testes Engine-only; o segundo NPC interativo `farm.traveler` (diálogo/agenda, sem comércio) e o comerciante itinerante `farm.itinerant` (NPC na Fazenda) foram adicionados com revisão `phase29-2` e reconciliação de saves `phase29-1`/`phase25-1`; o modal comercial não duplica mais a ação "Fechar" sem itens e foram refinados `rack`/`ForecastBoard` (TV) sob autorização do proprietário; ciclos econômicos reais de 28 e 112 dias com save/load e auditoria contábil. A revisão visual/manual foi aprovada pelo proprietário no aceite formal da Fase 29 em 22/12/2026 (`phase-29`); não há capturas novas da UI comercial. Histórico D096: **1.616 testes** aprovados em Debug e Release, 0 falhas/0 skips (1.600 antes dos 16 novos casos da correção D096); builds 0 warnings/0 erros; validação de conteúdo 0/0 na Release; smoke isolado de 180 frames na D096 com descarte 0/0/0 e iluminação 0 (`239 updates, 180 frames`, sem prova de 60 FPS estáveis) e captura Release isolada de 15 PNGs (`147 updates, 15 frames`, `/tmp/opencode/ccchaos-d096-capture-1797757751`, sem quadro enquadrando a caixa; preview de atlas confirma a nova arte) e pacote de **15 capturas reais** da Fase 28 (resolução do destino, ex. 960×540 RGBA na janela padrão 960×540 `Integer` 2×, `--phase28-capture` com save temporário isolado; cenário 7 `07-greenhouse-accessible-farm.png` com a estufa à esquerda da casa). O baú da Fase 28 fica em frente à casa e semeia 28 itens de teste só em jogo novo; a estufa fica a oeste da casa, separada por um campo aberto (`x36..42,y6..11`, 7×6, 29/12/2026) e as portas da casa e da estufa exigem `requiresInteraction` via `CheckAction` (não entram por contato). `GreenhouseState.Default` e `FromNormalPlaySave` entregam a estufa `Restored` em jogo novo e saves normais; `Unrestored` permanece fixture técnica explícita (`CreateUnrestored`/`FromSaveData`), e o gate `GreenhouseRules.CanEnterInterior` é aplicado ao portal, à troca de cena por F3 e ao plantio de cultura em `DemoScene.PlantSeed`. Na virada sazonal externa, cultura incompatível ou pronta para colher morre, o fertilizante é limpo e o solo preparado permanece; cultura multiestação em crescimento sobrevive com progresso/fertilizante e a estufa preserva ambos. O plantio de árvores frutíferas usa `FruitTreePlanting` (solo não arado, estufa restaurada e consumo de 1 muda), é validado em 8 slots periféricos não sobrepostos e o centro da estufa permanece `NOT VERIFIED`; o clique direito acumula retiradas unitárias no `ContainerCursor` da Engine via política. O override de data da devtools sincroniza `WorldTime`, `Farming.LastProcessedDay` e `FruitTrees.LastAdvancedDay`, usa clima determinístico e rejeita alvos inválidos sem fechar o jogo; a transição diária recebe a coleção candidata de árvores frutíferas na cena de despertar. A preferência "Dicas e diagnósticos" (`DemoUiState.ShowDiagnosticsAndHints`) inicia desligada no modo interativo e só é ativada por escolha do jogador; os modos scripted mantêm a baseline diagnóstica visível, exceto o modo de captura, que oculta cabeçalho/dicas e marcadores demonstrativos para registrar os estados. A evidência visual das fases anteriores está em `docs/art/25/`; a Fase 28 tem 15 capturas reais com arte provisória (dois atlas, ícones, tilesheet da estufa e mapa) em `artifacts/phase28-owner-review/`, mas a revisão visual/manual do proprietário permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` e a arte autoral final `BLOCKED_OWNER_ASSET`. Em 18/12/2026, sob autorização explícita do proprietário, apenas os recortes de baú, casa e cama em `Sprites/Objects/Props.png` foram refinados visualmente pelo agente com crops e dimensões preservados (demais recortes intactos; exceção registrada em `docs/ART_PRODUCTION.md`); em 20/12/2026 o proprietário autorizou a nova pixel art própria da caixa de remessa, substituindo o recorte anterior por uma caixa de madeira aberta original (11 cores opacas, alfa binário, bbox `(2,3,30,30)`) e mantendo os demais recortes. A captura Release isolada da D096 cobriu 15 PNGs sem enquadrar a caixa; a arte foi conferida por preview de atlas em ampliação nearest-neighbor, com aprovação estética ainda do proprietário. O perfil isolado de 1.800 frames repetido no lote pré-Fase 29 concluiu com exit 0 e `drawAllocatedBytes=0` nos quatro cenários, sob throttling histórico próximo de 1 FPS registrado; não valida 60 FPS estáveis.
- **Escopo à época (Fase 28):** a Fase 28 foi aceita pelo proprietário em 18/12/2026. Registros técnicos ainda anotados: plantio no centro da estufa (`NOT VERIFIED`), recarga de água, aquisição comercial de fertilizantes/mudas/aspersores coberta pela Fase 29, arte final (`BLOCKED_OWNER_ASSET`), revisão visual/manual (`OWNER_VISUAL_REVIEW = NOT VERIFIED`) e benchmark de escala. As fases 0–27 têm implementação e registros; a Fase 28 tem qualidade, fertilizantes, aspersores, árvores frutíferas, estufa jogável a oeste da casa com porta de entrada interativa e saída automática por contato, morte sazonal externa, gate técnico `Unrestored/Restored` centralizado (portal, F3 e plantio) e 15 capturas reais de runtime, com arte provisória (`Phase28Icons.png`, `FruitTrees.png`, `FarmGreenhouse.png` e mapa/tiles da estufa). A Fase 29 está implementada e verificada tecnicamente até o Lote H: além da transação de contêineres, o Game tem a economia (preços, carteira, ledger, trocas atômicas), lojas/comércio (Armazém da Fazenda, Vizinho comprador e Comerciante Itinerante determinístico persistido), a remessa com envios ordenados sem limite de slots fixos, retirada apenas do último grupo no mesmo dia, pagamento D+1 e resumo paginado, e a UI do dinheiro (desde 28/12/2026 o saldo `{0}g` integra o cartão superior do HUD com data/estação/clima/horário; saldo/fazenda/data no inventário, sem Remessa/Ganhos). O prop usa pixel art própria de 32×32 adicionada a `Props.png` sob autorização explícita. A Fase 29 foi aceita formalmente pelo proprietário em 22/12/2026 (tag `phase-29`), sem remessa por NPC ou profissões. A Fase 30 — Pesca foi implementada e verificada tecnicamente, recebeu arte provisória original e 8 capturas, e foi aceita formalmente pelo proprietário em 26/12/2026 (tag `phase-30`, commit local), incorporando as correções finais de comércio. A Fase 31 — Coleta Silvestre e Ecologia Sazonal foi implementada e verificada tecnicamente em 27/12/2026 sobre `33dcbb5` (`phase-30`) e **aceita formalmente pelo proprietário em 27/12/2026** (commit local e tag `phase-31`, sem push): `foraging.json` v1 (19 itens `Forage` + `sap`, 9 pools, 3 arbustos, 3 árvores silvestres, evento `amberBloom`), `Gameplay/Foraging/*`, spawn no `DayTransitionRunner`, mapa `EcologyGrove.tmj` (7 zonas, retorno interativo `toFarm`) com acesso sul por contato na `Farm` (trilha `x=60..61`, `y=59..74`, gatilho `toEcologyGrove` em (60,74) sem `requiresInteraction`, spawn `fromEcologyGrove` em (60,72), placa em (59,73)) e fade out/fade in de área reutilizando `ScreenFade` (`_areaFade`), e arte provisória original com 12 capturas reais; a Engine estendeu `TileGridQuery` com `GridReachability`/`Reachable`/`SelectCandidates` (3 testes Engine-only). A suíte está em 1.895/1.895 testes em Debug e Release, `--validate-content` 0/0, smoke e captura Release isolados rc=0; os registros técnicos do agente permanecem com Gate O `PARTIAL` e revisão estética/manual `NOT VERIFIED` (arte provisória, não final). Em 28/12/2026 a Fase 32 — Revisão estrutural e técnica abrangente foi iniciada como revisão contínua (linha de base e auditoria inicial em `docs/phases/32/`), seguida no mesmo dia da opção **Corrida automática** (`Auto Run`, padrão ligado; `Shift` caminha) no menu Opções, persistida em `title-options.json` (Engine **KEEP**), do HUD vertical de estamina/vida, da leitura `atual/máximo` ao pairar sobre as barras e da correção do colapso obrigatório sob `--dev-tools` (energia ≤ -15 ou 26:00 conclui o dia às 06:00 e exibe o resumo noturno) da repetição contínua ao segurar `UseTool` após impacto repetível enquanto o alvo continua danificável e da barra de dicas exibida somente com **Dicas e diagnósticos** ativa e sem modal/painel aberto (**Game EXTEND**, **Engine KEEP**; 1.917/1.917 testes em Debug e Release). Co-op/multiplayer foi removido; Android/macOS estão fora do escopo. Windows x64 foi cross-published, mas não executado. Em 31/12/2026 a Fase 31 recebeu revisão pós-aceite: sete mapas ecológicos (`EcologyMeadow`, `EcologyGrove`, `EcologyNursery`, `EcologyShaded`, `EcologyBramble`, `EcologyBeach`, `EcologyAmberGlade`), 11 pools em `foraging.json`, árvores de `FarmProps.png` por `WildTreeAtlas`, 15 capturas e 2.032/2.032 testes; Engine **KEEP**. A Fase 32 foi encerrada em 31/12/2026 com commit, tag anotada `phase-32` e push de `main`/tag para `origin`, suíte final **2.036/2.036** testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0; a identidade de versão é **0.3.2**, com build local em `artifacts/release/0.3.2/` (Linux x64/Windows x64, `SHA256SUMS`, `release_package.py verify` rc=0; `release.json` dirty na época por alterações de versão/README, posteriormente consolidadas em `8aecbef`); revisão manual/interativa e aprovação estética permanecem `NOT VERIFIED`; Fases 33+ não foram iniciadas à época (a Fase 33 foi executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com tag phase-33).
- **Publicação:** o pipeline local self-contained (`scripts/publish.sh`) gera arquivos e somas, sem upload. A build local atual é a **0.3.2** em `artifacts/release/0.3.2/` (Linux x64/Windows x64, `SHA256SUMS`, `release_package.py verify` rc=0). Não há release publicado; o material original está sob **The Unlicense** ([`LICENSE`](../LICENSE), `SPDX-License-Identifier: Unlicense`), com exceções de terceiros em [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md) e auditoria/limitações em [`PHASE33_LICENSE_REPORT.md`](phases/33/PHASE33_LICENSE_REPORT.md). Os pacotes locais 0.3.2 existentes antecedem essa adoção e não incluem `LICENSE`.

### Mapa de dependências e inicialização

```text
CCChaos.sln
├── src/CCChaos.Engine                 (class library; MonoGame.Framework.DesktopGL)
├── src/CCChaos.Engine.PortabilitySample (amostra independente; referencia Engine)
├── src/CCChaos.Game                   (DesktopGL; referencia Engine; Content/, Data/)
├── tests/CCChaos.Engine.Tests         (referencia Engine e Game)
├── tests/CCChaos.Engine.Contracts.Tests (referencia Engine)
└── tests/CCChaos.Engine.PortabilitySample.Tests (referencia Sample e Engine)

Game: Program → DemoGame (MonoGame Game)
  → configuração, catálogo de perfis, assets e áudio
  → TitleFlow (título) ou DemoScene (mundo)
  → SceneManager, SimulationClock, sistemas Game-owned
  → SpriteRenderer, câmera, UI, save

Amostra: Program → PortabilitySampleGame : Game
  → SampleWorldSession pura, mapas Tiled próprios e texturas procedurais
  → SpriteRenderer/câmera/UI e JsonSaveStore<SampleSaveData> (drift-save.json)
```

O `Game` possui o `GraphicsDevice`, o `ContentManager`, o renderer e o gerenciador de cenas; cenas e sistemas do jogo recebem essas dependências explicitamente. Estado transitório de sessão (posição, animação, entrada, menu aberto) é separado do estado persistente (`WorldState`, farming, recursos, inventário, baú, relógio, NPCs e perfil), validado antes de trocar a sessão e serializado em JSON versionado. O título e o jogo compartilham o catálogo local, mas mantêm fluxos de atualização e desenho distintos.

### Fase 25: hub Farm/Farmhouse, contêineres e revisão de conteúdo

- **Mapas de produção:** apenas `Farm` (100×75, outdoor) e `Farmhouse` (12×11 desde 28/12/2026 — antes 32×22; indoor, interior útil 10×7). `Courtyard`, `Room` e `Arena` não são registrados; fixtures genéricas de teste não pertencem ao conteúdo publicado.
- **Engine / contêineres:** `ItemStack`, `ItemContainer`, `ContainerTransfer`, `ContainerTransaction`, `ContainerCursor` e `IContainerPolicy` são genéricos, sem catálogo ou regra de farming. `ContainerCursor` aceita uma `IContainerPolicy` opcional para acumular retiradas unitárias compatíveis até `MaxStack` e pré-valida a capacidade inteira em `TryPlace`/`TryReturn` (recusa atômica, sem movimento parcial). `ContainerTransaction` prepara operações em cópias de trabalho, captura `ExpectedRevision`, mantém `Validate` sem consumir o plano e aplica todos os snapshots alterados somente em `Commit`; plano obsoleto ou segundo commit é recusado com `StaleState` sem mutar nenhum contêiner, e transferências no mesmo contêiner validam o candidato final. O Game injeta a política do `ItemCatalog`; o baú usa 36 slots e a mochila continua com 12.
- **Engine / áreas:** `AreaGraph` registra áreas e links por IDs opacos, valida destinos e alcançabilidade. O Game resolve os links de `MapAssets` e mantém spawns, clima, recursos e política de transição.
- **Casa, baú e portas:** a casa é uma cena real compacta 12×11 (interior útil 10×7, cols 1–10 / rows 2–8), sem baú nem lareira, com cama vertical 16×32 no canto inferior direito `(160,112)`, previsão/TV no canto superior esquerdo `(40,56)`, mesa `(80,64)`, cadeira `(64,64)`, planta `(16,112)`, tapete, janela e saída automática `toFarm` em `(48,144)` (linha 9, colunas 3–4); `start` em `(48,96)`, `wake`/`sleep` em `(144,128)`. Os props de cama/mesa/cadeira/planta usam arte provisória original de `Props.png` (manifesto `provisional`, `OWNER_VISUAL_REVIEW = NOT VERIFIED`). O baú de 36 slots fica em frente à fachada na Fazenda, tile `(84,12)`, mantendo o ID `farmhouse.chest`; em jogo novo recebe 28 itens de teste da Fase 28 (`Phase28TestChest`), e saves restaurados preservam o conteúdo salvo. A caixa de remessa (`farmhouse.shipping`) fica no tile `(74,17)` (px `1184,272`), com footprint sólido de 32×16 em `x74..75,y17` e prop `shipping.farm`; seu `propId` `shippingBin` usa o recorte próprio 32×32 em `Props.png`, com footprint 32×16 e offset visual `(0,-16)`. A caixa de ferramentas (`rack.farm`) foi movida para a esquerda, no tile `(72,17)` (px `1152,272`, footprint 32×16 em `x72..73,y17`), e a antiga célula `(87,12)` ficou livre. A remessa guarda um grupo recuperável correspondente ao último item/qualidade enviado (inclusive repetidos unitários acumulados); retirar o grupo zera o contador e bloqueia os envios anteriores, que continuam pendentes para venda noturna. As portas externas de entrada da casa (`toFarmhouse`) e da estufa (`toGreenhouse` em `(39,11)`) exigem `CheckAction` porque declaram `requiresInteraction`; as saídas internas `toFarm` da casa (linha 9, colunas 3–4 desde a compactação de 28/12/2026; antes linha 20, colunas 15–16) e da estufa (`(9..10,14)`) têm `requiresInteraction:false` e saem automaticamente ao pisar na região, com o mesmo fade out/fade in, e as demais transições sem a flag continuam por contato. A estufa fica a oeste da casa, separada por um campo aberto, em `x36..42,y6..11`, com portal `toGreenhouse` em `(39,11)` e spawn externo `greenhouseDoor` em `(39,14)`; jogo novo e saves normais carregam a estufa `Restored`, restando `Unrestored` como fixture técnica do gate. A sessão do baú (`ChestSession`) usa `ContainerTransaction` e cursor de 1 slot para retirada, depósito, troca e resolução; cada commit confere a revisão do inventário e compensa snapshots se a publicação falhar. A remessa usa `ShippingSession`: prepara a alteração dos slots do inventário e da lista de envios, valida a revisão e publica ambos; a sessão não tem cursor de troca nem capacidade de 36 slots. Fechar, F5, sono e F9 não podem omitir ou duplicar uma pilha.
- **Revisão de conteúdo:** o save carrega `contentRevision` (`phase32-1`); a revisão anterior imediata é `phase29-2`, com `phase29-1` (somente traveler) e `phase25-1` mais antigas. Saves legados sem revisão (`null`) e essas três revisões são aceitos; as revisões anteriores exigem baús, reconciliam uma vez os NPCs ausentes (`phase25-1` adiciona `farm.traveler` e `farm.itinerant`; `phase29-1` adiciona apenas `farm.itinerant`; `phase29-2` não sintetiza NPCs, sempre preservando estados existentes e mantendo `farm.neighbor` ausente inválido) e reconciliam a casa compacta: jogador/NPCs em `farmhouse` inválidos (fora dos limites, célula sólida ou sobre transição) vão para `GetSpawn("start")`; objetos colocados válidos são mantidos e os inválidos são realocados deterministicamente no primeiro tile livre usando o footprint real (`getProp`/`PlaceableCatalog`, fallback 1×1), falhando com `InvalidDataException` se não houver espaço. Antes da primeira gravação de save legado é preservada uma cópia `.phase25-recovery`. Revisão desconhecida e bloco de baú ausente no formato atual são rejeitados.
- **Demonstração:** o NPC `farm.neighbor` (comprador `farm.buyer`) e o NPC `farm.traveler` (somente diálogo `farm.traveler`, sem `commerceId`) usam roster/agenda/patrulha locais; o combate com gel é opt-in por sessão diagnóstica na clareira de treino, nunca no jogo novo normal.

### Onde ler em seguida

| Assunto | Referência |
|---|---|
| Estrutura, renderização e recursos | seções abaixo e [Guia de desenvolvimento](GAME_DEVELOPMENT_GUIDE.md) |
| Decisões e contratos `Dnnn` | [DECISIONS.md](DECISIONS.md) |
| Evidência datada por fase | [PROGRESS.md](PROGRESS.md) |
| Auditoria de publicação | [GITHUB_READINESS.md](operations/GITHUB_READINESS.md) |

## Estado e máquina de referência (histórico)

> Os dados desta seção descrevem a máquina usada no levantamento inicial e não são requisitos do projeto. Caminhos pessoais foram removidos; um checkout limpo não depende deles.

Levantamento de 01/11/2026. Plano aprovado pelo proprietário na mesma data, incluindo dependências, referência de compilação MonoGame na engine e VS Code Microsoft nativo ao lado do Flatpak. Valores observados por comandos locais. As restrições iniciais de acesso foram removidas; o runtime gráfico e o pipeline foram exercitados nas fases seguintes.

| Item | Evidência |
|---|---|
| CPU | Intel Core i5-3330, 4 núcleos e 4 threads, nominal 3,00 GHz |
| RAM utilizável | `MemTotal: 3894628 kB`, aproximadamente 3,71 GiB; capacidade física nominal não confirmada |
| Swap | aproximadamente 8,2 GiB |
| GPU enumerada | Intel integrada Ivy Bridge, PCI `8086:0152`; nome do lspci: Xeon E3-1200 v2/3rd Gen Core Graphics Controller |
| Driver | kernel `i915`; pacote Mesa `1:26.1.1-2`, libglvnd `1.7.0-3` |
| Sistema | Manjaro Linux rolling x86_64; kernel `6.18.49-1-MANJARO`; glibc `2.43+r22+g8362e8ce10b2-2` |
| Sessão | `XDG_SESSION_TYPE=wayland`, `WAYLAND_DISPLAY=wayland-0`, `DISPLAY=:0` |
| OpenGL | acesso liberado: Intel HD Graphics 2500, aceleração direta, OpenGL core/compatibility 4.2 e GLES 3.0, Mesa 26.1.1 |
| .NET | SDK oficial 10.0.403, MSBuild 18.9.15, runtime 10.0.14; instalado em diretório isolado do usuário e executado com sucesso |
| MonoGame instalado | templates e ferramentas 3.8.6; pipeline clássico e carregamento de PNG/SpriteFont validados em `net10.0` |
| MonoGame aprovado para adoção | 3.8.6 estável, anúncio oficial em 26/10/2026; pacotes NuGet datados de 08/10/2026 |
| Editor | Microsoft VS Code nativo 1.144.0 em diretório do usuário; C# Dev Kit 3.40.215, C# 2.160.4; Flatpak 1.139.1 preservado |
| Git | 2.55.0; repositório inicializado após liberação de acesso, commit inicial `5665135`; nenhum remote configurado |

Na primeira inspeção, restrições de acesso permitiam apenas llvmpipe; após a liberação, o renderer Intel acelerado foi confirmado. `glxinfo` consulta o caminho GLX/XWayland da sessão Wayland; na Fase 2, a janela da demo também foi encontrada por `xprop` e capturada por `import`, confirmando acesso X11/XWayland nessa execução. O pacote Manjaro SDK 10.0.111/runtime 10.0.11 instalado pelo proprietário falha por exigir GLIBC_2.44 no host com glibc 2.43. A distribuição oficial isolada preserva o sistema e funciona. A Fase 9 mede os cenários reais desta demo; não extrapola para mundos maiores ou outras máquinas.

## Estrutura aprovada

```text
CCChaos.sln
global.json
Directory.Build.props
.editorconfig
.gitignore
.config/dotnet-tools.json
.vscode/                  configuração de build, execução e debug
src/CCChaos.Engine/        class library SDK-style; referência: template mglib
src/CCChaos.Engine.PortabilitySample/  amostra independente da Engine (Fase 33)
src/CCChaos.Game/          executável DesktopGL, Content/ e Data/
tests/CCChaos.Engine.Tests/
tests/CCChaos.Engine.Contracts.Tests/  contratos independentes da Engine
tests/CCChaos.Engine.PortabilitySample.Tests/  testes da amostra independente (Fase 33)
docs/                     README.md, ARCHITECTURE.md, DECISIONS.md, PROGRESS.md e GAME_DEVELOPMENT_GUIDE.md
docs/phases/              relatórios, planos, auditorias e evidências por fase (28–33)
docs/phases/33/           auditoria de reuso, paridade, guia de novo jogo e relatório da Fase 33
README.md
```

A solução atual tem seis projetos: os três iniciais da Fase 1 e, posteriormente, `CCChaos.Engine.Contracts.Tests`, `CCChaos.Engine.PortabilitySample` e `CCChaos.Engine.PortabilitySample.Tests`. `Game → Engine`, `Sample → Engine`, `Contracts.Tests → Engine`, `Engine.Tests → Engine + Game` e `Sample.Tests → Sample + Engine`; a Engine nunca referencia o jogo e a amostra nunca referencia o Game direta ou transitivamente. O executável do jogo cria `Game`, configura o backend e conecta os sistemas da engine; o jogo consome apenas API pública. Não criar pastas de subsistemas antes de sua fase.

O Lote 1 da Fidelidade 5.0 reorganizou mecanicamente `src/CCChaos.Game/` sem alterar namespaces ou APIs: `Gameplay/Input` (ações e barreira), `Gameplay/Npc`, `Gameplay/Farming` (o módulo antes em `Farming/`), `World`, `Presentation/UI`, `Presentation/Rendering`, `Presentation/Audio`, `Persistence` e `Diagnostics`. `Program.cs`, `DemoGame.cs`, `DemoConfiguration.cs`, `ContentValidation/`, `Content/` e `Data/` permanecem na raiz do projeto. A Engine não foi dividida em novas pastas: a infraestrutura de mouse continua em `CCChaos.Engine.Input`.

Os [guias oficiais de plataformas](https://docs.monogame.net/articles/getting_started/platforms.html) recomendam class libraries para compartilhar código (`mglib`); Android tem pacote e executável próprios (`mgandroid`). **Escolha aprovada:** class library, compartilhando fontes e APIs, sem prometer uma única DLL para todos os backends. Quando Android entrar no escopo, compilar os mesmos fontes contra seu pacote MonoGame e validar em seu próprio projeto de plataforma. Não adicionar Android nem um Shared Project agora.

A biblioteca usa tipos MonoGame e precisa de uma referência para compilação. O proprietário aprovou a referência de compilação ao pacote DesktopGL no projeto da engine desktop, como exceção limitada à regra de backend somente no `.csproj` do jogo; seleção de runtime, inicialização e código específico continuam no executável. Não assumir que `PrivateAssets` transforma uma assembly DesktopGL em portátil. O template `mglib` 3.8.6 inspecionado usa `net9.0` e `MonoGame.Framework.Native` com `PrivateAssets=All`; para a engine desktop será usado o pacote DesktopGL aprovado e `net10.0`.

## Renderização e tempo

Defaults aprovados: mundo em pixels; tiles 16×16; resolução interna 480×270; janela inicial 960×540; UI em viewport lógica escalada para a resolução interna, em passe sem câmera. O fato de 270 não ser múltiplo de 16 é permitido: a borda mostra tiles parciais, considerados no culling.

Na Fase 2, um `RenderTarget2D` fixa a resolução interna. Compor com `PointClamp`, escala inteira e letterboxing; um modo `fit` opcional permite escala fracionária com pixels de larguras desiguais. Impor área cliente mínima de 480×270 no desktop; se o display não comportar esse mínimo, solicitar uma decisão sobre resolução/modo. A câmera preserva posição contínua e alinha a origem desenhada à grade interna depois de aplicar o zoom. Nomear coordenadas world, camera e screen explicitamente; conversões consideram barras e escala. Ao minimizar, não criar targets com dimensão zero.

Usar o fixed timestep do MonoGame a 60 updates/s e VSync configurável, habilitado inicialmente. Contar UPS e FPS separadamente usando tempo real monotônico. Não adicionar interpolação ou loop próprio sem evidência em telas de maior refresh rate.

Desde a Fase 1, overlay alternável com FPS, UPS, tempos de update/draw, intervalo entre frames, coletas de GC e bytes alocados no thread do jogo. Manter amostras numéricas sem coleções temporárias e atualizar texto fora do trecho medido. CPU de `Draw` não é tempo de GPU; alocações desse thread não representam todos os threads. Aquecer antes de avaliar estado estável e informar separadamente o custo dos diagnósticos.

## Recursos e fronteiras de plataforma

| Recurso | Criação e descarte propostos |
|---|---|
| `Game` e `GraphicsDeviceManager` | startup do jogo; encerramento pelo ciclo de vida do MonoGame, sem segundo dono do device |
| `SpriteBatch`, targets e texturas procedurais | componente de renderização que os criou; descarte explícito uma única vez |
| Texturas, fontes e áudio via pipeline | `Game.Content`; reutilizar esse `ContentManager`, que possui e descarrega os assets |
| JSON e dados de jogo | jogo possui definições; engine oferece leitores/validação somente quando necessários |
| Cenas | gerenciador mantém a cena ativa; sair da cena libera recursos próprios, não assets emprestados |

Código de backend e chamadas específicas de OS ficam no startup e configuração da plataforma, ressalvada a referência de compilação aprovada acima. Não expor SDL, GL ou Vulkan pela API da engine.

Seams Android: métricas do display na Fase 2, fonte de input na Fase 3, localização do storage na Fase 8. Cada uma nasce fina, sem uma camada genérica de serviços. Assets compilados pertencem ao target; dados JSON exigirão acesso compatível com assets empacotados Android, sem supor caminhos graváveis ou diretório de trabalho. A forma de empacotamento será verificada quando essa plataforma entrar no escopo.

## Conteúdo, mapas e extensão

Pipeline clássico `.mgcb` + `MonoGame.Content.Builder.Task` + manifesto local, versões explícitas. JSON UTF-8 em `Data/`, copiado para a saída e carregado via `System.Text.Json`. Textos do jogador ficam nesses dados. Sem shaders próprios, compiladores adicionais ou wrapper duplicando `ContentManager`.

Subset inicial de Tiled: mapas finitos `orthogonal`, `right-down`, layers de tiles com array numérico de GIDs, tilesets atlas embutidos, propriedades tipadas de tile (`solid: bool`) e object layers com pontos/retângulos sem rotação. Pontos/retângulos identificam spawn e gatilhos; propriedades de gatilho descrevem destino/entrada sem lógica de gênero. Respeitar GID 0 e `firstgid`. Rejeitar explicitamente flags de transformação até implementá-las; nunca tratá-las como IDs. Sem base64, compressão, mapas infinitos, grupos, imagens por tile, polígonos ou templates externos inicialmente. Base: [formato JSON oficial do Tiled](https://doc.mapeditor.org/en/stable/reference/json-map-format/).

Extensibilidade será demonstrada por uma cena e comportamento definidos no projeto do jogo usando a API pública, sem alterar a engine. Introduzir somente o contrato de cena necessário na Fase 3; não registrar tipos por reflection nem criar um framework de plugins.

## Validação e primeiro protótipo

- Antes do bootstrap: template descartável em `/tmp`, `net10.0`, PNG e fonte realmente processados e carregados; fechar a compatibilidade local.
- Fase 1: restore, build Debug/Release sem warnings, testes de lógica determinística existente, smoke `--frames 120`, janela e diagnósticos. Não criar teste vazio só para ter contagem.
- Fase 2: testes de escala, viewport e coordenadas; revisão visual de grade 1 px, barras, resize e câmera.
- Primeiro protótipo controlável na Fase 3: personagem provisório geométrico, movimento normalizado, duas cenas; repetir transições e observar memória/recursos depois do aquecimento. Animação chega na Fase 4, mapa e colisão na Fase 5.
- Testes xUnit nunca instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`. Integração gráfica roda separadamente; validação visual fica com o proprietário.
- Host remoto/CI não identificado. Na Fase 1, propor CI Linux/Windows se existir hospedagem adequada; não criar workflow presumindo GitHub. Publicação Windows não prova execução Windows.

## Renderização preservada da Fase 2

A engine mantém `WindowSettings`, os tipos numéricos de `Diagnostics/` e os tipos de renderização em `Rendering/`; a Fase 3 acrescenta `Input/` e `Scenes/`. `FrameDiagnostics` recebe durações, bytes e intervalo real do chamador, sem relógio próprio ou gráficos. O jogo aplica opções, mede callbacks e fornece comandos de desenho pela API pública. O startup localiza JSON e assets a partir de `AppContext.BaseDirectory`.

`SpriteRenderer` possui um único `RenderTarget2D`, um `SpriteBatch` e um pixel branco. O device, fontes e texturas recebidas são emprestados. `BeginFrame` garante o alvo dimensionado a `Layout.Destination` (raster físico do destino; recriado e descartado somente quando o tamanho muda, sem alocação por frame estável) e limpa o fundo; passes de mundo devem seguir `Background → World → Foreground`, podendo omitir camadas, e cada passe usa `Deferred` para preservar a ordem de chamadas. Os passes de mundo e overlay usam `Camera2D.GetRasterViewMatrix(Layout.DestinationScale)`, compondo a escala física depois do zoom e da origem alinhada da câmera. `BeginUi` desenha depois do mundo, sem a câmera, compondo a escala lógica da UI com `Layout.DestinationScale`. `ComposeLighting` multiplica a máscara interna 480×270 sobre o raster do destino. `EndFrame` restaura o backbuffer, limpa as barras e desenha o alvo 1:1 em `Destination` com `PointClamp` e blend opaco; `CaptureFrame` salva o alvo na resolução do destino. O renderer rejeita sequências inválidas e troca de escala dentro de um frame.

A seam de display é o valor `DisplayMetrics`, com dimensões físicas do backbuffer fornecidas pelo host a cada frame. `PresentationLayout` calcula a área centralizada, expõe `DestinationScale` (pixels físicos do destino por unidade interna; `Vector2.Zero` quando não desenhável) e converte backbuffer↔interno sem gráficos; `TryWindowToInternal` também ajusta posições da área cliente ao tamanho do backbuffer e rejeita letterboxing. `MouseInputSource` lê coordenadas da janela, e `Camera2D.InternalToWorld` usa a mesma origem mundial quantizada após zoom que matriz e `WorldToInternal`.

O zoom do mundo é uma propriedade de `Camera2D`, não do layout de apresentação. `Zoom` (finito e positivo; 1 = 100%) entra na matriz do passe de mundo e na inversa usada pelo targeting, de modo que a área visível é `InternalSize / Zoom`. A origem contínua é arredondada em pixels internos depois do zoom (`round(Position × Zoom) / Zoom`); matriz, conversões de coordenadas, culling e targeting compartilham essa origem. `GetRasterViewMatrix(pixelScale)` compõe `GetViewMatrix() * Scale(pixelScale)` para levar o mundo ao raster físico do destino; validar a escala finita e positiva. Isso evita que um passo de câmera com zoom fracionário mude a fase de amostragem por uma fração de pixel interno. `GetVisibleWorldSize` alimenta o culling de tiles e `ClampToWorld` impede bordas expostas em mapas maiores, centralizando mapas menores sem intervalo invertido. Sprites móveis usam `SnapWorldPosition` para arredondar a posição projetada em pixel interno somente no desenho; a posição autoritativa de física/colisão continua contínua e não há um segundo arredondamento em pixels do mundo. O passe de UI não recebe câmera e compõe a viewport lógica e a escala da interface com `DestinationScale`; o zoom do mundo não o afeta. Como o layout do frame é publicado no draw, o host compara o layout desenhado com o atual antes de aceitar ponteiro: em resize/`F2` o primeiro ciclo com layout defasado não seleciona alvo nem aciona `UseTool`/`CheckAction`. O zoom não altera `WorldState`, farming, calendário, roster de NPCs nem o save. Em zooms/escalas reduzidos, a rasterização no destino preserva os texels quando a escala física efetiva do estágio é pelo menos 1 (por exemplo, 75% × destino 2× = 1,5 pixel físico por unidade); em `Integer` com janela mínima 480×270 (1×) e 75% a escala efetiva ainda é 0,75 e o `PointClamp` continua minificando por nearest. `Fit` pode produzir `DestinationScale` fracionário e não uniforme, mantendo pixels físicos de larguras variáveis sem blur.

O host desktop lê métricas do `GraphicsDevice`, impõe o mínimo da janela em `ClientSizeChanged` com proteção contra reentrada e não tenta criar targets zero. A mudança do tamanho da janela não muda o tamanho interno, mas atualiza o alvo rasterizado do renderer ao tamanho do novo destino no próximo `BeginFrame`. Em `DeviceReset`, o renderer marca recursos para recriação no próximo frame válido; novos recursos são construídos com limpeza em caso de falha antes de substituir os antigos, e o alvo do destino é descartado/anulado para ser recriado sob demanda. `Dispose` remove a inscrição do evento e é idempotente. Para uma nova resolução interna, criar um renderer novo entre frames.

`Game.Content` carrega e descarta a SpriteFont. `DemoGame` possui o renderer e o gerenciador de cenas; cada `DemoScene` possui sua textura procedural de teste e a recria após reset. O `GraphicsDeviceManager` é descartado pelo `Game`, conforme fonte MonoGame v3.8.6. Nenhum asset de `Content` é descartado separadamente, e o README com os avisos da fonte acompanha a saída. A fonte usa tamanho 8 para a UI interna; o arquivo TTF e sua cobertura permanecem iguais.

O padrão procedural e a definição das ações pertencem ao jogo. A grade usa somente a faixa visível e bordas parciais; não é um sistema de tile maps. Nenhuma câmera, cena, input ou asset tem serviço global. Input por ações e cenas foram introduzidos na Fase 3; animação foi acrescentada na Fase 4, mapas e colisão na Fase 5.

Os limites das medições da Fase 1 permanecem: bytes/CPU dos trechos de update/draw não incluem formatação, log, espera, apresentação ou outros threads; o intervalo real inclui esses custos. GC é do processo. Resultados da Fase 2: 34 testes determinísticos, builds Debug/Release sem warnings, smoke de 180 draws e preview Release de 360 draws com saída 0. A prova gráfica separada completou 90 draws, dois resets e seis leituras de pixels, incluindo UI independente, camadas, câmera e letterboxing, além de descarte/recriação do renderer e display sem área. A Fase 2 foi posteriormente aceita pelo proprietário, com tag `phase-2`.

## Input e cenas — Fase 3

`ActionInput<TAction>` mantém arrays de estado atual/anterior por enum do jogo, com índices preparados na construção. A fonte `IInputSource<TAction>` é emprestada, capturada uma vez por update e retorna ações digitais mantidas. `KeyboardInputSource<TAction>` copia os bindings e agrega teclas por ação. Desde a Fase 12, `CompositeInputSource<TAction>` combina teclado e mouse antes do único rastreador de bordas; `SuppressUntilAllReleased` evita ações residuais após ativação e resize. Desde a Fidelidade 5.0, `MouseInputSource<TAction>` expõe `WheelDelta` (unidades do MonoGame, 120 por entalhe), posição/delta e bordas `WasLeftPressed`/`WasRightPressed`/`WasMiddlePressed`, além de um construtor que aceita `Func<MouseState>` para testes determinísticos; `IMouseInputState` documenta esse contrato. Gamepad/touch poderão fornecer as mesmas ações digitais por outra implementação, sem levar códigos de dispositivos à lógica de movimento. Eixos analógicos e gestos não foram antecipados.

`IScene` define Enter, Exit, Update, Draw e Dispose, sem depender de gráficos. `SceneManager` possui a cena ativa e uma pendente; aceita propriedade apenas em pedidos válidos e aplica a troca no início de Update. Ordem: Exit/Dispose da anterior, Enter da nova, Update da ativa; Draw usa a cena ativa após os updates. Pedidos feitos dentro de callbacks aguardam o update seguinte. Chamadas reentrantes são rejeitadas. Se Enter falha, a candidata é descartada e a anterior já foi encerrada; não há rollback implícito ou recarregamento em background. O chamador pode tratar a falha ou encerrar com diagnóstico.

O host executa captura de input, ações globais e update do gerenciador, nessa ordem. No draw: BeginFrame, Draw da cena com passes de mundo, UI global e EndFrame. `DemoScene` implementa a interface no projeto do jogo e recebe explicitamente device, renderer, configuração, input e contadores de sua sessão. Ela possui uma textura e inscrição em DeviceReset; Exit remove a inscrição e Dispose libera a textura. Na Fase 3, o personagem foi posição transitória e retângulo desenhado, sem base Entity ou ECS; na Fase 4, essa posição passa a desenhar um frame de spritesheet. Movimento e câmera livre/follow são regras da demo.

A prova `--scene-cycles` alterna cenas pelo mesmo caminho da troca manual (`F3`). Os contadores são de ativação e texturas de cena, não um inventário global do device. Amostras de heap usam GC completo somente nesse modo; RSS é do processo inteiro e pode variar por caches/driver. O smoke normal confirmou zero bytes nos trechos medidos após aquecimento. A sequência de 1000 transições medidas estabilizou o heap nas últimas três amostras e terminou com contadores zero. Testes determinísticos incluem 10000 trocas com cenas falsas e caminhos de falha. O proprietário confirmou o controle do personagem e as transições; Fase 3 concluída em `phase-3`.

## Assets e animação — Fase 4

`Rendering/SpriteSheet` contém apenas geometria regular validada, sem Texture2D. Usa tamanhos, margem uniforme e espaçamento; índices em ordem de linhas retornam retângulos exatos. `Animation/AnimationClip` copia índices não negativos e guarda duração uniforme/loop; não conhece textura, direção ou JSON. `AnimationPlayer` guarda tempo por instância, troca/reinicia clips e mantém o último frame em animações concluídas sem loop. O avanço aritmético não depende da quantidade de frames atravessados e não aloca por update.

O jogo carrega `Data/player-animation.json` com System.Text.Json em LoadContent e valida a geometria contra a textura compilada. `PlayerAssets` agrupa o atlas e clips compartilhados; não é um asset manager e não possui IDisposable. O único dono do spritesheet é `Game.Content`, também dono da fonte. Cada `DemoScene` recebe esse grupo e cria somente seu estado de animação; sua textura procedural e inscrição de reset preservam o ciclo da Fase 3. Não descarregar Content durante uma troca de cena, pois as referências são compartilhadas por toda a sessão. Game descarta Content ao encerrar, depois das cenas e renderer.

A demo usa frames 16×16 com borda extrudada de 1 pixel, margem 1 e espaçamento 2 em uma imagem 54×72. Processamento mantém dimensões/formato Color, sem mipmaps e com alpha premultiplicado. Recortes excluem bordas; PointClamp evita interpolação entre texels, e tanto a origem da câmera quanto o ponto de desenho de sprites móveis são alinhados ao pixel interno depois do zoom (`Camera2D.SnapWorldPosition`), sem quantizar a posição contínua de física/colisão. Zooms fracionários ainda distribuem um texel por quantidades diferentes de pixels internos; `ScalingMode.Fit` também pode distribuir pixels internos por larguras físicas diferentes. Ambos permanecem nítidos por nearest-neighbor, mas não prometem blocos de largura uniforme. Rotação e atlas sem margens continuam fora do contrato.

Idle, caminhada e orientação ficam no jogo: quatro direções, prioridade vertical na diagonal, idle na última orientação ao parar/usar câmera livre. Configuração de frames/duração é dado; regras de movimento continuam código da demo. Não há sistema de entidades ou eventos de animação antecipado. Builds/testes não exigem Python nem ferramenta adicional: o PNG original está versionado, e o JSON é copiado sem passar pelo MGCB.

## Mapas, colisão e áreas — Fase 5

`Maps/` separa definições imutáveis (`TileMap`, `TileSet`, `TileLayer`, `MapObject`), leitura (`TiledMapReader`) e desenho (`TileMapRenderer`). O leitor usa JsonDocument sem gerar classes para todo o schema Tiled. Valida campos reconhecidos, GIDs, geometria, referências e tipos antes de criar o mapa; clona valores de propriedades e deixa o stream do chamador aberto. Load(path) possui seu FileStream. Falhas esperadas retornam InvalidDataException com origem e contexto. Duplicatas e campos desconhecidos são rejeitados, evitando ignorar silenciosamente recursos de versões futuras. Nomes/campos editoriais reconhecidos incluem IDs incrementais, version/tiledversion, class, locked, configurações de edição/terreno e transformações permitidas no editor; nenhum deles aplica transformação em um GID.

O subset aprovado ganhou regras concretas: layers sem offsets, parallax igual a 1, blend normal e opacity entre 0 e 1; grupos e tint não são suportados. Tilesets embutidos usam células completas, dimensões iguais às do mapa, firstgid inicial 1 e faixas não sobrepostas; zero é vazio. As quatro flags superiores de GID são rejeitadas. image identifica o arquivo para o editor, sem I/O gráfico na engine. Propriedades primitivas string/bool/int/float ficam disponíveis como JsonElement somente leitura. solid deve ser bool. Objetos são pontos ou retângulos de área positiva, sem rotação/template/shape especial; type aceita também a grafia class usada por exportações antigas.

TileMap pré-calcula uma grade booleana com a união dos tiles sólidos de todas as camadas. Ocultar uma camada não remove sua colisão. Consultas ao exterior retornam sólido. A classe não possui texturas e não guarda posição do jogador. TileMapRenderer recebe referências emprestadas a texturas na ordem dos tilesets e valida as dimensões do atlas. GetVisibleTileBounds calcula a faixa visível sem gráficos; DrawLayer usa essa faixa, pula GID zero/camadas ocultas e preserva a ordem do arquivo dentro do grupo lógico. O chamador mantém os passes Background → World → Foreground e pode desenhar personagens entre eles. O retorno informa tiles desenhados para conferência de culling.

Camadas podem declarar a propriedade opcional `depthMode` (`flat` é o padrão; `feet` marca uma composição condicional). `TileLayer.IsDepthSorted` expõe a decisão, `DrawLayer` pula essas camadas para evitar desenho duplicado e `DrawTileCell` desenha uma célula no passe World já aberto, na ordem decidida pelo chamador. A âncora de pés, os bounds visuais, o culling e a validação da convenção ficam no Game (`MapAssets`), que trata a camada inteira como uma unidade; a Engine não calcula âncora nem escolhe alvos. Mapas sem `depthMode` mantêm o desenho plano anterior.

`Collision/TileCollision` consulta AABBs com contato de bordas permitido e varre a grade por eixo, X antes de Y. O custo depende das células atravessadas e da extensão transversal do corpo, sem varrer o mapa inteiro. Não há substeps fixos, coleções temporárias ou física de entidades. Displacements e áreas devem ser finitos, tamanho positivo e posição inicial livre para Move. Resultados são convertidos para float sem avançar além do ponto calculado; isso evita que dimensões fracionárias penetrem numa parede por arredondamento. Posição e tamanho são pixels, canto superior esquerdo; a demo usa o frame inteiro como AABB. A câmera alinha a origem depois do zoom e sprites móveis usam `SnapWorldPosition` no desenho; a posição contínua de física permanece separada. `TileCollision.HasLineOfSight` percorre as células cruzadas por um segmento em grade (DDA/Bresenham, incluindo quinas), bloqueando origem/intermediárias sólidas; `allowSolidTarget` permite apenas a célula destino sólida e exige que ela esteja dentro da grade. É uma consulta pura de colisão, sem regras de combate ou de cena.

`MapAssets` pertence ao jogo e combina mapa, renderer emprestando Content e dados de spawn/transição. O host lê os dois arquivos configurados uma vez, carrega/reutiliza Terrain pelo Game.Content e valida as ligações antes da primeira cena. A ordem de mapFiles corresponde a sceneNames; tileSize permanece a expectativa configurada, verificada contra os metadados obrigatórios do Tiled. Não há hot reload ou descarregamento de mapa por área nesta demo pequena. As definições vivem na sessão; somente cenas, animações e marcadores próprios são recriados nas trocas. Não há segundo ContentManager.

mapId identifica a área; spawn é ponto nomeado, e transition é retângulo com targetMap/targetSpawn e o booleano opcional `requiresInteraction` (default `false`). Sem a flag (`false`), uma interseção do jogador pede a troca de área automaticamente; com `true`, só o `CheckAction` (jogador sobre a região ou tile alvo intersectando-a, via `TransitionInteraction.Find` no Game) a solicita, sem disparo por contato. A interpretação é do jogo e deixa outros tipos de objeto disponíveis para conteúdo futuro sem mudar a engine. A demo ignora objetos invisíveis, valida posições e impede spawns sobre portais para evitar retorno imediato. Um pedido de troca é aplicado pelo host no próximo Update usando SceneManager; `F3`/scene-cycles cancela um pedido de portal pendente antes de pedir a troca manual. Não são criadas duas cenas pendentes. A fonte opcional de input do host é emprestada e permite prova gráfica determinística sem simular teclado no desktop; usa a interface da Fase 3, sem nova abstração de input.

Terrain.png, Courtyard.tmj e Room.tmj são originais. Os mapas possuem 96×64 tiles, chão, obstáculos, foreground e objetos de entrada/portal. O padrão de linhas e os marcadores anteriores continuam disponíveis. Dados .tmj são copiados fora do pipeline; PNG vira XNB pelo MGCB. Tiled não está instalado nesta máquina: a conformidade foi verificada contra o formato oficial e o leitor/testes, sem alegar execução do editor. Empacotamento Android de JSON/Content continua a validar na plataforma, e Windows ainda não foi executado.

> **Nota de leitura:** as seções históricas abaixo preservam os contratos e medições das fases em que foram escritas. Referências a Courtyard, Room, Arena, ao Pátio, às três/quatro áreas e aos números antigos são **históricas**; o contrato vigente da Fase 25 é o resumo acima (Farm/Farmhouse, dois mapas de produção e fixtures aposentadas apenas em testes).

## Entidades e interação — Fase 6

`Entities/` contém quatro tipos sem recursos gráficos: Entity, EntityState, EntityCollection e InteractionQuery. Entity é selada e contém identidade/transform, sem herança de personagem, callback de jogo ou colisão implícita. Size é definição imutável, Position finita pode mudar e IsActive depende do registro. A coleção combina lista em ordem de inserção com busca por ID ordinal; aceita propriedade do registro somente se Add termina, rejeita instância já registrada/ID repetido e desativa em Remove/Clear. Sua lista pública é somente leitura. Não implementa IDisposable, porque não possui assets; a cena controla suas fronteiras de ativação.

EntityState é um record imutável com Id/X/Y, sem Vector2 serializado por campos, tamanho, owner, animação ou textura. CaptureState só cria snapshot quando solicitado; RestoreState valida identidade e mantém registro/tamanho. O DTO tem round-trip JSON camelCase testado. O jogo pode combinar esse estado com dados próprios sem alterar a engine. Não introduzir formato/versionamento de save na Fase 6; isso continua para a Fase 8.

InteractionQuery trabalha com candidatas escolhidas pelo jogo, ativas na mesma coleção e diferentes do ator. Usa distância quadrática entre bordas de AABBs, limite inclusivo e desempate por ID ordinal; não aloca por consulta nem faz sorting/coleções temporárias. Direção, linha de visão e regras de gênero não fazem parte da consulta. Quem recebe a ação de checagem é uma escolha do jogo; a demo faz chamada direta a DemoNpc.Interact, sem event bus ou serviço global.

No jogo, DemoCharacter compõe Entity e AnimationPlayer emprestando PlayerAssets; DemoNpc adiciona patrulha com navegação BFS, reação de proximidade e resposta. Não há Entity base class para tipos do jogo nem ECS. MapAssets interpreta pontos npc com entityId explícito, responseText e parâmetros numéricos de patrulha. Valida ID único em todas as áreas, ID player reservado, corredor livre de tiles sólidos e origem/distância alinhadas à grade. Player usa player em qualquer área, NPCs usam os IDs dos dados, independentes de índice/ordem/nome visual.

Scene.Enter registra jogador e NPCs; Exit limpa a coleção e seleção/resposta, removendo todos os registros e eventos próprios. SceneResourceCounts inclui entidades ativas, não todos os objetos gerenciados existentes; scene-cycles confere a quantidade esperada a partir dos dados. Snapshot do NPC inclui EntityState e contador de interações; Restore valida posição livre/ID e reinicia animação, orientação, rota de navegação e temporizador. Não transfere assets nem ativa entidades. Não há persistência automática entre cenas: a política da Fase 5 permanece, preparando apenas captura/restauração para a Fase 8.

Update executa jogador e NPCs em ordem do mapa, seleciona o alvo mais próximo e trata a borda pressed da ação de interação (hoje `CheckAction`); câmera livre desabilita a interação. Desde a Fase 14, NPC de 1×1 tile patrulha entre a origem e patrolDistance usando BFS determinística em quatro direções sobre a fonte de colisão, com no máximo um segmento cardinal por update, parando perto do jogador ou durante a resposta. A rota é validada antes de cada movimento e invalidada após `P`/`Delete`. Orientação de repouso usa eixo predominante; o movimento diagonal do jogador mantém prioridade vertical das fases anteriores. A resposta dura interactionResponseSeconds e sua mensagem vem de responseText no mapa. A barra de dicas usa a UI e a fonte existentes; não há caixa de diálogo, foco/modalidade ou texto embutido no código.

Render mantém array separado de personagens, ordenado por Y dos pés e ID, com comparação estática; update não muda de ordem. NPCs têm tint/contorno transitórios, sem textura própria. EntityCollection, consulta, animação e draw mantêm caminhos sem alocação observados no smoke. A navegação em grade existe para NPCs de 1×1 tile (Fase 14) e aloca arrays transitórios ao planejar; não há navmesh, A*, colisão entre entidades, detecção de visibilidade para interação, pooling ou threading adicionados. Todos os assets/licenças anteriores foram preservados.

## UI, layout e foco — Fase 7

`UI/TextWrapper` recebe texto, largura e uma função de medida completa; não conhece SpriteFont ou gráficos. Retorna linhas somente leitura, preserva CR/LF normalizado/parágrafos, reduz espaços entre palavras e divide palavras longas por elementos Unicode de StringInfo. Não soma larguras de caracteres: a fonte pode ter kerning/bearings. Medidas precisam ser finitas/não negativas; se um elemento inteiro não cabe, falha explicitamente. É trabalho de layout, com alocações permitidas fora do loop estável. Testes incluem acentos, combining marks, emoji unido e medidas não aditivas.

`UI/DialogueSession` copia páginas validadas em Open, rejeita substituir conversa aberta, avança em ordem e fecha na última confirmação; Close é idempotente e libera referências. Não contém NPC, input, fonte ou conteúdo. `Input/GameplayInputGate` usa somente dois booleanos por update: foco modal no início e presença de alguma ação de gameplay mantida. Bloqueia durante o modal e até o update posterior à liberação de todas as ações. Assim, o fechamento não passa a mesma tecla para o gameplay. Não foi criado focus manager, stack de telas ou hierarquia de controles.

No jogo, DialogueCatalog lê Data/dialogue.json com System.Text.Json estrito, normaliza NFC, valida IDs, cobertura de fonte e falas, e prepara páginas com largura/altura efetivas de SpriteFont.MeasureString. O fluxo de texto é preservado em ordem; cada fala pode gerar várias páginas, sem truncamento. DemoDialogue calcula a geometria na resolução interna, valida speaker/indicadores/controles e usa o renderer/fonte existentes. O corpo é cacheado no carregamento; indicador e posição são calculados ao abrir/avançar. Draw reutiliza strings/geometria, sem medir ou alocar por frame. O layout não muda ao redimensionar a janela, pois o target interno permanece fixo.

NPCs referenciam dialogueId; o host valida todas as referências antes da primeira cena. TryOpenDialogue rejeita quando já há conversa, portal pendente ou diagnóstico de scene-cycles. Ao aceitar, a cena mantém a interação/contador e resposta breve da Fase 6, mas o diálogo passa a capturar o input. F2/F12 são globais; os demais comandos do mundo ficam atrás da barreira. A conversa processa CancelDialogue antes de AdvanceDialogue. A abertura ocorre depois desse roteamento, de modo que a ação de checagem (clique direito ou `X`) que abre a conversa não avança a página inicial no mesmo frame.

O host pula SceneManager.Update durante a conversa e a barreira de liberação, pausando movimento, NPCs, animações, câmera, portais e temporizadores. Captura de input, draw, diagnósticos e eventos da janela continuam. O frame que encerra/cancela ainda pertence à UI; o próximo não retoma enquanto houver ação mantida. A barra de dicas informa que é preciso soltar as teclas enquanto a barreira está ativa. Soltar todas as ações limpa a barreira, e o update seguinte pode receber novos comandos. Fora do diálogo, `Esc` alterna o menu; `F10` encerra somente com o gameplay liberado. A caixa é desenhada por último no passe UI, sobre o mundo/overlay; a barra de dicas fica oculta enquanto modal e retorna ao fechar. A duração de três segundos da barra de dicas continua em tempo de gameplay.

Não há novo asset nem recurso nativo da caixa: fundo/borda usam o pixel do SpriteRenderer, e SpriteFont pertence a Game.Content. Catálogo/páginas/sessão são dados gerenciados possuídos pelo host; Dispose fecha o diálogo antes de descartar cenas, renderer e Content. Não há conversa/foco em snapshots ou referências ao NPC dentro da sessão. O comportamento dos NPCs, fala e política modal permanecem no jogo, com somente texto/sessão/barreira reutilizáveis na engine. A fonte Latin-1 limita este conteúdo; fallback silencioso é rejeitado para o diálogo. Escolhas, pointer/touch, typewriter, widgets e save da UI não foram antecipados.

## Áudio e persistência — Fase 8

A engine acrescenta `Audio/AudioChannel`: possui uma SoundEffectInstance criada de um SoundEffect emprestado. Configura loop antes do play; Play reinicia o canal, Pause/Resume dependem do estado e Volume rejeita valores não finitos/fora de 0–1. Dispose idempotente libera a instância, mantendo o clip sob propriedade do chamador/Content. Não cria vozes ocultas, mixer global ou gerenciador de assets.

DemoAudio possui exatamente dois canais durante a sessão: música curta em loop e efeito sem sobreposição, ambos carregados pelo Game.Content/MGCB existente. O host descarta os canais antes de renderer/Content, inclusive quando o descarte de cenas falha. Ajustes são dados imutáveis cacheados; F6/F7/F8 recalculam texto apenas em mudanças. O primeiro play espera o update ativo após aplicar os ajustes salvos, evitando som antes de restaurar mute. A música pausa ao perder foco, o efeito para e a música retoma ao recuperar foco. Sem dispositivo, somente NoAudioHardwareException (inclusive encapsulada pelo carregamento) seleciona modo silencioso; outros erros continuam explícitos. Música longa com streaming não foi necessária para oito segundos de PCM.

`Persistence/IStorageLocation` fornece somente um diretório absoluto. O host desktop o resolve por LocalApplicationData/CCChaos/Demo ou override absoluto --save-directory; a engine nunca decide paths do sistema. Android poderá fornecer FilesDir por implementação própria, sem reaproveitar path desktop. Permissão de escrita/empacotamento Android ainda precisam de teste na plataforma. O diretório de saves é independente dos dados JSON somente leitura copiados ao output.

`JsonSaveStore<T>` possui seus streams e temporário, sem conhecer entidades ou regras do jogo. Envelope camelCase version/data, versão positiva escolhida pelo chamador, schema estrito, propriedades duplicadas rejeitadas e limite configurável (1 MiB padrão). Load reconhece versão antes de desserializar payload, retorna Loaded/Missing/Invalid/UnsupportedVersion/IoError, sem criar diretórios nem alterar bytes. Save serializa em CreateNew no mesmo diretório, fecha após Flush(true) e usa File.Move(overwrite:true); preserva o slot antes da publicação e limpa apenas seu próprio temporário. Desde a Fase 33 a serialização passa por `BoundedWriteStream` privado, que rejeita bytes além de `_maxFileBytes` durante a escrita (sem gravar o payload inteiro antes de recusar) e mantém o status/mensagem `"Save excede o limite de tamanho."`; payload acima do limite não publica nem deixa temporário residual. Pressupõe um escritor no filesystem local. Renomeação atômica não garante persistência do diretório após perda de energia; sem file lock entre processos, backup, migração ou coleta de órfãos.

DemoSaveData define versão 1 do jogo, guardando somente área ativa, EntityState do jogador, snapshots ID/posição/contador dos NPCs e ajustes de áudio. Valida conjunto exato/único de NPCs conhecidos, área existente, corpos livres dentro da grade, jogador fora de portal, contador não negativo e volumes finitos. A validação completa antecede troca de cena/áudio; erros preservam sessão e arquivo. Carregar cria a cena com o snapshot antes de Enter e omite seu primeiro Update, evitando modificar imediatamente a posição por input já mantido. Câmera é posicionada para o jogador restaurado; animação, modal e patrulha reiniciam. Contador satura para permitir interações após carregar Int32.MaxValue.

F9 válido tem prioridade sobre `F3`/portal. F5 captura após update e apenas sem portal/conversa pendente; ambos passam pela barreira de foco/liberação. Startup carrega o slot ou usa sessão padrão com aviso em erro, e sair não grava. A política anterior de reiniciar áreas em `F3`/portais permanece: o slot é um snapshot da área ativa, sem um mundo persistente de várias áreas. Scene-cycles não lê/aplica saves. O estado técnico de disponibilidade de hardware, renderer, recursos e input não é persistido. Operações de filesystem acontecem somente em startup/F5/F9, fora do caminho estável por frame; não foi introduzido thread.

Testes xUnit usam diretórios temporários exclusivos e não criam Game/device/áudio nativo. Provas temporárias separadas exercitam o host real, arquivos inválidos, reinício em processo novo e o backend de áudio. API/estados nativos comprovam reprodução, sem comprovar que a saída física está audível. Windows/Android, áudio ouvido e validação representativa de desempenho continuam pendentes.

## Perfil e distribuição — Fase 9

DemoPerformanceRun fica no jogo, sem nova API de engine: implementa IInputSource<DemoAction>, possui buffers limitados pela quantidade de draws (1800–36000) e produz um roteiro específico aos mapas/defaults. Um ciclo de 1200 polls alterna área, abre/fecha diálogo, move personagem, insiste contra parede, usa câmera livre e retorna. Janelas de diálogo/movimento/contato/câmera começam depois dos respectivos eventos e aquecimento; validações conferem o estado real, posições e contadores. O modo ignora save existente e não oferece input de teclado; fechar a janela interrompe e retorna falha se não completou o limite. O host normal mantém a fonte/input/ciclo anteriores.

Os cronômetros e contadores de alocação da Fase 1 são reutilizados; as amostras do perfil são registradas após os trechos medidos. Arrays de intervalos entre draws têm capacidade fixa e são ordenados apenas após encerrar/descartar Game, calculando nearest-rank p95. CPU não mede tempo de GPU; intervalo real inclui apresentação, espera, agendamento, diagnósticos e os poucos controles do próprio perfil. GC é do processo desde a criação do perfil; snapshot de memória após Dispose não força coleta e inclui buffers retidos. Não adicionar infraestrutura geral de benchmark ou otimização sem evidência.

scripts/publish.sh executa no host Linux e publica ambos RIDs em Release/self-contained, runtime .NET 10.0.14 e ferramentas/pacotes existentes. O default Release do SDK já habilita Optimize/Deterministic; manter JIT/tiered defaults medidos, sem trimming, single-file, AOT ou ReadyToRun. Não alterar backend DesktopGL nem introduzir pipeline alternativo. Pastas novas impedem contaminação de artefatos antigos sem limpeza destrutiva. Manifestos SHA-256 ordenam caminhos relativos; runtime nativo correto e Content/Data/avisos acompanham cada RID. Runtime pack inclui avisos que o SDK não copiou automaticamente nesta versão, então o script os copia do NuGetPackageRoot efetivamente resolvido. Repetir com outro diretório, mesmo source tree/commit, SDK/runtime e RID; um commit distinto muda a versão informativa embutida pelo SDK.

Self-contained evita instalação do .NET pelo jogador; não embute driver OpenGL, kernel, libc ou serviços do desktop. Manjaro é a única distribuição executada nesta referência. PE x64 e seus assets/nativos foram inspecionados no pacote Windows, o que não substitui runtime Windows. A checklist está no README; não há CI remoto configurado nem prova Windows/Android implícita. Sem instalador ou assinatura de release nesta demonstração.

## Auditoria para a Fase 10

A auditoria de 08/11/2026 confirmou que o renderer e os passes atuais são compatíveis com o Plano 3.0, mas a ordenação por Y dos pés está apenas em `DemoScene`; não existe sprite alto/multi-tile de objeto nem prova de oclusão atrás/na frente. A Fase 10 deverá reutilizar `SpriteBatch`/`SpriteRenderer` e manter separados bounds visuais, colisão e oclusão. Nenhum shader, render graph, ECS ou dependência nova foi aprovado por esta auditoria; o escopo proposto está em `PROGRESS.md`.

## Plano de compatibilidade Android

A escolha D002 permanece: projeto Android separado (`CCChaos.Game.Android` quando autorizado) recompila os fontes da engine com o pacote MonoGame Android; não referenciar binário DesktopGL e não supor execução de EXE desktop. Orientação atual: [plataformas MonoGame](https://docs.monogame.net/articles/getting_started/platforms.html). Conferir novamente template, pacote, workload/JDK/SDK instalados na ocasião, em vez de copiar versões da documentação como se estivessem verificadas nesta máquina.

| Fronteira | Existe hoje | Trabalho necessário no projeto Android |
|---|---|---|
| Compilação e startup | Engine class library; backend no host e referência de compilação desktop aprovada | Recompilar fontes contra MonoGame Android, criar Activity/host Android e compartilhar cenas/entidades/dados do jogo; retirar janela desktop/CLI desse host |
| Input | IInputSource<DemoAction>, ActionInput e barreira modal | Fonte touch/gamepad para as mesmas ações digitais; configurar controles visíveis e foco, sem usar KeyboardInputSource como fonte principal |
| Display | DisplayMetrics, target interno, conversões e barras | Informar tamanho físico/área útil, validar densidade/safe areas, rotação e resize/surface loss; decidir orientação/resolução com proprietário antes de impor mínimo desktop |
| Storage gravável | IStorageLocation e JsonSaveStore | Diretório privado fornecido pelo contexto Android; testar escrita/rename/corrupção/versões no filesystem real, sem path LocalApplicationData desktop |
| Dados/Content somente leitura | Leitores da engine aceitam streams; loaders da demo usam AppContext/File | Empacotar JSON como assets, abrir streams no host; separar abertura dos loaders existentes. TitleContainer.OpenStream relativo está no MonoGame 3.8.6 instalado; conferir comportamento Android. Não criar provider geral agora |
| Assets gráficos/áudio | Um Game.Content, MGCB, ownership e reset explícitos | Recompilar XNB para Android no pipeline próprio; RootDirectory relativo ao pacote. Testar fonte Latin-1, formato de textura e APIs GLES, sem reutilizar XNB desktop por pressuposição |
| Ciclo de vida | Pause/Resume por foco; cenas/renderer/canais descartados pelo host | Integrar pausa/retomada/background/perda de surface; não depender de Update/Dispose após o OS matar processo. Política de autosave é decisão futura do jogo, não requisito implementado |
| Release e desempenho | Desktop sem trimming/AOT e JSON por reflexão | Verificar configuração do .NET Android/linker com DTOs reais, preservar metadata ou gerar contexto JSON se necessário; medir memória/tempo em dispositivo, áudio e retomada antes de prometer 60 FPS |

Sem novo projeto, pacote, workload, modelo de interação touch ou abstração especulativa. Lógica pura de colisão/animação/input/cenas/entidades não usa SDL/GL/OS; a limitação imediata está em host, abertura de arquivos e empacotamento. Tiled JSON e schema de saves podem ser reutilizados, com teste de paths/case-sensitive/UTF-8 e sem garantir portabilidade binária dos assets. Em Android futuro, as três seams já existem, mas não eliminam os trabalhos concretos de lifecycle e leitura de assets.

## Revisão de ownership das cenas

Durante a troca, Current fica temporariamente vazio enquanto Exit/Dispose/Enter executam. O gerenciador reserva internamente o destino e a instância em liberação para impedir RequestChange dessas mesmas referências nos callbacks. Sem essa reserva, uma cena poderia entrar na fila e ser reativada após seu próprio descarte. As reservas são limpas em finally, inclusive em falhas; pedidos para outra cena continuam aceitos/deferidos. Não há nova API, enum de estados, coleção de instâncias históricas ou mudança da ordem de callbacks definida em D014.

## Renderização avançada e profundidade — Fase 10

A Fase 10 introduz na engine (`CCChaos.Engine.Rendering`) uma estrutura pura e determinística de ordenação por profundidade: `DepthSortKey` e `DepthSort`.

- **Chave de ordenação (`DepthSortKey`):** `FeetY` (posição vertical da base/pés), `Id` (identificador único da entidade/prop, desempate ordinal não dependente de cultura), `PartIndex` (para composição multi-parte de sprites) e `Sequence` (desempate final estável mantendo a ordem de inserção do quadro).
- **Separação conceitual:**
  - **Área visual:** retângulo de desenho do sprite (ex.: árvore 16×48).
  - **Footprint e colisão:** área física de ocupação na grade (ex.: 16×16 na base). A árvore possui `VisualOffset = (0, -32)`, projetando o topo da copa 32 pixels acima de sua base sólida.
  - **Ocupação e grade:** o footprint precisa estar explicitamente alinhado à grade de tiles e marcado como sólido na camada de colisão do mapa.
  - **Oclusão dinâmica:** personagens com `FeetY` menor que o `FeetY` do objeto são desenhados antes dele (ficando atrás da copa); personagens com `FeetY` maior são desenhados depois (ficando na frente do tronco).
  - **Oclusão estática:** a camada `Foreground` (Overhang) do mapa continua sendo desenhada após a camada de entidades/props, cobrindo tudo o que passar por baixo de beirais e telhados. Ela permanece fixa mesmo quando o ator está ao sul, pois não entra na ordenação por `FeetY`.
  - **Oclusão condicional autorada (5B):** uma camada original com `depthMode: "feet"` é convertida pelo Game em um `MapAssets.DepthElement` — uma unidade visual com `FeetY` na base da linha mais baixa, `Id` estável e bounds visuais completos. O item entra no mesmo `_drawOrder` da Fase 10; atores ao norte são desenhados antes e ficam cobertos, atores ao sul são desenhados depois e cobrem a camada. O culling usa os bounds visuais, não só a linha de apoio. A Engine apenas expõe `IsDepthSorted`/`DrawTileCell`; ela não interpreta a convenção nem a âncora.
- **Buffer de desenho no jogo:** `DemoScene` mantém uma faixa estática pré-alocada `_staticDrawOrder` (jogador, props autorados, objetos persistidos e elementos de profundidade) e uma faixa de trabalho `_drawOrder`, copiada a cada frame e completada com NPCs ativos, árvores em queda e partículas de passo ativas. A chave é recalculada a cada frame e ordenada com `Array.Sort` e `DepthSort.Compare`, com **zero alocações no desenho/ordenação**. Inserção/remoção de objeto reconstrói a faixa estática; atores inativos não deixam itens obsoletos. Passos usam `Particle.DepthY` (pés no instante da emissão) como chave e são desenhados antes do jogador; a subida visual da poeira não altera sua profundidade. A navegação BFS é um caminho separado e pode alocar arrays transitórios quando replaneja.

## Mundos Mutáveis, Colisão Dinâmica e Persistência — Fase 11

A Fase 11 implementa a infraestrutura para modificação do mundo em tempo de execução, atualização dinâmica de colisão e persistência multi-área sem alterar as definições autoradas imutáveis do Tiled (.tmj).

### 1. Separação de responsabilidades e colisão dinâmica
- **Contrato de Colisão (`ICollisionSource`):** interface fundamental em `CCChaos.Engine.Collision` que expõe `TileSize`, `PixelSize` e `IsSolid(int column, int row)`. Implementada por `TileMap` (estático) e `DynamicObstacleGrid` (composição dinâmica).
- **Extensão de `TileCollision`:** os métodos de teste e resolução de movimento (`Move`, `IsBlocked`, etc.) aceitam `ICollisionSource`, preservando retrocompatibilidade total com sobrecargas de `TileMap`.
- **Grade Dinâmica (`DynamicObstacleGrid`):** decora uma fonte base sem alterá-la. Rastreia contagens de bloqueadores por célula (`int[] _dynamicBlockers`) para permitir que múltiplos bloqueadores independentes compartilhem ou sobreponham células sem que a remoção de um limpe indevidamente o outro. Fornece `IsSolid`, `IsOccupied`, `CanPlace`, `AddObstacle`, `RemoveObstacle` e `ClearDynamicObstacles`.
- **Diferença entre Solidez e Ocupação:** `IsSolid` verifica se o terreno base é sólido OU se há bloqueador dinâmico; `IsOccupied` verifica estritamente se há bloqueador dinâmico ativo. `CanPlace` garante que a célula está dentro dos limites, livre de terreno base e desocupada.

### 2. Estado persistente do mundo (`CCChaos.Engine.World`)
- **`PlacedObjectState`:** DTO imutável puro contendo `Id`, `DefinitionId`, `TileX` e `TileY`. Independente de subsistemas gráficos ou MonoGame ContentManager.
- **`AreaWorldState`:** coleção isolada por área com índices por ID e por coordenada `Point`. Gera identificadores estáveis e determinísticos (`placed.{AreaId}.{TileX}.{TileY}.{Seq}`) e mantém a sequência após restaurações (`Restore`), evitando colisões de ID após recarregamento. Expõe `GetAll()` (coleção) e, desde a Fase 33, `Enumerate()` com `struct Enumerator` sem boxing para laços frequentes; a ordem do dicionário não é contrato estável.
- **`WorldState`:** repositório raiz mantido pelo jogo (`DemoGame`) sobrevivendo ao ciclo de vida e descarte de instâncias de `DemoScene`.

### 3. Integração na demonstração (`CCChaos.Game`)
- **Ações de Colocação e Remoção:** ações digitais `PlaceObject` (tecla P) e `RemoveObject` (tecla Delete), mapeadas nas configurações de input.
- **Orientação do Personagem:** `DemoCharacter.FacingDirection` calcula a célula à frente do jogador a partir do centro da sua caixa de colisão e da orientação atual.
- **Validação Estrita de Colocação:**
  1. Limites do mapa e checagem de `DynamicObstacleGrid.CanPlace`.
  2. AABB do jogador (evita prender o personagem no objeto recém-colocado).
  3. AABBs e corredores de patrulha de NPCs.
  4. Regiões de transição de mapa (portais).
  5. Pontos de spawn protegidos de jogadores e entidades.
- **Capacidade de Renderização e Alocação Zero:** `DemoScene` utiliza um buffer dinâmico `DrawItem[] _drawOrder` com contador de slice `_drawCount`. Quando novos objetos são colocados, a capacidade cresce controladamente via `Array.Resize`. Durante o frame normal (caminhada, animação, câmera), a ordenação ocorre na fatia ativa com `Array.Sort(_drawOrder, 0, _drawCount)` e `IComparable<DrawItem>`, mantendo **zero alocações no desenho/ordenação em estado estável**. O planejamento BFS dos NPCs é um caminho separado, orientado a eventos, que aloca arrays transitórios proporcionais às células.
- **Diferimento de Remoção de Props Autorados:** props autorados na Fase 10 têm seus footprints gravados na camada estática `Obstacles` do Tiled, indistinguíveis de rochas e paredes permanentes. Limpar colisões autoradas sem rastreamento de autoria corromperia a integridade do mapa; portanto, a remoção de props autorados permanece explicitamente diferida. Apenas objetos colocados em tempo de execução são removíveis.

### 4. Persistência e retrocompatibilidade de Save/Load
- **Extensão do Envelope:** `DemoSaveData` (versão 1) adiciona a propriedade opcional `AreaSaveData[]? Areas`. Saves antigos da Fase 10 continuam sendo carregados normalmente com `Areas` vazio.
- **Validação Rigorosa no Carregamento:** valida se as áreas salvas existem, se as definições dos props são conhecidas em `PropAssets`, se as coordenadas estão dentro dos mapas, se não há sobreposição com terreno sólido do mapa base, se não há sobreposição mútua de footprints e se não colidem com o jogador salvo.
- **Reconstrução Atômica:** ao carregar um save, o `WorldState` é limpo e reconstruído com os dados persistidos antes de inicializar a nova cena ativa, populando imediatamente a grade de colisão e o buffer de desenho.

## Ações contextuais e targeting — Fase 12

`TargetResolver` é criado por `DemoScene` para a área ativa e compõe o `ICollisionSource`, `AreaWorldState` e as entidades daquela cena. `TileTarget` é uma resolução transitória: entidade e objeto colocado são candidatos independentes, não autorização para mutar. A regra do jogo revalida o ID e mantém a propriedade de colocação/remoção no `AreaWorldState`; o schema de save não foi alterado.

`P`/`Delete` consultam o tile cardinal à frente do personagem e reaproveitam as validações já existentes. O cursor percorre a conversão janela→backbuffer→resolução interna→mundo, rejeita barras e tiles fora do mapa e aplica alcance configurado. Ambos consultam o mesmo resolver e retornam a mesma identidade quando apontam para o mesmo objeto. A seleção é revalidada em cada update e descartada ao sair da cena; props autorados no Tiled continuam fora da remoção runtime.

A demo exibe na barra de dicas o tile e os IDs dos candidatos selecionados. O texto é formatado uma vez no clique e cacheado, não recriado por frame. O host consome cliques nas regiões desenhadas pelo HUD/barra de dicas e durante diálogo; o `GameplayInputGate` e a barreira de liberação permanecem responsáveis por bloquear gameplay modal.

## Relógio de simulação — Fase 13B

`SimulationClock` em `CCChaos.Engine.Simulation` guarda tempo monotônico em `long` ticks de 100 ns (`TimeSpan.Ticks`), sem calendário ou horário formatado. A taxa é uma razão inteira configurada na criação; o resto da divisão é preservado em cada avanço. `CaptureState`/`RestoreState` usam `SimulationClockState`, um DTO serializável que inclui ticks, taxa e resto, valida valores e rejeita taxas incompatíveis. A pausa é transitória e não pertence ao snapshot.

`DemoGame` é dono de uma instância por sessão e a avança com `GameTime.ElapsedGameTime` uma vez no ramo em que também chama `SceneManager.Update`. A taxa da demonstração é 600/7, correspondente a dez minutos simulados por sete segundos decorridos. O tempo não depende de `Draw`, não reinicia na troca de cena e preserva o passo fixo de 60 Hz do MonoGame. O gate modal pausa o clock junto do mundo; input e renderização da UI continuam. Perda de foco mantém o comportamento anterior: fontes físicas são desabilitadas e áudio é pausado, mas não há condição adicional que pare o update do mundo.

Nesta etapa o estado do clock ainda não integra `DemoSaveData`; a serialização do snapshot prepara a integração de persistência posterior. Não há scheduler, calendário, eventos de dia, progressão em áreas inativas ou regras de gameplay nesta etapa.

## Fronteiras temporais e agendamento — Fase 13C

`SimulationScheduler` mantém callbacks one-shot somente em memória, ordenados por tick devido e sequência monotônica de registro. `Schedule` aceita apenas vencimentos futuros ao cursor atual. `ProcessDue(currentTicks)` executa vencimentos no intervalo `(tempo anterior, currentTicks]`, inclusive no limite superior; saltos processam todos os eventos em ordem. Cada chamada despacha no máximo 256 eventos e a fila aceita até 4096 pendentes. Se houver backlog, o resultado informa que ele permanece; o chamador pode continuar em outro update, sem descarte silencioso.

O evento é retirado da fila antes de chamar o callback. Exceções propagam e não repetem esse evento; os posteriores permanecem pendentes. Callbacks são runtime e não são serializados. O scheduler não oferece cancelamento, recorrência ou callbacks persistentes.

`DemoGame` agenda uma única fronteira diagnóstica para uma hora simulada. Ao cruzá-la, o jogo altera um flag transitório e mostra uma notificação; a interpretação e o texto pertencem ao jogo. Isso não cria calendário/dia, não salva estado, e não representa progressão em áreas inativas. A pausa modal não avança o clock nem despacha o callback.

## Persistência temporal e reconciliação de áreas — Fase 13D

`DemoSaveData` persiste `SimulationClockState` em `WorldTime` e mantém a versão 1 do envelope. Como os campos são opcionais com defaults validados, saves v1 antigos sem tempo inicializam o clock em zero com a taxa da demo; `AreaSaveData.LastProcessedWorldTicks` ausente também vale zero. O resto racional é salvo para que a conversão continue idêntica após carregar.

O cursor temporal pertence a `AreaWorldState`, dentro do `WorldState` já existente, e é serializado junto de `PlacedObjects` no mesmo `AreaSaveData`. A demo mantém um único estado game-owned: o marcador do Pátio muda após duas horas simuladas. `DemoTemporalProgression` roda somente para a área ativa após seu update; área inativa não recebe ticks nem atualizações, e sua progressão é reconciliada na próxima entrada. O cursor gravado evita repetir a mudança sem novo avanço.

F5 captura clock e dados multiárea no `DemoSaveData` existente. F9/startup validam o tempo e os cursores por área antes de montar um `WorldState` e um clock candidatos; apenas um candidato validado é instalado na sessão. Saves inválidos não substituem o estado corrente. O scheduler continua runtime-only: depois de carregar, callbacks são reconstruídos a partir do tempo atual e não são serializados. O versionamento permanece estrito para versões/campos incompatíveis; o teste de compatibilidade cobre o formato v1 antigo.

O marcador é mantido pelo `LastProcessedWorldTicks` do `AreaWorldState` correspondente, não por uma segunda coleção global de áreas. O jogo só o reconcilia para a cena ativa após o update; retornar a uma área inativa consulta o clock atual e registra o limite uma única vez. Áreas não são mantidas atualizando em background.

## Navegação de NPCs — Fase 14

`CCChaos.Engine.Navigation.GridPathfinder` executa BFS determinística em quatro direções (norte, leste, sul, oeste) sobre `ICollisionSource`, sem diagonal e sem cache de traversabilidade. A ordem fixa de vizinhos e a reconstrução do caminho tornam a rota mínima em passos reproduzível para a mesma entrada e o mesmo estado de colisão. `GridPathResult` expõe status explícito (`Found`, `AlreadyAtDestination`, `Unreachable`, `InvalidStart`, `InvalidDestination`) e waypoints que começam no primeiro passo após a origem e terminam no destino. Somente a pegada de 1×1 tile é aceita; outras dimensões lançam `NotSupportedException`. Cada busca aloca arrays transitórios O(células) e deve ser executada sob demanda, não a cada frame.

`GridPathFollower` consome waypoints em sequência, copia a rota recebida e move no máximo um eixo por segmento; não consulta colisão, não altera o mundo e não replaneja. A posição é o canto superior esquerdo de uma pegada 1×1 e precisa estar alinhada ao segmento cardinal atual. `GridPathFollowResult` informa posição, deslocamento, orientação, waypoint alcançado e conclusão.

No jogo, `NpcPatrolNavigator` compõe as duas classes acima com `TileCollision` e a fonte de colisão recebida. Ele é ancorado na origem autorada e em `patrolDistance`, exige ambos alinhados à grade, planeja ao iniciar cada perna e valida a célula do próximo waypoint antes de mover. O deslocamento reutiliza `TileCollision.Move`; no máximo um segmento cardinal é aplicado por update. Se uma mudança externa sobrepuser a AABB atual, o navegador entra em espera em vez de lançar exceção. `DemoScene` fornece o `DynamicObstacleGrid` e invalida todas as rotas após colocação (P) ou remoção (X) bem-sucedida; a próxima atualização replaneja. `NpcPlacementProtection` preserva a proteção da Fase 11 sem alterar a área protegida: AABB atual do NPC e corredor reto autorado.

O estado de navegação (rota, orientação, modo e alinhamento) é transitório e não pertence a `DemoNpc.State` nem ao save; o schema e a versão permanecem inalterados. `RestoreState` reinicia a navegação e a próxima atualização planeja novamente. Não há navmesh, A*, avoidance entre agentes, diagonal, pegadas maiores que 1×1 tile ou integração com o jogador. O BFS aloca arrays transitórios ao replanejar; o desenho e a ordenação permanecem sem alocação no estado estável.

## Validação de conteúdo — Fase 15

A validação de conteúdo pertence ao **jogo**, em `CCChaos.Game.ContentValidation`, porque as regras verificadas são as do conteúdo autorado da demo: `settings.json`, props, animação do jogador, diálogos e mapas. A engine continua fornecendo `TiledMapReader`, `SpriteSheet.ValidateFrameGeometry` e as primitivas de mapa; a validação não cria uma segunda engine nem um pipeline paralelo de assets.

`ContentValidator.Validate(contentRoot)` é headless: não cria `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`, e não abre janela. A raiz precisa conter `Data/`; a ausência gera um único diagnóstico e interrompe a leitura. A validação de `settings.json` condiciona apenas a lista de mapas; os demais JSON são lidos independentemente para evitar cascatas. Mapas fora de `mapFiles` são ignorados, como no runtime. Caminhos relativos são resolvidos e contidos em `Data/`; travessia e caminhos absolutos são rejeitados antes da abertura.

Para não duplicar semântica, a validação reutiliza os mesmos leitores puros extraídos dos carregadores: `DemoConfiguration.Read`, `PropAssets.ReadDocument`/`BuildDefinitions`, `PlayerAssets.ReadDocument`/`BuildClips`, `DialogueCatalog.ReadDocument`/`ValidateShape` e `MapAssets.Definition.Read`/`FindLinkErrors`. O runtime chama esses mesmos leitores em `Load`/`LoadContent`/`ValidateLinks`. `MapAssets.Definition` cobre spawns, transições, NPCs e props; `FindLinkErrors` reúne `mapId` único, `initialSpawn`, `entityId` global e `targetMap`/`targetSpawn`. A validação de `dialogueId` contra o catálogo é feita pelo validador depois da leitura semântica dos mapas. A validação acumula todos os erros; o runtime preserva a ordem e lança o primeiro erro formatado.

Referências de textura declaradas em dados (`textureAsset` de props/player e `contentAsset` de tileset) são resolvidas em `Content/` como fonte ou `.xnb`. Caminhos de asset também precisam ser relativos e contidos. Para fontes PNG, a assinatura e o IHDR são lidos diretamente, sem gráficos; a geometria real é confrontada com `SpriteSheet`, recortes de props e `imagewidth`/`imageheight` do tileset. Formatos de origem diferentes de PNG e assets somente `.xnb` são aceitos sem inspeção de dimensões.

`ContentValidationReport` ordena diagnósticos por caminho, localização, nome, mensagem e requisito em ordem ordinal determinística. Caminhos usam `/`; a localização de JSON é `linha N, byte M` quando disponível. A CLI `--validate-content [<diretório>]` executa o mesmo núcleo antes de carregar a configuração ou criar o jogo. Sem caminho, usa `AppContext.BaseDirectory`; com caminho, usa a raiz informada. Retorna `0` sem erros (avisos não falham), `1` com erros de conteúdo e `2` para uso inválido, argumentos extras ou tentativa de combinar com os modos interativos. Os modos existentes e seus códigos permanecem inalterados.

Limites: a validação não cobre assets carregados diretamente pelo código (fonte e áudios), o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG ou o caminho `image` do tileset. Cobertura de glifos, quebra de linha e paginação de diálogo continuam no runtime. Não há integração em build/CI, saída legível por máquina ou teste de pixels/áudio. A Fase 15 está formalmente aceita e tagueada como `phase-15`.

## UI de apresentação e inventário — Fases 16, 16.1 e 17B

A Fase 16 adicionou uma UI de apresentação, não um inventário: hotbar, menu modal e tooltip usavam entradas demonstrativas e não representavam itens, equipamento ou slots de save. O Stage 17B substituiu essas entradas pelo inventário real de farming, mantendo a mesma geometria, navegação e foco modal. O Ajuste 16.1 consolida toda a geometria na fonte única `DemoHudLayout` e introduz diagnósticos sob demanda. A infraestrutura reutilizável fica em `CCChaos.Engine.UI`: `SlotGridLayout` descreve origem, tamanho do slot, gap, colunas e contagem, expõe `Bounds`, `GetBounds`/`TryGetBounds` e `HitTest`; `SlotSelection` mantém contagem, índice, seleção direta e movimento por `SlotSelectionPolicy.Clamp` ou `Wrap`. A geometria aceita bordas esquerda/topo inclusivas e direita/baixo exclusivas, rejeita gaps e células vazias da última linha e não acessa índices fora da contagem. A seleção com contagem zero usa índice -1, pedidos inválidos preservam o estado e o movimento usa aritmética larga para evitar overflow. Nenhuma das duas classes conhece conteúdo, input ou gráficos.

O estado concreto pertence ao jogo em `DemoUiState`, criado pelo `DemoGame`, transitório e ausente do save. Ele mantém `DemoHudLayout`, os dois `SlotGridLayout`, as 12 entradas derivadas do inventário real, a seleção da hotbar com `Wrap`, a seleção do menu com `Clamp`, o hover da superfície ativa, a posição do ponteiro e o índice do tooltip. `DemoHotbarContent` deriva nome, rótulo, quantidade e frame do atlas; `RefreshInventory` só reconstrói a lista quando a instância do inventário ou `Inventory.Revision` muda, e a lista exposta mantém a mesma instância durante o draw. A hotbar sobrevive à troca de área e só reseta no caminho de load bem-sucedido; o menu reseta a seleção ao abrir, fecha em qualquer rebuild/load via `CreateScene` e não compartilha seleção com a hotbar. O menu abre apenas com cena ativa e sem diálogo.

Na resolução interna 480×270, a geometria é governada por `DemoHudLayout`: a barra de dicas fica no topo em `(4, 4, 472, 18)` e o cabeçalho imediatamente abaixo em `y = 26` (com altura compacta de 68 px ou 180 px com diagnósticos sob demanda via `F12`; no modo interativo a preferência "Dicas e diagnósticos" inicia desligada, ocultando barra de dicas, cabeçalho, instruções e overlay de `F12` até ser ativada no menu Opções, enquanto os modos scripted preservam a baseline visível). A faixa não é forçada por feedback de ferramenta, coleta, pesca, combate ou barreira; `DemoUiState.ShouldShowHintStrip` só permite desenho com a preferência ativa e sem menu, prompt de sono ou painel de desenvolvedor. A hotbar mantém 12 slots de 22×22, gap 2, grade de 286×22 em `(97, 240)` e barra em `(93, 236, 294, 30)`, terminando em `y = 266` na base da tela. O menu usa 12 slots de 32×32 em quatro colunas, gap 4 e padding 8, com grade em `(170, 83, 140, 104)` e painel em `(162, 75, 156, 154)` em 100%, incluindo o rodapé de escala. A navegação do menu preserva a coluna no eixo vertical e não atravessa linhas no eixo horizontal; gaps não são atingíveis.

`DemoHotbarView`, `DemoMenuView` e `DemoTooltipView` concentram o desenho no passe de UI; a geometria pura do tooltip mora em `CCChaos.Engine.UI.TooltipPlacement`. As views emprestam o pixel branco, a `SpriteFont` de `Game.Content` e o atlas `Farming`; não há textura, fonte ou render target criado por frame, e a única extensão de schema é o campo opcional `Farming`. Na hotbar, o tooltip abre acima da barra (`TooltipPlacement.CalculateAbove`), com borda inferior a 4 px do topo da barra e clamp às margens da tela; no menu, reutiliza o offset `(8,8)` com inversão e clamp à tela interna via `TooltipPlacement.Calculate`. O tooltip é somente leitura, não participa do hit testing e não consome cliques.

O foco modal da demo usa `dialogue.IsOpen || menu.IsOpen` e mantém o frame de fechamento barrado. `E`/`Esc` alternam o menu, e `F10` só encerra com o gameplay liberado; `GameplayInputGate` exige a liberação das ações de gameplay antes de retomar. `TryOpenDialogue` rejeita a abertura com menu ativo. `DemoUiPointer` consome cliques no cabeçalho, barra de dicas e hotbar via `DemoHudLayout`, e no painel do menu via `menuBounds`. Com o menu aberto, a hotbar permanece visível e consome cliques, mas não muda a seleção. Tooltips não consomem nada.

A Fase 16 deixou fora inventário real, itens, equipamento, slots de save, sistema genérico de widgets, escolhas de diálogo, ação de confirmação e ícones texturizados. O Stage 17B acrescentou inventário real de farming, ícones do atlas e quantidades; o 17C fechou a persistência e a reconciliação de dias; o 17D executou a regressão e a carga de 24 células sem alterar a geometria. O Lote 1 da Fidelidade 5.0 acrescentou seleção direta da hotbar por `1`–`0`/numpad, `-`/`+`, roda do mouse e clique em slot, com `DemoUiState.SelectHotbar` e guards de consumo de ponteiro; `E`/`Esc` alternam o menu e `F10` encerra somente com o gameplay liberado. Continuam fora inventário multi-linha/`Tab`, equipamento, slots de save na UI, widgets genéricos, escolhas de diálogo, confirmação e arrastar-e-soltar. A suíte cobre layout, hit testing, seleção com clamp/wrap, transições do menu, tooltip, bindings, inventário real, persistência de farming, workload, roda/bordas de mouse e consumo de ponteiro, além do calendário/sono do lote 2, da agenda/presença lógica do lote 4, da escala independente da UI do lote 5C e dos recursos do 18A/18B/18C/18D, com **1020 testes** em Debug e Release. O perfil de 1800 frames não abre menu nem tooltip; a prova de zero bytes no draw cobre apenas os cenários instrumentados. A Fase 16 está formalmente aceita e tagueada como `phase-16`; o Ajuste 16.1 é a evolução aprovada correspondente. O esquema de controles da Fase 17 foi substituído pelo modelo contextual da Fidelidade 5.0 (D068); o aceite histórico do desvio `G`/`H`/`N` permanece em D066.

## Farming — Stages 17B, 17C e 17D

O farming é **game-owned** em `CCChaos.Game.Farming`; `CCChaos.Engine` não ganhou API, tipo ou dependência de farming. `FarmingAssets` carrega uma única vez os catálogos de `Data/items.json`, `crops.json`, `farmland.json` e `farming-messages.json`, além do atlas original `Content/Farming.png` (128×64, 8×4 células de 16×16; frames 0–25 existentes, com 23 e 26–31 reservados desde o 18B). `DemoGame` possui uma única `FarmingSession`, emprestada às cenas e preservada nas trocas de área; a cena reconstrói a apresentação a partir do estado persistente, sem inventário ou sessão paralela.

O domínio é puro e testável sem `Game` ou `GraphicsDevice`: `ItemCatalog`, `CropCatalog` e `FarmlandCatalog` validam IDs, frames e referências; `Inventory` tem exatamente 12 slots, pilhas limitadas, remoção transacional e `Revision` para sincronizar a UI; `FarmTileState`/`CropState` são imutáveis; `FarmingActions` executa till/water/plant/harvest validando antes de mutar inventário e células; `FarmingState` mantém células esparsas por área e um marcador monotônico de dia. A composição inicial é enxada, regador, machado, picareta, 6 sementes do Cultivo A e 4 do Cultivo B.

As ações são contextuais desde a Fidelidade 5.0: `UseTool` resolve o item selecionado — enxada prepara, regador rega, semente planta e, desde o 18B, machado/picareta atingem recursos bloqueantes antes do farmland — e `CheckAction` prioriza um NPC no tile alvo e, sem NPC, colhe um cultivo maduro. Mouse usa o alvo do cursor e teclado o tile à frente; ambas entram em `DemoGameplayBarrier` e usam o `TargetResolver` e o alcance existentes. A célula alvo precisa pertencer ao farmland autorado (`courtyard.garden`, `courtyard`, `x=12..17`, `y=20..23`); alvos ocupados por entidade ou objeto colocados usam `Blocked`, e a mutação só ocorre após sucesso da transação pura. O dia tem `864000000000` ticks simulados. `DemoGame.AdvanceFarmingDay` deriva o dia de `SimulationClock.WorldTicks` e chama `FarmingSession.AdvanceToDay`, que reconcilia o salto em uma única passagem por célula, consome a rega no primeiro limite e processa todas as áreas persistidas, inclusive inativas. Uma rega registrada vale no máximo um passo de crescimento; o marcador `LastProcessedDay` impede repetir o mesmo limite. Não há segundo relógio nem calendário.

Solo é desenhado antes de props/personagens; cultivos entram na mesma ordenação determinística por pés/ID/sequência, com ID estável `farm:x,y`. O atlas é emprestado do `ContentManager`, e o caminho estável de draw não cria textura, fonte, render target nem alocação por frame. Cultivos são caminháveis e não geram bloqueadores dinâmicos.

A persistência reutiliza o envelope v1: `DemoSaveData.Farming` é opcional e embutido no `save.json` existente, com `null` para save legado. O DTO guarda o último dia processado, os 12 slots e as células modificadas. `FarmingSession.RestoreForWorldDay` valida o DTO completo antes de substituir a sessão, cria a sessão inicial no dia corrente para save legado — concedendo o inventário inicial uma única vez —, aplica limites atrasados e rejeita estado à frente do mundo; falhas preservam sessão e arquivo. Um objeto `farming` presente mas malformado é rejeitado, não convertido em legado. O caminho de F5 também valida props contra o farmland antes de publicar. O Stage 17C mantém os limites de 12 slots, 32 áreas e 4.096 células totais, rejeita IDs/dias/duplicatas inválidos e preserva o limite de 1 MiB do `JsonSaveStore`. Não há arquivo de save separado, autosave ou migração de schema. Ficam fora dos Stages 17B/17C estações, clima, sprinklers, fertilizantes, qualidade, skills, ferramentas evolutivas, lojas, craft, baús e API de farming na engine.

O Stage 17D não alterou regras, schema ou UI de farming. Ele acrescentou `FarmingWorkloadTests`, que exercita as 24 células da região autorada em um ciclo completo e mede o processamento de quatro limites de dia e o round-trip de save; em Debug, os valores observados foram 5,46 ms e 19,57 ms. A carga de runtime com save isolado cruzou o limite de dia e não apresentou alocação no draw. O perfil gráfico padrão de 1800 frames passou na terceira tentativa, após duas falhas iniciais sob throttling próximo de 1 FPS, com 1.824 updates / 1.800 frames, 0 bytes de draw e 59,8 FPS. Os controles `G`/`H`/`N` da Fase 17 ficam como registro histórico em D066; desde a Fidelidade 5.0, `UseTool`/`CheckAction` substituem esse esquema (D068) e continuam sem salto manual de dia.

## Fidelidade 5.0 — Lote 1: controles contextuais, mouse e organização do Game

O primeiro lote da Fidelidade 5.0 aproximou o esquema de PC da demo do padrão documentado de Stardew Valley sem iniciar a Fase 18. A decisão está em D068 e o lote permanece não commitado; `phase-17` continua sendo a última tag.

### Controles e ações

`DemoAction` passou a ter `UseTool`, `CheckAction`, `InspectTarget`, `Sprint`, `CancelDialogue` e `HotbarSlot1`–`HotbarSlot10`; `Interact`, `SelectTarget`, `UseFarmingTool`, `PlantSeed` e `HarvestCrop` deixaram de existir. `DemoGameplayBarrier` foi reclassificada por inteiro e não há bindings obrigatórios separados para plantar ou colher.

| Intenção | Default atual |
|---|---|
| Mover | WASD ou setas |
| Usar item selecionado | clique esquerdo ou `C` (`useTool`) |
| Checar contexto | clique direito ou `X` (`checkAction`) |
| Menu | `E` ou `Esc` (`toggleMenu`) |
| Hotbar | `1`–`0`, numpad, `-`/`+` e roda do mouse |
| Correr / caminhar | `Left Shift` (`sprint`); com **Corrida automática** ligada (padrão), correr é o normal e `Shift` caminha; desligada, `Shift` corre |
| Inspecionar | `F1` ou botão do meio (`inspectTarget`) |
| Colocar/remover objeto | `P` / `Delete` |
| Sair | `F10` com gameplay liberado |

`Tab`, `F` e `M` ficam sem binding enquanto inventário multi-linha, diário e mapa não existirem. A troca manual de área passou de `Tab` para `F3`; os portais sem `requiresInteraction` (incluindo a estufa) continuam automáticos, enquanto as portas da casa só respondem a `CheckAction` (registro histórico; desde 18/12/2026 as portas da estufa também exigem `requiresInteraction`/`CheckAction` e a estufa fica a oeste da casa). Durante diálogo, `Esc` cancela e `E`/`Enter`/`Espaço`/cliques avançam.

Na aba Opções do menu do jogador, a linha `TitleKey.MenuAutoRun` (pt-BR `Corrida automática`, en `Auto Run`) alterna `PlayerMenuPreferences.AutoRun`, propriedade `init` com default `true` mantida fora do construtor posicional para preservar `title-options.json` legado (`UnmappedMemberHandling.Disallow` e `RespectRequiredConstructorParameters = true`). A alteração é persistida por `LocalProfiles.SavePreferences` antes de aplicar; `DemoGame` expõe `AutoRunEnabled` a `DemoScene`, que calcula a velocidade por `CalculateMoveSpeed`: `running = autoRun != sprintHeld`, multiplicando `PlayerSpeed` por `RunSpeedMultiplier` quando `running` e por `MovementSpeedMultiplier` de energia. O comportamento é política do Game/UI; `DemoScene.Update` e `PlayerMenu` existentes foram estendidos, a Engine permaneceu **KEEP**. `DemoAction.Sprint` continua sendo o modificador direto de compras (Shift+clique direito vende metade) e não muda com Auto Run.

### Resolução contextual

`UseTool` escolhe ferramenta ou semente pela categoria do item; `CheckAction` prioriza NPC no tile alvo e, sem NPC, colhe cultivo maduro. Mouse usa `TargetResolver.GetCursorTarget`; teclado usa `GetDirectionalTarget`. Alcance, ocupação, elegibilidade e mutação continuam no Game. `CheckAction` não remove objetos colocados; a remoção de runtime continua em `Delete`.

### Ownership do lote

| Componente/comportamento | Owner atual | Decisão | Evidência |
|---|---|---|---|
| Roda, botões e bordas do mouse | Engine (`MouseInputSource`, `IMouseInputState`) | EXTEND | API e testes de roda/botões/provider |
| Composição e bordas de teclado+mouse | Engine (`CompositeInputSource`, `ActionInput`, `GameplayInputGate`) | KEEP | reutilizados sem duplicação |
| Identidade das ações, defaults e contexto | Game (`DemoAction`, `DemoConfiguration`, `DemoScene`) | KEEP | settings, cena e testes |
| Geometria e seleção de slots | Engine (`SlotGridLayout`, `SlotSelection`) | KEEP | seleção direta usa `DemoUiState.SelectHotbar` |
| Inventário, farming e recompensas | Game | KEEP | nenhuma regra de farming foi movida |
| Organização de pastas do Game | Game | MOVE mecânico | `git mv`, namespaces e APIs preservados |

A Engine não recebeu ações de gameplay, farming ou inventário; `CCChaos.Engine` continua sem referência a `CCChaos.Game`. Nenhuma capacidade genérica foi duplicada no Game.

### Verificação

Builds Debug/Release com 0 warnings/erros, **636 testes** em cada configuração, `--validate-content` com 0 erros/0 avisos, smoke de 180 frames, perfil de 1.800 frames e 1.000 ciclos com save isolado. A inspeção visual, o áudio e a interação manual não foram executados pelo agente; não há alegação de aceite do novo esquema.

## Fidelidade 5.0 — Lote 2: calendário, sono e processamento noturno

O segundo lote da Fidelidade 5.0 introduziu um ciclo diário de Stardew-like sobre o `SimulationClock` existente, sem criar um segundo relógio e sem mover regras de calendário ou agricultura para a Engine. A decisão está em D069 e o lote permanece não commitado; `phase-17` continua sendo a última tag.

### Modelo temporal e ownership

`SimulationClock.WorldTicks` continua sendo a autoridade única. `0` representa **Primavera 1, Ano 1, 06:00**; o índice do dia é `WorldTicks / 24h`, a janela jogável termina em 26:00 e o despertar ocorre no próximo múltiplo de 24 h, sempre às 06:00. A taxa `600/7` e o resto fracionário foram preservados; menus, diálogo, prompt de sono e bloqueio de colapso pausam o avanço, e `Draw` não altera o relógio.

`GameCalendar`, `GameDate` e `DayTransitionPlanner` são **game-owned**, puros e ficam em `Gameplay/Calendar/`. Eles não dependem de `Game`, `GraphicsDevice`, cena, textura ou UI. `GameCalendar` quantiza o horário em blocos de dez minutos com aritmética inteira, limita a exibição a 26:00 e converte o dia absoluto em quatro estações de 28 dias; `GameDate` valida ano/estação/dia e trata Inverno 28 → Primavera 1 do ano seguinte. `DayTransitionPlan` calcula o despertar, o limite de descarte do scheduler e o dia da agricultura, e prepara uma `FarmingSession` candidata a partir de uma cópia restaurada.

### Sono, colapso e publicação

A Room declara o ponto de sono `(19,11)`, o spawn `wake` no mesmo ponto e a cama como prop `48×16` sobre tiles sólidos. `MapAssets` valida o vínculo e o validador de conteúdo exige o ponto. `CheckAction` a até `interactionRange` abre o prompt modal; `CheckAction`/`AdvanceDialogue` confirmam e `Esc` cancela, sem tecla dedicada. O prompt reutiliza `DemoUiState`, `DemoUiPointer` e o passe de UI existentes.

Sono e colapso compartilham `DemoGame.TryStartDayTransition`, protegido contra reentrância e bloqueando gameplay. A ordem é deliberada:

1. bloquear gameplay e preparar o candidato de agricultura a partir de uma cópia restaurada;
2. montar o DTO candidato com jogador/NPCs no spawn de despertar, relógio no próximo dia e `CalendarVersion` atual;
3. validar o candidato inteiro antes de qualquer publicação;
4. gravar no slot existente com `JsonSaveStore`;
5. somente após sucesso, descartar eventos vencidos, publicar relógio e agricultura e trocar para a cena de despertar.

A sessão viva não é mutada antes da gravação. Falha de save no sono mantém o prompt aberto; falha no colapso mantém o gameplay bloqueado e tenta novamente após um segundo. Com `--dev-tools`, o snapshot de rewind é opcional no colapso obrigatório (energia ≤ -15 ou 26:00): falha de captura/validação não bloqueia a transação canônica, que conclui e registra no status do painel que o rewind ficou indisponível, limpando dirty/override/checkpoint; somente o sono voluntário e o avanço explícito do painel permanecem bloqueados por snapshot incompleto, e `EnergySaveData` continua rejeitando energia ≤ -15 no save. `PublishWakeScene` chama `SceneManager.DiscardPendingChange` para descartar uma troca de cena ainda pendente — o despertar prevalece —, suprime o input até a liberação de todas as ações e ativa a nova cena com tempo zero; o primeiro update da cena restaurada é ignorado para não repetir a borda que confirmou o sono.

### Scheduler e agricultura

`SimulationScheduler.DiscardDue(currentTimeTicks)` é a extensão genérica da Engine: avança o cursor, remove callbacks vencidos sem executá-los e preserva eventos exatamente no início do próximo dia e posteriores. O Game decide o limite com `wake - 1`; não existe segunda fila temporal. O load recria o scheduler no tempo restaurado.

A agricultura continua game-owned. `FarmingState.AdvanceToDay` processa todas as áreas persistidas em uma passagem, inclusive áreas inativas, consome no máximo uma rega por limite e usa `LastProcessedDay` para impedir repetição. O dia do plantio não conta antecipadamente; solo seco não cresce nem mata o cultivo; regrowth e colheita permanecem. As definições de cultura declaram `seasons` (`spring`/`summer`/`fall` nos cultivos atuais); na virada externa para estação não suportada a planta é mantida com `IsDead=true`, o fertilizante do tile sai e a picareta remove a planta morta (`CropRemoved`) antes de resetar o solo vazio (`SoilReset`). Cultura madura sobrevive se a estação seguinte for permitida, e a estufa protegida preserva planta e fertilizante.

### Persistência e migração

O envelope `JsonSaveStore` continua na versão **1**. `DemoSaveData` mantém `WorldTime`, `Farming` e `Areas` e ganhou `CalendarVersion`, cujo valor atual é **1**. Saves sem o campo são versão **0** e passam por `MigrateCalendar` uma única vez no load: o horário intradiário é limitado ao último instante jogável preservando o dia, o dia do farming e os cursores de área. A migração é idempotente. Save legado sem farming permanece versão 0 e tolerante. O calendário atual exige horário jogável, farming presente e `LastProcessedDay` não superior ao dia do relógio.

O save de fim de dia usa o mesmo `save.json` e o mesmo `JsonSaveStore`, sem arquivo paralelo. O candidato é validado antes da escrita; falhas preservam a sessão viva e o último arquivo íntegro. F5/F9 continuam disponíveis para desenvolvimento e usam o mesmo DTO migrado.

### UI e auditoria de pastas

O cabeçalho desenha `Primavera 1, Ano 1 | 06:00` de forma compacta, alinhado à direita na linha do título, e recalcula somente quando o bloco de dez minutos muda. O prompt modal de sono é desenhado no passe de UI, consome ponteiro e mantém menu, hotbar, tooltip, HUD, F12 e foco modal existentes. Não foi criada biblioteca de UI, renderer ou zoom.

| Área | Situação verificada | Decisão |
|---|---|---|
| `Gameplay/Farming` | Módulo puro preservado; agora recebe uma cópia candidata no fim do dia | KEEP |
| `Gameplay/Calendar` | Agrupamento novo para data, aritmética e plano de transição | NEW |
| `World` | `MapAssets`/`PropAssets` já eram o lugar correto; parsing/validação de sono estendidos | EXTEND |
| `Persistence` | `DemoSaveData` já era o DTO do jogo; versão/migração estendidas | EXTEND |
| `Presentation/UI` | Estado, ponteiro e vistas existentes; prompt e texto de calendário acrescentados | EXTEND |
| Engine temporal | Clock e scheduler genéricos; `DiscardDue` acrescentado | EXTEND |
| Engine de cenas | `SceneManager` genérico; `DiscardPendingChange` acrescentado | EXTEND |

Nenhum arquivo foi movido no lote. A raiz do Game continua com `Program.cs`, `DemoGame.cs`, `DemoConfiguration.cs` e o projeto; `Gameplay/Calendar/` contém apenas os três componentes puros e `Presentation/UI/DemoSleepPromptView.cs` é a única vista nova. `DemoGame` permanece coordenador de sessão/cena/save; a aritmética de calendário, o plano, o candidato e a migração têm limites próprios.

### Verificação

Builds Debug/Release com 0 warnings/erros; **669 testes** em cada configuração; `--validate-content` com 0 erros/0 avisos nas saídas compiladas; smoke de 180 frames, perfil de 1.800 frames e 1.000 ciclos com save isolado. O runtime de colapso, o retry após falha de escrita, a migração legada e o reload sem crescimento duplicado estão registrados em `docs/PROGRESS.md`. A confirmação de sono por input físico, a inspeção visual e o áudio não foram verificados manualmente; o caminho de colapso exercita a mesma transição em runtime.

## Fidelidade 5.0 — Lote 3: terreno autorado, ocupação e interação de mapa

O terceiro lote da Fidelidade 5.0 aproximou a leitura do mundo da demo do modelo funcional de Stardew Valley sem substituir o subset Tiled, a colisão existente, o estado mundial da Fase 11 ou as regras de farming da Fase 17. O trabalho continua **não commitado**; `HEAD` permanece `534b420`, a última tag aceita é `phase-17` e nenhum commit, tag ou push foi criado.

### Mapa autorado, estado persistente e cena

A separação introduzida na Fase 11 foi preservada:

- **Mapa autorado:** `TileMap`/`TiledMapReader` continuam imutáveis e descrevem tiles, camadas, tilesets, propriedades e objetos. Nenhuma definição Tiled é tratada como estado mutável.
- **Estado persistente da área:** `WorldState`/`AreaWorldState` continuam sendo a autoridade dos objetos colocados, com IDs estáveis e posições indexadas. O farming mantém seu próprio estado game-owned no `FarmingSession`.
- **Cena ativa:** `DemoScene` recria somente apresentação, entidades, índices espaciais e bloqueadores dinâmicos a partir do mapa e do estado persistente. A cena não é serializada e não se torna autoridade das alterações de gameplay.

O Lote 3 não serializa o mapa completo nem migra mapas Tiled para outro formato. As propriedades de terreno são **dados autorados**, não alterações persistidas pelo jogador.

### Metadados de terreno

A camada de terreno é identificada explicitamente pela propriedade string `layerRole = "terrain"`. Deve existir exatamente uma camada com esse papel por mapa; ausência, tipo inválido ou ambiguidade falham com contexto. Nos dois mapas atuais, a camada `Ground` declara esse papel.

Cada tile do tileset embutido pode declarar:

| Propriedade | Tipo | Padrão | Semântica |
|---|---|---|---|
| `terrain` | string não vazia | obrigatória em célula não vazia | Identificador do tipo de terreno (`grass`, `dirtPath`, `water`, `stone`, etc.) |
| `farmable` | bool | `false` | O tipo de tile é cultivável **se a localização também permitir** |
| `diggable` | bool | `false` | Metadado de capacidade; não autoriza plantio nem amplia a área atual da enxada, restrita a `courtyard.garden` + `farmable` |
| `solid` | bool | `false` | Colisão estática já existente na Engine |

A interpretação é compartilhada por runtime e validação: `TerrainSemantics` no Game lê os GIDs e propriedades tipadas fornecidos pela Engine. `MapAssets.Definition.Read` aplica a validação no carregamento, e `ContentValidator` reutiliza a mesma leitura ao validar a região de farmland. Não há parser paralelo de Tiled nem cópia da semântica no validador.

`farmable` descreve uma capacidade do **tipo de tile**, não uma célula plantável. A política de localização continua sendo a região autorada `courtyard.garden` (`courtyard`, `x=12..17`, `y=20..23`). Uma célula só recebe cultivo quando pertence à região, é farmável no terreno, não é sólida e não está ocupada por entidade ou objeto. Assim, um caminho de terra pode ser `diggable` sem ser `farmable` — mas a enxada atual não o alcança —, e uma área visualmente semelhante a solo pode permanecer não cultivável.

`TerrainCell.Passable` é derivado de `TileMap.IsSolid` apenas para leitura combinada; ele **não** substitui `ICollisionSource`, `TileCollision` ou a consulta de ocupação. Não existe uma flag universal `Passable` interpretada por sistemas diferentes.

### APIs da Engine

- `TileLayer.Properties` expõe as propriedades autoradas da camada como `IReadOnlyDictionary<string, JsonElement>`, sem interpretar gameplay.
- `TileMap.GetTileProperties(layer, column, row)` resolve as propriedades do tile pelo GID da camada, valida que a camada pertence ao mapa e retorna a coleção vazia para célula vazia. A interpretação de `terrain`, `farmable`, `diggable` e `checkDialogueId` permanece no Game.
- `TiledMapReader` continua entregando o mesmo subset e agora preserva as propriedades de camada já suportadas pelo formato.

Essas extensões são genéricas e testadas na suíte da Engine. Nenhum tipo de farming, diálogo ou conteúdo foi movido para `CCChaos.Engine`.

### Interação autorada e prioridade

Props Tiled podem declarar `checkDialogueId` string opcional. `MapAssets.Definition` lê o campo em `PropPlacement.DialogueId` e `ContentValidator` confere a referência contra `Data/dialogue.json`. O pátio autora uma placa em `(19,15)`, com footprint sólido e o diálogo `courtyard.gardenSign`; a placa não é removível e não altera estado.

`CheckAction` mantém a prioridade existente e determinística: NPC no alvo, cultivo/farmland, prop autorado com diálogo, ponto de sono e, por fim, o NPC mais próximo para o teclado. Cada ramo encerra a ação; uma entrada não executa duas ações incompatíveis. A placa reutiliza `TargetResolver`, a barreira de input e o diálogo existentes, sem criar um interpretador de ações, script engine ou reflexão por string.

Portais sem `requiresInteraction` continuam sendo gatilhos de **contato** (interseção de área no Update), enquanto a placa e a cama usam **checagem contextual**. A exceção posterior são as portas da casa, marcadas com `requiresInteraction=true` e resolvidas pelo `CheckAction` via `TransitionInteraction.Find`; no registro histórico a estufa permanecia automática (desde 18/12/2026 as portas da estufa também exigem `requiresInteraction`/`CheckAction` e a estufa fica a oeste da casa). A distinção comportamental entre ação e contato foi preservada; não foi introduzido um sistema universal de `TouchAction`.

O fluxo de sono do Lote 2 não foi alterado: ponto `(19,11)`, pixel `(304,176)`, alcance de 24 px, cama `48×16` sobre as células sólidas `(19–21,12)`, spawn `wake` coincidente e confirmação modal. A interação da placa não interfere nesse ponto.

### Colisão, objetos e persistência

A colisão estática continua autoritativa. `DynamicObstacleGrid` mantém contagem independente por célula; restaurar uma área reaplica os bloqueadores dos objetos persistidos uma única vez; remover um objeto não libera colisão estática nem bloqueadores de outro objeto. O footprint de um prop autorado continua embutido no mapa estático e não pode ser removido por `Delete`.

O schema de save permanece o mesmo: envelope `JsonSaveStore` versão 1, `DemoSaveData.CalendarVersion = 1` e `Farming` opcional. O Lote 3 **não** adiciona propriedades persistidas de terreno e, por isso, não altera versão nem cria migração. A validação do candidato já rejeita objetos salvos sobre terreno sólido (incluindo footprints de props), farmland, corredor de NPC, portal, spawn ou jogador; o novo metadado de terreno não mudou esse contrato.

### Ownership

| Componente | Local | Decisão | Evidência |
|---|---|---|---|
| Leitura de camadas/GIDs e propriedades de tile | Engine (`TileLayer`, `TileMap`) | EXTEND | API tipada + testes em `TiledMapTests` |
| Formato Tiled e subset | Engine (`TiledMapReader`) | KEEP | nenhum formato novo; parser único |
| Semântica de terreno do jogo | Game (`World/TerrainSemantics`) | NEW | `layerRole`/`terrain`/`farmable`/`diggable`, validação e consultas |
| Parsing/validação de objetos e props | Game (`World/MapAssets`) | EXTEND | `checkDialogueId`, `FindPropAt`, validação de terreno |
| Região de farming e regras de plantio | Game (`Gameplay/Farming`) | KEEP | nenhuma regra agrícola movida |
| Uso contextual e prioridade | Game (`Gameplay/DemoScene`) | EXTEND | placa, cama, NPC, cultivo e portal reutilizam a infraestrutura |
| Colisão, estado mundial e save | Engine/Game existentes | KEEP | contratos da Fase 11 e do Lote 2 preservados |
| Validação de conteúdo | Game (`ContentValidation`) | EXTEND | runtime e validador compartilham `TerrainSemantics` |

### Compatibilidade e limites

- A agricultura persistida da Fase 17 continua colhível; a região autorada continua obrigatória e o plantio inválido não consome semente.
- O calendário 6h–2h, o sono, o despertar, o processamento noturno único e `CalendarVersion = 1` permanecem intactos.
- `diggable` é metadado validado e exposto, mas a enxada continua restrita à região de farmland; ampliar a área cultivável exigiria uma decisão de gameplay e migração próprias.
- `layerRole` e `terrain` em célula não vazia são obrigatórios; `farmable` e `diggable` são as únicas capacidades opcionais, com default `false`. Mapas anteriores ao lote precisam declarar os campos obrigatórios para carregar.
- A água do Pátio em `(25,13)–(26,14)` é passável na colisão atual, apesar do metadado `terrain: "water"`. Corrigir isso exige uma decisão de conteúdo/colisão e não foi feito neste lote.
- A placa é a única interação autorada nova; não há placas genéricas, cutscenes, comandos arbitrários ou um sistema completo de trigger actions.
- Inspeção visual, áudio, input físico de sono, Windows e Android continuam sem verificação manual nesta máquina.

## Fidelidade 5.0 — Lote 4: agenda de NPCs e presença lógica entre áreas

O quarto lote da Fidelidade 5.0 adicionou uma agenda diária orientada a dados e separou a **presença lógica** do NPC da cena que o apresenta. O trabalho continua **não commitado**; `HEAD` permanece `534b420`, a última tag aceita é `phase-17` e nenhum commit, tag ou push foi criado. A Engine não recebeu API de agenda, NPC ou portal: a política é do jogo e a BFS existente foi suficiente.

### Modelo de dados e seleção

`Data/schedules.json` declara um `default` obrigatório e variantes exatas por estação/dia para cada NPC. `NpcScheduleCatalog` valida a forma antes de qualquer referência de mapa:

- `time` é a **partida**, no formato `HH:MM`, em blocos de dez minutos entre 06:00 e 26:00;
- a primeira entrada é exatamente 06:00 e os horários são estritamente crescentes;
- `commitment` é `stay`, `visit` ou `travel`;
- `areaId`, `tileX` e `tileY` identificam a presença de destino;
- `facing` é obrigatório e aceita `up`, `down`, `left` ou `right`.

A chave da variante é `estação:dia` (por exemplo, `spring:5`); o ano é ignorado para manter a recorrência. Uma variante exata prevalece; sem ela, o `default` é usado e `UsedDefaultFallback` registra o fato, sem erro. Default ausente/vazio, variante duplicada, estação/dia inválido ou horário malformado são erros de conteúdo. Referências de área, alvo e rota pertencem ao validador.

`courtyard.greeter` percorre Pátio e Sala de teste no default e tem uma variante real em Primavera, dia 5. `room.greeter` tem agenda própria na Sala. Nenhum NPC foi duplicado para representar a mesma pessoa em outra cena.

### Cursor, roster e projeção

`NpcScheduleRunner` é o cursor de um NPC. Ele seleciona a agenda do dia, guarda a última entrada aplicada e devolve somente as partidas atravessadas desde a chamada anterior. `Initialize` é usado no restore e posiciona o cursor no último compromisso vencido **sem** disparar movimento; `Restart` reinicia no começo do dia; `Advance` percorre todas as entradas devidas no intervalo, inclusive após um update grande.

`NpcRoster` é a fonte lógica única do processo, criada e possuída por `DemoGame`. Ele contém um `DemoNpc` por definição autorada, com runner quando há agenda, área corrente, posição, interação e navegação transitória. NPC sem definição em `schedules.json` permanece no roster e conserva a patrulha autorada. A cena ativa não cria nem descarta o ator: `DemoScene` recebe o roster, mantém um array fixo e projeta apenas os atores cuja `CurrentAreaId` coincide com a área. `SyncNpcActivation` adiciona/remove a **mesma** `Entity` na `EntityCollection` e ajusta os contadores de recursos. `EntityCount` é a quantidade de entidades ativas, não o tamanho do roster.

O update do host continua autoritativo: o `SimulationClock` avança, a cena atualiza e `NpcRoster.Advance` aplica as partidas devidas. Um ator fora da cena não é atualizado visualmente, mas sua agenda continua. Quando volta a ser projetado, é o mesmo objeto lógico que reaparece, sem “fantasma” ou segunda cópia.

### Travessia e navegação

`NpcTravelPlanner` reutiliza `GridPathfinder` e os portais autorados. Ele procura uma transição direta cujo `targetMap` coincide, valida uma célula livre do portal por BFS a partir do tile atual e exige o `targetSpawn` no destino. Não há A*, navmesh, mapa de navegação paralelo ou rota multi-hop.

`NpcPatrolNavigator` ganhou `GoTo`, `ClearDestination`, `Rebind`, `HoldAt`, `HasArrived` e `DirectDestination`, mantendo a BFS, o seguimento cardinal e a colisão existentes. Um ator ativo caminha até o destino intra-área ou até o portal; ao alcançar o portal, troca a área lógica, entra no spawn do destino e mantém o tile da agenda como destino pendente. A sincronização seguinte o desativa na cena de origem; ao projetar a área de destino, o mesmo ator continua do spawn até o alvo por BFS e aplica o `facing` autorado na chegada final.

Um ator inativo que precisa mudar de área é reconciliado por teleporte/hold no estado lógico, pois não há simulação visual fora da cena. `Deactivate` conclui uma viagem pendente no spawn do destino, evitando reaparecer no portal de origem. A rotina antiga de patrulha permanece para NPCs sem agenda, inclusive após reset de dia e restauração de save; não foi criado um segundo navegador.

### Save e restauração

O envelope `JsonSaveStore` permanece na versão 1 e `DemoSaveData.CalendarVersion` permanece 1. `Npcs` passa a representar o roster completo. `DemoNpc.State` tem `AreaId` opcional, serializado somente quando o ator está fora da área ativa; com `AreaId` nulo, o JSON mantém o formato anterior (`entity` e `interactionCount`).

A validação exige os NPCs da área ativa, rejeita ID duplicado/desconhecido, área inexistente e posição obstruída, mas aceita a ausência de atores inativos em saves legados. A restauração aplica a posição e a área salvas, inicializa o cursor sem repetir partidas passadas e preserva o ator fora da área ativa. Se o save foi feito no meio de uma travessia, o compromisso corrente reconcilia a área lógica; fora isso, a posição salva é autoritativa até a próxima partida. Estados ausentes voltam à posição autorada; NPCs sem agenda retomam a patrulha.

O fluxo de sono/colapso do Lote 2 continua atômico: prepara um roster candidato no instante do despertar, reinicia a agenda no começo do dia, captura o estado, valida o `DemoSaveData`, grava e só então publica relógio, farming, roster e cena. Rota, cursor, temporizador e animação não são serializados.

### Validação compartilhada

`NpcScheduleCatalog.ReadDocument` e `NpcScheduleValidator.Validate` são usados por `DemoGame.LoadContent` e por `ContentValidator`/`--validate-content`. O runtime lança o primeiro erro formatado; a CLI acumula diagnósticos. Regras principais:

- todo `npcId` de agenda existe em um único mapa; NPC autorado sem agenda conserva a patrulha legada;
- `facing` obrigatório e válido (`up`, `down`, `left`, `right`); alvo dentro do mapa, não sólido, fora de prop autorado, portal, spawn, ponto de sono, farmland e área protegida de outro NPC;
- primeira entrada `stay` na área autorada e alcançável por BFS a partir da posição do NPC;
- mudança intra-área com rota BFS; mudança entre áreas com `travel`, portal direto e rota BFS nas duas pontas;
- `Data/schedules.json` ausente é erro de conteúdo.

Erros de topologia de mapas são relatados primeiro e interrompem a validação de rotas derivadas, evitando cascata. A agenda atual passa com 0 erros e 0 avisos.

### Ownership

| Componente | Local | Decisão | Evidência |
|---|---|---|---|
| Catálogo, variantes e parser | Game (`Gameplay/Npc/NpcScheduleCatalog`) | NEW | horário de partida, blocos e fallback |
| Cursor de agenda | Game (`Gameplay/Npc/NpcScheduleRunner`) | NEW | entrega ordenada e saltos grandes |
| Roster e restore | Game (`Gameplay/Npc/NpcRoster`) | NEW | fonte lógica independente da cena |
| Ator, viagem e hold | Game (`Gameplay/Npc/DemoNpc`) | EXTEND | reutiliza navigator, colisão e `EntityState` |
| Resolução de portal | Game (`Gameplay/Npc/NpcTravelPlanner`) | NEW | usa `GridPathfinder`; sem navegação paralela |
| Validação de agenda | Game (`Gameplay/Npc/NpcScheduleValidator`) | NEW | mesma regra no runtime e na CLI |
| Projeção/ativação | Game (`Gameplay/DemoScene`) | EXTEND | roster é a autoridade; cena apenas apresenta |
| Save/validação | Game (`Persistence/DemoSaveData`) | EXTEND | `AreaId` aditivo e compatibilidade legada |
| BFS, seguimento, entidades e clock | Engine existente | KEEP | nenhuma lacuna genérica nova |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **705 testes** em cada configuração; `--validate-content` com 0 erros/0 avisos na origem e na saída compilada; smoke Debug de 180 frames (190 updates/180 frames em repetição isolada) e Release (187/180), e 1.000 ciclos (1.065 updates/953 frames), com recursos 0/0/0 após o descarte. O perfil de 1.800 frames não foi reexecutado no Lote 4.

A agenda cobre os dois NPCs atuais, com orientação por compromisso, e é recorrente por estação/dia; NPCs sem agenda mantêm a patrulha legada; não há clima, festivais, relações, cutscenes ou comandos arbitrários. A travessia é direta por portal, entra pelo spawn de destino e não há animação de entrada/saída nem colisão entre NPCs. A caminhada/travessia visual, o áudio, F5/F9, Windows e Android continuam pendentes de verificação manual.

**Nota de conteúdo (01/01/2027, árvore local sem commit sobre `23fdb26`):** a agenda de produção atual cobre três NPCs (`farm.neighbor`, `farm.traveler`, `farm.itinerant`); o texto acima registra o Lote 4 histórico. `farm.neighbor` passou a ter rotina completa na Fazenda com viagem de ida e volta à `farmhouse` (`toFarmhouse`/`toFarm`) e variante exata `winter:1`; `NpcScheduleValidator`/`--validate-content` confirmam 0 erros contra mapas, farmland, props, portais, spawns e proteção de NPCs. A simulação headless em `NpcScheduleTests` percorre `default` e `winter:1` com relógio 600/7 e colisão dinâmica de `resources.json`, verificando cada compromisso e a projeção do ator entre áreas; a verificação manual/visual da caminhada/travessia permanece `NOT VERIFIED`. Nenhuma API nova de Engine ou código de runtime do Game foi necessário (Engine **KEEP**, Game **EXTEND** em dados/testes); suíte local observada **2.086/2.086** em Debug e Release.

## Fidelidade 5.0 — Lote 5C: escala independente da interface

O quinto lote da Fidelidade 5.0 separou a escala da UI do zoom do mundo. A decisão está em D071 e o trabalho permanece **não commitado**; `HEAD` é `5d931bd`, `phase-17` continua sendo a última tag e nenhum commit, tag ou push foi criado. A resolução interna, o render target, a câmera e a composição final continuam iguais; nenhuma segunda câmera, renderer, UI manager ou target foi criada. **Nota de superação (D091, 18/12/2026):** a resolução lógica/interna 480×270 e a independência mundo/UI permanecem, mas o target único do `SpriteRenderer` passou a ser dimensionado ao raster físico de `Layout.Destination` e a ser composto 1:1 no backbuffer; isso evita minificar glifos/ícones da UI em escala <100% dentro do alvo interno. Não há segundo target, renderer, câmera ou manager.

### Transformação e fluxos

`UiScaleTransform` é a única transformação entre a UI lógica e a resolução interna. `GetLogicalSize` usa divisão para baixo e devolve uma viewport positiva; `ToInternal`/`ToLogical` são inversas; `TryWindowToLogical` aplica primeiro `PresentationLayout.TryWindowToInternal` e depois a escala, rejeitando letterbox e coordenadas inválidas. `SpriteRenderer.BeginUi(float scale)` abre o passe de UI existente com essa transformação. O mundo continua usando `Camera2D.Zoom`, culling em espaço de mundo e `Camera2D.InternalToWorld`; a UI não recebe câmera.

Os fluxos ficam explícitos:

- mundo: `world → Camera2D.Zoom → interno (480×270) → DestinationScale → raster do destino`;
- UI: `lógica → uiScale → interno (480×270) → DestinationScale → raster do destino`;
- overlay sem câmera: `interno → DestinationScale → raster do destino`;
- ponteiro de UI: `janela → interno (apresentação) → lógico (UI)`;
- ponteiro de mundo: `janela → interno → Camera2D.InternalToWorld`.

`PresentationLayout.DestinationScale` fornece os pixels físicos do destino por unidade interna (vazio = zero); `Camera2D.GetRasterViewMatrix(pixelScale)` compõe `GetViewMatrix() * Scale(pixelScale)` para mundo/overlay com câmera, e `SpriteRenderer.BeginUi(scale)` usa `Scale(scale × DestinationScale)`; `EndFrame` desenha o único alvo 1:1 em `Destination`. `UiRasterSnap.SnapDrawScale` desconta a escala da UI no desenho de sprites em coordenadas lógicas, corrigindo a escala duplicada do overload posicional. `CaptureFrame` salva a resolução do destino (ex.: 960×540 na janela padrão, Integer 2×). Em `Integer` com janela mínima 480×270 (1×) e estágio a 75%, a escala efetiva ainda é 0,75 e há minificação nearest; não é um novo contrato de zoom mínimo nem de resolução de janela.

Tamanhos lógicos: 640×360 (75%), 480×270 (100%), 384×216 (125%) e 320×180 (150%). A escala da UI não altera câmera, zoom do mundo, culling, alvos de ferramenta, farming, calendário, roster de NPCs ou save.

### Geometria, reflow e controle

`DemoConfiguration.UiScalePercent` valida 75–150 em passos de 5, com ausência = 100; `DemoUiScale` compartilha os limites. `DemoUiState` mantém a transformação, o tamanho lógico, o texto `NN%` e a geometria; `DemoHudLayout` posiciona dicas, cabeçalho, hotbar e limites de diagnóstico no espaço lógico. `DemoGame.RebuildUiScale` re-quebra as instruções, reconstrói HUD, diálogo e catálogo e publica `ApplyLayout` fora do draw. `DemoDialogue` pagina no espaço lógico, `DemoTooltipView` usa `LogicalBounds` e `DemoUiPointer` usa a mesma inversa do desenho.

Em 100% a geometria histórica do HUD/menu é preservada. Em 150%, a hotbar mantém 12 slots e o menu 4×3; o menu compacta slot/gap/padding para não cobrir a hotbar, o cabeçalho pode omitir a linha de áudio e reduzir diagnósticos, e a barra de dicas trunca com `...` usando cache por texto/largura. Diálogo, calendário, F12, tooltip e prompt de sono cabem na viewport lógica.

O rodapé “Escala da interface” do menu existente desenha `−`, valor e `+`. Cada clique vale 5 pontos; os botões são desabilitados em 75/150; não há wrap nem repetição por botão mantido. O clique é consumido uma única vez, a nova geometria só é usada no update seguinte e ponteiro/hover são limpos. O controle exige menu aberto e não atua durante diálogo ou prompt de sono. Não existe atalho global; `F2` continua alternando somente `integer`/`fit`. A alteração do menu é somente de sessão: `settings.json` e `save.json` não são reescritos.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Transformação lógica/interna e inversa do ponteiro | Engine (`UiScaleTransform`) | NEW | matemática genérica, sem semântica de HUD ou menu |
| Passe de UI escalado | Engine (`SpriteRenderer.BeginUi`) | EXTEND | reutiliza batch e target existentes |
| Apresentação/letterbox | Engine (`PresentationLayout`) | KEEP | única conversão janela → interno |
| Configuração e limites da escala | Game (`DemoConfiguration`, `DemoUiScale`) | NEW | política do jogo |
| Geometria, reflow e hit testing | Game (`DemoUiState`, `DemoHudLayout`) | EXTEND | HUD/menu/tooltip pertencem ao jogo |
| Rodapé e consumo do clique | Game (`DemoMenuView`, `DemoGame`) | EXTEND | reutiliza menu modal e gate existentes |
| Câmera, zoom, culling, save | Engine/Game existentes | KEEP | nenhum contrato novo necessário |
| Rasterização no destino (`DestinationScale`) | Engine (`PresentationLayout`) | EXTEND | pixels físicos por unidade interna, inclusive Fit fracionário |
| Matriz mundo/overlay no raster | Engine (`Camera2D.GetRasterViewMatrix`) | EXTEND | compõe a escala física depois do zoom e da origem alinhada |
| Escala de desenho de sprite em UI | Engine (`UiRasterSnap.SnapDrawScale`) | EXTEND | desconta a escala da UI e corrige escala duplicada |
| Alvo único dimensionado ao destino | Engine (`SpriteRenderer.EnsureFrameTarget`) | EXTEND | recria/descarta só em mudança de layout; sem alloc por frame estável |
| Política de zoom/escala, persistência e composição | Game (`DemoConfiguration`, `DemoUiState`, `DemoGame`) | KEEP | limites 75–200% / 75–150%, passos de 5% e cena inalterados |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **905 testes** em cada configuração, 0 falhas e 0 skips; `--validate-content` com 0 erros/0 avisos na origem. Smoke Debug de 180 frames passou em 100% e em uma cópia isolada com 150%, ambos com **188 updates / 180 frames** e recursos 0/0/0. O perfil Release de 1.800 frames terminou com **1.826 updates**, 0 bytes de draw nos quatro cenários e 344 bytes no update de `walking`. `--scene-cycles` não foi executado porque o lote não altera ativação/descarte de cenas nem criação de recursos.

A aparência em 75/125/150%, a legibilidade dos textos re-quebrados, o clique nos botões `−`/`+`, F2/resize, a troca de área, o áudio e o input físico continuam pendentes de verificação manual. A escala do menu não é persistida; reiniciar restaura `uiScalePercent` do arquivo. Windows e Android não foram testados.

## Fase 18A — Recursos destrutíveis e colisão reidratada

O 18A introduziu o primeiro domínio Game-owned de recursos conversíveis da Fazenda. A decisão está em D075. O lote é deliberadamente parcial: catálogo, colisão e estados puros existem; ferramenta, dano jogável, recompensa, atualização visual e persistência pertencem aos lotes seguintes. A Engine permaneceu em **KEEP**.

### Catálogo e instâncias

- `Data/resources.json` é a autoridade Game-owned de tipos e instâncias. Ele é emitido por `scripts/art/generate_farm_map.py` a partir das mesmas listas que geram `Farm.tmj`, junto do manifesto e das prévias.
- O documento v1 contém `types` (`tree` 10+5 acertos; `rock` 1 acerto) e `instances` com `id`, `areaId`, `typeId`, `visual` (`layerId`, `tileX`, `tileY`, `width`, `height`) e `blockingCells`.
- Cada instância referencia exatamente uma camada `Tree_*`/`Rock_*` já existente; a camada visual continua sendo a única representação do 18A. Não há sprite, atlas ou entidade duplicada.
- Os 23 footprints convertidos (13 troncos 1×1 e 10 células de base 2×1) saíram de `Obstacles`. Cercas, arbustos, troncos caídos, água e demais obstáculos permanecem estáticos e não são destrutíveis.

### Estado, sessão e colisão

- `ResourceState` guarda `Stage` (`Intact`/`Stump`/`Removed`) e `RemainingHits`; `ApplyHit` é puro e devolve `Damaged`, `BecameStump`, `Removed` ou `Unchanged`.
- `ResourceSession` pertence a `DemoGame`, sobrevive às trocas de área e expõe `Version`; carregar save recria a sessão intacta porque o 18A não persiste o estágio.
- `DemoScene` cria um `DynamicObstacleGrid` sobre `TileMap`, adiciona props/objetos colocados e chama `ResourceCollisionHydrator.Apply(session, areaId)`. O update só reaplica quando `Version` ou área mudam.
- O hidratador registra as células que adicionou, mantém uma contribuição por célula e remove somente essa contribuição. `DynamicObstacleGrid` compõe contagem dinâmica com `TileMap.IsSolid`, então remover um recurso nunca libera água, cerca ou outro blocker estático.
- Áreas sem recursos (Pátio/Sala) não recebem blockers; ao trocar de área, o hidratador da nova cena é construído do zero e a sessão permanece a mesma.

### Validação compartilhada

`ResourceValidator` roda no `DemoGame.LoadContent` e em `--validate-content`. Ele exige área carregada, camada de profundidade `depthMode=feet`, bounds visuais exatos, preenchimento completo do retângulo, células dentro do visual, footprints disjuntos, células não estáticas e ausência de conflito com farmland, props, spawns, portais e área protegida de NPC. O parser do catálogo rejeita IDs/versão/hits/dimensões inválidos, tipos desconhecidos, camadas repetidas e células fora do visual.

`DemoSaveData.Validate` recebe `ResourceCatalog?` opcional. Como não há estado de recurso no save, toda célula catalogada é tratada como bloqueada ao validar jogador, NPC e objeto colocado. O schema e o envelope de save não mudaram.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Catálogo, tipos, estado e validação de autoria | Game (`Gameplay/Resources`) | NEW | regras e conteúdo específicos da Fazenda |
| Sessão de recursos entre áreas | Game (`DemoGame`) | NEW | mesma política de `FarmingSession` |
| Reidratação por cena | Game (`DemoScene`, `ResourceCollisionHydrator`) | NEW | composição de política sobre a grade existente |
| Grade dinâmica e contagem por célula | Engine (`DynamicObstacleGrid`) | KEEP | `AddObstacle`/`RemoveObstacle` e base estática já bastavam |
| Leitura Tiled, camadas e `IsSolid` | Engine | KEEP | nenhum formato ou contrato novo |
| Save/validação de colisão | Game (`DemoSaveData`) | EXTEND | parâmetro opcional, sem mudança de schema |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **996 testes** em cada configuração, 0 falhas e 0 skips. `--validate-content` na origem e na saída compilada retornou 0 erros/0 avisos. O gerador foi executado duas vezes com hashes idênticos. Smoke de 180 frames iniciou na Fazenda, encerrou com código 0, 346 updates/180 frames e recursos 0/0/0.

O 18A não implementa uso de ferramenta, dano por input, queda de item, regeneração, toco visual, colisão de atores com o estágio removido em save, nem qualquer escrita de estado no save. O `NpcScheduleValidator` ainda usa a colisão estática; as rotas atuais não cruzam recursos, mas a integração deve ser reavaliada quando o catálogo crescer. A inspeção manual do bloqueio e da troca de área continua pendente. O 18B e o 18C foram executados em seguida e estão registrados abaixo.

## Fase 18B — Ferramentas, dano e estágios visuais de recursos

O 18B conecta o domínio do 18A ao `UseTool` e ao desenho por profundidade, **sem** recompensa, regeneração, persistência ou migração de save. A decisão está em D076. A Engine permaneceu em **KEEP**: o corte visual reutiliza as células já fornecidas por `DepthElement`, e a colisão continua no `DynamicObstacleGrid`.

### Catálogo, ferramenta e toco

- `Data/resources.json` v2 adiciona `toolItemId` por tipo (`tree` → `axe`; `rock` → `pickaxe`) e `stumpRows` por `visual` (árvore `1`; pedra `0`). O gerador emite ambos a partir das mesmas listas de `Farm.tmj`.
- O parser rejeita ferramenta ausente/inválida e incoerência entre `stumpRows` e `HasStump`; para tipos com toco, toda célula de bloqueio precisa permanecer visível na linha inferior. O validador recebe o `ItemCatalog` e exige item existente e de categoria `tool`.
- `Data/items.json` define `axe` (frame 24) e `pickaxe` (frame 25), ambos `maxStack=1`. O atlas `Farming.png` passou a 128×64 (8×4); os frames 0–23 foram preservados e 26–31 estão reservados.
- O inventário inicial de jogo novo é enxada, regador, machado, picareta, sementes A e sementes B. Saves legados sem `farming` recebem esse inventário uma vez; inventários já persistidos não são migrados neste lote.

### Uso, colisão e desenho

- `ResourceSession.TryGetAt(areaId, x, y)` pesquisa somente células bloqueantes vivas. `ApplyHit(id, selectedItemId)` devolve `WrongTool` sem mutar quando o item não é o autorado e `Unchanged` para recurso removido; `Version` só avança em mudança real de estágio.
- `DemoScene.ExecuteToolAction` resolve o recurso bloqueante antes do farmland. Em `BecameStump`/`Removed`, reaplica o hidratador, invalida a navegação de NPCs e reconstrói a faixa estática do draw. O toco continua sólido; a remoção retira apenas a contribuição dinâmica.
- `DrawItem` carrega uma linha mínima visível: intacto desenha todas as células; toco desenha apenas as `stumpRows` inferiores da camada; removido não gera item. A linha é local à camada de profundidade, não coordenada absoluta do mapa.
- Mensagens de dano/toco/remoção/ferramenta errada usam `farming-messages.json` e a barra de dicas existente.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Mapeamento ferramenta↔tipo, dano e mensagens | Game (`Gameplay/Resources`, `Gameplay/Farming`) | EXTEND | regras específicas da Fazenda |
| Consulta por célula e recorte de estágio | Game (`ResourceSession`, `DemoScene`) | EXTEND | composição sobre catálogo e `DepthElement` existentes |
| Células visuais e ordenação | Engine (`MapAssets.DepthElement`, `DepthSort`) | KEEP | nenhum contrato novo necessário |
| Colisão dinâmica | Engine (`DynamicObstacleGrid`) | KEEP | `AddObstacle`/`RemoveObstacle` já bastavam |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **998 testes** em cada configuração, 0 falhas e 0 skips. `--validate-content` na origem e na saída compilada retornou 0 erros/0 avisos. O gerador foi executado duas vezes com hashes idênticos. Smoke de 180 frames iniciou na Fazenda, encerrou com código 0, 241 updates/180 frames, recursos 0/0/0 e 0 bytes de alocação no draw estável.

Não há recompensa, queda de item, regeneração, persistência do estágio no save nem migração de inventários antigos. Carregar save recria os recursos intactos. A inspeção manual dos golpes, do toco, da colisão removida, dos ícones e do round-trip de save continua pendente. O 18C foi executado em seguida e está registrado abaixo.

## Fase 18C — Recompensas, inventário e persistência dos recursos

O 18C fecha o ciclo de coleta do 18A/18B: recompensa determinística no inventário real, recusa atômica quando não há capacidade, snapshot de estágio/HP/colisão no save principal e reconciliação de ferramentas legadas. A decisão está em D077. A Engine permaneceu em **KEEP**; todo o domínio continua Game-owned.

### Recompensa e capacidade

- `ResourceTypeDefinition` declara `intactReward`/`stumpReward` com `itemId` e `quantity`; os valores autorados são 12 wood (árvore intacta→toco), 5 wood (toco→removida) e 1 stone (pedra→removida). O parser exige quantidade 1–999 e o validador exige item existente, empilhável e compatível com o estágio.
- `wood`/`stone` são itens `produce` de `maxStack=99` nos frames 26/27 do atlas `Farming.png`; os frames 0–25 e as demais texturas não foram reindexados. O gerador de materiais usa o mesmo pipeline MGCB/`ContentManager`; não há textura por frame.
- `ResourceSession.ApplyHit` devolve `ResourceHitOutcome(Result, Reward)`. A recompensa só existe quando o golpe conclui uma transição; dano intermediário, ferramenta errada e recurso já removido devolvem `null`.
- `DemoScene` chama `Inventory.CanAdd` antes do golpe conclusivo. `InventoryFull` preserva HP, estágio, `Version`, colisão e itens. A publicação adiciona a recompensa ao mesmo `Inventory` e, somente em mudança de estágio, reaplica o hidratador, invalida a navegação e reconstrói o desenho. A instância viva de inventário nunca é substituída.

### Persistência e legado

- `DemoSaveData.Resources` é opcional e aditivo. `ResourceSaveData.Instances` é uma lista esparsa de `areaId`, `instanceId` estável, `stage` (`intact`/`stump`/`removed`) e `remainingHits`; a ausência representa o estado autoral inicial. A captura percorre o catálogo em ordem estável e omite instâncias intactas com HP cheio.
- `ResourceSession.Restore` valida o snapshot completo antes de construir a sessão candidata: coleção nula, excesso de entradas, IDs duplicados/desconhecidos, área divergente, estágio desconhecido e HP fora do intervalo do estágio são rejeitados. `DemoSaveData.Validate` usa a sessão restaurada para validar jogador, NPCs e objetos sobre células que deixaram de bloquear; save inválido não publica nada.
- F5 captura inventário e recursos no mesmo `DemoSaveData`; F9 valida, restaura farming/recursos e constrói a cena antes de substituir `_worldResources` e o estado vivo. O candidato de sono/colapso inclui recursos, inventário, clock, farming e NPCs e só publica após a gravação atômica bem-sucedida.
- O envelope do save continua v1, `CalendarVersion=1`, limite de 1 MiB e publicação atômica. Saves sem `resources` restauram todas as instâncias intactas.
- Inventários legados sem axe/pickaxe recebem uma reconciliação única em slots vazios, nunca sobre itens existentes. Se não houver espaço, `ToolReconciliationPending` é persistido e consumido apenas por um evento real de capacidade (`FarmingSession.Plant` ao consumir a última semente), não por nova carga ou polling.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Valores de recompensa e materiais | Game (`Data/resources.json`, `Data/items.json`) | NEW | conteúdo específico da Fazenda |
| Pré-validação e publicação da recompensa | Game (`DemoScene`, `ResourceSession`) | EXTEND | regra de gameplay sobre inventário existente |
| Snapshot esparso e validação | Game (`ResourceSession`, `DemoSaveData`) | EXTEND | DTO opcional no save v1, sem novo store |
| Reconciliação de ferramentas legadas | Game (`Inventory`, `FarmingSession`) | EXTEND | marcador persistente e evento real de capacidade |
| Grade dinâmica, depth sort e store | Engine | KEEP | `DynamicObstacleGrid`, `DepthElement`/`DepthSort` e `JsonSaveStore` já bastavam |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **1012 testes** em cada configuração, 0 falhas e 0 skips; `--validate-content` na origem e na saída Release retornou 0 erros/0 avisos; smoke de 180 frames iniciou na Fazenda, encerrou com código 0, **215 updates/180 frames**, recursos 0/0/0 e 0 bytes de alocação no draw estável.

Não há drop físico, RNG, regeneração, profissão, energia/XP, crafting, ferramenta melhorada ou UI nova. A inspeção manual de golpes, ícones/tooltips, inventário cheio, F5/F9, sono e troca de área continua pendente. O 18D foi executado em seguida e está registrado abaixo.

## Fase 18D — Integração jogável e validação final

O 18D fecha a Fase 18 sem ampliar o escopo de gameplay. Ele consolida dois seams de produção e prova que ação, recompensa, colisão, navegação, save e virada de dia usam o mesmo estado, sem um segundo caminho de teste.

### Ação e recompensa no caminho de produção

`ResourceActionExecutor` é a única implementação de golpe chamada por `DemoScene.ExecuteToolAction`. O alvo vem do `TargetResolver` e o item selecionado da hotbar; o executor pré-valida a recompensa inteira com `Inventory.CanAdd`, aplica `ResourceSession.ApplyHit` e publica o material somente quando o resultado é uma transição. Em mudança de estágio, o mesmo executor reaplica `ResourceCollisionHydrator`, invalida a navegação e reconstrói a faixa estática. Ferramenta errada, alvo removido/fora de alcance e inventário cheio não mutam HP, estágio, `Version`, colisão nem itens. Uma pilha compatível com espaço, mesmo com os doze slots ocupados, aceita a recompensa.

### Transação de sono e colapso

`DayTransitionRunner` concentra a orquestração compartilhada chamada por `DemoGame` para sono voluntário e colapso automático. A ordem é: validar o planner, preparar farming/clock/NPCs, capturar recursos e inventário no `DemoSaveData` candidato, validar o candidato com o catálogo e o mundo restaurados, criar a cena de destino, gravar pelo `JsonSaveStore` e só então publicar. A escolha do plano respeita o limite jogável: `PlanSleep` para sono voluntário, `PlanEnergyCollapse` para colapso por energia antes de 26:00 e `PlanCollapse` quando a energia colapsa em ou depois de 26:00. Assim, uma energia que zera no mesmo update da virada não entra em retry permanente de fade. Falha de validação ou de escrita descarta a cena candidata, preserva o save válido e o estado vivo e não chama a publicação; a nova tentativa avança exatamente um dia. A política de quando o sono é voluntário ou colapso continua em `DemoGame`. F5 continua sendo um snapshot imediato: uma falha de escrita preserva o último arquivo válido, mas loot já obtido em memória pode não estar nesse arquivo.

### Ownership

| Responsabilidade | Dono | Classificação | Justificativa |
|---|---|---|---|
| Execução de golpe, recompensa e mensagens | Game (`ResourceActionExecutor`, `DemoScene`) | NEW | política concreta de recurso sobre inventário e colisão existentes |
| Transação de sono/colapso | Game (`DayTransitionRunner`, `DemoGame`) | NEW | orquestração de regras do jogo sobre store e cena existentes |
| Grade dinâmica, depth sort e save atômico | Engine | KEEP | `DynamicObstacleGrid`, `DepthElement`/`DepthSort` e `JsonSaveStore` já bastavam |
| Catálogo, snapshot e validação | Game (`ResourceSession`, `DemoSaveData`) | KEEP/EXTEND | schema v1 aditivo já existente; nenhuma API genérica nova foi necessária |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **1020 testes** em cada configuração, 0 falhas e 0 skips. `--validate-content` na origem, na saída padrão e na saída Release retornou 0 erros/0 avisos. O smoke de 180 frames iniciou na Fazenda, encerrou com código 0, **318 updates/180 frames**, recursos `0/0/0` e 0 bytes de alocação no draw estável. O perfil Release de 1800 frames iniciou no Pátio, encerrou com código 0, **1845 updates/1800 frames**, `inactiveUpdates=0`, 0 bytes estáveis em draw/update e recursos `0/0/0`; ele não mede a destruição de recursos na Fazenda. Mil ciclos de cena encerraram com código 0, **1000 transições**, cenas/texturas/entidades estáveis em `1/1/2` e recursos finais `0/0/0`; a alocação de update (~4,4 MB por 60 ciclos) vem da reconstrução de cena, não do draw.

Os testes não instanciam `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`; eles exercitam as mesmas classes `ResourceActionExecutor` e `DayTransitionRunner` chamadas por esses tipos. A inspeção manual de golpes, toco/remoção, ícones/tooltips, inventário cheio, F5/F9, sono, troca de área e reinício continua pendente, assim como aparência, input físico, áudio, Windows e Android. O 18D termina aqui; a Fase 19 não foi iniciada.

## Fase 19A — Fundação de Combate e Espada Direcional

O 19A inicia a Fase 19 com primitivas reutilizáveis de combate 2D em `CCChaos.Engine.Combat` e uma fatia jogável na demo (`CCChaos.Game.Combat`), mantendo inimigos ativos para o 19B e compatibilidade/integração definitiva para o 19C. A decisão está em D079.

### Contratos genéricos na Engine (`CCChaos.Engine.Combat`)

- **`HealthState` e `DamageResult`:** vida com máximo positivo, HP no intervalo `[0, MaximumHealth]`, estado derivado `IsAlive`/`IsDefeated`, dano positivo saturado sem underflow/overflow, sinalização única de `DefeatedNow` e `Restore` validado. Recursos e `EntityState` não foram acoplados a este tipo.
- **`CombatBox` e `CombatGeometry`:** AABB em coordenadas de mundo com preservação de precisão `float` e interseção estrita (`Intersects`: tangência não acerta). `FrontalBox` gera a hitbox cardinal à frente do footprint com `reach` e `lateralExtension`.
- **`AttackTimeline` e `HitQuery`:** linha de tempo `Idle → Preparation → Active → Recovery → Idle` em janelas semiabertas movida somente pelo `elapsed` do `Update` de gameplay, à prova de catch-up e sem fila automática; `HitQuery` deduplica alvos por ID dentro de cada golpe.

### Integração jogável no Game (`CCChaos.Game.Combat`)

- `ItemCatalog` aceita `ItemCategory.Weapon` com `WeaponDefinition` (`starterSword`: dano 3, alcance 24 px, extensão lateral 8 px, 80/100/220 ms) no frame 28 de `Farming.png` (frames 0–27 intactos) e no slot 6 do kit inicial. `ResourceValidator` e `FarmingSession` continuam rejeitando armas como ferramentas agrícolas/de recursos.
- `CombatActionExecutor` despacha a arma em `UseTool` (LMB/`C`) antes do caminho agrícola, trava a direção no início (ponteiro em mundo com desempate determinístico ou `facing`), imobiliza o movimento do jogador durante o golpe, consulta `ICollisionSource` contra paredes sólidas e cancela em troca de item ou `Exit()`. Pausa modal congela o `Update` da cena; foco perdido bloqueia novas entradas até soltura.
- `TrainingDummy` (`training.room` em `Room.tmj` `(320, 272)`, 12 HP) é transitório (sem estado de combate no save v1) e renderizado via `Textures/Combat.png` (`CombatAtlas`, 128×64) com flash de impacto, barra compacta de HP em mundo e sprite derrotado distinto.

### Ownership

| Responsabilidade | Dono | Classificação | Justificativa |
|---|---|---|---|
| Vida, dano, geometria frontal, timeline e deduplicação | Engine (`CCChaos.Engine.Combat`) | NEW | Mecanismos genéricos 2D reutilizáveis por armas e futuros monstros (19B) |
| Catálogo/validação de arma, executor, alvo, atlas e HUD de treino | Game (`CCChaos.Game.Combat`, `Farming`, `ContentValidation`) | NEW/EXTEND | Regras concretas da espada, entrada `UseTool`, mapa `Room.tmj` e feedback visual |
| Colisão, targeting, renderização, depth sort e save v1 | Engine / Game existentes | KEEP | `DynamicObstacleGrid`, `TargetResolver`, `SpriteRenderer`, `DepthSort` e `JsonSaveStore` já atendiam |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **1040/1040 testes** em Debug e Release; `--validate-content` nas três formas com 0 erros/0 avisos; smoke 180 frames na Fazenda (`241 updates/180 frames`, `0/0/0`, 0 bytes no draw estável); perfil Release 1800 frames no Pátio (`1817 updates/1800 frames`, 0 bytes estáveis em update/draw nos 4 cenários, pico isolado `frameMaxMs=67,71` em `walking`); 1000 ciclos (`1088 updates/383 frames`, `1/1/2`, `0/0/0`). Inspeção manual da Sala/combate e aceites das Fases 18/19A continuam pendentes; não há inimigos ativos, dano ao jogador, RNG, energia, knockback ou defesa RMB/`X` neste lote.

## Fase 19B — Encontro Ativo, Impacto e Guarda

O 19B reutiliza os contratos 19A e acrescenta duas capacidades genéricas na Engine, além da integração concreta no Game. A decisão está em D080. Não há ECS, behavior tree, física concorrente, segundo relógio, RNG ou schema novo de save.

### Engine (`CCChaos.Engine.Combat`)

- **`ImpactReceiver`:** recebe dano em um `HealthState` e mantém uma janela temporária de invulnerabilidade por alvo. A janela só começa depois de um dano aceito; tentativas durante a janela ou contra alvo já derrotado retornam estado explícito e não reiniciam o tempo. `Advance` consome apenas tempo de simulação e satura em zero; `Reset`/`Cancel` são explícitos. Defesa, direção de bloqueio e valores continuam no Game. A semântica é de invulnerabilidade pós-acerto, não de imunidade a debuff.
- **`RecoilMotion`:** impulso físico curto com distância e duração limitadas, substituído em caso de novo impulso (sem acúmulo de velocidade). A distância é subdividida em passos de no máximo metade do tile e cada passo chama `TileCollision.Move`, mantendo a varredura e a colisão existentes. Um passo bloqueado é revertido por inteiro e encerra o impulso com `Blocked=true`; vetor zero usa fallback determinístico. Um passo grande não atravessa parede nem teleporta.
- **KEEP:** `CombatBox`, `CombatGeometry`, `AttackTimeline` e `HitQuery` foram reutilizados sem alteração de contrato. A deduplicação por ID continua sendo a fonte única de “um dano por alvo por golpe”.

### Game (`CCChaos.Game.Combat` e dados)

- **Catálogo:** `Data/enemies.json` v1 contém a espécie original `green_gel` e o spawn `arena.green_gel.01`. `EnemyCatalog` lê JSON estrito (camelCase, sem membros desconhecidos), valida IDs, faixas finitas, referências de tipo/área e parâmetros; `EnemyValidator` valida contra os mapas reais: limites, terreno transitável, props, transições, NPCs, boneco, sono, sobreposição de spawns e entrada do jogador fora da detecção inicial.
- **`GreenGel`:** estados explícitos `Idle/Chase/Windup/Lunge/Recovery/HitReaction/Defeated`; detecção Chebyshev, perseguição lenta com colisão, BFS sob bloqueio com repath limitado e invalidação por obstáculo, preparação com direção travada, sprite comprimido, investida com colisão e recuperação após parede/término. Dano de contato só em Chase/Lunge, com interseção real e LOS, no máximo um contato por lunge; acerto cancela ação, inicia reação/recuo e concede invulnerabilidade curta. Morto não anda, não ataca, não recebe dano e não gera contato.
- **Jogador:** `PlayerCombatState` é da sessão lógica (`DemoGame`), não da cena; `HealthState(100)` é a única vida. Oferece defesa 0, invulnerabilidade pós-dano de 900 ms, recuo de 12 px/150 ms, guarda frontal de 250 ms com cooldown de 1,5 s a partir do início e proteção de 250 ms após bloqueio. A guarda reutiliza `CheckAction`; a prioridade é sempre a resolução contextual existente. Troca de item/saída/modal/foco/UI cancelam ou impedem a guarda. HP e transientes são separados: HP atravessa cenas, timers/recuo/guarda são limpos no `Exit`.
- **Execução do golpe:** `CombatActionExecutor` recebe alvos com ID estável, hurtbox atual, defesa e HP; itera em ordem determinística, testa hitbox/LOS e deduplica por ID. Aplica `max(1, dano - defesa)`; soma apenas alvos distintos; ignora mortos/atrás/fora de alcance/interceptados. O boneco e os recursos mantêm seus caminhos.
- **Arena e fluxo de derrota:** `Arena.tmj` é registrada em `settings.json` e no validador de conteúdo; Pátio possui portal sul e spawn `arenaReturn`. O encontro é transitório por ativação de cena. Zero HP publica um pedido de retorno seguro via `SceneManager`/release barrier; a vida só volta a 100 depois da ativação válida do Pátio. Falha mantém estado bloqueado e tentativa controlada; não avança relógio/dia, não salva e não processa noite. O colapso de 26:00 tem prioridade. HP/derrota não entram no save v1.
- **Apresentação:** `Combat.png` 160×96 preserva os recortes 19A e adiciona seis quadros 24×24 do gel; o script de arte é determinístico. HP do jogador é desenhado no passe de UI com geometria compartilhada e não depende de diagnósticos/dicas; hotbar/menu/tooltip/diálogo não são sobrepostos. O gel usa quadros distintos por estado, flash de impacto, barra compacta e culling existente.

### Ownership

| Responsabilidade | Dono | Classificação | Justificativa |
|---|---|---|---|
| Invulnerabilidade pós-impacto e recuo varrido | Engine (`CCChaos.Engine.Combat`) | NEW | Mecanismos reutilizáveis por jogador, inimigos e futuros atores; compostos sobre `TileCollision` |
| Catálogo/validação de espécie, IA concreta, arena, guarda, HP de sessão e retorno | Game | NEW | Política e conteúdo específicos do CCChaos |
| Múltiplos alvos e defesa | Game executor sobre `HitQuery`/`HealthState` | EXTEND | Mantém a API genérica e aplica defesa/valores do Game |
| Colisão, depth sort, save v1 e HUD base | Engine/Game existentes | KEEP | Nenhuma duplicação de infraestrutura; nenhum campo novo de save |

### Verificação e limites

Builds Debug/Release com 0 warnings/erros; **1057/1057 testes** em Debug e Release; `--validate-content` nas três formas com 0 erros/0 avisos; smoke 180 frames na Fazenda Debug/Release; perfil Release 1800 no Pátio (`1824 updates/1800 frames`, 0 bytes estáveis, `frameMaxMs=32,2499` em `camera`); 1000 ciclos de cena incluindo a Arena (`1065 updates/1041 frames`, recursos finais `0/0/0`, heap `4.239.784`–`8.433.040` bytes). A interação física do gel não foi exercitada por input real; os fluxos foram provados por testes headless com executores de produção. Inspeção manual, áudio, F5/F9 interativo, Windows e Android permanecem não verificados; 19C (persistência de combate/respawn/migração da espada) não foi iniciado.

## Fase 19C — Ciclo de combate e save

`DemoGame` detém `PlayerCombatState` e a visita ativa `ArenaVisit`. Cada `ArenaEnemyLife` guarda HP via `HealthState`, posição de mundo e a recompensa vinculada à identidade autorada. `DemoScene` cria as projeções do gel com colisão, navegação, timers e animação próprios. Uma reconstrução na mesma área pode reaproveitar a visita. Portais e F3 para outra área trocam a visita no momento da publicação. O boneco da Sala usa o executor de espada e continua fora da visita.

`CombatSaveData` v1 é opcional no envelope v1 com CalendarVersion 1 e 1 MiB. O snapshot estável leva HP entre 1 e 100, e a Arena ativa inclui uma lista completa de IDs autorados com posição, HP e derrota mais a lista de recompensas pendentes. A ausência de recompensa para um morto indica que ela já foi coletada. A ausência de `Combat` restaura HP 100 e estado inicial da Arena. Um bloco presente e nulo, HP zero ou fora da faixa e uma visita incoerente são rejeitados. A validação de posição usa o footprint na grade reidratada com objetos e recursos, mantendo os spawns seguros reservados aos jogadores. A sobreposição temporária com jogador é permitida. A Arena aplica proteção de entrada ou load de 500 ms e reidrata a IA e os golpes em estado neutro.

O golpe fatal de `CombatActionExecutor` registra uma recompensa por identidade/visita. A coleta em até 12 px usa a mesma consulta de linha de visão por grade, valida capacidade e consome o pickup junto à inserção. O Draw usa o frame 29 de `Farming.png`, culling, ordenação por profundidade e buffers das cenas. O estado de sessão permanece independente do atlas.

`DayTransitionRunner` prepara HP, relógio, NPCs, farming, inventário, recursos e cena candidata, grava e publica conforme D078. A derrota usa preparação e ativação no `SceneManager` antes de restaurar 10 HP. Após uma falha há uma mensagem de resgate e um novo pedido por `CheckAction`. O update de resgate, um pedido de F9, uma transição de dia e uma mudança de área são caminhos exclusivos de publicação. O gameplay verifica o horário antes dos contatos da cena.

**Engine KEEP** para `HealthState`, `AttackTimeline`, `HitQuery`, `RecoilMotion`, colisão, navegação, cenas, renderer e store. **Engine EXTEND** para proteção explícita limitada em `ImpactReceiver`. **Game NEW** para visita lógica e DTOs. **Game EXTEND** para execução de combate, coleta, autoria, inventário, save, transições e perfil da Arena. Consulte [D081](DECISIONS.md#d081--visita-à-arena-e-snapshot-de-combate).

## Fase 28 — Agricultura avançada

A Fase 28 é Game-owned. Nenhum tipo agrícola entrou na Engine; a infraestrutura
reutilizada continua sendo `FarmingSession`, `FarmingState`, `WorldState`,
`DayTransitionRunner`, `SimulationClock` e `JsonSaveStore`.

### Qualidade e inventário

`CropQualityPolicy` é a única autoridade da qualidade: recebe nível efetivo 0–14,
qualidade do fertilizante 0–3 e um roll sequencial; calcula `pGold` bruto, deriva
Prata condicional e Irídio, e nunca arredonda probabilidades intermediárias. O roll é
determinístico por área/tile/dia/fase, não é persistido e só é consumido na colheita.
`InventorySlot.Quality` faz parte da identidade do stack; `Inventory.Add/CanAdd`,
`InventoryEdit` e os baús só fundem item + qualidade iguais. `InventorySlotSaveData`
grava a qualidade e slots legados restauram `Normal`. A hotbar e o menu do jogador
usam `FarmingIconAtlas` (32 células 16×16) para itens com `iconFrame` e
`iconTextureAsset`; o tooltip mantém o rótulo textual de qualidade.

### Fertilizante, crescimento e retenção

`FertilizerCatalog` define as famílias Quality, Speed e Retaining nos níveis
Basic/Quality/Deluxe, com IDs estáveis sem ponto. `FarmTileState.FertilizerId` é o
único fertilizante ativo do tile; a aplicação valida solo, janela de emergência,
duplicidade e inventário antes de consumir. `FarmingGrowth.EffectivePhaseDays` deriva
dias efetivos por fase a partir do total base e do modificador aditivo, distribuindo a
redução em ordem e sem descer de um dia por fase; `CropState` usa essa sequência para
maturidade, avanço e regrowth. `FarmingGrowth.RetainsWater` é determinística por
área/tile/dia e só considera água já presente. O fertilizante é persistido no tile e
sobrevive à colheita; na virada sazonal externa ele é removido do tile que morre ou
que fica vazio, enquanto a estufa protegida o preserva.

### Aspersores e transição diária

`SprinklerCatalog` é a autoridade geométrica (4, 8 e 24 tiles, sem o centro).
`SprinklerIrrigation.Apply` lê os `PlacedObjectState` de todas as `AreaWorldState`,
calcula a cobertura, ignora o tile do aspersor e irriga apenas solo arado e seco.
`DayTransitionRunner` chama a irrigação depois de `DayTransitionPlan.PrepareFarming` e
antes da chuva, portanto a água da manhã D+1 é aplicada uma vez, sem depender da cena
ativa. A remoção do objeto interrompe a cobertura futura; a água já existente não é
apagada. `PlaceableCatalog` mapeia os três itens para IDs `sprinkler.*`, e `DemoScene`
coloca/retira pelo fluxo contextual (item de aspersor e picareta/machado), consumindo
ou devolvendo o item e persistindo em `AreaWorldState`. O desenho no mundo usa os
quadros 28–30 do `FarmingIconAtlas` provisório; a aquisição normal desses itens passou a
ser coberta pelo Armazém/Comerciante Itinerante na Fase 29; anteriormente existia apenas como
grant de sandbox.

### Árvores frutíferas e estufa

`FruitTrees` e `Greenhouse` são domínios Game-owned com catálogo, estado, regras e DTOs
de save próprios. As árvores frutíferas não reutilizam `ResourceNode`; a coleta, o
avanço diário, a qualidade por idade, a produção acumulada e a remoção por machado ou
enxada são transacionais. A estufa define 120 tiles internos, moldura, faixa externa,
18 posições periféricas e o estado explícito Unrestored/Restored. A divergência de
plantio no centro permanece `NOT VERIFIED`. As árvores têm 16 itens (8 frutas e 8
mudas), plantio/coleta/remoção em `DemoScene`, desenho pelo `FruitTreeAtlas` provisório
(8 espécies × 4 estágios, 32×48), persistência global em `DemoGame` e avanço no runner
com `LastAdvancedDay` idempotente. Na estufa, `DemoScene.TryPlantFruitTree` aplica
`GreenhouseRules.CanPlantFruitTree` (18 slots periféricos) e usa `allowEdgeOverhang`
opcional para o plantio na borda sem relaxar a regra externa padrão. A estufa exterior
ocupa 7×6 tiles (112×96 px) em `Farm.tmj` nas colunas `x36..42`, linhas `y6..11`,
a oeste da casa (`x80..85,y6..11`) com um campo aberto entre ambos (separação central
de 43,5 tiles, próxima do mapa padrão de Stardew Valley), com 42 tiles na camada/depth
`FarmGreenhouse` (`FeetY=192`) e obstáculos correspondentes; o mapa interno real é
`Content/Maps/Greenhouse.tmj` (20×16, clima `protected`, interior farmable 12×10 em
(4,3), interior de grama e moldura de piso/parede de madeira; as bordas externas ficaram
vazias em 29/12/2026, sem tiles de pedra no `Ground` ou nos `Obstacles`). O pacote de assets inclui
`FarmGreenhouse.png` provisório (112×96) e `map.greenhouse` como `provisional` no
manifesto. A entrada externa exige `CheckAction`: `Farm.tmj → greenhouse/start` em `(39,11)` 16×16
(`requiresInteraction: true`). A saída interna `Greenhouse.tmj → farm/greenhouseDoor` em
`(9..10,14)` 32×16 (`requiresInteraction: false`) dispara automaticamente ao pisar na
região, com o mesmo fade out/fade in, e o spawn `greenhouseDoor` em `(39,14)`
(px `624,224`). `farm.tree.37` foi deslocada para `x57..59,y7..10` (bloqueio `(58,10)`)
para liberar o local da estufa; o antigo `x73..79,y6..11` ficou livre.
`GreenhouseState.Default` nasce `Restored`, `FromLegacySave()` retorna restaurado e
`FromNormalPlaySave()` promove qualquer save normal, inclusive um `Unrestored`
persistido, a `Restored`; `CreateUnrestored()`/`FromSaveData()` permanecem fixtures
técnicas explícitas do gate `GreenhouseRules.CanEnterInterior`, aplicado ao portal, à
troca por F3 e a `DemoScene.PlantSeed`. O sandbox `--dev-tools` mantém o botão
`Desbloquear estufa (sandbox)` de forma idempotente. A recarga de água pelo ponto da estufa e a arte
autoral final dos novos objetos (`BLOCKED_OWNER_ASSET`) permanecem pendentes; as
capturas atuais `07-greenhouse-accessible-farm.png` e `08-greenhouse-restored-interior.png`
fazem parte do pacote de 15 PNGs em `artifacts/phase28-owner-review/`.

### Baú de teste, entradas interativas e saídas por contato

`Phase28TestChest` (Game) define a lista determinística das 28 pilhas de teste da Fase
28 no container `farmhouse.chest`: 9 fertilizantes ×15, 3 aspersores ×3, 8 mudas ×5 e
8 frutas ×5, ocupando 28 dos 36 slots. O prop `chest.farmhouse` está em `Farm.tmj` no
tile `(84,12)` (px `1344,192`), imediatamente à frente da casa, com a célula sólida em
`Obstacles`; `Farmhouse.tmj` ficou sem baú e com a célula `(22,4)` livre. Nota de
28/12/2026: a casa foi depois compactada para 12×11 (revisão `phase32-1`), onde não
existem mais as coordenadas antigas; a cama vertical fica em `(10,7)` (16×32), a
televisão em `(2,3)`, a mesa em `(5,4)`, a cadeira em `(4,4)`, a planta em `(1,7)` e a
saída `toFarm` em `(3..4,9)`.
`DemoGame.InitializeChests` chama `Phase28TestChest.Populate` em todo prop declarado com
container — na prática, apenas `farmhouse.chest` — somente no caminho de mundo novo;
`RestoreLoadedData` substitui o `ChestStore` pelo conteúdo salvo, sem reaplicar a
semente em saves restaurados ou legados.

`MapAssets.Definition.Read` interpreta `requiresInteraction` com `OptionalBool`
(aceita apenas `true`/`false`, ausência = `false`) e `MapAssets.Transition` carrega o
booleano. As entradas externas declaram `true`: `toFarmhouse` (linha 12, colunas 82–83,
32×16, reduzida de 32×32 para cobrir só o vão visual), `toGreenhouse` da Fazenda em
`(39,11)` 16×16 (alvo `greenhouse/start`) e o retorno `toFarm` do Bosque Ecológico em
`(3,36)`. As saídas internas `toFarm` da casa (linha 20, colunas 15–16, 32×16, alvo
`farm/houseDoor`; nota de 28/12/2026: após a compactação para 12×11, a saída está em
`(3..4,9)`, 32×16, mesmo alvo) e da Estufa em `(9..10,14)` 32×16 (alvo
`farm/greenhouseDoor`) declaram
`false`, assim como `toEcologyGrove` em `(60,74)`. `DemoScene.Update` testa contato via
`TransitionInteraction.TriggersOnContact` (retorna verdadeiro apenas para transição sem
`RequiresInteraction` cuja região intersecta o jogador) e pede a troca pelo host, que
aplica o fade out/fade in existente; o `CheckAction` consulta `TransitionInteraction.Find`
depois de NPC/coleta/colheita/baú/diálogo e antes de previsão/cama/NPC mais próximo,
quando `!FreeCamera && !_toolAction.IsActive`, aceitando o jogador intersectando a região
ou o tile alvo intersectando-a. `Find` só considera transições `RequiresInteraction`;
`TransitionInteractionTests` cobre as entradas interativas, as saídas internas por
contato, a rejeição de `CheckAction` nas saídas e rejeita as linhas vizinhas `(76,12)` e
`(9,13)`. Neste ajuste a Engine não foi alterada; o parser de mapa e a interação
continuam no Game.

### Persistência e ownership

`DemoSaveData` aceita `Greenhouse` e `FruitTrees` opcionais, valida os blocos quando
presentes e os grava em `Capture` quando fornecidos; saves antigos continuam válidos.
`DemoGame.CaptureGameState`/`RestoreLoadedData` capturam e restauram `_greenhouse` e
`_fruitTrees`; `RestoreLoadedData` usa `GreenhouseState.FromNormalPlaySave(data.Greenhouse)`
para promover qualquer save normal (inclusive um `Unrestored` persistido) a `Restored`,
enquanto `GreenhouseState.Default`/`StartWorld` também iniciam restaurados. O
`DayTransitionRunner` publica a coleção avançada e entrega a coleção
candidata/restaurada como quinto argumento para `CreateScene` criar a cena de
despertar. `CreateScene` aceita `FruitTreeCollection? fruitTrees = null` para evitar
que a cena de despertar use uma coleção antiga do `DemoGame`. A qualidade e o
fertilizante já percorrem o save de farming existente.

O override de data da devtools é candidato transitório no Game: `TryCreateDateOverrideCandidate`
sincroniza o relógio, o dia processado de farming e o último dia avançado das árvores
frutíferas, escolhe clima determinístico para o alvo (incluindo datas fixas de
chuva/tempestade) e rejeita alvo atrás do progresso já processado ou chuva com solo
arado seco. `ApplyDomainOverride` encapsula validação/restauração e, em falha,
preserva o estado atual em vez de propagar exceção até o loop do jogo. O snapshot
anterior à transição é validado e a falha ao adicionar o snapshot pós-transição não
impede a transição canônica concluída.

`DemoSaveData.Wallet` (Lote C) é opcional e aditivo no envelope v1: save sem o campo é
legado e restaura 500 de ouro/revisão 0 via `Wallet.Restore(null, pricing)`; um `"wallet"` presente mas `null` é inválido, e o DTO valida a estrutura da cadeia antes de
`Wallet.Restore` conferir limites, âncora inicial e preços. `CaptureGameState` inclui a
carteira; `RestoreLoadedData` a restaura após validação; `DayTransitionContext.Wallet`
opcional propaga a carteira capturada ao candidato e `DemoGame` restaura a nova instância
após publicar. `ContentValidator` lê `economy.json` com schema estrito e cruza todos os
itens com o catálogo via `EconomyContentValidator`.

`DemoSaveData.ShippingBin` e `DemoSaveData.ShippingSummary` (Lote D) também são opcionais
e aditivos no envelope v1: ausência é save legado (caixa vazia e resumo nulo), enquanto
`"shippingBin": null` ou `"shippingSummary": null` explícito é rejeitado. `ShippingBin`
guarda `Items` em ordem de envio sem grade fixa e `RetrievableCount` (tamanho do sufixo
final recuperável de mesmo item/qualidade; sempre gravado, inclusive 0; `null` explícito
rejeitado). Saves D095 sem o campo inferem o sufixo final homogêneo como recuperável (ou 0
se vazios); saves do Lote D inicial com `Slots` de 36 posições são migrados para `Items` em
ordem de índice e rejeitam contador explícito. `ShippingBin.Restore` valida catálogo, preço
`Sellable`, quantidade, regra de qualidade (não Normal somente em `ItemCategory.Produce`),
limites e homogeneidade do sufixo. `LastItem` agrega as quantidades do sufixo ou é nulo
quando `RetrievableCount=0`, mesmo com pendentes antigos bloqueados;
`PrepareAppend`/`PrepareRemoveLast`/`Publish(ShippingBinState)` mantêm a atomicidade e
estendem o grupo atual somente quando a chave coincide. O resumo valida linhas
agregadas por item/qualidade, preços, totais e dia em `ShippingSummarySaveData.Validate`.
`DemoGame.CaptureGameState` inclui caixa e resumo; `RestoreLoadedData` valida ambos antes
de publicar. Em `DayTransitionRunner`, a venda integral da remessa — inclusive envios
bloqueados para retirada — ocorre sobre o candidato
antes de `Validate`/`write`, usa `Wallet.TryApply(..., "shipping")`, preenche
`ShippingSummary.Day = plan.FarmingDay` e atribui a caixa limpa/resumo ao candidato somente
quando há linhas; falha de validação ou de save não altera estado vivo, save anterior nem
duplica pagamento. `DemoGame.TryStartDayTransition` envia `ShippingBin`/`Pricing` no
contexto e, após publicar, restaura caixa e resumo do candidato. O resumo é exibido no modal
`DemoGame.Shipping`/`ShippingSummaryLayout` (9 linhas por página, sem teto de 36 linhas); dispensar
limpa apenas o estado em memória (não há acknowledgment persistido, então recarregar antes
de um novo save reexibe o resumo sem pagar de novo). A UI de remessa mostra o `LastItem`
agregado no slot/tooltip, avisa quando há envios antigos irrecuperáveis e `DrawMenuItem`
formata quantidades acima de 999 sem acessar fora de `MenuNumbers`.

| Responsabilidade | Dono | Classificação |
|---|---|---|
| Qualidade, fertilizante, aspersores, árvores e estufa | Game (`Farming/`) | NEW |
| Inventário com qualidade, hotbar e mensagens | Game existente | EXTEND |
| Irrigação diária no runner | Game (`DayTransitionRunner`) | EXTEND |
| `FarmingState`, `WorldState`, save e relógio | Game/Engine existentes | KEEP |
| Interação de porta e semente do baú | Game (`TransitionInteraction`, `Phase28TestChest`, mapas) | NEW |
| Posição/acesso da estufa (`x36..42,y6..11`, separada da casa), portas interativas, estado normal `Restored` e realocação de árvores | Game (`Farm.tmj`, `Greenhouse.tmj`, `resources.json`, `GreenhouseState`) | EXTEND |
| `ContainerCursor` com política (acúmulo e colocação atômica) | Engine (`Containers/ContainerTransfer.cs`) | EXTEND |
| `ContainerTransaction` (plano, revisões esperadas, validação e commit atômico único) | Engine (`Containers/ContainerTransfer.cs`, `ItemContainer.cs`) | EXTEND |
| `ChestSession` sobre transação, revisão de inventário e compensação de publicação | Game (`Gameplay/Containers/ChestSession.cs`) | EXTEND |
| Plantio de árvores e gate de `UseTool` | Game (`FruitTreePlanting`, `FarmingActions`) | NEW / EXTEND |
| Override de data, validação de restore e vínculo de snapshot/transição | Game (`DemoGame.DeveloperTools`, `DemoGame`, `DayTransitionRunner`) | EXTEND |
| Preços estritos, compra/venda com piso por etapa e conteúdo `economy.json` (40 itens) | Game (`Gameplay/Economy/EconomyPricing.cs`, `Content/Data/economy.json`, `ContentValidator`) | NEW / EXTEND |
| Carteira imutável, histórico limitado a 64 lançamentos, save opcional e restauração legada | Game (`Gameplay/Economy/Wallet.cs`, `DemoSaveData`, `DemoGame`, `DayTransitionRunner`) | NEW / EXTEND |
| Trocas atômicas de compra/venda e plano de uso único sobre inventário/carteira | Game (`Gameplay/Economy/EconomyTrading.cs`) usando `ContainerTransaction`/`Inventory` | NEW |
| Transação, contêiner, save versionado e relógio usados pela economia | Engine (`ContainerTransaction`, `ItemContainer`, `JsonSaveStore`, `SimulationClock`) | KEEP |
| Lista ordenada de envios sem limite fixo, grupo recuperável atual, contagem agregada e venda diária | Game (`ShippingBin`, `ShippingSession`, `DemoSaveData`, `DayTransitionRunner`) | NEW / EXTEND |
| Modais de remessa e resumo paginado | Game (`Presentation/UI/DemoGame.Shipping.cs`, `ShippingSummaryLayout.cs`) | NEW |
| Declaração/leitura do prop de remessa no mapa e catálogo de props | Game (`MapAssets.cs`, `Content/Maps/Farm.tmj`, `Content/Data/props.json`) | EXTEND |
| Execução transacional, save, relógio e carteira reutilizados na remessa | Engine (`ContainerTransaction`, `ItemContainer`, `JsonSaveStore`, `SimulationClock`) e Game (`Wallet`, `EconomyPricing`) | KEEP |

### Fase 29 completa — economia, comércio e UI do dinheiro

`EconomyPricing` (`Gameplay/Economy/EconomyPricing.cs`) lê estritamente
`Content/Data/economy.json` (40 itens, `startingGold=500`, `buyPricePercent=200`,
`sellPricePercent=100`, qualidades Normal/Prata/Ouro/Irídio 100/125/150/200, categorias
100, `maxGold=int.MaxValue`) e centraliza `GetBuyPrice`/`GetSellPrice` com piso 1 por
etapa. `Wallet` é imutável e transacional: `TryApply`/`TryRecord` validam delta, motivo,
limite de ouro, revisão e idempotência; o ledger retém 64 lançamentos e 256 chaves;
`LifetimeEarnings` soma apenas `DirectSale` e `ShippingPayment`; `ReversalRecovery` tem
delta zero. `EconomyTrading` e `CommerceService` usam `ContainerTransaction` para o
inventário e `Wallet.TryRecord`/`TryApply` para a carteira; `CommercePlan.Commit`
revalida identidades e revisões e devolve `StaleState` sem mutação parcial.

`CommerceCatalog` lê `Content/Data/commerce.json` (tipos `building`, `npc`, `service`,
`itinerant`; agenda `[start,end)` com virada de meia-noite; dias/estações/anos/flag;
ofertas com estoque diário/infinito e limite; aceitação por categoria/itens) e
`EvaluateAvailability` cruza `worldTicks`/dia atual com as regras. `CommerceState` persiste
estoques, flags, oferta itinerante e `LastRestockDay`; `Restock` é idempotente por dia;
`EnsureItinerantOffer` usa `DeterministicRandom` (seed do clima/dia/hash estável do
comércio), pool autoral, embaralhamento e percentuais 120–300, fixando preço, estoque 2 e
máximo 1 por transação, e persiste a oferta/consumo. `CommerceService.TryBuy`/`TrySell`
validam comércio, disponibilidade, oferta/aceitação, qualidade, quantidade, estoque,
saldo, espaço e overflow antes de preparar o plano; chaves padrão de idempotência incluem
comércio/item/qualidade/ticks/revisões e ficam no ledger. `DayTransitionRunner` integra
`Wallet`, `ShippingBin.SellAll`, `Commerce.Restock` e `EnsureItinerantOffer` no candidato
antes de validar/gravar/publicar.

`DemoSaveData` permanece v1 com campos opcionais/aditivos `Wallet`, `ShippingBin`,
`ShippingSummary` e `Commerce`; ausência restaura padrões e `null` explícito é inválido.
`ContentValidator` valida `economy.json`, `commerce.json`, referências de itens e preços,
`ValidateDocument` e `ValidateBindings` contra props/NPCs de `Farm.tmj`/`Farmhouse.tmj`;
`MapAssets` lê `commerceId` e rejeita conflito com `containerId`/`shippingBinId` ou IDs
duplicados. Os bindings reais: `rack.farm`→`farm.store`, `farm.neighbor`→`farm.buyer`,
`table.farmhouse`→`farm.itinerant` foi substituído em 22/12/2026 por
`farm.itinerant` (NPC na Fazenda)→`farm.itinerant`; a mesa `table.farmhouse` ficou
decorativa, sem comércio.

Na apresentação, desde o redesenho de 28/12/2026 o HUD superior usa
`DemoHudLayout.GetHudCardBounds` com o cartão `148×48` (mínimo; largura dinâmica por data
e ouro) em `DemoHudCardView`, exibindo data/estação/ano, clima, horário e o ouro
(`_wallet.Gold` via `RefreshEconomyHud`) fora de hotbar/saúde/energia e de modais;
`PlayerMenu` mostra fazenda,
saldo e data no canto inferior direito (sem Pendente/Ganhos). Desde 29/12/2026
`CommerceMenuLayout` segue o layout do Stardew Valley com painel compacto e **sem abas**:
o painel de ofertas fica logo acima do **inventário sempre visível no rodapé central**
(1–3 linhas de 12 slots, 12/24/36 conforme as expansões de mochila), com até 4 linhas
visíveis (2–4 conforme a altura e as linhas do inventário; sprite à esquerda, nome e
preço unitário, barra de rolagem lateral apenas com overflow), caixa de ouro `58×18` à
esquerda alinhada ao topo do grid e fechamento pelo X superior (`Close`); não há aba nem
botão `FooterClose`. A janela não exibe estoque/limite dos itens nem detalhe/legenda
inferior (nome/estoque/limite/preço/instruções); ofertas com estoque zerado são omitidas
da lista, o tooltip de oferta mostra só nome/categoria e o feedback transitório aparece
no cabeçalho à direita substituindo o status. O estoque/limites continuam no domínio
(`commerce.json`/`CommerceService`), sem mudança de dados ou save; chaves antigas de
ajuda (`CommerceHelp`/`CommerceSellHelp`) permanecem em `title-text.json`/`TitleKey`
sem uso na UI. `ShippingMenuLayout` e `ShippingSummaryLayout` são geometria pura
compartilhada por desenho e hit testing; `DemoScene` despacha `CheckAction` em
NPC/prop com `commerceId` para `DemoGame` abrir o modal correspondente.
`DemoGame.Commerce.cs` mapeia falhas para chaves de `TitleKey` (pt-BR/en) e preserva as
chaves de `title-text.json`; os formatos de HUD/menu/último envio são
`{0}g`/`Último envio: {0} ouro` (en: `Last shipment: {0} gold`). Na oferta, clique
esquerdo compra 1 unidade e seleciona; `CheckAction` (`X`) compra 1 unidade da oferta
selecionada; pressionar o botão direito sobre uma oferta compra 1 na hora e segurá-lo
repete a compra via `CommerceBuyRepeat` após >650 ms, reiniciando 600 ms a cada
repetição (sondagem do `Game1` 1.6); no inventário do rodapé, cursor vazio + clique
esquerdo vende a pilha, clique direito vende 1, Shift+clique direito vende a metade
arredondada para cima e `CheckAction` sobre slot vende 1 (ou metade com Shift); cursor
carregado só move/empilha e fechar devolve a pilha ou bloqueia sem perda. Não há
controles de quantidade nem botão `Comprar`. As mesmas regras estão detalhadas nas
seções de comércio de 29/12/2026, especialmente no refino do modal de compra.

| Responsabilidade | Dono | Classificação |
|---|---|---|
| `ContainerTransaction` estendido para plano/revisão/commit único | Engine (`Containers/ContainerTransfer.cs`, `ItemContainer.cs`) | EXTEND |
| `DeterministicRandom` SplitMix64 | Engine (`Randomness/DeterministicRandom.cs`) | NEW |
| Preços, carteira/ledger, trocas atômicas e idempotência | Game (`Gameplay/Economy/EconomyPricing.cs`, `Wallet.cs`, `EconomyTrading.cs`) | NEW |
| Catálogo comercial, disponibilidade, estoque, restock e itinerante | Game (`CommerceCatalog.cs`, `CommerceState.cs`, `CommerceService.cs`, `Content/Data/commerce.json`) | NEW |
| UI de comércio, HUD de ouro e saldo no inventário | Game (`DemoGame.Commerce.cs`, `CommerceMenuLayout.cs`, `DemoHudLayout.cs`, `PlayerMenu.View.cs`) | NEW / EXTEND |
| Save/migração, validação de conteúdo e bindings de mapa | Game (`DemoSaveData.cs`, `ContentValidator.cs`, `MapAssets.cs`, `Farm.tmj`, `Farmhouse.tmj`) | EXTEND |
| Transição diária com pagamento, restock e oferta | Game (`DayTransitionRunner.cs`) | EXTEND |
| Relógio, save JSON, contêiner/inventário e MonoGame | Engine / MonoGame | KEEP |

Ciclos reais de 28 e 112 dias (`EconomyCycleSimulationTests`, saves temporários apagados
no `Dispose`) cobrem compras, vendas diretas, remessas/pagamento D+1, restock, ofertas
itinerantes persistidas, save/load, morte sazonal externa, sobrevivência/produção da
estufa e auditoria contábil: em 28 dias saldo 3774/ganhos 3938 (`500-664+288+3650`); em
112 dias saldo 19591/ganhos 20139 (`500-1048+2305+17834`). Evidências completas em
`docs/phases/29/PHASE29_REPORT.md`; o aceite visual/manual do proprietário permanece
registrado como pendente neste corte histórico; a Fase 30 foi autorizada e
implementada depois, em 25/12/2026, e aceita em 26/12/2026.

### NPC viajante — Fase 29 (22/12/2026)

A Fazenda ganhou `farm.traveler` como segundo NPC autorado (objeto Tiled `npc` id 19 em
`(88,18)`, `patrolDistance=32`, `patrolSpeed=12`, `dialogueId=farm.traveler`, sem
`commerceId`); `farm.neighbor` continua sendo o comprador (`farm.buyer`). Agendas em
`Content/Data/schedules.json`, falas em `Content/Localization/dialogue.json` ("Viajante
da estrada", 4 linhas) e nome no Social via `TitleKey.MenuNpcTraveler` ("Viajante da
Estrada"/"Road traveler"). `CheckAction` sem `CommerceId` abre o diálogo pelo caminho
existente de `DemoScene`; patrulha, roster, BFS, proteção de corredor e diálogo foram
reutilizados sem mudança da Engine (**KEEP**). `Farm.tmj` passou a
`contentRevision=phase29-1`; `SaveMigrationGuard` aceita a revisão anterior `phase25-1`
(com baús) e `DemoSaveData.MigrateContentRevision` reconcilia apenas `farm.traveler`
ausente antes de `Validate`, preservando estados existentes. Arte nova não foi criada:
o NPC reutiliza o sprite/tint atual de `PlayerAssets`.

**Verificação:** 1.721/1.721 testes em Debug e Release, builds 0/0, validação de conteúdo
0/0, smoke Release isolado com 180 frames exit 0 (`203 updates, 180 frames`); aceite
visual/manual do NPC e dos textos `NOT VERIFIED`; sem teste Windows/Android; sem
commit/tag/push desta alteração. Este bloco descreve o estado de `phase29-1`; a revisão
atual `phase29-2` e o NPC `farm.itinerant` estão na seção seguinte.

### Ajustes de arte, modal comercial e NPC itinerante — Fase 29 (22/12/2026)

Ainda na Fase 29, sob autorização explícita do proprietário, dois recortes foram
refinados sem alterar dimensões, crops de `props.json`, mapas ou o restante dos atlas:
o armazém `rack` em `Content/Sprites/Objects/Props.png` (crop `(0,112,32,16)`, 32×16,
alfa binário, 17 cores, hash `a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`)
e o frame `ForecastBoard` da previsão do vale em `Content/Sprites/Effects/Atmosphere.png`
(crop `(128,0,16,16)`, 16×16, TV CRT retrô, alfa binário, 13 cores, hash
`ee212aacbe9aa8b212443838529ebca371d1b4a9cb2b061a99bfc12e76c3f2f0`). A exceção pontual e a
revisão estética pendente estão registradas em `docs/ART_PRODUCTION.md`; os demais
recortes e os frames de partículas 0–7 foram preservados.

O modal comercial (`CommerceMenuLayout`/`DemoGame.Commerce.cs`) ganhou a propriedade pura
`HasAction` (`EntryCount > 0` e `SelectedIndex` válido). Controles `- quantidade +` e o
botão de ação só são desenhados/tratados quando há entrada selecionada; o rótulo de ação é
somente `CommerceBuy`/`CommerceSell` e nunca `CommerceClose`. `ExecuteCommerceAction` sem
seleção é no-op, de modo que modal vazio/fechado exibe apenas o X superior, o `FooterClose`
("Fechar"), o status e a mensagem de erro, sem duplicar "Fechar" no vizinho sem itens ou no
itinerante fora de oferta. `CommerceMenuLayoutTests` cobre `HasAction`.

**Atualização 26/12/2026:** `HasAction`, os controles `- quantidade +`, `Action` e
`ExecuteCommerceAction` foram removidos; ver a seção de comércio de 26/12/2026.

O comércio `farm.itinerant` deixou de apontar para a mesa decorativa `table.farmhouse` e
passou a `mapId=farm`, `pointId=farm.itinerant`, ligado ao novo NPC Tiled `farm.itinerant`
na Fazenda (objeto `npc` id 20 em `(48,18)`, px `768,288`, `patrolDistance=32`,
`patrolSpeed=12`, `dialogueId=farm.itinerant`, `commerceId=farm.itinerant`,
`responseText` próprio). A mesa da casa continua como prop decorativo sem `commerceId`;
`Farmhouse.tmj` permanecia em `phase25-1` naquele momento (desde 28/12/2026 está em `phase32-1`, casa compacta 12×11). O NPC tem agenda em `schedules.json`
(06:00 stay `(48,18)` left, 10:00 visit `(54,18)` right, 14:00 visit `(46,18)` down,
18:00 stay `(48,18)` left), diálogo `farm.itinerant` ("Comerciante Itinerante") e nome no
Social via `TitleKey.MenuNpcItinerant` ("Comerciante Itinerante" / "Traveling merchant").
A disponibilidade comercial existente continua abrindo só sextas/domingos das 08:00 às
20:00; nos outros dias/horários o NPC permanece na Fazenda e o modal informa o status.

`Farm.tmj` passou a `contentRevision=phase29-2` e `DemoSaveData.CurrentContentRevision`
acompanhava. `SaveMigrationGuard` aceita `null` legado, `phase25-1`, `phase29-1` e
`phase29-2`, exigindo baús para revisões não nulas e recusando desconhecidas.
`DemoSaveData.MigrateContentRevision` promove uma única vez: `phase25-1` adiciona os
ausentes `farm.traveler` e `farm.itinerant`; `phase29-1` adiciona apenas `farm.itinerant`;
em ambos preserva estados existentes, não sintetiza `farm.neighbor` nem outros NPCs e
`Validate` continua exigindo o roster ativo completo.

Nota de atualização de 28/12/2026 (casa compacta): com a revisão vigente `phase32-1`, a
revisão anterior imediata é `phase29-2`, `TravelerOnlyContentRevision` é `phase29-1` e
`EarlierContentRevision` é `phase25-1`; `SaveMigrationGuard.IsPreviousRevision` aceita as
três. `MigrateLegacyContent(maps, resources, playerSize, getProp)` e
`MigrateContentRevision(maps, playerSize, getProp)` mantêm a síntese de NPCs por revisão
acima (sem sintetizar NPCs em `phase29-2`) e reconciliam `farmhouse` em todas as
revisões: atores inválidos vão para `start`; objetos colocados inválidos são realocados
com o footprint real (via `getProp`/`PlaceableCatalog`, fallback 1×1) ou a migração falha
sem espaço livre; ticks, recursos, inventário e calendário são preservados.
`DemoGame.RestoreLoadedData` passa o tamanho do jogador e o resolvedor de props.
`Farm.tmj` continua em `phase29-2` (não mudou com a casa). Engine **KEEP**: nenhum mecanismo da
Engine precisou mudar; roster, agenda/BFS, patrulha, diálogo, `ContainerTransaction` e
`DeterministicRandom` foram reutilizados. O itinerante usa o sprite/tint existente de
`PlayerAssets`, sem arte nova.

**Verificação:** builds Debug/Release 0 warnings/0 erros; **1.724/1.724** testes em Debug
e Release; `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
isolado com 180 frames exit 0 (`236 updates, 180 frames`, descarte limpo); `git diff
--check` limpo. Sem capturas novos de runtime, revisão visual/manual e aceite do
proprietário `NOT VERIFIED`; sem teste Windows/Android; Fase 29 permanece `PARTIAL`, sem
commit/tag/push e com Fase 30 `NOT STARTED / NOT AUTHORIZED`.

### Comércio com abas Comprar/Inventário, compra por clique/repetição e lista rolável (26/12/2026)

> **Atualização 29/12/2026:** as abas Comprar/Inventário, `CommerceModal.Selling`,
> `SetCommerceTab`, `SellTab`, `FooterClose`, `TabAt`, `SellTabIndex`, `InventoryLabel`,
> `DetailFirst` e `DetailSecond` foram removidos; após o refino do mesmo dia, a janela
> atual não tem abas nem legenda inferior, mantém ofertas em painel compacto acima do
> inventário, inventário real sempre visível no rodapé (12/24/36 slots, 1–3 linhas de
> 12) com caixa de ouro à esquerda, e omite estoque/limite da UI. Ver "Janela de compra
> no estilo do Stardew Valley, aba única e inventário no rodapé (29/12/2026)" e "Refino
> do modal de compra: painel compacto sem abas, sem estoque/limite visível e sem legenda
> inferior (29/12/2026)" abaixo.

A correção de comércio mantém as regras no `CCChaos.Game` e reutiliza as primitivas
genéricas da Engine (**KEEP**): `ItemContainer`, `ContainerTransaction`,
`ItemCatalogContainerPolicy` e `IContainerPolicy` já atendiam ao cursor e à atomicidade,
portanto `CCChaos.Engine` não foi alterada e continua sem conhecer comércio, moeda ou
preço. Pesquisa da Wiki (Inventory/Shops) e do `ShopMenu` 1.6 decompilado: no **PC
vanilla não há aba/botão Vender** (o inventário fica sempre visível à direita, itens não
aceitos em cinza, clique esquerdo vende a pilha, clique direito 1 item, Shift+clique
direito metade arredondada para cima e item comprado no cursor só move/empilha); além
disso a lista de compra mostra **4 linhas visíveis** por vez com barra de rolagem lateral
(setas cima/baixo, trilho e polegar arrastável desenhados quando `forSale.Count > 4`) em
vez de botões Próxima/Anterior, e a roda do mouse sobe/desce a janela e a seleção. No
**console/mobile** há abas Buy/Sell. O modal implementa o fluxo pedido pelo proprietário
(abas no topo, **Inventário** à direita de Comprar abrindo o inventário real 12×1 estilo
baú, ofertas com sprite à esquerda em até 4 linhas e barra lateral) com as regras de
compra/venda do PC 1.6; não é a tela PC vanilla literal.

Na iteração de 26/12/2026, a compra passou a ser feita diretamente nas ofertas: clique
esquerdo compra 1 unidade e seleciona; `CheckAction` (`X`) compra 1 unidade da oferta
selecionada; pressionar o botão direito sobre uma oferta compra 1 unidade na hora e,
mantido pressionado, repete a compra de 1 unidade via `CommerceBuyRepeat`
(`InitialThresholdMilliseconds = 650`, `ResetMilliseconds = 600`): o primeiro tique
ocorre somente após >650 ms e cada repetição redefine o acumulado para 600 ms, como
`mouseClickPolling` do `Game1` 1.6; o acúmulo usa milissegundos inteiros, satura em
`int.MaxValue` e rejeita `TimeSpan` negativo. Nos tiques, a oferta sob o ponteiro passa
a ser a selecionada se diferente; falha de compra reseta a repetição; soltar o botão,
clique esquerdo, troca de aba, fechar/reabrir e venda também resetam.
`TryBuyCommerceEntry` valida o cursor com `CanReceivePurchase(item, 1)`, chama
`CommerceService.TryBuy(quantity: 1)` com a carteira/estado atuais, faz commit atômico,
extrai 1 unidade via `CommerceSession.TakePurchased(itemId, 1)` para o cursor e atualiza
carteira/estado/HUD/lista/feedback/áudio; compras repetidas acumulam no cursor até
estoque/ouro/limite/espaço. Foram removidos `CommerceModal.Quantity`,
`MaximumQuantity`, `AdjustCommerceQuantity`, `ExecuteCommerceAction` e os controles
`Minus`/`Quantity`/`Plus`/`Action`; o detalhe exibe apenas o preço unitário
(`CommerceDetailPriceFormat` com um único `{0}`: pt "Preço unitário: {0} ouro", en
"Unit price: {0} gold").

- **Serviço econômico:** `CommerceService` mantém `CommerceFailure.InvalidSlot`,
  `CommerceSellSlotQuote`, `QuoteSellSlot`, `PrepareSellSlot` e `TrySellSlot`. Os três
  aceitam `int? quantity = null`: sem quantidade vendem a pilha inteira como unidade
  indivisível; com quantidade validam `1..slot.Quantity` (senão `InvalidQuantity`, sem
  mutação), calculam preço/total pelo `EconomyPricing` e pelo `PricePercent` da
  aceitação e removem somente a quantidade pedida. O plano revalida comércio aberto,
  slot, item, qualidade, política `FindAccept`/`Accepts`, quantidade, revisões de
  inventário/carteira/estado e chave de idempotência
  (`commerce-sell-slot:{commerceId}:{slotIndex}:{itemId}:{quality}:{quantity}:{worldTicks}:{inventory.Revision}:{state.Revision}`,
  sobrescrevível). Sucesso credita a carteira imediatamente com um único lançamento
  `DirectSale` (`"direct"`) e ganho vitalício; não toca `ShippingBin`, resumo nem
  pagamento D+1. `PrepareSell`/`TrySell` legados permanecem.
- **Sessão e cursor:** `CommerceSession` é uma sessão pura dona de um `ItemContainer`
  de cursor com `ItemCatalogContainerPolicy`. A compra usa `TryBuy` atômico e depois
  extrai para o cursor a quantidade comprada via `ContainerTransaction`; com cursor
  carregado, `CanPlaceHeld`/`PlaceHeld` só movem/empilham em destinos compatíveis e
  nunca vendem. `Resolve` tenta devolver toda a pilha ao inventário em uma transação,
  e a UI bloqueia o fechamento (`CommerceHeldReturnBlocked`) se não houver capacidade.
- **Layout e UI:** `CommerceMenuLayout(Point Size, int EntryCount, int SelectedIndex,
  int ScrollOffset, bool Selling = false)` define `BuyTab`/`SellTab` (Inventário
  imediatamente à direita de Comprar) com `TabAt(Point)`, `Status` após as abas,
  `RowsStart = Panel.Y+36` e ofertas em largura total (`Row` com `Panel.Width-32`;
  `AvailableRowsHeight = DetailFirst.Y-4-RowsStart`; `VisibleRows` é limitado a **4**
  (`MaximumVisibleOffers = 4`; `MinimumVisibleOffers = 2`; 4 em 480×270/800×600 e 2 em
  320×200); `RowPitch = clamp(AvailableRowsHeight/VisibleRows, 28, 34)` = 34 em
  480×270/320×200/800×600; `RowHeight = RowPitch-1`). Cada linha tem
  `OfferIcon(index)` de até 32×32 (32×32 nas três resoluções, centrado verticalmente)
  à esquerda e texto em `OfferTextOffset = OfferIconPadding(2)+OfferIconSize(32)+
  OfferTextGap(6)` = 40 px, desenhado com `DrawMenuItem(new InventorySlot(entry.ItemId,
  1, entry.Quality), ...)` e preço unitário à direita; `Feedback = (Panel.X+10,
  Panel.Bottom-39)`, `DetailFirst = Feedback.Y-28`, `DetailSecond = Feedback.Y-14`,
  `OfferTextScale` 1.5 em painéis largos e 1.25 em 320×200. `ScrollOffset` substitui a paginação:
  `MaxScroll = max(0, EntryCount - VisibleRows)`, `CurrentScroll`/`FirstEntry` com clamp,
  `VisibleEntries`, `CanScrollUp`/`CanScrollDown`, `ScrollUp`/`ScrollDown` (12×12),
  `ScrollRunner`, `ScrollThumbFor`/`ScrollThumb` (polegar com altura mínima 4 e grip),
  `ScrollForThumbTop`/`ScrollForThumbCenter` e `HasScrollBar = !Selling && EntryCount >
  VisibleRows`. Na aba Inventário, `EntryAt` retorna -1 e o inventário completo 12×1
  (`InventoryPitch` 23 em 320×200 e 28 em 480×270/800×600,
  centralizado, `InventorySlot`/`InventorySlotAt`; `InventorySlotAt` retorna -1 fora de
  Sell) usa o mesmo hit testing/desenho. `DemoGame.Commerce.cs` mantém `CommerceModal.
  Selling` e `ScrollOffset`; `SetCommerceTab` alterna as abas (rótulo direito
  `TitleKey.MenuInventory`: `Inventário`/`Inventory`); na aba Comprar a roda do mouse move
  a seleção um item por passo (`MoveCommerceSelection`), assim como
  `HotbarPrevious`/`HotbarNext` e `MoveUp`/`MoveDown`, cliques nas setas rolam um item, no
  trilho pulam para a posição e no polegar iniciam arraste com pega vertical
  (`_commerceScrollDragging`/`_commerceScrollGrabOffset`, encerrado ao soltar ou trocar
  de aba); `DrawCommerceScrollBar`/`DrawCommerceScrollArrow` desenham trilho, setas
  (desabilitadas nos limites) e polegar; não há botões Próxima/Anterior nem indicador de
  página. Ofertas mostram sprite, nome e preço unitário; o detalhe exibe apenas o preço
  unitário e não há controles de quantidade nem botão de ação `Comprar` (`HasAction`,
  `Minus`, `Quantity`, `Plus` e `Action` removidos). Na aba Inventário, cursor vazio +
  clique esquerdo vende
  a pilha, clique direito vende 1, Shift+clique direito vende `(stack+1)/2`, rejeitados
  ficam esmaecidos e cursor carregado só move/empilha/devolve com segurança. Textos
  pt/en: `CommerceSellHelp` e `CommerceHelp` (clique = comprar 1 / segurar direito =
  repetir); hover/rolagem/abas não são bloqueados.
- **Proteção de input:** `CommerceInputGuard` (Game, UI/input) mantém cooldown local
  padrão de 180 ms, configurável, aplicado a compras iniciais/`CheckAction` e vendas;
  não é regra econômica nem duração oficial de Stardew Valley. Os tiques da compra
  segurada (`fromRepeat: true`) não aplicam a guarda e seguem o temporizador
  `CommerceBuyRepeat`; idempotência do serviço continua sendo a garantia contra
  callbacks duplicados.
- **Persistência e limites:** a venda usa o mesmo save aditivo de `Wallet`, `Commerce`
  e `Farming.Inventory`; round-trip e replay após reload retornam `Duplicate` sem
  mutação. A Fase 29-B permanece preservada; em 26/12/2026 o proprietário aceitou
  formalmente a Fase 30 (tag `phase-30`, commit local) com as correções de comércio
  deste corte; a Fase 31 foi iniciada depois, em 27/12/2026. Não há captura específica desta UI;
  revisão visual/manual, input físico, áudio, gamepad e Windows/Android do agente
  permanecem `NOT VERIFIED`; Gate N/visual do agente `NOT VERIFIED` e Gate E `PARTIAL`
  ficam registrados como limitações históricas de verificação.

**Verificação:** builds Debug/Release 0 warnings/0 erros; **1.825/1.825** testes em Debug
e Release (novo `CommerceBuyRepeatTests`, compra unitária repetida até esgotar estoque em
`CommerceDirectSaleTests`, layout sem controles de quantidade/ação em
`CommerceMenuLayoutTests`); `--validate-content src/CCChaos.Game` Release 0 erros/0
avisos; smoke Release isolado de 180 frames exit 0 (`244 updates, 180 frames`, descarte
limpo); `git diff --check` limpo. Sem commit/tag/push.

### Janela de compra no estilo do Stardew Valley, aba única e inventário no rodapé (29/12/2026)

> **Substituída no mesmo dia:** o refino registrado na seção "Refino do modal de compra:
> painel compacto sem abas, sem estoque/limite visível e sem legenda inferior
> (29/12/2026)" removeu a aba única, o detalhe inferior e a ajuda contextual; o
> inventário no rodapé e a caixa de ouro foram preservados.

Sob pedido do proprietário, o modal comercial passou a replicar o layout do Stardew
Valley: somente a aba **Comprar** (`BuyTabIndex = 0`, `TitleKey.CommerceBuy`) permanece
no painel superior de ofertas, e o inventário real fica sempre visível no rodapé central,
sem aba Inventário e sem botão `Fechar` de rodapé. A ajuda contextual no rodapé do
painel troca entre `CommerceHelp` (compra) e `CommerceSellHelp` (venda) quando o
ponteiro está sobre um slot do inventário; os tooltips de oferta/inventário continuam.

- **Geometria pura (`CommerceMenuLayout`, Game):** record
  `(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset, int InventoryCount = 12)`;
  removidos `Selling`, `SellTab`, `FooterClose`, `TabAt`, `SellTabIndex`,
  `InventoryLabel`, `DetailFirst` e `DetailSecond`. Margens/gaps: `ScreenMargin = 4`,
  `PanelGap = 4`, `MaximumPanelWidth = 452`, `MaximumPanelHeight = 264`. O painel de
  ofertas tem largura `min(Size.X - 12, 452)`, fica centralizado e imediatamente acima
  do `InventoryPanel` (`bottom = InventoryPanel.Y - 4`), com `Close` X (17×17) no topo
  direito, `BuyTab` única (62×16), `Title` após a aba, `Status` ancorado à direita,
  `RowsStart = Panel.Y + 24`, `Detail = (Panel.X + 8, Panel.Bottom - 28)` e
  `Feedback = (Panel.X + 8, Panel.Bottom - 15)`. `InventoryPitch = clamp((Size.X - 8 -
  58 - 4 - 8) / 12, 20, 28)` (20 em 320×180/320×200; 28 em 480×270/800×600);
  `InventoryPanelWidth = 12 * pitch + 8`; `InventoryPanelHeight = rows * pitch + 6`
  (rows 1–3 conforme `InventoryCount` 12/24/36); `InventoryPanel` começa em
  `clusterX + 62` e termina em `Size.Y - 4`; `GoldBox` 58×18 fica em `clusterX`,
  alinhado ao topo do grid. `InventorySlot(i)` usa origem `InventoryPanel + (4, 4)` e
  células `pitch - 2`; `InventorySlotAt` está sempre ativo (não depende mais de
  `Selling`). `VisibleRows` é limitado a 4 e a 2 no mínimo (`RowPitch` 20–34, ícone
  19–32 e texto 1,25–1,5 conforme viewport/espaço); `HasScrollBar = EntryCount >
  VisibleRows`; `EntryAt` não filtra mais por `Selling`. Todos os viewports testados
  (480×270, 320×200, 320×180 e 800×600) mantêm painel, inventário e ouro dentro da
  tela e sem sobreposição.
- **UI e interações (`DemoGame.Commerce.cs`, Game):** `DrawCommerce` desenha o overlay
  preto 0.42, o painel de ofertas com ícone/nome/preço, a aba única Comprar, o X, o
  status, a linha única de detalhe (nome, estoque, limite e preço unitário), a ajuda
  contextual/feedback, a barra de rolagem só com overflow e o inventário no rodapé com
  a caixa de ouro (`HudCardAtlas.Coin` + `_economyMenuText`); o item carregado fica
  ancorado ao ponteiro ou ao centro do `InventoryPanel`. Clique esquerdo em oferta
  compra 1 e seleciona; `CheckAction` (`X`) compra 1 da oferta selecionada (ou, sobre
  um slot do inventário, vende 1, ou metade com `Sprint`); botão direito em oferta
  compra 1 e, mantido, repete via `CommerceBuyRepeat` (>650 ms, reset 600 ms) somente
  enquanto o ponteiro permanece sobre a oferta. No inventário, cursor vazio: clique
  esquerdo vende a pilha inteira (`quantity: null` em `TrySellSlot`), clique direito
  vende 1 e Shift+clique direito vende `(Quantity + 1) / 2`; cursor carregado só
  move/empilha (`HandleCommerceInventorySlot`/`PlaceHeld`), nunca vende, e fechar com
  pilha carregada chama `Resolve`/bloqueia sem perda. Itens rejeitados ficam esmaecidos
  e informam o motivo; `CommerceInputGuard` mantém a guarda de 180 ms para compras
  iniciais/`CheckAction`/vendas, sem afetar os tiques repetidos.
- **Remoções e preservação:** `CommerceModal.Selling`, `SetCommerceTab`, aba/`SellTab`
  e `FooterClose` deixaram de existir; `RefreshCommerceEntries`/`BuildCommerceLayout`
  usam apenas `InventoryCount`. Domínio (`CommerceService`, `CommerceSession`),
  carteira, idempotência, save, mapas, dados e textos existentes permanecem; não há
  novo asset, MGCB ou `Dnnn`.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, `IContainerPolicy`, geometria pura/slots, input e atlas
  de HUD existentes já bastavam; `src/CCChaos.Engine` não foi alterada. A mudança é
  Game **EXTEND** (layout, UI e testes).
- **Testes e verificação:** `CommerceMenuLayoutTests` cobre os quatro viewports,
  `OfferRowMetrics`, `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36, 12 colunas, pitch,
  célula, hit testing e rejeições) e remoção de abas/`Selling`/`SellTab`/`FooterClose`;
  `BackpackUpgradeTests` valida `CommerceViewports` (incluindo 320×180) e que
  `InventoryPanel` contém cada slot e não sobrepõe `Panel`/`Close`/`BuyTab`/`GoldBox`.
  Builds Debug (2,94 s) e Release (2,70 s) 0 warnings/0 erros; suíte
  **2.014/2.014** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0 (`189 updates,
  180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/commerce-*.log`. Sem captura específica do modal: inspeção
  visual/manual em `./play`, input físico e aceite do proprietário permanecem
  `NOT VERIFIED`; o smoke não exercita o modal. Sem commit, tag ou push; Fase 32
  continua aberta e Fases 33+ não iniciadas.

**Verificação:** 1.433 testes Debug/Release, 0/0; conteúdo 0/0; smoke isolado de 180
frames após o ajuste da estufa com exit 0 e descarte limpo (`187 updates, 180 frames`,
`drawAllocated=0`). O lote final e o ajuste de 18/12/2026 centralizaram o gate
`GreenhouseRules.CanEnterInterior` (portal, F3 e plantio), tornaram `Default` e
`FromNormalPlaySave` restaurados, moveram a estufa para `x73..79,y6..11` a oeste da casa
com portas interativas `CheckAction`, adicionaram a morte de cultura madura na virada
sazonal externa, o skip de aspersores em `RebuildStaticDrawItems`, o tilesheet
provisório `FarmGreenhouse.png` e o modo opt-in `--phase28-capture`. As 15 capturas
reais em `artifacts/phase28-owner-review/` foram geradas em Release com save temporário
isolado (57 updates / 15 frames) e incluem `07-greenhouse-accessible-farm.png` (estufa à
esquerda da casa, `Default` restaurado e porta por `CheckAction`), inventários,
aspersores, estágios de árvores, frutos, interior da estufa, gate técnico, morte/
sobrevivência sazonal, fertilizante e 8 árvores periféricas. A revisão visual/manual do proprietário não foi
executada (`OWNER_VISUAL_REVIEW = NOT VERIFIED`) e a arte final continua
`BLOCKED_OWNER_ASSET`. O refinamento visual autorizado de baú, casa e cama em
`Props.png` (18/12/2026) não alterou código, mapas, JSON nem a Engine (**KEEP**, somente
Game/atlas): a nova captura Release em diretório temporário terminou com exit 0 (**58
updates / 15 frames**) e 15 PNGs copiados ao pacote; o cenário 07 mudou apenas na região
de casa/baú, e os cenários 01/02 variaram somente no texto de FPS. A cama não aparece
nas capturas. O smoke isolado pós-refinamento saiu 0 com descarte limpo sob throttling
(`3.589 updates / 180 frames`; contagem não é referência de FPS); o registro de `187
updates / 180 frames` permanece do ajuste da estufa. Neste ajuste a Engine não foi alterada (KEEP): transição
interativa, relógio, save e mapas existentes atendiam; posição, portais, estado normal e
fixtures são política do Game. O perfil isolado anterior de 1.800 frames (não repetido
porque o modo de captura é opt-in e fora do caminho normal) concluiu com exit 0
(22.995 updates / 1.800 frames), descarte limpo e `drawAllocated=0` nos quatro cenários,
mas sob throttling próximo de 1 FPS em três cenários (`inactiveUpdates=503`; apenas
`farmStable` em ~59 FPS / 60 UPS), logo não é evidência de 60 FPS estáveis. O plano está
em `docs/phases/28/PHASE28_TEST_PLAN.md`.

### Refino do modal de compra: painel compacto sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

A pedido do proprietário, o modal comercial foi refinado sobre o layout do Stardew
Valley registrado na seção anterior: a aba única **Comprar** foi removida (não há mais
abas), o painel de ofertas passou a ter altura compacta ancorada imediatamente acima do
inventário, e deixaram de existir a linha inferior de detalhe (nome/estoque/limite/preço)
e a legenda/ajuda contextual (`CommerceHelp`/`CommerceSellHelp`/feedback inferior). O
inventário real permanece sempre visível no rodapé central em 1–3 linhas de 12 slots
(12/24/36 conforme a mochila), com a caixa de ouro à esquerda e o X no topo direito; a
barra de rolagem lateral continua aparecendo apenas com overflow.

- **Geometria pura (`CommerceMenuLayout`, Game):** record
  `(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset, int InventoryCount = 12)`;
  removidos `TabWidth = 62`, `TabHeight = 16`, `BuyTabIndex = 0`, `BuyTab`,
  `MaximumPanelHeight = 264`, `Detail` e `Feedback`. Constantes: `HeaderHeight = 24`,
  `PanelBottomPadding = 4`, `ScreenMargin = 4`, `PanelGap = 4`,
  `MaximumPanelWidth = 452`, `MinimumRowPitch = 20`, `MaximumRowPitch = 34`,
  `InventoryPanelPadding = 4`, `MinimumInventoryPitch = 20`, `MaximumInventoryPitch = 28`,
  `GoldBoxWidth = 58`, `GoldBoxHeight = 18`, `GoldGap = 4`. Fórmulas:
  `PanelWidth = min(Size.X - 12, 452)`;
  `AvailableRowsHeight = max(0, InventoryPanel.Y - PanelGap - ScreenMargin - HeaderHeight - PanelBottomPadding)`;
  `VisibleRows = clamp(AvailableRowsHeight / 20, 2, 4)`;
  `RowPitch = clamp(AvailableRowsHeight / VisibleRows, 20, 34)`;
  `PanelHeight = HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding`;
  `Panel = ((Size.X - PanelWidth) / 2, InventoryPanel.Y - PanelGap - PanelHeight, PanelWidth, PanelHeight)`;
  `Close = (Panel.Right - 22, Panel.Y + 4, 17, 17)`; `Title = (Panel.X + 8, Panel.Y + 7)`;
  `Status = (Panel.Right - 26, Panel.Y + 7)`; `RowsStart = Panel.Y + HeaderHeight`.
  `InventoryPanel` no rodapé central (`Size.Y - 4`), `InventoryPitch = clamp((Size.X - 78) / 12, 20, 28)`,
  `GoldBox` 58×18 à esquerda alinhado ao topo do grid, `InventorySlot(i)` com origem
  `InventoryPanel + (4, 4)` e células `pitch - 2`, `InventorySlotAt` sempre ativo,
  `HasScrollBar = EntryCount > VisibleRows`, `EntryAt` sem filtro de venda. Métricas em
  `InventoryCount = 12`: 480×270 → 4 linhas/pitch 34/ícone 32/escala 1,5/altura 163/y 65;
  320×200 → 4/33/32/1,25/altura 159/y 7; 320×180 → 4/28/27/1,25/altura 139/y 7;
  800×600 → 4/34/32/1,5/altura 163/y 395. Com 36 slots: 320×180 → 3 linhas/pitch 24;
  320×200 → 4/23; 480×270 → 4/34; 800×600 → 4/34.
- **UI e dados (`DemoGame.Commerce.cs`, Game):** `CommerceEntry` passou a
  `record CommerceEntry(string ItemId, CropQuality Quality, long UnitPrice)`;
  `SameIdentity` compara só `ItemId`/`Quality`; `AddBuyEntry(entries, itemId, unitPrice,
  remaining)` retorna sem adicionar quando `remaining == 0`, valida item/preço/buyable,
  filtra mochila já possuída e não carrega mais `Available`/`Limit`/`InventoryCount`.
  Removidos `DrawCommerceTab`, a chamada de aba, o bloco de detalhe inferior e a
  legenda/feedback inferior. `DrawCommerce` desenha overlay preto 0.42, painel de
  ofertas (ícone/nome/preço unitário), X, título/status ou feedback, mensagem de lista
  vazia em `FitSingleLine` em `Panel.Y + 32`, rolagem e inventário no rodapé com ouro
  (`HudCardAtlas.Coin` + `_economyMenuText`). O cabeçalho faz
  `rightText = _commerceFeedback ?? status`, calcula espaço disponível entre `Title.X`
  e `Status.X`, encurta título e texto direito com `FitSingleLine` para não sobrepor e
  desenha o texto direito ancorado em `Status.X - TextWidth` (erro em `(151,66,52)`,
  neutro em `MutedInk`, status aberto em verde). O tooltip de oferta mostra apenas nome
  e descrição de categoria, sem linha de estoque. Interações preservadas: clique
  esquerdo compra 1/seleciona; `CheckAction` (`X`) compra 1 da selecionada ou vende
  1/metade com Shift no slot; botão direito compra 1 e repete via `CommerceBuyRepeat`
  (>650 ms/reset 600 ms) somente com ponteiro na oferta; cursor vazio vende pilha/1/metade
  (esquerdo/direito/Shift+direito); cursor carregado só move/empilha e fechar resolve ou
  bloqueia sem perda; rejeitados esmaecidos; guarda de 180 ms preservada.
- **Domínio e localização:** `commerce.json`, `CommerceService`, `CommerceSession`,
  carteira, ledger, save, mapas e dados não mudaram (estoque/limites e restock diário
  continuam no domínio; apenas a UI os omite; ofertas esgotadas não aparecem). As chaves
  antigas `CommerceHelp`, `CommerceSellHelp`, `CommerceStockFormat`, `CommerceLimitFormat`,
  `CommerceNoLimit`, `CommerceDetailPriceFormat` etc. permanecem em
  `title-text.json`/`TitleKey` sem uso na UI para não quebrar paridade de localização.
- **Remoções e ownership:** além da aba/detalhe/feedback inferiores, `BackpackUpgradeTests`
  deixou de verificar `BuyTab`; nenhuma alteração em `src/CCChaos.Engine` — **Engine KEEP**
  (`ItemContainer`, `ContainerTransaction`, `ItemCatalogContainerPolicy`,
  `IContainerPolicy`, geometria/input/atlas existentes bastavam); Game **EXTEND**; sem
  novo asset, MGCB, `Dnnn`, save ou dado.
- **Testes e verificação:** `CommerceMenuLayoutTests` cobre os quatro viewports,
  `OfferRowMetrics` atualizado (480/800 = pitch 34/ícone 32/escala 1,5; 320×200 =
  33/32/1,25; 320×180 = 28/27/1,25), altura compacta do painel, `Close` antes das linhas,
  última linha em `Panel.Bottom - PanelBottomPadding`, ausência reflexiva de
  `BuyTab`/`Detail`/`Feedback`/`TabWidth`/`TabHeight`/`BuyTabIndex`
  (`WindowHasNoTabOrBottomDetailAndHelpRegions`), `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36) e teoria
  `CompactPanelAdaptsVisibleRowsAboveExpandedInventory` (320×180 com 12/24/36, 320×200
  com 36, 480×270 com 36); `BackpackUpgradeTests` valida `CommerceViewports` (incluindo
  320×180) e que `InventoryPanel` contém cada slot e não sobrepõe `Panel`/`Close`/`GoldBox`.
  Builds Debug (34,19 s) e Release (20,33 s) 0 warnings/0 erros; suíte
  **2.020/2.020** em Debug (35,75 s) e Release (33,42 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0
  (`275 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/commerce-refine-*.log`. Sem captura específica do modal:
  inspeção visual/manual em `./play`, input físico e aceite do proprietário permanecem
  `NOT VERIFIED`; o smoke não exercita o modal. Sem commit, tag ou push; Fase 32 aberta.

## Fase 27 — Colapso, pedras comuns, toco e cama

Este lote da Fase 27 acrescenta um fade genérico na Engine e mantém as decisões de
sono/colapso no Game. A Engine não conhece cama, energia, pedra ou toco.

### Fade e transação

`CCChaos.Engine.Rendering.ScreenFade` é uma máquina de estados pública e pura:
`None → FadeOut (420 ms) → Black → FadeIn (320 ms) → None`, com `Opacity`,
`BlocksGameplay` e `ReadyToTransition` consumido uma única vez. O `DemoGame` mantém a
intenção pendente (`voluntarySleep`/`energyCollapse`), bloqueia gameplay e input
enquanto o fade está ativo, desenha o preto no passe de UI e chama o único
`DayTransitionRunner` quando a tela está preta. Sucesso e falha fazem fade-in; a falha
de colapso preserva o retry. O runner continua sendo a autoridade transacional de
relógio, calendário, clima, farming, recursos, NPCs, HP, energia e save.

### Pedras e toco

`ResourcePresentation` (Game) centraliza a apresentação: pedras 2x2 usam divisor 2 e
são desenhadas em quatro destinos 8x8 sobre a célula de colisão inferior; a colisão, o
alvo e a persistência continuam usando as `BlockingCells` autoradas. O
`TileMapRenderer` ganhou `TileSize` e uma sobrecarga que desenha uma célula em um
`Rectangle` de destino, mantendo o recorte nativo e PointClamp. Para o toco, a linha
mínima é convertida para absoluta (`TileY + VisibleMinimumRow`) antes de comparar com
`cell.Row`; a copa e as linhas superiores não são desenhadas.

### Alvo de ferramenta

`ResourceTargeting` (Game) resolve o recurso do golpe em duas etapas: primeiro a célula
exata travada; se ela não contém recurso, as duas células perpendiculares ao facing
cardinal travado. A tolerância só aceita o `ToolItemId` correto do tipo, de modo que
machado e picareta não compartilham área e a enxada não intercepta recursos. O eixo
frontal continua com um tile, preservando o alcance existente. `BlockingCells` segue
sendo a autoridade de colisão, save e hidratação; a ampliação é apenas de alvo e não
altera o visual, o loot ou a profundidade.

### Cama

`BedInteraction` (Game) localiza `bed.farmhouse`, testa a footprint inflada pelo
alcance e exige linha de visão; o ponto de sono autoral permanece como fallback. A
linha de visão mira o ponto exterior mais próximo da footprint, não o centro sólido da
cama; mirar o centro fazia `TileCollision.HasLineOfSight` falhar em todos os
lados. A cena usa o mesmo `CheckAction` e o mesmo modal de confirmação, bloqueia a
interação durante timeline de ferramenta e delega a confirmação ao fade/runner. A
posição de despertar é o spawn `wake` já autorado, não uma coordenada inventada.

### Ownership

| Responsabilidade | Dono | Classificação |
|---|---|---|
| Fade de tela e desenho de célula em destino | Engine (`ScreenFade`, `TileMapRenderer`) | EXTEND |
| Colapso, sono, cama, pedra, toco, alvo lateral e apresentação | Game (`DemoGame`, `DemoScene`, `BedInteraction`, `ResourcePresentation`, `ResourceTargeting`) | NEW/EXTEND |
| Transação de dia, energia, save, relógio, renderer e câmera | Game/Engine existentes | KEEP |

**Verificação:** 1.296 testes Debug/Release, 0/0; conteúdo 0/0; capturas reais de
pedra compacta, toco inferior, cama e colapso. O alvo lateral de árvore/pedra tem testes
de mapa real e de mutação pelo executor; a sensação manual de alvo permanece
`PARTIAL / OWNER REVIEW REQUIRED`. O colapso foi exercitado em runtime com
fixture isolada e gatilho sintético temporário (removido do código final): a captura
mostra a tela preta e o despertar na Casa da Fazenda às 06:00, ao lado da cama, com
`135/270` e exaustão limpa. O sono confirmado por input real e a cadência de golpes
permanecem `PARTIAL / OWNER REVIEW REQUIRED`.

## Fase 27 — Energia do jogador e cadência de ferramentas

A estabilização da Fase 27 acrescentou dois contratos Game-owned sem criar um segundo
relógio, renderer, câmera ou sistema de ação. A referência é Stardew Valley 1.6; quando
o CCChaos não possui o sistema correspondente, a política foi adaptada e limitada ao
conteúdo existente.

### Energia e persistência

`PlayerEnergyState` mantém energia fracionária, máximo explícito, exaustão persistente
e o limiar de colapso. O estado começa em 270/270; gastar pode levar o valor a negativo,
e `≤ −15` solicita a transição canônica de fim de dia. Restaurar acima de zero recupera
o movimento, mas não limpa a exaustão: ela só termina no sono, quando a recuperação
noturna é calculada. A fórmula é pura e usa `GameCalendar.TicksIntoDay`: até 00:00 a
energia volta ao máximo; depois, as penalidades por 10 minutos chegam a 25% às 01:00 e
50% às 02:00; a exaustão soma 50%; fora da exaustão, o valor atual nunca é reduzido, e
o novo dia tem no mínimo 1. `PlayerEnergyState` é compartilhado entre cenas, como
`PlayerCombatState`, e a cena apenas o consulta para movimento e HUD.

`EnergySaveData` v1 é um bloco opcional do envelope v1. A ausência preserva saves
legados em 270/270/não exausto; bloco presente e nulo, valores não finitos, máximo
inválido, exaustão incoerente e energia persistida `≤ −15` são rejeitados. O candidato
de sono/colapso inclui o DTO, é validado e gravado antes da publicação; o `DemoGame`
restaura o estado aprovado e só então publica a nova cena. A energia não é recuperada
por update, pausa, menu, troca de área ou save intermediário.

O HUD de energia e vida usa barras verticais originais de 12 px no canto inferior
direito, no espaço lógico e no passe `BeginUi`, sem câmera nem asset novo. A energia
fica à direita (12×72) e a vida imediatamente à esquerda (12×54), com gap de 2 px e
bases alinhadas ao fundo da hotbar; em escalas altas, quando colidiriam com a hotbar,
ambas sobem para acima dela. A moldura em bisel, a placa superior `E`/`H`, o interior
marfim e o preenchimento de baixo para cima são desenhados em código com pixels
lógicos originais; fora do hover não há texto numérico. A energia preserva verde,
amarelo abaixo de 20 e vermelho abaixo de 15; a vida preserva os limiares de cor e os
sinais de guarda e dano. Diálogo, menu, prompt de sono e painel de desenvolvedor
ocultam as barras; o tooltip reserva a união dos limites de vida e energia.

Ao pairar o ponteiro sobre a barra de energia ou de vida visível, `DemoGame` chama
`DemoPlayerMeterTooltipView.Draw` depois das barras e antes dos modais. O hit testing
vem de `DemoHudLayout.HitTestPlayerMeters` (retângulos exatos; vida só quando
`ShowPlayerHealth`); `GetPlayerMeterTooltipBounds` posiciona o texto `atual/máximo`
sem caixa à esquerda de todas as barras visíveis, próximo ao topo da barra apontada
e dentro da margem lógica. A energia aparece em tom marfim e a vida em salmão, com
sombra de 1 px; a energia trunca o atual em ≥ 0 e a vida limita ao intervalo válido.
A leitura reaproveita `SpriteRenderer.DrawText`, não cria recursos nem estado de
interação, não consome cliques e some com as barras (fora do gameplay normal, sem
ponteiro lógico ou com layout não atual). O tooltip de item permanece inalterado.

### Cadência de uso de ferramenta

`ToolActionState` (Game) encapsula o `AttackTimeline` público da Engine como uma ação
aceita com item, direção e tile travados. Ferramentas pesadas têm 475 ms; o regador,
675 ms; sementes, 300 ms. A exaustão multiplica preparação e recuperação por 1,5. O
impacto é sinalizado uma única vez na janela ativa, inclusive sob catch-up; não há
fila, reinício nem repetição dentro do mesmo update ou durante a timeline ativa. O
alvo é revalidado no impacto. Cancelar antes do impacto não muta o mundo nem cobra
energia; cancelar depois preserva a mutação e o custo já aplicados. O movimento e a
animação ficam bloqueados enquanto a linha de tempo está ativa. A espada continua
usando o caminho de combate existente.

`ToolUseHold` (Game) adiciona repetição contínua ao segurar `UseTool`: ao iniciar um
golpe, a origem (mouse ou teclado) e o item são lembrados; o impacto marca se a ação
é repetível. Apenas impacto repetível em alvo ainda danificável (árvore/recurso com
múltiplos golpes) arma o próximo golpe, que só começa depois que a timeline termina e
enquanto o botão/ação continuar pressionado. Mouse exige ponteiro não consumido,
layout atual e alvo de cursor disponível; teclado usa o alvo direcional. Soltar,
trocar o item, cancelar, abrir modal ou perder foco encerra a repetição; impacto
concluído/removido, falha, muda, semente, rega, sprinkler e árvore frutífera não
repetem. Um clique/tecla isolado continua gerando um único golpe, e cada novo golpe
limpa seu estado repetível até o próprio impacto. A lógica pura fica coberta por
`ToolUseHoldTests` combinada a `ToolActionStateTests`.

O custo é debitado no impacto, depois do resultado real da ação: machado e picareta
custam 2 em sucesso e 1 em falha resolvida; enxada custa 2; regador custa 2 somente
quando a rega é efetiva; sementes, espada e item vazio custam 0. Não há skills no
CCChaos, então os custos usam o nível 0 de referência; a política fica centralizada no
Game para futura integração com proficiências. O perfil sintético que usa `UseTool`
repetidamente foi adaptado à cadência e aos tempos de vida dos efeitos.

### Ownership

| Responsabilidade | Dono | Classificação | Justificativa |
|---|---|---|---|
| Energia, exaustão, custos, recuperação e colapso | Game (`PlayerEnergyState`, `DemoGame`, `DayTransitionRunner`) | NEW/EXTEND | política concreta do jogador sobre cena, relógio e transação existentes |
| DTO e validação de energia | Game (`EnergySaveData`, `DemoSaveData`) | NEW/EXTEND | campo opcional aditivo no envelope v1 |
| HUD de energia/vida, geometria e leitura no hover | Game (`DemoHudLayout`, `DemoPlayerMeterTooltipView`, `DemoGame`) | EXTEND | UI lógica e passe existentes; pixels e texto em código, nenhuma câmera ou asset novo |
| Cadência, impacto único e repetição por hold | Game (`ToolActionState`, `ToolUseHold`, `DemoScene`) | NEW/EXTEND | ação concreta de ferramenta sobre a timeline genérica |
| Linha de tempo genérica | Engine (`AttackTimeline`) | KEEP | contrato de preparação/ativa/recuperação já existente |
| Relógio, renderer, câmera, store | Engine | KEEP | nenhuma API nova necessária |

**Verificação:** builds Debug/Release 0 avisos/0 erros; 1.274/1.274 testes em cada
configuração; `--validate-content` 0/0; smoke, perfil de atmosfera e ciclos de cena
encerraram com código 0 e descarte limpo. Capturas reais do HUD em escala/zoom extremos
foram obtidas pelo mecanismo X11 local; a cadência visual de golpes e a aceitação
estética permanecem pendentes de revisão do proprietário. Nenhum asset, save pessoal ou
operação Git foi alterado.

## Fase 20 — Atmosfera e apresentação

| Dono | Operação | Contrato |
|---|---|---|
| Engine | KEEP | `AnimationPlayer` reproduz clips não cíclicos e informa conclusão. `AttackTimeline`, câmera, `DepthSort`, cenas, grid, áudio e store continuam sendo os mecanismos de produção. |
| Engine | NEW | `ParticlePool` guarda estado compacto em array fixo. A integração usa elapsed, emissão contínua tem um teto por update e saturação descarta novos efeitos. `Particle.DepthY` fornece uma âncora vertical fixa para composição de profundidade, separada do movimento visual. `Light2D` define posição, projeção, raio, intensidade e cor sem dados do vale. |
| Engine | EXTEND | `SpriteRenderer` prepara uma máscara RGB interna antes de vincular o alvo principal. Soma fontes radiais com blend One/One e multiplica o mundo preservando alpha. `TileMapRenderer.DrawRotatedCell` reutiliza os recortes autorados para compor uma árvore temporária. |
| Game | NEW | `ValleyWeather` define clima diário e paleta de luminosidade. `SceneEffects` recebe eventos confirmados, contém o RNG visual, as poses e os textos de impacto. |
| Game | EXTEND | `DayTransitionRunner`, `FarmingSession`, `DemoSaveData`, `MapAssets`, `DemoScene`, menu, áudio e o perfil integram essas políticas ao jogo. O inventário, as recompensas, o combate e a colisão mantêm as respectivas autoridades. |

A cena desenha terreno, atores e copa em queda antes do foreground. O passe multiplicativo ocorre sobre o alvo que já contém o mundo. O jogo desenha precipitação, indicadores de combate e UI nessa ordem. A máscara, o gradiente radial e dois estados de blend pertencem ao renderer, com quatro recursos adicionais por dispositivo ativo. O ContentManager mantém os atlas e clipes de áudio. `SceneEffects` mantém chuva, neve e partículas sazonais em coordenadas de mundo; a cena atualiza trajetórias nesse espaço e `DrawAir` as projeta uma vez para a viewport pela origem de `Camera2D`. O movimento da câmera desloca gotas existentes em relação ao cenário; mudar a região visível só afeta novas emissões. A velocidade e a distribuição são convertidas pelo zoom para conservar a cobertura na viewport. Respingos e partículas de ação também usam coordenadas do mapa. Passos usam um pool próprio no Game, com `DepthY` fixado nos pés na emissão e desenho dentro do merge de profundidade (antes do jogador, cuja âncora é um pixel abaixo dos pés); `DrawFootstep` projeta pela câmera e quantiza após o zoom. Uma mudança de clima limpa o pool atmosférico anterior e uma cena nova começa sem poses, partículas, queda ou textos anteriores.

A posse do clima muda junto à sessão candidata. O sono copia farming, consome a umidade de hoje no crescimento, promove a previsão e só então molha os tiles externos no novo dia. A gravação bem-sucedida antecede a publicação. Um save com clima v1 precisa ter dia e previsão coerentes e, em dia chuvoso, todos os solos arados externos úmidos. A migração sem campo preserva o farming e fixa sol no dia carregado. Envelope v1, calendário v1 e limite de 1 MiB.

### Fase 21 — Fronteira de publicação e diagnóstico

`Engine/Scenes/SceneManager` possui a cena publicada e uma candidata opcional. Para transações, o host usa `PrepareChange` com dependências isoladas. A cena corrente continua a receber Update/Draw. O commit publica sem repetir `Enter`. Cancelar usa o ciclo `Exit`/descarte normal do candidato. Regras de sono, restauração, resgate, HP, farming, clima e seleção/validação do mapa permanecem no Game. A troca de área comum mantém a ordem saída → entrada para projetar o mesmo roster lógico.

`Engine/Persistence/JsonSaveStore` limita o buffer entregue ao parser e publica temporários próprios no mesmo diretório. O overload de escrita com `SaveWriteMetrics` separa tamanho, serialização, flush e renomeação. O slot inválido encerra o boot da demo com erro. F9 conserva a cena atual se a leitura, validação ou ativação do candidato falhar. Nenhum objeto gráfico entra no snapshot.

O diagnóstico do Game usa acumuladores de tamanho fixo por etapa. `PROFILE_STAGE` mede calendário, captura, validação, leitura, restauração e fases da cena com timestamps monotônicos. As medições do store representam etapas de arquivo. Bytes são do thread principal e são agregados por etapa, enquanto as linhas `PROFILE` representam janelas completas. Em `--scene-cycles`, a fixture noturna de chuva exercita iluminação e entrada/saída da ambiência, alterna Integer/Fit e muda o tamanho da janela quando há suporte para modo janela. A Engine mantém o ownership de alvos e estados, o Game mantém o de instâncias de áudio e o `ContentManager` possui os clips e atlas compartilhados.

### Fase 22 — Título antes da sessão

O host MonoGame inicia a entrada interativa com layout, fonte, retrato emprestado, atlas, paisagem e dois canais de áudio. O mapa, a sessão de farming, o relógio e o roster são construídos a partir de um pedido confirmado. `TitleScreen` possui o estado das páginas e a projeção. `DemoGame.Title` prepara e publica cenas usando `SceneManager` e a barreira de input existente. A tela de carregamento é desenhada antes de iniciar o trabalho síncrono de preparação. O renderer candidato pertence à transição e a tela anterior continua disponível em falhas recuperáveis.

No retorno, o host prepara a apresentação e os canais de título, libera a cena com `SceneManager.ClearCurrent`, descarta a sessão e reinscreve TextInput uma vez. Os assets imutáveis permanecem sob ContentManager. Título e gameplay possuem renderers vivos em momentos distintos, exceto durante a preparação que garante retorno seguro. Ajustes em memória do áudio e escala são preservados como opções da aplicação.

`LocalProfiles` seleciona slots em uma raiz limitada, incluindo o legado. `PlayerProfile` é opcional no envelope v1 e guarda versão, nome, fazenda, coisa favorita e índice visual. O SaveStore mantém sua lógica de publicação e a validação completa ocorre ao selecionar o slot. F5, F9 e o runner fazem I/O no mesmo caminho escolhido. A preferência de idioma tem slot separado. A remoção do catálogo apaga definitivamente apenas o arquivo `save.json` escolhido, sem criar cópia de arquivo, e preserva os arquivos vizinhos e as preferências do título. O modelo de filesystem é local, de um escritor.

### Fase 23 — Distribuição desktop derivada da fonte

O Game DesktopGL usa os mesmos projetos em desenvolvimento e nos dois RIDs publicados. Não há dependência de artefatos no build da solução. Bash orquestra o SDK fixado e Python copia as entradas para um estágio novo, calcula o digest e valida os archives. A cópia separa intermediários inclusive do MGCB. A compilação segue os globs e declarações existentes do MSBuild/MGCB. Os pacotes levam a Engine como referência de projeto e nunca misturam runtimes de dois RIDs. A release só fica visível depois de validar o lote inteiro.

O marcador `release.json` identifica o apphost distribuído. O host seleciona a raiz de dados antes de montar o catálogo, com precedência para overrides e compatibilidade com o launcher de desenvolvimento. Dados e instalação têm ciclos de vida independentes. A responsabilidade de validação do save continua no Game e a transação continua no `JsonSaveStore`/SceneManager. A Engine não recebe lógica de distribuição.

### Fase 24 — menu modal do jogador

`Presentation/UI/PlayerMenu` mantém geometria, interação e páginas do Game. `DemoUiState` cuida do HUD, da seleção real e da exclusão menu/sono; a preferência de dicas e diagnósticos inicia desligada no construtor padrão e só é ativada explicitamente (o host scripted passa `showDiagnosticsAndHints: true` para manter a baseline). O host continua usando a barreira do gameplay para pausar simulação e entradas de mundo. O render target e os assets pertencem aos mesmos donos. O atlas `PlayerMenu` é emprestado pelo ContentManager.

`Engine.UI.ScrollWindow` controla o intervalo visível de listas, inclusive o scroll do `DeveloperPanelState`. `Engine.UI.MenuFocus` cancela captura em mudança de contexto. A injeção opcional de amostras em `KeyboardInputSource` mantém bindings e bordas de produção durante o roteiro do menu. Nenhum tipo da Engine depende de dados da demo.

`Farming.InventoryEdit` guarda somente o candidato enquanto há item no cursor. A autoridade normal continua em `Inventory`. Observar ou salvar o inventário durante a edição ainda vê todos os itens originais. Os caminhos de saída e reload abandonam candidatos. A preferência de UI usa o store limitado do catálogo local. F5, F9 e sono mantêm o formato de mundo anterior.

### Fase 27 — Developer Sandbox & Runtime Control Panel

`Presentation/UI/DeveloperTools/DeveloperPanelState` e `DemoGame.DeveloperTools`
pertencem ao Game. O host habilita o painel com `--dev-tools`; o launcher de
repositório `./play` fornece a flag por padrão, e `--no-dev-tools` a desativa.
Execução direta e pacotes continuam desligados sem flag. `I` é contextual à sessão
jogável e `Esc` fecha. A captura ocorre antes do Update de cena,
usa a barreira/modal existente e pausa o único `SimulationClock`. O ciclo normal
retoma no update seguinte, sem relógio paralelo nem catch-up. O caminho fechado não
cria controles/coleções por frame; a medição detalhada só existe quando a flag está
ativa. O launcher `./play` ativa a flag por padrão para desenvolvimento local.

Preview sazonal, de horário, clima e overlay permanece na sessão ao fechar o painel;
os comandos explícitos de limpar/toggle ou a troca de sessão o removem. `ValleyWeather.Ambient`
consome estação/clima de preview somente para luz/paleta, e o desenho atmosférico é
suprimido durante o preview de clima. Isso não causa irrigação, crescimento ou avanço
de NPC. O contrato climático v2 lê saves Weather v1 e grava origem (`TodayOverridden` /
`TomorrowOverridden`) e se os efeitos do dia atual já foram processados; hoje pode
mudar sem molhar solo retroativamente, e a previsão escolhida só produz efeitos no
`DayTransitionRunner`. A aplicação atualiza `DemoScene`/áudio sem reconstruir a
cena. O override fica dirty e usa o save explícito/normal, não salva ao fechar.
Override de data/hora monta um candidato por `TryCreateDateOverrideCandidate`,
sincroniza `WorldTime`, `Farming.LastProcessedDay` e `FruitTrees.LastAdvancedDay`,
escolhe clima determinístico para a data e rejeita alvo atrás do progresso ou chuva
com solo arado seco; `ApplyDomainOverride` captura falhas de validação/restauração e
preserva o estado atual em vez de propagar a exceção. O override fica `NOT SIMULATED`,
guarda checkpoint e não percorre os dias intermediários; a cena é reconstruída por
`RestoreLoadedData` com a coleção restaurada de árvores frutíferas. Step de dez
minutos avança o clock existente em sete segundos e despacha os serviços atuais.
Avanço de dia chama `TryStartDayTransition`/`DayTransitionRunner` e sua transação
normal de save/publicação; a cena de despertar recebe a coleção candidata de árvores
frutíferas (`createWakeScene` de 5 argumentos). O snapshot anterior é validado e a
falha ao adicionar o snapshot pós-transição é registrada no status sem derrubar a
transição já concluída.

`DeveloperSnapshot` é composto no Game com o `DemoSaveData` integral, clock/remainder,
roster transitório de NPC, hotbar, zoom e flags de sessão. O runtime de NPC armazena
agenda/cursor, navegação BFS serializável, rota de portal, facing e resposta. O hash
SHA-256 do JSON canônico amarra versão, sessão, perfil e payload. A restauração
reutiliza validação, construção e `PrepareSceneActivation` de `RestoreLoadedData`;
estado de NPC é validado no roster/cena candidata antes da publicação, e o hash é
comparado depois. A janela em memória guarda no máximo sete estados anteriores por
sessão/perfil. Futuros são descartados após rewind; a escrita sandbox em disco não é
desfeita por rewind.

Combate com animação/timers/IA ativa ou boneco de treino danificado bloqueia snapshot,
avanço e rewind porque esses estados não pertencem integralmente ao save. Animação,
partículas, áudio em reprodução e notificações são estado visual transitório excluído.
Essa restrição aparece no painel e no roteiro; não se afirma rewind completo fora do
conjunto que o snapshot pode restaurar.

| Dono | KEEP / EXTEND / NEW | Contrato |
|---|---|---|
| Engine | KEEP | `SimulationClock`, scheduler, modal/input gate, `SceneManager`, `AreaGraph`, renderer e store permanecem as autoridades existentes. |
| Engine | EXTEND | `FrameDiagnostics.CaptureTotals/SnapshotSince` expõe uma janela não consumidora; `GridPathFollower.CaptureState/RestoreState` representa rota/cursor com coordenadas primitivas. Nenhuma API recebe tipos do Game. |
| Game | NEW | Painel/tab state, comandos, sandbox de UI, composição e hash dos snapshots de domínio. Usa calendário, clima, NPCs, farming, HP e save existentes. |
| Host/CLI | EXTEND | `./play` habilita `--dev-tools` por padrão e cria root/perfil temporário por execução; `--no-dev-tools` desativa. `--personal` desliga o padrão e uma combinação explícita é rejeitada. Execução direta/Release publicado sem flag não consome `I`. |

As métricas exibem contadores reais de Update/Draw, médias cumulativas, alocações
acumuladas e contagens disponíveis de entidades, luzes, partículas e canais. P95,
GC por frame e overlays de depth/navegação/footprint/luzes seguem indisponíveis; não
são inferidos a partir de dados inexistentes. O Game não implementa grants,
teleporte de NPC, amizade, override de clima de domínio ou reset de recursos nessa UI.
Estado atual (29/12/2026): a página **Ouro & cheats** (`DeveloperPanelPage.Gold`,
`DemoGame.DeveloperTools`) faz parte do sandbox e é **Game EXTEND**, sem alteração da
Engine (**KEEP**): reutiliza `Wallet`/`Wallet.TryRecord` e
`WalletTransactionType.AdministrativeAdjustment` para créditos fixos de 100g a
1.000.000g, valida teto/revisão/instante em `TryCreateDeveloperGoldGrant`, substitui
a carteira imutável somente após aceite, captura checkpoint, atualiza o HUD por
`RefreshEconomyHud` e marca dirty; o ledger e o snapshot já incluem a Wallet, então
não há schema, `contentRevision` ou arte novos. A mesma página não oferece valor
livre, débito ou remoção de ouro.

## Extração Engine pós-revisão — LOS, tooltip, RNG e scroll (22/12/2026)

A revisão Engine × Game identificou mecanismos genéricos que ainda viviam só na demo;
o proprietário autorizou extraí-los na Fase 29, posteriormente aceita em 22/12/2026
(tag `phase-29`). Nenhum save, mapa,
conteúdo ou regra de gameplay foi alterado.

| Capacidade | Dono / classificação | Contrato |
|---|---|---|
| Linha de visão em grade | Engine (`CCChaos.Engine.Collision.TileCollision`, `MOVE/EXTEND`) | `HasLineOfSight(ICollisionSource, Vector2 from, Vector2 to, bool allowSolidTarget = false)` + overload `TileMap`; DDA/Bresenham incluindo quinas, bloqueia origem e intermediárias sólidas, valida fonte/coordenadas/dimensões e, com alvo sólido permitido, exige célula destino dentro da grade. Combate, `ArenaVisit`, `DemoScene` e a previsão usam a API; a política de permitir alvo sólido fica no Game. |
| Geometria de tooltip | Engine (`CCChaos.Engine.UI.TooltipPlacement`, `MOVE`) | `ScreenMargin = 4`, `Calculate` (flip/clamp ao lado do ponteiro) e `CalculateAbove` (centralizado acima da barra com clamp), mesmas validações e resultados de antes. `DemoTooltipPlacement` foi removido do Game; as views e testes de layout usam a Engine. |
| PRNG de efeitos | Engine (`Randomness/DeterministicRandom.cs`, `EXTEND`) | Novo `NextSingle()` em `[0,1)` com 24 bits, derivado de `NextUInt64`; `SceneEffects` substitui o xorshift local por `DeterministicRandom(0x127CB31D)` para partículas/clima. |
| Scroll do painel developer | Game (`DeveloperPanelState`) + Engine (`ScrollWindow`, reuso) | `DeveloperPanelState` preserva foco, páginas e snapshots; `ScrollOffset`/revelação/clamp delegam a `ScrollWindow` (`Reveal`, `Move`, `Reset`). |
| Relatórios de validação de conteúdo | Game (`ContentValidationReport`/`ContentDiagnostic`/`ContentValidationCommand`, `KEEP`) | Mantidos no Game por não haver segundo consumidor real; não justificam API genérica agora. |
| Layouts, HUD, combate, recursos, economia, NPCs, perfis/save e regras do painel | Game (`KEEP`) | Continuam política do jogo; a Engine não referencia o Game. |

Os testes isolados da Engine (`CCChaos.Engine.Contracts.Tests`) cobrem LOS
(`TileCollisionLineOfSightTests`), tooltip puro (`TooltipPlacementTests`) e
`NextSingle` (`DeterministicRandomContractTests`); os testes de integração de
HUD/painel permanecem no projeto do Game (`TooltipPlacementLayoutTests`,
`DeveloperPanelStateTests`, etc.). O lote foi incluído no commit local de consolidação
e na tag anotada `phase-29` (22/12/2026), junto com o aceite formal da Fase 29.

## Fase 29-B — Resumo Noturno de Remessas (22/12/2026)

Lote complementar isolado à Fase 29 aceita (`main` / `918923d`, tag `phase-29`), sem
mutações Git e sem reabrir o escopo da Fase 29; a Fase 30 permanece NOT STARTED / NOT
AUTHORIZED. A Engine não mudou (**KEEP**): `SimulationClock`, gate modal/input,
`ScrollWindow`/`MenuFocus`, `JsonSaveStore` e o renderer existentes já atendem pausa,
navegação, persistência e desenho; a paginação do resumo é geometria/política do Game.

| Capacidade | Dono / classificação | Contrato |
|---|---|---|
| Relógio, gate modal/input, save, render e scroll | Engine (`KEEP`) | Nenhuma API nova recebe tipos do CCChaos; mecanismos existentes reutilizados |
| Taxonomia de categorias | Game (`ShippingCategoryCatalog`, `NEW`) | Ordem determinística `crops`, `seeds`, `fertilizers`, `sprinklers`, `saplings`, `materials`, `other`; `other` apenas fallback; `wood`/`stone`/`slime` em `materials`; sem categorias fictícias ou vazias |
| Snapshot de resumo | Game (`ShippingBin`, `EXTEND` aditivo) | Save v1 ganha campos opcionais `SummaryId`, `ShipmentDate`, `PresentationDate`, `SettlementTransactionId`, `Categories`, `PresentationState` (`Pending`/`Dismissed`) e `CategoryId` por linha; `Day` segue dia de apresentação, `ShipmentDate = max(0, day-1)`, `SummaryId = shipping-summary:{day}`, `SettlementTransactionId = shipping-payment:{day}`; validação estrutural/reconciliação estrita; legado sem metadados resolve por fallback; liquidação/crédito D+1 e ledger inalterados |
| Projeção do relatório | Game (`ShippingSummaryReport`, `NEW`) | Imutável, sem parâmetro de preços/carteira; agrupa `(categoria, item, qualidade, preço unitário)` mantendo preços diferentes separados; nunca recalcula com o catálogo atual; reconcilia totais por categoria com `TotalGold` |
| Layout e hit testing | Game (`ShippingSummaryLayout`, `EXTEND/NEW`) | Painel centralizado limitado a 420×206 lógicas, overview/detalhe paginados (overview 6 linhas/página, detalhe 5), rodapé com total e botões `Confirmar`/`Voltar`/páginas; `RowAt` coincide com os retângulos desenhados |
| UI, input e dispensa | Game (`DemoGame.Shipping`, `EXTEND`) | Abre automaticamente após a transição canônica de sono/colapso; pausa o relógio e bloqueia gameplay atrás; mouse/teclado/roda (sem gamepad no repositório); `DismissShippingSummary` grava `Dismissed` pelo save normal sem pagar/creditar; `Pending` sobrevive a reload; estado vazio não abre modal |
| Arte, conteúdo e localização | Game (`Content/`, `ContentValidator`, `TitleText`) | Atlas original 128×64/32 células `Sprites/UI/ShippingSummary.png` em `Content.mgcb`/`assets.json` (`sprite.ui.shippingsummary`, state `provisional`), validação 128×64 e 14 chaves localizadas pt-BR/en |
| Captura e testes | Game/Testes (`NEW/EXTEND`) | Modo opt-in `--phase29b-capture <dir>` com save temporário e 8 PNGs; 8 testes de domínio/snapshot e layout reescrito; suíte 1.746 em Debug/Release |

A UI lê somente o snapshot; abertura, redesenho, retorno, confirmação, reload ou retry
não geram novo pagamento. A revisão visual/estética do proprietário permanece
`NOT VERIFIED`; o lote não foi commitado nem marcado com tag.

## Fase 30 — Pesca (25/12/2026)

Fase implementada e verificada tecnicamente sobre `main` / `ecbfc60`, sem mutações
Git naquele momento, e **aceita formalmente pelo proprietário em 26/12/2026** (commit
local e tag anotada `phase-30`, sem push); preserva o registro técnico histórico (gate
visual com arte provisória e capturas entregues, aprovação estética/manual do
proprietário `NOT VERIFIED`; arte final `BLOCKED_OWNER_ASSET`; interação física gráfica
`PARTIAL`). A política D104
(25/12/2026) autorizou pixels provisórios originais e a D105 registrou o atlas
provisório de pesca, o `iconTextureAsset` opcional por item e o modo de captura; a
arte final continua exclusiva do proprietário. A Fase 31 foi iniciada depois, em 27/12/2026.

### Matriz de infraestrutura Engine

| Capacidade | Dono / classificação | Arquivos e contrato | Testes Engine-only e call sites |
|---|---|---|---|
| RNG determinístico com derivação/restauração | Engine (`EXTEND/PASS`) | `Randomness/DeterministicRandom.cs`: `Restore`, `Derive`, `DeriveSeed`, `NextInt`, `NextDouble`, `NextBool` (além de `NextUInt64`, `NextUnitDouble`, `NextSingle`, `Shuffle`) | `EngineSimulationInfrastructureTests`; `FishingEncounterRules`, `FishingMinigame`, `FishingState`, ciclos 28/112 |
| Transações atômicas de contêiner | Engine (`EXISTING/PASS`) | `ContainerTransaction`/`ItemContainer` reutilizados sem API nova | testes existentes; `FishingTransaction.TryConsume/TryGrant/CanGrant` |
| Input contínuo | Engine (`NEW/PASS`) | `Input/HoldInputTracker.cs`: `Update`, `HeldDuration`, `IsHeld/IsHeldFor`, `Sample`, `Reset` | `HoldInputTrackerTracksDurationsPressAndRelease`; `DemoScene._holdInput`, `FishingMinigame.Update` |
| Timestep fixo | Engine (`NEW/PASS`) | `Simulation/FixedStepTimeline.cs`: acumulador em ticks, `Advance`, `CaptureState/RestoreState`, `Reset`, saturação segura | `FixedStepTimeline...`; `FishingMinigame` (16 ms; 1×48 ms = 3×16 ms) |
| Pausa por domínios | Engine (`NEW/PASS`) | `Simulation/SimulationPauseController.cs`: `SetPaused`, `IsPausedFor`, `IsPaused`, `Clear`, `ActiveDomains` | `SimulationPauseControllerKeepsIndependentDomainReasons`; `DemoGame._fishingPause` + `GamePauseDomain.Fishing` |
| Consulta de grade e profundidade | Engine (`NEW/PASS`) | `Maps/TileGridQuery.cs`: `Analyze` (componentes 4-vizinhos, `GridRegion`, `Depth` borda=1) e `CanPlace` (limites/allowed/blocked) | `TileGridQuery...`; `FishingWaterResolver`, `FishingContentValidator` |
| Relógio, save, renderer, UI base | Engine (`EXISTING/NOT NEEDED`) | Mecanismos existentes | suítes existentes; sem API nova |

### Ownership Game

| Capacidade | Dono / classificação | Contrato |
|---|---|---|
| Catálogo e validação de pesca | Game (`NEW`) | `Content/Data/fishing.json` + `Gameplay/Fishing/FishingCatalog.cs`/`FishingContentValidator.cs`: worldSeed, minigame, 5 perfis, 2 regiões, 3 varas, 3 iscas, 2 acessórios, tesouros, covos e 19 espécies; IDs de região com ponto validados; `ContentValidator` valida quando o arquivo existe (fixtures legadas sem o arquivo continuam válidas) |
| Encontro e regras | Game (`NEW`) | `FishingEncounter.cs`/`FishingEncounterRules`: seeds estáveis, `SelectSpecies` estrito sem fallback, mordida, tamanho, qualidade/perfeito, tesouro, loot de covo e seed de covo; `FishingCastRules.cs`: onda de carga 0→1→0 em 2 s, `Máx` >0,99, distância mínima 2 tiles/arredondamento/alcance e tremor determinístico da bóia em passos de 50 ms; `RollRecurringBiteSeconds` (canal `0x56`) para nova mordida após janela expirada |
| Minijogo | Game (`NEW`) | `FishingMinigame.cs`: física determinística, perfis/dificuldade, hold, progresso, perfeito, timeout, tesouro descartado em fuga/timeout, `Result` |
| Água e regiões | Game (`NEW`) | `FishingWaterResolver.cs` sobre `TileGridQuery`: componentes viram regiões por âncora/faixa de células, `Depth` e `CanPlaceCrabPot` em água rasa; `TryResolveFacingCast`/`TryResolveAimedCast`/`TryResolveCastDirection`/`TryResolvePowerCast` resolvem direção por clique/facing e pouso exato na água com a força de carga |
| Estado, covos e persistência | Game (`NEW`) | `FishingState.cs`/`FishingPersistence.cs`: coleção/recordes, equipamento, 64 covos, 8 pendências, estados `Empty/Waiting/Ready`, `AdvanceDay`, validação estrutural e round-trip aditivo |
| Inventário e economia | Game (`EXTEND`) | `ItemCatalog` (8 categorias, `AllowsQuality`, `iconTextureAsset` opcional por item; global `Sprites/Farming/Phase28Icons` preservado), `Inventory`, `FishingTransaction`, `EconomyPricing`/comércio/remessa com peixe de qualidade; `economy.json`/`items.json` 70 itens; `ShippingCategoryCatalog` sem categoria de peixe (pesca em `other`) |
| Integração runtime | Game (`EXTEND`) | `DemoScene` (`FishingPhase {Idle,Casting,Waiting,BiteWindow,Quick,Minigame}`, carga/soltura com `FishingCastRules`, cancelamento na espera, janela de mordida 0,8 s com recorrência, minijogo, coleção, covos, linha/bóia procedural e `!`), `DemoGame` (catálogo, HUD de minijogo apenas, faixa de dica opcional, pausa, save/restore, pending), `DayTransitionRunner` (`AdvanceDay` no candidato), `DemoSaveData.Fishing`, menu/hotbar, `TitleText` (`FishingCastHint`/`FishingCastMax`) |
| Coleção e UI | Game (`NEW/EXTEND`) | Menu `Coleções → Peixes` com descoberta/contagem/maior tamanho/qualidade/região/método, com resumo/linhas abaixo do cabeçalho genérico (sem sobreposição); equipamento por `Espaço`/`Enter` no menu; HUD/minijogo em retângulos/texto existentes; itens de pesca com ícones provisórios originais via `iconTextureAsset`/`FishingIconAtlas` (`FarmingAssets.GetIconTexture/GetIconCell`) em hotbar, inventário/coleção, remessa e HUD/minijogo |
| Atlas provisório e captura | Game (`NEW`, Engine `KEEP`) | `Sprites/Fishing/FishingIcons.png` 128×64 (8×4×16, 30 frames usados, 30–31 vazios, alfa binário, 224 cores, manifesto `provisional`); `FishingIconAtlas`; `DemoGame.Phase30Capture.cs` + `--phase30-capture` com save temporário isolado e 9 PNGs em `docs/phases/30/captures/` (inclui `09-carregamento-lancamento-960x540.png`); `ContentValidator` valida referência e 128×64; Engine não alterada |

Os testes `EngineSimulationInfrastructureTests` vivem no projeto de testes que
referencia Engine e Game, mas exercitam somente tipos da Engine sem referenciar
Game; `FishingCastTests` (8 fatos de potência, distância, tremor, resolução de pouso/
direção e recorrência de mordida), `FishingTests` (layout do atlas, mapeamento dos 30
itens, integridade PNG/manifesto, regras e lançamento), `FishingCoverageTests`,
`FishingCycleSimulationTests` e `FishingBalanceTests` cobrem regras, persistência,
ciclos, balanceamento e arte provisória; `ContentValidatorTests` cobre atlas ausente/
dimensões. A revisão
visual/estética/manual do agente permanece `NOT VERIFIED`; a arte final é
`BLOCKED_OWNER_ASSET` (exclusiva do proprietário); gate E `PARTIAL`; **aceite formal do
proprietário em 26/12/2026 com a tag `phase-30`** e arte provisória preservada.

## Fase 31 — Coleta Silvestre e Ecologia Sazonal (27/12/2026)

Fase implementada e verificada tecnicamente sobre `33dcbb5` (`phase-30`) e **aceita
formalmente pelo proprietário em 27/12/2026**, consolidada em commit local e marcada
com a tag anotada `phase-31`, sem push. Os registros técnicos do agente permanecem
com Gate O `PARTIAL` (percurso físico manual e observação manual do fade `NOT
VERIFIED`) e arte provisória original (`provisional`), não final. Em 28/12/2026 a
Fase 32 — Revisão estrutural e técnica abrangente foi iniciada como revisão contínua
(ver `docs/phases/32/`); Fases 33+ não foram iniciadas à época (a Fase 33 foi executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com tag phase-33). **Revisão pós-aceite em
31/12/2026:** o antigo mapa único foi substituído por **sete mapas ecológicos focados**
(`phase31-2`), com hub `ecologyMeadow` e seis satélites (`ecologyGrove`,
`ecologyNursery`, `ecologyShaded`, `ecologyBramble`, `ecologyBeach`,
`ecologyAmberGlade`); `foraging.json` tem 7 mapas/11 pools/budgets por mapa; árvores
silvestres reutilizam `Sprites/Objects/FarmProps` via `WildTreeAtlas` (frames 0–11 de
`ForagingSprites.png` aposentados em runtime), sem alteração da Engine.

### Matriz de infraestrutura Engine

| Capacidade | Dono / classificação | Arquivos e contrato | Testes Engine-only e call sites |
|---|---|---|---|
| RNG determinístico e streams | Engine (`KEEP`) | `Randomness/DeterministicRandom.cs` (derivação/restauração já existentes) | `EngineSimulationInfrastructureTests`; `ForagingSession` deriva streams por `StableHash` + `DeriveSeed` |
| Transações atômicas de contêiner | Engine (`KEEP`) | `ContainerTransaction`/`ItemContainer` sem API nova | testes existentes; `ForagingTransaction.TryGrant/TryConsume` via `ItemContainer` staging + `Inventory.PublishMenuEdit` |
| Consulta de grade — alcançabilidade e candidatos | Engine (`EXTEND/PASS`) | `Maps/TileGridQuery.cs`: `GridReachability`, `Reachable(width,height,origins,isBlocked)` (BFS 4-vizinhos determinístico) e `SelectCandidates(candidates,width,height,origin,minimumDistance,excluded?,maxCount?)` (filtra limites/distância/exclusão, ordena por distância quadrada e coordenada, limite inclusivo); `Analyze`/`CanPlace` preservados | `TileGridQueryReachabilityTests` (3 casos Engine-only, projeto só Engine); `ForagingSession.CandidateCells`/alcançabilidade e validação de plantio |
| Relógio, scheduler, save JSON, renderer, UI base | Engine (`KEEP`) | Mecanismos existentes; transição diária é `DayTransitionRunner` do Game | suítes existentes; `ForagingSession.AdvanceDay` chamado no candidato clonado antes de gravar/publicar |
| Fade de transição de área | Engine (`KEEP`) | `Rendering/ScreenFade.cs` existente (fases `FadeOut`/`Black`/`FadeIn`, `ReadyToTransition`/`ConsumeTransitionReady`, `BlocksGameplay`) | `ScreenFadeTests` (5 factos); `DemoGame` usa `_areaFade` separado de `_dayFade` para saídas internas automáticas, portas/portais interativos e o contato sul, publicando a cena no preto |

### Ownership Game

| Capacidade | Dono / classificação | Contrato |
|---|---|---|
| Catálogo e validação ecológica | Game (`NEW`) | `Content/Data/foraging.json` v1 + `Gameplay/Foraging/ForagingCatalog.cs`/`ForagingContentValidator.cs`: 19 itens `Forage` + `sap`, 7 mapas (`ecologyMeadow`, `ecologyGrove`, `ecologyNursery`, `ecologyShaded`, `ecologyBramble`, `ecologyBeach`, `ecologyAmberGlade`), 11 pools, 3 arbustos, 3 espécies/22 árvores autoradas, evento `amberBloom`; validação estrita de duplicidade, pesos, quantidades, estações, climas, janelas, árvores, musgo, evento, mapas/zonas e correspondência com itens/economia/atlas; `ContentValidator` valida quando `foraging.json` existe (aditivo) |
| Sessão e ciclo de vida | Game (`NEW`) | `ForagingSession`: `NotSpawned → Spawned → Collected/Expired/RemovedBySeason/RemovedByEvent`, orçamento diário/semanal, máximo ativo, espaçamento, distância do jogador, expiração, `LastProcessedDay` idempotente, determinismo independente da ordem de visita, arbustos persistentes, árvores autoradas/plantadas, musgo, evento, `Restore`/`Clone`/`CaptureState`/`ValidateState`; callbacks de ocupação injetados pelo runtime |
| Persistência | Game (`EXTEND`) | `ForagingSaveData` (v1) aditivo opcional em `DemoSaveData`: `LastProcessedDay`, `Budgets`, `Active`, `Bushes`, `Trees`, `ActiveEvent`; `null` explícito rejeitado; saves 28–30 sem o campo carregam com defaults; árvores autoradas ausentes não são recriadas; arbustos mesclam `LastHarvestDay`; `CurrentContentRevision` permanecia `phase29-2` na Fase 31 (superado por `phase32-1` em 28/12/2026 com a casa compacta), mapa declara `contentRevision: phase31-1` |
| Transação de coleta | Game (`EXTEND`) | `ForagingTransaction` reutiliza `ItemContainer` staging, `ItemCatalogContainerPolicy` e `ContainerTransaction`; inventário cheio ou pilha parcial sem espaço falha sem consumir a fonte |
| Conteúdo/itens/economia | Game (`EXTEND`) | `ItemCategory.Forage` ao final do enum; 19 itens `forage` (maxStack 99, `usageTags`/`futureTags`, ícones frames 0–19) + `sap` (`produce`, ícone 19); `economy.json` 90 itens com `categorySellPercents.forage: 100`; `commerce.json` `farm.store`/`farm.buyer` aceitam `forage`; `ShippingCategoryCatalog` mapeia `sap` → Materiais e `Forage` → Outros; sem duplicar carteira/ledger/venda/remessa |
| Mapa e metadados | Game (`EXTEND`) | `MapAssets` lê `forageZone` (`zoneKind`), `forageBush` (`entityId`, `speciesId`), `forageTree` (`entityId`, `speciesId`, `stage`) e valida sobreposição/limites; sete `.tmj` (Meadow 48×34 hub clearing; Grove 44×32 grove 12 árvores; Nursery 40×30 planting+grove 4 árvores; Shaded 42×32 shaded 6 mistpines; Bramble 44×30 bushes 6 arbustos; Beach 48×34 coast água/ilha; Amber 40×30 event), cada um com `toMeadow` interativo e satélites retornando ao hub; `Farm.tmj` mantém trilha sul `x=60..61`, `y=59..74`, transição de contato `toEcologyMeadow` em (60,74) 2×1, spawn `fromEcologyMeadow` em (60,72) e placa `sign.ecologyTrail` em (59,73); hub tem `toFarm` em (23,32) e ligações para os seis satélites; `MapAssets.SeasonalAsset` cobre `Tilesheets/EcologyTerrain` + `EcologyTerrainSeason1..3` e `Sprites/Objects/FarmProps` + `FarmPropsSeason1..3` |
| Runtime e UI | Game (`EXTEND`) | `DemoGame` carrega/valida o catálogo, cria/restaura `ForagingSession`, injeta na cena, persiste e prepara `DayTransitionRunner` (`Foraging`/`ForagingCatalog`/`ForagingOccupied`); `DemoScene` coleta via `TryCheckAction`/`CollectForageAt`, planta/corta via `ResolveToolImpact`, sincroniza colisão de árvores, desenha forragem/árvores/arbustos/evento, HUD de evento e feedback textual; menu com categoria **Coleta** e localização pt/en; sem botão novo de input. Transições de área (portas, portais e contato sul) passam por `RequestAreaTransition` → `_areaFade` (`ScreenFade`, **KEEP**): validação/bloqueio de estufa antes do fade, fade out 420 ms, publicação da cena no preto, fade in 320 ms, relógio/gameplay/menu/painel bloqueados e input suprimido até soltar; `_dayFade` segue separado e não há sobreposição de transições |
| Atlas e captura | Game (`NEW`, Engine `KEEP`) | `ForagingIconAtlas` (16×16, 8×4, 128×64; 20 frames usados) e `ForagingSpriteAtlas` (32×32, 8×4, 256×128; 32 frames); `WildTreeAtlas` (`Sprites/Objects/FarmProps`, 256×128, frame 48×64; variantes sunwillow 0/ironoak 1/mistpine 2; estágios 0–4 com âncora inferior-central), `FarmingAssets` carrega/valida os atlas; `ContentValidator` valida referências/dimensões; `DemoGame.Phase31Capture.cs` + `--phase31-capture` (15 PNGs nos 7 mapas, save temporário isolado) |

Os testes `Foraging*Tests` cobrem catálogo (incluindo `WildTreeAtlas`), spawn, fontes especiais,
árvores/musgo/evento, inventário, economia, persistência, ciclos 28/112 dias, sete mapas
(incluindo o acesso sul por contato) e balanceamento multi-mapa; `TransitionInteractionTests`
cobre o gatilho sul sem `CheckAction`; `TileGridQueryReachabilityTests` (3 casos) é
Engine-only; `ScreenFadeTests` (5 casos) cobre o fade reutilizado. A arte
provisória original (`provisional`) e o mapa estão documentados em
`docs/phases/31/ECOLOGY_GROVE_MAP.md`, `docs/phases/31/captures/README.md`,
`docs/ART_PRODUCTION.md` e `docs/phases/31/PHASE31_REPORT.md`; a revisão
estética/manual e o aceite permanecem do proprietário.

## Fase 32 — revisão contínua: Corrida automática (28/12/2026)

Ajuste autorizado pelo proprietário dentro da Fase 32 contínua (ver
`docs/phases/32/`), sem encerrar a fase. `PlayerMenuPreferences` em
`Persistence/PlayerMenuPreferences.cs` ganhou `AutoRun` (`init`, default `true`),
fora do construtor posicional para manter o envelope v1 e catálogos antigos de
`title-options.json` válidos com a opção ligada. `Presentation/UI/Title/TitleText.cs` e
`Content/Localization/title-text.json` adicionaram `TitleKey.MenuAutoRun`
(`Corrida automática`/`Auto Run`); `Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs`
incluiu a linha na lista `Options`, no ajuste transacional/persistência, no cache
`_optionValues` e em `RefreshMenuOptions`. `DemoGame.CreateScene` injeta
`() => AutoRunEnabled` em `DemoScene`; `DemoScene.CalculateMoveSpeed` aplica
`running = autoRun != sprintHeld` sobre `RunSpeedMultiplier` e o multiplicador de
energia existente. Os controles exibidos em `Content/Data/settings.json` passaram a
`Shift: correr/andar`.

**Decisão de ownership:** Game (`EXTEND` em persistência/UI/movimento já existentes),
Engine **KEEP** — não há mecanismo genérico novo em input, tempo ou simulação; a
política de preferência e velocidade é específica do jogo. Testes: persistência legada
e round-trip `AutoRun` em `PlayerMenuTests`, fórmula com as quatro combinações e
energia em `PlayerAutoRunTests`, textos pt/en em `TitleIntegrationTests`; suíte
**1.900/1.900** em Debug e Release, `--validate-content` 0/0 e smoke Release isolado
exit 0. Sem alteração de arte, sem commit/tag/push e sem save pessoal tocado.

## Fase 32 — revisão contínua: HUD vertical e leitura no hover (28/12/2026)

A pedido do proprietário, o HUD de estamina/vida deixou as barras horizontais e passou
a usar barras verticais originais desenhadas em código, no passe de UI. `DemoHudLayout`
concentra a geometria: largura 12, gap 2, energia 12×72 à direita (`(464,194,12,72)` em
480×270, base alinhada ao fundo da hotbar, margem direita 4) e vida 12×54 à esquerda
(`(450,212,12,54)`), oculta quando não aplicável; em escala 150% (320×180) ambas sobem
para acima da hotbar (energia `(304,70,12,72)`, vida `(290,88,12,54)`). As molduras em
bisel, placas `E`/`H` 3×5, interior marfim e preenchimento de baixo para cima são
pixels lógicos originais via `DrawRectangle`, sem novo asset. Os limiares de cor e o
feedback de dano/guarda foram preservados; diálogo, menu, prompt de sono e painel
ocultam as barras. `DemoHudLayout.HitTestPlayerMeters` e
`GetPlayerMeterTooltipBounds` posicionam a leitura `atual/máximo`; `DemoPlayerMeterTooltipView`
usa `SpriteRenderer.DrawText` (energia marfim, vida salmão, sombra de 1 px), sem caixa,
à esquerda de todas as barras visíveis e próximo ao topo da barra apontada, limitada à
margem lógica. A leitura some com as barras, não altera o tooltip de item nem consome
cliques. **Ownership:** Game **EXTEND** (`DemoHudLayout`, `DemoPlayerMeterTooltipView`,
`DemoGame`); Engine **KEEP**. Testes: geometria, hit testing, posição e formatação
(`DemoHudLayoutTests`, `DemoPlayerMeterTooltipTests`); suíte **1.907/1.907** em Debug e
Release. A revisão visual/manual do proprietário permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: colapso obrigatório e snapshot opcional (28/12/2026)

A pedido do proprietário, o colapso obrigatório por energia (≤ -15) ou às 26:00 deixou
de ser bloqueado pelo snapshot opcional de `--dev-tools`.
`DeveloperTransitionSnapshotAttempt` e `DemoGame.CaptureDeveloperTransitionSnapshot`
separam captura bem-sucedida, falha recuperável e bloqueio; `DemoGame.TryStartDayTransition`
só bloqueia por snapshot incompleto no sono voluntário (e no avanço explícito do
painel). No colapso obrigatório, a transação canônica única do `DayTransitionRunner`
conclui, desperta às 06:00 do dia seguinte, vende a remessa uma vez, credita o
pagamento e anexa o `ShippingSummary` pendente; o status do painel registra
`Transição canônica concluída; rewind indisponível: ...`, limpando dirty, override
não simulado e checkpoint de clima. `EnergySaveData` continua rejeitando energia ≤ -15;
falhas reais de validação/escrita preservam o retry do colapso e não há mais fade
repetido por falha de snapshot. **Ownership:** Game **EXTEND** (`DemoGame`,
`DemoGame.DeveloperTools`, `DeveloperPanelState`); Engine **KEEP** (`DayTransitionRunner`,
relógio e store existentes). Testes: `DeveloperPanelStateTests` e
`DayTransitionTransactionTests` (`-15f`, `-16.5f`); suíte **1.911/1.911** em Debug e
Release. A confirmação interativa do colapso em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: repetição contínua ao segurar UseTool (28/12/2026)

A pedido do proprietário, segurar o uso da ferramenta (`UseTool`, clique esquerdo ou
`C`) passou a repetir golpes em alvos danificáveis, como no uso contínuo do machado
sobre uma árvore no Stardew Valley. `Gameplay/Tools/ToolUseHold.cs` (Game, NEW) é um
helper puro que lembra item e origem após `StartToolAction`, aceita `MarkImpact` apenas
para impacto repetível e decide `WantsRepeat` quando a timeline terminou, o alvo
continua disponível e o botão permanece pressionado; mouse exige ponteiro não
consumido/layout atual/alvo de cursor, teclado usa o alvo direcional. `DemoScene` arma
o helper no início, marca repetível somente árvore silvestre danificada e recurso com
`Blocks` após sucesso (não quando removido/concluído ou em falhas/sementes/rega/
sprinkler/árvore frutífera), inicia o próximo golpe após a conclusão sem fila ou
mutação dupla e reseta em cancelamento/saída. `ActionInput.Observe` desarma ao soltar
ou trocar o item; modal/foco usam o cancelamento existente.

**Ownership:** Game **EXTEND** (`ToolUseHold` novo + `DemoScene`); Engine **KEEP** —
`AttackTimeline`, `ActionInput`, `MouseInputSource` e a barreira de input existentes
já atendem, sem contrato genérico novo. Testes: `ToolUseHoldTests` (5 fatos puros,
incluindo integração com `ToolActionState` em 475 ms); suíte **1.916/1.916** em Debug
e Release, builds 0/0, `--validate-content` 0/0 e smoke Release isolado rc=0. Sem novo
`Dnnn`, sem alteração de arte/save e sem operação Git mutável. A confirmação manual
do clique/tecla segurados em `./play` permanece `NOT VERIFIED` e a Fase 32 segue aberta.

## Fase 32 — revisão contínua: janela de dicas só sob preferência (28/12/2026)

A pedido do proprietário, a faixa preta de dicas do topo deixou de aparecer durante uso
de ferramenta, coleta, pesca, combate ou avisos quando **Dicas e diagnósticos** está
desligada (padrão interativo). `DemoUiState.ShouldShowHintStrip(bool developerPanelOpen)`
centraliza a regra: `ShowDiagnosticsAndHints && !IsMenuOpen && !IsSleepPromptOpen &&
!developerPanelOpen`. `DemoGame.Draw` usa essa única condição, removendo o antigo
atalho que forçava o desenho por `EssentialFeedback`/aviso de combate; o consumo de
ponteiro pela faixa continua ligado a `headerVisible` (`ShowDiagnosticsAndHints`).
`DemoScene.EssentialFeedback` e o temporizador `_feedbackRemaining` foram removidos;
`_farmingStatusText` continua sendo o texto de `StatusText` quando a faixa está visível.
**Ownership:** Game **EXTEND** (`DemoUiState`, `DemoGame`, `DemoScene`); Engine
**KEEP** (nenhuma alteração em `src/CCChaos.Engine`; renderer/input/fonte existentes
bastam). Teste:
`DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`;
suíte **1.917/1.917** em Debug e Release, `--validate-content` 0/0 e smoke Release
isolado rc=0. Sem novo `Dnnn` (correção local do Game; D107 segue único registro da
Fase 32). A confirmação visual/manual em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: hotbar dinâmica, Lock Toolbar e HUD superior (28/12/2026)

A hotbar deixou de ser apenas estática na base do HUD. `Presentation/UI/DemoHotbarPlacement.cs`
(Game) concentra a política pura: `ShouldRaise(playerBounds, baseHotbarBounds,
lockToolbar, currentlyRaised)` sobe a barra quando o personagem alcança a base e usa
histerese `ReleaseMargin = 2` para baixar só depois de se afastar; `Opacity` reduz
progressivamente até `LockedMinimumOpacity = 0.35` quando `LockToolbar` está ativa e o
personagem se sobrepõe à barra; `RaisedBounds` conserva coluna, largura e altura da
barra base e usa `y = 4` (480×270) sem HUD superior ou `GetHeaderBounds(...).Bottom + 4`
quando dicas/cabeçalho estão visíveis; `TopHudOffsetY` devolve 15 em 480×270 apenas
quando a barra elevada ocupa o topo, para deslocar calendário/relógio e ouro.
`DemoUiState` mantém `HotbarBounds`/`HotbarLayout` dinâmicos (`IsHotbarRaised`,
`HotbarOpacity`, `TopHudOffsetY`, `UpdateHotbarPlacement`, cache do layout elevado e
reset em `ApplyLayout`); `DemoGame.Update` calcula os bounds lógicos do personagem via
`Camera.WorldToInternal`/`PlayerSize` (`16×16` exposto por `DemoScene`) e
`UiScale.ToLogical` antes do hover/seleção/clique. `DemoUiPointer.IsConsumedByUi`
recebe o `hotbarBounds` atual; `DemoHotbarView` aplica a opacidade sem alocação a cores e
ícones; `DemoScene` expõe `PlayerSize`; `DrawFishingHud` evita a barra elevada;
`GetPlayerGoldBounds` aceita deslocamento vertical e `DrawCalendarText`/`DrawEconomyHud`
aplicam `TopHudOffsetY` em conjunto. A preferência `PlayerMenuPreferences.LockToolbar`
(default `false`, `init` fora do construtor posicional) preserva `title-options.json`
legado; `TitleKey.MenuLockToolbar` (`Travar barra de ferramentas`/`Lock Toolbar`) entra
nas Opções após `MenuAutoRun`. Engine **KEEP** (`SlotGridLayout`, `UiScaleTransform`,
`Camera2D` existentes). Testes em `DemoHotbarPlacementTests`, `DemoUiStateTests`,
`DemoUiPointerTests`, `PlayerMenuTests` e `TitleIntegrationTests`; suíte
**1.930/1.930** em Debug e Release, `--validate-content` 0/0 e smoke Release isolado
rc=0. Sem novo `Dnnn`; confirmação visual/manual em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: cartão superior do HUD (28/12/2026)

A pedido do proprietário, o HUD superior direito (data/estação/ano, horário, clima e
ouro) deixou de ser texto branco sobre duas faixas pretas e passou a um cartão compacto
original ligado ao HUD de Stardew Valley apenas por função e legibilidade. A arte nova é
provisória original (`Content/Sprites/UI/HudCard.png`, 128×32, 8×2 células 16×16, 10
frames usados de clima/estações/moeda, 20 cores opacas, alfa binário), registrada em
`docs/ART_PRODUCTION.md` com SHA-256 e previews; a moldura, o papel, os medalhões e o
rodapé são desenhados em código (`renderer.DrawRectangle`), sem PNG de moldura.

`Presentation/UI/HudCardAtlas.cs` (Game) é o contrato estático do atlas
(`TextureAsset`, `TextureWidth=128`, `TextureHeight=32`, `CellSize=16`, `Columns=8`,
`Rows=2`, `FrameCount=16`, frames `Sunny..Coin`, `Cell(int)`, `WeatherFrame(WeatherKind)`,
`SeasonFrame(int)`). `Presentation/UI/DemoHudCardView.cs` (Game) desenha o cartão em
`Rectangle` de largura dinâmica: painel principal de 30 px (data em `x+28,y+4`, divisor
em `y+14`, horário em `x+28,y+16`, medalhão de estação 20×20 em `x+5,y+5` e caixa de
clima 20×20 em `x+width-25,y+5`) e rodapé de 18 px (moeda 16×16 em `x+4,y+31` e ouro
alinhado à direita). `DemoHudLayout` fixa `HudCardMinWidth=148`,
`HudCardMainHeight=30`, `HudCardFooterHeight=18`, `HudCardHeight=48` e calcula
`GetHudCardBounds(dateTextWidth, goldTextWidth, offsetY = 0)` (largura mínima 148 ou a
necessidade de data/ouro; topo `HeaderTop + offsetY`; borda direita
`LogicalSize.X - EdgeMargin`; se o cartão cruza `PlayerHealthBounds`/`PlayerEnergyBounds`,
recua para `min(health.Left, energy.Left) - 2 - width`; rejeita largura negativa e
posição fora da tela). Em 480×270 o cartão padrão fica em `(328,21,148,48)`; em 150%
com offset 17 fica em `(140,38,148,48)`. `DemoHotbarPlacement.TopHudOffsetY` passou a
usar a altura do cartão: `17` em 480×270 quando a hotbar elevada ocupa o topo (antes
15), `0` sem hotbar elevada ou quando ela fica abaixo do cartão.

`DemoGame.DrawHudCard` mede data e ouro com `_font.MeasureString`, obtém o retângulo e
chama `DemoHudCardView.Draw` com `HudCardAtlas.SeasonFrame(_calendarSeason)`,
`HudCardAtlas.WeatherFrame(_weather.Today)` e `_hudCardAtlas`, somente quando
`!IsMenuOpen && !_developerPanel.IsOpen`. `RefreshCalendarText` mantém a data via
`GameCalendar.FormatDate`, o horário via `GameCalendar.DisplayBlockText` e a estação via
`GameDate.FromDayIndex(day).SeasonIndex`; `RefreshEconomyHud` continua formatando o
ouro com `EconomyHudFormat`. `calendarFormat`/`dateFormat` permanecem no contrato de
`settings.json`, `DemoConfiguration` e `GameCalendar` (e nos testes), embora o cartão
desenhe data e hora em campos separados. `DemoGame.PlayerMenu` carrega e valida
`_hudCardAtlas` (128×32) em `LoadPlayerMenu`. `Content.mgcb`,
`Content/Manifests/assets.json` (`sprite.ui.hudcard`, `provisional`, `runtime`) e
`ContentValidator` (`AssetUsage.HudCard` + dimensão 128×32) acompanham o asset.
`DrawCalendarText`, `DrawEconomyHud`, `GetPlayerGoldBounds` e as constantes antigas
(`WeatherIconSize`, `GoldGapY`, `GoldPaddingX/Y`) foram removidos; `DemoUiPointer`/
`DemoUiPointerTests` não foram alterados (o cartão não consome ponteiro).

**Ownership:** Game **EXTEND** (`DemoHudLayout`, `DemoHudCardView`, `HudCardAtlas`,
`DemoHotbarPlacement`, `DemoGame`, `DemoGame.Commerce`, `DemoGame.PlayerMenu`,
`DemoGame.Title`, `ContentValidator`, manifesto/`Content.mgcb` e testes); Engine
**KEEP** — `SpriteRenderer` (`DrawRectangle`/`DrawSprite`/`DrawText`), `SpriteFont` e a
escala lógica existentes já bastavam, sem alteração em `src/CCChaos.Engine`. Sem novo
`Dnnn` (D107 permanece o único registro da Fase 32). Testes: `HudCardAtlasTests` (3
fatos), `DemoHudLayoutTests` (cartão padrão/dinâmico, recuo e rejeições),
`DemoHotbarPlacementTests` (offset 17 e encaixe), `DemoUiStateTests` (offset 17) e
`ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`; suíte
**1.940/1.940** em Debug e Release, builds 0/0, `--validate-content` 0/0, captura
Release isolada de 12 PNGs com rc=0 e smoke Release isolado rc=0 (`189 updates, 180
frames`, descarte 0/0/0, iluminação 0). Evidências e previews em `docs/phases/32/art/`.
A revisão visual/manual e a aprovação estética permanecem `NOT VERIFIED`; Fase 32
aberta e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: itens do inventário no chão (29/12/2026)

O comportamento de largar itens do inventário pertence a `CCChaos.Game`:
`World/DroppedItemCollection.cs` (NEW) mantém `DroppedItem` por área com identidade
(`dropped.N`), item, quantidade, qualidade, posição em pixels, idade transitória,
`PickupArmed` e `FullNoticeShown`. `Add`/`Remove`/`Advance`/`CollectNear` concentram o
ciclo de vida; `TryChooseDropTile` escolhe deterministicamente uma célula livre
priorizando a direção do jogador (16 deslocamentos, começando à frente e com fallbacks
laterais/traseiros/diagonais) e recebe o predicado de bloqueio do Game, que considera
colisão estática e tiles já ocupados por itens largados via `OccupiesTile`.
`CollectNear` usa atraso de 0,35 s e raio de 11 px, coleta no máximo uma pilha por
chamada, preserva a qualidade via `Inventory.Add`, deixa o resto no chão em capacidade
parcial e só recolhe uma pilha largada dentro do raio depois que o jogador se afasta
(`PickupArmed`). `Restore`/`ValidateSaveStructure` validam o campo aditivo opcional
`DroppedItems` (IDs únicos, área existente, limites do mapa, quantidade/qualidade e
rejeição de item desconhecido, mochila ou item de slot único).

`Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs` integra a soltura fora do menu:
após `ReleaseSlot` não consumir o destino, `PlayerMenuLayout.IsOutsideMenu(cursor)`
(ponteiro nulo também conta como fora) dispara `TryTakeHeldForDrop`, remove a pilha do
slot por `InventoryEdit` e chama `DemoScene.SpawnDroppedItem`; itens de slot único e
mochilas ficam protegidos no cursor. `DemoGame.PlayerMenu`/`DemoGame` mantêm a coleção
e o save (`DemoSaveData.DroppedItems`, ausente em saves antigos); `DemoScene` atualiza,
coleta, ordena por profundidade (`dropped.Y + VisualSize/2`, ID) e desenha o ícone em
8×8 com sombra e salto de 0,30 s usando a textura/célula do item ou `FarmAtlas`.
**Engine KEEP:** `MouseInputSource`, `SlotGridLayout`, câmera, colisão e `DepthSort`
existentes bastaram; a coleção é política de gameplay/inventário/save específica do
jogo, não um mecanismo genérico. Sem novo `Dnnn` (D107 permanece o único da Fase 32).

## Fase 32 — revisão contínua: notificações de item recebido no HUD (29/12/2026)

As notificações de item recebido são política de apresentação do jogo, não um
mecanismo genérico da Engine. `Presentation/UI/PickupNoticeFeed.cs` (Game) modela o
`HUDMessage`/`ForItemGained` do Stardew Valley 1.6: `PickupNotice` guarda `ItemId`,
`DisplayName`, quantidade, `QuantityText`, `TimeLeftMs` e `Transparency`, com
`PopScale` de entrada (`1 + max(0, (TimeLeftMs - 3000) / 900)`) e `Merge` que soma a
quantidade e reinicia os 3,5 s e a opacidade; `PickupNoticeFeed.Add` valida item/nome
não vazios e quantidade positiva, mescla pelo mesmo `ItemId` na posição existente ou
acrescenta ao final, `Update(TimeSpan)` desconta o tempo e aplica fade de 0,02 por
atualização depois de expirar (removendo em transparência negativa), e `Clear` limpa a
fila antes de nova sessão/restauração.

`Presentation/UI/DemoPickupNoticeView.cs` (Game) desenha as mensagens mais novas na
linha 0 (base), com as antigas empilhadas para cima, usando somente
`SpriteRenderer.DrawRectangle`/`DrawSprite`/`DrawText`, a fonte do HUD e os ícones já
resolvidos por `FarmingAssets` (`IconFrame`, `AtlasFrame` ou inicial). A caixa tem 24 px
lógicos de altura e até `PickupNoticeMaxTextWidth` para o nome com elipse em buffer
reutilizável; a quantidade só aparece quando maior que 1. `DemoHudLayout` fornece
`PickupNoticeHeight=24`, `PickupNoticeGap=4`, `PickupNoticeStackStep=28`,
`PickupNoticeIconWidth=26`, `PickupNoticeTextOffsetX=30`,
`PickupNoticeRightPadding=6`, `PickupNoticeMinimumWidth=36`,
`PickupNoticeBottom` (acima da hotbar), `PickupNoticeTopLimit` (abaixo do cabeçalho
com diagnósticos), `VisiblePickupNoticeCount`, `PickupNoticeMaxWidth` (sem invadir as
barras do jogador) e `GetPickupNoticeBounds(row, width)`. Em 480×270 a base fica em
`y=208`, cabem 4 linhas e a largura máxima é 442; em 150% cabe 1 linha e a largura
máxima é 282. O excedente antigo permanece na fila.

`SceneEffects` deixou de receber textos de coleta e `Pickup(Vector2)` apenas dispara a
explosão de faíscas; `DemoScene` recebe o callback opcional `itemGained` e notifica
todas as aquisições reais (arena, itens no chão, pesca/covos, coleta silvestre, corte
de árvore, colheita, recompensas de recursos e remoção de objetos/árvores), nunca
reembolsos de falha. `ResourceActionExecutor` expõe `ResourceActionResult.Reward`
somente quando a mutação foi aplicada. `DemoGame` resolve o nome de exibição em
`OnItemGained`, atualiza o feed a cada frame (inclusive sob modais), desenha as
notificações no bloco jogável fora de menu/diálogo/painel de desenvolvedor e limpa a
fila ao iniciar, restaurar ou descartar a sessão.

**Ownership:** Game **EXTEND** (`PickupNoticeFeed`, `DemoPickupNoticeView`,
`DemoHudLayout`, `SceneEffects`, `ResourceActionExecutor`, `DemoScene`, `DemoGame`,
`DemoGame.Title` e testes); Engine **KEEP** — `SpriteRenderer`, `SpriteFont`, UI modal
e escala lógica existentes já atendiam, sem alteração em `src/CCChaos.Engine`. Sem novo
`Dnnn` (D107 permanece o único da Fase 32). Testes: `PickupNoticeTests` (5),
`DemoHudLayoutTests` (geometria e teoria de 16 escalas) e `AtmosphereTests` (contrato de
`SceneEffects`); suíte **2.007/2.007** em Debug e Release, builds 0/0,
`--validate-content` 0/0, smoke Release isolado rc=0 (`240 updates, 180 frames`,
descarte 0/0/0, iluminação 0). A revisão visual/manual em `./play` permanece
`NOT VERIFIED`; Fase 32 aberta e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: ocupação de tiles por itens largados e texto nítido das notificações (29/12/2026)

`DroppedItemCollection` (Game) ganhou `OccupiesTile(string areaId, int
tileX, int tileY, int tileSize)`: valida área não vazia e `tileSize` positivo, consulta
somente os itens daquela área e responde verdadeiro quando algum item tem centro no
intervalo `[tileX*tileSize, (tileX+1)*tileSize)` × `[tileY*tileSize, (tileY+1)*tileSize)`.
`DemoScene.TryFindDropTile` passa a rejeitar tanto tiles sólidos (`_collisionGrid.IsSolid`)
quanto tiles ocupados por item largado, garantindo que quedas sucessivas no mesmo lugar
usem deslocamentos determinísticos distintos em vez de empilharem os sprites 8×8 no
mesmo ponto. Itens largados continuam não sendo obstáculos de colisão e o save aditivo
`DroppedItems` não mudou.

`DemoPickupNoticeView` (Game) desenha o `DisplayName` das notificações uma única vez
com `DrawText` em tinta escura (`Ink`) sobre o papel, sem a segunda chamada deslocada
que produzia aparência de letras duplicadas/sombra estranha; o fallback de inicial e a
quantidade já eram desenhados uma vez só. A geometria, a fila e o fade de
`PickupNoticeFeed` permanecem inalterados.

**Ownership:** Game **EXTEND** (`DroppedItemCollection`, `DemoScene`,
`DemoPickupNoticeView`, `DroppedItemTests`); Engine **KEEP** — colisão, renderer e
fonte existentes já bastavam, sem alteração em `src/CCChaos.Engine`. Sem novo asset e
sem novo `Dnnn` (D107 mantido). Testes: `DroppedItemTests` ganhou
`DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems`; suíte **2.008/2.008** em
Debug e Release, builds 0/0, `--validate-content` 0/0, smoke Release isolado rc=0
(`217 updates, 180 frames`, descarte 0/0/0, iluminação 0), `git diff --check` limpo.
Revisão visual/manual em `./play` permanece `NOT VERIFIED`; Fase 32 aberta e Fases
33+ não iniciadas.

## Fase 32 — borda natural da Fazenda (29/12/2026)

`Content/Maps/Farm.tmj` teve **407 tiles de pedra** (`gid` 33/34, terreno `stone`) das
duas primeiras linhas (`y=0..1`) e três primeiras colunas (`x=0..2`) substituídos por
grama natural determinística (`gid` 1–6, mesma fórmula `1 + (x*7 + y*11) % 6` do
gerador da Fase 25). Não restou tile `stone` no mapa; as demais camadas, objetos,
colisões autoradas, contagens de água, árvores, rochas, casa, estufa, trilhas e locais
foram preservados, assim como `contentRevision` (`phase29-2`) e o formato de save. As
bordas continuam intransponíveis para fora da grade (`DynamicObstacleGrid`/
`TileCollision` tratam coordenadas externas como sólidas), enquanto internamente a
grama é caminhável, farmável e escarificável até o limite. **Ownership:** Engine
**KEEP** (`DynamicObstacleGrid`, `TileCollision` e o leitor Tiled existentes bastavam);
Game **EXTEND** (mapa e testes). Testes: `FarmMapBorderIsNaturalGrassWithoutStoneTiles`
em `FarmMapTests` (varre o mapa sem `stone`, valida grama nas bordas e colisão externa)
e expectativa de `(0,0)` atualizada em `TerrainSemanticsTests`; suíte
**1.941/1.941** em Debug e Release, `--validate-content` 0/0 e smoke Release isolado
`--frames 180` rc=0. Sem arte nova, asset novo, migração ou novo `Dnnn`; revisão
visual/manual `NOT VERIFIED`.
