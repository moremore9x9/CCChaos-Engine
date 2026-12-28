<img width="100" height="100" alt="starCCChaosDrop" src="https://github.com/user-attachments/assets/8f9128fc-7a82-49b1-8093-01137efff274" />

**CCChaos Engine** é uma engine 2D especializada, escrita em C#/.NET 10 sobre MonoGame DesktopGL, e **CCChaos.Game**, a demo jogável que a exercita. O repositório contém os dois produtos em desenvolvimento conjunto: uma biblioteca de mecanismos reutilizáveis e um jogo DesktopGL com título, catálogo de partidas, fazenda, NPCs, combate simples e menu do jogador.

O projeto é inspirado funcionalmente em Stardew Valley, mas **não é afiliado, endossado ou patrocinado pela ConcernedApe ou pelo Stardew Valley**. Todo o código, arte, áudio e texto originais do projeto são próprios; a única fonte incorporada é DejaVu Sans, sob sua licença.

> **Estado:** desenvolvimento ativo, sem promessa de estabilidade de API ou de jogo final. A versão atual é **0.2.9**. A Fase 25 é a baseline marcada; a Fase 28 foi aceita pelo proprietário em 18/12/2026, com qualidade, fertilizantes, aspersores, árvores frutíferas, morte sazonal externa (inclusive cultura pronta para colher) e uma estufa jogável a oeste da casa — acessível por porta interativa (`CheckAction`) nos dois lados — com estado normal restaurado e gate técnico `Unrestored/Restored` no portal, na troca por F3 e no plantio, usando arte provisória/reutilizada (`Phase28Icons.png`, `FruitTrees.png`, `FarmGreenhouse.png`, mapa/tiles da estufa). Em 18/12/2026, a pedido explícito do proprietário, os recortes de baú, casa e cama em `Props.png` foram refinados visualmente pelo agente sem alterar dimensões, crops, mapas, JSON ou código (demais recortes preservados; aprovação estética continua pendente). O plantio de árvores frutíferas usa a muda no solo **não arado** da fazenda (3×3 livre) ou nas posições periféricas da estufa restaurada; o centro da estufa segue sem evidência e não há narrativa de restauração definida. O launcher de repositório `./play` habilita o painel por padrão em um sandbox temporário novo; execução direta do Game e pacotes públicos continuam desabilitados sem `--dev-tools`. As 15 capturas reais da Fase 28, com fixtures e limitações, estão em [`artifacts/phase28-owner-review/README.md`](artifacts/phase28-owner-review/README.md); a revisão visual do proprietário não foi executada (`OWNER_VISUAL_REVIEW = NOT VERIFIED`). Em 18/12/2026, o lote técnico de estabilização pré-Fase 29 passou a rasterizar mundo e UI na resolução do destino com um único `RenderTarget2D` redimensionável, corrigindo a minificação destrutiva da UI abaixo de 100% e a escala duplicada de ícones; a Fase 29 completou a economia rural sobre a base existente: a Engine recebeu `ContainerTransaction` (transação atômica de contêineres usada por baú, economia e comércio) e `DeterministicRandom` (SplitMix64 para ofertas estáveis); o Game tem preços autorados em `Content/Data/economy.json` (40 itens), carteira imutável de 500 de ouro iniciais com ledger limitado e ganhos vitalícios separados, trocas atômicas e idempotentes de compra/venda direta, lojas com horários/dias/estação/desbloqueio/estoque/limites (`farm.store`), comprador NPC (`farm.buyer`) e comerciante itinerante determinístico persistido (`farm.itinerant`), além da remessa diária (sequência de envios sem slots fixos, clique esquerdo envia a pilha, clique direito envia uma unidade, somente o último grupo homogêneo pode ser recuperado no mesmo dia, os envios anteriores ficam pendentes para a venda noturna, pagamento na manhã seguinte e resumo paginado com saldo antes/depois e vendas diretas). O HUD do dinheiro mostra apenas `{0}g` no topo direito abaixo do relógio, seguindo o layout do Stardew Valley; o menu de inventário mostra fazenda, saldo atual e data no canto inferior direito, sem os textos de Remessa/Ganhos. O save v1 preserva os novos campos de forma opcional/migrável. A caixa de remessa ocupa o antigo local da caixa de ferramentas, com as ferramentas à sua esquerda; a pixel art própria do atlas `Props.png` foi refeita em 20/12/2026 a pedido explícito do proprietário, com aprovação estética ainda pendente. A Fazenda ganhou o segundo NPC interativo `farm.traveler` (diálogo e agenda, sem comércio) e, em 22/12/2026, o comerciante itinerante passou a ser o NPC `farm.itinerant` na Fazenda (a mesa da casa ficou decorativa), com revisão de save `phase29-2` e reconciliação de `phase29-1`/`phase25-1`. Nessa data o proprietário autorizou o refinamento pontual do armazém (`rack` em `Props.png`) e da previsão do vale como TV retrô (frame `ForecastBoard` em `Atmosphere.png`), e o modal comercial deixou de exibir botão de ação "Fechar" duplicado quando não há itens. A revisão Engine × Game extraiu para a Engine a linha de visão em grade (`TileCollision.HasLineOfSight`), a geometria de tooltip (`CCChaos.Engine.UI.TooltipPlacement`) e `DeterministicRandom.NextSingle()`, e o painel de desenvolvedor passou a reutilizar `ScrollWindow`; a suíte ficou em 1.736/1.736 testes em Debug e Release, validação de conteúdo 0/0, smoke isolado e ciclos de 28/112 dias. A Fase 29 foi **aceita formalmente pelo proprietário em 22/12/2026** e marcada com a tag anotada `phase-29` no commit local de consolidação; ainda não há remessa por NPC, profissões ou arte final. Em 22/12/2026, o lote complementar **Fase 29-B — Resumo Noturno de Remessas** passou a exibir automaticamente, após sono ou colapso, um resumo por categorias reais com visão geral e detalhe paginados (ícone, qualidade/variante, quantidade uma vez, preço unitário aplicado e total à direita), snapshot imutável reconciliado com o crédito D+1 e persistência `Pending`/`Dismissed` (`Dismissed` não reaparece no reload e não paga de novo), usando a arte original provisória `ShippingSummary.png` (128×64, 32 células 16×16); a suíte subiu para **1.746/1.746** testes em Debug e Release, com 8 capturas reais em [`docs/phases/29b/captures/README.md`](docs/phases/29b/captures/README.md), revisão visual/manual do proprietário `NOT VERIFIED` e alterações 29-B ainda sem commit/tag/push (a Fase 29 e a tag `phase-29` permanecem preservadas). Em 25/12/2026 a **Fase 30 — Pesca** foi implementada e verificada tecnicamente: duas regiões de água em dados (`farm.lake` e `farm.eastPond`), 19 espécies (12 peixes, 2 especiais, 3 lixos e 2 algas), minijogo determinístico com 5 perfis e 10 dificuldades, tesouros, três varas, três iscas, dois acessórios, covos passivos, qualidade/tamanho/coleção, HUD/feedback textual, integração com loja, venda direta, remessa D+1, carteira/ledger, save aditivo e transição diária; a Engine recebeu `DeterministicRandom` estendido, `HoldInputTracker`, `FixedStepTimeline`, `SimulationPauseController` e `TileGridQuery`. Sob a política D104/D105 e autorização explícita, os 30 itens de pesca receberam o atlas provisório original `FishingIcons.png` (128×64, 30 ícones originais, manifesto `provisional`) e foram geradas 8 capturas runtime reais em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md), com fonte/preview em `docs/phases/30/art/`. A suíte está em **1.796/1.796** testes em Debug e Release, com `--validate-content` 0/0, smoke Release isolado e captura Release isolada rc=0; a Fase 30 ainda não tinha sido aceita até aquele momento (entregáveis do agente do gate N concluídos, mas aprovação estética/manual do proprietário `NOT VERIFIED`; arte final `BLOCKED_OWNER_ASSET`; gate E `PARTIAL`) e as alterações ainda estavam sem commit/tag/push. Em 26/12/2026, o modal de comércio passou a usar abas **Comprar/Inventário**: Comprar exibe somente as ofertas do comerciante em até 4 linhas visíveis (4 em 480×270/800×600; 2 em 320×200), com sprite do item à esquerda, nome e preço à direita, barra de rolagem lateral (setas, trilho e polegar arrastável) e roda do mouse (que desce a seleção item a item), sem botões Próxima/Anterior nem controles `Comprar` ou `- quantidade +`; Inventário, à direita de Comprar, mostra o inventário real completo de 12 slots em uma linha (estilo baú). Na aba Comprar, clique esquerdo numa oferta compra **1 unidade** e a seleciona; a tecla `X` (`CheckAction`) compra 1 unidade da oferta selecionada; pressionar o botão direito numa oferta compra 1 unidade na hora e mantê-lo pressionado repete a compra de 1 em 1 (a partir de >650 ms, reiniciando 600 ms a cada repetição, como a sondagem do `ShopMenu` 1.6), acumulando o item comprado no cursor até estoque/ouro/limite/espaço, quando a repetição para; o detalhe mostra só o preço unitário. Na aba Inventário, itens aceitos pelo comerciante vendem por clique esquerdo (pilha inteira), clique direito (1 unidade) ou Shift+clique direito (metade arredondada para cima), com crédito imediato e um único lançamento no ledger; não aceitos ficam esmaecidos; item comprado no cursor só move/empilha em destinos compatíveis, e fechar devolve a pilha ou bloqueia sem perda; a guarda de UI de 180 ms protege compras iniciais, `CheckAction` e vendas, mas não os tiques repetidos da compra segurada. A suíte subiu para **1.825/1.825** testes em Debug e Release, com `--validate-content` 0/0 e smoke Release isolado; a inspeção visual/manual do agente permanece `NOT VERIFIED`, mas em 26/12/2026 o proprietário declarou a Fase 30 aceita formalmente e o corte foi consolidado em commit local com a tag anotada `phase-30`, sem push; a arte de pesca permanece provisória (arte final exclusiva do proprietário). Em 27/12/2026 a **Fase 31 — Coleta Silvestre e Ecologia Sazonal** foi implementada e verificada tecnicamente sobre `33dcbb5` (`phase-30`) e, na mesma data, o proprietário declarou a fase **aceita formalmente**, consolidada em commit local e marcada com a tag anotada `phase-31` (sem push): catálogo data-driven `Content/Data/foraging.json` v1 (19 itens `Forage` + `sap`, 9 pools sazonais/regionais/clima/evento), domínio em `Gameplay/Foraging` (spawn noturno determinístico no ponto canônico da transição diária com orçamento diário 6/semanal 24, máximo ativo 24, espaçamento 2, expiração 3 dias, distância mínima 3 do jogador, alcançabilidade e ocupação; coleta atômica com inventário cheio preservando a fonte; arbustos sazonais persistentes; costa por areia/água e clima; três árvores silvestres originais com plantio/estágios/inverno/competição 3×3/madeira/seiva/sementes e `futureTapperProducts` só como metadado; musgo em árvores elegíveis; evento original `amberBloom` “Florescimento Âmbar” determinístico com bônus de musgo reversível e sem destruir árvores), integração ao inventário/`ContainerTransaction`, economia/remessa (90 itens, `ItemCategory.Forage`, `farm.store`/`farm.buyer` aceitam `forage`, categoria **Coleta** no menu, feedback textual) e save aditivo `ForagingSaveData` (saves 28–30 migram; árvores autoradas derrubadas permanecem removidas). A Engine recebeu `TileGridQuery` estendido (`GridReachability`, `Reachable`, `SelectCandidates`; testes Engine-only) e o jogo ganhou o mapa jogável **Bosque Ecológico** (`EcologyGrove.tmj`, 60×42, 7 zonas) acessível pela trilha sul da Fazenda (`x=60..61`, `y=59..74`) até o gatilho de contato `toEcologyGrove` em `(60,74)` (`requiresInteraction: false`), com fade out/fade in de área reutilizando `ScreenFade` (`_areaFade`, também aplicado a portas e portais, inclusive o retorno interativo `toFarm` em `(3,36)`) e arte original provisória (`ForagingIcons.png`, `ForagingSprites.png`, `EcologyTerrain*.png`, manifesto `provisional`; geradores históricos bloqueados não executados). A suíte está em **1.895/1.895** testes em Debug e Release, com `--validate-content` 0/0, smoke Release isolado, captura Release isolada com 12 PNGs byte-idênticos em [`docs/phases/31/captures/README.md`](docs/phases/31/captures/README.md), mapa documentado em [`docs/phases/31/ECOLOGY_GROVE_MAP.md`](docs/phases/31/ECOLOGY_GROVE_MAP.md) e relatório/plano em [`docs/phases/31/PHASE31_REPORT.md`](docs/phases/31/PHASE31_REPORT.md); a Fase 31 foi **aceita formalmente pelo proprietário em 27/12/2026** (commit local e tag `phase-31`, sem push), com a arte provisória preservada (não final) e os registros técnicos do agente (revisão estética/manual, percurso físico e observação manual do fade `NOT VERIFIED`; gate O `PARTIAL`) mantidos como histórico. Em 28/12/2026 foi iniciada a **Fase 32 — Revisão estrutural e técnica abrangente**, contínua e ainda em andamento, com linha de base real, auditoria inicial e achados classificados em [`docs/phases/32/PHASE32_REPORT.md`](docs/phases/32/PHASE32_REPORT.md) (sem alterações de código nesta primeira entrega); Fases 33+ não iniciadas. Em 28/12/2026, a pedido do proprietário, o menu Opções ganhou **Corrida automática** (`Auto Run`, padrão ligado): correr passa a ser o movimento normal e `Shift` desacelera para caminhada; a preferência fica em `title-options.json` e catálogos antigos carregam com a opção ligada (Engine **KEEP**; **1.900/1.900** testes em Debug e Release). Também em 28/12/2026, a pedido do proprietário, o HUD de estamina/vida passou a usar barras verticais originais desenhadas em código no canto inferior direito, no estilo do Stardew Valley: energia 12×72 à direita, vida 12×54 à esquerda (gap de 2 px), placas `E`/`H`, sem texto numérico; em escalas altas que colidiriam com a hotbar, as barras sobem para acima dela; ao passar o mouse sobre a barra de estamina ou de vida visível, aparece a leitura `atual/máximo` sem caixa à esquerda das barras, como no Stardew Valley (Game **EXTEND**, Engine **KEEP**; **1.907/1.907** testes em Debug e Release). Em 28/12/2026, a pedido do proprietário, o colapso por energia (ou às 26:00) deixou de ser bloqueado pelo snapshot opcional de `--dev-tools`, conclui o dia seguinte às 06:00 e exibe o resumo noturno de remessas pendente, como no Stardew Valley (Game **EXTEND**, Engine **KEEP**; **1.911/1.911** testes em Debug e Release). Também em 28/12/2026, a pedido do proprietário, segurar o uso da ferramenta (`UseTool`, clique esquerdo ou `C`) passou a repetir o próximo golpe enquanto o impacto anterior foi repetível e o alvo continua danificável (árvores/recurso com múltiplos golpes), encerrando ao soltar, trocar item, cancelar, abrir modal ou perder foco (Game **EXTEND**, Engine **KEEP**; **1.916/1.916** testes em Debug e Release). Também em 28/12/2026, a pedido do proprietário, a janela preta de dicas do topo deixou de aparecer ao usar ferramenta, coletar, pescar ou receber avisos quando **Dicas e diagnósticos** está desligada; ela só é desenhada com essa preferência ativa e sem modal/painel de desenvolvedor (Game **EXTEND**, Engine **KEEP**; **1.917/1.917** testes em Debug e Release). Também em 28/12/2026, a pedido do proprietário, a hotbar passou a subir automaticamente para o topo da tela quando o personagem se aproxima da borda inferior (por padrão); a opção **Travar barra de ferramentas** (`Lock Toolbar`) nas Opções a mantém fixa na base com opacidade reduzida quando o personagem fica atrás. Com **Dicas e diagnósticos** desligada a hotbar elevada ocupa o topo (`y = 4` em 480×270); com ela ativa fica logo abaixo do cabeçalho. Quando a hotbar ocupa o topo, o relógio/calendário e o ouro do HUD superior descem 15 px em 480×270 para não sobrepor a barra (Game **EXTEND**, Engine **KEEP**; **1.930/1.930** testes em Debug e Release). Consulte o [progresso](docs/PROGRESS.md), o [relatório da Fase 31](docs/phases/31/PHASE31_REPORT.md), o [plano de testes da Fase 31](docs/phases/31/PHASE31_TEST_PLAN.md), o [relatório da Fase 30](docs/phases/30/PHASE30_REPORT.md), o [plano de testes da Fase 30](docs/phases/30/PHASE30_TEST_PLAN.md), o [relatório da Fase 29](docs/phases/29/PHASE29_REPORT.md), o [relatório da Fase 29-B](docs/phases/29b/PHASE29B_REPORT.md), o [relatório da Fase 28](docs/phases/28/PHASE28_REPORT.md), o [plano de testes da Fase 28](docs/phases/28/PHASE28_TEST_PLAN.md) e a [prontidão para GitHub](docs/operations/GITHUB_READINESS.md).

