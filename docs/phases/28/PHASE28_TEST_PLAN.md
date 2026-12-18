# Fase 28 — Plano de testes

Data do lote final: 18/12/2026. Branch `main`, HEAD `fb2171a` mais o trabalho não
commitado da Fase 28. A Fase 28 permanece **aberta e não aceita**; a Fase 29 não foi
iniciada. Este plano cobre o núcleo já implementado (qualidade, fertilizantes,
aspersores, árvores frutíferas, estufa, sazonalidade, save e conteúdo), o ajuste de
teste anterior (baú, itens de teste e portas com `requiresInteraction`), as correções
dos bugs reportados e o lote final de pendências: gate da estufa, virada
sazonal de culturas e fertilizantes, evidência de árvores na estufa, assets provisórios,
organização de `Content/` e capturas reais, além do refinamento visual autorizado de
baú, casa e cama em `Props.png` (18/12/2026).

O objetivo é separar o que cada camada de teste realmente prova. Testes puros e
headless não provam runtime gráfico, input físico, aparência nem aceite estético;
smoke e perfil não substituem inspeção manual nem benchmark.

## Ajuste do proprietário — posição e acesso à estufa (18/12/2026)

A estufa foi movida para `x73..79,y6..11` na Fazenda (7×6 tiles, 112×96 px),
imediatamente à esquerda/oeste da casa, seguindo a Standard Farm de Stardew Valley. A
camada `FarmGreenhouse` tem 42 tiles (`FeetY=192`), `Obstacles` tem 83 células sólidas
(42 anteriores + 41 da estufa, vão livre em `(76,11)`), o local antigo `x85..91,y13..18`
ficou livre e três árvores de `resources.json` foram realocadas (`FarmTree10`,
`FarmTree24`, `FarmTree17`; 82 instâncias preservadas). Os portais `toGreenhouse` em
`(76,11)` 16×16 (`Farm.tmj`) e `toFarm` em `(9..10,14)` 32×16 (`Greenhouse.tmj`) exigem
`CheckAction` (`requiresInteraction=true`), sem disparo por contato; o spawn externo é
`greenhouseDoor` em `(76,14)`.

`GreenhouseState.Default` agora é `Restored`, `FromLegacySave()` retorna restaurado e
`FromNormalPlaySave()` promove qualquer save normal (inclusive `Unrestored` persistido)
a `Restored`; `CreateUnrestored()`/`FromSaveData()` permanecem fixtures técnicas do gate
`GreenhouseRules.CanEnterInterior` (portal, F3 e plantio). O cenário 7 da captura virou
`07-greenhouse-accessible-farm.png` (`Default` restaurado, estufa à esquerda da casa,
porta por `CheckAction`). O ponto de entrada continua sendo `Greenhouse/start` em
`(160,208)` e a saída interna permanece em `(9..10,14)` 32×16 (`144,224`). A Engine
ficou **KEEP** sem alteração de fonte neste ajuste; a política de posição, portas, estado
normal e fixtures é do Game.

| Evidência do ajuste | Resultado |
|---|---|
| Build Debug / Release | PASS — 0 avisos / 0 erros |
| Testes Debug / Release | PASS — **1.433/1.433** em cada configuração, 0 falhas/skips |
| `--validate-content` Release | PASS — 0 erros, 0 avisos |
| Smoke Release isolado (180 frames) | PASS — exit 0, **187 updates / 180 frames**, descarte limpo, save temporário |
| Captura Release (`--phase28-capture`) | PASS (runtime) — exit 0, **57 updates / 15 frames**, 15 PNGs 480×270 RGBA opacos, save temporário isolado |
| Revisão visual/input/sandbox do proprietário | NOT VERIFIED |
| Arte autoral final | `BLOCKED_OWNER_ASSET` |
| Fase 28 / Fase 29 | PARTIAL e não aceita / não iniciada |

