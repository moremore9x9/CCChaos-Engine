# CCChaos — Roadmap de longo prazo (Fases 31–53)

**Objetivo:** evoluir o CCChaos de uma demonstração rural já jogável para uma simulação de vida rural completa, com profundidade e integração inspiradas principalmente em *Stardew Valley* e na tradição clássica de *Harvest Moon / Story of Seasons*.

**Ponto de partida (histórico do documento):** este roadmap foi escrito a partir da Fase 31; na redação original, a Fase 31 ainda não havia sido iniciada e os sistemas então implementados constituíam a base existente. A sequência é uma proposta de planejamento e não autoriza iniciar fases futuras automaticamente; o estado real está na nota de status abaixo.

**Referência de design:** Stardew Valley 1.6 como baseline funcional verificável. A atualização 1.7 está em desenvolvimento e não deve ser tratada como especificação até que seus recursos sejam oficialmente confirmados. Para a tradição Harvest Moon, considerar principalmente a série *Bokujō Monogatari*, que passou a ser publicada no Ocidente como *Story of Seasons*, e selecionar mecânicas relevantes dos jogos publicados pela Natsume sob a marca *Harvest Moon*.

> **Nota de organização (26/12/2026):** as fases anteriores à 31 e seus detalhamentos foram removidos deste documento. A Fase 32 e a Fase 33 foram convertidas em duas revisões extensas e corretivas do trabalho acumulado até a conclusão da Fase 31. Os temas que originalmente ocupavam as Fases 32 e 33 foram preservados e deslocados para as Fases 34 e 35; os temas seguintes também avançam duas posições. O documento original não continha uma Fase 42, portanto a renumeração deixa a Fase 44 reservada, sem atribuir a ela um tema novo.

> **Nota de status (01/01/2027):** este roadmap é referência de planejamento e não autoriza iniciar fases. Estado real: a **Fase 31** foi aceita em 27/12/2026 (tag anotada `phase-31`, commit `bf0871b`, com a revisão pós-aceite de 31/12/2026 consolidada em `9cbd1d9`); a **Fase 32** foi aceita e encerrada em 31/12/2026 (tag anotada `phase-32`, commit `9cbd1d9`, versão 0.3.2; consolidação de versão/README em `8aecbef`); a **Fase 33** foi **executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com a tag anotada `phase-33`**, como **Auditoria técnica, evolução da Engine e prova de reuso**, no commit `1ac1b66` mais o encerramento, com evidências em `docs/phases/33/` (builds Debug/Release 0/0; **2.086/2.086** testes no corte final em Debug e Release, 2.083 na auditoria + 3 da rotina do Vizinho; `--validate-content` 0/0; smoke/`--profile 1800`/`--scene-cycles 2` rc=0; amostra independente Lumen Drift 1.0.0 isolada com save/load e PNG 768×448; dois `EXTEND` compatíveis na Engine, remediações `F32-002` e `F33-004`, rotina do Vizinho e licença The Unlicense). O bloco de **revisão de gameplay, integração, balanceamento e experiência** descrito abaixo para a Fase 33 **não foi executado** e permanece como planejamento original, aguardando decisão do proprietário sobre numeração/escopo; as **Fases 34+ não estão autorizadas**. Revisão manual/interativa, aprovação estética e itens sem prova permanecem `NOT VERIFIED`.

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
| Coleta e estabilização ampla | 31–33 | Coleta silvestre e ecologia sazonal; revisão estrutural/técnica (Fase 32) e auditoria técnica/evolução da Engine com prova de reuso (Fase 33 executada e aceita em 01/01/2027, tag `phase-33`). A revisão de gameplay/experiência originalmente planejada para a Fase 33 permanece não executada (ver nota de status). |
| Atividades centrais e produção | 34–37 | Mineração, progressão por habilidades, culinária e fabricação artesanal integradas à base já estabilizada. |
| Vida comunitária e família | 38–40 | Missões, amizade, diálogos dinâmicos, romance, casamento e família. |
| Fazenda e criação animal | 41–43 | Construção e personalização, pecuária, reprodução, melhoramento e competições. |
| Coleções, calendário e expansão do mundo | 45–48 | Museu, festivais, exploração, transporte e região especial de endgame. |
| Endgame e identidade do jogador | 49–52 | Maestria, perfeição, minijogos, equipamentos, personalização, pets e sistemas de informação. |
| Integração global | 53 | Uma experiência coerente em vários anos, estações e ciclos de progressão. |

