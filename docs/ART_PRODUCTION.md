# Produção de arte — autoria, importação e validação

## Regra permanente

Toda arte **final** do CCChaos é criada pessoalmente pelo proprietário. Agentes
podem ler, importar, organizar, validar, recortar metadados e gerar previews.
A partir da revisão registrada em **25/12/2026** (D104), pixels provisórios
originais também podem ser criados/editados por agentes quando a tarefa atual ou
o proprietário autorizar explicitamente, observando os limites da seção
“Política de pixels provisórios originais”.

A única autorização aceita pelos geradores históricos é a variável de ambiente
`CCCHAOS_OWNER_ART_GENERATION=1`, definida conscientemente pelo proprietário.
Ela não deve ser usada por agentes.

## Política de pixels provisórios originais (revisão de 25/12/2026)

Autorizada pelo proprietário em 25/12/2026 para as fases em andamento, inclusive
a Fase 30 — Pesca. A regra vale sem transformar arte provisória em arte final.

- **Autorização explícita:** a criação/edição só ocorre quando a tarefa atual ou
  o proprietário autorizar; não é presumida por ausência de asset. Geradores
  históricos de `scripts/art/` continuam bloqueados e `CCCHAOS_OWNER_ART_GENERATION`
  continua reservada ao proprietário.
- **Originalidade obrigatória:** pixel art original, sem copiar, traçar ou
  reutilizar sprites, mapas, personagens, composições ou paletas reconhecíveis de
  Stardew Valley ou de terceiros. Referências de gênero orientam legibilidade e
  acabamento, não autoria.
- **Contrato técnico preservado:** respeitar dimensões, grades, margens, índices
  de quadro, âncoras, footprints, alfa binário, pipeline MGCB/JSON/TMJ/validador e
  testes aplicáveis. Não alterar arte final existente do proprietário sem
  autorização explícita; assets provisórios devem usar caminho/registro que não
  sobrescreva arte autoral.
- **Registro obrigatório:** documentar origem e método de produção (ex.: script
  inline, matrizes/paleta próprias), dimensões, contrato, consumidores, SHA-256
  quando aplicável e estado `provisional` no manifesto (`Content/Manifests/assets.json`).
  A documentação da fase deve distinguir claramente o que é provisório do que é
  arte final e manter a aprovação estética como `NOT VERIFIED` até revisão do
  proprietário.
- **Evidência honesta:** validar conteúdo, compilar e registrar capturas runtime
  reais quando a UI/asset for integrado; previews usam vizinho mais próximo e não
  alteram pixels. Smoke/validação headless não substituem revisão visual humana.
- **Aprovação final:** a arte provisória pode destravar revisão visual e gates de
  apresentação, mas a arte final e a aprovação estética permanecem exclusivas do
  proprietário. Não declarar arte provisória como definitiva.

### Situação da Fase 30

Sob a política D104 e a autorização explícita do proprietário para criar as pixel
arts necessárias e concluir o gate N, foi produzido em 25/12/2026 o atlas
provisório original `FishingIcons.png` (128×64, 30 ícones 16×16, paleta própria,
alfa binário). Ele está integrado ao pipeline real, ao manifesto como `provisional`
e aos consumidores de inventário/hotbar/coleção/remessa/HUD/minijogo; a entrega
inclui fonte editável, preview 8× e 8 capturas runtime reais em
`docs/phases/30/captures/`. O gate N tem as evidências do agente concluídas, mas a
aprovação estética pelo agente permanece registrada como `NOT VERIFIED` e a arte
final segue pendente/exclusiva do proprietário (`BLOCKED_OWNER_ASSET`). Em 26/12/2026 o
proprietário declarou a Fase 30 **aceita** (tag `phase-30`, commit local) com o atlas
provisório preservado; a arte final não foi produzida e a Fase 31 foi iniciada
depois, em 27/12/2026.

### Situação da Fase 31 — arte provisória autorizada (27/12/2026)

O prompt da Fase 31 autorizou expressamente pixel art original para a fase
(clareira/bosque/ecologia, ícones de coleta, arbustos, árvores, musgo, evento e
tilesets sazonais), sob a política D104 e sem copiar, traçar ou recolorir Stardew
Valley. A entrega é **provisória original** (`state: "provisional"` no manifesto) e
não substitui a arte final; nenhum asset autoral preexistente foi editado ou
sobrescrito e os geradores históricos bloqueados de `scripts/art/` não foram
executados (`CCCHAOS_OWNER_ART_GENERATION` não foi usado).

- **Arquivos:** `src/CCChaos.Game/Content/Sprites/Foraging/ForagingIcons.png`
  (128×64, 8×4×16, 20 frames usados, SHA-256
  `2637c82e25e7ec8b75f6681a8c20d967a2cda6ce67192b0aa4b576a2a340b050`),
  `ForagingSprites.png` (256×128, 8×4×32, 32 frames, SHA-256
  `69311e8e08bb4b7c8a041d7a435964b73b8db51a782c8ddd0f75c560bd655eec`),
  `Content/Tilesheets/EcologyTerrain.png` e `EcologyTerrainSeason1..3.png`
  (128×128; SHA-256 `b691571a…ccb86`, `669a7a63…227af`, `67b407ba…51fcc7`,
  `f6ae6bba…c9b16`; os hashes completos estão no manifesto).
