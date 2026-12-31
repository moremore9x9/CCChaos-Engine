# CCChaos — Roadmap de longo prazo (Fases 27–51)

**Objetivo:** evoluir o CCChaos de uma demonstração rural já jogável para uma simulação de vida rural completa, com profundidade e integração inspiradas principalmente em *Stardew Valley* e na tradição clássica de *Harvest Moon / Story of Seasons*.

**Estado inicial (histórico do roadmap):** Fase 27 — Painel de Desenvolvimento. A Fase 27 deve ser concluída e aceita antes da abertura da Fase 28. Este roadmap é uma proposta de sequência; não autoriza iniciar fases futuras automaticamente.

**Referência de design:** Stardew Valley 1.6 como baseline funcional verificável. A atualização 1.7 está em desenvolvimento e não deve ser tratada como especificação até que seus recursos sejam oficialmente confirmados. Para a tradição Harvest Moon, considerar principalmente a série *Bokujō Monogatari*, que passou a ser publicada no Ocidente como *Story of Seasons*, e selecionar mecânicas relevantes dos jogos publicados pela Natsume sob a marca *Harvest Moon*.

> **Nota de status atualizada em 31/12/2026:** a Fase 27 foi consolidada em `7136316` e a Fase 28 foi aceita pelo proprietário em 18/12/2026 (`phase-28`, HEAD `4581f34`). A Fase 29 (economia, lojas, comprador, comerciante itinerante, remessa, HUD de dinheiro, ciclos de 28/112 dias e extração Engine pós-revisão) foi **aceita formalmente pelo proprietário em 22/12/2026** e marcada com a tag anotada `phase-29` no commit local de consolidação, sem push ou release (`docs/phases/29/PHASE29_REPORT.md`). Em 25/12/2026 a **Fase 30 — Pesca** foi autorizada e implementada/verificada tecnicamente (1.796/1.796 testes em Debug e Release, validação de conteúdo 0/0, smoke Release isolado e captura Release isolada com 8 PNGs; corte final com **1.825/1.825** testes), recebeu arte provisória original autorizada (`FishingIcons.png`, D104/D105) e capturas runtime em `docs/phases/30/captures/`, e foi **aceita formalmente pelo proprietário em 26/12/2026** (commit local e tag anotada `phase-30`, sem push), preservando a arte provisória e os registros técnicos do agente (aprovação estética/manual `NOT VERIFIED`; arte final `BLOCKED_OWNER_ASSET`; gate E `PARTIAL`). Em 27/12/2026 a **Fase 31 — Coleta Silvestre e Ecologia Sazonal** foi autorizada, implementada/verificada tecnicamente sobre `33dcbb5` (`phase-30`) e declarada **aceita formalmente pelo proprietário** (commit local e tag `phase-31`, sem push): 19 itens `Forage` + `sap`, `foraging.json` (7 mapas e 11 pools após a revisão pós-aceite), arbustos sazonais, árvores silvestres via `FarmProps.png`/`WildTreeAtlas`, musgo e evento original `amberBloom`, spawn determinístico na transição diária, sete mapas ecológicos focados (`EcologyMeadow` e satélites `EcologyGrove`, `EcologyNursery`, `EcologyShaded`, `EcologyBramble`, `EcologyBeach`, `EcologyAmberGlade`) acessados pela trilha sul da Fazenda com fade out/fade in via `ScreenFade`, arte provisória original com manifesto `provisional`, 15 capturas runtime, **2.032/2.032** testes em Debug e Release (1.895 no aceite original), `--validate-content` 0/0, smoke e captura Release isolados rc=0; **revisão pós-aceite de 31/12/2026** consolidada nos commits `1aba714`/`9cbd1d9` sem nova tag (D108; Engine **KEEP**). O corte preserva a arte provisória não final e os registros técnicos do agente (revisão estética/manual, percurso físico e observação manual do fade `NOT VERIFIED`, gate O `PARTIAL`; relatório em `docs/phases/31/PHASE31_REPORT.md`). Em 28/12/2026 a **Fase 32 — Revisão estrutural e técnica abrangente** foi iniciada pelo proprietário como revisão contínua, com linha de base e auditoria inicial em `docs/phases/32/`; na mesma data, dentro da fase e a pedido do proprietário, o menu Opções recebeu a opção **Corrida automática** (`Auto Run`, padrão ligado; `Shift` caminha), registrada em D107 e em `docs/phases/32/`; na sequência, também em 28/12/2026, o HUD de estamina/vida passou a barras verticais desenhadas em código, o hover mostra `atual/máximo` e o colapso obrigatório (energia ≤ -15 ou 26:00) sob `--dev-tools` deixou de ser bloqueado por snapshot opcional, conclui o dia às 06:00 e exibe o resumo noturno, segurar `UseTool` (clique esquerdo ou `C`) passou a repetir golpes de ferramenta enquanto o impacto anterior foi repetível e o alvo continua danificável, a janela preta de dicas do topo só é desenhada quando **Dicas e diagnósticos** está ativa e sem modal/painel aberto, e a hotbar sobe automaticamente ao topo da tela quando o personagem se aproxima da base do mapa — com a opção **Travar barra de ferramentas** no menu Opções mantendo-a fixa na base e esmaecida atrás do personagem, e o relógio/calendário e o ouro do HUD superior descendo quando a barra ocupa o topo (Game **EXTEND**, Engine **KEEP**; **1.930/1.930** testes em Debug e Release). Em 31/12/2026 a **Fase 32 — Revisão estrutural e técnica abrangente** foi encerrada por solicitação explícita do proprietário, consolidada no commit `9cbd1d9`, marcada com a tag anotada `phase-32` e enviada ao remoto (`main` e tag), com suíte final **2.036/2.036** testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0 (15 PNGs); a identidade de versão foi atualizada para **0.3.2** e a build local foi gerada em `artifacts/release/0.3.2/` (Linux x64/Windows x64, `SHA256SUMS`, `release_package.py verify` rc=0) com alterações locais de versão/README ainda sem commit. Revisão manual/interativa e aprovação estética permanecem `NOT VERIFIED`; o bloco planejado originalmente como Fase 32 (Minas) permanece não executado e aguarda decisão do proprietário sobre numeração/escopo; Fases 33+ não estão autorizadas. Este roadmap é planejamento, não autorização automática.