## Refinamento visual autorizado — baú, casa e cama (18/12/2026)

A pedido explícito do proprietário, o agente refinou visualmente apenas os recortes de
baú `(48,16,16,16)`, casa `(64,0,96,112)` e cama `(16,0,48,16)` em
`Content/Sprites/Objects/Props.png`, preservando dimensões, crops de `props.json` e
todos os demais recortes byte a byte (alfa global somente 0/255). Nenhum código, mapa,
JSON ou manifesto foi editado; `sprite.objects.props` segue `owner-authored`, e a
exceção pontual está registrada em `docs/ART_PRODUCTION.md`. A aprovação estética
continua exclusiva do proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

| Verificação pós-refinamento | Resultado |
|---|---|
| Build Debug / Release | PASS — 0 avisos / 0 erros; MGCB recompilou `Props.xnb` |
| Testes Debug / Release | PASS — **1.433/1.433** em cada configuração, 0 falhas/skips |
| `--validate-content` Release | PASS — 0 erros, 0 avisos |
| Smoke Release isolado (180 frames) | PASS — exit 0, descarte limpo, `3.589 updates / 180 frames` sob throttling de ambiente (contagem não é benchmark de FPS) |
| Captura Release (`--phase28-capture`, diretório vazio) | PASS (runtime) — exit 0, **58 updates / 15 frames**, 15 PNGs 480×270 RGBA opacos, save temporário isolado; cenário 07 com casa/baú refinados |
| Cama em runtime | NÃO CAPTURADA — verificada por preview de atlas, dimensões/alfa e testes de conteúdo |
| Revisão visual do proprietário / arte final | `OWNER_VISUAL_REVIEW = NOT VERIFIED` / `BLOCKED_OWNER_ASSET` |

Os demais cenários de captura não mudaram de pixels, exceto o texto de FPS nos cenários
01/02. A Engine não foi alterada (**KEEP**); a Fase 28 permanece **PARTIAL e não
aceita** e a Fase 29 não foi iniciada.

## Lote final — evidência observada (18/12/2026)

| Camada | Status | Evidência |
|---|---|---|
| Build Debug | PASS | `CCChaos.sln`, 0 avisos / 0 erros |
| Testes Debug | PASS | **1.433/1.433**, 0 falhas, 0 skips |
| Build Release | PASS | `CCChaos.sln`, 0 avisos / 0 erros |
| Testes Release | PASS | **1.433/1.433**, 0 falhas, 0 skips |
| Conteúdo | PASS | `--validate-content` Release: 0 erros, 0 avisos |
| Smoke gráfico isolado | PASS | 180 frames, exit 0, **187 updates / 180 frames** no ajuste da estufa (pós-refinamento de `Props.png`: 3.589 updates / 180 frames sob throttling, exit 0 e descarte limpo; contagem não é benchmark), cenas/texturas/entidades 0/0/0, `drawAllocated=0` no trecho estável; save temporário isolado |
| Capturas da Fase 28 | PASS (runtime) | `--phase28-capture` Release, 15 PNGs 480×270 RGBA, **57 updates / 15 frames** no ajuste da estufa e **58 updates / 15 frames** após refinamento de `Props.png`, save temporário isolado; cenário 7 `07-greenhouse-accessible-farm.png` |
| Gate da estufa | PASS (técnico) | `GreenhouseDomainTests` (`Default`/`FromNormalPlaySave` restaurados; `CreateUnrestored`/`FromSaveData` estritos), `GreenhouseMapTests`, `TransitionInteractionTests`, capturas 07–10; jogo novo/save normal `Restored`, portas interativas `CheckAction` |
| Virada sazonal de culturas | PASS (domínio) | `SeasonalCropTests`: quatro transições, morte externa, cultura madura, multiestação, estufa, save/idempotência |
| Fertilizante sazonal | PASS (domínio) | `SeasonalCropTests`, `FertilizerDomainTests`, capturas 11–14 |
| Árvores na estufa | PASS periférico; centro NOT VERIFIED | `FruitTreePlantingTests`, `GreenhouseDomainTests`, captura 15; 8 slots não sobrepostos |
| Assets/manifesto | PASS (provisório) | 46 entradas, 42 owner-authored + 4 provisional; `ContentStructureTests`; refinamento de baú/casa/cama em `Props.png` sob autorização explícita preservou dimensões, crops e demais recortes (manifesto inalterado; estética `NOT VERIFIED`) |
| Revisão visual/input do proprietário | NOT VERIFIED | nenhuma inspeção manual foi executada pelo agente |
| Arte final | BLOCKED_OWNER_ASSET | PNGs provisórios; nenhuma arte autoral final foi criada/alterada |
| Perfil de 1.800 frames | NÃO REPETIDO | modo de captura é opt-in e fora do caminho normal; baseline anterior preservada, sem alegar 60 FPS |
| Benchmark de escala | NOT VERIFIED | sem milhares de aspersores/árvores |