## O que existe hoje

### `CCChaos.Engine`

| Área | Capacidade |
|---|---|
| Ciclo de vida | `IScene`, `SceneManager`, transições e descarte de cena |
| Renderização | Rasterização na resolução do destino com `RenderTarget2D` único, `SpriteRenderer`, `Camera2D`, layout de apresentação, zoom do mundo 75–200%, escala de UI independente 75–150%, ordenação determinística por profundidade e luz 2D |
| Mapas e colisão | Leitor/renderizador do subset Tiled JSON adotado, `TileCollision` (AABB, movimento e linha de visão em grade), obstáculos dinâmicos e `TileGridQuery` (componentes de grade, profundidade/distância de borda, validação de colocação, alcançabilidade BFS a partir de origens e seleção determinística de candidatos com distância/exclusão/limite) |
| Entidades e navegação | `Entity`, coleções, consultas, caminho BFS determinístico e seguimento de waypoints |
| Entrada | Ações digitais, teclado/mouse, composição de fontes, barreira de gameplay modal e `HoldInputTracker<TAction>` (duração/pressed/held/released de ações contínuas) |
| Tempo e persistência | `SimulationClock`, agendador one-shot, `FixedStepTimeline` (timestep fixo com acumulador e round-trip), `SimulationPauseController<TDomain>` (pausa por domínios), `DeterministicRandom` (derivação/restauração de streams) e `JsonSaveStore<T>` versionado com escrita atômica |
| UI e áudio | Diálogo, quebra de texto, geometria/seleção de slots, posicionamento de tooltip, janela de rolagem e canais de áudio |
| Combate | Caixas, linha temporal de ataque, consulta de acertos, vida, impacto e recuo |

