# Direção de arte — CCChaos

Este documento fixa a gramática visual desejada e as regras para integrar as
artes criadas pelo proprietário sem quebrar os contratos do runtime. O estado
atual do jogo usa os atlas da Fase 25; desde a revisão de 25/12/2026, pixels
**provisórios originais** podem ser criados por agentes quando houver autorização
explícita, conforme `docs/ART_PRODUCTION.md` (D104). As referências de gênero
(Stardew Valley, Harvest Moon: Friends of Mineral Town e Harvest Moon DS) orientam
acabamento, densidade rural e legibilidade, não copiam sprites, mapas ou
composições.

## Autoria e política permanente

- **Toda arte final do CCChaos é criada pessoalmente pelo proprietário do
  projeto.** Agentes podem gerar/editar somente pixels provisórios originais,
  quando a tarefa atual ou o proprietário autorizar explicitamente; nunca
  redesenhar, recolorir, reamostrar, sobrescrever ou regenerar arte final alheia
  sem autorização. Arte provisória deve ser registrada como `provisional` no
  manifesto e na documentação.
- Pixels provisórios devem ser originais: sem copiar, traçar ou reutilizar
  sprites, mapas, personagens, composições ou paletas reconhecíveis de Stardew
  Valley ou de terceiros; respeitar dimensões, grades, margens, índices, âncoras,
  footprints, alfa binário e o pipeline de conteúdo/validação.
- Arte já existente pode ser carregada, organizada, validada e exibida em
  previews. Novas artes do proprietário só entram após pedido explícito de
  integração.
- Quando faltar uma arte e não houver autorização para pixel provisório, não
  invente substituta visual. Use um asset existente adequado ou mantenha a
  funcionalidade sem representação definitiva e informe dimensões, contrato de
  spritesheet e ponto de uso.
- Os scripts históricos de desenho estão bloqueados por
  `scripts/art/art_policy.py`; a auditoria completa está em
  `docs/ART_PRODUCTION.md`.
- A aprovação estética é exclusiva do proprietário. Não há percentual de
  fidelidade nem equivalência declarada com os jogos de referência.

## Escala e perspectiva

- Tiles de mundo: **16×16 px**, câmera top-down em três quartos; o topo do
  sprite fica mais alto que os pés e é ordenado pela base (feet anchor).
- Personagens: célula de **16×16 px** em folha 3×4 com margem 1 e espaçamento 2
  (`Player.png`/`Neighbor.png` = 54×72). Ferramentas usam células 32×32
  (`ToolPoses.png` = 128×480).
- `Terrain.png` mantém o contrato legado de **18×18**, usado apenas por
  fixtures; não redimensionar nem esticar para 16.
- Nenhuma arte é ampliada com bilinear/bicúbica. Previews usam vizinho mais
  próximo em 2×/3×; a captura de runtime usa a escala real da janela.

## Paleta e luz

- Luz principal no **topo/esquerda**, sombras deslocadas para azul/roxo.
- Contorno seletivo por família (`ink`, `ink_soft`, `outline_blue`), nunca
  preto puro universal em todos os materiais.
- As cores finais, rampas e motivos são decisão do proprietário. As referências
  de gênero não autorizam copiar paletas reconhecíveis.
- Grama, terra e caminho podem ter rampas sazonais próprias; a variação sazonal
  não deve ser apenas um tint global.
- Sombras de contato são opacas ou pontilhadas; transparência parcial não é
  usada como substituto de recorte em sprites.

## Regras por material

- **Grama:** base comum com tufos, flores e pedrinhas esparsos; evitar xadrez de
  16 px entre tiles. Transições de terra/água/areia/pedra usam bordas e cantos
  autorados, sem depender de rotação.
- **Terra/tilled/wet:** sulcos horizontais, bordas irregulares, brilho de água
  empoçada; o fundo seco idêntico é obrigatório nos quadros de cultivo para
  `FarmingAtlas.CreatePlantLayer` remover só o solo.
- **Água:** raso e fundo com variação, faixas de espuma na margem; não bloquear
  nem tornar farmável por causa da arte.
- **Árvores:** copa em massas lobadas, silhueta escura, três verdes + highlight,
  tronco com casca/raízes; copa não colide, apenas o tronco. Quatro estações
  reais: primavera florida, verão denso, outono dourado, inverno com neve/galhos.