- **Fonte e proveniência:** `docs/phases/31/art/generate_foraging_art.py`
  (Python/Pillow, matrizes/paleta próprias, RGBA 8-bit com alfa binário `{0,255}`,
  sem AA/blur, sem assets de terceiros); reexecução determinística. Manifesto
  `docs/phases/31/art/art_manifest_provisional.json` com dimensões, frame map,
  SHA-256 e estado `provisional`, acompanhado de previews nearest-neighbor 4×/6× em
  `docs/phases/31/art/`.
- **Contrato e integração:** `ForagingIconAtlas` (16×16, 8×4, 128×64, 20 frames) e
  `ForagingSpriteAtlas` (32×32, 8×4, 256×128, 32 frames) carregados por
  `FarmingAssets`; itens `forage`/`sap` usam `Sprites/Foraging/ForagingIcons` +
  `iconFrame` 0–19 em `items.json`; `MapAssets.SeasonalAsset` resolve os quatro
  tilesets sazonais; `Content/Content.mgcb` e `Content/Manifests/assets.json`
  registram os seis assets como `provisional`; `ContentValidator` valida dimensões,
  referências e manifesto.
- **Revisão pós-aceite (31/12/2026):** a pedido do proprietário, as árvores
  silvestres passaram a reutilizar o sprite já existente em `Sprites/Objects/FarmProps`
  (256×128, três variantes de 48×64) por `WildTreeAtlas`; os frames 0–11 de árvores de
  `ForagingSprites.png` foram aposentados em runtime, sem alterar o PNG, o manifesto
  `provisional` nem a arte autoral. Os frames 12–23 seguem em uso para arbustos, musgo e
  overlay de evento. O pacote `docs/phases/31/captures/` foi substituído por 15 capturas
  dos sete mapas (`01-prado-primavera-hub` … `15-visao-nativa-480x270`); o pacote
  anterior de 12 capturas do mapa único permanece apenas como histórico. A Fase 32
  registra suas exceções pontuais nas seções deste documento; a Fase 33 não produziu
  nem alterou arte (ver seção própria); fases futuras que autorizarem arte terão seu
  próprio registro/manifesto. Nenhum gerador bloqueado foi executado.
- **Evidência runtime:** 15 capturas reais da Fase 31 em
  `docs/phases/31/captures/` (PNGs + README), geradas por `--phase31-capture` em
  Debug e Release isolados, cobrindo os sete mapas nas quatro estações, musgo, costa
  seca/chuva, evento, plantio, inventário cheio, fonte indisponível, menu e 480×270. Em 27/12/2026 o
  proprietário declarou a **Fase 31 aceita** (commit local e tag `phase-31`, sem push)
  com a arte provisória original (`provisional`, não final) preservada; a aprovação
  estética final e a arte final continuam exclusivas do proprietário
  (`BLOCKED_OWNER_ASSET`), e a revisão estética/manual do agente permanece
  `OWNER_VISUAL_REVIEW = NOT VERIFIED` como registro técnico.

### Situação da Fase 32 — exceções pontuais e arte provisória (28–31/12/2026)

A **Fase 32 — Revisão estrutural e técnica abrangente** foi aceita e encerrada pelo
proprietário em 31/12/2026 (commit `9cbd1d9`, tag anotada `phase-32`, versão 0.3.2).
As peças criadas ou editadas na fase — props da casa compacta em `Props.png`,
`Sprites/UI/HudCard.png` e `Sprites/UI/BackpackIcons.png`, com fontes e previews em
`docs/phases/32/art/` — são **arte provisória original**, registradas como
`provisional` em `Content/Manifests/assets.json` (`sprite.objects.props`,
`sprite.ui.hudcard`, `sprite.ui.backpackicons`) e detalhadas nas exceções pontuais
abaixo. Nenhuma substitui a arte final do proprietário
(`BLOCKED_OWNER_ASSET`; revisão visual/estética `NOT VERIFIED`), e nenhum gerador
bloqueado foi executado.

### Situação da Fase 33 — sem produção de arte (31/12/2026)

A **Fase 33 — Auditoria técnica, evolução da Engine e prova de reuso** (commit
`1ac1b66`; aceita e encerrada em 01/01/2027 com a tag `phase-33`) foi exclusivamente técnica: **não produziu,
editou nem substituiu arte, PNGs, mapas Tiled/TMJ, dados ou manifestos de assets**. A
amostra independente `CCChaos.Engine.PortabilitySample` (“Lumen Drift”) usa texturas
procedurais geradas em código e mapas Tiled próprios (`courtyard.json`/`terrace.json`)
em `Content/Maps/`, sem assets do Game e sem entradas no manifesto de arte do jogo.
Nenhum gerador bloqueado de `scripts/art/` foi executado e
`CCCHAOS_OWNER_ART_GENERATION` não foi usado. Permanecem válidos os assets provisórios
autorizados das fases anteriores; arte final e aprovação estética seguem exclusivas
do proprietário (`BLOCKED_OWNER_ASSET`; revisão `NOT VERIFIED`).