### Comandos do lote final

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"

dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --frames 180 --save-directory "$(mktemp -d /tmp/opencode/f28-smoke.XXXXXX)"

# O diretório precisa estar ausente ou vazio; a captura usa save temporário isolado.
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --phase28-capture /caminho/absoluto/phase28-owner-review
```

O modo de captura recusa `--personal`, `--dev-tools`, saves/perfis, título, combate,
temporada e outros modos scripted conflitantes; recusa arquivo ou diretório não vazio e
grava cada PNG com `FileMode.CreateNew`. As fixtures (inventários restaurados, tiles,
árvores, relógio e perfil fixo `Produtor/Fazenda/Frutas`) são isoladas no processo e
documentadas em `artifacts/phase28-owner-review/README.md`. As capturas não provam
aceite visual nem input físico.

### Limites deste lote

- A captura 09 mostra a falha real de plantio em estufa `Unrestored`; a captura 10
  mostra o plantio real aceito em estufa `Restored`.
- Não há sprite dedicado de fertilizante no solo; as capturas 13/14 anotam o estado
  real de `FarmTileState` sobre os tiles de runtime.
- O plantio no centro da estufa não foi provado; a captura 15 usa somente 8 slots
  periféricos não sobrepostos. A regra global de 18 árvores não foi criada.
- A inspeção visual/input/sandbox, a arte final e o aceite da fase são do proprietário
  e permanecem `NOT VERIFIED`/`BLOCKED_OWNER_ASSET`.
- O skip de aspersores em `RebuildStaticDrawItems` foi verificado pela captura 03 em
  runtime; não há teste unitário específico desse caminho.

---

> As seções 1–9 abaixo preservam o plano histórico do lote anterior
> (HEAD `7136316`). Onde houver divergência de contagem, status ou comando,
> prevalece a seção do lote final acima.

## 1. Evidência já observada neste lote

| Camada | Status | Evidência |
|---|---|---|
| Build Debug | PASS | `CCChaos.sln` com 0 avisos / 0 erros |
| Testes Debug | PASS | **1.424/1.424**, 0 falhas, 0 skips (inclui 4 regressões de `DeveloperDateOverrideTests`) |
| Build Release | PASS | `CCChaos.sln` com 0 avisos / 0 erros |
| Testes Release | PASS | **1.424/1.424**, 0 falhas, 0 skips |
| Conteúdo | PASS | `--validate-content` Release: 0 erros, 0 avisos |
| Smoke gráfico isolado | PASS | 180 frames, exit 0, `214 updates / 180 frames`, descarte limpo (cenas/texturas/entidades 0/0/0), `drawAllocated=0` no trecho estável; save em `/tmp/opencode/fix-smoke` |
| Clique X11 real pós-correção da devtools | NOT VERIFIED | tentativas no mutter/Wayland não entregaram o clique ao painel; handler equivalente e transação diária exercitados programaticamente sem exceção |
| Sandbox `--dev-tools` | NOT VERIFIED | não executado neste ajuste; roteiro abaixo |
| Inspeção manual de input/UI | NOT VERIFIED | não executada pelo agente; roteiro abaixo |
| Arte final / estética | BLOCKED_OWNER_ASSET | PNGs provisórios preservados; aprovação é do proprietário |
| Perfil de 1.800 frames | PARTIAL | execução anterior pós-integração terminou com exit 0 e descarte limpo, mas sofreu throttling (~1 FPS em três cenários); não foi reexecutado após o ajuste de baú/portas e não é benchmark de 60 FPS |
| Benchmark de escala | NOT VERIFIED | sem milhares de aspersores/árvores |

Nomes de status usados neste plano e no relatório: `PASS`, `PARTIAL`,
`NOT VERIFIED`, `BLOCKED_OWNER_ASSET`, `FAIL`.

## 2. Camadas e comandos

Usar o SDK em `~/.local/share/ccchaos/dotnet` e sempre um save temporário isolado em
`/tmp/opencode`. Nunca usar save pessoal nem executar provas gráficas concorrentes na
máquina histórica.

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"

dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --frames 180 --save-directory "$(mktemp -d /tmp/opencode/f28-smoke.XXXXXX)"
```

