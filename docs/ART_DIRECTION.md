# Direção de arte — CCChaos

Este documento fixa a gramática visual da Fase 26 e as regras para acrescentar
arte sem quebrar os contratos do runtime. As referências de gênero (Stardew
Valley, Harvest Moon: Friends of Mineral Town e Harvest Moon DS) orientam
acabamento, densidade rural e legibilidade, não copiam sprites, mapas ou
composições.

## Autoria e política permanente

- **Toda arte final do CCChaos é criada pessoalmente pelo proprietário do
  projeto.** Agentes e ferramentas não devem gerar, redesenhar, recolorir,
  reamostrar, alterar pixels ou regenerar automaticamente esses arquivos.
- Arte já existente pode ser carregada, organizada, validada e exibida em
  previews. Novas artes do proprietário só entram após pedido explícito de
  integração.
- Quando faltar uma arte, não invente substituta visual. Use um asset existente
  adequado ou mantenha a funcionalidade sem representação definitiva e informe
  dimensões, contrato de spritesheet e ponto de uso.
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
- Rampas mestras em `scripts/art/generate_phase26_art.py`:
  - pele `#EFB580 → #FFD09C / #C48058`
  - cabelo `#693F26 → #945C34 / #442A1F`
  - camisa `#3F804A → #5BA35C / #2A5B3A`
  - calça `#344F80 → #496CA1 / #22355E`
  - madeira `#8B5B36 → #B57D4B / #5E3A27`
  - pedra `#777771 → #9E9D94 / #525251`
  - água `#1F4E6C / #2A6F8B → #4B9AAE / #9BE0DF`
  - areia `#CCB57E → #E6D09B / #A38B5E`
- Grama, terra e caminho têm rampas sazonais próprias (primavera, verão,
  outono, inverno); a variação sazonal não é um tint global.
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
| `Player.png` / `Neighbor.png` | 54×72 | 3×4, 16×16, margem 1, espaçamento 2 |
| `ToolPoses.png` | 128×480 | 4 direções × 5 ferramentas × 3 fases |
| `Combat.png` | 160×96 | dummy, arcos e 6 quadros de gel |
| `Atmosphere.png` | 144×16 | 9 partículas/placa de previsão |
| `PlayerMenu.png` | 192×160 | ícones `(i%12*16, i/12*16)` |
| `TitleAtlas.png` | 384×208 | placa, botões, ícones, nuvens |
| `TitleLandscape.png` | 480×270 | cenário de título |
| `Terrain*.png` | 72×36 | legado 18×18, fixtures |

Quadros de `Combat`, `ToolPoses`, `Farming` e `props.json` são contratos de
gameplay: mudanças de recorte exigem migração de metadados, Tiled, MGCB,
validador e testes na mesma entrega.

## Procedimento para nova arte

1. Desenhe no gerador determinístico ou em fonte editável equivalente, com
   paleta documentada acima; não use material proprietário.
2. Preserve dimensões, índices, âncoras, footprints e semântica de colisão.
3. Rode `python3 scripts/art/generate_phase26_art.py`; ele também reaplica a
   arte após uma regeneração de geometria da Fase 25.
4. Rode `dotnet test` (inclui `ArtAssetTests`), `./play --validate-content` e
   inspecione o contact sheet em `docs/art/26/previews/`.
5. Registre capturas runtime reais e limitações; aprovação estética pertence ao
   proprietário, não a métricas automáticas.