## Auditoria dos scripts que produzem imagens

| Script | O que grava | Situação após a política |
|---|---|---|
| `scripts/art/generate_phase26_art.py` | Todos os atlas finais e o contato de preview | **Bloqueado** por `art_policy.py` antes de qualquer escrita. Não executar. |
| `scripts/generate_phase25_content.py` | Mapas Tiled e metadados; funções artísticas históricas permanecem mortas no arquivo | Exige `--regenerate-world`; não grava nenhum PNG e não chama mais o gerador da Fase 26. |
| `scripts/art/generate_farm_art.py` | `FarmTerrain`, `FarmProps` e previews | **Bloqueado** no `main`. |
| `scripts/art/generate_farm_map.py` | `Farm.tmj`, `resources.json` e previews de geometria antiga | **Bloqueado** no `main`; gerador obsoleto, não executar. |
| `scripts/art/generate_farming_materials.py` | Frames 26/27 de `Farming.png` | **Bloqueado** no `main`. |
| `scripts/art/generate_combat_art.py` | Frame 29 de `Farming.png` e `Combat.png` | **Bloqueado** no `main`. |
| `scripts/art/generate_atmosphere_art.py` | `Atmosphere`, variantes, `ToolPoses` e WAVs de ambiência | **Bloqueado** no `main`. |
| `scripts/art/generate_player_menu.py` | `PlayerMenu.png` | **Bloqueado** antes do desenho, no nível do módulo. |
| `scripts/art/generate_title_art.py` | `TitleAtlas.png` e `TitleLandscape.png` | **Bloqueado** no `__main__`. |
| `scripts/art/render_phase25_maps.py` | Previews derivados de mapas e atlas existentes | Permitido: só lê assets e grava previews técnicos em `docs/art/25`. |
| `scripts/art/art_policy.py` | Nada | Portão comum de autorização; não desenha. |

Os scripts bloqueados podem ser mantidos como referência histórica, mas não são
a fonte da arte final. O `Content.mgcb`, os JSONs de recorte, os TMJs e o
`ContentValidator` continuam sendo a fonte técnica dos contratos.

## Fluxo para arte enviada pelo proprietário

1. O proprietário informa o arquivo, a autoria/licença e o contrato esperado.
2. O agente compara dimensões, células, margem, espaçamento, alfa e âncoras com
   o contrato documentado em `docs/ART_DIRECTION.md`.
3. Se o contrato for compatível, o arquivo é copiado para o caminho de runtime,
   registrado no MGCB quando necessário e adicionado ao manifesto com SHA-256.
4. Recortes, frames, animações e footprints são atualizados no JSON/TMJ/código,
   com testes de conteúdo e de integridade.
5. Previews são gerados apenas por leitura do asset final, com vizinho mais
   próximo; nenhum pixel é alterado.
6. Capturas runtime reais são registradas com configuração, resolução, estação,
   clima e horário. Limitações são declaradas.

## Contrato mínimo para uma arte ausente

Ao reportar uma arte faltante, informar:

- caminho de destino e nome do asset;
- dimensões totais e formato (PNG RGBA, alfa binário para sprites);
- grade de células, margem, espaçamento e ordem dos frames;
- âncora/pivô e footprint de colisão, quando aplicável;
- variantes sazonais ou de direção necessárias;
- consumidores no código, JSON, TMJ, MGCB e testes;
- preview ou captura existente que serve de referência funcional, sem copiar
  autoria de terceiros.

## Estado dos assets atuais

O runtime foi restaurado aos atlas da Fase 25 por decisão do proprietário. A
reforma visual da Fase 26 foi removida do jogo; seus artefatos não são fonte de
arte. O proprietário adicionará as novas artes pessoalmente e solicitará a
integração de cada arquivo explicitamente. Sobre esses atlas, permanecem exceções
**provisórias originais** autorizadas e registradas com `state: "provisional"` em
`Content/Manifests/assets.json`: os assets da Fase 28 (`FruitTrees.png`,
`Phase28Icons.png`, `FarmGreenhouse.png` e o mapa da estufa), `ShippingSummary.png`
(29-B), `FishingIcons.png` (30), `ForagingIcons.png`, `ForagingSprites.png`,
`EcologyTerrain*.png`, `FarmProps.png`/`WildTreeAtlas` (árvores silvestres) e os sete
mapas ecológicos (31), e as peças de `Props.png`, `HudCard.png` e `BackpackIcons.png`
(32), além de `foraging.json` como dado provisório. A **Fase 33 não adicionou nem
alterou nenhum asset de arte**. Cada exceção está detalhada nas seções próprias
deste documento; nenhuma substitui a arte final do proprietário
(`BLOCKED_OWNER_ASSET`) e a revisão visual/estética permanece
`OWNER_VISUAL_REVIEW = NOT VERIFIED`.

