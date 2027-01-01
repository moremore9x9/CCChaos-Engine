# CCChaos Engine — Guia Oficial de Desenvolvimento de Jogos

**Versão de referência:** `0.3.2` (Fase 32 aceita) · **Estado documental:** 01/01/2027 · **Plataforma executada:** Linux x64

> **Natureza deste guia.** Este é o guia técnico oficial para desenvolver jogos 2D sobre a **CCChaos Engine** usando C#/.NET 10 e MonoGame. Ele explica como usar os sistemas existentes, quais contratos são reutilizáveis e quais decisões pertencem a cada jogo. O estado corrente do repositório, a arquitetura consolidada, as decisões e o histórico detalhado pertencem, respectivamente, a [`README.md`](../README.md), [`ARCHITECTURE.md`](ARCHITECTURE.md), [`DECISIONS.md`](DECISIONS.md) e [`PROGRESS.md`](PROGRESS.md); este guia não substitui esses documentos nem cria autorização para novas fases.

> **Estado de referência (01/01/2027).** A Fase 32 foi encerrada e aceita pelo proprietário (`9cbd1d9`, tag anotada `phase-32`, versão `0.3.2`). A Fase 33 foi executada em 31/12/2026 e **aceita e encerrada formalmente pelo proprietário em 01/01/2027**, com tag anotada `phase-33` (`main` e tag enviados ao `origin`); a Fase 34 não está autorizada. A verificação registrada da auditoria da Fase 33 (31/12/2026) é: builds Debug/Release 0 warnings/0 erros, **2.083/2.083** testes em Debug e Release, `--validate-content` 0 erros/0 avisos, smoke `--frames 180` rc=0, `--profile 1800` e `--scene-cycles 2` rc=0, e a amostra independente `CCChaos.Engine.PortabilitySample` executada em Release em duas execuções isoladas com save/load e captura PNG 768×448. No encerramento de 01/01/2027, a agenda do Vizinho foi ampliada com uma rotina de Fazenda/casa e variante `winter:1`, e o corte final registrou **2.086/2.086** testes em Debug e Release (2.083 da auditoria + 3 novos) e a adoção da **The Unlicense** (`LICENSE`). Reconfirme sempre contagens e resultados na HEAD usada; eles são evidência datada, não garantia permanente.

> **Legenda de maturidade.** **Implementado e verificado:** existe no código e possui teste/evidência registrada. **Parcial:** existe com limites conhecidos ou cobertura incompleta. **Planejado / não autorizado:** não existe ou depende de decisão explícita do proprietário. Trechos de código marcados **conceituais** ilustram o uso das APIs, mas não são um projeto compilável completo. Itens **NOT VERIFIED** (por exemplo Windows em runtime, áudio físico, input físico interativo, HiDPI e aprovação estética) não devem ser apresentados como comprovados.

## Sumário

