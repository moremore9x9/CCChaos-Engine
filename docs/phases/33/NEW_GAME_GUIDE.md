# Guia prático — criar um novo jogo sobre a CCChaos.Engine

> **Nota posterior (01/01/2027):** este é o registro histórico da Fase 33. O guia oficial vigente de desenvolvimento é [`docs/GAME_DEVELOPMENT_GUIDE.md`](../../GAME_DEVELOPMENT_GUIDE.md), em especial os capítulos 5 (primeiro jogo) e 20 (fluxo prático); o conteúdo abaixo permanece como evidência datada da fase.

Data: 31/12/2026. Este guia registra o caminho real usado pela amostra
`CCChaos.Engine.PortabilitySample` (“Lumen Drift”) para um executável/jogo
independente consumir a Engine sem referenciar `CCChaos.Game`. Ele descreve o que
existe hoje; não autoriza novas fases, módulos ou mecânicas.

## 1. Regra de ouro

- O novo jogo referencia **somente** `CCChaos.Engine` e MonoGame; nunca
  `CCChaos.Game`, nem por projeto, assembly ou pacote.
- Identidade, conteúdo, mapas, vocabulário de domínio, save e regras próprias ficam
  no novo projeto.
- Reutilize mecanismos da Engine (tempo, mapas, colisão, mundo, containers, input,
  targeting, render, persistência); não copie pastas do Game para “começar mais rápido”.
- Só crie um módulo de gameplay compartilhado entre jogos quando houver dois
  consumidores reais e contrato comum comprovado. Até então, regras específicas
  permanecem em cada jogo.

## 2. Estrutura de projeto mínima

```text
src/MeuJogo/
  MeuJogo.csproj
  Program.cs
  MeuJogoGame.cs          # host MonoGame : Game
  MeuMundoSession.cs      # lógica pura/Engine-driven, testável sem GraphicsDevice
  MeuSaveData.cs          # DTO/schema próprio + IStorageLocation
  Content/Maps/*.json     # mapas Tiled próprios copiados para a saída
tests/MeuJogo.Tests/
  MeuJogo.Tests.csproj    # referencia MeuJogo + Engine + xunit + MonoGame; nunca Game
```

Exemplo de `.csproj` (mesmo formato da amostra):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <RootNamespace>MeuJogo</RootNamespace>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../CCChaos.Engine/CCChaos.Engine.csproj" />
    <PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.6" />
  </ItemGroup>
  <ItemGroup>
    <None Update="Content/Maps/**/*.json"
          CopyToOutputDirectory="PreserveNewest"
          CopyToPublishDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

Use o SDK/pacotes já fixados pelo repositório (`.NET 10`, MonoGame 3.8.6,
`TreatWarningsAsErrors`); não faça upgrade para “fazer compilar”. Adicione o projeto e
o de testes à solução apenas quando isso for aprovado no escopo.

## 3. Host e loop MonoGame

`MeuJogoGame : Game` possui `GraphicsDeviceManager`, define a resolução interna e a
janela (a amostra usa 384×224 internos e 768×448 de janela), e delega ao renderer:

1. `LoadContent`: criar texturas (a amostra gera tiles/sprites em runtime com
   `Texture2D`, sem PNG/MGCB), construir `SpriteRenderer` e carregar os mapas com
   `TiledMapReader` a partir da pasta de saída (`Content/Maps`).
2. `Update`: ler input pelo host (`ActionInput<T>`), atualizar a sessão pura com
   `GameTime.ElapsedGameTime`, e só então desenhar/atualizar diagnósticos.
3. `Draw`: `SpriteRenderer` passa mundo/UI, câmera, luzes opcionais, HUD e captura
   opcional; trate `BeginFrame` falso (janela minimizada/não desenhável).
4. `Dispose`: liberar renderer, texturas e recursos próprios; a amostra imprime um
   resumo de descarte (renderer/texturas/iluminação/entidades ativas).

A amostra separa `PortabilitySampleGame` (host/gráfico) de `SampleWorldSession`
(regras, sem `GraphicsDevice`), o que permite testar quase tudo sem abrir janela.

