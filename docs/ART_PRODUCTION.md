# Produção de arte — autoria, importação e validação

## Regra permanente

Toda arte final do CCChaos é criada pessoalmente pelo proprietário. Agentes
podem ler, importar, organizar, validar, recortar metadados e gerar previews,
mas não podem criar ou modificar artisticamente imagens.

A única autorização aceita pelos geradores históricos é a variável de ambiente
`CCCHAOS_OWNER_ART_GENERATION=1`, definida conscientemente pelo proprietário.
Ela não deve ser usada por agentes.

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
integração de cada arquivo explicitamente.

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