---

## 1. Princípios permanentes

1. **Inspirar-se em sistemas, não copiar conteúdo protegido.** Reproduzir objetivos de design, ciclos de jogo e relações entre mecânicas, mas criar personagens, mapas, diálogos, nomes, itens, missões, história, interface e arte originais.
2. **Engine e Game evoluem em paralelo.** `CCChaos.Engine` contém infraestrutura genérica e reutilizável; `CCChaos.Game` contém regras, dados, conteúdo e identidade do jogo. Nunca colocar catálogos, regras de Stardew/Harvest Moon ou conceitos exclusivos do CCChaos dentro da Engine.
3. **Auditoria de propriedade em toda fase.** Antes de alterar código, classificar componentes como KEEP / EXTEND / NEW e justificar o destino Engine ou Game. Não criar abstrações genéricas prematuramente.
4. **Provar reutilização real.** Quando uma capacidade pertencer à Engine, demonstrá-la com testes de contrato ou projeto de teste que referencia somente `CCChaos.Engine`, sem depender de `CCChaos.Game`.
5. **Não duplicar sistemas existentes.** Cada fase começa com auditoria do estado real do repositório, dados e testes. Estender o que já existe; retirar ou substituir somente com migração e cobertura adequadas.
6. **Arte final é responsabilidade do proprietário; pixels provisórios exigem autorização explícita (D104).** Não sobrescrever recursos criados manualmente. O agente pode cuidar de carregamento, atlas, metadados, importação, validação e ferramentas técnicas; pixels provisórios originais só podem ser criados/editados quando a tarefa atual ou o proprietário autorizar explicitamente, respeitando originalidade, contrato técnico, alfa binário, registro `provisional` no manifesto e aprovação estética final exclusiva do proprietário.
7. **Persistência segura.** Testes de save/load usam perfis temporários, diretórios isolados e fixtures. Nunca modificar saves pessoais durante testes automatizados.
8. **Sem operações Git não autorizadas.** Não fazer stage, commit, tag, push, reset, clean ou reescrita de histórico sem autorização explícita.
9. **Validação honesta.** Separar PASS, PARTIAL, NOT VERIFIED e FAIL. Testes automatizados não substituem validação visual/manual do proprietário.
10. **Sem multiplayer/co-op neste roadmap.** Não reintroduzir multiplayer sem decisão explícita futura.

## 2. Visão geral dos marcos

| Marco | Fases | Resultado esperado |
|---|---:|---|
| Ferramentas e agricultura avançada | 27–28 | Painel de desenvolvimento confiável e ciclo agrícola mais profundo. |
| Economia e atividades centrais | 29–35 | Fazenda economicamente funcional, pesca, coleta, minas, progressão, culinária e produção artesanal. |
| Vida comunitária e família | 36–38 | Missões, amizade, eventos pessoais, romance, casamento e família. |
| Fazenda e criação animal | 39–41 | Construção, personalização, pecuária, reprodução, qualidade e competições. |
| Cidade, coleções e mundo | 42–46 | Restauração da comunidade, museu, festivais, exploração, transporte e conteúdo avançado. |
| Endgame e identidade do jogador | 47–50 | Maestria, perfeição, minijogos, equipamentos, personalização, pets e sistemas de informação. |
| Integração global | 51 | Uma experiência coerente em vários anos, estações e ciclos de progressão. |

---

# 3. Fases propostas

## Fase 27 — Painel de Desenvolvimento (concluída; commit `7136316`)

**Objetivo:** oferecer ferramentas internas para testar o mundo e acelerar validação sem transformar o painel em mecânica normal de progressão.