- **Pedras:** planos, facetas, musgo e sombra de contato; footprint de colisão
  continua sendo a célula autorada, nunca a arte visual inteira.
- **Madeira/pedra/telhado:** tábuas com veios, telhas sobrepostas, luz superior;
  casas e móveis mantêm âncoras e footprints existentes.
- **Sprites:** silhueta legível a 1×, rosto expressivo, pés alinhados, mesmas
  roupas entre quadros. Player e ToolPoses mostram o mesmo protagonista; o
  vizinho tem chapéu de palha, cabelo grisalho e cardigã mostarda.
- **UI:** ícones 16×16, perspectiva consistente com o mundo, contraste alto
  sobre madeira/painel; fundos não competem com texto ou retrato.

## Contratos de atlas

| Atlas | Dimensão | Contrato resumido |
|---|---:|---|
| `Farming.png` | 128×64 | 8×4 células 16×16; ícones de itens e estágios |
| `FarmTerrain*.png` | 128×128 | 8×8; IDs semânticos 0–63 |
| `FarmhouseTerrain.png` | 128×128 | 8×8; piso/rug/parede/janela/sólido |
| `FarmProps*.png` | 256×128 | 16×8; árvores 3×4, pedras 2×2, arbustos |
| `Props.png` | 256×160 | recortes de `props.json` (casa, cama, baú etc.) |
| `Player.png` | 54×72 | 3×4, 16×16, margem 1, espaçamento 2; NPC usa o mesmo contrato quando receber atlas próprio |
| `ToolPoses.png` | 128×480 | 4 direções × 5 ferramentas × 3 fases |
| `Combat.png` | 160×96 | dummy, arcos e 6 quadros de gel |
| `Atmosphere.png` | 144×16 | 9 partículas/placa de previsão |
| `PlayerMenu.png` | 192×160 | ícones `(i%12*16, i/12*16)` |
| `TitleAtlas.png` | 384×208 | placa, botões, ícones, nuvens |
| `TitleLandscape.png` | 480×270 | cenário de título |
| `Terrain*.png` | 72×36 | legado 18×18, fixtures |
| `ShippingSummary.png` | 128×64 | 8×4 células 16×16 (32 frames): categorias 0–6, navegação/controles 7–12, lua/moeda/faísca 13–15, molduras/ornamentos 16–23, calendário/ledger 24–25, fundo noturno 26–31; sem texto embutido, alfa binário |
| `FishingIcons.png` | 128×64 | 8×4 células 16×16 (32 frames): itens de pesca em 0–29 (varas, iscas, acessórios, covo, peixes, lixo, algas, tesouros); frames 30–31 reservados/transparentes; alfa binário; `provisional` (D104/D105) |
| `HudCard.png` | 128×32 | 8×2 células 16×16 (16 frames, 10 usados): clima 0–4, estações 5–8, moeda 9; alfa binário; `provisional` (28/12/2026) |
| `BackpackIcons.png` | 32×16 | 2×1 células 16×16 (2 frames): 0 Mochila Grande vermelha, 1 Mochila de Luxo azul; alfa binário; `provisional` (29/12/2026) |
| `ForagingIcons.png` | 128×64 | 8×4 células 16×16 (32 frames, 20 usados: itens de coleta + `sap`); alfa binário; `provisional` (27/12/2026) |
| `ForagingSprites.png` | 256×128 | 8×4 células 32×32 (32 frames; 12–23 em uso para arbustos, musgo e overlay de evento; 0–11 aposentados em runtime); alfa binário; `provisional` (27/12/2026) |
| `EcologyTerrain*.png` | 128×128 | 8×8 tiles 16×16; quatro tilesets sazonais (`EcologyTerrain.png` + `Season1`–`Season3`); alfa binário; `provisional` (27/12/2026) |

Quadros de `Combat`, `ToolPoses`, `Farming` e `props.json` são contratos de
gameplay: mudanças de recorte exigem migração de metadados, Tiled, MGCB,
validador e testes na mesma entrega.