**Observação de numeração:** a Fase 44 permanece sem tema definido porque não havia uma Fase 42 descrita no roadmap de origem. Não criar conteúdo para preencher essa lacuna sem uma decisão explícita do proprietário.

---

# 3. Fases propostas

## Fase 31 — Coleta silvestre e ecologia sazonal

> **Situação real (01/01/2027):** fase executada e aceita em 27/12/2026 (tag anotada `phase-31`, commit `bf0871b`), com a revisão pós-aceite de 31/12/2026 consolidada em `9cbd1d9` (sete mapas ecológicos e árvores silvestres via `FarmProps`, D108). A arte provisória original autorizada e os demais registros estão em `docs/phases/31/` e `docs/ART_PRODUCTION.md`; aprovação estética final e revisão manual permanecem `NOT VERIFIED`.

**Objetivo:** fazer a exploração cotidiana do mundo produzir recursos úteis e variar com o calendário.

**Escopo principal:**
- Frutas, flores, cogumelos, sementes selvagens, plantas sazonais e itens de praia.
- Tabelas de surgimento por região, estação, clima e dia.
- Regeneração de recursos, limites por área e prevenção de acumulação infinita.
- Árvores, sementes, seiva, madeira, resina e produtos de coleta.
- Itens raros e locais de coleta desbloqueados por progressão.
- Integração com culinária, fabricação, missões, museu e habilidade de coleta.

**Critério de aceite:** surgimento e reaparecimento consistentes após salvar/carregar; o jogador consegue entender onde e quando procurar itens sem depender de spoilers.

## Fase 32 — Revisão estrutural e técnica abrangente

> **Situação real (01/01/2027):** fase executada e aceita/encerrada em 31/12/2026 (tag anotada `phase-32`, commit `9cbd1d9`, versão 0.3.2; consolidação de versão/README em `8aecbef`), com 2.036/2.036 testes em Debug e Release no corte. O escopo entregue e as evidências estão em `docs/phases/32/PHASE32_REPORT.md`; revisão manual/interativa e aprovação estética permanecem `NOT VERIFIED`. O texto abaixo é o planejamento original da fase.

**Objetivo:** realizar uma revisão longa, sistemática e corretiva da fundação técnica construída até a conclusão da Fase 31. Esta fase deve corrigir defeitos acumulados, inconsistências arquiteturais e fragilidades transversais antes da expansão para mineração, habilidades e novos sistemas de produção. Não é uma simples auditoria documental: os problemas confirmados devem ser corrigidos, testados e documentados.

**Escopo principal:**
- Auditar o estado real do repositório, relatórios de fases, decisões arquiteturais, testes, dados e conteúdo; comparar o que foi planejado, implementado e efetivamente validado.
- Revisar a separação `CCChaos.Engine` / `CCChaos.Game`: dependências indevidas, regras de Game dentro da Engine, infraestrutura genérica duplicada no Game, APIs redundantes, acoplamento excessivo e abstrações sem reutilização demonstrável.
- Revisar os sistemas centrais de tempo e simulação: relógio, ticks, transições de dia/estação/ano, clima, atualização do mundo, ordem dos sistemas e comportamento determinístico.
- Revisar mundo e mapas: tiles, metadados espaciais, colisões estáticas e dinâmicas, navegação, validação de posições, transições e consistência entre estado lógico e representação visual.
- Revisar inventário, containers, transferências, transações e recursos compartilhados, procurando perda/duplicação de itens, estados parciais, falhas de atomicidade e inconsistências entre interfaces e domínio.
- Revisar persistência de ponta a ponta: versões de save, migrações, compatibilidade, gravação atômica, recuperação de falhas, serialização, restauração determinística e isolamento de perfis de teste.
- Revisar o ciclo de execução e a gestão de recursos: inicialização/encerramento, ownership e descarte de recursos gráficos, eventos, inscrições, estados pausados, erros não tratados, vazamentos e operações desnecessárias por frame.
- Revisar renderização e infraestrutura visual: câmera, zoom, escala de UI, integridade dos pixels, ordenação, atlas, metadados, carregamento de conteúdo, transparência e consistência entre resolução lógica e apresentação.
- Verificar efeitos ambientais e sistemas visuais persistentes, incluindo se partículas de clima e efeitos de mundo representam o ambiente e não acompanham incorretamente o jogador.
- Consolidar testes Engine-only, contratos, integração, determinismo, persistência e regressão. Corrigir testes frágeis, falsos positivos, cobertura enganosa e cenários que não exercitam os caminhos reais de produção.
- Revisar desempenho com evidências: alocações, consultas repetidas, atualizações redundantes, crescimento de coleções, gargalos de renderização e comportamento em sessões prolongadas. Otimizar apenas problemas demonstrados.
- Atualizar documentação técnica, diagramas e relatórios para refletir as APIs e os fluxos realmente existentes; remover instruções obsoletas e registrar decisões relevantes.