**Escopo principal:**
- Ativação por `I`, mantendo `E`/`Esc` para o menu normal.
- Controle de clima, horário, estação e avanço de dias usando as autoridades reais da simulação.
- Pré-visualização de clima separada da alteração efetiva do estado do mundo.
- Avanço de dia pelo fluxo canônico de transição, sem simplesmente incrementar o número do dia.
- Recuo temporal somente com snapshots completos, imutáveis e restaurados transacionalmente; limitar histórico e descartar corretamente ramos futuros após nova simulação.
- Pausar a simulação normal enquanto o painel estiver aberto.
- Perfil de teste isolado; bloquear gravações involuntárias em saves pessoais.
- Desativado por padrão em builds de distribuição, com habilitação explícita de desenvolvimento.

**Critério de aceite:** provar que avançar/recuar tempo não deixa mundo, cultivos, recursos, NPCs, inventário ou persistência em estados inconsistentes. Se o snapshot completo não for possível, não aceitar um recuo parcial como se fosse funcional.

## Fase 28 — Fidelidade agrícola avançada

**Objetivo:** aprofundar o sistema de cultivo existente sem reescrever o que já funciona.

**Escopo principal:**
- Qualidade de colheitas e fatores que a influenciam.
- Fertilizantes e condicionadores de solo, com duração e regras sazonais claras.
- Cultivos de múltiplas colheitas, treliças, culturas de várias estações e culturas especiais.
- Árvores frutíferas, pomar, estufa e outras formas de cultivo protegido.
- Espantalhos, aspersores e automação agrícola progressiva.
- Cultivos gigantes ou variantes raras, se fizerem sentido para a identidade do CCChaos.
- Calendário de plantio, estimativa de colheita e avisos de mudança de estação.
- Avaliar práticas de cuidado do solo vistas em diferentes jogos Harvest Moon/Story of Seasons. Não introduzir desgaste punitivo ou rotação obrigatória sem demonstrar que acrescenta decisões interessantes, e não apenas tarefas repetitivas.

**Critério de aceite:** culturas e fertilizantes funcionam em diferentes estações, saves e transições de dia; qualidade e preço têm fórmulas testadas; a interface explica regras importantes sem exigir consulta externa.

## Fase 29 — Economia, remessas e comércio

**Objetivo:** criar uma economia consistente para todas as atividades do jogo.

**Escopo principal:**
- Moeda, saldo, transações, histórico e validação contra valores negativos ou duplicação de itens/dinheiro.
- Caixa de remessas, cálculo de pagamento e resumo de vendas no dia seguinte.
- Preços por item, qualidade, categoria e modificadores de progressão.
- Lojas com horários, dias de funcionamento, estoque, limites e disponibilidade sazonal.
- Compra, venda direta, lojas especializadas, comerciantes itinerantes e desbloqueios comerciais.
- Economia inicial equilibrada para que agricultura, pesca, coleta, mineração e produção artesanal sejam alternativas viáveis.
- Melhorias de ferramentas e serviços pagos podem ser conectados aqui, mas seus requisitos de materiais devem respeitar a progressão de mineração.

**Critério de aceite:** transações atômicas, sem duplicação ou perda de itens; regras de horário e estoque reproduzíveis; teste econômico de um ciclo de estação e de um ano.

## Fase 30 — Pesca

**Objetivo:** implementar pesca como atividade completa, com habilidade prática e variação ambiental.

**Escopo principal:**
- Minijogo de pesca com dificuldade e comportamento distintos por espécie.
- Catálogo de peixes, lixo, algas, tesouros e espécies especiais.
- Regras de estação, horário, clima, região, profundidade e condições da água.
- Varas, iscas, boias, acessórios e progressão de equipamento.
- Armadilhas/covos de caranguejo e coleta passiva.
- Qualidade, tamanho, raridade, registro de captura e coleção.
- Peixes lendários e desafios especiais, reservados para progressão adequada.
- Integração futura com tanques de peixes e culinária.

**Critério de aceite:** nenhuma captura depende de aleatoriedade impossível de reproduzir nos testes; dados de pesca são validados; cada região/estação oferece oportunidades próprias.

**Status (25/12/2026):** o lote autorizado implementou o restante do escopo (catálogo, ambiente, minijogo determinístico, varas/iscas/acessórios, covos, qualidade/tamanho/coleção, economia/save/UI) e excluiu peixes lendários/desafios de endgame, tanques, culinária e progressão de XP/profissões. A fase está verificada tecnicamente (1.796/1.796 testes, validate-content 0/0, captura Release com 8 PNGs) e recebeu o atlas provisório original `FishingIcons.png` (30 ícones, fonte/preview, manifesto `provisional`) e 8 capturas runtime em `docs/phases/30/captures/`, e, em 26/12/2026, foi **aceita formalmente pelo proprietário** (commit local e tag anotada `phase-30`, sem push), preservando o atlas provisório e os registros do agente de aprovação estética/manual `NOT VERIFIED`, arte final `BLOCKED_OWNER_ASSET` e gate E `PARTIAL`; a Fase 31 foi iniciada depois, em 27/12/2026, e sucedida conforme as notas acima.

## Fase 31 — Coleta silvestre e ecologia sazonal

**Objetivo:** fazer a exploração cotidiana do mundo produzir recursos úteis e variar com o calendário.