CLI da amostra, útil como modelo: `--version`, `--frames N` (execução roteirizada),
`--save-directory <caminho absoluto>` e `--capture <arquivo absoluto>`. Sem
`--save-directory`, use um diretório temporário próprio do aplicativo; em provas,
sempre passe um diretório isolado. Nunca toque em saves pessoais de outro jogo.

## 4. Mapas e conteúdo próprios

- Use o subset Tiled JSON aceito por `TiledMapReader`: mapa com largura/altura/tile
  size, tileset com `tilecount`, `columns`, `sheetWidth`, `sheetHeight` e
  propriedade `solid` por tile, camadas de tiles e `objectgroup` de objetos ponto.
- A amostra usa dois mapas 24×14, tile 16×16, tileset próprio `DriftTiles`, `mapId`
  nas propriedades do mapa e objetos com IDs `drift.*` (`drift.chest`,
  `drift.beacon`, `drift.portal`).
- Não reutilize mapas, IDs, dados ou atlas do `CCChaos.Game`; defina o vocabulário do
  seu jogo e valide o mapa ao carregar (tipo conhecido, objeto em tile válido, sem
  sobreposição indevida).
- Se o jogo usar arte, cumpra a política de autoria do repositório; a amostra evita
  totalmente assets de imagem ao gerar tiles/sprites em código.

## 5. Sessão de mundo com serviços da Engine

Padrão comprovado pela amostra, em ordem de dependências:

- **Estado e mapas:** carregue mapas em `TileMap`; crie `WorldState`/`AreaWorldState`
  por área (`drift.chest`/`drift.beacon`/`drift.portal` como `PlacedObjectState`).
  Use `AreaWorldState.Enumerate()` em laços frequentes (sem boxing); preserve
  `GetAll()` quando precisar de coleção.
- **Colisão e navegação:** `DynamicObstacleGrid` para obstáculos dinâmicos (o baú) e
  `TileCollision.Move`/`IsBlocked` para o ator; `GridPathfinder.FindPath` para rotas
  BFS; `AreaGraph` para ligar portais e pontos de entrada.
- **Entidades e alvos:** `EntityCollection` com ator e guardião; `TargetResolver`
  resolve alvo direcional, mundial, de mouse e de cursor usando câmera + layout.
- **Entrada e barreira:** `KeyboardInputSource`/`MouseInputSource` +
  `CompositeInputSource` + `ActionInput<T>`; `GameplayInputGate` bloqueia ação
  enquanto diálogo/fade está aberto e exige soltura antes de retomar.
- **Tempo:** `SimulationClock`, `FixedStepTimeline` e `SimulationScheduler` dentro da
  sessão; `SimulationPauseController<TDomínio>` para pausa. A amostra agenda pulsos de
  1 s e, se o relógio pular vários, executa os pulsos devidos e reagenda o próximo;
  evite perder fase após save/load.
- **Determinismo:** `DeterministicRandom` com seed fixa; capture `State` no save e
  restaure-o junto com relógio/timeline.
- **Contêineres:** `ItemContainer` com política de capacidade/pilha; alterações
  transacionais com `ContainerTransaction` (`Begin`, `Transfer`/`Add`/`Remove`,
  `Validate`, `Commit`).
- **Diálogo e transições:** `DialogueSession` para páginas e bloqueio; `ScreenFade` +
  `AreaGraph` para troca de área, consumindo o sinal de transição uma única vez.

## 6. Save próprio e restauração atômica

- Defina um DTO versionado **do seu jogo** (a amostra: `SampleSaveData`, versão 1) e
  um `IStorageLocation` próprio; use `JsonSaveStore<T>` com nome de arquivo próprio
  (`drift-save.json`) e limite de bytes explícito.
- O envelope é `{ "version": N, "data": ... }`. O store já rejeita acima do limite
  durante a serialização, sem publicar o temporário, e preserva o slot anterior.
- `CaptureSave()` deve serializar somente estado persistente (área ativa, posição,
  direção, objetos colocados, inventário/baú, IDs de objetos acesos, relógio,
  timeline, RNG, pulsos/paleta/fase ambiente), sem objetos gráficos nem transitórios
  de UI.