**Limites e método:**
- Priorizar correções por severidade: corrupção/perda de dados e bloqueios; erros de simulação e determinismo; falhas arquiteturais que impedem evolução; desempenho e manutenção.
- Toda mudança deve partir de evidência reproduzível e incluir teste de regressão. Refatorações amplas só são aceitáveis quando justificadas por defeitos concretos e acompanhadas de migração/compatibilidade.
- Não reimplementar sistemas existentes, não introduzir novas mecânicas de gameplay e não antecipar o escopo das Fases 34–53.
- Não alterar saves pessoais, referências visuais do proprietário ou ativos manuais. Usar perfis, diretórios e fixtures isolados.
- Não fazer operações Git sem autorização explícita.

**Critério de aceite:** os defeitos técnicos confirmados dentro do escopo foram corrigidos ou registrados com bloqueio verificável; Debug e Release passam; testes Engine-only e de integração demonstram a fronteira correta; persistência, determinismo, renderização e ciclo de vida possuem regressões cobertas; não há regressões críticas introduzidas pela revisão. Itens não verificáveis devem permanecer `NOT VERIFIED`, sem serem declarados como aceitos.

## Fase 33 — Revisão de gameplay, integração, balanceamento e experiência

> **Nota de numeração e status (01/01/2027):** o número 33 foi usado pelo proprietário para a **Fase 33 — Auditoria técnica, evolução da Engine e prova de reuso**, executada em 31/12/2026 sobre `8aecbef` e aceita/encerrada em 01/01/2027 com a tag `phase-33` (no commit `1ac1b66` mais o encerramento, sem autorizar a Fase 34; ver `docs/phases/33/`). Ela entregou dois `EXTEND` compatíveis na Engine (`AreaWorldState.Enumerate()` e escrita limitada em `JsonSaveStore<T>`), as remediações `F32-002`/`F33-004`, a amostra independente **Lumen Drift Portability Sample 1.0.0**, a rotina do Vizinho (`winter:1`) e a licença **The Unlicense**. O bloco de revisão de gameplay descrito nesta seção **não foi executado** e permanece como planejamento original, aguardando decisão do proprietário sobre numeração/escopo; não é autorização automática.

**Objetivo:** realizar uma segunda revisão longa, agora centrada no comportamento do jogo e na experiência real do jogador. Corrigir problemas funcionais, inconsistências entre sistemas, falhas de UX, lacunas de conteúdo já prometido e desequilíbrios acumulados nas fases implementadas até a conclusão da Fase 31. Esta fase complementa a revisão técnica da Fase 32; não deve repetir refatorações estruturais sem necessidade demonstrada.