**Escopo principal:**
- Frutas, flores, cogumelos, sementes selvagens, plantas sazonais e itens de praia.
- Tabelas de surgimento por região, estação, clima e dia.
- Regeneração de recursos, limites por área e prevenção de acumulação infinita.
- Árvores, sementes, seiva, madeira, resina e produtos de coleta.
- Itens raros e locais de coleta desbloqueados por progressão.
- Integração com culinária, fabricação, missões, museu e habilidade de coleta.

**Critério de aceite:** surgimento e reaparecimento consistentes após salvar/carregar; o jogador consegue entender onde e quando procurar itens sem depender de spoilers.

**Status (27/12/2026 — aceito; commit local e tag `phase-31`, sem push):** o lote entregou `foraging.json` v1 (19 itens `Forage` + `sap`, 9 pools por mapa/zona/terreno/estação/clima/evento), `ForagingSession`/`ForagingTransaction`/`ForagingPersistence`, spawn noturno determinístico no `DayTransitionRunner` (orçamento 6/dia e 24/semana, máximo ativo 24, espaçamento 2, expiração 3 dias, distância mínima 3 do jogador, alcançabilidade e ocupação), arbustos sazonais persistentes, costa por areia/água e chuva, árvores silvestres originais (plantio, estágios, inverno bloqueando, competição 3×3, madeira/seiva/sementes, `futureTapperProducts` apenas metadados, sem tocar nas frutíferas da Fase 28), musgo e evento original `amberBloom`. Inclui integração com inventário/`ContainerTransaction`, economia/remessa (90 itens, `farm.store`/`farm.buyer`, categoria **Coleta**), save aditivo compatível com 28–30, mapa `EcologyGrove.tmj` (60×42, 7 zonas) com acesso sul por contato na Fazenda (`toEcologyGrove` em (60,74), `requiresInteraction: false`, trilha `x=60..61`, `y=59..74`, placa em (59,73), retorno `fromEcologyGrove` em (60,72)) e fade out/fade in de área reutilizando `ScreenFade`, extensão genérica `TileGridQuery.Reachable`/`SelectCandidates` com testes Engine-only, arte provisória original (manifesto `provisional`) e 12 capturas reais. Verificação: builds 0/0, **1.895/1.895** testes em Debug e Release, `--validate-content` 0/0, smoke e captura Release isolados rc=0. O proprietário declarou a fase **aceita formalmente em 27/12/2026** (commit local e tag `phase-31`, sem push); os registros técnicos do agente (revisão estética/manual, percurso físico e observação manual do fade `NOT VERIFIED`) permanecem históricos e a arte provisória não é final. As integrações de culinária/fabricação/missões/museu/habilidade de coleta permanecem metadados (`usageTags`/`futureTags`/`futureTapperProducts`) para as fases futuras. Relatório em `docs/phases/31/PHASE31_REPORT.md`. **Revisão pós-aceite (31/12/2026):** o mapa único `EcologyGrove` foi substituído por sete mapas ecológicos focados (`phase31-2`; hub `EcologyMeadow` + `EcologyGrove`, `EcologyNursery`, `EcologyShaded`, `EcologyBramble`, `EcologyBeach`, `EcologyAmberGlade`), `foraging.json` passou a 7 mapas/11 pools/budgets por mapa, árvores silvestres reutilizam `Sprites/Objects/FarmProps` via `WildTreeAtlas`, suíte **2.032/2.032** Debug/Release, 15 capturas; Engine **KEEP**; consolidada nos commits `1aba714`/`9cbd1d9` sem nova tag (a Fase 31 mantém `phase-31`; D108).

## Fase 32 — Minas, geologia e aventura subterrânea

> **Nota de status (28/12/2026):** o número 32 foi usado pelo proprietário para a
> **Fase 32 — Revisão estrutural e técnica abrangente** (revisão contínua encerrada em 31/12/2026 com a tag `phase-32`, versão 0.3.2; ver
> `docs/phases/32/`). Este bloco de Minas permanece como planejamento original não
> executado e aguarda decisão do proprietário sobre renumeração/escopo; não é
> autorização automática.

**Objetivo:** transformar mineração em uma atividade de exploração com risco, recompensa e progressão.

**Escopo principal:**
- Andares/níveis, escadas, elevadores ou pontos de retorno e regras de avanço.
- Pedras, minérios, gemas, geodos, depósitos especiais e recursos raros.
- Distribuição de recursos e dificuldade por profundidade.
- Perigos ambientais, obstáculos e encontros com monstros integrados ao combate já existente.
- Equipamentos e melhorias de mineração; requisitos de minério e barras.
- Recompensas, baús, metas de exploração e registros de progresso.
- Áreas subterrâneas especiais, como cavernas de desafio, ficam para conteúdo avançado.

**Critério de aceite:** a geração é determinística a partir da seed/estado definido; morte, saída, retorno e transição de andar preservam corretamente os estados previstos; não há duplicação de recompensas.

## Fase 33 — Habilidades, experiência e profissões

**Objetivo:** unificar a progressão das atividades em disciplinas legíveis e significativas.