As regras de fazenda, inventário, calendário, agenda de NPCs, combate concreto e apresentação pertencem a `CCChaos.Game`. A Engine não referencia o jogo.

### `CCChaos.Game`

- Título com **Novo**, **Carregar** e **Sair**, idioma PT-BR/English e créditos.
- Catálogo local de até 96 perfis, mais um save legado, com criação, carregamento e arquivamento.
- Quatro áreas: Fazenda (100×75), casa da fazenda (32×22), Estufa (20×16, interior cultivável 12×10) e **Bosque Ecológico** (60×42, sete zonas: clareira/pradaria, bosque multi-espécie, úmido/sombreado, arbustos, costa com água/ilha inacessível, plantio ecológico e evento), ligadas por transições bidirecionais; as portas da casa e da estufa exigem `CheckAction` (não entram por contato), a estufa fica imediatamente à esquerda (oeste) da casa na Fazenda, o **Bosque Ecológico** é acessado indo até a borda sul da Fazenda pela trilha `x=60..61`, `y=59..74` (gatilho de contato `toEcologyGrove` em `(60,74)`, `requiresInteraction: false`, com placa em `(59,73)` e retorno `fromEcologyGrove` em `(60,72)`) e toda troca de área faz fade out/fade in via `ScreenFade` (`_areaFade`); o retorno do Bosque é pelo portal interativo `toFarm` em `(3,36)`. Pátio, Sala e Arena foram retirados do fluxo e do conteúdo publicado.
- Fazenda original com casa no nordeste, lago principal no sudoeste, segundo lago menor, cinco regiões agrícolas, **52 árvores** e **30 rochas** conversíveis, caminhos orgânicos, um vizinho comprador, um viajante da estrada com diálogo próprio e o comerciante itinerante na estrada da Fazenda.
- Dois cultivos, ferramentas, inventário real de 12 posições com qualidade, baú persistente de **36 posições** em frente à casa (jogo novo recebe nele os 28 itens de teste da Fase 28), coleta de recompensas e save.
- Agricultura avançada em integração: qualidade Normal/Prata/Ouro/Irídio, nove fertilizantes, três aspersores colocáveis, oito árvores frutíferas e estufa com clima protegido.
- Economia e comércio (Fase 29): preços estritos em `Content/Data/economy.json` (90 itens com a pesca da Fase 30 e a coleta silvestre da Fase 31), carteira persistida com 500 de ouro iniciais, ledger limitado, ganhos vitalícios separados e trocas atômicas/idempotentes. `Content/Data/commerce.json` define o Armazém da Fazenda (`rack.farm`, 06–18h, fechado domingos, estoque diário e limites), o Vizinho comprador (`farm.neighbor`, 06–20h) e o Comerciante Itinerante (`farm.itinerant`, NPC na Fazenda em `(48,18)`, 08–20h, sextas/domingos, três ofertas determinísticas persistidas, estoque 2, limite 1, preço 120–300%; a mesa `table.farmhouse` da casa ficou decorativa). O HUD mostra apenas `{0}g` no topo direito abaixo do relógio; o inventário mostra fazenda, saldo e data no canto inferior direito, sem textos de Remessa/Ganhos. O modal de lojas usa abas Comprar/Inventário: Comprar mostra as ofertas do comerciante em até 4 linhas visíveis (4 em 480×270/800×600; 2 em 320×200), cada uma com sprite à esquerda, nome e preço, e lista rolável por barra lateral (setas, trilho e polegar arrastável; no `ShopMenu` 1.6 ela só aparece com mais de 4 ofertas) e roda do mouse, sem botões Próxima/Anterior nem controles `Comprar`/`- quantidade +`; Inventário (à direita de Comprar) abre o inventário real de 12 slots (12×1, estilo baú). Na aba Comprar, clique esquerdo ou tecla `X` (`CheckAction`) compra 1 unidade; pressionar o botão direito numa oferta compra 1 na hora e segurá-lo repete a compra de 1 em 1 após >650 ms (reiniciando 600 ms por repetição, conforme a sondagem do `ShopMenu` 1.6), acumulando no cursor até estoque/ouro/limite/espaço; o detalhe exibe apenas o preço unitário. Com o cursor vazio, itens aceitos vendem a pilha inteira no clique esquerdo, 1 unidade no clique direito e metade arredondada para cima com Shift+clique direito, pelo serviço atômico existente; rejeitados ficam esmaecidos, item comprado no cursor só move/empilha e uma guarda de UI de 180 ms protege compras iniciais/`CheckAction` e vendas contra clique repetido, sem bloquear os tiques da repetição segurada.
- Remessa diária (Fase 29): envia uma pilha inteira com clique esquerdo ou uma unidade com clique direito; somente o grupo do último item/qualidade enviado pode ser recuperado no mesmo dia, inclusive acumulado de envios unitários repetidos, enquanto os envios anteriores ficam bloqueados para retirada e pendentes para a venda noturna. A venda ocorre na transição diária, com pagamento na manhã seguinte (idempotente) e resumo paginado com saldo antes/depois e vendas diretas. Save anterior de 36 slots migra automaticamente e o contador recuperável é preservado (ou inferido em saves D095/D096). A caixa de remessa ocupa o antigo local da caixa de ferramentas, que foi movida para a esquerda; a pixel art própria de D096 aguarda aprovação estética do proprietário. A Fase 29-B acrescenta o resumo noturno automático após sono/colapso (visão geral por categorias + detalhe paginado com qualidade, preço unitário e total), com snapshot imutável reconciliado com o crédito D+1, estado persistido `Pending`/`Dismissed` e estado vazio que não abre modal. Sem remessa por NPC ou profissões.
- Pesca (Fase 30): duas regiões de água (`farm.lake` e `farm.eastPond`), 19 espécies (12 peixes, 2 especiais, 3 lixos e 2 algas), minijogo determinístico em timestep fixo com cinco perfis de movimento, tesouros (`sunkenChest`/`ancientCoin`), três varas (`bambooRod`, `fiberglassRod`, `carbonRod`), três iscas (`bait`, `lureBait`, `treasureBait`), dois acessórios (`bobber`, `spinnerTackle`) e covos (`crabPot`) com coleta passiva diária. Qualidade/tamanho/perfeito, coleção em **Menu → Coleções → Peixes**, equipamento pelo menu (`Espaço`/`Enter`), HUD/feedback textual, venda direta/remessa D+1 e save aditivo. Os 30 itens de pesca usam ícones provisórios originais do atlas `FishingIcons.png` (128×64, 8×4×16, frames 0–29, alfa binário, D104/D105); a arte final está pendente do proprietário (`BLOCKED_OWNER_ASSET`), a aprovação estética/manual permanece `NOT VERIFIED` e há 8 capturas runtime reais em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md). Sem XP/níveis/profissões, peixes lendários ou desafios de endgame.
- Coleta silvestre e ecologia sazonal (Fase 31): catálogo `Content/Data/foraging.json` v1 com 19 itens `Forage` + `sap` e 9 pools por mapa/zona/terreno/estação/clima/evento; spawn noturno determinístico no ponto canônico da transição diária (orçamento diário 6/semanal 24, máximo ativo 24, espaçamento 2, expiração 3 dias, distância mínima 3 do jogador, alcançabilidade BFS e ocupação), coleta atômica via `ContainerTransaction` com inventário cheio preservando a fonte, arbustos sazonais persistentes (`springBush`/`autumnBush`/`winterBush`), costa por areia/água e clima (sem marés/pesca), três árvores silvestres originais (`sunwillow`/`ironoak`/`mistpine`) com plantio validado, estágios diários, bloqueio no inverno, competição 3×3, madeira/seiva/sementes, autoradas preservadas e corte persistido, musgo em árvores elegíveis (coleta sem derrubar) e evento original `amberBloom` (“Florescimento Âmbar”) determinístico com duração de 3 dias, bônus de musgo reversível e itens `EventOnly` sem destruir árvores. Usa `UseTool`/`CheckAction` existentes, categoria **Coleta** no menu, feedback textual de coleta/inventário cheio/fonte indisponível, venda direta/remessa D+1 e save aditivo (`ForagingSaveData`, saves 28–30 migram). Os 6 assets novos (ícones, sprites e tilesets sazonais) têm arte original provisória (`provisional`); sem XP/profissões/receitas/máquinas/missões/museu/regiões de campanha.
- Calendário de quatro estações, relógio 6h–2h, cama na casa, sono, colapso, clima e apresentação por estação.
- Três NPCs com agenda/rotina local: o vizinho comprador (`farm.neighbor`), o viajante da estrada (`farm.traveler`), que só conversa, e o comerciante itinerante (`farm.itinerant`), que abre comércio às sextas/domingos das 08h às 20h; gel verde e combate real ficam disponíveis apenas numa sessão de treino isolada da Fazenda.
- Painel Developer Tools experimental, habilitado por padrão pelo launcher `./play` (desative com `--no-dev-tools`), com páginas de sessão, tempo, clima, fazenda, jogador, NPCs, mundo, combate e métricas da Engine.
- Menu modal com dez abas. **Inventário, Mapa, Opções, Sair e a categoria Peixes dentro de Coleções** têm fluxo funcional; **Social** lista os NPCs e a área atual, com amizade apenas ilustrativa; **Habilidades, Artesanato, Animais e Poderes** (e as demais categorias de Coleções) são estruturas visuais sem sistemas de domínio correspondentes.
- Preferências de áudio, escala de UI, zoom do mundo, apresentação, dicas e diagnósticos (desativados por padrão), clarões e neve.
- Sem co-op, multiplayer, gamepad, toque, crafting utilizável, remessa por NPC, profissões, missões, peixes lendários/endgame ou suporte Android/macOS.