**Escopo principal:**
- Revalidar os critérios de aceite e o comportamento real de todos os sistemas já implementados até a Fase 31, distinguindo funcionalidades completas, parciais, provisórias e não verificadas.
- Revisar o fluxo diário completo: entrada no dia, movimentação, interação, consumo de energia, passagem do tempo, rotinas de NPCs, clima, encerramento do dia, pagamento de remessas e transição para o dia seguinte.
- Revisar agricultura e ecologia: plantio, crescimento, estações, qualidade, fertilizantes, aspersores, árvores frutíferas, estufa, recursos naturais, surgimento e regeneração da coleta silvestre.
- Revisar economia e comércio: preços, fontes e sumidouros de dinheiro, compra/venda, estoque, horários, comerciantes, transações, caixa de remessas e resumo de vendas; procurar estratégias dominantes, exploits e atividades economicamente inviáveis.
- Revisar pesca: disponibilidade por região/estação/horário/clima, probabilidades, dificuldade do minijogo, equipamentos, covos, tamanho, qualidade, coleção, recompensas e integração econômica.
- Revisar coleta e ecologia sazonal: pools de surgimento, limites por área, regeneração, condições de tiles, variações ambientais, distribuição espacial, raridade e legibilidade das regras para o jogador.
- Revisar consistência das regras entre agricultura, pesca, coleta, economia, inventário, containers, ferramentas, energia, calendário e clima; corrigir regras contraditórias ou exceções não intencionais.
- Revisar UI e UX dos sistemas existentes: hierarquia visual, legibilidade, feedback de ações, estados inválidos, mensagens, navegação por teclado/controle, escala, responsividade e acessibilidade básica.
- Revisar o painel de desenvolvimento como ferramenta de validação, mantendo-o separado da progressão normal e garantindo que seus comandos não escondam defeitos nem contaminem saves pessoais.
- Realizar avaliação visual dos estados importantes em execução real: mundo, HUD, menus, inventários, interfaces de pesca, resumo de remessas, elementos agrícolas e de coleta, efeitos climáticos e transições sazonais.
- Revisar conteúdo, dados e apresentação para encontrar itens sem fonte, recursos sem uso, descrições incorretas, tabelas incompletas, sprites ausentes, referências quebradas e diferenças entre os dados e a interface.
- Conduzir cenários integrados e prolongados em perfis isolados: dias consecutivos, mudanças de estação, ciclo anual, uso combinado das atividades e save/load em pontos críticos.
- Corrigir os problemas confirmados, atualizar os relatórios de fase afetados e registrar explicitamente limitações que dependam de arte final, decisão de design ou validação manual do proprietário.

**Limites e método:**
- A revisão deve cobrir a experiência acumulada até a Fase 31, inclusive; não se limita a testar apenas a funcionalidade adicionada mais recentemente.
- Corrigir bugs e inconsistências existentes, mas não transformar esta fase em uma oportunidade para adicionar minas, XP/profissões, culinária, máquinas, missões, romance, pecuária ou outros temas deslocados para fases posteriores.
- Não rebalancear por preferência subjetiva: registrar hipóteses, métricas, cenários de teste e efeitos esperados; preservar decisões já aprovadas salvo quando houver evidência clara de defeito.
- Não substituir arte manual do proprietário nem criar arte nova sem autorização específica para a tarefa correspondente. Arte provisória existente deve continuar identificada como provisória.
- A aprovação visual e de jogabilidade final continua sendo responsabilidade do proprietário; capturas e testes automatizados são evidências, não substitutos dessa aprovação.

**Critério de aceite:** os sistemas existentes até a Fase 31 funcionam em conjunto em cenários representativos e prolongados; bugs críticos, exploits e inconsistências confirmadas foram corrigidos; economia e progressão inicial/intermediária possuem justificativa verificável; interfaces comunicam corretamente estados e consequências; Debug/Release, validação de conteúdo, smoke tests e regressões passam. A aprovação estética/manual deve ser registrada separadamente, sem transformar `NOT VERIFIED` em `PASS`.

## Fase 34 — Minas, geologia e aventura subterrânea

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

## Fase 35 — Habilidades, experiência e profissões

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

## Fase 36 — Culinária, energia e efeitos de alimentos

**Objetivo:** transformar ingredientes em uma camada importante de planejamento diário.

**Escopo principal:**
- Receitas, ingredientes, desbloqueios e caderno de receitas.
- Cozinha e estações culinárias com requisitos de casa/instalação.
- Recuperação de energia e vida, além de efeitos temporários de habilidades ou exploração.
- Duração, acúmulo, substituição e expiração de efeitos.
- Receitas obtidas por moradores, livros, televisão, eventos e progressão.
- Qualidade e origem dos ingredientes podem influenciar o resultado quando isso for balanceável.

**Critério de aceite:** efeitos são aplicados e removidos no momento correto; receitas não aceitam ingredientes inválidos; alimentos não criam ciclos econômicos ou de energia infinitos.

## Fase 37 — Fabricação, máquinas e produtos artesanais

**Objetivo:** construir cadeias produtivas que transformem matérias-primas em produtos de maior valor.

**Escopo principal:**
- Livro de receitas de fabricação e estações de trabalho.
- Máquinas com entrada, saída, duração, combustível e estado persistente.
- Conservas, bebidas, laticínios, tecidos, óleos, materiais refinados e outras famílias de produtos.
- Filas de processamento, coleta de produtos e progresso durante a passagem do tempo.
- Receitas desbloqueadas por habilidades, lojas, moradores e exploração.
- Integração com inventário, economia, qualidade, energia e automação.