**Parte I — Fundamentos**
- [Capítulo 1: Introdução à CCChaos Engine](#capítulo-1-introdução-à-ccchaos-engine)
- [Capítulo 2: Ambiente, Comandos e Fluxos de Execução](#capítulo-2-ambiente-comandos-e-fluxos-de-execução)
- [Capítulo 3: Estrutura do Repositório e Fronteiras Arquiteturais](#capítulo-3-estrutura-do-repositório-e-fronteiras-arquiteturais)
- [Capítulo 4: Ciclo de Vida da Aplicação e Loop de Jogo](#capítulo-4-ciclo-de-vida-da-aplicação-e-loop-de-jogo)
- [Capítulo 5: Primeiros Passos — Criando um Jogo sobre a Engine](#capítulo-5-primeiros-passos--criando-um-jogo-sobre-a-engine)

**Parte II — A Engine por subsistema**
- [Capítulo 6: Renderização, Câmera e Apresentação](#capítulo-6-renderização-câmera-e-apresentação)
- [Capítulo 7: Mapas Tiled, Colisão, Navegação e Targeting](#capítulo-7-mapas-tiled-colisão-navegação-e-targeting)
- [Capítulo 8: Entidades, Animação, Entrada, Tempo e RNG](#capítulo-8-entidades-animação-entrada-tempo-e-rng)
- [Capítulo 9: Cenas, Estado do Mundo e Persistência](#capítulo-9-cenas-estado-do-mundo-e-persistência)
- [Capítulo 10: Contêineres, Combate, UI, Áudio e Diagnóstico](#capítulo-10-contêineres-combate-ui-áudio-e-diagnóstico)

**Parte III — Construindo um jogo**
- [Capítulo 11: Arquitetura de Gameplay e Padrões de Implementação](#capítulo-11-arquitetura-de-gameplay-e-padrões-de-implementação)
- [Capítulo 12: Tempo, Calendário, Dia e Clima](#capítulo-12-tempo-calendário-dia-e-clima)
- [Capítulo 13: Agricultura, Ferramentas, Recursos e Inventário](#capítulo-13-agricultura-ferramentas-recursos-e-inventário)
- [Capítulo 14: Economia, Comércio, Remessa e HUD](#capítulo-14-economia-comércio-remessa-e-hud)
- [Capítulo 15: Pesca, Coleta Silvestre, NPCs e Diálogo](#capítulo-15-pesca-coleta-silvestre-npcs-e-diálogo)
- [Capítulo 16: Interface, Developer Tools, Arte e Conteúdo](#capítulo-16-interface-developer-tools-arte-e-conteúdo)

**Parte IV — Qualidade, operação e referência**
- [Capítulo 17: Testes, Validação e Qualidade](#capítulo-17-testes-validação-e-qualidade)
- [Capítulo 18: Boas Práticas, Padrões e Armadilhas](#capítulo-18-boas-práticas-padrões-e-armadilhas)
- [Capítulo 19: Limitações Atuais, Plataformas e Roadmap](#capítulo-19-limitações-atuais-plataformas-e-roadmap)
- [Capítulo 20: Fluxo de Trabalho Prático de Desenvolvimento](#capítulo-20-fluxo-de-trabalho-prático-de-desenvolvimento)
- [Apêndice A: Mapa dos Documentos e do Histórico](#apêndice-a-mapa-dos-documentos-e-do-histórico)

---

## Parte I — Fundamentos

## Capítulo 1: Introdução à CCChaos Engine

A **CCChaos Engine** é uma engine 2D especializada, escrita em **C#/.NET 10** sobre **MonoGame.Framework.DesktopGL 3.8.6**. A aplicação de referência é `CCChaos.Game` (o jogo de demonstração/fazenda), e `CCChaos.Engine.PortabilitySample` (“Lumen Drift”) é uma amostra independente de portabilidade da API pública. Engine, Game e amostra evoluem juntos, mas têm papéis distintos.

### 1.1 O que a Engine fornece

A Engine reúne mecanismos genéricos e técnicos, sem conhecer regras de fazenda, economia, pesca, clima ou personagens específicos do jogo:

- **Renderização e apresentação:** `SpriteRenderer`, resolução interna com letterboxing, `PresentationLayout`, `Camera2D`, ordenação determinística por profundidade, spritesheets, luz 2D, partículas, fade e escala de UI.
- **Mapas e espaço:** leitura de um subset estrito de Tiled JSON (`Tmj`), `TileMap`, culling/render de camadas, colisão em grade, grade de obstáculos dinâmicos, consultas de grade, BFS determinística e `AreaGraph`.
- **Entidades e interação:** identidade/posição genéricas, coleção de entidades, consulta de interação, targeting direcional/mundial/cursor e animação por quadros.
- **Entrada e tempo:** abstração de dispositivo por ação, composição teclado/mouse, estado pressed/held/released, gate de input modal, rastreamento de hold, relógio de simulação, timeline de passo fixo, scheduler e pausa por domínios.
- **Mundo e persistência:** estado genérico por área para objetos colocados, containers e transações atômicas, `JsonSaveStore<T>` versionado com limite de tamanho e publicação atômica.
- **UI, combate e suporte:** utilidades de diálogo, foco, seleção, grade de slots, quebra de texto, caixa de ataque, vida, hit/impacto/recuo, canal de áudio, RNG determinístico (`DeterministicRandom`) e diagnóstico de frame.

A Engine **não** fornece uma API de gameplay de Stardew Valley. Plantar, colher, vender, pescar, pregar, mudar de estação, controlar energia, abrir lojas, conduzir NPCs ou desenhar o HUD são políticas do jogo, implementadas em `CCChaos.Game` e disponíveis como referência de implementação — não como biblioteca obrigatória para novos jogos.

### 1.2 Relação com MonoGame

MonoGame continua sendo a base de execução, renderização, entrada, conteúdo e áudio. A Engine:

- recebe `GameTime`, `GraphicsDevice`, `SpriteFont`, `Texture2D`, `SoundEffect` e estados de teclado/mouse do host;
- não substitui o `Game` loop, o `ContentManager` nem o pipeline MGCB;
- não cria um renderer concorrente fora de `SpriteRenderer` nem um segundo relógio de simulação;
- não referencia `CCChaos.Game`.

O host MonoGame continua responsável por inicializar `GraphicsDeviceManager`, carregar conteúdo, chamar `Update`/`Draw`, pausar/retomar e descartar recursos próprios. A Engine fornece os blocos para compor essas etapas, não um framework de injeção de dependência nem um bootstrap mágico.

### 1.3 Inspiração em Stardew Valley

**Stardew Valley é a referência funcional principal do `CCChaos.Game`**, não apenas visual. O projeto busca fidelidade ao comportamento documentado onde isso é tecnicamente sensato: regras, exceções, fluxo de tempo, mundo, controles e persistência. A implementação é própria; não copie código, sprites, mapas, diálogos, áudio ou outros assets proprietários de Stardew Valley.

Ao desenvolver uma mecânica:

1. Diferencie comportamento verificado, interface de modding documentada, inferência arquitetural e desconhecido.
2. Consulte a Wiki específica e a versão/plataforma relevante; não invente regras.
3. Reproduza o comportamento com código e conteúdo originais.
4. Prefira fidelidade funcional verificável a semelhança visual ou nomes de classes.
5. Este guia documenta o que existe no CCChaos na HEAD de referência; não é uma promessa de paridade completa.

### 1.4 Engine, Game e amostra

| Produto | Papel | Pode referenciar | Não pode referenciar |
|---|---|---|---|
| `CCChaos.Engine` | Mecanismos genéricos reutilizáveis | MonoGame e bibliotecas do framework | `CCChaos.Game` |
| `CCChaos.Game` | Jogo de demonstração/fazenda e políticas concretas | `CCChaos.Engine`, MonoGame | — |
| `CCChaos.Engine.PortabilitySample` | Consumidor de prova com identidade, mapas, regras e save próprios | `CCChaos.Engine`, MonoGame | `CCChaos.Game` |

Regra prática: **desenvolva a Engine para suportar jogos e desenvolva o jogo para exercitar a Engine**, sem transformar `CCChaos.Game` em biblioteca compartilhada. Se uma necessidade for técnica e reutilizável, avalie a Engine; se for uma regra concreta de jogo, mantenha no jogo.

### 1.5 Ordem de prioridades

1. **Correção** — comportamento e estado íntegros.
2. **Fidelidade funcional** — regras e exceções verificáveis.
3. **Integridade de estado/save** — nenhum save inválido deve destruir a sessão ou duplicar recompensas.
4. **Compatibilidade** — saves e APIs evoluem com migração planejada.
5. **Simplicidade e manutenção** — sem abstração especulativa.
6. **Desempenho medido** — otimize apenas com medição e metas do cenário.
7. **Extensibilidade justificada** — só quando houver responsabilidade real e consumidor demonstrado.

### 1.6 Estado resumido do projeto de referência

O `CCChaos.Game` já contém um jogo de fazenda jogável em escopo recortado: fazenda com 10 áreas (Fazenda, casa, estufa e sete mapas ecológicos), calendário de quatro estações, agricultura com qualidade/fertilizantes/aspersores/árvores frutíferas/estufa, ferramentas e recursos, energia e colapso, inventário expansível 12/24/36 e baú, economia com carteira/ledger, comércio com lojas e NPC itinerante, remessa diária com resumo noturno, pesca com minijogo e equipamento, coleta silvestre sazonal, NPCs e diálogo, HUD, menu do jogador, título, perfis de save e Developer Tools opt-in. Há funcionalidades parciais/placeholders: várias abas de menu, conteúdo/arte final, audio e alguns sistemas de progressão. Consulte [`README.md`](../README.md) e [`PROGRESS.md`](PROGRESS.md) para o inventário exato e datado.

---

## Capítulo 2: Ambiente, Comandos e Fluxos de Execução

### 2.1 SDK e ferramentas fixadas

O repositório fixa o ambiente em `global.json` e `Directory.Build.props`:

- **SDK:** .NET 10 — baseline validada `10.0.403` (runtime `10.0.14`).
- **Linguagem:** C# com `Nullable` habilitado, `TreatWarningsAsErrors`, `Deterministic`.
- **MonoGame:** `MonoGame.Framework.DesktopGL` **3.8.6**.
- **Testes:** xUnit v3 **4.0.2** sobre Microsoft.Testing.Platform.
- **Versão:** `0.3.2` em `Directory.Build.props` (Fase 32 aceita). A Fase 33 não alterou a versão.

Não faça upgrade de SDK, MonoGame, xUnit ou workloads para “fazer compilar” sem autorização adequada. Com o SDK .NET 10 no `PATH`, prossiga; se ele estiver instalado fora do `PATH`, defina `DOTNET_ROOT` para o diretório que contém o executável `dotnet` (substitua o caminho de exemplo) e inclua-o no `PATH`:

```sh
export DOTNET_ROOT="/caminho/para/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --info
```

Requisitos adicionais: Git, driver OpenGL funcional e bibliotecas nativas do MonoGame DesktopGL para modos gráficos. Linux x64 é a plataforma executada; Windows x64 é cross-published, não runtime verificado. Android e macOS não têm build/runtime comprovados.

### 2.2 Comandos oficiais de build e teste

```sh
dotnet restore CCChaos.sln

dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1

dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

- `--no-restore` exige restore válido; `--no-build` exige build válido da configuração correspondente.
- `-m:1` limita o paralelismo do build; é o comando documentado do repositório.
- O comando de teste usa a sintaxe do Microsoft.Testing.Platform/xUnit v3 (`--solution`), não o filtro antigo de `dotnet test` sem verificar o projeto.
- Não há recompilação automática ao rodar testes com `--no-build`.

### 2.3 Launcher `./play`

Na raiz do repositório, `./play` detecta o SDK via `DOTNET_ROOT`, `PATH` ou locais usuais de instalação do sistema/usuário e executa o jogo com opções próprias:

| Opção | Comportamento |
|---|---|
| `--build` | Compila a configuração escolhida com `--no-restore`; requer restore prévio |
| `--release` | Usa Release; padrão é Debug |
| `--dev-tools` | Habilita o painel de Developer Tools na execução direta |
| `--no-dev-tools` | Usa catálogo temporário normal com painel desligado |
| `--personal` | Usa o catálogo pessoal; painel desligado por padrão; proibido em testes; conflita com `--save-root`, `--save-directory` e `--dev-tools` explícito |
| `--help`, `-h` | Ajuda do launcher |

Na execução interativa padrão, `./play` cria um **novo sandbox temporário isolado** e habilita Developer Tools (`I`). `--personal` usa `LocalApplicationData/CCChaos/Demo` (ou equivalente por SO) e nunca deve ser usado em testes. Argumentos após `--` são repassados ao jogo; uma opção desconhecida também é repassada como argumento do jogo. Modos de automação/informação (`--validate-content`, `--version`, `--data-root`, capturas, perfis etc.) não recebem painel implícito.

### 2.4 CLI do `CCChaos.Game`

Argumentos conhecidos (confirme a combinação em `Program.cs`/`README.md` na HEAD):

| Grupo | Argumentos | Observação |
|---|---|---|
| Validação headless | `--validate-content [raiz]` | Valida conteúdo sem abrir janela; retorno 0 sem erros, 1 com erros, 2 uso inválido; raiz opcional para validar origem em vez do compilado |
| Smoke e ciclo | `--frames N`, `--scene-cycles N` | `--frames` executa N frames e encerra; `--scene-cycles` exercita transições/recursos |
| Perfil | `--profile N`, `--profile-arena N`, `--profile-atmosphere N` | Cenas de perfil em Release; use log isolado |
| Capturas | `--phase28-capture <dir>`, `--phase29b-capture <dir>`, `--phase30-capture <dir>`, `--phase31-capture <dir>`, `--title-capture <dir>` | Diretório absoluto novo ou vazio, exclusivo; recusam `--personal`, `--dev-tools` e conflitos; criam save temporário isolado |
| Título/menu | `--title-profile N`, `--title-cycles N`, `--title-capture`, `--title-reopen`, `--title-advance-fixture`, `--player-menu-tour` | Ver combinações e faixas em `Program.cs`/`README.md` |
| Sessão/save | `--save-directory <dir>`, `--save-root <dir>`, `--combat-demo`, `--dev-tools`, `--no-dev-tools`, `--personal` | `--save-directory` grava `save.json` no diretório; `--save-root` é catálogo de sandbox; `--combat-demo` exige save isolado e não é o jogo normal |
| Ambiente | `--version`, `--data-root`, `--preview-season 0–3` | Informação/ajustes permitidos; confirme uso no `Program.cs` |
| Ajuda | `--help`/uso do `Program.cs` | Verifique exclusividades antes de combinar opções |

**Sempre use save isolado** em provas que possam ler/gravar estado: diretório temporário novo ou sandbox explícito. Nunca toque no catálogo pessoal em testes. Os saves de mundo do jogo usam envelope JSON v1, limite de 1 MiB e publicação atômica; preferências de título usam arquivo próprio (`title-options.json`, limite 4 KiB).

### 2.5 CLI da amostra independente

```sh
work="$(mktemp -d)"
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- --version
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- \
  --frames 330 --save-directory "$work" \
  --capture "$work/capture.png"
```

A amostra aceita somente `--version` (sozinho; imprime `Lumen Drift Portability Sample 1.0.0`), `--frames N` (`N > 0`), `--save-directory <caminho absoluto>` e `--capture <arquivo absoluto>`. Opção/combinação inválida retorna 2; exceção retorna 1 com mensagem no `stderr`. O save próprio é `drift-save.json`, schema v1, e o save padrão fica em `Path.Combine(Path.GetTempPath(), "ccchaos-portability-sample")` — ainda assim, passe sempre um diretório isolado nas provas. Sem `--capture`, nenhum PNG é gerado; sem `--frames`, a execução é interativa.

### 2.6 Publicação local

```sh
scripts/publish.sh --version 0.3.2 --target both
python3 scripts/release_package.py verify \
  artifacts/release/0.3.2/CCChaos-0.3.2-linux-x64.tar.gz
```

O pipeline gera pacotes self-contained Linux x64 e Windows x64, com `SHA256SUMS` e `release.json`. A versão publicada atualmente é `0.3.2`; os pacotes ficam em `artifacts/release/0.3.2/`. Não há upload, release público, updater, code signing ou loja. Pacote self-contained dispensa o SDK no destino, mas ainda depende de driver OpenGL, bibliotecas nativas, áudio e permissões. Publicar não prova execução em Windows. O material original está sob **The Unlicense** ([`LICENSE`](../LICENSE)); componentes de terceiros mantêm suas licenças e avisos ([`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md), [`DEPENDENCY-NOTICES.txt`](../DEPENDENCY-NOTICES.txt)). Os pacotes 0.3.2 existentes foram gerados antes dessa adoção e ainda não incluem `LICENSE`; futuras publicações devem empacotá-lo junto dos avisos e preservar os textos de terceiros. A auditoria e as pendências estão em [`PHASE33_LICENSE_REPORT.md`](phases/33/PHASE33_LICENSE_REPORT.md).

---

## Capítulo 3: Estrutura do Repositório e Fronteiras Arquiteturais

### 3.1 Projetos da solução

A solução `CCChaos.sln` tem **seis projetos**:

| Projeto | Tipo | Referências de projeto | Conteúdo principal | Testes/casos |
|---|---|---|---|---|
| `src/CCChaos.Engine` | Biblioteca | Nenhuma | 77 arquivos-fonte; mecanismos genéricos | — |
| `src/CCChaos.Game` | Executável (Exe) | `CCChaos.Engine` | 183 arquivos-fonte; demo/fazenda | — |
| `src/CCChaos.Engine.PortabilitySample` | Executável (Exe) | `CCChaos.Engine` | 6 arquivos-fonte; Lumen Drift | 25 testes no projeto de testes próprio |
| `tests/CCChaos.Engine.Tests` | Testes | `CCChaos.Engine`, `CCChaos.Game` | Mecanismos Engine + Game | 1.953 casos (501 Engine-only + 1.452 Game) |
| `tests/CCChaos.Engine.Contracts.Tests` | Testes | `CCChaos.Engine` | Contratos públicos só Engine | 105 casos `ENGINE_CONTRACT_TEST` |
| `tests/CCChaos.Engine.PortabilitySample.Tests` | Testes | `CCChaos.Engine.PortabilitySample`, `CCChaos.Engine` | Comportamento, apresentação, arquitetura | 25 casos |

Total registrado na Fase 33: **2.083 testes** (`1.953 + 105 + 25`).

Grafo aprovado de dependências:

```text
CCChaos.Engine                         → (sem ProjectReference)
CCChaos.Game                           → CCChaos.Engine
CCChaos.Engine.PortabilitySample       → CCChaos.Engine
CCChaos.Engine.Tests                   → CCChaos.Engine + CCChaos.Game
CCChaos.Engine.Contracts.Tests         → CCChaos.Engine
CCChaos.Engine.PortabilitySample.Tests → CCChaos.Engine.PortabilitySample + CCChaos.Engine
```

Não crie ciclos, referências não autorizadas nem um módulo `CCChaos.Gameplay.*` novo sem ao menos **dois consumidores reais** e contrato comum demonstrado. Se um módulo compartilhado existir no futuro, ele pode depender da Engine e nunca de `CCChaos.Game`.

### 3.2 Fronteira de API pública

`EnginePublicApiBoundaryTests`, `SampleArchitectureTests` e `SolutionArchitectureTests` protegem:

- API pública da Engine nos namespaces `CCChaos.Engine.*`, expondo apenas tipos técnicos de Engine/System/MonoGame.
- Ausência de conceitos de domínio do CCChaos/Game na API pública da Engine (por exemplo Demo, Farm, Crop, Fish, Forag, Stardew, Sprinkler, Greenhouse, Wallet, Shipping, Npc, Weather, Season, Calendar, Hotbar, Economy, Quest, Backpack, FruitTree, Mine).
- Fecho de `ProjectReference`, assemblies, `deps.json` e saída da amostra sem `CCChaos.Game`.
- Usuários da amostra consumindo apenas Engine + MonoGame, com IDs `drift.*`, mapas Tiled próprios (`Content/Maps/courtyard.json`, `terrace.json`), save `drift-save.json` e texturas procedurais próprias.

Qualquer exceção exige decisão explícita e atualização conjunta dos testes arquiteturais.

### 3.3 Organização do código

**`src/CCChaos.Engine/`** (namespaces `CCChaos.Engine.<Área>`):

- `Animation/`, `Audio/`, `Collision/`, `Combat/`, `Containers/`, `Diagnostics/`, `Entities/`, `Input/`, `Maps/`, `Navigation/`, `Persistence/`, `Randomness/`, `Rendering/`, `Scenes/`, `Simulation/`, `Targeting/`, `UI/`, `World/`.
- `WindowSettings.cs`, `Properties/AssemblyInfo.cs`.
- A Engine **não contém assets, mapas, conteúdo MGCB nem políticas de gameplay**.

**`src/CCChaos.Game/`**:

- `Content/` (`Audio`, `Data`, `Effects`, `Fonts`, `Localization`, `Manifests`, `Maps`, `Sprites`, `Textures`, `Tilesheets`).
- `ContentValidation/`, `Diagnostics/`, `World/`, `Persistence/`.
- `Gameplay/` (`Calendar`, `Combat`, `Containers`, `Economy`, `Farming`, `Fishing`, `Foraging`, `Input`, `Npc`, `Resources`, `Tools`).
- `Presentation/` (`Audio`, `Effects`, `Rendering`, `UI`, `UI/DeveloperTools`, `UI/PlayerMenu`, `UI/Title`).
- `Program.cs`, `DemoConfiguration.cs`, `DemoGame*.cs` (parciais), `DemoSaveData.cs` e demais tipos internos do jogo.

**`src/CCChaos.Engine.PortabilitySample/`**:

- `Program.cs` (CLI e códigos de saída), `PortabilitySampleGame.cs` (host MonoGame), `SampleWorldSession.cs` (lógica pura testável sem `GraphicsDevice`), `SampleRules.cs` (identidade/constantes/IDs `drift.*`), `SampleSaveData.cs` (DTO v1 e `IStorageLocation`), `PixelText.cs` (bitmap de texto próprio).
- `Content/Maps/*.json`; sem PNG/MGCB.
- Referências somente `CCChaos.Engine` + MonoGame DesktopGL 3.8.6.

### 3.4 Como classificar uma mudança

Antes de codar, classifique a responsabilidade:

| Classe | Significado | Exemplo |
|---|---|---|
| **KEEP** | O componente existente já atende | `DeterministicRandom`, `ContainerTransaction`, `TileGridQuery` usados por pesca/forragem sem mudança |
| **EXTEND** | Lacuna genérica real em API existente, mantendo compatibilidade | `AreaWorldState.Enumerate()` sem boxing; escrita limitada durante serialização no `JsonSaveStore` |
| **MOVE** | Mecanismo reutilizável mal posicionado; exige prova de genericidade, análise de dependências e testes | Extração só depois de demonstrar que não é regra de jogo |
| **NEW** | Nenhum componente existente atende; crie o mínimo no projeto correto | Nova política de jogo em `CCChaos.Game`; mecanismo técnico sem consumidor ainda exige justificativa forte |

Contagem de arquivos não substitui diagnóstico: muitos arquivos no Game são normais quando a política é do jogo; a falha real é duplicar mecanismo genérico ou congelar a Engine por conveniência. Evite criar helpers/managers genéricos no Game antes de procurar uma API equivalente na Engine.

### 3.5 Documentos e fontes de verdade

| Documento | Conteúdo |
|---|---|
| [`README.md`](../README.md) | Entrada do projeto, estado atual, comandos, controles, CLI, publicação e mapa documental |
| [`AGENTS.md`](../AGENTS.md) | Regras permanentes de trabalho para agentes (arquivo local ignorado pelo Git; não editar sem pedido) |
| [`docs/ARCHITECTURE.md`](ARCHITECTURE.md) | Arquitetura consolidada, ownership, contratos e histórico técnico por fase |
| [`docs/DECISIONS.md`](DECISIONS.md) | Decisões arquiteturais relevantes, migrações e exceções (`D001`–`D108` na referência) |
| [`docs/PROGRESS.md`](PROGRESS.md) | Registro cronológico datado das rodadas, evidências e pendências |
| [`docs/README.md`](README.md) | Mapa/índice documental, incluindo fases e operações |
| [`docs/phases/`](phases/) | Planos, relatórios, capturas e evidências por fase |
| [`docs/ART_DIRECTION.md`](ART_DIRECTION.md) e [`docs/ART_PRODUCTION.md`](ART_PRODUCTION.md) | Direção visual, autoria e política de arte provisória |
| [`docs/operations/GITHUB_READINESS.md`](operations/GITHUB_READINESS.md) | Auditoria de prontidão para publicação (snapshot histórico com cabeçalho de estado) |

O histórico detalhado de cada fase (incluindo lotes de UI, agricultura avançada, economia, pesca, forragem e Fase 33) **não é reproduzido neste guia**; consulte `PROGRESS.md` e `docs/phases/N/`.

---

## Capítulo 4: Ciclo de Vida da Aplicação e Loop de Jogo

### 4.1 Ponto de entrada e host

O executável do jogo (`Program.cs`) interpreta a CLI, valida combinações, cria o host (`DemoGame : Game` no jogo; `PortabilitySampleGame : Game` na amostra) e retorna o código de saída. O host MonoGame típico segue:

```text
Main / CLI
  └─ new Game(options) (define janela, GraphicsDeviceManager, conteúdo)
       └─ Game.Run()
            ├─ Initialize()
            ├─ LoadContent()      // cria renderer, mapas, fontes, áudio, estado inicial
            └─ loop
                 ├─ Update(GameTime)
                 ├─ Draw(GameTime)
                 └─ ... até Exit/Dispose
            └─ UnloadContent()/Dispose()  // descarta renderer e recursos próprios
```

O host é o **dono do estado de sessão**: configuração, assets, relógio, estado de mundo, inventário e progressão. Cenas e componentes visuais são descartáveis e recebem referências/estado do host.

### 4.2 Timestep e atualização

O jogo usa o loop do MonoGame com passo fixo de 60 updates por segundo por padrão (`IsFixedTimeStep = true`, `TargetElapsedTime = 1/60 s`). Em execução normal, MonoGame pode executar mais de um `Update` para um `Draw` quando recupera atraso — não presuma correspondência 1:1 entre updates e frames.

A amostra `PortabilitySampleGame` usa `IsFixedTimeStep = false` e, no modo roteirizado (`--frames`), fornece um `TimeSpan` fixo por update (`166_666` ticks, aproximadamente 16,6666 ms) para determinismo; no modo interativo limita o `elapsed` a 100 ms. Se você precisa de simulação reproduzível, use `FixedStepTimeline`/`SimulationClock` e não dependa de tempo real.

### 4.3 Ordem recomendada de Update

A ordem exata varia por jogo, mas estas invariantes são recomendadas e refletem o jogo de referência:

```text
1. Amostrar input uma única vez (ActionInput.Update / Poll das fontes).
2. Processar foco/janela/áudio global e preferências.
3. Aplicar GameplayInputGate quando houver modal/transição/fade.
4. Processar a UI modal com prioridade (diálogo, menu, prompt de sono, painel).
5. Tratar load (F9) quando permitido.
6. Processar ações de gameplay e pedidos de troca de cena/área.
7. Iniciar transição de dia (sono/colapso) como transação — não mutar a sessão viva antes da validação/gravação.
8. Chamar SceneManager.Update(elapsed) para aplicar troca pendente e atualizar a cena ativa.
9. Salvar (F5) depois da atualização da cena, quando permitido.
10. Atualizar notificações, diagnóstico e UI transitória.
11. Desenhar (passes abaixo) sem mutar estado de gameplay.
```

Regras importantes:

- **Input uma vez por update.** Não chame `Poll()` no meio de regras nem duplique a mutação quando teclado e mouse disparam a mesma intenção.
- **Modalidade antes do mundo.** UI/diálogo/fade/menu bloqueiam o mundo e usam `GameplayInputGate` para exigir soltura antes de retomar (evita click-through e ação residual).
- **Trocas de cena são deferidas.** `SceneManager.RequestChange` registra a troca; ela é aplicada no início do próximo `Update` do manager (que pode ser o mesmo update do host se chamado antes). Não desenhe a cena nova antes da publicação.
- **Fim de dia é uma transação.** Prepare candidato, valide, grave e só então publique; em falha, preserve sessão e save anterior.
- **Load antes da cena; save depois.** Trate o load antes de `SceneManager.Update`; bloqueie save com diálogo aberto, transição de área pendente ou estado transitório não representável.
- **Draw é somente leitura de gameplay.**

### 4.4 Ordem recomendada de Draw

O `SpriteRenderer` usa uma resolução interna lógica e compõe no backbuffer. O esqueleto do frame é:

```csharp
// Exemplo conceitual baseado em PortabilitySampleGame.Draw / DemoGame.
DisplayMetrics display = new(
    GraphicsDevice.PresentationParameters.BackBufferWidth,
    GraphicsDevice.PresentationParameters.BackBufferHeight);

if (!renderer.BeginFrame(display, clearColor, letterboxColor,
        camera, ambientColor, lights, lightStrength))
    return; // janela minimizada/não desenhável: não inicie passes

renderer.BeginWorld(camera, RenderLayer.Background);
// camada de fundo (ex.: chão, água, tapetes)
renderer.EndPass();

renderer.BeginWorld(camera, RenderLayer.World);
// objetos ordenados por DepthSortKey + entidades
renderer.EndPass();

renderer.BeginWorld(camera, RenderLayer.Foreground);
// coberturas, copas, efeitos acima do mundo
renderer.EndPass();

renderer.ComposeLighting();

renderer.BeginUi();
// HUD, modais e texto em coordenadas internas/escala de UI
renderer.EndPass();

renderer.EndFrame();
```

`BeginFrame` retorna `false` quando não há destino desenhável; nesse caso `EndFrame`/passes não devem ser chamados. Cada `BeginWorld`/`BeginOverlay`/`BeginUi` deve ser pareado com `EndPass`. Capturas (`CaptureFrame`) devem ocorrer antes de `EndFrame`. Em `Draw`, evite alocações: pré-aloque buffers, reutilize `StringBuilder` e ordene apenas a fatia ativa.

### 4.5 Descarte e diagnóstico de recursos

Quem cria descarta: o host descarta `SpriteRenderer`, suas texturas procedurais, canais de áudio próprios e cenas possuídas pelo `SceneManager` (que descarta a cena aceita). Assets carregados pelo `ContentManager` são emprestados às cenas e ao renderer; não os descarte manualmente. `Dispose` deve ser idempotente e seguro após falha parcial de carregamento.

O jogo e a amostra registram contagens de recursos no descarte para detectar vazamentos (renderer, texturas, iluminação, entidades ativas, cena, canais). Use `--frames`, `--scene-cycles` e `--profile` para validar o descarte e o cenário antes de considerar uma mudança concluída.

---

## Capítulo 5: Primeiros Passos — Criando um Jogo sobre a Engine

### 5.1 Caminho verificado: a amostra Lumen Drift

O caminho mais novo e comprovado para um segundo consumidor real da Engine é `src/CCChaos.Engine.PortabilitySample` (“Lumen Drift”). Ele demonstra:

- projeto executável que referencia **somente** `CCChaos.Engine` e MonoGame DesktopGL 3.8.6;
- mapas Tiled JSON próprios e vocabulário `drift.*`;
- separação entre host gráfico (`PortabilitySampleGame`) e sessão pura (`SampleWorldSession`);
- texturas procedurais próprias (sem PNG/MGCB), UI de slots, luz, fade, save v1 próprio e captura;
- testes de comportamento, persistência, apresentação, arquitetura e fronteira sem `CCChaos.Game`.

O passo a passo resumido e o modelo de `.csproj` estão em [`docs/phases/33/NEW_GAME_GUIDE.md`](phases/33/NEW_GAME_GUIDE.md). Leia-o antes de criar um jogo novo; este capítulo resume as decisões e aponta as APIs.

### 5.2 Estrutura mínima

```text
MeuJogo/
  MeuJogo.csproj
  Program.cs              # CLI: --version, --frames, --save-directory, ...
  MeuJogoGame.cs          # host MonoGame : Game
  MeuMundoSession.cs      # regras/estado puro, sem GraphicsDevice/Game
  MeuSaveData.cs          # DTO versionado + IStorageLocation próprio
  Content/Maps/*.json     # mapas Tiled próprios copiados para a saída
  Content/Data/*.json     # dados do jogo (se houver)
tests/MeuJogo.Tests/
  MeuJogo.Tests.csproj    # MeuJogo + Engine + xUnit + MonoGame; nunca CCChaos.Game
```

O projeto deve usar `net10.0`, `OutputType=Exe`, `IsPackable=false`, `Nullable`/`TreatWarningsAsErrors` coerentes com o repositório, `ProjectReference` para `src/CCChaos.Engine/CCChaos.Engine.csproj` e `PackageReference` do MonoGame DesktopGL 3.8.6. Se usar assets compilados, adicione `MonoGame.Content.Builder.Task` 3.8.6 e um `Content.mgcb` próprio; a amostra evita assets de imagem e gera texturas em runtime. Mapas Tiled JSON e catálogos dinâmicos devem ser copiados para a saída (`CopyToOutputDirectory=PreserveNewest`, `CopyToPublishDirectory=PreserveNewest`).

Não existe `dotnet new ccchaos-game`, template oficial, `EngineBuilder`, container de DI ou módulo compartilhado de gameplay. A composição é manual e explícita, como na amostra.

### 5.3 Esqueleto conceitual de host

O código abaixo é **conceitual** e cobre o mínimo de janela, renderer e loop. A referência executada é `PortabilitySampleGame.cs`.

```csharp
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MeuJogo;

internal sealed class MeuJogoGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteRenderer? _renderer;
    private readonly Camera2D _camera = new() { Zoom = 2f };

    public MeuJogoGame()
    {
        var window = new WindowSettings
        {
            Width = 768,
            Height = 448,
            Title = "Meu Jogo",
            VSync = true,
            Resizable = true,
        };
        window.Validate();
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = window.Width,
            PreferredBackBufferHeight = window.Height,
            SynchronizeWithVerticalRetrace = window.VSync,
        };
        Window.Title = window.Title;
        Window.AllowUserResizing = window.Resizable;
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / 60d);
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        var rendering = new RenderingSettings
        {
            InternalWidth = 384,
            InternalHeight = 224,
            ScalingMode = ScalingMode.Integer,
        };
        rendering.Validate();
        _renderer = new SpriteRenderer(GraphicsDevice, rendering, enableLighting: false);
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        // 1. amostrar input uma vez; 2. gate modal; 3. atualizar sessão/cenas.
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        SpriteRenderer renderer = _renderer!;
        DisplayMetrics display = new(
            GraphicsDevice.PresentationParameters.BackBufferWidth,
            GraphicsDevice.PresentationParameters.BackBufferHeight);

        if (renderer.BeginFrame(display, Color.Black, Color.Black, _camera))
        {
            renderer.BeginWorld(_camera, RenderLayer.Background);
            // desenhar mapa de fundo aqui
            renderer.EndPass();

            renderer.BeginWorld(_camera, RenderLayer.World);
            // desenhar objetos/entidades aqui
            renderer.EndPass();

            renderer.BeginUi();
            // desenhar HUD aqui
            renderer.EndPass();
            renderer.EndFrame();
        }
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _renderer?.Dispose();
            _renderer = null;
        }
        base.Dispose(disposing);
    }
}
```

Em um jogo real, `Update` deve chamar `ActionInput<TAction>.Update()`, respeitar `GameplayInputGate`, atualizar a sessão (com `SimulationClock`/`FixedStepTimeline`/`SceneManager`) e só então `base.Update`. O `Draw` não deve alterar o estado da sessão.

### 5.4 Padrão de sessão pura

Siga a separação da amostra:

- **Host gráfico:** `Game`, `GraphicsDeviceManager`, `SpriteRenderer`, `ContentManager`, texturas/fontes, input físico, captura e descarte.
- **Sessão pura (`MeuMundoSession`):** mapas (`TileMap`), estado (`WorldState`), entidades (`EntityCollection`), colisão (`DynamicObstacleGrid`), alvos (`TargetResolver`), relógio/timeline/scheduler, RNG, containers, diálogo/fade, regras de interação e save/restore. Ela recebe `TimeSpan` e `ActionInput<T>` e pode ser testada sem janela.
- **Adaptador de apresentação:** deriva câmera/layout/luzes do estado da sessão e desenha; não é fonte de verdade de gameplay.

Isso permite testar quase todo o jogo em `xUnit` sem `GraphicsDevice`, como fazem os 25 testes da amostra (incluindo persistência real em diretório temporário e testes arquiteturais).

### 5.5 Save próprio e restauração atômica

1. Defina um DTO de save **do seu jogo** (a amostra usa `SampleSaveData`, versão 1), somente com estado persistente: área ativa, posição/direção, objetos colocados, inventário/baú, relógio/timeline, RNG, flags e demais cursores. Nada de texturas, cenas, delegates ou estado transitório de UI.
2. Implemente `IStorageLocation` apontando para um diretório próprio e use `JsonSaveStore<MeuSaveData>` com nome de arquivo próprio, versão explícita e limite em bytes.
3. `CaptureSave()` monta o DTO. `Restore()` valida **todo o candidato antes de trocar a sessão**: áreas conhecidas, IDs/tiles válidos, posições finitas/livres, quantidades dentro do limite, relógio/timeline não negativos, invariantes de agendamento e referências de conteúdo. Em qualquer erro, lance `InvalidDataException` ou retorne falha e mantenha a sessão anterior intacta.
4. O envelope do store é `{ "version": N, "data": { ... } }`, com JSON estrito (membros desconhecidos/duplicados rejeitados), limite aplicado durante a serialização, arquivo temporário + `File.Move` atômico e preservação do slot anterior em falha.
5. Saves de novas versões devem ser aditivos/migráveis: campos novos opcionais, valores padrão documentados, migração idempotente e testes com fixture antiga e inválida. Não coloque caminhos absolutos da máquina, segredos ou recursos gráficos no save.
6. Restaure relógio, timeline, RNG e agendador de forma consistente. A amostra rejeita um save cujo contador de pulsos não caiba na janela `(Pulses * intervalo, (Pulses + 1) * intervalo)` e reagenda o próximo pulso em `(Pulses + 1) * intervalo`; callbacks do scheduler são runtime e devem ser reconstruídos, não serializados.

### 5.6 Testes e prova de fronteira para um jogo novo

- Crie `tests/MeuJogo.Tests` referenciando o jogo + Engine + xUnit v3 4.0.2 + MonoGame DesktopGL 3.8.6, **nunca** `CCChaos.Game`.
- Teste sessão pura: movimento/colisão, interação, modal, fade/portal, pausa, determinismo, save/restore e rejeição atômica de save inválido.
- Teste persistência real em `Directory.CreateTempSubdirectory()`; não use save pessoal nem caminho fixo de máquina.
- Copie/linke os mapas próprios para a saída e valide IDs/tiles/objetos.
- Adote testes de arquitetura: fecho de `ProjectReference` do executável contém só Engine; a Engine não referencia projetos; assemblies/`deps.json`/saída não citam `CCChaos.Game`; conteúdo usa tileset/IDs próprios.
- Execute build Debug/Release, testes, `--version`, uma execução roteirizada curta com save/captura e uma segunda execução no mesmo save para provar recarga e descarte limpo.

---

## Parte II — A Engine por subsistema

## Capítulo 6: Renderização, Câmera e Apresentação

### 6.1 Modelo de coordenadas e apresentação

A Engine separa três espaços:

- **Mundo:** coordenadas lógicas de gameplay (tiles, posições de entidades, colisão). O jogo define a escala do tile; o jogo de referência usa 16×16.
- **Interno:** resolução lógica fixa do `RenderingSettings` (por exemplo 480×270 no Game, 384×224 na amostra). Sprites, UI e câmera trabalham nesse espaço após projeção.
- **Janela/backbuffer:** `DisplayMetrics` com largura/altura físicas. `PresentationLayout` calcula o retângulo de destino, escala e letterboxing.

`PresentationLayout.Calculate(Point internalSize, DisplayMetrics display, ScalingMode mode)` retorna o layout. Use `TryScreenToInternal`/`TryWindowToInternal`/`InternalToScreen` para converter ponteiro e desenho; **desenho e hit testing devem usar as mesmas transforms**. Nunca misture posição de janela com posição de mundo sem passar por `Camera2D` + `PresentationLayout`.

| Tipo | Papel | API relevante |
|---|---|---|
| `RenderingSettings` | Resolução interna e modo de escala | `InternalWidth`, `InternalHeight`, `ScalingMode`, `Validate()` |
| `WindowSettings` | Validação da janela inicial | `Width`, `Height`, `Title`, `Fullscreen`, `VSync`, `Resizable`, `Validate()` |
| `ScalingMode` | Política de escala | `Integer` (pixels inteiros/letterbox) e `Fit` |
| `DisplayMetrics` | Dimensões físicas atuais | `BackBufferWidth`, `BackBufferHeight` |
| `PresentationLayout` | Retângulo de destino e conversões | `Destination`, `InternalSize`, `DisplaySize`, `IsDrawable`, `DestinationScale`, `TryScreenToInternal`, `TryWindowToInternal`, `InternalToScreen` |

`ScalingMode.Integer` prefere pixels nítidos sem filtragem; `Fit` ajusta ao espaço disponível. O renderer aplica a política e mantém o layout; verifique `IsLayoutCurrent`/`Layout` ao redimensionar e recalcule conversões com o layout atual.

### 6.2 `SpriteRenderer`: dono do batch, target e passes

`SpriteRenderer(GraphicsDevice, RenderingSettings, bool enableLighting = false)` é `IDisposable`, criado e descartado no thread gráfico. Ele possui batch, render target interno e pixel branco; **empresta** o device e todos os assets recebidos.

| Método/propriedade | Uso |
|---|---|
| `Layout`, `IsLayoutCurrent`, `ScalingMode` | Estado atual de apresentação |
| `BeginFrame(display, clear, letterbox)` / `BeginFrame(display, clear, letterbox, camera, ambient, lights, strength)` | Inicia o frame; retorna `false` se não há alvo desenhável. A sobrecarga com câmera/luzes prepara iluminação |
| `BeginWorld(camera, RenderLayer)` | Inicia passe de mundo em uma camada (`Background`, `World`, `Foreground`) |
| `BeginOverlay(camera?)` | Passe auxiliar de sobreposição fora das camadas de mundo |
| `BeginUi(float scale = 1f)` | Inicia passe de UI em coordenadas internas, com escala lógica opcional |
| `DrawSprite(...)`, `DrawRectangle(...)`, `DrawText(...)`, `DrawTransformedSprite(...)` | Desenho; sobrecargas aceitam `string` ou `StringBuilder` |
| `EndPass()` | Fecha o passe atual; obrigatório após cada `Begin*` de passe |
| `ComposeLighting()` | Compõe o mapa de luz depois dos passes de mundo iluminados |
| `CaptureFrame(Stream)` | Escreve o frame composto atual (antes de `EndFrame`) em PNG/stream |
| `EndFrame()` | Finaliza e apresenta o frame |
| `Dispose()` | Libera batch, targets e pixel branco próprios |
| `OwnedLightingResources`, `VisibleLights`, `VisibleLights` | Diagnóstico de recursos/luzes; `OwnedLightingResources` é 4 quando a iluminação foi criada |

`RenderLayer` ordena chamadas em `Background → World → Foreground`, preservando a ordem dentro de cada passe. A ordem de desenho de objetos altos/entidades dentro de `World` deve usar `DepthSortKey`, não a ordem de dicionários.

### 6.3 `Camera2D`

`Camera2D` converte mundo ↔ interno e calcula a view. Propriedades comuns: `Position`, `Zoom`, `DrawPosition`. Métodos:

- `GetVisibleWorldSize(Point internalSize)` e `GetVisibleWorldBounds(...)` para culling;
- `ClampToWorld(Vector2 worldSize, Point internalSize)` para limitar a câmera;
- `WorldToInternal(Vector2 world)` / `InternalToWorld(Vector2 screen)` para projeção e cursor;
- `SnapWorldPosition(...)` e `GetRasterViewMatrix(Vector2 pixelScale)` para evitar cintilação de pixels em resolução interna;
- `GetViewMatrix()` quando precisar da matriz direta.

O culling de mapas usa `TileMap.GetVisibleTileBounds(camera.DrawPosition, viewportSize)` (ou a câmera no renderer). Não calcule frustum com pixels de janela.

### 6.4 Ordenação determinística por Y

`DepthSortKey(float feetY, string id, int partIndex = 0, int sequence = 0)` ordena por:

1. `FeetY` (posição dos pés/base no mundo);
2. `Id` (ordinal estável);
3. `PartIndex`;
4. `Sequence`.

`DepthSort.Compare(in DepthSortKey, in DepthSortKey)` é a comparação canônica. Para atores e objetos altos, a chave usa os pés/base — não o topo do sprite. Em desenho estável:

- pré-aloque o buffer de chaves/desenho;
- preencha apenas a fatia ativa;
- ordene com `Array.Sort(buffer, 0, count)` (ou equivalente sem LINQ);
- desenhe na ordem resultante;
- nunca ordene por `Dictionary`/`HashSet` ou por `Guid`.

### 6.5 Spritesheets, luz, partículas e transições

- **`SpriteSheet`:** `new SpriteSheet(textureSize, frameSize, margin = 0, spacing = 0)` valida geometria e calcula `Columns`/`Rows`/`FrameCount`/`GetFrameRectangle`. Use-o para recortes consistentes; não replique números mágicos de atlas no draw.
- **`Light2D`:** `new Light2D(position, radius, color, intensity)` com `TryProject`, `RadialFalloff` e `Compose`. Entregue ao `BeginFrame` (sobrecarga com `ReadOnlySpan<Light2D>`/collection) e chame `ComposeLighting()` após os passes iluminados. `Light2D` é projeção/efeito; não substitui colisão nem regras de gameplay.
- **`ParticlePool(int capacity)`:** pool de partículas com `Emit`, `EmitBurst`, `Update`, `CountDue`, `Clear`, `Active`, `Capacity`, `Dropped` e `ParticleSpace { World, Internal }`. Não aloque partículas por frame; se o pool encher, respeite/observe `Dropped`.
- **`ScreenFade`:** máquina de fade out/fade in com `Phase`, `IsActive`, `BlocksGameplay`, `IsBlack`, `ReadyToTransition`, `Opacity`, `Start`, `Update`, `ConsumeTransitionReady`, `FadeIn`, `Reset`. Use `BlocksGameplay` no gate modal e consuma o evento de transição uma única vez (`ConsumeTransitionReady`) para trocar de área/dia; não troque de estado enquanto o fade está apenas iniciando.
- **`UiScaleTransform(float scale)`:** escala independente de UI com `FromPercent(percent)`, `GetLogicalSize`, `ToInternal`/`ToLogical`/`TryWindowToLogical`. Use a mesma transform para desenhar e testar hitboxes da UI; `UiRasterSnap` (`SnapPosition`, `SnapSize`, `SnapDrawScale`, `Snap`) ajuda a manter bordas nítidas em escalas não inteiras.

### 6.6 Regras de ouro de renderização

- `BeginFrame` falso significa “não desenhe este frame”; não chame `EndFrame`.
- Pareie cada `BeginWorld`/`BeginOverlay`/`BeginUi` com `EndPass`.
- UI e texto devem ser desenhados por último, na escala lógica correta.
- Não descarte assets emprestados pelo `ContentManager`; não guarde `Texture2D` em DTO/save.
- Evite alocar no caminho estável: `string.Format`, interpolação, LINQ, closures, `foreach` boxeado e enumeração de dicionários. Prepare textos no carregamento.
- `CaptureFrame` captura o frame lógico composto; capturas provam dimensões/assinatura, não aprovação visual.

---

## Capítulo 7: Mapas Tiled, Colisão, Navegação e Targeting

### 7.1 Formato Tiled suportado

O `TiledMapReader` lê um subset estrito de Tiled JSON (`.tmj`). Mantenha o mapa ortogonal finito, orientação `right-down`, tilesets embutidos e camadas de tiles com arrays de GIDs. O subset atual não cobre todos os recursos do Tiled.

Regras verificadas do loader/contrato:

- Dimensões, `tilewidth`/`tileheight` e camadas precisam ser coerentes; `firstgid` começa normalmente em 1 e faixas de GIDs não podem se sobrepor.
- Tilesets declarados no mapa são válidos quando têm `tilecount`, `columns`, `sheetWidth`, `sheetHeight` (e imagem/recorte coerentes); o jogo/amostra usa tile 16×16. Propriedades de tile como `solid` vêm do tileset.
- Objetos relevantes no mapa são `objectgroup` de pontos/retângulos com `type`, propriedades (`mapId`, `targetMap`, `targetSpawn`, `checkDialogueId`, etc. conforme o jogo) e IDs estáveis. IDs de Tiled não são automaticamente IDs persistentes de gameplay.
- Camadas de tiles podem ser mapeadas para `RenderLayer` e ordenação; o `TileLayer` expõe `Name`, `Width`, `Height`, `RenderLayer`, `Visible`, `Opacity`, `IsDepthSorted`, `Properties` e `GetTile(column, row)`.
- `mapId` é o identificador lógico de área usado por links/portais; não use o nome do arquivo como contrato de transição.

```csharp
using CCChaos.Engine.Maps;

TileMap map = TiledMapReader.Load(Path.Combine(contentRoot, "Maps", "Farm.tmj"));
var renderer = new TileMapRenderer(map, texturesInTileSetOrder);
```

`TiledMapReader.Read(Stream, sourceName = "<stream>")` permite ler de stream. Erros de formato/propriedade devem falhar cedo com mensagem que identifique arquivo/campo; não faça fallback silencioso.

### 7.2 `TileMap`, `TileSet`, `TileLayer`, `MapObject`

| Tipo | Membros principais |
|---|---|
| `TileMap` | `Width`, `Height`, `TileSize`, `PixelSize`, `TileSets`, `Layers`, `Objects`, `Properties`; `IsSolid(column,row)`, `GetTileProperties(cx,cy)`, `GetTileSetIndex(cx,cy)`, `GetVisibleTileBounds(cameraDrawPosition, viewportSize)` |
| `TileSet` | `Name`, `Image`, `FirstGlobalId`, `TileCount`, `Sheet`, `Properties`, `GetTileProperties(localId)`, `IsSolid(localId)` |
| `TileLayer` | `Name`, `Width`, `Height`, `RenderLayer`, `Visible`, `Opacity`, `IsDepthSorted`, `Properties`, `GetTile(column,row)` |
| `MapObject` | `Id`, `Name`, `Type`, `Position`, `Size`, `IsPoint`, `Visible`, `Properties`, `Intersects(Rectangle)` |

`TileMap` implementa `ICollisionSource`; assim, `TileCollision` pode operar diretamente sobre o mapa. `TileMapRenderer(map, IReadOnlyList<Texture2D>)` recebe as texturas na ordem dos tilesets e oferece `DrawLayer(renderer, camera, viewportSize, renderLayer)` (com culling e contagem de tiles desenhados), `DrawTileCell(...)` e `DrawRotatedCell(...)`. Use o renderer para desenhar mapas; não replique recortes/GIDs no código do jogo.

### 7.3 Colisão em grade

`ICollisionSource` é o contrato de consulta espacial:

```csharp
public interface ICollisionSource
{
    Point TileSize { get; }
    Point PixelSize { get; }
    bool IsSolid(int column, int row);
}
```

`TileCollision` fornece operações puras/estáticas para AABBs em pixels:

- `IsBlocked(source, position, size)` — testa sobreposição com tiles sólidos/limites;
- `Move(source, position, size, displacement)` — resolve deslocamento com colisão de tile (a posição resultante deve ser usada pela entidade);
- `HasLineOfSight(source, from, to, allowSolidTarget = false)` — linha de visão em grade, sem física contínua;
- sobrecargas para `TileMap` quando aplicável.

Não existe gravidade, impulso, plataformas móveis ou colisão corpo-a-corpo na Engine. Movimento é uma responsabilidade do jogo que aplica `Move` ao longo de eixos/deslocamento pretendido. Se a posição inicial estiver dentro de parede/fora do mapa, trate o erro como save/spawn inválido e valide antes de mover.

### 7.4 `DynamicObstacleGrid` e footprint

`DynamicObstacleGrid(ICollisionSource baseSource)` combina uma fonte estática (mapa) com obstáculos dinâmicos em grade:

- propriedades `Width`, `Height`, `TileSize`, `PixelSize`;
- `IsSolid(c,r)` combina base + dinâmicos; `IsOccupied(c,r)` consulta ocupação dinâmica;
- `AddObstacle(...)` / `RemoveObstacle(...)` em tile único, retângulo ou origem+tamanho;
- `CanPlace(origin, size)` verifica limites/ocupação antes de colocar;
- `ClearDynamicObstacles()`.

Contagem de bloqueadores deve ser independente: remover um objeto não pode liberar parede estática nem outro objeto sobreposto. O footprint de colisão é uma grade de tiles, separada do sprite visual e da âncora de desenho. Objetos altos (árvore, casa) têm colisão no tronco/base e desenho no topo; copa/telhado não colidem. Prefira `AddObstacle` somente depois de validar `CanPlace`, e remova com o **mesmo footprint** usado na adição.

### 7.5 Consulta de grade, navegação e portais

**`TileGridQuery`** completa consultas sobre `TileMap`/grade:

- `Analyze(...)` produz `TileGridAnalysis` com regiões conexas (`GridRegion`), `RegionId`, `Depth` (borda = 1) e `TryGetRegion`;
- `CanPlace` verifica uma área contra allow/block e limites;
- `Reachable`/`GridReachability` responde células alcançáveis a partir de uma origem (`ReachableCount`, `Cells`, `IsReachable`);
- `SelectCandidates` seleciona candidatos válidos para spawn/colocação; usado, por exemplo, pela pesca (água rasa) e pela forragem.

**`GridPathfinder.FindPath(ICollisionSource, Point start, Point destination, ...)`** retorna `GridPathResult(Status, Waypoints)`. O algoritmo é BFS determinístico em quatro direções (ordem cardeal fixa), sem diagonais, sem cache e para agentes de footprint **1×1**; outras dimensões lançam `NotSupportedException`. A busca aloca arrays proporcionais às células sob demanda — o caminho estável de desenho pode ser zero-allocation, mas o replanejamento BFS não é. Não trate BFS como navmesh/A*/custo por terreno/suavização.

`GridPathFollower(waypoints, tileSize)` percorre waypoints com `Advance(position, maxDistance)` (`GridPathFollowResult`), propriedades `TotalWaypoints`, `RemainingWaypoints`, `IsComplete`, `CurrentWaypoint` e captura/restauração `CaptureState`/`RestoreState` (`GridPathFollowerState`). Use-o para deslocamento de NPCs/entidades; preserve o estado persistente quando o NPC precisar retomar a rota.

**`AreaGraph`** modela o grafo de áreas e portais:

```csharp
var graph = new AreaGraph();
graph.Register(new AreaNode("courtyard", "start", "arch"));
graph.Register(new AreaNode("terrace", "arch", "south"));
graph.Connect("courtyard", new AreaLink("arch", "terrace", "arch"));
graph.ValidateReachable("courtyard", "start");
bool ok = graph.TryResolve("courtyard", "arch", out AreaDestination dest);
```

Tipos: `AreaNode(id, params entryPoints)`, `AreaLink(portalId, targetAreaId, targetEntryPoint)`, `AreaDestination(areaId, entryPoint)`. `Resolve` lança em link inválido; `ValidateReachable` ajuda a falhar cedo no carregamento. A troca real de área combina `AreaGraph` + `ScreenFade` + `WorldState`, e o alvo (`targetMap`) deve existir e ser validado.

### 7.6 `TargetResolver`

`TargetResolver` resolve alvos sem mutar estado:

```csharp
var resolver = new TargetResolver(collisionSource, areaState, entities,
    tileSize: 16, interactionRange: 40f);
TileTarget? target = resolver.GetDirectionalTarget(actor, facing, range: 1);
TileTarget? cursorTarget = resolver.GetCursorTarget(
    windowPosition, windowSize, camera, presentationLayout);
```

Construtor: `(ICollisionSource collisionSource, AreaWorldState areaState, IReadOnlyList<Entity> entities, int tileSize, float interactionRange)`. Exige `tileSize` igual ao `TileSize` da fonte, dimensões positivas divisíveis por ele e range finito/não negativo.

- `GetDirectionalTarget(actor, facingDirection, range = 1)` considera centro lógico do ator e direção cardinal; direções neutras/diagonais, range não positivo, ator inativo ou fora do mapa falham (retornam `null`/resultado negativo).
- `GetWorldTarget(worldPosition[, excludeActor])` resolve o alvo na posição de mundo.
- `TryWorldToTile`/`TryCursorToWorld`/`GetMouseTarget`/`GetCursorTarget` convertem cursor/janela usando `PresentationLayout` e `Camera2D`.
- `TileTarget` contém `TilePosition`, `WorldCenter`, `Entity`, `PlacedObject`, `HasInteractable` e construtores/`ToString`.

O resolver **seleciona candidatos**; o jogo valida alcance, item selecionado, colisão, estágio do recurso, custo de energia e efeito. Não duplique transforms/targeting para agricultura, mineração e NPCs — use o mesmo resolver para mundo e cursor.

---

## Capítulo 8: Entidades, Animação, Entrada, Tempo e RNG

### 8.1 Entidades e interação

`Entity(string id, Vector2 position, Vector2 size)` representa identidade, posição e tamanho; não há ECS nem comportamento embutido. Membros: `Id`, `Size`, `Position`, `IsActive`, `CaptureState()`/`RestoreState(EntityState)`. `EntityState(string id, float x, float y)` é o snapshot simples. Comportamento, inventário, IA e estado de gameplay são compostos pelo jogo (frequentemente por composição fora da entidade ou em classes de sessão).

`EntityCollection` mantém `Items`, `Count`, `Add`, `TryGet`, `Remove`, `Clear`. `InteractionQuery.FindNearest(actor, candidates, range)` e `IsWithinRange` ajudam a escolher alvo próximo; para o alvo contextual completo use `TargetResolver`.

### 8.2 Animação

- `AnimationClip(ReadOnlySpan<int> frames, TimeSpan frameDuration, bool loop = true)` guarda a sequência de índices de quadro; expõe `FrameCount`, `FrameDuration`, `Duration`, `Loop` e `GetFrame(int)`.
- `AnimationPlayer(AnimationClip clip)` mantém `Clip`, `FrameIndex`, `IsCompleted`; `Play(clip, restart = false)` troca/reinicia e `Update(TimeSpan elapsed)` avança o tempo.
- O player não desenha nem consulta o jogo; o host chama `Update` com o tempo de simulação e usa `FrameIndex` + `SpriteSheet.GetFrameRectangle` para desenhar.
- Respeite a direção/facing do jogo e a ordem de atualização; não use `DateTime`/tempo real para animação de gameplay.

### 8.3 Entrada por ação

A entrada é abstrata por um enum de ações do jogo (`TAction : struct, Enum`):

```csharp
public interface IInputSource<TAction> where TAction : struct, Enum
{
    void Poll();
    bool IsDown(TAction action);
}
```

**`ActionInput<TAction>(IInputSource<TAction>)`** transforma amostras em estado de jogo: `Update()` (deve ser chamado uma vez por update do host), `IsHeld`, `WasHeld`, `IsPressed`, `IsReleased`, `GetMovement(left, right, up, down)` e `SuppressUntilAllReleased()` (barreira para ações presas após modal/foco).

**`KeyboardInputSource<TAction>`** recebe `IReadOnlyDictionary<TAction, Keys[]>` (e opcionalmente `Func<KeyboardState>` para testes/script). `ValidateBindings` deve ser chamada no carregamento; bindings duplicados só são aceitos se intencionais. `Enabled` permite desligar a fonte sem foco.

**`MouseInputSource<TAction>`** recebe `IReadOnlyDictionary<TAction, MouseButton>` (opcionalmente `Func<MouseState>`), implementa `IInputSource<TAction>` e `IMouseInputState`, e expõe `Position`, `Delta`, `WheelDelta`, `IsLeftDown`, `IsRightDown`, `WasLeftPressed`, `WasRightPressed`, `WasMiddlePressed`. `MouseButton` é o enum de botões aceito pelos bindings.

**`CompositeInputSource<TAction>(params IInputSource<TAction>[])`** combina fontes: `Poll` propaga a todas e `IsDown` retorna verdadeiro se qualquer fonte estiver pressionada. Use-o para teclado + mouse (e futuramente gamepad/touch) sem duplicar lógica de ação.

**`GameplayInputGate`** resolve ações residuais em modais: `Update(bool modalActive, bool anyGameplayActionHeld)` retorna se o gameplay está liberado e mantém `WaitingForRelease` até todas as ações de gameplay serem soltas. Enquanto modal/fade/pausa estiver ativo, não execute ações de mundo; depois de fechar, exija soltura antes de retomar. `anyGameplayActionHeld` deve ser calculado a partir das ações de gameplay (não de teclas irrelevantes).

**`HoldInputTracker<TAction>`** mede tempo de pressão contínua para ferramentas, pesca, carga etc.: `Update(elapsed, input)` ou `Update(action, elapsed, held)`, `HeldDuration`, `IsHeld`, `IsHeldFor`, `Sample`, `Reset`. Use `HoldInputSample`/`IsHeldFor` para regras determinísticas e não `Stopwatch`/tempo real. A decisão de quando repetir ou encerrar um hold pertence ao jogo (a Engine só mede).

### 8.4 Tempo e agendamento

- **`SimulationClock(long rateNumerator = 1, long rateDenominator = 1)`:** relógio monotônico em ticks de 100 ns, com razão inteira e resto acumulado. Expõe `WorldTicks`, `RateNumerator`, `RateDenominator`, `IsPaused`, `Pause`, `Resume`, `Advance(TimeSpan) -> long` (ticks avançados), `CaptureState`, `ValidateState`, `RestoreState`. O jogo de referência usa uma razão própria (600/7) para converter tempo real em tempo de jogo; preserva o estado no save em vez de recriar o relógio.
- **`FixedStepTimeline(long stepTicks)`:** acumula tempo e devolve quantos passos fixos executar (`Advance(TimeSpan) -> int`); expõe `StepTicks`, `AccumulatorTicks`, `TotalSteps`, `CaptureState`/`RestoreState` (`FixedStepState`) e `Reset`. Use para simulação reproduzível de movimento, minijogos, física simples e passos de gameplay.
- **`SimulationScheduler(long initialTimeTicks = 0)`:** callbacks one-shot futuros, ordenados por `dueTime` + sequência, com `CurrentTimeTicks`, `PendingCount`, `Schedule(due, Action<long>)`, `DiscardDue(current)`, `ProcessDue(current) -> SimulationDispatchResult(DispatchedCount, HasMoreDueEvents)`. Limites: até 4096 pendentes, até 256 callbacks por chamada; `Schedule` só aceita tempo futuro; `ProcessDue` despacha eventos em `(anterior, atual]`. Callbacks são runtime e não entram no save; reconstrua-os após load/transição.
- **`SimulationPauseController<TDomain>`:** pausas independentes por domínio (`SetPaused(domain, paused)`, `IsPaused`, `IsPausedFor(domain)`, `Clear`, `ActiveDomains`). O host combina os domínios (menu, diálogo, pesca, fade) para decidir se o relógio/mundo avança; a Engine não define quais domínios existem.

Ao pular um intervalo (sono, load, catch-up), decida explicitamente quais eventos vencidos descartar (`DiscardDue`) e quais devem ser reagendados; nunca processe um callback de gameplay durante um modal/fade sem checar o contexto.

### 8.5 RNG determinístico

`DeterministicRandom(ulong seed)` implementa SplitMix64. API: `State`, `Restore(ulong)`, `Derive(ulong)`, `DeriveSeed(seed, channel, index = 0)`, `NextUInt64`, `NextInt(minInclusive, maxExclusive)`, `NextDouble(minInclusive, maxExclusive)`, `NextBool`, `NextBounded(maxExclusive)`, `NextUnitDouble`, `NextSingle`, `Shuffle<T>`. Seed zero normaliza para default, exceto em `Restore`.

Regras:

- Use `DeterministicRandom` para ofertas, spawns, pesca, forragem e qualquer regra reproduzível. **Não use `System.Random`**, tempo real ou ordem de iteração de dicionário como contrato de gameplay.
- Derive fluxos independentes por canal (`Derive`/`DeriveSeed`) em vez de compartilhar um único gerador entre sistemas; isso evita que uma chamada extra mude outra regra.
- Persista o `State` (e cursores/contadores relevantes) no save; restaure o estado exato após load. Teste com seed e sequência fixas.

---

## Capítulo 9: Cenas, Estado do Mundo e Persistência

### 9.1 `IScene` e `SceneManager`

```csharp
public interface IScene : IDisposable
{
    void Enter();
    void Exit();
    void Update(TimeSpan elapsed);
    void Draw();
}
```

`SceneManager : IDisposable` gerencia **uma cena ativa e no máximo uma pendente**:

- `Current` é referência emprestada; não descarte a cena atual pelas costas do manager.
- `RequestChange(IScene next)` registra uma troca comum; é processada no início do próximo `Update` do manager. Rejeita pedidos sobrepostos, a própria cena atual, o destino reservado e tentativas dentro de `Exit`/`Dispose`.
- `PrepareChange(IScene candidate)` prepara/publica a transição antes de efetivar (usada para validar candidato); `CommitPreparedChange()` efetiva; `DiscardPendingChange()` cancela.
- `Update(elapsed)` rejeita tempo negativo, aplica troca pendente e atualiza a nova cena; `Draw()` delega ao `Current`.
- Em `Exit`/`Dispose`/`Enter`, `Current` pode ficar temporariamente vazio e reservas internas impedem reentrada. Se `Enter` da candidata falhar, o manager descarta a candidata; a anterior já foi encerrada — por isso prepare/valide antes quando a troca for arriscada.
- O manager passa a possuir a cena aceita e descarta a anterior/candidata; assets emprestados do `ContentManager` **não** são descartados pela cena.

Use cenas para apresentação/area ativa e estado visual transitório (animações, interpolação, seleção). Estado que precisa sobreviver a troca de área deve estar no host (`WorldState`, inventário, relógio). O jogo pode usar `SceneManager` ou trocar de área diretamente conforme o fluxo; a amostra não exercita `SceneManager`, a demo sim.

### 9.2 `WorldState` e `AreaWorldState`

`WorldState` é a raiz de objetos persistentes por área, tipicamente no host/sessão. API: `GetOrCreate(areaId)`, `TryGet(areaId, out AreaWorldState?)`, `Areas`, `Clear()`.

`AreaWorldState` guarda `PlacedObjectState` (`Id`, `DefinitionId`, `TileX`, `TileY`, todos `required init`) e um cursor temporal:

- `AreaId`, `Count`, `LastProcessedWorldTicks`;
- `GetAll()` para coleções;
- **`Enumerate()`** retorna enumerador `struct` sem boxing para laços quentes — prefira-o em hot paths (render/colisão/irrigação);
- `TryGetAt(Point)`, `ContainsAt(Point)`;
- `TryAdd(definitionId, tilePosition, out PlacedObjectState? created)` — cria ID estável e falha se ocupado/limites inválidos;
- `TryRemoveAt(Point, out PlacedObjectState? removed)`;
- `Restore(IEnumerable<PlacedObjectState> objects, long lastProcessedWorldTicks = ...)` valida e restaura; `RecordTemporalProgress(worldTicks)`.

`AreaWorldState` não sabe regras de conteúdo: IDs `definitionId` pertencem ao jogo. Valide sobreposição/terreno/IDs ao carregar. O estado é localização/identidade persistente; sprites, animação e ordenação de desenho são derivados.

### 9.3 Padrão de persistência e migração

`JsonSaveStore<T>` (namespace `CCChaos.Engine.Persistence`, `T : class`):

```csharp
var store = new JsonSaveStore<MeuSaveData>(
    location: meuStorage, fileName: "save.json", version: 1,
    maxFileBytes: 1024 * 1024);
SaveLoadResult<MeuSaveData> load = store.Load();
SaveWriteResult save = store.Save(data, out SaveWriteMetrics metrics);
```

- **Formato:** envelope JSON `{ "version": N, "data": ... }`, opções estritas (membros desconhecidos/duplicados rejeitados), `camelCase`.
- **`Load()`:** retorna `SaveLoadResult<T>` com `Status` (`Loaded`, `Missing`, `Invalid`, `UnsupportedVersion`, `IoError`), `Value` e `Error`. Não trate `Invalid` como “save novo”.
- **`Save()`:** retorna `SaveWriteResult(Succeeded, Error)` e métricas `SaveWriteMetrics(Bytes, Serialize, Flush, Publish)`. A escrita é limitada **durante** a serialização via stream limitado; exceder `maxFileBytes` falha sem publicar arquivo parcial nem substituir o slot válido. A publicação é por arquivo temporário + `File.Move` atômico; o slot anterior é preservado em falha.
- **IStorageLocation:** interface com `string DirectoryPath { get; }`. O jogo define sua pasta/porta de armazenamento. Em testes, use diretório temporário isolado; em produção, a política de catálogo/sandbox/pessoal é do host.
- **Atomicidade local não é durabilidade absoluta:** queda de energia pode perder o último save; não há checksum, criptografia, nuvem ou autosave contínuo. Não grave segredos no save.
- **Migrations:** mantenha o envelope e adicione campos opcionais; incremente um campo de versão de domínio (por exemplo `CalendarVersion`) quando a interpretação mudar. Migração deve ser idempotente, documentada em `DECISIONS.md` quando arquitetural e testada com fixtures legadas e inválidas. Campos presentes mas inválidos (por exemplo `null` onde um objeto é esperado) devem ser rejeitados, não confundidos com ausência.
- **Validação antes de publicar:** capture DTO → valide o candidato completo (catálogos, mapas, áreas, colisão, limites, relógio) → grave → só então publique o novo estado em memória. Em load, valide tudo antes de substituir a sessão viva. Falha de save deve preservar o estado válido.

---

## Capítulo 10: Contêineres, Combate, UI, Áudio e Diagnóstico

### 10.1 Contêineres e transações atômicas

- **`ItemStack`** é um `record` `(string ItemId, int Quantity, IReadOnlyDictionary<string,string>? Attributes = null)` com `ItemId`, `Quantity`, `Attributes`, `HasSameKindAs(ItemStack)` e `WithQuantity(int)`. Attributes permitem qualidade/variantes sem criar tipos paralelos; a política do jogo interpreta seu significado.
- **`IContainerPolicy`** define `Accepts(itemId)`, `MaxStack(itemId)`, `CanStack(existing, incoming)`; **`FixedContainerPolicy(defaultMaxStack, acceptedItems?)`** é a implementação comum. A política é do jogo; o container não conhece receitas ou economia.
- **`ItemContainer(int capacity, IContainerPolicy policy, IEnumerable<ItemStack?>? slots = null)`:** `Capacity`, `Policy`, `Slots`, `Revision`, `Restore`, `TrySet`, `Count` e validação de índices/quantidades. Alterações diretas controladas incrementam `Revision`; snapshots inválidos devem ser rejeitados.
- **`ContainerTransfer.Transfer(source, sourceIndex, destination, destinationIndex, requestedQuantity)`** retorna `TransferResult(Outcome, Moved, Remaining)`; `TransferAll(...)` usa a quantidade total. `TransferOutcome { Moved, PartiallyMoved, Refused, Invalid }`. A política do destino decide aceitação/capacidade; recusa não altera nenhum lado.
- **`ContainerTransaction.Begin()`:** plano atômico sobre um ou mais contêineres (`Add`, `Remove`, `Transfer`, `Validate`, `Commit`). As operações são preparadas em cópias de trabalho; cada `Entry` guarda revisão esperada e estado inicial. `Commit()` valida revisões e todos os candidatos antes de aplicar qualquer snapshot; se algo mudou/está obsoleto, retorna `ContainerCommitResult(Failure, ContainersCommitted)` sem aplicar nada. `ContainerTransactionFailure` distingue slot/quantidade/item/capacidade/estoque obsoleto. Use transações para inventário, baú, lojas, remessa, recompensas e qualquer operação multi-contêiner; evite mutações parciais “na mão”.
- **`ContainerCursor(IContainerPolicy? policy = null)`:** cursor de item segurado com `Held`, `TryPickup`, `TryPlace`, `TryReturn`, `Restore`. A UI pode usar o cursor sem bypassar políticas; ao fechar/limpar, devolva o item segurado (`TryReturn`) para não perdê-lo.
- **`FixedContainerPolicy`** e containers são genéricos; regras de “mochila 12/24/36”, baú de 36 slots, remessa ordenada e catálogo de itens são do `CCChaos.Game`.

### 10.2 Combate genérico

A Engine oferece primitivas, sem IA, armas, animação ou balanceamento:

- **`AttackTimeline(prep, active, recovery)`:** fases `Preparation`/`Active`/`Recovery`; `Begin()`, `Advance(TimeSpan) -> AttackAdvance(Phase, ActiveWindowTouched, Completed)`, `Cancel()`, `Phase`, `Elapsed`, `IsAttacking`, `PhaseDuration`, `PhaseElapsed`. `AttackAdvance.ActiveWindowTouched` indica a janela ativa para hit único; `AttackPhase` é o enum de fase.
- **`CombatBox(x, y, width, height)`** com `FromPosition`, `Intersects`, bordas/centro. **`CombatGeometry.FrontalBox(actorPosition, actorSize, facing, ...)`** gera caixa à frente e `IsCardinal` valida direções.
- **`HealthState(maximumHealth, currentHealth?)`:** `MaximumHealth`, `CurrentHealth`, `IsDefeated`, `IsAlive`, `ApplyDamage(damage) -> DamageResult`, `Restore(amount)`.
- **`HitQuery`:** `BeginAttack`, `TryRegisterHit(targetId, ...)`, `HasHit`, `Reset` para garantir um hit por alvo por golpe.
- **`ImpactReceiver(invulnerabilityDuration)`:** `Receive(health, damage) -> ImpactResult`, `Advance(elapsed)`, `Protect(...)`, `Reset`, `RemainingInvulnerability`, `IsInvulnerable` para janela de invulnerabilidade/knockback.
- **`RecoilMotion`:** `Start(direction, fallbackDirection, distance, duration)`, `Advance(position, size, collision, ...)`, `Cancel`, `IsActive`, `Direction`, `RemainingDistance` para recuo resolvido contra colisão.

O jogo decide dano, custo, cooldown, alvo, loot e morte; o combate completo da demo está isolado em `--combat-demo` e não contamina o jogo normal. Não mova regras de armas/inimigos para a Engine.

### 10.3 Diálogo e utilidades de UI

A Engine não tem framework de widgets; oferece peças reutilizáveis:

| Tipo | API principal | Uso |
|---|---|---|
| `DialogueSession` | `Open(IReadOnlyList<string> pages)`, `Advance() -> bool`, `Close()`, `IsOpen`, `PageIndex`, `PageCount`, `CurrentText` | Diálogo paginado; `Advance` retorna se ainda há páginas; `Close` limpa estado; o host bloqueia gameplay/foco |
| `TextWrapper` | `Wrap(text, maxWidth, Func<string,float> measure) -> IReadOnlyList<string>` | Quebra de linha pelo medidor real da fonte; faça cache no carregamento quando possível |
| `MenuFocus` | `Move`, `Select`, `Press`, `Release`, `CancelPress`, `Reset`, `Selected` | Navegação/foco de menu sem acoplar desenho |
| `ScrollWindow` | `Move`, `Reveal`, `Reset`, `First` | Janela de lista com item selecionado visível |
| `SlotGridLayout` | construtor `(origin, slotSize, gap, columns, count)`, `Rows`, `IsEmpty`, `Bounds`, `GetBounds`, `TryGetBounds`, `HitTest`, `TryHitTest` | Geometria e hit testing de slots; desenhe com os mesmos retângulos |
| `SlotSelection` | construtor `(count)`, `Select`, `Move(delta, SlotSelectionPolicy)`, `HasSelection`, `Index`, `Count` | Seleção de hotbar/inventário; política `Wrap`/`Clamp` (ver enum) |
| `TextEntry` | construtor `(maximumLength)`, `Value`, `Caret`, `SelectionStart/Length`, `Insert`, `SelectAll`, `MoveTo`, `Move`, `Delete` | Entrada de texto com limite/seleção; o jogo controla foco/IME |
| `TooltipPlacement` | `Calculate(anchor, size, screenBounds, offset)`/`CalculateAbove` | Posiciona tooltip dentro da tela sem cobrir o ponteiro |

Regras práticas: estado de UI (página, seleção, foco, cursor) vive no host/UI state; desenho e hit testing usam a mesma geometria e `UiScaleTransform`; modal captura ponteiro e teclado, impede click-through e exige soltura; não use a Engine para inventar telas/ações ausentes no domínio.

### 10.4 Áudio

`AudioChannel(SoundEffect sound, bool looped, float volume) : IDisposable`envolve a instância de `SoundEffect`:

- `State` (`SoundState`), `IsDisposed`, `Volume`;
- `Play()`, `Pause()`, `Resume()`, `Stop()`, `Dispose()`.

O host é dono do `SoundEffect` carregado pelo `ContentManager` e do canal; não descarte o `SoundEffect` pelo canal. Em ambiente sem hardware de áudio (`NoAudioHardwareException`), o jogo pode usar fallback silencioso apenas para essa condição; não engula outros erros. Pause o áudio conforme foco/janela e estado de pausa. A validação automatizada **não** prova saída de áudio; Windows e hardware variado permanecem `NOT VERIFIED`.

### 10.5 Diagnóstico de frame

`FrameDiagnostics` mede update/draw sem alocar no caminho:

- `RecordUpdate(TimeSpan duration, long allocatedBytes)`;
- `RecordDraw(TimeSpan duration, long allocatedBytes)`;
- `TakeSnapshot(TimeSpan elapsed) -> DiagnosticsSnapshot`;
- `CaptureTotals() -> DiagnosticsTotals`;
- `SnapshotSince(DiagnosticsTotals start, TimeSpan elapsed)`.

`DiagnosticsSnapshot` traz contagens/durações/alocações (`UpdateCount`, `DrawCount`, FPS/UPS, tempos, bytes por update/draw). O host coleta com `Stopwatch.GetTimestamp()` + `GC.GetAllocatedBytesForCurrentThread()` ao redor de Update/Draw. Use os modos `--profile`, `--profile-arena`, `--profile-atmosphere` e o painel de diagnóstico para medir; não use os números de `--scene-cycles` como benchmark isolado de frame time. Métricas de apresentação podem variar por aquecimento/compositor; repita isoladamente e registre o contexto.

---

## Parte III — Construindo um jogo

## Capítulo 11: Arquitetura de Gameplay e Padrões de Implementação

### 11.1 A fronteira Engine/Game na prática

A Engine fornece mecanismos genéricos; o jogo define regras, dados e políticas. `CCChaos.Game` é a implementação de referência desse contrato, não um conjunto de regras que devam migrar para a Engine só porque existem.

| Responsabilidade | Engine (mecanismo) | Game (política do CCChaos) |
|---|---|---|
| Entrada | `KeyboardInputSource`, `MouseInputSource`, `CompositeInputSource`, `ActionInput`, `ActionInputState`, `HoldInputTracker`, `GameplayInputGate` | `DemoAction`, bindings de `settings.json`, prioridade de interação, `ToolUseHold` |
| Mundo e colisão | `TileMap`, `ICollisionSource`, `DynamicObstacleGrid`, `TargetResolver`, `TileGridQuery` | Solo, culturas, objetos, recursos, NPCs, regras de alcance e mutação |
| Tempo | `SimulationClock`, `SimulationScheduler`, timeline de passo fixo | Calendário de 4 estações, jornada 6h–2h, sono, colapso, clima, virada diária |
| Persistência | `JsonSaveStore<T>`, envelope, escrita atômica, limites | `DemoSaveData` v1, migrações de gameplay, reconciliação de conteúdo |
| Contêineres | `ContainerTransaction`, `ContainerCursor`, `SlotGridLayout` | Inventário 12/24/36, baú 36, mochilas, receitas de venda |
| UI | `UiScaleTransform`, `SlotGridLayout`, `TextEntry`, `TooltipPlacement`, `ScrollWindow` | HUD, menu do jogador, comércio, resumo noturno, Developer Tools |
| Áudio | `AudioChannel` | Catálogo e disparo de efeitos/trilha |
| Diagnóstico | `FrameDiagnostics` | Painel F12, `--profile`, métricas de tela |

Antes de criar um manager no Game, verifique se a Engine já tem o mecanismo e classifique a mudança como **KEEP**, **EXTEND**, **MOVE** ou **NEW**. O jogo de referência prova a Engine com um segundo consumidor real (`CCChaos.Engine.PortabilitySample`); a amostra não pode receber políticas do Game.

### 11.2 Três camadas de estado

Mantenha explícitas as três camadas abaixo; misturá-las é a causa mais comum de bugs de save e de renderização.

1. **Conteúdo autoral (imutável em runtime):** arquivos em `Content/Data/*.json`, mapas `.tmj`, textures/atlas, traduções. O carregador cria catálogos imutáveis (`ItemCatalog`, `CropCatalog`, `FarmlandCatalog`, `FishingCatalog`, `ForagingCatalog`, `CommerceCatalog`, `EconomyPricing`, `ResourceCatalog`). Nenhum código de gameplay muta o mapa Tiled nem o catálogo em memória.
2. **Estado de domínio (sessão viva):** sessões imutáveis ou transacionais — `FarmingSession`, `ResourceSession`, `ForagingSession`, `FishingSession`, `Wallet`, `CommerceState`, `ShippingBin`, `Inventory`, `PlayerEnergyState`, `WorldState`. Mutação gera nova instância/revisão e só é publicada após validação.
3. **DTO de save:** `DemoSaveData` (envelope v1) com campos opcionais aditivos por sistema. DTO não guarda referências de textura, `GraphicsDevice`, delegados ou estado transitório de animação/partícula/áudio.

### 11.3 Composição do `CCChaos.Game`

O Game organiza código por responsabilidade, não por fase:

- `Gameplay/Calendar`, `Combat`, `Containers`, `Economy`, `Farming/{FruitTrees,Greenhouse}`, `Fishing`, `Foraging`, `Input`, `Npc`, `Resources`, `Tools`;
- `World` (mapas, cenas, mundo), `Persistence` (envelope, migrações, armazenamento), `Diagnostics`, `ContentValidation`;
- `Presentation/{Audio,Effects,Rendering,UI/{DeveloperTools,PlayerMenu,Title}}`;
- `Content/{Audio,Data,Effects,Fonts,Localization,Manifests,Maps,Sprites,Textures,Tilesheets}`.

`DemoGame` é o dono das sessões que sobrevivem a trocas de área (por exemplo `ResourceSession`, `FarmingSession`, `ForagingSession`, inventário, carteira, recursos e roteiro). Uma cena recebe referências emprestadas e não assume propriedade delas. Cena/troca de área deve reidratar o que é local (colisão de recursos, roster de NPCs) sem duplicar o estado global.

### 11.4 Catálogos e validação de conteúdo

Carregue dados com `System.Text.Json` em modo estrito: `UnmappedMemberHandling.Disallow` onde o contrato exige campos fechados, `JsonStringEnumConverter` sem inteiros, limites de tamanho/quantidade e rejeição de referências quebradas já na carga. `ContentValidator.Validate(contentRoot)` cobre os dados e mapas conhecidos; ele é complementado por testes de conteúdo e pela validação de runtime.

Regras práticas:

- IDs são estáveis, ASCII, sem espaços; nunca use índice de array/GID Tiled como ID persistido.
- Todo item referenciado por receita, pool, oferta, recompensa ou save existe no catálogo e tem preço/qualificação quando aplicável.
- Um arquivo novo de conteúdo precisa de: catálogo imutável, validador (no mínimo no startup e em `ContentValidator`), fixture de teste válida e fixtures negativas, e entrada em `docs/ARCHITECTURE.md` quando introduzir contrato novo.
- `settings.json` do Game é fechado: campos desconhecidos derrubam a leitura, toda `DemoAction` precisa de binding, formatos de texto são testados com `string.Format`, exatamente 4 estações e ao menos 2 cenas.

### 11.5 Ações contextuais e portões de entrada

O jogo não lê teclas diretamente no gameplay. O fluxo é:

`InputSource` → `ActionInput<DemoAction>` → `GameplayInputGate` → `TargetResolver` → executor da ação → estado de domínio → apresentação.

- **`UseTool`** (clique esquerdo/C) seleciona a ferramenta/semente e executa no alvo; **`CheckAction`** (clique direito/X) interage: abre comércio/baú/diálogo/remessa, confirma cama/sono, colhe cultura madura e assume prioridade contextual (por exemplo NPC antes de cultura).
- `TargetResolver` resolve tile/facing/objeto; o Game revalida alcance, linha de visão, ferramenta, célula, cartão de inventário e mutação. Não duplique a resolução de alvo para agricultura, mineração, pesca e NPCs.
- `GameplayInputGate` bloqueia gameplay quando UI/modal/diálogo/painel/transição estão ativos, com release barrier: fechar um modal não dispara ação no mesmo clique; é preciso soltar e pressionar de novo.
- Ações discretas usam `ActionInputState.Pressed/Held/Released` (com `WasPressed`, `IsHeld` etc. conforme o tipo da Engine). Segurar `UseTool` só repete quando a regra permite (ver 13.3).
- O foco/perda de janela e a abertura de modal cancelam ferramenta/carga em andamento; não há “ação fantasma” após perder foco.

### 11.6 Transações, idempotência e recuperação

Toda mutação que cruza dois estados (inventário ↔ baú, ouro ↔ item, caixa de remessa ↔ carteira, dia ↔ vários sistemas) é uma transação:

1. **Prepare** valida um plano contra revisões/estado atual, sem mutar nada.
2. **Commit** publica o plano uma única vez, revalidando revisão/limites.
3. Falha devolve um resultado tipado (`InsufficientGold`, `InventoryFull`, `StaleState`, `LimitExceeded` etc.) e não deixa efeito parcial.
4. Operações repetíveis (pagamento de remessa, compra com chave de idempotência, virada diária, `Restock`) são idempotentes por chave/dia e seguras para retry.

`ContainerTransaction` cobre movimentação entre inventário/baú/remessa; `Wallet.TryApply`/`TryRecord` é a única via de saldo; `EconomyTrading`/`CommerceService` usam planos; `DayTransitionRunner` prepara um mundo candidato e só então grava/publica.

### 11.7 Persistência versionada e migração

O save do jogo é um JSON versionado por perfil dentro de um envelope com limite de 1 MiB, escrito de forma atômica. Regras:

- Campos de subsistema são **opcionais e aditivos** no envelope v1; ausência significa estado padrão/legado; `null` explícito quando o campo existe deve ser rejeitado se o DTO não o admite.
- Versione o calendário (`CalendarVersion`) e o conteúdo (`contentRevision` do mapa/`SaveMigrationGuard`). Migre saves antigos promovendo o mínimo necessário, sem sobrescrever dados existentes.
- Restaure para um estado candidato, valide o DTO inteiro antes de substituir a sessão viva. Falha de leitura/validação preserva o save e a sessão anterior.
- Não grave em testes usando o save pessoal; todo teste/prova usa diretório isolado.
- Grandes mudanças de save exigem fixtures: save legado representativo, save atual, save com campo ausente, fixture negativa (campo inválido/versão desconhecida) e round-trip.

### 11.8 Determinismo e ordem canônica

`DeterministicRandom` (Engine) é obrigatório para resultados reproduzíveis: ofertas, spawns, qualidade, pesca, coleta, eventos. Proibido usar `System.Random`, tempo real ou ordem de iteração de `Dictionary` como contrato. Derive streams independentes por sistema/dia/mapa (`DeriveSeed`/`Derive`) em vez de consumir um único gerador global. Persista o estado necessário (semente, `LastProcessedDay`, ofertas sorteadas, contadores) para que carregar e continuar produza o mesmo resultado.

### 11.9 Apresentação e custo no caminho estável

Separe simulação de apresentação: animações, partículas, áudio e notificações não persistem; estado de domínio não é alterado em `Draw`. No caminho estável de desenho/update, evite alocações evitáveis (LINQ, `string.Format`, interpolação, closures, enumeração de dicionários, `GetAll()`); use `Enumerate()` em hot loops, caches invalidados por revisão e geometria pré-calculada. Use `--profile` e o painel de diagnóstico para medir antes e depois; não prometa zero universal.

### 11.10 Checklist para uma nova mecânica de gameplay

1. O mecanismo é genérico o bastante para a Engine? Classifique **KEEP/EXTEND/MOVE/NEW** e justifique em uma frase.
2. Onde vivem o catálogo, a sessão/domínio e o DTO de save? Algum deles vaza para cena/UI?
3. Qual ação (`UseTool`/`CheckAction`/outra) dispara; quem resolve alvo; quais validações o Game refaz?
4. Qual é a transação e o que acontece em inventário cheio, ouro insuficiente, alvo ocupado, modal aberto e estado obsoleto?
5. Como o sistema participa da virada diária (se participa)? Qual a ordem relativa a irrigação/chuva/restock/remessa?
6. É determinístico e idempotente? O que precisa ser persistido para retomar?
7. Quais testes unitários/integração/persistência/validação e qual evidência gráfica/headless serão executados?
8. O que é `NOT VERIFIED` (arte final, aprovação visual, áudio, Windows) e será declarado como tal?

---

## Capítulo 12: Tempo, Calendário, Dia e Clima

### 12.1 Relógio de simulação (Engine) x calendário do jogo

A Engine fornece `SimulationClock` (tempo de simulação independente de `Draw`) e `SimulationScheduler` (eventos agendados). O jogo define o que o tempo significa:

- `GameCalendar` descreve data, estação, ano, dia do mês e horário.
- `SimulationClock` avança por delta de update e escala/pausa; nunca use tempo real (`DateTime.Now`, `Stopwatch`) como fonte do relógio do mundo.
- O relógio pode avançar mais de uma vez por draw (catch-up do MonoGame); a simulação precisa ser estável a passos variáveis, e subsistemas de animação sensíveis usam timelines de passo fixo quando necessário.

### 12.2 Calendário

O Game usa 4 estações (`spring`, `summer`, `fall`, `winter`) de 28 dias; anos são contados sequencialmente. Dias da semana são derivados do dia absoluto (`day % 7`), usados por comércios e eventos (por exemplo itinerante em sexta/domingo). O calendário valida índices de estação/dia e faixas de horário; não invente meses/festivais que o domínio não possui.

### 12.3 Jornada e taxa do relógio

- A jornada ativa vai de **06:00 a 02:00** do dia seguinte (20 horas de jogo). O relógio contínuo tem dia ancorado às 06:00 em ticks; a taxa normal de jogo é **600/7** (10 minutos de jogo a cada 7 segundos reais), com passos de exibição de 10 minutos.
- O dia simulado tem 24 h em ticks (`86.400.000.000` ticks de `TimeSpan` por dia); o horário **24:00–26:00** representa a madrugada ainda pertencente à jornada iniciada às 06:00.
- A exibição arredonda/segmenta em blocos de 10 min; não recalcule regras a partir do texto exibido — use o relógio/ticks canônicos.
- `--preview-season 0–3` existe para inspeção visual; não altera o calendário salvo.

### 12.4 Sono, cama e colapso

A cama (`bed.farmhouse`) exige proximidade da footprint e linha de visão (`BedInteraction`), tem `SleepPoint` de fallback e abre confirmação modal. Não abra o fluxo de sono enquanto houver ação de ferramenta ativa (`ToolActionState.IsActive`).

Dois caminhos encerram o dia:

- **Sono voluntário:** confirmação na cama inicia a transição.
- **Colapso obrigatório:** horário atinge 26:00 (2:00) ou energia fica em **≤ -15**; aplica o desfecho canônico de colapso (resgate/energia) e encerra o dia no próximo despertar às 06:00.

Regras de robustez aprendidas no projeto:

- O fade de transição é uma `ScreenFade` da Engine dirigida pelo host; o `DayTransitionRunner` só executa com a tela totalmente preta e faz fade-in em sucesso/falha.
- Colapso por horário e por energia no mesmo update deve usar um único plano (`PlanCollapse`); não rearranje o gatilho de energia para horário já não jogável nem crie um laço de retry/fade.
- Colapso obrigatório pode prosseguir sem checkpoint de rewind disponível (registrando o status); sono voluntário e avanço explícito pelo Developer Tools exigem snapshot válido.
- Nunca persista energia ≤ -15 como estado válido de save.

### 12.5 A transação de virada diária

`DayTransitionRunner` é o ponto canônico. O fluxo é transacional:

1. **Preparar:** clona/prepara o estado candidato (calendário/despertar, farming, recursos, inventário, carteira, remessa, forragem, comércio, clima, NPCs, coleções, resumo, checkpoint de rewind).
2. **Processar no candidato:** aplicar eventos da virada com idempotência por dia (ver 12.6).
3. **Validar:** o mundo candidato está consistente e dentro dos limites; falha descarta o candidato e preserva o estado atual.
4. **Criar cena/despertar:** a cena de despertar recebe as coleções candidatas (ex.: `CreateScene` aceita `FruitTreeCollection? fruitTrees`).
5. **Gravar:** persiste pelo fluxo normal no armazenamento da execução; falha de gravação descarta a cena candidata e mantém o estado anterior.
6. **Publicar:** só depois de gravar com sucesso a sessão viva, carteira, caixa, recursos e apresentação são trocados. Retry não duplica pagamento/eventos.

Avançar vários dias (ex.: botão de 3 dias no painel) encadeia transições independentes, cada uma cancelável entre si — não é um salto atômico único.

### 12.6 Pontos que participam da virada diária

Os sistemas do Game registram seu passo diário no plano canonico; os fatos verificados:

- **Farming:** `DayTransitionPlanner.PrepareFarming` restaura cópia da sessão viva e chama `FarmingSession.AdvanceToDay` até o dia do despertar; salto reconciliado percorre cada célula uma vez, consome rega, cresce no máximo um estágio por dia regado e processa todas as áreas persistidas inclusive inativas. `LastProcessedDay` evita reprocessar; o dia do plantio não conta antecipadamente; solo seco não cresce nem morre.
- **Irrigação:** `SprinklerIrrigation.Apply` roda após `PrepareFarming` e antes da chuva, é geométrica e idempotente, não irriga o tile do aspersor.
- **Clima/chuva:** chuva do novo dia entra no plano antes de decidir crescimento/rega e apresentação; não “molha” retroativamente o solo do dia anterior. Developer Tools override de clima de hoje não afeta o passado.
- **Recursos/inventário:** a transação compartilhada captura recursos e inventário, valida e só publica junto com a cena.
- **Forragem:** `ForagingSession.AdvanceDay(newDay, weather, ...)` é o único ponto de virada: expiração/remoção sazonal e de evento, crescimento/competição de árvores, musgo/evento, depois orçamento e spawn determinístico no candidato.
- **Comércio:** `CommerceState.Restock` (idempotente por `LastRestockDay`) e `EnsureItinerantOffer` (sorteio determinístico persistido por dia) no candidato.
- **Remessa:** `ShippingBin.SellAll` calcula a venda e credita a carteira no candidato; pagamento é D+1 e o resumo noturno fica `Pending` até dispensa; dispensa limpa só memória, recarregar antes de novo save reexibe sem pagar de novo.
- **Sono/colapso:** resumo noturno é apresentado após o despertar; colapso obrigatório e sono voluntário compartilham o mesmo runner.

Ao adicionar um sistema diário, entre no plano candidato, seja idempotente por dia, não grave nem apresente antes da publicação e teste retry/falha de gravação.

### 12.7 Clima

O Game define `ValleyWeather`/`WeatherKind` com cinco condições reais: **Sunny**, **Rain**, **Wind**, **Storm**, **Snow**. Não invente condições (nem “Green Rain”) sem domínio/arte/regras correspondentes. O clima do dia:

- afeta apresentação (partículas/atmosfera, iluminação, áudio) e regras (chuva rega solo/culturas, pools de coleta por clima, comportamento de pesca);
- tem previsão (dia atual e próximo) exibida no HUD/painel; previsão vira consequência somente na virada canônica;
- override do Developer Tools altera o clima real para hoje/amanhã com preview/desfazer, conforme 16.5; override de hoje não tem efeito retroativo.

### 12.8 Testes de referência

`GameCalendarTests`, `DemoSaveDataCalendarTests`, `DayTransitionTransactionTests`, `DeveloperDateOverrideTests`, `AtmosphereTests`, `SeasonalIntegrationTests`, `ScreenFadeTests`, `BedInteractionTests`, `PlayerEnergyStateTests`, `FarmingWorkloadTests`, `EconomyCycleSimulationTests`, `Foraging`/`Fishing` persistence tests. Execute os testes do calendário/transição sempre que alterar relógio, cama, colapso, clima, energia, save ou ordem de virada.

---

## Capítulo 13: Agricultura, Ferramentas, Recursos e Inventário

### 13.1 Inventário real

O inventário do Game deixou de ser hotbar ilustrativa:

- Slots reais **12** no início, **24** com mochila grande (`backpackLarge`, 2.000 g) e **36** com mochila de luxo (`backpackDeluxe`, 10.000 g, exige a grande). A hotbar mostra sempre os 12 primeiros slots; menu/inventário mostram todos.
- `InventorySlot` guarda item, quantidade, durabilidade/estado quando existir e **`Quality`**; a qualidade faz parte da identidade da pilha (dois slots do mesmo item com qualidades diferentes não empilham). Slots legados sem qualidade restauram `Normal`.
- Operações passam por `ContainerTransaction`/API transacional, nunca por mutação direta de lista. `Inventory.Revision` invalida planos obsoletos. Inventário cheio considera a possibilidade de empilhar em slot compatível: não é cheio se há espaço em pilha.
- Mochila comprada no Armazém some da oferta (flag no `CommerceState`), não é vendável, guardável em baú, enviável na remessa nem aceita cursor.
- `ContainerCursor` representa item “na mão” em UI; fechar menu devolve ao inventário ou bloqueia a ação sem perda/duplicação. Cursor vazio é condição para vender/enviar/enviar remessa direto do slot.

### 13.2 Contêineres e baú

- **Baú da fazenda:** 36 slots, `ChestSession` sobre `ContainerTransaction`; aberto por `CheckAction` no tile do baú (`chest.farmhouse` no mapa da fazenda; save antigo migra). Em jogo novo, o baú recebe 28 pilhas de teste determinísticas uma única vez (`Phase28TestChest`/`InitializeChests`), apenas na criação de mundo novo; restore de save não reaplica.
- **Caixa de remessa:** ver Capítulo 14; é `ShippingBin`, não um baú genérico, tem regra própria de recuperação e não usa cursor.
- Inventário e baú desenham com `SlotGridLayout`; clique/drag/shift-click devem usar a mesma geometria de desenho e o mesmo hit test.

### 13.3 Ferramentas, ações e energia

**Energia** é estado do jogador (`PlayerEnergyState`): `CurrentEnergy` fracionário, `MaximumEnergy` 270 no novo jogo, `IsExhausted`; `Spend` só debita no impacto confirmado, `Restore` não limpa exaustão automaticamente; `ApplyNewDay` ocorre após a transição validada. Energia pode ficar negativa; ≤ -15 aciona colapso (12.4). Save `EnergySaveData` é opcional (ausência = 270/270/não exausto); nunca persista ≤ -15.

**Timeline de ferramenta** (`ToolActionState`):

- Ao iniciar, trava item, facing e tile; a timeline avança uma vez por update, independente de `Draw`/relógio do calendário. Não reinicie golpe nem enfileire ações no mesmo update.
- O impacto ocorre no máximo uma vez, na janela ativa; revalida alvo, aplica a mutação e só então debita a energia. Falha de validação não consome custo.
- **Pesos/base:** machado, picareta e enxada **475 ms**; regador **675 ms**; sementes **300 ms**. Exaustão multiplica preparação e recuperação por **1,5**.
- **Custos:** machado/picareta **2** no sucesso e **1** em falha resolvida; enxada **2**; regador **2** apenas em rega efetiva; sementes, espada e item vazio **0**. Ataque com espada segue o caminho de combate.
- **Repetição contínua:** `ToolUseHold` só repete após um impacto repetível em alvo ainda danificável (árvore/recurso multi-golpe): o próximo golpe inicia após concluir a timeline e enquanto `UseTool` estiver pressionado. Clique/tecla isolado = um golpe. Colheita bem-sucedida, remoção do alvo, falha, mudança de item, semente, rega, aspersor e árvore frutífera não repetem. Soltar, trocar item, cancelar, abrir modal ou perder foco desarma.
- Mouse exige ponteiro não consumido pela UI, layout atual e alvo sob o cursor; teclado usa alvo direcional; ambos convergem para o mesmo `TargetResolver`.
- Limitações atuais: sem regra de alcance progressivo de ferramenta além do alcance basal definido, sem ferramenta melhorada, sem XP de habilidade; o alvo de recurso aceita o tile exato (e, quando necessário, duas células perpendiculares ao facing para a ferramenta correta), sem ampliar o eixo frontal.

### 13.4 Recursos destrutíveis (árvores e pedras)

O catálogo `Data/resources.json` descreve `types` (`intactHits`, `stumpHits`, `toolItemId`, `intactReward`, `stumpReward`) e `instances` (id estável, área, tipo, footprint visual, `blockingCells`, `stumpRows`).

- **Árvore:** intacta → toco com **12 wood** ao atingir `intactHits`; toco → removida com **5 wood** ao atingir `stumpHits`. **Pedra:** intacta → removida com **1 stone**. `stumpHits: 0` remove direto. Golpe intermediário/ferramenta errada não gera material.
- **Colisão:** `ResourceCollisionHydrator` adiciona ao `DynamicObstacleGrid` somente as células bloqueadoras da instância; remover um estágio libera só a contribuição adicionada pelo hidratador, nunca cerca/água/outro bloqueio estático. Ao mudar estágio, reidrate, invalide navegação de NPC e reconstrua a faixa estática de desenho. Células convertidas em não bloqueantes não ficam sobras em `Obstacles`.
- **Recompensa atômica:** `ResourceSession.ApplyHit` recebe predicado `reward => inventory.CanAdd(...)`; `InventoryFull` preserva estágio, HP, colisão e inventário e mostra feedback “Inventário cheio.”. A recompensa entra de fato no inventário vivo na mesma transação lógica.
- **Execução:** `ResourceActionExecutor` é chamado uma vez a partir da ação de ferramenta; consulta o recurso bloqueante antes do farmland.
- **Save:** `ResourceSession.Restore` valida snapshot (área, instanceId, estágio, hits restantes) antes de publicar; ausência de `Resources` = estado autoral intacto. Saves legados sem machado/picareta recebem reconciliação única de ferramentas em slots vazios; se não couber, `ToolReconciliationPending` é persistido e consumido no próximo evento real de capacidade (ex.: plantar a última semente), nunca por reload/polling.
- **Validação:** `ResourceValidator` rejeita área/camada/bounds/footprint estático, sobreposição, conflito com farmland/prop/spawn/portal/corredor de NPC, ferramenta ou recompensa inválida.

### 13.5 Agricultura: solo, plantio, rega e crescimento

Catálogos em `Data/` (`items.json`, `crops.json`, `farmland.json`, `farming-messages.json`) carregados por `FarmingAssets`. `FarmingState` mantém, por área, células de farmland (`FarmTileState`/`CropState` imutáveis) com solo seco/regado, cultura, estágio, dias de rega e fertilizante.

- **Ações:** `FarmingActions` cobre arar (enxada), regar, plantar semente e colher (`UseTool` no tile via `TargetResolver`); `CheckAction` prioriza NPC e depois colhe cultura madura. Ala ocupada por entidade/objeto -> `Blocked`; ferramenta/semente incompatível -> `SelectTool`/`SelectSeed`; fora do farmland -> `NotFarmland`. A mutação só acontece após validação pura.
- **Culturas atuais:** Cultura A tem estágios `[1,1,2]` e colheita única; Cultura B `[1,2,1]` com `regrowDays: 2` volta a amadurecer após colher. Não há salto manual de dia: sono/colapso usam `DayTransitionRunner`.
- **Rega:** solo regado consome a rega na virada diária; solo seco não cresce nem morre por isso. Chuva rega o solo; aspersores irrigam nas regras de 13.7. A virada processa **todas** as áreas persistidas, inclusive inativas, e avança no máximo um passo de crescimento por dia regado.
- **Crescimento entre dias pulados:** `DayTransitionPlanner.PrepareFarming` reconcilia saltos até o dia do despertar numa única passagem por célula; o dia do plantio não conta antecipadamente; `LastProcessedDay` impede duplicação.
- **Estações:** culturas declaram estações permitidas; virada externa para estação não suportada marca `IsDead = true`, remove fertilizante do tile e impede avanço; planta morta é removida pela picareta antes de resetar o solo. Cultura madura que permite a nova estação sobrevive. A estufa é protegida (13.7).
- **Visual:** `FarmingVisuals` desenha solo seco/regado e estágios com atlas emprestado via `ContentManager`; solo antes de objetos; culturas ordenadas por pés/ID/sequência com ID estável `farm:x,y`; caminho estável sem alocação.
- **Persistência:** `DemoSaveData.Farming` opcional no envelope v1; ausência = legado; objeto presente e malformado é rejeitado. `CalendarVersion` atual 1; carga de versão 0 migra limitando horário ao mesmo dia. `FarmingSession.RestoreForWorldDay` cria sessão para legado, concede inventário inicial uma vez e rejeita estado à frente do mundo. Limites: 12 slots, 32 áreas, 4.096 células, 1 MiB; props sobre farmland são rejeitados no save.

### 13.6 Qualidade e fertilizantes

- `CropQualityPolicy.Select(nível, qualidadeFertilizante, roll)` é a única autoridade de qualidade de colheita. O roll vem de `FarmingQualityRandom`, determinístico por área/tile/dia/fase/cultura. Não mova a decisão para o plantio nem arredonde probabilidades intermediárias; preserve a ordem/contrato dos parâmetros.
- Qualidades: Normal, Prata, Ouro, Irídio; aplicam-se a itens de categoria `Produce` (frutas/culturas), não a peixe/forragem/sementes/ferramentas. Preço de venda usa qualidade via `EconomyPricing` (Cap. 14).
- **Fertilizantes:** 9 definições no catálogo de farming (`items.json`/fertilizantes), aplicados por `FarmingSession.ApplyFertilizer(area,x,y,itemId)` com validação de solo, janela de emergência (antes do crescimento elegível), duplicidade e inventário antes de consumir. `FarmTileState.FertilizerId` persiste e sobrevive à colheita; fertilizante de qualidade afeta o roll de qualidade; fertilizante de velocidade usa `FarmingGrowth.EffectivePhaseDays` (orçamento derivado do total base distribuído em ordem, máximo 3 passagens, mínimo 1 dia por fase; não recalcula sobre dias restantes nem reduz regrowth). Retenção de água de fertilizante usa `FarmingGrowth.RetainsWater` e só vale onde já existe rega — não cria água em solo seco.
- Na virada externa, fertilizante de tile que morre ou fica vazio expira; a estufa preserva. Ícones/quadros vêm do `FarmingIconAtlas` provisório.

### 13.7 Aspersores, árvores frutíferas e estufa

**Aspersores:** são `PlacedObjectState` com IDs de `SprinklerCatalog` (3 definições). A cobertura é geométrica e idempotente, aplicada na virada diária por `SprinklerIrrigation.Apply` após farming e antes da chuva; não irriga o próprio tile; não há segundo update/relógio. São colocados/removidos como objetos posicionados do mapa/save.

**Árvores frutíferas:** coleção `FruitTreeCollection` no Game (`Gameplay/Farming/FruitTrees`), DTO próprio, atlas provisório `FruitTreeAtlas` (32×48, 8 espécies × 4 estágios), save global. `DemoScene` liga plantio/coleta/remoção; `TryPlantFruitTree` aplica `GreenhouseRules.CanPlantFruitTree` (slots periféricos da estufa) e `allowEdgeOverhang` na coleção. A regra externa padrão rejeita plantio em borda; competição/sobreposição de copas segue a validação de colocação. Não presuma “18 árvores simultâneas” na estufa: os 18 slots nominais têm espaçamento 2 e footprints 3×3 imaturos se sobrepõem; o limite efetivo é o que o validador de colocação aceita.

**Estufa:**

- Mapa externo `Farm.tmj` tem a estrutura de **7×6 tiles** (112×96 px) em `x36..42, y6..11`, camada `FarmGreenhouse` (42 tiles, `FeetY=192`) e obstáculos; o antigo local foi liberado ajustando árvore/obstáculo.
- Mapa interno `Greenhouse.tmj` tem **20×16**, interior cultivável **12×10** em `(4,3)` (120 células de grama farmável, 46 piso de madeira, 46 paredes de madeira sólidas), vão de porta `(9..10,13)` e portal `toFarm` em `(9..10,14)`.
- Portas bidirecionais externas (`toFarmhouse`, `toGreenhouse`) exigem `CheckAction`; saídas internas para `Farm` da casa e da estufa são automáticas por contato.
- `GreenhouseState` controla desbloqueio: `Default` nasce `Restored`; `FromLegacySave` restaura; `FromNormalPlaySave` promove save normal a `Restored`; `CreateUnrestored`/`FromSaveData` são fixtures técnicas. O botão “Desbloquear estufa (sandbox)” é idempotente no painel. `GreenhouseRules.CanEnterInterior` é a autoridade consultada por portal, troca de área e plantio.
- **Virada sazonal externa:** cultura incompatível ou madura não permitida morre e o fertilizante expira; cultura multiestação em crescimento mantém progresso e fertilizante; solo externo vazio perde fertilizante. A estufa preserva cultura e fertilizante até reset explícito.

### 13.8 Limites e testes de referência

Não existem atualmente: drop físico de recursos, regeneração de árvores/pedras, profissões/XP de ferramenta, ferramentas melhoradas, crafting utilizável, efeito climático manual fora do clima canônico. “18D” de recursos é limitado a essa base.

Testes: `FarmingContentTests`, `FarmingDomainTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests`, `FarmingWorkloadTests`, `FruitTreePlantingTests`, `CropQualityPolicyTests`, `CropQualityInventoryTests`, `FertilizerDomainTests`, `SprinklerDomainTests`, `FruitTreeDomainTests`, `FruitTreeCollectionDomainTests`, `GreenhouseDomainTests`, `GreenhouseMapTests`, `FarmMapTests`, `ResourceTests`, `ResourcePresentationTests`, `ResourceTargetingTests`, `ResourceGameplayIntegrationTests`, `ChestTests`, `ToolActionStateTests`, `PlayerEnergyStateTests`, `DemoPlayerMeterTooltipTests`, `DayTransitionTransactionTests`.

---
## Capítulo 14: Economia, Comércio, Remessa e HUD

### 14.1 Catálogo econômico e preços

`Data/economy.json` define preço base, categoria e preços de compra/venda para os **92 itens** atuais (produção, peixes, coleta, mochilas, materiais, ferramentas etc.). O jogo começa com **500 g**; `EconomyPricing.Load(items)` lê o documento de forma estrita e valida a cobertura do catálogo (o `EconomyContentValidator` reprova item sem preço em `--validate-content`).

Fórmulas (truncamento sequencial e piso **1** em cada etapa):

- **Compra:** `base × buyPricePercent × progressão` — compra padrão = **base × 200%**.
- **Venda:** `base × qualidade × categoria × sell × progressão` — venda padrão = **base × 100%**; o multiplicador de qualidade aplica-se apenas a `ItemCategory.Produce`. Categoria (`fish`, `forage`, `produce`, `wood`/`stone`/materials etc.) pode ajustar a venda conforme comércio/lote.
- Parâmetros fora do contrato (quantidade ≤ 0, qualidade inválida, categoria desconhecida, item ausente, overflow) lançam `ArgumentOutOfRangeException`/`InvalidDataException`; nunca retornam preço 0 silencioso.
- Não duplique preço em UI ou save; a UI consulta o preço unitário calculado pelo domínio (`CommerceEntry`, resumo, tooltip).

### 14.2 Carteira (`Wallet`) e ledger

`Wallet` é imutável e é a única fonte do saldo:

- `Wallet.Create(pricing)` inicializa 500 g; `Wallet.Restore(data, pricing)` aceita `null` legado e valida cadeia/âncora/limites/preços.
- `TryApply(delta, reason, out Wallet? next)` devolve nova instância, incrementa `Revision`, mantém até **64 lançamentos** recentes e recusa delta 0, motivo desconhecido, excesso de limite do ledger/teto ou revisão saturada.
- `LifetimeEarnings` soma apenas créditos positivos de venda direta e pagamento de remessa (`DirectSale`, `ShippingPayment`); não conta ajustes administrativos.
- `TryRecord(WalletTransaction, ...)` registra lançamento e chaves de idempotência (até **256**); persistir saldo, revisão, lançamentos e chaves. `WalletTransactionType` inclui compra, venda direta, remessa, ajuste administrativo (Developer Tools, 16.5) e afins.
- O save `DemoSaveData.Wallet` é opcional; ausência = 500 g; `"wallet": null` explícito é inválido. Saves antigos sem carteira usam o valor inicial. Não crie saldo paralelo em HUD, sessão ou arquivo.

### 14.3 Trocas atômicas (`EconomyTrading`)

`EconomyTrading.PrepareBuy`/`PrepareSell` produzem um `EconomyTradePlan` (não muta nada); `Commit(out Wallet? wallet)` revalida identidades, revisões do inventário/carteira e publica uma única vez. `TryBuy`/`TrySell` encapsulam prepare+commit.

- **Compra:** debita `Wallet` com motivo `buy`, credita o inventário; quantidade 1 para itens sem pilha (ferramentas/mochilas), falha com `GoldLimitExceeded` se exceder teto.
- **Venda:** credita `sell`, remove a quantidade/qualidade exata do inventário preservando restos da pilha.
- Falhas tipadas (`StaleState`, `InsufficientGold`, `InsufficientItems`, `InsufficientSpace`, `GoldLimitExceeded`) não alteram inventário nem carteira. Se o plano ficar obsoleto entre prepare e commit, devolve `StaleState`; a UI deve refazer a preparação, não forçar o commit.

### 14.4 Comércio: catálogo, disponibilidade e ofertas

`Data/commerce.json` descreve os comércios; o catálogo é carregado por `CommerceCatalog.Load(items, pricing)` (com `ReadDocument`/`Parse` para testes). Cada `CommerceDefinition` tem `Id`, `Name`, `Kind` (`Building`/`Npc`/`Service`/`Itinerant`), `MapId`, `PointId`, `Schedule`, `ClosedDays`, `ClosedSeasons`, `ClosedYears`, `RequiresFlag`, `Offers` (`itemId`, estoque, regra de estoque, limite por transação, percentual de preço) e `Accepts` (categorias/itens, percentual, limite); comércios itinerantes adicionam `ItinerantPool`, `OfferCount`, `VisitDays` e faixa percentual.

Comércios reais atuais:

| Id | Local / horário | Observações |
|---|---|---|
| `farm.store` (Armazém) | `rack.farm` na Fazenda; **06:00–18:00**; fechado domingo | Sementes, fertilizantes, aspersor, madeira e mochilas; aceita produção/peixe/alga/tesouro e materiais a 100% |
| `farm.buyer` (Vizinho) | NPC `farm.neighbor`; **06:00–20:00** | Compra/vende com regras próprias de oferta/aceite |
| `farm.itinerant` (Itinerante) | NPC `farm.itinerant` em `(48,18)`; **08:00–20:00**, sextas e domingos | 3 ofertas determinísticas por visita, estoque 2, limite 1 por transação, preço 120–300%; **não aceita vendas** |

Regras de disponibilidade:

- Janela `[StartMinute, EndMinute)` pode cruzar meia-noite; `worldTicks < 0` -> `ClosedSchedule`. Motivos: `Open`, `ClosedDay`, `ClosedSeason`, `ClosedYear`, `ClosedSchedule`, `Locked` (`RequiresFlag` não satisfeita). Dias fechados usam `day % 7`; sábado/domingo sazonais vêm do calendário.
- `ValidateBindings` exige que cada comércio aponte prop/NPC/tile autorado com o mesmo `commerceId` e vice-versa; `ValidateDocument` valida catálogo, preços, itens e qualidades.
- `CommerceState` é imutável, versionado por revisão, e guarda estoque por oferta, consumo, flags e oferta itinerante. `Restock` repõe por dia e é idempotente por `LastRestockDay`; estoque `-1` é infinito; `RemainingShopStock` reflete o restante. `EnsureItinerantOffer` deduz o dia de `worldTicks`, sorteia com `DeterministicRandom` (semente mistura seed global, dia e hash estável de `commerceId`), embaralha o pool e persiste item/estoque/preço/limite. Exemplo fixado em teste com seed `0xC0FFEE29`: dia 4 oferta `cherrySapling` 377 g, `sprinklerBasic` 222 g, `fertilizerQualityBasic` 73 g; alterar hash/seed/ordem muda o resultado e é regressão de contrato.
- `TryConsumeOffer` desconta estoque atomicamente.

`CommerceService.PrepareBuy(...)` / `PrepareSell(...)` devolvem `CommerceResult` (`Failure`, `UnitPrice`, `TotalPrice`, `RemainingStock`) sem mutar; `TryBuy`/`TrySell` chamam `Commit`. O plano revalida inventário, carteira e estado; qualquer divergência -> `StaleState` sem efeito parcial. `CommerceFailure` cobre: `UnknownCommerce`, `ClosedDay`, `ClosedSeason`, `ClosedYear`, `ClosedSchedule`, `Locked`, `InvalidItem`, `NotOffered`, `NotAccepted`, `InvalidQuantity`, `InvalidQuality`, `LimitExceeded`, `OutOfStock`, `InsufficientGold`, `InsufficientItems`, `InsufficientSpace`, `GoldLimitExceeded`, `AlreadyOwned`, `Duplicate`, `InvalidState`, `StaleState`. Compras exigem oferta/estoque/limite/slot (itens não empilháveis: quantidade 1), descontam ouro e consomem oferta; vendas diretas exigem aceite por item/categoria, qualidade compatível e quantidade. Chaves de idempotência padrão: `commerce-buy:{commerceId}:{itemId}:{worldTicks}:{inventory.Revision}:{state.Revision}` e `commerce-sell:{commerceId}:{itemId}:{quality}:{worldTicks}:{inventory.Revision}:{state.Revision}`.

### 14.5 UI de comércio e venda direta

O modal de comércio (aberto por `CheckAction` no ponto/NPC) não tem abas nem barra inferior de texto:

- **Ofertas** acima do inventário, compactas (1–3 linhas de 12 slots visíveis, até 4 linhas), com sprite + nome + preço unitário; rolagem por barra lateral/roda; ofertas esgotadas são omitidas; estoque/limite existem no domínio, não como texto principal; tooltip mostra só nome/categoria; feedback transitório aparece no cabeçalho à direita; `X` superior fecha. `CommerceMenuLayout` compartilha a geometria entre desenho e clique.
- **Compra:** clique esquerdo compra 1 e seleciona; `X` (`CheckAction`) compra 1 da selecionada; botão direito compra 1 e, mantendo pressionado sobre a oferta, repete (`CommerceBuyRepeat`: primeiro atraso > **650 ms**, intervalo **600 ms**, apenas sobre oferta e com ponteiro não consumido). Não há botões “Comprar”/quantidade; não existe venda com cursor ocupado.
- **Inventário no rodapé**, sempre visível com cursor vazio: clique esquerdo vende a pilha; clique direito vende 1; `Shift`+clique direito vende metade arredondada para cima; `X` vende 1 (ou metade com `Shift`). Há guarda de UI de **180 ms** para evitar duplo clique; item rejeitado fica esmaecido. Item no cursor só move/empilha; fechar o modal devolve ao inventário ou bloqueia sem perda.
- `CommerceEntry` carrega só `ItemId`, `Quality`, `UnitPrice`; controles/ações antigos (`HasAction`/`Action`/`ExecuteCommerceAction`) foram removidos. A UI não inventa ações que o domínio não expõe (quantidade customizada, crédito, troca por NPC, etc.).

### 14.6 Remessa diária (`ShippingBin`)

`ShippingBin.Create(catalog)` é uma lista ordenada de envios (sem grade nem limite fixo de 36 slots) com **grupo recuperável** do último item/qualidade (`RetrievableCount`):

- `ShippingSession.Ship(index, single)` envia 1 unidade ou a pilha; o mesmo item/qualidade acumula; item diferente abre novo grupo recuperável e bloqueia os anteriores para retirada. `RetrieveLast()` devolve o grupo agregado inteiro só se couber no inventário e zera o contador; `HasUnretrievableItems` indica grupos bloqueados.
- **Só o grupo do último item/qualidade é recuperável no mesmo dia** (inclusive se foi agregado); envios anteriores ficam pendentes para a venda noturna. A caixa não usa cursor; abertura por `CheckAction` no tile da caixa (`shippingBinId` no mapa; conflito com `containerId`/id duplicado é rejeitado na leitura). A caixa de remessa ocupa o local antes ocupado pela caixa de ferramentas.
- **Venda noturna:** `ShippingBin.SellAll(bin, wallet, pricing, catalog, day)` não muta as origens; agrega todos os envios (inclusive bloqueados) por item/qualidade, aplica `GetSellPrice`, calcula com `Int128` e recusa overflow/limite; credita `Wallet.TryApply(total, "shipping", out next)` e devolve caixa vazia e resumo (`Day`). Caixa vazia preserva carteira e não cria resumo. O crédito é **D+1** (pago na virada diária), idempotente a retry; `DayTransitionRunner` só publica carteira/caixa após gravação bem-sucedida.
- `ShippingSummary` é modal paginado (9 linhas/página, sem limite fixo), mostra dia, itens, qualidades, preço unitário, totais, saldo antes/depois e vendas diretas do dia, e é persistido em estado **`Pending`/`Dismissed`**; dispensar limpa só memória, recarregar antes de novo save reexibe sem pagar de novo; resumo vazio não abre. Não há remessa por NPC nem profissões.
- Save: `ShippingBin` e `ShippingSummary` são opcionais aditivos no envelope v1; `null` explícito inválido. Saves antigos com 36 slots migram para `Items`; saves sem `RetrievableCount` inferem o sufixo final homogêneo (ou 0). DTOs validam estrutura, contagens, totais, duplicidades, itens e qualidades.

### 14.7 HUD e apresentação econômica

- O **cartão superior** (`DemoHudLayout.GetHudCardBounds(dateTextWidth, goldTextWidth, offsetY)`; `HudCardMinWidth=148`, `HudCardHeight=48`, largura dinâmica) mostra data/estação/ano, ícone de estação, clima, horário e **ouro formatado `"{0}g"`** (`EconomyHudFormat`; `title-text.json` pt/en). Recua para não sobrepor barras em escala alta e rejeita dimensões negativas/fora da tela. `DemoGame.RefreshEconomyHud` atualiza só quando o saldo muda; o cartão só desenha com menu/Developer Tools fechados. `HudCardAtlas` (`Sprites/UI/HudCard`) desenha o fundo; textos usam a fonte do host.
- Barras verticais: **energia 12×72** (canto inferior direito, placa E) e **vida 12×54** (à esquerda, placa H), bases alinhadas, gap de 2 px, preenchimento de baixo para cima (verde/amarelo/vermelho na energia). Em escalas altas sobem acima da hotbar se colidirem. Diálogo, menu, prompt de sono e painel ocultam ambas. Hover (união dos retângulos, `HitTestPlayerMeters`) mostra tooltip `atual/máximo` (energia clara, vida salmão) via `DemoPlayerMeterTooltipView`/`GetPlayerMeterTooltipBounds`; vida só aparece se `ShowPlayerHealth`. Não mover essa medição para hit testing de UI/câmera.
- Hotbar: 12 primeiros slots do inventário real; sobe perto da borda inferior ou fixa quando “Travar barra de ferramentas” está ativo; seleção por números/roda. Notificações de item: canto inferior esquerdo, sprite + nome + quantidade apenas quando > 1.
- Menu do jogador: no inventário mostra fazenda/saldo/data (`MenuFundsFormat` `"{0}g"`), sem linhas antigas de Remessa/Ganhos.

Testes de referência: `EconomyPricingTests`, `WalletTests`, `EconomyTradingTests`, `EconomyPersistenceTests`, `CommerceCatalogTests`, `CommerceStateTests`, `CommerceServiceTests`, `CommerceDirectSaleTests`, `CommerceBuyRepeatTests`, `CommercePersistenceTests`, `CommerceMenuLayoutTests`, `CommerceDayTransitionTests`, `EconomyCycleSimulationTests`, `ShippingBinTests`, `ShippingPersistenceTests`, `ShippingMapTests`, `ShippingSummaryLayoutTests`, `ShippingMenuLayoutTests`, `ShippingSessionTests`, `ShippingStorageMigrationTests`, `DayTransitionTransactionTests`, `DemoHudLayoutTests`, `HudCardAtlasTests`, `DemoPlayerMeterTooltipTests`.

---

## Capítulo 15: Pesca, Coleta Silvestre, NPCs e Diálogo

### 15.1 Pesca

**Catálogo (`Data/fishing.json`):** obrigatório em runtime (opcional em fixtures legadas do validador), validado por `FishingCatalog`/`FishingContentValidator` (chamado também por `ContentValidator`). Define `worldSeed`, `minigame`, `behaviors` (5 perfis: `smooth`, `mixed`, `dart`, `sink`, `rise`), regiões, varas, iscas, acessórios, loot de tesouro, covo e espécies.

- **Regiões:** 2 em `Farm.tmj` — `farm.lake` (âncora `(16,58)`, 100–9.999 células) e `farm.eastPond` (âncora `(83,49)`, 40–200). A resolução usa `TileGridQuery.Analyze` sobre os tiles de água, com componentes conexos e profundidade; o Game decide o que é água, não a Engine.
- **Espécies:** 19 no total — 12 peixes, 2 especiais, 3 lixos e 2 algas. Cada espécie declara estações, janela de horário `[start,end)` em minutos, climas, profundidade mínima/máxima opcional, peso, raridade, dificuldade 1–10, comportamento, faixa de tamanho (cm), tipo e interação (`minigame` ou `quick`).
- **Equipamento:** 3 varas (`bambooRod`, `fiberglassRod`, `carbonRod`, com alcances 3, 4 e 5), 3 iscas (`bait`, `lureBait`, `treasureBait`), 2 acessórios (`bobber`, `spinnerTackle`) e covo (`crabPot`). Itens e ícones (provisórios) vivem no catálogo de 30 itens e no atlas `FishingIcons.png`.

**Fluxo de lançamento e minijogo:**

1. Segure `UseTool` para carregar: barra acima da cabeça com onda triangular de **2 s** (vermelho → amarelo → verde; “Máx” > 99%). Soltar lança a bóia: distância mínima **2 tiles**, pouso exato em água no alcance da vara (`TryResolvePowerCast`/`TryResolveFacingCast`/`TryResolveAimedCast`).
2. Na água, a bóia treme por **0,8 s** (`maxTimeToNibble`) e mostra `!`; `UseTool` dentro da janela inicia o minijogo (ou conclui imediatamente lixo/alga). Janela expirada faz o peixe re-morder após espera determinística.
3. O minijogo roda em timestep fixo (`FixedStepTimeline` + `HoldInputTracker<DemoAction>`): manter pressionado ergue a barra; o peixe segue o perfil de comportamento; a progressão decide captura/fuga. Determinístico por roll do `DeterministicRandom`, sem relógio real; pausa por menu/transição deve congelar o estado.
4. Resultado: espécie, tamanho/qualidade e “perfeito” (barra mantida no alvo); registra na coleção (`Menu → Coleções → Peixes`), dá feedback e pode ir para inventário/venda/remessa D+1. Equipamento é gerido pelo menu (`Espaço`/`Enter`).
5. **Covos:** `crabPot` colocado em água rasa (`CanPlaceCrabPot`) e coletado passivamente na virada diária.

Limitações atuais: sem XP/níveis/profissões, peixes lendários ou endgame; arte final da pescaria está `BLOCKED_OWNER_ASSET`; ao usar tesouros (`sunkenChest` 60 / `ancientCoin` 40) respeite o loot declarado. Save é aditivo (estado de coleção/equipamentos/covos).

Testes: `FishingCatalogTests`/conteúdo, domínio/persistência e integração da pesca, `FixedStepTimeline`/`HoldInputTracker` no projeto de contratos, `TileGridQuery` (Engine), `Fishing` conteúdo via `ContentValidator`.

### 15.2 Coleta silvestre e ecologia

`Data/foraging.json` (versão 1) é aditivo; sua leitura estrita rejeita campos/índices inválidos com `JsonException`. Estrutura validada por `ForagingContentValidator` (com `ItemCatalog` e mapas): `items` (19 itens `Forage` + `sap`, com subcategoria, origem, tags de uso/futuras apenas metadados), `maps`, `bushes`, `trees`, `event`.

- **Mapas ecológicos:** 7 mapas ligados pelo hub Prado Sazonal (`ecologyMeadow` 48×34; `ecologyGrove` 44×32; `ecologyNursery` 40×30; `ecologyShaded` 42×32; `ecologyBramble` 44×30; `ecologyBeach` 48×34; `ecologyAmberGlade` 40×30). Acesso pela trilha sul da Fazenda (`x=60..61`, gatilho `toEcologyMeadow` em `(60,74)`, retorno `fromEcologyMeadow` em `(60,72)` e portal `toFarm` em `(23,32)`); satélites retornam por `toMeadow`. Transições bidirecionais, colisão/obstáculos próprios.
- **Pools e orçamento:** 11 pools (`clearing_spring/summer/autumn/winter`, `grove_floor`, `shaded_damp`, `bramble_floor`, `coast_dry`, `coast_rain`, `event_bloom`). Cada mapa define `seedSalt`, `dailyBudget`, `weeklyBudget`, `maxActive`, `minimumSpacing` (**2**), `expiresAfterDays` (**3**), `spawnMinimumDistanceFromPlayer` (**3**), `unlockFlag` opcional e pools; cada pool tem `zoneKind`, `sourceKind` (`ground`/`coast`), `terrainTags`, estações, peso, `budgetCost` e entradas (item, peso, quantidade mín/máx, estações/climas/`eventOnly` opcionais). Limites: ≤ 32 mapas, 32 pools/mapa, 32 entradas/pool, 32 espécies. Prado diário 6/semanal 24/máx 24; demais 2–5/8–20/8–20; `spacing` 2 para todos. Metadados de “futuro” (ex.: `futureTags`, `futureTapperProducts`) não criam sistemas; são só reserva de conteúdo.
- **Elegibilidade:** célula em `forageZone` com `zoneKind` compatível, terreno com `terrainTag` aceito, alcançável por `TileGridQuery.Reachable` a partir das origens, livre de reservas/árvores/colisão/objetos/construções (callback `occupied`), respeitando spacing, distância mínima do jogador e janelas.
- **Virada diária:** `ForagingSession.AdvanceDay(newDay, weather, seedOverride?, occupied?)` é o ponto único e idempotente por `LastProcessedDay`. Ordem: expiração/remoção sazonal e de evento → crescimento/competição de árvores, musgo e evento → orçamento diário/semanal → seleção de pools/candidatos por mapa. Sorteios usam `DeterministicRandom` com stream derivado de seed do mundo, dia, mapa/`seedSalt`, sistema e ID estável (`StableHash` + `DeriveSeed`), com iteração ordenada por chave/coordenada — visitar mapas em ordem diferente não altera o resultado.
- **Coleta:** `UseTool`/`CheckAction` conforme o item/fonte; coleta atômica via `ContainerTransaction`; inventário cheio preserva a fonte e mostra feedback. Cache por revisão (`F32-002`) evita recomputação: invalidar em `AdvanceDay`, `CollectAt`, `PlantWildSeed`, `ChopWildTree` e em toda mutação equivalente.
- **Arbustos:** `springBush` (`springberry` ×2, primavera 5–18), `autumnBush` (`autumnberry` ×2, outono 1–14), `winterBush` (`winterberry` ×1, inverno 10–20); nos limites do mapa da Sebe dos Arbustos (6 arbustos autorados); colheita persiste estado e respeita janelas sem sobreposição.
- **Árvores silvestres:** `sunwillow`, `ironoak`, `mistpine` (3), com plantio validado (`validTerrains`/`validZoneKinds`), estágios 0–4 diários (`growthDaysPerStage`), bloqueio no inverno, competição 3×3, lenha/seiva/sementes, chance de drop de semente e colheita de musgo sem derrubar. Autoradas preservadas nos mapas (12 Bosque, 4 Viveiro, 6 Bosque Sombrio); corte persistido. Apresentação usa `WildTreeAtlas` (reutiliza `FarmProps.png`; 3 variantes 48×64, estágios 0–4); os frames antigos de forragem em `ForagingSprites.png` (0–11) ficam aposentados em runtime sem alterar o PNG/manifesto.
- **Evento `amberBloom` (“Florescimento Âmbar”):** determinístico na Clareira Âmbar; estações primavera/verão/outono, janela de início dias 8–20, chance 60%, duração **3 dias**, bônus de musgo +25%; habilita pool `event_bloom` e itens `EventOnly`; bônus de musgo é reversível; nunca destrói árvores autoradas.
- **Persistência:** `ForagingSaveData` aditivo; saves antigos migram; estado inclui dia processado, itens ativos com expiração, árvores cultivadas/derrubadas, arbustos colhidos e evento; ausência = estado autoral. Limites atuais: sem XP/profissões/receitas/máquinas/missões/museu/campanhas; 6 assets provisórios restantes; arte final `BLOCKED_OWNER_ASSET`.

### 15.3 NPCs

NPCs do Game são dados autorados (mapa + `Data/schedules.json` + `Data/dialogue.json`):

- **Roster atual:** `farm.neighbor` (Vizinho comprador, comércio `farm.buyer`), `farm.traveler` (Viajante da estrada, `CheckAction` abre diálogo; sem comércio) e `farm.itinerant` (comerciante itinerante, `farm.itinerant`, `(48,18)`). `farm.traveler` foi adicionado como objeto Tiled `npc` id 19 em `(88,18)`, `patrolDistance=32`, `patrolSpeed=12`, `dialogueId=farm.traveler`. Sprites reutilizam os contratos de `PlayerAssets`/`Neighbor.png`; não crie retrato/atlas novo sem política de arte.
- **Agenda:** `schedules.json` define um `default` e variantes exatas `estação:dia` (ex.: `winter:1`) por NPC; cada entrada traz `time`, `commitment` (`stay`/`visit`/`travel`), `areaId`, `tileX`/`tileY` e `facing`. O Vizinho (`farm.neighbor`) usa no `default` 9 entradas entre 06:00 e 20:00, com visitas na Fazenda e uma viagem de ida e volta à `farmhouse` pelos portais `toFarmhouse`/`toFarm`; a variante `winter:1` substitui a rotina completa nesse dia. O NPC escolhe o próximo compromisso, navega por BFS (`GridPathfinder`/`GridPathFollower` da Engine) e respeita blockers/proteção de corredor (`NpcPlacementProtection`); NPCs sem agenda mantêm a patrulha legada. Na mudança de área, `NpcTravelPlanner` exige portal direto autorado e spawn de destino; a viagem é lógica mesmo com o ator inativo. Alvos e rotas são validados por `NpcScheduleValidator` (colisão estática; ao autorar, evite também células bloqueadoras dinâmicas de `resources.json`).
- **Interação:** `CheckAction` segue `TryCheckAction` → comércio/diálogo; diálogo registra resposta/contador no save; NPCs não podem ser teleportados/forçados/editados por Developer Tools.
- **Save e migração:** roster/NPCs persistem estado relevante (área, posição, agenda/cursor, contador de diálogo). `SaveMigrationGuard.ValidateRevision` aceita `null` legado, `phase25-1` e `phase29-1` (exigem baús), rejeita revisões desconhecidas. `RestoreLoadedData` aplica `MigrateLegacyContent` e `MigrateContentRevision`: save `phase25-1` ganha somente o estado faltante de `farm.traveler` na posição autorada com contador 0, preservando o resto; NPC ausente na área ativa continua sendo erro. Toda migração de NPC precisa atualizar mapa, agenda, diálogo, validação e fixtures.
- **Limitações:** sem amizade/corações afetando gameplay (Social mostra amizade ilustrativa), sem presentes/casamento/rotina completa de calendário; sem retratos finais.

### 15.4 Diálogo

`DialogueSession` (Engine, contrato testado) controla conversa linear/paginada: falante, linhas, avanço, fechamento e seleção de entrada. O Game integra:

- dados em `Data/dialogue.json` (`speaker`, linhas, chaves de localização PT-BR/en; `ContentValidator` confronta `dialogueId` com o catálogo);
- paginação/ajuste de texto via `TextWrapper` (Engine) com a fonte real; glifos/paginação final só são provados em runtime/inspeção visual — validação headless não cobre metricas de fonte;
- diálogo é modal: pausa o gameplay, consome ponteiro/teclado, tem release barrier, não dispara ação ao fechar; `CheckAction`/`UseTool` avançam/fecham conforme a sessão; o contador é persistido;
- arte/retrato quando existirem devem seguir Capítulo 16; ausência de retrato usa composição textual, não invente pixel final.

### 15.5 Menu Social e limites

O menu `Social` lista NPCs e área atual com amizade ilustrativa; não há sistema de relacionamento mecânico. Não amplie Social para vendas por NPC ou gestão de agenda sem tarefa autorizada.

### 15.6 Testes de referência

Pesca: catálogo/conteúdo, domínio da sessão e minijogo, lançamento/resolução de água, covos, persistência; Engine: `FixedStepTimeline`, `HoldInputTracker`, `TileGridQuery`. Coleta: `Foraging` catálogo/validação, domínio de virada diária determinística, coleta/árvores/evento, cache por revisão, persistência e integração de save. NPCs: `NpcPatrolNavigatorTests`, `NpcPlacementProtectionTests`, schedules/roster, `DialogueSessionTests`, `TextWrapperTests`, `TransitionInteractionTests`, `SaveMigrationGuard`/migração de conteúdo, `ContentValidatorTests`. Use fixtures de mapa reais (`Ecology*.tmj`, `Farm.tmj`) e nunca passe `--personal`.

---

## Capítulo 16: Interface, Developer Tools, Arte e Conteúdo

### 16.1 Regras gerais de UI

- **Uma geometria para desenho e hit test:** componentes calculam bounds uma vez (`DemoHudLayout`, `SlotGridLayout`, `CommerceMenuLayout`, `ShippingSummaryLayout`, `TooltipPlacement`); clique, hover e desenho usam os mesmos retângulos em espaço interno, transformados por `UiScaleTransform`/`PresentationLayout`.
- **Foco modal:** menu, diálogo, comércio, resumo noturno, painel e prompt de sono pausam/bloqueiam gameplay (`GameplayInputGate`), consomem o ponteiro, impedem click-through e exigem soltura para nova ação. Fechar com `Esc`/`X` não propaga o input.
- **Escopo de pausa:** `SimulationClock` não avança enquanto modal/sono/perfil bloqueiam o mundo; previews de UI não alteram domínio; animações de UI usam tempo real ou transição própria sem avançar relógio do mundo.
- **Escalas e resolução:** resolução interna fixa do jogo (480×270); UI escala 75–150% em passos de 5 (`DemoUiScale.IsValid`) e zoom de mundo 75–200% em passos de 5; `F2` alterna escala inteira/ajustada; snap de raster `UiRasterSnap` evita cortes; ao crescer, barras/hotbar/cartão precisam evitar sobreposição (testes de layout).
- **Texto:** renderize com a fonte carregada e formatos de `settings.json`/`title-text.json`; não concatene números em `Draw` se puder cachear; textos longos usam `TextWrapper` e paginação. O jogo tem pt-BR e en nos dados (verifique a cobertura ao adicionar chaves).

### 16.2 HUD, hotbar, notificações e menu do jogador

O HUD funcional é: cartão superior (data/estação/ano, clima, horário, ouro), barras de energia/vida, hotbar dinâmica, notificações de item, prompt de sono, diálogo e toasts. O menu do jogador tem **10 abas**:

- Funcionais: **Inventário** (com fazenda/saldo/data), **Mapa**, **Opções** e **Sair**; dentro de **Coleções**, a categoria **Peixes** é funcional.
- Parciais/placeholders visuais: **Habilidades**, **Artesanato**, **Animais**, **Poderes** e as demais categorias de Coleções. Elas não devem sugerir ações/sistemas inexistentes nem gravar estado; ao evoluir, substituir o placeholder por domínio real e testes.
- **Social** lista NPCs/área atual com amizade ilustrativa (15.5).

**Preferências** ficam no catálogo local (`title-options.json`, limite 4 KiB, leitura/migração aditiva) e não no save do mundo: áudio, escala de UI, zoom de mundo, apresentação, **Corrida automática** (padrão **ligada**: correr é o normal e `Shift` caminha; desligada: `Shift` corre; `Shift` continua sendo `DemoAction.Sprint` para venda no comércio), **Travar barra de ferramentas** (padrão desligado), **Dicas e diagnósticos** (padrão **desligado**; oculta cabeçalho diagnóstico, legenda de controles, dicas e overlay F12), clarões/neve. Aplicar ao fechar o menu; preservar padrões e migração de `title-options.json` legado sem campo novo.

### 16.3 Título, catálogo de partidas e salvamentos

- **Título:** Novo Jogo, Carregar, Sair, PT-BR/en e créditos; o cenário/arte do título estão no pipeline (ver 16.6). Capturas/roteiros de título (`--title-profile`, `--title-capture`, `--player-menu-tour`) usam save temporário isolado e diretório novo/vazio.
- **Catálogo local:** até 96 perfis + save legado; cada perfil tem seu save versionado; `--save-root` usa catálogo isolado; `--save-directory` usa slot único; `--personal` é opt-in no catálogo pessoal do usuário, proibido em testes, conflita com `--save-root`/`--save-directory` e não combina com `--dev-tools`. O launcher `./play` cria sandbox temporário isolado e não toca o catálogo pessoal.
- **Autosave:** não há autosave contínuo; salvar ocorre por F5/sono/transição diária/“Salvar sandbox”. O jogo não grava ao fechar Developer Tools ou menu; alterações ficam dirty até salvar no armazenamento da execução.
- **Armazenamento:** `DesktopStorageLocation`/raiz por usuário; escrita atômica com limite de 1 MiB; arquivo parcial/temporário residual não pode permanecer; falha de leitura não sobrescreve o save. Não há checksum/criptografia/nuvem.

### 16.4 Developer Tools (opt-in)

**Ativação:** `--dev-tools` explícito em execução direta, ou padrão do launcher `./play` em sandbox temporário (desativável com `--no-dev-tools`); `--personal` desliga por padrão e recusa `--dev-tools` explícito; `--dev-tools` nunca combina com `--personal`. A tecla **`I`** abre/fecha o painel apenas em sessão jogável elegível, fora de outro modal, transição, colapso/prompt e captura de texto; `Esc` fecha sem propagar. O modo normal/Release não captura `I`.

**Contrato de pausa e semânticas:** abrir pausa o `SimulationClock`; o painel não pode avançar cena, scheduler, NPC, clima ou farming pelo Update normal. Fechar não limpa previews/overlays até comando explícito, e retomar não “recupera” tempo real. Distinga sempre:

- **Preview visual:** altera só desenho/apresentação (estação, hora, clima visual), não muta domínio nem salva.
- **`OVERRIDE — NOT SIMULATED`:** altera um valor de domínio diretamente (data/hora, clima de hoje/amanhã) sem rodar os efeitos intermediários; exige validação, checkpoint e restauração em falha.
- **`SIMULATED`:** usa os serviços reais (clock/scheduler/agenda, +10 min processado, avançar 1/3 dias pelo `DayTransitionRunner`).
- **Transição diária:** usa o runner canônico com candidato/validação/gravação; não existe atalho paralelo.

**Páginas (10):**

| Página | O que faz | Limites |
|---|---|---|
| Visão geral | Perfil, área, data/hora, clima, jogador/HP, status de rewind, salvar sandbox, warp às áreas reais | Sem warp a destinos inexistentes |
| Tempo | Ano/estação/dia/hora/ticks; preview de hora; ±10 min/±1 h; data ±1 dia; +10 min processado; avanço 1/3 dias; checkpoint/rewind | Sem campo numérico livre de horário; dia da semana não disponível; data/hora direta é override; +10 min usa clock/scheduler real; dia usa runner canônico |
| Clima | Clima atual, previsão, preview visual, aplicar hoje/amanhã, desfazer último override | Só os 5 `WeatherKind` reais; override de hoje não tem efeito retroativo; amanhã só age na virada canônica |
| Fazenda | Contagens, recursos, baús, inventário, alvo de cultivo, ID/estágio/HP/colisão do recurso | Sem crescimento instantâneo/grant/reset de efeito climático manual |
| Ouro & cheats | Saldo/revisão/teto/ganhos vitalícios/histórico/último lançamento; botões fixos **100 g, 1.000 g, 10.000 g, 100.000 g, 1.000.000 g** | Sem campo livre/débito/saldo paralelo; cada clique é `AdministrativeAdjustment` real via `Wallet.TryRecord`/`TryApply` (`Reason=devtools-gold`, `Channel=developer-tools`, metadata `cheat=add-gold`), respeita teto/revisão, captura checkpoint, atualiza HUD e marca dirty; não salva automaticamente |
| Jogador | Posição, HP, hotbar, item selecionado; cura de teste (`PlayerCombatState.RestoreFull`), troca de slot | Cura exige estado capturável e cria checkpoint |
| NPCs | Roster, área, posição, compromisso ativo, status, planos BFS | Sem teleporte forçado/amizade/corações/edição de agenda; diálogo segue `CheckAction` |
| Mundo | Área, dimensões, spawns reais, posição, overlay de colisão, warp Fazenda/Casa | Sem overlay de profundidade/navegação/footprint, teleporte arbitrário ou destinos futuros |
| Combate | Estado do treino (`--combat-demo`), gel/HP/hits/boneco | Página não cria inimigo/recompensa; treino não contamina jogo normal |
| Métricas da Engine | Acumuladores/médias de update/draw, alocação acumulada, entidades/luzes/partículas/canais | Sem P95/GC por frame/overlays extras; métricas do painel atualizadas ~1×/s fora das janelas medidas |

**Alterações de domínio e save:** alterações ficam dirty; gravam só por “Salvar sandbox”, F5 ou sono/transição normal no armazenamento da execução. Ajuste de ouro registra ledger de verdade e não cria schema novo; `DemoSaveData` já persiste carteira. Override de data/hora usa `TryCreateDateOverrideCandidate` (sincroniza `WorldTime`, `Farming.LastProcessedDay`, `FruitTrees.LastAdvancedDay`, escolhe clima determinístico, rejeita alvo atrás do progresso processado ou chuva com solo arado seco) e `ApplyDomainOverride` (valida, captura falhas de restauração e preserva o estado atual em erro); não processa dias intermediários. Checkpoint desfaz override. `+10 min` avança o clock em 7 s de simulação e despacha eventos reais; avançar dia chama o `DayTransitionRunner` e grava no sandbox pela transação normal (a cena de despertar recebe a coleção candidata de árvores frutíferas).

**Checkpoint/rewind (RAM):**

- Até **7** snapshots por sessão/perfil; cada snapshot cobre `DemoSaveData`, clock/restante, roster/NPC transitório (agenda, cursor BFS, rota, facing, resposta), hotbar, zoom e flags de sessão; a captura é validada por hash SHA-256 antes de restaurar. Rewind consome o snapshot anterior, descarta a linha futura e **não reverte arquivo já gravado**; F5/sono gravam só no armazenamento da execução; F9/troca de sessão limpa o histórico.
- Bloqueiam captura/rewind estados transitórios não representáveis: ataque, guarda, recuo, invulnerabilidade/flash, inimigo/IA ativa ou boneco danificado. Animações, partículas, áudio e notificações visuais não persistem; não aceite restauração parcial como rewind completo.
- No colapso obrigatório (energia ≤ -15 ou 26:00) o snapshot é opcional (falha não bloqueia a transição; status registra rewind indisponível e limpa dirty/override/checkpoint). Sono voluntário e avanço explícito exigem snapshot válido.
- Limitação registrada: capturas/input reais do painel (clique/teclado em sessão gráfica Linux, incluindo X11/Wayland) permanecem `NOT VERIFIED` manualmente; testes e invocação programática cobrem handler e transação diária.

### 16.5 Arte: autoria, política e direção

**Regra permanente:** toda arte **final** do CCChaos é criada pessoalmente pelo proprietário. Agentes só leem, importam, organizam, validam recortes/metadados e geram previews. Desde **25/12/2026** (D104), pixels **provisórios originais** podem ser criados/editados por agentes **quando a tarefa atual ou o proprietário autorizar explicitamente**; a ausência de asset não é autorização. Leia `docs/ART_DIRECTION.md` e `docs/ART_PRODUCTION.md` antes de tocar arte.

- **Geradores bloqueados:** scripts em `scripts/art/` (incluindo `generate_phase26_art.py`, `generate_atmosphere_art.py`, `generate_combat_art.py`, `generate_farm_art.py`, `generate_farming_materials.py`, `generate_farm_map.py`, `generate_player_menu.py`, `generate_title_art.py`, `render_phase25_maps.py` e correlatos) e `scripts/generate_phase25_content.py` são bloqueados por `scripts/art/art_policy.py`; a única chave aceita é `CCCHAOS_OWNER_ART_GENERATION=1`, reservada ao proprietário. Não execute, não contorne, não peça a chave.
- **Arte provisória original:** proibido copiar, traçar ou reutilizar sprites/mapas/personagens/composições/paletas reconhecíveis de Stardew Valley ou terceiros. Preserve o contrato técnico (dimensões, grades, margens, índices de quadro, âncoras, footprints, colisão, alfa binário, pipeline MGCB/JSON/TMJ/validador/testes); nunca sobrescreva arte final existente sem autorização explícita. Registre método/origem/dimensões/contrato/consumidores/SHA-256 e estado `provisional` em `Content/Manifests/assets.json`, documente na fase e mantenha aprovação estética `NOT VERIFIED` até revisão do proprietário.
- **Validação:** toda arte entra no pipeline real e deve passar `ContentValidator`/testes; PNG de origem tem IHDR confrontado com quadros/recortes/atlas; capturas runtime honestas usam `PresentationLayout` (sem letterbox) e previews usam vizinho mais próximo (nunca bilinear/blur/gradiente). Smoke e validação **não** substituem revisão visual humana; não declare percentual de fidelidade.
- **Ausência de arte sem autorização:** não invente substituta; use asset existente adequado ou mantenha a funcionalidade sem representação definitiva e informe dimensões/grade/margem/frames/âncoras/consumidores.

**Direção técnica resumida (`docs/ART_DIRECTION.md`):** tiles de mundo 16×16, câmera top-down em três quartos, ordenação pela base dos pés (`DepthSortKey` pés/ID/parte/sequência); personagens em células 16×16 com folha 3×4, margem 1, espaçamento 2 (`Player.png`/`Neighbor.png` 54×72); ferramentas em células 32×32 (`ToolPoses.png` 128×480, 4 direções × 5 ferramentas × 3 fases); `Terrain.png` legado 18×18 so para fixtures (não redimensionar/esticar). Luz principal no topo/esquerda, sombras azul/roxo, contorno seletivo (não preto universal). Regras por material: grama com tufos/flores sem xadrez entre tiles; terra/tilled/wet com sulcos horizontais, bordas irregulares e fundo seco idêntico nos quadros de cultivo; água com variação raso/fundo e espuma na margem; árvores com copa lobada, tronco/casca e 4 estações visuais; pedras com facetas/musgo e footprint autorado; casas/móveis com tábuas/telhas e âncoras preservadas; personagens com silhueta legível a 1× e pés alinhados; Player e ferramentas representam o mesmo protagonista, o vizinho tem identidade própria (chapéu de palha/cardigã). UI: ícones 16×16 consistentes e contraste alto. Contratos de atlas (dimensões/grade) estão em `docs/ART_PRODUCTION.md`; mudanças de layout exigem atualização conjunta de JSON/TMJ/MGCB/validador/testes/migração. Variação sazonal precisa ser visível e autorada (não tint global). Arte final/aprovação estética são exclusivas do proprietário.

### 16.6 Conteúdo: mapa, MGCB, JSON e localização

- **Mapas Tiled (`.tmj`):** 10 áreas — Fazenda 100×75, Casa 12×11, Estufa 20×16 e 7 mapas ecológicos (Cap. 15), com mapas autorados em `Content/Maps/`. GIDs Tiled não são IDs persistentes; IDs de objetos/portais/props são estáveis e validados (`MapAssets.Definition.Read`/`FindLinkErrors`). Portais `requiresInteraction`/automáticos, footprints, câmera, `FeetY`, camadas de profundidade e props são contrato de mapa; alterar mapa exige atualizar `contentRevision`/migrações quando necessário e rodar `ContentValidator` + testes de mapa/transição.
- **Imagens:** duas rotas coexistem — assets compilados via MGCB (`.mgcb`, saída `.xnb`) e JSON de dados copiado para a saída (`.json`). Ao adicionar imagem, registre no `.mgcb` e no manifesto; ao adicionar JSON de dados, garanta cópia para a saída e leitura no diretório correto (origem em `--validate-content <raiz>` vs saída compilada em `--validate-content` sem argumento).
- **`Content/Data/`:** `settings.json`, `items.json`, `economy.json`, `commerce.json`, `crops.json`, `farmland.json`, `farming-messages.json`, `resources.json`, `fishing.json`, `foraging.json`, `dialogue.json`, `schedules.json`, `player-animation.json`, `title-text.json` (pt/en), demais catálogos de UI/título. Carregue com validação estrita e trate ausência de arquivo obrigatório como erro de inicialização claro; arquivos opcionais de compatibilidade só onde documentado (ex.: `foraging.json` em fixtures legadas do validador).
- **Localização:** textos no JSON/configuração; não duplique literais em código quando houver chave; ao adicionar chave, atualize pt/en e valide `string.Format` se for formato. Chaves antigas mantidas em `title-text.json`/`TitleKey` sem uso na UI (ex.: `CommerceHelp`/`CommerceStockFormat`) não autorizam reintroduzir UI removida.
- **Validação:** `--validate-content` (origem ou compilado) mais testes de conteúdo/estrutura/mapeamento; ele não cobre todo asset fixo do código (fonte/áudio), `.mgcb`, dimensões de `.xnb`, formatos além de PNG nem o campo `image` do tileset; glifos/paginação de fonte só em runtime (Cap. 17).
- **Licenças/proveniência:** registrar origem/licença de todo asset; a única fonte incorporada é DejaVu Sans (licença própria); arte original do proprietário ou provisória registrada; material original do projeto sob The Unlicense ([`LICENSE`](../LICENSE)), sem relicenciar terceiros; não adicionar asset de terceiros sem licença conferida.

---
## Parte IV — Qualidade, operação e referência

## Capítulo 17: Testes, Validação e Qualidade

### 17.1 O que a suíte cobre

Baseline registrado em **31/12/2026** (Fase 33, commit local `1ac1b66`): **2.083 testes** em Debug e em Release, todos aprovados. A divisão é:

| Projeto | Casos | Natureza |
|---|---|---|
| `tests/CCChaos.Engine.Tests` | **1.953** | Testes de Engine e do Game (podem referenciar Engine + Game) |
| `tests/CCChaos.Engine.Contracts.Tests` | **105** | Só Engine + xUnit/MonoGame; contratos públicos e fronteiras |
| `tests/CCChaos.Engine.PortabilitySample.Tests` | **25** | 16 de comportamento da amostra, 5 `SampleArchitectureTests`, 4 `SolutionArchitectureTests` |
| **Total** | **2.083** | — |

Dentro de `CCChaos.Engine.Tests`: **501** testes de Engine sem `using CCChaos.Game` (33 arquivos + auxiliar `MapTestData.cs`) e **1.452** testes do Game (108 arquivos com Game + 6 auxiliares), incluindo **266** casos de validação de conteúdo em 10 classes. `CCChaos.Engine.Contracts.Tests` tem 15 classes; `EnginePublicApiBoundaryTests` verifica que a Engine não referencia Game/Sample e que a API pública não expõe conceitos de domínio (`Demo`, `Farm`, `Crop`, `Fish`, `Forag`, `Stardew`, `Sprinkler`, `Greenhouse`, `Wallet`, `Shipping`, `Npc`, `Weather`, `Season`, `Calendar`, `Hotbar`, `Economy`, `Quest`, `ShippingBin`, `Backpack`, `FruitTree`, `Mine`, `PortabilitySample` etc.).

Os rótulos documentais `ENGINE_CONTRACT_TEST`, `ENGINE_UNIT_TEST`, `GAME_UNIT_TEST`, `GAME_INTEGRATION_TEST`, `CONTENT_VALIDATION_TEST` e `RUNTIME_OR_GRAPHICS_TEST` vêm da auditoria da Fase 33 (`docs/phases/33/ENGINE_REUSE_AUDIT.md`); não são `[Trait]` no código. Nenhum teste instancia `Game`, `GraphicsDevice`, `SpriteBatch` ou hardware de áudio: a suíte é headless. O rótulo `RUNTIME_OR_GRAPHICS_TEST` cobre smokes/perfis/ciclos/capturas executados fora do xUnit.

### 17.2 Comandos oficiais

Com o SDK .NET 10 no `PATH` (ou `DOTNET_ROOT` configurado conforme a seção 2.1):

```sh
dotnet --version                      # baseline desta árvore: 10.0.403
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

`TreatWarningsAsErrors` está ligado: build com aviso falha. `--no-restore` exige restore prévio e `--no-build` exige build válido. Rode ambas as configurações antes de considerar uma mudança de código concluída; para tarefa documental pura não é necessário rodar build/testes, apenas validações proporcionais (links, diff, grep). Em máquina com pouca memória use `-m:1`.

### 17.3 Como adicionar testes

- **Engine contratual:** `CCChaos.Engine.Contracts.Tests` ou `Engine.Tests` sem `using CCChaos.Game`; cubra API pública, limites de argumento, determinismo e independência de dispositivo.
- **Game unitário/integração:** `CCChaos.Engine.Tests`; prefira sessões puras (sem `DemoGame`/`DemoScene`) e fixtures reais de mapa/conteúdo em diretório temporário. Use `MapTestData`/auxiliares existentes. Testes de conteúdo usam `ContentValidator`/catálogos.
- **Persistência:** todo sistema com save precisa de: ausência do campo (legado), `null` explícito inválido quando aplicável, round-trip, fixture negativa e migração de versão/revisão de conteúdo. Nunca use save pessoal; `Path.GetTempPath()`/diretório temporário isolado.
- **Arquitetura:** novos projetos/referências exigem atualização consciente dos testes de arquitetura (`SolutionArchitectureTests`, `SampleArchitectureTests`, `EnginePublicApiBoundaryTests`) — a exceção à fronteira é decisão explícita, não conveniência.
- **Nomes e organização:** agrupe por domínio (`Farming*`, `Economy*`, `Commerce*`, `Fishing*`, `Foraging*`, `Shipping*`, `Greenhouse*`, `Resource*`, `Dialogue*`, `DemoHud*` etc.); um teste deve falhar por um motivo claro e não depender de ordem/relógio real/ordem de dicionário.

### 17.4 Smoke gráfico, ciclos e perfis

Execução roteirizada usa save isolado (diretório temporário novo) e nunca `--personal`:

```sh
./play --release -- --frames 180
# ou:
tmp="$(mktemp -d)"
dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory "$tmp"
```

- **`--frames N`:** conta `Draw`; o MonoGame pode executar mais `Update` que `Draw` para recuperar atraso — não é bug por si só. O smoke prova inicialização, carregamento de conteúdo, desenho, encerramento e descarte; **não** prova qualidade visual, áudio nem interação.
- **`--scene-cycles N`:** faz transições de aquecimento e mede N transições verificando cena/texturas/entidades/descarte. Não use os números de FPS/heap como benchmark isolado de frame time.
- **`--profile N`** (`--profile-arena`, `--profile-atmosphere`): aceita 1800–36000 frames; o roteiro determinístico de `--profile` inicia na Fazenda e percorre caminhada/câmera/pausa nas primeiras janelas, reporta média/p95 (nearest-rank)/máximo de intervalo, CPU de update/draw e bytes alocados; `--profile-atmosphere` exercita chuva noturna, queda de árvore, arar, F5/F9 e duas transições (pico observado de 272 partículas). CPU de callback não é GPU; não há contador de GPU; alocação de update pode ocorrer no BFS.
- Execute provas gráficas **sequencialmente** e registre o log inicial e eventuais picos de throttling não comprovados. Compare medições antes/depois com o mesmo cenário/janela.
- Execução bem-sucedida da Fase 33 (31/12/2026): builds Debug/Release 0 erro/0 aviso, 2.083/2.083 testes em Debug e Release, `--validate-content` 0/0 nas duas raízes, smoke `--frames 180` rc=0, `--profile 1800` e `--scene-cycles 2` rc=0 (após `F33-004`), duas execuções Release da amostra no mesmo save rc=0 e 25 testes da amostra.

### 17.5 Diagnóstico em runtime

- **F2:** alterna escala de apresentação inteira/ajustada (`ScalingMode`/`PresentationLayout`).
- **F4:** alterna câmera seguir/livre.
- **F5 / F9:** salva/carrega no armazenamento da execução (slot/sandbox), não necessariamente no save pessoal.
- **F12:** overlay de diagnóstico **se** a preferência “Dicas e diagnósticos” estiver ativada. Essa preferência vem **desligada por padrão** em execução interativa e sandboxes novos; com ela desligada ficam ocultos cabeçalho diagnóstico, legenda de controles, dicas e overlay. Modos roteirizados (`--frames`, `--scene-cycles`, `--profile`) preservam a baseline diagnóstica visível.
- `FrameDiagnostics` mede update/draw; o painel atualiza métricas ~1×/s fora das janelas medidas. Alocações do painel/log/apresentação não entram nos bytes de update/draw. Use o painel para investigar, não como prova de aceite visual.

### 17.6 Validação headless de conteúdo

`CCChaos.Game --validate-content [<raiz>]` executa `ContentValidator.Validate(string contentRoot)`:

- **Raiz explícita** (ex.: `src/CCChaos.Game`): valida a árvore de origem (JSON e PNG autorais).
- **Sem raiz:** valida a saída compilada (ao lado do executável/`Content`).
- **Códigos:** `0` sem erros; `1` erros de validação/conteúdo; `2` uso inválido (por exemplo combinar com `--frames`, `--scene-cycles`, `--profile` ou `--save-directory`). Saída textual determinística, listando erros com caminho/campo.
- **Cobertura:** lê `Data/settings.json`, `props.json`, `player-animation.json`, `dialogue.json` e os mapas de `mapFiles`; reutiliza `TiledMapReader` e a semântica de `MapAssets.Definition.Read`/`FindLinkErrors`; valida spawns, transições, NPCs e props; confronta `dialogueId` com o catálogo; verifica `textureAsset`/`contentAsset` como fonte ou `.xnb`; para PNG de origem confronta o IHDR com quadros/recortes/atlas; valida os catálogos econômicos/de comércio, pesca e forragem (quando presentes) e os limites/estruturas documentados.
- **Limites que você precisa complementar:** não cobre assets fixos referenciados só em código (fonte, alguns áudios), o `.mgcb`, dimensões internas de `.xnb`, formatos além de PNG nem o campo `image` do tileset; glifos/paginação de diálogo e layout real só em runtime; não há integração de CI remota.

### 17.7 O que a qualidade ainda não cobre

Declare explicitamente como `NOT VERIFIED` quando aplicável: ausência de CI remoto; ausência de testes automatizados de pixels/áudio/interação visual; `dotnet test` sem dispositivo gráfico; Windows cross-published não executado em Windows físico; Android sem build/runtime; macOS sem build/teste; aprovação estética/visual e arte final são do proprietário; capturas/input reais do Developer Tools em sessão gráfica real (X11/Wayland no Linux; clique/teclado físico) não verificados manualmente. Um smoke/perfil/captura não comprova visual nem jogabilidade humana.

---

## Capítulo 18: Boas Práticas, Padrões e Armadilhas

### 18.1 Fronteira e ownership

- A Engine nunca referencia `CCChaos.Game` (nem transitivamente); a amostra referencia só Engine + MonoGame; `CCChaos.Engine.Tests` pode referenciar Engine+Game; `Contracts.Tests` só Engine; `Sample.Tests` só Sample+Engine. Exceção exige decisão explícita e atualização conjunta dos testes de arquitetura.
- API pública da Engine é técnica, em `CCChaos.Engine.*`, sem conceitos do jogo; não crie módulo compartilhado (`CCChaos.Gameplay.*`) sem dois consumidores reais e contrato comum demonstrado.
- Classifique mudanças (**KEEP/EXTEND/MOVE/NEW**) e registre por que a Engine mudou — ou por que já bastava. Vários arquivos novos no Game e nenhum na Engine não são erro por si só, mas exigem diagnóstico de ownership; evite duplicar mecanismo genérico (câmera, colisão, input, save, layout de slots).

### 18.2 Dados, validação e limites

- Dados estritos: rejeite campos desconhecidos onde o contrato é fechado, enums como string, IDs vazios/duplicados, referências inexistentes e números fora de faixa já na carga. Invente fixture negativa para cada validação.
- Não mutar definições Tiled/catálogos em runtime; IDs persistentes são os IDs estáveis do jogo, nunca GIDs/índices.
- Respeite limites de save/ledger/estado (1 MiB no save de mundo, 12/24/36 slots, 64 transações, 256 chaves, 7 snapshots, ≤ 32 mapas/pools/entradas etc.). Limites novos precisam de constante nomeada e teste.

### 18.3 Tempo, input e determinismo

- Um único `SimulationClock` para o mundo; não crie segundo relógio. `Draw` não avança simulação. Animação de ferramenta/minijogo usa timeline própria (passo fixo para pesca), não `Draw` nem tempo real.
- Leia input uma vez por update; composição teclado+mouse converge para a mesma ação lógica; entrada física e lógica não devem gerar duas mutações no mesmo update. Ações contextuais respeitam pressed/held/released, release barrier e foco modal.
- Não leia teclado diretamente em gameplay; mapeie em `DemoAction` e use `GameplayInputGate`. Segurar só repete onde a regra explícita permite (ferramenta em alvo multi-golpe, compra no comércio com atraso/repetição definidos).
- Determinismo: `DeterministicRandom` derivado por sistema/dia/ID estável, iteração ordenada, sem `System.Random`/tempo real/ordem de dicionário como contrato; persista sementes/cursors/ofertas.

### 18.4 Transações, persistência e save

- Mutação cruzada = plano + commit + idempotência; inventário, baú, remessa, carteira, comércio e virada diária não podem ter efeito parcial.
- Carteira é única fonte de saldo; ledger é append-only limitado; idempotência persistida; nada de saldo paralelo em UI/DTO.
- Save aditivo/versionado; valide o candidato inteiro antes de substituir sessão/cena; falha preserva estado/arquivo. Teste sempre legado, atual, ausente e negativo. Nunca grave no save pessoal em testes; use diretório temporário e `--personal` nunca em automação.
- Escrita atômica e limite de 1 MiB são contrato do `JsonSaveStore`; não deixe temporário residual nem arquivo parcial. Ainda assim, não há garantia contra queda de energia no meio da gravação (último save pode se perder): não armazene dados sensíveis/criptografia/nuvem sem tarefa específica.

### 18.5 Renderização, UI e custo

- Desenhe e faça hit test com as mesmas transforms/geometria; nunca misture pixels de textura, tiles, mundo, UI e janela. `DepthSortKey` determinístico (pés/ID/parte/sequência); o que é copa de árvore não colide, tronco sim; footprint é contrato do mapa/save, não da silhueta.
- UI modal captura ponteiro/teclado, sem click-through; fechar não dispara ação; pausa apropriada; controles compactos refletem o domínio (não invente abas/ações).
- Evite alocação evitável em `Draw`/caminho estável; caches por revisão invalidados em toda mutação; prefira `Enumerate()` a `GetAll()`; meça com `--profile` antes/depois. Não imponha pooling/threading/renderização alternativa sem benefício medido e autorização.
- `ContentManager` é dono dos assets; empréstimo em cenas não descarta; descarte recursos próprios no Dispose; valide descarte com `--scene-cycles`/capturas.

### 18.6 Armadilhas conhecidas do projeto

| Sintoma/armadilha | Explicação e conduta |
|---|---|
| Mais `Update` que `Draw` | Catch-up do MonoGame; não é erro automático. Meça update/draw separadamente |
| Números de `--scene-cycles` como FPS | Não é benchmark isolado de frame time; use `--profile` e repita isoladamente |
| Layout atrasado após resize/F2 | Investigar geometria/escala e `UiRasterSnap` antes de “corrigir”; há compartilhamento intencional de teclas em binds |
| F12 “sumiu” | Overlay depende da preferência Dicas e diagnósticos (padrão desligado); em modos roteirizados a baseline diagnóstica aparece |
| `--dev-tools` combina com `--personal` | Inválido por desenho; launcher usa sandbox temporário; nunca use `--personal` em testes |
| Execução direta sem `--dev-tools` | `I` não abre painel; não reutilize `I` como ação global |
| Capturas/cenários recusados | Modos de captura/perfil exigem diretório absoluto novo/vazio, save isolado e combinações exclusivas; leia `Program.cs`/uso antes de mudar CLI |
| `--validate-content` “verde” com arte quebrada | Cobertura é parcial (17.6); smoke/validação não substituem revisão visual/áudio |
| Alocação de update em perfil | BFS e caminhos de navegação podem alocar; não prometa zero universal; compare com baseline e estável do draw |
| Muitos arquivos no Game | Revise ownership/diagnóstico; não é prova de erro nem cota de Engine |
| Publicação Windows “pronta” | Cross-publish não prova execução; declare `NOT VERIFIED` |
| Fase/histórico no guia | Guia é técnico; changelog pertence a `PROGRESS.md`, `docs/phases/`, `DECISIONS.md`. “Próximo passo” histórico não autoriza fase |
| Save pessoal/`--personal` em prova | Proibido; use `--save-directory`/`--save-root`/sandbox temporário |
| Arte final/provisória | Não altere arte final sem autorização expressa; pixels provisórios só com autorização e registro `provisional`; geradores bloqueados |

### 18.7 Estilo e manutenção

Siga o estilo do código adjacente (nomes, namespaces existentes, `nullable`, `TreatWarningsAsErrors`). Mudanças mecânicas de pasta preservam namespace/API/comportamento e são separadas de extrações arquiteturais para a Engine. Não reformate arquivos inteiros, não renomeie em massa e não adicione dependências/pacotes sem autorização. Comentários explicam o “porquê”/invariantes, não reproduzem o código. Documentação técnica acompanha o mesmo commit/lote da mudança que a torna verdadeira.

---

## Capítulo 19: Limitações Atuais, Plataformas e Roadmap

### 19.1 Estado atual (01/01/2027)

| Item | Estado |
|---|---|
| Versão em `Directory.Build.props` | **0.3.2** — corresponde à Fase 32 aceita (`9cbd1d9`, tag anotada `phase-32`, publicada no `origin`) |
| Fase 33 | Executada em 31/12/2026 e **aceita/encerrada formalmente em 01/01/2027**, com tag anotada **`phase-33`** publicada no `origin` |
| Próxima fase | **Fase 34 não autorizada.** O bloco antes planejado como Fase 32 (Minas) não foi executado e aguarda decisão de numeração/escopo |
| Produtos | `CCChaos.Engine` (mecanismos), `CCChaos.Game` (demo jogável), `CCChaos.Engine.PortabilitySample` “Lumen Drift” (amostra independente da API pública, não é terceiro jogo) |
| Testes | 2.086/2.086 em Debug e Release no corte final de 01/01/2027 (2.083 da auditoria em 31/12/2026 + 3 da rotina do Vizinho) |
| Arte | Toda arte final é do proprietário; há assets originais/provisórios registrados; aprovação estética `NOT VERIFIED` |
| Licença principal | **The Unlicense** (`SPDX-License-Identifier: Unlicense`) para o material original; exceções de terceiros e DejaVu Sans em [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md); auditoria e pendências em [`PHASE33_LICENSE_REPORT.md`](phases/33/PHASE33_LICENSE_REPORT.md) |
| Distribuição | Publicação local `scripts/publish.sh`; pacotes 0.3.2 em `artifacts/release/0.3.2/` não publicados; sem release público, updater, code signing ou loja |

### 19.2 Limitações técnicas da Engine e do Game

- **Engine:** sem física, ECS, A*, navmesh, streaming de mapas, threading, checksum/criptografia; navegação BFS 4 direções em grade 1×1, sem custo/diagonais/suavização/ocupação entre agentes; sem framework de widgets; `JsonSaveStore` é síncrono; API pública sem promessa de estabilidade até definição de versão estável.
- **Tempo/clima/NPCs:** `SimulationClock`/scheduler são Engine; calendário, sono, colapso, virada diária, clima (`Sunny`, `Rain`, `Wind`, `Storm`, `Snow`) e agenda de NPCs são políticas do Game. Sem festivais/rotina completa/amizade mecânica.
- **Gameplay:** 2 culturas, 9 fertilizantes, 3 aspersores, 8 árvores frutíferas (slots de estufa limitados por colocação), 92 itens econômicos, 19 peixes/19 itens de forragem, 3 NPCs, 10 áreas (Fazenda, Casa, Estufa, 7 mapas ecológicos). Sem co-op/multiplayer, gamepad/toque, crafting utilizável, remessa por NPC, profissões/XP, missões, lendários, mochila > 36 slots, Minas/Andares, festivais, autosave contínuo, nuvem ou criptografia.
- **Conteúdo/validação:** validação headless cobre catálogos/mapas/referências conhecidos, mas não todos os assets fixos, `.mgcb`, `.xnb`, glifos/paginação nem interação visual; sem CI remoto.
- **UI:** menu do jogador tem 4 abas funcionais + Coleções/Peixes e Social informativo; Habilidades, Artesanato, Animais, Poderes e demais coleções são placeholders visuais; sem edição de agenda/teleporte arbitrário no Developer Tools; capturas/input reais do painel em sessão gráfica real `NOT VERIFIED` manualmente.
- **Documentação/testes:** números e evidências são datados; trate-os como baseline a reconfirmar antes de usá-los em novo relatório.

### 19.3 Plataformas

| Plataforma | Situação | Observação |
|---|---|---|
| **Linux x64** | Plataforma efetivamente executada | Builds, testes, `--validate-content`, smoke, perfil, ciclos, publicação local; sessão gráfica/OpenGL necessária para modo gráfico |
| **Windows x64** | Cross-publish local existe; **execução não verificada** | Pacote publicado não prova execução em Windows físico; não afirme compatibilidade sem prova |
| **Android** | Fora do escopo atual | Sem build/runtime; não preparar toolchain sem tarefa |
| **macOS** | Sem build/teste | Não afirmar suporte |

O pacote publicado é autocontido apenas em relação ao .NET (dispensa SDK), mas ainda depende de driver OpenGL/bibliotecas nativas/áudio e permissões do sistema. `./play` requer Bash; publicação requer Bash + Python 3.11+; `scripts/release_package.py verify` valida pacotes locais e `tests/release_pipeline_test.py` cobre o pipeline.

### 19.4 Roadmap e limites de autorização

O Master Development Plan 3.0 é referência histórica/de planejamento; este guia **não** define cronograma, escopo ou release futuros. Candidatos futuros citados em relatórios (sem autorização): concluir ou remover placeholders do menu; ampliar conteúdo/sistemas após decisão do proprietário; melhorar validação headless/CI; verificar Windows físico; resolver pendências de titularidade/empacotamento de licenças e definir o canal de distribuição antes de abrir o repositório. A evolução depende de solicitação explícita do proprietário; a Fase 33 foi aceita e encerrada em 01/01/2027 e a Fase 34 não está autorizada.

### 19.5 O que não prometer

Não afirme: zero alocações/60 FPS universais; paridade completa com Stardew Valley; estabilidade de API ou suporte universal de plataformas; Windows/Android/macOS sem execução comprovada; cobertura completa do Tiled, física/ECS/A*/navmesh/ocupação entre agentes; que todas as abas do menu são funcionais; que `--validate-content` cobre todos os assets ou que smoke comprova visuais/áudio; autosave contínuo/criptografia/nuvem/co-op/updates automáticos. Diferencie sempre **verificado**, **inferido** e **não verificado**.

---

## Capítulo 20: Fluxo de Trabalho Prático de Desenvolvimento

### 20.1 Preparar o ambiente

Com o SDK .NET 10 no `PATH` (ou `DOTNET_ROOT` configurado conforme a seção 2.1):

```sh
dotnet --info          # confira SDK compatível com global.json (baseline 10.0.403)
dotnet tool restore
dotnet restore CCChaos.sln
```

Confirme `git status --short` e `git rev-parse --short HEAD` antes de mexer em qualquer arquivo; preserve alterações não relacionadas e arquivos não rastreados do proprietário. Leia `AGENTS.md`, as seções mais recentes de `docs/PROGRESS.md`, `docs/README.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` (D001–D108) e o relatório da fase pertinente em `docs/phases/N/`. Não trate “próximos passos” antigos como autorização.

### 20.2 Planejar a mudança

1. Descreva o comportamento observável/contrato a alterar e o critério de sucesso (teste, validação, evidência).
2. Localize o código real e classifique a responsabilidade Engine/Game (**KEEP/EXTEND/MOVE/NEW**). Se a mudança é de jogo específico, mantenha a política no Game; se é mecanismo genérico, estenda a Engine com contrato e testes próprios, sem referenciar o Game.
3. Avalie impacto em: save/versão de conteúdo, catálogo/validador, input/UI/foco, transição diária, determinismo, arte/proveniência, documentação (guia, arquitetura, progresso, README se comandos/controles mudarem).
4. Para correção de fidelidade, registre a evidência da regra de referência (Wiki/modding, versão, exceções) e caracterize o comportamento atual antes de mudar.

### 20.3 Criar um jogo/projeto novo sobre a Engine

Use `docs/phases/33/NEW_GAME_GUIDE.md` como roteiro verificado e `CCChaos.Engine.PortabilitySample` como referência de código:

- projeto próprio com `ProjectReference` apenas a `CCChaos.Engine` + MonoGame; saída/conteúdo com IDs e mapas Tiled próprios;
- host `Game` com `SimulationClock`, `PresentationLayout`, câmera, `ContentManager`, renderer e apresentação; sessão pura separada de cena/render para testar sem `GraphicsDevice`;
- save JSON próprio com envelope atômico e limites; carregar/validar antes de publicar;
- testes de comportamento e arquitetura (fecho de `ProjectReference`, nenhum uso de `CCChaos.Game`, conteúdo próprio); build Debug/Release, execução roteirizada curta, duas execuções no mesmo save para provar recarga/descarte.

### 20.4 Adicionar/alterar conteúdo

- **JSON de dados:** criar/editar em `Content/Data/`, garantir cópia para saída, carregar/validar estritamente no catálogo, estender `ContentValidator`/validadores do sistema, adicionar fixtures válidas/negativas e testes de conteúdo. Atualize localização/formatos em pt/en quando houver texto.
- **Mapa Tiled:** editar `.tmj` respeitando o subset do `TiledMapReader`; IDs de objetos/portas/`commerceId`/`shippingBinId` estáveis; validar com `--validate-content`, testes de mapa/transição/colisão/NPC; se a topologia mudar, revisar migração de save/`contentRevision`. Não altere `Terrain.png` legado de fixtures.
- **Asset visual:** seguir `docs/ART_DIRECTION.md` e `docs/ART_PRODUCTION.md`; sem autorização explícita para pixels provisórios, **não** crie substituta; com autorização, preserve contrato de grade/índices/âncoras, alfa binário, registre manifesto `provisional`, proveniência/SHA-256 e valide no pipeline + capturas. Nunca execute geradores bloqueados.
- **Nova cena/área:** mapa + registro em `settings.json`/`MapFiles`/`Text.SceneNames`, spawns, portais/retornos, colisão, NPCs/props, apresentação e testes de transição; a área deve ser alcançável e retornável sem estado órfão.

### 20.5 Adicionar ou corrigir mecânica

1. Implemente o domínio puro primeiro (sessão/estado/DTO de save) com testes unitários, limites e determinação.
2. Conecte entrada/ação (`DemoAction`/`GameplayInputGate`/`TargetResolver`/executor) respeitando prioridade contextual e modais.
3. Integre a transação/virada diária quando aplicável (plano candidato → validação → gravação → publicação; idempotência/retry).
4. Integre apresentação/UI com geometria compartilhada, tooltip/feedback/formatos, sem alocar no caminho estável; se a UI for modal, garanta foco/release barrier.
5. Atualize save/migração/validação de conteúdo; rode testes relevantes e depois a suíte Debug/Release.
6. Atualize documentação: `docs/PROGRESS.md` (objetivo, decisões Engine/Game, mudanças, testes observados, pendências e próximo passo permitido), `docs/ARCHITECTURE.md` (contratos/ownership reais), `docs/GAME_DEVELOPMENT_GUIDE.md` (uso/API), `README.md` (comandos/controles/estado), `docs/README.md`/fase quando aplicável. Registre decisão arquitetural/migração/exceção em `DECISIONS.md` (`Dnnn`) só quando for uma decisão relevante, não por arquivo/lote.

### 20.6 Depurar e verificar

- Build Debug/Release com `-m:1` e `--no-restore`; corrija avisos (tratados como erro).
- Testes completos em Debug e Release (`--solution ... --no-build`); se baseline falhar, isole e documente antes de atribuir à mudança.
- `--validate-content <raiz>` e `--validate-content` (compilado).
- Smoke/perfil/ciclos/capturas com **save isolado** e, em sessão gráfica, sequencialmente (com o SDK no `PATH` ou `DOTNET_ROOT` da seção 2.1):

```sh
tmp="$(mktemp -d)"
dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory "$tmp"
dotnet run --project src/CCChaos.Game --no-build -- --scene-cycles 2 --save-directory "$tmp"
dotnet run --project src/CCChaos.Game --no-build -- --profile 1800 --save-directory "$tmp"
```

- Use o launcher `./play` apenas em sessão interativa; ele cria sandbox temporário, habilita Developer Tools por padrão e nunca usa o save pessoal salvo `--personal`. Em testes, jamais `--personal`.
- Interprete cada evidência pelo que ela prova: build mostra compilação; teste headless, contratos/regras; `--validate-content`, referências/dados; smoke/ciclos, inicialização/transição/descarte; perfil, custo medido naquele cenário; captura, imagem renderizada (não aprovação estética); revisão humana/do proprietário, aceite.

### 20.7 Git, aceite e publicação

- **Commits** só quando a tarefa ou política expressa autorizar; stage apenas caminhos do escopo (`git add <arquivos>`), nunca `git add -A` indiscriminado; não sobrescreva trabalho do usuário nem descarte arquivos não rastreados.
- **Tags `phase-N` anotadas** só após aceite formal do proprietário; não crie tag retroativa nem altere tag aceita. Última tag aceita: `phase-33`, criada em 01/01/2027 e publicada no `origin` junto com `main`; a Fase 34 não está autorizada.
- **Push** nunca sem autorização explícita. Proibido sem autorização: `reset --hard`, `clean`, force-push, rebase destrutivo, reescrita de histórico, remoção massiva.
- **Versão:** altere `Directory.Build.props` só com escopo que autorize bump/release; versão atual 0.3.2 (Fase 32).
- **Publicação local** (quando autorizada e com versão definida):

```sh
./scripts/publish.sh --version <x.y.z> --target both
python3 scripts/release_package.py verify artifacts/release/<x.y.z>/CCChaos-<x.y.z>-linux-x64.tar.gz
```

  O script gera pacotes Linux/Windows x64 locais com `SHA256SUMS` e `release.json`; não há upload/release público automático. Verifique o pacote Linux em execução real; Windows publicado permanece `NOT VERIFIED` até execução em Windows físico.

### 20.8 Checklist de conclusão de lote

- [ ] Mudança dentro do escopo autorizado; nenhuma fase seguinte iniciada.
- [ ] Ownership Engine/Game decidido e documentado; testes de arquitetura verdes.
- [ ] Build Debug/Release sem avisos; testes Debug/Release na baseline esperada; `--validate-content` origem/compilado quando aplicável.
- [ ] Save/migração/validação/determinismo/idempotência cobertos quando aplicável.
- [ ] Smoke/ciclo/perfil/captura executados onde o risco exige, com save isolado; limitações declaradas (`NOT VERIFIED`).
- [ ] Docs atualizados proporcionalmente; links/âncoras válidos; `git diff --check` limpo.
- [ ] Nenhum commit/tag/push/versão alterados sem autorização; `git status` revisado; arquivos não rastreados do usuário preservados.
- [ ] Relatório final em pt-BR: escopo, mudanças, arquivos, testes **realmente executados**, limitações, estado Git e próximo passo permitido.

---

## Apêndice A: Mapa dos Documentos e do Histórico

### A.1 Documentos do repositório

| Documento | Papel | Consultar quando |
|---|---|---|
| `README.md` | Porta de entrada: estado atual, comandos, launcher, CLI, controles, publicação, resumo de sistemas e roteiro manual | Primeiro contato, comandos/controles, estado resumido |
| `AGENTS.md` | Instruções permanentes do projeto (identidade, prioridades, fronteiras, testes, arte, Git) | Antes de qualquer implementação; não editar sem pedido |
| `docs/GAME_DEVELOPMENT_GUIDE.md` | Este guia técnico de desenvolvimento | Fundamentos, APIs, padrões, fluxo de trabalho |
| `docs/ARCHITECTURE.md` | Contratos, ownership, camadas, dependências, snapshot de estado | Antes de mexer em fronteira/arquitetura; verificar snapshot datado |
| `docs/DECISIONS.md` | Decisões arquiteturais, migrações e exceções (`D001`–`D108`) | Justificativa/impacto de contrato existente; nova decisão só se aplicável |
| `docs/PROGRESS.md` | Histórico cronológico datado de rodadas/fases e evidências | Recuperar contexto do que já foi feito; seções antigas são snapshots |
| `docs/README.md` | Mapa/índice documental (fases, operações, guias) | Localizar relatório/planejamento/evidência |
| `docs/phases/N/` | Relatórios, planos, auditorias e capturas de cada fase | Detalhe de escopo/evidência/limitações de uma fase |
| `docs/ART_DIRECTION.md` | Direção visual e regras por material | Antes de criar/alterar arte ou UI visual |
| `docs/ART_PRODUCTION.md` | Política de autoria/provisório, geradores bloqueados, contratos de atlas, manifesto e fluxo | Qualquer asset visual; excertos/estado dos assets |
| `docs/operations/GITHUB_READINESS.md` | Prontidão para publicação do repositório (snapshot histórico, segurança, licenças e notas) | Decisões de abertura/distribuição |
| `scripts/` | `publish.sh`, `release_package.py`, `art/` (bloqueados por política), validações/utilitários | Publicação local e política de arte |
| `tests/` | Projetos xUnit v3 + `tests/release_pipeline_test.py` | Testes e prova de fronteiras/pacote |
| `src/CCChaos.Engine/` | Biblioteca/motor reutilizável | APIs genéricas |
| `src/CCChaos.Game/` | Demo/jogo de referência | Regras e integração do jogo |
| `src/CCChaos.Engine.PortabilitySample/` | “Lumen Drift”, amostra independente | Exemplo verificado de uso público da Engine |

### A.2 Fases, estado e histórico

- **Fase 32 — Revisão estrutural e técnica abrangente:** aceita formalmente em 31/12/2026; commit `9cbd1d9`, tag anotada `phase-32` publicada no `origin`; versão `0.3.2`. Pacotes locais em `artifacts/release/0.3.2/`. Relatórios/evidências em `docs/phases/32/`.
- **Fase 33 — Auditoria da Engine e amostra independente:** executada em 31/12/2026 e **aceita/encerrada formalmente em 01/01/2027**, com tag anotada `phase-33` publicada no `origin` junto com `main`. Entregas: `CCChaos.Engine.PortabilitySample` + 25 testes, 105 testes de contrato Engine-only, auditoria de reuso (`docs/phases/33/ENGINE_REUSE_AUDIT.md`), guia de novo jogo (`docs/phases/33/NEW_GAME_GUIDE.md`), relatório (`docs/phases/33/PHASE33_REPORT.md`), evidências em `docs/phases/33/`, rotina do Vizinho na Fazenda (`winter:1`) e licença **The Unlicense** (`LICENSE`). Corte final: 2.086/2.086 testes (2.083 da auditoria + 3 da rotina).
- **Fases 0–32:** consolidadas em histórico aceito; consulte `docs/PROGRESS.md`, `docs/README.md` e `docs/phases/N/` para detalhes. O bloco originalmente planejado como Fase 32 (Minas) não foi executado e aguarda decisão futura; a numeração/escopo das próximas fases depende do proprietário. **Fase 34 não autorizada.**
- **Histórico não é autorização:** cada seção de `docs/PROGRESS.md` é snapshot do momento em que foi escrita; frases como “sem commit/tag/push”, “não aceita” ou “aguardando revisão” descrevem aquele momento. O estado atual é o topo de `PROGRESS.md`, o snapshot de `ARCHITECTURE.md`, o código/testes na HEAD e o Git real. Datas, contagens e hashes são evidências datadas — reconfirme no repositório antes de citá-los.
- **Decisões:** `D001`–`D108` em `docs/DECISIONS.md`; a Fase 33 não criou novo `Dnnn`. Não gere decisões artificiais por arquivo/lote; use `Dnnn` só para decisão arquitetural relevante, migração ou exceção.

### A.3 Onde registrar cada tipo de informação

| Informação | Local |
|---|---|
| Como usar API/fluxo de desenvolvimento | Este guia |
| Estado atual resumido e comandos | `README.md` (topo/estado) |
| Contrato/ownership/dependências | `docs/ARCHITECTURE.md` |
| Decisão arquitetural/migração/exceção | `docs/DECISIONS.md` (`Dnnn`) |
| Execução de lote/fase, testes observados, pendências | `docs/PROGRESS.md` + `docs/phases/N/` |
| Evidência de aceite/tag/versão | Git + `docs/PROGRESS.md`/relatório da fase |
| Autoria/proveniência/licença de arte | `docs/ART_PRODUCTION.md`, `Content/Manifests/assets.json` |
| Política de geradores de arte | `scripts/art/art_policy.py` e `ART_PRODUCTION.md` |
| Regras permanentes para agentes | `AGENTS.md` |

---

*Fim do guia. Para o histórico detalhado de fases, evidências e decisões, consulte os documentos apontados no Apêndice A.*
