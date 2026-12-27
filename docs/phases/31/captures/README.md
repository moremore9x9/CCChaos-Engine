# Fase 31 — capturas de runtime para revisão do proprietário

Pacote de **12 capturas reais** geradas pelo modo opt-in `--phase31-capture`, em
Release, com save temporário isolado, no novo mapa **Bosque Ecológico**
(`ecologyGrove`). São evidência de runtime da Fase 31 — Coleta Silvestre e Ecologia
Sazonal com a **arte provisória original** (`ForagingIcons.png`, `ForagingSprites.png`
e `EcologyTerrain*.png`); **não constituem aceite visual nem arte final**. Em
27/12/2026 o proprietário declarou a Fase 31 **aceita** (commit local e tag `phase-31`,
sem push) com a arte provisória preservada; a revisão estética/manual do agente
permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` como registro técnico, e a arte final
continua exclusiva do proprietário.

## Como foi gerado

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
rm -rf /tmp/opencode/phase31-captures-release
SDL_AUDIODRIVER=dummy timeout 180 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase31-capture /tmp/opencode/phase31-captures-release
```

- Saída observada (Release): exit 0, `243 updates, 12 frames; recursos descartados`
  na revalidação final (execuções anteriores: `226`/`244` updates — a contagem varia
  com o loop em tempo real); 12 PNGs gravados, SHA-256 idênticos aos do pacote
  `docs/phases/31/captures/`; armazenamento temporário isolado
  `/tmp/ccchaos-phase31-{pid}-{guid}` (nenhum save pessoal é acessado).
- O mesmo modo foi executado antes em Debug
  (`/tmp/opencode/ccchaos-phase31-captures-4`, `244 updates, 12 frames`, exit 0); os
  12 PNGs das duas builds são **byte-idênticos** (`cmp`), e o pacote foi copiado da
  execução Release.
- Logs preservados: `/tmp/opencode/phase31-capture-release.log` (Release) e
  `/tmp/opencode/phase31-capture-4.log` (Debug).
- O modo oculta diagnósticos/dicas, rejeita diretório existente/não vazio e não
  combina com saves, perfis, título, combate, temporada, `--personal`, `--dev-tools`
  nem outros modos de captura.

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
- Cada captura usa uma fixture de inventário real; a captura de inventário cheio e a
  de evento colectam de fato via `DemoScene.CaptureCollectForage` (mesma rota de
  `TryCheckAction`), produzindo o feedback real na tela.

## Arquivos

| Arquivo | Dimensão | Estado |
|---|---|---|
| `01-primavera-clareira-960x540.png` | 960×540 | Dia 12 (primavera), clareira/pradaria com coletáveis de chão (`dawnClover`/`meadowViolet`/`sunPeach`) e gramado sazonal |
| `02-primavera-bosque-musgo-960x540.png` | 960×540 | Dia 14, bosque com árvores autoradas de mais de uma espécie, musgo visível e coletável no chão |
| `03-verao-clareira-960x540.png` | 960×540 | Dia 39 (verão), clareira com pool de verão e terreno sazonal |
| `04-outono-sombra-cogumelos-960x540.png` | 960×540 | Dia 63 (outono), área sombreada/úmida com cogumelos (`amberMorel`/`fireCaps`) e folhagem de outono |
| `05-inverno-arbustos-960x540.png` | 960×540 | Dia 97 (inverno), zona de arbustos com `winterberry` carregado e arbustos sazonais dormentes clarificados |
| `06-costa-chuva-960x540.png` | 960×540 | Dia de chuva/tempestade buscado (10–20), costa com areia, água, ilha inacessível e `tideGlass` do pool `coast_rain`, chuva renderizada |
| `07-evento-florescimento-ambar-960x540.png` | 960×540 | Dia de evento buscado (1–22), zona de evento com tiles `eventMoss`, itens `EventOnly` e feedback real `"Coletado: … (Florescimento Âmbar)"` após coleta |
| `08-plantio-silvestre-960x540.png` | 960×540 | Dia 16, área de plantio com árvores silvestres plantadas em estágios variados (madura e imatura) e musgo |
| `09-inventario-cheio-fonte-preservada-960x540.png` | 960×540 | Dia 12, inventário 100% após tentativa de coleta real; feedback `"Inventário cheio: a fonte foi preservada."` e fonte intacta |
| `10-fonte-indisponivel-arbusto-960x540.png` | 960×540 | Dia 12 (primavera), tentativa de colher arbusto de outono; feedback real `"Arbusto de Frutas Outonais está fora da janela sazonal."` |
| `11-inventario-coletaveis-960x540.png` | 960×540 | Menu de inventário com itens de coleta, categoria **Coleta**, foco e tooltip (`Trevo da Aurora / Coleta …`) e ícones provisórios |
| `12-clareira-nativa-480x270.png` | 480×270 | Clareira em primavera na resolução-base 480×270, UI 100% |

Todas em PNG RGBA 8-bit opaco (backbuffer efetivo), sem letterbox e sem anotações
adicionadas. Inspeção visual do agente: os coletáveis aparecem alinhados ao tile na
clareira, no bosque, na sombra e na costa; árvores e arbustos distinguem espécie,
estado carregado/dormente e musgo; o chão do evento muda para âmbar e mostra os itens
raros; o plantio mostra estágios distintos; inventário cheio e arbusto fora de estação
exibem o feedback textual real; o menu mostra categoria e ícone provisórios. A arte
provisória está em `src/CCChaos.Game/Content/Sprites/Foraging/` e
`src/CCChaos.Game/Content/Tilesheets/EcologyTerrain*.png`, com fonte editável,
manifesto e previews em `../art/`; o registro completo está em `docs/ART_PRODUCTION.md`.

## Limitações

- As capturas provam apenas os estados estáticos de fixture renderizados pelos
  passes normais do jogo; não provam input físico de teclado/mouse, áudio, transições
  de gameplay quadro a quadro nem execução em Windows/Android.
- O modo de captura oculta diagnósticos/dicas; hotbar, HUD de evento, feedback
  textual, mundo e menu de inventário são desenhados normalmente.
- Não há gamepad no repositório (N/A).
- A arte é **provisória**, não final; a arte final é exclusiva do proprietário. Em
  27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente** (commit local e
  tag `phase-31`, sem push), com a arte provisória preservada; a Fase 32+ não foi
  implementada. Consulte [`../PHASE31_REPORT.md`](../PHASE31_REPORT.md),
  [`../PHASE31_TEST_PLAN.md`](../PHASE31_TEST_PLAN.md) e
  [`../ECOLOGY_GROVE_MAP.md`](../ECOLOGY_GROVE_MAP.md).
