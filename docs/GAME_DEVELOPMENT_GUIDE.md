# CCChaos Engine — Guia Oficial de Desenvolvimento de Jogos

<!--
Metadados do Documento:
- Projeto: CCChaos Engine
- Finalidade: Guia técnico oficial para desenvolvimento de jogos 2D sobre a CCChaos Engine
- Último lote implementado: Fase 33 — Auditoria técnica, evolução compatível da Engine e amostra independente (31/12/2026; executada sobre a base `8aecbef`, aguardando revisão/aceite do proprietário; commit local criado em 31/12/2026, sem tag/push; **2.083/2.083** testes em Debug e Release, builds 0/0; Engine **EXTEND** em `AreaWorldState.Enumerate()` e na escrita limitada do `JsonSaveStore`; remediação de `F32-002` no cache de forragem e de `F33-004` no diagnóstico do Game, com `--profile`/`--scene-cycles` rc=0; amostra `CCChaos.Engine.PortabilitySample` sem referência ao Game; ver seção própria ao final e `docs/phases/33/`). Lote anterior: Fase 32 — Revisão estrutural e técnica abrangente (28–31/12/2026; versão 0.3.2; revisão contínua encerrada em 31/12/2026 com commit, tag anotada `phase-32` e push de `main`/tag para `origin`, 2.036/2.036 testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0/15 PNGs; inclui Auto Run, HUD vertical/leitura no hover, colapso sob `--dev-tools`, repetição ao segurar UseTool, dicas sob preferência, hotbar dinâmica/Travar barra, `HudCard.png`, página Ouro & cheats, borda natural da Fazenda, casa compacta 12×11, saída automática de construções, estufa separada sem pedras nas bordas, mochilas 12/24/36 com `BackpackIcons.png`, itens no chão, notificações de item recebido, compra compacta e lançamento de pesca com barra/fisgada; Engine **KEEP**; ver seção própria ao final). Fase anterior: Fase 31 — Coleta Silvestre e Ecologia Sazonal (27/12/2026; coleta data-driven, ecologia sazonal, evento `amberBloom`, sete mapas ecológicos focados com acesso sul por contato na Fazenda e fade out/fade in via `ScreenFade`, árvores via `FarmProps.png`/`WildTreeAtlas`; Engine **EXTEND** em `TileGridQuery`; ver seção própria ao final), consolidada no corte aceito da Fase 31 (**aceita formalmente pelo proprietário em 27/12/2026**, tag `phase-31`; Fase 32 encerrada em 31/12/2026 por solicitação explícita do proprietário, consolidada em commit, marcada com a tag anotada `phase-32` e enviada ao remoto (`main` e tag), com suíte final **2.036/2.036** testes em Debug e Release, builds 0/0, `--validate-content` 0/0 e captura Release isolada rc=0; iniciada em 28/12/2026 como revisão estrutural e técnica contínua, incluindo Corrida automática/Auto Run, HUD vertical de estamina/vida, leitura no hover, colapso obrigatório sob `--dev-tools`, repetição contínua ao segurar UseTool, janela de dicas apenas sob preferência, hotbar dinâmica no topo com Travar barra de ferramentas, HUD superior deslocada e saída automática por contato das construções (casa/estufa), casa compacta 12×11 com arte provisória original de props e revisão/migração `phase32-1` com reconciliação, cartão superior do HUD com data/estação/clima/horário/ouro e arte provisória original `HudCard.png` — ver `docs/phases/32/`), preservando a correção de UX do modal de comércio (26/12/2026; clique esquerdo compra 1 unidade, segurar botão direito repete via `CommerceBuyRepeat` >650/600 ms, remoção de `Comprar`/`- quantidade +`; Engine **KEEP**; ver §16.23), consolidada no corte final da Fase 30 (**aceita formalmente pelo proprietário em 26/12/2026**, tag `phase-30`), preservando a Fase 29-B — Resumo Noturno de Remessas (lote isolado complementar à Fase 29 aceita, tag `phase-29`; Engine **KEEP**; ver seção final e `docs/phases/29b/PHASE29B_REPORT.md`), sucedendo a Fase 29 completa (Lotes A–H) — economia, lojas/comércio, comerciante itinerante, remessa diária, HUD de dinheiro `{0}g` abaixo do relógio, saldo/fazenda/data no inventário, save v1 aditivo, ciclos de 28/112 dias e relatório em `docs/phases/29/PHASE29_REPORT.md`, seguida da extração Engine pós-revisão (LOS em `TileCollision`, `TooltipPlacement`, `DeterministicRandom.NextSingle`, reuso de `ScrollWindow`). Engine: `ContainerTransaction` (EXTEND), `DeterministicRandom` (NEW), `TileCollision.HasLineOfSight` (MOVE/EXTEND), `TooltipPlacement` (MOVE). Game: `EconomyPricing`/`Wallet`/`ShippingBin`/`CommerceCatalog`/`CommerceState`/`CommerceService`/UI/persistência. A Fase 28 foi aceita em 18/12/2026 e a Fase 29 em 22/12/2026 (tag `phase-29`); a Fase 30 — Pesca foi implementada e verificada tecnicamente em 25/12/2026, recebeu arte provisória original (`FishingIcons.png`, D104/D105) e 8 capturas runtime em `docs/phases/30/captures/`, e foi aceita formalmente pelo proprietário em 26/12/2026 (tag `phase-30`, commit local, sem push); a arte final segue exclusiva do proprietário (`BLOCKED_OWNER_ASSET`) e os registros técnicos do agente (aprovação estética/manual `NOT VERIFIED`; gate E `PARTIAL`) permanecem históricos. Em 26/12/2026 a correção de comércio passou a usar abas **Comprar/Inventário** no modal (Inventário à direita de Comprar): Comprar exibe até 4 ofertas visíveis (4 em 480×270/800×600; 2 em 320×200), com sprite à esquerda, nome e preço unitário à direita, barra de rolagem lateral (setas, trilho e polegar arrastável), roda do mouse descendo a seleção item a item e sem botões Próxima/Anterior nem controles `Comprar`/`- quantidade +`; Inventário abre o inventário real 12×1 estilo baú. Na aba Comprar, clique esquerdo compra 1 unidade, `X`/`CheckAction` compra 1 da oferta selecionada e pressionar o botão direito compra 1 na hora, repetindo a compra de 1 em 1 enquanto segurado após >650 ms (reinício de 600 ms por repetição, conforme `ShopMenu`/`Game1` 1.6) via `CommerceBuyRepeat`; `TryBuyCommerceEntry` valida cursor/`CanReceivePurchase`, chama `CommerceService.TryBuy(quantity: 1)` e acumula no cursor via `TakePurchased`. A venda por clique esquerdo da pilha, clique direito de 1 unidade e Shift+direito da metade arredondada para cima usa `CommerceService` com quantidade opcional/idempotência incluindo quantidade; itens não aceitos ficam esmaecidos, cursor de compra só move/empilha/devolve com segurança e guarda de UI de 180 ms protege compras iniciais/`CheckAction` e vendas (sem bloquear os tiques de repetição). **1.825/1.825** testes em Debug e Release, `--validate-content` 0/0 e smoke Release isolado de 180 frames; layouts e `CommerceBuyRepeat` em testes novos/atualizados; Engine KEEP; inspeção visual/manual `NOT VERIFIED`; sem alterar a situação da Fase 29-B nem da Fase 30
- Última tag local: `phase-32` no commit de encerramento da Fase 32 (tag anterior: `phase-31`; tags históricas: `phase-30`, `phase-29`, `phase-28` etc.; fases 25–27 evoluíram localmente, Fase 27 em `7136316`)
- Revisão Git de Referência: commit de encerramento da Fase 32 (revisão estrutural e técnica contínua, documentação e testes) marcado com a tag anotada `phase-32`; `main` e `phase-32` enviados para `origin`
- Data de Publicação: Dezembro de 2026
- Última Revisão: 31/12/2026
- Escopo: Guia completo para desenvolvedores de jogos (C#, .NET 10, MonoGame 3.8.6 DesktopGL), capítulos 1–20
- Documento Mestre Normativo: CCChaos Engine Master Development Plan 3.0
-->

> **Referência Normativa:** Este guia é a documentação técnica oficial voltada a desenvolvedores que criam jogos utilizando a **CCChaos Engine**. Todo o conteúdo aqui descrito é baseado na implementação real e verificada do repositório, com foco rigoroso em integridade técnica, desempenho determinístico de runtime e alocações controladas, com zero alocação no desenho/ordenação em estado estacionário.

> **Documentos autoritativos do repositório:** [README](../README.md) · [Arquitetura](ARCHITECTURE.md) · [Decisões](DECISIONS.md) · [Progresso](PROGRESS.md). Este guia é a exceção autorizada à regra dos quatro documentos; ele explica **como usar** os sistemas existentes, enquanto os demais documentos permanecem responsáveis pelo estado do projeto, pelas decisões arquiteturais e pelo histórico de fases.

### Legenda de status

| Indicador | Significado |
|---|---|
| **Implementado e verificado** | Existe no código e é exercitado por testes, build, smoke ou uso documentado. |
| **Parcial** | Existe, mas tem limitações explícitas de escopo, plataforma ou integração. |
| **Planejado** | Descrito no Plano 3.0 ou como direção futura; **não** é uma API atual. |

Exemplos marcados como **conceituais** ilustram um padrão de implementação e não devem ser tratados como código compilado ou como API pública existente.

---

## Sumário

1. [Capítulo 1: Introdução à CCChaos Engine](#capítulo-1-introdução-à-ccchaos-engine)
2. [Capítulo 2: Configuração do Ambiente de Desenvolvimento](#capítulo-2-configuração-do-ambiente-de-desenvolvimento)
3. [Capítulo 3: Estrutura do Projeto e Organização do Código](#capítulo-3-estrutura-do-projeto-e-organização-do-código)
4. [Capítulo 4: Ciclo de Vida da Aplicação e Loop de Jogo](#capítulo-4-ciclo-de-vida-da-aplicação-e-loop-de-jogo)
5. [Capítulo 5: Primeiros Passos: Criando Seu Primeiro Jogo](#capítulo-5-primeiros-passos-criando-seu-primeiro-jogo)
6. [Capítulo 6: Sistema de Renderização 2D](#capítulo-6-sistema-de-renderização-2d)
7. [Capítulo 7: Mapas e Ambientes Baseados em Tiles](#capítulo-7-mapas-e-ambientes-baseados-em-tiles)
8. [Capítulo 8: Sistema de Entidades e Personagens](#capítulo-8-sistema-de-entidades-e-personagens)
9. [Capítulo 9: Sistema de Entrada e Controles](#capítulo-9-sistema-de-entrada-e-controles)
10. [Capítulo 10: Colisão e Movimentação no Mundo](#capítulo-10-colisão-e-movimentação-no-mundo)
11. [Capítulo 11: Gerenciamento de Cenas e Estado do Mundo](#capítulo-11-gerenciamento-de-cenas-e-estado-do-mundo)
12. [Capítulo 12: Gerenciamento de Conteúdo e Assets](#capítulo-12-gerenciamento-de-conteúdo-e-assets)
13. [Capítulo 13: Interface de Usuário e Diálogos](#capítulo-13-interface-de-usuário-e-diálogos)
14. [Capítulo 14: Sistema de Áudio](#capítulo-14-sistema-de-áudio)
15. [Capítulo 15: Persistência: Sistema de Save e Load](#capítulo-15-persistência-sistema-de-save-e-load)
16. [Capítulo 16: Construindo Gameplay: Mecânicas no Estilo Stardew Valley](#capítulo-16-construindo-gameplay-mecânicas-no-estilo-stardew-valley)
17. [Capítulo 17: Testes, Perfil e Diagnóstico](#capítulo-17-testes-perfil-e-diagnóstico)
18. [Capítulo 18: Boas Práticas, Padrões e Armadilhas Comuns](#capítulo-18-boas-práticas-padrões-e-armadilhas-comuns)
19. [Capítulo 19: Limitações Atuais e Roadmap de Desenvolvimento](#capítulo-19-limitações-atuais-e-roadmap-de-desenvolvimento)
20. [Capítulo 20: Fluxo de Trabalho Prático de Desenvolvimento](#capítulo-20-fluxo-de-trabalho-prático-de-desenvolvimento)

---

## Capítulo 1: Introdução à CCChaos Engine

### 1.1 O Que É a CCChaos Engine
A **CCChaos Engine** é uma engine de jogos 2D sob medida, desenvolvida sobre o framework **MonoGame 3.8.6 DesktopGL** e runtime **.NET 10** (C# 14). Seu propósito fundamental é fornecer a infraestrutura arquitetural e técnica especializada necessária para suportar jogos 2D ricos em simulação, com mundos persistentes, mapas baseados em tiles, ordenação de profundidade visual determinística, colisão com resposta contínua, diálogo linear baseado em dados e gerenciamento robusto de estado.

A CCChaos Engine **não é um framework genérico** nem um toolkit utilitário solto. Trata-se de uma engine coesa com fronteiras estritas de arquitetura, cujas decisões são orientadas por evidências e testes automatizados.

### 1.2 Relação com o MonoGame
A engine adota uma política mandatória **MonoGame-First**:
- O MonoGame fornece as abstrações fundamentais de plataforma: acesso ao subsistema gráfico via OpenGL (`GraphicsDevice`), entrada de teclado e mouse, gerenciamento de áudio com OpenAL (`SoundEffect`, `SoundEffectInstance`), e pipeline de conteúdo clássico (`ContentManager` via MGCB).
- A CCChaos Engine **não substitui** o MonoGame onde ele já fornece soluções sólidas. Em vez disso, a engine constrói os subsistemas de alto nível que faltam ao MonoGame para jogos top-down:
  1. Renderizador 2D com resolução interna virtual fixa e suporte a letterboxing exato (`Integer` e `Fit`).
  2. Ordenação de profundidade por Y dos pés (`DepthSortKey` e `DepthSort`) determinística e livre de alocações.
  3. Leitor e renderizador nativo de mapas Tiled JSON (`.tmj`) com subset validado.
  4. Resolução analítica de colisões em grade (`TileCollision`) com deslizamento suave e prevenção de tunneling.
  5. Camada de mutabilidade espacial em tempo de execução (`DynamicObstacleGrid` e `WorldState`).
  6. Gerenciamento formal de ciclo de vida de cenas (`SceneManager`, `IScene`).
  7. Persistência atômica versionada em JSON (`JsonSaveStore<T>`).
  8. Sistema de entrada desacoplado por ações semânticas (`ActionInput<TAction>`).

### 1.3 Inspiração em Stardew Valley
A principal referência de projeto da CCChaos Engine são os requisitos técnicos observados em jogos de simulação de fazenda e aventura como *Stardew Valley*. Esse estilo de jogo impõe demandas computacionais específicas:
- **Mundo em grade com mutabilidade dinâmica:** árvores que podem ser cortadas, pedras quebradas, sementes plantadas, cercas erguidas e baús posicionados.
- **Persistência espacial entre áreas:** sair de uma fazenda para uma mina ou cidade e retornar deve preservar exatamente o estado modificado daquele local.
- **Ordenação visual determinística por Y:** entidades e elementos de cenário altos (como árvores e construções) precisam ser renderizados corretamente: personagens desenhados atrás de uma copa de árvore quando acima de sua raiz, e desenhados à frente do tronco quando abaixo dele.
- **Interações de proximidade:** NPCs que patrulham, respondem ao jogador quando abordados e travam a simulação do mundo durante caixas de diálogo modais.
- **Estabilidade extrema de cadência:** taxa estável de 60 FPS/UPS, sem micro-engasgos causados por coletas periódicas do Garbage Collector (GC).

### 1.4 Separação Arquitetural: Engine vs Jogo
O ecossistema é estritamente particionado em duas camadas fundamentais:

```mermaid
flowchart TD
    subgraph App["Camada do Consumidor / Jogo"]
        Game["CCChaos.Game (Executável)"]
        Scenes["Cenas Concretas (DemoScene)"]
        GameplayEntities["Entidades de Gameplay (DemoCharacter, DemoNpc)"]
        GameData["Configurações & Assets (settings.json, dialogue.json)"]
    end

    subgraph Core["Camada da Engine (CCChaos.Engine)"]
        ScenesMgr["SceneManager / IScene"]
        Render["SpriteRenderer / Camera2D / DepthSort"]
        CollisionSystem["TileCollision / DynamicObstacleGrid / ICollisionSource"]
        WorldPersist["WorldState / AreaWorldState"]
        InputSystem["ActionInput / GameplayInputGate"]
        MapSystem["TileMap / TiledMapReader / TileMapRenderer"]
        SaveSystem["JsonSaveStore / IStorageLocation"]
    end

    subgraph Base["Camada Base"]
        MG["MonoGame 3.8.6 DesktopGL"]
        NET[".NET 10 Runtime"]
    end

    Game --> Scenes
    Scenes --> GameplayEntities
    Game --> GameData
    Game --> Core
    Core --> Base
```

- **`CCChaos.Engine` (Biblioteca de Classes):** Não contém nenhuma referência ao projeto do jogo (`CCChaos.Game`). Não sabe o que é um "fazendeiro", "machado", "árvore" ou "portal de teste". Fornece apenas primitivas formais (`Entity`, `TileMap`, `DynamicObstacleGrid`, `PlacedObjectState`, etc.).
- **`CCChaos.Game` (Executável):** Consome a engine, implementa as regras de jogo, carrega assets específicos, define as ações concretas do jogador (`DemoAction`), monta as cenas (`DemoScene`) e orquestra a experiência interativa.

### 1.5 Filosofia e Ordem de Prioridades
Toda linha de código e projeto na engine obedece à seguinte hierarquia de valores:
1. **Corretude e integridade de dados:** O jogo não pode corromper saves, transpassar paredes nem dessincronizar índices.
2. **Manutenibilidade:** Código legível, fortemente tipado e livre de construções obscuras.
3. **Simplicidade:** Não criar abstrações para requisitos hipotéticos futuros.
4. **Desempenho estável em runtime:** Zero alocações gerenciadas no loop principal (`Update` e `Draw`).
5. **Eficiência de memória:** Reutilização de buffers e ausência de retenção inadvertida de assets em cenas descarregadas.
6. **Extensibilidade prática:** Composição simples e contratos enxutos via interfaces onde comprovadamente necessário (`ICollisionSource`, `IScene`, `IStorageLocation`).
7. **Portabilidade:** Linux x64 verificado; Windows apenas build/cross-publish; preparação arquitetural para Android.

### 1.6 Resumo do Que Já Existe

A tabela abaixo resume a infraestrutura verificada automaticamente até a Fase 16E. A Fase 15 está implementada, verificada automaticamente e formalmente aceita, tagueada como `phase-15`; as Fases 12, 13 e 14 também foram formalmente aceitas pelo proprietário. A Fase 16 está implementada, verificada automaticamente pela regressão 16E e formalmente aceita, tagueada como `phase-16`. A conferência manual do agente não foi executada para F5/F9, para o marcador visual, para os desvios de navegação nem para a UI da Fase 16. Consulte o [PROGRESS.md](PROGRESS.md) para evidências e limites por etapa.

| Área | Status | O que existe |
|---|---|---|
| Ciclo de vida e cenas | **Implementado e verificado** | `SceneManager`, `IScene`, transições deferidas e ownership de cenas. |
| Renderização 2D | **Implementado e verificado** | `SpriteRenderer`, resolução interna, `ScalingMode.Integer`/`Fit`, câmera, passes Background/World/Foreground. |
| Profundidade e sprites altos | **Implementado e verificado** | `DepthSortKey`, `DepthSort`, props com área visual separada do footprint e sobreposição pelo passe `Foreground`. |
| Mapas Tiled | **Parcial** | Subset estrito de `.tmj` ortogonal finito; sem grupos, base64, tilesets externos, polígonos ou templates. Propriedades de camada/tile são preservadas e o jogo interpreta `layerRole`, `terrain`, `farmable`, `diggable`, `depthMode` e `checkDialogueId`. |
| Colisão | **Implementado e verificado** | `TileCollision` com sweep por eixo e `DynamicObstacleGrid` para obstáculos de runtime. |
| Entidades e interação | **Implementado e verificado** | Primitivas `Entity`, `EntityCollection`, `EntityState`, `InteractionQuery`; não há ECS nem física de entidades. |
| Navegação de NPCs | **Implementado e verificado automaticamente (14E + lote 4)** | BFS determinística em quatro direções sobre `ICollisionSource`, seguimento cardinal e integração 1×1 tile; o lote 4 acrescentou destinos de agenda e travessia direta por portal, sem navmesh, A* ou pegadas maiores. |
| Agenda/presença de NPCs | **Implementado e verificado automaticamente (lote 4)** | Catálogo opcional em `Data/schedules.json` com `facing`, partidas em blocos de 10 min, variante estação/dia com fallback, roster lógico por processo, projeção por área, continuação pelo spawn de destino e save compatível com o formato anterior; NPC sem agenda mantém a patrulha. Sem clima, festivais, relações ou rota multi-hop. |
| Input | **Implementado e verificado automaticamente** | Ações digitais, composição teclado/mouse, bordas, supressão até liberação e `GameplayInputGate`; gamepad/touch são planejados. |
| Targeting espacial | **Implementado e verificado automaticamente** | `TargetResolver` para direção/cursor, tiles, entidades e objetos runtime; o proprietário confirmou a inspeção por mouse. A auditoria não reproduziu individualmente todos os casos manuais. |
| Tempo de simulação | **Implementado e verificado automaticamente (13D + lote 2)** | Clock persistido, scheduler one-shot e cursor por área; calendário 6h–2h e transição diária são política do Game; sem avanço em background. |
| Animação | **Implementado e verificado** | `SpriteSheet`, `AnimationClip`, `AnimationPlayer`; a escolha de poses pertence ao jogo. |
| UI e diálogo | **Parcial** | `DialogueSession`, `TextWrapper`, diálogo linear, supressão modal e consumo de cliques do HUD; não há sistema de widgets ou escolhas. |
| UI de apresentação e inventário | **Implementado e verificado automaticamente (17B/17C/17D + Fidelidade 5.0)** | `SlotGridLayout`/`SlotSelection` na engine; hotbar, menu modal e tooltip da demo ligados ao inventário real de farming. Desde o lote 1 da Fidelidade 5.0, `UseTool`/`CheckAction` são contextuais e a hotbar aceita `1`–`0`, `-`/`+`, roda e clique. A Fase 16 foi aceita como `phase-16` e a Fase 17 como `phase-17`; os lotes 1–3 da Fidelidade 5.0 permanecem não commitados. |
| Áudio | **Implementado e verificado** | `AudioChannel` sobre `SoundEffectInstance`; música/efeito da demo e fallback para ausência de hardware. |
| Validação de conteúdo | **Implementado e verificado automaticamente (15E)** | Validação headless de JSON, mapas, referências de textura e vínculos semânticos; CLI `--validate-content`; não cobre assets fixos no código, `.mgcb`, dimensões de `.xnb`, formatos não-PNG ou `image` do tileset. |
| Persistência | **Implementado e verificado** | `JsonSaveStore<T>` versionado, envelope estrito e publicação atômica no filesystem local. |
| Estado de mundo | **Implementado e verificado** | `WorldState`, `AreaWorldState` e `PlacedObjectState` para objetos colocados em runtime. |
| Gameplay de gênero | **Parcial (farming, terreno e interação na demo, 17B/17C/17D + lote 3)** | Farming existe em `CCChaos.Game.Farming`, com inventário de 12 slots, cultivos, dias e save persistente, legado e reconciliação de áreas inativas. O lote 3 acrescentou terreno autorado, `farmable`/`diggable` e placa contextual; o lote 4 acrescentou agenda simples e presença lógica de NPCs no jogo. Mining, combate, crafting e progressão de mundo ainda não são APIs atuais. |
| Plataformas | **Parcial** | Linux executado; Windows apenas build/cross-publish; Android planejado. |

O ponto mais importante para um novo desenvolvedor é a fronteira: a engine fornece **primitivas espaciais, de renderização, input, cenas e persistência**; as **regras de fazenda, combate, inventário e progressão pertencem ao jogo**. Os capítulos seguintes mostram como usar as primeiras sem inventar as segundas.

---

## Capítulo 2: Configuração do Ambiente de Desenvolvimento

### 2.1 SDK e Ferramentas Fixadas
A CCChaos Engine utiliza o ecossistema .NET 10. O `global.json` fixa a baseline 10.0.403 e aceita feature bands posteriores compatíveis de .NET 10 com `rollForward: latestFeature`; versões anteriores ou previews não são aceitas.

```json
{
  "sdk": {
    "version": "10.0.403",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  },
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```

Em 05/12/2026, a validação local usou o SDK 10.0.403 e MonoGame DesktopGL 3.8.6.

O arquivo `Directory.Build.props` unifica as diretrizes de compilação da solução:
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <Deterministic>true</Deterministic>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```
> [!IMPORTANT]
> `TreatWarningsAsErrors` está ativado como `true`. Qualquer warning gerado pelo compilador C# interromperá a compilação como um erro fatal.

### 2.2 Ambiente Linux
O ambiente de referência histórico é Manjaro Linux x64. Use um SDK oficial .NET 10 compatível com `global.json`; não é necessário instalar templates MonoGame para compilar um checkout existente.

Se o SDK estiver em um diretório não padrão, aponte `DOTNET_ROOT` para ele e coloque o binário no `PATH`:
```bash
export DOTNET_ROOT="/caminho/para/o/sdk"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --version
```

O valor deve ser compatível com o `global.json`. O projeto não depende de caminhos do proprietário nem de um SDK instalado dentro do checkout.

### 2.3 Ambiente Windows (x64)
O repositório possui build/cross-publish para `win-x64`, mas **a execução de runtime no Windows não foi verificada nesta máquina**. Não trate o pacote Windows como compatibilidade de runtime comprovada.

Para um ambiente Windows com o SDK 10.0.403 instalado, os comandos esperados são:
```powershell
dotnet build CCChaos.sln -c Debug
dotnet run --project src/CCChaos.Game
```
Esses comandos são a continuação natural do mesmo projeto `net10.0`/DesktopGL; a validação efetiva de janela, DPI, driver OpenGL, áudio, saves e descarte ainda precisa ser feita por um desenvolvedor no Windows. O pacote publicado é autocontido e inclui o runtime, mas não inclui driver OpenGL nem bibliotecas do sistema operacional.

A referência de publicação está em `scripts/publish.sh`, que produz `linux-x64` e `win-x64`; o script foi executado no Linux e o conteúdo PE foi inspecionado, não executado.

### 2.4 Editor Recomendado: Visual Studio Code
O repositório inclui configurações prontas na pasta `.vscode/`:
- `.vscode/tasks.json`: tarefas `restore-tools`, `build` (Debug), `test` (Debug) e `run`. Não há tarefa de build Release configurada; para Release, use o comando de terminal documentado em 2.5.
- `.vscode/launch.json`: depuração via `coreclr` para `CCChaos.Game`, com perfil de execução contínua ou encerramento após 120 frames (`--frames 120`).
- A tarefa `build` depende de `dotnet tool restore`; o debug usa o binário `src/CCChaos.Game/bin/Debug/net10.0/CCChaos.Game.dll`.

O depurador interativo do VS Code ainda depende de conferência local do proprietário; a existência dos arquivos não prova que o debug foi executado.

### 2.5 Comandos de Linha de Comando Essenciais
Todos os comandos devem ser executados a partir da raiz do repositório:

1. **Restaurar ferramentas locais e dependências NuGet:**
   ```bash
   dotnet tool restore
   dotnet restore CCChaos.sln
   ```

2. **Compilar a solução inteira (Debug e Release):**
   ```bash
   dotnet build CCChaos.sln -c Debug --no-restore -m:1
   dotnet build CCChaos.sln -c Release --no-restore -m:1
   ```

3. **Executar a suíte completa de testes automatizados (1.165 testes na baseline de 05/12/2026):**
   ```bash
   dotnet test --solution CCChaos.sln -c Debug --no-build
   ```

4. **Executar o jogo interativo normalmente:**
   ```bash
   dotnet run --project src/CCChaos.Game --no-build
   ```

5. **Executar testes automatizados com encerramento por frames (Smoke Test):**
   ```bash
   dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory /tmp/ccchaos-guide-smoke
   ```

6. **Executar validação intensiva de transição de cenas (1000 ciclos):**
   ```bash
   dotnet run --project src/CCChaos.Game -c Release --no-build -- --scene-cycles 1000 --save-directory /tmp/ccchaos-guide-cycles
   ```

7. **Executar rotina automatizada de perfil e alocações de memória (Release):**
   ```bash
   dotnet run --project src/CCChaos.Game -c Release --no-build -- --profile 3600 --save-directory /tmp/ccchaos-guide-profile
   ```

8. **Isolar o slot de save durante uma sessão de teste:**
   ```bash
   dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory /tmp/ccchaos-guide-save
   ```
   O diretório precisa ser absoluto. `--save-directory` pode ser combinado com `--frames`, `--scene-cycles` ou `--profile`.

9. **Validar o conteúdo headless (sem abrir janela):**
   ```bash
   dotnet run --project src/CCChaos.Game --no-build -- --validate-content src/CCChaos.Game
   dotnet run --project src/CCChaos.Game --no-build -- --validate-content
   ```
   Sem caminho, a raiz é a pasta da aplicação (`AppContext.BaseDirectory`). Códigos: `0` válido, `1` erros de conteúdo e `2` uso inválido. Avisos não falham; detalhes na seção 17.9.

10. **Gerar o pacote de capturas reais da Fase 28 (opt-in):**
    ```bash
    dotnet run --project src/CCChaos.Game -c Release --no-build -- \
      --phase28-capture "$PWD/artifacts/phase28-owner-review"
    ```
    O diretório precisa estar ausente ou vazio; as 15 capturas são gravadas com
    `FileMode.CreateNew` pelos passes normais do renderer, com save temporário isolado.
    O modo recusa `--personal`, `--dev-tools`, saves/perfis, título, combate, temporada e
    outros modos scripted conflitantes. Fixtures, perfil fixo, anotações e limitações
    estão em `artifacts/phase28-owner-review/README.md`; as capturas não substituem a
    revisão visual do proprietário.

**Aceite da Fase 12:** o proprietário aprovou a fase e autorizou a tag `phase-12`. A implementação e regressões automatizadas estão descritas em [PROGRESS.md](PROGRESS.md); a confirmação manual específica registrada foi a inspeção por mouse, sem alegar reprodução independente de cada item da checklist.

**Verificação automatizada da Fase 13E (10/11/2026):** build Debug e Release com **0 warnings e 0 erros**; **283 testes aprovados** em cada configuração; smoke de 180 frames, 1000 transições e perfil Release de 1800 frames encerraram normalmente com recursos 0/0/0. O perfil mediu zero bytes em update/draw nos quatro cenários e GC 0/0/0. Os testes usam fixture v1 antigo e store temporário para clock/progresso multiárea. O proprietário aceitou a Fase 13 e autorizou a tag `phase-13`; F5/F9 interativo e validação visual do marcador não foram executados pelo agente.

**Verificação automatizada da Fase 14E (12/11/2026):** build Debug e Release com **0 warnings e 0 erros**; **359 testes aprovados** em cada configuração. Smoke de 180 frames, 1000 transições e perfil Release de 1800 frames encerraram normalmente com recursos 0/0/0. O perfil registrou **0 bytes no draw**; o update teve alocações transitórias do BFS (40, 166.472, 0 e 110.944 bytes nos cenários diálogo, caminhada, colisão e câmera), sem alegação de zero alocação universal. A primeira tentativa de perfil foi descartada por throttling a 1 FPS; a segunda completou com stalls de cerca de 1 s. F5/F9 interativo e inspeção visual de desvios não foram executados pelo agente.

**Verificação automatizada da Fase 15E (14/11/2026):** build Debug e Release com **0 warnings e 0 erros**; **442 testes aprovados** em cada configuração, 0 falhas e 0 skips. A CLI `--validate-content` retornou `0` com **0 erros e 0 avisos** tanto na raiz de origem quanto na saída compilada. Smoke de 180 frames: **237 updates / 180 frames**, recursos 0/0/0; 1000 transições: **1.065 updates / 1.055 frames**, recursos 0/0/0 e heap de 2.556.936 a 2.561.848 bytes. O perfil Release de 1800 frames encerrou com **1.825 updates / 1.800 frames**, recursos 0/0/0, GC 0/0/0 e `inactiveUpdates=0`; o draw mediu **0 bytes** nos quatro cenários e o update mediu 0/111.000/0/55.472 bytes em diálogo/caminhada/colisão/câmera. Na época da 15E, a Fase 15 permanecia pendente de aceite formal; o aceite posterior do proprietário e a tag `phase-15` estão registrados em D055. F5/F9 interativo e inspeção visual não foram executados pelo agente.

**Verificação automatizada da Fase 16E (16/11/2026):** build Debug e Release com **0 warnings e 0 erros**; **511 testes aprovados** em cada configuração, 0 falhas e 0 skips. A CLI `--validate-content` retornou `0` com **0 erros e 0 avisos** na raiz de origem e nas saídas compiladas Debug e Release. Smoke de 180 frames: **186 updates / 180 frames**, recursos 0/0/0. A repetição válida do perfil Release de 1800 frames encerrou com **1.825 updates / 1.800 frames**, recursos 0/0/0, GC 0/0/0 e `inactiveUpdates=0`; o draw mediu **0 bytes** nos quatro cenários e o update mediu 0/111.000/0/55.472 bytes. A primeira execução do perfil foi descartada por throttling (`inactiveUpdates=375`, picos próximos de 1 s) e não é evidência. 1000 transições concluíram **1.065 updates / 1.015 frames**, com recursos 0/0/0 no descarte e heap de 2.640.832 a 2.662.752 bytes. O perfil não abre menu nem tooltip, portanto o zero de draw cobre somente os quatro cenários instrumentados. Na época da 16E, a Fase 16 permanecia pendente de aceite formal; o aceite posterior do proprietário e a tag `phase-16` estão registrados em D061. F5/F9 interativo e a checklist manual da UI não foram executados pelo agente.

**Verificação automatizada da Fidelidade 5.0 — Lote 1 (17/11/2026, não commitada):** build Debug e Release com **0 warnings e 0 erros**; **636 testes aprovados** em cada configuração, 0 falhas e 0 skips. A CLI `--validate-content` retornou `0` com **0 erros e 0 avisos** na origem e nas saídas Debug/Release. Smoke isolado de 180 frames: código 0, **200 updates / 180 frames**, recursos 0/0/0 no descarte. Perfil isolado de 1800 frames: código 0, **1.825 updates / 1.800 frames**, quatro cenários amostrados e **0 bytes de draw**; o update alocou cerca de 111 KB na caminhada e 55 KB na câmera, compatível com BFS/atualização preexistentes. `--scene-cycles 1000`: código 0, **1.064 transições**, **1.091 updates / 183 frames**, recursos 0/0/0. A inspeção visual, o áudio e a interação manual não foram executados; o novo esquema de controles ainda não foi aceito pelo proprietário.

---

## Capítulo 3: Estrutura do Projeto e Organização do Código

### 3.1 Visão Geral dos Projetos na Solução
A solução `CCChaos.sln` possui três projetos bem definidos:

| Projeto | Caminho | Tipo | Propósito |
|---|---|---|---|
| `CCChaos.Engine` | `src/CCChaos.Engine/` | Biblioteca de Classes (`net10.0`) | Infraestrutura técnica reutilizável e agnóstica de gameplay |
| `CCChaos.Game` | `src/CCChaos.Game/` | Executável (`net10.0`, DesktopGL) | Implementação concreta do jogo, cenas, assets e regras |
| `CCChaos.Engine.Tests` | `tests/CCChaos.Engine.Tests/` | Projeto de Testes xUnit v3 | 1.165 testes na baseline de 05/12/2026, cobrindo Engine, Game, conteúdo, persistência, farming, combate, título e menu |

### 3.2 O Projeto `CCChaos.Engine`
A engine está dividida nos seguintes namespaces:

- `CCChaos.Engine`: Definições globais de inicialização da janela (`WindowSettings`).
- `CCChaos.Engine.Animation`: Controle de animações 2D (`AnimationClip`, `AnimationPlayer`).
- `CCChaos.Engine.Audio`: Gerenciamento de canais de reprodução com `SoundEffectInstance` (`AudioChannel`).
- `CCChaos.Engine.Collision`: Consultas AABB contra a grade e colisão dinâmica (`ICollisionSource`, `TileCollision`, `DynamicObstacleGrid`).
- `CCChaos.Engine.Diagnostics`: Acúmulo de estatísticas de CPU, taxa de quadros e alocações (`FrameDiagnostics`, `DiagnosticsSnapshot`).
- `CCChaos.Engine.Entities`: Identidades espaciais, coleções ativas e consultas de interação (`Entity`, `EntityCollection`, `EntityState`, `InteractionQuery`).
- `CCChaos.Engine.Input`: Entrada desacoplada por ações, teclado, mouse e controle de modais (`IInputSource<TAction>`, `ActionInput<TAction>`, `KeyboardInputSource<TAction>`, `MouseInputSource<TAction>`, `IMouseInputState`, `CompositeInputSource<TAction>`, `GameplayInputGate`).
- `CCChaos.Engine.Maps`: Carregamento e renderização de mapas Tiled JSON (`TileMap`, `TileSet`, `TileLayer`, `MapObject`, `TiledMapReader`, `TileMapRenderer`).
- `CCChaos.Engine.Navigation`: BFS determinística em grade e seguimento cardinal de waypoints (`GridPathfinder`, `GridPathResult`, `GridPathStatus`, `GridPathFollower`, `GridPathFollowResult`).
- `CCChaos.Engine.Persistence`: Armazenamento síncrono versionado com publicação atômica (`IStorageLocation`, `JsonSaveStore<T>`, `SaveLoadResult<T>`, `SaveWriteResult`).
- `CCChaos.Engine.Rendering`: Renderizador de sprites 2D com resolução interna, câmera, ordenação por pés e layout (`SpriteRenderer`, `Camera2D`, `DepthSortKey`, `DepthSort`, `PresentationLayout`, `DisplayMetrics`, `RenderingSettings`, `RenderLayer`, `ScalingMode`, `SpriteSheet`).
- `CCChaos.Engine.Scenes`: Ciclo de vida e orquestração de cenas (`IScene`, `SceneManager`).
- `CCChaos.Engine.UI`: Sessão de texto imutável, quebra de linha por métrica visual e primitivas puras de slots (`DialogueSession`, `TextWrapper`, `SlotGridLayout`, `SlotSelection`).
- `CCChaos.Engine.World`: Estado autoritativo de modificações espaciais do mundo (`PlacedObjectState`, `AreaWorldState`, `WorldState`).

### 3.3 O Projeto `CCChaos.Game`
O jogo consumidor organiza suas classes de forma orientada a composição. Desde o lote 1 da Fidelidade 5.0, os arquivos estão agrupados por responsabilidade sem alteração de namespaces (`CCChaos.Game` e `CCChaos.Game.Farming`):
- `Program.cs`: Ponto de entrada CLI, análise de argumentos (`--frames`, `--profile`, etc.) e inicialização.
- `DemoGame.cs`: Subclasse de `Microsoft.Xna.Framework.Game`, dona do ciclo de vida, content e instâncias principais.
- `DemoConfiguration.cs`: leitura e validação de `Data/settings.json`, incluindo bindings de teclado/mouse, `runSpeedMultiplier`, `worldZoomPercent` (75–200 em passos de 5, padrão 100) e `uiScalePercent` (75–150 em passos de 5, padrão 100).
- `Gameplay/DemoScene.cs`: Implementação de `IScene` com a lógica interativa da área atual (movimento, corrida, ações contextuais, colocação/remoção, colisão e diálogo).
- `Gameplay/DemoCharacter.cs` e `Gameplay/Npc/`: composição de `Entity`, poses visuais, patrulha com navegação BFS e resposta.
- `Gameplay/Input/`: `DemoAction` e `DemoGameplayBarrier`; o enum define as intenções lógicas e a barreira classifica ações mantidas.
- `Gameplay/Calendar/`: componentes puros do ciclo diário do lote 2 da Fidelidade 5.0. `GameCalendar` deriva data/horário de `WorldTicks`, `GameDate` converte o dia absoluto em ano/estação/dia e `DayTransitionPlanner` calcula sono/colapso, o próximo despertar e a agricultura candidata. Não dependem de cena, gráficos, input ou save.
- `Gameplay/Farming/`: módulo game-owned dos Stages 17B/17C/17D. `FarmingSession` coordena o estado persistente, as transações de ferramenta/plantio/colheita, os limites de dia e a reconciliação em lote; `FarmingAssets` carrega catálogos, mensagens e atlas; `FarmingVisuals` resolve os frames de solo/cultivo. `FarmingState`, `Inventory`, catálogos e DTOs permanecem puros e testáveis sem `Game`.
- `World/`: `MapAssets` e `PropAssets`.
- `Presentation/UI/`: estado transitório, derivação do inventário real, desenho e consumo de ponteiro da hotbar, do menu modal, do tooltip e do prompt de sono. As entradas vêm de `Inventory`; a geometria e a seleção continuam transitórias e não entram no save. O prompt de sono não possui data nem relógio próprios.
- `Presentation/Rendering/`: `PlayerAssets`; `Presentation/Audio/`: `DemoAudio`.
- `Persistence/`: `DemoSaveData` e `DesktopStorageLocation`; implementação do jogo para `IStorageLocation`, usando `LocalApplicationData/CCChaos/Demo` ou um diretório absoluto informado por `--save-directory`.
- `Diagnostics/`: `SceneResourceCounts`, `SceneStressCheck` e `DemoPerformanceRun`; contadores de recursos, validação de ciclos de cena e roteiro de perfil, não APIs da engine.
- `ContentValidation/`: validação headless do conteúdo autorado e da CLI `--validate-content`.
- `Data/`: Dados brutos em formato JSON copiados para o diretório de saída:
  - `settings.json`: Configurações de janela, renderização (incluindo `worldZoomPercent` e `uiScalePercent`), velocidades, bindings e textos.
  - `dialogue.json`: Conversas de NPCs estruturadas por falas e páginas.
  - `props.json`: Metadados visuais e footprints de obstáculos/árvores.
  - `player-animation.json`: Clips e temporizações da animação do personagem.
  - `items.json`, `crops.json`, `farmland.json` e `farming-messages.json`: catálogos e mensagens do farming.
  - `Maps/`: Mapas ortogonais Tiled JSON (`Farm.tmj`, `Farmhouse.tmj`).
- `Content/`: Pipeline MGCB contendo texturas originais (`Player.png`, `Terrain.png`, `Props.png`, `Farming.png`), áudios (`Music.wav`, `Interact.wav`) e fontes TrueType (`DejaVuSans.ttf`).

### 3.4 O Pipeline de Conteúdo (MGCB)
Os assets binários (.xnb) são compilados utilizando a ferramenta oficial `MonoGame.Content.Builder.Task 3.8.6`, invocada automaticamente no momento do build:
- Texturas são importadas como `TextureImporter` e processadas como `TextureProcessor` com `Color` premultiplicado e sem mipmaps.
- Efeitos sonoros utilizam `WavImporter` e `SoundEffectProcessor`.
- A fonte utiliza `FontDescriptionImporter` e `FontDescriptionProcessor`, gerando `SpriteFont` binária a partir de `Fonts/Diagnostics.spritefont` e `Fonts/DejaVuSans.ttf`.

---

## Capítulo 4: Ciclo de Vida da Aplicação e Loop de Jogo

### 4.1 Ponto de Entrada: `Program.Main`
A execução tem início no método estático `Program.Main`:
1. Analisa flags opcionais de linha de comando (`--frames N`, `--profile N`, `--scene-cycles N`, `--save-directory PATH`).
2. Carrega e valida as configurações de inicialização a partir de `Data/settings.json` via `DemoConfiguration.Load()`.
3. Instancia `DesktopStorageLocation` para resolução do diretório de saves do usuário.
4. Cria e executa a instância do jogo `DemoGame` dentro de um bloco `using` para assegurar o descarte correto de todos os recursos de vídeo e áudio ao sair.

### 4.2 Arquitetura de `DemoGame` e MonoGame
`DemoGame` estende `Microsoft.Xna.Framework.Game`. Suas principais responsabilidades são:

```mermaid
sequenceDiagram
    autonumber
    actor OS as Sistema Operacional
    participant Game as DemoGame (MonoGame)
    participant SM as SceneManager
    participant Scene as DemoScene (IScene)
    participant Rend as SpriteRenderer

    OS->>Game: Inicialização do Executável
    Game->>Game: Construtor [Lê WindowSettings e configura GraphicsDeviceManager]
    Game->>Game: Initialize() [Assina eventos e aplica o tamanho mínimo]
    Game->>Game: LoadContent() [Carrega Texturas, Fontes, Mapas e Áudio]
    Game->>SM: RequestChange(CreateScene())

    loop Cada Frame (Fixed Timestep 60Hz)
        OS->>Game: Tick de Atualização
        Game->>Game: Update(gameTime)
        Game->>SM: Update(elapsed)
        opt Transição Pendente
            SM->>Scene: Exit()
            SM->>Scene: Dispose()
            SM->>Scene: Enter() (Nova Cena)
        end
        SM->>Scene: Update(elapsed)

        OS->>Game: Tick de Desenho
        Game->>Game: Draw(gameTime)
        Game->>Rend: BeginFrame(displayMetrics)
        Game->>SM: Draw()
        SM->>Scene: Draw()
        Scene->>Rend: Passes World (Background, World, Foreground)
        Scene->>Rend: Passe UI
        Game->>Rend: EndFrame() [Letterbox para o Backbuffer]
    end

    OS->>Game: Fechamento da Aplicação
    Game->>SM: Dispose() [Descarta Cena Ativa]
    Game->>Rend: Dispose() [Descarta RenderTargets e Texturas Internas]
    Game->>Game: UnloadContent()
```

### 4.3 Timestep Fixo (Fixed Timestep)
Por padrão, `DemoGame` habilita `IsFixedTimeStep = true` e configura `TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0)` (aproximadamente 16,666 milissegundos por atualização).
- A movimentação, a colisão, a animação e as transições ocorrem em intervalos de tempo consistentes.
- Se a taxa de quadros de desenho cair abaixo de 60 FPS, o MonoGame pode executar chamadas sucessivas a `Update` para recuperar o atraso (*catch-up*); o comportamento efetivo depende do tempo real e do limite de atualizações do framework.
- O encerramento seguro é disparado chamando `Exit()` no `DemoGame`.
- `--frames N` conta chamadas de `Draw`, não de `Update`; por isso os relatórios podem mostrar mais updates do que frames (especialmente após o aquecimento e durante transições).

---

## Capítulo 5: Primeiros Passos: Criando Seu Primeiro Jogo

### 5.1 O Passo a Passo Mínimo
Para construir um jogo novo utilizando a CCChaos Engine, siga o roteiro estruturado abaixo:

1. **Crie um projeto executável .NET 10:**
   ```bash
   dotnet new console -n MyGame -f net10.0
   ```
2. **Adicione as referências ao MonoGame DesktopGL e à CCChaos.Engine no `.csproj`:**
   ```xml
   <Project Sdk="Microsoft.NET.Sdk">
     <PropertyGroup>
       <OutputType>Exe</OutputType>
       <MonoGamePlatform>DesktopGL</MonoGamePlatform>
       <TargetFramework>net10.0</TargetFramework>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>
     <ItemGroup>
       <ProjectReference Include="../CCChaos.Engine/CCChaos.Engine.csproj" />
       <PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.6" />
       <PackageReference Include="MonoGame.Content.Builder.Task" Version="3.8.6" />
     </ItemGroup>
   </Project>
   ```
   > **Status do exemplo:** o projeto da demo herda `TargetFramework`, `Nullable`, `ImplicitUsings`, `Deterministic` e `TreatWarningsAsErrors` de `Directory.Build.props`. Um projeto novo fora do repositório precisa declarar essas propriedades no próprio `.csproj` (ou em um `Directory.Build.props` equivalente). Este bloco foi inspecionado, não compilado como projeto separado.

3. **Crie a subclasse de `Microsoft.Xna.Framework.Game`:**
   Configure a janela com `WindowSettings` e inicialize o renderizador com `RenderingSettings`.

### 5.2 Exemplo Mínimo Funcional de uma Cena Customizada

```csharp
using System;
using System.IO;
using CCChaos.Engine;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MyGame;

// 1. Implemente sua primeira cena estendendo IScene
public sealed class MyFirstScene : IScene
{
    private readonly SpriteRenderer _renderer;
    private readonly Camera2D _camera = new();
    private float _elapsedSeconds;

    public MyFirstScene(SpriteRenderer renderer)
    {
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public void Enter()
    {
        // Preparar estado ao entrar na cena
        _camera.Position = Vector2.Zero;
        _elapsedSeconds = 0f;
    }

    public void Update(TimeSpan elapsed)
    {
        _elapsedSeconds += (float)elapsed.TotalSeconds;
    }

    public void Draw()
    {
        // 1. Iniciar passe do Mundo
        _renderer.BeginWorld(_camera, RenderLayer.World);

        // Desenhar retângulo colorido no mundo (usando o pixel branco interno do renderer)
        var worldBounds = new Rectangle(100, 80, 64, 64);
        _renderer.DrawRectangle(worldBounds, Color.CornflowerBlue);

        _renderer.EndPass();

        // 2. Iniciar passe da UI (em coordenadas virtuais de tela, sem translação da câmera)
        _renderer.BeginUi();
        var uiBounds = new Rectangle(10, 10, 120, 24);
        _renderer.DrawRectangle(uiBounds, Color.Black * 0.75f);
        _renderer.EndPass();
    }

    public void Exit()
    {
        // Encerrar a ativação da cena
    }

    public void Dispose()
    {
        // Liberar recursos próprios exclusivos desta cena (se houver)
    }
}

// 2. Configure a classe principal do jogo
public sealed class GameApp : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly SceneManager _sceneManager = new();
    private SpriteRenderer? _renderer;

    public GameApp()
    {
        _graphics = new GraphicsDeviceManager(this);
        // A demo usa o diretório de saída como raiz para funcionar a partir da raiz do repositório.
        Content.RootDirectory = Path.Combine(AppContext.BaseDirectory, "Content");
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);

        // Configuração da Janela com validação da Engine
        var windowSettings = new WindowSettings
        {
            Width = 960,
            Height = 540,
            Title = "Meu Primeiro Jogo — CCChaos Engine",
            Resizable = true,
            VSync = true
        };
        windowSettings.Validate();

        _graphics.PreferredBackBufferWidth = windowSettings.Width;
        _graphics.PreferredBackBufferHeight = windowSettings.Height;
        _graphics.SynchronizeWithVerticalRetrace = windowSettings.VSync;
        Window.AllowUserResizing = windowSettings.Resizable;
        Window.Title = windowSettings.Title;
    }

    protected override void LoadContent()
    {
        // Configuração de Renderização com Resolução Interna Virtual Fixa
        var renderingSettings = new RenderingSettings
        {
            InternalWidth = 480,
            InternalHeight = 270,
            ScalingMode = ScalingMode.Integer
        };
        renderingSettings.Validate();

        _renderer = new SpriteRenderer(GraphicsDevice, renderingSettings);

        // Transição inicial para a primeira cena
        _sceneManager.RequestChange(new MyFirstScene(_renderer));
    }

    protected override void Update(GameTime gameTime)
    {
        _sceneManager.Update(gameTime.ElapsedGameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_renderer == null) return;

        var display = new DisplayMetrics(GraphicsDevice.PresentationParameters.BackBufferWidth,
                                         GraphicsDevice.PresentationParameters.BackBufferHeight);

        // BeginFrame prepara a tela virtual e limpa o fundo com letterbox preto
        if (_renderer.BeginFrame(display, Color.DarkSlateGray, Color.Black))
        {
            _sceneManager.Draw();
            _renderer.EndFrame(); // Projeta a tela virtual sobre o backbuffer real
        }

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _sceneManager.Dispose();
        _renderer?.Dispose();
        base.UnloadContent();
    }
}
```

> [!NOTE]
> **Status do exemplo:** as APIs usadas acima foram conferidas contra `IScene`, `SceneManager`, `SpriteRenderer`, `WindowSettings`, `Camera2D`, `RenderingSettings` e `ScalingMode` no commit `cbbed21`. O exemplo não foi compilado como um projeto separado nesta revisão; ele assume que o projeto novo referencia `CCChaos.Engine` e tem o pacote DesktopGL.
>
> Ainda **não existe um template oficial nem um pacote NuGet de jogo** para a CCChaos Engine. Um projeto separado funciona pela referência de projeto mostrada em 5.1, mas o fluxo de cópia de `Content/` e `Data/` precisa ser configurado pelo desenvolvedor. Se o caminho `../CCChaos.Engine/CCChaos.Engine.csproj` não corresponder ao seu layout, ajuste-o.
>
> `RequestChange` apenas registra a cena; `Enter()` é chamado no início do próximo `Update` do `SceneManager`. Por isso o exemplo não deve tentar desenhar a cena antes do primeiro update.

---

## Capítulo 6: Sistema de Renderização 2D

### 6.1 Arquitetura do `SpriteRenderer`
O subsistema de renderização da CCChaos Engine foi projetado para jogos 2D pixel-art com resolução virtual fixa. O componente central é `CCChaos.Engine.Rendering.SpriteRenderer`.

Diferente de abordagens ingênuas que renderizam diretamente para o backbuffer da janela com escalas fracionárias, o `SpriteRenderer` gerencia um único `RenderTarget2D` off-screen cujo tamanho acompanha o raster físico de `PresentationLayout.Destination` (não a resolução lógica/interna de 480×270, que permanece fixa). O alvo é criado sob demanda no `BeginFrame` e recriado/descartado apenas quando o tamanho do destino muda, sem alocação por frame estável. Em janelas com letterbox, o alvo tem as dimensões do destino centralizado e o backbuffer é preenchido pelas barras no `EndFrame`.

```mermaid
flowchart LR
    subgraph Passes["Passes de Renderização"]
        WorldPass["BeginWorld()<br/>• GetRasterViewMatrix(DestinationScale)<br/>• SamplerState.PointClamp<br/>• Background / World / Foreground"]
        UiPass["BeginUi(scale)<br/>• Scale(scale × DestinationScale)<br/>• SamplerState.PointClamp<br/>• Coordenadas Lógicas"]
    end

    Target["RenderTarget2D único<br/>(Raster do Destino<br/>Ex: 960×540 / 1920×1080)"]
    Screen["Backbuffer da Janela<br/>(Com barras de letterbox)"]

    WorldPass --> Target
    UiPass --> Target
    Target -->|"EndFrame()<br/>1:1 em Destination<br/>+ barras"| Screen
```

#### Ciclo de Vida dos Passes
O renderizador possui uma máquina de estados estrita que impede o uso incorreto de passes:
`Idle` $\to$ `BeginFrame` $\to$ `BeginWorld` $\to$ `EndPass` $\to$ `BeginUi` $\to$ `EndPass` $\to$ `EndFrame` $\to$ `Idle`.

- `BeginFrame(DisplayMetrics display, Color clearColor, Color letterboxColor)`: Calcula `PresentationLayout` para o display, garante o RenderTarget2D no tamanho do raster de `Destination` (`EnsureFrameTarget`, recriando/descartando o anterior somente se o tamanho mudou), prepara o alvo e limpa o fundo. Retorna `false` se a janela estiver minimizada ou com dimensão zero, suspendendo o trabalho de GPU.
- `BeginWorld(Camera2D camera, RenderLayer layer)`: Abre o lote de sprites no espaço do mundo, aplicando `camera.GetRasterViewMatrix(Layout.DestinationScale)` e amostragem `SamplerState.PointClamp`. As camadas devem ser executadas em ordem crescente.
- `BeginOverlay(Camera2D? camera = null)`: Sem câmera, usa `Scale(DestinationScale)` sobre coordenadas internas; com câmera, usa `GetRasterViewMatrix(DestinationScale)`. É executado antes da UI.
- `BeginUi(float scale = 1f)`: Abre o lote de sprites lógico da interface, aplicando `Matrix.CreateScale(scale × DestinationScale.X, scale × DestinationScale.Y, 1)`; o valor 1 preserva a geometria histórica em 100%.
- `EndPass()`: Fecha o lote de sprites do passe ativo.
- `EndFrame()`: Limpa o backbuffer com a cor de letterbox e desenha o alvo 1:1 em `Layout.Destination` com `PointClamp` e blend opaco, sem reescalar.

### 6.2 Resolução Interna vs Resolução Física
A resolução interna (virtual) define a densidade de pixels da jogabilidade e permanece absolutamente invariável durante a execução:
- `RenderingSettings.InternalWidth` (ex: `480`)
- `RenderingSettings.InternalHeight` (ex: `270`)

A resolução física é reportada por `DisplayMetrics(BackBufferWidth, BackBufferHeight)` e reflete o tamanho real da janela do sistema operacional. O raster do renderer usa o retângulo de destino calculado pelo layout (por exemplo, 960×540 em uma janela 960×540 com fator 2×, ou 803×451 em `fit` de 803×487), preservando a resolução lógica/interna 480×270 como espaço de coordenadas e de gameplay.

### 6.3 Modos de Escala (`ScalingMode`)
A engine oferece dois modos formais de projeção:
1. **`ScalingMode.Integer` (Recomendado para Pixel Art Estrito):**
   - Calcula o maior fator multiplicador inteiro ($1\times, 2\times, 3\times, 4\times, \dots$) que cabe completamente dentro do backbuffer.
   - Centraliza o retângulo resultante na janela, preenchendo as bordas restantes com barras pretas perfeitas (*pillarboxing* ou *letterboxing*).
   - Garante que cada pixel interno seja desenhado por blocos físicos idênticos (ex: blocos de $2\times 2$ ou $3\times 3$ pixels). Isso não torna zooms fracionários do mundo em ampliações inteiras; nesses zooms, a amostragem continua nítida, mas um texel pode ocupar quantidades diferentes de pixels internos.
2. **`ScalingMode.Fit`:**
   - Dimensiona a imagem para ocupar a maior área possível da tela preservando a razão de aspecto (*aspect ratio*).
   - Arredonda a dimensão dependente para baixo até o pixel físico mais próximo.
   - Usa `PointClamp`, sem suavização, mas pode gerar pixels de larguras ou alturas ligeiramente desiguais quando a razão de aspecto da janela não for múltiplo exato da resolução interna.

Os dois modos dimensionam o único RenderTarget2D do renderer ao raster de `Layout.Destination`: `Integer` escolhe o maior fator inteiro que cabe no backbuffer e `Fit` ocupa a maior área proporcional (arredondando para baixo), deixando o restante como barras no backbuffer. `DestinationScale` pode ser fracionário e não uniforme em `Fit`. `UI scale` e `world zoom` atuam de forma independente (`BeginUi` e `Camera2D`), um não altera o outro, e ambos são compostos com `DestinationScale` antes da rasterização. Quando a escala física efetiva do estágio é pelo menos 1 (ex.: 75% × 2× = 1,5 pixel físico por unidade em 960×540), os texels são preservados sem minificação; em `Integer` com janela mínima 480×270 (1×) e 75%, a escala efetiva é 0,75 e o `PointClamp` ainda minifica por nearest. Não há blur nem amostragem linear no mundo/UI.

### 6.4 `PresentationLayout` e Mapeamento de Coordenadas
A estrutura `PresentationLayout` calcula a geometria de apresentação sobre o backbuffer:
- `Destination`: Retângulo físico ocupado pela imagem renderizada.
- `DestinationScale`: `Vector2` com pixels físicos do destino por unidade interna; `Vector2.Zero` se `IsDrawable` for falso. Usado por `SpriteRenderer` e `Camera2D.GetRasterViewMatrix`.
- `IsDrawable`: Indica se há área visível positiva.
- `TryScreenToInternal(Vector2 screenPosition, out Vector2 internalPosition)`: Converte coordenadas físicas do mouse/toque no backbuffer para o sistema de coordenadas virtuais da UI/mundo. Posições sobre as barras de letterbox são descartadas retornando `false`.
- `InternalToScreen(Vector2 internalPosition)`: Converte posições virtuais para coordenadas físicas de tela.

### 6.5 Câmera 2D (`Camera2D`)
A classe `CCChaos.Engine.Rendering.Camera2D` gerencia o ponto de visão do jogador no espaço do mundo:
- `Position`: Vetor de ponto flutuante contínuo representando o canto superior esquerdo da visualização. Permite integração física suave e sem perdas de precisão subpixel.
- `DrawPosition`: Origem mundial cuja projeção cai em um pixel interno inteiro; é `round(Position × Zoom) / Zoom`. Utilizada exclusivamente no desenho e nas conversões de coordenadas.
  > [!TIP]
  > A quantização ocorre depois do zoom, não em pixels do mundo antes dele. Isso impede que a origem mude a fase de amostragem durante o movimento em zooms fracionários.
- `GetViewMatrix()`: Produz `Matrix.CreateScale(Zoom) * Matrix.CreateTranslation(-origemEmPixelsInternos)`.
- `GetRasterViewMatrix(Vector2 pixelScale)`: Valida `pixelScale` finito e positivo em cada eixo e retorna `GetViewMatrix() * Matrix.CreateScale(pixelScale.X, pixelScale.Y, 1f)`, levando o mundo ao raster físico do destino após a origem alinhada e o zoom. É usada por `BeginWorld` e `BeginOverlay(camera)`. Não altera o snap nem a posição contínua da câmera.
- `WorldToInternal(Vector2 worldPosition)` e `InternalToWorld(Vector2 internalPosition)`: Conversões diretas usando a mesma origem da matriz.
- `SnapWorldPosition(Vector2 worldPosition)`: Projeta a posição, arredonda para o pixel interno e devolve a posição mundial correspondente. Use-a no desenho de sprites móveis (jogador, NPCs, inimigos) para alinhar o sprite sem alterar a posição autoritativa de física/colisão. Não crie uma segunda câmera nem arredonde `Entity.Position` em pixels do mundo.

### 6.6 Camadas de Renderização (`RenderLayer`)
O enum `RenderLayer` estabelece a ordem determinística de composição do mundo:
1. `RenderLayer.Background`: Terreno base, água, grama, pisos e detalhes rasteiros desenhados abaixo de todas as entidades.
2. `RenderLayer.World`: Personagens, NPCs, objetos colocados, árvores e estruturas verticais sujeitas à ordenação de profundidade Y.
3. `RenderLayer.Foreground`: Copas de construções, telhados, detalhes aéreos e elementos desenhados depois do passe `World`, por cima das entidades. É o **primeiro plano permanente**: cobre o ator mesmo quando ele está ao sul e não participa da ordenação por Y. Elementos que devem alternar entre frente e trás não vão para este passe; usam uma camada `depthMode: "feet"` na lista ordenada do passe `World` (6.7 e 16.11).

### 6.7 Ordenação Determinística de Profundidade por Y (`DepthSortKey` e `DepthSort`)
Um dos problemas clássicos em jogos top-down no estilo *Stardew Valley* é o ordenamento de sprites no passe `RenderLayer.World`. Um personagem caminhando ao redor de uma árvore de 48 pixels de altura deve ser desenhado atrás da folhagem quando estiver acima de sua base, e à frente da árvore quando estiver abaixo de suas raízes.

A CCChaos Engine resolve isso através da estrutura imutável `DepthSortKey`:

```csharp
public readonly struct DepthSortKey : IComparable<DepthSortKey>, IEquatable<DepthSortKey>
{
    public float FeetY { get; }
    public string Id { get; }
    public int PartIndex { get; }
    public int Sequence { get; }
}
```

A comparação é formalizada em `DepthSort.Compare`:
1. **`FeetY`:** Coordenada vertical do "pé" da entidade ou objeto. A menor coordenada Y é desenhada primeiro (mais ao fundo).
2. **`Id` (Desempate 1):** Comparação ordinal estável por identificador de string (`string.CompareOrdinal`).
3. **`PartIndex` (Desempate 2):** Índice de sub-partes para entidades complexas desenhadas em múltiplas passadas.
4. **`Sequence` (Desempate 3):** Ordem sequencial de registro.

```mermaid
flowchart TD
    subgraph SortingLogic["Critérios de Ordenação DepthSort.Compare"]
        C1["1. FeetY (Posição Y dos Pés no Mundo)<br/>Menor Y desenha primeiro"] -->|Empate| C2["2. Id (Ordinal string.CompareOrdinal)<br/>Garante determinismo entre entidades na mesma linha"]
        C2 -->|Empate| C3["3. PartIndex (Índice de partes do mesmo objeto)"]
        C3 -->|Empate| C4["4. Sequence (Ordem de emissão no buffer)"]
    end
```

#### Uso Eficiente com Zero Alocações
> [!IMPORTANT]
> **Exemplo conceitual (pseudocódigo).** `DepthItem` **não** é uma API da engine. A demo usa um `DrawItem` privado, interno a `DemoScene`, que implementa `IComparable<DrawItem>` e guarda a chave, a referência ao personagem ou o prop. O objetivo abaixo é mostrar o padrão de buffer reutilizável; ele não deve ser copiado como se fosse um tipo público.

Para ordenar centenas de objetos a 60 quadros por segundo sem acionar o Garbage Collector, a cena do jogo deve manter um array pré-alocado reutilizável:

```csharp
// Exemplo conceitual: DepthItem representa um item de desenho do jogo.
private DepthItem[] _drawBuffer = new DepthItem[256];
private int _drawCount;

// No método Draw da cena:
_drawCount = 0;

// Registrar o jogador
_drawBuffer[_drawCount++] = new DepthItem(
    new DepthSortKey(player.Position.Y + player.Size.Y, "player"),
    playerTexture, playerSourceRect, playerPosition);

// Registrar props de cenário
foreach (var prop in props)
{
    _drawBuffer[_drawCount++] = new DepthItem(
        new DepthSortKey(prop.FeetY, prop.Id),
        propTexture, propSourceRect, propPosition);
}

// Ordenar somente a fatia populada, in-place, sem LINQ
Array.Sort(_drawBuffer, 0, _drawCount);

// Desenhar em ordem
for (int i = 0; i < _drawCount; i++)
{
    ref readonly DepthItem item = ref _drawBuffer[i];
    renderer.DrawSprite(item.Texture, item.Position, Color.White, item.SourceRectangle);
}
```

Camadas autoradas também podem participar da ordenação. A convenção opcional `depthMode: "feet"` transforma uma camada original em um `MapAssets.DepthElement`: a camada inteira recebe um `FeetY` na base da linha mais baixa e um `Id` estável (`depth:<nome>`), e suas células são desenhadas juntas por `TileMapRenderer.DrawTileCell`. Assim, uma copa/parede não é intercalada com o mesmo ator. `TileMapRenderer.DrawLayer` pula a camada para não desenhá-la duas vezes. O culling usa o retângulo visual completo, não apenas a linha de apoio. Detalhes de autoria em 16.11.

A versão real da demo está em `DemoScene.Draw`: `_staticDrawOrder` contém jogador, props autorados, objetos persistidos e elementos de profundidade; `_drawOrder` é preenchido por cópia a cada frame e recebe NPCs ativos, árvores em queda e partículas de passo ativas. Cada item recalcula sua `DepthSortKey` com `FeetY`, `Id` e `Sequence`, e a fatia é ordenada com `Array.Sort(_drawOrder, 0, _drawCount)`. O `Sequence` é o índice atual no buffer e serve apenas como desempate estável.

Partículas de passo não podem ser desenhadas depois de todo o mundo: esse padrão faz a poeira cobrir o corpo do jogador quando ele caminha para baixo. `SceneEffects` mantém um pool próprio `_steps` e cada partícula carrega `Particle.DepthY`, fixado nos pés no instante da emissão. O `DemoScene` cria um `DrawItem` para cada passo e usa essa âncora como chave de profundidade; a poeira sobe visualmente, mas não muda de camada. A âncora do jogador é `Entity.Position.Y + Size.Y`, um pixel abaixo dos pés usados pela poeira, então o passo é desenhado antes do personagem; objetos com pés mais baixos continuam na frente. `DrawFootstep` projeta a partícula pela câmera e alinha após o zoom, como os demais sprites móveis.

### 6.8 Prevenção Contra Sangramento de Pixels (Pixel Bleeding)
O sangramento de pixels ocorre quando bordas de sprites vizinhos em um atlas gráfico vazam durante a renderização. A demo combina três proteções:
1. **`SamplerState.PointClamp`:** amostragem nearest-neighbor estrita que trava as coordenadas de textura nas bordas da célula. É aplicada pelo `SpriteRenderer` nos passes de mundo, overlay e UI, que rasterizam no destino com `DestinationScale`/`GetRasterViewMatrix`; quando a escala física efetiva é ≥1 não há minificação, e o `PointClamp` evita interpolação entre texels.
2. **Alinhamento da câmera e sprites móveis após zoom:** a posição contínua é preservada, mas a origem desenhada é arredondada em pixels internos depois da escala de zoom. Matriz, conversão world/internal, targeting e culling usam a mesma origem. Props alinham suas posições visuais no mundo; jogador, NPCs e inimigos usam `Camera2D.SnapWorldPosition` no desenho para quantizar somente depois da projeção. Isso reduz a mudança da fase de amostragem durante o movimento em zooms fracionários e evita dois arredondamentos independentes.
3. **Margens e Espaçamento no Atlas:** os dados de `Player.png` e dos tilesets declaram margem de 1 pixel e espaçamento de 2 pixels; o README registra que cada célula tem 1 pixel de extrusão por borda. O pipeline MGCB mantém o tamanho, usa `Color` premultiplicado e não gera mipmaps.

O `SpriteRenderer` não altera automaticamente os assets: margens, espaçamento e extrusão são responsabilidade do conteúdo. Se você usar um atlas sem margem, o `PointClamp` ainda evita filtragem linear, mas não corrige coordenadas de recorte erradas. Em resoluções reduzidas, a rasterização direta no destino (`DestinationScale`) evita descartar texels de glifos e ícones; a única exceção conhecida é a janela mínima 480×270 em `Integer` 1× com zoom/UI a 75%, em que a escala efetiva 0,75 ainda minifica por nearest.

### 6.9 Precipitação e câmera
Na demo, chuva, neve e partículas sazonais são simuladas em coordenadas de mundo dentro do pool da `SceneEffects`. Novas partículas são emitidas sobre a região mundial visível; gotas e flocos existentes mantêm posição e trajetória enquanto a câmera se move. `DrawAir` usa `Camera2D.WorldToInternal` uma vez e desenha no passe de overlay sem câmera, que aplica `Scale(DestinationScale)` sobre as coordenadas internas para alcançar o raster do destino (sem aplicar zoom ou escala de UI novamente). O zoom converte a distribuição e a velocidade para manter cobertura e velocidade aparente estáveis; o overlay com câmera (barras/labels) usa `GetRasterViewMatrix(DestinationScale)`. A escala da UI não participa. Uma troca de clima limpa o pool atmosférico anterior. Áreas internas fornecem `Sunny` ao emissor e não mantêm chuva/neve residual. Poeira e respingos de passos são efeitos locais do Game, não pertencem ao pool atmosférico e entram no merge de profundidade descrito em 6.7.

---

## Capítulo 7: Mapas e Ambientes Baseados em Tiles

### 7.1 Formato Tiled JSON Suportado (`.tmj`)
A engine integra nativamente suporte a mapas criados no editor [Tiled Map Editor](https://www.mapeditor.org/), utilizando a extensão oficial JSON (`.tmj`).

Para garantir estabilidade, segurança e ausência de alocações desnecessárias, a engine suporta um **subset estrito e validado** do formato:
- **Mapas:** Orientação ortogonal (`orthogonal`), ordem de desenho `right-down`, dimensões positivas e mapas finitos (mapas infinitos são explicitamente rejeitados).
- **Tilesets:** Atlas embutidos regulares, com `tilewidth` e `tileheight` idênticos aos do mapa. O primeiro `firstgid` deve ser 1; as faixas de GIDs de múltiplos tilesets não podem se sobrepor, mas podem ter lacunas. Tilesets externos (`.tsx`) não são suportados.
- **Camadas de Tiles (`TileLayer`):** Array simples de inteiros com Global IDs (GIDs), onde 0 indica célula vazia. Suporte a `visible` e `opacity` (0.0 a 1.0). Propriedade customizada string `renderLayer` aceitando `"background"`, `"world"` ou `"foreground"`. A propriedade opcional `depthMode` aceita `"flat"` (padrão) ou `"feet"`; a Engine expõe `TileLayer.IsDepthSorted`, mas a âncora e a composição são interpretadas pelo jogo (16.11). Propriedades adicionais da camada são preservadas em `TileLayer.Properties`.
- **Metadados de terreno:** A demo usa `layerRole: "terrain"` para identificar a camada de terreno. Tiles do atlas podem declarar `terrain` (string), `farmable` (bool) e `diggable` (bool); a Engine apenas entrega os valores tipados por `GetTileProperties` e a interpretação pertence ao jogo. Detalhes em 16.10.
- **Colisão nos Tiles:** Propriedade booleana `solid` definida nos tilesets. Células sólidas formam uma grade unificada de colisão estática.
- **Camadas de Objetos (`MapObject`):** Pontos e retângulos sem rotação, com IDs positivos, nomes, tipos e propriedades customizadas (`string`, `bool`, `int`, `float`).

### 7.2 Leitura com `TiledMapReader`
A classe estática `CCChaos.Engine.Maps.TiledMapReader` analisa arquivos `.tmj` utilizando o leitor de alta performance `System.Text.Json`:
```csharp
// Caminho de runtime usado pela demo: Data é copiado para o diretório de saída.
TileMap map = TiledMapReader.Load(
    Path.Combine(AppContext.BaseDirectory, "Data", "Maps", "Farm.tmj"));
```
O caminho do repositório é `src/CCChaos.Game/Data/Maps/Farm.tmj`; em runtime, o arquivo é copiado para `AppContext.BaseDirectory/Data/Maps/`. O leitor valida exaustivamente os dados. Campos desconhecidos ou incompatíveis com o subset geram exceções detalhadas (`InvalidDataException`) indicando o arquivo e a discrepância encontrada.

### 7.3 A Estrutura do `TileMap`
Um mapa carregado (`TileMap`) é um objeto imutável em memória que implementa `ICollisionSource`:
- `Width` e `Height`: Dimensões em número de tiles.
- `TileSize`: Largura e altura de cada tile em pixels (ex: 16×16).
- `PixelSize`: Tamanho total do mapa em pixels do mundo (`Width * TileSize.X`, `Height * TileSize.Y`).
- `TileSets`: Coleção imutável de tilesets associados.
- `Layers`: Camadas de tiles configuradas no mapa.
- `Objects`: Lista de objetos vetoriais de cenário.
- `Properties`: Propriedades do mapa, preservadas como `JsonElement` para interpretação do jogo; a demo usa `mapId`.
- `IsSolid(int column, int row)`: Consulta rápida à grade estática consolidada. Células fora dos limites do mapa retornam `true` automaticamente, impedindo que entidades escapem do mundo.

### 7.4 Frustum Culling e `TileMapRenderer`
A classe `CCChaos.Engine.Maps.TileMapRenderer` gerencia a exibição gráfica do mapa. Ela recebe as texturas correspondentes do `ContentManager` e realiza o recorte de visão (*frustum culling*) através do método `GetVisibleTileBounds`:

```csharp
Rectangle bounds = map.GetVisibleTileBounds(camera.DrawPosition, viewportSize);
```
- Apenas as células de tiles contidas dentro do campo de visão da câmera são iteradas e enviadas para desenho.
- O método inclui tiles parcialmente visíveis nas bordas da tela.
- Com zoom, o renderer usa a sobrecarga em pixels do mundo (`Camera.GetVisibleWorldSize`), de modo que o culling acompanha a área efetivamente visível.
- Elementos altos ordenados usam `Camera.GetVisibleWorldBounds` e são cortados pelos **bounds visuais completos**, não apenas pela linha de apoio; a copa pode continuar visível com a base fora da viewport.
- O retorno do método `DrawLayer` informa exatamente a quantidade de tiles desenhados naquele passe.

### 7.5 Portais, Transições e Spawns
A engine fornece apenas os objetos Tiled (`MapObject`); a interpretação de spawn, portal e NPC é uma convenção do jogo. Na demo:
- **Identidade da área:** a propriedade string `mapId` na raiz do mapa funciona como identificador lógico (ex.: `"farm"` e `"farmhouse"`). Ela **não** é o nome do arquivo.
- **Pontos de Spawn:** Objetos com `Type = "spawn"`. O nome (`Name`) define o identificador do ponto de entrada (ex.: `"start"`). O jogo valida que o ponto é um ponto Tiled, que o nome é único e que a posição não está obstruída.
- **Gatilhos de Transição:** Retângulos com `Type = "transition"`. A demo lê duas propriedades string:
  - `targetMap`: o **`mapId`** de uma área registrada (ex.: `"farmhouse"`), não o nome do arquivo `.tmj`.
  - `targetSpawn`: o nome do ponto de spawn no mapa de destino.
  - `requiresInteraction` (booleano opcional, default `false`): quando ausente ou `false`, o portal dispara por contato (interseção do jogador no `Update`, testada por `TransitionInteraction.TriggersOnContact` no Game); quando `true`, nunca dispara por contato e só a ação contextual `CheckAction` (X/clique direito) solicita a troca. O Game resolve isso com `TransitionInteraction.Find`, que só considera transições `RequiresInteraction` e aceita o jogador intersectando a região ou o tile alvo intersectando-a, depois de NPC/coleta/baú/diálogo. As entradas externas `toFarmhouse` e `toGreenhouse` (estufa em `(39,11)` 16×16 na Fazenda) e o retorno `toFarm` do Prado Sazonal em `(23,32)` e os `toMeadow` dos seis satélites declaram `true`; as saídas internas `toFarm` da casa (`(3..4,9)` 32×16 desde a casa compacta de 28/12/2026; antes `(15..16,20)`) e da estufa (`(9..10,14)` 32×16) e o acesso sul da Fazenda ao Prado Sazonal (`toEcologyMeadow` em `(60,74)` 2×1, com trilha em `x=60..61`, `y=59..74`, placa em `(59,73)` e retorno `fromEcologyMeadow` em `(60,72)`) declaram `false`, portanto saem/entram automaticamente por contato. A estufa fica a oeste da casa na Fazenda, separada por um campo aberto (`x36..42,y6..11`), como no mapa padrão de Stardew Valley. Exemplo Tiled: `{"name":"requiresInteraction","type":"bool","value":true}`. A Engine apenas preserva a propriedade; o parser de `MapAssets` rejeita valor que não seja booleano.
- **Fade de transição de área:** `DemoGame` usa um `ScreenFade` da Engine dedicado (`_areaFade`, separado do `_dayFade` de sono/colapso) para qualquer `RequestAreaTransition`, seja portal interativo ou gatilho por contato. A transição valida destino/estufa antes de iniciar, faz fade out (420 ms), publica a nova cena no instante preto (spawn do destino), faz fade in (320 ms) e mantém relógio/gameplay/menu/painel bloqueados durante o fade; o input só volta após todas as ações físicas serem soltas, sem click-through. `RequestAreaTransition` rejeita sobreposição de transição e o fade é resetado em `StartWorld`/`DisposeGameplay`.
- **NPCs e props:** a demo também interpreta `Type = "npc"` e `Type = "prop"`, com propriedades próprias. A engine não conhece esses tipos. Props podem declarar `checkDialogueId`; a placa `farmSign` usa esse campo e é acionada pelo `CheckAction` contextual, sem um interpretador genérico de ações.

O jogo valida os vínculos antes da primeira cena: o destino precisa estar registrado, o spawn precisa existir, e o spawn não pode nascer sobre um portal. A classe `MapObject` expõe `Intersects(Vector2 position, Vector2 size)`, que verifica sobreposição de área estritamente positiva, evitando disparos falsos por mero contato tangencial de bordas. O portal é aplicado no próximo `Update` pelo `SceneManager`; a engine não implementa a transição.

### 7.6 Limites do Subset Tiled

| Recurso | Status | Observação |
|---|---|---|
| Mapa finito, `orthogonal`, `right-down` | **Suportado** | `infinite: true`, outras orientações e `renderorder` são rejeitados. |
| Tilesets embutidos, atlas regular | **Suportado** | Mesmo `tilewidth`/`tileheight` do mapa; `firstgid` inicial 1 e faixas sem sobreposição. |
| Tilesets externos (`.tsx`), coleções de imagens | **Não suportado** | O leitor exige o objeto do tileset embutido. |
| Base64, compressão, chunks | **Não suportado** | `data` precisa ser um array numérico com todas as células. |
| Grupos, image layers, parallax, offsets | **Não suportado** | Camadas com offsets, parallax ou blend diferente de `normal` falham. |
| Polígonos, polilinhas, elipses, templates | **Não suportado** | Objetos são pontos ou retângulos sem rotação. |
| Flags de transformação de GID | **Não suportado** | As quatro flags superiores são rejeitadas. |
| Propriedades `string`, `bool`, `int`, `float` | **Suportado** | Valores ficam disponíveis como `JsonElement`; `solid` precisa ser `bool`. |
| Camada lógica `renderLayer` | **Suportado** | `background` (padrão), `world` ou `foreground`. |
| Profundidade condicional `depthMode` | **Suportado** | `flat` (padrão) ou `feet`; a Engine expõe `IsDepthSorted`, o jogo valida e ordena a composição (16.11). |
| Propriedades de camada e tile | **Suportado como dados** | Preservadas em `TileLayer.Properties`/`TileMap.GetTileProperties`; `layerRole`, `terrain`, `farmable`, `diggable` e `depthMode` são interpretados pelo jogo. |
| `checkDialogueId` em props | **Convenção do jogo** | A Engine não interpreta; `MapAssets` valida a referência contra `Data/dialogue.json` e `CheckAction` abre o diálogo. |

Para o processo de criação: edite o mapa no Tiled, exporte como JSON (`.tmj`), mantenha o tileset embutido, marque os tiles sólidos com a propriedade `solid`, adicione `mapId` na raiz e registre o arquivo em `mapFiles` no `settings.json`. O jogo copia `Data/**` para a saída; não é necessário passar `.tmj` pelo MGCB. A engine não instala nem executa o Tiled: a conformidade é validada pelo leitor e pelos testes.

### 7.7 Kit visual de fazenda — Lote 6A (primavera)

Este é um **kit inicial e provisório**, não um tileset completo de Stardew Valley nem um sistema de autotiling. Ele existe para o 6B montar uma pequena cena de primavera sem refazer a pesquisa de recortes. A fonte reproduzível é `scripts/art/generate_farm_art.py`; as prévias ficam em `docs/art/6a/`.

**Arquivos e asset names**

| Arquivo | Dimensão | Grade | Asset no `ContentManager` |
|---|---|---|---|
| `Content/Textures/FarmTerrain.png` | 128×128 RGBA | 8×8 células de 16×16 | `Textures/FarmTerrain` |
| `Content/Textures/FarmProps.png` | 128×128 RGBA | 8×8 células de 16×16 | `Textures/FarmProps` |

Ambos são registrados no `Content/Content.mgcb` com `TextureImporter`/`TextureProcessor`, sem mipmaps e com `Color` premultiplicado. Os PNGs finais são arte original deste repositório; não há recorte, redução ou recoloração de material de Stardew Valley. A seção “Assets e licenças” do `README.md` registra os SHA-256.

**FarmTerrain — IDs locais (GID = `firstgid` + ID local)**

| IDs | Conteúdo | Uso |
|---|---|---|
| 0–2 | `grass_0..2` | grama base; variar sem padrão regular |
| 3–4 | `dirt_0..1` | terra base para interior de canteiro |
| 5 | `path_center` | trilha interior |
| 6–21 | `path_mask_0..15` | borda de trilha contra grama |
| 22–37 | `dirt_mask_0..15` | borda de terra contra grama |
| 38–53 | `water_mask_0..15` | borda de água contra terra |
| 54 | `water_center_b` | interior de água, variante B |
| 55 | `tuft` | overlay de tufo, alfa real |
| 56 | `flowers_white` | overlay de flores brancas |
| 57 | `flowers_yellow` | overlay de flores amarelas |
| 58 | `pebbles` | overlay de cascalho |

A máscara usa **bit 0 = norte, bit 1 = leste, bit 2 = sul, bit 3 = oeste**. Para terra/trilha, bit ligado significa “vizinho ortogonal é grama”; para água, significa “vizinho ortogonal é terra”. O tile de máscara já contém o material e a borda: não desenhe uma segunda camada de borda. O índice é `base + máscara`, com base 6 (trilha), 22 (terra) ou 38 (água). `path_mask_0` (6) e `dirt_mask_0` (22) repetem os tiles base; para o interior, prefira 5/3–4. A água interior usa 38 ou 54; as bordas usam 38 + máscara.

Limites de adjacência: as 16 máscaras cobrem os quatro vizinhos ortogonais, incluindo cantos em que dois bits se encontram. Um vizinho apenas **diagonal** não é codificado; não trate o conjunto como Wang completo de 47 tiles. Para o lago fechado da amostra, as bordas ortogonais bastam.

**FarmProps — source rectangles, âncoras e IDs locais**

| Elemento | Source rectangle | Âncora | FeetY local | Tiles | IDs locais | Footprint planejado |
|---|---|---|---|---|---|---|
| Árvore | `(0,0,48,64)` | `(24,64)` | 64 | 3×4 | 0–2, 8–10, 16–18, 24–26 | 2×2 na base |
| Arbusto | `(48,0,32,32)` | `(16,32)` | 32 | 2×2 | 3–4, 11–12 | 2×2 |
| Rocha | `(80,0,32,32)` | `(16,32)` | 32 | 2×2 | 5–6, 13–14 | 2×2 (visual 32×24) |
| Tronco | `(48,32,32,32)` | `(16,32)` | 32 | 2×2 | 19–20, 27–28 | 2×2 |
| Cerca horizontal | `(0,64,16,16)` | `(8,16)` | 16 | 1×1 | 32 | 1×1 |
| Cerca vertical | `(16,64,16,16)` | `(8,16)` | 16 | 1×1 | 33 | 1×1 |
| Canto W+N | `(32,64,16,16)` | `(8,16)` | 16 | 1×1 | 34 | 1×1 |
| Poste isolado | `(48,64,16,16)` | `(8,16)` | 16 | 1×1 | 35 | 1×1 |
| Placa | `(64,64,16,32)` | `(8,32)` | 32 | 1×2 | 36, 44 | 1×1 (conteúdo visual 16×24) |

`FeetY` é local ao sprite; em uma camada Tiled `depthMode=feet`, o jogo usa a base da linha mais baixa da camada (ex.: a árvore em `(20..22,8..11)` tem `FeetY=192`). Os footprints são **planejados**: nenhum deles cria colisão automaticamente. A cerca horizontal/vertical encosta trilho com trilho nas bordas; o canto só liga oeste+norte; `fence_post` é um poste decorativo isolado e não conecta trilhos. Não há variantes espelhadas, portão, autotiling ou animação.

**Paleta de referência**

- Grama: `#2E4228 #3A5330 #4C6B3B #5F8047 #77995A #90AE6E`
- Terra: `#3B2B1D #503823 #684A2F #825E3B #9C754B #B58D60`
- Trilha: `#4A3D2B #62523A #7C6948 #98825B #B49C72 #CEB88E`
- Água: `#1B3D47 #24525B #2F666E #3F7F83 #5C9C9A #8CC0B8`
- Folhagem: `#203A24 #2C4E2C #3A6237 #4C7A44 #629356 #7DAA6A`
- Madeira: `#332218 #4A3120 #63442A #7E5936 #9A7345 #B78E5B`
- Rocha: `#303536 #414849 #565D5D #6E7574 #888F8C`

**Exemplo histórico do kit (6A/6B, mapas aposentados)**

O antigo `Courtyard.tmj` declarava `FarmTerrain` com `firstgid=9` e `FarmProps` com `firstgid=73`, ambos com `contentAsset`. A camada `FarmDetails` (`renderLayer=world`, plana) usa os IDs 55–58 em 9 células decorativas; a camada `FarmTree` (`renderLayer=world`, `depthMode=feet`) usa a árvore 3×4 em `(20..22,8..11)`. A árvore é uma unidade de profundidade, não 12 objetos independentes; o `Overhang` continua no passe `foreground` e pode cobrir a base. Nenhuma dessas células é sólida, e o teste de estrutura verifica isso.

**Hand-off histórico para o 6B**

- Use `FarmTerrain` para a primeira fatia de primavera; **não** substitua nem reindexe `Farming.png` (frames 0–27 usados; 23 e 28–31 reservados no atlas 128×64) ou `Props.png`/`props.json`. Os atlas novos são aditivos. Em 18/12/2026 o proprietário autorizou explicitamente o refinamento visual de apenas os recortes de baú, casa e cama em `Props.png`; dimensões, crops, `props.json` e os demais recortes permanecem inalterados.
- Para cada célula de terra/trilha/água, escolha a máscara pelos quatro vizinhos ortogonais. Não presuma cobertura diagonal, cantos espelhados ou autotiling. Se o mapa precisar de mais orientações de cerca, acrescente peças em um lote próprio, com novos IDs e testes.
- Para props altos, prefira uma camada `depthMode=feet` por composição (como `FarmTree`) ou uma definição runtime em `props.json`; mantenha `FeetY` na base e não marque a árvore inteira como `AlwaysFront`/foreground.
- Água é somente desenho; não altere passabilidade, farming ou save. Overlays 55–58 são decoração sem colisão.
- Preserve `firstgid`, GIDs existentes, `contentAsset`, `mapId`, spawns, portais, NPCs, placa, cama, farming e o save v1. Se um novo tileset for necessário, use uma faixa de GIDs livre e valide com `--validate-content`.

### 7.8 Mapa Farm e Farmhouse — Fase 25

`src/CCChaos.Game/Content/Maps/Farm.tmj` é a primeira entrada de `mapFiles` e a cena inicial de um jogo novo; `Farmhouse.tmj`, `Greenhouse.tmj` e os sete mapas `Ecology*.tmj` são as outras áreas de produção (a estufa tem contrato próprio na Fase 28; os mapas ecológicos são as áreas de validação da Fase 31). O `areaId` salvo continua sendo a autoridade no load. A fonte reproduzível da Fase 25 é `scripts/generate_phase25_content.py`, que também gera os atlas, props, recursos, farmland e previews em `docs/art/25/`; ajustes posteriores de mapa são feitos no `.tmj` e validados por `--validate-content`.

A Fazenda tem **100×75 tiles** (1600×1200 px), `mapId=farm`, `climate=outdoor`, `contentRevision=phase29-2`, 86 camadas de tiles e um `objectgroup`. `Ground` é a única camada com `layerRole=terrain`; `Details` é decoração plana; `Obstacles` mantém **86 células sólidas autorais**, incluindo a casa (36 células em `x80..85,y6..11`), a estufa (41 em `x36..42,y6..11`, com o vão da porta em `(39,11)` livre), os footprints da remessa e da caixa de ferramentas em `x72..75,y17` (4), o baú em `(84,12)`, as placas em `(63,31)` e `(59,73)` e as duas cercas de expansão em `(96..97,22)`; 83 camadas de profundidade usam `depthMode=feet` (52 árvores, 30 rochas e 1 `FarmGreenhouse` com 42 tiles e `FeetY=192`). `FarmTerrain` tem `firstgid=1`, 64 tiles, `FarmProps` tem `firstgid=65`, 128 tiles, e o tilesheet provisório `FarmGreenhouse` tem `firstgid=193`, 42 tiles (112×96 px). A casa a nordeste usa o prop de 96×96 px; a porta `toFarmhouse` ocupa 32×16 px na linha 12 (colunas 82–83), declara `requiresInteraction=true` e leva a `Farmhouse/start`; o baú `chest.farmhouse`/`farmhouse.chest` fica em frente à fachada no tile `(84,12)` (px `1344,192`). A caixa de remessa `shipping.farm`/`shippingBinId=farmhouse.shipping` usa pixel art própria 32×32 no tile `(74,17)` (px `1184,272`, footprint 32×16 sobre `x74..75,y17`), com a caixa de ferramentas `rack.farm` imediatamente à esquerda em `(72,17)` (px `1152,272`, tiles `x72..73,y17`); ambos os footprints são sólidos e a antiga célula `(87,12)` ficou livre. A remessa aceita somente itens vendáveis, envia uma unidade com clique direito ou a pilha com clique esquerdo, acumula no slot do último grupo e paga a venda na manhã seguinte. A estufa externa fica a oeste da casa, em `x36..42,y6..11` (7×6 tiles, 112×96 px), separada por um campo aberto (separação central de 43,5 tiles, próxima do mapa padrão de Stardew Valley); o portal `toGreenhouse` em `(39,11)` 16×16 px declara `requiresInteraction=true` e leva a `greenhouse/start`, e o spawn `greenhouseDoor` fica em `(39,14)` (px `624,224`). O local anterior da estufa `x73..79,y6..11` ficou livre, e `farm.tree.37` foi deslocada para `x57..59,y7..10` (bloqueio `(58,10)`); o antigo local `x85..91,y13..18` permanece livre; o antigo portal/placa ecológicos do leste em `(86,19)`/`(87,21)`/`(85,18)` foram removidos. A trilha sul ecológica ocupa `x=60..61`, `y=59..74` (tiles de terra), com a placa sólida em `(59,73)`, o spawn `fromEcologyGrove` em `(60,72)` e o portal de contato `toEcologyGrove` em `(60,74)` (2×1, `requiresInteraction=false`, destino `ecologyGrove/fromFarm`), gerados de forma idempotente por `docs/phases/31/build_ecology_map.py`. A composição agrícola é um campo contínuo dominante de grama farmável: `farm.main` (9,20) 35×27 e `farm.centralClearing` (44,20) 16×27 formam 51×27; `farm.southClearing` (40,47) 18×10 continua ao sul; `farm.eastClearing` (65,24) 12×9 é a clareira secundária. O catálogo cobre 1.665 células e usa terra apenas nos caminhos intencionais, não como preenchimento do campo. A Fazenda também contém lago principal a sudoeste, segundo lago a leste, 52 árvores e 30 rochas destrutíveis nas margens, vizinho comprador `farm.neighbor`, viajante `farm.traveler` em `(88,18)` (diálogo `farm.traveler` e agenda próprios, sem comércio), comerciante itinerante `farm.itinerant` em `(48,18)` (comércio `farm.itinerant`, agenda/diálogo próprios, atende sextas/domingos 08–20h; a mesa `table.farmhouse` da casa ficou apenas decorativa, sem comércio), placa em (63,31), suporte de ferramentas, cercas de expansão bloqueadas inofensivas e boneco de treino. A casa tem **12×11 tiles** (192×176 px, interior útil 10×7 nas colunas 1–10 e linhas 2–8; compactada em 28/12/2026, antes 32×22), `climate=indoor`, `contentRevision=phase32-1`, piso de madeira, tapete (colunas 5–8, linhas 6–8), janela (linha 1, colunas 4–5), cama vertical `bed.farmhouse` 16×32 no canto inferior direito `(160,112)` (tiles 10,7–8), televisão/previsão `weatherForecast` no canto superior esquerdo `(40,56)` (tile 2,3), mesa `(80,64)` (tiles 5–6,4), cadeira `(64,64)` (tile 4,4), planta `(16,112)` 16×32 (tile 1,7–8), lâmpada `(104,88)`, `start` em `(48,96)` (tile 3,6), `wake`/`sleep` em `(144,128)` (tile 9,8) e saída `toFarm` 32×16 em `(48,144)` (vão das colunas 3–4, linha 9, `requiresInteraction=false`, saída automática por contato), sem baú nem lareira. Os quatro props (cama, mesa, cadeira, planta) usam arte provisória original de `Props.png` (manifesto `provisional`; preview em `docs/phases/32/art/farmhouse-props-preview-8x.png`; `OWNER_VISUAL_REVIEW = NOT VERIFIED`); `props.json` define a cama vertical em `sourceX=160, sourceY=0`, 16×32, footprint 16×32. O container `farmhouse.chest` (36 slots) pertence ao baú externo e recebe 28 itens de teste da Fase 28 somente em jogo novo via `Phase28TestChest`/`DemoGame.InitializeChests`; saves restaurados preservam o conteúdo salvo. A estufa interna `Greenhouse.tmj` (20×16) tem saída `toFarm` em `(9..10,14)` 32×16 px (`144,224`) com `requiresInteraction=false` (saída automática por contato) para `farm/greenhouseDoor`; `GreenhouseState.Default` e `FromNormalPlaySave` entregam a estufa `Restored` em jogo novo e saves normais, e `Unrestored` permanece fixture técnica do gate `GreenhouseRules.CanEnterInterior` (portal, F3 e plantio).

A colisão estática da casa, do suporte e das cercas fica em `Obstacles`; copas e corpos de recursos não são estáticos. `Data/resources.json` reidrata os footprints dinâmicos: cada árvore bloqueia uma célula de tronco e cada rocha uma célula; remover o recurso libera somente essa contribuição. Desde 29/12/2026, `Ground` não contém tiles `stone`: as duas primeiras linhas (`y=0..1`) e as três primeiras colunas (`x=0..2`) da borda, antes uma moldura de pedra, são grama natural determinística (`gid` 1..6), caminhável, farmável e escarificável, remetendo à borda de vegetação do mapa padrão de Stardew Valley. O limite externo continua sólido: `DynamicObstacleGrid`/`TileCollision` tratam qualquer célula fora da grade como sólida, então o jogador não sai do mapa. A BFS real e os testes de `FarmMapTests` cobrem a chegada à casa, aos NPCs, à margem do lago, às clareiras, ao treino, à trilha sul até o gatilho de contato `(60,74)`, a borda de grama sem pedra e o bloqueio das células externas. O mapa do menu desenha o terreno real e a posição real do jogador; não usa mais a ilustração antiga de quatro marcos.

O save atual usa `contentRevision=phase32-1` (anterior `phase29-2`, `TravelerOnlyContentRevision=phase29-1`, `EarlierContentRevision=phase25-1`). Saves legados sem revisão passam uma única vez pela migração de Game, com cópia `.phase25-recovery` antes da primeira escrita; saves das revisões anteriores (`phase25-1`, `phase29-1` e `phase29-2`) exigem baús: `phase25-1` reconcilia os NPCs ausentes `farm.traveler` e `farm.itinerant` na posição autorada, `phase29-1` reconcilia apenas `farm.itinerant` e `phase29-2` não sintetiza NPCs, sempre preservando os estados existentes; `farm.neighbor` ausente na área ativa continua inválido e revisões desconhecidas são recusadas. Em todas as revisões aceitas, `MigrateLegacyContent`/`MigrateContentRevision` reconciliam a casa compacta recebendo o tamanho do jogador e o resolvedor de props (`playerSize`, `getProp`): jogador/NPCs em `farmhouse` fora dos limites, em célula sólida ou sobre transição vão para `farmhouse.GetSpawn("start")`; `PlacedObjects` válidos permanecem e os inválidos (limites, colisão, transição, spawns, sobreposição entre objetos ou com o jogador ativo) são realocados deterministicamente no primeiro tile livre com o footprint real, falhando com `InvalidDataException` se não houver espaço; ticks, recursos, inventário e calendário são preservados. O baú usa a transferência genérica da Engine, com 36 slots e cursor transacional. Os mapas Courtyard, Room e Arena existem apenas em fixtures de teste/migração. Para a matriz de sistemas, limites e evidências, consulte [PROGRESS.md](PROGRESS.md#matriz-e1--sistemas-na-fazenda-e-na-casa).

---
## Capítulo 8: Sistema de Entidades e Personagens

### 8.1 A Primitiva `Entity` da Engine
A classe `CCChaos.Engine.Entities.Entity` fornece a identidade espacial fundamental para qualquer ator do mundo:
```csharp
public sealed class Entity
{
    public string Id { get; }
    public Vector2 Size { get; }
    public Vector2 Position { get; set; }
    public bool IsActive => Owner is not null;

    public Entity(string id, Vector2 position, Vector2 size);
    public EntityState CaptureState();
    public void RestoreState(EntityState state);
}
```
- `Id`: Identificador único ordinal imutável (ex: `"player"`, `"courtyard.greeter"`).
- `Size`: Caixa delimitadora (AABB) em pixels. Pertence à definição do ator e não muda durante restaurações normais de posição.
- `Position`: Canto superior esquerdo no mundo em pixels. Não aplica física ou colisão por conta própria.
- `CaptureState()`: Cria um DTO `EntityState(Id, X, Y)` adequado para serialização ou snapshots de save.
- `RestoreState()`: Restaura a posição da entidade a partir de um snapshot, validando correspondência de ID.

### 8.2 Gerenciamento com `EntityCollection`
A classe `EntityCollection` é um contêiner ordenado com indexação rápida por ID:
- IDs duplicados são rejeitados na inserção (`Add`).
- Uma entidade não pode estar associada a duas coleções simultaneamente.
- Descarte ou remoção (`Remove`, `Clear`) desativa a entidade e limpa referências sem destruir texturas ou dados do jogo.

### 8.3 Composição de Personagens no Jogo
A engine favorece composição sobre herança. No projeto do jogo:
- `DemoCharacter`: Combina uma `Entity` com um `AnimationPlayer`, mantendo `FacingDirection` como um `Point` unitário — por exemplo `(0, 1)` para baixo, `(0, -1)` para cima, `(-1, 0)` para esquerda e `(1, 0)` para direita — e alternando entre poses de repouso (`Idle`) e caminhada (`Walk`).
- `DemoNpc`: Compõe um `DemoCharacter` com lógica de patrulha em grade (BFS, seguimento cardinal e invalidação após `P`/`Delete`), agenda opcional com destino e `facing`, detecção de alcance de interação e contadores persistentes de diálogos; sem agenda, mantém a patrulha legada.
- `DemoCharacter.Move(ICollisionSource, Vector2)` aplica `TileCollision.Move` à `Entity`; a orientação não é um enum da engine, mas um estado do jogo derivado da direção do movimento.

`FacingDirection` é usado pela demo para calcular a célula à frente do jogador ao colocar/remover props: parte do centro da AABB e soma o vetor unitário. Esse é um padrão do jogo, não uma API de direção da engine.

### 8.4 Consultas de Proximidade e Interação (`InteractionQuery`)
A classe utilitária estática `InteractionQuery` localiza entidades próximas:
```csharp
Entity? target = InteractionQuery.FindNearest(player.Entity, entities.Items, range: 24f);
```
- Mede a distância quadrática entre as bordas das AABBs, com limite inclusivo.
- Desempata candidatos equidistantes comparando seus IDs ordinais de forma determinística.
- Ignora automaticamente a própria entidade consultante, entidades inativas e entidades pertencentes a outras coleções.
- Não impõe direção, linha de visão ou regra de gênero; o jogo decide se o alvo é válido e o que fazer com ele.

### 8.5 Sistema de Animação 2D
O subsistema `CCChaos.Engine.Animation` é desacoplado de gráficos e opera exclusivamente sobre temporização e índices de frames:

```mermaid
classDiagram
    class SpriteSheet {
        +Point TextureSize
        +Point FrameSize
        +int Margin
        +int Spacing
        +int Columns
        +int Rows
        +int FrameCount
        +GetFrameRectangle(int frameIndex) Rectangle
    }

    class AnimationClip {
        +int FrameCount
        +TimeSpan FrameDuration
        +TimeSpan Duration
        +bool Loop
        +GetFrame(int sequenceIndex) int
    }

    class AnimationPlayer {
        +AnimationClip Clip
        +int FrameIndex
        +bool IsCompleted
        +Play(AnimationClip clip, bool restart = false)
        +Update(TimeSpan elapsed)
    }

    AnimationPlayer --> AnimationClip : Reproduz
    SpriteSheet ..> AnimationPlayer : Fornece retângulos via FrameIndex
```

1. **`SpriteSheet`:** Descreve a geometria de um atlas regular (tamanho da textura, tamanho do frame, margem externa e espaçamento). Mapeia índices numéricos de 0 a $N-1$ para retângulos de recorte (`Rectangle`) com o método `GetFrameRectangle`.
2. **`AnimationClip`:** Sequência imutável de índices inteiros apontando para o spritesheet, com duração fixa por frame e sinalizador de repetição (`Loop`).
3. **`AnimationPlayer`:** Mantém o estado de reprodução de uma instância individual (tempo decorrido acumulado).
   - O método `Play(clip)` troca a animação quando o clip é diferente e zera o tempo; se receber o mesmo clip já em execução com `restart: false` (padrão), preserva a reprodução. `Play(clip, restart: true)` reinicia explicitamente.
   - O método `Update(elapsed)` avança o tempo analítico calculando o frame correto através de divisões de inteiros, sem iterar por frames intermediários.
   - A propriedade `FrameIndex` retorna o índice exato do atlas a ser desenhado no frame atual.

### 8.6 Tutorial: Um Personagem Animado Mínimo

O exemplo abaixo é **conceitual** e usa apenas APIs verificadas. Ele mostra o fluxo que a demo segue em `DemoCharacter` e `PlayerAssets`; os nomes de classes do seu jogo podem ser diferentes.

```csharp
// No jogo, não na engine.
var sheet = new SpriteSheet(
    textureSize: new Point(54, 72),
    frameSize: new Point(16, 16),
    margin: 1,
    spacing: 2);

var walkDown = new AnimationClip(
    frames: new[] { 0, 1, 0, 2 },
    frameDuration: TimeSpan.FromMilliseconds(100),
    loop: true);

var entity = new Entity("player", new Vector2(120, 80), new Vector2(16, 16));
var animation = new AnimationPlayer(walkDown);
var entities = new EntityCollection();
entities.Add(entity);

// Update: a textura pertence ao Content; o clip é dado compartilhado.
animation.Update(elapsed);

// Draw: dentro de um passe BeginWorld já aberto.
Rectangle source = sheet.GetFrameRectangle(animation.FrameIndex);
renderer.DrawSprite(texture, entity.Position, Color.White, source);
```

**Pré-requisitos:** a textura precisa estar carregada por `Game.Content` e o recorte precisa corresponder ao atlas real. O `SpriteSheet` valida células completas; o `AnimationClip` valida índices não negativos, mas **não** conhece o atlas. Cabe ao jogo garantir que os índices existam e que a pose escolhida corresponda à direção. O player não desenha sozinho: a cena escolhe o passe e a ordem de profundidade.

**Limitação atual:** não há uma classe pública de personagem, uma fábrica de entidades ou um ECS na engine. `DemoCharacter` e `DemoNpc` são classes internas da demo; para reutilizá-las, copie o padrão de composição para o seu jogo, não trate a demo como uma API estável.

---

## Capítulo 9: Sistema de Entrada e Controles

### 9.1 Desacoplamento de Entrada: `IInputSource<TAction>`
Para evitar que a física e as mecânicas de gameplay fiquem acopladas diretamente ao hardware do teclado ou gamepad, a engine utiliza uma interface genérica de entrada baseada em enums semânticos:

```csharp
public interface IInputSource<TAction> where TAction : struct, Enum
{
    void Poll();
    bool IsDown(TAction action);
}
```

O jogo consumidor define suas ações através de um enum próprio. Exemplo:
```csharp
public enum MyGameAction
{
    MoveLeft,
    MoveRight,
    MoveUp,
    MoveDown,
    CheckAction,
    UseTool,
    InspectTarget,
    Sprint,
    OpenInventory,
    Pause
}
```

### 9.2 O Processador de Ações `ActionInput<TAction>`
A classe `ActionInput<TAction>` processa os estados de borda de subida e descida para cada ação:
- `IsHeld(action)`: Ação mantida pressionada no frame atual.
- `WasHeld(action)`: Ação estava pressionada no frame anterior.
- `IsPressed(action)`: Pressionada exatamente neste frame (borda de subida). Ideal para ações que disparam uma única vez por clique, como interagir, abrir menu ou golpear.
- `IsReleased(action)`: Solta exatamente neste frame (borda de descida).
- `GetMovement(left, right, up, down)`: Retorna um `Vector2` de direção com comprimento máximo 1. Ações opostas (como pressionar Esquerda e Direita simultaneamente) cancelam-se mutuamente, resultando em zero. O deslocamento diagonal é normalizado, impedindo que o personagem se mova mais rápido na diagonal. Velocidade, aceleração e integração temporal pertencem ao jogo.

### 9.3 Implementação de Teclado com `KeyboardInputSource<TAction>`
A classe `KeyboardInputSource<TAction>` mapeia uma ou mais teclas físicas (`Microsoft.Xna.Framework.Input.Keys`) para cada ação lógica configurada. Na demo, `CompositeInputSource<TAction>` também combina a fonte `MouseInputSource<TAction>` antes que `ActionInput<TAction>` calcule as bordas; a cena não mantém rastreadores independentes por dispositivo.

Os bindings são tipicamente lidos a partir de um arquivo JSON de configuração (como `Data/settings.json`). O trecho abaixo é um recorte do arquivo real; as chaves são os nomes camelCase dos membros do enum, e a demo exige um binding para **cada** ação declarada:
```json
"bindings": {
  "moveLeft": ["a", "left"],
  "moveRight": ["d", "right"],
  "moveUp": ["w", "up"],
  "moveDown": ["s", "down"],
  "sprint": ["leftShift"],
  "useTool": ["c"],
  "checkAction": ["x"],
  "inspectTarget": ["f1"],
  "toggleMenu": ["e", "escape"],
  "advanceDialogue": ["e", "enter", "space"]
}
```
A classe clona e valida os bindings na inicialização. Ações não definidas no enum, arrays vazios, `Keys.None` e valores de tecla inválidos são rejeitados com exceção explicativa. A propriedade `Enabled` permite desativar a captura; quando desabilitada, `Poll` usa um estado vazio e todas as ações ficam soltas. A demo ajusta `Enabled` a cada update conforme `Game.IsActive` e usa `SuppressUntilAllReleased` após ativação/resize, evitando ações presas de teclado ou mouse ao retomar.

### 9.4 Controle de Foco Modal com `GameplayInputGate`
Em jogos complexos, abrir uma janela de diálogo ou inventário pausa a simulação. Um problema recorrente em engines simplistas é o *vazamento de input*: se o jogador segurar a barra de espaço para avançar o texto do diálogo e a janela fechar, o personagem imediatamente executa um ataque ou salto indesejado no primeiro frame de retorno.

A engine resolve essa armadilha com o componente `CCChaos.Engine.Input.GameplayInputGate`:

```csharp
bool gameplayEnabled = gate.Update(
    modalActive: dialogue.IsOpen,
    anyGameplayActionHeld: AnyGameplayActionHeld());
```

- O jogo chama `Update` **uma vez por update**, no início do frame e antes de processar as ações da UI.
- Enquanto `modalActive` for verdadeiro, `WaitingForRelease` fica verdadeiro e o gate retorna `false`.
- Quando o modal fecha, o gate continua retornando `false` até que `anyGameplayActionHeld` seja falso. O frame em que a última ação é liberada ainda pertence à barreira; a jogabilidade só retorna no update seguinte.
- `anyGameplayActionHeld` é responsabilidade do jogo: a demo verifica movimento, corrida, `UseTool`, `CheckAction`, inspeção, avanço/cancelamento de diálogo, troca de cena, câmera, seleção de hotbar, colocação/remoção e save/load. Teclas/botões sem ação de gameplay não precisam entrar na lista.

O gate não conhece teclas, não lê input e não abre exceções: é apenas uma pequena máquina de estados testável. Ele é complementado pela checagem de foco e pela barreira geral até a liberação de todas as ações físicas.

### 9.5 Mouse, roda e targeting contextual — Fase 12 e Fidelidade 5.0

`MouseInputSource<TAction>` traduz botões físicos e mantém a posição do cursor em coordenadas da janela. Desde a Fidelidade 5.0, expõe `WheelDelta`, `WasLeftPressed`, `WasRightPressed` e `WasMiddlePressed`, além do contrato `IMouseInputState`; o construtor com `Func<MouseState>` permite leitura determinística nos testes. Na demo, `useTool` usa o botão esquerdo, `checkAction` o direito e `inspectTarget` o meio. `ActionInput<TAction>` continua calculando pressed/held/released uma única vez para o composto teclado/mouse, portanto botão mantido não repete a ação.

`TargetResolver` pertence à cena/área ativa e oferece alvos direcionais e por cursor. O fluxo de cursor usa tamanho cliente, escala janela/backbuffer, rejeição de barras, resolução interna e a posição arredondada da câmera para obter coordenadas do mundo. Tile, entidade e objeto runtime são candidatos independentes; `TileTarget` é transitório e não autoriza mutações.

A demo resolve `UseTool` e `CheckAction` de forma contextual. Mouse usa o alvo do cursor; teclado usa o tile cardinal à frente. `UseTool` decide entre ferramenta e semente pela categoria do item selecionado; `CheckAction` prioriza um NPC e, sem NPC, colhe um cultivo maduro. `P`/`Delete` continuam sendo os controles de desenvolvimento para colocação/remoção e conservam `AreaWorldState`; authored props no Tiled continuam não removíveis. `F1`/botão do meio inspecionam e mostram tile e IDs. O jogo filtra cliques no diálogo, HUD, hotbar, menu e letterbox sem criar um framework de UI. Alcance, ocupação, elegibilidade e mutação permanecem no Game; a implementação não adiciona ferramentas genéricas nem gameplay de gênero. Desde o lote de energia/cadência da Fase 27, o ramo de ferramenta não executa a mutação na borda do input: ele aceita uma `ToolActionState`, trava item/facing/tile e resolve o impacto uma única vez na janela ativa da `AttackTimeline`, debitando a energia no mesmo ponto transacional.

---

## Capítulo 10: Colisão e Movimentação no Mundo

### 10.1 O Contrato `ICollisionSource`
O subsistema de colisão opera sobre uma abstração pura de grade bidimensional:
```csharp
public interface ICollisionSource
{
    Point TileSize { get; }
    Point PixelSize { get; }
    bool IsSolid(int column, int row);
}
```
Tanto o mapa estático (`TileMap`) quanto a grade dinâmica de obstáculos (`DynamicObstacleGrid`) implementam esse contrato, permitindo que as rotinas de movimentação tratem ambos com desempenho máximo e zero alocações.

### 10.2 Consultas e Resolução de Movimento com `TileCollision`
A classe estática `CCChaos.Engine.Collision.TileCollision` implementa o motor analítico de física da engine:

#### 1. Verificação de Bloqueio (`IsBlocked`)
```csharp
bool blocked = TileCollision.IsBlocked(collisionSource, position, size);
```
Determina instantaneamente se o retângulo da entidade sobrepõe alguma célula sólida ou ultrapassa os limites do mundo. A posição e o tamanho precisam ser finitos e o tamanho estritamente positivo; violações lançam `ArgumentOutOfRangeException`.

#### 2. Movimentação Contínua com Deslizamento (`Move`)
```csharp
Vector2 newPosition = TileCollision.Move(collisionSource, currentPosition, size, displacement);
```
O método `Move` aplica um algoritmo em três estágios:
1. **Separação de Eixos:** Resolve o eixo horizontal ($X$) antes do eixo vertical ($Y$). Isso permite que entidades deslizem suavemente ao longo de paredes e cercas sem ficarem presas nas quinas dos obstáculos.
2. **Prevenção de Efeito Túnel (*Tunneling Sweep*):** Em vez de apenas testar a posição final da AABB, o método varre as células atravessadas pelo deslocamento no eixo. Mesmo em velocidades elevadas, é impossível atravessar paredes sólidas.
3. **Aritmética Segura com Arredondamento Conservador:** Todos os cálculos internos de borda são realizados em precisão `double`. Ao converter o resultado de volta para `float`, as funções utilitárias `MathF.BitDecrement` e `MathF.BitIncrement` garantem que erros de arredondamento de ponto flutuante nunca posicionem a AABB uma fração de milionésimo para dentro de uma célula sólida.

A posição inicial **precisa estar desobstruída**; caso contrário, `Move` lança `ArgumentException`. O deslocamento precisa ser finito. O contato com a borda de uma célula é permitido: a AABB pode encostar na parede, mas não invadir a célula.

#### 3. Linha de Visão (`HasLineOfSight`)
```csharp
bool visible = TileCollision.HasLineOfSight(collisionSource, from, to);
bool reachesSolidTarget = TileCollision.HasLineOfSight(
    collisionSource, from, to, allowSolidTarget: true);
```
`HasLineOfSight` percorre as células cruzadas pelo segmento em grade com DDA/Bresenham (inclusive junto aos cantos), sem alocar coleções nem varrer o mapa. Uma origem sólida ou qualquer célula intermediária sólida bloqueiam o segmento. Com `allowSolidTarget: true`, a célula destino pode ser sólida — útil para interagir com uma TV/cama cujo tile é sólido — mas o alvo precisa estar dentro de `PixelSize`/`TileSize`; obstáculos intermediários continuam bloqueando. A sobrecarga `TileMap` delega para `ICollisionSource`. Fonte nula, coordenadas não finitas ou dimensões inválidas lançam exceção. A consulta é puramente geométrica: combate, alcance, itens e permissões de alvo permanecem no jogo.

### 10.3 Grade Dinâmica de Obstáculos (`DynamicObstacleGrid`)
O mundo estático de um mapa Tiled não deve ser alterado em tempo de execução. Para suportar objetos construídos, árvores plantadas ou pedras que podem ser quebradas, a engine introduz `DynamicObstacleGrid`:

```mermaid
flowchart TD
    subgraph GridLayer["Consulta IsSolid(col, row)"]
        BaseMap["TileMap Estático (Tiled)<br/>Colisão de Terreno Original"]
        DynGrid["DynamicObstacleGrid<br/>Contador de Bloqueadores por Célula"]
        Result{"Célula é Sólida?"}
    end

    DynGrid -->|Consulta| Result
    BaseMap -->|Consulta| Result
    Result -->|Se base sólida OU contador > 0| RetTrue["Retorna TRUE (Sólido)"]
    Result -->|Se fora dos limites do mapa| RetTrue
    Result -->|Caso contrário| RetFalse["Retorna FALSE (Livre)"]
```

- **Padrão Decorator:** `DynamicObstacleGrid` decora qualquer `ICollisionSource` subjacente. O construtor exige `TileSize` e `PixelSize` estritamente positivos e deriva `Width`/`Height` por divisão inteira; o mapa da demo sempre tem dimensões múltiplas do tile.
- **Rastreamento por Célula:** Mantém um array interno de inteiros (`int[] _dynamicBlockers`) registrando a quantidade de bloqueadores em cada coordenada de tile.
- **`AddObstacle(Point origin, Point sizeInTiles)`:** Adiciona um obstáculo retangular ocupando uma pegada de tiles, incrementando os contadores das células. Rejeita pegadas não positivas ou que ultrapassem os limites com `ArgumentOutOfRangeException`.
- **`RemoveObstacle(Point origin, Point sizeInTiles)`:** Remove a contribuição do obstáculo, decrementando os contadores sem permitir valores negativos. Retorna `true` somente se **todas** as células da pegada possuíam bloqueador dinâmico; se alguma não possuía, essa célula é ignorada e o retorno é `false`. Uma célula só volta a ser transitável quando todos os bloqueadores que a ocupam forem removidos **e** o terreno base for transitável.
- **`IsOccupied(int column, int row)`:** Informa se existe bloqueador dinâmico na célula, sem considerar o terreno base. Fora dos limites retorna `true`.
- **`CanPlace(Point origin, Point sizeInTiles)`:** Valida previamente se uma área em tiles pode receber um novo objeto: certifica-se de que a pegada está dentro dos limites da grade e de que nenhuma célula intermediária é sólida na base ou já ocupada por outro obstáculo dinâmico. Diferente de `AddObstacle`, retorna `false` para pegadas inválidas em vez de lançar.
- **`ClearDynamicObstacles()`:** Limpa todos os bloqueadores dinâmicos instantaneamente, restaurando a colisão base original.

Vários objetos podem ocupar a mesma célula logicamente: os contadores são independentes, e remover um não libera a célula enquanto outro bloqueador permanecer. A grade não guarda IDs, definições ou sprites; quem mantém essa associação é o jogo (`AreaWorldState`, no caso da demo).

### 10.4 Separação Entre Pegada de Colisão e Sprite Visual
Em jogos 2D com perspectiva top-down, a área de colisão de uma entidade quase nunca coincide com a área total de seu sprite gráfico.

Considere uma árvore alta de 16×48 pixels:
- **Tamanho Visual:** 16 pixels de largura por 48 pixels de altura.
- **Pegada de Colisão (*Footprint*):** Apenas 16×16 pixels na base do tronco.
- **Deslocamento Visual (*VisualOffset*):** `Vector2(0, -32)`.

```text
       ┌──────────────┐
       │   Folhagem   │  <-- Sprite Visual (16x48)
       │  (Transitável│      Desenha acima da cabeça do jogador
       │   visualmente│      através de DepthSort deterministicamente
       ├──────────────┤
       │Tronco/Pegada │  <-- Pegada de Colisão Footprint (16x16)
       └──────────────┘      Bloqueia fisicamente a célula do mapa
```

Ao registrar o obstáculo na `DynamicObstacleGrid`, passa-se estritamente a coordenada e o tamanho da pegada, ambos em tiles:
```csharp
// Game-side: deriva a pegada em tiles a partir da definição do prop.
Point footprintTiles = new Point(
    (int)(definition.FootprintSize.X / tileSize),
    (int)(definition.FootprintSize.Y / tileSize));

collisionGrid.AddObstacle(new Point(tileX, tileY), footprintTiles);
```
Ao desenhar, a posição de renderização aplica o deslocamento visual. Na demo, `PropAssets.PropDefinition.VisualOffset` é uma propriedade calculada:
```csharp
// Engine não conhece props; isto pertence ao jogo.
public Vector2 VisualOffset => new((FootprintSize.X - Size.X) * 0.5f, FootprintSize.Y - Size.Y);
```
```csharp
Vector2 drawPosition = prop.Position + prop.Definition.VisualOffset;
drawPosition = new Vector2(
    MathF.Round(drawPosition.X, MidpointRounding.AwayFromZero),
    MathF.Round(drawPosition.Y, MidpointRounding.AwayFromZero));
renderer.DrawSprite(propTexture, drawPosition, Color.White, prop.Definition.SourceRectangle);
```
Para a árvore de 16×48 com pegada 16×16, o resultado é `(0, -32)`. O recorte visual é centralizado horizontalmente sobre a pegada e sobe acima dela. Esse desacoplamento assegura uma navegação natural: o jogador caminha por trás da copa sem esbarrar em paredes invisíveis no topo do sprite.

A engine **não** calcula `VisualOffset`, não lê `props.json` e não sabe que um obstáculo dinâmico tem sprite. A associação entre definição visual, pegada e estado persistente é responsabilidade do jogo.

### 10.5 O Que a Colisão Não Faz
A colisão atual é deliberadamente pequena:

- **Sem física de entidades:** não há gravidade, velocidade, aceleração, atrito, impulso, massa ou resposta a colisão. O jogo calcula o deslocamento e chama `Move`.
- **Sem plataformas móveis, rampas, escadas ou colisão one-way:** a grade é binária por célula.
- **Sem camadas de colisão:** todo sólido é sólido para todos.
- **Sem consultas espaciais gerais além da grade:** `TileCollision` oferece `IsBlocked`, `Move` e `HasLineOfSight` (segmento em grade com DDA); não há overlap circle, quadtree, raycast contínuo livre nem consulta de caminho dentro de `TileCollision`. `GridPathfinder` é um serviço de navegação separado, que também consulta `ICollisionSource`.
- **Sem colisão entre entidades:** a demo evita colocar props sobre o jogador/NPCs com validações próprias; a engine não resolve sobreposição entre AABBs de entidades.
- **Sem triggers:** portais e interação são interpretados pelo jogo a partir de objetos Tiled e `InteractionQuery`.

Se o seu jogo precisar de física ou colisão entre corpos, isso deve ser construído no jogo ou em uma fase futura da engine. Para navegação em grade de uma pegada 1×1, use `GridPathfinder`/`GridPathFollower`; navmesh, A* e pegadas maiores não são fornecidos.

### 10.6 Navegação em Grade — Fase 14
A navegação é uma camada separada da colisão. `GridPathfinder` faz BFS determinística em quatro direções sobre qualquer `ICollisionSource`, na ordem fixa norte, leste, sul, oeste, e devolve waypoints mínimos em passos:

```csharp
using CCChaos.Engine.Navigation;

GridPathResult result = GridPathfinder.FindPath(collision, startTile, destinationTile);
if (result.Status == GridPathStatus.Found)
{
    var follower = new GridPathFollower(result.Waypoints, collision.TileSize);
    GridPathFollowResult step = follower.Advance(positionPixels, maxDistancePixels);
}
```

- `Found` devolve waypoints do primeiro passo após a origem até o destino; `AlreadyAtDestination` devolve rota vazia; `Unreachable`, `InvalidStart` e `InvalidDestination` são explícitos.
- A API aceita somente pegada de 1×1 tile; outras dimensões lançam `NotSupportedException`. Não há occupancy por agente, custo, diagonal ou suavização.
- `GridPathFollower` copia a rota e move somente em um eixo por segmento. Ele não consulta colisão, não altera o mundo e não replaneja; o chamador valida a próxima célula e aplica `TileCollision.Move`.
- Cada busca aloca arrays transitórios O(células). Planeje sob demanda (início de perna, conclusão ou invalidação), não a cada frame. A demo usa `NpcPatrolNavigator` no jogo para compor BFS, seguimento, colisão e invalidação `P`/`Delete`.

---

## Capítulo 11: Gerenciamento de Cenas e Estado do Mundo

### 11.1 O Ciclo de Vida Formal de `IScene`
O gerenciamento de telas, fases e áreas na engine é estruturado através da interface `CCChaos.Engine.Scenes.IScene`:

```csharp
public interface IScene : IDisposable
{
    void Enter();
    void Exit();
    void Update(TimeSpan elapsed);
    void Draw();
}
```

Cada método possui um contrato semântico rigoroso:
- **`Enter()`:** Invocado quando a cena se torna ativa, depois que a cena anterior foi encerrada e descartada. Prepara a ativação: registra entidades, cria recursos próprios e conecta eventos. Se `Enter` falhar, o `SceneManager` descarta a cena e propaga a exceção; não há rollback para a cena anterior.
- **`Exit()`:** Invocado ao encerrar uma ativação bem-sucedida, antes de `Dispose`. Deve ser tolerante a chamadas repetidas ou a uma ativação parcial, se o seu jogo precisar desse padrão.
- **`Update(TimeSpan elapsed)`:** Executa a simulação contínua do mundo para o intervalo informado. O `SceneManager` rejeita tempo negativo antes de chamar a cena.
- **`Draw()`:** Realiza as emissões gráficas para o `SpriteRenderer` nos passes `World` e `Ui`.
- **`Dispose()`:** Liberação definitiva de recursos exclusivos da cena. **Deve ser seguro para invocação mesmo se `Enter()` tiver falhado parcialmente.** Recursos compartilhados emprestados (como texturas carregadas pelo jogo) **nunca** são descartados aqui.

A cena não recebe o `GameTime` nem o `GraphicsDevice` por contrato; o host decide como construir cada implementação. Na demo, `DemoScene` recebe `GraphicsDevice`, `SpriteRenderer`, configuração, input, assets e estado da área pelo construtor.

### 11.2 Orquestração Segura com `SceneManager`
A classe `CCChaos.Engine.Scenes.SceneManager` é dona da cena ativa e de, no máximo, uma cena pendente. Ela **não** oferece garantia transacional: a troca é ordenada e determinística, mas uma falha em `Enter` deixa o gerenciador sem cena ativa e a nova cena é descartada.

```mermaid
flowchart TD
    A["Cena atual ativa"] -->|"RequestChange(next)"| B["next fica pendente até o próximo Update"]
    B --> C["Início de SceneManager.Update"]
    C --> D["Current.Exit()"]
    D --> E["Current.Dispose()"]
    E --> F["Next.Enter()"]
    F --> G["Next se torna Current"]
    G --> A
    F -.->|"Enter lança"| H["Next é descartada; a exceção sobe"]
```

- **Transições no Início de `Update`:** Chamadas a `RequestChange(next)` feitas durante callbacks de jogabilidade não trocam a cena no meio do frame. A transição é registrada e aplicada no início da chamada subsequente de `SceneManager.Update`, antes do `Update` da nova cena.
- **Apenas uma pendente:** um segundo `RequestChange` enquanto há transição pendente lança `InvalidOperationException`. Também são rejeitadas a cena atual, a cena reservada durante a troca e a cena em `Exit`/`Dispose`.
- **Prevenção de Reentrância:** `Update`, `Draw` e `Dispose` do gerenciador lançam `InvalidOperationException` se chamados de dentro de callbacks da própria cena. `RequestChange` é permitido dentro de callbacks e apenas registra o pedido.
- **Ownership:** o gerenciador passa a possuir a instância assim que `RequestChange` aceita o pedido, não quando a transição é aplicada. Se o gerenciador for descartado antes disso, a cena pendente também é descartada.
- **Ordem de descarte:** `Exit()` e `Dispose()` da cena anterior são chamados antes de `Enter()` da próxima. Se `Exit()` lançar, `Dispose()` ainda é chamado; se `Enter()` lançar, a próxima cena é descartada e a exceção sobe.
- **Rastreamento de Transições:** `TransitionCount` só é incrementado após um `Enter()` bem-sucedido, fornecendo métrica para testes de estresse de memória.

O host deve usar uma instância de `SceneManager` em um único thread. Não há fila de cenas, registro por reflection nem criação automática de tipos.

### 11.3 Persistência do Mundo Mutável com `WorldState`
Em jogos inspirados por *Stardew Valley*, quando o jogador planta uma lavoura ou remove uma pedra no pátio e entra em uma casa, a cena do pátio é destruída da memória. Ao sair da casa, a cena do pátio é reconstruída do zero, mas **todas as alterações do jogador devem permanecer idênticas**.

A CCChaos Engine introduz na Fase 11 um subsistema de estado de mundo desacoplado do ciclo de vida das cenas gráficas:

```mermaid
classDiagram
    class WorldState {
        +IReadOnlyDictionary~string, AreaWorldState~ Areas
        +AreaWorldState GetOrCreate(string areaId)
        +bool TryGet(string areaId, out AreaWorldState areaState)
        +Clear()
    }

    class AreaWorldState {
        +string AreaId
        +int Count
        +IReadOnlyCollection~PlacedObjectState~ GetAll()
        +bool TryGetAt(Point tilePosition, out PlacedObjectState state)
        +bool ContainsAt(Point tilePosition)
        +bool TryAdd(string definitionId, Point tilePosition, out PlacedObjectState created)
        +bool TryRemoveAt(Point tilePosition, out PlacedObjectState removed)
        +Restore(IEnumerable~PlacedObjectState~ objects)
    }

    class PlacedObjectState {
        +string Id
        +string DefinitionId
        +int TileX
        +int TileY
    }

    WorldState *-- AreaWorldState : Possui por AreaId
    AreaWorldState *-- PlacedObjectState : Indexa por Id e Posicao
```

1. **`PlacedObjectState`:** DTO imutável e seguro para persistência contendo apenas identificadores e coordenadas de tile: `Id`, `DefinitionId`, `TileX`, `TileY`.
2. **`AreaWorldState`:** Armazena e indexa as modificações de uma área específica do mapa. Mantém dicionários por ID de objeto e por coordenada de tile (`Point`).
   - O método `TryAdd` gera um ID no formato `placed.{areaId}.{x}.{y}.{sequencia}` e registra o objeto. A sequência começa em 1 e é incrementada a cada adição bem-sucedida; o ID não é reciclado ao remover.
   - O método `TryRemoveAt` desfaz o registro caso haja um objeto na coordenada informada.
   - O método `Restore` limpa o estado atual e reconstrói os índices a partir de uma coleção de `PlacedObjectState`, recalculando a sequência pelo sufixo numérico do ID. A validação de unicidade e consistência dos dados é responsabilidade de quem chama (no caso da demo, `DemoSaveData.Validate`).
3. **`WorldState`:** Mantém o dicionário global de todas as áreas do mundo durante a sessão da aplicação. `GetOrCreate` cria a área sob demanda; `TryGet` não cria; `Clear` remove todas as áreas.

#### Padrão de Sincronização na Construção da Cena
> [!IMPORTANT]
> O código abaixo é um **padrão conceitual**. Na demo real, a hidratação da colisão acontece no **construtor de `DemoScene`**, antes de `Enter()`; `Enter()` apenas registra entidades, cria a textura de marcador e assina `DeviceReset`.

Ao carregar ou reentrar em uma área, a cena sincroniza a `DynamicObstacleGrid` com os dados do `AreaWorldState`:

```csharp
// Construtor da cena, não Enter(): o grid nasce já consistente com o estado persistente.
AreaWorldState areaState = worldState.GetOrCreate(map.Id); // estado é emprestado, não criado pela cena
var obstacleGrid = new DynamicObstacleGrid(map);

foreach (PlacedObjectState placed in areaState.GetAll())
{
    PropAssets.PropDefinition definition = propAssets.Get(placed.DefinitionId);
    Point origin = new Point(placed.TileX, placed.TileY);
    Point sizeInTiles = new Point(
        (int)(definition.FootprintSize.X / map.TileSize.X),
        (int)(definition.FootprintSize.Y / map.TileSize.Y));

    obstacleGrid.AddObstacle(origin, sizeInTiles);
}
```

#### O Que Sobrevive a uma Transição de Cena
| Item | Sobrevive? | Por quê |
|---|---|---|
| Texturas, fonte, sons carregados por `Game.Content` | **Sim** | Pertencem ao `ContentManager` do jogo, não à cena. |
| `WorldState` e `AreaWorldState` | **Sim** | Pertencem ao `DemoGame`; a nova cena recebe a área correspondente. |
| Input, configuração, `SpriteRenderer`, assets de mapa | **Sim** | São campos do host e são emprestados às cenas. |
| Objetos colocados em runtime | **Sim** | Ficam no `AreaWorldState` e são recriados visualmente/fisicamente na nova cena. |
| Posição exata do jogador | **Não** | A nova cena nasce no spawn de destino; só o save/load restaura a posição capturada. |
| Contadores de interação dos NPCs, timers e animação | **Não** | São estado interno de `DemoNpc`/`DemoCharacter`; a cena projeta o mesmo ator do roster do processo, sem criar uma segunda cópia. O save/load restaura o contador persistido e a área lógica. |
| Textura procedural do marcador | **Não** | É recurso próprio da cena e é descartada em `Dispose`. |

Se o seu jogo precisar que posição, inventário ou progresso de NPC sobrevivam a uma transição sem save, coloque esses dados em um estado de sessão ownership do host — não em campos da cena descartável.

---

## Capítulo 12: Gerenciamento de Conteúdo e Assets

### 12.1 Estrutura de Conteúdo: MGCB vs Dados Dinâmicos
A engine estabelece uma divisão nítida entre dados brutos de configuração e assets binários multimídia:

| Categoria | Formato | Caminho no Repositório | Processamento | Ciclo de Atualização |
|---|---|---|---|---|
| **Configurações Gerais** | JSON UTF-8 | `src/CCChaos.Game/Data/settings.json` | `System.Text.Json` | Copiado na compilação |
| **Definições de Props** | JSON UTF-8 | `src/CCChaos.Game/Data/props.json` | `System.Text.Json` | Copiado na compilação |
| **Animações de Personagem** | JSON UTF-8 | `src/CCChaos.Game/Data/player-animation.json` | `System.Text.Json` | Copiado na compilação |
| **Catálogo de Diálogos** | JSON UTF-8 | `src/CCChaos.Game/Data/dialogue.json` | `System.Text.Json` | Copiado na compilação |
| **Catálogos de Farming** | JSON UTF-8 | `src/CCChaos.Game/Data/{items,crops,farmland,farming-messages}.json` | `System.Text.Json` | Copiado na compilação |
| **Mapas Tiled** | JSON TMJ | `src/CCChaos.Game/Data/Maps/*.tmj` | `TiledMapReader` | Copiado na compilação |
| **Texturas 2D** | PNG | `src/CCChaos.Game/Content/Textures/*.png` | MGCB $\to$ `.xnb` | Compilado via pipeline |
| **Áudios e Efeitos** | WAV | `src/CCChaos.Game/Content/Audio/*.wav` | MGCB $\to$ `.xnb` | Compilado via pipeline |
| **Fontes Tipográficas** | TTF | `src/CCChaos.Game/Content/Fonts/*.ttf` | MGCB $\to$ `.xnb` | Compilado via pipeline |

### 12.2 Política Mandatória de Propriedade de Assets (Ownership)
Para evitar vazamentos de memória de GPU (*memory leaks*) ou exceções por acesso a texturas já descartadas, a CCChaos Engine impõe regras rígidas de propriedade:
1. **O `ContentManager` do jogo é o dono:** na demo, `DemoGame.LoadContent()` carrega textura do jogador, atlas de props, fonte e efeitos sonoros. O `ContentManager` global da aplicação descarrega esses recursos quando o `Game` é descartado.
2. **Cenas apenas emprestam referências:** `IScene` recebe referências emprestadas por `PlayerAssets`, `MapAssets` e `PropAssets`. `TileMapRenderer` também empresta o mapa e as texturas; ele não possui nem descarta nada.
3. **Proibição de `Dispose` em assets emprestados:** `IScene.Dispose()` não pode descartar texturas, fontes ou sons recebidos de fora. A demo descarta apenas a textura procedural do marcador, que ela própria criou.
4. **Sem `ContentManager` duplicado:** não crie instâncias locais de `ContentManager` por cena. Reutilizar a instância do jogo evita duplicação de texturas idênticas no driver gráfico e mantém o ciclo de vida previsível.
5. **Sem descarte duplo:** se um objeto recebeu uma referência emprestada, quem a emprestou continua responsável pelo `Dispose`. O `AudioChannel`, por exemplo, possui apenas sua `SoundEffectInstance`; o `SoundEffect` original continua sob o `ContentManager`.
6. **Erro de carregamento é erro de inicialização:** `PlayerAssets`, `PropAssets`, `MapAssets` e `DialogueCatalog` encapsulam falhas de arquivo/JSON em `InvalidDataException` com o caminho e a causa. A demo deixa a exceção propagar por `Game.Run()`; o `Program` a captura no bloco externo e encerra com **código 1**. Apenas falhas de `DemoConfiguration.Load` ou dos argumentos da CLI retornam **código 2**.

Na demo, a divisão concreta é:

| Objeto | Dono | Empresta para |
|---|---|---|
| `Texture2D` do jogador, props e tilesets | `Game.Content` | `PlayerAssets`, `PropAssets`, `MapAssets`, `TileMapRenderer`, cenas |
| `SpriteFont` | `Game.Content` | `DemoDialogue`, `DialogueCatalog` |
| `SoundEffect` de música/efeito | `Game.Content` | `DemoAudio` |
| `SoundEffectInstance` | `AudioChannel` | ninguém |
| `TileMap` e `TileMapRenderer` | `MapAssets` | `DemoScene` |
| Textura procedural do marcador | `DemoScene` | ninguém |

O caminho de conteúdo da demo é `AppContext.BaseDirectory/Content`, definido em `Content.RootDirectory`; os JSONs de `Data/` são copiados para `AppContext.BaseDirectory/Data` e lidos diretamente, fora do MGCB.

### 12.3 Checklist para Adicionar um Asset
1. Coloque binários que o MGCB processa em `Content/` e declare-os em `Content.mgcb`; o caminho lógico é relativo a `Content.RootDirectory`, sem extensão.
2. Coloque dados editáveis (`.json`, `.tmj`) em `Data/` e garanta a cópia para o diretório de saída no `.csproj`.
3. Carregue uma única vez em `LoadContent`, valide dimensões/campos e guarde o asset em um agregador ownership do jogo.
4. Passe referências emprestadas às cenas; nunca chame `Dispose` em textura/fonte/som emprestado.
5. Se a cena criar um recurso próprio (render target, textura procedural), libere-o em `Dispose` e torne a operação idempotente.

---

## Capítulo 13: Interface de Usuário e Diálogos

### 13.1 Filosofia de UI: Leve, Estável e Livre de Widgets Complexos
A engine rejeita middlewares pesados de interface gráfica (baseados em nós de DOM ou árvores complexas de eventos orientadas a objetos com boxing de valores). Para jogos de pixel art, a interface de usuário deve ser tratada como um passe direto de desenho na resolução virtual fixa, com zero alocações por frame em repouso.

### 13.2 Sessão de Diálogo (`DialogueSession`)
O componente `CCChaos.Engine.UI.DialogueSession` controla o avanço de páginas em conversas sem conhecer nada sobre fontes ou renderização:
```csharp
public sealed class DialogueSession
{
    public bool IsOpen { get; }
    public int PageIndex { get; }
    public int PageCount { get; }
    public string? CurrentText { get; }

    public void Open(IReadOnlyList<string> pages);
    public bool Advance();
    public void Close();
}
```
- A conversa recebe uma lista imutável de páginas pré-formatadas.
- O método `Advance()` avança o índice da página atual; ao confirmar a última página, encerra a sessão retornando `false`.
- A substituição inadvertida de um diálogo já aberto é explicitamente rejeitada para manter a coerência da experiência do jogador.

### 13.3 Quebra Analítica de Texto com `TextWrapper`
O maior desafio ao exibir texto em português do Brasil é quebrar as falas corretamente respeitando larguras visuais em pixels e caracteres acentuados especiais (como `ã`, `ç`, `é`, `ô`).

A classe utilitária `CCChaos.Engine.UI.TextWrapper` fornece quebra de texto precisa:
```csharp
IReadOnlyList<string> lines = TextWrapper.Wrap(
    originalText,
    maxWidthInPixels,
    text => font.MeasureString(text).X);
```

#### Recursos de Destaque do `TextWrapper`:
- **Medição Real com a Fonte:** utiliza o delegado de medição (`SpriteFont.MeasureString`) para avaliar palavras inteiras e candidatos compostos, respeitando o avanço e o espaçamento de cada glifo reportados pela fonte. O `SpriteFont` não aplica kerning entre pares; a medição usa apenas os avanços da fonte. O delegado precisa medir a string inteira com a mesma fonte usada no desenho.
- **Normalização de Espaços e Quebras:** converte CR/LF em `\n`, separa parágrafos e colapsa espaços entre palavras. Uma largura máxima não finita ou não positiva é rejeitada.
- **Quebra por Elementos de Texto:** ao quebrar palavras longas que ultrapassam a largura máxima, o wrapper usa `StringInfo.ParseCombiningCharacters`. Isso garante que caracteres acentuados formados por múltiplos pontos de código (marcas combinantes) e pares substitutos (*surrogate pairs*) não sejam fatiados ao meio. Se nem um elemento completo couber na largura, o método lança `ArgumentException`.
- **Sem Normalização NFC:** o `TextWrapper` **não** normaliza Unicode. Quem precisa comparar ou validar texto em forma canônica deve normalizar antes; na demo, `DialogueCatalog.ValidateText` chama `text.Normalize(NormalizationForm.FormC)` antes de medir e quebrar.
- **Alocação Fora do Frame:** a quebra de texto aloca listas e strings e deve rodar no carregamento ou ao preparar conteúdo, nunca a cada frame. Na demo, `DialogueCatalog.Load` quebra as falas uma vez e monta as páginas; `DemoDialogue.Draw` apenas desenha as strings prontas.
- **Limite de Página:** o catálogo da demo agrupa as linhas em páginas conforme `LinesPerPage` e `TextHeight`, e valida que cada página cabe na caixa. O `TextWrapper` sozinho não conhece altura de linha nem páginas.

### 13.4 Renderização da Caixa de Diálogo (`DemoDialogue`)
No projeto do jogo, a classe `DemoDialogue` orquestra a renderização visual da caixa no passe `BeginUi()` do `SpriteRenderer`:
1. Desenha o fundo preenchido da caixa via `renderer.DrawRectangle(bounds, new Color(20, 27, 39))`.
2. Desenha uma moldura de 2 pixels nas bordas superior/inferior e esquerda/direita com `Color.Wheat`; não há textura de moldura.
3. Imprime o nome do interlocutor (*Speaker*) em `Color.Gold` no canto superior esquerdo.
4. Imprime o número da página no canto superior direito (ex.: `"1/3"`), usando `string.Format` com a cultura invariante.
5. Renderiza as linhas de texto da fala atual já preparadas pelo catálogo, em `Color.White`.
6. Apresenta na barra de dicas a instrução de avanço ou encerramento (ex.: `"[E/Enter] Avançar"` ou `"[E/Enter] Fechar"`), em `Color.LightGray`.

A caixa é calculada a partir da resolução interna e da `LineSpacing` da fonte; o construtor rejeita uma configuração em que a caixa não comporte texto. `ValidateEntry` também rejeita cabeçalhos que não caibam em uma linha ou caracteres ausentes na fonte. O desenho não mede nem quebra o corpo do texto; ao avançar de página, o rótulo `"n/total"` é reformatado e pode alocar uma string pequena. O caminho estável de desenho não aloca.

### 13.5 UI de Apresentação e Inventário — Fases 16, 17B, 17C e 17D
A Fase 16 criou a UI de apresentação; o Stage 17B a conectou ao inventário real de farming, o Stage 17C preservou a mesma geometria ao fechar save/load e legado, e o Stage 17D confirmou a sincronização em uma carga de 24 células sem alterar o layout. A engine fornece duas primitivas puras em `CCChaos.Engine.UI`; a demo as utiliza para hotbar, menu modal e tooltip, agora com itens e quantidades reais.

`SlotGridLayout` descreve uma grade linear de slots:
```csharp
var layout = new SlotGridLayout(
    origin: new Point(97, 218),
    slotSize: new Point(22, 22),
    gap: 2,
    columns: 12,
    count: 12);
var selection = new SlotSelection(layout.Count);

// -1 fora da grade, nos gaps ou nas células vazias da última linha.
int slot = layout.HitTest(cursor);
if (slot >= 0)
    selection.Select(slot);

if (selection.HasSelection)
    renderer.DrawRectangle(layout.GetBounds(selection.Index), Color.Wheat);

selection.Move(1, SlotSelectionPolicy.Wrap);
```
- As bordas esquerda/topo são inclusivas e direita/baixo são exclusivas. `Gap` é aplicado entre colunas e linhas e não é clicável.
- `GetBounds`/`TryGetBounds` não acessam índices fora de `[0, Count)`. Uma grade vazia tem `Bounds == Rectangle.Empty` e `Rows == 0`.
- A construção valida tamanho positivo, gap não negativo, colunas positiva, contagem não negativa e overflow de `Rectangle`, falhando imediatamente.
- `HitTest` não aloca e retorna `-1` quando nada é atingido.

`SlotSelection` mantém a seleção linear:
```csharp
var selection = new SlotSelection(12);      // índice 0; contagem zero usa -1
selection.Select(4);                        // true somente se o índice mudou
selection.Move(-1, SlotSelectionPolicy.Wrap); // 4 -> 3; na borda, continua no extremo oposto
selection.Move(1, SlotSelectionPolicy.Clamp); // na borda, permanece no limite
```
Pedidos inválidos preservam a seleção anterior e retornam `false`. O movimento usa aritmética larga para evitar overflow. `Clamp` e `Wrap` pertencem ao chamador; a classe não conhece grade, conteúdo, input ou gráficos.

Na demo, `DemoUiState` é criado por `DemoGame`, pertence ao jogo, é transitório e não entra no save. Ele concentra a geometria, as 12 entradas derivadas do inventário real, a seleção da hotbar (`Wrap`), a seleção do menu (`Clamp`), o hover e o índice do tooltip. `RefreshInventory` só reconstrói as entradas quando a instância do inventário ou `Inventory.Revision` muda; a lista exposta mantém a mesma instância durante o draw. A hotbar sobrevive à troca de área e só volta ao primeiro slot no caminho de load bem-sucedido; o menu reinicia a seleção ao abrir e fecha em qualquer rebuild/load via `CreateScene`. As duas seleções não são compartilhadas.

Na resolução interna 480×270 (consolidada por `DemoHudLayout`):
- Barra de dicas: `(4, 4, 472, 18)` no topo da tela.
- Cabeçalho: `(4, 26, 472, H)` imediatamente abaixo da barra de dicas (`H = 68` compacto; `H = 180` com diagnósticos sob demanda via `F12`).
- Hotbar: 12 slots de 22×22, gap 2, grade de 286×22 em `(97, 240)` e barra de 294×30 em `(93, 236)` (terminando em `y = 266`, margem de 4 px da base).
- Menu: 12 slots de 32×32 em quatro colunas, gap 4 e padding 8, grade de 140×104 em `(170, 83)` e painel de 156×120 em `(162, 75)`.
- `E`/`Esc` alternam o menu e `F10` encerra somente com o gameplay liberado; `1`–`0`/numpad, `-`/`+`, roda do mouse e clique em slot selecionam a hotbar; setas ou `WASD` movem a seleção do menu, que permanece na coluna no eixo vertical e para na borda da linha no eixo horizontal, sem wrap.

`DemoHotbarView`, `DemoMenuView` e `DemoTooltipView` desenham no passe de UI; a geometria pura do tooltip fica em `CCChaos.Engine.UI.TooltipPlacement` (`Calculate`/`CalculateAbove`). Tudo reutiliza o pixel branco, a `SpriteFont` de `Game.Content` e o atlas `Farming` já carregado; não há textura, fonte ou render target criado por frame. O tooltip da hotbar abre acima da barra via `TooltipPlacement.CalculateAbove`, com a borda inferior 4 px acima do topo da barra e clamp às margens da tela; o tooltip do menu usa `TooltipPlacement.Calculate` com offset `(8,8)`, inversão e clamp. Ambos são somente leitura, não participam do hit testing e não consomem cliques.

O foco modal usa `dialogue.IsOpen || menu.IsOpen` e mantém barrado o frame de fechamento do menu. `GameplayInputGate` exige a liberação das ações de gameplay antes de retomar. `TryOpenDialogue` rejeita a abertura com menu ativo. `DemoUiPointer` consome cliques no cabeçalho, barra de dicas e hotbar a partir de `DemoHudLayout`, e no painel do menu via `menuBounds`; com o menu aberto, a hotbar continua visível e consome cliques, mas não muda a seleção; tooltips não consomem nada.

A Fase 16 deixou fora inventário real, itens, equipamento, slots de save, sistema genérico de widgets, escolhas de diálogo, ação de confirmação e ícones texturizados. O Stage 17B acrescentou inventário real de farming, ícones do atlas e quantidades; o Stage 17C passou a persistir/restaurar o inventário com validação e legado; o Stage 17D confirmou hotbar/menu sincronizados durante a carga de 24 células. O lote 1 da Fidelidade 5.0 acrescentou seleção direta por `1`–`0`/numpad, `-`/`+`, roda do mouse e clique em slot, além de `UseTool`/`CheckAction` contextuais. Continuam fora inventário multi-linha/`Tab`, equipamento, slots de save na UI, widgets genéricos, escolhas de diálogo, confirmação e arrastar-e-soltar. A suíte cobre geometria, hit testing, seleção com clamp/wrap, transições do menu, tooltip, bindings, inventário real, persistência, workload, roda/bordas de mouse e consumo de ponteiro.

### 13.6 Limitações Atuais da UI
- Não há sistema genérico de widgets, layout flexível, foco por teclado ou árvore de elementos. A demo tem hotbar, menu modal e tooltip específicos, apoiados em geometria e seleção puras de slots.
- Não há escolhas de diálogo, retratos, efeitos de texto ou histórico.
- O inventário é real, mas limitado a 12 slots de farming em uma linha; não há equipamento, slots de save, confirmação, inventário multi-linha/`Tab` ou arrastar-e-soltar.
- `DialogueSession` é linear: páginas prontas, avanço e fechamento.
- A caixa da demo é específica do jogo e não uma API reutilizável da engine.
- Texto é desenhado com `SpriteFont`; não há rich text, markup ou ajuste de kerning entre glifos/linhas.
- O diálogo não possui controles por mouse; a seleção de alvos do mundo usa a conversão explícita descrita no Capítulo 9.5.

---

## Capítulo 14: Sistema de Áudio

### 14.1 Gerenciamento de Voz com `AudioChannel`
O MonoGame gerencia áudio através de instâncias de som. A engine encapsula esse controle na classe `CCChaos.Engine.Audio.AudioChannel`, que implementa `IDisposable`:

```csharp
public sealed class AudioChannel : IDisposable
{
    public SoundState State { get; }
    public float Volume { get; set; }
    public bool IsDisposed { get; }

    public AudioChannel(SoundEffect sound, bool looped, float volume);
    public void Play();
    public void Pause();
    public void Resume();
    public void Stop();
    public void Dispose();
}
```
- **Controle de Ciclo de Vida Próprio:** cria e gerencia uma única `SoundEffectInstance`. O asset original `SoundEffect` permanece sob propriedade do chamador/`ContentManager`.
- **Validação de Volume:** exige valores finitos entre `0.0f` (silêncio) e `1.0f` (volume máximo), tanto no construtor quanto no setter.
- **Reprodução:** `Play()` para e reinicia a instância; `Pause()` só pausa se estiver tocando; `Resume()` só retoma se estiver pausada; `Stop()` para. Após `Dispose`, `IsDisposed` continua acessível; `State`, `Volume`, `Play`, `Pause`, `Resume` e `Stop` lançam `ObjectDisposedException`.
- **Sem Pooling Implícito:** cada canal representa uma voz clara; a sobreposição de múltiplos efeitos exige canais dedicados ou gerenciadores no nível do jogo.

### 14.2 Orquestração no Jogo: `DemoAudio`
No projeto consumidor, a classe `DemoAudio` agrupa a trilha sonora principal em loop e o efeito de interação:
- `DemoAudio.Load` carrega `Audio/Music` e `Audio/Interact` via `ContentManager` e cria dois `AudioChannel`.
- `SetActive(bool)` pausa a música e para o efeito quando a janela perde foco; ao voltar, retoma a música ou a inicia se estava parada.
- `PlayInteraction()` só toca o efeito se o áudio estiver ativo.
- `Apply(DemoAudioSettings)` valida e aplica volumes/mute; é usado após carregar um save para evitar um som breve com o volume antigo.
- As teclas `F6` (música), `F7` (efeitos) e `F8` (mudo) alteram o estado; os volumes sobem em passos de 0,1 e voltam a zero depois de 1,0.
- O estado encapsulado é `DemoAudioSettings(MusicVolume, EffectsVolume, Muted)`; o modo mudo zera o volume dos canais, mas preserva os valores armazenados.

### 14.3 Tolerância a Falhas de Hardware de Áudio
Um dos erros comuns em plataformas Linux e contêineres de CI/CD é a ausência de drivers de som (servidores ALSA ou PipeWire ausentes ou desconectados).

`DemoAudio.Load` implementa resiliência específica para ausência de hardware:
```csharp
catch (Exception exception) when (IsMissingHardware(exception))
{
    interaction?.Dispose();
    music?.Dispose();
    Console.Error.WriteLine($"Áudio indisponível; execução silenciosa: {exception.Message}");
    return new DemoAudio(settings, music: null, interaction: null);
}
```
`IsMissingHardware` percorre a árvore de exceções procurando `Microsoft.Xna.Framework.Audio.NoAudioHardwareException`. Se o hardware estiver ausente, o jogo inicializa em modo silencioso e `IsAvailable` retorna `false`; a UI mostra o estado indisponível. Outras falhas — arquivo ausente, conteúdo inválido, erro de driver não reconhecido — são propagadas e tratadas como erro de inicialização. O fallback não transforma qualquer exceção em silêncio.

### 14.4 Pausa Automática por Foco
Quando a janela do jogo perde o foco (`Game.IsActive == false`), `DemoGame.Update` chama `DemoAudio.SetActive(false)`:
- A música de fundo é pausada.
- O efeito de interação em reprodução é interrompido.
- Ao recuperar o foco, `SetActive(true)` retoma a música pausada ou inicia a música se ela estava parada; o efeito não é religado automaticamente.

### 14.5 Limitações Atuais do Áudio
- Apenas dois canais nomeados na demo; não há mixer, buses, categorias, atenuação por distância ou áudio posicional.
- Não há pool de efeitos nem limite de vozes; cada `AudioChannel` é uma instância dedicada.
- O volume é linear por canal; não há normalização de loudness.
- O fallback cobre apenas `NoAudioHardwareException`; não há troca de backend.
- O áudio é síncrono do ponto de vista do jogo (`SoundEffectInstance`); não há streaming de música longa.

---

## Capítulo 15: Persistência: Sistema de Save e Load

### 15.1 Resolução de Caminhos com `IStorageLocation`
Para manter a engine independente de plataforma, `JsonSaveStore<T>` não escolhe diretórios: ele recebe um `IStorageLocation` com um caminho **absoluto**.
```csharp
public interface IStorageLocation
{
    string DirectoryPath { get; }
}
```
`DesktopStorageLocation` **não faz parte da engine**: é uma classe interna do jogo (`src/CCChaos.Game/Persistence/DesktopStorageLocation.cs`). Ela resolve o diretório padrão a partir de `Environment.SpecialFolder.LocalApplicationData`:
- **Linux:** `~/.local/share/CCChaos/Demo/`
- **Windows:** `%LOCALAPPDATA%\CCChaos\Demo\`

O construtor aceita um diretório explícito, usado pela opção `--save-directory`. Nesse caso, `Program` exige um caminho absoluto; `JsonSaveStore` repete a validação e lança `ArgumentException` se o caminho não for absoluto. Um caminho relativo não é aceito.

O `JsonSaveStore` cria o diretório do slot no momento de salvar, mas **não** cria diretórios ao carregar. Carregar um slot ausente retorna `SaveLoadStatus.Missing` sem alterar o disco.

### 15.2 Publicação Atômica com `JsonSaveStore<T>`
A persistência de progresso utiliza `CCChaos.Engine.Persistence.JsonSaveStore<T>`:

```csharp
var store = new JsonSaveStore<DemoSaveData>(
    storageLocation,
    fileName: "save.json",
    version: 1,
    maxFileBytes: 1024 * 1024); // limite de 1 MiB
```

O construtor rejeita diretório relativo, nome de arquivo com diretórios/caracteres inválidos, versão não positiva e limite não positivo.

#### Invariantes de Persistência:
1. **Envelope Versionado Estrito:** o arquivo gravado tem a estrutura `{"version": 1, "data": { ... }}`. A leitura exige exatamente um campo `version` inteiro e exatamente um campo `data`; qualquer outro campo no envelope é rejeitado.
2. **Rejeição de Campos Desconhecidos:** a desserialização de `data` usa `JsonUnmappedMemberHandling.Disallow` e `AllowDuplicateProperties = false`. Campos espúrios, duplicados ou de tipo errado invalidam o save em vez de carregar dados parciais.
3. **Publicação Atômica no Filesystem Local:**
   ```mermaid
   sequenceDiagram
       participant Store as JsonSaveStore
       participant Tmp as Arquivo temporário (.save.json.&lt;guid&gt;.tmp)
       participant Disk as Arquivo publicado (save.json)

       Store->>Tmp: 1. Criar arquivo temporário exclusivo no mesmo diretório
       Store->>Tmp: 2. Serializar JSON UTF-8
       Store->>Tmp: 3. Verificar o limite de tamanho
       Store->>Tmp: 4. Flush síncrono (flushToDisk: true)
       Store->>Tmp: 5. Fechar o descritor
       Store->>Disk: 6. File.Move(overwrite: true)
       Note over Disk: O arquivo anterior só é substituído depois<br/>que o novo conteúdo foi fechado
   ```
   Se a gravação falhar antes da publicação, o temporário é removido no `finally` e o `save.json` anterior permanece intacto. Se a falha ocorrer no próprio `File.Move`, o comportamento é o do sistema de arquivos.
   **Limite da garantia:** a operação é atômica para o filesystem local, mas **não garante durabilidade contra queda de energia ou desligamento abrupto**, pois o diretório não é sincronizado. Também não há limpeza de temporários órfãos deixados por outras execuções.
4. **Limite Físico de Tamanho:** leituras e gravações acima de `maxFileBytes` falham (`Invalid` na leitura; `SaveWriteResult(false, ...)` na gravação) antes de publicar o arquivo.
5. **Leitura sem Efeitos Colaterais:** `Load` não cria diretórios nem altera arquivos. Ele distingue `Loaded`, `Missing`, `Invalid`, `UnsupportedVersion` e `IoError`.
6. **Falha Esperada Não Derruba a Sessão:** a demo valida o conteúdo e mostra a notificação correspondente; um save inválido não substitui a cena atual.

### 15.3 Estrutura de Save do Jogo (`DemoSaveData`)
O snapshot de save consolidado do jogo contempla tanto a entidade do jogador quanto o estado mutável de todas as áreas:

```csharp
internal sealed record DemoSaveData
{
    public required string AreaId { get; init; }
    public required EntityState Player { get; init; }
    public required DemoNpc.State[] Npcs { get; init; }
    public required DemoAudioSettings Audio { get; init; }
    public AreaSaveData[]? Areas { get; init; } = [];
    public SimulationClockState WorldTime { get; init; }
    public int CalendarVersion { get; init; }
    public FarmingStateSaveData? Farming { get; init; }
}
```

`WorldTime` guarda `WorldTicks`, o resto racional e a taxa; `CalendarVersion=1` é o contrato atual e `0` representa o tempo contínuo legado. `Farming` é opcional para saves antigos, mas um objeto presente e malformado é rejeitado. O envelope do `JsonSaveStore` continua na versão 1; `CalendarVersion` é uma versão interna do contrato de calendário e não muda o envelope.

O método `DemoSaveData.Validate` executa uma bateria de verificações antes de autorizar a restauração:
- A área ativa precisa existir nos mapas registrados.
- O jogador precisa ter o ID `"player"`, posição finita e AABB não bloqueada pelo mapa estático; também não pode estar sobre um portal.
- A quantidade e os IDs dos NPCs precisam corresponder exatamente aos NPCs autorados da área; cada posição precisa estar desbloqueada e o contador de interações não pode ser negativo.
- Cada área em `Areas` precisa ter ID único e existente; cada objeto precisa ter ID único, definição conhecida, coordenadas dentro do mapa e pegada sem sobreposição com terreno sólido ou com outro objeto salvo.
- Objetos da área ativa não podem sobrepor a posição salva do jogador.
- Para `CalendarVersion=1`, o horário precisa estar na janela jogável, `Farming` precisa existir e `LastProcessedDay` não pode estar à frente do dia do relógio.
- Se qualquer inconsistência for detectada, `LoadSavedScene` mostra a notificação de save inválido e mantém a sessão atual; a exceção não escapa para derrubar o jogo.

`MigrateCalendar` roda uma única vez no load para saves `CalendarVersion=0`: limita o horário intradiário ao último instante jogável do mesmo dia, preserva o dia e o dia processado pelo farming e limita os cursores temporais de área ao novo instante. A operação é idempotente. Save legado sem farming continua versão 0 e tolerante, mas o horário também é limitado para não produzir um 26:10 jogável.

`EntityState` contém apenas `Id`, `X` e `Y` — não guarda definição, textura, animação ou direção. Ao restaurar, `DemoCharacter` volta à pose `idleDown` e `FacingDirection = (0, 1)`; timers e progresso de animação são transitórios.

### 15.4 Fluxo de Save e Load na Demo
- **Salvar (`F5`):** só é permitido quando não há diálogo aberto, transição de área pendente ou stress check em andamento. A cena captura jogador, NPCs, áudio e todas as áreas com objetos; `Validate` roda antes de `Save`; o resultado aparece na notificação.
- **Fim de dia:** sono e colapso usam o mesmo fluxo não reentrante. O candidato de agricultura é preparado sobre uma cópia restaurada, o DTO é capturado no spawn de despertar e no próximo dia, a validação roda antes da escrita e somente após o sucesso o relógio/agricultura/cena são publicados. Falha de escrita mantém o estado vivo e o último arquivo íntegro; o retry não duplica crescimento.
- **Carregar (`F9`):** lê o slot; se `Loaded`, migra o calendário e valida antes de limpar o `WorldState`, restaurar as áreas, selecionar o mapa da área salva, pedir uma nova cena com o estado capturado, aplicar o áudio e notificar. Se o save estiver ausente, inválido, de versão incompatível ou com erro de I/O, a cena atual continua ativa.
- **Inicialização:** fora dos modos de stress/perfil, `LoadContent` tenta carregar o save automaticamente; se não existir, começa uma nova partida em Primavera 1, Ano 1, 06:00. Um save inválido no início gera notificação, mas o jogo abre com a cena inicial.
- **Isolamento de testes:** `--save-directory <absoluto>` troca o slot; é assim que o smoke e os ciclos de cena evitam tocar no save do usuário.
- **Formato:** JSON UTF-8 indentado, com nomes de propriedades em camelCase e envelope `version`/`data`.

### 15.5 Versionamento e Compatibilidade
- A versão do envelope é **1**. A Fase 11 adicionou `Areas` como campo opcional, mantendo a versão 1; saves anteriores sem `Areas` continuam carregando e são tratados como mundo sem objetos colocados. O Lote 2 adicionou `CalendarVersion`, também sem bump do envelope.
- `CalendarVersion=0` (ausente) é migrado uma única vez para `1` quando há farming; o horário contínuo é limitado ao último instante jogável do mesmo dia. A migração não reescreve o arquivo até um save explícito ou a transição de fim de dia.
- Não há migração automática entre versões do envelope. Se o schema mudar de forma incompatível, incremente `version`; saves antigos retornarão `UnsupportedVersion` e serão preservados no disco.
- O schema do jogo é estrito: renomear ou remover um campo obrigatório invalida saves antigos. Campos novos precisam ser opcionais ou acompanhados de migração explícita.
- A ordem dos objetos no array não é um contrato; a restauração usa IDs e coordenadas.

### 15.6 Limitações Atuais da Persistência
- **Um slot por diretório**, com nome fixo `save.json` na demo; não há seleção de slots, backups rotativos ou histórico.
- **Síncrona:** `Save` e `Load` bloqueiam a thread; são adequados a um save pequeno fora do caminho por frame, não a arquivos grandes ou rede.
- **Sem checksum, assinatura ou criptografia:** o envelope e o schema detectam muitos erros, mas não adulteração maliciosa.
- **Sem garantia contra queda de energia:** a publicação é atômica no filesystem local, mas a durabilidade depende do sistema operacional e do hardware.
- **Limite padrão de 1 MiB** por slot na demo.
- **Somente estado explicitamente capturado:** a engine não serializa cenas, texturas, animações, input ou estado de UI. O jogo define o que entra no DTO.
- **Sem autosave:** a demo salva apenas por `F5` (ou pelo fluxo que o jogo implementar).

---

## Capítulo 16: Construindo Gameplay: Mecânicas no Estilo Stardew Valley

> **Status:** **parcialmente implementado no jogo**. A engine oferece as primitivas descritas nos capítulos anteriores e continua **sem** API de farming, mineração, combate, crafting ou agenda de NPCs. Os Stages 17B/17C/17D implementaram farming e inventário de 12 slots em `CCChaos.Game.Farming`, persistidos no save da demo, com compatibilidade legada, limites, reconciliação de áreas inativas e carga de 24 células. O lote 4 implementou no Game a agenda simples, o roster lógico e a travessia de NPCs, sem mover essa política para a engine. As demais mecânicas deste capítulo permanecem conceituais.

### 16.1 A Fronteira do Gameplay
A regra prática é: se o conceito precisa de regras de jogo para existir, ele pertence ao jogo; se é uma primitiva espacial, de renderização, input, cena ou persistência, pode pertencer à engine.

| Necessidade | A engine fornece | O jogo implementa |
|---|---|---|
| Plantar e colher | `AreaWorldState`, `DynamicObstacleGrid`, mapas, sprites, save | Tipos de cultura, estágios, tempo de crescimento, regras de solo/estação, inventário |
| Minerar | Colisão, objetos persistentes, profundidade | Dureza, ferramentas, drops, energia, geração de minas |
| Combater | `Entity`, `InteractionQuery`, animação, colisão de cenário | Vida, dano, invulnerabilidade, IA, hitboxes de ataque, morte |
| Inventário | Primitivas de UI de slots e save genérico | Slots, pilhas, capacidade, transferência; a demo implementa 12 slots de farming |
| Crafting | Nada específico | Receitas, estações, validação de ingredientes |
| NPCs com rotina | `Entity`, mapas, diálogo, `WorldState`, `GridPathfinder` | Horários, agenda, relações, condições; a demo implementa agenda simples, roster e travessia |
| Progressão de mundo | `WorldState` | Flags, desbloqueios, reputação, economia |

A engine não deve aprender nomes como `Crop`, `Sword` ou `Quest`. `SimulationClock` fornece tempo monotônico, mas calendário e regras de progressão continuam no jogo. A navegação em grade 1×1 existe como primitiva da engine; extensões como navmesh, A*, custo por terreno ou pegadas maiores devem ser propostas com contrato e testes próprios, não escondidas dentro de uma classe de gameplay.

### 16.2 Três Camadas de Estado
Um erro comum é colocar tudo na cena. A cena é descartável; o progresso não é. A demo já separa três camadas:

1. **Dados autorados e imutáveis:** `.tmj`, `props.json`, `dialogue.json`, `player-animation.json`. Não mudam em runtime e não entram no save.
2. **Estado de sessão ownership do host:** `WorldState`, configuração, assets, input e, no seu jogo, inventário, relógio, flags e progressão.
3. **Estado visual/transitório da cena:** posição interpolada, animação atual, seleção, timers de resposta, textura procedural. É recriado ao entrar na área.

```text
GameSession (host, sobrevive a transições)
├── WorldState              // engine: objetos persistentes por área
├── PlayerProgress          // jogo: inventário, energia, dinheiro, flags
├── SimulationClock         // engine: clock de sessão; o host controla avanço/pausa
└── CurrentScene            // descartável: visuais, animação, seleção
```

Se um dado precisa sobreviver a uma transição de área sem save, ele não pode morar em um campo de `DemoScene`/sua cena. Coloque-o no host e passe uma referência ou um snapshot para a cena.

`SimulationClock` vive no host da sessão, mas sua primitiva fica em `CCChaos.Engine.Simulation`. Ele usa `long` ticks de 100 ns e razão inteira com resto acumulado; `DemoGame` avança o clock com o `ElapsedGameTime` do update que também atualiza a cena. O diálogo, o menu e o prompt de sono pausam o mundo sem pausar UI ou desenho. `SimulationScheduler` oferece callbacks one-shot runtime com ordem determinística; callbacks não são salvos. O save v1 inclui o snapshot do clock, a versão do calendário, a agricultura e o último limite temporal processado por área.

Desde o Lote 2, o calendário é derivado do mesmo clock: zero = Primavera 1, Ano 1, 06:00; o dia absoluto é `WorldTicks / 24h`; a janela jogável termina em 26:00 e o despertar ocorre no próximo múltiplo de 24 h. `GameCalendar`, `GameDate` e `DayTransitionPlanner` são puros e ficam no Game. Não crie um segundo clock nem contadores independentes de estação/ano.

### 16.3 Ordem de Atualização Recomendada
A demo segue uma ordem explícita que evita ações residuais e transições no meio do frame:

```text
1. Poll do input (uma vez)
2. Foco/janela/áudio global
3. Gate modal (GameplayInputGate)
4. UI modal (diálogo, menu ou prompt de sono) — se aberta
5. Load (F9), quando permitido
6. Ações de gameplay e pedidos de troca de cena/área
7. Fim de dia (sono/colapso): bloqueia, prepara candidato, valida, grava e publica
8. SceneManager.Update (aplica a transição pendente e atualiza a cena ativa)
9. Save (F5), depois da atualização da cena
10. Notificações e diagnóstico
11. Draw (passes Background → World → Foreground → UI)
```

Adapte a ordem ao seu jogo, mas mantenha estas invariantes:
- O input é amostrado **uma vez** por update; não chame `Poll` no meio da lógica.
- A UI modal é processada antes do mundo e o gate bloqueia o frame de fechamento.
- `RequestChange` só registra a troca; ela é aplicada no início do próximo `SceneManager.Update`, que pode ser o mesmo update do host. O despertar descarta qualquer troca pendente com `DiscardPendingChange` e prevalece.
- O fim de dia não muta a sessão viva antes da gravação; a agricultura é preparada em cópia e o relógio/cena só são publicados após o save validado.
- Eventos do scheduler vencidos durante o sono são descartados por `DiscardDue`; eventos do próximo dia não são descartados.
- O load é processado antes de `SceneManager.Update`; o save roda depois e é bloqueado quando há diálogo aberto ou transição de área pendente. Não presuma que o load esteja livre de uma transição pendente deixada por callback de cena.
- O desenho não altera estado de gameplay.

### 16.4 Padrão de Ação sobre o Mundo
Colocar/remover um objeto é o exemplo mais completo de ação de gameplay já implementado na demo. O padrão é: **validar tudo → mutar o estado autoritativo → atualizar colisão → atualizar visual → notificar**.

```csharp
// Exemplo conceitual baseado no fluxo real de DemoScene.TryPlaceObject.
// `player`, `grid`, `areaState` e `propAssets` são dependências do jogo.
Point targetTile = GetTileInFront(player);
PropAssets.PropDefinition definition = propAssets.Get("tree");
Point footprint = new Point(
    (int)(definition.FootprintSize.X / tileSize),
    (int)(definition.FootprintSize.Y / tileSize));

// 1. Limites, terreno base e ocupação dinâmica.
if (!grid.CanPlace(targetTile, footprint)) return false;

// 2. Regras do jogo: não prender o jogador, NPCs, portais ou spawns.
if (OverlapsPlayerOrNpc(targetTile, footprint)) return false;
if (OverlapsTransitionOrSpawn(targetTile, footprint)) return false;

// 3. Estado autoritativo primeiro.
if (!areaState.TryAdd("tree", targetTile, out PlacedObjectState? placed)) return false;

// 4. Colisão e visual imediatamente depois.
grid.AddObstacle(targetTile, footprint);
AddToDrawBuffer(placed!);
return true;
```

A ordem importa: se você atualizar o visual antes do estado e a validação falhar no meio, o jogador vê um objeto que não existe. Se atualizar a colisão antes do estado, pode bloquear uma célula sem registro persistente. A demo valida **antes** de qualquer mutação e usa o retorno de `TryAdd` como confirmação.

Para remover:

```csharp
// Exemplo conceitual: apenas objetos de runtime são removíveis.
if (!areaState.TryRemoveAt(targetTile, out PlacedObjectState? removed)) return false;

PropAssets.PropDefinition definition = propAssets.Get(removed!.DefinitionId);
Point footprint = GetFootprintInTiles(definition);
grid.RemoveObstacle(targetTile, footprint);
RemoveFromDrawBuffer(removed.Id);
```

Props autorados no `.tmj` **não** são removíveis na Fase 11: o footprint deles está na camada estática `Obstacles`, indistinguível de uma parede. A remoção deferida é uma decisão de arquitetura (D037), não uma falha acidental. Se o seu jogo precisar derrubar árvores autoradas, será necessário um modelo de autoria/propriedade de camada — planejado, não existente.

### 16.5 Exemplo Histórico Conceitual: Cultivo
O código abaixo é **pseudocódigo histórico** da fase de planejamento. Ele não usa nenhuma API de farming da engine e foi superado pela implementação real descrita em 16.6; permanece como exemplo de organização possível para outras mecânicas.

```csharp
// Jogo, não engine.
internal sealed record CropDefinition(
    string Id,
    string SeedItemId,
    string HarvestItemId,
    TimeSpan GrowthTime);

internal sealed record CropState(
    string Id,
    string DefinitionId,
    Point Tile,
    TimeSpan PlantedAt);

internal sealed class FarmingSystem
{
    private readonly AreaWorldState _world;
    private readonly IReadOnlyDictionary<string, CropDefinition> _definitions;
    private readonly List<CropState> _crops = new();

    public bool TryPlant(Point tile, string seedItemId, TimeSpan now)
    {
        // O jogo decide solo, estação, ferramenta e posse da semente.
        if (!_world.ContainsAt(tile)) return false; // exemplo: exige um "soil" colocado
        if (!_definitions.TryGetValue(seedItemId, out CropDefinition? definition)) return false;

        _crops.Add(new CropState($"crop.{tile.X}.{tile.Y}", definition.Id, tile, now));
        return true;
    }

    public IReadOnlyList<CropState> GetReady(TimeSpan now) =>
        _crops.FindAll(crop => now - crop.PlantedAt >= _definitions[crop.DefinitionId].GrowthTime);
}
```

O que o exemplo histórico não resolvia: definições em JSON, validação de solo/região, estágios visuais, colisão, save das culturas, ferramenta de colheita, drops e UI. Os Stages 17B/17C/17D implementaram esses pontos no jogo, conforme 16.6.

### 16.6 Farming Implementado nos Stages 17B, 17C e 17D
O farming real é game-owned em `CCChaos.Game.Farming`; a engine continua sem conhecer `Crop`, `Seed` ou `Inventory`. A implementação usa as primitivas existentes de `SimulationClock`, `TargetResolver`, `GameplayInputGate`, cenas, renderização ordenada e `JsonSaveStore`.

**Conteúdo e domínio puro.** `Data/items.json`, `crops.json`, `farmland.json` e `farming-messages.json` são carregados por `FarmingAssets` e validados no startup e por `--validate-content`. `ItemCatalog`, `CropCatalog` e `FarmlandCatalog` rejeitam IDs/frames/referências inválidos; `Inventory` tem 12 slots com pilha, remoção transacional e `Revision`; `FarmTileState`/`CropState` são imutáveis; `FarmingActions` contém till/water/plant/harvest; `FarmingState` guarda células por área, avança dias de forma monotônica e captura/restaura o DTO.

```csharp
// Jogo, não engine.
FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages);
FarmingActionResult result = session.UseTool("farm", 12, 20, FarmingItemIds.Hoe);
if (result.Succeeded)
    state.SetTile("farm", 12, 20, result.Tile, crops, farmland);
```

**Sessão e input.** `DemoGame` é dono de uma única `FarmingSession`, preservada nas trocas de área. Desde a Fidelidade 5.0, `UseTool` resolve o item selecionado — enxada prepara, regador rega e semente planta — e `CheckAction` prioriza um NPC e, sem NPC, colhe um cultivo maduro. Mouse usa o alvo do cursor (`GetCursorTarget`) e teclado usa o tile à frente (`GetDirectionalTarget`); a cena só aceita ações dentro de uma região autorada. Alvo ocupado por entidade/objeto colocado retorna `Blocked`; ferramenta/semente incompatível retorna `SelectTool`/`SelectSeed`; fora do farmland retorna `NotFarmland`. A mutação só ocorre após sucesso da transação pura. Não há tecla de salto manual de dia: dormir na cama da casa da fazenda ou o colapso às 2h encerram o dia pela transição única do Lote 2. O tempo normal continua na taxa `600/7` (dez minutos por sete segundos reais). O esquema anterior `G`/`H`/`N` e o desvio da Fase 17 permanecem históricos em D066; D068 registra o modelo contextual atual e D069 registra calendário/sono.

**Dias e crescimento.** O dia é ancorado às 6h e tem `864000000000` ticks simulados, definido em `farmland.json`; a janela jogável cobre 20 h e o despertar ocorre no próximo múltiplo de 24 h. `DayTransitionPlanner.PrepareFarming` restaura uma cópia da sessão viva e chama `FarmingSession.AdvanceToDay` até o dia do despertar. Desde o 17C, o salto é reconciliado em uma única passagem por célula, aplica no máximo um passo de crescimento por rega, consome a rega e processa todas as áreas persistidas, inclusive inativas. `LastProcessedDay` impede repetir o mesmo limite. O dia do plantio não conta antecipadamente; solo seco não cresce nem mata. O Cultivo A (`[1,1,2]`) tem colheita única; o Cultivo B (`[1,2,1]`, `regrowDays: 2`) volta a amadurecer. As definições de cultura declaram `seasons` (`spring`/`summer`/`fall` nos cultivos atuais); na virada externa para estação não suportada a planta vira `IsDead=true`, o fertilizante do tile é removido e a picareta remove a planta morta antes de resetar o solo vazio. Cultura madura sobrevive se a estação seguinte for permitida, e a estufa protegida preserva planta e fertilizante.

**Renderização.** `FarmingVisuals` escolhe solo seco/regado e frames de fase/regrowth. Solo é desenhado antes dos objetos; cultivos entram na mesma ordenação por pés/ID/sequência de personagens e props, com ID estável `farm:x,y`. O atlas `Farming` é emprestado do `ContentManager` e não há alocação por frame no caminho estável.

**Save.** `DemoSaveData.Farming` é opcional e embutido no envelope v1; `null` representa save legado, enquanto um objeto presente e malformado é rejeitado. `DemoSaveData.CalendarVersion` atual é 1; o load migra uma vez saves versão 0 limitando o horário ao mesmo dia. `FarmingSession.RestoreForWorldDay` cria a sessão no dia corrente para legado, concede o inventário inicial uma única vez, aplica limites atrasados e rejeita estado à frente do mundo. O DTO é validado antes de substituir a sessão; falhas preservam sessão e arquivo. O 17C mantém os limites de 12 slots, 32 áreas, 4.096 células e 1 MiB, e valida props sobre farmland também no save. Naquele lote, a suíte tinha **684 testes** em Debug e Release; o 17B foi verificado com 620, o 17C acrescentou as fixtures A–H, o 17D acrescentou a carga de 24 células, o lote 1 acrescentou controles/mouse, o lote 2 acrescentou calendário, sono/colapso, candidato noturno, migração e descarte de cena/scheduler, e o lote 3 acrescentou metadados de camada/tile, semântica de terreno, região farmável e referência de diálogo de prop.

**Carga e desempenho.** `FarmingWorkloadTests` planta 12 células de cada cultivo nas 24 células de `courtyard.garden`, rega e avança quatro dias, colhe, verifica o regrowth do Cultivo B, atualiza a UI e faz round-trip de save. Em Debug, quatro limites de dia custaram 5,46 ms e a captura/restauração, 19,57 ms, com guarda de 5 s. A carga de runtime com save isolado cruzou o limite de dia e manteve 0 bytes de alocação no draw. O perfil padrão de 1800 frames passou na terceira tentativa, após duas falhas iniciais sob throttling próximo de 1 FPS, com 1.824 updates / 1.800 frames, 0 bytes de draw e 59,8 FPS.

### 16.6.1 Recursos Conversíveis (18A/18B/18C/18D)
O 18A criou o domínio Game-owned de recursos destrutíveis; o 18B conectou machado/picareta ao `UseTool`, aplicou dano e transições `intact`→`stump`→`removed` e adicionou o recorte visual mínimo do toco; o 18C adicionou recompensa determinística no inventário real, recusa atômica por capacidade e persistência do estágio/HP/colisão no save principal; o 18D consolidou o caminho de produção e a transação de sono/colapso. A autoria fica em `Data/resources.json`, emitido por `scripts/art/generate_farm_map.py` a partir das mesmas listas que geram `Farm.tmj`.

**Formato e invariantes.**
- `types` declara `id`, `displayName`, `intactHits`, `stumpHits`, `toolItemId`, `intactReward` e `stumpReward`; `stumpHits: 0` remove direto do intacto. A ferramenta precisa existir em `items.json` e ser da categoria `tool`; a recompensa precisa ser item existente, empilhável e compatível com o estágio.
- Valores autorados: árvore intacta→toco = 12 wood; toco→removida = 5 wood; pedra intacta→removida = 1 stone. Golpe intermediário e ferramenta errada não rendem material.
- `instances` declara `id` estável, `areaId`, `typeId`, `visual` (camada `depthMode=feet`, retângulo e `stumpRows`) e `blockingCells`. `stumpRows` deve ser coerente com `stumpHits`; em tipo com toco, as células de bloqueio precisam ficar na linha inferior visível.
- Cada camada visual pertence a uma única instância; o footprint é subconjunto do retângulo visual e não pode compartilhar célula com outro recurso.
- Células convertidas **não podem** permanecer em `Obstacles`. O mapa estático preserva apenas colisão permanente; a colisão inicial do recurso é reidratada em runtime.
- A camada `Tree_*`/`Rock_*` continua sendo a única representação visual. Não crie sprite paralelo nem camada por estágio.

**Uso no runtime.**
```csharp
// Game-owned; a Engine só fornece DynamicObstacleGrid e DepthElement.
ResourceSession session = ResourceSession.CreateStarting(catalog);
var grid = new DynamicObstacleGrid(area.Map);
var hydrator = new ResourceCollisionHydrator(grid);
hydrator.Apply(session, area.Id);

session.TryGetAt(area.Id, tileX, tileY, out ResourceState? resource);
ResourceHitOutcome outcome = session.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe,
    reward => inventory.CanAdd(reward.ItemId, reward.Quantity, items));
if (outcome.Reward is ResourceRewardDefinition reward)
    inventory.Add(reward.ItemId, reward.Quantity, items);
hydrator.Apply(session, area.Id); // reaplica só quando Version/área mudam
```

`DemoGame` é dono da sessão, que sobrevive às trocas de área; cada cena tem seu próprio hidratador. `DemoScene.ExecuteToolAction` consulta o recurso bloqueante antes do farmland; em mudança de estágio, reaplica a colisão, invalida a navegação de NPCs e reconstrói a faixa estática do draw. O hidratador remove somente a contribuição que adicionou, e `DynamicObstacleGrid` continua compondo com `TileMap.IsSolid`, então uma cerca ou água nunca é liberada pela remoção de um recurso. A recompensa é adicionada ao mesmo `Inventory` vivo, nunca a uma cópia publicada depois.

**Desenho e ferramenta.** `ApplyHit(id, selectedItemId)` devolve `WrongTool` sem mutar quando o item selecionado não é o autorado. O desenho por profundidade usa uma linha mínima local: intacto desenha todas as células, toco desenha apenas as `stumpRows` inferiores e removido não desenha a camada. Os ícones `axe`/`pickaxe` usam os frames 24/25 do atlas `Farming.png` 128×64; `wood`/`stone` usam 26/27, com `maxStack=99`. O inventário inicial inclui as duas ferramentas e continua sem os materiais.

**Capacidade e atomicidade.** `DemoScene` pré-valida a recompensa inteira com `Inventory.CanAdd` antes do golpe conclusivo. `InventoryFull` preserva HP, estágio, `Version`, colisão e itens e mostra `"Inventário cheio."` pela barra existente; doze slots ocupados com espaço em pilha compatível não são inventário cheio. A consulta não modifica o inventário, e só o resultado de transição publica a recompensa.

**Validação e save.** `ResourceValidator` é compartilhado por `DemoGame.LoadContent` e `--validate-content`, recebe o `ItemCatalog` e rejeita área/camada ausente, bounds divergentes, footprint estático, sobreposição de recursos, farmland, prop, spawn, portal, corredor de NPC, ferramenta ausente/não-tool e recompensa inválida. `DemoSaveData.Resources` é opcional e aditivo: lista esparsa de `areaId`, `instanceId` estável, `stage` e `remainingHits`; ausência é o estado autoral inicial. `ResourceSession.Restore` valida o snapshot inteiro antes de publicar. O envelope do save continua v1, `CalendarVersion=1`, escrita atômica e limite de 1 MiB.

**Legado.** Saves sem `resources` restauram as 18 instâncias intactas. Inventários legados sem axe/pickaxe recebem uma reconciliação única em slots vazios, nunca sobrescrevendo itens; se não couber, `ToolReconciliationPending` persiste e é consumido apenas por um evento real de capacidade (plantar a última semente), não por reload/polling.

**Integração 18D.** `ResourceActionExecutor` é a execução única chamada por `DemoScene.ExecuteToolAction`; ele recebe o alvo já resolvido, pré-valida a recompensa inteira, aplica o golpe e, em transição, reaplica o hidratador, invalida a navegação e reconstrói o draw. `DayTransitionRunner` é a transação compartilhada chamada por `DemoGame` no sono voluntário e no colapso: prepara o candidato de farming/clock/NPCs, captura recursos e inventário, valida, cria a cena de destino, grava e só então publica. Falha de validação/escrita não publica e preserva o estado vivo; o retry avança exatamente um dia. A cena candidata é descartada quando a gravação falha.

**Limites do 18D.** A suíte passou a **1020 testes** em Debug e Release, 0 falhas/0 skips; `--validate-content` retornou 0 erros/0 avisos nas três formas; smoke, perfil Release e 1000 ciclos de cena encerraram com código 0 e sem crescimento de recursos de cena. Os testes não instanciam `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`; exercitam as mesmas classes de produção. Não há drop físico, RNG, regeneração, profissão, energia/XP, crafting, ferramenta melhorada nem UI nova. A inspeção manual de golpes, ícones/tooltips, inventário cheio, F5/F9, sono, troca de área e reinício continua pendente, assim como aparência, input físico, áudio, Windows e Android; o perfil não mede destruição de recursos na Fazenda. O 18D termina aqui; a Fase 19 não foi iniciada.

### 16.7 Inventário, Combate e Crafting
Padrões que costumam funcionar:
- **Inventário como dados puros:** `ItemStack { ItemId, Quantity }` e uma lista de slots; valide IDs contra um catálogo carregado no startup. Não guarde `Texture2D` no inventário.
- **Fundação de combate 19A (`CCChaos.Engine.Combat` + `CCChaos.Game.Combat`):** a Engine fornece `HealthState`/`DamageResult`, `CombatBox`/`CombatGeometry.FrontalBox`, `AttackTimeline` (fases semiabertas movidas pelo `elapsed` do `Update`) e `HitQuery` (deduplicação por ID por golpe). O jogo define `ItemCategory.Weapon`/`WeaponDefinition` (`starterSword` no frame 28 de `Farming.png`), `CombatActionExecutor` (direção travada por ponteiro/facing, linha de visão em `ICollisionSource`, cancelamento em troca de item/`Exit`), `TrainingDummy` transitório e `CombatAtlas` (`Textures/Combat.png`). O 19B acrescentou `ImpactReceiver`/`RecoilMotion` na Engine, o gel `arena.green_gel.01` (24 HP, defesa 1, perseguição/preparação/investida/recuperação), `PlayerCombatState` (100 HP, invulnerabilidade pós-dano, recuo e guarda via `CheckAction`), ataque a múltiplos alvos por ID, a Arena registrada e retorno seguro após derrota. O 19C acrescentou `ArenaVisit`, snapshot de combate no save, resgate com 10 HP e a oferta contextual da espada em saves legados.
- **Crafting como função pura:** `CanCraft(recipe, inventory)` e `Craft(recipe, inventory)`; mantenha a transação no jogo e valide antes de remover ingredientes.
- **Relógio e agenda:** se o seu jogo precisa de tempo de simulação, mantenha um `TimeSpan`/contador no host. Não use `DateTime.Now` para lógica de gameplay: quebra determinismo e saves.
- **Eventos:** não há event bus na engine. Prefira chamadas explícitas e uma ordem de update documentada; se adicionar eventos, eles pertencem ao jogo.

### 16.8 Persistência de Gameplay
Para salvar uma mecânica nova:
1. Adicione um DTO serializável ao save do jogo (nunca `Entity`, `Texture2D`, `Scene` ou delegate).
2. Mantenha o campo novo **opcional** ou incremente a versão do envelope.
3. Valide IDs, limites, referências e invariantes antes de aplicar.
4. Restaure o estado no host antes de construir a cena.
5. Adicione um teste de round-trip e um caso de save inválido.
6. Não confie na ordem de arrays/dicionários; use IDs estáveis.

A engine fornece o envelope e a publicação atômica, mas não sabe o que é uma cultura ou um baú. A validação semântica é sempre do jogo.

### 16.9 Checklist de uma Nova Mecânica
- [ ] O estado é do host, não de uma cena descartável?
- [ ] As definições são dados imutáveis carregados e validados no startup?
- [ ] A ação valida tudo antes de mutar estado, colisão ou visual?
- [ ] A ordem de update está documentada e não depende de ordem de dicionário?
- [ ] O save guarda apenas IDs, números e flags — não recursos gráficos?
- [ ] A mecânica tem teste puro (sem `Game`/device) para as regras principais?
- [ ] A UI mostra feedback claro de sucesso/falha?
- [ ] O comportamento foi exercitado com smoke/perfil quando altera o caminho por frame?

### 16.10 Terreno Autorado e Interação de Mapa — Fidelidade 5.0 Lote 3
O mapa Tiled pode expressar capacidades de terreno sem transformar o parser em um sistema de gameplay. A camada de terreno é declarada com a propriedade de camada `layerRole: "terrain"`; deve haver exatamente uma. Cada tile do tileset embutido declara `terrain` (string), `farmable` (bool, padrão `false`) e `diggable` (bool, padrão `false`). `solid` continua sendo a colisão estática da Engine.

```json
{
  "name": "Ground",
  "type": "tilelayer",
  "properties": [
    { "name": "layerRole", "type": "string", "value": "terrain" }
  ]
}
```

```json
{
  "id": 0,
  "properties": [
    { "name": "terrain", "type": "string", "value": "grass" },
    { "name": "farmable", "type": "bool", "value": true },
    { "name": "diggable", "type": "bool", "value": true }
  ]
}
```

Regras práticas:
- `farmable` é uma capacidade do **tipo de tile**. A localização ainda decide: no jogo atual, a célula precisa pertencer a `courtyard.garden`. Um tile de grama fora da região não é plantável.
- `diggable` é metadado de capacidade e não autoriza plantio. No gameplay atual, a enxada continua restrita à região `courtyard.garden` e a células `farmable`; um caminho de terra pode ser `diggable` sem ser `farmable`, mas a enxada não atua nele enquanto a área não for ampliada.
- Célula sólida nunca é cultivável. `TerrainSemantics.IsFarmable` combina a propriedade autorada com a ausência de colisão estática.
- Ausência de `farmable`/`diggable` é válida e assume `false` em um mapa que declare a camada de terreno. `layerRole` e `terrain` em célula não vazia são obrigatórios; um mapa legado sem esses campos é rejeitado.
- `farmable: true` exige `diggable: true`; a validação rejeita a combinação invertida.
- Não interprete `Passable` como uma flag universal. Use `TileCollision`/`ICollisionSource` para movimento e as regras do sistema para ocupação.

Runtime e validação usam a mesma leitura (`TerrainSemantics` + `TileMap.GetTileProperties`). Para adicionar uma interação contextual, prefira um prop com `checkDialogueId` e dialogue definido em `Data/dialogue.json`:

```json
{
  "name": "gardenSign",
  "type": "prop",
  "x": 304,
  "y": 240,
  "width": 16,
  "height": 16,
  "properties": [
    { "name": "entityId", "type": "string", "value": "sign.courtyard" },
    { "name": "propId", "type": "string", "value": "sign" },
    { "name": "checkDialogueId", "type": "string", "value": "courtyard.gardenSign" }
  ]
}
```

O footprint do prop precisa coincidir com `Data/props.json` e ser sólido no mapa; a interação usa o `CheckAction` existente e o diálogo é validado contra o catálogo. Para uma passagem de área, use um objeto `transition` com `targetMap` e `targetSpawn`. Por padrão ele é de contato; se a passagem depender de ação explícita (como as portas externas de entrada da casa e da estufa), declare `requiresInteraction=true` e mantenha a região no vão real, porque o `CheckAction` a resolve via `TransitionInteraction.Find` sem disparo automático. Não crie reflexão, scripts ou nomes de método arbitrários para ações de mapa.

A região de farming, o estado persistente de solo/cultivos, o calendário, o sono e o save não são alterados por esse metadado. `--validate-content` confere camada de terreno, propriedades, regiões de farmland e `checkDialogueId`; execute-o após editar mapas ou props.

### 16.11 Oclusão Condicional por Camada Autorada — Fidelidade 5.0 Lote 5B
Uma camada Tiled original pode alternar entre frente e trás dos atores sem virar um objeto runtime. Para isso, declare `renderLayer: "world"` e `depthMode: "feet"`:

```json
{
  "name": "GardenHedge",
  "type": "tilelayer",
  "properties": [
    { "name": "renderLayer", "type": "string", "value": "world" },
    { "name": "depthMode", "type": "string", "value": "feet" }
  ]
}
```

Regras práticas:
- A camada inteira é uma unidade visual. O `FeetY` é a base da linha mais baixa com célula; o `Id` é `depth:<nome>`. Não divida copa/parede/telhado em partes que possam intercalar com o mesmo ator.
- `feet` exige `renderLayer: "world"`, não pode ser a camada de terreno, precisa de nome único e ao menos uma célula. `flat` é o padrão e mantém o desenho plano.
- `TileMapRenderer.DrawLayer` pula a camada; `DemoScene` a insere em `_staticDrawOrder` e desenha as células com `DrawTileCell` no passe `World`. Não desenhe a mesma camada no passe fixo.
- O culling usa o retângulo visual completo; a base pode sair da viewport sem sumir a copa.
- O primeiro plano permanente (`Foreground`) continua fora da lista ordenada e cobre o ator em qualquer Y.
- A convenção é só de renderização: não altera colisão, `solid`, `terrain`, `farmable`, `diggable`, portais, spawns, farming, agenda ou save. GIDs flipados continuam fora do subset.
- `--validate-content` e o runtime compartilham `MapAssets.Definition.Read`; mapas sem `depthMode` continuam válidos.

Exemplo atual: `Farm.tmj` tem `FarmTreeWestA` em `(1..3, 12..15)` como uma unidade de profundidade; a base usa o pé da linha inferior e a copa pode ser ocultada pelo foreground quando houver sobreposição.

### 16.12 Escala Independente da Interface — Fidelidade 5.0 Lote 5C

A UI pode ser ampliada ou reduzida sem tocar no mundo. Configure `uiScalePercent` em `Data/settings.json`:

```json
{
  "worldZoomPercent": 100,
  "uiScalePercent": 150
}
```

- Valores válidos: inteiros de **75 a 150 em passos de 5**; ausência equivale a **100**. Tipo errado, `null`, overflow, fora da faixa ou fora do passo falham com `JsonException`.
- `uiScalePercent` e `worldZoomPercent` são independentes. O primeiro muda somente HUD, hotbar, menu, tooltip, diálogo, calendário e prompt de sono; o segundo muda somente a câmera/mundo.
- A resolução interna continua **480×270**. A UI lógica mede 640×360 em 75%, 480×270 em 100%, 384×216 em 125% e 320×180 em 150%.
- O passe de UI usa `SpriteRenderer.BeginUi(scale)`. A conversão do ponteiro é `janela → interno → lógico`; não converta o cursor diretamente com a câmera para hit testing de UI.
- Em 150%, a hotbar mantém 12 slots e o menu 4×3. O menu compacta slot/gap/padding para não cobrir a hotbar; a barra de dicas trunca com `...`; o cabeçalho pode omitir áudio e reduzir diagnósticos.
- Com o menu aberto, clique em `−`/`+` no rodapé “Escala da interface” para ajustar 5 pontos por clique. Os botões ficam desabilitados em 75/150; não há wrap nem repetição por botão mantido. O clique é consumido pelo menu e a nova geometria só vale no update seguinte.
- A mudança feita no menu é **somente de sessão**: `settings.json` e `save.json` não são reescritos. `F2` continua alternando apenas `integer`/`fit`; não há atalho global para a escala da UI.
- Não crie segunda câmera, segundo renderer, `UiManager` ou render target adicional para escalar a UI. Use `UiScaleTransform` para a matemática e mantenha uma única geometria lógica compartilhada por desenho e hit testing. O único `RenderTarget2D` do renderer pode ser dimensionado ao raster do destino (D091); `BeginUi(scale)` compõe a escala da UI com `DestinationScale`, e `UiRasterSnap.SnapDrawScale` evita aplicar a escala duas vezes em sprites posicionais. Em 75% de UI, a rasterização no destino preserva glifos e ícones; a exceção é a janela mínima 480×270 em `Integer` 1×, cuja escala efetiva 0,75 ainda minifica por nearest.

### 16.13 Colapso, pedras, toco e cama — Fase 27

Para encerrar o dia por sono ou colapso de energia, não chame o runner diretamente no
update de gameplay: use `DemoGame.RequestDayTransition(...)` e deixe
`UpdateDayTransitionFade` avançar o `ScreenFade` da Engine. O runner só roda com a tela
preta; sucesso e falha fazem fade-in, e uma falha de colapso mantém o retry. Desenhe o
overlay preto no passe de UI com `HudLayout.LogicalSize`; não crie outro renderer nem
outro relógio. Se a energia colapsar no mesmo update da virada para 26:00, o runner
usa `PlanCollapse`; não rearme `energyCollapse` para um horário não jogável, pois
`PlanEnergyCollapse` lança e o retry vira um fade-loop sem transição.

Com `--dev-tools`, o snapshot de rewind é opcional no colapso obrigatório: falha de
captura/validação (por exemplo, energia ≤ -15 rejeitada por `EnergySaveData.Capture`)
não bloqueia a transição; o status do painel registra rewind indisponível após a
publicação. O sono voluntário e o avanço explícito do painel continuam exigindo
snapshot válido e são bloqueados quando ele falha. Não relaxe `EnergySaveData` para
acomodar o snapshot: o estado vivo colapsado é convertido pelo runner na energia de
despertar do candidato.

A cama é identificada por `BedInteraction`/`bed.farmhouse`. O helper exige proximidade
da footprint e linha de visão, com fallback para o `SleepPoint`; a confirmação usa o
modal existente. A linha de visão deve mirar o ponto exterior da footprint, nunca o
centro sólido da cama. Não abra o sono durante `ToolActionState.IsActive`.

Pedras comuns usam `ResourcePresentation.Divisor` 2 e destinos 8x8 sobre a célula
sólida; mantenha `BlockingCells`, IDs e loot. O toco usa a linha absoluta
`TileY + VisibleMinimumRow`: nunca compare a linha local do toco com `cell.Row`
absoluto.

Para ferramenta em recurso, use `ResourceTargeting.TryGet` com o tile e o facing
travados. Ele aceita o alvo exato e, se necessário, as duas células perpendiculares ao
facing, somente para o `ToolItemId` correto. Não amplie o eixo frontal: o alcance de um
tile continua igual, e `BlockingCells` permanece a única autoridade de colisão e save.
Consulte `ScreenFadeTests`, `ResourcePresentationTests`, `ResourceTargetingTests`,
`BedInteractionTests` e `ResourceGameplayIntegrationTests`.

### 16.14 Energia e cadência de ferramentas — Fase 27

A energia é um recurso Game-owned, não um valor de HUD. `PlayerEnergyState` guarda
`CurrentEnergy` fracionário, `MaximumEnergy` (270/270 no novo jogo) e `IsExhausted`.
Use `Spend` somente no impacto confirmado, `Restore` para consumíveis futuros (sem
limpar a exaustão) e `ApplyNewDay` depois de uma transição de sono validada. O valor
pode ficar negativo; `CurrentEnergy <= -15` pede a transição canônica de colapso.
`EnergySaveData` é opcional no envelope v1: ausência significa save legado 270/270/não
exausto; não persista `≤ -15`, pois o dia já terminou. O HUD é desenhado no passe de UI,
nunca pela câmera, e usa `DemoHudLayout.PlayerEnergyBounds`; o tooltip reserva a união
com `PlayerHealthBounds`. A energia é uma barra vertical original de 12×72 no canto
inferior direito (moldura em bisel, placa `E`, marfim vazio e preenchimento verde/amarelo/vermelho
de baixo para cima, sem texto numérico em repouso); a vida fica à esquerda em 12×54 com placa `H`,
bases alinhadas e gap de 2 px. Em escalas altas, as barras sobem para acima da hotbar
quando colidiriam com ela. Diálogo, menu, prompt de sono e painel de desenvolvedor
ocultam ambas; preserve os limiares de `PlayerEnergyState` e o feedback de dano/guarda.
Ao pairar o ponteiro sobre uma barra visível, `DemoHudLayout.HitTestPlayerMeters` e
`DemoPlayerMeterTooltipView.Draw` mostram `atual/máximo` sem caixa à esquerda das
barras (energia clara, vida salmão), via `GetPlayerMeterTooltipBounds`; a vida só
responde quando `ShowPlayerHealth` está ativo. Não mova essa leitura para o hit testing
de UI nem para a câmera, e mantenha-a oculta com os modais; consulte também
`DemoPlayerMeterTooltipTests`.

Para ferramentas, inicie `ToolActionState` com o item, facing e tile travados e avance
a linha de tempo uma vez por update de gameplay. O impacto chega no máximo uma vez na
janela ativa; revalide o alvo nesse momento, aplique a mutação e só então debite a
energia. Não enfileire ações dentro da timeline ativa nem reinicie o golpe no mesmo
update; para repetição contínua use `ToolUseHold`: após um impacto repetível em alvo
ainda danificável (árvore/recurso com múltiplos golpes), o próximo golpe só começa
depois da conclusão da timeline e enquanto `UseTool` continuar pressionado. Mouse exige
ponteiro não consumido, layout atual e alvo de cursor; teclado usa o alvo direcional.
Soltar, trocar o item, cancelar, abrir modal ou perder foco desarma; impacto
concluído/removido, falha, muda, semente, rega, sprinkler e árvore frutífera não
repetem. Um clique/tecla isolado continua um único golpe. Não use `Draw`/relógio do
calendário para medir a animação. Pesos atuais: machado/picareta/enxada 475 ms; regador 675 ms;
sementes 300 ms; a exaustão multiplica preparação e recuperação por 1,5. Custos:
machado/picareta 2 no sucesso e 1 na falha resolvida; enxada 2; regador 2 somente em
rega efetiva; sementes, espada e item vazio 0. A espada permanece no caminho de combate
separado. Consulte `PlayerEnergyStateTests`, `ToolActionStateTests`,
`DemoSaveDataTests`, `DayTransitionTransactionTests` e `DemoHudLayoutTests` antes de
alterar esses contratos.

### 16.15 Agricultura avançada — Fase 28

Use `CropQualityPolicy.Select(nível, qualidadeDoFertilizante, roll)` como única
autoridade da qualidade; o roll deve vir de `FarmingQualityRandom` para ser determinístico
por área/tile/dia/fase. Nunca arredonde as probabilidades intermediárias nem mova a
decisão para o plantio. `InventorySlot.Quality` integra a identidade do stack: qualquer
novo caminho que copie slots precisa preservar a qualidade, e o save legado sem o campo
restaura `Normal`. A hotbar e o menu do jogador desenham `FarmingIconAtlas` para itens
com `iconFrame`; o tooltip continua mostrando a qualidade como texto.

Para fertilizar, chame `FarmingSession.ApplyFertilizer(area, x, y, itemId)`. A validação
de solo, janela de emergência, duplicidade e inventário acontece antes do consumo.
`FarmTileState.FertilizerId` é persistido e sobrevive à colheita; na virada sazonal
externa ele é removido do tile que morre ou fica vazio, e a estufa protegida o preserva.
O crescimento usa `FarmingGrowth.EffectivePhaseDays`: o orçamento é derivado do total
base e distribuído em ordem, no máximo três passagens e no mínimo um dia por fase; não
recalcule sobre dias restantes nem reduza regrowth. A retenção usa
`FarmingGrowth.RetainsWater` e não cria água em tile seco.

Aspersores são `PlacedObjectState` com IDs de `SprinklerCatalog`. A irrigação diária é
aplicada por `SprinklerIrrigation.Apply` dentro do `DayTransitionRunner`, depois de
`PrepareFarming` e antes da chuva; não crie um segundo update nem irrigue o tile do
aspersor. A cobertura é geométrica e idempotente. No mundo, os três aspersores usam os
quadros 28–30 do `FarmingIconAtlas` provisório.

Árvores frutíferas e estufa têm domínio em `Gameplay/Farming/FruitTrees` e
`Gameplay/Farming/Greenhouse`, com DTOs de save próprios. As árvores estão ligadas à
`DemoScene` (plantio, coleta e remoção), usam o `FruitTreeAtlas` provisório (8 espécies
× 4 estágios, 32×48) e o save global. Na estufa, `DemoScene.TryPlantFruitTree` aplica
`GreenhouseRules.CanPlantFruitTree` (18 slots periféricos) e `allowEdgeOverhang` na
coleção; a regra externa padrão continua rejeitando borda. A estufa exterior ocupa 7×6
tiles (112×96 px) em `Farm.tmj` nas colunas `x36..42`, linhas `y6..11`, a oeste da
casa com um campo aberto entre ambas (separação central de 43,5 tiles, próxima do mapa
padrão de Stardew Valley), com camada `FarmGreenhouse` de 42 tiles (`FeetY=192`) e
obstáculos correspondentes (`farm.tree.37` foi deslocada para `x57..59,y7..10`, com
bloqueio em `(58,10)`, para liberar o local); o mapa interno real é `Content/Maps/Greenhouse.tmj` (20×16,
interior cultivável 12×10 em `(4,3)`, com grama, moldura de piso/parede de madeira e
bordas externas vazias, sem os antigos tiles de pedra). As portas bidirecionais exigem ação explícita
`CheckAction` (`requiresInteraction=true`): `toGreenhouse` em `(39,11)` 16×16 para
`greenhouse/start` e `toFarm` em `(9..10,14)` 32×16 para `farm/greenhouseDoor`
(spawn `greenhouseDoor` em `(39,14)`), sem entrada/saída por contato. O gate técnico
`GreenhouseRules.CanEnterInterior` continua centralizado e é consultado pelo portal,
pela troca de cena por F3 e por `DemoScene.PlantSeed`; `GreenhouseState.Default` nasce
`Restored`, `FromLegacySave()` restaura e `FromNormalPlaySave()` promove qualquer save
normal (inclusive `Unrestored` persistido) a `Restored`, restando `CreateUnrestored()` e
`FromSaveData()` como fixtures técnicas explícitas. O botão `Desbloquear estufa
(sandbox)` segue disponível de forma idempotente no painel `--dev-tools`. A
recarga de água pelo ponto da estufa continua pendente. Na virada sazonal externa,
cultura incompatível ou pronta para colher morre e o fertilizante expira; cultura
multiestação em crescimento mantém progresso e fertilizante, solo externo vazio perde o
fertilizante e a estufa preserva ambos até reset explícito do solo. O plantio de árvores
foi validado em 8 slots periféricos não sobrepostos; o centro da estufa permanece
`NOT VERIFIED` e não foi criada regra global de 18 árvores (os 18 slots nominais têm
espaçamento 2 e footprints 3×3 imaturos que se sobrepõem). A arte autoral final, os
ícones e as posições centrais permanecem `BLOCKED_OWNER_ASSET`/`NOT VERIFIED`, e a
revisão visual/manual do proprietário é `OWNER_VISUAL_REVIEW = NOT VERIFIED`. O modo
opt-in `--phase28-capture` gera 15 PNGs de runtime em diretório novo/vazio com save
temporário isolado, anotações e fixtures documentadas em
`artifacts/phase28-owner-review/README.md`, incluindo o cenário 7
`07-greenhouse-accessible-farm.png` (`Default` restaurado, estufa à esquerda da casa,
porta por `CheckAction`); ele não substitui a revisão visual. Consulte `CropQualityPolicyTests`,
`CropQualityInventoryTests`, `FertilizerDomainTests`, `SprinklerDomainTests`,
`FruitTreeDomainTests`, `FruitTreeCollectionDomainTests`, `GreenhouseDomainTests` e
`GreenhouseMapTests`.

Ajuste de teste da Fase 28 e ajuste da estufa (18/12/2026): o baú saiu de
`Farmhouse.tmj` para `Farm.tmj` no tile `(84,12)` (célula sólida em `Obstacles`),
mantendo `chest.farmhouse`/`farmhouse.chest`. `Phase28TestChest.Populate` semeia 28
pilhas determinísticas (9 fertilizantes ×15, 3 aspersores ×3, 8 mudas ×5, 8 frutas ×5)
em `DemoGame.InitializeChests`, chamado apenas na criação de mundo novo;
`RestoreLoadedData` restaura o `ChestStore` salvo e não reaplica a semente. As portas da
casa (`toFarmhouse` 32×16 na linha 12, reduzida de 32×32, e `toFarm` 32×16 no vão) e as
portas da estufa (`toGreenhouse` em `(76,11)` 16×16 e `toFarm` em `(9..10,14)` 32×16)
têm `requiresInteraction=true`; `MapAssets.OptionalBool` valida o booleano e
`TransitionInteraction.Find` só aceita jogador/região ou tile alvo/região. A estufa fica
em `x73..79,y6..11` a oeste da casa, `GreenhouseState.Default` e `FromNormalPlaySave`
carregam `Restored` e `Unrestored` permanece fixture técnica de
`CreateUnrestored()`/`FromSaveData()`. `TransitionInteractionTests`, `GreenhouseDomainTests`,
`FarmMapTests`, `GreenhouseMapTests` e o teste de semente em `ChestTests` cobrem o
ajuste; `FarmMapTests` e `ContentStructureTests` foram atualizados. O plano completo de
testes (automatizado, smoke, sandbox e checklist manual) está em
`docs/phases/28/PHASE28_TEST_PLAN.md`; execução manual, sandbox e inspeção visual
permanecem `NOT VERIFIED` e arte, `BLOCKED_OWNER_ASSET`.

Nota de atualização (28/12/2026): as saídas internas `toFarm` da casa e da estufa
passaram a `requiresInteraction=false` e saem automaticamente por contato; as entradas
externas `toFarmhouse`/`toGreenhouse` seguem interativas por `CheckAction`. A casa também
foi compactada para 12×11 na revisão `phase32-1`: a saída `toFarm` da casa está em
`(3..4,9)` (32×16), e não mais na linha 20. O contrato vigente está em §7.5 e §7.8; o
histórico acima permanece como registro da Fase 28.

Nota de atualização (29/12/2026): a estufa foi deslocada para `x36..42,y6..11`, a oeste
da casa com um campo aberto entre ambas; o portal `toGreenhouse` passou a `(39,11)` 16×16
e o spawn `greenhouseDoor` a `(39,14)` (px `624,224`), com `farm.tree.37` em
`x57..59,y7..10` (bloqueio `(58,10)`) e o local anterior `x73..79,y6..11` liberado. O
restante do registro histórico da Fase 28 permanece.

Nota de atualização (29/12/2026): em `Greenhouse.tmj`, as 154 células de `Ground` com o
antigo contorno de terra/pedra (`gid 13`, `dirtPath`) e as 66 células de `Obstacles` com
o anel de pedra (`gid 33`, `stone`) viraram espaço vazio (`gid 0`). Permanecem apenas a
grama farmável (120 células, `gid 1`), o piso de madeira (46, `gid 65`) e as paredes de
madeira sólidas (46, `gid 80`), com o vão da porta em `(9..10,13)` e o portal `toFarm` em
`(9..10,14)`; o mapa interno e o portal não mudaram.

### 16.16 Economia base — Fase 29, Lote C

Use `EconomyPricing.Load(items)` para carregar `Content/Data/economy.json` (schema estrito
camelCase, 40 itens de produção, saldo inicial 500 e limite `int.MaxValue`) ou
`EconomyPricing.ReadDocument(stream)` em testes. `GetBuyPrice(itemId, progressionPercent)`
aplica `base × buyPricePercent × progressão` com truncamento e piso 1 por etapa;
`GetSellPrice(category, itemId, quality, progressionPercent)` aplica
`base × qualidade × categoria × sell × progressão` na mesma regra sequencial, aceitando
qualidade não `Normal` somente em `ItemCategory.Produce`. Preços ausentes lançam
`InvalidDataException`; parâmetros fora do contrato, `ArgumentOutOfRangeException`.
`EconomyContentValidator` compara preços e catálogo e é chamado pelo `ContentValidator`.

`Wallet.Create(pricing)` nasce com o saldo inicial; `Wallet.Restore(data.Wallet, pricing)`
aceita `null` legado (mesmo saldo inicial) e valida cadeia, âncora, limites e preços.
`TryApply(delta, reason, out Wallet? next)` devolve nova instância imutável, revisão
incremental e até 64 lançamentos mais recentes, recusando delta zero, motivo inválido,
excesso de limite ou revisão saturada. Persista via `CaptureState()` em
`DemoSaveData.Wallet` (opcional; `"wallet": null` explícito é inválido).

Para trocar com atomicidade, use `EconomyTrading.PrepareBuy`/`PrepareSell` e chame
`EconomyTradePlan.Commit(out Wallet? wallet)`; `TryBuy`/`TrySell` encapsulam preparo e
commit. A compra debita `"buy"`, soma pilhas e exige quantidade 1/ausência de item para
`UsesSingleSlot`; a venda credita `"sell"` e preserva qualidade/restos. O plano confere a
revisão do inventário, publica uma única vez e falhas (inclusive `StaleState`,
`InsufficientGold`, `InsufficientItems`, `InsufficientSpace` e `GoldLimitExceeded`) não
mutam inventário nem carteira. Em transições de dia, inclua `Wallet` em
`DayTransitionContext`; `DemoGame` restaura o candidato após publicar. A UI de ouro,
lojas, comprador, comerciante itinerante e os contratos completos da Fase 29 estão nas
seções 16.18 e 16.19; não crie sistemas de fases posteriores sem autorização.

### 16.17 Remessa e pagamento diário — Fase 29, Lote D

`ShippingBin.Create(catalog)` cria uma lista ordenada de envios sem grade ou limite fixo e mantém um grupo recuperável correspondente ao último item/qualidade enviado (`RetrievableCount`). `ShippingBin.Restore(data, catalog, pricing)` valida itens conhecidos/vendáveis, qualidade somente em `ItemCategory.Produce`, quantidade e a homogeneidade do sufixo recuperável. Saves do primeiro Lote D com `Slots` (36 posições) são migrados para `Items` em ordem de índice; saves D095 sem `RetrievableCount` inferem o sufixo final homogêneo como recuperável (ou 0 se vazios). `Capture()` grava `Items` e `RetrievableCount` sempre, inclusive 0. `ShippingSession.Ship(index, single)` envia uma unidade ou a pilha inteira; envios do mesmo item/qualidade do grupo atual o acumulam, e um item diferente abre novo grupo recuperável e bloqueia os anteriores. `RetrieveLast()` devolve o grupo agregado inteiro, somente se couber no inventário, e zera o contador sem tornar recuperáveis os envios antigos; `HasUnretrievableItems` informa quando restam pendentes bloqueados. `ShippingBin.SellAll(bin, wallet, pricing, catalog, day)` permanece sem mutar as origens: agrega todos os envios (inclusive bloqueados) por item/qualidade, calcula `EconomyPricing.GetSellPrice`, usa `Int128`, recusa overflow/limite de ouro, credita `Wallet.TryApply(total, "shipping", out next)` e devolve caixa vazia (count 0) e resumo (`Day = day`). Caixa vazia preserva a carteira e não cria resumo. DTOs validam estrutura, contagem, totais, duplicidades, itens e qualidade.

`DemoSaveData.ShippingBin` e `ShippingSummary` permanecem opcionais no envelope v1; ausência restaura caixa vazia/resumo ausente e null explícito é inválido. `DayTransitionRunner` vende a lista no candidato antes de validar/gravar/publicar, atualiza carteira e caixa somente após save bem-sucedido e mantém pagamento sem duplicação em falha/retry. `DemoGame` captura/restaura ambos; o resumo modal pagina 9 linhas sem limite fixo de 36. Dispensar limpa apenas a memória, então recarregar antes de novo save reexibe o resumo sem pagar novamente.

`ChestSession` permanece responsável apenas pelo baú e usa `ContainerTransaction`. `ShippingSession` é Game-owned, sem cursor de troca: clique esquerdo numa entrada envia sua pilha, clique direito uma unidade; a única posição de remessa clicável devolve o grupo agregado do último item/qualidade se couber no inventário e exibe a quantidade acumulada, com tooltips/avisos para envios antigos irrecuperáveis. `DrawMenuItem` aceita quantidades acima de `ItemCatalog.MaximumStack` sem estourar `MenuNumbers`. `MapAssets.Definition.Read` lê `shippingBinId` e rejeita conflito com `containerId` e IDs duplicados; `DemoScene` despacha baú/remessa via `TryOpenContainer`. A caixa usa o recorte próprio 32×32 de `Props.png` (footprint 32×16, offset `(0,-16)`); lojas, comprador, comerciante itinerante, HUD de ouro e UI comercial foram adicionados nas seções 16.18 e 16.19; remessa por NPC e profissões continuam fora deste lote.

---

### 16.18 Comércio, lojas e comerciante itinerante — Fase 29

`CommerceCatalog.Load(items, pricing)` lê `Content/Data/commerce.json` (schema estrito
camelCase); `ReadDocument(Stream)`, `Parse(string)` e
`Create(CommerceDocument, items, pricing)` permitem testes e conteúdo legado.
`CommerceDefinition` declara `Id`, `Name`, `Kind` (`Building`, `Npc`, `Service`,
`Itinerant`), `MapId`, `PointId`, `Schedule`, `ClosedDays`, `ClosedSeasons`, `ClosedYears`,
`RequiresFlag`, `Offers` (`CommerceOfferDefinition`: item, estoque, regra de estoque,
limite por transação e percentual de preço), `Accepts`
(`CommerceAcceptDefinition`: categorias/itens, percentual e limite) e, para o itinerante,
`ItinerantPool`, `OfferCount`, `VisitDays` e faixa de percentuais. `CommerceScheduleWindow`
usa `[StartMinute, EndMinute)` e suporta janelas que cruzam a meia-noite.
`EvaluateAvailability(definition, state, worldTicks)` devolve `Open` ou
`ClosedDay`/`ClosedSeason`/`ClosedYear`/`ClosedSchedule`/`Locked`; `worldTicks < 0` é
`ClosedSchedule`, dias fechados usam `day % 7`, sábado/domingo sazonais são do calendário
e `RequiresFlag` exige `state.HasFlag`. O itinerante só abre em `VisitDays` (padrão
`day % 7` 4 e 6, sexta e domingo). `ValidateBindings` exige que cada comércio aponte um
prop/NPC/tile autorado com o mesmo `commerceId` e que todo `commerceId` autorado tenha
definição; `ValidateDocument` valida catálogo, preços, itens e qualidades.

`CommerceState.Create(catalog, currentDay)`/`Restore(data, catalog, pricing, items,
currentDay)` (imutável, revisão incremental, `Capture`/`ValidateSaveStructure`) guarda
estoque por oferta, consumo, flags e a oferta itinerante. `Restock(catalog, day)` é
idempotente por `LastRestockDay`; oferta com estoque `-1` é infinita.
`EnsureItinerantOffer(catalog, items, pricing, seed, worldTicks)` deduz o dia de
`worldTicks`, sorteia de forma determinística com `DeterministicRandom` (SplitMix64;
semente mistura seed global, dia e hash estável de `commerceId`), embaralha o pool e
escolhe `OfferCount` itens com percentual entre 120 e 300% sobre o preço de compra;
persiste item, estoque, preço e limite. Exemplos com seed `0xC0FFEE29`: dia 4
`cherrySapling` 377, `sprinklerBasic` 222, `fertilizerQualityBasic` 73; dia 6
`fertilizerSpeedBasic` 57, `apricotSapling` 284, `cropBSeed` 36; dia 11 `stone` 33,
`cherrySapling` 720, `cropBSeed` 44. `RemainingShopStock` devolve `-1` para infinito;
`TryConsumeOffer` desconta estoque de forma atômica.

`CommerceService.PrepareBuy(catalog, items, pricing, commerceId, itemId, quantity,
worldTicks, inventory, wallet, state, idempotencyKey = null)` e
`PrepareSell(..., itemId, quantity, quality, worldTicks, inventory, wallet, state,
idempotencyKey = null)` devolvem `CommerceResult` (`Failure`, `UnitPrice`, `TotalPrice`,
`RemainingStock`) sem mutar estado. `TryBuy`/`TrySell` chamam `Commit` do plano; o plano
revalida identidades e revisões de inventário, carteira e estado e devolve `StaleState`
sem efeito parcial. `CommerceFailure` cobre `UnknownCommerce`, `ClosedDay`,
`ClosedSeason`, `ClosedYear`, `ClosedSchedule`, `Locked`, `InvalidItem`, `NotOffered`,
`NotAccepted`, `InvalidQuantity`, `InvalidQuality`, `LimitExceeded`, `OutOfStock`,
`InsufficientGold`, `InsufficientItems`, `InsufficientSpace`, `GoldLimitExceeded`,
`AlreadyOwned`, `Duplicate`, `InvalidState` e `StaleState`. Compra exige oferta, estoque,
limite e um slot disponível (itens sem pilha usam quantidade 1), desconta ouro e
consome oferta; venda direta exige aceitação por item/categoria, qualidade compatível e
quantidade disponível. As chaves padrão de idempotência são
`commerce-buy:{commerceId}:{itemId}:{worldTicks}:{inventory.Revision}:{state.Revision}`
e `commerce-sell:{commerceId}:{itemId}:{quality}:{worldTicks}:{inventory.Revision}:{state.Revision}`.

O catálogo real tem três comércios: `farm.store` (Armazém da Fazenda, `rack.farm` na
Fazenda, 06:00–18:00, fechado domingo; `cropASeed` estoque 12/máx. 5, `cropBSeed`
8/5, `fertilizerQualityBasic` 6/3, `fertilizerSpeedBasic` 4/2, `sprinklerBasic` 2/1
e `wood` infinito/máx. 10; aceita as categorias `produce`, `fish`, `algae` e `treasure` mais os itens `wood`/`stone`/`slime` a 100%, máx. 99);
`farm.buyer` (Vizinho, NPC `farm.neighbor`, 06:00–20:00, nas mesmas categorias/itens);
`farm.itinerant` (NPC na Fazenda `farm.itinerant` em `(48,18)`, 08:00–20:00,
sexta/domingo, pool de 10 itens, 3 ofertas, estoque 2, uma unidade por transação, preços
120–300%; a mesa `table.farmhouse` da casa ficou decorativa, sem comércio; não declara
`accepts` e por isso rejeita vendas). A UI abre o comércio
por `CheckAction` no prop/NPC; desde 29/12/2026 o salão comercial segue o layout do
Stardew Valley com painel compacto: `CommerceMenuLayout` não tem abas (a antiga aba
única Comprar foi removida) e mantém um painel de ofertas compacto logo acima do
**inventário real sempre visível no rodapé central** (12/24/36 slots em 1–3 linhas de 12
conforme a mochila, sem aba Inventário e sem botão `Fechar` de rodapé), com até 4 linhas
visíveis (2–4 conforme a altura e as linhas do inventário; sprite à esquerda, nome e
preço unitário, barra de rolagem lateral apenas com overflow; pitch 20–34/ícone
19–32/texto 1,25–1,5), caixa de ouro 58×18 à esquerda alinhada ao topo do grid e X
superior como fechamento; sem controles de quantidade nem botão `Comprar`, sem
estoque/limite visível nem detalhe/legenda inferior (`CommerceHelp`/`CommerceSellHelp`/
feedback inferior removidos da UI), com ofertas esgotadas omitidas, tooltip de oferta
só com nome/categoria e feedback transitório no cabeçalho à direita. Na oferta,
clique esquerdo compra 1 unidade e seleciona, `CheckAction` (`X`) compra 1 da oferta
selecionada e pressionar o botão direito compra 1 na hora; segurar o botão direito
repete via `CommerceBuyRepeat` após >650 ms, reiniciando 600 ms a cada repetição e só
enquanto o ponteiro permanece sobre a oferta. No inventário do rodapé, cursor vazio +
clique esquerdo vende a pilha, clique direito vende 1, Shift+clique direito vende a
metade arredondada para cima e `CheckAction` sobre o slot vende 1 (ou metade com Shift);
cursor carregado só move/empilha e fechar devolve a pilha ou bloqueia sem perda. O
`DayTransitionRunner` recebe `Pricing` (remessa) e `Pricing`+`Weather` (comércio),
restaura `ShippingBin`/`Wallet`, chama `SellAll`, `Restock` e `EnsureItinerantOffer`
no candidato e só valida/grava/publica após tudo consistente; falha/retry não duplica.

### 16.19 HUD de ouro, interface comercial e persistência — Fase 29

A carteira `Wallet` é a autoridade única de saldo: `Create(pricing)` nasce com
`startingGold` (500), `Restore(data.Wallet, pricing)` aceita `null` legado com o mesmo
saldo, `TryApply(delta, reason, out next)` recusa delta zero/overflow/saldo negativo e
`TryRecord(WalletTransaction, ...)` registra entrada/ledger e chaves de idempotência.
`CaptureState` persiste saldo, revisão, até 64 lançamentos e 256 chaves; `Gold`,
`LifetimeEarnings` (apenas `DirectSale` + `ShippingPayment` positivos) e `Entries` são
consultados pela UI. `EconomyPricing` lê `Content/Data/economy.json` estrito (40 itens,
compra = base × 200%, venda = base × qualidade × 100%, piso 1 por etapa; qualidade só
para `Produce`), `GetBuyPrice`/`GetSellPrice` centralizam o cálculo e
`EconomyContentValidator` valida o catálogo.

Desde 28/12/2026 o ouro integra o cartão superior do HUD no lugar do antigo desenho
isolado (`DrawEconomyHud`) e de `GetPlayerGoldBounds`: `DemoHudLayout.GetHudCardBounds(int dateTextWidth, int goldTextWidth, int offsetY = 0)` calcula o retângulo do
cartão (`HudCardMinWidth = 148`, `HudCardHeight = 48`, largura dinâmica por data/ouro,
recuo para não sobrepor saúde/energia em escala alta e rejeição de dimensão negativa ou
fora da tela), e `DemoHudCardView.Draw` desenha data/estação/ano, clima, horário e o
ouro com `_font` e o atlas `Sprites/UI/HudCard` (`HudCardAtlas`). `DemoGame.RefreshEconomyHud`
continua formatando somente `_wallet.Gold` com `EconomyHudFormat` (`"{0}g"`), e
`DemoGame.DrawHudCard` desenha o cartão apenas quando menu/devtools estão fechados. Os
contratos `calendarFormat`/`dateFormat` seguem em `settings.json`/`DemoConfiguration`/
`GameCalendar`, embora data e hora sejam desenhadas separadamente no cartão. No menu de inventário
(`PlayerMenu.View`), o canto inferior direito mostra a fazenda, o saldo formatado
(`MenuFundsFormat`, `"{0}g"`) e a data (`_playerMenuDate`); não há linhas de Remessa
pendente nem Ganhos no layout. O resumo de remessa paginado (`ShippingSummaryLayout`,
9 linhas por página) mostra dia, itens, totais, saldo antes/depois e vendas diretas do
dia anterior sem `ExpectedGold` na linha do último envio; `ShippingLastSummaryFormat`
é `"Último envio: {0} ouro"` (pt-BR) / `"Last shipment: {0} gold"` (en-US).

A UI de comércio em `DemoGame.Commerce.cs` bloqueia a abertura com diálogo/menu/sono/
transição/devtools, lista ofertas/aceitações, executa `TryBuy`/`TrySell`, traduz
`CommerceFailure` para chaves de `title-text.json` e exibe feedback/erros;
`CommerceMenuLayout` compartilha a geometria entre desenho e clique e não tem mais
controles de quantidade/ação (`HasAction`, `Action` e `ExecuteCommerceAction` foram
removidos em 26/12/2026; ver §16.22, §16.23, §16.24 e §16.25). Desde o refino de
29/12/2026, o modal vazio/fechado mostra apenas X, título/status (ou feedback no
cabeçalho), mensagem de lista vazia e o inventário no rodapé, sem aba, detalhe ou
legenda inferior (sem `FooterClose`). `CommerceEntry` guarda só `ItemId`, `Quality` e
`UnitPrice`; ofertas com estoque zerado são omitidas e o feedback transitório substitui
o status à direita no cabeçalho; o preço unitário fica na linha da oferta e o tooltip
mostra só nome/categoria. As chaves `CommerceHelp`, `CommerceSellHelp`,
`CommerceStockFormat`, `CommerceLimitFormat`, `CommerceNoLimit` e
`CommerceDetailPriceFormat` permanecem em `title-text.json`/`TitleKey` sem uso na UI.
Na oferta, clique esquerdo compra 1 unidade, `CheckAction` (`X`) compra 1 da oferta
selecionada e pressionar o botão direito compra 1 na hora; segurar o botão direito repete
a compra de 1 unidade via `CommerceBuyRepeat` após >650 ms com reinício de 600 ms por
repetição; falha, soltar o botão fora da oferta, fechar e venda resetam a repetição. No
inventário do rodapé, cursor vazio + clique esquerdo vende a pilha, clique direito vende
1, Shift+clique direito vende a metade arredondada para cima e `CheckAction` sobre slot
vende 1 (ou metade com Shift). `CommerceDirectSaleTests` cobre venda, cursor, guarda e
compra unitária repetida; `CommerceBuyRepeatTests` cobre o temporizador.
`title-text.json` preserva as chaves existentes e adiciona as chaves comerciais/
remessa e os formatos `"{0}g"`, com fixture legada espelhada. `DemoSaveData` v1 ganha
campos opcionais `Wallet`, `ShippingBin`, `ShippingSummary` e `Commerce` (sem `null`
explícito; ausência restaura saldo inicial 500, caixa vazia, sem resumo e comércio sem
histórico; saves D095/D096 continuam legíveis e ganham o contador de retirada). O
`ContentValidator` lê e valida `economy.json`, `commerce.json` e os bindings
`commerceId` de `Farm.tmj`/`Farmhouse.tmj` contra `MapAssets`. A auditoria
`EconomyCycleSimulationTests` roda ciclos reais de 28 e 112 dias com save/load,
pagamento D+1, reposição, ofertas itinerantes, árvores/estufa e conferência contábil.

### 16.20 Segundo NPC interativo — `farm.traveler` (Fase 29)

A Fazenda declara o objeto Tiled `npc` `traveler` (id 19, point `(88,18)`), com
`entityId=farm.traveler`, `patrolDistance=32`, `patrolSpeed=12`,
`dialogueId=farm.traveler` e sem `commerceId`; ele não abre comércio: `CheckAction` segue o
caminho existente de `TryCheckAction`, que chama `TryOpenDialogue` e registra a
resposta/contador. A agenda em `Content/Data/schedules.json` mantém `farm.neighbor` e
adiciona `farm.traveler` (06:00 stay `farm/(88,18)` left; 10:00 visit `(84,18)` left;
14:00 visit `(88,21)` down; 18:00 stay `(88,18)` left). As falas ficam em
`Content/Localization/dialogue.json` (`farm.traveler`, speaker "Viajante da estrada", 4
linhas originais); o Social do `PlayerMenu` usa `TitleKey.MenuNpcTraveler` ("Viajante da
Estrada" / "Road traveler"). Roster, agenda, BFS, patrulha, proteção de corredor e
diálogo são os mesmos do NPC existente; nenhuma API da Engine foi adicionada (**KEEP**).
O NPC reutiliza o sprite/tint de `PlayerAssets` porque não há arte nova autorizada.

`Farm.tmj` passou a `contentRevision=phase29-1` (histórico, superado por `phase29-2`; ver
§16.21) e `DemoSaveData.CurrentContentRevision` acompanhou. `SaveMigrationGuard.ValidateRevision` aceita `null` (legado), `phase25-1`
(anterior, exige baús) e `phase29-1` (atual naquele momento, exige baús), rejeitando revisões
desconhecidas. Em `RestoreLoadedData`, `MigrateContentRevision` roda após
`MigrateLegacyContent` e antes de `Validate`: para saves `phase25-1`, adiciona somente o
estado faltante de `farm.traveler` na posição autorada com contador 0, preservando os
demais estados, e promove a revisão para `phase29-1`; a ausência de `farm.neighbor` na
área ativa continua sendo erro. O NPC também entra na validação de agenda/conteúdo e no
save completo do roster.

### 16.21 Ajustes de arte, modal comercial e NPC itinerante — Fase 29 (22/12/2026)

Sob autorização explícita do proprietário, dois recortes foram refinados sem mudar crops,
dimensões ou mapas: o armazém `rack` em `Content/Sprites/Objects/Props.png` (crop
`(0,112,32,16)`, 32×16, alfa binário, 17 cores) e o frame `ForecastBoard` da previsão do
vale em `Content/Sprites/Effects/Atmosphere.png` (crop `(128,0,16,16)`, 16×16, TV CRT
retrô, alfa binário, 13 cores); os demais pixels do atlas e os frames de partículas 0–7
foram preservados. A exceção, os hashes e a revisão estética pendente estão em
`docs/ART_PRODUCTION.md`.

`CommerceMenuLayout` expõe `HasAction` (`EntryCount > 0` com `SelectedIndex` válido);
`DemoGame.Commerce.cs` só desenha/trata `- quantidade +` e `Action` com seleção, usando
apenas `CommerceBuy`/`CommerceSell` e nunca `CommerceClose`. `ExecuteCommerceAction` sem
seleção é no-op. Com isso, o vizinho sem itens vendáveis e o itinerante fora de oferta não
mostram mais um segundo "Fechar" acima do `FooterClose`; o modal vazio mantém X,
`FooterClose`, status e mensagem de erro.

**Atualização 26/12/2026:** `HasAction`, os controles `- quantidade +`/`Action` e
`ExecuteCommerceAction` foram removidos; ver §16.23.

O comércio `farm.itinerant` deixou a mesa `table.farmhouse` (agora apenas decoração) e
aponta para `mapId=farm`, `pointId=farm.itinerant`: novo NPC Tiled `itinerant` (id 20) em
`(768,288)`/tile `(48,18)`, `entityId=farm.itinerant`, `patrolDistance=32`,
`patrolSpeed=12`, `dialogueId=farm.itinerant`, `commerceId=farm.itinerant` e
`responseText` próprio. A agenda em `schedules.json` (06:00 stay `(48,18)` left, 10:00
visit `(54,18)` right, 14:00 visit `(46,18)` down, 18:00 stay `(48,18)` left), o diálogo
em `dialogue.json` (speaker "Comerciante Itinerante") e o Social via
`TitleKey.MenuNpcItinerant` ("Comerciante Itinerante"/"Traveling merchant") reutilizam o
roster, BFS/patrulha e `TryCheckAction` existentes. O NPC permanece na Fazenda todos os
dias e o comércio continua disponível apenas sextas/domingos das 08:00 às 20:00; nos
demais horários o modal informa o status. Engine **KEEP**: nenhum mecanismo da Engine foi
alterado.

`Farm.tmj` passou a `contentRevision=phase29-2` e `DemoSaveData.CurrentContentRevision`
acompanhava. `SaveMigrationGuard.ValidateRevision` aceita `null` legado, `phase25-1`,
`phase29-1` e `phase29-2` (baús obrigatórios nas revisões não nulas), recusando
desconhecidas. `DemoSaveData.MigrateContentRevision` adiciona, uma única vez e na posição
autorada, `farm.traveler` e `farm.itinerant` ausentes para `phase25-1`, e apenas
`farm.itinerant` ausente para `phase29-1`, preservando os estados existentes e sem
sintetizar `farm.neighbor` ou outros NPCs; `Validate` continua exigindo o roster ativo
completo. O NPC itinerante reutiliza o sprite/tint de `PlayerAssets`, sem arte nova.

> **Nota (28/12/2026):** superado pela revisão `phase32-1` (casa compacta 12×11). A
> revisão atual exige baús e aceita `phase25-1`, `phase29-1` e `phase29-2`; a síntese de
> NPCs por revisão permanece (`phase29-2` não sintetiza NPCs) e `MigrateContentRevision`
> passou a reconciliar a casa com `playerSize`/`getProp`. Ver §7.8.

**Verificação:** builds Debug/Release 0 warnings/0 erros; **1.724/1.724** testes em Debug e
Release no fechamento deste ajuste; `--validate-content src/CCChaos.Game` Release 0 erros/0
avisos; smoke Release isolado de 180 frames exit 0 (`236 updates, 180 frames`, descarte
limpo). Após a extração Engine do mesmo dia, a suíte passou a **1.736/1.736** testes em
Debug e Release e a Fase 29 foi aceita formalmente pelo proprietário em 22/12/2026 (tag
`phase-29`; ver capítulos 17 e 19 e o relatório da Fase 29). Em 25/12/2026 a Fase 30 —
Pesca foi implementada e verificada tecnicamente (1.796/1.796 testes em Debug e Release,
validação de conteúdo 0/0, smoke Release isolado, arte provisória original `FishingIcons.png`
e 8 capturas runtime em `docs/phases/30/captures/`), sem commit/tag/push; a aprovação
estética/manual do proprietário e a arte final seguem pendentes (`NOT VERIFIED`/
`BLOCKED_OWNER_ASSET`, gate E `PARTIAL`), e a Fase 31 ainda não havia sido iniciada naquele momento.

### 16.22 Comércio com abas Comprar/Inventário, ofertas com sprite e lista rolável (26/12/2026)

> **Atualização 29/12/2026:** as abas Comprar/Inventário, `Selling`, `SetCommerceTab`,
> `SellTab`, `FooterClose`, `TabAt`, `InventoryLabel`, `DetailFirst` e `DetailSecond`
> foram removidos; após o refino do mesmo dia, a janela atual não tem abas nem legenda
> inferior, mantém ofertas em painel compacto acima do inventário sempre visível no
> rodapé com caixa de ouro à esquerda e omite estoque/limite da UI. Ver §16.24 e §16.25.

> **Nota (26/12/2026):** a compra por `Comprar`/`- quantidade +`, os controles
> `HasAction`/`Action`/`ExecuteCommerceAction` e as métricas de linha 20/19 px desta
> iteração (pitch 31 em 320×200) foram substituídos por clique = 1 unidade, segurar botão
> direito = repetição e pitch 34/ícone 32 em §16.23; abas, rolagem, inventário 12×1 e
> venda permanecem.

Correção de manutenção independente sobre a Fase 29 aceita (tag `phase-29`): o modal
de lojas deixou de anexar os itens do jogador ao fim das ofertas e passou a ter abas
**Comprar** e **Inventário** no topo, com Inventário imediatamente à direita de
Comprar. A aba Comprar exibe somente as ofertas do comerciante, em até 4 linhas
visíveis por vez, cada uma com o sprite do item à esquerda, nome e preço à direita,
com barra de rolagem lateral (setas, trilho e polegar arrastável) e roda do mouse,
sem botões Próxima/Anterior; a aba Inventário mostra o inventário real completo de
12 slots em uma linha (estilo do baú). A Fase 29 não foi reaberta; a Fase 29-B e a
situação da Fase 30 (aguardando aceite) permanecem inalteradas.

- **Referência Stardew Valley:** a Wiki (Inventory/Shops) e o `ShopMenu` 1.6
  decompilado mostram que no **PC vanilla não existe aba/botão Vender**: o inventário
  fica sempre visível à direita, itens não aceitos são cinzentos, clique esquerdo vende a
  pilha inteira, clique direito vende 1 item, Shift+clique direito vende metade
  arredondada para cima (inclusive para cima em pilha ímpar), e item comprado no cursor
  só move/empilha. A mesma referência confirma **4 linhas visíveis** na lista de compra,
  sem botões Próxima/Anterior: a navegação usa barra de rolagem lateral (setas, trilho e
  polegar arrastável; no `ShopMenu` 1.6 ela só é desenhada com mais de 4 ofertas) e roda
  do mouse, que desce/sobe a seleção item a item. No **console/mobile** o comércio usa
  abas Buy/Sell. O modal adota o fluxo pedido pelo proprietário (abas no topo,
  Inventário à direita de Comprar, ofertas com sprite, lista rolável de 4 linhas,
  inventário completo estilo baú) e as regras de venda do PC 1.6; não é a tela PC
  vanilla literal.
- **Domínio (`Game`, EXTEND `CommerceService`):** `CommerceFailure.InvalidSlot` e
  `CommerceSellSlotQuote` (`Failure`, `ItemId`, `Quality`, `Quantity`, `UnitPrice`,
  `TotalPrice`, `CanSell`). `QuoteSellSlot`/`PrepareSellSlot`/`TrySellSlot` aceitam
  `int? quantity = null`: sem quantidade vendem a pilha inteira; com quantidade validam
  `1..slot.Quantity` (`InvalidQuantity` sem mutação), calculam preço/total/limite de ouro
  pela quantidade e removem apenas essa quantidade. A elegibilidade reutiliza
  `FindAccept`/`CommerceDefinition.Accepts` (sem `accepts` não há venda; `farm.itinerant`
  rejeita), o preço usa `EconomyPricing.GetSellPrice` com o `PricePercent` da aceitação.
  O plano revalida comércio aberto, slot, item, qualidade (`AllowsQuality`), quantidade,
  política, revisões de inventário/carteira/estado e chave de idempotência
  (`commerce-sell-slot:{commerceId}:{slotIndex}:{itemId}:{quality}:{quantity}:{worldTicks}:{inventory.Revision}:{state.Revision}`,
  sobrescrevível) antes de publicar. Sucesso credita a carteira imediatamente com um
  único lançamento `DirectSale` (`"direct"`) e ganho vitalício, sem entrar em
  `ShippingBin`/pagamento D+1; `PrepareSell`/`TrySell` legados permanecem.
- **Sessão de cursor (`Game`, NEW `CommerceSession`):** mantém o item carregado em
  `ItemContainer` de um slot (`ItemCatalogContainerPolicy`). `TryBuy` continua atômico e
  `TakePurchased` extrai a quantidade comprada do inventário real para o cursor via
  `ContainerTransaction`, com rollback se a publicação falhar. `CanPlaceHeld`/`PlaceHeld`
  só movem/empilham o item carregado em destinos compatíveis (`MaxStack`/capacidade) e
  nunca vendem; `Resolve` devolve a pilha inteira a stacks compatíveis e depois a slots
  vazios em uma transação, e o fechamento é bloqueado (`CommerceHeldReturnBlocked`) sem
  espaço seguro. `CanReceivePurchase` evita comprar sem espaço para receber de volta.
- **Layout e UI (`Game`):** `CommerceMenuLayout(Point Size, int EntryCount, int
  SelectedIndex, int ScrollOffset, bool Selling = false)` expõe `BuyTab`/`SellTab`
  (com Inventário à direita de Comprar), `TabAt(Point)`, `Status` após as abas,
  `RowsStart` abaixo delas e ofertas em largura total (`Row` com `Panel.Width-32`,
  `RowPitch` 20). `VisibleRows` é limitado a **4** (`MaximumVisibleOffers = 4`;
  `MinimumVisibleOffers = 2`; 4 em 480×270/800×600 e 2 em 320×200). Cada linha tem
  `OfferIcon(index)` 19×19 à esquerda (`row.X+2`) e texto em `row.X+23`
  (`OfferTextOffset`), desenhado com `DrawMenuItem(new InventorySlot(entry.ItemId, 1,
  entry.Quality), ...)` e preço unitário à direita. `ScrollOffset` substitui a paginação:
  `MaxScroll = max(0, EntryCount - VisibleRows)`, `CurrentScroll`/`FirstEntry` com clamp,
  `VisibleEntries`, `CanScrollUp`/`CanScrollDown`, `ScrollUp`/`ScrollDown` (12×12),
  `ScrollRunner`, `ScrollThumbFor`/`ScrollThumb` (polegar com altura mínima 4 e grip),
  `ScrollForThumbTop`/`ScrollForThumbCenter` e `HasScrollBar = !Selling && EntryCount >
  VisibleRows`. Na aba Inventário, `EntryAt` retorna -1, `HasAction` é falso e o
  inventário completo 12×1 (`InventoryPitch` 23 em 320×200, 28 em 480×270/800×600;
  centralizado; `InventorySlot`/`InventorySlotAt`; `InventorySlotAt` retorna -1 fora de
  Sell) usa hit testing e desenho compartilhados. `DemoGame.Commerce.cs` mantém
  `CommerceModal.Selling` e `ScrollOffset`; `SetCommerceTab` alterna as vistas (rótulo
  direito `TitleKey.MenuInventory`: `Inventário`/`Inventory`). Na aba Comprar a roda do
  mouse move a seleção um item por passo (`MoveCommerceSelection`), assim como
  `HotbarPrevious`/`HotbarNext` e `MoveUp`/`MoveDown`; cliques nas setas rolam um item,
  no trilho pulam para a posição e no polegar iniciam arraste com pega vertical
  (`_commerceScrollDragging`/`_commerceScrollGrabOffset`, encerrado ao soltar ou trocar
  de aba). `DrawCommerceScrollBar`/`DrawCommerceScrollArrow` desenham trilho, setas
  (desabilitadas nos limites) e polegar; não há botões Próxima/Anterior nem indicador de
  página. Ofertas mostram sprite, nome e preço; detalhes, quantidade e ação `Comprar`
  continuam apenas com seleção. Na aba Inventário, cursor vazio + clique esquerdo vende
  a pilha inteira, clique direito (`WasRightPressed`) vende 1 e Shift+clique direito
  (`Sprint` segurado) vende `(stack+1)/2`; itens rejeitados ficam esmaecidos e informam o
  motivo. Com item comprado no cursor, clique em destino compatível move/empilha e nunca
  vende. Textos pt/en: `CommerceSellHelp` e `CommerceHelp` reescritos para o fluxo de
  abas/rolagem.
- **Proteção de input (`Game`, NEW `CommerceInputGuard`):** cooldown local padrão de
  180 ms, configurável, aplicado a compras e vendas; não é regra econômica nem duração
  oficial de Stardew Valley. Hover, rolagem, abas e seleção não são bloqueados; a
  idempotência do serviço continua sendo a garantia contra callbacks duplicados.
- **Política de comerciantes:** `farm.store` e `farm.buyer` aceitam as categorias
  `produce`, `fish`, `algae`, `treasure` e os itens `wood`, `stone`, `slime` a 100%;
  `farm.itinerant` não declara `accepts` e rejeita vendas. A política vem de
  `commerce.json`, sem condicionais por ID/nome de loja no desenho.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`, `ItemCatalogContainerPolicy`,
  `IContainerPolicy`, geometria pura/slots, input e `ScrollWindow` já atendiam; nenhuma
  API, regra de comércio, moeda, preço, elegibilidade ou economia foi movida ou
  duplicada na Engine.
- **Verificação:** builds Debug/Release 0 warnings/0 erros; **1.818/1.818** testes em
  Debug e Release (novos casos de venda parcial em `CommerceDirectSaleTests` e layout
  reescrito em `CommerceMenuLayoutTests` para ofertas com sprite, 4 linhas, scrollbar,
  polegar/arraste e roda), `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos e smoke Release isolado de 180 frames exit 0 (`224 updates, 180 frames`,
  descarte limpo). `DemoGame`/`DemoScene` não são instanciados nos testes headless; não
  há modo de captura específico do comércio, então a inspeção visual/manual desta
  correção permanece `NOT VERIFIED` (input físico, áudio, gamepad, Windows/Android
  também).

### 16.23 Compra por clique/repetição com botão direito e remoção de ação/quantidade (26/12/2026)

> **Atualização 29/12/2026:** a repetição do botão direito continua igual, mas agora só
> ocorre enquanto o ponteiro permanece sobre a oferta; abas, `Selling`, `SetCommerceTab`
> e inventário 12×1 restrito à aba foram removidos. Ver §16.24.

Ajuste de UX incorporado ao corte final da Fase 30 (aceita formalmente em
26/12/2026, tag `phase-30`; Fase 29-B preservada; Fase 31 não iniciada). O proprietário pediu clique esquerdo compra
somente 1 unidade, segurar o botão direito aumenta continuamente a pilha comprada (como
no Stardew Valley) e remoção do botão inferior `Comprar` e dos controles `-/+` de
quantidade.

- **Referência Stardew Valley 1.6:** `ShopMenu.cs` decompilado compra `toBuy = 1` no clique
  esquerdo normal e no clique direito normal; `Game1.cs` chama `receiveRightClick` quando
  o botão direito está pressionado e é o primeiro frame ou `mouseClickPolling > 650f`,
  redefinindo `mouseClickPolling = 600` a cada repetição. A contagem usa
  `ElapsedGameTime.Milliseconds` inteiros acumulados enquanto o botão está pressionado e
  zera ao soltar; o intervalo entre repetições fica em ~50 ms mais a granularidade do
  frame. É comportamento local do jogo, não uma regra universal de input.
- **`CommerceBuyRepeat` (`Game`, NEW, struct puro):** `InitialThresholdMilliseconds = 650`,
  `ResetMilliseconds = 600`, `Begin`/`Reset` e `Advance(TimeSpan)`: inativo nunca dispara;
  depois de `Begin`, só dispara com acumulado `> 650` ms e cada disparo redefine o
  acumulado para 600 ms; soma apenas milissegundos inteiros, satura em `int.MaxValue` e
  rejeita `TimeSpan` negativo (`ArgumentOutOfRangeException`).
- **`DemoGame.Commerce.cs`:** removidos `CommerceModal.Quantity`, `MaximumQuantity`,
  `AdjustCommerceQuantity`, `ExecuteCommerceAction` e desenho/entrada de `Minus`,
  `Quantity`, `Plus` e `Action`. Na aba Comprar, clique esquerdo seleciona e compra 1
  unidade (`TryBuyCommerceEntry`, `fromRepeat: false`, sujeito à guarda de UI);
  pressionar o botão direito inicia a repetição e compra 1 na hora se sobre uma oferta;
  segurar o botão direito avança `gameTime.ElapsedGameTime` e, a cada disparo, troca a
  seleção para a oferta sob o ponteiro se preciso e compra 1 unidade (`fromRepeat: true`,
  sem a guarda de 180 ms); falha reseta a repetição. Soltar, clique esquerdo, trocar de
  aba, fechar/reabrir e vender também resetam. `CheckAction` (`X`) continua comprando 1
  unidade da oferta selecionada com a guarda. `TryBuyCommerceEntry` verifica
  `CanReceivePurchase(item, 1)` para o cursor, chama
  `CommerceService.TryBuy(quantity: 1)` com carteira/estado atuais, faz commit atômico,
  extrai 1 unidade via `CommerceSession.TakePurchased(itemId, 1)`, atualiza
  carteira/estado/HUD/lista e emite feedback/áudio; em falha não muta o cursor e exibe o
  aviso adequado. A venda na aba Inventário não mudou.
- **Layout e textos:** `CommerceMenuLayout` perdeu `HasAction`/`Minus`/`Quantity`/`Plus`/
  `Action`; `RowsStart = Panel.Y+36`, `Feedback = Panel.Bottom-39`,
  `DetailFirst = Feedback.Y-28`, `AvailableRowsHeight = DetailFirst.Y-4-RowsStart`,
  `RowPitch = clamp(AvailableRowsHeight/VisibleRows, 28, 34)` = 34 em
  480×270/320×200/800×600 (altura 33), ícone 32×32, offset do texto 40
  (`OfferIconPadding = 2`, `OfferTextGap = 6`) e texto em escala 1.5 ou 1.25 em painéis
  estreitos; 4 linhas em 480×270/800×600 e 2 em 320×200. `CommerceHelp` pt/en virou
  "Clique: comprar 1 | Segure o direito: repetir" / "Click: buy 1 | Hold right-click:
  repeat"; `CommerceDetailPriceFormat` recebe só `{0}` ("Preço unitário: {0} ouro" /
  "Unit price: {0} gold"). Abas, rolagem, inventário 12×1 e venda foram preservados.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, `IContainerPolicy`, geometria pura/slots e input já
  bastavam; nenhuma fonte da Engine foi alterada. `CommerceBuyRepeat` e o fluxo de compra
  são específicos do Game.
- **Testes e verificação:** `CommerceBuyRepeatTests` (4 casos: inativo/reset, limite
  >650/reset 600, passos de 16 ms, negativo/saturação); `CommerceDirectSaleTests` ganhou
  compra unitária repetida até esgotar o estoque (12 unidades no cursor, 13ª retorna
  `OutOfStock` sem mutação, `Resolve` devolve 12); `CommerceMenuLayoutTests` atualizado
  para métricas 34/32 e ausência de controles de quantidade/ação. Builds Debug/Release 0
  warnings/0 erros; **1.825/1.825** testes em Debug e Release; `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado de 180 frames exit 0
  (`244 updates, 180 frames`, descarte limpo); `git diff --check` limpo. Sem captura
  específica do modal: inspeção visual/manual, input físico, áudio, gamepad e
  Windows/Android seguem `NOT VERIFIED`. Sem commit/tag/push; saves pessoais intocados.

### 16.24 Janela de compra no estilo do Stardew Valley, aba única e inventário no rodapé (29/12/2026)

> **Substituída no mesmo dia:** o refino registrado em §16.25 removeu a aba única, o
> detalhe inferior e a ajuda contextual, mantendo o inventário no rodapé e a caixa de
> ouro. Consulte §16.25 para o contrato atual.

A pedido do proprietário, o modal de compra foi reorganizado para se aproximar do
layout do Stardew Valley: saiu a aba **Inventário** e o inventário real passou a ficar
sempre visível no rodapé central, enquanto o painel de ofertas fica imediatamente acima
dele com a única aba **Comprar**. A caixa de ouro fica à esquerda do inventário e o
fechamento é o X superior (ou teclas de menu/cancelar); não há `FooterClose` nem botão
de ação "Fechar" duplicado. A Fase 29/29-B/30/31 e o domínio econômico não foram
reabertos; Engine **KEEP** e nenhum asset/save/mapa/dado novo.

- **Layout puro (`CommerceMenuLayout`, Game):** record
  `(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset, int InventoryCount = 12)`.
  Constantes: `ScreenMargin = 4`, `PanelGap = 4`, `MaximumPanelWidth = 452`,
  `MaximumPanelHeight = 264`, `MinimumRowPitch = 20`, `MaximumRowPitch = 34`,
  `InventoryPanelPadding = 4`, `MinimumInventoryPitch = 20`, `MaximumInventoryPitch = 28`,
  `GoldBoxWidth = 58`, `GoldBoxHeight = 18`, `GoldGap = 4`, `TabWidth = 62`,
  `TabHeight = 16`, `BuyTabIndex = 0`. `Panel` tem largura `min(Size.X - 12, 452)`,
  altura `min(max(0, InventoryPanel.Y - 4 - 4), 264)` e fica centralizado; `Close` X
  17×17 no topo direito, `BuyTab` (62×16), `Title` após a aba, `Status` ancorado à
  direita, `RowsStart = Panel.Y + 24`, `Detail = (Panel.X + 8, Panel.Bottom - 28)`,
  `Feedback = (Panel.X + 8, Panel.Bottom - 15)` e
  `AvailableRowsHeight = Detail.Y - 3 - RowsStart`. As ofertas usam até 4 linhas
  visíveis (mínimo 2), com `RowPitch` 20–34, ícone 19–32 e texto 1,25–1,5 conforme o
  viewport e as linhas ocupadas pelo inventário; `Row` tem `Panel.Width - 32`,
  `OfferIcon(index)` fica à esquerda e o texto após o ícone, com preço unitário à
  direita. `InventoryPitch = clamp((Size.X - 8 - 58 - 4 - 8) / 12, 20, 28)` (20 em
  320×180/320×200; 28 em 480×270/800×600); `InventoryPanelWidth = 12 * pitch + 8`;
  `InventoryPanelHeight = rows * pitch + 6` (1–3 linhas conforme `InventoryCount`
  12/24/36); `InventoryPanel` fica em `clusterX + 62` até `Size.Y - 4`; `GoldBox`
  `58×18` fica em `clusterX`, alinhado ao topo do grid. `InventorySlot(i)` usa origem
  `InventoryPanel + (4, 4)` e células `pitch - 2`; `InventorySlotAt` está sempre ativo,
  independente de aba. `HasScrollBar = EntryCount > VisibleRows`; `EntryAt` não filtra
  mais por venda. Todos os viewports testados (480×270, 320×200, 320×180, 800×600)
  preservam painel, inventário e ouro dentro da tela e sem sobreposição.
- **Desenho e input (`DemoGame.Commerce.cs`, Game):** `DrawCommerce` desenha overlay
  preto 0.42, painel de ofertas (ícone, nome, preço unitário), aba única Comprar,
  título/status, X, linha única de detalhe (nome, estoque, limite e preço unitário),
  ajuda contextual/feedback, barra de rolagem apenas com overflow, `InventoryPanel` com
  `DrawCommerceInventory` sem rótulo "Inventário" e `GoldBox` com o sprite
  `HudCardAtlas.Coin` + `_economyMenuText`. O item carregado fica ancorado ao ponteiro
  ou ao centro do `InventoryPanel`; tooltips continuam para ofertas e inventário.
- **Compra:** clique esquerdo em oferta compra 1 unidade e seleciona; `CheckAction`
  (`X`) compra 1 da oferta selecionada fora do inventário; botão direito em oferta
  compra 1 na hora e, mantido, repete 1 a 1 via `CommerceBuyRepeat` (>650 ms; reset
  600 ms) somente enquanto o ponteiro permanece sobre a oferta (sair, soltar, clique
  esquerdo, fechar/reabrir ou venda resetam). Compra sem espaço é recusada por
  `CanReceivePurchase`; compras repetidas acumulam no cursor até estoque/ouro/limite/
  espaço.
- **Venda e cursor:** o inventário está sempre disponível no rodapé. Com cursor vazio:
  clique esquerdo vende a pilha inteira (`QuoteSellSlot`/`TrySellSlot` com
  `quantity: null`), clique direito vende 1 e Shift+clique direito vende
  `(Quantity + 1) / 2`; `CheckAction` (`X`) sobre um slot vende 1 ou, com `Sprint`,
  metade arredondada para cima. Itens não aceitos ficam esmaecidos e informam o motivo.
  Com item carregado, clicar em slot/destino compatível só move/empilha
  (`HandleCommerceInventorySlot`/`PlaceHeld`), nunca vende; fechar chama `Resolve` e
  devolve a pilha ou bloqueia sem perda (`CommerceHeldReturnBlocked`). A guarda
  `CommerceInputGuard` de 180 ms protege compras iniciais/`CheckAction`/vendas, sem
  bloquear os tiques repetidos do botão direito. O rodapé do painel mostra
  `CommerceSellHelp` quando o ponteiro está sobre um slot do inventário e `CommerceHelp`
  caso contrário.
- **Remoções e preservação:** `CommerceModal.Selling`, `SetCommerceTab`, `SellTab`,
  `FooterClose`, `TabAt`, `SellTabIndex`, `InventoryLabel`, `DetailFirst` e `DetailSecond`
  foram removidos; `TryOpenCommerce`/`RefreshCommerceEntries`/`BuildCommerceLayout`
  usam só `InventoryCount`. `CommerceService`, `CommerceSession`, carteira, ledger,
  save, mapas, dados e textos existentes permanecem. Sem novo asset, MGCB, `Dnnn` ou
  alteração na Engine (**KEEP**: `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, `IContainerPolicy`, geometria/input/atlas de HUD
  existentes bastavam).
- **Testes e verificação:** `CommerceMenuLayoutTests` (viewports 480×270, 320×200,
  320×180 e 800×600; `OfferRowMetrics`; `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`;
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` em 12/24/36 com 12 colunas, pitch,
  célula, hit testing e rejeições; ausência de `Selling`/`SellTab`/`FooterClose`) e
  `BackpackUpgradeTests` (`CommerceViewports` incluindo 320×180; `InventoryPanel`
  contém cada slot e não sobrepõe `Panel`/`Close`/`BuyTab`/`GoldBox`). Builds Debug
  (2,94 s) e Release (2,70 s) 0 warnings/0 erros; **2.014/2.014** testes em Debug e
  Release (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0
  avisos; smoke Release isolado `--frames 180 --save-directory
  /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0 (`189 updates, 180 frames`,
  descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/commerce-*.log`. Sem captura específica do modal: inspeção
  visual/manual em `./play`, input físico e aceite do proprietário permanecem
  `NOT VERIFIED`; o smoke não exercita o modal. Sem commit, tag ou push; Fase 32 aberta.

### 16.25 Refino do modal de compra: painel compacto sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

A pedido do proprietário, o modal de compra foi refinado sobre o layout de §16.24 para
se aproximar do Stardew Valley: a aba única **Comprar** foi removida (não há abas), o
painel de ofertas passou a ser compacto e ancorado imediatamente acima do inventário, e
a linha inferior de detalhe (nome/estoque/limite/preço) e a legenda/ajuda contextual
(`CommerceHelp`/`CommerceSellHelp`/feedback inferior) deixaram de existir. O inventário
real continua sempre visível no rodapé central em 1–3 linhas de 12 slots (12/24/36
conforme a mochila), com a caixa de ouro à esquerda e o X no topo direito; a barra de
rolagem lateral só aparece com overflow.

- **Layout puro (`CommerceMenuLayout`, Game):** record
  `(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset, int InventoryCount = 12)`;
  removidos `TabWidth = 62`, `TabHeight = 16`, `BuyTabIndex = 0`, `BuyTab`,
  `MaximumPanelHeight = 264`, `Detail` e `Feedback`. Constantes: `HeaderHeight = 24`,
  `PanelBottomPadding = 4`, `ScreenMargin = 4`, `PanelGap = 4`,
  `MaximumPanelWidth = 452`, `MinimumRowPitch = 20`, `MaximumRowPitch = 34`,
  `InventoryPanelPadding = 4`, `MinimumInventoryPitch = 20`, `MaximumInventoryPitch = 28`,
  `GoldBoxWidth = 58`, `GoldBoxHeight = 18`, `GoldGap = 4`. Fórmulas:
  `PanelWidth = min(Size.X - 12, 452)`;
  `AvailableRowsHeight = max(0, InventoryPanel.Y - PanelGap - ScreenMargin - HeaderHeight - PanelBottomPadding)`;
  `VisibleRows = clamp(AvailableRowsHeight / 20, 2, 4)`;
  `RowPitch = clamp(AvailableRowsHeight / VisibleRows, 20, 34)`;
  `PanelHeight = HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding`;
  `Panel = ((Size.X - PanelWidth) / 2, InventoryPanel.Y - PanelGap - PanelHeight, PanelWidth, PanelHeight)`;
  `Close = (Panel.Right - 22, Panel.Y + 4, 17, 17)`; `Title = (Panel.X + 8, Panel.Y + 7)`;
  `Status = (Panel.Right - 26, Panel.Y + 7)`; `RowsStart = Panel.Y + HeaderHeight`.
  `InventoryPitch = clamp((Size.X - 78) / 12, 20, 28)` (20 em 320×180/320×200; 28 em
  480×270/800×600); `InventoryPanel` no rodapé central (`Size.Y - 4`); `GoldBox` 58×18
  à esquerda alinhado ao topo do grid; `InventorySlot(i)` com origem
  `InventoryPanel + (4, 4)` e células `pitch - 2`; `InventorySlotAt` sempre ativo;
  `HasScrollBar = EntryCount > VisibleRows`; `EntryAt` sem filtro de venda. Métricas em
  `InventoryCount = 12`: 480×270 → 4 linhas/pitch 34/ícone 32/escala 1,5/altura 163/y 65;
  320×200 → 4/33/32/1,25/altura 159/y 7; 320×180 → 4/28/27/1,25/altura 139/y 7;
  800×600 → 4/34/32/1,5/altura 163/y 395. Com 36 slots: 320×180 → 3 linhas/pitch 24;
  320×200 → 4/23; 480×270 → 4/34; 800×600 → 4/34.
- **Desenho e dados (`DemoGame.Commerce.cs`, Game):** `CommerceEntry` passou a
  `record CommerceEntry(string ItemId, CropQuality Quality, long UnitPrice)`;
  `SameIdentity` compara só `ItemId`/`Quality`; `AddBuyEntry(entries, itemId, unitPrice,
  remaining)` retorna sem adicionar quando `remaining == 0`, valida item/preço/buyable,
  filtra mochila já possuída e não carrega mais `Available`/`Limit`/`InventoryCount`.
  Removidos `DrawCommerceTab`, a chamada de aba, o bloco de detalhe inferior e a
  legenda/feedback inferior. `DrawCommerce` desenha overlay preto 0.42, painel de
  ofertas (ícone/nome/preço unitário), X, título/status ou feedback, mensagem de lista
  vazia em `FitSingleLine` em `Panel.Y + 32`, rolagem e inventário no rodapé com ouro
  (`HudCardAtlas.Coin` + `_economyMenuText`). O cabeçalho usa
  `rightText = _commerceFeedback ?? status`, calcula o espaço entre `Title.X` e
  `Status.X`, encurta título e texto direito com `FitSingleLine` e desenha o texto
  direito ancorado em `Status.X - TextWidth` (erro em `(151,66,52)`, neutro em
  `MutedInk`, status aberto em verde). O tooltip de oferta mostra só nome e descrição de
  categoria, sem linha de estoque. Interações preservadas: clique esquerdo compra
  1/seleciona; `CheckAction` (`X`) compra 1 da selecionada ou vende 1/metade com Shift no
  slot; botão direito compra 1 e repete via `CommerceBuyRepeat` (>650 ms/reset 600 ms)
  somente com ponteiro na oferta; cursor vazio vende pilha/1/metade
  (esquerdo/direito/Shift+direito); cursor carregado só move/empilha e fechar resolve ou
  bloqueia sem perda; rejeitados esmaecidos; guarda de 180 ms preservada.
- **Domínio e localização:** `commerce.json`, `CommerceService`, `CommerceSession`,
  carteira, ledger, save, mapas e dados não mudaram (estoque/limites e restock diário
  continuam no domínio; apenas a UI os omite; ofertas esgotadas não aparecem). As chaves
  antigas `CommerceHelp`, `CommerceSellHelp`, `CommerceStockFormat`, `CommerceLimitFormat`,
  `CommerceNoLimit`, `CommerceDetailPriceFormat` etc. permanecem em
  `title-text.json`/`TitleKey` sem uso na UI para não quebrar a paridade de localização.
- **Remoções e ownership:** além da aba/detalhe/feedback inferiores,
  `BackpackUpgradeTests` deixou de verificar `BuyTab`; nenhuma alteração em
  `src/CCChaos.Engine` — **Engine KEEP** (`ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, `IContainerPolicy`, geometria/input/atlas existentes
  bastavam); Game **EXTEND**; sem novo asset, MGCB, `Dnnn`, save ou dado.
- **Testes e verificação:** `CommerceMenuLayoutTests` cobre os quatro viewports,
  `OfferRowMetrics` atualizado (480/800 = pitch 34/ícone 32/escala 1,5; 320×200 =
  33/32/1,25; 320×180 = 28/27/1,25), altura compacta do painel, `Close` antes das linhas,
  última linha em `Panel.Bottom - PanelBottomPadding`, ausência reflexiva de
  `BuyTab`/`Detail`/`Feedback`/`TabWidth`/`TabHeight`/`BuyTabIndex`
  (`WindowHasNoTabOrBottomDetailAndHelpRegions`),
  `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36) e teoria
  `CompactPanelAdaptsVisibleRowsAboveExpandedInventory` (320×180 com 12/24/36, 320×200
  com 36, 480×270 com 36); `BackpackUpgradeTests` valida `CommerceViewports` (incluindo
  320×180) e que `InventoryPanel` contém cada slot e não sobrepõe `Panel`/`Close`/`GoldBox`.
  Builds Debug (34,19 s) e Release (20,33 s) 0 warnings/0 erros; suíte
  **2.020/2.020** em Debug (35,75 s) e Release (33,42 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0
  (`275 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/commerce-refine-*.log`. Sem captura específica do modal:
  inspeção visual/manual em `./play`, input físico e aceite do proprietário permanecem
  `NOT VERIFIED`; o smoke não exercita o modal. Sem commit, tag ou push; Fase 32 aberta.

---

## Capítulo 17: Testes, Perfil e Diagnóstico

> **Status:** build, suíte, `--validate-content` e smoke Release verificados em 22/12/2026 após a Fase 29 completa, o segundo NPC interativo `farm.traveler`, os ajustes de arte/UI/NPC itinerante e a extração Engine pós-revisão (1.736/1.736 testes em Debug e Release; validação de conteúdo 0 erros/0 avisos; smoke isolado com 180 frames, `854 updates`); a Fase 29 foi aceita formalmente pelo proprietário em 22/12/2026 (tag `phase-29`); em 25/12/2026 a Fase 30 — Pesca foi verificada tecnicamente (1.796/1.796 testes em Debug e Release, `--validate-content` 0/0, smoke Release isolado de 180 frames exit 0, arte provisória original e 8 capturas runtime em `docs/phases/30/captures/`; aprovação estética/manual do proprietário `NOT VERIFIED`, arte final `BLOCKED_OWNER_ASSET` e gate E `PARTIAL`), aguardando aceite do proprietário; em 26/12/2026 a correção de comércio com abas Comprar/Inventário, ofertas com sprite em lista rolável de 4 linhas, barra lateral/roda do mouse, clique = 1 unidade, repetição segurando botão direito via `CommerceBuyRepeat` e remoção de `Comprar`/quantidade foi verificada tecnicamente (1.825/1.825 testes em Debug e Release, `--validate-content` 0/0, smoke Release isolado de 180 frames exit 0, Engine KEEP; inspeção visual/manual do agente `NOT VERIFIED`) e incorporada ao corte final; também em 26/12/2026 o proprietário declarou a Fase 30 aceita formalmente, com commit local e tag anotada `phase-30` (sem push), preservando a Fase 29-B; CI remoto e execução Windows/Android permanecem não verificados.

### 17.1 Estratégia de Testes
A suíte atual tem **1.825 casos** na solução (projetos `CCChaos.Engine.Tests` e `CCChaos.Engine.Contracts.Tests`), usando xUnit v3 4.0.2 sobre Microsoft Testing Platform. Os testes cobrem lógica pura da engine e não instanciam `Game`, `GraphicsDevice`, `SpriteBatch` ou áudio — por isso rodam em qualquer terminal, inclusive sem display.

| Área | Arquivo(s) representativos | O que é verificado |
|---|---|---|
| Input | `ActionInputTests`, `GameplayInputGateTests`, `MouseInputSourceTests`, `DemoConfigurationTests` | bordas, aliases, direção, barreira modal, roda, botões e bindings contextuais |
| Câmera e apresentação | `Camera2DTests`, `PresentationLayoutTests`, `UiScaleTransformTests` | coordenadas, escala inteira/fit, barras, escala lógica da UI, 803×487 e round-trip do ponteiro |
| Colisão | `TileCollisionTests`, `DynamicObstacleGridTests`; Contracts `TileCollisionLineOfSightTests` | sweep, tunneling, contato, contagem de bloqueadores, LOS em grade com/sem alvo sólido e validações |
| Navegação | `GridPathfinderTests`, `GridPathFollowerTests`, `NpcPatrolNavigatorTests`, `NpcPlacementProtectionTests` | BFS determinística, status, waypoints, seguimento cardinal, validação 1×1 e proteção de corredor `P`/`Delete` |
| Agenda de NPCs | `NpcScheduleTests`, `DemoSaveDataTests`, `DemoSaveValidationTests`, `ContentValidatorTests` | partidas/variantes, `facing`, NPC sem agenda, travessia/continuação por spawn, roster fora da cena, restore de área e validação compartilhada |
| Mapas | `TiledMapTests`, `MapDepthTests`, `FarmMapTests`, `GreenhouseMapTests`, `TransitionInteractionTests` | subset, erros, propriedades, GIDs, `depthMode`, composição condicional, âncora, culling visual; mapas reais, baú externo, caixa de remessa, estufa a oeste com entradas interativas `requiresInteraction` da casa/estufa, saídas internas automáticas por contato e portais sem a flag automáticos |
| Validação de conteúdo | `ContentStructureTests`, `ContentValidatorTests`, `ContentValidationCommandTests` | estrutura dos dados, referências semânticas, assets, determinismo, CLI e códigos de saída; inclui baú/portas e conteúdo Fase 28 |
| Baú de teste | `ChestTests` | 36 slots, transferência transacional, round-trip, semente determinística dos 28 itens da Fase 28 e clique direito acumulativo no cursor (identidade/qualidade, `MaxStack`) |
| Remessa diária | `ShippingBinTests`, `ShippingPersistenceTests`, `ShippingMapTests`, `ShippingSummaryLayoutTests`, `ShippingMenuLayoutTests`, `ShippingSessionTests`, `ShippingStorageMigrationTests`, `DayTransitionTransactionTests` | lista sem slots fixos, `RetrievableCount`/migração dos 36 slots antigos e inferência D095, venda/preços/qualidade/limites/overflow, envio unitário/de pilha, acúmulo/retirada do último grupo e bloqueio dos anteriores, layout responsivo, save e transição sem duplicação em falha/retry |
| Economia e comércio | `EconomyPricingTests`, `WalletTests`, `EconomyTradingTests`, `EconomyPersistenceTests`, `CommerceCatalogTests`, `CommerceStateTests`, `CommerceServiceTests`, `CommerceDirectSaleTests`, `CommerceBuyRepeatTests`, `CommercePersistenceTests`, `CommerceMenuLayoutTests`, `CommerceDayTransitionTests`, `EconomyCycleSimulationTests`; Contracts `DeterministicRandomContractTests`, `ContainerTransactionContractTests` | preços/qualidades/piso, ledger e idempotência sem duplicação, compras/vendas diretas, venda por slot do inventário real com política do comerciante (pilha inteira/1/metade), sessão de cursor (compra unitária repetida→cursor acumulado, mover/empilhar, devolução atômica, limite/estoque/ouro), repetição por botão direito (`>650` ms/600 ms, inativo/reset, passos de 16 ms, negativo/saturação), guarda de input de 180 ms (compras iniciais/CheckAction/vendas, sem bloquear tiques de repetição), horários/dias/estações/desbloqueios/estoque/limites, ofertas itinerantes determinísticas persistidas, layouts e hit testing (painel compacto sem abas/detalhe/legenda inferior; ofertas com sprite em até 4 linhas visíveis — 2–4 conforme viewport/mochila —, pitch 20–34/ícone 19–32, sem controles de quantidade/ação, barra de rolagem lateral com setas/trilho/polegar arrastável e roda do mouse; inventário real sempre visível no rodapé em 1–3 linhas de 12 slots (12/24/36) com caixa de ouro à esquerda, sem aba Inventário/`FooterClose`; ofertas esgotadas omitidas e feedback no cabeçalho; ausência reflexiva de `BuyTab`/`Detail`/`Feedback`), save/migração, ciclos reais de 28/112 dias e auditoria contábil; `DeterministicRandom` (incluindo `NextSingle`) e `ContainerTransaction` isolados na Engine |
| UI/HUD e menu do jogador | `DemoHudLayoutTests`, `HudCardAtlasTests`, `PlayerMenuTests`, `DemoUiPointerTests`, `CommerceMenuLayoutTests` | Cartão superior do HUD (data/estação/ano, clima, horário e ouro `{0}g` no rodapé) com `GetHudCardBounds`, atlas 128×32, offset da hotbar 17 e recuo em 150%, separado de hotbar/saúde/energia; inventário com fazenda/saldo/data sem Remessa/Ganhos, foco/consumo de ponteiro e layout responsivo; modal de compra compacto sem abas nem legenda inferior, sem estoque/limite visíveis, ofertas esgotadas omitidas, inventário sempre no rodapé em 1–3 linhas (12/24/36), caixa de ouro à esquerda e feedback no cabeçalho |
| Data, transição e snapshots | `DeveloperDateOverrideTests`, `DayTransitionTransactionTests`, `AtmosphereTests`, `SeasonalIntegrationTests`, `DeveloperPanelStateTests` | override sincroniza farming/árvores e clima determinístico; rejeita alvo atrasado/chuva com solo seco sem lançar; cena de despertar recebe a coleção candidata; transação diária preserva snapshots/save; foco/scroll do painel via `ScrollWindow` |
| Entidades | `EntityTests`, `InteractionQueryTests` | identidade, coleção, alcance, desempate |
| Cenas | `SceneManagerTests` | ordem de transição, ownership, reentrância e descarte de cena pendente |
| Calendário/tempo | `GameCalendarTests`, `DemoSaveDataCalendarTests` | 6h–26h, blocos de 10 min, estações/ano, plano de sono/colapso, candidato noturno, scheduler descartado, versão e migração de save |
| Renderização/ordenação | `DepthSortTests`, `SpriteSheetTests` | chave determinística, geometria do atlas |
| Diálogo/UI | `DialogueSessionTests`, `TextWrapperTests` | páginas, Unicode, largura |
| UI de slots | `SlotGridLayoutTests`, `SlotSelectionTests`, `DemoUiStateTests`, `DemoUiPointerTests`, `TooltipPlacementLayoutTests`; Contracts `TooltipPlacementTests` | geometria, hit testing, clamp/wrap, menu modal, hotbar, tooltip puro/integrado, consumo de ponteiro, escala 75–150 e controle do menu |
| Farming | `FarmingContentTests`, `FarmingDomainTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests`, `FarmingWorkloadTests`, `FruitTreePlantingTests` | catálogos e atlas, inventário de 12 slots, crescimento/regrowth, dias, save/load, legado, limites, rejeição de corrupção, frames visuais, carga de 24 células e plantio real de árvores na fazenda/estufa |
| Recursos conversíveis | `ResourceTests` | catálogo v2, ferramenta autorada, hits, estágios, toco, consulta por célula, colisão reidratada e validação negativa |
| Persistência | `JsonSaveStoreTests`, `WorldStateTests` | envelope, versão, limites, preservação do slot e restauração |
| Diagnósticos | `FrameDiagnosticsTests` | contadores e janelas |

### 17.2 Comandos de Validação
Use um SDK .NET 10 compatível com `global.json`; a baseline histórica deste guia foi validada com 10.0.403. Se o SDK estiver em local não padrão, aponte `DOTNET_ROOT`.

```sh
dotnet --version                 # baseline: 10.0.403
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

Em 05/12/2026, a baseline da Fase 24 tinha **1.165 testes aprovados em Debug e Release**, 0 falhas/0 skips. Os números de 511, 669 e 684 citados abaixo são históricos de lotes anteriores e não substituem a contagem atual.

O build usa `TreatWarningsAsErrors`: um warning quebra a compilação. A verificação automatizada da Fase 16E em 16/11/2026 teve **0 warnings e 0 erros** em Debug e Release, e **511 testes aprovados em cada configuração**, 0 falhas, 0 skips. A verificação do Lote 2 da Fidelidade 5.0 repetiu Debug/Release com **669 testes aprovados** em cada configuração, 0 falhas e 0 skips; o Lote 3 elevou o total para **684** nas duas configurações. A CLI `--validate-content` retornou `0` com **0 erros e 0 avisos** na raiz de origem e nas saídas compiladas Debug e Release. Smoke e `--scene-cycles 1000` encerraram com recursos 0/0/0. A repetição válida de `--profile 1800` registrou **0 bytes no draw** nos quatro cenários; o update alocou arrays transitórios do BFS ao replanejar. Os limites dessa medição estão em `docs/PROGRESS.md`.

Na regressão 15E de 14/11/2026, a mesma política de warnings passou com **442 testes** em cada configuração, 0 falhas e 0 skips; os números históricos de smoke, ciclos e perfil daquela etapa permanecem no `docs/PROGRESS.md`.

### 17.3 Como Adicionar um Teste
1. Prefira testar a menor unidade pura: uma função de colisão, uma transição de estado, um parsing.
2. Não crie `Game`/`GraphicsDevice` no teste. Para dependências, use fakes pequenos que implementem `IInputSource<TAction>` ou `ICollisionSource`.
3. Para tempo, passe `TimeSpan` explicitamente; não dependa de relógio real.
4. Para persistência, use um diretório temporário absoluto e limpe no `Dispose`; verifique também os casos `Missing`, `Invalid`, `UnsupportedVersion` e `IoError`.
5. Para ordenação, teste empates com IDs e sequências diferentes; não confie na ordem de entrada.
6. Nomeie o teste pelo comportamento, não pela implementação (`Move_StopsAtWall_WhenDisplacementIsLarge`).
7. Rode Debug e Release; um teste que só passa em Debug pode esconder otimização/ordem.

### 17.4 Smoke Gráfico
O smoke abre a janela real, executa um número fixo de draws e encerra. Use um diretório de save isolado:

```sh
dotnet run --project src/CCChaos.Game --no-build -- \
  --frames 180 --save-directory /tmp/ccchaos-guide-smoke-save
```

Referência observada na 15E em 14/11/2026: código 0, **237 updates / 180 draws**, 0 bytes em update/draw após o aquecimento, recursos de cena 0/0/0 no descarte. O primeiro intervalo mediu 1.160/154.776 bytes de update/draw. Na regressão 16E em 16/11/2026: código 0, **186 updates / 180 draws**, recursos 0/0/0 no descarte e GC 0/0/0 nos intervalos estáveis; o primeiro intervalo mediu 1.440/154.776 bytes. `--frames` conta `Draw`, não `Update`; os números podem diferir por catch-up, foco e transições.

O smoke não prova qualidade visual. Ele prova que o host inicializa, desenha, atualiza, encerra e descarta sem falhar. Para o visual, use a conferência manual (Capítulo 3/README).

### 17.5 Ciclos de Cena
Para detectar vazamento de cenas/texturas e validar o caminho real de transição:

```sh
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --scene-cycles 1000 --save-directory /tmp/ccchaos-guide-cycles-save
```

O modo faz 64 transições de aquecimento e mede 1000, verificando uma cena ativa, uma textura de cena e as entidades esperadas após cada update. Referência da Fase 25: **1.064 updates / 1.059 draws**, código 0, 1000 transições após o aquecimento, cena/textura/entidade `1/1/2`, recursos finais `0/0/0`, luz 0 e canais de áudio 0. O heap e as alocações de transição não são benchmark de FPS; cada ciclo reconstrói a cena e altera o timing.

### 17.6 Perfil de Desempenho
O perfil é um roteiro determinístico de input, não um benchmark genérico. Ele inicia explicitamente na Fazenda (`DemoPerformanceRun.StartingAreaId`) e não herda o mapa inicial de jogo novo; as quatro janelas de amostragem (estável, caminhada, câmera livre e pausa) ficam nos primeiros 1.100 updates; acima disso, o restante do limite de frames permanece ocioso:

```sh
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --profile 1800 --save-directory /tmp/ccchaos-guide-profile-save
```

Aceita 1800–36000 draws (o CLI chama o argumento de `frames`; `FrameLimit` conta desenhos). Ele percorre caminhada, câmera e pausa na Fazenda, separa janelas estáveis de aquecimento/eventos e reporta média, p95 (nearest-rank) e máximo de intervalo, CPU de update/draw e bytes alocados. A Fase 25 mediu **1.804 updates / 1.800 draws**, código 0, recursos 0/0/0 no descarte, `inactiveUpdates=0` e 0 bytes de update/draw nas quatro janelas. O cenário irmão `--profile-atmosphere 1800` exercita chuva noturna, queda de árvore, aração, F5/F9 e duas transições, com pico de 272 partículas e 0 partículas descartadas. Nenhum desses roteiros abre o baú, a cama ou a conversa do NPC; essas interações têm prova automatizada e captura visual pendente. O perfil não é benchmark de GPU e não cobre todos os estados de UI.

Limites da medição:
- CPU de callback não é tempo de GPU; não há contador de GPU.
- O roteiro é específico dos mapas e defaults da demo. Alterar spawn, obstáculos, velocidades ou bindings pode invalidá-lo.
- Não rode outra prova gráfica em paralelo; a Fase 9 documentou um bloqueio inicial atribuído a provas simultâneas.
- Não prometa jitter zero nem desempenho de mundos maiores a partir deste número.
- As alocações de update não são zero quando o BFS replaneja; a referência de zero bytes vale para o draw e para o caminho estável, não para toda a simulação.

### 17.7 Diagnóstico em Runtime
- A preferência **Dicas e diagnósticos** do menu Opções inicia desligada por padrão no fluxo interativo (e em sandboxes novos); com ela desligada, cabeçalho diagnóstico, legenda de controles, dicas e overlay de `F12` ficam ocultos. Preferências salvas explicitamente continuam sendo respeitadas e os modos scripted (`--frames`, `--scene-cycles`, `--profile`) preservam a baseline diagnóstica visível.
- A opção **Corrida automática** (`TitleKey.MenuAutoRun`, `PlayerMenuPreferences.AutoRun`) inicia ligada, inclusive ao carregar `title-options.json` legado sem o campo; com ela ligada, correr é o movimento normal e `Shift` desacelera para caminhada, e desligada `Shift` corre. A alteração é persistida no catálogo local (não no save do mundo) e aplicada ao fechar o menu; `Shift` continua sendo `DemoAction.Sprint` para o modificador de venda no comércio.
- `F2` alterna escala inteira/ajustada.
- `F12` mostra/oculta o painel de diagnósticos quando a preferência está ativada (o overlay também inicia oculto por padrão).
- `F4` alterna câmera seguindo/livre.
- `F5` salva; `F9` carrega.
- O painel mostra FPS/UPS, intervalo entre frames, CPU de update/draw, bytes alocados no intervalo, GC por geração, câmera, escala, cena, cenas/texturas, entidades e trocas.

O texto é atualizado aproximadamente uma vez por segundo e fica **fora** dos trechos medidos. Alocações do próprio painel, logs e apresentação não entram nos bytes de update/draw; leia o número como “o caminho do jogo”, não como “o processo inteiro”.

### 17.8 Lacunas de Validação
- Não há pipeline de CI remoto configurado; os comandos são executados localmente.
- Não há teste automatizado de pixels, áudio ou interação visual; a conferência é manual.
- `dotnet test` não cria dispositivo gráfico; um smoke separado é necessário para o host.
- Windows foi compilado/publicado, mas não executado; não há evidência de runtime Windows.
- Android não tem build nem runtime.
- F5/F9 interativos, a inspeção visual de desvios de navegação e a checklist manual da Fase 14 não foram executados pelo agente; a cobertura de navegação é automatizada, inclusive com grades alteradas diretamente nos testes.

### 17.9 Validação Headless de Conteúdo
A Fase 15 adicionou uma validação executável sem gráficos. Use-a depois de alterar JSON, mapas, props, animação, diálogos ou referências de textura:

```sh
# Raiz explícita (dados de origem)
dotnet run --project src/CCChaos.Game --no-build -- \
  --validate-content src/CCChaos.Game

# Saída compilada, sem caminho (AppContext.BaseDirectory)
dotnet run --project src/CCChaos.Game --no-build -- --validate-content
```

O comando lê `Data/settings.json`, `Data/props.json`, `Data/player-animation.json`, `Data/dialogue.json` e os mapas de `mapFiles`. Ele reutiliza `TiledMapReader` e a semântica compartilhada de `MapAssets.Definition.Read`/`FindLinkErrors`; spawns, transições, NPCs e props seguem as mesmas regras do runtime. Vínculos entre mapas são conferidos por `FindLinkErrors`, e `dialogueId` é comparado com o catálogo carregado de `dialogue.json`. Referências de textura (`textureAsset` e `contentAsset`) precisam existir em `Content/` como fonte ou `.xnb`; PNGs de origem têm as dimensões do IHDR confrontadas com quadros, recortes e o atlas declarado.

Códigos de saída:
- `0`: conteúdo válido; avisos podem existir e não falham.
- `1`: erros de conteúdo; os diagnósticos são impressos e uma linha de falha vai para stderr.
- `2`: uso inválido, argumentos extras ou combinação com `--frames`, `--scene-cycles`, `--profile` ou `--save-directory`.

A saída é textual e determinística (caminho, localização, nome, mensagem e requisito), mas não é um formato legível por máquina. O conteúdo atual passa com **0 erros e 0 avisos**. Limites: assets fixos no código (fonte e áudios), manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG e o caminho `image` do tileset não são validados. Cobertura de glifos e paginação de diálogo continuam no runtime. Não há integração em CI.

---

## Capítulo 18: Boas Práticas, Padrões e Armadilhas Comuns

> **Status:** recomendações derivadas da implementação verificada; não são APIs novas.

### 18.1 Preserve a Fronteira Engine → Jogo
- `CCChaos.Engine` não referencia `CCChaos.Game`. Mantenha essa direção.
- Não coloque regras de fazenda/combate/inventário na engine para “reutilizar depois”.
- O jogo consome apenas API pública; se precisar de algo interno, a abstração está errada.
- Cenas do jogo implementam `IScene`; a engine não registra tipos por reflection nem conhece cenas concretas.

### 18.2 Dados Estritos, Falha Cedo
- Carregue JSON no startup com `UnmappedMemberHandling.Disallow` e valide campos obrigatórios.
- Inclua o caminho do arquivo e o campo inválido na mensagem.
- Rejeite IDs duplicados, dimensões não positivas, recortes fora da textura e referências desconhecidas.
- Não faça “fallback silencioso” para um valor padrão quando o dado é obrigatório; isso esconde erros de conteúdo.
- Trate arquivos de jogo como dados imutáveis; mudanças do jogador vão para o estado/save.

### 18.3 Ownership e Descarte
- `ContentManager` é o dono de texturas, fontes e sons; cenas apenas emprestam.
- Quem cria um recurso (`Texture2D`, `AudioChannel`, `RenderTarget2D`) é quem o descarta.
- `Dispose` deve ser idempotente e seguro após falha parcial.
- Não descarte assets emprestados; não guarde `Texture2D` em DTO de save.
- Ao trocar uma textura procedural em `DeviceReset`, crie a nova antes de descartar a antiga e trate falha.

### 18.4 Zero Alocação no Frame Estável
O objetivo é “zero alocações no caminho medido quando nada muda”, não “zero alocações em qualquer situação”. Para chegar lá:
- Pré-aloque buffers de desenho e reutilize um contador de fatia.
- Ordene apenas a fatia ativa com `Array.Sort(buffer, 0, count)`.
- Evite LINQ, `foreach` sobre interfaces que boxeiam, closures, `string.Format`/interpolação e `ToString()` no draw.
- Reutilize `StringBuilder` para diagnósticos.
- Não meça texto/quebre linha a cada frame; prepare no carregamento.
- Cuidado com `foreach` sobre `Dictionary`/`List` em caminhos quentes: prefira arrays e índices.
- Meça com `--profile` e o painel; não confie só em inspeção.
- Planeje navegação BFS sob demanda: a busca aloca arrays transitórios proporcionais às células. O caminho estável de desenho/ordenação pode ser zero, mas o replanejamento não deve ser tratado como zero.

### 18.5 Determinismo
- Use IDs estáveis e comparação ordinal (`StringComparer.Ordinal`).
- Ordene por uma chave completa: `FeetY`, `Id`, `PartIndex`, `Sequence`. Nunca dependa da ordem de um `Dictionary`.
- Atualize comportamentos na ordem dos dados autorados, não na ordem do buffer de desenho.
- Use `TimeSpan`/ticks e um clock de simulação; evite `DateTime.Now` para regras.
- Teste empates e reinicializações.

### 18.6 Tempo e Input
- O loop é fixed timestep de 60 UPS; use `elapsed.TotalSeconds` para movimento.
- O dia de jogo é derivado de `SimulationClock.WorldTicks`; não crie um segundo relógio. A janela jogável 06:00–26:00, o calendário de 4×28 dias e o despertar às 6h pertencem ao Game.
- Fim de dia é uma transação: prepare candidato, valide, grave e só então publique. `DiscardDue` remove eventos vencidos; eventos do próximo dia permanecem.
- `SceneManager.Update` rejeita tempo negativo.
- Amostre input uma vez por update; use `IsPressed` para ações de borda e `IsHeld` para movimento.
- Respeite o `GameplayInputGate` em qualquer modal; solte as ações antes de retomar.
- Desabilite a fonte de teclado quando a janela perde foco.
- Não assuma que todo frame terá exatamente 16,67 ms; catch-up pode executar mais de um update por draw.

### 18.7 Save e Load
- Versione o envelope; campos novos devem ser opcionais ou ter migração.
- Valide tudo antes de aplicar; um save inválido não pode destruir a sessão.
- Use `JsonSaveStore` em vez de `File.WriteAllText` para ter envelope, limite e publicação atômica.
- Lembre que a publicação atômica local não garante durabilidade contra queda de energia.
- Não coloque segredos, caminhos absolutos de máquina ou recursos gráficos no save.
- Use um diretório absoluto e isolado em testes (`--save-directory`).

### 18.8 Mapas e Conteúdo
- Edite no Tiled, exporte `.tmj` e mantenha o subset: finito, ortogonal, `right-down`, tilesets embutidos, arrays de GIDs.
- O primeiro `firstgid` é 1; faixas não podem se sobrepor.
- `targetMap` é o `mapId`, não o nome do arquivo.
- Marque `solid` nos tiles corretos; o footprint de um prop precisa estar sólido no mapa.
- Não passe `.tmj` pelo MGCB; copie `Data/**` para a saída.
- Valide spawns, portais e NPCs no startup, antes da primeira cena.

### 18.9 Estilo e Manutenção
- Identificadores, APIs, campos JSON e nomes de arquivos em inglês; comentários e documentação em pt-BR.
- Mantenha nullable e `TreatWarningsAsErrors`; não suprima warning sem justificativa.
- Prefira tipos pequenos e explícitos a “helpers” genéricos.
- Comente decisões e invariantes, não o óbvio.
- Atualize os documentos autoritativos quando o comportamento mudar; o guia não substitui PROGRESS/ARCHITECTURE/DECISIONS.

### 18.10 Armadilhas Comuns

| Sintoma | Causa provável | Correção |
|---|---|---|
| `ArgumentException: A área inicial está obstruída ou fora do mapa.` | `TileCollision.Move` recebeu posição dentro de parede ou fora dos limites | Corrija o spawn/save; valide antes de mover |
| Personagem atravessa parede | Deslocamento aplicado sem `Move` ou comportamento próprio | Use `TileCollision.Move` com a AABB correta |
| Objeto colocado sem colisão | Atualizou o visual mas não `DynamicObstacleGrid` | `TryAdd` → `AddObstacle` na mesma ação |
| Objeto removido, colisão permanece | Não chamou `RemoveObstacle` ou footprint errado | Remova com a mesma pegada usada na adição |
| Objeto “ressuscita” ao trocar de área | Estado salvo apenas no campo da cena | Guarde em `AreaWorldState`/host |
| Save carrega versão antiga e falha | Campo obrigatório novo ou versão incrementada | Torne opcional ou migre; teste compatibilidade |
| Save “some” após fechar | Diretório diferente/relativo | Use caminho absoluto e `--save-directory` consistente |
| Diálogo fecha e o personagem anda | Ação residual após modal | Use `GameplayInputGate` e solte as ações |
| Muitas alocações no draw | `string.Format`, LINQ, `foreach` boxeado | Pré-aloque, reutilize buffers, meça |
| Texto com acento quebrado | Fonte sem glifo ou normalização ausente | Valide cobertura; normalize NFC no catálogo |
| Áudio não toca em CI | Sem hardware/ALSA | Fallback só para `NoAudioHardwareException`; teste local |
| Cena não troca imediatamente | `RequestChange` é deferido | Espere o próximo `Update`; não desenhe a nova antes |
| `InvalidDataException` no mapa | Recurso fora do subset | Exporte no formato suportado; leia a mensagem |
| `ContentLoadException` | Asset não declarado no `.mgcb`/caminho errado | Confira `Content.mgcb` e `Content.RootDirectory` |

---

## Capítulo 19: Limitações Atuais e Roadmap de Desenvolvimento

> **Status em 31/12/2026:** HEAD `8aecbef`; a **Fase 32 — Revisão estrutural e técnica abrangente** foi encerrada e aceita pelo proprietário em 31/12/2026 (commit `9cbd1d9` da tag anotada `phase-32`, `main` e tag no `origin`), com identidade de versão **0.3.2**. Sobre essa HEAD, a **Fase 33 — Auditoria técnica, evolução compatível da Engine e amostra independente** foi **executada** em 31/12/2026 e aguarda revisão/aceite do proprietário (commit local criado em 31/12/2026, sem tag/push). Verificação da Fase 33: **2.083/2.083** testes em Debug e Release, builds 0/0, amostra Release isolada em duas execuções com save/captura rc=0, `--validate-content` 0/0, smoke do Game isolado rc=0 e `--profile 1800`/`--scene-cycles 2` rc=0 após a correção de `F33-004`; `F32-002` corrigido com cache por revisão no desenho de forragem (2.752 B/frame → 0 B/1.000 chamadas). A revisão manual/interativa e a aprovação estética permanecem `NOT VERIFIED`; a Fase 34 não está autorizada. Consulte [PROGRESS.md](PROGRESS.md), [ARCHITECTURE.md](ARCHITECTURE.md), [DECISIONS.md](DECISIONS.md), `docs/phases/33/` e [GITHUB_READINESS.md](operations/GITHUB_READINESS.md) (auditoria histórica de 05/12/2026 com atualização de estado de 31/12/2026).

### 19.1 Estado Atual

| Área | Estado | Limite principal |
|---|---|---|
| Engine reutilizável | Implementada e comprovada por segundo consumidor independente | Cenas, mapas Tiled, colisão, entidades, input composto, targeting, animação, áudio, câmera, UI de slots, navegação BFS, relógio/scheduler, persistência JSON, combate genérico e diagnóstico; a amostra `CCChaos.Engine.PortabilitySample` usa o núcleo sem referenciar o Game |
| Amostra independente | Implementada e verificada tecnicamente (Fase 33, aguardando revisão/aceite) | `Lumen Drift`: dois mapas Tiled próprios, sessão pura, save/load JSON próprio, host MonoGame com captura e descarte; 25 testes próprios + 18 contratos Engine-only novos + 4 de forragem; sem arte PNG/áudio e sem aprovação visual |
| Jogo de demonstração | Implementado até a Fase 32 (aceita em 31/12/2026, tag `phase-32`; versão 0.3.2) | Fazenda com borda natural, casa compacta 12×11, estufa separada, agricultura, inventário real 12/24/36, itens no chão com coleta e notificações, recursos, NPCs, baú de 36 slots, treino diagnóstico, título, perfis, menu do jogador, economia/lojas/comércio itinerante, remessa diária, HUD superior/cartão e ouro; pesca com lançamento por carga, fisgada por timing, minijogo, equipamento, covos, coleção e tesouros; coleta silvestre em sete mapas ecológicos; arte final pendente |
| Interface | Parcial | Funcionam inventário, opções, mapa, título, diálogo, hotbar/HUD e as abas Inventory, Social (lista de NPCs), Map, Collections (Peixes), Options e Exit; Skills, Crafting, Animals e Powers seguem parciais/placeholders explícitos |
| Conteúdo | Parcial | Mapas e assets originais/provisórios; sete mapas ecológicos, estufa e recursos atuais; sem elenco completo, festivais ou áudio final |
| Persistência | Implementada | Save JSON versionado por perfil, aditivo e com migrações; sem checksum, criptografia, autosave contínuo ou sincronização em nuvem |
| Plataformas | Linux x64 executado; Windows x64 cross-published | Execução Windows não verificada; Android/macOS fora do escopo atual |
| Co-op/multiplayer | Removido do escopo | Não há rede, servidor ou segundo jogador |
| Distribuição | Pipeline local (`scripts/publish.sh`); pacotes 0.3.2 em `artifacts/release/0.3.2/` | Pacotes self-contained não publicados; sem updater, code signing ou loja; Windows empacotado não executado |

A baseline da Fase 25 tinha **1.194 testes** em Debug e Release; após a Fase 29 foram **1.736**, após a Fase 30 **1.825** no corte final aceito (tag `phase-30`) e após a Fase 31 **1.895**. Em 31/12/2026 a revisão pós-aceite da Fase 31 passou a **2.032/2.032** testes (sete mapas ecológicos, 15 capturas) e o encerramento da Fase 32 fixou a baseline atual em **2.036/2.036** testes em Debug e Release (0 falhas/skips), builds 0 warnings/0 erros, `--validate-content` 0 erros/0 avisos, `--phase31-capture` Release isolado rc=0 (15 PNGs) e pacotes locais 0.3.2 verificados. A Fase 33, executada em 31/12/2026 sobre a HEAD `8aecbef`, elevou a suíte para **2.083/2.083** testes em Debug e Release (2.036 anteriores + 47 novos: 25 da amostra/arquitetura, 18 contratos Engine-only e 4 de forragem), com builds 0/0, `--profile 1800`/`--scene-cycles 2` rc=0 e `F32-002`/`F33-004` remediados; o aceite da Fase 33 permanece pendente. Contagens e resultados devem ser reconfirmados na HEAD usada, não presumidos a partir deste capítulo.

### 19.2 Limitações Técnicas

- **Sem física:** `TileCollision` resolve AABBs contra uma grade; não há gravidade, impulso, plataformas móveis ou resposta entre corpos.
- **Sem ECS:** `Entity` representa identidade, posição e tamanho; comportamento é composto no jogo.
- **Navegação restrita:** BFS determinística em quatro direções para agentes de 1×1 tile; sem A*, navmesh, custo por terreno, diagonais, suavização ou ocupação entre agentes.
- **Tempo e clima game-owned:** `SimulationClock` e o scheduler são mecanismos da Engine; calendário, sono, colapso, virada de dia e clima (`ValleyWeather`/`WeatherKind`: Sunny, Rain, Wind, Storm, Snow) são políticas do Game. Não há festivais nem rotina geral/agenda ampla de NPCs.
- **Sem framework genérico de ferramentas:** `TargetResolver` fornece targeting; elegibilidade, alcance, custo e mutações continuam no Game.
- **UI específica:** a Engine fornece geometria/seleção de slots, foco e utilidades de texto; o menu, HUD, título e diálogo são do jogo. Não há framework de widgets.
- **Conteúdo parcial:** o menu tem dez abas; Inventory, Options, Map, Exit, Social (lista de NPCs) e Collections (Peixes) têm função real; Skills, Crafting, Animals e Powers seguem parciais/placeholders. Não há culinária, máquinas, missões, museu, XP/profissões ou relacionamentos completos.
- **Sem hot reload ou streaming:** mapas e JSON são carregados no startup; todos os mapas da demo ficam em memória.
- **Sem threading ou save assíncrono:** `JsonSaveStore` é síncrono e não deve rodar no caminho por frame.
- **Sem criptografia/checksum:** saves são JSON legível; não armazene dados sensíveis.
- **Durabilidade limitada:** a escrita é atômica, mas queda de energia pode perder o último save.
- **Sem validação visual/áudio automatizada:** a suíte não compara pixels nem saída de áudio.
- **Validação de conteúdo limitada:** a CLI não cobre todos os assets fixos no código, dimensões de `.xnb`, glifos, paginação ou o caminho `image` de todos os tilesets.
- **Sem estabilidade de API:** a Engine e o Game evoluem juntos; não há promessa de API congelada.

### 19.3 Plataformas e Evidência

| Plataforma | Estado | Evidência |
|---|---|---|
| Linux x64 | Executado | Build, testes, conteúdo, smoke gráfico, perfil e pipeline de publicação |
| Windows x64 | Não verificado em runtime | Cross-publish `win-x64`; requer validação em uma máquina Windows |
| Android | Fora do escopo atual | Sem projeto, build ou runtime |
| macOS | Não verificado | Sem build ou teste registrado; não presuma suporte |

Pacote self-contained dispensa o SDK .NET no destino, mas ainda depende de driver OpenGL, bibliotecas nativas do sistema, áudio e permissões de arquivo. Publicar não prova execução. O pipeline local `scripts/publish.sh` gera pacotes self-contained 0.3.2 para linux-x64 e win-x64 em `artifacts/release/0.3.2/`; Windows continua cross-published e não executado.

### 19.4 Roadmap e Limites de Autorização

O Master Development Plan 3.0 e as decisões registradas continuam sendo as referências de planejamento. A **Fase 32** está encerrada e aceita (versão 0.3.2), com commit `9cbd1d9` marcado pela tag `phase-32`, `main`/tag no `origin`. Em 31/12/2026 a **Fase 33** foi executada sobre a HEAD `8aecbef` (auditoria, dois `EXTEND` compatíveis e amostra independente; ver `docs/phases/33/`) e aguarda revisão/aceite do proprietário; **as Fases 34+ não estão autorizadas**, o bloco originalmente planejado como Fase 32 (Minas) não foi executado e aguarda decisão do proprietário sobre numeração/escopo, e este guia não define cronograma, escopo ou promessa de release.

Trabalho futuro precisa de autorização explícita e deve priorizar correção, fidelidade funcional verificável, integridade de save e estabilidade antes de apresentação. Candidatos já registrados, sem autorização automática:

1. concluir ou remover placeholders do menu, com regras e testes reais;
2. ampliar conteúdo e sistemas de jogo somente após decisão de escopo;
3. melhorar validação headless e cobertura de integração;
4. verificar execução física em Windows;
5. resolver licença, canal de segurança e publicação antes de abrir o repositório.

### 19.5 O Que Não Prometer

- Não prometa “zero alocações” ou 60 FPS em qualquer hardware; meça o cenário concreto.
- Não prometa paridade completa com Stardew Valley, estabilidade de API ou suporte universal.
- Não prometa Windows, Android ou macOS sem execução real na plataforma.
- Não prometa mapas Tiled completos, física, ECS, A*, navmesh ou ocupação entre agentes.
- Não prometa que todas as abas do menu são funcionais; várias são placeholders.
- Não prometa que `--validate-content` cobre todo o conteúdo ou que um smoke gráfico prova visuais/áudio.
- Não prometa autosave contínuo, criptografia, nuvem, co-op ou atualizações automáticas.

---

## Capítulo 20: Fluxo de Trabalho Prático de Desenvolvimento

> **Status:** fluxo baseado nos comandos e na estrutura reais do repositório. Não há template oficial de jogo; as etapas de “novo projeto” são manuais.

### 20.1 Preparar o Ambiente
```sh
git clone <URL-DO-REPOSITORIO> CCChaos
cd CCChaos

dotnet --version   # compatível com global.json; baseline validada: 10.0.403
dotnet tool restore
dotnet restore CCChaos.sln
```

Requisitos: SDK .NET 10 compatível com `global.json`, Git, driver OpenGL funcional para modos gráficos e as bibliotecas nativas do MonoGame DesktopGL. Linux x64 é a plataforma executada; Windows x64 é cross-published, não runtime verificado. Se o SDK estiver fora do caminho padrão, aponte `DOTNET_ROOT` para a instalação.

```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
```

### 20.2 Validar o Repositório
```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game -c Debug --no-build -- \
  --validate-content src/CCChaos.Game
dotnet run --project src/CCChaos.Game -c Debug --no-build -- \
  --frames 180 --save-directory "$(mktemp -d /tmp/ccchaos-guide-smoke.XXXXXX)"
```

A validação de conteúdo não abre janela. O smoke gráfico precisa de uma sessão gráfica; se não abrir, verifique display/Wayland/XWayland, driver OpenGL e `DOTNET_ROOT`. Use sempre um diretório de save isolado.

A amostra independente da Fase 33 pode ser verificada sem tocar em `CCChaos.Game`:

```sh
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- --version
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- \
  --frames 330 --save-directory "$(mktemp -d /tmp/ccchaos-drift-smoke.XXXXXX)" \
  --capture /tmp/ccchaos-drift-capture.png
```

Ela referencia somente `CCChaos.Engine` + MonoGame DesktopGL, usa mapas/save próprios (`drift-save.json`) e tem testes em `tests/CCChaos.Engine.PortabilitySample.Tests`. Execute-a também duas vezes no mesmo diretório isolado para provar `Loaded`/`loadedFromSave=True`; a captura PNG prova dimensões, não aprovação visual.

### 20.3 Criar um Projeto de Jogo
Não existe `dotnet new ccchaos-game`. O caminho manual:
1. Crie um projeto `net10.0` (exe) e adicione `MonoGame.Framework.DesktopGL` 3.8.6 e `MonoGame.Content.Builder.Task` 3.8.6.
2. Adicione uma `ProjectReference` para `src/CCChaos.Engine/CCChaos.Engine.csproj` (ajuste o caminho relativo).
3. Copie o padrão de `Content/` e `Data/` da demo; declare os assets no `Content.mgcb` e copie `Data/**` para a saída.
4. Crie uma classe `Game` com `GraphicsDeviceManager`, `Content.RootDirectory = Path.Combine(AppContext.BaseDirectory, "Content")`, `IsFixedTimeStep = true` e `TargetElapsedTime = 1/60 s`.
5. No `LoadContent`, carregue assets uma vez e crie `SpriteRenderer`, `SceneManager` e a primeira cena.
6. No `Update`, amostre input uma vez, aplique o gate modal e chame `_scenes.Update`.
7. No `Draw`, use `BeginFrame`/`BeginWorld`/`EndPass`/`BeginUi`/`EndFrame`; se `BeginFrame` retornar `false`, não inicie passes.
8. No `UnloadContent`/`Dispose`, descarte o `SceneManager` e o `SpriteRenderer`; não descarte assets do `Content`.
9. Adicione um smoke `--frames N` desde o início para provar o ciclo de vida.

O Capítulo 5 tem o esqueleto comentado; ele foi inspecionado, não compilado como projeto separado. Para um segundo consumidor real da Engine, o caminho mais novo e verificado é a amostra `src/CCChaos.Engine.PortabilitySample` (host + sessão pura + save próprio + testes), sem copiar conteúdo do Game; consulte **`docs/phases/33/NEW_GAME_GUIDE.md`** para o guia passo a passo e `docs/phases/33/ENGINE_CAPABILITY_PARITY.md` para o que a Engine já cobre e o que continua específico de cada jogo.

### 20.4 Adicionar um Asset/Objeto de Cenário
Exemplo: uma nova árvore.
1. Crie/edite o PNG em `Content/Textures/` e declare no `.mgcb` (Color, sem mipmaps, premultiplicado).
2. Adicione a definição em `Data/props.json` com `sourceX`, `sourceY`, `width`, `height`, `footprintWidth`, `footprintHeight`.
3. Valide dimensões e recorte no `PropAssets.Load`; o footprint não pode exceder a área visual.
4. Coloque o objeto no `.tmj` como `type: "prop"`, com um retângulo igual ao footprint e alinhado à grade, e as propriedades obrigatórias `entityId` (ID único e estável) e `propId` (chave em `props.json`). Marque o footprint como sólido na camada de colisão.
5. Confira `MapAssets`/seu loader: o objeto precisa estar contido no mapa, o footprint precisa ser sólido e o recorte válido.
6. Adicione ao buffer de desenho com `DepthSortKey` de `FeetY` e desenhe com `VisualOffset` arredondado.
7. Teste: colisão no footprint, passagem atrás/na frente, save/load e troca de área; rode `--validate-content` para conferir vínculos e dimensões.
8. Se o objeto for colocável em runtime, adicione a definição ao catálogo de props e valide `CanPlace` + AABB do jogador/NPCs/portais/spawns.

### 20.5 Adicionar uma Cena/Área
1. Crie o `.tmj` no Tiled com `mapId`, camadas de tiles, `spawn` e `transition`.
2. Registre o arquivo em `mapFiles` e o nome em `text.sceneNames` na mesma ordem.
3. Garanta que cada `targetMap` seja um `mapId` registrado e cada `targetSpawn` exista e esteja livre.
4. Carregue o mapa no startup, valide links e crie o `TileMapRenderer` com as texturas na ordem dos tilesets.
5. Ao entrar, crie a cena com o `AreaWorldState` da área e hidrate a colisão no construtor.
6. Teste transições nos dois sentidos, spawns, colisão, profundidade e persistência de objetos.

### 20.6 Adicionar uma Mecânica de Gameplay
Siga o checklist do Capítulo 16:
- Defina o estado no host, não na cena.
- Valide entrada e referências antes de mutar.
- Atualize estado autoritativo, colisão e visual nessa ordem.
- Adicione ao save com campo opcional/versão.
- Escreva testes puros para as regras.
- Rode smoke/perfil se a mecânica entrar no caminho por frame.

### 20.7 Depurar Problemas Comuns
| Problema | Verificação |
|---|---|
| Janela não abre | `DISPLAY`/`WAYLAND_DISPLAY`, driver OpenGL, `DOTNET_ROOT`, execute a partir da raiz ou do publish |
| Tela preta | `BeginFrame` retornou `false`? Há cena ativa? O primeiro `Update` já rodou? |
| `ContentLoadException` | Asset no `.mgcb`? Caminho relativo a `Content.RootDirectory`? Build gerou `.xnb`? |
| `InvalidDataException` de mapa | Subset Tiled, `firstgid`, camadas completas, propriedades, `mapId` |
| Personagem preso | Spawn dentro de parede; save inválido; AABB maior que o corredor |
| Não coloca objeto | `CanPlace` falso, AABB do jogador/NPC, portal/spawn, footprint errado |
| Não remove prop autorado | Comportamento esperado: apenas objetos de runtime são removíveis |
| Diálogo não abre | Alcance, `InteractionQuery`, portal pendente, cena em stress check |
| Tecla não responde | Binding ausente, janela sem foco, `Enabled=false`, gate modal |
| Save inválido | Versão, campos obrigatórios, área/NPC/objeto desconhecido, colisão |
| Save não persiste | `--save-directory` diferente, diretório sem permissão, falha de I/O |
| Alocações no frame | Strings/LINQ/foreach/closure no update/draw; meça com `--profile` |
| Transição não acontece | `RequestChange` é deferido; veja o próximo `SceneManager.Update` |
| Vazamento de cena/textura | `Dispose` da cena, textura procedural, evento `DeviceReset` |

### 20.8 Checklist Antes de um Commit/Release
- [ ] `dotnet build CCChaos.sln -c Debug` e `-c Release` com 0 warnings/erros.
- [ ] `dotnet test --solution CCChaos.sln -c Debug` (e Release, se aplicável) sem falhas/skips.
- [ ] `--validate-content` com código 0 e sem erros após alterar dados, mapas ou assets.
- [ ] Smoke `--frames 180` com código 0 e recursos 0/0/0 no descarte.
- [ ] `--scene-cycles 1000` se você mudou lifecycle/cenas/assets.
- [ ] `--profile` em Release se alterou o caminho por frame; compare com a referência e explique diferenças.
- [ ] Save/load round-trip, save antigo e save inválido testados.
- [ ] Conferência manual de controles, colisão, profundidade, diálogo, áudio e foco.
- [ ] `scripts/publish.sh` em saída nova; inspecionar manifestos e conteúdo.
- [ ] Documentos autoritativos atualizados (PROGRESS/ARCHITECTURE/DECISIONS/README) quando o comportamento mudar.
- [ ] Nenhum asset/dado temporário, save de teste ou artefato de build versionado por engano.

### 20.9 Próximos Passos
Para um desenvolvedor novo, a sequência mais segura é:
1. Rodar a demo e reproduzir os controles do README.
2. Ler `docs/ARCHITECTURE.md` e `docs/DECISIONS.md` para entender os limites.
3. Escolher **uma** primitiva (mapa, colisão, cena, save) e escrever um teste pequeno.
4. Construir uma área mínima e um personagem que se move com `TileCollision`.
5. Adicionar um objeto colocável com `AreaWorldState` + `DynamicObstacleGrid`.
6. Adicionar save/load e validar compatibilidade.
7. Só então partir para gameplay de gênero — mantendo o estado no host e as regras no jogo.

### Extensão neutra da Engine — áreas e contêineres

A Fase 25 prova que um host novo pode usar a Engine sem `CCChaos.Game`, sem catálogo de fazenda e sem assumir duas áreas. O exemplo executável está em `tests/CCChaos.Engine.Contracts.Tests` e o fixture neutro em `tests/CCChaos.Engine.Contracts.Tests/Fixtures/neutral-areas.json` (`warehouse`, `hall`, `garden`; token/crate; duas capacidades).

```csharp
using CCChaos.Engine.Containers;
using CCChaos.Engine.World;

var graph = new AreaGraph();
graph.Register(new AreaNode("warehouse", "door", "dock"));
graph.Register(new AreaNode("hall", "lobby"));
graph.Register(new AreaNode("garden", "gate"));
graph.Connect("warehouse", new AreaLink("northDoor", "hall", "lobby"));
graph.Connect("hall", new AreaLink("westDoor", "garden", "gate"));
graph.ValidateReachable("warehouse", "door");
AreaDestination destination = graph.Resolve("warehouse", "northDoor"); // hall/lobby

var policy = new FixedContainerPolicy(defaultMaxStack: 99, maxStacks: new Dictionary<string, int>
{
    ["token"] = 99,
    ["crate"] = 1,
});
var crate = new ItemContainer(6, policy);
var backpack = new ItemContainer(12, policy);
crate.Restore([new ItemStack("token", 40), new ItemStack("crate", 1)]);
TransferResult result = ContainerTransfer.Transfer(crate, 0, backpack, 0, requestedQuantity: 15);
// result.Outcome == PartiallyMoved; crate fica com 25 e backpack com 15.
```

As políticas são injetadas pelo host: aceitação, limite por item, empilhamento e capacidade pertencem ao jogo ou ao aplicativo. A Engine não interpreta “token”, “crate”, agricultura, clima ou layout de UI. Para operações sobre um ou mais contêineres com revisão esperada, use o plano transacional da Engine:

```csharp
var transaction = ContainerTransaction.Begin();
transaction.Add(backpack, new ItemStack("token", 10));
transaction.Remove(crate, 0, 5, out ItemStack? removed);
if (transaction.Validate().Succeeded)
{
    ContainerCommitResult commit = transaction.Commit();
}
```

`Begin` captura as revisões dos contêineres tocados; `Add`, `Remove` e `Transfer` alteram apenas cópias de trabalho e validam os candidatos. `Validate` não consome o plano; `Commit` revalida todas as revisões esperadas e aplica os snapshots alterados de forma atômica. Se algum contêiner mudou, se o plano já foi confirmado ou se um candidato ficou inválido, o commit devolve `StaleState`/falha sem mutar nenhum contêiner; um segundo `Commit` não reaplica a operação. O teste executável está em `tests/CCChaos.Engine.Contracts.Tests/ContainerTransactionContractTests.cs`, que referencia somente a Engine. Para o fluxo real de um baú, `ChestSession` adapta `ItemCatalogContainerPolicy` ao inventário de 12 slots e ao baú de 36, usando `ContainerTransaction`, conferindo a revisão do inventário em `Inventory.PublishMenuEdit` e compensando snapshots de baú/cursor em falha de publicação. `ContainerCursor` aceita uma `IContainerPolicy` opcional: com `Held` vazio, `TryPickup` retira a quantidade pedida; com `Held` preenchido, só acumula retiradas de pilha compatível (`CanStack` + atributos/qualidade) até `MaxStack`, sem mutar em recusa. `TryPlace`/`TryReturn` verificam a capacidade inteira antes de transferir, de modo que destino sem espaço recusa atomicamente sem mover parcialmente. No inventário, `InventoryEdit.Transfer(single:true)` com cursor ocupado retira 1 de um slot compatível e acumula no cursor; slot vazio, item/qualidade diferente ou cursor cheio são no-op (clique direito nunca deposita no slot). Para áreas reais, `MapAssets` e `SceneManager` continuam responsáveis por carregar mapas e publicar cenas. Áreas futuras como cidade ou praia devem ser registradas pelo Game com IDs e pontos de entrada estáveis; a Engine fornece a navegação e a validação, não o conteúdo.

O guia termina aqui. Para o estado exato do projeto, consulte sempre [PROGRESS.md](PROGRESS.md); para decisões e limites, [ARCHITECTURE.md](ARCHITECTURE.md) e [DECISIONS.md](DECISIONS.md); para comandos e controles, [README.md](../README.md).

### Fluxo de combate e persistência 19C

- Adicione cada instância da Arena por ID estável em `Data/enemies.json`. Valide a posição autorada e a recompensa contra o mapa e o catálogo de itens. O quadro original da Gosma ocupa o frame 29. O gerador `scripts/art/generate_combat_art.py` preserva os frames 0–28 na execução padrão.
- Use `ArenaVisit` como fonte de HP, posição e pickup dos inimigos da Arena. Construa `GreenGel` com a vida da visita e a grade local reservando os spawns do jogador. O executor informa a derrota no Update. A coleta por proximidade e linha de visão ocorre após simulação estável e após verificar que o update não abriu um modal ou portal.
- Valide o snapshot de combate junto aos demais dados antes de publicar uma sessão. Ao restaurar, a IA, o recuo e o golpe começam neutros. A entrada na Arena protege o jogador por 500 ms. O save noturno persiste os HP de despertar no mesmo candidato de farming, inventário e calendário.
- O perfil padrão começa na Fazenda. Para medir o cenário de combate real no loop do MonoGame, execute `./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-25-combat-profile.XXXXXX)" --profile-arena 1800`; o nome histórico `--profile-arena` permanece por compatibilidade, mas o encontro ocorre na clareira de treino da Fazenda. A execução visual interativa equivalente é `./play --release -- --combat-demo --save-directory "$(mktemp -d /tmp/ccchaos-25-combat.XXXXXX)" --frames 1800`. Os contadores são observados na cena. Consulte o roteiro manual em [PROGRESS.md](PROGRESS.md) para teclado/mouse físicos e inspeção visual.

### Autoria de atmosfera

Em Tiled, declare `climate` como texto no mapa com um dos valores `outdoor`, `indoor` ou `protected`. Um objeto pontual visível do tipo `light` precisa de nome único na área e das propriedades `radius` (px de mundo, positivo, até 2048), `rgb` (seis dígitos hexadecimais) e `intensity` (0–1). O renderer considera até 32 luzes por área. A casa da fazenda também usa um ponto `weatherForecast`, interagível pelos controles contextuais existentes.

Por exemplo, a Fazenda declara `porchLight` junto à porta em (1312, 192), raio 96, `ffd59a` e intensidade 0,82. As áreas antigas citadas em seções históricas deste guia foram retiradas do conteúdo de produção. Os atlas `TerrainSeason1–3`, `FarmTerrainSeason1–3` e `FarmPropsSeason1–3` mantêm as dimensões dos originais. Primavera usa o original. O atlas legado `Props.png` permanece compartilhado e mantém dimensões, posições e crops; em 18/12/2026, sob autorização explícita do proprietário, apenas os recortes de baú, casa e cama foram refinados visualmente pelo agente (demais recortes preservados; aprovação estética pendente). O gerador `scripts/art/generate_atmosphere_art.py` produz variantes regionais, efeitos, poses e dois WAVs determinísticos. A matriz de poses tem quatro direções nas colunas, três fases por ferramenta e pivô dos pés comum.

`worldParticleCapacity` e `atmosphereParticleCapacity` em `settings.json` têm defaults 512 e 256, com faixa 1–4096. Ao adicionar efeitos, use o resultado do executor e emita somente após a mutação aceita. Chamar `Draw`, reidratar/clonar sessão ou recriar a cena não produz eventos anteriores. Use `BeginOverlay` após o passe de luz para indicadores que devam ficar legíveis sob a noite. Consulte o roteiro e o perfil da Fase 20 registrados em [PROGRESS.md](PROGRESS.md).

### Provas de transação e diagnóstico da Fase 21

Use `RequestChange` para trocas comuns. Se a publicação depender de escrita ou validação, construa um candidato com dependências próprias e chame `PrepareChange` antes de publicar o arquivo. Descarte pelo SceneManager após preparação bem-sucedida. Se a preparação falhar, descarte no chamador. Faça a publicação por `CommitPreparedChange` sem repetir `Enter`. A ativação de um candidato não deve alterar referências ou coleções da sessão viva. Use a mesma regra em testes headless com um `IScene` mínimo.

Passe um diretório exclusivo para cada execução que grava saves. `dotnet test --solution CCChaos.sln -c Debug --no-build -- --filter-class '*SeasonalIntegrationTests' '*SaveCompatibilityIntegrationTests'` roda a simulação prolongada e a matriz de compatibilidade após o build Debug. A simulação usa o relógio e a transação de dia de produção. A cena gráfica é substituída apenas na fronteira do runner. O replay abre o checkpoint do fim do inverno e faz os dois últimos dias em outro arquivo.

No perfil, `PROFILE_STAGE` informa contagem, soma e máximo por etapa. Em consulta comparativa, use os campos de contagem, foco e janelas de `PROFILE`. Use os contadores por área do modo de ciclos para verificar propriedade de cenas e canais e desligamento do loop em áreas cobertas. O modo de ciclos é diagnóstico de vida útil. Cargas e redimensionamentos fazem parte desse cenário.

### Autoria de páginas e slots do título

As páginas em `Presentation/UI/Title` são Main, New, Load, Coop, Language e Credits. New dá acesso a FarmTypes e Advanced. Quit e Delete pedem confirmação; Delete apaga definitivamente o save selecionado. Loading publica uma cena de gameplay ou retorna à página de origem. O menu interno oferece retorno confirmado a Main. `TitleLayout` trabalha no espaço lógico de UI e a conversão de ponteiro usa o `PresentationLayout` apresentado. Conserve os rótulos nas duas tabelas de `Data/title-text.json`. O validador lê o mesmo parser do runtime. O carregamento gráfico valida a cobertura de glifos.

A paisagem desenha em 480×270 com câmera de apresentação, seguida pelo passe de controles na escala UI. A placa e a linha de quatro botões derivam da largura lógica. Utilitários ficam no canto inferior direito. Os painéis compactam suas larguras e alturas e a lista pagina de acordo com o espaço. As duas texturas de título são do ContentManager.

Use `--save-root` para ensaios de catálogo e `--save-directory` para ensaios de compatibilidade por slot. Em `--title-profile`, diferencie a janela estável da navegação com capturas. Use `--title-cycles` para vida útil, e `--title-reopen` para carregar novamente os dois snapshots após reiniciar o processo. Os roteiros acionam a lógica dos controles e da sessão, com input físico verificado separadamente.

### Evolução da próxima distribuição desktop

Adicione código normalmente aos projetos. Declare conteúdo em `Content.mgcb` ou às regras de cópia MSBuild apropriadas. Rode os testes focais, os validadores e a regressão da mudança. Depois publique os dois alvos por `scripts/publish.sh --version <próxima-versão> --target both`. Para validar a saída, confira `SHA256SUMS`, o manifesto interno e faça smoke do executável extraído, com uma raiz de dados sintética. Os comandos e o roteiro PowerShell estão no README.

Se um sistema exigir novo formato, versione o campo ou envelope correspondente, implemente migração/validação e teste saves anteriores e recusa de corrupções. Preserve uma cópia da raiz antes da atualização. A Engine e o Game continuam compilados juntos e podem evoluir suas APIs. Para adaptar o runtime ou uma dependência nativa, atualize deliberadamente a fonte de versão e refaça os testes do pacote inteiro.

A prova de upgrade usa `--title-cycles 100` em A, `--title-reopen` em B, e `--title-advance-fixture` no mesmo roteiro para gravar uma noite no perfil João. Esses caminhos exercitam o catálogo e o runner real. Para provar inclusão de novas entradas, faça uma cópia temporária do snapshot do pipeline, acrescente metadados de assembly aos dois projetos e declare um recurso MGCB na cópia. Publique a cópia sem mudar o script e confira binários, XNB e manifesto.

### Menu do jogador e autoria de páginas

As dez abas têm IDs em `PlayerMenuPage`. A geometria passa por `PlayerMenuLayout` e usa a escala de UI do renderer. `PlayerMenuState` gerencia página, foco, janela de lista e candidato de inventário. Projete novos dados em `PlayerMenu.View.cs` a partir do domínio que os publica. Dados dinâmicos como amizade, níveis, animais e coleção devem vir de uma sessão real. Posse no inventário não representa envio, presentear ou conclusão de receita.

Use `title-text.json` com as mesmas chaves em PT-BR e EN, e acrescente os recortes originais com `scripts/art/generate_player_menu.py`. Posições dos marcos estão em `PlayerMenuMap`. As linhas vêm dos portais da definição do mapa e a validação exige um marco por área configurada. Alterações de conteúdo entram no publish por MSBuild/MGCB.

O roteiro `--player-menu-tour` exige catálogo isolado vazio. Ele usa o binding de menu e a navegação Tab de produção, captura pelo renderer e exercita o retorno ao título e as cargas por perfil. O menu mantém um movimento de pilha em candidato até o cursor esvaziar. Use `InventoryEdit` para reutilizar o contrato de edição e reserve o store para estado publicado.

## Fase 27 — Developer Sandbox & Runtime Control Panel

O launcher de repositório `./play` habilita o painel por padrão e cria um sandbox
temporário novo por execução. `./play --release` faz o mesmo na configuração
Release; `--no-dev-tools` desativa o painel. `--personal` desativa o padrão para
proteger o catálogo pessoal; se combinado explicitamente com `--dev-tools`, a CLI
recusa a execução. A execução direta aceita `dotnet run --project src/CCChaos.Game
-- --dev-tools`; sem essa flag, ela mantém o painel desligado. Um `--save-root`
explícito serve para um sandbox de desenvolvimento escolhido pelo usuário.

`I` abre/fecha o painel apenas durante gameplay, fora de outro modal, transição,
derrota e captura de texto. `./play` habilita essa entrada por padrão; use
`--no-dev-tools` para desativá-la. `Esc` fecha sem propagar para o menu abaixo. Tab/Shift+Tab
trocam página; setas movem foco; Enter/Espaço ativam; mouse e roda ficam presos à
camada modal. O scroll do painel (`DeveloperPanelState.ScrollOffset`) é delegado a
`Engine.UI.ScrollWindow`, que revela o controle focado e limita a janela visível.
Abrir pausa o `SimulationClock` existente. Fechar mantém previews e
overlays; use os comandos de limpar/toggle para removê-los. A simulação retoma pelo
loop normal sem recuperar tempo real.

| Página | O que consulta/permite | Limite explícito |
|---|---|---|
| Visão | Perfil, área, data/hora, clima, jogador, HP, rewind; salvar sandbox e warp às áreas reais | Salvar grava apenas o perfil selecionado; warp usa spawn autorado. |
| Tempo | Ano/estação/dia/hora e ticks; preview de hora, ±10 min/±1 h, data ±1 dia, +10 min processado, avanço de 1/3 dias, rewind/checkpoint | Não há campo numérico para inserir horário exato; dia da semana não está disponível. Data/hora direta é `OVERRIDE — NOT SIMULATED`; step usa clock/scheduler/agenda existentes; dia usa o runner canônico. |
| Clima | Condição atual, previsão, preview visual, aplicar clima de hoje/amanhã e desfazer o último override | Apenas cinco valores reais: sol, chuva, vento, tempestade e neve. Override de hoje não aplica consequências retroativas; previsão é processada na virada canônica. |
| Fazenda | Contagem de tiles, recursos, baús, inventário, alvo de cultivo e ID/estágio/HP/colisão do recurso selecionado; previews de estação/hora | Sem crescimento instantâneo, grant, reset de recursos ou efeito climático manual. |
| Ouro | Saldo atual/revisão/teto/ganhos vitalícios, histórico e último lançamento; botões `Adicionar 100g`, `1.000g`, `10.000g`, `100.000g`, `1.000.000g` | Cada clique registra `AdministrativeAdjustment` no ledger real da `Wallet` via `Wallet.TryRecord`, respeita teto/revisão, captura checkpoint e não salva automaticamente; sem campo livre nem remoção de ouro. |
| Jogador | Posição, HP, hotbar e item selecionado; cura de teste e mudança de slot | Cura usa `PlayerCombatState.RestoreFull`, cria checkpoint e requer estado capturável. |
| NPCs | Roster, área, posição, compromisso ativo, status e planos de navegação BFS | Sem teleporte forçado, amizade, corações ou edição de agenda. Diálogo continua por `CheckAction` contextual. |
| Mundo | Área, dimensões, spawns reais, posição e overlay de colisão; warp Fazenda/Casa | Sem destinos futuros, overlay depth/nav/footprint ou teleporte para coordenada arbitrária. |
| Combate | Estado do treino, gel/HP/hits e boneco | Treino é opt-in por `--combat-demo`; a página não cria inimigo/recompensa. |
| Engine | Acumuladores/médias Update/Draw, alocação acumulada, entidades/luzes/partículas/canais | P95 e GC por frame não são medidos; overlays de depth/nav/luz não existem nesta página. |

**Semânticas e persistência.** Fechar o painel não limpa nenhuma alteração visual:
previews de estação/hora/clima e overlay de colisão continuam ativos até seus
controles explícitos de limpar/toggle ou até trocar a sessão. Previews visuais não
alteram o domínio e não são gravados. Aplicar clima de hoje/amanhã altera
`ValleyWeather` na sessão, atualiza a cena/áudio e permanece após fechar; o botão de
desfazer restaura somente o clima anterior enquanto perfil/sessão forem os mesmos.
Chuva aplicada a hoje não molha o solo retroativamente. Clima de amanhã fica como
forecast override e suas consequências só são processadas pelo `DayTransitionRunner`.
Alterações de domínio ficam dirty; use Salvar sandbox/F5 ou o save normal do sono
para gravá-las, pois fechar o painel não grava automaticamente. Os botões da página
Ouro creditam apenas valores fixos (`DeveloperGoldAmounts`) por lançamento
`WalletTransactionType.AdministrativeAdjustment` no ledger real da `Wallet`, com
`Reason = devtools-gold`, `Channel = developer-tools` e metadata `cheat=add-gold`;
o saldo não é truncado no teto nem em revisão saturada, e a carteira imutável é
substituída somente após validação. A ativação captura o checkpoint do painel,
chama `RefreshEconomyHud` e marca dirty; o lançamento integra o save/snapshot
existentes sem schema novo.

Override de data/hora cria um candidato em sessão com `TryCreateDateOverrideCandidate`,
que sincroniza `WorldTime`, `Farming.LastProcessedDay` e
`FruitTrees.LastAdvancedDay`, escolhe clima determinístico para a data e rejeita
alvos atrás do progresso processado ou chuva com solo arado seco; não processa dias
intermediários. `ApplyDomainOverride` captura falhas de validação/restauração e
preserva o estado atual sem fechar o jogo. O checkpoint desfaz esse override na
sessão. O override continua `NOT SIMULATED` e não tem efeitos retroativos.
`+10 min` avança o clock em 7 segundos de simulação e despacha os eventos reais.
Avançar um dia é uma chamada ao `DayTransitionRunner` e grava o sandbox por sua
transação normal; a cena de despertar recebe a coleção candidata de árvores frutíferas
pelo quinto argumento de `createWakeScene` e `CreateScene` aceita
`FruitTreeCollection? fruitTrees`. Avançar três dias são três transições independentes,
canceláveis entre elas. Rewind consome o snapshot anterior de RAM, compara o hash
SHA-256 e descarta a linha futura; não reverte o arquivo já gravado. F5/sono gravam
somente no armazenamento escolhido para a execução. F9/troca de sessão limpa o
histórico.

Snapshots cobrem `DemoSaveData`, clock/remainder, estado transitório de roster/NPC
(agenda, cursor BFS, rota/facing/resposta), hotbar, zoom e flags de sessão. A captura
é validada antes da transição e uma falha ao adicionar o snapshot pós-transição não
derruba o jogo. No colapso obrigatório (energia ≤ -15 ou 26:00), a captura do snapshot
é opcional: sua falha não bloqueia a transição, o status do painel registra rewind
indisponível e dirty/override/checkpoint são limpos; o sono voluntário e o avanço
explícito do painel continuam bloqueados por snapshot inválido. Limite: sete por
sessão/perfil. Ataque, guarda, recuo,
invulnerabilidade/flash, inimigo/IA ativa ou boneco danificado bloqueiam
captura/rewind; animação, partículas, áudio em reprodução e notificações visuais não
são persistidos. Não aceitar uma restauração parcial como rewind completo.

Stardew Valley 1.6 orienta o vocabulário de estações, calendário e clima. O painel
mantém a janela 06:00–26:00 e os quatro períodos de 28 dias do Game, e não acrescenta
Green Rain, clima de festival ou efeitos ausentes. Fontes consultadas: [Day Cycle](https://stardewvalleywiki.com/Day_Cycle), [Seasons](https://stardewvalleywiki.com/Seasons), [Weather](https://stardewvalleywiki.com/Weather), [Controls](https://stardewvalleywiki.com/Controls) e [CJB Cheats Menu docs](https://github.com/CJBok/SDV-Mods/tree/master/CJBCheatsMenu/docs).

Capturas reais com foco/input e perfil comparativo do painel estão NOT VERIFIED;
o clique X11 real pós-correção do crash de override/avanço também ficou NOT VERIFIED
no ambiente mutter/Wayland, enquanto o handler equivalente e a transação diária foram
exercitados por testes e invocação programática. Consulte o roteiro reproduzível e a
lista de capturas pendentes em
[`PROGRESS.md`](PROGRESS.md#fase-27--developer-sandbox--runtime-control-panel).

## Fase 29-B — resumo noturno de remessas

Lote complementar à Fase 29 aceita (`main` / `918923d`, tag `phase-29`), sem
alteração da Engine (**KEEP**) e sem iniciar a Fase 30. Documentação completa em
[`docs/phases/29b/PHASE29B_REPORT.md`](phases/29b/PHASE29B_REPORT.md) e roteiro em
[`docs/phases/29b/PHASE29B_TEST_PLAN.md`](phases/29b/PHASE29B_TEST_PLAN.md).

- **Domínio:** `Gameplay/Economy/ShippingCategoryCatalog.cs` define a ordem e a
  classificação determinística das categorias (`crops`, `seeds`, `fertilizers`,
  `sprinklers`, `saplings`, `materials`, `other`; `other` é apenas fallback e
  madeira/pedra/slime ficam em `materials`). `ShippingSummaryReport.Create` produz a
  projeção imutável do snapshot persistido, agrupa mesma categoria/item/qualidade/
  preço unitário e reconcilia os totais; não recebe preços atuais e nunca recalcula
  valores.
- **Snapshot/save:** `ShippingSummarySaveData` ganhou campos opcionais
  (`SummaryId`, `ShipmentDate`, `PresentationDate`, `SettlementTransactionId`,
  `Categories`, `PresentationState`) e `CategoryId` opcional por linha. `Day` é o dia
  de apresentação; `ShipmentDate = max(0, day-1)`;
  `SummaryId = shipping-summary:{day}`; `SettlementTransactionId = shipping-payment:{day}`
  coincide com a chave de idempotência do crédito D+1. `Pending` sobrevive a reload;
  `Dismissed` fica oculto no reload. Saves legados sem esses campos continuam válidos
  e são classificados por fallback. `ValidateSummaryStructure` rejeita metadados,
  datas, estados e totais incoerentes.
- **UI e fluxo:** `DemoGame.Shipping.cs` exibe o resumo automaticamente depois da
  transição canônica de sono/colapso, pausa o `SimulationClock` e bloqueia gameplay
  atrás; mouse seleciona/abre e pagina, `Esc`/`E` volta do detalhe ou fecha,
  `Confirm`/Enter/X confirma ou abre e o retorno após a dispensa evita duplo
  fechamento. Sem gamepad no repositório. Centro de custo: `DismissShippingSummary`
  persiste `Dismissed` via `CaptureGameState`/`WriteSave` sem pagar nem creditar; o
  pagamento D+1 permanece responsabilidade do fluxo existente, e a UI só lê o
  snapshot. Bin vazio não gera snapshot e não abre modal.
- **Layout/conteúdo:** `ShippingSummaryLayout` centraliza painel de até 420×206
  lógicas com paginação e `RowAt` idêntico ao desenho; o atlas original
  `Sprites/UI/ShippingSummary.png` (128×64, 32 células 16×16) está no `Content.mgcb`,
  no manifesto como `sprite.ui.shippingsummary` (`provisional`) e no
  `ContentValidator`; 14 chaves `ShippingSummary*`/`ShippingCategory*` foram adicionadas
  aos dois idiomas.
- **Evidência:** `--phase29b-capture <diretório absoluto novo/vazio>` grava 8 PNGs
  com save temporário isolado (recusa conflitos com `--personal`, `--dev-tools` e
  outros modos); pacote em `docs/phases/29b/captures/`. Suíte atual:
  **1.746/1.746** testes em Debug e Release, validação de conteúdo 0 erros/0 avisos,
  smoke Release isolado e captura Release `91 updates, 8 frames`. A revisão
  visual/estética e manual do proprietário permanece `NOT VERIFIED`; nenhuma operação
  Git foi feita (`phase-29` e a Fase 30 não foram tocadas).

## Fase 30 — Pesca

Lote implementado em 25/12/2026 sobre `main` / `ecbfc60`, sem mutações Git naquele
momento; **aceito formalmente pelo proprietário em 26/12/2026** (commit local e tag
anotada `phase-30`, sem push), preservando o registro técnico como histórico (gate N com
arte provisória e capturas entregues, aprovação estética/manual do proprietário
`NOT VERIFIED`; arte final `BLOCKED_OWNER_ASSET`; gate E `PARTIAL`). A
política D104 (25/12/2026) autorizou pixels provisórios originais e a D105 registrou o
atlas `FishingIcons.png`, o `iconTextureAsset` opcional por item e o modo
`--phase30-capture`. A verificação técnica observou builds Debug/Release 0/0,
**1.796/1.796** testes em Debug e Release, `--validate-content` 0/0, smoke Release
isolado de 180 frames exit 0 e captura Release isolada rc=0 com 8 PNGs reais
(`docs/phases/30/captures/`). A Engine não foi alterada na etapa de arte/captura
(**KEEP**). A Fase 31 foi iniciada depois, em 27/12/2026 (ver a seção própria ao final
deste guia) e foi **aceita formalmente pelo proprietário em 27/12/2026**, com commit
local e tag anotada `phase-31`, sem push.

### APIs genéricas da Engine adicionadas/estendidas

- **`DeterministicRandom` (`CCChaos.Engine.Randomness`, EXTEND):** `Restore(ulong state)`
  reconstrói o fluxo inclusive em estado zero; `Derive(ulong stream)` e
  `DeriveSeed(ulong seed, ulong channel, ulong index = 0)` derivam streams
  independentes/estáveis; `NextInt(minInclusive, maxExclusive)`, `NextDouble(...)` e
  `NextBool()` complementam `NextUInt64`, `NextUnitDouble`, `NextSingle`, `NextBounded`,
  `Shuffle` e `Mix`.
- **`HoldInputTracker<TAction>` (`CCChaos.Engine.Input`, NEW):** acumula em ticks o
  tempo de cada ação lógica (`Update(TimeSpan, ActionInput<TAction>)`,
  `Update(action, elapsed, held)`), expõe `HeldDuration`, `IsHeld`, `IsHeldFor`,
  `Sample` (`HoldInputSample(Held, Pressed, Released, IsHeld)`) e `Reset`; valida
  aliases de enum. A duração é derivada do `elapsed`, sem relógio global.
- **`FixedStepTimeline` (`CCChaos.Engine.Simulation`, NEW):** `FixedStepTimeline(long
  stepTicks)` com `Advance(TimeSpan)` retornando o número de passos e preservando o
  resto, `StepTicks`/`AccumulatorTicks`/`TotalSteps`, `CaptureState`/
  `RestoreState(FixedStepState)` e `Reset`; satura o retorno em `int.MaxValue` e rejeita
  `elapsed` negativo. Permite 1×48 ms equivaler a 3×16 ms.
- **`SimulationPauseController<TDomain>` (`CCChaos.Engine.Simulation`, NEW):** mantém
  pausa independente por domínio de enum (`SetPaused`, `IsPausedFor`, `IsPaused`,
  `Clear`, `ActiveDomains`), permitindo pausar a pesca sem criar um segundo relógio.
- **`TileGridQuery` (`CCChaos.Engine.Maps`, NEW):** `Analyze(width, height, qualifies)`
  devolve `TileGridAnalysis` com componentes conexos 4-vizinhos determinísticos
  (`GridRegion(Id, Bounds, CellCount)`), `RegionId(col,row)` e `Depth(col,row)` (BFS
  multi-fonte, borda = 1); `CanPlace(...)` valida limites, células permitidas e
  bloqueadores. A Engine não conhece água nem pesca: recebe predicados.

### Domínio de pesca no Game (`CCChaos.Game.Fishing`)

- `Content/Data/fishing.json` (obrigatório no runtime; opcional em fixtures legadas do
  validador) define `worldSeed`, `minigame`, `behaviors` (5 perfis: `smooth`, `mixed`,
  `dart`, `sink`, `rise`), `regions` (`farm.lake` âncora `(16,58)` 100–9999 células;
  `farm.eastPond` âncora `(83,49)` 40–200), `rods` (3), `baits` (3), `tackles` (2),
  `treasureLoot` (`sunkenChest` 60 / `ancientCoin` 40), `crabPot` e `species` (19: 12
  peixes, 2 especiais, 3 lixos, 2 algas). Cada espécie declara `seasons`, `time`
  `[startMinute,endMinute)`, `weathers`, `minDepth`/`maxDepth` opcional, `weight`,
  `rarity`, `difficulty` 1..10, `behavior`, `minSizeCm`/`maxSizeCm`, `kind` e
  `interaction` (`minigame`/`quick`).
- **`FishingCatalog`** carrega/valida o JSON e expõe definições; `FishingContentValidator`
  valida referências e regiões (IDs com ponto aceitos) e é chamado pelo `ContentValidator`
  e no startup do `DemoGame`.
- **`FishingWaterResolver`** usa `TileGridQuery.Analyze` sobre os tiles de água do
  `Farm.tmj` para identificar regiões por âncora/faixa de células, calcular
  profundidade e validar covos em água rasa (`CanPlaceCrabPot`). `TryResolveFacingCast`
  encontra a água contígua mais distante no alcance, `TryResolveAimedCast` projeta o
  clique nos eixos cardinais e escolhe o pouso mais profundo, `TryResolveCastDirection`
  usa o clique com fallback para o facing e `TryResolvePowerCast` exige que o tile exato
  calculado pela força seja água.
- **`FishingCastRules`** concentra regras puras do lançamento: `EvaluatePower` (onda
  triangular 0→1 em 1 s e 1→0 no segundo seguinte, ciclo de 2 s), `IsMaxPower` (>0,99),
  `ResolveDistanceTiles` (mínimo de 2 tiles, proporcional à força, arredondamento e
  limite de alcance) e `BobberShakeOffset` (deslocamento determinístico -1..1 em passos
  de 50 ms durante a janela de mordida).
- **`FishingEncounterRules`** cria seeds determinísticos (`CreateSeed`, `CreatePotSeed`),
  seleciona espécies de forma **estrita** (região + profundidade + estação + horário +
  clima; lança `InvalidOperationException` sem candidato), rola mordida/tamanho/qualidade,
  tesouro e loot de covo; `RollRecurringBiteSeconds` (canal `0x56`) sorteia nova espera
  quando a janela de mordida expira sem fisgada. `ComputeBaseQuality` usa razão de
  tamanho `<0.55` Normal, `>=0.55` Prata, `>=0.85` Ouro; `ComputeQuality` promove um tier
  apenas a partir de Prata/Ouro quando `Perfect` (Normal perfeito continua Normal).
  Raridade não afeta qualidade/preço.
- **`FishingMinigame`** usa `FixedStepTimeline` (16 ms), `HoldInputTracker<DemoAction>`,
  barra com lift/gravidade/velocidade e peixe com alvo/amplitude/bias/previsibilidade por
  perfil; estado inicial 0.2, `Perfect` quando `MissedSteps == 0`, timeout de 45 s;
  tesouro por sobreposição/hold e descarte garantido em fuga ou timeout. Expõe
  `Update(TimeSpan, HoldInputTracker<DemoAction>)`, `Step(bool held)`, `Result`,
  `BarY`/`FishY`/`Progress`/`ElapsedSeconds`/`TreasurePresent`/`TreasureCollected`.
- **`FishingState`/`FishingPersistence`** mantêm coleção (`FishingCatchRecord` com
  contagem, maior tamanho, melhor qualidade, primeira/última captura, região e método),
  equipamento (`EquippedRodItemId`, `AttachedBaitItemId`, `AttachedTackleItemId`), até 64
  covos (`Empty`/`Waiting`/`Ready`), até 8 capturas pendentes, contadores e
  `AdvanceDay(...)` idempotente por dia; `Capture`/`Clone`/`Restore` e `ValidateStructure`
  rejeitam loadout/registros/covos/pendências incoerentes.
- **`FishingTransaction`** reutiliza `ContainerTransaction`/`ItemContainer` para
  `TryConsume`, `TryGrant` e `CanGrant` atômicos, inclusive com qualidade.

### Integração no runtime

- **`DemoScene`** usa `FishingPhase {Idle,Casting,Waiting,BiteWindow,Quick,Minigame}`;
  `FishingPausesWorldClock` é verdadeiro apenas no minijogo e é publicado ao
  `SimulationPauseController<GamePauseDomain>` do `DemoGame` (`GamePauseDomain.Fishing`).
  `_HoldInput` é atualizado a cada frame e alimenta o minijogo; foco perdido/cancelamento
  resetam sessão e input. Em `Casting`, `_fishingCastElapsed` alimenta
  `FishingCastRules.EvaluatePower` e a solta fixa a distância/energia; `BiteWindow` dura
  `biteWindowSeconds` (0,8 s); ao expirar sem `UseTool`, incrementa `_fishingMissedBites`,
  chama `RollRecurringBiteSeconds` e volta a `Waiting` sem perder o peixe. `DrawFishing`
  desenha a barra procedural 38×9 acima da cabeça durante a carga (com `Máx` acima de
  99%), a linha da mão à bóia, a bóia (ícone provisório `bobber` ou fallback procedural),
  o balanço suave na espera, o tremor ±2 px e o `!` saltitante na janela de mordida.
- **Controles:** com uma vara selecionada, segure `UseTool` (LMB/C) para carregar a barra
  acima da cabeça e solte para lançar (mínimo 2 tiles; pouso precisa ser água); durante
  `Waiting`, `UseTool` cancela; em `BiteWindow`, `UseTool` fisga e inicia o minijogo; no
  `Minigame`, segure a barra. Lixo/algas (`Quick`) concluem em `castSeconds`. `CheckAction`
  (RMB/X) interage com covo (iscar vazio com isca selecionada, coletar pronto, informar
  estado); `P`/`Delete` removem o covo no alvo resolvido devolvendo covo/isca/pendência de
  forma transacional. No menu (`E`/`Esc`), `Coleções` → `Peixes` exibe a coleção;
  `Espaço`/`Enter` no slot de vara/isca/acessório equipa/acopla (clique esquerdo mantém o
  fluxo existente; tooltip `FishingEquipmentHelp`).
- **UI/feedback:** o painel escuro da pesca/minijogo só é desenhado no minijogo; espera,
  lançamento e mordida usam o mundo (barra acima da cabeça, bóia, linha, tremor, `!`) e a
  faixa de dica opcional (`FishingCastHint`, `FishingWaiting`, `FishingBite`,
  `FishingQuickRetrieve`, `FishingHoldHint`), exibida apenas quando
  `ShowDiagnosticsAndHints` está ativa e sem modal/painel. Estado do covo no tile e
  mensagens usam retângulos e texto dos componentes existentes (`TitleText`/
  `title-text.json`, incluindo `FishingCastHint` e `FishingCastMax`); os 30 itens de pesca usam ícones provisórios originais do atlas
  `Sprites/Fishing/FishingIcons` (`iconTextureAsset` por item, `iconFrame` 0–29,
  `atlasFrame:-1`) em hotbar, inventário/coleção, remessa e HUD/minijogo; o atlas global
  `Sprites/Farming/Phase28Icons` foi preservado. A página `Coleções → Peixes` posiciona
  resumo e linhas abaixo do cabeçalho genérico para evitar sobreposição.
- **Arte provisória e capturas:** `FishingIcons.png` (128×64, 8×4×16, 30 frames usados,
  30–31 vazios, 224 cores opacas, alfa binário, SHA-256
  `8a7cd95426c1adb316906e479b104ef4a2b2c09152ea1f2432b9ffd3d0d9ef23`, manifesto
  `provisional`) tem fonte em `docs/phases/30/art/generate_fishing_icons.py` e preview
  8× em `docs/phases/30/art/FishingIcons_preview_8x.png`; `FishingIconAtlas` define o
  contrato e `FarmingAssets.GetIconTexture/GetIconCell` seleciona o atlas. O modo
  `--phase30-capture <dir absoluto novo/vazio>` (save temporário isolado, conflitos com
  outros modos) gerou 9 capturas em `docs/phases/30/captures/` cobrindo HUDs de
  espera/mordida (sem painel preto de diagnóstico), lançamento/carregamento com barra
  acima da cabeça (`09-carregamento-lancamento-960x540.png`), minijogo com tesouro
  (960×540 e 480×270), inventário 100/150% e coleção 100/75%. A arte é provisória e não
  substitui a revisão estética do proprietário.
- **Economia:** `economy.json`/`items.json` têm 70 itens (8 categorias de pesca; `fish`
  e `produce` aceitam qualidade; lixo `sellable:false`); `commerce.json` vende varas,
  iscas, acessórios e covo em `farm.store` (`farm.buyer` aceita
  `fish`/`algae`/`treasure`); compra/venda/remessa D+1 e liquidação idempotente reutilizam
  carteira/ledger. `ShippingCategoryCatalog` não ganhou categoria de peixe: no resumo
  29-B a pesca cai em `other`.
- **Save/transição:** `FishingSaveData` é campo aditivo/opcional de `DemoSaveData`
  (revisão `phase29-2` mantida naquele momento, sem bump; `null` explícito rejeitado;
  superada por `phase32-1` em 28/12/2026 com a casa compacta). O
  `DayTransitionRunner` recebe `Fishing`/`FishingCatalog`/`FishingWorldSeed`, chama
  `AdvanceDay` no candidato antes de publicar/gravar e preserva farming/economia/NPCs.
  Capturas pendentes são entregues automaticamente quando há espaço; `RecordCatch` só
  ocorre após `TryGrant` ou `AddPendingCatch` aceitos.
- **Testes:** `EngineSimulationInfrastructureTests` (8 fatos Engine-only),
  `FishingTests` (24, incluindo contrato do atlas, mapeamento único dos 30 itens e PNG/
  manifesto provisório), `FishingCoverageTests` (10), `FishingCycleSimulationTests` (2),
  `FishingBalanceTests` (3) e 2 novos fatos em `ContentValidatorTests` (atlas de pesca
  ausente/dimensões), totalizando **1.796** testes. Balanceamento observado: minijogo
  direto 740/800 vs atraso de 48 ms 717/800; lixo+algas 31,3%; tesouro 28,2% → 40,2% com
  `treasureBait`; covos com chance 80% e líquido 3,40–6,41 g/dia (retorno 37,5–70,7
  dias). Detalhes em `docs/phases/30/PHASE30_REPORT.md` e
  `docs/phases/30/PHASE30_TEST_PLAN.md`.
- **Limitações:** as 9 capturas runtime são estados estáticos de fixture e não provam
  input físico, áudio ou transições de gameplay; o roteiro manual de 20 passos não foi
  executado; `DemoScene`/`DemoGame` dependem de `GraphicsDevice` e não são instanciados
  em testes headless; sem gamepad; sem Windows/Android executados; revisão
  estética/manual do proprietário e arte final `NOT VERIFIED`/`BLOCKED_OWNER_ASSET`
  (arte provisória original entregue sob D104/D105); peixes lendários, endgame, tanques,
  culinária e progressão de XP/profissões ficaram fora do escopo autorizado.

## Fase 31 — Coleta Silvestre e Ecologia Sazonal

Esta seção descreve o catálogo, os dados, o surgimento, as fontes especiais e a
validação da Fase 31 (implementada em `CCChaos.Game.Foraging`, sobre `33dcbb5` /
`phase-30`, e **aceita formalmente pelo proprietário em 27/12/2026**, com commit local
e tag anotada `phase-31`, sem push). **Revisão pós-aceite (31/12/2026):** o mapa único
foi dividido em sete mapas ecológicos focados (`phase31-2`) e as árvores silvestres
passaram a reutilizar `Sprites/Objects/FarmProps` via `WildTreeAtlas`; a Engine ficou
inalterada. A arte restante e os tilesets são **provisórios originais** (`provisional`),
não finais; a arte final é exclusiva do proprietário.

### Catálogo e dados (`Content/Data/foraging.json`, v1)

Chaves top-level: `version` (1), `items`, `maps`, `bushes`, `trees`, `event`.
`ForagingCatalog.ReadDocument` valida estritamente na carga (lança `JsonException` com
índice/campo na primeira violação); `ContentValidator` chama
`ForagingContentValidator.Validate` com `ItemCatalog` + definições de mapa. O arquivo é
aditivo: fixtures legadas sem `foraging.json` continuam aceitas.

- **`items`:** `id`, `subcategory` (`flower`/`mushroom`/`fruit`/`plant`/`seed`/`moss`),
  `origin`, `usageTags`, `futureTags` (apenas metadados, sem sistemas futuros). Todo id
  precisa existir em `items.json` com categoria `Forage` (exceto `sap`, item legado de
  categoria `produce` compartilhado com a agricultura), preço em `economy.json` e
  frame válido no atlas de coleta.
- **`maps[]`:** `mapId`, `seedSalt`, `dailyBudget`, `weeklyBudget`, `maxActive`,
  `minimumSpacing`, `expiresAfterDays`, `spawnMinimumDistanceFromPlayer`,
  `unlockFlag` (opcional/atual `null`), `pools[]`. Sete mapas atuais: `ecologyMeadow`
  (6/24/24), `ecologyGrove` (4/16/16), `ecologyNursery` (2/8/8), `ecologyShaded`
  (4/16/16), `ecologyBramble` (3/12/12), `ecologyBeach` (5/20/20) e `ecologyAmberGlade`
  (3/12/8), todos spacing 2, expiração 3 e distância mínima 3. Onze pools ao todo
  (`clearing_spring/summer/autumn/winter`, `grove_floor`, `shaded_damp`,
  `bramble_floor`, `coast_dry`, `coast_rain`, `event_bloom`). `pool`: `id`, `zoneKind`, `sourceKind`
  (`ground`/`coast`), `terrainTags`, `seasons`, `weight`, `budgetCost`, `entries[]`;
  `entry`: `itemId`, `weight`, `minQuantity`, `maxQuantity`, `seasons` opcionais,
  `weathers` opcionais (`Rain`/`Storm`/etc.), `eventOnly` opcional. Limites: até 32
  mapas, 32 pools por mapa, 32 entradas por pool, 32 espécies.
- **`bushes[]`:** `id`, `displayName`, `itemId`, `quantity`, `windows[]`
  (`season`, `firstDay`, `lastDay`, sem sobreposição). Espécies atuais: `springBush`
  (`springberry` ×2, primavera 5–18), `autumnBush` (`autumnberry` ×2, outono 1–14),
  `winterBush` (`winterberry` ×1, inverno 10–20).
- **`trees[]`:** `id`, `displayName`, `seedItemId`, `woodItemId`/`woodQuantity`,
  `sapItemId`/`sapQuantity`, `requiredHits`, `growthDaysPerStage` (estágios 0→4),
  `matureStage` (4), `seedDropChancePercent`, `validTerrains`, `validZoneKinds`,
  `futureTapperProducts` (metadados: `sunwillowSyrup`, `ironoakResin`,
  `mistpineTurpentine`, sem item/máquina), `moss`
  (`seasons`, `dailyChancePercent`, `rainBonusPercent`, `maxLevel`,
  `eventBonusPercent`). Espécies atuais: `sunwillow`, `ironoak`, `mistpine`.
- **`event`:** `id` (`amberBloom`), `displayName` (“Florescimento Âmbar”),
  `description`, `seasons` [0,1,2], `startDayFirst`/`startDayLast` (8–20),
  `chancePercent` (60), `durationDays` (3), `mossBonusPercent` (25).

### Surgimento e determinismo (`ForagingSession`)

- `AdvanceDay(newDay, weather, seedOverride?, occupied?)` é o único ponto de virada
  diária e é idempotente por `LastProcessedDay` (reprocessar o mesmo dia/save não gera
  nova rodada). O `DayTransitionRunner` clona a sessão, chama `AdvanceDay` no candidato
  com o clima de despertar e grava/publica apenas após sucesso.
- Ordem diária: expiração/remoção sazonal e de evento → crescimento/competição de
  árvores, musgo e evento → orçamento diário/semanal → seleção de pools/candidatos por
  mapa. Cada decisão aleatória usa `DeterministicRandom` com stream derivado de seed do
  mundo, dia, mapa/`seedSalt`, sistema e id estável (`StableHash` + `DeriveSeed`), e
  iterações ordenadas por chave/coordenada; a ordem de visita dos mapas não altera o
  resultado.
- Elegibilidade: célula dentro de `forageZone` com `zoneKind` compatível, tile da camada
  de terreno com `terrainTag` aceito, alcançável por `TileGridQuery.Reachable` a partir
  de origens válidas, fora de reservas/árvores/colisão/objetos/construções (callback
  `occupied` do runtime), respeitando `minimumSpacing`, `spawnMinimumDistanceFromPlayer`,
  orçamento (`dailyBudget`/`weeklyBudget`, reset semanal em `day/7`), `maxActive` e
  `expiresAfterDays`. Coleta não devolve orçamento.
- Ciclo de vida (estado persistido): `NotSpawned` → `Spawned` → `Collected` / `Expired`
  / `RemovedBySeason` / `RemovedByEvent`.

### Fontes especiais e ações do jogador

- **Coleta de chão/costa:** `CheckAction` (`X`/clique direito) ou interação no alvo
  resolvido → `ForagingSession.CollectAt`; `ForagingTransaction` entrega via
  `ItemContainer` staging + `ContainerTransaction`; inventário cheio ou pilha parcial
  sem espaço retorna `InventoryFull` sem consumir a fonte e exibe feedback.
- **Arbustos:** entidades autoradas por `forageBush` (`entityId`, `speciesId`); colheita
  idempotente com cooldown diário (`LastHarvestDay`), quantidade fixa da espécie; fora
  da janela/dormente/já colhido retorna `Unavailable` com mensagem; o arbusto persiste
  e mescla `LastHarvestDay` no load.
- **Árvores silvestres:** `forageTree` autorada (`stage` inicial 0–4) ou plantada por
  `UseTool` com semente selecionada (`sunwillowSeed`/`ironoakSeed`/`mistpineSeed`) em
  terreno/zona válidos, 3×3 livre, alcance e ocupação (callback); crescimento diário
  pelos `growthDaysPerStage` (bloqueado no inverno e por vizinho/obstáculo 3×3); corte
  com machado (`UseTool`) por `requiredHits` e maturidade, concedendo madeira/seiva
  transacionalmente; sacudir (`CheckAction`) concede semente uma vez por dia com
  chance determinística; árvores autoradas persistidas por `EntityId` e não recriadas
  se ausentes do save (derrubadas permanecem removidas). `FruitTreeCollection` da
  Fase 28 não é tocada; `futureTapperProducts` são apenas metadados.
- **Musgo:** cresce apenas em árvores elegíveis (estação/clima/bônus de evento) até
  `maxLevel` (3), persistido por árvore; colher (`CheckAction`) reduz o nível, mantém
  a árvore e **não** concede madeira; `treeMoss` entra via transação e é preservado se
  o inventário estiver cheio.
- **Evento ecológico `amberBloom`:** derivado determinísticamente por seed/dia; nunca
  em inverno; inicia entre os dias 8–20 com chance 60%, dura 3 dias
  (`StartDay`/`EndDay` persistidos), ativa o pool `event_bloom` na zona `event` com
  itens `EventOnly`, aplica bônus de musgo +25% reversível e, ao terminar, remove
  apenas fontes do evento sem destruir árvores. A coleta de item `EventOnly` informa o
  nome do evento no feedback (`"Coletado: … (Florescimento Âmbar)"`).
- **Mensagens/UI:** inventário cheio (`"Inventário cheio: a fonte foi preservada."`),
  fonte indisponível (ex.: `"Arbusto de Frutas Outonais está fora da janela sazonal."`),
  coleta normal e de evento no `ActionFeedback`; menu mostra categoria **Coleta** e
  tooltip. Nenhum botão novo: usa `UseTool`/`CheckAction` existentes, com prioridade
  modal e sem click-through.
- **Economia:** `ItemCategory.Forage` (fim do enum), `economy.json` com
  `categorySellPercents.forage: 100` (`CategoryPercentsDocument.Forage` opcional,
  default 100), `AllowsQuality` continua só `Produce`/`Fish`; `commerce.json` aceita
  `forage` em `farm.store`/`farm.buyer`; `ShippingCategoryCatalog` mapeia `sap` →
  Materiais e `Forage` → Outros no resumo 29-B. Carteira/ledger/venda/remessa são os
  serviços existentes (sem duplicação).
- **Persistência:** `ForagingSaveData` é campo aditivo opcional de `DemoSaveData`
  (`null` explícito rejeitado; saves 28–30 carregam com defaults); `DemoSaveData.Validate`
  chama `ForagingSaveData.ValidateStructure`; `CurrentContentRevision` permanecia
  `phase29-2` na Fase 31 (superada por `phase32-1` em 28/12/2026 com a casa compacta) e
  o mapa declara `contentRevision: phase31-1`.
- **Validação (`ForagingContentValidator`):** itens/atlas/ícones/economia, origem e
  tags futuras sem violar escopo, pools/entradas únicas/estações/climas/pesos/custos,
  arbustos/janelas sem sobreposição, árvores/estágios/musgo/sementes não-coletáveis,
  evento/duração/chance, mapas declarados com zonas/arbustos/árvores dentro dos limites
  e sem sobreposição em colisão. `ContentValidator` reporta erros no caminho
  `Content/Data/foraging.json` e valida `foragingIcons` (128×64) e `foragingSprites`
  (256×128).

### Mapa, arte e captura

- **Sete mapas ecológicos (`phase31-2`):** hub `ecologyMeadow` (48×34, zona
  `clearing`, liga `toFarm` em (23,32) e os seis satélites), `ecologyGrove` (44×32,
  `grove`, 12 árvores), `ecologyNursery` (40×30, `planting`+`grove`, 4 árvores),
  `ecologyShaded` (42×32, `shaded`, 6 mistpines/água), `ecologyBramble` (44×30,
  `bushes`, 6 arbustos), `ecologyBeach` (48×34, `coast`, água/ilha inacessível) e
  `ecologyAmberGlade` (40×30, `event`). Cada satélite retorna por `toMeadow`
  interativo; o hub volta à fazenda por `toFarm`. O acesso na `Farm` é a trilha sul
  `x=60..61`, `y=59..74` até `toEcologyMeadow` em (60,74) 2×1
  (`requiresInteraction: false`), com spawn `fromEcologyMeadow` em (60,72) e placa
  `sign.ecologyTrail` em (59,73) sólida. A troca de cena passa pelo fade de área
  (`_areaFade`). Rotas, casos negativos e tabela mapa→testes em
  `docs/phases/31/ECOLOGY_GROVE_MAP.md`. Gerar mapas e trilha somente por
  `python3 docs/phases/31/build_ecology_map.py` (idempotente).
- **Atlas provisórios e árvores:** `ForagingIconAtlas` (`Sprites/Foraging/ForagingIcons`,
  16×16, 8×4, 128×64, frames 0–19) e `ForagingSpriteAtlas`
  (`Sprites/Foraging/ForagingSprites`, 32×32, 8×4, 256×128; frames 12–23 para
  arbustos/evento/musgo; frames 0–11 de árvores aposentados em runtime, PNG/manifesto
  intactos). `WildTreeAtlas` mapeia `sunwillow`/`ironoak`/`mistpine` para as variantes
  0/1/2 de `Sprites/Objects/FarmProps` (256×128, quadro 48×64, estágios 0–4 com escala
  e âncora inferior-central); `FarmingAssets` carrega/valida essa textura; tiles
  `Tilesheets/EcologyTerrain` + `Season1..3` (128×128) via `MapAssets.SeasonalAsset`.
  Fonte/manifesto/previews em `docs/phases/31/art/`; manifesto `state: provisional`.
  `FarmingAssets.GetIconTexture/GetIconCell` seleciona o atlas de coleta.
- **Captura opt-in:** `--phase31-capture <dir absoluto novo/vazio>` (save temporário
  isolado; conflita com saves/perfis/título/combate/temporada/outros modos/`--personal`/
  `--dev-tools`; oculta diagnósticos) grava 15 PNGs reais nos sete mapas em
  `docs/phases/31/captures/` (README com fixtures e limitações).
- **Testes:** `tests/CCChaos.Engine.Tests/Foraging*Tests.cs` (multi-mapa: conteúdo
  incluindo `WildTreeAtlas`, spawn 9, árvores 8, evento 4, economia 3, inventário 4,
  persistência 4, ciclos 4, mapa 6, balanço 2), `TransitionInteractionTests` (inclui o
  gatilho sul sem `CheckAction`) e
  `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs` (3
  Engine-only); suíte total **2.032/2.032** em Debug e Release. O fade reutilizado é
  coberto por `ScreenFadeTests`; `DemoGame`/`DemoScene` não são instanciados nos
  testes headless. Detalhes, roteiro manual pendente e gates em
  `docs/phases/31/PHASE31_REPORT.md` e `docs/phases/31/PHASE31_TEST_PLAN.md`.
- **Limitações:** a arte é provisória (`provisional`), não final; o proprietário
  declarou a Fase 31 **aceita formalmente em 27/12/2026** (commit local e tag
  `phase-31`, sem push), e os registros técnicos do agente permanecem com revisão
  estética/manual, percurso físico manual pela trilha sul/zonas e observação manual do
  fade (Gate O `PARTIAL`) `NOT VERIFIED`; capturas não provam input físico, áudio,
  transições contínuas nem Windows/Android; sem XP/profissões/culinária/crafting/
  máquinas/missões/museu/novas regiões (Fases 33+ não implementadas; a Fase 32 foi
  encerrada em 31/12/2026 — ver seção própria ao final).

## Fase 32 — revisão contínua: Corrida automática (28/12/2026)

Ajuste autorizado pelo proprietário na Fase 32 contínua, seguindo o **Auto Run** do
Stardew Valley (wiki `Options`/`Advanced_Options`: padrão ligado; com Auto Run ligado,
a tecla Run/walk desacelera para caminhada). A política permanece no Game e a Engine
ficou **KEEP** (sem API genérica nova):

- **Preferência:** `Persistence/PlayerMenuPreferences.cs` adiciona
  `public bool AutoRun { get; init; } = true;` fora do construtor posicional; o
  envelope v1 de `title-options.json` continua estrito e um catálogo antigo sem
  `autoRun` carrega com `true`, inclusive em `JsonSaveStore` com
  `RespectRequiredConstructorParameters` e `UnmappedMemberHandling.Disallow`.
- **UI/localização:** `TitleKey.MenuAutoRun` ("Corrida automática"/"Auto Run") fica
  entre `MenuSnow` e `MenuControls` na aba Opções; `DemoGame.PlayerMenu` inclui a linha
  em `Options`, alterna `current with { AutoRun = !current.AutoRun }`, persiste antes
  de aplicar, atualiza cache (`_lastMenuAutoRun`, `_optionValues[12]`) e
  `RefreshMenuOptions`.
- **Movimento:** `DemoGame.CreateScene` passa `() => AutoRunEnabled` ao `DemoScene`
  (`AutoRunEnabled => _menuPreferences?.AutoRun ?? true`); `DemoScene.Update` usa
  `DemoScene.CalculateMoveSpeed(playerSpeed, runSpeedMultiplier, energyMultiplier,
  autoRun, sprintHeld)`, com `running = autoRun != sprintHeld`, preservando
  `PlayerEnergy.MovementSpeedMultiplier`. `DemoAction.Sprint` continua direto para o
  modificador Shift+clique do comércio.
- **Textos/controles:** `Content/Data/settings.json` indica `Shift: correr/andar`.
- **Testes:** round-trip/legado em `PlayerMenuTests`, fórmula nas quatro combinações
  em `PlayerAutoRunTests`, traduções em `TitleIntegrationTests`; **1.900/1.900** em
  Debug e Release, validação de conteúdo 0/0 e smoke Release isolado exit 0.
- **Limites:** revisão visual/manual e input físico do proprietário permanecem
  `NOT VERIFIED`; a Fase 32 continua aberta, sem commit/tag/push e sem Fases 33+.

## Fase 32 — revisão contínua: HUD vertical, hover, colapso, uso contínuo por hold e barra de dicas sob preferência (28/12/2026)

Complementos autorizados pelo proprietário na Fase 32 contínua, todos **Game EXTEND**
com **Engine KEEP** (sem API genérica nova; detalhes de uso em §16.13 e §16.14):

- **HUD vertical:** `DemoHudLayout` define barras verticais originais em pixels lógicos
  desenhados por `DrawRectangle` no passe de UI — energia 12×72 à direita, vida 12×54 à
  esquerda, gap 2 px, bases alinhadas ao fundo da hotbar em 480×270 e subida acima dela
  em 150% (320×180); sem número em repouso. Diálogo, menu, prompt de sono e painel de
  desenvolvedor ocultam as barras.
- **Leitura no hover:** sobre uma barra visível, `DemoHudLayout.HitTestPlayerMeters` e
  `DemoPlayerMeterTooltipView.Draw` mostram `atual/máximo` sem caixa à esquerda das
  barras (energia clara, vida salmão) com `SpriteRenderer.DrawText`; sem novo asset,
  sem consumo de cliques e sem alterar o tooltip de item.
- **Colapso obrigatório:** `DeveloperTransitionSnapshotAttempt` e
  `DemoGame.CaptureDeveloperTransitionSnapshot` tornam o snapshot de `--dev-tools`
  opcional no colapso (energia ≤ -15 ou 26:00); o `DayTransitionRunner` conclui a
  transação única, avança para 06:00 e publica o `ShippingSummary` pendente quando há
  remessas, registrando no painel que o rewind ficou indisponível. Sono voluntário e
  avanço explícito do painel continuam exigindo snapshot válido; `EnergySaveData`
  permanece estrito.
- **Uso contínuo por hold:** `ToolUseHold` (Game) arma a origem (mouse/teclado) e o
  item no início do golpe, marca repetição somente para impacto repetível em árvore
  silvestre danificada ou recurso com `Blocks` após sucesso, e inicia o próximo golpe
  após a conclusão da timeline enquanto `UseTool` seguir pressionado e o alvo estiver
  disponível; `DemoScene` reseta em cancelamento/saída e `Observe` desarma ao soltar ou
  trocar o item. Engine **KEEP** (`AttackTimeline`, `ActionInput` e `MouseInputSource`
  existentes).
- **Barra de dicas somente sob preferência:** `DemoUiState.ShouldShowHintStrip(developerPanelOpen)`
  exige `ShowDiagnosticsAndHints` ligado e ausência de menu, prompt de sono e painel;
  `DemoGame.Draw` usa essa única condição, sem forçar a faixa por feedback de
  ferramenta/coleta/pesca/combate ou aviso de liberação. `DemoScene.EssentialFeedback`
  e o temporizador de feedback foram removidos; `_farmingStatusText` continua
  alimentando `StatusText` quando a faixa está visível. Com a preferência desligada
  (padrão interativo), a janela preta não aparece ao usar ferramentas.
- **Testes e verificação:** `DemoHudLayoutTests`, `DemoPlayerMeterTooltipTests`,
  `DeveloperPanelStateTests`, `DayTransitionTransactionTests`, `ToolUseHoldTests`
  (5 fatos, incluindo integração com `ToolActionState`) e
  `DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`
  cobrem os ajustes; suíte **1.917/1.917** em Debug e Release, `--validate-content` 0/0
  e smoke Release isolado exit 0. A confirmação visual/interativa (HUD, hover, colapso,
  clique/tecla segurados e ausência da faixa em `./play`) permanece `NOT VERIFIED` e
  exclusiva do proprietário; sem commit/tag/push e sem Fases 33+.

## Fase 32 — revisão contínua: hotbar dinâmica, Lock Toolbar e HUD superior (28/12/2026)

- **Regra:** com `PlayerMenuPreferences.LockToolbar` desligada (default), a hotbar sobe
  para o topo quando os bounds lógicos do personagem alcançam a borda superior da barra
  na base, com histerese de 2 px para não piscar; com a opção ligada, permanece na base
  e sua opacidade cai de 1 até 0,35 conforme o personagem se sobrepõe a ela.
- **Geometria:** `Presentation/UI/DemoHotbarPlacement.cs` (Game, NEW) concentra
  `ShouldRaise`, `Opacity`, `RaisedBounds` e `TopHudOffsetY`. A barra elevada conserva
  a coluna e as dimensões da base: em 480×270 fica em `(93,4,294,30)` sem HUD superior e
  em `(93,76,294,30)`/`(93,105,294,30)` sob cabeçalho compacto/com diagnósticos. Na
  barra elevada sem cabeçalho, `TopHudOffsetY = 15` desloca relógio/calendário e ouro
  em conjunto; com cabeçalho visível o offset é 0.
- **Integração:** `DemoUiState` mantém `HotbarBounds`/`HotbarLayout` dinâmicos
  (`IsHotbarRaised`, `HotbarOpacity`, `TopHudOffsetY`, `UpdateHotbarPlacement`) e
  hover/clique/tooltip/consumo de ponteiro usam sempre a geometria atual; `DemoGame`
  calcula os bounds do jogador pela câmera e `DemoScene.PlayerSize`, `DemoHotbarView`
  aplica fade sem alocação e `DrawFishingHud` evita a barra elevada. A opção
  `TitleKey.MenuLockToolbar` (`Travar barra de ferramentas`/`Lock Toolbar`) é
  persistida em `title-options.json` com compatibilidade legada (`default false`).
- **Ownership e verificação:** Game **EXTEND**, Engine **KEEP**; suíte
  **1.930/1.930** em Debug e Release, `--validate-content` 0/0 e smoke Release isolado
  rc=0. Confirmação visual/manual em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: cartão superior do HUD (28/12/2026)

- **Contrato do atlas:** `Presentation/UI/HudCardAtlas.cs` (Game, NEW, `static`) define
  `TextureAsset = "Sprites/UI/HudCard"`, `TextureWidth = 128`, `TextureHeight = 32`,
  `CellSize = 16`, `Columns = 8`, `Rows = 2`, `FrameCount = 16` e os índices
  `Sunny=0`, `Rain=1`, `Wind=2`, `Storm=3`, `Snow=4`, `Spring=5`, `Summer=6`,
  `Autumn=7`, `Winter=8`, `Coin=9`. `Cell(int frame)` valida o intervalo 0–15 e devolve
  `Rectangle(frame % 8 * 16, frame / 8 * 16, 16, 16)`; `WeatherFrame(WeatherKind)` e
  `SeasonFrame(int seasonIndex 0..3)` traduzem o estado real do jogo, lançando
  `ArgumentOutOfRangeException` para valores inválidos.
- **Desenho:** `Presentation/UI/DemoHudCardView.cs` (Game, NEW, `static`) recebe
  `SpriteRenderer`, `SpriteFont`, `Rectangle bounds`, textos de data/horário/ouro e os
  frames de estação/clima mais o `Texture2D` do atlas. Desenha por código a moldura de
  madeira, o papel, o divisor, o medalhão de estação e a caixa de clima e o rodapé por
  `SpriteRenderer.DrawRectangle`, os ícones por `DrawSprite` com `HudCardAtlas.Cell` e os
  textos por `DrawText`; não guarda estado nem aloca por frame (helper de pintinhas sem
  array por chamada).
- **Layout:** `DemoHudLayout` expõe `HudCardMinWidth = 148`, `HudCardMainHeight = 30`,
  `HudCardFooterHeight = 18`, `HudCardHeight = 48`, `HudCardWeatherBoxSize = 20`,
  `HudCardWeatherRight = 5`, `HudCardDateX = 28`, `HudCardDateGap = 4`,
  `HudCardCoinX = 4`, `HudCardCoinSize = 16`, `HudCardGoldRight = 6`,
  `HudCardGoldGap = 4`, `HudCardMeterGap = 2` e
  `GetHudCardBounds(int dateTextWidth, int goldTextWidth, int offsetY = 0)`: largura
  `max(148, 28 + date + 4 + 25, 4 + 16 + 4 + gold + 6)`, topo
  `HeaderTop + offsetY`, borda direita `LogicalSize.X - EdgeMargin`; se cruzar
  `PlayerHealthBounds`/`PlayerEnergyBounds`, recua para `min(health.Left, energy.Left) - 2 - width`;
  se não couber na área lógica lança `ArgumentOutOfRangeException`. Em 480×270,
  `GetHudCardBounds(82, 21)` → `(328, 21, 148, 48)`; em 150% com offset 17 →
  `(140, 38, 148, 48)`.
- **Integração no jogo:** `DemoGame.DrawHudCard` mede data e ouro com `_font.MeasureString`,
  chama `GetHudCardBounds(..., _uiState.TopHudOffsetY)` e `DemoHudCardView.Draw` com
  `HudCardAtlas.SeasonFrame(_calendarSeason)`, `HudCardAtlas.WeatherFrame(_weather.Today)`
  e `_hudCardAtlas`, apenas fora de menu e do painel de desenvolvimento. `RefreshCalendarText`
  preenche `_calendarDate` (`GameCalendar.FormatDate`), `_calendarTime`
  (`GameCalendar.DisplayBlockText`) e `_calendarSeason` (`GameDate.FromDayIndex(day).SeasonIndex`);
  ao voltar ao título esses campos são limpos. `DemoGame.PlayerMenu` carrega e valida
  `_hudCardAtlas` em `LoadPlayerMenu` (128×32). `DemoHotbarPlacement.TopHudOffsetY`
  passou a usar `HudCardHeight`: devolve 17 em 480×270 quando a hotbar elevada ocupa o
  topo e 0 quando ela está abaixo do cartão ou na base.
- **Pipeline e validação:** `Content/Content.mgcb` compila `Sprites/UI/HudCard.png`
  (`ColorKeyEnabled=False`); `Content/Manifests/assets.json` registra
  `sprite.ui.hudcard` como `provisional`/`runtime`; `ContentValidator` valida o arquivo
  e as dimensões 128×32 pela `AssetUsage.HudCard`. A arte provisória original e seus
  limites estão em `docs/ART_PRODUCTION.md`; nenhum gerador bloqueado foi executado.
- **Compatibilidade:** os formatos `calendarFormat` e `dateFormat` continuam no contrato
  de `settings.json`/`DemoConfiguration`/`GameCalendar` e nos testes; o cartão apenas
  desenha data e hora separadamente. `DrawCalendarText`, `DrawEconomyHud`,
  `GetPlayerGoldBounds` e as constantes antigas de ícone/ouro não existem mais;
  `DemoUiPointer`/`DemoUiPointerTests` permanecem inalterados (o cartão não consome
  ponteiro). Engine **KEEP** (renderer, fonte e escala existentes bastam); Game
  **EXTEND**; sem novo `Dnnn`.
- **Testes e verificação:** `HudCardAtlasTests` (3 fatos),
  `DemoHudLayoutTests` (cartão padrão/dinâmico, recuo em 150% e rejeições),
  `DemoHotbarPlacementTests` (offset 17 e não sobreposição),
  `DemoUiStateTests` (`TopHudOffsetY == 17`) e
  `ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`; suíte
  **1.940/1.940** em Debug e Release, builds 0/0, `--validate-content` 0/0, captura
  Release isolada com 12 PNGs rc=0 e smoke Release isolado rc=0. A revisão
  visual/manual em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: itens do inventário no chão (29/12/2026)

- **Como jogar:** abra o inventário (`E`), pressione e arraste uma pilha do slot para
  fora do painel do menu e solte, inclusive na borda/fora da área lógica da janela.
  A pilha sai do slot e aparece no chão em um tile livre próximo, à frente do jogador
  quando possível; ferramentas/itens de slot único e mochilas continuam no cursor e
  não podem ser largados. Fechar o menu ou perder o ponteiro cancela a soltura e
  devolve a pilha, sem perda.
- **Representação e coleta:** o item no chão usa ícone de 8×8 com sombra e salto curto
  e é desenhado na ordem de profundidade. A coleta automática ocorre após 0,35 s e
  raio de 11 px, preservando quantidade e qualidade; inventário parcialmente cheio
  recolhe o que cabe e deixa o restante, e inventário cheio mostra o aviso uma vez.
  Uma pilha largada sob o jogador só é recolhida depois que ele sai do raio uma vez
  (`DroppedItemCollection.PickupArmed`). Use `World/DroppedItemCollection.cs` para
  novas regras de chão; não duplique coleta no `Inventory`.
- **Persistência e validação:** `DemoSaveData.DroppedItems` é opcional/aditivo
  (`DroppedItemsSaveData.Items` com `Id`, `AreaId`, `ItemId`, `Quantity`, `Quality`,
  `X`, `Y`); `DemoSaveData.Validate`/`DroppedItemCollection.ValidateSaveStructure`
  rejeitam área inexistente, coordenadas fora do mapa, ID vazio/repetido, quantidade
  inválida e qualidade inválida; `Restore` também rejeita item desconhecido, mochila,
  item de slot único, estoque acima do `MaxStack` e qualidade não permitida. A idade e
  a animação são transitórias e não são salvas.
- **Ownership e verificação:** Game **EXTEND** (`DroppedItemCollection`,
  `DemoScene`, `InventoryEdit`, `PlayerMenuLayout`, `DemoGame.PlayerMenu`,
  `DemoSaveData`); Engine **KEEP** (sem alteração em `src/CCChaos.Engine`). Testes em
  `DroppedItemTests` (13 casos), `PlayerMenuTests` (6 casos novos) e
  `DemoSaveValidationTests` (1 caso novo); suíte **1.985/1.985** em Debug e Release,
  `--validate-content` 0/0 e smoke Release isolado `--frames 180` rc=0. A revisão
  visual/manual do gesto de arrastar/soltar em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: notificações de item recebido no HUD (29/12/2026)

- **Como funciona:** ao receber um item, aparece uma caixa de papel/madeira no canto
  inferior esquerdo, acima da hotbar, com o sprite do item, o nome e a quantidade
  apenas quando maior que 1 (como no Stardew Valley 1.6). A mensagem permanece 3,5 s,
  entra com o ícone ampliado (~1,55× até 1× em 0,5 s), some com fade de 0,02 por
  atualização e empilha as mais recentes na base. Entregas do mesmo `ItemId` somam a
  quantidade e reiniciam o tempo na mesma caixa. Em 480×270 cabem 4 caixas visíveis
  (1 em 150%); as antigas excedentes continuam na fila. As caixas não aparecem em
  menu, diálogo ou painel de desenvolvedor.
- **API e integração:** use `Presentation/UI/PickupNoticeFeed.cs` (`PickupNotice`,
  `PickupNoticeFeed.Add/Update/Clear`) para estado e temporização; o desenho fica em
  `Presentation/UI/DemoPickupNoticeView.cs` e a geometria em `DemoHudLayout`
  (`PickupNoticeHeight`, `PickupNoticeStackStep`, `PickupNoticeMaxWidth`,
  `PickupNoticeMaxTextWidth`, `GetPickupNoticeBounds`). `DemoScene` recebe o callback
  opcional `Action<string,int> itemGained` e centraliza os avisos em
  `NotifyItemGained`/`NotifyForageGain`; `DemoGame.OnItemGained` resolve o
  `DisplayName` pelo catálogo e atualiza o feed a cada frame. `SceneEffects.Pickup`
  mantém apenas as faíscas; não existe mais `pickupText` nem texto `+N Gosma`.
- **Pontos de aquisição cobertos:** gosma da arena, itens largados no chão, capturas e
  covos de pesca, coleta silvestre, colheita de cultivos, árvores frutíferas, corte de
  árvore silvestre, recompensas de recursos e remoção de objetos colocados/árvores
  frutíferas. Falhas e devoluções de inventário cheio não notificam. Para um novo ganho
  real, chame `NotifyItemGained` no ponto de sucesso após o `Inventory.Add` validado;
  não crie outro feed nem duplique HUD no Game.
- **Ownership e verificação:** Game **EXTEND**; Engine **KEEP** (`SpriteRenderer`,
  `SpriteFont` e atlas existentes bastavam; sem alteração em `src/CCChaos.Engine`).
  Testes em `PickupNoticeTests` (5 casos), `DemoHudLayoutTests` (geometria e teoria de
  16 escalas 75–150%) e `AtmosphereTests`; suíte **2.007/2.007** em Debug e Release,
  `--validate-content` 0/0 e smoke Release isolado `--frames 180` rc=0. A confirmação
  visual/manual das caixas em `./play` permanece `NOT VERIFIED`.

## Fase 32 — revisão contínua: ocupação de tiles por itens largados e texto das notificações (29/12/2026)

- **Itens largados:** `DroppedItemCollection.OccupiesTile(areaId, tileX, tileY,
  tileSize)` informa se já existe um item largado no tile daquela área (valida `areaId`
  não vazio e `tileSize > 0`). `DemoScene.TryFindDropTile` usa essa consulta junto com
  `_collisionGrid.IsSolid` para rejeitar candidatos ocupados, de modo que cada novo
  drop escolha um tile livre diferente e não sobreponha sprites 8×8. O tile ocupado
  continua sendo apenas uma regra de escolha de queda; itens largados não bloqueiam
  colisão nem alteram `DroppedItems` no save. Ao adicionar outro critério de ocupação
  de tile para drops, estenda `TryFindDropTile` em vez de duplicar a busca.
- **Texto das notificações:** `DemoPickupNoticeView` desenha o nome do item em uma
  única chamada `DrawText` com tinta escura sobre o papel, sem sombra deslocada em
  segundo desenho; mantenha esse desenho simples ao ajustar as caixas para evitar
  aparência de texto duplicado. A quantidade só é desenhada quando maior que 1.
- **Ownership e verificação:** Game **EXTEND** (`DroppedItemCollection`, `DemoScene`,
  `DemoPickupNoticeView`, `DroppedItemTests`); Engine **KEEP** (sem alteração em
  `src/CCChaos.Engine`). Teste novo
  `DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems` em `DroppedItemTests`;
  suíte **2.008/2.008** em Debug e Release, `--validate-content` 0/0 e smoke Release
  isolado `--frames 180` rc=0. A confirmação visual/manual em `./play` permanece
  `NOT VERIFIED`.

## Encerramento da Fase 32, versão 0.3.2 e lotes finais (31/12/2026)

- **Estado e Git:** a Fase 32 — Revisão estrutural e técnica abrangente foi encerrada
  em 31/12/2026 por solicitação explícita do proprietário, consolidada no commit
  `9cbd1d9`, marcada com a tag anotada `phase-32` e enviada ao `origin` junto com
  `main`. A identidade de versão foi atualizada de 0.2.9 para **0.3.2** em
  `Directory.Build.props`, no título do painel Developer Tools e no `README.md`; as
  alterações de versão/README permanecem locais e sem commit. O bloco originalmente
  planejado como Fase 32 (Minas) não foi executado; naquele encerramento, as Fases
  33+ não estavam autorizadas (a Fase 33 foi executada depois, em 31/12/2026,
  aguardando revisão/aceite; Fases 34+ seguem não autorizadas).
- **Verificação do corte:** builds Debug e Release 0 warnings/0 erros; suíte
  **2.036/2.036** em Debug e Release (0 falhas/0 skips); `--validate-content` 0/0;
  `--phase31-capture` Release isolado rc=0 (15 PNGs, 446 updates/15 frames, descarte
  0/0/0); `git diff --check` limpo. A build de distribuição
  `scripts/publish.sh --version 0.3.2 --target both` terminou com rc=0 para linux-x64
  e win-x64, com `--validate-content` 0/0 e `release_package.py verify` rc=0 nos dois
  pacotes em `artifacts/release/0.3.2/` (`CCChaos-0.3.2-linux-x64.tar.gz`,
  `CCChaos-0.3.2-win-x64.zip`, pastas publicadas e `SHA256SUMS`). Revisão
  manual/interativa, aprovação estética, áudio e execução Windows permanecem
  `NOT VERIFIED`.
- **Borda natural da Fazenda (29/12/2026):** `Content/Maps/Farm.tmj` teve 407 tiles de
  pedra (`gid` 33/34, terreno `stone`) das bordas substituídos por grama natural
  determinística (`gid` 1–6 via `1 + (x*7 + y*11) % 6`), sem tile `stone` restante,
  preservando camadas, objetos, colisões, contagens e `contentRevision` (`phase29-2`).
  A colisão externa continua sólida via `DynamicObstacleGrid`/`TileCollision`; a borda
  interna de grama é caminhável/farmável/escarificável. Engine **KEEP**; Game
  **EXTEND**. Teste `FarmMapBorderIsNaturalGrassWithoutStoneTiles` em
  `FarmMapTests` e expectativa de `(0,0)` atualizada em `TerrainSemanticsTests`.
- **Demais lotes finais:** já documentados nas seções próprias deste guia — Ouro &
  cheats no Developer Tools (`AdministrativeAdjustment`, botões fixos de 100g a
  1.000.000g pela `Wallet`, checkpoint/rewind), casa compacta 12×11 e estufa separada
  sem pedras nas bordas (§16.15), mochilas 12/24/36 com `BackpackIcons.png` e compra
  compacta (§16.24/§16.25), lançamento de pesca com barra de carga e fisgada por
  timing (seção da Fase 30), itens do inventário no chão e notificações (seções
  finais). A arte nova da fase é provisória original sob D104 e registrada em
  `docs/ART_PRODUCTION.md` (`provisional`), nunca substituta da arte final do
  proprietário.

## Fase 33 — auditoria da Engine, evolução compatível e amostra independente (31/12/2026)

- **Escopo e estado:** executada sobre a HEAD `8aecbef` e **aguardando revisão/aceite
  do proprietário**; sem commit, tag, push ou Fase 34. A auditoria integral, a matriz
  de paridade, o guia para novos jogos e o relatório estão em `docs/phases/33/`
  (`ENGINE_REUSE_AUDIT.md`, `ENGINE_CAPABILITY_PARITY.md`, `NEW_GAME_GUIDE.md`,
  `PHASE33_REPORT.md`). Não foi criado projeto de módulo de gameplay compartilhado
  (F33-003): não há dois consumidores independentes com contrato comum; mecanismos
  ficam na Engine e regras/dados ficam em cada jogo.
- **`AreaWorldState.Enumerate()` (Engine EXTEND, F33-001):**
  `src/CCChaos.Engine/World/WorldState.cs` adicionou `Enumerate()` retornando o
  `struct Enumerator` público, sem boxing sobre `Dictionary.Values`. `GetAll()` foi
  preservado e a ordem do dicionário não é contrato estável. Use `Enumerate()` em
  laços por frame/desenho e mantenha `GetAll()` onde a API pedir coleção; o Game
  adotou a API em 4 call sites quentes (`DemoScene` e `SprinklerIrrigation`).
  Medição anterior com laço estável: `GetAll()` 40 B/chamada, `Enumerate()` 0 B;
  contrato em `tests/CCChaos.Engine.Contracts.Tests/AreaWorldStateEnumerationContractTests.cs`.
- **`JsonSaveStore<T>` com escrita limitada (Engine EXTEND, F33-002):**
  `src/CCChaos.Engine/Persistence/JsonSaveStore.cs` grava a serialização através de
  `BoundedWriteStream` privado e falha assim que o payload excederia o limite
  configurado, sem crescer o arquivo temporário nem publicar/substituir o slot.
  Envelope `{version,data}`, status, mensagem `"Save excede o limite de tamanho."`,
  métricas, `Flush(true)` e `File.Move` atômico foram preservados. Use-o para
  validar limites sem serializar megabytes em memória antes da recusa (F32-004);
  contrato em `tests/CCChaos.Engine.Contracts.Tests/JsonSaveStoreBoundContractTests.cs`.
- **Amostra `CCChaos.Engine.PortabilitySample` (“Lumen Drift”) e testes:**
  referência somente a `CCChaos.Engine` + `MonoGame.Framework.DesktopGL` 3.8.6, sem
  `CCChaos.Game` direta ou transitivamente. Possui mapas Tiled próprios
  (`Content/Maps/courtyard.json`, `terrace.json`, tileset `DriftTiles`, IDs
  `drift.*`), sessão pura `SampleWorldSession`, DTO/schema `SampleSaveData` v1 em
  `drift-save.json`, host `PortabilitySampleGame`, texturas procedurais sem PNG e
  texto bitmap 3×5 próprio. Exercita mapas, colisão, obstáculos dinâmicos,
  `WorldState`/`AreaGraph`, entidades, `TargetResolver`, input/gate, tempo/pausa,
  scheduler, `DeterministicRandom`, contêineres transacionais, `DialogueSession`,
  `ScreenFade`, `Camera2D`, `SlotGridLayout`, `Light2D`, `FrameDiagnostics` e
  descarte (`PresentationLayout` é exercitado apenas em `SamplePresentationTests`,
  não no loop da amostra). CLI: `--version`, `--frames N`, `--save-directory
  <absoluto>`, `--capture <absoluto>`; use sempre diretório isolado. Comandos em
  §20.2; 25 testes em `tests/CCChaos.Engine.PortabilitySample.Tests` (16 de sessão/
  persistência/apresentação + 5 de `SampleArchitectureTests` + 4 de
  `SolutionArchitectureTests`) mais 18 contratos Engine-only novos em
  `tests/CCChaos.Engine.Contracts.Tests` (`AreaWorldStateEnumeration`,
  `JsonSaveStoreBound`, `EnginePublicApiBoundary`, `ParticlePool`,
  `RenderingSettings`) e 4 testes de forragem em `tests/CCChaos.Engine.Tests`.
- **Remediação `F32-002`/`F33-004` e classificação de testes:** `ForagingSession`
  passou a cachear por revisão (`ActiveForMap`, `TreesForMap`, `BushesForMap`,
  invalidados em `AdvanceDay`/`CollectAt`/`PlantWildSeed`/`ChopWildTree`):
  2.752 B/frame em 100 frames com 6 views no Meadow → 0 B/1.000 chamadas;
  `ForagingViewCacheTests` e `ForagingTransactionTests` (4 casos novos) e 70
  testes de forragem em Release. `DemoPerformanceRun`/`SceneStressCheck`/
  `TitleDiagnostics` passaram a exigir `Textures == 0` (a cena não possui textura
  própria; `Cenas/texturas 1/0`) e `SceneResourceCounts` perdeu métodos mortos;
  `--profile 1800` e `--scene-cycles 2` voltaram a rc=0. Rótulos de teste:
  `ENGINE_CONTRACT_TEST` (105 em Contracts), `ENGINE_UNIT_TEST` (501 casos de
  `Engine.Tests` em 33 arquivos de teste sem Game + 1 auxiliar `MapTestData.cs`),
  `GAME_UNIT_TEST`/`GAME_INTEGRATION_TEST`/
  `CONTENT_VALIDATION_TEST` (1.452 casos em 108 arquivos com Game; 10 classes/266
  de conteúdo), `RUNTIME_OR_GRAPHICS_TEST` (smokes/perfil/ciclos/capturas, fora do
  xunit); nenhum teste instancia `GraphicsDevice`/`Game`.
- **Verificação real:** builds Debug/Release 0 warnings/0 erros; suíte
  **2.083/2.083** em Debug e Release (0 falhas/skips; +47 novos sobre 2.036);
  `--validate-content` do Game 0/0; smoke Release do Game `--frames 180` rc=0;
  `--profile 1800` e `--scene-cycles 2` Release rc=0 (descarte 0/0/0; ciclos com
  Cenas 2/2 e texturas 0); amostra Release isolada em duas execuções no mesmo save
  rc=0 (1ª `load=Missing`/`save=Saved`, 2ª `load=Loaded`/`loadedFromSave=True`,
  pulsos 3→6, baú/inventário atualizados em `drift-save.json`, PNG 768×448 válido e
  descarte 1/1, 2/2, iluminação 4, entidades 0). `F32-006` (throttling inicial em
  Wayland) foi observado em 3 runs Release controlados com rc=0: primeiro intervalo
  39,7/33,5/36,4 FPS e depois 59,5–59,8 estáveis — variância de aquecimento/
  compositor, `NOT VERIFIED` como defeito da Engine. Não houve inspeção visual/pixel,
  teste de áudio, input físico, HiDPI/redimensionamento ou Windows.
- **Limites de cobertura e `F32-005`:** Cenas (`IScene`/`SceneManager`), animação,
  áudio, combate, partículas, `HoldInputTracker`, `GridPathFollower`, `SpriteSheet`,
  `UiRasterSnap`, `UiScaleTransform`, `TextWrapper`, `ScrollWindow`,
  `TooltipPlacement` e outros utilitários não têm uso de runtime na amostra (alguns
  só têm cobertura de unidade/contrato); `PresentationLayout` é usado apenas no
  teste da amostra. Ver matriz de paridade e `ENGINE_REUSE_AUDIT.md`. `F32-005`
  (Minas) permanece encaminhado para decisão futura do proprietário, sem Fase 34;
  nenhum `Dnnn` novo foi criado.