**Critério de aceite:** processamento continua corretamente entre sessões; máquinas não duplicam entradas/saídas; cadeias de produção têm valor e custo de oportunidade equilibrados.

## Fase 38 — Missões, pedidos e ordens especiais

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

## Fase 39 — Amizade, vida social e diálogos dinâmicos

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

## Fase 40 — Romance, casamento e família

**Objetivo:** oferecer uma progressão afetiva de longo prazo, integrada à vida na fazenda e na cidade.

**Escopo principal:**
- Personagens elegíveis para romance, cortejo e pedido de namoro.
- Eventos de relacionamento, compromisso, cerimônia e casamento.
- Rotina e diálogos do cônjuge, convivência na casa e interações especiais.
- Expansões de residência necessárias e espaço para família.
- Filhos, fases de crescimento simplificadas e interações familiares com utilidade emocional, não apenas cosmética.
- Regras de compatibilidade, estado civil, separação ou outras decisões somente se forem aprovadas para o tom do CCChaos.

**Critério de aceite:** casamento e família persistem entre dias, estações e anos; NPCs mantêm rotinas válidas; eventos são únicos por perfil e não quebram saves antigos.

## Fase 41 — Construções, expansão e personalização da fazenda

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

## Fase 42 — Pecuária e criação de animais

**Objetivo:** implementar cuidado cotidiano com animais como atividade equivalente em importância à agricultura.

**Escopo principal:**
- Animais de galinheiro e celeiro, instalações e capacidade.
- Compra, nomeação, alimentação, pasto, feno, abrigo e comportamento sazonal.
- Amizade, humor, cuidados diários e qualidade dos produtos.
- Ovos, leite, lã, trufas e outros produtos por espécie.
- Coleta manual e interação com ferramentas/instalações.
- Produtos processados conectados à Fase 37.
- Aba de animais e indicadores de cuidado.

**Critério de aceite:** a simulação diária considera alimentação, humor, amizade, maturidade e condições ambientais; nenhum animal perde estado ou produz repetidamente por falha de salvamento.

## Fase 43 — Reprodução, melhoramento e competições rurais

**Objetivo:** acrescentar objetivos de longo prazo à pecuária, aproveitando elementos clássicos de Harvest Moon/Story of Seasons.

**Escopo principal:**
- Reprodução, gestação/incubação, nascimento e crescimento de filhotes, com limites e controle do jogador.
- Linhagem ou melhoramento simples apenas quando produzir escolhas compreensíveis; evitar uma simulação genética desnecessariamente complexa.
- Qualidade de produtos relacionada a cuidado, amizade, humor e progressão.
- Feiras, exposições e competições de animais.
- Automação gradual: alimentadores, coletores e equipamentos de cuidado, mantendo valor para a interação manual.
- Recompensas, títulos e metas de criação.

**Critério de aceite:** reprodução respeita capacidade e instalações; automação não anula toda a relação com os animais; competições usam atributos reais e resultados reproduzíveis.

## Fase 44 — Reservada (tema ainda não definido)

**Status:** sem escopo atribuído neste roadmap.

O documento de origem não continha uma Fase 42 entre os temas de Construções e Museu. Como a renumeração desloca os temas posteriores em duas posições, esta posição permanece reservada. Não iniciar implementação nem inferir um tema para ela; qualquer preenchimento exige decisão explícita do proprietário e atualização do roadmap.


## Fase 45 — Museu, arqueologia, coleções e segredos

**Objetivo:** dar valor à descoberta de itens raros e à exploração cuidadosa.

**Escopo principal:**
- Artefatos, minerais, geodos, pontos de escavação e achados especiais.
- Doações ao museu, coleções, recompensas e histórico de descobertas.
- Notas secretas, mapas do tesouro, pistas ambientais, enigmas e locais ocultos.
- Registros de itens enviados, peixes, receitas, fabricação, monstros e descobertas.
- Recompensas graduais por completar conjuntos, sem exigir que o jogador consulte guias externos.
- Integração com pesca, coleta, minas, missões e regiões especiais.

**Critério de aceite:** cada descoberta possui fonte, estado de coleta/doação e recompensa rastreáveis; pistas são solucionáveis no próprio jogo; coleções não contam duplicatas como novos itens.

## Fase 46 — Festivais, feiras e calendário comunitário

