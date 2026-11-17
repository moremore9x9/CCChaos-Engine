# Arquitetura

## Estado e máquina de referência

Levantamento de 01/11/2026. Plano aprovado pelo proprietário na mesma data, incluindo dependências, referência de compilação MonoGame na engine e VS Code Microsoft nativo ao lado do Flatpak. Valores observados por comandos locais. As restrições iniciais de acesso foram removidas; o runtime gráfico e o pipeline foram exercitados nas fases seguintes.

| Item | Evidência |
|---|---|
| CPU | Intel Core i5-3330, 4 núcleos e 4 threads, nominal 3,00 GHz |
| RAM utilizável | `MemTotal: 3894628 kB`, aproximadamente 3,71 GiB; capacidade física nominal não confirmada |
| Swap | aproximadamente 8,2 GiB |
| GPU enumerada | Intel integrada Ivy Bridge, PCI `8086:0152`; nome do lspci: Xeon E3-1200 v2/3rd Gen Core Graphics Controller |
| Driver | kernel `i915`; pacote Mesa `1:26.1.1-2`, libglvnd `1.7.0-3` |
| Sistema | Manjaro Linux rolling x86_64; kernel `6.18.49-1-MANJARO`; glibc `2.43+r22+g8362e8ce10b2-2` |
| Sessão | `XDG_SESSION_TYPE=wayland`, `WAYLAND_DISPLAY=wayland-0`, `DISPLAY=:0` |
| OpenGL | acesso liberado: Intel HD Graphics 2500, aceleração direta, OpenGL core/compatibility 4.2 e GLES 3.0, Mesa 26.1.1 |
| .NET | SDK oficial 10.0.403, MSBuild 18.9.15, runtime 10.0.14; instalado em `~/.local/share/ccchaos/dotnet` e executado com sucesso |
| MonoGame instalado | templates e ferramentas 3.8.6; pipeline clássico e carregamento de PNG/SpriteFont validados em `net10.0` |
| MonoGame aprovado para adoção | 3.8.6 estável, anúncio oficial em 26/10/2026; pacotes NuGet datados de 08/10/2026 |
| Editor | Microsoft VS Code nativo 1.144.0 em `~/.local/opt/ccchaos-vscode`; C# Dev Kit 3.40.215, C# 2.160.4; Flatpak 1.139.1 preservado |
| Git | 2.55.0; repositório inicializado após liberação de acesso, commit inicial `5665135`; nenhum remote configurado |

Na primeira inspeção, restrições de acesso permitiam apenas llvmpipe; após a liberação, o renderer Intel acelerado foi confirmado. `glxinfo` consulta o caminho GLX/XWayland da sessão Wayland; na Fase 2, a janela da demo também foi encontrada por `xprop` e capturada por `import`, confirmando acesso X11/XWayland nessa execução. O pacote Manjaro SDK 10.0.111/runtime 10.0.11 instalado pelo proprietário falha por exigir GLIBC_2.44 no host com glibc 2.43. A distribuição oficial isolada preserva o sistema e funciona. A Fase 9 mede os cenários reais desta demo; não extrapola para mundos maiores ou outras máquinas.

## Estrutura aprovada

```text
CCChaos.sln
global.json
Directory.Build.props
.editorconfig
.gitignore
.config/dotnet-tools.json
.vscode/                  configuração de build, execução e debug
src/CCChaos.Engine/        class library SDK-style; referência: template mglib
src/CCChaos.Game/          executável DesktopGL, Content/ e Data/
tests/CCChaos.Engine.Tests/
docs/                     ARCHITECTURE.md, DECISIONS.md, PROGRESS.md e GAME_DEVELOPMENT_GUIDE.md
README.md
```

Os três projetos foram criados na Fase 1. `Game → Engine` e `Tests → Engine`; a engine nunca referencia o jogo. O executável cria `Game`, configura o backend e conecta os sistemas da engine. O jogo consome apenas API pública. Não criar pastas de subsistemas antes de sua fase.