## Requisitos

- **.NET SDK 10** compatível com [`global.json`](global.json). O projeto foi validado com SDK 10.0.403.
- **MonoGame DesktopGL 3.8.6**, restaurado pelos pacotes NuGet; não é necessário instalar templates.
- Linux x64 ou Windows x64 com sessão gráfica e driver OpenGL funcional.
- Para `./play`: Bash. Para publicar: Bash, Python 3.11+ e Git.
- O jogo publicado é autocontido em relação ao .NET, mas ainda depende do sistema operacional, do driver OpenGL e das bibliotecas nativas usuais do DesktopGL. Ele não é um executável autônomo em relação a esses componentes.

## Começar no Linux

```bash
git clone https://github.com/moremore9x9/ccchaos-engine CCChaos
cd CCChaos

dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
./play
```

O lançador `./play` usa um catálogo temporário isolado por padrão:

```bash
./play                 # Debug, painel I habilitado em sandbox novo
./play --no-dev-tools  # execução normal sem o painel
./play --build         # compila Debug e executa; exige restore prévio
./play --release       # Release, painel I habilitado em sandbox novo
./play --release --no-dev-tools
./play -- --frames 180
./play --personal      # catálogo pessoal; painel desligado por padrão
./play --help
```

O treino de combate opcional usa a mesma Fazenda, sem tornar a Gosma permanente no jogo normal. Ele exige um save isolado e uma sessão gráfica:

```bash
./play --release -- --combat-demo --save-directory "$(mktemp -d /tmp/ccchaos-combat.XXXXXX)" --frames 1800
```

### Roteiro de aceite manual (save isolado)

1. Abra `./play --release --save-directory "$(mktemp -d /tmp/ccchaos-aceite.XXXXXX)"`. No título, confira Novo jogo, Carregar, perfis e versão 0.2.9; crie um jogo e confira que ele começa na Fazenda, em frente à casa.
2. Percorra a Fazenda: margem do lago, colisão de água/casa/copa (o tronco bloqueia, a copa apenas oculta), clareiras, câmera/zoom/resize. Corte uma árvore com machado (`UseTool`, LMB/C), quebre uma rocha com picareta, colete os drops e are/plante/regue/colha em uma clareira.
3. Fale com o vizinho no canto noroeste, com o viajante da estrada a leste da casa (`farm.traveler`, na região de `(88,18)`) e com o comerciante itinerante na estrada da Fazenda (`farm.itinerant`, em `(48,18)`; `CheckAction`, RMB/X); confira diálogo/Social (os três listados com nome), abra inventário e Mapa pelo `E`, e observe o relógio.
4. Abra o baú em frente à casa (à direita da porta): em jogo novo ele contém os 28 itens de teste da Fase 28. Guarde, retire, divida, combine e troque itens; o clique direito (`CheckAction`/botão direito no baú ou no inventário) retira 1 item por clique e acumula no cursor enquanto a pilha for compatível e houver espaço (`MaxStack`), sem depositar no slot. Feche com inventário cheio e item no cursor. Interaja com a porta da casa (`CheckAction`, RMB/X no vão): caminhar contra ou sobre a porta não entra automaticamente; dentro, interaja com o vão de saída para voltar. Use a cama (`CheckAction`), cancele uma vez e depois durma; acorde, saia pela porta interagindo e confira crescimento/chuva.
5. Com `--dev-tools`, use o painel Fazenda para conceder os três aspersores; o botão `Desbloquear estufa (sandbox)` continua disponível e é idempotente (novos jogos e saves existentes carregam a estufa restaurada/acessível). Fertilizantes e mudas não têm fonte normal nem grant sandbox: use os itens de teste do baú externo em jogo novo para exercitá-los. Use `UseTool` no tile; confira qualidade na colheita, cobertura do aspersor na manhã seguinte, plantio/coleta/remoção de árvore frutífera (18 slots periféricos na estufa) e a Estufa à esquerda da casa na Fazenda, entrando e saindo pela porta com `CheckAction` (X/clique direito), não por contato. A estufa e os novos itens usam mapa/tiles/ícones/árvores provisórios; a recarga de água no ponto da estufa e a inspeção visual manual final ainda estão pendentes. O roteiro completo está em [`docs/phases/28/PHASE28_TEST_PLAN.md`](docs/phases/28/PHASE28_TEST_PLAN.md).
6. Economia e comércio da Fase 29: confira o HUD `{0}g` no topo direito abaixo do relógio e o saldo com fazenda/data no canto inferior direito do inventário (`E`), sem textos de Remessa/Ganhos. Interaja com o Armazém (`rack.farm` na Fazenda, `CheckAction`, 06–18h; fechado aos domingos) e teste comprar sementes/fertilizantes/aspersores/madeira, estoque/limites e erros de saldo/estoque. Abra o Armazém ou o Vizinho comprador (`farm.neighbor`, 06–20h) e confira o modal com as abas Comprar e Inventário lado a lado (Inventário à direita de Comprar): Comprar exibe só as ofertas do comerciante, em até 4 linhas visíveis com sprite à esquerda, nome e preço à direita, barra de rolagem lateral (setas, trilho e polegar arrastável; só aparece quando há mais de 4 ofertas) e roda do mouse descendo a seleção item a item, sem botões Próxima/Anterior nem controles `Comprar`/`- quantidade +`; Inventário mostra o inventário real completo (12 slots em uma linha, como no baú). Na aba Comprar, clique esquerdo numa oferta compra 1 unidade e a seleciona; a tecla `X` compra 1 unidade da selecionada; pressionar o botão direito sobre uma oferta compra 1 na hora e mantê-lo pressionado repete a compra de 1 em 1 após >650 ms (reiniciando 600 ms por repetição), acumulando no cursor até estoque/ouro/limite/espaço e parando ao soltar ou quando a compra falha; o detalhe mostra apenas o preço unitário. Na aba Inventário, com o cursor vazio, clique esquerdo em item aceito vende a pilha inteira, clique direito vende 1 unidade e Shift+clique direito vende metade arredondada para cima, creditando o saldo imediatamente com um lançamento no ledger; itens rejeitados ficam esmaecidos e não vendem, e um segundo clique rápido dentro do intervalo de proteção (180 ms) não repete a operação inicial (a repetição por botão direito segurado segue a sondagem >650 ms/600 ms). Com item comprado no cursor, os slots compatíveis são destacados e o clique move/empilha sem vender, e fechar com item carregado devolve a pilha ao inventário ou bloqueia o fechamento se não houver espaço. Sem itens vendáveis, confira que o modal não mostra botão de ação extra (`Comprar`/`Vender`); a saída é o botão X superior ou Fechar. (No PC vanilla 1.6 o inventário permanece sempre visível na direita; as abas seguem o fluxo console/mobile e as formas de venda seguem o PC.) Deposite itens na caixa de remessa (clique esquerdo = pilha, direito = 1), recupere somente o último grupo no mesmo dia, durma e confira o resumo paginado e o pagamento no saldo na manhã seguinte. Na Fazenda, em `(48,18)`, interaja com o Comerciante Itinerante (`farm.itinerant`, 08–20h, sextas/domingos — `day%7` 4 ou 6); confira as três ofertas persistidas, estoque 2, limite 1, preço 120–300%, que a mesa da casa (`table.farmhouse`) ficou apenas decorativa e que fora do dia/horário o modal não exibe botão de ação "Fechar" duplicado. Salve/carregue e confirme saldo, ledger, estoque, oferta e resumo preservados. Roteiro detalhado e limitações em [`docs/phases/29/PHASE29_REPORT.md`](docs/phases/29/PHASE29_REPORT.md).
6b. Resumo noturno da Fase 29-B: durma (ou sofra colapso) e confira o resumo automático com data da manhã seguinte, categorias reais, total geral igual ao crédito D+1, detalhe de cada categoria (quantidade uma vez, qualidade, preço unitário e total à direita), paginação/rolagem e botões; teste mouse, setas, `Confirm`/Enter/X, `Esc`/`E` (volta do detalhe/fecha), o bloqueio de gameplay atrás e o hit testing. Confirme/feche e salve/recarregue: o estado `Dismissed` não deve reaparecer nem pagar de novo; salve com `Pending` antes de confirmar e recarregue para vê-lo reaparecer sem novo crédito. Durma sem remessas e confirme que o modal não abre. Roteiro e limitações em [`docs/phases/29b/PHASE29B_TEST_PLAN.md`](docs/phases/29b/PHASE29B_TEST_PLAN.md).
6c. Pesca da Fase 30: selecione uma vara na hotbar (compre `bambooRod` no Armazém), use `UseTool` (LMB/C) na água ao alcance, aguarde a mordida, fisgue e segure no minijogo; teste tesouro, lixo/alga, fuga/perfeito, iscas/acessórios no menu (`Espaço`/`Enter`) e a coleção em `E` → **Coleções** → **Peixes**. Coloque covos em água rasa (`UseTool` com covo selecionado), isque/colha com `CheckAction` (RMB/X), durma e confira processamento/save; remova com `P`/`Delete`. Confira compra/venda/remessa, os ícones provisórios originais (`FishingIcons.png`) e a arte final ainda pendente (`BLOCKED_OWNER_ASSET`); a Fase 30 foi aceita pelo proprietário em 26/12/2026 (tag `phase-30`); capturas runtime reais em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md). Roteiro completo e limitações em [`docs/phases/30/PHASE30_TEST_PLAN.md`](docs/phases/30/PHASE30_TEST_PLAN.md).
6d. Coleta silvestre e ecologia sazonal da Fase 31: use o mesmo save isolado e, na Fazenda, desça pela trilha sul (`x=60..61`, de `y=59` até a borda inferior em `y=74`; há uma placa em `(59,73)`); ao entrar no gatilho de contato `toEcologyGrove` em `(60,74)` o jogo faz fade out/fade in até o **Bosque Ecológico** (`fromFarm`), sem precisar pressionar `CheckAction` (o mesmo fade vale para portas/portais e o retorno é pelo portal interativo `toFarm` em `(3,36)`, que devolve o jogador a `fromEcologyGrove` em `(60,72)`). No **Bosque Ecológico** percorra as sete zonas e teste: coleta no chão com `CheckAction` (`X`/clique direito), arbustos sazonais (janela/cooldown/fora de estação), bosque/área sombreada (musgo sem derrubar, corte com machado `UseTool`, sementes), costa em areia alcançável (incluindo chuva para `coast_rain` e confirmação de que água/ilha não recebem spawn), plantio de sementes silvestres em solo válido (estágios, inverno bloqueando, competição 3×3), evento `amberBloom` (`Florescimento Âmbar`: chão `eventMoss`, itens `EventOnly`, bônus de musgo e reversão), inventário cheio preservando a fonte, troca de estação, saída/retorno pelo portal ou pela trilha sul (fade out/fade in sem reentrada imediata no gatilho) e salvar/recarregar no mesmo dia sem duplicação; confira no menu a categoria **Coleta**, venda/remessa/feedback e os assets provisórios (`provisional`). Em 27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente** (commit local e tag `phase-31`, sem push); a revisão manual/estética do agente permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` e a arte continua provisória, não final. Roteiro completo em [`docs/phases/31/PHASE31_TEST_PLAN.md`](docs/phases/31/PHASE31_TEST_PLAN.md), mapa/legenda em [`docs/phases/31/ECOLOGY_GROVE_MAP.md`](docs/phases/31/ECOLOGY_GROVE_MAP.md) e capturas reais em [`docs/phases/31/captures/README.md`](docs/phases/31/captures/README.md).
6e. Ajustes da Fase 32 (revisão contínua, ainda aberta): em `E` → **Opções**, confira **Corrida automática** ligada por padrão (correr é o normal e `Shift` desacelera para caminhada; desligada, `Shift` volta a correr). No HUD, confira as barras verticais desenhadas em código no canto inferior direito — estamina 12×72 à direita com placa `E` e vida 12×54 à esquerda com placa `H`, sem número em repouso —, a subida acima da hotbar em escala alta (150%) e a leitura `atual/máximo` sem caixa ao pairar o ponteiro sobre uma barra visível (energia clara, vida salmão; oculta em diálogo/menu/prompt de sono/painel). Teste valores baixos, dano/guarda e escalas 75–150%. Com `--dev-tools`, leve a energia até ≤ -15 ou force o relógio até 26:00: o colapso deve concluir o dia às 06:00 do dia seguinte com um único fade, exibir o resumo noturno de remessas quando houver itens enviados e registrar no painel rewind indisponível se o snapshot opcional falhar; o sono voluntário e o avanço explícito do painel continuam exigindo snapshot válido. Segure o clique esquerdo sobre uma árvore ou recurso danificável com machado/picareta para repetir os golpes enquanto o botão ficar pressionado e o alvo continuar danificável, soltando para parar; `C` segurado repete no alvo direcional, e trocar o item, cancelar, abrir modal ou perder o foco também encerra a repetição. A janela preta de dicas do topo fica oculta por padrão durante ferramentas, coleta, pesca e avisos; ela só aparece com **Dicas e diagnósticos** ativada no menu Opções e sem diálogo, menu, prompt de sono ou painel de desenvolvedor aberto. Caminhe até a parte inferior do mapa com a hotbar na base: por padrão ela deve subir ao topo quando o personagem se aproximar/ficar atrás dela, deslocando relógio/calendário e ouro para baixo; com **Dicas e diagnósticos** ativa deve ficar abaixo do cabeçalho. Em `E` → **Opções**, ative **Travar barra de ferramentas** (`Lock Toolbar`) e confirme que a barra permanece na base e perde opacidade quando o personagem fica atrás. A revisão visual/manual do proprietário desses ajustes permanece `NOT VERIFIED`; relatório e limitações em [`docs/phases/32/PHASE32_REPORT.md`](docs/phases/32/PHASE32_REPORT.md).
7. Pressione F5, F9 e retorne ao título; abra o mesmo perfil em outro processo. Confira Fazenda, recursos, plantações, baú, saldo/comércio, HP e NPCs (agenda, posição e nome no Social). Repita colapso/resgate pelo modo de combate isolado abaixo e confirme que não há encontro nem itens diagnósticos no Novo jogo normal.

Prévias do mapa e capturas reais estão em [`docs/art/25/`](docs/art/25/). A matriz de sistemas, testes e limites manuais está em [`docs/PROGRESS.md`](docs/PROGRESS.md#matriz-e1--sistemas-na-fazenda-e-na-casa).

Use `--build` depois de alterar código ou dados. Sem ele, o script executa `dotnet run --no-build --no-restore`.

## Começar no Windows

Em PowerShell, na raiz do repositório:

```powershell
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game --no-build
```

O script `play` é Bash e não é o caminho de execução no Windows. Para isolar dados em um teste gráfico:

```powershell
New-Item -ItemType Directory -Force -Path "$env:TEMP\ccchaos-smoke" | Out-Null
dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory "$env:TEMP\ccchaos-smoke"
```

O build e o cross-publish `win-x64` já foram gerados no Linux. **A execução nativa no Windows ainda não foi verificada** e deve ser tratada como pendência de validação.

## Validar conteúdo

A validação headless não abre janela:

```bash
dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content src/CCChaos.Game
dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content
```

O primeiro comando valida a árvore de origem; o segundo valida a saída compilada. Código `0` indica sucesso, `1` erros de conteúdo e `2` uso inválido. A validação cobre JSON, mapas, referências de textura e vínculos semânticos; não cobre todo asset fixo em código, o manifesto `.mgcb`, dimensões de `.xnb`, glifos ou áudio.

## Capturas de evidência da Fase 28

```bash
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --phase28-capture "$PWD/artifacts/phase28-owner-review"
```

O comando opt-in grava 15 PNGs na resolução física do destino do layout (por
exemplo, 960×540 na janela padrão 960×540 com `integer` 2×; em `fit` 803×487 gera
803×451) pelos passes reais do renderer em um diretório absoluto ausente ou vazio,
usando save temporário isolado e recusando `--personal`, `--dev-tools`, saves/perfis,
título, combate, temporada e modos scripted conflitantes. A captura contém somente
`PresentationLayout.Destination`, sem as barras de letterbox do backbuffer. As fixtures, o perfil fixo, as anotações e as limitações de cada imagem
estão em [`artifacts/phase28-owner-review/README.md`](artifacts/phase28-owner-review/README.md).
O pacote é evidência de runtime para revisão do proprietário; não é aceite visual e, naquele momento, não constituía aceite da Fase 29, que só foi implementada posteriormente (aceite formal do proprietário em 22/12/2026, tag `phase-29`).

### Capturas de evidência da Fase 29-B

```bash
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --phase29b-capture /tmp/opencode/phase29b-capture-release
```

O modo opt-in grava 8 PNGs (960×540 e 480×270, escalas de UI 100/150/75) do resumo
noturno de remessas — visão geral, detalhe de colheitas em duas páginas, layout
compacto e escalas alternativas — em um diretório absoluto ausente ou vazio, usando
save temporário isolado, sem anotações sobre o modal e recusando conflitos com
`--personal`, `--dev-tools`, saves/perfis e outros modos scripted/captura. Fixtures,
dimensões, limitações e descrições estão em
[`docs/phases/29b/captures/README.md`](docs/phases/29b/captures/README.md).
As imagens Release já copiadas para o pacote estão em
[`docs/phases/29b/captures/`](docs/phases/29b/captures/).

## Controles principais

| Ação | Teclado/mouse |
|---|---|
| Mover / correr ou andar | `WASD` ou setas / `Shift` esquerdo (com **Corrida automática** ligada, padrão, correr é o normal e `Shift` desacelera para caminhada; desligada, `Shift` corre) |
| Usar ferramenta ou item (inclui vara: lançar, cancelar na espera, fisgar na mordida e segurar no minijogo; e colocar covo) | clique esquerdo ou `C` |
| Interagir, abrir baú/remessa/loja/comerciante, guardar, confirmar; retirar 1 e acumular no cursor; covo: iscar vazio com isca selecionada, coletar pronto ou informar estado | clique direito ou `X` |
| Remover covo no alvo resolvido (devolve covo/isca/pendência) | `P` / `Delete` (ações de prop de diagnóstico) |
| Equipar vara ou acoplar/desacoplar isca e acessório no menu | `Espaço` ou `Enter` no slot (clique esquerdo mantém o fluxo existente) |
| Abrir coleção de peixes | `E` → **Coleções** → **Peixes** |
| Avançar diálogo | `E`, `Enter` ou `Espaço` |
| Abrir/fechar menu | `E` ou `Esc` |
| Resumo noturno de remessas (Fase 29-B) | mouse seleciona/abre linha, botões e roda paginam; setas selecionam; `Confirm`/Enter/X confirma ou abre; `Esc`/`E` volta do detalhe ou fecha |
| Developer Tools (launcher de desenvolvimento) | `I`; `Esc` fecha o painel |
| Selecionar hotbar | `1`–`0`, teclado numérico, `-`/`+` ou roda do mouse |
| Salvar / carregar | `F5` / `F9` |
| Inspecionar alvo | `F1` ou clique do meio |
| Colocar / remover prop de diagnóstico | `P` / `Delete` |
| Câmera livre / cena / escala de apresentação | `F4` / `F3` / `F2` |
| Diagnósticos / sair | `F12` / `F10` |

No título e nos menus, use setas ou `Tab`/`Shift+Tab`, `Enter`/`Espaço` para confirmar e `Esc` para voltar. O menu do jogador pausa o gameplay enquanto está aberto. Em `E` → **Opções**, a linha **Corrida automática** (`Auto Run`) liga/desliga o comportamento padrão de correr sem `Shift`; o valor é salvo na hora em `title-options.json` e aplicado ao movimento assim que o menu fecha. A linha **Travar barra de ferramentas** (`Lock Toolbar`, padrão desligada) mantém a hotbar fixa na base; quando o personagem fica atrás dela, a barra perde opacidade (mínimo 35%).

`I` é um atalho específico da CCChaos, não um binding padrão de Stardew Valley. `./play` passa `--dev-tools` por padrão; use `--no-dev-tools` para desativá-lo. A execução direta do Game precisa da flag `--dev-tools`. A tecla só funciona numa sessão jogável elegível; o painel pausa o relógio e consome o input do mundo.

Fechar Developer Tools não desfaz alterações: previews e overlays ficam ativos na sessão até limpar ou alternar seus controles. Overrides aplicados ao clima permanecem no mundo; use Salvar sandbox/F5 ou o save normal ao dormir para gravar alterações de domínio. O fechamento do painel não salva automaticamente.

## Dados, saves e perfis

- `./play` cria um sandbox de Developer Tools novo por execução em `${TMPDIR:-/tmp}`. `--no-dev-tools` usa o catálogo temporário normal; nenhum dos dois toca no catálogo pessoal.
- Execuções diretas de desenvolvimento usam um catálogo temporário próprio; `--personal` opta pelo catálogo em `LocalApplicationData/CCChaos/Demo`.
- Builds publicados usam `$XDG_DATA_HOME/CCChaos/Demo` (fallback `~/.local/share/CCChaos/Demo`) no Linux e `%LOCALAPPDATA%\CCChaos\Demo` no Windows.
- `--save-root DIR` seleciona um catálogo; `--save-directory DIR` seleciona `DIR/save.json`.
- O launcher habilita Developer Tools por padrão e seleciona um sandbox temporário vazio por execução. `--personal` desliga o painel por padrão; se `--dev-tools` for pedido junto, o Game recusa a combinação. Um `--save-root` explícito deve ser dedicado a desenvolvimento. Na tela de título, crie/carregue um perfil dentro desse sandbox.
- O save de mundo é JSON versionado, com limite de 1 MiB e publicação atômica. F5/F9 são explícitos; o jogo também grava ao dormir ou colapsar, não a cada frame.
- Preferências do título ficam em `title-options.json`, separadas do save, com limite de 4 KiB; incluem a **Corrida automática** (padrão ligada; catálogos antigos sem o campo carregam ligados).
- Nunca use um save pessoal em testes, issues ou contribuições.

## Compilar, testar e publicar

```bash
# Debug e Release
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