- `Restore()` valida **todo o candidato antes de trocar a sessão**: áreas conhecidas
  sem duplicatas, objetos em tiles válidos/IDs conhecidos, slots válidos e quantidades
  no limite, relógio/timeline não negativos, remainder de taxa coerente, invariante
  de pulsos compatível com o relógio, posição finita e não bloqueada, ator/guardião
  em células válidas. Em qualquer erro, lance `InvalidDataException` e mantenha a
  sessão anterior intacta.
- Restaure relógio/timeline/agendador em estado consistente: o agendador da amostra
  reagenda o próximo pulso em `(Pulses + 1) * intervalo` e rejeita um save cujo
  relógio não caiba nessa janela.

## 7. Apresentação e UI

- `Camera2D` com zoom/clamp no mundo (`GetVisibleWorldSize`, `ClampToWorld`,
  `WorldToInternal`, `InternalToWorld`) e `PresentationLayout.Calculate` para escala
  inteira/letterboxing; alvo de mouse e HUD devem usar as mesmas transforms.
- `SlotGridLayout` para geometria/hit test de inventário e baú; `SlotSelection` para
  seleção; `Light2D` para luzes com `TryProject`; `FrameDiagnostics` para métricas.
- A amostra desenha texto com um bitmap 3×5 próprio em `DrawRectangle`; isso evita
  copiar fonte/asset do Game. Se seu jogo usar outro texto, mantenha a mesma regra de
  assets/licenças.

## 8. Testes e prova de fronteira

- Projeto de testes referencia seu jogo + `CCChaos.Engine` + xunit v3 + MonoGame
  DesktopGL; **nunca** `CCChaos.Game`. Copie/linke os mapas próprios para a saída.
- Cubra: sessão pura (interação, bloqueio modal, colisão, portal/fade, pausa,
  determinismo, save/restore e rejeição atômica de saves adulterados), persistência
  real em diretório temporário (`Directory.CreateTempSubdirectory`), apresentação/
  alvos e arquitetura.
- Testes de arquitetura mínimos (como em `SampleArchitectureTests`): fecho de
  `ProjectReference` do executável contém só Engine; Engine não tem
  `ProjectReference`; assemblies e `deps.json` da amostra/testes não citam
  `CCChaos.Game`; saída não contém `CCChaos.Game.dll`; conteúdo usa tileset/IDs
  próprios.
- Verificação manual recomendada em máquina com gráfico: build Debug/Release, testes,
  `--version`, execução isolada curta (`--frames` + save/captura), segunda execução no
  mesmo save para provar recarga, e descarte limpo no resumo. Registre claramente o
  que foi executado e o que permanece `NOT VERIFIED` (visual, áudio, HiDPI, Windows).
- Classifique os testes pelo que eles realmente referenciam e executam, não pela
  pasta: `ENGINE_CONTRACT_TEST` (contratos públicos só com Engine),
  `ENGINE_UNIT_TEST` (mecanismos da Engine sem Game), `GAME_UNIT_TEST` (regras do
  jogo), `GAME_INTEGRATION_TEST` (vários sistemas/save/cena juntos),
  `RUNTIME_OR_GRAPHICS_TEST` (smoke/captura/perfil com dispositivo, fora do xunit) e
  `CONTENT_VALIDATION_TEST` (validação de conteúdo/dados). Um teste de jogo que só
  toca a Engine deve ser descrito como `ENGINE_UNIT_TEST`, não como integração do
  Game; um teste com `GraphicsDevice` não é headless.

## 9. Erros comuns a evitar

- Referenciar `CCChaos.Game` “só para reutilizar um helper”: quebra a fronteira e
  esconde acoplamento; corrija na Engine apenas se o mecanismo for genérico.
- Criar um projeto “Shared” antes do segundo consumidor real.
- Reutilizar o save `v1` ou os IDs/mapas do Game; cada jogo tem schema e conteúdo
  próprios.
- Restaurar gráficos, relógio ou contêineres em etapas antes de validar tudo: o
  estado parcial é pior que a recusa.
- Chamar API de render/input/save durante `Draw` ou dentro de callbacks de agendamento
  sem respeitar as barreiras existentes.

## 10. Avaliação de boilerplate e decisão de composição (§10.1)

O caminho de um novo jogo foi auditado usando a amostra como consumidor real. As
opções consideradas foram:

