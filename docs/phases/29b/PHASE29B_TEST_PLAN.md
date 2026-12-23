# Fase 29-B — Resumo Noturno de Remessas — Plano de Testes

**Data:** 22/12/2026
**Referência:** `main` / `918923d` (`phase-29`) mais alterações não commitadas da 29-B.
**Escopo:** lote complementar isolado; a Fase 29 permanece aceita; a Fase 30 não foi
iniciada nem autorizada.

## 1. Camadas de verificação

| Camada | O que prova | O que não prova |
|---|---|---|
| Testes puros/domínio (`ShippingSummaryTests`) | Taxonomia, snapshot, reconciliação, datas/IDs, validação, fallback legado, idempotência e round-trip JSON em diretório temporário | Renderização, input físico ou percepção visual |
| Testes de layout (`ShippingSummaryLayoutTests`) | Geometria adaptativa, paginação, contenção, não sobreposição e hit testing idêntico ao desenho | Aparência final, fontes no dispositivo ou interação física |
| Validação de conteúdo (`--validate-content`) | JSON, mapas, referência do novo atlas no MGCB, manifesto, dimensões 128×64 e localização/fixture | Compilação XNB de todos os assets, glifos ou áudio |
| Build/testes Debug e Release | Compilação sem warnings e regressão da suíte (1.746 casos) | Qualidade visual ou desempenho estável |
| Smoke Release isolado | Inicialização, cena, descarte e encerramento com save temporário | Visual, áudio, FPS ou colisão em runtime |
| Captura runtime opt-in | 8 quadros reais do resumo em escalas/resoluções distintas | Aceite estético, input físico ou gamepad |
| Revisão manual do proprietário | Aceite funcional/visual final (pendente) | — |

Sempre use **save isolado** (`--save-directory <dir temporário>` ou o save temporário
criado pelo modo de captura). Nunca use save pessoal nem os PNGs de referência do
projeto.

## 2. Comandos executados