**Escopo principal:**
- Cinco disciplinas centrais: Agricultura, Pesca, Coleta, Mineração e Combate.
- Experiência concedida por ações válidas e não por exploits de interface.
- Níveis, desbloqueios, receitas, bônus passivos e especializações.
- Escolhas de profissão em marcos de progressão, com consequências claras e possibilidade de revisão apenas por um mecanismo intencional do jogo.
- Proficiência de ferramentas, custos de energia e interação entre habilidades.
- Tela de habilidades, histórico de ganhos e explicação dos bônus.
- Preparar a arquitetura para Maestria, mas não implementar o endgame nesta fase.

**Critério de aceite:** XP consistente em ações, salvamento e carregamento; bônus não são aplicados retroativamente de forma indevida; cada profissão altera uma estratégia real sem tornar as demais inúteis.

## Fase 34 — Culinária, energia e efeitos de alimentos

**Objetivo:** transformar ingredientes em uma camada importante de planejamento diário.

**Escopo principal:**
- Receitas, ingredientes, desbloqueios e caderno de receitas.
- Cozinha e estações culinárias com requisitos de casa/instalação.
- Recuperação de energia e vida, além de efeitos temporários de habilidades ou exploração.
- Duração, acúmulo, substituição e expiração de efeitos.
- Receitas obtidas por moradores, livros, televisão, eventos e progressão.
- Qualidade e origem dos ingredientes podem influenciar o resultado quando isso for balanceável.

**Critério de aceite:** efeitos são aplicados e removidos no momento correto; receitas não aceitam ingredientes inválidos; alimentos não criam ciclos econômicos ou de energia infinitos.

## Fase 35 — Fabricação, máquinas e produtos artesanais

**Objetivo:** construir cadeias produtivas que transformem matérias-primas em produtos de maior valor.

**Escopo principal:**
- Livro de receitas de fabricação e estações de trabalho.
- Máquinas com entrada, saída, duração, combustível e estado persistente.
- Conservas, bebidas, laticínios, tecidos, óleos, materiais refinados e outras famílias de produtos.
- Filas de processamento, coleta de produtos e progresso durante a passagem do tempo.
- Receitas desbloqueadas por habilidades, lojas, moradores e exploração.
- Integração com inventário, economia, qualidade, energia e automação.

**Critério de aceite:** processamento continua corretamente entre sessões; máquinas não duplicam entradas/saídas; cadeias de produção têm valor e custo de oportunidade equilibrados.

## Fase 36 — Missões, pedidos e ordens especiais

**Objetivo:** conectar atividades independentes em objetivos curtos, sazonais e de longo prazo.

**Escopo principal:**
- Diário de missões e quadro de pedidos.
- Solicitações de moradores, entregas, coleta, pesca, mineração e fabricação.
- Prazos, condições de aceite, falha, cancelamento e recompensas.
- Ordens especiais de maior duração, com requisitos múltiplos e desbloqueios.
- Correspondência e notificações de novas solicitações.
- Objetivos narrativos de restauração e tarefas comunitárias.
- Pequenos trabalhos temporários podem existir como atividades opcionais, inspirados em entradas da tradição Harvest Moon.

**Critério de aceite:** missões persistem sem duplicar entregas; prazos respeitam o relógio canônico; objetivos falhos e concluídos têm estados explícitos e testados.

## Fase 37 — Amizade, vida social e diálogos dinâmicos

**Objetivo:** aprofundar o sistema social existente, sem presumir que a interface atual represente toda a simulação necessária.

**Escopo principal:**
- Pontos de amizade, níveis de relacionamento, limites e decaimento quando aplicável.
- Presentes, gostos, desgostos, reações, aniversários e frequência de presentes.
- Rotinas de NPCs e disponibilidade para conversa conforme dia, hora, clima e eventos.
- Diálogos que reagem à estação, progresso do jogador, eventos, missões e relações.
- Eventos de amizade e cenas pessoais com pré-requisitos claros.
- Aba Social e consulta de informações relevantes.
- Vínculos entre moradores, famílias, trabalho e eventos locais, inspirados na vida comunitária de Story of Seasons.

**Critério de aceite:** NPCs não ficam presos em estados impossíveis; eventos não se repetem indevidamente; amizade muda com ações verificáveis e aparece corretamente na interface.

## Fase 38 — Romance, casamento e família

**Objetivo:** oferecer uma progressão afetiva de longo prazo, integrada à vida na fazenda e na cidade.

**Escopo principal:**
- Personagens elegíveis para romance, cortejo e pedido de namoro.
- Eventos de relacionamento, compromisso, cerimônia e casamento.
- Rotina e diálogos do cônjuge, convivência na casa e interações especiais.
- Expansões de residência necessárias e espaço para família.
- Filhos, fases de crescimento simplificadas e interações familiares com utilidade emocional, não apenas cosmética.
- Regras de compatibilidade, estado civil, separação ou outras decisões somente se forem aprovadas para o tom do CCChaos.

**Critério de aceite:** casamento e família persistem entre dias, estações e anos; NPCs mantêm rotinas válidas; eventos são únicos por perfil e não quebram saves antigos.