**Objetivo:** transformar as estações em acontecimentos sociais, não apenas mudanças de clima e cultivo.

**Escopo principal:**
- Festivais recorrentes distribuídos pelo calendário de quatro estações e 28 dias.
- Feiras, competições agrícolas, culinárias, pesqueiras, equestres e de animais.
- Minijogos específicos de festivais, lojas temporárias, trocas e recompensas.
- Rotinas especiais dos NPCs, diálogos, convites e consequências de participação.
- Eventos ambientais e celebrações menores.
- Preparação, início, participação, encerramento e retorno ao fluxo normal do dia.

**Critério de aceite:** eventos não conflitam com transições de dia, salvamento ou agenda de NPCs; cada festival pode ser repetido em anos seguintes sem duplicar recompensas únicas.

## Fase 47 — Exploração, regiões desbloqueáveis e transporte

**Objetivo:** expandir o mundo para além da fazenda e tornar os desbloqueios uma parte da progressão.

**Escopo principal:**
- Novas regiões com identidades, recursos, NPCs, atividades e regras ambientais próprias.
- Áreas secretas, floresta especial, pedreira, esgotos, deserto e outras regiões equivalentes, com nomes e conteúdo originais.
- Transporte desbloqueável: ônibus, carrinhos, barco, cavalo, pontos de viagem rápida ou alternativas próprias.
- Custos, horários, requisitos, rotas e persistência.
- Mapas e conexões tratados pela infraestrutura genérica da Engine; acesso e desbloqueio continuam sendo regras de Game.
- Navegação de NPCs e transições entre regiões.

**Critério de aceite:** toda região tem entrada/saída válida e retorno seguro; transporte respeita bloqueios e horários; saves antigos recebem migrações explícitas.

## Fase 48 — Expansão de endgame e região especial

**Objetivo:** criar um destino de longo prazo comparável, em função, à Ilha Gengibre de Stardew Valley.

**Escopo principal:**
- Região especial desbloqueada após marcos de cidade, transporte e exploração.
- Nova fazenda ou espaço de cultivo com regras próprias, sem substituir a fazenda principal.
- Dungeon/vulcão/caverna avançada, desafios, recursos raros e perigos.
- Moeda ou recurso de progressão exclusivo, com fontes e usos claros.
- Missões avançadas, personagens, coleções, segredos e melhorias de região.
- Desafios rotativos ou especiais inspirados nas ordens do Sr. Qi, com objetivos originais.

**Critério de aceite:** conteúdo avançado não invalida as atividades anteriores; recompensas são desejáveis sem quebrar a economia; região e desafios persistem corretamente.

## Fase 49 — Maestria e Perfeição

**Objetivo:** oferecer progressão após o jogador dominar as cinco habilidades e um objetivo de conclusão de longo prazo.

**Escopo principal:**
- Conversão de experiência excedente em progresso de Maestria.
- Trilhas de Maestria ligadas às cinco habilidades.
- Poderes, receitas, equipamentos e bônus especiais com escolhas relevantes.
- Rastreador de conclusão: coleções, envios, relações, construções, exploração, desafios e metas principais.
- Requisitos de Perfeição graduais e transparentes, com indicação do que falta.
- Recompensas finais e conteúdo pós-conclusão.

**Critério de aceite:** o rastreador deriva dos estados reais dos sistemas; não permite conclusão falsa; metas são alcançáveis em um save normal e não exigem ações impossíveis de recuperar.

## Fase 50 — Minijogos, arcades e atividades recreativas

**Objetivo:** adicionar atividades curtas que diversifiquem os dias e festivais.

**Escopo principal:**
- Máquinas de arcade e minijogos originais do CCChaos.
- Desafios de habilidade, placares locais, recordes e recompensas cosméticas ou limitadas.
- Atividades recreativas ligadas a festivais, cidade e regiões especiais.
- Regras de pausa/retomada, controles, acessibilidade e persistência de recordes.
- Não reproduzir literalmente minijogos protegidos de Stardew Valley; usar apenas o papel que desempenham no ritmo do jogo como referência.

**Critério de aceite:** minijogos são opcionais, não dominam a economia e funcionam com controles e estados de pausa do jogo.

## Fase 51 — Equipamentos, alfaiataria e personalização do jogador

**Objetivo:** permitir escolhas funcionais e visuais para o personagem.

