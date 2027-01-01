# Documentação — CCChaos

Este diretório reúne os contratos, decisões, guias, registros de fase e evidências do
projeto. Comece pelo [README do repositório](../README.md) para instalar, executar e
conhecer os controles; use esta página para saber **qual documento consultar e onde
cada coisa vive**.

## Ordem de leitura recomendada

1. **[PROGRESS.md](PROGRESS.md)** — comece pelas seções mais recentes para saber o que
   foi implementado, verificado e o que permanece pendente.
2. **[ARCHITECTURE.md](ARCHITECTURE.md)** — ownership Engine/Game, módulos, ciclo de vida
   e contratos vigentes.
3. **[GAME_DEVELOPMENT_GUIDE.md](GAME_DEVELOPMENT_GUIDE.md)** — como usar as APIs, mapas,
   conteúdo, input, save, testes e fluxo prático de desenvolvimento.
4. **[DECISIONS.md](DECISIONS.md)** — registro `Dnnn` de decisões arquiteturais,
   migrações e exceções.
5. **[ART_DIRECTION.md](ART_DIRECTION.md)** e **[ART_PRODUCTION.md](ART_PRODUCTION.md)** —
   direção visual, autoria exclusiva do proprietário e regras de importação/validação.
6. **[Licença](../LICENSE)**, **[THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md)** e o
   [relatório de licença da Fase 33](phases/33/PHASE33_LICENSE_REPORT.md) — The Unlicense
   para o material original, exceções de terceiros e auditoria/limitações do licenciamento.

## Estrutura da pasta

### Documentos canônicos (raiz de `docs/`)

Estes arquivos permanecem na raiz porque são referenciados diretamente pelas regras
permanentes do repositório (`AGENTS.md`) e pelos fluxos de continuidade entre sessões.

| Arquivo | Papel |
|---|---|
| [`PROGRESS.md`](PROGRESS.md) | Histórico datado de fases, evidências, limitações e próximos passos permitidos. |
| [`ARCHITECTURE.md`](ARCHITECTURE.md) | Fronteira Engine/Game, responsabilidades, subsistemas e contratos técnicos. |
| [`DECISIONS.md`](DECISIONS.md) | Decisões arquiteturais numeradas (`D001`…) e justificativas. |
| [`GAME_DEVELOPMENT_GUIDE.md`](GAME_DEVELOPMENT_GUIDE.md) | Guia prático de uso das APIs e convenções do projeto. |
| [`ART_DIRECTION.md`](ART_DIRECTION.md) | Gramática visual e regras de integração artística. |
| [`ART_PRODUCTION.md`](ART_PRODUCTION.md) | Política de autoria, importação, validação e geração bloqueada. |

### Subpastas