## Fase 39 — Construções, expansão e personalização da fazenda

**Objetivo:** transformar o terreno e a casa em espaços de planejamento e expressão do jogador.

**Escopo principal:**
- Construir, mover, melhorar e demolir estruturas com validação de espaço.
- Celeiro, galinheiro, silo, galpão, estufa, tanques de peixes e instalações de produção.
- Melhorias da casa, cozinha, quartos e capacidade de armazenamento.
- Cercas, caminhos, decoração, mobiliário e organização interior/exterior.
- Colocação, rotação quando aplicável, colisão, acesso, navegação e persistência.
- Custos em dinheiro, materiais, tempo de construção e pré-requisitos.
- Integração com o sistema de áreas/containers da Engine sem mover regras de construção do jogo para a Engine.

**Critério de aceite:** não é possível sobrepor estruturas inválidas ou bloquear acessos essenciais; construções e interiores persistem; mover/remover estruturas trata conteúdo armazenado com segurança.

## Fase 40 — Pecuária e criação de animais

**Objetivo:** implementar cuidado cotidiano com animais como atividade equivalente em importância à agricultura.

**Escopo principal:**
- Animais de galinheiro e celeiro, instalações e capacidade.
- Compra, nomeação, alimentação, pasto, feno, abrigo e comportamento sazonal.
- Amizade, humor, cuidados diários e qualidade dos produtos.
- Ovos, leite, lã, trufas e outros produtos por espécie.
- Coleta manual e interação com ferramentas/instalações.
- Produtos processados conectados à Fase 35.
- Aba de animais e indicadores de cuidado.

**Critério de aceite:** a simulação diária considera alimentação, humor, amizade, maturidade e condições ambientais; nenhum animal perde estado ou produz repetidamente por falha de salvamento.

## Fase 41 — Reprodução, melhoramento e competições rurais

**Objetivo:** acrescentar objetivos de longo prazo à pecuária, aproveitando elementos clássicos de Harvest Moon/Story of Seasons.

**Escopo principal:**
- Reprodução, gestação/incubação, nascimento e crescimento de filhotes, com limites e controle do jogador.
- Linhagem ou melhoramento simples apenas quando produzir escolhas compreensíveis; evitar uma simulação genética desnecessariamente complexa.
- Qualidade de produtos relacionada a cuidado, amizade, humor e progressão.
- Feiras, exposições e competições de animais.
- Automação gradual: alimentadores, coletores e equipamentos de cuidado, mantendo valor para a interação manual.
- Recompensas, títulos e metas de criação.

**Critério de aceite:** reprodução respeita capacidade e instalações; automação não anula toda a relação com os animais; competições usam atributos reais e resultados reproduzíveis.

## Fase 43 — Museu, arqueologia, coleções e segredos

**Objetivo:** dar valor à descoberta de itens raros e à exploração cuidadosa.

**Escopo principal:**
- Artefatos, minerais, geodos, pontos de escavação e achados especiais.
- Doações ao museu, coleções, recompensas e histórico de descobertas.
- Notas secretas, mapas do tesouro, pistas ambientais, enigmas e locais ocultos.
- Registros de itens enviados, peixes, receitas, fabricação, monstros e descobertas.
- Recompensas graduais por completar conjuntos, sem exigir que o jogador consulte guias externos.
- Integração com pesca, coleta, minas, missões e regiões especiais.

**Critério de aceite:** cada descoberta possui fonte, estado de coleta/doação e recompensa rastreáveis; pistas são solucionáveis no próprio jogo; coleções não contam duplicatas como novos itens.

## Fase 44 — Festivais, feiras e calendário comunitário

**Objetivo:** transformar as estações em acontecimentos sociais, não apenas mudanças de clima e cultivo.

**Escopo principal:**
- Festivais recorrentes distribuídos pelo calendário de quatro estações e 28 dias.
- Feiras, competições agrícolas, culinárias, pesqueiras, equestres e de animais.
- Minijogos específicos de festivais, lojas temporárias, trocas e recompensas.
- Rotinas especiais dos NPCs, diálogos, convites e consequências de participação.
- Eventos ambientais e celebrações menores.
- Preparação, início, participação, encerramento e retorno ao fluxo normal do dia.

**Critério de aceite:** eventos não conflitam com transições de dia, salvamento ou agenda de NPCs; cada festival pode ser repetido em anos seguintes sem duplicar recompensas únicas.

## Fase 45 — Exploração, regiões desbloqueáveis e transporte

**Objetivo:** expandir o mundo para além da fazenda e tornar os desbloqueios uma parte da progressão.

**Escopo principal:**
- Novas regiões com identidades, recursos, NPCs, atividades e regras ambientais próprias.
- Áreas secretas, floresta especial, pedreira, esgotos, deserto e outras regiões equivalentes, com nomes e conteúdo originais.
- Transporte desbloqueável: ônibus, carrinhos, barco, cavalo, pontos de viagem rápida ou alternativas próprias.
- Custos, horários, requisitos, rotas e persistência.
- Mapas e conexões tratados pela infraestrutura genérica da Engine; acesso e desbloqueio continuam sendo regras de Game.
- Navegação de NPCs e transições entre regiões.