Os [guias oficiais de plataformas](https://docs.monogame.net/articles/getting_started/platforms.html) recomendam class libraries para compartilhar código (`mglib`); Android tem pacote e executável próprios (`mgandroid`). **Escolha aprovada:** class library, compartilhando fontes e APIs, sem prometer uma única DLL para todos os backends. Quando Android entrar no escopo, compilar os mesmos fontes contra seu pacote MonoGame e validar em seu próprio projeto de plataforma. Não adicionar Android nem um Shared Project agora.

A biblioteca usa tipos MonoGame e precisa de uma referência para compilação. O proprietário aprovou a referência de compilação ao pacote DesktopGL no projeto da engine desktop, como exceção limitada à regra de backend somente no `.csproj` do jogo; seleção de runtime, inicialização e código específico continuam no executável. Não assumir que `PrivateAssets` transforma uma assembly DesktopGL em portátil. O template `mglib` 3.8.6 inspecionado usa `net9.0` e `MonoGame.Framework.Native` com `PrivateAssets=All`; para a engine desktop será usado o pacote DesktopGL aprovado e `net10.0`.

## Renderização e tempo

Defaults aprovados: mundo em pixels; tiles 16×16; resolução interna 480×270; janela inicial 960×540; UI na resolução interna, em passe sem câmera. O fato de 270 não ser múltiplo de 16 é permitido: a borda mostra tiles parciais, considerados no culling.

Na Fase 2, um `RenderTarget2D` fixa a resolução interna. Compor com `PointClamp`, escala inteira e letterboxing; um modo `fit` opcional permite escala fracionária com pixels de larguras desiguais. Impor área cliente mínima de 480×270 no desktop; se o display não comportar esse mínimo, solicitar uma decisão sobre resolução/modo. Câmera mantém posição contínua e usa posição arredondada somente ao desenhar. Nomear coordenadas world, camera e screen explicitamente; conversões consideram barras e escala. Ao minimizar, não criar targets com dimensão zero.

Usar o fixed timestep do MonoGame a 60 updates/s e VSync configurável, habilitado inicialmente. Contar UPS e FPS separadamente usando tempo real monotônico. Não adicionar interpolação ou loop próprio sem evidência em telas de maior refresh rate.

Desde a Fase 1, overlay alternável com FPS, UPS, tempos de update/draw, intervalo entre frames, coletas de GC e bytes alocados no thread do jogo. Manter amostras numéricas sem coleções temporárias e atualizar texto fora do trecho medido. CPU de `Draw` não é tempo de GPU; alocações desse thread não representam todos os threads. Aquecer antes de avaliar estado estável e informar separadamente o custo dos diagnósticos.

## Recursos e fronteiras de plataforma

| Recurso | Criação e descarte propostos |
|---|---|
| `Game` e `GraphicsDeviceManager` | startup do jogo; encerramento pelo ciclo de vida do MonoGame, sem segundo dono do device |
| `SpriteBatch`, targets e texturas procedurais | componente de renderização que os criou; descarte explícito uma única vez |
| Texturas, fontes e áudio via pipeline | `Game.Content`; reutilizar esse `ContentManager`, que possui e descarrega os assets |
| JSON e dados de jogo | jogo possui definições; engine oferece leitores/validação somente quando necessários |
| Cenas | gerenciador mantém a cena ativa; sair da cena libera recursos próprios, não assets emprestados |

Código de backend e chamadas específicas de OS ficam no startup e configuração da plataforma, ressalvada a referência de compilação aprovada acima. Não expor SDL, GL ou Vulkan pela API da engine.

Seams Android: métricas do display na Fase 2, fonte de input na Fase 3, localização do storage na Fase 8. Cada uma nasce fina, sem uma camada genérica de serviços. Assets compilados pertencem ao target; dados JSON exigirão acesso compatível com assets empacotados Android, sem supor caminhos graváveis ou diretório de trabalho. A forma de empacotamento será verificada quando essa plataforma entrar no escopo.

## Conteúdo, mapas e extensão

Pipeline clássico `.mgcb` + `MonoGame.Content.Builder.Task` + manifesto local, versões explícitas. JSON UTF-8 em `Data/`, copiado para a saída e carregado via `System.Text.Json`. Textos do jogador ficam nesses dados. Sem shaders próprios, compiladores adicionais ou wrapper duplicando `ContentManager`.

Subset inicial de Tiled: mapas finitos `orthogonal`, `right-down`, layers de tiles com array numérico de GIDs, tilesets atlas embutidos, propriedades tipadas de tile (`solid: bool`) e object layers com pontos/retângulos sem rotação. Pontos/retângulos identificam spawn e gatilhos; propriedades de gatilho descrevem destino/entrada sem lógica de gênero. Respeitar GID 0 e `firstgid`. Rejeitar explicitamente flags de transformação até implementá-las; nunca tratá-las como IDs. Sem base64, compressão, mapas infinitos, grupos, imagens por tile, polígonos ou templates externos inicialmente. Base: [formato JSON oficial do Tiled](https://doc.mapeditor.org/en/stable/reference/json-map-format/).

Extensibilidade será demonstrada por uma cena e comportamento definidos no projeto do jogo usando a API pública, sem alterar a engine. Introduzir somente o contrato de cena necessário na Fase 3; não registrar tipos por reflection nem criar um framework de plugins.

## Validação e primeiro protótipo

- Antes do bootstrap: template descartável em `/tmp`, `net10.0`, PNG e fonte realmente processados e carregados; fechar a compatibilidade local.
- Fase 1: restore, build Debug/Release sem warnings, testes de lógica determinística existente, smoke `--frames 120`, janela e diagnósticos. Não criar teste vazio só para ter contagem.
- Fase 2: testes de escala, viewport e coordenadas; revisão visual de grade 1 px, barras, resize e câmera.
- Primeiro protótipo controlável na Fase 3: personagem provisório geométrico, movimento normalizado, duas cenas; repetir transições e observar memória/recursos depois do aquecimento. Animação chega na Fase 4, mapa e colisão na Fase 5.
- Testes xUnit nunca instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`. Integração gráfica roda separadamente; validação visual fica com o proprietário.
- Host remoto/CI não identificado. Na Fase 1, propor CI Linux/Windows se existir hospedagem adequada; não criar workflow presumindo GitHub. Publicação Windows não prova execução Windows.

## Renderização preservada da Fase 2

A engine mantém `WindowSettings`, os tipos numéricos de `Diagnostics/` e os tipos de renderização em `Rendering/`; a Fase 3 acrescenta `Input/` e `Scenes/`. `FrameDiagnostics` recebe durações, bytes e intervalo real do chamador, sem relógio próprio ou gráficos. O jogo aplica opções, mede callbacks e fornece comandos de desenho pela API pública. O startup localiza JSON e assets a partir de `AppContext.BaseDirectory`.

`SpriteRenderer` possui um `RenderTarget2D` fixo, um `SpriteBatch` e um pixel branco. O device, fontes e texturas recebidas são emprestados. `BeginFrame` prepara o target; passes de mundo devem seguir `Background → World → Foreground`, podendo omitir camadas, e cada passe usa `Deferred` para preservar a ordem de chamadas. `BeginUi` desenha depois do mundo, sem a câmera. `EndFrame` restaura o backbuffer, limpa as barras e compõe o target com `PointClamp` e blend opaco. O renderer rejeita sequências inválidas e troca de escala dentro de um frame.

A seam de display é o valor `DisplayMetrics`, com dimensões físicas do backbuffer fornecidas pelo host a cada frame. `PresentationLayout` calcula a área centralizada e converte backbuffer↔interno sem gráficos; `TryWindowToInternal` também ajusta posições da área cliente ao tamanho do backbuffer e rejeita letterboxing. `MouseInputSource` lê coordenadas da janela, e `Camera2D.InternalToWorld` usa o mesmo `DrawPosition` arredondado aplicado no desenho.

O host desktop lê métricas do `GraphicsDevice`, impõe o mínimo da janela em `ClientSizeChanged` com proteção contra reentrada e não tenta criar targets zero. A mudança do tamanho da janela não muda o tamanho interno. Em `DeviceReset`, o renderer marca recursos para recriação no próximo frame válido; novos recursos são construídos com limpeza em caso de falha antes de substituir os antigos. `Dispose` remove a inscrição do evento e é idempotente. Para uma nova resolução interna, criar um renderer novo entre frames.

`Game.Content` carrega e descarta a SpriteFont. `DemoGame` possui o renderer e o gerenciador de cenas; cada `DemoScene` possui sua textura procedural de teste e a recria após reset. O `GraphicsDeviceManager` é descartado pelo `Game`, conforme fonte MonoGame v3.8.6. Nenhum asset de `Content` é descartado separadamente, e o README com os avisos da fonte acompanha a saída. A fonte usa tamanho 8 para a UI interna; o arquivo TTF e sua cobertura permanecem iguais.

O padrão procedural e a definição das ações pertencem ao jogo. A grade usa somente a faixa visível e bordas parciais; não é um sistema de tile maps. Nenhuma câmera, cena, input ou asset tem serviço global. Input por ações e cenas foram introduzidos na Fase 3; animação foi acrescentada na Fase 4, mapas e colisão na Fase 5.

Os limites das medições da Fase 1 permanecem: bytes/CPU dos trechos de update/draw não incluem formatação, log, espera, apresentação ou outros threads; o intervalo real inclui esses custos. GC é do processo. Resultados da Fase 2: 34 testes determinísticos, builds Debug/Release sem warnings, smoke de 180 draws e preview Release de 360 draws com saída 0. A prova gráfica separada completou 90 draws, dois resets e seis leituras de pixels, incluindo UI independente, camadas, câmera e letterboxing, além de descarte/recriação do renderer e display sem área. A Fase 2 foi posteriormente aceita pelo proprietário, com tag `phase-2`.

## Input e cenas — Fase 3

`ActionInput<TAction>` mantém arrays de estado atual/anterior por enum do jogo, com índices preparados na construção. A fonte `IInputSource<TAction>` é emprestada, capturada uma vez por update e retorna ações digitais mantidas. `KeyboardInputSource<TAction>` copia os bindings e agrega teclas por ação. Desde a Fase 12, `CompositeInputSource<TAction>` combina teclado e mouse antes do único rastreador de bordas; `SuppressUntilAllReleased` evita ações residuais após ativação e resize. Gamepad/touch poderão fornecer as mesmas ações digitais por outra implementação, sem levar códigos de dispositivos à lógica de movimento. Eixos analógicos e gestos não foram antecipados.

`IScene` define Enter, Exit, Update, Draw e Dispose, sem depender de gráficos. `SceneManager` possui a cena ativa e uma pendente; aceita propriedade apenas em pedidos válidos e aplica a troca no início de Update. Ordem: Exit/Dispose da anterior, Enter da nova, Update da ativa; Draw usa a cena ativa após os updates. Pedidos feitos dentro de callbacks aguardam o update seguinte. Chamadas reentrantes são rejeitadas. Se Enter falha, a candidata é descartada e a anterior já foi encerrada; não há rollback implícito ou recarregamento em background. O chamador pode tratar a falha ou encerrar com diagnóstico.

O host executa captura de input, ações globais e update do gerenciador, nessa ordem. No draw: BeginFrame, Draw da cena com passes de mundo, UI global e EndFrame. `DemoScene` implementa a interface no projeto do jogo e recebe explicitamente device, renderer, configuração, input e contadores de sua sessão. Ela possui uma textura e inscrição em DeviceReset; Exit remove a inscrição e Dispose libera a textura. Na Fase 3, o personagem foi posição transitória e retângulo desenhado, sem base Entity ou ECS; na Fase 4, essa posição passa a desenhar um frame de spritesheet. Movimento e câmera livre/follow são regras da demo.

A prova `--scene-cycles` alterna cenas pelo mesmo caminho de Tab. Os contadores são de ativação e texturas de cena, não um inventário global do device. Amostras de heap usam GC completo somente nesse modo; RSS é do processo inteiro e pode variar por caches/driver. O smoke normal confirmou zero bytes nos trechos medidos após aquecimento. A sequência de 1000 transições medidas estabilizou o heap nas últimas três amostras e terminou com contadores zero. Testes determinísticos incluem 10000 trocas com cenas falsas e caminhos de falha. O proprietário confirmou o controle do personagem e as transições; Fase 3 concluída em `phase-3`.

## Assets e animação — Fase 4

`Rendering/SpriteSheet` contém apenas geometria regular validada, sem Texture2D. Usa tamanhos, margem uniforme e espaçamento; índices em ordem de linhas retornam retângulos exatos. `Animation/AnimationClip` copia índices não negativos e guarda duração uniforme/loop; não conhece textura, direção ou JSON. `AnimationPlayer` guarda tempo por instância, troca/reinicia clips e mantém o último frame em animações concluídas sem loop. O avanço aritmético não depende da quantidade de frames atravessados e não aloca por update.

O jogo carrega `Data/player-animation.json` com System.Text.Json em LoadContent e valida a geometria contra a textura compilada. `PlayerAssets` agrupa o atlas e clips compartilhados; não é um asset manager e não possui IDisposable. O único dono do spritesheet é `Game.Content`, também dono da fonte. Cada `DemoScene` recebe esse grupo e cria somente seu estado de animação; sua textura procedural e inscrição de reset preservam o ciclo da Fase 3. Não descarregar Content durante uma troca de cena, pois as referências são compartilhadas por toda a sessão. Game descarta Content ao encerrar, depois das cenas e renderer.

A demo usa frames 16×16 com borda extrudada de 1 pixel, margem 1 e espaçamento 2 em uma imagem 54×72. Processamento mantém dimensões/formato Color, sem mipmaps e com alpha premultiplicado. Recortes excluem bordas; PointClamp e posição de draw inteira evitam amostrar células vizinhas. Isso não promete filtragem linear segura, rotação, atlas irregular ou zoom arbitrário. Pixel art pode ter pixels desiguais no modo fit já documentado.

Idle, caminhada e orientação ficam no jogo: quatro direções, prioridade vertical na diagonal, idle na última orientação ao parar/usar câmera livre. Configuração de frames/duração é dado; regras de movimento continuam código da demo. Não há sistema de entidades ou eventos de animação antecipado. Builds/testes não exigem Python nem ferramenta adicional: o PNG original está versionado, e o JSON é copiado sem passar pelo MGCB.

## Mapas, colisão e áreas — Fase 5

`Maps/` separa definições imutáveis (`TileMap`, `TileSet`, `TileLayer`, `MapObject`), leitura (`TiledMapReader`) e desenho (`TileMapRenderer`). O leitor usa JsonDocument sem gerar classes para todo o schema Tiled. Valida campos reconhecidos, GIDs, geometria, referências e tipos antes de criar o mapa; clona valores de propriedades e deixa o stream do chamador aberto. Load(path) possui seu FileStream. Falhas esperadas retornam InvalidDataException com origem e contexto. Duplicatas e campos desconhecidos são rejeitados, evitando ignorar silenciosamente recursos de versões futuras. Nomes/campos editoriais reconhecidos incluem IDs incrementais, version/tiledversion, class, locked, configurações de edição/terreno e transformações permitidas no editor; nenhum deles aplica transformação em um GID.

O subset aprovado ganhou regras concretas: layers sem offsets, parallax igual a 1, blend normal e opacity entre 0 e 1; grupos e tint não são suportados. Tilesets embutidos usam células completas, dimensões iguais às do mapa, firstgid inicial 1 e faixas não sobrepostas; zero é vazio. As quatro flags superiores de GID são rejeitadas. image identifica o arquivo para o editor, sem I/O gráfico na engine. Propriedades primitivas string/bool/int/float ficam disponíveis como JsonElement somente leitura. solid deve ser bool. Objetos são pontos ou retângulos de área positiva, sem rotação/template/shape especial; type aceita também a grafia class usada por exportações antigas.

TileMap pré-calcula uma grade booleana com a união dos tiles sólidos de todas as camadas. Ocultar uma camada não remove sua colisão. Consultas ao exterior retornam sólido. A classe não possui texturas e não guarda posição do jogador. TileMapRenderer recebe referências emprestadas a texturas na ordem dos tilesets e valida as dimensões do atlas. GetVisibleTileBounds calcula a faixa visível sem gráficos; DrawLayer usa essa faixa, pula GID zero/camadas ocultas e preserva a ordem do arquivo dentro do grupo lógico. O chamador mantém os passes Background → World → Foreground e pode desenhar personagens entre eles. O retorno informa tiles desenhados para conferência de culling.

`Collision/TileCollision` consulta AABBs com contato de bordas permitido e varre a grade por eixo, X antes de Y. O custo depende das células atravessadas e da extensão transversal do corpo, sem varrer o mapa inteiro. Não há substeps fixos, coleções temporárias ou física de entidades. Displacements e áreas devem ser finitos, tamanho positivo e posição inicial livre para Move. Resultados são convertidos para float sem avançar além do ponto calculado; isso evita que dimensões fracionárias penetrem numa parede por arredondamento. Posição e tamanho são pixels, canto superior esquerdo; a demo usa o frame inteiro como AABB. Sprite e câmera usam o mesmo arredondamento de metades no draw.

`MapAssets` pertence ao jogo e combina mapa, renderer emprestando Content e dados de spawn/transição. O host lê os dois arquivos configurados uma vez, carrega/reutiliza Terrain pelo Game.Content e valida as ligações antes da primeira cena. A ordem de mapFiles corresponde a sceneNames; tileSize permanece a expectativa configurada, verificada contra os metadados obrigatórios do Tiled. Não há hot reload ou descarregamento de mapa por área nesta demo pequena. As definições vivem na sessão; somente cenas, animações e marcadores próprios são recriados nas trocas. Não há segundo ContentManager.

mapId identifica a área; spawn é ponto nomeado, e transition é retângulo com targetMap/targetSpawn. A interpretação é do jogo e deixa outros tipos de objeto disponíveis para conteúdo futuro sem mudar a engine. A demo ignora objetos invisíveis, valida posições e impede spawns sobre portais para evitar retorno imediato. Uma interseção pede uma troca de área, aplicada pelo host no próximo Update usando SceneManager; Tab/scene-cycles cancela um pedido de portal pendente antes de pedir a troca manual. Não são criadas duas cenas pendentes. A fonte opcional de input do host é emprestada e permite prova gráfica determinística sem simular teclado no desktop; usa a interface da Fase 3, sem nova abstração de input.

Terrain.png, Courtyard.tmj e Room.tmj são originais. Os mapas possuem 96×64 tiles, chão, obstáculos, foreground e objetos de entrada/portal. O padrão de linhas e os marcadores anteriores continuam disponíveis. Dados .tmj são copiados fora do pipeline; PNG vira XNB pelo MGCB. Tiled não está instalado nesta máquina: a conformidade foi verificada contra o formato oficial e o leitor/testes, sem alegar execução do editor. Empacotamento Android de JSON/Content continua a validar na plataforma, e Windows ainda não foi executado.

## Entidades e interação — Fase 6

`Entities/` contém quatro tipos sem recursos gráficos: Entity, EntityState, EntityCollection e InteractionQuery. Entity é selada e contém identidade/transform, sem herança de personagem, callback de jogo ou colisão implícita. Size é definição imutável, Position finita pode mudar e IsActive depende do registro. A coleção combina lista em ordem de inserção com busca por ID ordinal; aceita propriedade do registro somente se Add termina, rejeita instância já registrada/ID repetido e desativa em Remove/Clear. Sua lista pública é somente leitura. Não implementa IDisposable, porque não possui assets; a cena controla suas fronteiras de ativação.

EntityState é um record imutável com Id/X/Y, sem Vector2 serializado por campos, tamanho, owner, animação ou textura. CaptureState só cria snapshot quando solicitado; RestoreState valida identidade e mantém registro/tamanho. O DTO tem round-trip JSON camelCase testado. O jogo pode combinar esse estado com dados próprios sem alterar a engine. Não introduzir formato/versionamento de save na Fase 6; isso continua para a Fase 8.

InteractionQuery trabalha com candidatas escolhidas pelo jogo, ativas na mesma coleção e diferentes do ator. Usa distância quadrática entre bordas de AABBs, limite inclusivo e desempate por ID ordinal; não aloca por consulta nem faz sorting/coleções temporárias. Direção, linha de visão e regras de gênero não fazem parte da consulta. Quem recebe E/Enter é uma escolha do jogo; a demo faz chamada direta a DemoNpc.Interact, sem event bus ou serviço global.

No jogo, DemoCharacter compõe Entity e AnimationPlayer emprestando PlayerAssets; DemoNpc adiciona patrulha com navegação BFS, reação de proximidade e resposta. Não há Entity base class para tipos do jogo nem ECS. MapAssets interpreta pontos npc com entityId explícito, responseText e parâmetros numéricos de patrulha. Valida ID único em todas as áreas, ID player reservado, corredor livre de tiles sólidos e origem/distância alinhadas à grade. Player usa player em qualquer área, NPCs usam os IDs dos dados, independentes de índice/ordem/nome visual.

Scene.Enter registra jogador e NPCs; Exit limpa a coleção e seleção/resposta, removendo todos os registros e eventos próprios. SceneResourceCounts inclui entidades ativas, não todos os objetos gerenciados existentes; scene-cycles confere a quantidade esperada a partir dos dados. Snapshot do NPC inclui EntityState e contador de interações; Restore valida posição livre/ID e reinicia animação, orientação, rota de navegação e temporizador. Não transfere assets nem ativa entidades. Não há persistência automática entre cenas: a política da Fase 5 permanece, preparando apenas captura/restauração para a Fase 8.

Update executa jogador e NPCs em ordem do mapa, seleciona o alvo mais próximo e trata a borda pressed da ação Interact; câmera livre desabilita a interação. Desde a Fase 14, NPC de 1×1 tile patrulha entre a origem e patrolDistance usando BFS determinística em quatro direções sobre a fonte de colisão, com no máximo um segmento cardinal por update, parando perto do jogador ou durante a resposta. A rota é validada antes de cada movimento e invalidada após P/X. Orientação de repouso usa eixo predominante; o movimento diagonal do jogador mantém prioridade vertical das fases anteriores. A resposta dura interactionResponseSeconds e sua mensagem vem de responseText no mapa. A barra de dicas usa a UI e a fonte existentes; não há caixa de diálogo, foco/modalidade ou texto embutido no código.

Render mantém array separado de personagens, ordenado por Y dos pés e ID, com comparação estática; update não muda de ordem. NPCs têm tint/contorno transitórios, sem textura própria. EntityCollection, consulta, animação e draw mantêm caminhos sem alocação observados no smoke. A navegação em grade existe para NPCs de 1×1 tile (Fase 14) e aloca arrays transitórios ao planejar; não há navmesh, A*, colisão entre entidades, detecção de visibilidade para interação, pooling ou threading adicionados. Todos os assets/licenças anteriores foram preservados.

## UI, layout e foco — Fase 7

`UI/TextWrapper` recebe texto, largura e uma função de medida completa; não conhece SpriteFont ou gráficos. Retorna linhas somente leitura, preserva CR/LF normalizado/parágrafos, reduz espaços entre palavras e divide palavras longas por elementos Unicode de StringInfo. Não soma larguras de caracteres: a fonte pode ter kerning/bearings. Medidas precisam ser finitas/não negativas; se um elemento inteiro não cabe, falha explicitamente. É trabalho de layout, com alocações permitidas fora do loop estável. Testes incluem acentos, combining marks, emoji unido e medidas não aditivas.

`UI/DialogueSession` copia páginas validadas em Open, rejeita substituir conversa aberta, avança em ordem e fecha na última confirmação; Close é idempotente e libera referências. Não contém NPC, input, fonte ou conteúdo. `Input/GameplayInputGate` usa somente dois booleanos por update: foco modal no início e presença de alguma ação de gameplay mantida. Bloqueia durante o modal e até o update posterior à liberação de todas as ações. Assim, o fechamento não passa a mesma tecla para o gameplay. Não foi criado focus manager, stack de telas ou hierarquia de controles.

No jogo, DialogueCatalog lê Data/dialogue.json com System.Text.Json estrito, normaliza NFC, valida IDs, cobertura de fonte e falas, e prepara páginas com largura/altura efetivas de SpriteFont.MeasureString. O fluxo de texto é preservado em ordem; cada fala pode gerar várias páginas, sem truncamento. DemoDialogue calcula a geometria na resolução interna, valida speaker/indicadores/controles e usa o renderer/fonte existentes. O corpo é cacheado no carregamento; indicador e posição são calculados ao abrir/avançar. Draw reutiliza strings/geometria, sem medir ou alocar por frame. O layout não muda ao redimensionar a janela, pois o target interno permanece fixo.

NPCs referenciam dialogueId; o host valida todas as referências antes da primeira cena. TryOpenDialogue rejeita quando já há conversa, portal pendente ou diagnóstico de scene-cycles. Ao aceitar, a cena mantém a interação/contador e resposta breve da Fase 6, mas o diálogo passa a capturar o input. F2/F12 são globais; os demais comandos do mundo ficam atrás da barreira. A conversa processa Cancel (ação Exit) antes de AdvanceDialogue. A abertura ocorre depois desse roteamento, de modo que E/Enter não avança a página inicial no mesmo frame.

O host pula SceneManager.Update durante a conversa e a barreira de liberação, pausando movimento, NPCs, animações, câmera, portais e temporizadores. Captura de input, draw, diagnósticos e eventos da janela continuam. O frame que encerra/cancela ainda pertence à UI; o próximo não retoma enquanto houver ação mantida. A barra de dicas informa que é preciso soltar as teclas enquanto a barreira está ativa. Soltar todas as ações limpa a barreira, e o update seguinte pode receber novos comandos. Esc fora desse contexto volta a encerrar o jogo. A caixa é desenhada por último no passe UI, sobre o mundo/overlay; a barra de dicas fica oculta enquanto modal e retorna ao fechar. A duração de três segundos da barra de dicas continua em tempo de gameplay.

Não há novo asset nem recurso nativo da caixa: fundo/borda usam o pixel do SpriteRenderer, e SpriteFont pertence a Game.Content. Catálogo/páginas/sessão são dados gerenciados possuídos pelo host; Dispose fecha o diálogo antes de descartar cenas, renderer e Content. Não há conversa/foco em snapshots ou referências ao NPC dentro da sessão. O comportamento dos NPCs, fala e política modal permanecem no jogo, com somente texto/sessão/barreira reutilizáveis na engine. A fonte Latin-1 limita este conteúdo; fallback silencioso é rejeitado para o diálogo. Escolhas, pointer/touch, typewriter, widgets e save da UI não foram antecipados.

## Áudio e persistência — Fase 8

A engine acrescenta `Audio/AudioChannel`: possui uma SoundEffectInstance criada de um SoundEffect emprestado. Configura loop antes do play; Play reinicia o canal, Pause/Resume dependem do estado e Volume rejeita valores não finitos/fora de 0–1. Dispose idempotente libera a instância, mantendo o clip sob propriedade do chamador/Content. Não cria vozes ocultas, mixer global ou gerenciador de assets.

DemoAudio possui exatamente dois canais durante a sessão: música curta em loop e efeito sem sobreposição, ambos carregados pelo Game.Content/MGCB existente. O host descarta os canais antes de renderer/Content, inclusive quando o descarte de cenas falha. Ajustes são dados imutáveis cacheados; F6/F7/F8 recalculam texto apenas em mudanças. O primeiro play espera o update ativo após aplicar os ajustes salvos, evitando som antes de restaurar mute. A música pausa ao perder foco, o efeito para e a música retoma ao recuperar foco. Sem dispositivo, somente NoAudioHardwareException (inclusive encapsulada pelo carregamento) seleciona modo silencioso; outros erros continuam explícitos. Música longa com streaming não foi necessária para oito segundos de PCM.

`Persistence/IStorageLocation` fornece somente um diretório absoluto. O host desktop o resolve por LocalApplicationData/CCChaos/Demo ou override absoluto --save-directory; a engine nunca decide paths do sistema. Android poderá fornecer FilesDir por implementação própria, sem reaproveitar path desktop. Permissão de escrita/empacotamento Android ainda precisam de teste na plataforma. O diretório de saves é independente dos dados JSON somente leitura copiados ao output.

`JsonSaveStore<T>` possui seus streams e temporário, sem conhecer entidades ou regras do jogo. Envelope camelCase version/data, versão positiva escolhida pelo chamador, schema estrito, propriedades duplicadas rejeitadas e limite configurável (1 MiB padrão). Load reconhece versão antes de desserializar payload, retorna Loaded/Missing/Invalid/UnsupportedVersion/IoError, sem criar diretórios nem alterar bytes. Save serializa em CreateNew no mesmo diretório, fecha após Flush(true) e usa File.Move(overwrite:true); preserva o slot antes da publicação e limpa apenas seu próprio temporário. Pressupõe um escritor no filesystem local. Renomeação atômica não garante persistência do diretório após perda de energia; sem file lock entre processos, backup, migração ou coleta de órfãos.

DemoSaveData define versão 1 do jogo, guardando somente área ativa, EntityState do jogador, snapshots ID/posição/contador dos NPCs e ajustes de áudio. Valida conjunto exato/único de NPCs conhecidos, área existente, corpos livres dentro da grade, jogador fora de portal, contador não negativo e volumes finitos. A validação completa antecede troca de cena/áudio; erros preservam sessão e arquivo. Carregar cria a cena com o snapshot antes de Enter e omite seu primeiro Update, evitando modificar imediatamente a posição por input já mantido. Câmera é posicionada para o jogador restaurado; animação, modal e patrulha reiniciam. Contador satura para permitir interações após carregar Int32.MaxValue.

F9 válido tem prioridade sobre Tab/portal. F5 captura após update e apenas sem portal/conversa pendente; ambos passam pela barreira de foco/liberação. Startup carrega o slot ou usa sessão padrão com aviso em erro, e sair não grava. A política anterior de reiniciar áreas em Tab/portais permanece: o slot é um snapshot da área ativa, sem um mundo persistente de várias áreas. Scene-cycles não lê/aplica saves. O estado técnico de disponibilidade de hardware, renderer, recursos e input não é persistido. Operações de filesystem acontecem somente em startup/F5/F9, fora do caminho estável por frame; não foi introduzido thread.

Testes xUnit usam diretórios temporários exclusivos e não criam Game/device/áudio nativo. Provas temporárias separadas exercitam o host real, arquivos inválidos, reinício em processo novo e o backend de áudio. API/estados nativos comprovam reprodução, sem comprovar que a saída física está audível. Windows/Android, áudio ouvido e validação representativa de desempenho continuam pendentes.

## Perfil e distribuição — Fase 9

DemoPerformanceRun fica no jogo, sem nova API de engine: implementa IInputSource<DemoAction>, possui buffers limitados pela quantidade de draws (1800–36000) e produz um roteiro específico aos mapas/defaults. Um ciclo de 1200 polls alterna área, abre/fecha diálogo, move personagem, insiste contra parede, usa câmera livre e retorna. Janelas de diálogo/movimento/contato/câmera começam depois dos respectivos eventos e aquecimento; validações conferem o estado real, posições e contadores. O modo ignora save existente e não oferece input de teclado; fechar a janela interrompe e retorna falha se não completou o limite. O host normal mantém a fonte/input/ciclo anteriores.

Os cronômetros e contadores de alocação da Fase 1 são reutilizados; as amostras do perfil são registradas após os trechos medidos. Arrays de intervalos entre draws têm capacidade fixa e são ordenados apenas após encerrar/descartar Game, calculando nearest-rank p95. CPU não mede tempo de GPU; intervalo real inclui apresentação, espera, agendamento, diagnósticos e os poucos controles do próprio perfil. GC é do processo desde a criação do perfil; snapshot de memória após Dispose não força coleta e inclui buffers retidos. Não adicionar infraestrutura geral de benchmark ou otimização sem evidência.

scripts/publish.sh executa no host Linux e publica ambos RIDs em Release/self-contained, runtime .NET 10.0.14 e ferramentas/pacotes existentes. O default Release do SDK já habilita Optimize/Deterministic; manter JIT/tiered defaults medidos, sem trimming, single-file, AOT ou ReadyToRun. Não alterar backend DesktopGL nem introduzir pipeline alternativo. Pastas novas impedem contaminação de artefatos antigos sem limpeza destrutiva. Manifestos SHA-256 ordenam caminhos relativos; runtime nativo correto e Content/Data/avisos acompanham cada RID. Runtime pack inclui avisos que o SDK não copiou automaticamente nesta versão, então o script os copia do NuGetPackageRoot efetivamente resolvido. Repetir com outro diretório, mesmo source tree/commit, SDK/runtime e RID; um commit distinto muda a versão informativa embutida pelo SDK.

Self-contained evita instalação do .NET pelo jogador; não embute driver OpenGL, kernel, libc ou serviços do desktop. Manjaro é a única distribuição executada nesta referência. PE x64 e seus assets/nativos foram inspecionados no pacote Windows, o que não substitui runtime Windows. A checklist está no README; não há CI remoto configurado nem prova Windows/Android implícita. Sem instalador ou assinatura de release nesta demonstração.

## Auditoria para a Fase 10

A auditoria de 08/11/2026 confirmou que o renderer e os passes atuais são compatíveis com o Plano 3.0, mas a ordenação por Y dos pés está apenas em `DemoScene`; não existe sprite alto/multi-tile de objeto nem prova de oclusão atrás/na frente. A Fase 10 deverá reutilizar `SpriteBatch`/`SpriteRenderer` e manter separados bounds visuais, colisão e oclusão. Nenhum shader, render graph, ECS ou dependência nova foi aprovado por esta auditoria; o escopo proposto está em `PROGRESS.md`.

## Plano de compatibilidade Android

A escolha D002 permanece: projeto Android separado (`CCChaos.Game.Android` quando autorizado) recompila os fontes da engine com o pacote MonoGame Android; não referenciar binário DesktopGL e não supor execução de EXE desktop. Orientação atual: [plataformas MonoGame](https://docs.monogame.net/articles/getting_started/platforms.html). Conferir novamente template, pacote, workload/JDK/SDK instalados na ocasião, em vez de copiar versões da documentação como se estivessem verificadas nesta máquina.

| Fronteira | Existe hoje | Trabalho necessário no projeto Android |
|---|---|---|
| Compilação e startup | Engine class library; backend no host e referência de compilação desktop aprovada | Recompilar fontes contra MonoGame Android, criar Activity/host Android e compartilhar cenas/entidades/dados do jogo; retirar janela desktop/CLI desse host |
| Input | IInputSource<DemoAction>, ActionInput e barreira modal | Fonte touch/gamepad para as mesmas ações digitais; configurar controles visíveis e foco, sem usar KeyboardInputSource como fonte principal |
| Display | DisplayMetrics, target interno, conversões e barras | Informar tamanho físico/área útil, validar densidade/safe areas, rotação e resize/surface loss; decidir orientação/resolução com proprietário antes de impor mínimo desktop |
| Storage gravável | IStorageLocation e JsonSaveStore | Diretório privado fornecido pelo contexto Android; testar escrita/rename/corrupção/versões no filesystem real, sem path LocalApplicationData desktop |
| Dados/Content somente leitura | Leitores da engine aceitam streams; loaders da demo usam AppContext/File | Empacotar JSON como assets, abrir streams no host; separar abertura dos loaders existentes. TitleContainer.OpenStream relativo está no MonoGame 3.8.6 instalado; conferir comportamento Android. Não criar provider geral agora |
| Assets gráficos/áudio | Um Game.Content, MGCB, ownership e reset explícitos | Recompilar XNB para Android no pipeline próprio; RootDirectory relativo ao pacote. Testar fonte Latin-1, formato de textura e APIs GLES, sem reutilizar XNB desktop por pressuposição |
| Ciclo de vida | Pause/Resume por foco; cenas/renderer/canais descartados pelo host | Integrar pausa/retomada/background/perda de surface; não depender de Update/Dispose após o OS matar processo. Política de autosave é decisão futura do jogo, não requisito implementado |
| Release e desempenho | Desktop sem trimming/AOT e JSON por reflexão | Verificar configuração do .NET Android/linker com DTOs reais, preservar metadata ou gerar contexto JSON se necessário; medir memória/tempo em dispositivo, áudio e retomada antes de prometer 60 FPS |

Sem novo projeto, pacote, workload, modelo de interação touch ou abstração especulativa. Lógica pura de colisão/animação/input/cenas/entidades não usa SDL/GL/OS; a limitação imediata está em host, abertura de arquivos e empacotamento. Tiled JSON e schema de saves podem ser reutilizados, com teste de paths/case-sensitive/UTF-8 e sem garantir portabilidade binária dos assets. Em Android futuro, as três seams já existem, mas não eliminam os trabalhos concretos de lifecycle e leitura de assets.

## Revisão de ownership das cenas

Durante a troca, Current fica temporariamente vazio enquanto Exit/Dispose/Enter executam. O gerenciador reserva internamente o destino e a instância em liberação para impedir RequestChange dessas mesmas referências nos callbacks. Sem essa reserva, uma cena poderia entrar na fila e ser reativada após seu próprio descarte. As reservas são limpas em finally, inclusive em falhas; pedidos para outra cena continuam aceitos/deferidos. Não há nova API, enum de estados, coleção de instâncias históricas ou mudança da ordem de callbacks definida em D014.

## Renderização avançada e profundidade — Fase 10

A Fase 10 introduz na engine (`CCChaos.Engine.Rendering`) uma estrutura pura e determinística de ordenação por profundidade: `DepthSortKey` e `DepthSort`.

- **Chave de ordenação (`DepthSortKey`):** `FeetY` (posição vertical da base/pés), `Id` (identificador único da entidade/prop, desempate ordinal não dependente de cultura), `PartIndex` (para composição multi-parte de sprites) e `Sequence` (desempate final estável mantendo a ordem de inserção do quadro).
- **Separação conceitual:**
  - **Área visual:** retângulo de desenho do sprite (ex.: árvore 16×48).
  - **Footprint e colisão:** área física de ocupação na grade (ex.: 16×16 na base). A árvore possui `VisualOffset = (0, -32)`, projetando o topo da copa 32 pixels acima de sua base sólida.
  - **Ocupação e grade:** o footprint precisa estar explicitamente alinhado à grade de tiles e marcado como sólido na camada de colisão do mapa.
  - **Oclusão dinâmica:** personagens com `FeetY` menor que o `FeetY` do objeto são desenhados antes dele (ficando atrás da copa); personagens com `FeetY` maior são desenhados depois (ficando na frente do tronco).
  - **Oclusão estática:** a camada `Foreground` (Overhang) do mapa continua sendo desenhada após a camada de entidades/props, cobrindo tudo o que passar por baixo de beirais e telhados.
- **Buffer de desenho no jogo:** `DemoScene` utiliza um array estático pré-alocado `_drawOrder` contendo jogador, NPCs e props de cenário. A chave é recalculada a cada frame e ordenada com `Array.Sort` e `DepthSort.Compare`, com **zero alocações no desenho/ordenação**. A navegação BFS é um caminho separado e pode alocar arrays transitórios quando replaneja.

## Mundos Mutáveis, Colisão Dinâmica e Persistência — Fase 11

A Fase 11 implementa a infraestrutura para modificação do mundo em tempo de execução, atualização dinâmica de colisão e persistência multi-área sem alterar as definições autoradas imutáveis do Tiled (.tmj).

### 1. Separação de responsabilidades e colisão dinâmica
- **Contrato de Colisão (`ICollisionSource`):** interface fundamental em `CCChaos.Engine.Collision` que expõe `TileSize`, `PixelSize` e `IsSolid(int column, int row)`. Implementada por `TileMap` (estático) e `DynamicObstacleGrid` (composição dinâmica).
- **Extensão de `TileCollision`:** os métodos de teste e resolução de movimento (`Move`, `IsBlocked`, etc.) aceitam `ICollisionSource`, preservando retrocompatibilidade total com sobrecargas de `TileMap`.
- **Grade Dinâmica (`DynamicObstacleGrid`):** decora uma fonte base sem alterá-la. Rastreia contagens de bloqueadores por célula (`int[] _dynamicBlockers`) para permitir que múltiplos bloqueadores independentes compartilhem ou sobreponham células sem que a remoção de um limpe indevidamente o outro. Fornece `IsSolid`, `IsOccupied`, `CanPlace`, `AddObstacle`, `RemoveObstacle` e `ClearDynamicObstacles`.
- **Diferença entre Solidez e Ocupação:** `IsSolid` verifica se o terreno base é sólido OU se há bloqueador dinâmico; `IsOccupied` verifica estritamente se há bloqueador dinâmico ativo. `CanPlace` garante que a célula está dentro dos limites, livre de terreno base e desocupada.

### 2. Estado persistente do mundo (`CCChaos.Engine.World`)
- **`PlacedObjectState`:** DTO imutável puro contendo `Id`, `DefinitionId`, `TileX` e `TileY`. Independente de subsistemas gráficos ou MonoGame ContentManager.
- **`AreaWorldState`:** coleção isolada por área com índices por ID e por coordenada `Point`. Gera identificadores estáveis e determinísticos (`placed.{AreaId}.{TileX}.{TileY}.{Seq}`) e mantém a sequência após restaurações (`Restore`), evitando colisões de ID após recarregamento.
- **`WorldState`:** repositório raiz mantido pelo jogo (`DemoGame`) sobrevivendo ao ciclo de vida e descarte de instâncias de `DemoScene`.

### 3. Integração na demonstração (`CCChaos.Game`)
- **Ações de Colocação e Remoção:** ações digitais `PlaceObject` (tecla P) e `RemoveObject` (tecla X), mapeadas nas configurações de input.
- **Orientação do Personagem:** `DemoCharacter.FacingDirection` calcula a célula à frente do jogador a partir do centro da sua caixa de colisão e da orientação atual.
- **Validação Estrita de Colocação:**
  1. Limites do mapa e checagem de `DynamicObstacleGrid.CanPlace`.
  2. AABB do jogador (evita prender o personagem no objeto recém-colocado).
  3. AABBs e corredores de patrulha de NPCs.
  4. Regiões de transição de mapa (portais).
  5. Pontos de spawn protegidos de jogadores e entidades.
- **Capacidade de Renderização e Alocação Zero:** `DemoScene` utiliza um buffer dinâmico `DrawItem[] _drawOrder` com contador de slice `_drawCount`. Quando novos objetos são colocados, a capacidade cresce controladamente via `Array.Resize`. Durante o frame normal (caminhada, animação, câmera), a ordenação ocorre na fatia ativa com `Array.Sort(_drawOrder, 0, _drawCount)` e `IComparable<DrawItem>`, mantendo **zero alocações no desenho/ordenação em estado estável**. O planejamento BFS dos NPCs é um caminho separado, orientado a eventos, que aloca arrays transitórios proporcionais às células.
- **Diferimento de Remoção de Props Autorados:** props autorados na Fase 10 têm seus footprints gravados na camada estática `Obstacles` do Tiled, indistinguíveis de rochas e paredes permanentes. Limpar colisões autoradas sem rastreamento de autoria corromperia a integridade do mapa; portanto, a remoção de props autorados permanece explicitamente diferida. Apenas objetos colocados em tempo de execução são removíveis.

### 4. Persistência e retrocompatibilidade de Save/Load
- **Extensão do Envelope:** `DemoSaveData` (versão 1) adiciona a propriedade opcional `AreaSaveData[]? Areas`. Saves antigos da Fase 10 continuam sendo carregados normalmente com `Areas` vazio.
- **Validação Rigorosa no Carregamento:** valida se as áreas salvas existem, se as definições dos props são conhecidas em `PropAssets`, se as coordenadas estão dentro dos mapas, se não há sobreposição com terreno sólido do mapa base, se não há sobreposição mútua de footprints e se não colidem com o jogador salvo.
- **Reconstrução Atômica:** ao carregar um save, o `WorldState` é limpo e reconstruído com os dados persistidos antes de inicializar a nova cena ativa, populando imediatamente a grade de colisão e o buffer de desenho.

## Ações contextuais e targeting — Fase 12

`TargetResolver` é criado por `DemoScene` para a área ativa e compõe o `ICollisionSource`, `AreaWorldState` e as entidades daquela cena. `TileTarget` é uma resolução transitória: entidade e objeto colocado são candidatos independentes, não autorização para mutar. A regra do jogo revalida o ID e mantém a propriedade de colocação/remoção no `AreaWorldState`; o schema de save não foi alterado.

P/X consultam o tile cardinal à frente do personagem e reaproveitam as validações já existentes. O cursor percorre a conversão janela→backbuffer→resolução interna→mundo, rejeita barras e tiles fora do mapa e aplica alcance configurado. Ambos consultam o mesmo resolver e retornam a mesma identidade quando apontam para o mesmo objeto. A seleção é revalidada em cada update e descartada ao sair da cena; props autorados no Tiled continuam fora da remoção runtime.

A demo exibe na barra de dicas o tile e os IDs dos candidatos selecionados. O texto é formatado uma vez no clique e cacheado, não recriado por frame. O host consome cliques nas regiões desenhadas pelo HUD/barra de dicas e durante diálogo; o `GameplayInputGate` e a barreira de liberação permanecem responsáveis por bloquear gameplay modal.

## Relógio de simulação — Fase 13B

`SimulationClock` em `CCChaos.Engine.Simulation` guarda tempo monotônico em `long` ticks de 100 ns (`TimeSpan.Ticks`), sem calendário ou horário formatado. A taxa é uma razão inteira configurada na criação; o resto da divisão é preservado em cada avanço. `CaptureState`/`RestoreState` usam `SimulationClockState`, um DTO serializável que inclui ticks, taxa e resto, valida valores e rejeita taxas incompatíveis. A pausa é transitória e não pertence ao snapshot.

`DemoGame` é dono de uma instância por sessão e a avança com `GameTime.ElapsedGameTime` uma vez no ramo em que também chama `SceneManager.Update`. A taxa da demonstração é 600/7, correspondente a dez minutos simulados por sete segundos decorridos. O tempo não depende de `Draw`, não reinicia na troca de cena e preserva o passo fixo de 60 Hz do MonoGame. O gate modal pausa o clock junto do mundo; input e renderização da UI continuam. Perda de foco mantém o comportamento anterior: fontes físicas são desabilitadas e áudio é pausado, mas não há condição adicional que pare o update do mundo.

Nesta etapa o estado do clock ainda não integra `DemoSaveData`; a serialização do snapshot prepara a integração de persistência posterior. Não há scheduler, calendário, eventos de dia, progressão em áreas inativas ou regras de gameplay nesta etapa.

## Fronteiras temporais e agendamento — Fase 13C

`SimulationScheduler` mantém callbacks one-shot somente em memória, ordenados por tick devido e sequência monotônica de registro. `Schedule` aceita apenas vencimentos futuros ao cursor atual. `ProcessDue(currentTicks)` executa vencimentos no intervalo `(tempo anterior, currentTicks]`, inclusive no limite superior; saltos processam todos os eventos em ordem. Cada chamada despacha no máximo 256 eventos e a fila aceita até 4096 pendentes. Se houver backlog, o resultado informa que ele permanece; o chamador pode continuar em outro update, sem descarte silencioso.

O evento é retirado da fila antes de chamar o callback. Exceções propagam e não repetem esse evento; os posteriores permanecem pendentes. Callbacks são runtime e não são serializados. O scheduler não oferece cancelamento, recorrência ou callbacks persistentes.

`DemoGame` agenda uma única fronteira diagnóstica para uma hora simulada. Ao cruzá-la, o jogo altera um flag transitório e mostra uma notificação; a interpretação e o texto pertencem ao jogo. Isso não cria calendário/dia, não salva estado, e não representa progressão em áreas inativas. A pausa modal não avança o clock nem despacha o callback.

## Persistência temporal e reconciliação de áreas — Fase 13D

`DemoSaveData` persiste `SimulationClockState` em `WorldTime` e mantém a versão 1 do envelope. Como os campos são opcionais com defaults validados, saves v1 antigos sem tempo inicializam o clock em zero com a taxa da demo; `AreaSaveData.LastProcessedWorldTicks` ausente também vale zero. O resto racional é salvo para que a conversão continue idêntica após carregar.

O cursor temporal pertence a `AreaWorldState`, dentro do `WorldState` já existente, e é serializado junto de `PlacedObjects` no mesmo `AreaSaveData`. A demo mantém um único estado game-owned: o marcador do Pátio muda após duas horas simuladas. `DemoTemporalProgression` roda somente para a área ativa após seu update; área inativa não recebe ticks nem atualizações, e sua progressão é reconciliada na próxima entrada. O cursor gravado evita repetir a mudança sem novo avanço.

F5 captura clock e dados multiárea no `DemoSaveData` existente. F9/startup validam o tempo e os cursores por área antes de montar um `WorldState` e um clock candidatos; apenas um candidato validado é instalado na sessão. Saves inválidos não substituem o estado corrente. O scheduler continua runtime-only: depois de carregar, callbacks são reconstruídos a partir do tempo atual e não são serializados. O versionamento permanece estrito para versões/campos incompatíveis; o teste de compatibilidade cobre o formato v1 antigo.

O marcador é mantido pelo `LastProcessedWorldTicks` do `AreaWorldState` correspondente, não por uma segunda coleção global de áreas. O jogo só o reconcilia para a cena ativa após o update; retornar a uma área inativa consulta o clock atual e registra o limite uma única vez. Áreas não são mantidas atualizando em background.

## Navegação de NPCs — Fase 14

`CCChaos.Engine.Navigation.GridPathfinder` executa BFS determinística em quatro direções (norte, leste, sul, oeste) sobre `ICollisionSource`, sem diagonal e sem cache de traversabilidade. A ordem fixa de vizinhos e a reconstrução do caminho tornam a rota mínima em passos reproduzível para a mesma entrada e o mesmo estado de colisão. `GridPathResult` expõe status explícito (`Found`, `AlreadyAtDestination`, `Unreachable`, `InvalidStart`, `InvalidDestination`) e waypoints que começam no primeiro passo após a origem e terminam no destino. Somente a pegada de 1×1 tile é aceita; outras dimensões lançam `NotSupportedException`. Cada busca aloca arrays transitórios O(células) e deve ser executada sob demanda, não a cada frame.

`GridPathFollower` consome waypoints em sequência, copia a rota recebida e move no máximo um eixo por segmento; não consulta colisão, não altera o mundo e não replaneja. A posição é o canto superior esquerdo de uma pegada 1×1 e precisa estar alinhada ao segmento cardinal atual. `GridPathFollowResult` informa posição, deslocamento, orientação, waypoint alcançado e conclusão.

No jogo, `NpcPatrolNavigator` compõe as duas classes acima com `TileCollision` e a fonte de colisão recebida. Ele é ancorado na origem autorada e em `patrolDistance`, exige ambos alinhados à grade, planeja ao iniciar cada perna e valida a célula do próximo waypoint antes de mover. O deslocamento reutiliza `TileCollision.Move`; no máximo um segmento cardinal é aplicado por update. Se uma mudança externa sobrepuser a AABB atual, o navegador entra em espera em vez de lançar exceção. `DemoScene` fornece o `DynamicObstacleGrid` e invalida todas as rotas após colocação (P) ou remoção (X) bem-sucedida; a próxima atualização replaneja. `NpcPlacementProtection` preserva a proteção da Fase 11 sem alterar a área protegida: AABB atual do NPC e corredor reto autorado.

O estado de navegação (rota, orientação, modo e alinhamento) é transitório e não pertence a `DemoNpc.State` nem ao save; o schema e a versão permanecem inalterados. `RestoreState` reinicia a navegação e a próxima atualização planeja novamente. Não há navmesh, A*, avoidance entre agentes, diagonal, pegadas maiores que 1×1 tile ou integração com o jogador. O BFS aloca arrays transitórios ao replanejar; o desenho e a ordenação permanecem sem alocação no estado estável.

## Validação de conteúdo — Fase 15

A validação de conteúdo pertence ao **jogo**, em `CCChaos.Game.ContentValidation`, porque as regras verificadas são as do conteúdo autorado da demo: `settings.json`, props, animação do jogador, diálogos e mapas. A engine continua fornecendo `TiledMapReader`, `SpriteSheet.ValidateFrameGeometry` e as primitivas de mapa; a validação não cria uma segunda engine nem um pipeline paralelo de assets.

`ContentValidator.Validate(contentRoot)` é headless: não cria `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`, e não abre janela. A raiz precisa conter `Data/`; a ausência gera um único diagnóstico e interrompe a leitura. A validação de `settings.json` condiciona apenas a lista de mapas; os demais JSON são lidos independentemente para evitar cascatas. Mapas fora de `mapFiles` são ignorados, como no runtime. Caminhos relativos são resolvidos e contidos em `Data/`; travessia e caminhos absolutos são rejeitados antes da abertura.

Para não duplicar semântica, a validação reutiliza os mesmos leitores puros extraídos dos carregadores: `DemoConfiguration.Read`, `PropAssets.ReadDocument`/`BuildDefinitions`, `PlayerAssets.ReadDocument`/`BuildClips`, `DialogueCatalog.ReadDocument`/`ValidateShape` e `MapAssets.Definition.Read`/`FindLinkErrors`. O runtime chama esses mesmos leitores em `Load`/`LoadContent`/`ValidateLinks`. `MapAssets.Definition` cobre spawns, transições, NPCs e props; `FindLinkErrors` reúne `mapId` único, `initialSpawn`, `entityId` global e `targetMap`/`targetSpawn`. A validação de `dialogueId` contra o catálogo é feita pelo validador depois da leitura semântica dos mapas. A validação acumula todos os erros; o runtime preserva a ordem e lança o primeiro erro formatado.

Referências de textura declaradas em dados (`textureAsset` de props/player e `contentAsset` de tileset) são resolvidas em `Content/` como fonte ou `.xnb`. Caminhos de asset também precisam ser relativos e contidos. Para fontes PNG, a assinatura e o IHDR são lidos diretamente, sem gráficos; a geometria real é confrontada com `SpriteSheet`, recortes de props e `imagewidth`/`imageheight` do tileset. Formatos de origem diferentes de PNG e assets somente `.xnb` são aceitos sem inspeção de dimensões.

`ContentValidationReport` ordena diagnósticos por caminho, localização, nome, mensagem e requisito em ordem ordinal determinística. Caminhos usam `/`; a localização de JSON é `linha N, byte M` quando disponível. A CLI `--validate-content [<diretório>]` executa o mesmo núcleo antes de carregar a configuração ou criar o jogo. Sem caminho, usa `AppContext.BaseDirectory`; com caminho, usa a raiz informada. Retorna `0` sem erros (avisos não falham), `1` com erros de conteúdo e `2` para uso inválido, argumentos extras ou tentativa de combinar com os modos interativos. Os modos existentes e seus códigos permanecem inalterados.

Limites: a validação não cobre assets carregados diretamente pelo código (fonte e áudios), o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG ou o caminho `image` do tileset. Cobertura de glifos, quebra de linha e paginação de diálogo continuam no runtime. Não há integração em build/CI, saída legível por máquina ou teste de pixels/áudio. A Fase 15 está formalmente aceita e tagueada como `phase-15`.

## UI de apresentação e inventário — Fases 16, 16.1 e 17B

A Fase 16 adicionou uma UI de apresentação, não um inventário: hotbar, menu modal e tooltip usavam entradas demonstrativas e não representavam itens, equipamento ou slots de save. O Stage 17B substituiu essas entradas pelo inventário real de farming, mantendo a mesma geometria, navegação e foco modal. O Ajuste 16.1 consolida toda a geometria na fonte única `DemoHudLayout` e introduz diagnósticos sob demanda. A infraestrutura reutilizável fica em `CCChaos.Engine.UI`: `SlotGridLayout` descreve origem, tamanho do slot, gap, colunas e contagem, expõe `Bounds`, `GetBounds`/`TryGetBounds` e `HitTest`; `SlotSelection` mantém contagem, índice, seleção direta e movimento por `SlotSelectionPolicy.Clamp` ou `Wrap`. A geometria aceita bordas esquerda/topo inclusivas e direita/baixo exclusivas, rejeita gaps e células vazias da última linha e não acessa índices fora da contagem. A seleção com contagem zero usa índice -1, pedidos inválidos preservam o estado e o movimento usa aritmética larga para evitar overflow. Nenhuma das duas classes conhece conteúdo, input ou gráficos.

O estado concreto pertence ao jogo em `DemoUiState`, criado pelo `DemoGame`, transitório e ausente do save. Ele mantém `DemoHudLayout`, os dois `SlotGridLayout`, as 12 entradas derivadas do inventário real, a seleção da hotbar com `Wrap`, a seleção do menu com `Clamp`, o hover da superfície ativa, a posição do ponteiro e o índice do tooltip. `DemoHotbarContent` deriva nome, rótulo, quantidade e frame do atlas; `RefreshInventory` só reconstrói a lista quando a instância do inventário ou `Inventory.Revision` muda, e a lista exposta mantém a mesma instância durante o draw. A hotbar sobrevive à troca de área e só reseta no caminho de load bem-sucedido; o menu reseta a seleção ao abrir, fecha em qualquer rebuild/load via `CreateScene` e não compartilha seleção com a hotbar. O menu abre apenas com cena ativa e sem diálogo.

Na resolução interna 480×270, a geometria é governada por `DemoHudLayout`: a barra de dicas fica no topo em `(4, 4, 472, 18)` e o cabeçalho imediatamente abaixo em `y = 26` (com altura compacta de 68 px ou 180 px com diagnósticos sob demanda via `F12`, iniciando ocultos no modo interativo). A hotbar mantém 12 slots de 22×22, gap 2, grade de 286×22 em `(97, 240)` e barra em `(93, 236, 294, 30)`, terminando em `y = 266` na base da tela. O menu usa 12 slots de 32×32 em quatro colunas, gap 4 e padding 8, com grade em `(170, 83, 140, 104)` e painel em `(162, 75, 156, 120)`. A navegação do menu preserva a coluna no eixo vertical e não atravessa linhas no eixo horizontal; gaps não são atingíveis.

`DemoHotbarView`, `DemoMenuView`, `DemoTooltipView` e `DemoTooltipPlacement` concentram desenho e geometria no passe de UI. Todos emprestam o pixel branco, a `SpriteFont` de `Game.Content` e o atlas `Farming`; não há textura, fonte ou render target criado por frame, e a única extensão de schema é o campo opcional `Farming`. Na hotbar, o tooltip abre acima da barra (`CalculateAbove`), com borda inferior a 4 px do topo da barra e clamp às margens da tela; no menu, reutiliza o offset `(8,8)` com inversão e clamp à tela interna. O tooltip é somente leitura, não participa do hit testing e não consome cliques.

O foco modal da demo usa `dialogue.IsOpen || menu.IsOpen` e mantém o frame de fechamento barrado. `Esc` fecha o menu antes de avaliar `Exit`; `GameplayInputGate` exige a liberação das ações de gameplay antes de retomar. `TryOpenDialogue` rejeita a abertura com menu ativo. `DemoUiPointer` consome cliques no cabeçalho, barra de dicas e hotbar via `DemoHudLayout`, e no painel do menu via `menuBounds`. Com o menu aberto, a hotbar permanece visível e consome cliques, mas não muda a seleção. Tooltips não consomem nada.

A Fase 16 deixou fora inventário real, itens, equipamento, slots de save, sistema genérico de widgets, escolhas de diálogo, ação de confirmação, teclas numéricas, mouse wheel e ícones texturizados. O Stage 17B acrescentou inventário real de farming, ícones do atlas, quantidades e ações `G`/`H`/`N`; o Stage 17C fechou a persistência e a reconciliação de dias; o Stage 17D executou a regressão e a carga de 24 células sem alterar a geometria. Continuam fora equipamento, slots de save na UI, widgets genéricos, confirmação, teclas numéricas e mouse wheel. A suíte cobre layout, hit testing, seleção com clamp/wrap, transições do menu, tooltip, bindings, inventário real, persistência de farming, workload e consumo de ponteiro com **631 testes** em Debug e Release. O perfil de 1800 frames não abre menu nem tooltip; a prova de zero bytes no draw cobre apenas os cenários instrumentados. A Fase 16 está formalmente aceita e tagueada como `phase-16`; o Ajuste 16.1 é a evolução aprovada correspondente. Em 17/11/2026, o proprietário aceitou formalmente os controles da Fase 17 e o avanço natural de dia como desvio documentado (D066); a fase foi encerrada com a tag anotada `phase-17` (D067).

## Farming — Stages 17B, 17C e 17D

O farming é **game-owned** em `CCChaos.Game.Farming`; `CCChaos.Engine` não ganhou API, tipo ou dependência de farming. `FarmingAssets` carrega uma única vez os catálogos de `Data/items.json`, `crops.json`, `farmland.json` e `farming-messages.json`, além do atlas original `Content/Farming.png` (128×48, 8×3 células de 16×16). `DemoGame` possui uma única `FarmingSession`, emprestada às cenas e preservada nas trocas de área; a cena reconstrói a apresentação a partir do estado persistente, sem inventário ou sessão paralela.

O domínio é puro e testável sem `Game` ou `GraphicsDevice`: `ItemCatalog`, `CropCatalog` e `FarmlandCatalog` validam IDs, frames e referências; `Inventory` tem exatamente 12 slots, pilhas limitadas, remoção transacional e `Revision` para sincronizar a UI; `FarmTileState`/`CropState` são imutáveis; `FarmingActions` executa till/water/plant/harvest validando antes de mutar inventário e células; `FarmingState` mantém células esparsas por área e um marcador monotônico de dia. A composição inicial é enxada, regador, 6 sementes do Cultivo A e 4 do Cultivo B.

As ações `G` (`UseFarmingTool`), `H` (`PlantSeed`) e `N` (`HarvestCrop`) são discretas, entram em `DemoGameplayBarrier` e usam o `TargetResolver` e o alcance existentes. A célula alvo precisa pertencer ao farmland autorado (`courtyard.garden`, `courtyard`, `x=12..17`, `y=20..23`); alvos ocupados por entidade ou objeto colocados usam `Blocked`, e a mutação só ocorre após sucesso da transação pura. O dia tem `864000000000` ticks simulados. `DemoGame.AdvanceFarmingDay` deriva o dia de `SimulationClock.WorldTicks` e chama `FarmingSession.AdvanceToDay`, que reconcilia o salto em uma única passagem por célula, consome a rega no primeiro limite e processa todas as áreas persistidas, inclusive inativas. Uma rega registrada vale no máximo um passo de crescimento; o marcador `LastProcessedDay` impede repetir o mesmo limite. Não há segundo relógio nem calendário.

Solo é desenhado antes de props/personagens; cultivos entram na mesma ordenação determinística por pés/ID/sequência, com ID estável `farm:x,y`. O atlas é emprestado do `ContentManager`, e o caminho estável de draw não cria textura, fonte, render target nem alocação por frame. Cultivos são caminháveis e não geram bloqueadores dinâmicos.

A persistência reutiliza o envelope v1: `DemoSaveData.Farming` é opcional e embutido no `save.json` existente, com `null` para save legado. O DTO guarda o último dia processado, os 12 slots e as células modificadas. `FarmingSession.RestoreForWorldDay` valida o DTO completo antes de substituir a sessão, cria a sessão inicial no dia corrente para save legado — concedendo o inventário inicial uma única vez —, aplica limites atrasados e rejeita estado à frente do mundo; falhas preservam sessão e arquivo. Um objeto `farming` presente mas malformado é rejeitado, não convertido em legado. O caminho de F5 também valida props contra o farmland antes de publicar. O Stage 17C mantém os limites de 12 slots, 32 áreas e 4.096 células totais, rejeita IDs/dias/duplicatas inválidos e preserva o limite de 1 MiB do `JsonSaveStore`. Não há arquivo de save separado, autosave ou migração de schema. Ficam fora dos Stages 17B/17C estações, clima, sprinklers, fertilizantes, qualidade, skills, ferramentas evolutivas, lojas, craft, baús e API de farming na engine.

O Stage 17D não alterou regras, schema ou UI de farming. Ele acrescentou `FarmingWorkloadTests`, que exercita as 24 células da região autorada em um ciclo completo e mede o processamento de quatro limites de dia e o round-trip de save; em Debug, os valores observados foram 5,46 ms e 19,57 ms. A carga de runtime com save isolado cruzou o limite de dia e não apresentou alocação no draw. O perfil gráfico padrão de 1800 frames passou na terceira tentativa, após duas falhas iniciais sob throttling próximo de 1 FPS, com 1.824 updates / 1.800 frames, 0 bytes de draw e 59,8 FPS. Os controles permanecem `G` ferramenta, `H` plantio e `N` colheita, sem salto manual de dia; essa divergência da especificação está registrada na D066 e foi formalmente aceita pelo proprietário em 17/11/2026.