### 2.1 Domínio puro, conteúdo e integração headless

A suíte atual não instancia `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`.
Portanto, o comportamento de cena é coberto por classes puras extraídas do Game
(`TransitionInteraction`, `Phase28TestChest`, `MapAssets`), por integração de domínio e
save, e complementado por smoke/manual.

| Sistema | Testes representativos | O que deve provar |
|---|---|---|
| Qualidade de colheita | `CropQualityPolicyTests`, `CropQualityInventoryTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests` | ordem/fórmula do roll, RNG determinístico por área/tile/dia/fase, qualidade na identidade do slot, não fusão de qualidades, save/baú/hotbar |
| Nove fertilizantes | `FertilizerDomainTests`, `FarmingDomainTests`, `FarmingIntegrationTests`, `SeasonalCropTests` | catálogo, um por tile, janelas, Speed-Gro por fase efetiva, retenção 33/66/100%, consumo/rejeição, remoção sazonal |
| Três aspersores | `SprinklerDomainTests`, `DayTransitionTransactionTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests` | raios 4/8/24 sem centro, irrigação diária idempotente após `PrepareFarming` e antes da chuva, colocação/remoção contextual, persistência em `WorldState` |
| Árvores frutíferas | `FruitTreeDomainTests`, `FruitTreeCollectionDomainTests`, `FruitTreePlantingTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests`, `SeasonalCropTests` | 8 espécies, 16 itens, 3×3, estágios/produção/qualidade, coleta, machado em estágio 1 devolve só muda, save global e `LastAdvancedDay` idempotente, 18 posições periféricas na estufa; plantio real em solo não arado/estufa e gate `UseTool` |
| Estufa | `GreenhouseDomainTests`, `GreenhouseMapTests`, `SaveCompatibilityIntegrationTests`, `ContentStructureTests` | 120 tiles 12×10, regras protegidas, mapa 20×16, estrutura 7×6 em `x73..79,y6..11` a oeste da casa, portas interativas `CheckAction` em `(76,11)`/`(9..10,14)`, `Default`/`FromNormalPlaySave` restaurados, `CreateUnrestored`/`FromSaveData` gate técnico estrito, sandbox idempotente, conservação de cultura/fertilizante |
| Sazonalidade e picareta | `SeasonalCropTests`, `FarmingDomainTests` | morte externa (`IsDead=true`), remoção de fertilizante, sobrevivência de madura em estação permitida, picareta remove planta morta/reseta solo vazio, estufa preserva |
| Save e migração | `DemoSaveDataTests`, `DemoSaveValidationTests`, `SaveMigrationTests`, `SaveCompatibilityIntegrationTests`, `FarmingPersistenceTests`, `ChestTests`, `PlayerMenuTests` | round-trip de qualidade/fertilizante/estufa/árvores/baú, saves legados válidos, rejeição de candidato inválido, baú de 36 slots, cursor transacional e acúmulo de clique direito até `MaxStack` |
| Conteúdo, atlas e mapas | `FarmingContentTests`, `ContentStructureTests`, `ContentValidatorTests`, `ContentValidationCommandTests`, `FarmMapTests`, `GreenhouseMapTests` | 40 itens e ícones, atlas provisórios 128×64/128×384, manifesto, mapas/Farmland, links recíprocos, spawns, colisão, `requiresInteraction` |
| Ajuste baú/portas | `ChestTests`, `TransitionInteractionTests`, `FarmMapTests`, `ContentStructureTests`, `BedInteractionTests` | baú externo em `(84,12)` sólido e ausente da casa, IDs preservados, 28 itens semeados cabendo em 36 slots, semente não reaplicada em save legado/restaurado, portas da casa (`toFarmhouse`/`toFarm`) e da estufa (`toGreenhouse` em `(76,11)` 16×16 e `toFarm` em `(9..10,14)` 32×16) exigem `CheckAction`, hitbox da fazenda 32×16 na linha 12, portais sem a flag continuam automáticos, cama continua interativa |