**Critério de aceite:** toda região tem entrada/saída válida e retorno seguro; transporte respeita bloqueios e horários; saves antigos recebem migrações explícitas.

## Fase 46 — Expansão de endgame e região especial

**Objetivo:** criar um destino de longo prazo comparável, em função, à Ilha Gengibre de Stardew Valley.

**Escopo principal:**
- Região especial desbloqueada após marcos de cidade, transporte e exploração.
- Nova fazenda ou espaço de cultivo com regras próprias, sem substituir a fazenda principal.
- Dungeon/vulcão/caverna avançada, desafios, recursos raros e perigos.
- Moeda ou recurso de progressão exclusivo, com fontes e usos claros.
- Missões avançadas, personagens, coleções, segredos e melhorias de região.
- Desafios rotativos ou especiais inspirados nas ordens do Sr. Qi, com objetivos originais.

**Critério de aceite:** conteúdo avançado não invalida as atividades anteriores; recompensas são desejáveis sem quebrar a economia; região e desafios persistem corretamente.

## Fase 47 — Maestria e Perfeição

**Objetivo:** oferecer progressão após o jogador dominar as cinco habilidades e um objetivo de conclusão de longo prazo.

**Escopo principal:**
- Conversão de experiência excedente em progresso de Maestria.
- Trilhas de Maestria ligadas às cinco habilidades.
- Poderes, receitas, equipamentos e bônus especiais com escolhas relevantes.
- Rastreador de conclusão: coleções, envios, relações, construções, exploração, desafios e metas principais.
- Requisitos de Perfeição graduais e transparentes, com indicação do que falta.
- Recompensas finais e conteúdo pós-conclusão.

**Critério de aceite:** o rastreador deriva dos estados reais dos sistemas; não permite conclusão falsa; metas são alcançáveis em um save normal e não exigem ações impossíveis de recuperar.

## Fase 48 — Minijogos, arcades e atividades recreativas

**Objetivo:** adicionar atividades curtas que diversifiquem os dias e festivais.

**Escopo principal:**
- Máquinas de arcade e minijogos originais do CCChaos.
- Desafios de habilidade, placares locais, recordes e recompensas cosméticas ou limitadas.
- Atividades recreativas ligadas a festivais, cidade e regiões especiais.
- Regras de pausa/retomada, controles, acessibilidade e persistência de recordes.
- Não reproduzir literalmente minijogos protegidos de Stardew Valley; usar apenas o papel que desempenham no ritmo do jogo como referência.

**Critério de aceite:** minijogos são opcionais, não dominam a economia e funcionam com controles e estados de pausa do jogo.

## Fase 49 — Equipamentos, alfaiataria e personalização do jogador

**Objetivo:** permitir escolhas funcionais e visuais para o personagem.

**Escopo principal:**
- Armas, botas, anéis, acessórios, amuletos ou itens especiais com efeitos definidos.
- Equipamentos raros e melhorias vinculadas a mineração, combate e endgame.
- Roupas, chapéus, acessórios, alfaiataria, tingimento e combinações visuais.
- Inventário de aparência separado de atributos quando necessário.
- Compatibilidade com saves, UI, efeitos temporários e regras de combate.
- Novos sprites e retratos serão fornecidos pelo proprietário; agentes implementam apenas o pipeline técnico e os dados de integração.

**Critério de aceite:** bônus de equipamento são combinados sem duplicação; trocar aparência não altera atributos indevidamente; itens equipados persistem e migram.

## Fase 50 — Pets, correspondência e informações do mundo

**Objetivo:** dar vida à casa e fornecer informações diegéticas sobre o mundo e a rotina.

**Escopo principal:**
- Adoção e cuidado de pets, amizade, interações e estados persistentes.
- Televisão ou equivalente: previsão do tempo, sorte diária, receitas, dicas e programas especiais.
- Correspondência: cartas, convites, recompensas, avisos e mensagens de NPCs.
- Livros, publicações e vendedores de conhecimento com bônus ou informações.
- Calendário, aniversários, eventos, horários de lojas e informações de progresso.
- Integração com o sistema de notificação sem transformar a interface em uma lista excessiva de alertas.

**Critério de aceite:** informações correspondem ao estado real do mundo; cartas e recompensas não se repetem; pets não são apenas objetos decorativos e têm cuidados simples e compreensíveis.

## Fase 51 — Integração global, balanceamento e aceitação de ciclo completo

**Objetivo:** verificar que todos os sistemas formam um jogo coerente, e não uma coleção de recursos isolados.

