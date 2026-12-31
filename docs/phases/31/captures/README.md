# Fase 31 — capturas de runtime para revisão do proprietário

Pacote de **15 capturas reais** geradas pelo modo opt-in `--phase31-capture`, em
Release, com save temporário isolado, cobrindo os **sete mapas ecológicos focados**
da revisão multi-mapa de 31/12/2026 (`ecologyMeadow`, `ecologyGrove`,
`ecologyNursery`, `ecologyShaded`, `ecologyBramble`, `ecologyBeach`,
`ecologyAmberGlade`). São evidência de runtime da Fase 31 — Coleta Silvestre e
Ecologia Sazonal com a **arte provisória original** (`ForagingIcons.png`,
`ForagingSprites.png` e `EcologyTerrain*.png`) e com as árvores silvestres
reutilizando o sprite existente `Sprites/Objects/FarmProps` (via `WildTreeAtlas`);
**não constituem aceite visual nem arte final**. O pacote anterior de 12 capturas do
mapa único `ecologyGrove` (aceite de 27/12/2026, tag `phase-31`) foi substituído por
este pacote. A revisão estética/manual do agente permanece
`OWNER_VISUAL_REVIEW = NOT VERIFIED` como registro técnico, e a arte final continua
exclusiva do proprietário.

## Como foi gerado

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
rm -rf /tmp/opencode/phase31-captures-release
SDL_AUDIODRIVER=dummy timeout 600 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase31-capture /tmp/opencode/phase31-captures-release
```

- Saída observada (Release): exit 0, `448 updates, 15 frames; recursos descartados`
  e `Capturas Phase 31 gravadas em: /tmp/opencode/phase31-captures-release`; 15 PNGs
  gravados, armazenamento temporário isolado `/tmp/ccchaos-phase31-{pid}-{guid}`
  (nenhum save pessoal é acessado). Log: `/tmp/opencode/phase31-captures-release.log`.
- A mesma captura foi executada antes em Debug
  (`/tmp/opencode/phase31-capture-new-debug`, `451 updates, 15 frames`, exit 0); os
  15 PNGs das duas builds são **byte-idênticos** (`cmp`), e o pacote em
  `docs/phases/31/captures/` foi copiado da execução Release.
- O modo oculta diagnósticos/dicas, rejeita diretório existente/não vazio e não
  combina com saves, perfis, título, combate, temporada, `--personal`, `--dev-tools`
  nem outros modos de captura. `Program` verifica os 15 frames/updates antes de
  reportar sucesso.

## Fixture real

- Relógio pausado às **10h** do dia lógico indicado, com clima determinístico da seed
  (`ValleyWeather`); a câmera usa `CaptureLookAt` e, em dias não ensolarados,
  `CaptureWarmVisuals` (30 passos de 33 ms) para renderizar o clima real. A sessão de
  forragem é construída pelo mesmo `ForagingSession`/`ForagingCatalog` do jogo,
  avançando dia a dia pelo calendário e clima canônicos até o dia da captura; seeds
  são escolhidas por pontuação para garantir os cenários (não é a primeira
  correspondência).
- Perfil `Produtor` / `Fazenda` / `Frutas`; hotbar e inventário reais; UI em 100%,
  exceto a última captura em 480×270 nativo.
- Cada captura usa uma fixture de inventário real; as capturas de evento, inventário
  cheio e arbusto indisponível coletam de fato via `DemoScene.CaptureCollectForage`
  (mesma rota de `TryCheckAction`), produzindo o feedback real na tela.

## Arquivos

| Arquivo | Dimensão | Mapa e estado demonstrado |
|---|---|---|
| `01-prado-primavera-hub-960x540.png` | 960×540 | `ecologyMeadow`, dia 12 (primavera): hub do Prado Sazonal com trilhas/portais e coletáveis de chão (`dawnClover`/`meadowViolet`/`sunPeach`) |
| `02-prado-verao-clareira-960x540.png` | 960×540 | `ecologyMeadow`, dia 39 (verão): clareira com pool de verão e terreno sazonal |
| `03-prado-outono-clareira-960x540.png` | 960×540 | `ecologyMeadow`, dia 63 (outono): clareira com `goldenFern`/`russetPear` e folhagem de outono |
| `04-prado-inverno-clareira-960x540.png` | 960×540 | `ecologyMeadow`, dia 91 (inverno): clareira com `winterRoot`/`snowTrumpet` e terreno de inverno |
| `05-bosque-arvores-musgo-960x540.png` | 960×540 | `ecologyGrove`, dia 14: 12 árvores autoradas em estágios 0–4 das três espécies via `FarmProps`/`WildTreeAtlas`, com musgo visível e coletável no chão |
| `06-viveiro-plantio-silvestre-960x540.png` | 960×540 | `ecologyNursery`, dia 16: árvores plantadas em estágios variados (madura e imatura) e com musgo sobre o solo de plantio |
| `07-bosque-sombrio-cogumelos-960x540.png` | 960×540 | `ecologyShaded`, dia 63 (outono): `mistpines` autorados, terreno úmido/sombreado e cogumelos (`amberMorel`/`fireCaps`) |
| `08-sebe-arbustos-inverno-960x540.png` | 960×540 | `ecologyBramble`, dia 97 (inverno): sebe com arbustos sazonais e `winterberry` carregado |
| `09-sebe-arbusto-indisponivel-960x540.png` | 960×540 | `ecologyBramble`, dia 12 (primavera): tentativa real de colher `autumnBush` fora da janela; feedback `"Arbusto de Frutas Outonais está fora da janela sazonal."` |
| `10-praia-costa-seca-960x540.png` | 960×540 | `ecologyBeach`, dia seco (10): areia, água, ilha inacessível e coletáveis de `coast_dry` |
| `11-praia-costa-chuva-960x540.png` | 960×540 | `ecologyBeach`, dia de chuva/tempestade buscado (10–20): `tideGlass` do pool `coast_rain` com chuva renderizada |
| `12-clareira-ambar-evento-960x540.png` | 960×540 | `ecologyAmberGlade`, dia de evento buscado (1–22): tiles `eventMoss`, itens `EventOnly` e coleta real com feedback `Florescimento Âmbar` |
| `13-inventario-cheio-fonte-preservada-960x540.png` | 960×540 | `ecologyMeadow`, dia 12: inventário 100% após tentativa real de coleta; feedback `"Inventário cheio: a fonte foi preservada."` e fonte intacta |
| `14-inventario-coletaveis-960x540.png` | 960×540 | `ecologyMeadow`, dia 12: menu de inventário com itens de coleta, categoria **Coleta**, foco e tooltip (`Trevo da Aurora / Coleta …`) e ícones provisórios |
| `15-visao-nativa-480x270.png` | 480×270 | `ecologyGrove`, dia 14: Bosque das Árvores na resolução-base 480×270, UI 100% |

Todas em PNG RGBA 8-bit opaco (backbuffer efetivo), sem letterbox e sem anotações
adicionadas. A inspeção visual do agente limitou-se a verificar presença/tamanho dos
frames e identidade Debug/Release; a revisão estética dos conteúdos de cada mapa
permanece com o proprietário. As árvores silvestres agora aparecem com o sprite
existente de `FarmProps` (3 variantes, estágios 0–4), não mais com os frames 0–11
aposentados de `ForagingSprites.png` (PNG e manifesto preservados sem alteração). A
arte provisória restante está em `src/CCChaos.Game/Content/Sprites/Foraging/` e
`src/CCChaos.Game/Content/Tilesheets/EcologyTerrain*.png`, com fonte editável,
manifesto e previews em `../art/`; o registro completo está em
`docs/ART_PRODUCTION.md`.

## Limitações

- As capturas provam apenas os estados estáticos de fixture renderizados pelos
  passes normais do jogo; não provam input físico de teclado/mouse, áudio, transições
  de gameplay quadro a quadro, viagem manual entre os sete mapas nem execução em
  Windows/Android.
- O modo de captura oculta diagnósticos/dicas; hotbar, HUD de evento, feedback
  textual, mundo e menu de inventário são desenhados normalmente.
- Não há gamepad no repositório (N/A).
- A arte é **provisória**, não final; a arte final é exclusiva do proprietário. Em
  27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente** (commit local e
  tag `phase-31`, sem push), com a arte provisória preservada; esta revisão
  multi-mapa de 31/12/2026 não altera esse aceite histórico e aguarda revisão do
  proprietário. A Fase 32+ não foi escopo desta tarefa. Consulte
  [`../PHASE31_REPORT.md`](../PHASE31_REPORT.md),
  [`../PHASE31_TEST_PLAN.md`](../PHASE31_TEST_PLAN.md) e
  [`../ECOLOGY_GROVE_MAP.md`](../ECOLOGY_GROVE_MAP.md).