### Exceção pontual autorizada — refinamento de `Props.png` (18/12/2026)

Em 18/12/2026 o proprietário autorizou explicitamente, nesta sessão, o refinamento
visual de três recortes do atlas legado `Content/Sprites/Objects/Props.png` pelo
agente: baú (`48,16,16,16`), casa (`64,0,96,112`) e cama (`16,0,48,16`). Dimensões,
posições, crops, footprints e o restante do atlas foram preservados; a edição foi
somente de pixels desses três recortes, com alfa binário. Nenhum gerador bloqueado de
`scripts/art/` foi executado. Esta é uma exceção registrada à autoria pessoal e não
altera a regra para os demais assets; a aprovação estética continua exclusiva do
proprietário e está pendente (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

### Exceção pontual autorizada — pixel art da caixa de remessa (18/12/2026, substituída em 20/12/2026)

O proprietário autorizou criar uma pixel art original para a caixa de remessa e
especificou que ela deveria ser pixel art legítima; autorizou explicitamente o uso
de Python. O recorte `Props.png` em `(32,112,32,32)` foi desenhado em grade nativa
32×32 com 14 cores opacas mais transparência, alfa binário, contorno marrom-violeta, tábuas de madeira,
ferragens e uma marca de folha criada para o projeto. O script rasterizou formas e
clusters em coordenadas inteiras, sem filtragem, reamostragem, suavização ou cópia
de sprite de referência. A fonte ocupa o recorte antes transparente; os demais
pixels do atlas foram preservados. `props.json` usava o crop 32×32 com footprint
16×16 e deslocamento visual (-8,-16) no tile `(87,12)` (px `1392,192`). O proprietário
rejeitou essa estética e autorizou a substituição registrada abaixo; este parágrafo
permanece como histórico da primeira exceção.

### Exceção pontual autorizada — nova pixel art da caixa de remessa (20/12/2026)

O proprietário rejeitou explicitamente a arte anterior e pediu refazer a pixel art da
caixa de remessa inspirada na de Stardew Valley, em arte própria e sem copiar pixels,
composição ou paleta reconhecível de terceiros. O recorte `(32,112,32,32)` de
`Content/Sprites/Objects/Props.png` foi substituído por uma caixa de madeira aberta
original, desenhada à mão em grade nativa 32×32 e rasterizada por script Python inline em
coordenadas inteiras, sem filtragem, reamostragem, suavização ou gerador bloqueado de
`scripts/art/` (`CCCHAOS_OWNER_ART_GENERATION` não foi usada). A arte tem 11 cores opacas
próprias (contorno, tons de madeira, interior escuro e metais cinza-azulados) mais
transparência, alfa binário `{0,255}` e bbox `(2,3,30,30)`; representa uma caixa/baú de
madeira robusto com abertura escura em perspectiva, borda iluminada, tábuas horizontais,
grãos, postes laterais, cantoneiras metálicas com rebites e base. Os demais pixels do
atlas foram preservados. O crop `shippingBin` em `Content/Data/props.json` usa footprint
32×16 e offset visual `(0,-16)`; o objeto foi movido para o tile `(74,17)` (px
`1184,272`, tiles 74–75,17), com a caixa de ferramentas em `(72,17)` (px `1152,272`, tiles
72–73,17) e ambos os footprints sólidos. Previews de inspeção em
`/tmp/opencode/shipping-d096-preview.png` e `/tmp/opencode/props-atlas-after-d096.png`.
A aprovação estética final continua reservada ao proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

### Exceção pontual autorizada — armazém `rack` em `Props.png` (22/12/2026)

Em 22/12/2026 o proprietário autorizou explicitamente refinar a pixel art do armazém
da fazenda. O recorte `rack` de `Content/Sprites/Objects/Props.png` em
`(0,112,32,16)` foi redesenhado por script Python inline em grade nativa 32×16, sem
filtragem, reamostragem, suavização ou gerador bloqueado de `scripts/art/`
(`CCCHAOS_OWNER_ART_GENERATION` não foi usada). A arte representa uma lojinha/armazém
rural original com telhado de duas águas alaranjado, toldo listrado, janela de vidro
teal com mercadorias, porta de madeira e contorno escuro; tem 16 cores opacas mais
transparência, alfa binário `{0,255}`, bbox `(1,0,31,16)` e SHA-256 do arquivo
`a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`. Dimensões, crop,
`props.json`, footprint 32×16 e todo o restante do atlas foram preservados. Backup e
preview de inspeção em `/tmp/opencode/art_review/Props_before_edit.png` e
`/tmp/opencode/art_review/rack_final_big.png`. A aprovação estética continua exclusiva
do proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

### Exceção pontual autorizada — previsão do vale como TV em `Atmosphere.png` (22/12/2026)

Na mesma autorização de 22/12/2026, o frame `ForecastBoard` (índice 8) de
`Content/Sprites/Effects/Atmosphere.png`, recorte `(128,0,16,16)`, foi redesenhado por
script Python inline em grade nativa 16×16 sem filtragem/reamostragem nem gerador
bloqueado. A placa de previsão virou uma TV CRT retrô original: antena conectada ao
gabinete, moldura de madeira, tela teal com sol e nuvem, botões, grade de alto-falante
e pés; tem 12 cores opacas mais transparência, alfa binário `{0,255}`, bbox
`(1,0,15,16)` e SHA-256 do arquivo
`ee212aacbe9aa8b212443838529ebca371d1b4a9cb2b061a99bfc12e76c3f2f0`. Os frames 0..7
(partículas) e todo o restante do atlas foram preservados; o contrato
`EffectArt.ParticleFrame(EffectFrame.ForecastBoard)` continua apontando para
`(128,0,16,16)`. Backup e preview de inspeção em
`/tmp/opencode/art_review/Atmosphere_before_edit.png` e
`/tmp/opencode/art_review/tv_final_big.png`. A aprovação estética continua exclusiva do
proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

### Exceção pontual autorizada — arte original do resumo noturno da Fase 29-B (22/12/2026)

O proprietário autorizou explicitamente, para o lote isolado **Fase 29-B**, a criação
de pixel art original assistida por ferramentas/IA, inspirada no gênero Stardew Valley
1.6 PC, sem copiar, traçar ou reutilizar composição, paleta reconhecível, sprites ou
qualquer asset de terceiros. Essa autorização é específica da 29-B e não altera a
regra permanente de autoria exclusiva do proprietário para as demais fases.

- **Arquivo final:** `src/CCChaos.Game/Content/Sprites/UI/ShippingSummary.png`,
  128×64 RGBA 8-bit, 32 células 16×16 (8×4), 22 cores, alfa binário `{0,255}`, sem
  texto/números/logos, sem blur/AA/bilinear; SHA-256
  `78ca4d92ed902d88460bb2fd231121343b12ad6978803f53867afd8e5887898a`.
- **Fonte editável e proveniência:** `docs/phases/29b/art/generate_shipping_summary_atlas.py`
  (Python/Pillow, matrizes ASCII autorais, paleta própria, validação de 32 frames,
  16×16 e alfa binário). Ferramenta/modelo: script executado pelo agente no OpenCode,
  sem modelo de geração de imagem externo, sem assets de terceiros e sem cópia de
  Stardew Valley; reexecução verificada byte-idêntica ao PNG existente. Preview
  ampliado nearest-neighbor em `docs/phases/29b/art/ShippingSummary_preview_8x.png`.
- **Contrato e integração:** `ShippingSummaryAtlas` (frames 0–31), entrada em
  `Content/Content.mgcb` (`ColorKeyEnabled=False`), manifesto
  `Content/Manifests/assets.json` com id `sprite.ui.shippingsummary`, state
  `provisional` e consumer runtime; `ContentValidator` valida a referência e 128×64.
- **Limites:** nenhum PNG/atlas autoral existente foi editado; os geradores históricos
  bloqueados de `scripts/art/` não foram executados. A aprovação estética continua
  exclusiva do proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

### Arte provisória autorizada — atlas de ícones da Fase 30 (25/12/2026)

O proprietário autorizou explicitamente criar as pixel arts necessárias da Fase 30 —
Pesca e concluir o gate N (“crie as pixel arts necessária, concluindo o gate N”),
usando inspiração de gênero em Stardew Valley sem copiar, traçar ou reutilizar
sprites, composições ou paletas reconhecíveis. A entrega é **provisória original**
(D104/D105) e não substitui a arte final.

- **Arquivo final:** `src/CCChaos.Game/Content/Sprites/Fishing/FishingIcons.png`,
  128×64 RGBA 8-bit, grade 8×4 de células 16×16 (32 frames), **30 frames usados
  (0–29)** e frames **30–31 reservados/transparentes**, **224 cores opacas**, alfa
  binário `{0,255}`, sem texto/números/logos, sem blur/AA/bilinear; SHA-256
  `8a7cd95426c1adb316906e479b104ef4a2b2c09152ea1f2432b9ffd3d0d9ef23`.
- **Mapa dos frames (0–29):** `bambooRod`, `fiberglassRod`, `carbonRod`, `bait`,
  `lureBait`, `treasureBait`, `bobber`, `spinnerTackle`, `crabPot`, `carp`, `sunfish`,
  `bass`, `catfish`, `trout`, `pike`, `salmon`, `sturgeon`, `flounder`, `herring`,
  `perch`, `eel`, `moonfish`, `goldenKoi`, `oldBoot`, `discardedCan`, `driftwood`,
  `greenAlgae`, `seaweed`, `sunkenChest`, `ancientCoin` — exatamente os 30 itens de
  pesca de `Content/Data/items.json`.
- **Fonte editável e proveniência:** `docs/phases/30/art/generate_fishing_icons.py`
  (Python/Pillow, matrizes ASCII 16×16 autorais, paleta própria, validação de 30
  ícones/16×16/alfa binário e frames 30–31 vazios). Ferramenta/modelo: script
  executado pelo agente no OpenCode, sem modelo externo de geração de imagem, sem
  assets de terceiros e sem cópia de Stardew Valley; reexecução verificada
  byte-idêntica ao PNG existente. Preview ampliado nearest-neighbor 8× (1024×512) em
  `docs/phases/30/art/FishingIcons_preview_8x.png`, SHA-256
  `83f4c0f9c83e664b227a90c9044176598b7b0b37ed32b8a3fa6cac57b9a4baa2`.
- **Contrato e integração:** `FishingIconAtlas` (Game, `CCChaos.Game.Fishing`:
  célula 16, 8 colunas, 4 linhas, 32 frames, 30 frames de item, 128×64, `GetCell`,
  `IsValidFrame`/`IsValidItemFrame`); `items.json`/`ItemCatalog` aceitam
  `iconTextureAsset` opcional por item (global legado continua
  `Sprites/Farming/Phase28Icons`; a pesca declara
  `Sprites/Fishing/FishingIcons` + `iconFrame` 0–29 com `atlasFrame:-1`);
  `FarmingAssets` carrega/valida os dois atlas e expõe `GetIconTexture`/`GetIconCell`;
  `ContentValidator` valida referência condicional e 128×64 (`iconTextureAsset`);
  `Content/Content.mgcb` compila o PNG (`ColorKeyEnabled=False`, sem mipmaps,
  `ResizeToPowerOfTwo=False`, `TextureFormat=Color`); manifesto
  `Content/Manifests/assets.json` registra id `sprite.fishing.icons`, caminho,
  categoria `sprite`, estado `provisional` e consumidor `runtime`. Consumidores:
  hotbar, inventário/coleção em `PlayerMenu.View`, resumo 19-B/remessas, HUD de
  pesca/minijogo e testes de conteúdo/atlas. `Phase28Icons.png` não foi alterado.
- **Evidência runtime:** 8 capturas reais em `docs/phases/30/captures/` (PNGs + README)
  geradas por `--phase30-capture` em Release isolado, cobrindo HUDs de espera/mordida,
  minijogo com peixe e tesouro (960×540 e 480×270), inventário 100/150% e coleção
  100/75%. A revisão do agente corrigiu a sobreposição do cabeçalho genérico com o
  resumo/linhas de peixes antes do pacote final; a revisão visual/estética final é do
  proprietário (`NOT VERIFIED`).
- **Limites:** arte provisória, não final; nenhum PNG/atlas autoral existente foi
  editado ou substituído; os geradores históricos bloqueados de `scripts/art/` não
  foram executados e `CCCHAOS_OWNER_ART_GENERATION` não foi usado; a Fase 30 foi aceita
  formalmente pelo proprietário em 26/12/2026 (commit local e tag `phase-30`, sem push),
  com a arte de pesca mantida como provisória; a Fase 31 ainda não havia sido iniciada naquele momento.

### Exceção pontual autorizada — casa compacta e props originais (28/12/2026)

- **Autorização e escopo:** a pedido explícito do proprietário (“Faça a casa ficar menor,
  assim como a casa padrão do stardew valley sem expansões, pode refazer as pixel arts se
  quiser…”), o interior da casa foi compactado para o padrão sem expansões e quatro
  recortes de mobiliário em `Content/Sprites/Objects/Props.png` foram redesenhados como
  **arte provisória original**. A referência do Stardew Valley foi funcional/visual de
  gênero (layout e escala), sem copiar, traçar, recortar ou reutilizar pixels, composição
  ou paleta reconhecível do jogo ou de terceiros. `FarmhouseTerrain.png` e `Atmosphere.png`
  (TV `ForecastBoard`) não foram editados.
- **Método:** script Python/Pillow inline em `/tmp/opencode/redraw_house_props.py`
  (fora do repositório), executado pelo agente no OpenCode sem modelo externo de geração
  de imagem, sem executar os geradores bloqueados de `scripts/art/` e sem
  `CCCHAOS_OWNER_ART_GENERATION`. O script monta os quatro sprites a partir de desenho
  próprio em matrizes de pixels e paleta original de 22 cores opacas (RGBA binário
  0/255, sem alfa parcial, AA, blur ou gradiente).
- **Recortes alterados em `Props.png` (256×160):** cama vertical 16×32 em `(160,0)`
  (substitui o uso da cama horizontal legada de 48×16 em `(16,0)`, que permanece intacta
  e não é mais referenciada por `props.json`); mesa 32×16 em `(0,64)`; cadeira 16×16 em
  `(32,64)`; planta 16×32 em `(48,48)`. Foram 1.696 pixels alterados, todos dentro dessas
  quatro regiões, e 0 fora delas; os demais recortes do atlas (árvore, placa, baú, caixa
  de remessa, casa, suporte, cerca etc.) foram preservados.
- **Integração:** `Content/Data/props.json` atualizou apenas `bed` para
  `sourceX=160, sourceY=0, width=16, height=32, footprintWidth=16, footprintHeight=32`
  (ID estável `bed.farmhouse`); `Farmhouse.tmj` compacto 12×11 usa a cama em `(160,112)`,
  mesa em `(80,64)`, cadeira em `(64,64)` e planta em `(16,112)`. O manifesto
  `Content/Manifests/assets.json` mantém `sprite.objects.props` como `provisional`.
- **Hashes SHA-256 de `Props.png`:** antes
  `a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`; depois
  `e315636b5ae55376620d6128646766424b04412f3690eadf8c3d49d445e50eca`. Cópia anterior do
  arquivo em `/tmp/opencode/Props-before-house.png` (fora do repositório).
- **Preview:** ampliação nearest-neighbor 8× das quatro regiões (`104×32` → `832×256`
  RGBA, 22 cores) em `docs/phases/32/art/farmhouse-props-preview-8x.png`.
- **Revisão e limites:** arte provisória, não final; aprovação estética e conferência
  visual em `./play` permanecem exclusivas do proprietário e
  `OWNER_VISUAL_REVIEW = NOT VERIFIED`. A exceção não altera a política de arte final
  nem autoriza novos geradores ou edições de arte do proprietário.

### Exceção pontual autorizada — cartão superior do HUD e ícones originais (28/12/2026)

- **Autorização e escopo:** a pedido explícito do proprietário, a barra superior do HUD
  que exibe dia/estação/ano, horário, clima e ouro foi redesenhada como um cartão
  compacto, tendo o HUD de Stardew Valley apenas como referência de função,
  legibilidade e proporções de gênero. Não houve cópia, traço, recorte ou reutilização
  de pixels, composição reconhecível ou paleta do Stardew Valley ou de terceiros. A
  arte gerada é **provisória original** (`provisional`); a moldura, o papel, os
  medalhões e o rodapé do cartão são desenhados em código no Game, não fazem parte de
  nenhum PNG. Nenhum asset autoral existente foi editado ou substituído
  (`FarmhouseTerrain.png`, `Atmosphere.png`, `PlayerMenu.png`, `ShippingSummary.png` etc.
  permanecem intocados).
- **Método:** script Python/Pillow inline em `/tmp/opencode/build_hud_atlas.py` (fora do
  repositório), executado pelo agente no OpenCode sem modelo externo de geração de
  imagem, sem executar os geradores bloqueados de `scripts/art/` e sem
  `CCCHAOS_OWNER_ART_GENERATION`. O script compõe ícones 16×16 a partir de matrizes de
  pixels próprias e paleta original do CCChaos derivada da usada no resumo de remessa.
- **Arquivo novo:** `src/CCChaos.Game/Content/Sprites/UI/HudCard.png`, 128×32 RGBA,
  grade 8 colunas × 2 linhas de células 16×16 (16 células, 6 vazias/transparentes),
  10 frames usados: 0 sol (`Sunny`), 1 chuva (`Rain`), 2 vento (`Wind`), 3 trovoada
  (`Storm`), 4 neve (`Snow`), 5 primavera (`Spring`), 6 verão (`Summer`), 7 outono
  (`Autumn`), 8 inverno (`Winter`) e 9 moeda (`Coin`). São 20 cores opacas originais,
  alfa binário {0,255}, sem transparência parcial, AA, blur ou gradiente. SHA-256:
  `33fc10072fb6acf1eb342d2fc1e5d5e5d1d9c92af4d1b1aec02e5c0c3e72a55c`.
- **Previews (nearest-neighbor, fora do pipeline):** em `docs/phases/32/art/`,
  `hud-card-atlas-preview-8x.png` (1024×256, SHA-256
  `533b1aae5a31a893c56b8907ad894a223ca901d53079f5d86af57eb953073b10`),
  `hud-card-preview-4x.png` (624×224, SHA-256
  `46a501e5648a7e019017c8cc8aeb0229ccb938312603d76e514d33a4e3f190e4`) e
  `hud-card-scene-preview-2x.png` (960×540, SHA-256
  `0a5ef4f4e48345a7f79af3e85c3ef6b23b33a270256326785ab2e6a43cd162d7`).
- **Contrato e integração:** `Presentation/UI/HudCardAtlas.cs` (Game) declara
  `TextureAsset = "Sprites/UI/HudCard"`, 128×32, célula 16, 8×2, 16 frames, constantes de
  índice, `Cell(int)` com rejeição fora de 0–15, `WeatherFrame(WeatherKind)` e
  `SeasonFrame(int)`; `Presentation/UI/DemoHudCardView.cs` (Game) desenha o cartão com
  `renderer.DrawRectangle` (moldura/papel/rodapé/medalhões) e `renderer.DrawSprite` para
  os ícones do atlas, usando `_font` (`Fonts/Diagnostics`, escala 1) para data, horário e
  ouro. `Content/Content.mgcb` compila `HudCard.png` (`ColorKeyEnabled=False`);
  `Content/Manifests/assets.json` registra `sprite.ui.hudcard` como `provisional`,
  categoria `sprite`, consumidor `runtime`; `ContentValidation/ContentValidator.cs`
  valida a referência e as dimensões 128×32 (`AssetUsage.HudCard`);
  `DemoGame.LoadPlayerMenu` carrega `_hudCardAtlas` e rejeita dimensões divergentes.
  Consumidor de runtime exclusivo: o cartão superior do HUD (`DemoGame.DrawHudCard`).
- **Evidência runtime:** captura Release isolada `--phase31-capture` rc=0 com 12 PNGs em
  `/tmp/opencode/hud-capture-20261228` (log `/tmp/opencode/hud-capture.log`); três
  capturas reais representativas foram copiadas para `docs/phases/32/art/`:
  `hud-card-runtime-960x540.png` (primavera, SHA-256
  `c676483aa146d16dec663e536b6d230c98b19f5653afb226c0ba33e162cc35b5`),
  `hud-card-runtime-escala-960x540.png` (chuva, SHA-256
  `b9d03ae0f593e8d720d7747e66e6157b26e2eb985bb4c0ce4d5af67a11b28769`) e
  `hud-card-runtime-nativa-480x270.png` (480×270 nativa, SHA-256
  `5aed7fcc36dc4a1a8601688d726eb52b6f89d7ed8dd62267b6c894c4d700f0c7`). Smoke
  Release isolado `--frames 180` também retornou rc=0. Essas provas técnicas não
  substituem a revisão visual/manual em `./play`.
- **Revisão e limites:** arte provisória, não final; a revisão visual/manual em `./play`
  e a aprovação estética permanecem exclusivas do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`). A exceção não altera a política de arte final
  nem autoriza novos geradores ou edições de arte do proprietário.

### Exceção pontual autorizada — ícones das mochilas do Armazém (29/12/2026)

- **Autorização e escopo:** a pedido explícito do proprietário, os dois itens de
  ampliação de mochila do Armazém passaram a exibir ícones de mochila próprios (vermelha
  e azul), em vez dos frames de aspersores de `Phase28Icons.png`. A referência ao
  Stardew Valley foi apenas funcional/cromática (mochila vermelha na primeira ampliação,
  azul na segunda, com fivela dourada); nenhum pixel, contorno ou paleta foi copiado,
  traçado ou recortado. Arte **provisória original** (`provisional`); nenhum asset
  autoral existente foi editado (`Phase28Icons.png` permanece intocado, incluindo os
  frames 28–30 de aspersores de mundo e o frame 31 de cultivo morto).
- **Método e arquivo:** script Python/Pillow próprio em
  `/tmp/opencode/build_backpack_icons.py` (fora do repositório), sem modelo externo, sem
  geradores bloqueados de `scripts/art/` e sem `CCCHAOS_OWNER_ART_GENERATION`;
  `src/CCChaos.Game/Content/Sprites/UI/BackpackIcons.png`, 32×16 RGBA, grade 2×1 de
  células 16×16, alfa binário {0,255}, sem AA/blur/gradiente. Frame 0: Mochila Grande
  vermelha (contorno vinho, corpo vermelho em 4 tons, alça marrom-escura, fivela dourada
  com brilho e sombra); frame 1: Mochila de Luxo azul (contorno azul-marinho, corpo azul
  em 4 tons, alça azul-clara, fivela dourada). 14 cores opacas originais. SHA-256:
  `8a07cb29cb9f3756910290574ef3cf52b36b165aa0246dac8f8892d91ad822a1`.
- **Preview (nearest-neighbor 8×, fora do pipeline):**
  `docs/phases/32/art/backpack-icons-preview-8x.png` (256×128, fundo neutro, SHA-256
  `17cf12ea9f90cd2c693fb2080225b963fe6123aec0799f3d9a505c8395d60cb5`).
- **Contrato e integração:** `Gameplay/Farming/BackpackIconAtlas.cs` (Game) declara
  `TextureAsset = "Sprites/UI/BackpackIcons"`, 32×16, célula 16, 2×1, 2 frames
  (`LargePackFrame=0`, `DeluxePackFrame=1`), `IsValidFrame` e `GetCell(int)` com rejeição
  fora de 0–1. `Content/Data/items.json` atribui `iconFrame` 0/1 e
  `iconTextureAsset: "Sprites/UI/BackpackIcons"` a `backpackLarge`/`backpackDeluxe`, sem
  alterar o atlas global de itens; `ItemCatalog` exige esse atlas para mochilas e o
  rejeita em outras categorias; `FarmingAssets` carrega a textura 32×16 e seleciona
  textura/recorte para os consumidores existentes (loja/armazém, inventário, hotbar e
  menus via `GetIconTexture`/`GetIconCell`). `Content/Content.mgcb` compila o PNG
  (`ColorKeyEnabled=False`); `Content/Manifests/assets.json` registra
  `sprite.ui.backpackicons` como `provisional`, categoria `sprite`, consumidor `runtime`;
  `ContentValidation/ContentValidator.cs` valida referência e dimensões 32×16
  (`AssetUsage.BackpackIconAtlas`).
- **Revisão e limites:** arte provisória, não final; revisão visual/manual em `./play` e
  aprovação estética permanecem exclusivas do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`). A exceção não autoriza novos geradores ou
  edições de arte do proprietário.