Exporte o SDK antes dos comandos:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
```

Baseline anterior à 29-B: **1.736** testes em Debug e Release. Contagem observada após
a 29-B:

```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --validate-content src/CCChaos.Game
SMOKE_DIR="$(mktemp -d /tmp/opencode/phase29b-smoke-XXXXXX)"
SDL_AUDIODRIVER=dummy timeout 90 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --frames 180 --save-directory "$SMOKE_DIR"
SDL_AUDIODRIVER=dummy timeout 120 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase29b-capture /tmp/opencode/phase29b-capture-release
git diff --check
```

Resultados observados em 22/12/2026: builds Debug/Release **0 warnings/0 erros**;
testes Debug e Release **1746/1746 passed, 0 failed, 0 skipped**; validação de conteúdo
**0 erros/0 avisos**; smoke Release exit 0 (**239 updates, 180 frames**, descarte
limpo); captura Release exit 0 (**91 updates, 8 frames**, 8 PNGs); `git diff --check`
limpo. Logs em `/tmp/opencode/phase29b_*.log`.

O modo de captura exige diretório absoluto ausente ou vazio, recusa conflitos com
outros modos/saves/`--personal`/`--dev-tools` e usa save temporário isolado.

## 3. Cobertura automatizada

### `tests/CCChaos.Engine.Tests/ShippingSummaryTests.cs`

1. `CategoryCatalogIsDeterministicAndClassifiesRealItems` — ordem fixa das categorias,
   classificação de itens reais (incluindo `wood`/`stone`/`slime` em `materials`) e
   `other` como fallback.
2. `SellAllRecordsCategorizedSnapshotAndReconcilesWallet` — venda real no dia 9 com
   total 669, totais por categoria (crops 249, seeds 20, fertilizers 60, sprinklers 100,
   saplings 200, materials 40), carteira 500→1169, entrada `shipping-payment:9`,
   metadados/datas e estado `Pending`.
3. `SellAllDayZeroUsesZeroShipmentDateAndTicks` — dia zero não gera data negativa nem
   quebra ticks/IDs.
4. `ReportPreservesPersistedPricesAndKeepsDifferentUnitPricesSeparate` — alterar
   `EconomyPricing` para 9999 não recalcula o relatório; mesmo item/qualidade com
   preços 35 e 40 permanece em linhas distintas; qualidade `Gold` e total preservados.
5. `LegacySummaryWithoutMetadataFallsBackToCategoriesAndDefaultIdentity` — save legado
   sem metadados/categorias continua válido e classificado pelo catálogo, com datas/IDs
   padrão.
6. `SummaryValidationRejectsInvalidMetadataCategoriesAndStates` — rejeita IDs
   inválidos, estados/datas/categorias inválidas ou duplicadas, totais incoerentes,
   linhas sem categoria com `Categories`, nulos e categorias vazias.
7. `SellAllRetryIsIdempotentAndDoesNotDuplicateSummaryOrCredit` — repetir a venda não
   duplica crédito nem snapshot.
8. `NewSnapshotRoundTripsPendingAndPersistsDismissedWithoutChangingWallet` — JSON/load
   real em diretório temporário; `Pending` round-trip; `Dismissed` persistido e oculto;
   carteira/ledger inalterados.

### `tests/CCChaos.Engine.Tests/ShippingSummaryLayoutTests.cs`

- Paginação da visão geral (omite linhas vazias) e clamp da página no detalhe/última
  página.
- Painel adaptativo e controles dentro do painel em 320×200, 480×270, 800×600 e
  1280×720.
- Linhas não se sobrepõem entre si nem ao rodapé.
- `RowAt` coincide com os retângulos desenhados e rejeita gaps/rodapé.
- Viewport 1280×720 não estica o painel (420×206, menos da metade da tela).

### Conteúdo e localização

- `ContentValidatorTests` (fixture legado com as 14 chaves novas Shipping*) e
  `TitleIntegrationTests` validam `TitleText` com 250 chaves/idioma.
- `ContentValidator` valida `sprite.ui.shippingsummary` (128×64) e a referência ao
  atlas no `Content.mgcb`; `--validate-content` confirma 0 erros/0 avisos.

## 4. Roteiro manual para o proprietário (save isolado)

Use uma sessão com save temporário (`--save-directory <tmp>`). Anote o resultado
funcional e a avaliação visual; a aprovação estética é exclusiva do proprietário.

1. **Preparação do resumo:** deposite itens de categorias diferentes na caixa de
   remessa (ex.: colheitas, sementes, fertilizantes, aspersores, mudas, madeira/pedra/
   slime) e durma. Alternativamente, use o save de captura apenas como referência
   visual.
2. **Visão geral (sono e colapso):** após a transição diária, confirme que o resumo
   abre automaticamente antes do controle livre; confira cabeçalho com data da manhã
   seguinte, `ShipmentDate` no tooltip e total geral igual ao valor creditado. Não deve
   haver categorias vazias; o total geral deve bater com o saldo/ledger D+1.
3. **Categorias e detalhe:** abra cada categoria e confira nome localizado, ícone,
   quantidade exibida uma vez, qualidade/variante, preço unitário aplicado e total à
   direita. Verifique que itens com preços diferentes estão em linhas separadas e que
   o detalhe não recalcula preços ao reabrir.
4. **Paginação e adaptação:** teste com muitas linhas (rolagem/roda, `Next`/`Previous`,
   setas/hotbar) e em resoluções/escalas diferentes (ao menos 480×270, 960×540 e UI
   75/100/150%). O painel não deve cortar linhas, encobrir rodapé/botões nem esticar
   pelo viewport inteiro; o clique deve acertar exatamente a linha/botão desenhado.
5. **Mouse/teclado:** clique em linha/botão, setas para selecionar, `Confirm`/Enter/X
   para abrir/confirmar, `Esc`/`E` para voltar do detalhe à visão geral e fechar;
   confirme que o fundo de gameplay não recebe input enquanto o modal está aberto.
6. **Dispensa e persistência:** confirme/fechar (`Confirmar`/`X`); salve e recarregue
   (F5/F9 ou retome a sessão) e verifique que o resumo `Dismissed` não reaparece. Em
   outro ciclo, salve com o resumo `Pending` (antes de confirmar), recarregue e veja o
   resumo reaparecer sem novo crédito. Pague/retire/recarregue algumas vezes e confirme
   que carteira e ledger não mudam.
7. **Idempotência e falha:** force/observe um retry da transição diária ou salve logo
   após a liquidação; deve haver um único crédito e um único resumo. Relate qualquer
   notificação de falha de save sem perda de estado.
8. **Estado vazio:** durma sem remessas (ou com valor zero). O modal não deve abrir nem
   mostrar dados de dias anteriores; a economia e outras notificações noturnas devem
   continuar normais.
9. **Legado e limites:** carregue um save anterior à 29-B; o resumo legado deve abrir
   com classificação por fallback e datas/IDs padrão. Confirme que não há suporte a
   gamepad no build atual (N/A).
10. **Regressão visual:** confira as capturas em
    [`captures/README.md`](captures/README.md)
    e o atlas/preview 8× em `docs/phases/29b/art/`. Registre aprovação ou ajustes;
    enquanto isso o estado estético permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` e o
    asset `provisional`.

## 5. Limitações conhecidas

- **Gamepad:** ausente no repositório; não implementado/não verificado.
- **Aprovação visual do proprietário:** `NOT VERIFIED` (capturas reais são evidência
  de runtime, não aceite estético).
- **Interação física real:** o agente não executou cliques/teclas físicos de ponta a
  ponta; os caminhos de domínio, geometria e desenho foram cobertos por testes +
  captura runtime.
- **Estado vazio:** não há captura de modal vazio porque o produto não o abre.
- **Plataformas:** apenas Linux/DesktopGL foi executado; Windows/Android não testados.
- **Sem mutações Git:** o working tree mantém as alterações 29-B; nenhuma tag, commit
  ou push foi criado, e a Fase 30 não foi iniciada.