Critérios de sucesso: 0 falhas, 0 skips, builds sem avisos e `--validate-content` com 0
erros/0 avisos. Um teste de domínio não prova que o binding físico `X`/clique direito
ou o desenho da porta funcionam; isso pertence ao roteiro manual.

### 2.2 Smoke gráfico isolado

Executar o comando `--frames 180` com diretório temporário novo. Critérios:

- exit code 0 e encerramento normal;
- nenhuma exceção de carregamento de mapa, prop, baú ou texto;
- recursos de cena após descarte: cenas/texturas/entidades 0/0/0 e iluminação 0;
- sem regressão de alocação no draw no trecho estável (`drawAllocated=0`);
- registrar contagens de updates/frames e o diretório do save.

O smoke carrega a Fazenda (novo jogo) e valida a inicialização do mapa/baú, mas não
abre o baú, não anda até a porta e não testa input físico.

### 2.3 Sandbox `--dev-tools`

Usar `./play --release --save-directory "$(mktemp -d /tmp/opencode/f28-sandbox.XXXXXX)"`
(ou `--dev-tools` em execução direta) e conferir:

1. `I` abre o painel apenas em sessão elegível; enquanto aberto, câmera/simulação não
   avançam por update normal e o foco modal é preservado.
2. A página Fazenda concede os três aspersores (`sprinklerBasic/Quality/Iridium`) e
   mantém preview/override/simulado claramente separados; fechar limpa preview.
3. O estado normal (jogo novo ou save carregado) já abre a estufa `Restored` e a porta
   interativa acessível; o botão `Desbloquear estufa (sandbox)` continua disponível e é
   idempotente, mantendo/gravando `Restored` somente no save de teste selecionado.
   Reabrir o save preserva o estado; `Unrestored` permanece fixture técnica explícita
   (`CreateUnrestored`/`FromSaveData`), não o estado inicial de jogo novo.
4. Ações temporais explícitas (avançar dia/estação quando disponíveis) chamam os
   serviços canônicos e preservam fertilizantes/aspersores/árvores/estufa. Na página
   Tempo, `Data +1 dia · override` deve atualizar a data sem fechar o jogo, rejeitar
   alvo inválido com status de erro e preservar o estado; `Avançar 1 dia` deve concluir
   a transação canônica, gravar o save sandbox e manter snapshot/rewind coerentes.
   Confirmar também o caminho de clique real após a correção no ambiente gráfico
   (o agente não conseguiu reproduzi-lo com foco/mouse confiáveis no mutter/Wayland).