**Escopo principal:**
- Executar ciclos completos de primavera, verão, outono e inverno, incluindo passagem de ano e múltiplos anos.
- Testar economia, agricultura, pesca, coleta, minas, produção, missões, relações, animais, cidade, exploração e endgame em conjunto.
- Balancear fontes e sumidouros de dinheiro, energia, materiais e tempo.
- Revisar progressão inicial, meio de jogo e endgame; evitar bloqueios e atividades obrigatórias excessivas.
- Testar saves antigos, migrações, perfis isolados, backup e recuperação.
- Revisar desempenho em fazenda, cidade, minas, festivais, grandes inventários e muitas máquinas/animais.
- Fazer auditoria final de propriedade Engine/Game, conteúdo órfão, APIs duplicadas e dependências circulares.
- Rodada de validação visual e de jogabilidade pelo proprietário, com capturas dos estados importantes.

**Critério de aceite:** o jogo suporta um ciclo longo e coerente sem corrupção, softlocks ou exploits econômicos dominantes; os relatórios distinguem testes automatizados de validação manual; a Engine permanece utilizável sem depender do Game.

---

# 4. Dependências críticas

- A Fase 28 deve aprofundar o cultivo atual antes de a economia depender de preços e qualidade avançados.
- A Fase 29 estabelece transações e lojas para pesca, coleta, mineração e construção.
- As Fases 30–32 criam atividades e fontes de recursos; a Fase 33 consolida XP e profissões depois que essas atividades existem.
- As Fases 34–35 dependem de ingredientes, recursos e economia já disponíveis.
- A Fase 36 conecta todos os sistemas de itens e atividades por missões.
- As Fases 37–38 dependem de agenda, diálogo, amizade e persistência social confiáveis.
- A Fase 39 precede a pecuária porque celeiros, galinheiros e instalações precisam existir antes dos animais.
- A Fase 40 precede reprodução, competições e automação avançada da Fase 41.
- A Fase 43 precisa de itens vindos de pesca, coleta, mineração e exploração.
- A Fase 44 depende do calendário, NPCs, amizade, animais e minijogos/eventos.
- A Fase 45 desbloqueia a base geográfica e o transporte necessários ao endgame da Fase 46.
- A Fase 47 só deve ser implementada depois das habilidades e de boa parte do conteúdo avançado.
- A Fase 51 integra tudo; não deve ser usada para esconder problemas que deveriam ter sido corrigidos nas fases anteriores.

# 5. Modelo de execução recomendado por fase

Cada fase futura deve ser entregue como um prompt independente e autocontido, com escopo de arquivos restrito e estas etapas internas:

1. Auditar o estado real do repositório e os documentos antes de alterar código.
2. Mapear KEEP / EXTEND / NEW, incluindo a fronteira Engine/Game.
3. Implementar infraestrutura genérica na Engine somente quando houver uso reutilizável demonstrável.
4. Implementar regras, catálogos e conteúdo do jogo em Game/Data.
5. Cobrir regras com testes unitários, integração, contratos Engine-only e cenários de persistência isolada.
6. Executar Debug e Release, validação de conteúdo, smoke tests e testes de regressão relevantes.
7. Atualizar documentação e relatórios com evidências, limitações e itens NOT VERIFIED.
8. Solicitar validação visual/manual do proprietário nos pontos em que automação não comprova qualidade.
9. Não iniciar a fase seguinte automaticamente e não executar operações Git sem autorização explícita.

## 6. Referências de design para consulta contínua

### Stardew Valley
- [Getting Started — Stardew Valley Wiki](https://stardewvalleywiki.com/Getting_Started)
- [Skills — Stardew Valley Wiki](https://stardewvalleywiki.com/Skills)
- [Crops — Stardew Valley Wiki](https://stardewvalleywiki.com/Crops)
- [Fertilizer — Stardew Valley Wiki](https://stardewvalleywiki.com/Fertilizer)
- [Animals — Stardew Valley Wiki](https://stardewvalleywiki.com/Animals)
- [Qi's Walnut Room / Perfection — Stardew Valley Wiki](https://stardewvalleywiki.com/Qi%27s_Walnut_Room)
- [Official Stardew Valley 1.6 changelog](https://www.stardewvalley.net/stardew-valley-1-6-update-full-changelog/)
- [Official Stardew Valley Steam announcements](https://store.steampowered.com/app/413150/allnews/)

### Story of Seasons / Harvest Moon
- [Story of Seasons: Friends of Mineral Town — Life on the Farm](https://www.storyofseasons.com/fomt/lifeonthefarm/)
- [Marvelous Games — Friends of Mineral Town](https://marvelousgames.com/games/story-of-seasons-friends-of-mineral-town)
- [Nintendo — Pioneers of Olive Town](https://www.nintendo.com/us/whatsnew/build-your-farm-from-the-ground-up-in-story-of-seasons-pioneers-of-olive-town/)
- [Natsume — Harvest Moon: Tree of Tranquility](https://www.natsume.com/current_game/games/harvest_moon_tot/)
- [Marvelous announcement establishing Story of Seasons as the overseas series title](https://corp.marv.jp/img/140606sos.pdf)

---

**Nota de escopo:** este é um planejamento de sistemas e dependências, não uma promessa de que todas as mecânicas serão cópias exatas de Stardew Valley ou de um único Harvest Moon. A seleção final deve preservar a identidade do CCChaos, evitar excesso de complexidade e privilegiar sistemas que criem decisões interessantes e interações entre si.