| Caminho | Conteúdo |
|---|---|
| [`phases/28/`](phases/28/) | Relatório e plano de testes da Fase 28 (`PHASE28_REPORT.md`, `PHASE28_TEST_PLAN.md`). |
| [`phases/29/`](phases/29/) | Relatório e plano de testes da Fase 29 (aceita formalmente, tag `phase-29`). |
| [`phases/29b/`](phases/29b/) | Relatório, plano de testes e arte/fonte/preview da Fase 29-B (resumo noturno de remessas). |
| [`phases/30/`](phases/30/) | Relatório, plano de testes, arte provisória/preview/fonte e capturas da Fase 30 (pesca; aceita em 26/12/2026, tag `phase-30`, arte provisória e Gate N documentado). |
| [`phases/30/captures/`](phases/30/captures/) | 9 capturas runtime reais da Fase 30 para revisão do proprietário (HUD, lançamento com barra de carga, minijogo, inventário e coleção com arte provisória). |
| [`phases/31/`](phases/31/) | Relatório, plano de testes, guia dos sete mapas ecológicos (`ECOLOGY_GROVE_MAP.md`), arte provisória/preview/fonte e capturas da Fase 31 (coleta silvestre e ecologia sazonal; aceita em 27/12/2026, tag `phase-31`; revisão multi-mapa e árvores via `FarmProps.png` registrada em adenda de 31/12/2026 e consolidada no corte final da Fase 32 (commits `1aba714`/`9cbd1d9`; a Fase 31 mantém a tag `phase-31`). |
| [`phases/31/captures/`](phases/31/captures/) | 15 capturas runtime reais da Fase 31 para revisão do proprietário nos sete mapas ecológicos (prado nas quatro estações, bosque com musgo/FarmProps, plantio no viveiro, cogumelos no sombrio, sebe no inverno e indisponível, praia seca/chuvosa, evento âmbar, inventário cheio/coletáveis e 480×270). |
| [`phases/32/`](phases/32/) | Fase 32 — Revisão estrutural e técnica abrangente (revisão contínua de 28/12/2026 a 31/12/2026, encerrada em 31/12/2026 com tag `phase-32`): relatório, linha de base, revisão de arquitetura, achados classificados, matriz de testes, validação de runtime e changelog; inclui os ajustes posteriores **Corrida automática (Auto Run)**, **HUD vertical de estamina e vida**, **leitura ao pairar**, **colapso obrigatório sob `--dev-tools`**, **repetição contínua ao segurar UseTool**, **janela de dicas apenas sob preferência**, **hotbar dinâmica no topo com Travar barra de ferramentas**, **HUD superior deslocada** e **cartão superior do HUD com data/estação/clima/horário/ouro e arte provisória original `HudCard.png`** (28/12/2026), além do **cheat de ouro no Developer Tools (página Ouro com créditos fixos de 100g a 1.000.000g pela Wallet real)**, da **borda natural da Fazenda sem tiles de pedra** e dos **itens do inventário jogados no chão em tiles livres sem sobreposição, com arrastar/soltar, coleta e save aditivo `DroppedItems`** e das **notificações de item recebido no HUD com sprite, nome em texto nítido sem duplicação, quantidade condicional, mesclagem, fade e empilhamento**, além da **janela de compra no estilo do Stardew Valley, com painel compacto sem abas nem legenda inferior, sem estoque/limite visíveis, ofertas esgotadas omitidas, feedback no cabeçalho, inventário sempre visível no rodapé em 1–3 linhas (12/24/36) e caixa de ouro à esquerda** (29/12/2026), além do **lançamento de pesca com barra de carga acima da cabeça, bóia tremendo por 0,8 s com `!` e fisgada por timing que inicia o minijogo, sem o antigo painel preto de diagnóstico na espera** (29/12/2026); encerramento formal em 31/12/2026 com commit, tag anotada `phase-32` e push de `main`/tag para `origin`, suíte final **2.036/2.036** testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0; identidade de versão 0.3.2 e build local gerada em `artifacts/release/0.3.2/`. |
| [`phases/33/`](phases/33/) | Fase 33 — Auditoria técnica, evolução da Engine e prova de reuso (executada em 31/12/2026 e **aceita/encerrada formalmente em 01/01/2027, com tag `phase-33`**; `main` e tag enviados ao `origin`): auditoria de reuso, matriz de paridade de capacidades, guia para novo jogo e relatório; dois `EXTEND` compatíveis na Engine, remediação de `F32-002`/`F33-004`, amostra independente **Lumen Drift Portability Sample 1.0.0** (somente `CCChaos.Engine` + MonoGame, sem referência ao `CCChaos.Game`) e **47 testes novos** (suíte **2.083/2.083** em Debug e Release; `--profile`/`--scene-cycles` rc=0; duas execuções isoladas da amostra com save/load e PNG 768×448 rc=0). No encerramento de 01/01/2027, a agenda do `farm.neighbor` ganhou rotina de Fazenda/casa com variante `winter:1` e 3 testes novos, e o corte final registrou **2.086/2.086** testes em Debug e Release. A atividade adicional de licenciamento (01/01/2027) adotou The Unlicense em [`LICENSE`](../LICENSE), reconciliou os documentos aplicáveis e registrou auditoria, limites e pendências em [`phases/33/PHASE33_LICENSE_REPORT.md`](phases/33/PHASE33_LICENSE_REPORT.md). |
| [`../artifacts/phase28-owner-review/`](../artifacts/phase28-owner-review/) | 15 capturas reais da Fase 28 para revisão do proprietário. |
| [`phases/29b/captures/`](phases/29b/captures/) | 8 capturas reais da Fase 29-B para revisão do proprietário. |
| [`planning/`](planning/) | Documentos de planejamento de longo prazo; não autorizam fases por si só. |
| [`operations/`](operations/) | Auditorias operacionais, como [`GITHUB_READINESS.md`](operations/GITHUB_READINESS.md) (snapshot histórico de 05/12/2026 com atualização de estado de 01/01/2027). |
| [`art/`](art/) | Evidências visuais, capturas de runtime e manifestos artísticos por fase. |

## Convenções

- **Canônico × histórico:** `PROGRESS.md` preserva relatórios datados; trechos antigos
  podem descrever estado superado. Confronte sempre com o código, os testes e as seções
  mais recentes.
- **Fases:** relatórios e planos de teste específicos ficam em `phases/N/`; o registro
  corrido e as evidências datadas continuam em `PROGRESS.md`.
- **Planejamento:** documentos em `planning/` são referência de sequência, não
  autorização automática para iniciar fases futuras.
- **Links:** use caminhos relativos ao arquivo atual. Ao mover um documento, atualize
  todas as referências no repositório (README, docs, código e testes).
- **Arte:** arquivos em `art/` são evidência histórica ou arte provisória; agentes não
  editam pixels nem substituem arte autoral do proprietário.
- **Alterações somente documentais** não justificam build ou regressão completa; ainda
  assim, verifique links e `git diff --check`.