| Opção | Custo/benefício observado | Decisão |
|---|---|---|
| Apenas documentação/exemplos | Zero API nova; o host ainda precisa ser escrito, mas o guia e a amostra mostram o ciclo completo | **Adotada como base**; insuficiente sozinha para provar compilação/execução |
| Pequenos helpers concretos na Engine | Só se houvesse lógica repetida em dois jogos. A amostra escreve seu próprio host, CLI, save DTO e bitmap de texto; a Engine já fornece os mecanismos (mapa, colisão, tempo, containers, render, save) | **Nenhum helper novo**: evitar API sem segundo consumidor |
| Composição de serviços explícita no host | O host cria `Game`, `GraphicsDeviceManager`, carrega mapas/texturas, instancia `SpriteRenderer`, sessão pura e store; ciclo de vida fica visível em `LoadContent/Update/Draw/Dispose` | **Adotada** |
| `GameComponent`/`DrawableGameComponent` do MonoGame | Poderia organizar subcomponentes, mas adicionaria ordem de inicialização/descarte e estado compartilhado global para um host pequeno; a amostra separa naturalmente sessão pura × host | **Rejeitada para o núcleo**; disponível ao jogo se ele próprio quiser |
| Host auxiliar/`EngineBuilder` genérico | Exigiria registro/configuração universal, reflexão ou ciclo de vida paralelo ao de MonoGame | **Rejeitada** |
| Container DI, registro global, descoberta por reflexão, gerenciador genérico de ciclo de vida | Sem benefício comprovado; escondem dependências e ordem de descarte | **Rejeitadas explicitamente** |

**Decisão:** manter MonoGame `Game` como host, composição manual e helpers concretos
apenas na Engine quando um mecanismo genérico já existir; a amostra e este guia são a
prova de uso. Não foi criado `EngineBuilder`, registry, container DI nem template
oculto.

Métricas observadas (sem inventar “percentual de reuso”): antes da Fase 33 não havia
segundo consumidor; depois, `CCChaos.Engine.PortabilitySample` tem **6 arquivos `.cs`
(1.476 linhas)** + 2 mapas JSON (8.563 B), com `PortabilitySampleGame.cs` (500 linhas)
concentrando host/gráfico/CLI, `SampleWorldSession.cs` (663 linhas) de lógica pura,
`Program.cs` (106), `PixelText.cs` (101), `SampleRules.cs` (55) e `SampleSaveData.cs`
(51). A Engine não ganhou classes de bootstrap; ganhou somente os dois `EXTEND`s
(`AreaWorldState.Enumerate()` e escrita limitada no `JsonSaveStore`). O custo
remanescente por jogo é escrever host, HUD/UI, assets, validação semântica, schema de
save e regras de domínio.

## 11. Template de projeto opcional (§10.2)

Avaliação: um `dotnet new` próprio só se justificaria se (a) a API pública estivesse
estável, (b) o template não copiasse código do Game, (c) compilasse e rodasse no
mesmo SDK/MonoGame, (d) tivesse testes e fosse fácil de personalizar, e (e) não
adicionasse dependências. Hoje a API ainda evolui dentro do repositório e a amostra
`Lumen Drift` + este guia já oferecem um exemplo executável e testado, sem risco de
um template gerado ficar obsoleto. **Decisão: não criar template nesta fase**
(`DEFER`); reavaliar quando houver um segundo jogo externo real ou pedido do
proprietário.

## 12. Consumo e publicação local (§10.3)

| Forma de consumo | Avaliação | Decisão |
|---|---|---|
| `ProjectReference` para `CCChaos.Engine.csproj` | Funciona no monorepo, sem empacotamento, determinística; a amostra e o Game usam | **Selecionada** |
| Pacote NuGet local/temporário (`dotnet pack` + feed local) | Útil se um consumidor externo não puder referenciar o projeto; exige empacotar MonoGame/`PrivateAssets`, versionar e documentar o feed; não é necessário para a prova atual | **Não adotado**; caminho documentado se surgir consumidor externo |
| Pacote NuGet versionado/publicado em registro | Exigiria semver estável, política de API, release e publicação remota | **Fora do escopo**; nenhuma publicação remota foi feita |
| Módulos opcionais separados | Não existem módulos de gameplay compartilhados e a Engine é uma assembly única | **Não aplicável hoje** |