A Fase 25 atualizou a suíte e o conteúdo; consulte o relatório final em [PROGRESS.md](docs/PROGRESS.md) para a contagem verificada. Os números descrevem a máquina de referência Linux e não provam execução Windows, áudio, input físico ou inspeção visual.

O pipeline da Fase 23 gera arquivos autocontidos, manifestos e somas, sem upload automático:

```bash
scripts/publish.sh --version 0.2.9 --target both
python3 scripts/release_package.py verify artifacts/release/0.2.9/CCChaos-0.2.9-linux-x64.tar.gz
```

Não há tag ou release publicado da Fase 25. Os pacotes antigos citados no histórico são artefatos locais, deliberadamente ignorados pelo Git. Consulte o [guia de publicação](docs/GAME_DEVELOPMENT_GUIDE.md#capítulo-20-fluxo-de-trabalho-prático-de-desenvolvimento) antes de gerar ou distribuir uma versão.

## Estrutura do repositório

```text
CCChaos.sln
global.json, Directory.Build.props, .editorconfig
src/CCChaos.Engine/          biblioteca reutilizável
src/CCChaos.Game/            executável DesktopGL, Content/ e Data/
tests/CCChaos.Engine.Tests/  testes xUnit v3 do jogo e da Engine
tests/CCChaos.Engine.Contracts.Tests/  contratos independentes da Engine
scripts/                     publicação, verificação e geradores de arte
docs/                        arquitetura, decisões, guia e histórico
play                         lançador local com dados isolados
```

## Documentação

| Documento | Conteúdo |
|---|---|
| [Índice da documentação](docs/README.md) | mapa da pasta `docs/`, ordem de leitura e convenções |
| [Arquitetura](docs/ARCHITECTURE.md) | ownership Engine/Game, módulos, ciclo de vida e contratos |
| [Guia de desenvolvimento](docs/GAME_DEVELOPMENT_GUIDE.md) | uso da Engine, mapas, conteúdo, testes e fluxo prático |
| [Decisões](docs/DECISIONS.md) | registro `D001`–`D107` de contratos e mudanças arquiteturais |
| [Progresso](docs/PROGRESS.md) | relatórios datados, evidências e limites de cada fase |
| [Relatório da Fase 32](docs/phases/32/PHASE32_REPORT.md) | revisão estrutural e técnica contínua (28/12/2026, aberta): linha de base, achados F32-001..F32-007, Auto Run, HUD vertical de estamina/vida, leitura ao pairar, colapso obrigatório sob `--dev-tools`, repetição contínua ao segurar UseTool, dicas só sob preferência, hotbar dinâmica no topo/Travar barra de ferramentas e HUD superior deslocada (ainda sem aceite formal) |
| [Relatório da Fase 31](docs/phases/31/PHASE31_REPORT.md) | coleta silvestre e ecologia sazonal: catálogo, spawn determinístico, fontes especiais, árvores/musgo/evento, mapa ecológico, arte provisória, capturas, testes e gates A–P (implementada e verificada tecnicamente em 27/12/2026; aceita formalmente em 27/12/2026, tag `phase-31`, arte provisória e Gate O documentado) |
| [Plano de testes da Fase 31](docs/phases/31/PHASE31_TEST_PLAN.md) | camadas de verificação, evidências reais, balanceamento e roteiro manual de 14 itens da coleta silvestre |
| [Mapa ecológico da Fase 31](docs/phases/31/ECOLOGY_GROVE_MAP.md) | legenda das 7 zonas, metadados Tiled, casos negativos e tabela zona→cenários/testes do Bosque Ecológico |
| [Capturas da Fase 31](docs/phases/31/captures/README.md) | 12 capturas runtime reais (quatro estações, musgo, costa chuvosa, evento, plantio, inventário cheio, fonte indisponível, menu e 480×270); arte provisória |
| [Relatório da Fase 30](docs/phases/30/PHASE30_REPORT.md) | pesca: catálogo, minijogo, equipamento, covos, coleção, economia, arte provisória, capturas, testes e pendências da Fase 30 (aceita em 26/12/2026; tag `phase-30`) |
| [Plano de testes da Fase 30](docs/phases/30/PHASE30_TEST_PLAN.md) | camadas de verificação, evidências reais e roteiro manual de 20 passos da pesca |
| [Capturas da Fase 30](docs/phases/30/captures/README.md) | 8 capturas runtime reais (HUD, minijogo, inventário e coleção) para revisão do proprietário; arte provisória |
| [Relatório da Fase 29](docs/phases/29/PHASE29_REPORT.md) | economia, comércio, remessas, ciclos 28/112 dias, evidências e pendências da Fase 29 |
| [Relatório da Fase 29-B](docs/phases/29b/PHASE29B_REPORT.md) | resumo noturno de remessas, snapshot imutável, arte, capturas reais e matriz A–P |
| [Plano de testes da Fase 29-B](docs/phases/29b/PHASE29B_TEST_PLAN.md) | camadas de verificação, comandos e checklist manual da 29-B |
| [Relatório da Fase 28](docs/phases/28/PHASE28_REPORT.md) | implementação, correções, testes e pendências da Fase 28 |
| [Plano de testes da Fase 28](docs/phases/28/PHASE28_TEST_PLAN.md) | camadas de verificação e checklists manuais |
| [Roadmap Fases 27–51](docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md) | planejamento de longo prazo (referência, não autorização automática) |
| [Prontidão para GitHub](docs/operations/GITHUB_READINESS.md) | auditoria local de publicação, riscos e decisões pendentes |
| [Contribuição](CONTRIBUTING.md) | preparação, testes e critérios de mudança |
| [Segurança](SECURITY.md) | relato responsável e proteção de dados |
| [Avisos de terceiros](THIRD_PARTY_NOTICES.md) | dependências, fonte e estado de licenciamento |

## Licença e uso

**A licença do código do projeto ainda não foi definida pelo proprietário.** A ausência de `LICENSE` significa que o repositório não deve ser tratado como open source nem como autorização para redistribuição do código. Não presuma direitos além dos concedidos por lei.

Os assets originais e as dependências de terceiros têm situações próprias. Leia [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) e [DEPENDENCY-NOTICES.txt](DEPENDENCY-NOTICES.txt). A definição da licença principal é uma decisão pendente antes de qualquer publicação pública.

## Contribuições e problemas

Leia [CONTRIBUTING.md](CONTRIBUTING.md) antes de abrir uma mudança. Para falhas e propostas, use os modelos em [.github/ISSUE_TEMPLATE](.github/ISSUE_TEMPLATE/). Não inclua saves pessoais, credenciais, chaves, capturas privadas ou logs com dados sensíveis.

Para vulnerabilidades, siga [SECURITY.md](SECURITY.md): não publique detalhes sensíveis em uma issue.