`ShippingSummary.png` (128×64, 32 células 16×16) é a exceção pontual autorizada da
Fase 29-B para o resumo noturno de remessas; o asset permanece `provisional` no
manifesto e sua aprovação estética é exclusiva do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`). Detalhes de fonte, proveniência e limites
estão em `docs/ART_PRODUCTION.md` e `docs/phases/29b/PHASE29B_REPORT.md`.

`FishingIcons.png` (128×64, 32 células 16×16, 30 usadas) é a arte provisória
original autorizada da Fase 30 — Pesca sob a política D104/D105; os itens de pesca
referenciam esse atlas por `iconTextureAsset` sem alterar `Phase28Icons.png`. A
fonte e o preview nearest-neighbor 8× estão em `docs/phases/30/art/`, e as 8
capturas runtime em `docs/phases/30/captures/`. O asset permanece `provisional` no
manifesto; a arte final e a aprovação estética são exclusivas do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

`HudCard.png` (128×32, 8×2 células 16×16, 10 frames usados) é a arte provisória original
do cartão superior do HUD (clima 0–4, estações 5–8, moeda 9), autorizada em 28/12/2026 e
inspirada apenas em função/legibilidade de gênero, sem copiar composição/paleta do
Stardew Valley; a moldura, o papel, os medalhões e o rodapé são desenhados em código no
Game (`DemoHudCardView`). A fonte, o SHA-256 e os previews/capturas runtime estão em
`docs/ART_PRODUCTION.md` e `docs/phases/32/art/`; o asset permanece `provisional` no
manifesto e a revisão visual/manual é exclusiva do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

`BackpackIcons.png` (32×16, 2 células 16×16: 0 Mochila Grande vermelha, 1 Mochila de
Luxo azul) é a arte provisória original autorizada em 29/12/2026 para os ícones das
ampliações de mochila no Armazém; o atlas próprio evita reutilizar os frames 28–30 de
`Phase28Icons.png` (aspersores de mundo). A fonte, o SHA-256 e o preview 8× estão em
`docs/ART_PRODUCTION.md` e `docs/phases/32/art/`; o asset permanece `provisional` no
manifesto e a revisão visual/manual é exclusiva do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`).

`ForagingIcons.png` (128×64, 8×4 células 16×16, 20 frames usados), `ForagingSprites.png`
(256×128, 8×4 células 32×32, 32 frames; 12–23 em uso para arbustos, musgo e overlay de
evento, 0–11 aposentados em runtime) e `EcologyTerrain*.png` (128×128, quatro tilesets
sazonais) são a arte provisória original autorizada da Fase 31 (D106). As árvores
silvestres reutilizam `FarmProps.png` via `WildTreeAtlas`; a fonte e os previews estão
em `docs/phases/31/art/` e os assets permanecem `provisional` no manifesto. A arte
final e a aprovação estética são exclusivas do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`); detalhes em `docs/ART_PRODUCTION.md` e
`docs/phases/31/PHASE31_REPORT.md`.

## Procedimento para pixel provisório original (revisão de 25/12/2026)

1. Confirmar autorização explícita na tarefa atual ou do proprietário e o contrato
   de dimensões/grade/âncoras/footprint.
2. Produzir pixel art original (sem copiar/compor a partir de terceiros), em alfa
   binário e sem blur/AA/bilinear; documentar método, paleta e proveniência.
3. Integrar no pipeline real (`Content.mgcb`, JSON/TMJ quando aplicável, manifesto
   com estado `provisional`, SHA-256 e consumidores), sem sobrescrever arte final
   existente sem autorização.
4. Validar com `ContentValidator`, testes e build; registrar previews
   nearest-neighbor e capturas runtime reais quando houver UI integrada.
5. Manter a aprovação estética e a arte final como responsabilidade do proprietário
   (`NOT VERIFIED` até revisão); não declarar o provisório como definitivo.

## Procedimento para nova arte do proprietário

1. O proprietário entrega o PNG e informa autoria/licença e o contrato desejado.
2. O agente valida dimensões, células, margem, espaçamento, alfa, âncoras e
   footprints contra o contrato real em `docs/ART_PRODUCTION.md`.
3. O arquivo é colocado no caminho de runtime e declarado no `Content.mgcb` se
   for um asset novo. Nenhum pixel é redesenhado, recolorido ou reamostrado.
4. Recortes, frames, animações e metadados são atualizados em JSON/TMJ/código,
   com testes de conteúdo e de integridade.
5. Previews usam vizinho mais próximo e apenas leem o arquivo final.
6. Rode o build para recompilar o XNB, valide o conteúdo e registre capturas
   runtime reais. A aprovação estética pertence ao proprietário.