O `CCChaos.Engine.PortabilitySample.csproj` é `IsPackable=false`; não houve `pack`,
push de pacote, tag ou release. Qualquer publicação futura exige autorização
específica do proprietário.

## 13. Estratégia de Content Pipeline para o novo jogo (§11)

- **Base MonoGame:** use `Content.mgcb`/`ContentManager`/fontes/assets nativos
  quando o jogo tiver PNG, fontes, efeitos ou áudio próprios; o pipeline de conteúdo
  do MonoGame continua sendo a fonte de carregamento e ownership desses recursos.
  `CCChaos.Engine` não possui MGCB, fontes nem assets e não deve conhecer
  `Content/CCChaos`, `FarmProps.png`, `FarmingAtlas`, `FishingIconAtlas`,
  `foraging.json` ou `economy.json`.
- **Leitores genéricos da Engine:** use `TiledMapReader` para mapas Tiled JSON e
  `TileMapRenderer`/`SpriteRenderer` com as `Texture2D` que o jogo criou/carregou.
  `TileMap`/`MapObject` são dados; a interpretação de objetos, camadas e propriedades
  pertence ao jogo.
- **Amostra sem assets:** `Lumen Drift` não usa MGCB, PNG ou fonte; cria duas
  `Texture2D` procedurais (tiles 64×16 e sprites 80×16), desenha texto com bitmap 3×5
  próprio e copia dois mapas JSON para saída. Isso prova que a Engine não depende de
  conteúdo do CCChaos, mas não prova MGCB/fonte/áudio em segundo consumidor.
- **Validação:** mantenha a validação semântica (IDs, dimensões, referências,
  regras de domínio) no jogo; o `ContentValidator` do Game (197 arquivos em
  `Content/`, 13 JSONs de dados, 10 mapas, localização e manifesto) é específico do
  CCChaos e não deve ser movido para a Engine. O leitor Tiled já rejeita formato
  inválido; valide o mapa no carregamento da sessão, como a amostra faz.
- **Ownership/descarte:** `ContentManager` descarta recursos que carregou; o jogo não
  deve descartar `Texture2D` do manager manualmente. Recursos próprios (texturas
  procedurais, render targets do `SpriteRenderer`, canais de áudio) devem ter um dono
  claro e ser descartados no `Dispose` do host/renderer; ao redimensionar, recrie os
  recursos dependentes do tamanho. Detalhes e riscos estão em
  `ENGINE_REUSE_AUDIT.md` §13.

## 14. Execução e prova da amostra

Com o SDK do projeto (`~/.local/share/ccchaos/dotnet`), sem tocar em saves pessoais:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- --version
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- \
  --frames 330 --save-directory /tmp/opencode/phase33/sample-save-dir \
  --capture /tmp/opencode/phase33/sample-capture.png
dotnet test tests/CCChaos.Engine.PortabilitySample.Tests/CCChaos.Engine.PortabilitySample.Tests.csproj \
  -c Release --no-build
```

A primeira execução grava `drift-save.json` no diretório isolado (`load=Missing`,
`save=Saved`); a segunda, no mesmo diretório, carrega (`load=Loaded`,
`loadedFromSave=True`) e avança relógio/pulsos de forma determinística. O resumo
imprime área, posição, inventário/baú, luzes, pulsos, ticks/timeline e descarte
(`renderer`, `textures`, `lightingOwned`, `activeEntities`). O PNG 768×448 é gerado
pelo `SpriteRenderer`; sua inspeção visual é do proprietário. Use `--save-directory`
sempre absoluto e isolado; nunca aponte para um perfil pessoal.

## 15. Referência concreta

Consulte `src/CCChaos.Engine.PortabilitySample/*` e
`tests/CCChaos.Engine.PortabilitySample.Tests/*` como exemplo executável, e
`docs/phases/33/ENGINE_CAPABILITY_PARITY.md` para o que foi ou não demonstrado por
dois consumidores reais. A amostra é uma prova técnica, não um novo jogo do projeto
nem autorização de fase futura.