**Escopo principal:**
- Armas, botas, anéis, acessórios, amuletos ou itens especiais com efeitos definidos.
- Equipamentos raros e melhorias vinculadas a mineração, combate e endgame.
- Roupas, chapéus, acessórios, alfaiataria, tingimento e combinações visuais.
- Inventário de aparência separado de atributos quando necessário.
- Compatibilidade com saves, UI, efeitos temporários e regras de combate.
- Novos sprites e retratos serão fornecidos pelo proprietário; agentes implementam apenas o pipeline técnico e os dados de integração.

**Critério de aceite:** bônus de equipamento são combinados sem duplicação; trocar aparência não altera atributos indevidamente; itens equipados persistem e migram.

## Fase 52 — Pets, correspondência e informações do mundo

**Objetivo:** dar vida à casa e fornecer informações diegéticas sobre o mundo e a rotina.

**Escopo principal:**
- Adoção e cuidado de pets, amizade, interações e estados persistentes.
- Televisão ou equivalente: previsão do tempo, sorte diária, receitas, dicas e programas especiais.
- Correspondência: cartas, convites, recompensas, avisos e mensagens de NPCs.
- Livros, publicações e vendedores de conhecimento com bônus ou informações.
- Calendário, aniversários, eventos, horários de lojas e informações de progresso.
- Integração com o sistema de notificação sem transformar a interface em uma lista excessiva de alertas.

**Critério de aceite:** informações correspondem ao estado real do mundo; cartas e recompensas não se repetem; pets não são apenas objetos decorativos e têm cuidados simples e compreensíveis.

## Fase 53 — Integração global, balanceamento e aceitação de ciclo completo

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

# 4. Dependências críticas

- A Fase 31 (concluída e aceita em 27/12/2026) estabeleceu a coleta silvestre e a ecologia sazonal sobre os sistemas agrícolas, econômicos e de mundo já existentes, evitando reimplementar funcionalidades anteriores.
- A Fase 32 (concluída e aceita em 31/12/2026) revisou a fundação técnica acumulada até a Fase 31, pré-requisito para a revisão de experiência descrita no bloco planejado da Fase 33.
- O bloco planejado como Fase 33 revisa e corrige o comportamento integrado dos sistemas existentes; a Fase 33 executada em 31/12/2026 foi a auditoria técnica/Engine/amostra (ver nota na seção da Fase 33). As Fases 34 em diante não estão autorizadas e devem partir dos defeitos críticos resolvidos ou formalmente registrados como bloqueios.
- A Fase 34 (minas) acrescenta uma nova fonte de recursos e deve respeitar inventário, economia, persistência, determinismo e ferramentas já estabilizados.
- A Fase 35 consolida XP e profissões depois que agricultura, pesca, coleta e mineração existirem; não antecipar progressão de habilidades para as fases anteriores.
- A Fase 36 depende de ingredientes e recursos das atividades já existentes; a Fase 37 depende das matérias-primas, economia e infraestrutura de containers/tempo.
- A Fase 38 conecta sistemas de itens e atividades por missões e pedidos; requer estados confiáveis de inventário, NPCs, relógio e persistência.
- As Fases 39–40 dependem de agenda, diálogo, amizade e persistência social confiáveis; romance e família devem estender o sistema social sem duplicá-lo.
- A Fase 41 precede a pecuária porque celeiros, galinheiros e instalações precisam existir antes dos animais.
- A Fase 42 precede reprodução, competições e automação avançada da Fase 43.
- A Fase 44 está reservada e não possui dependências ou entregáveis até que seu tema seja definido.
- A Fase 45 precisa de itens vindos de pesca, coleta, mineração e exploração.
- A Fase 46 depende do calendário, NPCs, amizade, animais e sistemas de eventos; minijogos específicos de festivais podem ser próprios dessa fase, sem antecipar o pacote geral de arcades da Fase 50.
- A Fase 47 desbloqueia a base geográfica e o transporte necessários ao endgame da Fase 48.
- A Fase 49 só deve ser implementada depois das habilidades da Fase 35 e de boa parte do conteúdo avançado.
- A Fase 51 deve respeitar mineração, combate e endgame já existentes; novos sprites e retratos continuam sujeitos à responsabilidade e autorização de arte definidas pelo proprietário.
- A Fase 53 integra tudo; não deve ser usada para esconder problemas que deveriam ter sido corrigidos nas revisões ou fases anteriores.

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
