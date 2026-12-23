# Fase 29-B — capturas de runtime para revisão do proprietário

Pacote de **8 capturas reais** geradas pelo modo opt-in `--phase29b-capture`, em
Release, com save temporário isolado e sem anotações sobre o modal. São evidência de
runtime; **não constituem aceite visual**. A revisão estética/manual do proprietário
permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED`.

## Como foi gerado

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
SDL_AUDIODRIVER=dummy timeout 120 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase29b-capture /tmp/opencode/phase29b-capture-release
```

Saída observada: exit 0, `91 updates, 8 frames`, 8 PNGs gravados; save temporário em
`/tmp/ccchaos-phase29b-{pid}-{guid}` (nenhum save pessoal é acessado). Os arquivos
abaixo foram copiados desse diretório de saída para este pacote.

## Fixture real

- Dia **5** (apresentação "Primavera 6, ano 1"); 26 pilhas reais vendidas via
  `ShippingBin.SellAll`.
- Carteira: **500 → 3618**; total da remessa: **3118** gold.
- Categorias/linhas: colheitas **1933** (14 linhas), sementes **60** (2),
  fertilizantes **155** (3), aspersores **400** (2), mudas **450** (2), materiais
  **120** (3); 6 categorias na visão geral, sem categorias vazias.
- Visão geral: 1 página em UI 100% e 75%; 2 páginas em UI 150% (lógico 320×180).
- Detalhe de colheitas: 4 páginas em UI 100% e 75%; 5 páginas em UI 150%.

## Arquivos

| Arquivo | Dimensão | Estado |
|---|---|---|
| `01-overview-960x540.png` | 960×540 | Visão geral, UI 100%, página 1/1; total 3118 |
| `02-detail-crops-page1-960x540.png` | 960×540 | Detalhe de colheitas, UI 100%, página 1/4 |
| `03-detail-crops-page2-960x540.png` | 960×540 | Detalhe de colheitas, UI 100%, página 2/4, linha selecionada |
| `04-overview-480x270.png` | 480×270 | Visão geral compacta, UI 100% |
| `05-overview-ui150-page2-960x540.png` | 960×540 | Visão geral, UI 150%, página 2/2 |
| `06-detail-crops-ui150-page2-960x540.png` | 960×540 | Detalhe de colheitas, UI 150%, página 2/5, linha selecionada |
| `07-overview-ui75-960x540.png` | 960×540 | Visão geral, UI 75% |
| `08-detail-crops-ui75-page1-960x540.png` | 960×540 | Detalhe de colheitas, UI 75%, página 1/4 |

Todas em PNG RGBA 8-bit opaco (backbuffer efetivo), sem letterbox e sem anotações
adicionadas. Inspeção do agente: `Confirmar` aparece completo nas escalas 100/150/75
e em 480×270, sem clipping ou sobreposição; a arte noturna e o painel mantêm o mesmo
contrato visual. O atlas original de 128×64 está em
`src/CCChaos.Game/Content/Sprites/UI/ShippingSummary.png`, com fonte editável e
preview 8× em `../art/`.

## Limitações

- Apenas o estado `Pending` foi capturado; o estado vazio não abre modal por decisão de
  produto e `Dismissed` não é renderizado.
- Não há gamepad no repositório; input físico de mouse/teclado não é provado pelas
  capturas.
- O pacote é evidência de execução Linux/DesktopGL; Windows/Android não foram testados.
- Sem commit, tag ou push. Consulte
  [`../PHASE29B_REPORT.md`](../PHASE29B_REPORT.md)
  e [`../PHASE29B_TEST_PLAN.md`](../PHASE29B_TEST_PLAN.md).
