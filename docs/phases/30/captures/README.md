# Fase 30 — capturas de runtime para revisão do proprietário

Pacote de **9 capturas reais** geradas pelo modo opt-in `--phase30-capture`, em
Release, com save temporário isolado. São evidência de runtime da Fase 30 — Pesca
com a **arte provisória original** `FishingIcons.png`; **não constituem aceite
visual nem arte final**. A revisão estética/manual do proprietário permanece
`OWNER_VISUAL_REVIEW = NOT VERIFIED` e a arte final, `BLOCKED_OWNER_ASSET`.
O pacote foi atualizado em 29/12/2026 para incluir o lançamento com barra de carga
acima da cabeça e refletir a remoção do antigo painel preto de diagnóstico na espera.

## Como foi gerado

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
SDL_AUDIODRIVER=dummy timeout 120 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase30-capture /tmp/opencode/fishing-final-capture-I3zQFK
```

Saída observada: exit 0, `Encerramento normal: 92 updates, 9 frames; recursos
descartados.`; 9 PNGs gravados; save temporário isolado (nenhum save pessoal é
acessado). Log preservado em `/tmp/opencode/fishing-final-capture.log`. Os arquivos
abaixo foram copiados desse diretório de saída para este pacote.

## Fixture real

- Relógio pausado após fixar dia lógico **5** (10h, ensolarado) nas capturas de
  mundo, inventário e minijogo 960×540, dia lógico **130** (10h, ensolarado) na
  coleção e dia lógico **33** (10h, verão) no minijogo 480×270.
- Perfil `Produtor` / `Fazenda` / `Frutas`; estado de pesca com `carbonRod`
  equipada, `treasureBait` e `bobber` acoplados; hotbar selecionada no slot 0.
- HUD de mundo: `farm.lake` com `bass` em espera (profundidade 2, timer 2,6 s) e
  `farm.eastPond` com `sunfish` em mordida (profundidade 1, timer 0,62 s).
- Lançamento/carregamento (09): mesmo lago, fase `Casting` com força 0,995
  (mostra a barra cheia acima da cabeça e o texto `Máx`), sem painel preto de
  diagnóstico.
- Inventário 100%: 12 pilhas de pesca (`carbonRod`, `bambooRod`, `fiberglassRod`,
  `bait` 12, `lureBait` 8, `treasureBait` 4, `bobber`, `spinnerTackle`, `crabPot` 2,
  `sunkenChest`, `ancientCoin`, `oldBoot`). Inventário 150%: `fiberglassRod`, iscas,
  acessórios, `crabPot`, lixo, algas e madeira em 12 pilhas.
- Coleção → Peixes: 14 registros cobrindo todas as `CatchSpecies`, com contagens,
  tamanhos, qualidades, dias, regiões e métodos variados (incluindo capturas por
  covo para `carp`/`perch` e especiais em qualidade Iridium).
- Minijogo 960×540: `bass` no Grande Lago, profundidade 2, tamanho 61,2 cm;
  minijogo 480×270: `goldenKoi` no Grande Lago, profundidade 4, tamanho 97,6 cm.
  Ambos usam seed buscada para exibir peixe e tesouro simultaneamente, com tesouro
  ainda não coletado e separado visualmente do peixe.

## Arquivos

| Arquivo | Dimensão | Estado |
|---|---|---|
| `01-hud-espera-lago-960x540.png` | 960×540 | HUD de espera no Grande Lago (bóia/linha no mundo, sem painel preto), UI 100%, vara/isca/acessório equipados |
| `02-hud-mordida-lago-leste-960x540.png` | 960×540 | HUD de mordida no Lago Leste (bóia tremendo e `!` sobre o jogador, sem painel preto), UI 100% |
| `03-minijogo-peixe-tesouro-960x540.png` | 960×540 | Minijogo com `bass` e tesouro, UI 100%, ícone da espécie e barra |
| `04-inventario-equipamento-960x540.png` | 960×540 | Inventário 100% com varas, iscas, acessórios, covo, tesouros e lixo |
| `05-colecoes-peixes-960x540.png` | 960×540 | Coleções → Peixes 100%, resumo e registros com ícones provisórios |
| `06-inventario-ui150-960x540.png` | 960×540 | Inventário 150% com itens de pesca, lixo e algas |
| `07-colecoes-peixes-ui75-960x540.png` | 960×540 | Coleções → Peixes 75%, resumo e registros com ícones provisórios |
| `08-minijogo-peixe-tesouro-480x270.png` | 480×270 | Minijogo compacto com `goldenKoi` e tesouro, UI 100% |
| `09-carregamento-lancamento-960x540.png` | 960×540 | Lançamento/carregamento no Grande Lago: barra cheia vermelho→verde acima da cabeça e texto `Máx`, UI 100% |

Todas em PNG RGBA 8-bit opaco (backbuffer efetivo), sem letterbox e sem anotações
adicionadas. Inspeção visual do agente: os ícones provisórios aparecem na hotbar,
no inventário e na coleção em 100/150/75 e 480×270; os HUDs de espera/mordida e os
dois minijogos exibem peixe, barra e tesouro; a página de coleção foi ajustada
(resumo e linhas abaixo do cabeçalho genérico) e não apresenta mais sobreposição
com o ícone/título. A arte provisória está em
`src/CCChaos.Game/Content/Sprites/Fishing/FishingIcons.png`, com fonte editável e
preview 8× em `../art/`; o registro completo está em `docs/ART_PRODUCTION.md`.

## Limitações

- As capturas provam apenas os estados estáticos de fixture renderizados pelos
  passes normais do jogo; não provam input físico de teclado/mouse, áudio,
  transições de gameplay nem execução em Windows/Android. A captura 09 mostra a
  barra cheia e `Máx` acima da cabeça; a 02 mostra a bóia com `!` e sem o antigo
  painel preto de diagnóstico — ambas foram apenas inspecionadas como imagens
  estáticas nesta entrega.
- O modo de captura oculta diagnósticos/dicas; a faixa de dica não aparece, mas
  hotbar, HUD de pesca, minijogo, inventário e coleção são desenhados normalmente.
- Não há gamepad no repositório (N/A).
- A arte é **provisória**, não final; a aprovação estética final é exclusiva do
  proprietário. A Fase 30 foi **aceita formalmente pelo proprietário em 26/12/2026**,
  com commit local e tag anotada `phase-30` (sem push), preservando o atlas
  provisório e os registros do agente (`NOT VERIFIED`/`PARTIAL`). Consulte
  [`../PHASE30_REPORT.md`](../PHASE30_REPORT.md) e
  [`../PHASE30_TEST_PLAN.md`](../PHASE30_TEST_PLAN.md).