5. Fertilizantes e mudas não têm grant sandbox: para o roteiro manual, usar o baú da
   Fase 28 em frente à casa (semente de jogo novo), ciente de que é conteúdo de teste,
   não aquisição de gameplay.

### 2.4 Checklist manual de runtime e input (ajuste baú/portas)

Executar em save novo e isolado:

```sh
./play --release --save-directory "$(mktemp -d /tmp/opencode/f28-manual.XXXXXX)"
```

**A. Baú em frente à casa**

- [ ] Em jogo novo, o baú aparece do lado de fora, à direita da porta, no tile `(84,12)`
      da Fazenda (pixel `1344,192`), encostado à fachada; o jogador não o atravessa.
- [ ] A casa não contém mais o baú no canto superior direito (`(22,4)` livre).
- [ ] `CheckAction` (X ou clique direito) no baú abre o modal; o cursor/transferência
      movem pilhas sem duplicar/perder itens. Com cursor vazio, cada clique direito num
      slot do baú **ou do inventário** retira 1 item e acumula no cursor; cliques
      seguintes do mesmo item/qualidade somam +1 até `MaxStack`; item diferente, slot
      vazio ou cursor cheio não fazem nada; clique esquerdo completa troca/merge.
- [ ] O baú contém exatamente 28 pilhas: 9 fertilizantes ×15 (slots 0–8), 3 aspersores
      ×3 (9–11), 8 mudas ×5 (12–19) e 8 frutas ×5 (20–27); slots 28–35 vazios.
- [ ] Retirar/devolver itens, fechar com cursor vazio e com item no cursor, salvar com
      F5, carregar com F9 e reabrir o processo preserva o conteúdo exato.
- [ ] Um save antigo (ou restaurado) não recebe a semente por cima do conteúdo salvo.

**B. Portas da casa (hitbox e interação)**

- [ ] Caminhar até a porta externa (colunas 82–83, linha 12) **não** entra
      automaticamente nem parando sobre o vão; a hitbox cobre apenas a linha 12, não as
      duas linhas anteriores (`32×32`→`32×16`).
- [ ] Parado um tile abaixo (linha 13) olhando para cima e pressionando X/clique direito
      no vão da porta entra na casa; clicar em parede/baú vizinho não teleporta.
- [ ] De dentro, caminhar sobre o vão de saída (linha 20, colunas 15–16) **não** sai
      automaticamente; X/clique direito no vão (ou olhando para ele) sai para
      `HouseDoor` (tile `82,15`) sem reentrar nem ativar a porta de novo).
- [ ] A cama continua usando `CheckAction`, a placa e NPCs continuam com prioridade
      própria, e abrir o baú não dispara troca de área.
- [ ] As portas da estufa exigem **ação explícita** (`requiresInteraction=true`):
      caminhar contra/sobre o vão em `(76,11)` (Fazenda) ou `(9..10,14)` (Estufa) não
      entra nem sai; X/clique direito no vão ou olhando para ele entra/sai. Jogo novo e
      saves normais carregam a estufa `Restored`; em fixture técnica `Unrestored`
      (`CreateUnrestored`), portal, troca por F3 e plantio são bloqueados com aviso,
      portanto `F3` respeita o gate técnico.

**C. Sistemas da Fase 28 com os itens do baú**

- [ ] Aplicar cada família de fertilizante com `UseTool` no solo/cultura; conferir
      rejeição sem consumo, efeito de Speed-Gro e retenção na virada do dia.
- [ ] Colocar os três aspersores com `UseTool` e retirá-los pelo fluxo contextual;
      conferir irrigação da manhã seguinte e idempotência após salvar/carregar.
- [ ] Plantar uma muda em solo **não arado** da fazenda (3×3 livre, inclusive no tile
      adjacente ao jogador), conferir que solo arado é rejeitado e que exatamente 1 muda
      é consumida; avançar dias, colher fruta por `CheckAction`, remover muda estágio 1
      com machado (devolve só muda) e estágio posterior (madeira + muda).
- [ ] Na estufa, plantar nas 18 posições periféricas, confirmar que o centro é rejeitado
      e que a cultura/fertilizante permanecem na virada de estação.
- [ ] Fora da estufa, virar para estação não permitida: planta viva fica morta, fertilizante
      sai, picareta remove a planta morta; planta madura sobrevive se a próxima estação
      for permitida.
- [ ] Colher cultivo e confirmar qualidade (Normal/Prata/Ouro/Irídio) no inventário,
      hotbar, baú, tooltip e save.
- [ ] Conferir locks de UI: diálogo/baú/menu bloqueiam ações; sem click-through; barreira
      de liberação respeitada; dicas de interação atualizadas mencionam a porta.

### 2.5 Checklist visual e aceite do proprietário

Capturar evidências em diretório temporário (não sobrescrever PNGs de referência nem
editar os atlas existentes):

- [ ] Baú externo em frente à casa e sua colisão visual com a fachada.
- [ ] Porta externa/interna: posição visual do vão coincide com a hitbox de interação.
- [ ] Ícones provisórios `Phase28Icons.png` (28 itens + 3 aspersores + planta morta) no
      inventário/hotbar/baú.
- [ ] `FruitTrees.png` nos quatro estágios das oito espécies e fruto maduro coletável.
- [ ] Aspersores colocados, irrigação visível no solo e planta morta na virada sazonal.
- [ ] Estufa à esquerda (oeste) da casa na Fazenda em `x73..79,y6..11`, com porta interativa no vão `(76,11)` e interior restaurado; opcionalmente conferir o estado técnico bloqueado apenas em fixture `Unrestored`.
- [ ] Apreciação estética/legibilidade e aprovação final: **BLOCKED_OWNER_ASSET** até
      arte autoral do proprietário; este plano não altera PNGs nem gera arte.

## 3. Critérios de evidência e encerramento

1. **Automatizado:** registrar contagem total Debug/Release, 0 falhas/skips, 0 avisos e
   `--validate-content` 0/0. Qualquer falha é `FAIL` até correção; baseline não pode
   esconder falha preexistente.
2. **Runtime:** smoke isolado com exit 0 e descarte limpo; save/round-trip confirmado por
   teste e por checklist manual; nenhum uso de save pessoal.
3. **Manual/input:** itens A e B do roteiro precisam de evidência do proprietário
   (observação registrada e, se possível, log/captura) para sair de `NOT VERIFIED`.
4. **Visual:** arte final e aceite estético são do proprietário; até lá os itens
   provisórios ficam `BLOCKED_OWNER_ASSET`.
5. **Performance:** perfil de 1.800 frames e benchmark de escala só podem ser
   declarados `PASS` com execução sem throttling e critério de frame time documentado;
   o resultado anterior permanece evidência funcional `PARTIAL`.
6. **Fora do critério de aceite da Fase 28:** Fase 29 (economia/lojas), Speed-Gro contra calendários nomeados sem conteúdo
   correspondente e divergência Wiki sobre árvores no centro da estufa (`NOT VERIFIED`).

## 4. Lacunas conhecidas que este plano não fecha

- Sem loja/crafting/grant sandbox para fertilizantes e mudas; a semente do baú é
  exclusivamente para teste manual desta fase.
- Ponto de água da estufa é apenas marcador visual; recarga do regador não integrada.
- Arte autoral final, inspeção visual manual e benchmark de escala continuam pendentes.
- Os 18 slots periféricos da estufa têm espaçamento 2 e vizinhos compartilham linha/coluna
  do 3×3 sob a regra atual de não sobreposição; decidir com o proprietário se o layout ou
  a regra da estufa deve mudar.
