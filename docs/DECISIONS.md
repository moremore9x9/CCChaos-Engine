# Decisões técnicas

O plano e as dependências abaixo foram **aprovados pelo proprietário em 01/11/2026**, incluindo explicitamente a referência de compilação MonoGame na engine (D002) e o uso do VS Code Microsoft nativo ao lado do Flatpak (D006). Após a liberação de acesso, SDK, templates e ferramentas foram instalados e o pipeline clássico foi validado em um experimento descartável `net10.0`.

> **Nota de leitura.** Este é um registro cronológico de decisões e exceções datadas, não um retrato do estado atual. Frases como “aguardando aceite”, “não aceita”, “sem commit/tag/push” e “Fase X não iniciada” descrevem o momento da decisão; aceites e revisões posteriores aparecem nas decisões seguintes e em notas de estado posterior (por exemplo, D107/D108). O estado vigente está no topo de [`PROGRESS.md`](PROGRESS.md), no código/testes e no Git: na data desta leitura, Fase 32 aceita em `9cbd1d9` (tag `phase-32`, versão 0.3.2), Fase 33 executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com a tag anotada `phase-33` (`main` e tag no `origin`), com a Fase 34 não autorizada. A Fase 33 não criou nova decisão `Dnnn`; o registro permanece em D001–D108.

## D001 — Toolchain e dependências

**Contexto:** ambiente Manjaro rolling sem SDK disponível. O [MonoGame 3.8.6](https://monogame.net/blog/2026-10-26-3.8.6-release-2026/) é estável e mantém o DesktopGL original; também introduz DesktopGL4. Não há necessidade demonstrada de migrar backend.

**Decisão:** .NET 10, `net10.0`, SDK exato fixado depois da instalação e teste, sem roll-forward do SDK nem previews. C# moderno, nullable e configuração compartilhada; ativar `TreatWarningsAsErrors` quando o bootstrap compilar limpo na Fase 1. Dependências aprovadas para adoção:

| Dependência | Versão aprovada | Benefício e limite |
|---|---|---|
| `MonoGame.Framework.DesktopGL` | 3.8.6 | framework e backend desktop oficiais; nenhuma chamada direta às bibliotecas nativas |
| `MonoGame.Content.Builder.Task` | 3.8.6 | integração do MGCB clássico no build do jogo |
| `MonoGame.Templates.CSharp` | 3.8.6 | ferramenta de bootstrap, fora do runtime |
| `dotnet-mgcb`, `dotnet-mgcb-editor` | 3.8.6 | ferramentas locais; editor não faz parte do runtime |
| `dotnet-mgcb-editor-linux`, `dotnet-mgcb-editor-windows` | 3.8.6 | executáveis específicos do editor oficial para os dois hosts previstos |
| `xunit.v3` | 4.0.2 | somente testes; descoberta/asserts sem criar infraestrutura própria |
| Microsoft Testing Platform | transitiva pelo xUnit | runner selecionado explicitamente; conferir versão resolvida no restore |
| `System.Text.Json` | fornecida pelo .NET 10 | JSON sem biblioteca externa |

O [pacote DesktopGL](https://packages.nuget.org/packages/MonoGame.Framework.DesktopGL/3.8.6) mira .NET 8; sua compatibilidade computada com .NET 10 não comprova build, dependências nativas nem pipeline. O [xUnit v3 4.0.2](https://xunit.net/releases/v3/4.0.2) existe e usa MTP v2; sua [documentação de integração](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) explica a seleção do runner no SDK 10. Nenhuma outra biblioteca direta é proposta; dependências transitivas oficiais devem ser inventariadas no restore antes do commit da Fase 1.

**Consequências:** aprovação inclui xUnit como dependência externa apenas de desenvolvimento. Não adicionar NUnit, wrappers de assets, MonoGame.Extended ou bibliotecas de física. Não instalar automaticamente runtime 8; primeiro testar as ferramentas com roll-forward explícito para o runtime 10. Se falhar, voltar ao proprietário com o erro real.

## D002 — Limites e compartilhamento Android

**Contexto:** engine separada do jogo; o [MonoGame documenta `mglib` para compartilhar código](https://docs.monogame.net/articles/getting_started/platforms.html). Tipos como `Vector2` e `SpriteBatch` exigem referência MonoGame na compilação da biblioteca. O template 3.8.6 instalado foi inspecionado: usa `net9.0` e `MonoGame.Framework.Native` com `PrivateAssets=All`.

**Decisão:** manter os três projetos iniciais e usar class library SDK-style para a engine. Futuro Android recompila os mesmos fontes com seu pacote/plataforma; não adotar Shared Project, empacotamento de engine ou projeto Android antecipadamente. Exceção aprovada à regra de backend somente no `.csproj` do jogo: permitir a referência MonoGame DesktopGL 3.8.6 de compilação na biblioteca desktop, com `PrivateAssets=all`. Retargetar para `net10.0` e manter o pacote aprovado, em vez de adicionar o pacote Native usado pelo template.

**Consequências:** fronteira estrutural `Game → Engine`; API pública contém apenas conceitos comuns. A portabilidade dos fontes é uma meta a validar, não garantia de compatibilidade binária. Código e inicialização específicos do backend continuam no jogo. A exceção permite a referência necessária à biblioteca sem inventar pacote de referência neutro ou criar wrappers para cada tipo do MonoGame.

## D003 — Pipeline e conteúdo

**Contexto:** no 3.8.6 o [Content Builder em C# passou a ser recomendado](https://docs.monogame.net/articles/getting_started/content_pipeline/index.html). O requisito do projeto permite adotá-lo somente com estabilidade e vantagem clara demonstradas na Fase 0; faltam SDK e acesso NuGet no terminal.

**Decisão:** manter o pipeline clássico com ferramentas locais e versões 3.8.6; não adotar o Builder em C# só pela recomendação nova. Um experimento de textura/fonte fora da produção precisa fechar a validação antes do bootstrap. Dados e textos ficam em JSON fora do pipeline; `Game.Content` mantém ownership dos assets compilados.

**Consequências:** evitar um projeto adicional de build por enquanto; aceitar o risco de migração futura caso o pipeline clássico perca suporte. Usar fonte DejaVu Sans conhecida, arquivo explícito e caracteres U+0020–U+00FF; preservar licença ao incorporá-la. Essa fonte é funcional para diagnósticos e pt-BR, sem promessa de estética pixel art definitiva. Sem `.fx` próprios ou instalação de Wine.

## D004 — Pixels, UI e timing

**Contexto:** defaults atendem à demonstração top-down; ainda não há medição para justificar loop ou renderização mais elaborados.

**Decisão:** unidades em pixels, 480×270 interno, tiles 16×16 configuráveis em um lugar; janela inicial 960×540, redimensionável, VSync ligado, fullscreen desligado, título `CCChaos Demo`. UI na resolução interna. Escala inteira padrão, barras e `PointClamp`; `fit` opcional documenta pixels de tamanhos desiguais. Área cliente mínima igual à resolução interna. Fixed timestep MonoGame, 60 UPS; câmera arredondada somente no draw.

**Consequências:** bordas podem exibir tiles parciais; culling considera essa faixa. Sem interpolação até demonstrar problema em refresh rates maiores. UI usa as mesmas coordenadas internas sem transformar pela câmera. Diagnósticos distinguem update, draw, tempo real e GC, sem afirmar custo de GPU a partir de cronômetro de CPU.

## D005 — Subset de mapas e extensão

**Contexto:** o Tiled suporta muitos recursos que não são necessários ao protótipo. Implementar todos aumentaria o custo de manutenção sem validar a engine.

**Decisão:** usar `.tmj` finito e ortogonal, atlas embutido, tile layers em arrays de GIDs, object layers com pontos/retângulos e propriedades tipadas. O subset detalhado está em ARCHITECTURE.md. Arquivos malformados e recursos fora do subset geram erro com caminho/contexto; IDs com flags não são aceitos silenciosamente. JSON usa nomes em English e UTF-8. Cenas e comportamentos do jogo entram pela API pública, com ordem de atualização explícita.

**Consequências:** Tiled é editor externo; nenhum editor próprio, ECS, scripting ou sistema de plugins. O primeiro protótipo jogável é movimento e troca de cenas na Fase 3; o personagem animado e o mapa entram nas fases seguintes.

## D006 — Premissas operacionais e editor

**Contexto:** a primeira inspeção sofreu restrições de escrita, rede, display e GPU. O proprietário liberou o acesso e instalou o SDK do Manjaro. Após a liberação, NuGet, Git e OpenGL acelerado estão acessíveis. VS Code existia via Flatpak, com isolamento documentado pelo mantenedor.

**Decisão:** registrar os dados reais da máquina em ARCHITECTURE.md. Usar Git normal na pasta de trabalho. Instalar VS Code Microsoft nativo lado a lado com o Flatpak, conforme aprovação do proprietário, para simplificar SDK/debug; instalação 1.144.0 e extensões C# verificadas pela CLI. Não assumir provedor de CI, refresh rate ou suporte Android já testado.

**Consequências:** o experimento `mgdesktopgl` em `/tmp/ccchaos-probe-20261101` foi retargetado para `net10.0`, processou PNG original e SpriteFont pt-BR, carregou ambos e encerrou com código 0; build sem warnings. O proprietário aprovou o plano e autorizou explicitamente iniciar a Fase 1. Debug interativo e avaliação visual da demonstração serão conferidos nessa fase.

## D007 — SDK isolado nesta máquina

**Contexto:** o pacote Manjaro SDK 10.0.111/runtime 10.0.11 exige GLIBC_2.44; o host tem glibc 2.43. `dotnet --info` falhou ao carregar CoreCLR. A distribuição oficial SDK 10.0.403/runtime 10.0.14 foi instalada e executada com sucesso.

**Decisão:** usar a distribuição oficial em `~/.local/share/ccchaos/dotnet`, com `DOTNET_ROOT` e `PATH` explícitos no terminal/editor. Fixar SDK 10.0.403 em `global.json` no bootstrap. Preservar os pacotes do sistema e não atualizar glibc para resolver o problema do projeto.

**Consequências:** os comandos precisam encontrar esse SDK antes de `/usr/bin/dotnet`. Não alterar o ambiente global do usuário silenciosamente. As ferramentas MGCB 3.8.6 executaram no runtime 10 com roll-forward habilitado no manifesto; runtime 8 não foi instalado.

## D008 — Bootstrap e limites dos diagnósticos

**Contexto:** o proprietário autorizou iniciar a Fase 1. Não há funcionalidade que exija base class própria de `Game`, container de serviços, input por ações ou renderizador genérico nesta etapa.

**Decisão:** o executável integra diretamente o loop MonoGame e os tipos públicos de configuração/diagnósticos da engine. JSON define opções da janela e textos; `AppContext.BaseDirectory` localiza dados e conteúdo. `--frames` aceita somente inteiro positivo e conta draws, preservando a contagem separada de updates. JSON inválido ou argumento inválido encerra com código 2; falha de runtime é registrada com stack e código 1. Encerramento normal e descarte retornam 0.

**Consequências:** os diagnósticos numéricos são determinísticos e testáveis sem gráficos. `Stopwatch` mede tempo real no host; bytes são do thread do jogo nos trechos medidos. A atualização do texto/log uma vez por intervalo pode alocar e fica fora desses trechos; apresentação/espera e outros threads também ficam fora. GC é do processo. Intervalo entre frames inclui esses custos; CPU de draw não é tempo de GPU. Amostras de aquecimento ou parciais não servem para garantir desempenho estável. O build inicial limpo permitiu habilitar `TreatWarningsAsErrors`; MSBuild `-m:1` foi usado na máquina de referência, e a restauração inicial das ferramentas deve terminar antes do build para evitar disputa de arquivos no cache.

## D009 — Dependências transitivas verificadas no restore

**Contexto:** as referências diretas foram aprovadas em D001. O restore real sob .NET 10 resolveu os pacotes abaixo; nenhum foi acrescentado como dependência direta da engine ou do jogo para obter funcionalidade adicional.

**Decisão:** manter as versões resolvidas pelos pacotes oficiais, sem overrides especulativos:

| Pacotes transitivos | Versões observadas | Responsabilidade |
|---|---|---|
| `MonoGame.Library.SDL`, `MonoGame.Library.OpenAL`, `NVorbis` | 2.32.10.2; 1.24.3.4; 0.10.4 | implementação de plataforma/áudio do DesktopGL |
| `xunit.v3.mtp-v2`, `xunit.v3.core.mtp-v2`, `xunit.v3.assert`, `xunit.v3.common`, `xunit.v3.extensibility.core`, `xunit.v3.runner.common`, `xunit.v3.runner.inproc.console` | 4.0.2 | framework e runner de testes |
| `xunit.analyzers` | 2.2.0 | análise dos testes |
| `Microsoft.Testing.Platform`, `Microsoft.Testing.Platform.MSBuild`, `Microsoft.Testing.Extensions.Telemetry`, `Microsoft.Testing.Extensions.TrxReport.Abstractions` | 2.5.1 | integração MTP, somente testes |
| `Microsoft.ApplicationInsights` | 2.23.0 | dependência transitiva da infraestrutura de testes |
| `Microsoft.Bcl.AsyncInterfaces`, `Microsoft.Win32.Registry`, `System.Security.AccessControl` | 6.0.0; 5.0.0; 6.0.1 | suporte transitivo da infraestrutura de testes |

**Consequências:** o runtime do jogo continua dependendo diretamente apenas do MonoGame e BCL. xUnit/MTP não entram no jogo. As ferramentas MGCB/editor são locais ao repositório, com versões explícitas no manifesto; o SDK oficial inclui seu runtime. Fontes e licenças de assets ficam no README. Inventariar novamente se o restore ou referências mudarem; a compatibilidade Android e a execução Windows permanecem sem validação nesta fase.

Na Fase 2, o projeto de testes passou a referenciar diretamente o pacote MonoGame DesktopGL 3.8.6 já aprovado, para usar `Point`, `Rectangle`, `Vector2` e `Matrix`. A referência privada da engine não fornece esses tipos transitivamente. Os testes continuam sem instanciar `Game`, device ou batch; as versões transitivas do MonoGame permanecem as de D009.

## D010 — Resolução virtual, display e coordenadas

**Contexto:** a Fase 1 foi aceita pelo proprietário, que autorizou continuar. A Fase 2 precisa de uma área interna fixa, pixels uniformes no modo padrão, câmera e conversões verificáveis, sem introduzir uma API gráfica própria.

**Decisão:** um `RenderTarget2D` interno, composto por `SpriteBatch` com `PointClamp`. `DisplayMetrics` é um valor fornecido pelo host com dimensões físicas, constituindo a seam de display sem provider genérico. `PresentationLayout` calcula o retângulo destino com aritmética inteira e produtos em `long`, preserva escala inteira por padrão e exclui barras nas conversões. No modo `fit`, a dimensão dependente é truncada ao pixel físico: a razão pode diferir por menos de um pixel nessa dimensão e os pixels podem ter espessuras desiguais. Dimensão zero suspende apresentação; a janela desktop corrige resize abaixo da área interna. Uma resolução interna nova exige reinício da demo ou nova instância de renderer, sem API dinâmica antecipada.

**Consequências:** barras opostas podem diferir em um pixel. Integer abaixo de escala 1 não recorta o mundo nem faz downscale implícito. O cálculo genérico de `fit` também funciona abaixo de escala 1, mas o host desktop continua impondo o mínimo aprovado. `Camera2D.Position` representa o canto superior esquerdo, em pixels; não adicionar zoom/rotação sem necessidade. Posição contínua é preservada, com arredondamento para o draw usando metades afastadas de zero; matriz e conversões usam a mesma posição. Testes de round-trip incluem câmera e barras, e não criam gráficos. Não foi introduzida interpolação ou alteração do timestep.

## D011 — Passes e propriedade dos recursos

**Contexto:** ordenar sprites de mesma profundidade pode mudar empates; uma fila própria ou render graph acrescentaria complexidade sem necessidade no protótipo.

**Decisão:** passes explícitos `Background`, `World`, `Foreground` e UI final. Usar `Deferred`, preservando ordem das chamadas dentro de cada passe e rejeitando camadas fora de ordem. O renderer possui target, batch e pixel branco; empresta device e assets. Reset marca recursos para recriação antes do próximo frame válido, sem descartá-los durante um passe. Novos recursos são preparados antes de substituir os anteriores; falhas parciais descartam o que já foi criado. `Dispose` remove o evento e pode ser chamado mais de uma vez.

**Consequências:** não há sorting, fila de comandos, pooling ou shader próprio. O jogo continua responsável por organização e conteúdo do mundo. A UI usa a resolução interna aprovada; fonte tamanho 8 cabe no padrão 480×270 sem trocar TTF/cobertura. A prova gráfica externa exercitou resize/reset, descarte e criação de um renderer com outra resolução, e validou pixels de camadas, câmera, UI e barras. Inspeção visual de vários tamanhos continua necessária.

## D012 — Demonstração de renderização

**Contexto:** a aceitação exige um mundo de teste e movimento da câmera, antes de input por ações, mapas e entidades.

**Decisão:** grade procedural de 96×64 tiles com linhas de um pixel, sprites quadriculados originais de 8×8 e um marcador de camada frontal. Tiles e resolução são configurados em um único JSON; para este padrão, o tile deve ser positivo e caber na área interna. Setas/WASD movem somente a câmera de teste; F2 alterna escala e F3 controla o overlay. Velocidade inicial de 60 pixels/s também vem do JSON. A câmera é limitada às dimensões desse mundo de demonstração.

**Consequências:** esses controles e limites pertencem ao jogo, sem antecipar os sistemas das fases 3–5. A textura procedural do jogo tem dono e tratamento de reset próprios; `ContentManager` permanece único para os assets compilados. Nenhuma nova biblioteca foi adicionada; o pacote MonoGame aprovado foi explicitado nos testes para os tipos matemáticos. O código original dos padrões não exige licença externa adicional.

## D013 — Ações do jogo e fonte de input

**Contexto:** o proprietário aceitou a Fase 2 e autorizou input e cenas. A seam Android de input passa a ser necessária, mas ainda não há demanda por eixos analógicos, gestos ou um framework de bindings.

**Decisão:** `ActionInput<TAction>` sobre enum definido no jogo, com estados atual/anterior, held/pressed/released e direção digital normalizada. `IInputSource<TAction>` captura ações mantidas; `KeyboardInputSource<TAction>` associa arrays de `Keys` a ações e copia a configuração recebida. Sem aliases no enum de ações ou versões mutáveis dos arrays compartilhados. No host, uma captura por update antes da lógica; perda de foco desabilita a fonte. Bindings são JSON carregado no startup, com nomes em English e validação explícita.

**Consequências:** outra fonte pode fornecer as mesmas ações digitais sem mudar as cenas, incluindo gamepad/touch. Não foi criado um segundo caminho de input, container ou event bus. Não há hot reload; o texto das instruções é dado separado e deve acompanhar mudanças de bindings. Movimento do personagem passa a usar setas/WASD conforme a Fase 3; a câmera livre da Fase 2 fica preservada em F4, com os mesmos eixos e velocidade configurável. Os dois modos de câmera pertencem à demo.

## D014 — Uma cena ativa e troca na fronteira do update

**Contexto:** são necessárias duas cenas e prova de ciclo de vida previsível, sem stack de cenas, transições animadas ou carregamento assíncrono.

**Decisão:** interface `IScene` e gerenciador proprietário de uma cena ativa e uma pendente. RequestChange transfere propriedade somente quando aceita; pedidos sobrepostos são rejeitados e o chamador mantém a candidata rejeitada. A troca ocorre no início de Update: Exit e Dispose da anterior, Enter da próxima, Update da ativa. Pedidos feitos por callbacks aguardam o próximo Update. Draw não aplica trocas. Enter com falha leva a Dispose da candidata, sem Exit; falha em Exit ainda executa Dispose da anterior. Dispose do gerenciador descarta também uma pendente ainda não ativada.

**Consequências:** o chamador trata falhas ou encerra; a cena anterior não é reconstruída implicitamente. As callbacks e o gerenciador usam um thread, sem reentrada de Update/Draw/Dispose. `TransitionCount` inclui a ativação inicial; a demo mostra trocas como esse valor menos um. A classe do jogo implementa a interface usando apenas API pública da engine, provando extensão por projeto sem referência reversa. Não há base Entity, ECS, reflection de tipos ou gerenciador duplicado de conteúdo.

## D015 — Prova de transições e estado provisório da demo

**Contexto:** a aceitação exige repetidas trocas com recursos/memória estáveis, e não apenas um teste determinístico com cenas falsas.

**Decisão:** `--scene-cycles N`, mutuamente exclusivo com `--frames`, usa o caminho real de troca da demo. Fazer 64 transições de aquecimento e N medidas, verificando uma ativação e uma textura de cena vivas após cada update. Coletar heap gerenciado com GC completo em checkpoints somente nesse diagnóstico, além de RSS. Não fixar tolerância de memória sem dados; imprimir as amostras para avaliação e falhar em contagem inválida ou interrupção. No descarte, cenas e texturas de cena devem chegar a zero.

**Consequências:** cada cena nova possui textura e inscrição de reset próprias, liberadas ao sair/descartar. Renderer e fonte permanecem compartilhados. O resultado observado está em PROGRESS.md; GC completo altera o timing e não deve ser confundido com perfil do jogo normal. O personagem verde é provisório, com velocidade 90 pixels/s e câmera ancorada abaixo do painel de diagnóstico. Posição e câmera reiniciam a cada ativação; persistência entre cenas não foi prometida nesta fase. Nomes dos dois cenários são dados UTF-8; cores e padrão técnico ficam no jogo. Animação, colisão e sistema de entidades permanecem nas fases 4, 5 e 6.

## D016 — Assets compartilhados e atlas regular

**Contexto:** a Fase 3 foi aceita e o proprietário autorizou a Fase 4. Já existe `Game.Content`; um cache paralelo duplicaria ownership sem requisito. O personagem precisa de frames sem bleeding, mantendo o teste procedural e as transições existentes.

**Decisão:** carregar o spritesheet uma vez no ContentManager existente e emprestá-lo às cenas através de `PlayerAssets`, junto com geometria e clips. O grupo não carrega recursos sob demanda nem os descarta. Introduzir apenas `SpriteSheet` na engine para geometria regular, sem referências a Texture2D. Exigir células completas, margem uniforme e espaçamento não negativos. Demo original de 16×16 por frame, com borda extrudada de 1 pixel, margem 1, espaçamento 2; manter Color, dimensões, alpha premultiplicado e desabilitar mipmaps no pipeline. Usar recortes exatos, PointClamp e posição inteira no draw.

**Consequências:** fonte e personagem vivem até o descarte de Game.Content; cada cena continua possuindo seu marcador procedural e o estado de reprodução, sem alterar o escopo dos contadores 1/1. Não adicionar AssetManager, atlas irregular, shader, filtros lineares ou nova dependência. A arte original fica no repositório com origem/hash no README; seu gerador experimental fica fora da produção e não é dependência do build. Prova gráfica separada confirmou reutilização pelo Content, resets, pixels dos recortes e descarte. A aprovação visual do movimento permanece necessária.

## D017 — Reprodução determinística e definições do jogo

**Contexto:** animação por frames exige estado independente por personagem, enquanto sequência e duração podem ser compartilhadas. A engine não deve conhecer nomes de direções nem o formato específico do personagem da demo.

**Decisão:** `AnimationClip` imutável copia índices, exige duração positiva uniforme e duração total representável em TimeSpan. `AnimationPlayer` compartilha o clip e guarda ticks por instância; troca de clip reinicia, repetição da mesma instância preserva o tempo, salvo restart explícito. Avanço usa soma em ulong e módulo/saturação, sem iterar frames. Sem loop, término só depois de toda a duração do último frame; o último frame permanece visível. O jogo lê JSON UTF-8 estrito fora do pipeline e valida índices contra o atlas; não adicionar leitor genérico na engine antes de surgir necessidade.

**Consequências:** dados usam `textureAsset`, `frameWidth`, `frameHeight`, `margin`, `spacing`, `clips`, `frames`, `frameDurationMilliseconds` e `loop`. Oito clips obrigatórios na demo: idle/walk para Down/Up/Left/Right, idle inicial para baixo, caminhada inicialmente 100 ms por frame. Na diagonal, pose vertical; em câmera livre, idle na última direção. Essas são premissas locais da demo, sem contrato na engine. Não há hot reload, eventos, duração por frame, interpolação ou integração com Entity antecipada. Testes cobrem limites de tempo, overflow, loop, término, reinício e independência de instâncias sem construir gráficos.

## D018 — Subset Tiled e dados imutáveis

**Contexto:** o proprietário aceitou a Fase 4 e autorizou a Fase 5. O [formato JSON oficial](https://doc.mapeditor.org/en/stable/reference/json-map-format/) possui mais recursos que o protótipo precisa. Os [GIDs](https://doc.mapeditor.org/en/stable/reference/global-tile-ids/) incluem flags e pertencem às faixas firstgid de cada mapa.

**Decisão:** implementar o subset aprovado em D005 com JsonDocument/BCL, sem biblioteca externa. Separar dados sem gráficos, leitor e renderer. Mapas finitos orthogonal/right-down, tile layers completas em arrays, múltiplos atlas embutidos do mesmo tamanho de tile, pontos/retângulos sem rotação e propriedades primitivas string/bool/int/float. Exigir células completas, firstgid inicial 1 e faixas sem sobreposição; rejeitar as quatro flags superiores. Reconhecer explicitamente os campos/metadata aceitos; campos desconhecidos ou duplicados falham com origem/contexto. renderLayer string agrupa background/world/foreground, com default background e ordem do arquivo dentro do grupo. Desenhar apenas células visíveis e tiles parciais, com visible/opacity, sem offsets, parallax ou blend especial.

**Consequências:** não adotar schema completo do Tiled, DTOs para recursos não usados, reflexão de tipos ou mapa/editor próprio. Propriedades clonadas sobrevivem ao descarte do JsonDocument. As restrições completas estão no README/ARCHITECTURE; novas exportações com campos não reconhecidos exigem revisão explícita do leitor. Metadados editoriais reconhecidos não afetam o runtime. As texturas continuam sob Content; TileMapRenderer só as empresta. Atlas de terreno original, com a mesma proteção de margem/PointClamp/sem mipmaps adotada em D016. Nenhuma dependência nova.

## D019 — Grade sólida e movimento por eixos

**Contexto:** obstáculos de tiles exigem resposta previsível, contato de bordas correto e proteção contra atravessar paredes em um deslocamento grande. AABB e vetor de movimento podem ter valores fracionários.

**Decisão:** pré-calcular a união booleana de solid: bool em todas as camadas, inclusive ocultas; exterior do mapa é sólido. IsBlocked consulta a grade; Move exige posição inicial livre e resolve X antes de Y, varrendo as células atravessadas. Usar cálculos intermediários em double e arredondar a saída float para não ultrapassar o deslocamento/ponto de contato calculado. Contato de bordas é livre, sem epsilon arbitrário. Demo usa a AABB do frame completo (16×16) e velocidade/movimento normalizado já existentes.

**Consequências:** deslizamento pelo eixo livre e prevenção de tunneling por eixo, sem substeps no runtime ou biblioteca de física. Não promete trajetória diagonal contínua, formas arbitrárias, empurrar entidades ou recuperar corpos já embutidos. Não adicionar pooling ou estruturas especializadas. Testes incluem corpos fracionários, deslocamentos extremos, células não quadradas, corpos maiores que tiles e comparação com referência independente em mapas determinísticos. O ajuste conservador pode diferir do deslocamento ideal em até um passo representável de float; evita sobreposição sem alegar ganho de desempenho.

## D020 — Áreas da demo e ownership preservado

**Contexto:** a aceitação exige mapa explorável e transições definidas nos dados, preservando animação, controles, cenas e diagnósticos anteriores. Duas áreas pequenas não justificam streaming ou cache paralelo de conteúdo.

**Decisão:** carregar Courtyard.tmj/Room.tmj no início, registrados em mapFiles na mesma ordem de sceneNames. tileSize é a expectativa configurada; conferir os metadados obrigatórios do Tiled contra ela. O jogo interpreta mapId, spawns como pontos e transitions como retângulos com targetMap/targetSpawn, exigindo destinos válidos e entrada livre, fora de portais. contentAsset string no tileset liga o PNG do editor ao XNB do ContentManager existente. Compartilhar mapas/texturas por toda a sessão e manter somente estado de animação/posição e marcador procedural por cena. Pedido de portal aplica no próximo Update; Tab/scene-cycles tem prioridade e cancela pedido pendente. Sprite usa o mesmo arredondamento da câmera no draw.

**Consequências:** toda a política de portal/spawn fica no jogo, sem referências reversas ou novo sistema de entidades. Objetos invisíveis são ignorados pela demo; tipos adicionais permanecem dados disponíveis para o jogo. Sem hot reload, persistência de posição entre áreas ou carregamento sob demanda. A fonte de input opcional do host é emprestada pela interface existente, usada em diagnóstico gráfico externo com rota automatizada, sem injeção de teclas. Tiled não está instalado; mapas originais foram escritos no formato documentado, sem inventar versão instalada do editor. Logs/provas gráficas temporários ficam fora da produção. O aceite de colisão, câmera e sensação de movimento permanece manual.

## D021 — Entidades por composição e estado persistível

**Contexto:** o proprietário aceitou a Fase 5 em 02/11/2026 e autorizou entidades/interações. Identidade e posição precisam de um ciclo de vida simples, sem acoplar recursos/animação ao estado a salvar posteriormente.

**Decisão:** Entity selada com ID imutável, posição finita e tamanho positivo de definição. EntityCollection registra instâncias em uma coleção por vez, preserva inserção, busca por ID ordinal e desativa em Remove/Clear, sem possuir recursos. Add rejeitado não transfere registro. EntityState imutável guarda somente Id/X/Y, com captura explícita e restauração por ID, mantendo tamanho/ativação. Compor personagem e NPC no jogo, usando as APIs públicas e snapshots próprios para o contador de interação.

**Consequências:** sem ECS, hierarquia de entidades, callbacks genéricos, DI ou asset manager adicional. Snapshots alocam somente quando solicitados e têm round-trip JSON testado; temporizadores, seleção, animação e texturas ficam fora deles. ID player é reservado no jogo; entityId de NPC vem dos mapas e precisa ser único entre áreas. A política D020 de reiniciar estado por cena permanece: captura/restauração prepara a Fase 8, sem antecipar save/load. A cena possui registros/comportamentos; Content possui texturas, e PlayerAssets compartilha clips gerenciados.

## D022 — Interação e NPC mínimo da demonstração

**Contexto:** a aceitação pede interação com resposta visível antes do diálogo da Fase 7. É necessário um critério de alvo determinístico e um comportamento simples que prove entidade, animação e posição integradas.

**Decisão:** InteractionQuery por distância entre bordas de AABBs, alcance inclusivo, candidatas ativas na mesma coleção, desempate por ID ordinal. No jogo, E/Enter usa pressed, faz chamada direta ao NPC e mostra responseText no rodapé existente por três segundos; alcance inicial de 24 pixels, ambos configuráveis. Câmera livre desabilita interação. NPC definido no Tiled patrulha horizontalmente 16 pixels a 12 pixels/s, para perto do jogador/durante resposta e olha por eixo predominante. Corredor precisa estar livre. Usar a textura original já carregada com tint/contorno; não criar asset novo.

**Consequências:** sem event bus, árvore de comportamento, pathfinding, foco de UI, wrapping ou diálogo antecipado. Interação não exige direção/linha de visão e não há colisão entre entidades; são limites explícitos desta demo. O contador é persistível, enquanto a mensagem/realce/tempo são transitórios. Updates seguem dados; draw usa Y dos pés e ID em array separado, sem alocação por ordenação observada no smoke. Contadores agora incluem entidades ativas, com 2 na demo e zero no descarte. Testes determinísticos e prova com input controlado verificam lifecycle, hold, alcance, snapshot, patrulha e troca de áreas; sensação/nitidez e legibilidade continuam com o proprietário.

## D023 — Layout medido e diálogo linear em dados

**Contexto:** o proprietário aceitou a Fase 6 e autorizou UI/diálogo. A fonte e o passe screen-space já existem. A caixa precisa mostrar textos brasileiros inteiros, inclusive falas maiores que sua altura, sem introduzir uma biblioteca de UI.

**Decisão:** TextWrapper puro recebe medida da string inteira, preserva parágrafos e quebra palavras longas por elementos Unicode completos. DialogueSession puro controla páginas copiadas, avanço e fechamento. O jogo mantém DialogueCatalog/DemoDialogue: Data/dialogue.json com id/speaker/lines, referência dialogueId nos NPCs, normalização NFC e validação de cobertura, largura/altura e campos. Preparar todas as páginas no carregamento usando SpriteFont.MeasureString; cachear corpo e geometria. O MonoGame 3.8.6 instalado oferece SpriteFont.MeasureString(string) e LineSpacing, conferidos em XML e compilação. Desenhar a caixa por último no passe UI interno, com fonte/pixel existentes e indicador de página.

**Consequências:** nenhum asset, dependência ou ContentManager adicional; nenhum widget framework. Corpo não é truncado, e falas longas são paginadas. Largura de um grapheme que não cabe ou glyph ausente falha com contexto, sem substituição silenciosa. Layout aloca no carregamento e sessão/indicador podem alocar em abrir/avançar; draw estável reutiliza dados. Resize da janela não muda a resolução/layout internos. Conversas são lineares; escolhas, typewriter e controles de pointer aguardam necessidade real.

## D024 — Foco modal e liberação de ações

**Contexto:** E/Enter abre e também avança; Esc antes encerrava o jogo. Encaminhar a mesma borda a UI e gameplay poderia pular página, reabrir conversa ou executar movimento/troca de área no fechamento.

**Decisão:** consultar foco no início do update, processar UI antes do mundo e pular SceneManager.Update enquanto modal. GameplayInputGate bloqueia também o frame de fechamento e aguarda liberação de todas as ações relevantes (movimento, interação/avançar, Exit, Tab, F4), retomando no update seguinte. Cancelar por Esc tem prioridade; confirmar a última página fecha. F2/F3, resize e fechamento da janela continuam globais. Portal pendente tem prioridade sobre abrir diálogo, e scene-cycles não inicia conversas.

**Consequências:** jogador, NPCs, câmera, animação e temporizadores pausam durante conversa/barreira; entrada e draw continuam. A interação/contador e retorno breve D022 permanecem: o rodapé reaparece ao fechar, e seus três segundos usam updates de gameplay. Não salvar sessão/foco; fechar no descarte do host. É uma barreira booleana para o modal atual, sem DI, event bus, stack de UI ou segundo caminho de input. O bloqueio conservador exige soltar teclas antes de retomar, com instrução visível no rodapé; é uma escolha explícita para evitar ações residuais. Testes e prova do host cobrem abertura, hold, último avanço, cancelamento, resize e retomada.

## D025 — Dois canais de áudio com ownership explícito

**Contexto:** o proprietário confirmou a Fase 7 e autorizou áudio/persistência. A demo precisa de um loop curto e um efeito por conversa, sem músicas longas ou polifonia. As APIs SoundEffect.CreateInstance, SoundEffectInstance.IsLooped/Volume/State/Play/Pause/Resume/Stop/Dispose e NoAudioHardwareException foram conferidas no XML do MonoGame 3.8.6 instalado e em compilação/runtime. O pipeline instalado oferece WavImporter e SoundEffectProcessor.

**Decisão:** AudioChannel reutilizável possui uma instância e empresta o clip. DemoAudio possui dois canais de sessão, clips originais PCM processados pelo MGCB/Game.Content já existente. Usar SoundEffect loopado para oito segundos de música em memória; rejeitar MediaPlayer global e uma abstração de streaming sem necessidade atual. Volume inicial música/efeitos 0,10/0,35, mudança de 0,10 por F6/F7 com retorno a zero após 1; F8 mute. Player-facing strings em settings.json, sem mixer global ou mudanças no volume do desktop. Iniciar play só no primeiro update ativo, após restaurar ajustes do save; pausar música/parar efeito ao perder foco, retomar música ao retornar. Ausência de hardware permite modo silencioso; erro de conteúdo não é ocultado.

**Consequências:** no máximo duas vozes da demo, efeito reiniciado sem sobreposição; música permanece carregada entre áreas. MonoGame/OpenAL já eram dependências aprovadas/transitivas, sem pacote novo. Instâncias são descartadas antes do Content; carregar parcialmente descarta instâncias já criadas. Música longa/streaming, fade, mixer e vozes simultâneas aguardam requisito concreto. Clips originais sem licença externa estão inventariados no README. A saída PipeWire observada estava muda/0%; não alterada. A prova verifica estados nativos, e a audição/junção do loop permanece aceite humano.

## D026 — Slot JSON atômico e localização de storage

**Contexto:** o diretório do executável não é gravável em todas as instalações e Android exigirá diretório próprio. Uma interrupção durante escrita não deve deixar um JSON parcial publicado. Conferidos os APIs instalados do .NET 10 e a documentação de [LocalApplicationData](https://learn.microsoft.com/en-us/dotnet/api/system.environment.specialfolder?view=net-10.0) e [File.Move com overwrite](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0). O [código de referência Unix do .NET 10](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/IO/FileSystem.Unix.cs) usa rename com overwrite; o fallback entre filesystems faz cópia/remoção, justificando temporário no mesmo diretório. O filesystem desta máquina foi exercitado, sem alegar teste de Windows ou durabilidade de diretório após corte de energia.

**Decisão:** IStorageLocation fornece diretório absoluto. DesktopStorageLocation no jogo resolve LocalApplicationData/CCChaos/Demo, com override --save-directory absoluto para testes/usuário; nenhum path de plataforma na engine. JsonSaveStore<T> síncrono, um escritor local, limite 1 MiB padrão, envelope version/data UTF-8 estrito e versão reconhecida antes de payload. Escrita CreateNew em temporário único no mesmo diretório, Flush(true)/fechamento e File.Move(overwrite:true); limpar apenas temporário adquirido pela operação. Leitura não altera nada. Resultados tipados para falhas esperadas, sem capturar erros de programação na serialização.

**Consequências:** evita publicar escrita parcial, preserva slot nas falhas anteriores à publicação e não apaga órfãos alheios. Atomicidade depende do filesystem local; não garante perda de energia, múltiplos escritores, backup ou migração. Android implementará localização usando diretório próprio quando tiver projeto/plataforma; não criar isso agora. Pequenos I/Os pontuais podem bloquear/alocar no evento; medir antes de adicionar threads. Nenhuma dependência nova.

## D027 — Snapshot da área ativa e aplicação validada

**Contexto:** a aceitação pede salvar estado pequeno/reiniciar/restaurar. D020/D021 mantêm reinício de áreas a cada visita e snapshots separados do runtime. Ainda não existe schema de save publicado que precise migração; não inventar conversões de versões históricas.

**Decisão:** versão 1 salva areaId, player id/x/y, npcs entity/interactionCount e audio volumes/mute. Um slot save.json, F5 explícito, load no startup e F9; sem autosave ao sair. Preservar reinício de áreas por Tab/portal: não guardar snapshots de todas as áreas. Rejeitar schema inválido/ambíguo, IDs/conjunto desconhecidos, posição obstruída/fora do mapa, jogador sobre portal, contador negativo e volumes inválidos antes de alterar cena/áudio. Saturar contador no limite int para manter conversas possíveis. Load válido tem prioridade sobre Tab/portal; construir estado antes de Enter, pular primeiro update e posicionar câmera follow. F5/F9 respeitam foco modal/liberação, e F5 não captura sobre portal. Scene-cycles ignora saves e não escreve.

**Consequências:** snapshot não guarda assets, câmera livre, diálogo/foco, timers, orientação ou progresso da patrulha. Falha de load mantém sessão; no startup usa padrão. Arquivo inválido/antigo/futuro permanece intacto até eventual F5 explícito do usuário; sem sobrescrita automática. Versão incompatível retorna aviso, sem migração ou recuperação destrutiva. A lógica de área/NPC pertence ao jogo; engine fornece somente envelope/IO e estados de entidade existentes. Premissas pequenas e documentadas evitam um sistema geral de persistência de mundo antes de existir um jogo que o exija.

## D028 — Perfil da demo e decisão de não otimizar sem gargalo

**Contexto:** o proprietário aceitou a Fase 8 em 02/11/2026 e autorizou preparação de release. Smokes anteriores não cobrem movimento/colisão/câmera/diálogo por tempo suficiente; a execução simultânea de duas provas na Fase 8 também teve bloqueio inicial não isolado.

**Decisão:** --profile N (1800–36000 draws), fonte de ações no jogo com ciclo de 1200 polls específico aos mapas/defaults existentes. Validar movimento/contato, modal, câmera e contadores, separar janelas estáveis dos eventos/aquecimento e ignorar save/teclado reais. Reutilizar medidores existentes; CPU/bytes por callback e intervalos reais com média, nearest-rank p95 e máximo. Buffers alocados antes do loop; relatório JSON após Game.Dispose, com GC/memória capturados antes da formatação. Executar uma prova gráfica por vez, Release sem debugger.

**Consequências:** nada muda na API pública da engine, timestep, camadas ou gameplay interativo. O perfil aloca buffers, portanto sua memória inclui instrumentação; FPS/UPS são contados separadamente. Roteiro depende dos dados originais e falha explicitamente se mudanças impedirem seus cenários. Perfil interrompido retorna código 1; parâmetros inválidos, 2. Resultados não representam GPU, mundos maiores, todos os frames abaixo do orçamento ou outro hardware. Nas janelas observadas não houve alocação e callbacks ficaram abaixo do orçamento; picos reais de cadência ficam documentados, sem causa inventada nem otimização/refatoração especulativa.

## D029 — Distribuição por pastas com runtime fixado

**Contexto:** é preciso reproduzir linux-x64/win-x64 no host Linux, manter dados externos e permitir execução sem SDK do jogador. O [MonoGame documenta cross-publish DesktopGL](https://docs.monogame.net/articles/getting_started/platforms.html), e a [publicação .NET](https://learn.microsoft.com/en-us/dotnet/core/deploying/) distingue self-contained de framework-dependent. SDK 10.0.403 instalado declara LatestRuntimeFrameworkVersion 10.0.14; essa versão já executava no desenvolvimento. A inspeção do publish mostrou que os avisos do runtime pack não foram copiados automaticamente.

**Decisão:** scripts/publish.sh com Release, RID explícito, self-contained e RuntimeFrameworkVersion=10.0.14. Saídas novas, sem limpeza de diretório existente, manifestos relativos SHA-256 ordenados. Preservar Optimize/Deterministic do SDK e JIT/tiered defaults medidos; não adotar trimming, single-file, AOT/ReadyToRun ou a alteração de tiered compilation sugerida pelo guia MonoGame sem necessidade demonstrada. Copiar Content/Data/README e avisos originais das dependências; script copia os dois avisos do runtime pack resolvido. DEPENDENCY-NOTICES.txt inclui MonoGame/SDL/NVorbis/OpenAL Soft e referências exatas das fontes. Sem dependência nova ou atualização de pacote.

**Consequências:** pastas maiores (~85 MiB por RID), porém inspecionáveis, com bibliotecas dinâmicas separadas e JSON fora do pipeline. Runtime incluído ainda depende do OS/driver e bibliotecas de sistema; não prometer Windows antigo a partir do requisito isolado do MonoGame. Publicar Windows no Linux não comprova execução Windows. Reprodutibilidade usa o mesmo commit/inputs e toolchain; SDK inclui SourceRevisionId na versão informativa, e hashes entre commits diferentes podem mudar. Política de atualização do runtime permanece explícita: futuras atualizações exigem decisão/build/test/publicação, não roll-forward silencioso no pacote.

## D030 — Android documentado sem implementação antecipada

**Contexto:** as seams de input/display/storage estão implementadas, mas a demo ainda abre JSON por paths desktop e inicializa janela/CLI desktop. Criar agora outro projeto ou serviço geral aumentaria superfície sem poder testar dispositivo.

**Decisão:** manter D002 e os fontes compartilháveis, documentar em ARCHITECTURE.md o projeto Android separado, compilação contra pacote próprio, Activity/lifecycle, touch/foco, métricas físicas/área útil/orientação, diretório privado e leitura de JSON por streams de assets. O método TitleContainer.OpenStream(string) está no XML instalado 3.8.6; isso não prova runtime Android. Assets precisam ser processados para a plataforma, e linker/JSON por reflexão precisa ser verificado no release móvel. Orientação, controles visíveis e eventual autosave dependem de decisão do jogo quando Android entrar no escopo.

**Consequências:** nenhuma instalação, novo pacote, quarto seam genérico, abstração de arquivos ou refatoração preventiva nesta fase. As três seams reduzem acoplamento mas não resolvem automaticamente lifecycle/empacotamento. Não declarar compatibilidade de binário/XNB ou desempenho móvel sem compilação e execução reais. Windows continua com checklist explícita do proprietário; ausência de remote impede assumir workflow de CI hospedado.

## D031 — Preservar ownership durante callbacks de transição

**Contexto:** revisão posterior ao checkpoint de release reproduziu três falhas: RequestChange aceitava a própria cena dentro de Enter/Exit/Dispose, ou o destino já reservado durante Exit/Dispose da anterior. Current/pending ficam vazios em parte da troca, permitindo transferir a mesma instância outra vez e posteriormente reutilizá-la após Dispose. Isso viola o ownership de D014.

**Decisão:** reservar duas referências internas durante transição/liberação e rejeitar os mesmos objetos em RequestChange. Limpar as reservas em finally; preservar Current e a ordem Exit/Dispose/Enter/Update, sem alterar assinaturas públicas. Pedidos de outra cena dentro de Enter/Exit continuam deferidos. Cinco casos novos de teste verificam rejeições e transições legítimas.

**Consequências:** correção do contrato existente, sem aceitar como uso válido uma transferência duplicada de ownership. Sem estado global, alocações por frame, coleção histórica de cenas ou abstração adicional. Testes reproduziram a falha antes da correção; não afirmar execução Windows por causa desta verificação determinística.

## D032 — Validação manual adiada e definição de próximo marco

**Contexto:** o proprietário informou que não testará os pacotes agora, mas autorizou continuar; em seguida escolheu definir o próximo marco da engine.

**Decisão:** manter Fase 9 e execução Windows pendentes, sem tag phase-9 nem aceite presumido. Prosseguir com correções verificáveis e registrar uma proposta pequena de próximo marco em PROGRESS.md. A escolha de definir o marco não é aprovação de implementar um novo jogo, porte Android ou mudança de escopo.

**Consequências:** não repetir checks já aprovados sem mudança/falha nova. A correção de lifecycle exige regressão e novo pacote em diretório distinto, preservando artefatos anteriores. O próximo marco precisa de aceite do proprietário antes de implementação; a pendência Windows pode continuar registrada durante esse planejamento.

## D033 — Plano 3.0 adotado e auditoria da fundação

**Contexto:** o proprietário entregou o Plano 3.0 consolidado em 08/11/2026. O repositório tinha as Fases 0–8 aceitas e a Fase 9 preparada, sem aceite/tag; a proposta anterior de um segundo jogo consumidor aguardava aprovação. O Plano 3.0 substitui instruções de roadmap conflitantes e exige auditoria de compatibilidade antes da Fase 10.

**Decisão:** adotar o Plano 3.0 como referência ativa e não recriar fases aceitas. Registrar a auditoria em PROGRESS.md. Manter a Fase 9 sem tag até decisão do proprietário sobre a execução Windows/conferência manual. Considerar a Fase 10 (renderização avançada) como próximo marco, mas não iniciar sua implementação sem autorização explícita. A proposta anterior de segundo jogo consumidor fica superada e não autorizada.

**Consequências:** nenhuma mudança de código, dependência, backend ou API pública nesta auditoria. A lacuna da Fase 10 é confirmada: ordenação de profundidade apenas local à demo, sem sprite alto/multi-tile nem oclusão dinâmica. As lacunas de mundo persistente, ações, relógio, navegação e UI pertencem às fases seguintes. Builds, 169 testes e smoke atuais permanecem a linha de base; qualquer implementação da Fase 10 exige aceite do escopo e verificação visual do proprietário.

## D034 — Aceite da Fase 9 com limitação Windows e autorização da Fase 10

**Contexto:** o proprietário revisou a auditoria de 08/11/2026 e respondeu às duas decisões pendentes: aceitou a Fase 9 com a limitação documentada e autorizou o escopo mínimo da Fase 10. A execução Windows e a conferência manual naquele OS nunca foram realizadas; apenas o build/cross-publish do pacote foi verificado.

**Decisão:** registrar o aceite da Fase 9 no estado efetivamente verificado (builds/testes Debug e Release, perfis Linux e da pasta publicada, smoke publicado, inspeção de manifestos/avisos) e criar a tag `phase-9`. Manter a checklist Windows como validação futura recomendada, sem alegar execução ou compatibilidade de runtime Windows. Autorizar a Fase 10 com escopo mínimo: helper determinístico de ordenação por Y dos pés com desempate estável, prova de um sprite alto/multi-tile com colisão separada da área visual, personagens e objetos no mesmo fluxo ordenado, oclusão pela camada foreground, testes puros, smoke e checklist visual. Reutilizar `SpriteBatch`, `SpriteRenderer` e os passes Background/World/Foreground existentes.

**Consequências:** `phase-9` deixa de estar bloqueada; a ausência de verificação Windows permanece limitação explícita e não vira aceite presumido. A Fase 10 pode ser implementada incrementalmente, mas não recebe tag `phase-10` antes da verificação visual do proprietário. O trabalho para antes da Fase 11. Sem ECS, física, shader, render graph, dependência nova ou Android.

## D035 — Ordenação de profundidade, sprites altos e oclusão na Fase 10

**Contexto:** o proprietário autorizou o escopo mínimo da Fase 10 em D034. A demo precisava provar que personagens podem mover-se na frente e atrás de objetos altos sem instabilidade de ordenação, sem novo backend gráfico, shader, render graph ou dependência nova.

**Decisão:**
1. Criar na engine `DepthSortKey` e `DepthSort` em `CCChaos.Engine.Rendering`, ordenando puramente por `FeetY` (float), `Id` (string ordinal), `PartIndex` (int) e `Sequence` (int). A estrutura é pura, sem referências ao MonoGame, e testável por testes de unidade determinísticos.
2. Manter a separação estrita entre limites visuais, pegada física (footprint) e colisão: props altos (como a árvore 16×48 com footprint 16×16) são definidos em `Data/props.json` e posicionados via camada de objetos Tiled (tipo `prop`). A colisão permanece restrita aos tiles da pegada na camada de obstáculos do mapa.
3. No jogo, unificar personagens e props no mesmo buffer pré-alocado `_drawOrder` em `DemoScene`, ordenando com `DepthSort.Compare` antes do passe de entidades. A camada de overhang (Foreground) estática é desenhada após o passe ordenado.
4. Preservar o roteiro de benchmarks de `DemoPerformanceRun` e a suite de transições de cena `--scene-cycles 1000`.

**Consequências:** zero alocações por frame na ordenação e no desenho de props. A engine fornece apenas a chave e a comparação; o jogo gerencia as coleções e os recortes visuais. A árvore foi posicionada em `Courtyard.tmj` e `Room.tmj` de forma a permitir passagem livre na frente e atrás para conferência visual sem colidir com os caminhos fixos do roteiro de perfil da Fase 9.

## D036 — Aceite da Fase 10 e autorização da Fase 11

**Contexto:** o proprietário realizou a validação visual interativa da Fase 10 (passagem de personagens atrás e na frente da árvore, colisão na base e oclusão estática por beirais) e autorizou continuar.

**Decisão:** registrar o aceite da Fase 10, criar a tag `phase-10` e autorizar o início do planejamento e implementação da Fase 11 (Mundos Mutáveis e Objetos Persistentes), conforme definido no Plano 3.0.

**Consequências:** a Fase 10 está formalmente concluída e aceita. A Fase 11 abordará a separação entre definições estáticas de mapa (`MapAssets`/`TileMap`), estado ativo em tempo de execução e estado persistente mutável (remoção/inserção de objetos, atualização de ocupação/colisão e preservação entre trocas de cena e ciclos de save/load).

## D037 — Mundos Mutáveis, Colisão Dinâmica e Persistência de Objetos na Fase 11

**Contexto:** a Fase 11 autorizada pelo proprietário exige modificar o mundo em tempo de execução (colocar e remover objetos simples, atualizar colisão e ordenação imediatamente), preservar essas modificações entre transições de áreas e salvamentos/carregamentos, mantendo os arquivos `.tmj` autorados do Tiled estritamente imutáveis. Na Fase 10, os props autorados tiveram seus footprints gravados na camada estática `Obstacles` do mapa, de forma indistinguível de paredes permanentes.

**Decisão:**
1. **Colisão Compositora e Fonte Abstrata (`ICollisionSource`):** criar a interface `ICollisionSource` em `CCChaos.Engine.Collision` implementada por `TileMap` e `DynamicObstacleGrid`. Estender `TileCollision` para aceitar `ICollisionSource`, mantendo total retrocompatibilidade com sobrecargas de `TileMap`.
2. **Grade Dinâmica (`DynamicObstacleGrid`):** decorar o mapa base estático rastreando contagens de bloqueadores por célula (`int[] _dynamicBlockers`) para garantir que múltiplos bloqueadores independentes possam coexistir sem que a remoção de um anule indevidamente a colisão do outro. Fornecer `IsSolid`, `IsOccupied`, `CanPlace`, `AddObstacle`, `RemoveObstacle` e `ClearDynamicObstacles`.
3. **Diferimento da Remoção de Props Autorados:** como a camada `Obstacles` do Tiled não distingue props de terreno permanente, anular cegamente colisões no mapa base destruiria a integridade física do mundo. A remoção de props autorados fica explicitamente diferida até que camadas autoradas conscientes de propriedade sejam introduzidas em fases futuras. Apenas objetos criados em tempo de execução são removíveis.
4. **Estado Persistente (`WorldState`, `AreaWorldState`, `PlacedObjectState`):** criar estruturas puras de dados em `CCChaos.Engine.World`. O jogo (`DemoGame`) possui a instância de `WorldState`, que sobrevive ao descarte de instâncias de `DemoScene`. Cada área mantém seu conjunto de objetos com IDs estáveis (`placed.{AreaId}.{X}.{Y}.{Seq}`) e sequenciamento resiliente a restaurações (`Restore`).
5. **Integração na Demonstração (`CCChaos.Game`):**
   - Ações `PlaceObject` (P) e `RemoveObject` (X), direcionadas à célula à frente do jogador via `DemoCharacter.FacingDirection`.
   - Validação atômica e estrita contra limites do mapa, solidez do terreno, ocupação dinâmica, AABB do jogador (evitando travamentos), AABBs e corredores de patrulha de NPCs, portais de transição e pontos de spawn protegidos.
   - Buffer de renderização em `DemoScene` com crescimento controlado via `Array.Resize` nas mutações e ordenação na fatia ativa via `Array.Sort(_drawOrder, 0, _drawCount)` e `IComparable<DrawItem>`, mantendo zero alocações por frame em estado estável.
6. **Persistência e Retrocompatibilidade de Save/Load:**
   - Adicionar `AreaSaveData[]? Areas` opcional em `DemoSaveData` (versão 1), permitindo carregamento transparente de saves antigos da Fase 10.
   - Validação estrita ao carregar: integridade de áreas, props conhecidos, limites, solidez do terreno base, ausência de sobreposição mútua e colisão com a posição salva do jogador. Rejeição segura de saves corrompidos sem destruição dos dados do usuário.

**Consequências:** zero alocações por frame em estado estável confirmadas por perfil (`--profile 1800`), integridade de memória atestada em 1000 trocas de cena (`--scene-cycles 1000`), 201 testes unitários aprovados em Debug e Release, e arquivos `.tmj` originais totalmente preservados.

## D038 — Aceite da Fase 11 e preparação da Fase 12

**Contexto:** o proprietário realizou a validação manual interativa da Fase 11 (colocação e remoção de objetos, colisão imediata, passagem na frente/atrás da árvore colocada, persistência multi-área via Tab e persistência de save/load via F5/F9) e autorizou formalmente a continuidade ("Tudo testado e funcionando. Continue").

**Decisão:** registrar o aceite formal da Fase 11, criar a tag `phase-11` e aguardar a entrega do prompt específico da próxima fase pelo proprietário, preservando o modelo acordado de desenvolvimento fase a fase com prompts revisados individualmente.

**Consequências:** a Fase 11 está formalmente aceita e tagueada como `phase-11`. O repositório permanece em estado íntegro, limpo, com 201 testes unitários aprovados em Debug e Release, e zero alocações por frame em estado estável. Nenhuma fase subsequente será implementada sem o prompt específico fornecido pelo proprietário.

## D039 — Ações contextuais e targeting na Fase 12

**Contexto:** o prompt revisado da Fase 12 exige converter ações de teclado/mouse em alvos espaciais reutilizáveis sem implementar farming, mining, combate ou um pipeline genérico de ferramentas. A fase deve preservar as mutações, a persistência, a colisão e a propriedade de recursos da Fase 11.

**Decisão:** combinar fontes físicas antes de `ActionInput`, que permanece o único rastreador de bordas; resolver tiles, entidades e objetos colocados com `TargetResolver` escopado à cena/área ativa; manter elegibilidade, mutações e feedback de demo no jogo. Coordenadas de cursor passam pela apresentação e pela câmera já existentes. A seleção transitória não altera o save e é revalidada antes de uso. Autoria Tiled permanece imutável e seus props não se tornam removíveis.

**Consequências:** P/X mantêm o fluxo direcional e validações existentes; clique esquerdo inspeciona alvos dentro do alcance e exibe seus IDs no rodapé. Builds Debug/Release foram aprovados sem warnings; 244 testes passaram em ambas as configurações. Smoke, perfil Release de 1800 draws e 1000 trocas de cena passaram; o perfil mediu zero bytes em update/draw nas quatro janelas estáveis e o descarte terminou em 0/0/0. O aceite manual e a tag `phase-12` foram registrados posteriormente em D040; esta decisão não registra validação visual ou interação manual.

## D040 — Aceite formal da Fase 12

**Contexto:** após o commit `d30ff5c`, o proprietário confirmou que a inspeção por mouse funciona. Em seguida declarou a Fase 12 confirmada e autorizou explicitamente a criação da tag `phase-12`.

**Decisão:** registrar o aceite formal da Fase 12 e a tag anotada `phase-12`, sem transformar a confirmação específica da inspeção em evidência independente dos demais testes manuais.

**Consequências:** `phase-12` aponta para `005fa43`, o commit de documentação da fase; a implementação está em `d30ff5c`. O aceite formal foi registrado posteriormente neste documento, no commit de aceite da Fase 13. O aceite é do proprietário; os testes automatizados e observações manuais documentados continuam delimitados às evidências disponíveis.

## D041 — Clock autoritativo da Fase 13B

**Contexto:** a auditoria 13A confirmou que MonoGame já fornece atualizações fixas de 60 Hz e `GameTime.ElapsedGameTime`, mas não há clock autoritativo. `DemoGame` já possui a sessão e o gate existente suspende updates de mundo durante diálogo.

**Decisão:** adicionar `SimulationClock` na engine, com tempo inteiro em ticks de 100 ns, avanço por razão racional e resto preservado, pausa/retomada e snapshot serializável validado. `DemoGame` possui o clock por sessão e avança uma vez por update de gameplay com taxa 600/7. A condição de avanço coincide com `SceneManager.Update`; nenhuma mudança é feita no timestep, loop MonoGame, save ou comportamento de foco. Calendário, scheduler, persistência do clock e progressão inativa ficam fora desta etapa.

**Consequências:** testes puros cobrem conversão, particionamento equivalente, pausa, tempo zero/negativo, overflow, restauração e independência de desenho/transições. Builds Debug/Release e smoke são registrados em `docs/PROGRESS.md`. A taxa de demonstração e o estado transitório de pausa são decisões do jogo/sessão; `SimulationClockState` registra taxa e resto, mas ainda não integra o save.

## D042 — Fronteiras temporais e scheduler one-shot da Fase 13C

**Contexto:** a especificação da Fase 13 exige suporte de agendamento no Master Plan, mas rejeita um scheduler generalizado. O clock da 13B já oferece ticks monotônicos; a demo precisa provar uma interpretação de fronteira sem introduzir calendário ou gameplay.

**Decisão:** adicionar `SimulationScheduler` como fila runtime one-shot, com ordenação por vencimento e sequência de registro, intervalo `(anterior, atual]`, callback transitório e propagação explícita de erros. Limitar despacho a 256 por chamada e pendências a 4096; backlog permanece observável e é processado em chamadas seguintes. A demo agenda uma única fronteira diagnóstica em uma hora simulada e produz uma notificação/flag do jogo.

**Consequências:** não há cancelamento, recorrência, persistência de callbacks, event bus ou regras de calendário. Saves e estado temporal por área permanecem inalterados; isso fica para 13D.

## D043 — Persistência temporal e progresso inativo da Fase 13D

**Contexto:** a demonstração precisa comprovar tempo de sessão persistido, reconciliação de uma área descarregada e idempotência, preservando `WorldState`, o único `JsonSaveStore` e a compatibilidade das saves v1 existentes.

**Decisão:** adicionar `WorldTime` à `DemoSaveData` v1 com default zero compatível e `LastProcessedWorldTicks` ao estado da área existente, serializado em `AreaSaveData`. O jogo reconcilia somente o marcador game-owned do Pátio quando essa área está ativa. A leitura valida clock e cursores temporais, constrói clock/`WorldState` candidatos e troca a sessão somente após validação completa; callbacks do scheduler continuam não persistidos e são reconstruídos.

**Consequências:** nenhum segundo repositório, simulação de áreas inativas por frame, autosave ou migração destrutiva foi introduzido. Saves v1 sem os novos campos carregam com zero; tempo inválido, cursor futuro e dados corrompidos são recusados sem substituir o slot ou a sessão. A verificação automatizada e os limites de evidência estão em `docs/PROGRESS.md`; a conferência interativa F5/F9 permanece para 13E.

## D044 — Regressão automatizada da Fase 13E

**Contexto:** a regressão final da Fase 13 reexecutou os builds, testes, smoke, transições e perfil em diretórios temporários, preservando a governança de não taguear antes do aceite.

**Decisão:** registrar os resultados automatizados e manter a Fase 13 sem tag até a conferência manual e aprovação do proprietário. A aprovação e a tag foram registradas em D045. Não considerar o perfil como prova de aceitação visual ou dos fluxos interativos de save/load.

**Consequências:** builds Debug/Release com zero warnings/erros, 283 testes aprovados em cada configuração, smoke de 180 frames e 1000 transições com recursos de cena 0/0/0. O perfil Release de 1800 draws completou com zero bytes em update/draw nos quatro cenários, GC 0/0/0 e recursos descartados. F5/F9 interativos e o aceite visual permaneceram pendentes na regressão; a autorização do proprietário está em D045.

## D045 — Aceite formal da Fase 13

**Contexto:** após a regressão automatizada da 13E, o proprietário declarou a Fase 13 concluída e autorizou explicitamente a criação da tag `phase-13`. A conferência interativa F5/F9 e a validação visual do marcador não foram executadas pelo agente; a checklist permanece em `docs/PROGRESS.md`.

**Decisão:** registrar o aceite formal da Fase 13 e criar a tag anotada `phase-13` no commit de aceite, sem converter a autorização do proprietário em evidência de que cada item manual foi reproduzido pelo agente.

**Consequências:** a Fase 13 está formalmente aceita e tagueada. Builds Debug/Release passaram com zero warnings/erros e 283 testes em cada configuração; smoke e 1000 transições terminaram com recursos 0/0/0; o perfil Release de 1800 draws registrou zero bytes em update/draw nos quatro cenários. A validação interativa de save/load e a conferência visual continuam como itens manuais recomendados, não como resultados automatizados.

## D046 — Pathfinding BFS em grade da Fase 14B

**Contexto:** a Fase 14 autoriza navegação para NPCs. A auditoria 14A confirmou que `ICollisionSource` já concentra a semântica de terreno estático e obstáculos dinâmicos, que o mapa medido tem 96×64 células (5.803 livres) e que a busca será orientada a eventos, não executada por frame. A complexidade adicional de A* não se justifica por essa carga medida.

**Decisão:** adicionar `CCChaos.Engine.Navigation.GridPathfinder` com BFS determinística em quatro direções sobre `ICollisionSource`, sem construir um mapa de colisão paralelo e sem manter cache de traversabilidade. A ordem fixa dos vizinhos é norte, leste, sul e oeste. O resultado usa `GridPathStatus` e `Point[]`; `Found` retorna waypoints do primeiro passo até o destino, `AlreadyAtDestination` retorna vazio e falhas (`Unreachable`, `InvalidStart`, `InvalidDestination`) nunca retornam rota parcial. A origem/destino são inválidos quando estão fora dos limites ou sólidos. A busca é limitada pelo número de células e usa arrays transitórios de visitados, pais e fila por chamada.

Somente a pegada de 1×1 tile é suportada nesta etapa; outras dimensões são rejeitadas explicitamente. A 14B não altera `DynamicObstacleGrid`, `TileCollision`, `DemoNpc`, `DemoScene`, o save ou os assets. Seguimento de rota, integração com NPCs e invalidação por mudanças dinâmicas pertencem às etapas seguintes.

**Consequências:** as rotas são mínimas em passos, determinísticas e reproduzíveis para a mesma entrada e o mesmo estado de colisão. O custo de uma busca é O(células) e a memória transitória também é O(células); a API foi desenhada para execução sob demanda, não por frame. A API permanece uma dependência pura da engine, coberta por testes sem `Game`, device ou `SpriteBatch`. Nenhuma alegação de zero alocação por busca ou de integração de gameplay é feita nesta etapa.

## D047 — Seguimento de rota em grade da Fase 14C

**Contexto:** a 14B entregou waypoints determinísticos, mas ainda não existe um consumidor de rota. A próxima etapa precisa avançar uma posição em pixels ao longo desses waypoints sem introduzir movimento diagonal, sem duplicar a semântica de colisão e sem antecipar a integração com NPCs.

**Decisão:** adicionar `CCChaos.Engine.Navigation.GridPathFollower`, que copia uma sequência de waypoints ortogonalmente adjacentes e a converte para pixels pelo tamanho de tile. A posição representa o canto superior esquerdo de uma pegada de 1×1 tile. `Advance(position, maxDistance)` percorre um eixo por segmento, consome waypoints somente ao alcançá-los exatamente e não ultrapassa o destino. O resultado contém posição, movimento total, direção do último eixo, se houve waypoint alcançado e se a rota terminou. Rotas vazias são completas; diagonais, repetições, saltos, posição fora ou além do segmento e entradas não finitas são recusados explicitamente.

O seguidor não consulta `ICollisionSource`, não altera o mundo e não replaneja. A validação da próxima célula e a substituição da rota por mudanças P/X pertencem à integração da 14D, que deve limitar o avanço ao segmento atual antes de aplicar o movimento.

**Consequências:** o seguimento é determinístico e puro, com waypoints imutáveis em relação ao array de entrada. O consumo pode atravessar mais de um waypoint quando a distância recebida é suficiente; nesse caso, `Movement` pode combinar eixos, enquanto `Facing` registra o último eixo. Não há alegação de movimento com colisão, integração de NPCs ou zero alocação universal nesta etapa.

## D048 — Integração da navegação de NPCs da Fase 14D

**Contexto:** a 14C entregou o seguimento puro, mas os NPCs ainda patrulhavam horizontalmente contra `_area.Map`. A 14D precisa integrar BFS e seguimento ao loop da demo, consultar `DynamicObstacleGrid`, validar o próximo waypoint antes de mover, invalidar rotas após P/X e preservar as proteções da Fase 11, a compatibilidade de save e o relógio/agendador da Fase 13.

**Decisão:** adicionar `NpcPatrolNavigator` no jogo, compondo `GridPathfinder`, `GridPathFollower`, `TileCollision` e a fonte `ICollisionSource` já existente. O navegador é ancorado na origem autorada e na distância de patrulha, planeja sob demanda para o extremo atual, valida a célula do próximo waypoint antes de qualquer movimento e aplica no máximo um segmento cardinal por atualização. O movimento reutiliza `TileCollision.Move`; nenhum mapa de colisão paralelo é criado e `DynamicObstacleGrid` não é alterado. Se uma mudança externa sobrepuser a AABB atual, o NPC espera a remoção em vez de lançar exceção.

`DemoScene` invalida a navegação de todos os NPCs após colocação (P) ou remoção (X) bem-sucedida; a próxima atualização executa uma nova busca. `DemoNpc` mantém somente estado transitório de navegação, e `CaptureState` continua com `EntityState` + `InteractionCount`. A proteção de colocação da Fase 11 foi extraída para `NpcPlacementProtection` sem mudar a área protegida: AABB atual do NPC e corredor reto autorado `(Position.X, Position.Y, Size.X + PatrolDistance, Size.Y)`. `MapAssets` passa a exigir origem e distância de patrulha alinhadas à grade, condição necessária para extremos em células exatas.

Somente pegadas de 1×1 tile são aceitas; outras dimensões lançam `NotSupportedException`. O schema e a versão do save não mudam.

**Consequências:** NPCs seguem waypoints BFS em quatro direções, com no máximo um segmento por atualização e sem diagonais. O BFS roda sob demanda (início, conclusão de perna ou invalidação P/X), não a cada frame; cada busca aloca arrays transitórios proporcionais às células. Não há alegação de zero alocação universal. Como os greeters atuais têm corredor reto de um tile e a Fase 11 impede P/X dentro dele, o caminho visível da demo continua reto; o desvio e o replanejamento são cobertos por testes com mudanças diretas na grade, sem enfraquecer a proteção. Falhas de rota deixam o NPC ocioso até nova invalidação, sem atravessar obstáculos ou reposicionar destrutivamente o personagem. Relógio, agendador, persistência temporal e compatibilidade de save permanecem inalterados; F5/F9 interativos e conferência visual continuam pendentes de execução manual.

## D049 — Regressão e documentação final da Fase 14E

**Contexto:** a 14D concluiu a integração da navegação de NPCs e registrou 359 testes verdes. A 14E é a etapa de encerramento da Fase 14: precisa revalidar a solução completa com a navegação ativa, medir os caminhos automatizados e atualizar a documentação final, sem alterar código de produção, assets ou schema de save. Não existe um arquivo de plano separado para a 14E; o escopo segue o precedente da 13E. A Fase 14 ainda não foi aceita pelo proprietário e a tag `phase-14` não existe.

**Decisão:** executar a 14E como regressão completa mais documentação final, sem tratar a aprovação automática como aceite da fase. Rodar builds Debug e Release, a suíte xUnit nas duas configurações, smoke gráfico, 1000 ciclos de cena e perfil Release de 1800 draws; registrar os resultados e as limitações em `docs/PROGRESS.md`, `docs/DECISIONS.md`, `README.md`, `docs/ARCHITECTURE.md` e `docs/GAME_DEVELOPMENT_GUIDE.md`. Não criar a tag `phase-14`, não fazer push e não alterar o schema de save, o clock, o scheduler ou as proteções da Fase 11. A decisão de aceite e a autorização da tag continuam exclusivas do proprietário.

**Consequências:** a regressão de 12/11/2026 passou com **0 warnings e 0 erros** e **359 testes aprovados em Debug e Release**. O smoke de 180 frames encerrou normalmente com **186 updates / 180 frames**, recursos 0/0/0 e primeiro intervalo de 1.160/154.776 bytes em update/draw; os intervalos posteriores observados ficaram em 0/0. Os 1000 ciclos Release concluíram **1.065 updates / 1.049 frames**, recursos 0/0/0 e heap de 2.081.784 a 2.561.752 bytes.

O perfil Release completou **2.880 updates / 1.800 frames**, recursos 0/0/0, `inactiveUpdates=342` e GC 1/0/0. O draw mediu **0 bytes nos quatro cenários**; o update mediu 40 bytes no diálogo, 166.472 na caminhada, 0 na colisão e 110.944 na câmera, compatíveis com arrays transitórios do BFS ao replanejar. A primeira tentativa de perfil foi descartada porque a janela ficou limitada a 1 FPS e o roteiro falhou; a segunda completou com stalls de cerca de 1 s nos máximos de frame. Portanto, os resultados são uma amostra desta máquina, não uma garantia de cadence, e não sustentam a alegação de zero alocação universal no update.

A documentação final registra a navegação como implementada e verificada automaticamente, com suporte restrito a pegada de 1×1 tile, sem A*, navmesh, custo por terreno, ocupação entre agentes ou diagonais. F5/F9 interativos, inspeção visual de desvios e a checklist manual de aceite da Fase 14 não foram executados pelo agente; a checklist recomendada permanece em `docs/PROGRESS.md`. Na época da 14E, a Fase 14 continuava pendente de aceite formal e tag; o aceite posterior do proprietário e a tag `phase-14` estão registrados em D050. Nada foi enviado ao remoto.

## D050 — Aceite formal da Fase 14

**Contexto:** após a regressão automatizada da 14E, o proprietário declarou a Fase 14 concluída e autorizou explicitamente a criação da tag `phase-14`. A conferência interativa F5/F9, a inspeção visual de desvios de navegação e a validação visual do marcador não foram executadas pelo agente; a checklist permanece em `docs/PROGRESS.md`.

**Decisão:** registrar o aceite formal da Fase 14 e criar a tag anotada `phase-14` no commit de aceite, sem converter a autorização do proprietário em evidência de que cada item manual foi reproduzido pelo agente.

**Consequências:** a Fase 14 está formalmente aceita e tagueada. Builds Debug/Release passaram com zero warnings/erros e 359 testes em cada configuração; smoke e 1000 transições terminaram com recursos 0/0/0; o perfil Release de 1800 draws registrou **0 bytes no draw** nos quatro cenários e alocações transitórias do BFS no update. A validação interativa, a inspeção visual de desvios e a conferência visual do marcador continuam como itens manuais recomendados, não como resultados automatizados. Nada foi enviado ao remoto.

## D051 — Núcleo de validação estrutural headless da Fase 15B

**Contexto:** a auditoria 15A aprovou o escopo mínimo da 15B sem implementar CLI nem referências cruzadas. A demo já carrega JSONs e mapas por caminhos próprios; duplicar o parsing na validação criaria duas semânticas divergentes. O proprietário autorizou a 15B com núcleo de diagnóstico, extração mínima e testes focados; 15C–15E continuam dependentes de autorização separada. A Fase 14 está aceita e tagueada.

**Decisão:** criar `CCChaos.Game.ContentValidation` com `ContentDiagnostic`, `ContentValidationReport` e `ContentValidator`, sem `Game`, `GraphicsDevice` ou `ContentManager`. Reutilizar `TiledMapReader.Read(Stream, sourceName)` para mapas e extrair somente as partes puras de `DemoConfiguration`, `PropAssets`, `PlayerAssets` e `DialogueCatalog`; os carregadores de runtime passam a chamar essas mesmas funções. Adicionar `SpriteSheet.ValidateFrameGeometry` como helper público usado pelo construtor e por `BuildClips`. A validação cobre `Data/settings.json`, `props.json`, `player-animation.json`, `dialogue.json` e apenas os mapas listados em `settings.json`, com caminhos relativos, sem travessia e dentro de `Data/`. Não implementar CLI, códigos de saída, referências cruzadas, existência de assets ou checagens dependentes de textura/fonte nesta etapa. Não alterar dependências, MGCB, assets, schema de save ou comportamento de runtime.

**Consequências:** o conteúdo atual passa sem erros nem avisos; JSONs inválidos geram diagnósticos independentes, ordenados e com localização quando disponível. `BuildDefinitions` e `BuildClips` adiam, respectivamente, os limites de textura e de atlas quando recebem `null`; o runtime continua passando as dimensões reais. A suíte passou com **416 testes em Debug e Release**, 0 warnings/erros, e o smoke de 180 frames encerrou com **189 updates / 180 frames** e recursos 0/0/0. A 15B não expõe CLI nem código de saída; o núcleo interno fornece `HasErrors`, contagens e diagnósticos. A 15C deve adicionar referências cruzadas e checagens de existência/dimensão com autorização própria; 15D/15E não foram iniciadas. Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

## D052 — Referências semânticas e verificação de assets da Fase 15C

**Contexto:** a 15B entregou o núcleo de validação estrutural, mas as referências cruzadas e a existência/dimensão de assets continuavam fora do escopo. O runtime já interpretava objetos de mapa, vínculos entre áreas, props, animações e diálogos em `MapAssets`, `PropAssets`, `PlayerAssets` e `DialogueCatalog`. Duplicar essas regras na validação criaria duas semânticas divergentes. O proprietário autorizou a 15C separadamente; 15D–15E continuam pendentes de autorização própria.

**Decisão:** extrair `MapAssets.Definition.Read` e `MapAssets.Definition.FindLinkErrors` como interpretação pura compartilhada, com `MapAssets.Load` e `MapAssets.ValidateLinks` chamando esses mesmos caminhos. A validação passa a verificar spawns, transições, NPCs, props e vínculos entre mapas com as regras do runtime, além de `dialogueId` de NPCs contra o catálogo. Somente texturas referenciadas por dados (`textureAsset` de props e player, `contentAsset` de tileset) são resolvidas em `Content/` como fonte ou `.xnb`; PNGs de origem têm o IHDR lido sem gráficos para confrontar frames, recortes e dimensões declaradas do atlas. Caminhos absolutos ou com travessia são rejeitados, e a ausência de `Content/` gera um único erro quando há referências. A extração semântica é adiada quando props ou player são inválidos, e as checagens de vínculo só rodam com todos os mapas lidos e com `tileSize` compatível. Não implementar CLI, códigos de saída, validação de fontes/áudio fixos no código, manifesto `.mgcb`, dimensões de XNB ou caminho `image` do tileset. Não alterar dependências, MGCB, assets, schema de save ou API pública existente.

**Consequências:** o conteúdo atual passa com **0 erros e 0 avisos**. Builds Debug/Release passaram com zero warnings/erros e **439 testes em cada configuração**, incluindo 23 casos novos. O smoke Debug de 180 frames encerrou com **214 updates / 180 frames**, saída 0 e recursos 0/0/0; o primeiro intervalo mediu 1.160/154.776 bytes em update/draw e os posteriores observados ficaram em 0/0. A validação continua headless, sem `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. Permanecem fora do escopo a CLI, a integração de build, a cobertura de glifos, a paginação de diálogo, a validação de assets fixos no código, o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG e o caminho `image` do tileset. F5/F9 interativos e inspeção visual não foram executados. As etapas 15D–15E não foram iniciadas; nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

## D053 — CLI headless de validação de conteúdo da Fase 15D

**Contexto:** a 15C concluiu o núcleo headless e as referências semânticas, mas não havia uma entrada de linha de comando para executar a validação fora dos testes. O proprietário autorizou a continuidade para a próxima etapa (15D). A CLI não deve abrir janela, inicializar gráficos ou duplicar a lógica de validação já usada pelo runtime e pela suíte.

**Decisão:** adicionar `ContentValidationCommand.Run`, que executa `ContentValidator.Validate`, escreve o relatório e retorna `0` sem erros ou `1` com erros de conteúdo; avisos não falham. Expor `--validate-content [<diretório>]` em `Program` antes de carregar `DemoConfiguration` ou criar `DemoGame`. Sem caminho, validar `AppContext.BaseDirectory`; com caminho, repassar a raiz ao validador. Retornar `2` para uso inválido, argumentos extras ou tentativa de combinar a validação com os modos interativos. Manter os modos existentes e seus códigos inalterados, além de não adicionar dependências, assets, entradas MGCB, mudanças de schema ou APIs públicas.

**Consequências:** a validação pode ser executada headless a partir da saída compilada ou de uma raiz de conteúdo explícita. O conteúdo atual retorna **0 erros e 0 avisos**; uma raiz vazia retorna `1`; argumentos extras retornam `2`. Builds Debug/Release passaram com zero warnings/erros e **442 testes em cada configuração**, incluindo 3 casos novos da CLI. O smoke Debug de 180 frames encerrou com **185 updates / 180 frames**, saída 0 e recursos 0/0/0; o primeiro intervalo mediu 1.160/154.776 bytes em update/draw e os posteriores observados ficaram em 0/0. Permanecem fora do escopo a integração em build/CI, a saída legível por máquina e as limitações herdadas da 15C (assets fixos no código, manifesto `.mgcb`, dimensões de `.xnb`, formatos diferentes de PNG e caminho `image` do tileset). README e guia de desenvolvimento serão atualizados na 15E. A 15E não foi iniciada; nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

## D054 — Encerramento documental e regressão final da Fase 15E

**Contexto:** as etapas 15B–15D implementaram o núcleo headless, as referências semânticas e a CLI `--validate-content`. O proprietário autorizou a continuidade para a regressão final e a documentação. A 15E deve encerrar a fase sem expandir escopo nem criar a tag de aceite.

**Decisão:** executar builds Debug/Release, testes, CLI, smoke, 1000 ciclos e perfil Release antes de encerrar a documentação. Atualizar README, ARCHITECTURE, GAME_DEVELOPMENT_GUIDE, PROGRESS e DECISIONS com o estado da Fase 15, a contagem de **442 testes**, o contrato `--validate-content` e as limitações herdadas. Não alterar código de produção, dependências, assets, MGCB, schema de save ou APIs públicas nesta etapa. Manter a Fase 14 como última fase aceita e a tag `phase-14` como última tag; não criar `phase-15` nem enviar ao remoto sem autorização formal.

**Consequências:** builds Debug/Release passaram com 0 warnings/erros; **442 testes** passaram em cada configuração; a CLI retornou `0` com **0 erros/0 avisos** na raiz de origem e na saída compilada; o smoke de 180 frames terminou com **237 updates / 180 frames** e recursos 0/0/0; 1000 ciclos terminaram com **1.065 updates / 1.055 frames**, recursos 0/0/0 e heap de 2.556.936 a 2.561.848 bytes; o perfil 1800 terminou com **1.825 updates / 1.800 frames**, GC 0/0/0, draw 0 bytes e update 0/111.000/0/55.472 bytes. A documentação registra a Fase 15 como implementada e verificada automaticamente, pendente de aceite formal. Permanecem fora do escopo F5/F9 interativos, inspeção visual, CI, saída legível por máquina e as limitações de validação (assets fixos, `.mgcb`, `.xnb`, formatos não-PNG, `image` do tileset, glifos e paginação). Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

## D055 — Aceite formal da Fase 15

**Contexto:** após a regressão e a documentação da 15E, o proprietário declarou a Fase 15 concluída e autorizou explicitamente a criação da tag `phase-15`. F5/F9 interativos e a inspeção visual não foram executados pelo agente; a checklist permanece em `docs/PROGRESS.md`.

**Decisão:** registrar o aceite formal da Fase 15 e criar a tag anotada `phase-15` no commit de aceite, sem converter a autorização do proprietário em evidência de que cada item manual foi reproduzido pelo agente.

**Consequências:** a Fase 15 está formalmente aceita e tagueada. Builds Debug/Release passaram com zero warnings/erros e **442 testes** em cada configuração; a CLI retornou `0` com **0 erros/0 avisos** na raiz de origem e na saída compilada; smoke, 1000 ciclos e perfil 1800 encerraram com recursos 0/0/0 e os números registrados na 15E. A validação interativa e a inspeção visual continuam como itens manuais recomendados, não como resultados automatizados. Nada foi enviado ao remoto.

## D056 — Escopo da Fase 16 e separação da UI de slots de save

**Contexto:** a 16A registrou que o Master Plan 3.0 não existe como arquivo no repositório e que a única menção a “UI de slots” no guia se refere a slots de save. O proprietário esclareceu que o Plano 3.0 é um documento externo de propriedade dele, não um artefato do repositório.

**Decisão:** o Plano 3.0 permanece externo e não deve ser procurado no repositório nem tratado como bloqueio. A especificação da Fase 16 é a única autoridade de escopo: UI de apresentação com slots, hotbar, tooltip e menu modal, sem inventário real. A “UI de slots de save” citada no guia é um item futuro separado, fora da Fase 16.

**Consequências:** a 16B pode implementar a geometria e a seleção puras descritas na especificação sem aguardar o Plano 3.0. Nenhum sistema de inventário, item, equipamento ou slot de save será implementado na Fase 16. A ausência do documento externo deixa de ser registrada como bloqueio.

## D057 — Arquitetura da UI de apresentação da Fase 16

**Contexto:** a 16A propôs uma fundação de UI reutilizável e o proprietário autorizou a 16B com políticas específicas para geometria, seleção, modalidade, bindings e consumo de ponteiro.

**Decisão:** adotar a arquitetura das seções 4.15 e 5 do relatório 16A, com estas políticas:

- Engine pura: `SlotGridLayout` e `SlotSelection`, com dois consumidores (hotbar e menu). O jogo terá um `DemoUiState` coeso, pertencente a `DemoGame`, transitório e nunca salvo, sem inflar `DemoGame`/`DemoScene`.
- Um único predicado, `dialogue.IsOpen || menu.IsOpen`, alimenta o `GameplayInputGate`; menu e diálogo são mutuamente exclusivos. O menu fecha em qualquer rebuild/load de cena. A seleção da hotbar sobrevive à troca de área e reseta no load.
- Hotbar anterior/próximo usa wrap; navegação do menu usa clamp; gaps não são atingíveis; bordas esquerda/topo inclusivas e direita/baixo exclusivas.
- Slots e painéis do menu consomem cliques; tooltips não são interativos e não consomem nada.
- Esc fecha o menu antes de avaliar Exit.
- Bindings de etapas posteriores: `ToggleMenu` = `I`, `HotbarPrevious` = `Q`, `HotbarNext` = `R`; navegação do menu reutiliza as ações Move; sem ação de confirmação, sem teclas numéricas e sem mouse wheel. Novos valores de `DemoAction` entram no fim do enum. Não criar checagem global de teclas duplicadas; testar os novos bindings contra os existentes.

**Consequências:** a 16B implementa apenas geometria e seleção puras com testes; não altera `DemoGame`, `DemoScene`, `settings.json`, `DemoAction`, assets, rendering ou schema de save. A integração de estado, bindings, gate, desenho e consumo de ponteiro pertence às etapas 16C–16E. A decisão não cria tag nem autoriza push.

## D058 — Hotbar de acesso rápido da Fase 16C

**Contexto:** a 16B entregou a geometria e a seleção puras. O proprietário autorizou a 16C com o escopo ajustado: o desenho da hotbar entra nesta etapa e `ToggleMenu` fica para a 16D, junto do menu.

**Decisão:** entregar somente a hotbar fim a fim, com estas regras:

- `HotbarPrevious` = `Q` e `HotbarNext` = `R` entram no fim de `DemoAction`. `ToggleMenu` = `I` fica para a 16D; nenhuma ação é adicionada sem handler.
- A Fase 16 não terá slots desabilitados.
- A hotbar de demonstração tem 12 entradas pertencentes ao jogo, somente leitura e apenas de apresentação. Os rótulos neutros em pt-BR e as quantidades pré-formatadas ficam como constantes no tipo demo claramente marcado `DemoHotbarContent`, uma exceção aprovada a “textos em arquivos de dados” até existirem itens reais. Os ícones são retângulos do pixel branco; não há textura, asset, fonte ou render target novo.
- A barra inteira — slots, gaps e padding — consome o ponteiro do mundo; somente um ponteiro sobre um slot seleciona. A hotbar fica oculta durante o diálogo.
- A seleção usa `Wrap`, sobrevive à troca de área e reseta somente no caminho de load bem-sucedido. `DemoUiState` pertence a `DemoGame`, é transitório, não possui recursos gráficos e não entra no save.
- As regras atuais de consumo de ponteiro são extraídas para a função pura `DemoUiPointer`, com testes de caracterização antes da extensão: diálogo aberto, falha de `TryWindowToInternal`, cabeçalho com/sem diagnósticos e regras do rodapé.
- `SlotGridLayout.Bounds` é aditivo; um único layout de 12 slots de 22×22, gap 2, em `y=218`, centralizado em 480 px, dirige desenho e hit testing. O desenho fica em `DemoHotbarView`, no passe de UI, com borda de seleção e tint de hover.
- Ficam fora da 16C: menu, `ToggleMenu`, tooltip, predicado modal, ícones texturizados, mouse wheel, teclas numéricas e correções das seções antigas da documentação.

**Consequências:** a 16C foi implementada e verificada com **491 testes** em Debug e Release, builds sem warnings/erros e `--validate-content` com 0 erros/0 avisos nas duas raízes. O smoke de 180 frames terminou com **264 updates / 180 frames**; o perfil Release de 1800 frames teve uma primeira execução descartada por throttling (5,6–11,2 FPS e p95 de aproximadamente 1 s) e a repetição válida manteve **0 bytes de draw** nos quatro cenários, com FPS entre 58,7 e 59,8 e sem throttle; os 1000 ciclos terminaram com **1.065 updates / 1.052 frames** e recursos 0/0/0 após o descarte. A checklist manual da hotbar permanece pendente de execução pelo proprietário. Menu, tooltip, predicado modal e `ToggleMenu` continuam para a 16D. Nenhuma tag foi criada e nada foi enviado ao remoto.

## D059 — Menu modal e tooltip da Fase 16D

**Contexto:** a 16C entregou a hotbar e deixou para a 16D o menu modal, `ToggleMenu`, o tooltip e o predicado modal. A 16D deve completar a UI de apresentação sem inventário real, assets novos ou alteração de save.

**Decisão:** entregar o menu e o tooltip com estas regras:

- `ToggleMenu` = `I` entra no fim de `DemoAction` e em `settings.json`. Não há ação de confirmação, teclas numéricas ou mouse wheel. `ToggleMenu` é uma ação de borda excluída da barreira, pois não pode permanecer pressionada atravessando o fechamento do modal.
- O menu é uma grade 4×3 de 12 slots de 32×32, gap 4 e padding 8. Na resolução interna 480×270, a grade fica em `(170, 83, 140, 104)` e o painel em `(162, 75, 156, 120)`, acima da hotbar. A abertura seleciona o primeiro slot e reinicia a seleção e o hover do menu; fechar preserva a seleção da hotbar. A seleção do menu é transitória e não entra no save.
- Menu e diálogo são mutuamente exclusivos. O foco do `GameplayInputGate` usa `dialogue.IsOpen || menu.IsOpen`; o frame que fecha o menu permanece barrado, e o `GameplayInputGate` ainda exige a liberação das ações de gameplay antes de retomá-las. `Esc` fecha o menu antes de qualquer avaliação de `Exit`. O menu fecha em `CreateScene`, cobrindo rebuild e load; load e troca de área continuam ações de gameplay e não podem ser disparados com o menu aberto.
- A navegação do menu reutiliza as ações `Move`, usa `Clamp`, não atravessa linhas no eixo horizontal e preserva a coluna no eixo vertical. Gaps não são atingíveis; as bordas esquerda/topo são inclusivas e direita/baixo exclusivas. A hotbar continua usando `Wrap`.
- O painel do menu consome o ponteiro inteiro, incluindo slots, gaps e padding; somente um slot seleciona. A hotbar continua consumindo cliques enquanto o menu está aberto, mas seus cliques não alteram a seleção. O tooltip é somente leitura, não participa do hit testing e não consome cliques.
- O tooltip usa o rótulo e a quantidade pré-formatada da entrada sob o ponteiro, offset `(8,8)`, margem de 4 px e inversão/clamp para permanecer dentro da tela interna. Tooltips não têm textura, fonte ou render target próprio; reutilizam o pixel branco e a fonte existentes.
- `DemoMenuView`, `DemoTooltipView` e `DemoTooltipPlacement` concentram desenho e geometria. `DemoUiState` continua sendo o estado coeso, transitório e testável sem `Game`; `DemoUiPointer` recebe as regiões de menu e hotbar sem alterar as regras anteriores de diálogo, falha de conversão, cabeçalho e rodapé.
- Ficam fora da 16D: inventário real, itens, equipamento, slots de save, ação de confirmação, mouse wheel, teclas numéricas, ícones texturizados e a consolidação documental da 16E.

**Consequências:** a 16D foi implementada e verificada com **511 testes** em Debug e Release (20 casos novos em relação à 16C), builds Debug/Release sem warnings ou erros e `--validate-content` com 0 erros/0 avisos nas duas raízes. O smoke de 180 frames terminou com **242 updates / 180 frames**; o perfil Release de 1800 frames terminou válido, com **1.849 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw** nos quatro cenários; os 1000 ciclos terminaram com **1.078 updates / 966 frames**, 1000 transições e recursos 0/0/0 após o descarte. O perfil não abrange menu ou tooltip e, portanto, não prova alocação de draw para esses caminhos. A checklist manual da 16D permanece pendente de execução pelo proprietário. Nenhuma tag foi criada e nada foi enviado ao remoto.

## D060 — Encerramento documental e regressão final da Fase 16E

**Contexto:** a 16D concluiu o menu modal e o tooltip da Fase 16. A 16E é a etapa final de regressão automatizada e consolidação documental, sem novos recursos, sem alteração de código de produção, assets, dependências, schema de save ou APIs públicas. A Fase 15 continua sendo a última fase formalmente aceita e `phase-15` a última tag.

**Decisão:** registrar o encerramento da 16E com estas regras:

- Atualizar README, `ARCHITECTURE.md`, `GAME_DEVELOPMENT_GUIDE.md`, `PROGRESS.md` e este `DECISIONS.md` para refletir a UI de apresentação da Fase 16, os controles `Q`/`R`/`I`, o menu modal, o tooltip e a contagem atual de testes.
- Preservar as seções históricas do `PROGRESS.md` e as referências históricas da 15E no guia, distinguindo-as dos números atuais.
- Não criar a tag `phase-16`, não fazer push e não declarar a Fase 16 formalmente aceita; o aceite e a eventual tag pertencem ao proprietário.
- Não alterar `AGENTS.md`, `docs/.obsidian/` ou arquivos pessoais não relacionados.

**Consequências:** a regressão 16E passou com builds Debug e Release sem warnings ou erros e **511 testes** aprovados em cada configuração. A CLI `--validate-content` retornou **0 erros e 0 avisos** na raiz de origem e nas saídas compiladas Debug e Release. O smoke de 180 frames terminou com **186 updates / 180 frames** e recursos 0/0/0. Os 1000 ciclos concluíram **1.065 updates / 1.015 frames**, 1000 transições, recursos 0/0/0 após o descarte e heap de 2.640.832 a 2.662.752 bytes. A primeira execução do perfil Release foi descartada por throttling (`inactiveUpdates=375`, picos próximos de 1 s, FPS entre 19,8 e 37,4 e uma coleta gen 0); a repetição válida encerrou com **1.825 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0, **0 bytes de draw** nos quatro cenários e update de 0/111.000/0/55.472 bytes em diálogo/caminhada/colisão/câmera. O perfil não abre menu nem tooltip, então não há prova de alocação de draw para esses caminhos. A checklist manual da Fase 16 permanece pendente de execução pelo proprietário. A Fase 16 está implementada e verificada automaticamente, mas pendente de aceite formal e sem tag; nada foi enviado ao remoto.

## D061 — Aceite formal da Fase 16

**Contexto:** após a regressão e a documentação da 16E, o proprietário declarou a Fase 16 concluída e autorizou explicitamente a criação da tag `phase-16`. F5/F9 interativos, a inspeção visual e as checklists manuais da UI não foram executados pelo agente; elas permanecem em `docs/PROGRESS.md`.

**Decisão:** registrar o aceite formal da Fase 16 e criar a tag anotada `phase-16` no commit de aceite, sem converter a autorização do proprietário em evidência de que cada item manual foi reproduzido pelo agente.

**Consequências:** a Fase 16 está formalmente aceita e tagueada. A regressão 16E passou com builds Debug/Release sem warnings ou erros, **511 testes** em cada configuração, `--validate-content` com 0 erros/0 avisos, smoke de **186 updates / 180 frames**, perfil válido de **1.825 updates / 1.800 frames** com `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw** nos quatro cenários, e 1000 ciclos com **1.065 updates / 1.015 frames** e recursos 0/0/0 após o descarte. O perfil não cobre menu nem tooltip, e as checklists manuais continuam como itens recomendados de validação, não como resultados automatizados. Nada foi enviado ao remoto.

## D062 — Ajustes pós-aceite da UI da Fase 16.1

**Contexto:** após o aceite da Fase 16, o proprietário solicitou dois ajustes ergonômicos na UI: a janela de diagnósticos não deve abrir por padrão, passando a abrir somente sob demanda com `F12` (liberando `F3`), e a pequena barra horizontal de dicas (antigo rodapé) deve subir para o topo da tela, deixando a hotbar na base da tela (com tooltips abrindo acima da barra).

**Decisão:** implementar o Change Set 16.1 em estágio único com estas definições:

- **Diagnósticos sob demanda:** a visibilidade inicial no modo interativo passa a ser oculta (`DefaultDiagnosticsVisible = false`), controlada exclusivamente por `F12` (`ToggleDiagnostics` remapeado de `F3` para `F12` em `settings.json`; `F3` torna-se desvinculado e sem significado). `F12` é uma ação de borda excluída da barreira e alterna a visibilidade sob qualquer estado, inclusive com diálogo ou menu abertos. Os modos scripted (`--frames`, `--profile`, `--scene-cycles`) preservam explicitamente a visibilidade da baseline da Fase 16E (`ScriptedDiagnosticsVisible = true`), com suporte a `CCCHAOS_OVERLAY_VISIBLE` para testes isolados do caso oculto. A visibilidade é transitória: não é salva em save nem cria novas opções em `settings.json`. O cabeçalho compacto de 68 px (com título, instruções e áudio) permanece sempre visível quando o overlay está oculto.
- **Fonte única de geometria (`DemoHudLayout`):** consolida todas as dimensões e retângulos do HUD na resolução interna 480×270:
  - **Barra de dicas no topo:** retângulo `(4, 4, 472, 18)`. Mantém cores, tipografia, duração de três segundos de gameplay e consumo de ponteiro com cena ativa e diálogo fechado; fica oculta durante modais (diálogo e menu).
  - **Cabeçalho abaixo da barra de dicas:** retângulo `(4, 26, 472, H)`, com `H = 68` compacto e `H = 180` com diagnósticos; gap de 4 px abaixo da barra de dicas (`HeaderTop = 26`). Nunca sobrepõe a barra de dicas nem a hotbar.
  - **Hotbar na base:** 12 slots 22×22, gap 2, padding 4, grade em `(97, 240, 286, 22)` e barra em `(93, 236, 294, 30)`, terminando em `y = 266` (margem inferior de 4 px).
  - **Tooltips da hotbar acima da barra:** `DemoTooltipPlacement.CalculateAbove` posiciona o tooltip sobre o slot ativo com sua borda inferior 4 px acima do topo da barra (`y = barBounds.Top - 4 - height`), clamped às margens internas `[4, 476]`. O menu modal preserva o cálculo por offset do cursor com inversão e clamp (`DemoTooltipPlacement.Calculate`).
- **Consumo de ponteiro e hit testing:** `DemoUiPointer` consome cliques no cabeçalho, barra de dicas e hotbar a partir de `DemoHudLayout`. Cliques na antiga posição do rodapé (`y = 248`) fora da hotbar alcançam o mundo normalmente.
- **Nomenclatura:** "rodapé" é renomeado para "barra de dicas" (*hint strip*) nos identificadores de código e na documentação corrente em pt-BR; seções históricas preservam "rodapé".
- **Garantias técnicas:** zero alocações por frame no draw nos quatro cenários do perfil; nenhum asset, fonte, textura, render target, dependência ou alteração de schema de save adicionados.

**Consequências:** a regressão 16.1 passou com **521 testes aprovados** em Debug e Release (10 novos testes purificados em relação à 16E, cobrindo `DemoHudLayout`, bindings F12/F3, invariants de layout sem sobreposição, tooltips acima da barra e regras de consumo reposicionadas). Validação de conteúdo com 0 erros/0 avisos na origem e nos binários Debug/Release. Smoke de 180 frames: 187 updates / 180 frames com recursos 0/0/0 após descarte. Perfil Release de 1800 frames: 1.822 updates / 1.800 frames com `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw** nos quatro cenários (e versão oculta também com 0 bytes de draw nos quatro cenários). 1000 ciclos de transição: 1.065 updates / 1.037 frames, 1000 transições e recursos 0/0/0 após descarte. A checklist manual permanece pendente de conferência pelo proprietário. Nenhuma tag foi criada e nada foi enviado ao remoto.

## D063 — Fundação de farming do Stage 17A

**Contexto:** a Fase 17 foi autorizada com design check incorporado ao Stage 17A. O estágio deve criar a camada de conteúdo, o domínio puro e os contratos de save de farming sem integrar gameplay, renderização, input, UI ou persistência ao save principal. A auditoria confirmou `SimulationClock` em ticks de 100 ns, `JsonSaveStore` com limite de 1 MiB, `WorldState` por área, mapas Tiled com sólidos/portais/spawns/NPCs/props e a região `courtyard` `x=12..17, y=20..23` livre.

**Decisão:** implementar o Stage 17A com estas definições:

- **Ownership:** farming é um módulo game-owned em `CCChaos.Game.Farming`; `CCChaos.Engine` não é alterado e não ganha uma API de farming. Persistência, regras de solo/cultivo e inventário continuam no jogo.
- **Conteúdo data-driven:** `Data/items.json`, `Data/crops.json`, `Data/farmland.json` e `Data/farming-messages.json` são autorados e validados com `System.Text.Json`, rejeitando membros desconhecidos. O atlas `Content/Farming.png` tem 128×48 px, 8×3 células de 16×16 e 24 frames; os frames 0–15 são visuais de solo/cultivo/UI e os frames 16–23 são itens e reservas.
- **Cultivos iniciais:** o Cultivo A usa `daysInPhase: [1,1,2]`, frames 2–4 e colheita única. O Cultivo B usa `[1,2,1]`, `regrowDays: 2`, frames 8–10 e frame de regrowth 11. Cada frame atribuído tem um único dono entre itens e cultivos.
- **Farmland:** a única região do 17A é `courtyard.garden`, em `x=12, y=20, 6×4`, no mapa `courtyard`. O comprimento do dia é `864000000000` ticks simulados (24 h de `TimeSpan`), com mínimo de um minuto. A validação de conteúdo rejeita regiões fora do mapa, sobre terreno sólido, portal, spawn do jogador, AABB/corredor de NPC ou prop autorado. A checagem contra mapas só roda quando todos os mapas foram lidos, evitando erros em cascata.
- **Domínio:** `Inventory` tem 12 slots; a composição inicial é enxada, regador, 6 sementes A e 4 sementes B. Ferramentas têm stack 1; sementes e produtos têm stack 99. `FarmTileState`/`CropState` são imutáveis e as transações de till/water/plant/harvest validam antes de mutar o inventário. A água é consumida no limite do dia e somente dias regados avançam o cultivo. Cultivo A não volta após a colheita; Cultivo B entra em regrowth por 2 dias e volta a amadurecer.
- **Saltos de dia:** `FarmingState.AdvanceDay` é monotônico e aplica no máximo um passo de crescimento por chamada, mesmo que o dia salte vários limites. Como a rega é consumida no primeiro limite, os dias seguintes exigiriam nova rega; repetir crescimento sem água seria incorreto. A integração do 17B deve chamar o avanço diário ao processar cada limite, não apenas ao carregar um save antigo.
- **Save:** o schema existente de `DemoSaveData` não é alterado. O 17A define um DTO standalone `FarmingStateSaveData` com `LastProcessedDay`, `Inventory` e `Areas`; a inclusão no envelope principal fica para o 17B. A restauração valida o DTO inteiro antes de construir o estado substituto, exige exatamente 12 slots, itens/áreas/células conhecidos, células dentro do farmland, sem duplicatas, e limita o save a 32 áreas e 4.096 células. O limite de 1 MiB do `JsonSaveStore` é preservado; a proposta anterior de 4 MiB não é adotada nesta fase.
- **Escopo adiado:** nenhum binding `G`/`H`/`N`, ação de `DemoAction`, HUD de farming, renderização do atlas, uso de ferramentas em cena, integração da hotbar ao inventário real, F5/F9, reconciliação de áreas inativas ou arquivo de save separado é adicionado no 17A. Esses itens pertencem ao 17B e exigem verificação de conflitos de input e de save antes da implementação.

**Consequências:** o Stage 17A é verificável sem abrir `Game`, `GraphicsDevice`, `ContentManager` ou áudio, exceto pela leitura de dimensões do PNG no validador. A suíte passou de 521 para **611 testes** em Debug e Release, com 0 falhas e 0 skips; `--validate-content` retornou 0 erros/0 avisos na origem e nos binários Debug/Release. Nenhum smoke, perfil ou checklist manual foi executado, pois não houve alteração de renderização ou interação. Nenhum commit, tag ou push foi criado neste estágio.

## D064 — Integração do farming ao jogo no Stage 17B

**Contexto:** o Stage 17A concluiu conteúdo, domínio puro e DTOs de farming, com 611 testes e validação de conteúdo limpa. O Stage 17B foi autorizado para integrar esse domínio ao jogo sem alterar os contratos da engine. A verificação de design confirmou que `TargetResolver`, `GameplayInputGate`, `SimulationClock`, `DemoSaveData`, `DemoHudLayout` e `JsonSaveStore` comportam a integração sem novas abstrações de engine.

**Decisão:** implementar o Stage 17B com estas definições:

- **Ownership e sessão:** farming continua game-owned em `CCChaos.Game.Farming`. `FarmingAssets` é carregado uma vez no `LoadContent`; `DemoGame` é dono de uma única `FarmingSession`, emprestada às cenas e preservada nas trocas de área. A cena não cria inventário nem sessão paralela. A engine não recebe API de farming.
- **Inventário real:** o inventário de 12 slots é a fonte autoritativa para hotbar, menu e ações. `DemoHotbarContent.Create` deriva nome, rótulo compacto, quantidade e frame de item; `DemoUiState.RefreshInventory` só reconstrói as entradas quando a instância do inventário ou `Inventory.Revision` muda. A UI não possui estado de item próprio e não entra no save.
- **Input e targeting:** `G` (`UseFarmingTool`), `H` (`PlantSeed`) e `N` (`HarvestCrop`) são ações discretas incluídas em `DemoGameplayBarrier`. A cena obtém o alvo direcional com `TargetResolver.GetDirectionalTarget`; a célula só é considerada alvo de farming se pertencer ao farmland autorado da área. A seleção visual não muta o mundo. Alvos ocupados por entidade ou objeto colocado são rejeitados com `Blocked`; ações fora do farmland usam `NotFarmland`; ferramenta/semente incompatível usa `SelectTool`/`SelectSeed`. A mutação só ocorre após sucesso da transação pura.
- **Renderização:** solo é desenhado no passe de mundo antes de props/personagens; o cursor de seleção só aparece em célula farmável. Cultivos usam o mesmo `DepthSortKey` de personagens/props, com ID estável `farm:x,y` e sequência de desempate. O atlas `Farming` é emprestado do `ContentManager`, os frames são resolvidos por `FarmingVisuals` e o caminho estável de draw não cria texturas, fontes, render targets nem alocações por frame.
- **Farmland e props:** props dinâmicos não podem ocupar células farmáveis; a validação do save também rejeita objetos persistidos sobre farmland. A região autorada permanece `courtyard.garden` (`courtyard`, `x=12..17`, `y=20..23`), com o comprimento de dia `864000000000` ticks definido em `farmland.json`.
- **Dias e áreas inativas:** `DemoGame.AdvanceFarmingDay` converte `SimulationClock.WorldTicks` em índice de dia e chama `FarmingSession.AdvanceToDay` somente quando há avanço. O método percorre cada limite, aplica no máximo um passo de crescimento por chamada, consome a rega e processa todas as áreas persistidas, inclusive inativas. O dia é monotônico; não há relógio de farming separado.
- **Save e reconciliação:** `DemoSaveData.Farming` é um campo opcional embutido no envelope v1; `null` representa save legado. `FarmingSession.RestoreForWorldDay` cria a sessão inicial no dia corrente para save legado, aplica limites pendentes quando o estado está atrasado e rejeita estado à frente do mundo. O DTO completo é validado antes de substituir a sessão; uma falha preserva sessão e arquivo. O limite de 1 MiB do `JsonSaveStore` e a versão 1 do schema são preservados; não há arquivo de save separado.
- **Escopo adiado:** não são adicionados API de farming na engine, migração de schema, autosave, equipamento, slots de save na UI, seleção por mouse de células farmáveis ou pipeline genérico de ferramentas.

**Consequências:** a integração foi verificada com **620 testes** em Debug e Release (0 falhas, 0 skips), builds com 0 warnings/erros, `--validate-content` com 0 erros/0 avisos na origem e nas saídas compiladas, smoke Release de 600 frames, 20 ciclos de cena e perfil Release de 1800 frames. A primeira execução do perfil sofreu o throttling histórico de 1 FPS e falhou numa amostra de roteiro; a repetição isolada passou com `inactiveUpdates=0`, GC 0/0/0 e 0 bytes de draw nos quatro cenários. A checklist manual permanece pendente. O Stage 17B não foi formalmente aceito, nenhuma tag `phase-17` foi criada e nenhum commit ou push foi realizado.

## D065 — Persistência e reconciliação do farming no Stage 17C

**Contexto:** o Stage 17B embutiu `FarmingStateSaveData` no envelope v1 e restaurou a sessão pelo caminho de candidate-state, mas a etapa 17C exige provar save/load, compatibilidade legada, limites, rejeição de dados malformados e reconciliação de áreas inativas sem duplicação. A auditoria encontrou dois pontos de robustez: o save de F5 não passava o catálogo de farmland para a validação de props, e `FarmingSession.AdvanceToDay` percorria um laço por dia, permitindo custo proporcional a um salto grande de um save antigo ou adulterado.

**Decisão:** consolidar a persistência do farming com estas regras:

- **Schema:** o envelope `DemoSaveData` permanece na versão 1. `Farming` continua opcional; campo ausente ou `null` é save legado, enquanto um objeto presente e inválido é rejeitado. Não há arquivo `farming-save.json`, autosave ou incremento de versão. O limite de 1 MiB do `JsonSaveStore` é preservado.
- **Caminho atômico:** `DemoSaveData.Validate`, `CreateRestoredState` e `FarmingSession.RestoreForWorldDay` constroem os substitutos antes de `DemoGame` trocar clock, mundo e sessão. Qualquer falha preserva a sessão viva e os bytes publicados; `JsonSaveStore` continua publicando por temporário, flush e rename.
- **Validação no save e no load:** o save de F5 passa `FarmingAssets.Farmland` para `DemoSaveData.Validate`, fechando a janela em que um prop sobre farmland poderia ser gravado e só rejeitado no load. O load mantém a mesma validação e rejeita objetos persistidos sobre farmland.
- **Limites:** 12 slots, quantidades dentro do `maxStack`, ferramentas não duplicadas, 32 áreas, 4.096 células totais, IDs conhecidos de item/cultivo/área, células dentro do farmland autorado, ausência de duplicatas, `LastProcessedDay` não negativo e não à frente do dia do mundo, estado de crescimento/regrowth coerente e arquivo até 1 MiB. O limite global de células é mantido no lugar da proposta de 16.384 porque a região autorada tem 24 células e o 17A já fixou 4.096 como guarda.
- **Save legado:** a sessão é criada no dia corrente, sem células, com o inventário inicial uma única vez. O save seguinte serializa esse estado; recarregá-lo não concede novamente as sementes nem duplica recompensas.
- **Reconciliação:** `LastProcessedDay` é o marcador específico de farming, monotônico e persistido. `FarmingState.AdvanceDay` processa todas as células persistidas, inclusive de áreas inativas, e consome a rega no primeiro limite; uma única rega vale no máximo um passo de crescimento. `FarmingSession.AdvanceToDay` reconcilia o salto em uma única passagem por célula, substituindo o laço por dia do 17B com semântica equivalente. A descrição do D064 que menciona percorrer cada limite fica supersedida nesse detalhe de implementação, sem mudança da regra de jogo.
- **Verificação:** a nova suíte `FarmingPersistenceTests` cobre as fixtures A–H com diretórios temporários e o `JsonSaveStore` real, incluindo save antes do crescimento, limite regado, dias secos inativos, regrowth, save em outra área, save legado, DTOs corrompidos e arquivo acima de 1 MiB. Todos os restores inválidos são confrontados com a sessão viva para provar que ela não foi substituída.

**Consequências:** a suíte passou de 620 para **630 testes** em Debug e Release (0 falhas, 0 skips), com builds de 0 warnings/erros, `--validate-content` de 0 erros/0 avisos na origem e nas saídas compiladas, smoke Release de 600 frames e 20 ciclos de cena com save isolado. O perfil de 1800 frames não foi reexecutado no 17C; a evidência do 17B permanece histórica e não é reapresentada como medição nova. O Stage 17C não foi formalmente aceito, nenhuma tag `phase-17` foi criada e nenhum commit ou push foi realizado.

## D066 — Verificação do Stage 17D e desvios de controle da Fase 17

**Contexto:** o Stage 17D executou a regressão final da Fase 17 sobre o estado real do repositório (`0dc9cd7`, `phase-16` como última tag, trabalho 17A–17C não commitado). A especificação preferia `G` para usar o item selecionado (incluindo sementes), `H` para colher e `N` para avançar um dia. A implementação validada nos Stages 17B/17C usa `G` para a ferramenta selecionada, `H` para plantar e `N` para colher, e não possui salto manual de dia; o tempo só avança pela taxa normal de `600/7`.

**Decisão:** concluir o 17D sem reabrir silenciosamente a implementação de input do 17B e registrar o desvio para decisão explícita do proprietário.

- **Controles preservados:** `G` = ferramenta selecionada, `H` = plantio da semente selecionada e `N` = colheita. As três ações continuam discretas, mapeadas em `settings.json`, incluídas em `DemoGameplayBarrier` e cobertas pela suíte. Nenhum binding foi remapeado no 17D.
- **Sem salto manual de dia:** não foi adicionada uma ação de próximo dia. O crescimento continua vinculado ao `SimulationClock` e ao `LastProcessedDay`; a carga de runtime usou um save isolado posicionado antes do limite para observar a virada. O critério de aceitação da especificação para avanço manual de dia permanece não atendido.
- **Aceite do proprietário (17/11/2026):** o proprietário aceitou formalmente os controles atuais e o avanço natural de dia como desvio documentado. O ajuste 17B.1 não foi autorizado; ele permaneceria disponível apenas como alternativa futura e, se autorizado, mapearia `G` para o item selecionado, `H` para colheita e `N` para avanço de dia, adicionando ao `SimulationClock` somente a extensão necessária para alcançar o próximo múltiplo de `TimeSpan.TicksPerDay`, com testes de equivalência entre avanço natural e manual, scheduler atravessado pelo salto, remainder, bloqueio modal e limite de ticks.
- **Limites de save:** permanecem os limites do 17C — 1 MiB por arquivo, 32 áreas e 4.096 células totais. A especificação admitia valores maiores, mas a região autorada tem 24 células e não há justificativa para ampliar a superfície de alocação/validação sem conteúdo real.
- **Verificação:** a suíte passou de 630 para **631 testes** em Debug e Release (0 falhas, 0 skips), com o novo `FarmingWorkloadTests` cobrindo 24 células, quatro limites de dia, colheita, regrowth, UI e round-trip de save. O teste mediu 5,46 ms para quatro limites e 19,57 ms para captura/restauração em Debug, com guarda de 5 s. Builds, validação de conteúdo, smoke de 180 frames, 1.000 ciclos e a carga de farming passaram. O perfil padrão de 1800 frames passou na terceira tentativa, após duas falhas iniciais sob throttling de aproximadamente 1 FPS, com 1.824 updates / 1.800 frames, 0 bytes de draw e 59,8 FPS.

**Consequências:** o Stage 17D está verificado automaticamente e documentado, e o desvio foi formalmente aceito pelo proprietário em 17/11/2026. O bloqueio de conformidade da Fase 17 foi resolvido; o aceite formal, o commit de encerramento e a tag anotada `phase-17` estão registrados em D067. A alternativa 17B.1 não foi autorizada e permanece apenas como possibilidade futura; se retomada, deve ser tratada como lote próprio, com nova regressão e checklist manual.

## D067 — Aceite formal e encerramento da Fase 17

**Contexto:** após a regressão 17D e o aceite formal do desvio de controles e avanço natural de dia (D066), o proprietário autorizou a preparação do commit de encerramento e da tag anotada `phase-17`. F5/F9 interativo, a inspeção visual, o áudio e a checklist manual permanecem não executados pelo agente.

**Decisão:** registrar o aceite formal da Fase 17, criar o commit de encerramento com todo o trabalho 17A–17D e a tag anotada `phase-17`, sem push.

- **Controles e dia:** permanecem `G` ferramenta, `H` plantio e `N` colheita, sem salto manual; o desvio foi formalmente aceito em 17/11/2026 (D066).
- **Escopo do commit:** código de farming, conteúdo, UI, persistência, testes, documentação e a atualização do título para 17D; `AGENTS.md` e `docs/.obsidian/` ficam fora do commit.
- **Verificação:** 631 testes em Debug e Release, builds sem warnings/erros, `--validate-content` com 0 erros/0 avisos, smoke de 180 frames, 1.000 ciclos, carga de 24 células e perfil padrão de 1.800 frames na terceira tentativa. As duas primeiras execuções do perfil permanecem registradas como throttling.
- **Limites:** push não realizado; checklist manual e inspeção visual continuam pendentes.

**Consequências:** a Fase 17 está formalmente aceita e tagueada como `phase-17`; `phase-16` deixa de ser a última tag. O repositório fica com o commit de encerramento e a tag local, sem envio ao remoto.

## D068 — Controles contextuais de PC, seam de mouse e organização do Game na Fidelidade 5.0

**Contexto:** o primeiro lote autorizado do Programa de Fidelidade 5.0 pediu aproximação do esquema padrão de PC de Stardew Valley e evolução da Engine apenas onde faltasse capacidade genérica. A implementação da Fase 17 usava ações separadas `G`/`H`/`N` para ferramenta, plantio e colheita, `Q`/`R` para a hotbar, `I` para o menu, `E` para interagir e clique esquerdo para inspecionar. A documentação corrente ainda descrevia esse modelo, embora a D066/D067 registrem apenas o aceite histórico da Fase 17.

**Decisão:** adotar um modelo de ações contextuais e registrar a mudança como estado atual, sem reescrever o histórico aceito.

- **Ações:** `DemoAction` passa a ter `UseTool`, `CheckAction`, `InspectTarget`, `Sprint`, `CancelDialogue` e `HotbarSlot1`–`HotbarSlot10`; `Interact`, `SelectTarget`, `UseFarmingTool`, `PlantSeed` e `HarvestCrop` deixam de existir. A classificação de `DemoGameplayBarrier` foi atualizada por inteiro e coberta por teste.
- **Defaults:** WASD/setas movem; clique esquerdo ou `C` usam o item selecionado; clique direito ou `X` executam a checagem contextual; `E`/`Esc` abrem o menu; `Left Shift` corre; `F10` sai; `P` coloca e `Delete` remove objetos de runtime; `F1`/botão do meio inspecionam; `F12`, `F2`, `F3`, `F4`, `F5` e `F9` preservam diagnósticos, escala, área, câmera e save/load. `Tab`, `F` e `M` ficam sem binding enquanto inventário multi-linha, diário e mapa não existirem.
- **Contexto:** `UseTool` escolhe ferramenta ou semente pela categoria do item selecionado; `CheckAction` prioriza NPC no tile alvo e, sem NPC, colhe cultivo maduro. Mouse usa o alvo do cursor e teclado usa o alvo direcional; a validação de alcance, ocupação e elegibilidade permanece no Game. `CheckAction` não remove objetos colocados.
- **Engine:** `MouseInputSource<TAction>` ganhou `WheelDelta`, bordas de botão esquerdo/direito/meio e um construtor com `Func<MouseState>` para testes determinísticos; `IMouseInputState` documenta o contrato. A Engine continua sem conhecer farming, inventário ou regras de ação.
- **Hotbar:** seleção direta por `HotbarSlot1`–`HotbarSlot10`, movimento com wrap por `-`/`+` e roda, e clique esquerdo em slot. A seleção direta reutiliza `DemoUiState.SelectHotbar`; o consumo de ponteiro e a barreira de foco permanecem no jogo.
- **Organização:** `CCChaos.Game` foi dividido mecanicamente em `Gameplay/Input`, `Gameplay/Npc`, `Gameplay/Farming`, `World`, `Presentation/UI`, `Presentation/Rendering`, `Presentation/Audio`, `Persistence` e `Diagnostics`, com `git mv`, namespaces e APIs preservados. A extração de qualquer mecanismo para a Engine exige prova de responsabilidade genérica e não foi feita neste lote.
- **Substituição documental:** esta decisão substitui as descrições correntes de `G`/`H`/`N`, `Q`/`R`, `I`, clique esquerdo de inspeção e `SelectTarget` em README, ARCHITECTURE e GAME_DEVELOPMENT_GUIDE. D064–D067 permanecem como registro histórico e não são reescritas.

**Consequências:** a suíte passou de 631 para **636 testes** em Debug e Release, com builds de 0 warnings/erros, `--validate-content` de 0 erros/0 avisos, smoke de 180 frames, perfil de 1.800 frames e 1.000 ciclos com save isolado. A inspeção visual, o áudio e a interação manual não foram executados pelo agente; a aceitação do novo esquema e do próximo lote continua pendente. Nenhum commit, push ou tag foi criado; `phase-17` permanece a última tag.

## D069 — Calendário 6h–2h, sono e processamento noturno na Fidelidade 5.0

**Contexto:** o Lote 2 da Fidelidade 5.0 exigiu substituir o dia contínuo de 24 h por um ciclo de Stardew-like, com calendário, sono voluntário, colapso às 2h, agricultura noturna, reconciliação de áreas inativas, save/migração e UI compacta. O código existente já possuía `SimulationClock` autoritativo com taxa `600/7`, `SimulationScheduler` one-shot, `JsonSaveStore` v1, `FarmingSession` game-owned e cenas gráficas descartáveis. A especificação proibiu um segundo relógio, um segundo scheduler e um save paralelo.

**Decisão:** manter `SimulationClock.WorldTicks` como única autoridade e implementar o calendário como política do Game, com uma transição de fim de dia única e publicada somente após save bem-sucedido.

- **Modelo:** zero = Primavera 1, Ano 1, 06:00; dia absoluto = `WorldTicks / 24h`; janela jogável de 06:00 a 26:00; despertar no próximo múltiplo de 24 h. Quatro estações de 28 dias, com Inverno 28 → Primavera 1 do ano seguinte. A exibição é quantizada em blocos de dez minutos por aritmética inteira e limitada a 26:00; a taxa e o resto fracionário existentes foram preservados.
- **Componentes:** `GameCalendar`, `GameDate` e `DayTransitionPlanner` ficam em `Gameplay/Calendar/`, são puros e testáveis sem gráficos. Não foi criado um segundo relógio, contador de estação ou fila temporal.
- **Sono e colapso:** o ponto de sono é autorado em Room `(19,11)`, com spawn de despertar coincidente e prop de cama `48×16`. `CheckAction` contextual abre o prompt modal; confirmar reutiliza `CheckAction`/`AdvanceDialogue` e cancelar usa `Esc`, sem tecla dedicada. O colapso às 26:00 usa o mesmo fluxo.
- **Ordem da transição:** preparar agricultura candidata a partir de uma cópia restaurada; montar o DTO candidato com jogador/NPCs no despertar, relógio no próximo dia e versão de calendário; validar; gravar; somente então descartar eventos vencidos, publicar relógio/agricultura e trocar a cena. A sessão viva e o último save íntegro não são mutados antes do sucesso.
- **Idempotência e falhas:** a transição é não reentrante; repetir a preparação da mesma origem não duplica crescimento; falha no sono mantém o prompt e falha no colapso mantém o gameplay bloqueado, com retry após um segundo. O retry não avança o dia nem aplica um segundo passo de crescimento.
- **Scheduler:** a Engine ganhou `SimulationScheduler.DiscardDue`, que remove eventos vencidos sem executar callbacks e preserva os eventos do próximo dia. O Game decide o limite `wake - 1`; não há segunda fila. O load reconstrói o scheduler no tempo restaurado.
- **Agricultura:** `FarmingState.AdvanceToDay` continua processando todas as áreas persistidas, inclusive inativas, em uma passagem por célula. O dia do plantio não conta antecipadamente; uma rega vale no máximo um passo e é consumida no limite; solo seco não cresce nem mata; `LastProcessedDay` impede reprocessar. Regrowth e colheita foram preservados. Sem estações nas definições atuais, nenhuma morte sazonal foi inventada.
- **Persistência:** o envelope continua na versão 1. `DemoSaveData.CalendarVersion` atual é 1; saves sem o campo são versão 0 e migram uma única vez no load, limitando o horário ao último instante jogável do mesmo dia e preservando dia, farming e cursores de área. A migração é idempotente; save legado sem farming permanece versão 0 e tolerante. O save de fim de dia reutiliza o mesmo `save.json` e `JsonSaveStore`.
- **Cenas:** a Engine ganhou `SceneManager.DiscardPendingChange` para liberar uma cena pendente ainda não ativada. O despertar descarta uma troca de cena pedida no mesmo update, suprime input até a liberação e ativa a nova cena com tempo zero; seu primeiro update é ignorado para não repetir a borda de confirmação.
- **UI:** data/horário compactos no cabeçalho, atualizados por bloco de dez minutos; prompt de sono no passe de UI existente. HUD, hotbar, menu, tooltip, F12, foco modal e consumo de ponteiro foram preservados.
- **Organização:** nenhum arquivo foi movido. `Gameplay/Calendar/` é o único agrupamento novo; o restante foi KEEP ou EXTEND. `DemoGame` continua coordenador, com calendário, plano, candidato e migração extraídos.

**Consequências:** a suíte passou de 636 para **669 testes** em Debug e Release (0 falhas, 0 skips). Builds, `--validate-content`, smoke, perfil e ciclos passaram com save isolado. O runtime verificou colapso, retry após falha de escrita, migração legada e reload sem crescimento duplicado. A confirmação de sono por input físico, a inspeção visual e o áudio não foram verificados manualmente; a tentativa com XTEST não entregou teclas ao processo por foco/janela e não é apresentada como evidência. Nenhum commit, push ou tag foi criado; `phase-17` permanece a última tag e o Lote 2 não está formalmente aceito.

## D070 — Terreno autorado e interação de props na Fidelidade 5.0

**Contexto:** o Lote 3 da Fidelidade 5.0 exigiu aproximar mapas, localizações, terreno cultivável e interações contextuais do comportamento de Stardew Valley, sem reimplementar os Lotes 1/2, sem criar uma segunda infraestrutura no Game e sem alterar o schema de save. O código já possuía `TiledMapReader`, `TileMap`/`TileLayer`, `ICollisionSource`, `TileCollision`, `DynamicObstacleGrid`, `WorldState`/`AreaWorldState`, `TargetResolver`, `SceneManager`, props autorados e a região de farmland `courtyard.garden`. A lacuna real era a ausência de metadados de terreno autorados e de uma interação de mapa encadeada ao `CheckAction`.

**Decisão:** manter o mapa autorado imutável e adicionar uma camada mínima de semântica de terreno compartilhada entre runtime e validação, com a interpretação game-owned.

- **Engine:** `TileLayer.Properties` preserva as propriedades autoradas da camada; `TileMap.GetTileProperties(layer, column, row)` resolve as propriedades tipadas do tile pelo GID, rejeita camada de outro mapa e retorna vazio para célula vazia. O `TiledMapReader` continua sendo o único parser do subset Tiled. Nenhum conceito de farming, diálogo ou gameplay entrou na Engine.
- **Game:** `World/TerrainSemantics` define `layerRole = "terrain"`, exige exatamente uma camada de terreno e interpreta `terrain` (string), `farmable` (bool, padrão `false`) e `diggable` (bool, padrão `false`). `farmable` exige `diggable`; célula sólida não é cultivável. `MapAssets.Definition.Read` e `ContentValidator` usam a mesma leitura, sem um segundo parser ou semântica divergente.
- **Localização:** `farmable` é capacidade do tipo de tile, não autorização universal. A região autorada de farmland continua sendo a política de localização; `DemoScene.IsFarmingTarget` exige região **e** terreno farmável. `diggable` permanece metadado; a enxada não foi ampliada para fora da região.
- **Interação:** props Tiled aceitam `checkDialogueId` opcional. `MapAssets` lê o campo e `ContentValidator` confere a referência contra `dialogue.json`. A placa `sign.courtyard` em `(19,15)` usa o `CheckAction` existente, com prioridade NPC → cultivo → prop → sono → NPC próximo. Portais continuam por contato; não foi criado um interpretador de ações nem um sistema universal de `TouchAction`.
- **Não mudanças:** nenhum schema de save, `CalendarVersion`, região de farming, relógio, sono, colisão, cena ou formato Tiled foi alterado. O novo metadado é autorado e não persistido; portanto não há migração.
- **Compatibilidade:** o ponto de sono `(19,11)`, a cama sólida `(19–21,12)`, o spawn `wake` e a confirmação modal permanecem. A placa não ocupa o ponto de sono, não é removível e tem footprint sólido próprio.

**Alternativas rejeitadas:** uma flag global `Passable`; tratar `Diggable` como autorização de plantio em qualquer local; mover a lista de cultivos ou a região de farmland para o parser Tiled; criar um segundo parser para o validador; usar reflexão/script para ações de mapa; adicionar propriedades persistentes de terreno sem necessidade; e substituir o fluxo de sono por contato.

**Consequências:** a suíte passou de 669 para **684 testes** em Debug e Release (0 falhas, 0 skips) com a cobertura nova de terreno, metadados de camada, validação de referência de placa, região de farmland e defaults `false` das capacidades opcionais. Builds continuam com 0 warnings/erros e `--validate-content` com 0 erros/0 avisos. A Engine recebeu apenas a extensão genérica de leitura de propriedades; o Game manteve ownership de terreno, farming, conteúdo e interação. A inspeção visual, o áudio, a confirmação física do sono, Windows e Android continuam pendentes de verificação manual. Nenhum commit, tag ou push foi criado; `phase-17` permanece a última tag e o Lote 3 não está formalmente aceito.

## D071 — Escala independente da interface na Fidelidade 5.0

**Contexto:** o Lote 5A adicionou zoom real do mundo e o 5B preservou a oclusão autorada, mas a UI continuava fixa em 480×270. O 5C autorizou uma escala independente de **75% a 150% em passos de 5%**, ajustável no menu existente, sem alterar a câmera, a resolução interna, o render target, a composição final ou o save. O código já possuía `PresentationLayout` para janela → interno, um único passe de UI e geometria lógica implícita em `DemoHudLayout`/`DemoUiState`; faltava uma transformação explícita entre UI lógica e resolução interna e uma inversa única para o ponteiro.

**Decisão:** separar a escala da UI do zoom do mundo e manter uma única geometria lógica compartilhada por desenho e hit testing.

- **Configuração:** `uiScalePercent` é inteiro de 75 a 150 em passos de 5, com ausência equivalendo a 100. Tipo errado, `null`, overflow, fora da faixa ou fora do passo falham com `JsonException`; não há normalização silenciosa. O campo é independente de `worldZoomPercent` e é lido na inicialização.
- **Engine:** `UiScaleTransform` calcula `Scale`, o tamanho lógico com divisão para baixo, `ToInternal`, `ToLogical` e `TryWindowToLogical`. A conversão de janela aplica primeiro `PresentationLayout.TryWindowToInternal` e depois a escala da UI, rejeitando letterbox. `SpriteRenderer.BeginUi(float scale)` aplica a transformação no passe existente. `PresentationLayout`, `Camera2D`, culling e o render target não foram alterados.
- **Game:** `DemoUiState` valida a escala e mantém a transformação, o tamanho lógico, o texto `NN%` e a geometria do HUD/menu. `DemoHudLayout` recebe o tamanho lógico; `DemoGame` re-quebra instruções e reconstrói HUD, diálogo e catálogo fora do draw. `DemoDialogue` pagina no espaço lógico, `DemoTooltipView` usa `LogicalBounds` e `DemoUiPointer` usa a mesma inversa do desenho.
- **Fluxos independentes:** o mundo continua `world → Camera2D.Zoom → interno`; a UI continua `lógica → uiScale → interno`; o ponteiro faz `janela → interno → lógico`. A escala da UI não altera câmera, culling, targeting, farming, calendário, NPCs ou composição final, e o zoom do mundo não altera a UI.
- **Layout:** em 100% a geometria histórica é preservada. Em 150%, a viewport lógica é 320×180; a hotbar mantém 12 slots, o menu mantém 4×3, o tooltip abre acima da barra, diálogo/calendário/F12/prompt de sono cabem e a barra de dicas trunca com `...`. O truncamento é cacheado por texto/largura. Em escalas altas, o menu compacta slot/gap/padding para não cobrir a hotbar; o áudio do cabeçalho pode ser omitido e os diagnósticos compactados.
- **Controle:** o rodapé “Escala da interface” do menu existente tem `−`, valor e `+`; cada clique ajusta 5 pontos, os botões ficam desabilitados em 75/150 e não há wrap ou repetição por botão mantido. O clique é consumido uma única vez, a nova geometria só vale no update seguinte e ponteiro/hover são limpos. O controle exige menu aberto e não atua durante diálogo ou prompt de sono. Não foi criado atalho global; `F2` continua alternando somente `integer`/`fit`.
- **Persistência:** a alteração feita no menu é somente de sessão; `settings.json` e `save.json` não são reescritos. O schema e a versão do save não mudaram.

**Alternativas rejeitadas:** escalar a câmera ou o render target em vez da UI; criar segundo renderer, segunda câmera, `UiManager` ou target adicional; aceitar percentuais livres fora do passo de 5; paginar o menu em vez de compactá-lo; adicionar atalho global para a escala; gravar automaticamente a escolha do menu no `settings.json`.

**Consequências:** a suíte passou de 780 para **905 testes** em Debug e Release (0 falhas, 0 skips), com as 16 escalas válidas, configuração inválida, independência de `worldZoomPercent`, 803×487 em `integer`/`fit`, round-trip, bordas half-open, layout/click, menu compacto, limites do controle e clique consumido uma vez. Builds ficaram em 0 warnings/erros e `--validate-content` em 0 erros/0 avisos. Smoke Debug de 180 frames passou em 100% e em uma cópia isolada com 150%, ambos com **188 updates / 180 frames** e recursos 0/0/0; o perfil Release de 1.800 frames terminou com **1.826 updates**, 0 bytes de draw nos quatro cenários e 344 bytes no update de `walking`. `--scene-cycles` não foi executado porque o lote não altera ativação/descarte de cenas nem criação de recursos. A inspeção visual, o áudio, o input físico e Windows/Android continuam pendentes. Nenhum commit, tag ou push foi criado; `phase-17` permanece a última tag e o Lote 5C não está formalmente aceito.

## D072 — Mapa Farm do Lote 6B e lançador local

**Contexto:** o 6B autorizou uma fazenda original de 80×64 tiles, preparada para o 6C, sem registrar área nem alterar Pátio/Sala, save, portais, NPCs, input, câmera, farming ou schemas. O 6A entregou dois atlas provisórios de 128×128 e um subconjunto Tiled já suportado. Também foi pedido um único lançador `./play` com SDK fixado e save isolado.

**Decisão:** manter a Engine em KEEP e concentrar a autoria no Game.

- `Farm.tmj` é conteúdo novo do Game, com `firstgid` locais 1/65; não reutiliza 9/73 do Pátio. A única camada `layerRole=terrain` é `Ground`; as 13 árvores usam camadas próprias `depthMode=feet`. O mapa não entra em `settings.json`, save, agendas, portais ou farming.
- A água é sólida somente no novo mapa por `solid=true` no tile, mecanismo já lido por `TileSet`/`TileMap`; o Pátio não foi alterado e não foi criado um segundo sistema de colisão.
- As reservas de casa/estufa/celeiro/entrega/correio usam pátios de trilha não farmáveis, sem sprites, portas ou interações fictícias. O campo principal, o secundário e a parcela de teste usam terra farmável/escavável.
- `scripts/art/generate_farm_map.py` é a fonte determinística do `.tmj` e das prévias; o `.tmj` gravado é relido e validado pelo leitor real em `FarmMapTests`.
- `play` é um launcher Bash na raiz: SDK fixado em `$HOME/.local/share/ccchaos/dotnet`, sem fallback; save isolado por padrão em `${TMPDIR:-/tmp}/ccchaos-play-<UID>`; `--personal` opt-in; `--build` explícito; argumentos após `--` intactos; sem `eval`, restore ou build implícito.

**Alternativas rejeitadas:** registrar a fazenda apenas para o validador global; alterar `Courtyard.tmj` para tornar a água sólida; criar autotiler, segundo parser, renderizador ou asset manager; usar sprites de construção inexistentes; aceitar fallback para o .NET do sistema; fazer build/restore automático no lançador.

**Consequências:** a suíte passou de 905 para **909 testes** em Debug e Release (0 falhas, 0 skips); builds 0 warnings/erros; `--validate-content` 0/0 na origem e na saída compilada; smoke Debug 223 updates/180 frames e Release 186/180, recursos 0/0/0. O mapa está tecnicamente preparado, mas **não é jogável nem visualmente aprovado**; a arte é a provisória do 6A e a fazenda não foi aberta no runtime. Próximo passo permitido: 6C com autorização explícita. Nenhum commit, stage, tag, push, reset ou clean foi criado; `HEAD` é `51ba7a3` e `phase-17` continua a última tag.

## D073 — Fazenda jogável no Lote 6C

**Contexto:** o 6B entregou `Farm.tmj` como mapa preparado, porém não registrado, sem spawns, portais, farming, NPC ou save. O 6C autorizou tornar a fazenda a área inicial jogável, conectar Pátio/Sala nos dois sentidos, adicionar as duas regiões de cultivo, colisão estática de tronco e uma visita do NPC existente, sem iniciar a Fase 18. A suíte estava em 909 testes; a Engine não precisava de novo mecanismo genérico.

**Decisão:** registrar a fazenda como conteúdo do Game e manter a Engine em KEEP.

- `settings.json` lista `Maps/Farm.tmj` primeiro em `mapFiles`, com `sceneNames[0] = "Fazenda"`. Um jogo novo usa a primeira cena; o `areaId` salvo continua autoritativo no load.
- `Farm.tmj` recebe `start`/`room` e `toCourtyard`/`toRoom`; Pátio e Sala recebem `toFarm` e o spawn de chegada `farm`. Os spawns de chegada ficam fora dos retângulos de portal, evitando loop imediato, e Pátio↔Sala é preservado.
- `farmland.json` declara `farm.main` `(9,20,22,17)` e `farm.secondary` `(36,24,9,9)`; a parcela de teste 8×6 permanece dentro de `farm.main`. `courtyard.garden` não foi alterado.
- A colisão de tronco usa uma camada `Obstacles` com o tile transparente local 63 de `FarmProps` (GID 128) marcado `solid=true` na base de cada árvore. A copa 3×4 não é sólida. Cercas continuam sem colisão e ficam documentadas como provisórias, pois torná-las sólidas poderia fechar rotas autoradas.
- A agenda `default` de `courtyard.greeter` ganhou `10:00 travel farm (11,9)`, `11:00 visit farm (5,16)` e mantém `12:00 travel room (14,13)`. A visita reutiliza o roster, o scheduler e os portais existentes; não há NPC novo, clone ou rota multi-hop.
- O save v1 não mudou. Saves legados no Pátio/Sala continuam aceitos; snapshots de áreas inativas, inclusive da Fazenda, são preservados. A validação rejeita jogador/objeto sobre tronco, portal ou farmland.
- A Engine não foi alterada: `TiledMapReader`, `TileMap.IsSolid`, colisão, `MapAssets`, cena, navegação e persistência existentes já cobriam o caso.

**Alternativas rejeitadas:** criar um segundo sistema de colisão para árvores; marcar a camada 3×4 inteira como sólida; tornar cercas sólidas sem garantir as rotas; duplicar o NPC ou criar um scheduler específico da Fazenda; mudar o schema de save; registrar a fazenda apenas no validador; mover regras de farming ou agenda para a Engine.

**Consequências:** a suíte passou de 909 para **919 testes** em Debug e Release (0 falhas, 0 skips), sendo 9 focais do 6C e 1 da regressão do perfil. Builds ficaram em 0 warnings/erros; `--validate-content` retornou **0 erros/0 avisos** na origem e nas saídas compiladas Debug/Release. O smoke isolado de 180 frames iniciou em **Fazenda**, terminou com código 0, **850 updates/180 frames** na primeira execução e **190/180** na reexecução final, com recursos 0/0/0; a primeira amostra registrou throttling. `--scene-cycles 1000` concluiu **1.065 updates/1.035 frames**, exercitou a Fazenda e descartou recursos em 0/0/0. O perfil foi corrigido para iniciar explicitamente no **Pátio** (`DemoPerformanceRun.StartingAreaId`), sem herdar o mapa inicial de jogo novo; o roteiro evita o novo portal `toFarm` e concentra as amostras nos primeiros 1.100 updates. A execução final completou **1.822 updates / 1.800 frames**, quatro cenários, **0 bytes de alocação no draw** e recursos 0/0/0. A travessia, o farming e o sono por input físico não foram automatizados; a inspeção visual, a arte final e a aceitação estética continuam pendentes. Os lotes 6A–6C foram registrados no commit local `8f9b024`; nenhuma tag, push, reset ou clean foi criado. A tag `Fidelidade` permanece em `51ba7a3` e `phase-17` continua a última tag `phase-N`.

## D074 — Correções de apresentação e jogabilidade da Fase 17.2

**Contexto:** após o teste manual da Fazenda com `./play`, seis defeitos pontuais foram relatados: travessia de cercas/arbustos/pedras/troncos cortados; teleporte indesejado para a Sala na parte superior da Fazenda; solo úmido voltando a parecer seco quando uma semente era plantada; distorção de fontes e ícones em escalas reduzidas da UI (75–85%); nomes espremidos sob cada slot do menu 4×3; e excesso de diagnósticos e dicas ocupando a tela durante a gameplay.

**Decisão:** implementar correções focais e pontuais preservando a fronteira Engine/Game.

- **Colisão de props:** a camada `Obstacles` de `Farm.tmj` e do gerador `scripts/art/generate_farm_map.py` foi ampliada para 149 células sólidas (GID 128 com `solid=true`), cobrindo o footprint físico de cercas, pedras, arbustos e troncos caídos, mantendo vãos de passagem transitáveis e comprovados por testes de BFS e colisão negativa.
- **Remoção de portal superior:** o gatilho `toRoom` na Fazenda e o link reverso correspondente em `Room.tmj` foram removidos. A troca intencional para testes continua disponível via `F3` e a Sala continua acessível via Pátio.
- **Solo úmido sob cultivo:** a apresentação visual foi corrigida derivando uma textura de plantas (`FarmingAssets.PlantTexture`) via `FarmingAtlas.CreatePlantLayer`, que remove o fundo de terra seca dos frames de cultivo originais. A cena desenha o solo preparado (seco ou molhado conforme o estado real) e a planta transparente sobreposta na ordenação de profundidade.
- **Legibilidade de UI (75–150%):** na Engine, adicionado `UiRasterSnap` para alinhar posições, dimensões e retângulos de UI aos pixels inteiros do render target sob `SamplerState.PointClamp`. O Game e a Engine continuam compartilhando exatamente as mesmas transformações para desenho e hit testing.
- **Nomes do inventário:** removida a renderização de nomes sob cada slot na grade 4×3 de `DemoMenuView`. O nome completo e quantidade passam a ser exibidos contextualmente no `DemoTooltipView` ao passar o mouse ou selecionar o slot.
- **Toggle de diagnósticos e dicas:** adicionado controle "Mostrar diagnósticos e dicas" no menu `E`/`Esc` (`DemoUiState.ShowDiagnosticsAndHints`). Quando desativado, oculta cabeçalho, legenda de teclas, dicas e overlay de F12 durante a gameplay, preservando o HUD essencial (hotbar, relógio, diálogos, sono) e as métricas internas.

**Alternativas rejeitadas:** criar sistema de colisão dinâmico para cercas antes da Fase 18; modificar os arquivos PNG de arte provisória; criar atalho de teclado global para ocultar dicas fora do menu; persistir o toggle em `settings.json` ou `save.json`; forçar reamostragem bilinear na UI.

**Consequências:** a suíte passou para **987 testes** em Debug e Release (0 falhas, 0 skips). Builds Debug/Release com 0 warnings/0 erros; `--validate-content` com 0 erros/0 avisos. Smokes de 180 frames e perfil Release de 1.800 frames confirmaram encerramento normal com 0/0/0 recursos e **0 bytes de alocação no draw** nos quatro cenários. A validação física final com `./play` permanece como responsabilidade manual do proprietário. Nenhum commit, stage, tag, push, reset ou clean foi criado.

## D075 — Catálogo Game-owned de recursos e colisão reidratada no 18A

**Contexto:** a Fazenda já tinha 13 árvores e 5 pedras em camadas visuais `Tree_*`/`Rock_*`, mas seus 23 footprints físicos viviam na camada estática `Obstacles` (143 células). O 18A foi autorizado a introduzir recursos conversíveis com IDs estáveis, provar os estados puros `intact`/`stump`/`removed` e reidratar a colisão inicial, **sem** ferramentas, recompensas, mudança de save ou migração visual. Remover um recurso não pode liberar uma célula estática compartilhada com cerca, água ou outro obstáculo permanente.

**Decisão:** criar um domínio de recursos Game-owned e manter a Engine em KEEP.

- `Data/resources.json` é a autoridade de tipos e instâncias e é **emitido pelo mesmo gerador** de `Farm.tmj` a partir das listas `TREES`/`ROCKS`. O documento v1 declara 2 tipos (árvore 10+5 acertos; pedra 1 acerto) e 18 instâncias com ID estável, área, tipo, camada visual e `blockingCells`.
- Somente as 23 células convertidas saíram de `Obstacles` (143→120). O gerador rejeita footprint de recurso sobre obstáculo permanente; cercas, arbustos, troncos caídos, água, spawns, portais, farmland e corredores de NPC permanecem intocados.
- `ResourceState`/`ResourceSession` são puros e versionados; `DemoGame` é dono da sessão, que sobrevive às trocas de área. Cada `DemoScene` usa `ResourceCollisionHydrator` sobre o `DynamicObstacleGrid` existente, mantendo uma contribuição por célula e removendo apenas o que adicionou.
- A camada visual `Tree_*`/`Rock_*` continua sendo a única representação no 18A. Não há sprite paralelo, entidade de recurso na cena ou migração de desenho.
- `ResourceValidator` é compartilhado por `DemoGame.LoadContent` e `--validate-content`; `DemoSaveData.Validate` recebe o catálogo opcional e trata todo recurso como intacto, sem alterar o schema de save.
- A Engine não foi alterada: `DynamicObstacleGrid` já compõe bloqueadores dinâmicos independentes com `TileMap.IsSolid` e já oferece `AddObstacle`/`RemoveObstacle`.

**Alternativas rejeitadas:** manter o footprint na camada estática e “descontar” colisão em runtime; criar uma segunda grade de colisão ou mover o catálogo para a Engine; marcar a copa 3×4 inteira como sólida; persistir o estágio no save do 18A; migrar a renderização para sprites de recurso neste lote; remover uma célula estática compartilhada com cerca/água para “liberar” o recurso.

**Consequências:** builds Debug/Release com 0 warnings/0 erros; **996 testes** em cada configuração (0 falhas, 0 skips); `--validate-content` com 0 erros/0 avisos na origem e na saída compilada; gerador determinístico em duas execuções; smoke de 180 frames iniciado na Fazenda com 346 updates/180 frames, recursos 0/0/0 e código 0. O 18A não expõe ferramenta/dano/recompensa, não atualiza o visual do toco, não grava estado no save e não prova a remoção por input físico. O próximo passo permitido era o 18B, executado em seguida e registrado em D076. O trabalho permanece não commitado; `HEAD` é `a2aeb9b`, `phase-17` continua a última tag e nenhum commit, stage, tag, push, reset ou clean foi criado.

## D076 — Ferramenta autorada, toco por linha e colisão reidratada no 18B

**Contexto:** o 18A deixou os 18 recursos com estado puro e colisão reidratada, mas sem uso jogável: `UseTool` só conhecia enxada/regador, nenhuma ferramenta alcançava árvore/pedra e o desenho permanecia estático. O 18B foi autorizado a expor machado/picareta, dano, transições `intact`→`stump`→`removed`, atualização de colisão/navegação e recorte visual mínimo do toco, **sem** recompensa, regeneração, persistência ou migração de save.

**Decisão:** manter o domínio em Game e expressar ferramenta e toco como dados autorados, reutilizando a camada visual e a grade dinâmica existentes.

- `Data/resources.json` v2 adiciona `toolItemId` por tipo e `stumpRows` por visual. O gerador emite ambos; o parser rejeita ferramenta inválida e incoerência entre `stumpRows` e `HasStump`. Para tipo com toco, as células de bloqueio precisam ficar na linha inferior visível.
- `ResourceValidator` recebe o `ItemCatalog` e exige ferramenta existente e de categoria `tool`; `DemoGame.LoadContent` e `--validate-content` passam a mesma instância. O catálogo continua sendo a autoridade de IDs e footprints.
- `ResourceSession.ApplyHit(id, selectedItemId)` só muta com a ferramenta autorada; `WrongTool` e recurso removido não incrementam `Version`. `TryGetAt` só encontra células bloqueantes vivas, nunca a copa.
- `DemoScene` resolve recurso antes do farmland. Em mudança de estágio, reaplica o hidratador, invalida a navegação de NPCs e reconstrói a faixa estática. O toco continua bloqueando; a remoção libera apenas a contribuição dinâmica.
- O recorte do toco usa a linha local da própria camada (`Height - StumpRows`), sem sprite, atlas ou camada novos. Removido não gera item de desenho.
- `axe`/`pickaxe` entram em `items.json` (frames 24/25) e no inventário inicial, após envasar/regador. `Farming.png` cresce para 128×64 (8×4); os frames 0–23 são preservados e 26–31 ficam reservados.
- A Engine permanece em **KEEP**: `DepthElement` já expõe as células locais e `DynamicObstacleGrid` já compõe a colisão.

**Alternativas rejeitadas:** criar sprite/atlas separado para toco; adicionar uma camada de mapa por estágio; guardar ferramenta no tipo de tile ou no mapa; permitir qualquer ferramenta e “descontar” dano; persistir o estágio no save do 18B; migrar inventários já salvos para inserir machado/picareta; implementar recompensa/queda de item neste lote.

**Consequências:** builds Debug/Release com 0 warnings/0 erros; **998 testes** em cada configuração (0 falhas, 0 skips); `--validate-content` com 0 erros/0 avisos na origem e na saída compilada; gerador determinístico em duas execuções; smoke de 180 frames iniciado na Fazenda com 241 updates/180 frames, recursos 0/0/0 e 0 bytes de alocação no draw estável. O 18B não concede recompensa, não regenera recursos, não grava o estágio no save e não migra inventários antigos; carregar save reinicia os recursos intactos. A inspeção manual dos golpes, do toco, da colisão removida, dos ícones e do save/load continua pendente. O próximo lote dependia de autorização explícita e foi executado como 18C, registrado em D077. O trabalho permanece não commitado; `HEAD` é `a2aeb9b`, `phase-17` continua a última tag e nenhum commit, stage, tag, push, reset ou clean foi criado.

## D077 — Recompensa atômica e snapshot de recursos no 18C

**Contexto:** o 18B tornou árvores e pedras conversíveis, mas não concedia materiais, não persistia estágio/HP/colisão e não reconciliava inventários legados anteriores ao machado/picareta. O 18C foi autorizado a completar somente esse ciclo, mantendo o save v1 e sem drop físico, RNG, regeneração ou UI nova.

**Decisão:** manter recompensa, capacidade, catálogo e persistência no Game e reutilizar as APIs existentes da Engine e do inventário.

- `resources.json` v2 declara `intactReward`/`stumpReward` com item e quantidade explícitos: 12 wood ao derrubar a árvore, 5 wood ao remover o toco e 1 stone por pedra. `wood`/`stone` são itens empilháveis (`maxStack=99`) nos frames 26/27 do atlas existente; o validador compartilhado exige item existente, empilhável e compatível com o estágio.
- `ResourceSession.ApplyHit` devolve `ResourceHitOutcome` com a recompensa apenas na transição concluída. `DemoScene` pré-valida a recompensa inteira com `Inventory.CanAdd`; `InventoryFull` não altera HP, estágio, colisão, `Version` nem itens. A publicação adiciona ao mesmo `Inventory` vivo e reaplica somente o footprint dinâmico afetado.
- `DemoSaveData.Resources` é um campo opcional e aditivo com lista esparsa por `areaId` + `instanceId` estável, `stage` e `remainingHits`; ausência é o estado autoral inicial. `ResourceSession.Restore` valida o candidato inteiro antes da publicação, e a validação do save usa a colisão restaurada. O envelope v1, `CalendarVersion=1`, a escrita atômica e o limite de 1 MiB não mudaram.
- F5 captura inventário e recursos no mesmo snapshot; F9 valida e constrói a cena antes de substituir a sessão viva; o candidato de sono/colapso inclui ambos e só publica após gravação bem-sucedida. Nenhum desses caminhos concede loot.
- Inventários legados sem machado/picareta recebem uma reconciliação única em slots vazios; se faltar espaço, o marcador persistente `ToolReconciliationPending` é salvo e consumido apenas quando uma operação real libera capacidade (plantar a última semente). O kit inicial nunca é recriado sobre inventário existente.
- A Engine permaneceu em **KEEP**: `DynamicObstacleGrid`, `DepthElement`/`DepthSort` e `JsonSaveStore` já ofereciam os mecanismos necessários.

**Alternativas rejeitadas:** usar `Add` como teste de capacidade e aceitar escrita parcial; conceder loot no load/reidratação/troca de área/sono; criar segundo inventário, fila de loot, drop físico ou RNG; persistir por GID/índice de camada; trocar a instância viva de `Inventory`; recriar o kit inicial em save legado; incrementar o envelope do save ou criar arquivo separado; mover regras de recurso para a Engine.

**Consequências:** builds Debug/Release com 0 warnings/0 erros; **1012 testes** em cada configuração (0 falhas, 0 skips); `--validate-content` com 0 erros/0 avisos na origem e na saída Release; smoke de 180 frames iniciado na Fazenda com 215 updates/180 frames, recursos 0/0/0 e 0 bytes de alocação no draw estável. O 18C não implementa drop físico, RNG, profissão, regeneração, energia/XP, crafting, ferramenta melhorada ou UI nova. A inspeção manual de golpes, ícones/tooltips, inventário cheio, F5/F9, sono e troca de área continua pendente. O 18D foi executado em seguida e está registrado em D078. O trabalho permanece não commitado; `HEAD` é `a2aeb9b`, `phase-17` continua a última tag e nenhum commit, stage, tag, push, reset ou clean foi criado.

## D078 — Integração de produção e transação de sono no 18D

**Contexto:** o 18C tinha o domínio e o save de recursos, mas a suíte não provava o caminho de produção do golpe nem a orquestração completa de sono/colapso. O 18D foi autorizado a fechar somente essas lacunas, sem nova mecânica, novo save ou Fase 19.

**Decisão:** manter a execução e a transação no Game, reutilizando as APIs existentes, e provar as duas pelos mesmos tipos chamados pelo jogo.

- `ResourceActionExecutor` é a execução única de `DemoScene.ExecuteToolAction`: recebe o alvo resolvido, pré-valida a recompensa inteira, aplica o golpe e publica material/colisão/navegação/draw somente em transição. O caminho de input, alcance, ferramenta errada, alvo removido e inventário cheio passa por ele; não há segundo resolver ou executor de teste.
- `DayTransitionRunner` é a transação compartilhada de `DemoGame` para sono voluntário e colapso: planeja, prepara farming/clock/NPCs, captura recursos e inventário, valida o candidato, cria a cena de destino, grava e só então publica. Falha de validação/escrita descarta a cena candidata, preserva o estado vivo e não publica; o retry avança exatamente um dia. A escolha entre sono voluntário e colapso permanece no `DemoGame`.
- A cena/entidade só é publicada pelo callback de sucesso; a falha de validação também não cria nem grava candidato. F5 continua distinto: o último arquivo válido sobrevive, embora loot já obtido em memória possa não estar nele.
- A Engine permaneceu em **KEEP**: `DynamicObstacleGrid`, `DepthElement`/`DepthSort` e `JsonSaveStore` já eram suficientes. Nenhum manager, renderer, textura ou store novo foi criado.

**Alternativas rejeitadas:** manter um executor/runner exclusivo de teste; publicar cena ou estado vivo antes da gravação; refazer a transação de sono em paralelo; tratar falha de validação como sucesso; criar um segundo save ou envelope; mover a política de recursos para a Engine.

**Consequências:** builds Debug/Release com 0 warnings/0 erros; **1020 testes** em cada configuração (0 falhas, 0 skips); `--validate-content` com 0 erros/0 avisos nas três formas; smoke de 180 frames na Fazenda com 318 updates/180 frames e 0 bytes no draw estável; perfil Release de 1800 frames no Pátio com 1845 updates/1800 frames, `inactiveUpdates=0` e 0 bytes estáveis; 1000 ciclos com cenas/texturas/entidades em `1/1/2` e recursos `0/0/0`. Os testes não instanciam `DemoScene`/`DemoGame` por exigirem `GraphicsDevice`; exercitam as mesmas classes de produção. A inspeção manual de golpes, toco, ícones, inventário cheio, F5/F9, sono, troca de área e reinício continua pendente, assim como aparência, input físico, áudio, Windows e Android. O perfil não mede destruição de recursos na Fazenda. O 18D termina aqui; a Fase 19 não foi iniciada. O trabalho permanece não commitado; `HEAD` é `a2aeb9b`, `phase-17` continua a última tag e nenhum commit, stage, tag, push, reset ou clean foi criado.

## D079 — Núcleo de combate 2D na Engine e fatia jogável com espada no 19A

**Contexto:** a Fase 18 foi encerrada em `699e36d` (`phase-18`). Para iniciar a Fase 19 sem misturar regras da demo com mecanismos genéricos nem antecipar inimigos ou save de combate, o 19A foi autorizado a entregar infraestrutura reutilizável de vida, dano, hitboxes/hurtboxes e janela temporal na Engine junto à fatia jogável com `starterSword` e boneco de treino inerte na Sala.

**Decisão:** evoluir `CCChaos.Engine` com `CCChaos.Engine.Combat` e manter catálogo, item, executor, alvo e apresentação em `CCChaos.Game.Combat`:

- **Engine (`CCChaos.Engine.Combat` — `NEW`):** `HealthState`/`DamageResult` (HP positivo, clamp sem underflow/overflow, derrota única e `Restore` validado), `CombatBox`/`CombatGeometry` (AABB float em coordenadas de mundo, interseção estrita sem tangência e `FrontalBox` cardinal), `AttackTimeline` (fases semiabertas `Idle → Preparation → Active → Recovery → Idle` movidas apenas pelo `elapsed` do `Update`, seguras em catch-up) e `HitQuery` (deduplicação por ID por golpe). Nenhum ECS, event bus, física ou dependência de inventário/save foi introduzido na Engine; `EntityState` e `ResourceSession` permanecem intocados.
- **Game (`CCChaos.Game.Combat` e `Farming` — `NEW`/`EXTEND`):** `ItemCategory.Weapon` com `WeaponDefinition` no `items.json` (`starterSword`: dano 3, alcance 24, extensão lateral 8, 80/100/220 ms) no slot 6 do kit inicial, sem aceitar arma como ferramenta de recurso/farming e sem conceder espada por reload de inventários persistidos. `CombatActionExecutor` resolve `UseTool` para armas antes do caminho agrícola, trava a direção no início do golpe, consulta `ICollisionSource` contra paredes sólidas e cancela em troca de item/saída de cena.
- **Apresentação e autoria:** `Farming.png` usa apenas o frame reservado 28 (0–27 inalterados bit a bit); `Textures/Combat.png` (128×64, `CombatAtlas`) concentra sprites do boneco `training.room` em `Room.tmj` `(320, 272)` e das varreduras cardinais. O boneco é transitório (sem schema de save no 19A) e exibe flash de impacto, barra compacta em coordenadas de mundo e estado derrotado distinto. Pausa modal congela o `Update` da cena com release barrier ao retomar; perda de foco desabilita novas entradas e suprime bordas até soltura.

**Alternativas rejeitadas:** adicionar HP a `EntityState` ou unificar com HP de recursos; colocar catálogo/JSON/espada na Engine; conceder espada via migração em saves persistidos antes do 19C; ampliar `Farming.png` além de 128×64 ou alterar frames 0–27; implementar bloqueio RMB/`X`, energia, RNG, knockback ou inimigos ativos no 19A.

**Consequências:** builds Debug/Release com 0 warnings/0 erros; **1040/1040 testes** em Debug e Release; `--validate-content` com 0 erros/0 avisos nas três execuções; smoke 180 frames na Fazenda (`241 updates / 180 frames`, `0/0/0`, 0 bytes no draw estável); perfil Release 1800 frames no Pátio (`1817 updates / 1800 frames`, 0 bytes estáveis de update/draw nos 4 cenários, com um pico isolado `frameMaxMs=67,71` em `walking`); 1000 ciclos (`1088 updates / 383 frames`, `1/1/2`, `0/0/0`). A inspeção visual/física da Sala e do combate e o aceite da Fase 18/19A continuam pendentes; o próximo passo permitido é o **19B** mediante autorização explícita. Trabalho do 19A permanece não commitado em working tree sobre `699e36d`.

## D080 — Impacto, recuo varrido e encontro ativo no 19B

**Contexto:** o 19A entregou vida/dano, hitbox, timeline e deduplicação, mas ainda não havia recepção genérica de impacto, recuo físico, inimigo ativo, vida do jogador, guarda ou retorno seguro. O 19B precisava avançar a Engine sem duplicar `HealthState`, `TileCollision` ou o executor, e manter combate/persistência definitiva para o 19C.

**Decisão:**
- **Engine (`CCChaos.Engine.Combat` — `NEW`):** `ImpactReceiver` concentra a janela de invulnerabilidade por alvo, iniciada somente após dano aceito, com resultado explícito e avanço explícito por tempo de simulação. `RecoilMotion` representa impulso de distância/duração limitadas, substituído em vez de acumulado, subdividido em passos e resolvido pelo `TileCollision.Move` varrido existente; bloqueio reverte o passo e encerra o impulso. `HealthState` permanece a única autoridade de HP e nenhum componente concorrente foi criado.
- **Game — `NEW`:** `EnemyCatalog`/`EnemyValidator` e `Data/enemies.json` versionado descrevem a espécie original `green_gel` e o spawn estável `arena.green_gel.01`; `GreenGel` implementa estados explícitos, perseguição com colisão/BFS limitado, preparação com direção travada, investida, recuperação, hit reaction e morte. `PlayerCombatState` pertence ao `DemoGame` e concentra HP 100, defesa, invulnerabilidade pós-dano, recuo e guarda; `CombatActionExecutor` passa a iterar alvos determinísticos com defesa e deduplicação por ID.
- **Conteúdo e fluxo:** `Arena.tmj`, portal/placa no Pátio, spawn seguro `arenaReturn`, HUD de HP, atlas 160×96 e retorno após derrota via `SceneManager`/release barrier. A vida só é restaurada após ativação confirmada do Pátio; sono/colapso bem-sucedido restaura no callback de publicação. HP/derrota continuam fora do save v1. O colapso de 26:00 mantém prioridade e não há segunda transição de dia.
- **Rejeitados:** HP em `EntityState` ou em componente paralelo; segundo relógio; física/ECS/behavior tree/RNG; pathfinding por frame; lunge que persegue o alvo durante a investida; atravessar parede por impulso; guarda em tecla nova ou fora de `CheckAction`; dano pós-morte; persistência de combate/migração da espada antes do 19C; arte/asset de outro jogo.

**Consequências:** `CCChaos.Engine.Combat` ganhou dois mecanismos reutilizáveis sem referência a Game; o Game ganhou um encontro ativo e feedback completo sem alterar `ResourceActionExecutor`, farming, save v1 ou as três áreas legadas. A lista/topologia agora tem quatro mapas e `F3` os percorre; validação cobre o novo conteúdo. Verificação: 0 warnings/erros; **1057/1057 testes** Debug e Release; conteúdo 0/0 nas três formas; smoke Debug `243/180` e Release `240/180`; perfil 1800 (`1824 updates`, estáveis 0 bytes, `frameMaxMs=32,2499` em `camera`); 1000 ciclos `1065/1041`, `0/0/0`, heap `4.239.784–8.433.040`. A interação física por input real, inspeção visual, áudio, Windows/Android e aceites manuais permanecem pendentes; o próximo passo permitido é inspeção manual do 19B ou 19C com autorização explícita. Trabalho 19A/19B permanece não commitado sobre `699e36d`.

## D081 — Visita à Arena e snapshot de combate

**Contexto.** A vida do jogador sobrevive à cena durante a sessão. O 19C estende essa autoridade ao save e dá à Arena uma visita lógica com reset definido pelas transições publicadas.

- O envelope continua v1, com calendário v1 e limite de 1 MiB. O bloco aditivo `Combat` v1 guarda HP estável e a visita somente se a área ativa é a Arena. Saves anteriores sem bloco começam com HP 100 e encontro novo. Saves legados sem farming usam o kit compatível de ferramentas e sementes. A espada de um save antigo é concedida exclusivamente pela confirmação da oferta na placa do Pátio.
- A visita usa os IDs autorados de `enemies.json`. A morte registra um pickup de uma Gosma, e a ausência desse pickup para gel morto representa consumo. Ao encerrar a visita, materiais remanescentes são descartados. Se um prop legado ocupar o ponto autorado, o início da visita procura a célula livre mais próxima por distância e ordem de linha.
- Sono voluntário restaura 100 HP, colapso horário usa `max(HP, 50)` e derrota em combate retorna ao Pátio com 10 HP no mesmo dia. HP zero bloqueia gameplay e save. O resgate tenta uma vez e, em caso de falha, aguarda novo `CheckAction`. O candidato noturno preserva o contrato de validação, escrita e publicação de D078.
- O Game mantém a política de expedição e inventário. A Engine amplia `ImpactReceiver` para proteção de entrada com duração explícita e reaproveita as APIs existentes para cenas, renderização e persistência.

A recuperação, o indicador contextual e a expedição renovada seguem a referência funcional. A política local usa uma arena fixa, recompensa determinística e resgate sem custo econômico. [Health](https://stardewvalleywiki.com/Health) · [The Mines](https://stardewvalleywiki.com/The_Mines)

## D082 — Clima diário transacional e luz multiplicativa

**Decisão.** O Game possui o clima global e suas regras agrícolas. O campo opcional `Weather` v1 registra seed, dia, hoje, amanhã e a exceção legada. Clima é derivado por mistura inteira estável, com domínio próprio e datas forçadas antes dos pesos. O sorteio não depende da apresentação. Saves legados ficam ensolarados no dia de entrada e usam a seed fixa `0x556AEDC1` para determinar a previsão. A exceção expira no próximo dia. O Game rejeita snapshots chuvosos com solos externos arados secos.

O amanhecer consome a umidade do dia anterior antes de promover a previsão. Chuva e tempestade molham o solo arado externo no candidato de despertar e em uma aração aceita. Neve, vento e áreas cobertas seguem o ciclo seco. O avanço de clima está na transação de D078. Derrota e portais preservam a data e o clima.

Iluminação é uma máscara multiplicativa por frame, preparada em outro alvo na resolução interna. Fontes aditivas na máscara usam textura radial original, com propriedade e descarte no renderer. O relógio atual interpola as cores sem modular o horário às 24h. Sala e Arena adotam perfis estáveis. Os efeitos transitórios usam buffers limitados e recebem resultados confirmados. As poses cosméticas das ferramentas não alteram a janela dos executores. Opções de neve e clarão pertencem à sessão.

**Fidelidade.** A janela de escuridão varia por estação. A chuva rega lavouras externas, e clima e previsão usam o calendário sazonal. Os pesos, paletas, áreas cobertas e limites são escolhas da CCChaos. Tempestade é atmosférica e o clarão opcional é fraco. [Day Cycle](https://stardewvalleywiki.com/Day_Cycle) · [Weather](https://stardewvalleywiki.com/Weather) · [Watering Cans](https://stardewvalleywiki.com/Watering_Cans)

## D083 — Ativação de cena candidata antes da publicação

**Contexto.** D078 preparava o estado e construía a cena antes da escrita. O `Enter` ainda ocorria depois da publicação do arquivo, durante a troca comum. Uma falha nessa etapa podia deixar o disco no dia seguinte após a retirada da cena viva.

- **Engine.** `SceneManager.PrepareChange` ativa um candidato isolado, mantendo a cena corrente como destino de Update/Draw. Se `Enter` falhar, a posse permanece com o chamador. Se funcionar, `DiscardPendingChange` chama `Exit` e `Dispose` no candidato. `CommitPreparedChange` publica sem reativá-lo. `RequestChange` permanece disponível para projeções que compartilham estado vivo e dependem de saída antes da entrada.
- **Game.** Sono, colapso, F9 e resgate fazem a ativação antes da publicação. O roster candidato é independente, inclusive no resgate. O HP transitório e a proteção de entrada são tratados na publicação da cena. Candidatos noturnos são liberados em recusa ou exceção do gravador. Um erro recuperável antes da publicação conserva a sessão e o arquivo. Falhas inesperadas de descarte após a publicação são fatais e conservam a propriedade da cena já publicada.
- **Persistência.** O slot existente mantém envelope v1, calendário v1, Weather v1 e limite padrão de 1 MiB. A leitura entrega ao parser somente a extensão medida e rejeita crescimento observado durante a leitura. Serialização, flush e renomeação têm medições separadas. Um slot inválido no boot interrompe a inicialização com diagnóstico, evitando sobrescrita subsequente por um jogo novo. F9 inválido conserva a sessão viva.

O host e o store continuam síncronos e sem backup automático. A renomeação é o ponto de commit do arquivo no filesystem local. A garantia não abrange falta de energia, escritores simultâneos ou rollback após a renomeação.

## D084 — Título e seleção local substituem o escopo original da Fase 22

A Fase 22 passa a tratar a entrada jogável e a criação/abertura de partidas locais. Distribuição e empacotamento ficam adiados para uma etapa posterior sem numeração definida.

- A execução interativa inicia no título. CLI diagnóstica histórica entra diretamente em gameplay. O renderer e os canais de clima são adquiridos na sessão. O Game usa o preparo de cena de D083 antes de trocar de estado e libera a sessão em um retorno confirmado.
- A raiz de catálogo preserva `save.json` legado e acrescenta slots sob IDs opacos. Um caminho explícito continua representando um slot. O save mantém o envelope v1 e acrescenta `Profile` v1 opcional. A preferência de idioma é independente do save. A remoção na página de carregar apaga definitivamente o `save.json` escolhido sem criar cópia de arquivo e preserva arquivos vizinhos; o arquivamento anterior foi substituído por pedido do proprietário em 23/12/2026.
- A fundação reutilizável fica na Engine. Conteúdo, traduções, layout autorado, políticas de perfil e fluxo das páginas ficam no Game. O mapa padrão e duas tonalidades expõem escolhas que têm efeito no mundo. Co-op expõe a navegação, com ações dependentes de rede indisponíveis.

## D085 — Publicação desktop repetível para desenvolvimento

A Fase 23 publica o Game DesktopGL existente para Linux x64 glibc e Windows x64. O script constrói o pacote inteiro a partir das entradas declaradas, mantém pastas separadas por RID, verifica conteúdo e integridade e anuncia apenas lotes completos. O runtime autocontido fica identificado junto da versão do pacote, SDK, RID e digest. Nenhum formato de save ou regra do jogo muda com a numeração da distribuição.

A distribuição adiciona escolha estável de raiz de dados no host. Título, perfis e gravação continuam os mesmos. Atualização usa instalação nova, backup da raiz de dados e validação de compatibilidade. O pipeline aceita evolução conjunta dos projetos, MGCB e dependências. Android fica fora do escopo desta etapa, junto de publicação remota, auto-update e congelamento de API.

## D086 — Menu do jogador, edição transacional da mochila e remoção de Co-op

O título tem Novo, Carregar e Sair por decisão do proprietário. Idioma e créditos permanecem controles próprios. O menu interno mantém dez abas na ordem documentada para PC 1.6. Ausência de um domínio é apresentada na página e não produz progresso sintético.

O cursor mantém um candidato dos 12 slots reais enquanto segura uma pilha. O inventário publica o conjunto somente com cursor vazio ou descarte confirmado. A revisão protege o commit e a limpeza abandona o candidato. O slot atualmente selecionado continua sendo o índice real da hotbar. O schema de save permanece igual.

Preferências do menu são um campo opcional em `title-options.json`. O catálogo antigo com apenas idioma continua válido. Ajustes em execução interativa publicam o arquivo antes de aplicar o novo valor. Áudio no save permanece compatível e serve como fallback para catálogos sem ajuste de som próprio. Voltar ao título usa a transição da Fase 22 e não grava o mundo.

## D087 — Hub Farm/Farmhouse, contêineres reutilizáveis e revisão de conteúdo

A Fase 25 substitui o hub de demonstração por uma Fazenda e uma casa originais, retira Courtyard, Room e Arena do fluxo normal e mantém o combate existente apenas como treino opt-in na clareira da Fazenda. A decisão separa mecanismos reutilizáveis de políticas do jogo.

- **Engine.** `Containers` define pilha, contêiner, transferência e cursor sem conhecer itens, baús ou UI do jogo. `AreaGraph` registra áreas e links por IDs opacos, valida destinos e alcançabilidade; nenhum ID `farm`, `farmhouse`, `courtyard`, `room` ou `arena` é hardcoded na Engine. O projeto independente `CCChaos.Engine.Contracts.Tests` prova dois contêineres de capacidades diferentes e três áreas neutras sem referenciar o Game.
- **Game.** A política de stack vem do `ItemCatalog`; o baú tem 36 slots e a mochila 12. A sessão do baú publica a mochila por revisão e mantém um cursor único. A casa contém cama, baú, previsão e porta; o NPC local usa agenda e o combate só aparece na sessão diagnóstica.
- **Persistência.** `contentRevision=phase25-1` distingue a geometria nova de saves legados. Save sem revisão é migrado de forma conservadora, com cópia `.phase25-recovery` antes da primeira escrita; revisão desconhecida ou baú obrigatório ausente no formato atual é rejeitado. O envelope e o limite de 1 MiB permanecem.
- **Distribuição.** A versão de desenvolvimento da Engine passa a 0.2.5, centralizada em `Directory.Build.props`. Não há tag, release ou publicação remota nesta decisão; o pipeline local continua sendo o da Fase 23.

## D088 — Extensões neutras da Engine e Sandbox de Desenvolvedor da Fase 27

O painel é política e apresentação do Game, ativada explicitamente pelo host. `I`
abre apenas numa sessão jogável; a pausa usa o modal e o `SimulationClock` existentes.
Preview visual, override de data/hora, step processado e transição diária são
operações distintas. Dia usa o `DayTransitionRunner` canônico. O rewind tem snapshots
em memória limitados a sete, identidade de sessão/perfil e hash JSON SHA-256; o Game
compõe dados persistentes e runtime de NPC, valida o roster/cena candidata antes da
publicação e bloqueia estados de combate que não pode restaurar integralmente.

A Engine recebe somente capacidades reutilizáveis: snapshot não consumidor de
`FrameDiagnostics` e captura/restauração serializável de `GridPathFollower` usando
coordenadas primitivas. Não conhece calendário, clima, NPC, fazenda, mapa ou save do
CCChaos.Game. O CLI cria sandbox isolado com `--dev-tools`, preserva o fluxo normal
Release sem flag e não oferece mods, scripting nem carregamento de código externo.

**Evidência e limites:** versão 0.2.5 preservada; builds Debug/Release sem avisos;
1.201 testes em cada configuração; validação de conteúdo 0/0; smoke gráfico normal
e opt-in com descarte limpo. Capturas e input físico do painel, perfis comparativos
aberto/fechado, P95 e runtime Windows permanecem NOT VERIFIED. Rewind é bloqueado
durante IA/transientes não representáveis. Esta decisão não registra aceite humano,
commit, tag ou release.

## D089 — Developer Tools padrão no launcher de repositório

Por solicitação do proprietário, `./play` e `./play --release` iniciam Developer
Tools habilitado em um sandbox temporário novo por execução. `--no-dev-tools`
preserva uma execução sem o painel. `--personal` desliga o padrão para proteger o
catálogo pessoal; se o painel for pedido explicitamente junto, a CLI rejeita a
combinação. Execução direta do Game e pacotes publicados continuam opt-in pela
flag `--dev-tools`. Não há mudança de versão, save schema ou gameplay.

## D090 — Alterações do Developer Tools sobrevivem ao fechamento do painel

Fechar a janela modal não reverte previews nem overlays: eles permanecem na sessão
até que seus controles explícitos os limpem/alternem, ou até uma nova sessão. Isso
separa o fechamento de UI do lifecycle do estado de showcase. Overrides de clima
atuais e de previsão são domínio do Game, mantidos no `ValleyWeather` e salvos pelo
fluxo normal selecionado; fechar o painel não dispara gravação. O contrato climático
v2 registra se hoje/amanhã foram substituídos e se efeitos do dia atual foram
processados, mantendo leitura do Weather v1 anterior. Um override de hoje não
aplica efeitos retroativos ao solo; um override de previsão só entra em vigor pelo
`DayTransitionRunner`. O desfazer de clima é isolado e limitado à sessão/perfil,
evitando restaurar outros sistemas por acidente. A Engine não muda porque a pausa,
UI modal, renderização e áudio existentes já atendem; política e estado continuam
no Game.

**Verificação desta implementação:** compatibilidade de leitura do Weather v1,
round-trip JSON do override atual, aceitação de solo seco para chuva de hoje não
simulada e aplicação da chuva escolhida no pipeline canônico do próximo dia são
cobertos por `AtmosphereTests`. A suíte passou em Debug
e Release: 1.202 testes, zero falhas e skips em cada configuração. Interação
visual/input continua pendente de smoke manual; não há aceite do proprietário nesta
decisão.

## D091 — Rasterização de mundo e UI na resolução do destino (estabilização pré-Fase 29)

O lote técnico de estabilização pré-Fase 29 corrigiu a degradação visual persistente
quando `worldZoomPercent` e/ou `uiScalePercent` ficam abaixo de 100% (faixas mantidas:
mundo 75–200%, UI 75–150%, passos de 5%, defaults 100%). A causa raiz foi comprovada
com reprodução antes/depois: o `SpriteRenderer` rasterizava em um único
`RenderTarget2D` fixo 480×270 e só depois o ampliava; em UI 75%, `BeginUi(0.75)` com
`PointClamp` minificava glifos de 8 pt e ícones 16×16, descartando colunas/linhas
(texto como “Inventário” ficava ilegível). Além disso,
`SpriteRenderer.DrawSprite(Texture2D, Vector2, Color, Rectangle?)` no passe UI usava o
resultado de `UiRasterSnap.SnapSize` (já em pixels internos: 16→12 em 75%) como escala
lógica sob `Matrix.CreateScale(0.75)`, aplicando a escala duas vezes (ícone terminava
com 9 px internos em vez de 12). O mesmo passe de mundo em zoom 75% também descartava
texels por minificação nearest (treliça/janelas simplificadas nas capturas).

**Decisão:** dentro do contrato lógico/interno existente 480×270, mundo e UI passam a
ser rasterizados na resolução física do destino de apresentação, usando o mesmo único
`RenderTarget2D` do `SpriteRenderer`, agora dimensionado a `PresentationLayout.Destination`
e recriado/descartado apenas quando o tamanho do destino muda (`EnsureFrameTarget`, sem
alocação por frame estável). `EndFrame` desenha esse alvo 1:1 em `Destination` e limpa as
barras de letterbox no backbuffer; `CaptureFrame` salva a resolução do destino.
`PresentationLayout.DestinationScale` expõe a escala física por unidade interna (inclusive
fracionária/não uniforme em `Fit`); `Camera2D.GetRasterViewMatrix(pixelScale)` compõe
`GetViewMatrix() * Scale(pixelScale)` para mundo/overlay com câmera; `BeginOverlay()` sem
câmera aplica `Scale(DestinationScale)`; `BeginUi(scale)` aplica
`Scale(scale × DestinationScale)`; e `UiRasterSnap.SnapDrawScale` desconta a escala lógica
da UI na escala de desenho do overload posicional, eliminando a dupla aplicação. A
máscara de luz interna 480×270 é multiplicada no raster do destino com `PointClamp`.
Nenhum shader, filtro linear global, segunda câmera, segundo renderer, `UiManager` ou
target adicional foram criados; a independência mundo/UI, os limites e a persistência
permanecem no Game (`KEEP`), e a infraestrutura genérica ficou na Engine (`EXTEND`:
`PresentationLayout`, `Camera2D`, `UiRasterSnap`, `SpriteRenderer`).

**Alternativas rejeitadas:** manter o alvo fixo 480×270 e trocar globalmente os passes
para `LinearClamp` (blur, halos alfa e sangramento de atlas); criar um segundo target
de UI em 2× com downsample/box filter (complexidade e exceção desnecessária frente ao
alvo único no destino); renderizar diretamente no backbuffer mudando os contratos de
captura/apresentação; forçar zoom/escala inteiros ou ≥100%; impor resolução/janela
fixa; alterar fontes, tamanhos de arte, contraste ou atlas; e pós-processamento/efeitos
sem necessidade demonstrada. Em `Integer` com janela mínima 480×270 (fator 1×) e
estágio a 75%, a escala física efetiva ainda é 0,75 e o `PointClamp` continua
minificando por nearest; isso é limitação documentada, não um novo zoom mínimo. Em
`Fit` fracionário, a rasterização no destino mantém pixels nítidos com larguras físicas
variáveis, sem blur.

**Análise de impacto:** mantém a API lógica/interna, `UiScaleTransform`, o snap
lógico→interno, a origem quantizada da câmera, hit testing, culling, gameplay e saves;
não altera schema nem conteúdo. O alvo do renderer passa de 480×270 para o raster do
destino (960×540 na janela padrão 960×540, ~4× de área; 1920×1080 em tela 1080p) e é
recriado apenas em resize/mudança de layout; capturas diagnósticas passam a ter a
resolução do destino (15 PNGs 960×540 na janela padrão em vez de 480×270). A decisão
estende o contrato de D071/D074 sobre alvo fixo/composição apenas no ponto do tamanho
do único target e da composição 1:1, preservando suas demais regras.

**Verificação:** build Debug/Release com 0 warnings/erros; **1.467/1.467** testes em
cada configuração (0 falhas/skips), incluindo novos testes Engine-only em
`Camera2DTests`, `PresentationLayoutTests` e `UiRasterSnapTests`;
`--validate-content` 0 erros/0 avisos; smoke de 180 frames exit 0 com 0 bytes de
alocação de draw no estado estável; perfil de 1.800 frames exit 0 com
`drawAllocatedBytes=0` nos quatro cenários (throttling de 1 FPS registrado como
histórico); `--scene-cycles 1000` exit 0 com 16 trocas de escala, 8 redimensionamentos
e descarte 0. Capturas internas reais via `--phase28-capture` cobriram a matriz
solicitada (100/100, 75/75, 75/100, 100/75, 75/150, 200/75, 200/150, 100/150 e
200/100; 200/200 é inválido porque a UI máxima é 150%), mais `Fit` 960×700→960×540,
`Fit` 803×487→803×451 e `Integer` 1280×720→960×540; a inspeção visual do agente
confirmou UI 75% legível/nítida, ícones e slots alinhados, mundo 75% nítido e UI 150%
sem clipping. O harness diagnóstico não rastreado `DemoGame.Phase28Capture.cs` passou a
truncar a legenda com `...` em UI 150% para não lançar antes de capturar. A revisão
estética/input físico/HiDPI do proprietário permanece **NOT VERIFIED**; na data desta
decisão registrava-se Fase 28 PARTIAL e não aceita, Fase 29 não iniciada e arte final
`BLOCKED_OWNER_ASSET`. Sem commit, tag ou push nesta decisão.

## D092 — Transação atômica de contêineres (Fase 29, Lote B)

A Fase 28 foi aceita pelo proprietário em 18/12/2026. Após o Gate A do Lote A da Fase 29,
o proprietário autorizou somente o Lote B. A lacuna era arquitetural na Engine:
`ContainerTransfer.Transfer` alterava origem e destino em sequência, com tentativa de
reversão best-effort, sem plano multi-container, revisão esperada ou commit atômico.

**Decisão:** estender a Engine com `ContainerTransaction` (`Begin`, `Add`, `Remove`,
`Transfer`, `HasChangesFor`, `Validate`, `Commit`) em `Containers/ContainerTransfer.cs`,
mantendo `ContainerTransfer` e `ContainerCursor` compatíveis. O plano mantém snapshots
inicial/trabalho por contêiner e `ExpectedRevision`; operações mutam apenas a cópia de
trabalho e validam o candidato. `Validate` não consome o plano; `Commit` revalida todas as
revisões esperadas e candidatos e só então aplica os snapshots alterados via rotina interna
de `ItemContainer`, incrementando a revisão uma vez por contêiner. Estado obsoleto, plano
já confirmado ou segundo commit retorna `StaleState` sem mutar contêineres. Transferências no
mesmo contêiner validam o candidato final, não o intermediário. Permanece **EXTEND** na
Engine; o Game mantém **KEEP** de catálogo/política/save. O call site real `ChestSession`
foi estendido para preparar `Take`, `Place` (incluindo troca) e `Resolve` como planos
transacionais de cursor de 1 slot, conferindo a revisão esperada do inventário e publicando
via `Inventory.PublishMenuEdit`; em falha de publicação, snapshots de baú/cursor são
compensados. A API interna e o fluxo de UI/save não mudaram.

**Alternativas rejeitadas:** duplicar lógica transacional no Game; manter rollback manual
best-effort após mutações visíveis; introduzir moeda, loja, remessa ou schema de save neste
lote; fazer a Engine conhecer catálogo, qualidade ou inventário do jogo.

**Impacto e compatibilidade:** API aditiva, sem alteração de schema, save, conteúdo, mapas,
arte, comandos ou regras econômicas. Testes novos são Engine-only em
`tests/CCChaos.Engine.Contracts.Tests/ContainerTransactionContractTests.cs` (9 testes).

**Verificação:** `dotnet build CCChaos.sln` em Debug e Release com 0 warnings/0 erros;
`dotnet test --solution CCChaos.sln` em Debug e Release com **1.476/1.476** testes
(0 falhas/0 skips; baseline anterior 1.467); `--validate-content src/CCChaos.Game` em
Release com 0 erros/0 avisos; smoke Release isolado de 180 frames com save temporário,
exit 0 (`236 updates, 180 frames`, descarte 0/0/0, `drawAllocatedBytes=0` no trecho
estável; primeira amostra com atraso inicial e depois ~59,7 FPS — sem prova de 60 FPS ou
aceite visual). A Fase 29 permanece incompleta: apenas Lotes A/B autorizados; Lotes C e
seguintes e a Fase 30 não foram autorizados. Sem commit, tag ou push nesta decisão.

## D093 — Economia base: preços, carteira e trocas atômicas (Fase 29, Lote C)

A Fase 28 foi aceita pelo proprietário em 18/12/2026. Após os Lotes A e B da Fase 29, o
proprietário autorizou somente o Lote C: fundação de economia no Game, sem lojas, UI de
ouro, remessa, profissões ou agenda comercial.

**Decisão:** **NEW** no Game para `Gameplay/Economy/{EconomyPricing,Wallet,EconomyTrading}.cs`
e **KEEP** na Engine. `EconomyPricing` lê `Content/Data/economy.json` em schema estrito
(`UnmappedMemberHandling.Disallow`, sem duplicados, todas as propriedades obrigatórias) com
saldo inicial 500, limite `int.MaxValue`, percentuais de 1 a 1000 por qualidade/categoria e
preço base de 1 a 1e9; o catálogo de produção tem 40 itens (fixture legada, 12). Compra
aplica `base × buy% × progressão%`; venda aplica `base × qualidade% × categoria% × sell% ×
progressão%`, com `Int128`, truncamento e piso 1 em cada etapa; qualidade não `Normal` só é
válida em `ItemCategory.Produce`. `EconomyContentValidator` cruza preços e catálogo e o
`ContentValidator` o executa sobre `economy.json`.

`Wallet` é imutável, com saldo, limite, revisão monotônica e no máximo 64 lançamentos mais
novos (`Sequence`, `Delta`, `BalanceAfter`, `Reason`). `TryApply` recusa delta zero, motivo
inválido, excesso de limite e revisão saturada; `Restore` aceita `null` legado (cria saldo
inicial, revisão 0), valida a estrutura/cadeia, a âncora `startingGold + primeiro delta` e
os limites do pricing. `DemoSaveData.Wallet` é opcional e omitido quando ausente; um campo
presente com `null` explícito é inválido. `EconomyTrading` prepara compra e venda em
contêiner de staging com `ContainerTransaction`, confere a revisão esperada do inventário,
publica via `Inventory.PublishMenuEdit` em plano de uso único e devolve nova carteira;
compra usa motivo `"buy"`, venda `"sell"` e `UsesSingleSlot` exige quantidade 1 e item
ausente. Qualquer falha ou plano obsoleto/segundo commit não muta inventário nem carteira.
`DemoGame` carrega o pricing, cria a carteira no mundo novo, captura/restaura em save,
snapshots/overrides e transição diária (`DayTransitionContext.Wallet` → candidato).

**Alternativas rejeitadas:** mover preços, qualidade, carteira ou comércio para a Engine
(regras específicas do jogo; a Engine já fornece contêiner transacional e save genérico);
mutar inventário e saldo em sequência com rollback best-effort; tornar carteira obrigatória
ou criar schema v2 (save v1 aditivo preserva legado); implementar lojas/UI de ouro/remessa/
profissões neste lote.

**Impacto e compatibilidade:** nenhuma alteração na Engine, arte, mapas, controles ou schema
versionado; save sem `wallet` continua válido e restaura 500 de ouro. Novos testes em
`tests/CCChaos.Engine.Tests`: `EconomyTestData`, `EconomyPricingTests` (39 casos),
`WalletTests` (5), `EconomyTradingTests` (12), `EconomyPersistenceTests` (4) e um caso de
transição diária em `DayTransitionTransactionTests`; a fixture legada recebeu `economy.json`
de 12 itens.

**Verificação:** builds Debug e Release com 0 warnings/0 erros; **1.537/1.537** testes em
Debug e Release (0 falhas/skips; baseline 1.476, 61 novos); `--validate-content
src/CCChaos.Game` em Release com 0 erros/0 avisos; smoke Release isolado de 180 frames com
save temporário, exit 0 (`243 updates, 180 frames`, descarte 0/0/0; primeira amostra com
atraso inicial — sem prova de 60 FPS ou revisão visual). A Fase 29 permanece incompleta:
apenas Lotes A, B e C autorizados; lotes seguintes e Fase 30 não autorizados. Sem commit,
tag ou push nesta decisão.

## D094 — Remessa e pagamento diário (Fase 29, Lote D)

Esta decisão descreve a primeira implementação do Lote D. A interface de 36 slots e o
filtro `canStore` foram substituídos pela correção funcional registrada em D095.

O proprietário, após os Lotes A, B e C, autorizou somente o Lote D: caixa de remessa de 36
slots, venda integral dos itens na transição diária, pagamento na manhã seguinte pela
carteira existente com resumo persistido/exibido, reutilizando `EconomyPricing`, `Wallet` e
`EconomyTrading`. Lojas, HUD geral de ouro, remessa por NPC, profissões, Lote E+, Fase 30,
arte nova e operações Git mutáveis continuam fora do escopo.

**Decisão:** **NEW** no Game em `Gameplay/Economy/ShippingBin.cs` (DTOs `ShippingBinSaveData`,
`ShippingSlotSaveData`, `ShippingSummarySaveData`/`ShippingSummaryLineSaveData`, validação
estrutural e de conteúdo, `Capture`/`Restore`/`SellAll` com agregação por item e qualidade,
`EconomyPricing.GetSellPrice`, `Int128`, limite/overflow, `Wallet.TryApply(total, "shipping")`,
`ShippingSale` com caixa limpa e resumo `Day = plan.FarmingDay`), `Presentation/UI/ShippingSummaryLayout.cs`
e `Presentation/UI/DemoGame.Shipping.cs`. **EXTEND** no Game: `ChestSession` com 4º parâmetro
opcional `Func<string, bool>? canStore` (filtra somente depósito/retorno para `Chest`, sem
filtrar política do inventário, retirada ou `Organize`); `DemoSaveData.ShippingBin`/`ShippingSummary`
opcionais (`WhenWritingNull`, `null` explícito inválido, `Validate` estrutural); `DayTransitionRunner`
com `DayTransitionContext.ShippingBin`/`Pricing` opcionais, venda no candidato antes de
`Validate`/gravação/publicação (publicação só depois do save bem-sucedido, sem duplicar
pagamento em retry); `MapAssets`/`PropPlacement` com `shippingBinId` (conflito com
`containerId` e duplicidade rejeitados); `DemoScene.TryOpenContainer`; `props.json`/`Farm.tmj`
com prop `shippingBin` em `(85,12)`, objeto `shipping.farm`/`shippingBin`/`farmhouse.shipping`,
célula sólida (84 sólidos/7 props) reusando provisoriamente o sprite `chest` (arte final
autoral ausente); `DemoGame` integra início, captura, save, restauração, transição, UI e
resumo modal. **KEEP** na Engine: `ContainerTransaction`, `ItemContainer`, `JsonSaveStore` e
`SimulationClock` foram reutilizados sem alteração de API no Lote D.

**Compatibilidade e alternativas:** save v1 aditivo; legado sem os campos restaura caixa
vazia/summary ausente; `null` explícito rejeitado. O resumo dispensado é limpo apenas em
memória e não há ack persistido: recarregar um save anterior sem novo pagamento reexibe o
resumo sem duplicar crédito. `ShippingSummary` tem até 36 linhas, medição 9/página, botões
Anterior/Próxima/Fechar e fecha por controles/clique, pausando `SimulationClock`. Alternativas
rejeitadas: lojas/HUD de ouro/profissões neste lote; filtro na política do inventário
(bloquearia itens não vendáveis do inventário); mutar estado vivo antes do save; arte nova ou
substituta; mover o domínio específico de remessa para a Engine.

**Verificação:** builds Debug e Release com 0 warnings/0 erros; **1.585/1.585** testes em
Debug e Release (0 falhas/skips; baseline 1.537, **48 novos** em `ShippingBinTests`,
`ShippingPersistenceTests`, `ShippingMapTests`, `ShippingSummaryLayoutTests`, ampliações
`ChestTests`, `FarmMapTests`/`MapTestData` e `DayTransitionTransactionTests`);
`--validate-content src/CCChaos.Game` em Release com 0 erros/0 avisos; smoke Release isolado
`/tmp/opencode/ccchaos-shipping-smoke-1797621424`, 180 frames, exit 0 (`1462 updates, 180 frames`,
descarte 0/0/0, iluminação 0; primeira amostra lenta ~1 FPS e depois ~59,7 FPS, sem prova de
60 FPS ou revisão visual). Lotes B, C e D permanecem não commitados; Fase 29 incompleta e
próximos lotes/Fase 30 não autorizados. Sem commit, tag ou push nesta decisão.

## D095 — Fluxo e sprite próprios da caixa de remessa (correção do Lote D)

Após experimentar a primeira interface, o proprietário rejeitou a grade de 36 slots e
autorizou substituir o armazenamento/apresentação da remessa pelo fluxo de Stardew Valley,
além de criar uma pixel art própria com Python. A referência consultada foi a página
[Shipping](https://stardewvalleywiki.com/Shipping) da Stardew Valley Wiki (consultada em
18/12/2026): usar a caixa abre o inventário; clicar numa pilha envia a pilha; só o último
envio pode ser recuperado no mesmo dia; o pagamento chega depois de dormir. A página
[Controls](https://stardewvalleywiki.com/Controls) documenta que clique direito seleciona
uma unidade de uma pilha.

**Decisão:** no Game, **EXTEND** `ShippingBin` para representar uma sequência ordenada,
sem limite de slots, e **NEW** `ShippingSession` para coordenar envio/retirada com o
inventário. Clique esquerdo envia uma pilha completa; clique direito envia uma unidade;
clicar a única posição do último envio devolve a pilha inteira se o inventário tiver
capacidade. Envios anteriores permanecem pendentes até a transição diária. A validação de
vendabilidade, o cursor da lista, o modal e a venda noturna permanecem política do Game.
`ContainerTransaction`/`ItemContainer` foram analisados e ficam **KEEP** para o baú e suas
operações por slots; a Engine não ganha uma fila de envios específica. `Inventory.PublishMenuEdit`
publica a revisão do inventário após preparar ambos os candidatos em memória, e a sessão
modal pausa o `SimulationClock` existente. O filtro opcional `canStore` sai de `ChestSession`
porque era necessário apenas para a UI de armazenamento anterior.

**Compatibilidade:** `ShippingBinSaveData.Items` grava a sequência atual. `Restore` aceita
o `Slots` de 36 posições produzido pelo Lote D inicial, valida todos os itens e converte as
posições ocupadas para a sequência em ordem crescente de índice. O envelope de save v1 e os
campos opcionais existentes são preservados; save antigo sem `shippingBin` continua vazio.
`SellAll` permanece puro e a transição só publica carteira, resumo e caixa limpa depois
que o candidato inteiro valida e o save é escrito. O resumo aceita quantidade de linhas
independente de 36 e mantém a paginação de nove linhas.

**Arte autorizada:** `Props.png` recebeu pixels apenas no recorte transparente
`(32,112,32,32)`. O sprite original de caixa aberta foi desenhado à mão em clusters de
pixel via Python, com 14 cores opacas, transparência binária, footprint 16×16 e offset
visual `(-8,-16)` no tile `(87,12)` (px `1392,192`), com célula sólida correspondente, para
não sobrepor o baú em `(84,12)` nem a fachada. Não copia pixels, composição ou paleta
identificável de Stardew Valley; a aprovação estética permanece do proprietário.
Proveniência em `docs/ART_PRODUCTION.md`.

**Verificação desta correção:** builds Debug e Release com 0 warnings/0 erros;
**1.600/1.600** testes em Debug e Release (0 falhas/skips; 16 novos casos em
`ShippingMenuLayoutTests`, `ShippingSummaryLayoutTests`, `ShippingSessionTests` e
`ShippingStorageMigrationTests`, mais expectativas ajustadas ao novo modelo);
`--validate-content src/CCChaos.Game` em Release com 0 erros/0 avisos; smoke Release
isolado de 180 frames (`/tmp/opencode/ccchaos-d095b-smoke-1797672684`, exit 0,
`191 updates, 180 frames`, descarte 0/0/0 e iluminação 0) e captura Release isolada de 15
PNGs (`/tmp/opencode/ccchaos-d095b-capture-1797672621`, exit 0, `195 updates, 15 frames`).
A captura confirmou o sprite no atlas e o posicionamento sem sobreposição; não substitui
aprovação estética nem inspeção manual do fluxo interativo. Nenhum arquivo foi staged; sem
commit, tag ou push. O próximo passo fora deste ajuste de remessa continua dependendo de
autorização explícita.

## D096 — Retirada restrita ao último grupo, contagem acumulada, realocação e nova arte da remessa

O proprietário rejeitou a estética da arte D095 e pediu quatro ajustes: nova pixel art
original inspirada na caixa de Stardew Valley, retirada limitada ao último tipo/qualidade
enviado (envios anteriores ficam irrecuperáveis no mesmo dia, mas continuam pendentes até a
venda), troca da posição da remessa com a caixa de ferramentas (ferramentas à esquerda) e
contagem visual acumulada ao enviar itens de um em um. A referência
[Shipping](https://stardewvalleywiki.com/Shipping) (consultada em 19/12/2026) registra que
somente o último item enviado pode ser recuperado no mesmo dia. A decisão D095 de lista
ordenada e migração permanece; esta decisão substitui a retirada ilimitada de entradas
antigas, a posição e a arte.

**Decisão:** no Game, `ShippingBin` mantém `_items` e `_retrievableCount` (tamanho do sufixo
final recuperável com mesmo `ItemId` e qualidade). `PrepareAppend` estende o grupo somente
se `_retrievableCount>0` e a chave coincide; caso contrário abre grupo novo de count 1 e
bloqueia os anteriores. `PrepareRemoveLast` remove todo o sufixo recuperável e zera count;
`LastItem` agrega as quantidades do sufixo (ou é nulo com count 0, mesmo com pendentes
antigos). `ShippingBinState` e `Publish(ShippingBinState)` preservam a atomicidade, e
`ShippingSession.RetrieveLast` só publica se o grupo agregado couber no inventário. O modal
avisa quando existem envios antigos irrecuperáveis; `DrawMenuItem` usa fallback de
formatação para agregados acima da tabela `MenuNumbers` (999).

**Compatibilidade:** `ShippingBinSaveData.RetrievableCount` é `int?` com rejeição de `null`
explícito e é sempre gravado por `Capture` (inclusive 0). Save D095 sem o campo infere o
sufixo final homogêneo como recuperável (ou 0 se vazio); `Restore` rejeita contagem fora de
0..entradas, sufixo não homogêneo, mistura com `Slots` e `Slots` legado com contador
explícito. A venda noturna (`SellAll`) continua agregando e pagando todos os pendentes,
bloqueados ou não. Nenhuma API da Engine foi adicionada (**KEEP**).

**Mapa e arte:** `Farm.tmj` move `shippingBin` para `(74..75,17)` (px `1184,272`, footprint
32×16) e `toolRack` para `(72..73,17)` (px `1152,272`), resultando em 85 células sólidas
(87,12 liberada; 72,17/73,17 adicionadas; 74,17/75,17 mantidas). `props.json` usa footprint
32×16 e offset `(0,-16)` para a remessa. O recorte `Props.png` `(32,112,32,32)` foi refeito
com pixel art original de caixa de madeira aberta, 32×32, 11 cores opacas, alfa binário e
bbox `(2,3,30,30)`, sem copiar Stardew Valley, sem geradores bloqueados e preservando os
demais recortes; proveniência em `docs/ART_PRODUCTION.md`. A aprovação estética permanece do
proprietário.

**Verificação:** builds Debug/Release 0 warnings/0 erros; **1.616/1.616** testes em Debug e
Release; `--validate-content` 0 erros/0 avisos; smoke Release isolado
`/tmp/opencode/ccchaos-d096-smoke-1797757714` (exit 0, `239 updates, 180 frames`, descarte
0/0/0) e captura Release isolada `/tmp/opencode/ccchaos-d096-capture-1797757751` (exit 0,
15 PNGs, `147 updates, 15 frames`, descarte 0/0/0), porém nenhum quadro fixo enquadrou a
caixa de remessa — a captura não comprova a nova posição; previews do atlas foram
inspecionados. Sem commit, tag, push ou autorização de lotes seguintes/Fase 30.

## D097 — Comércio, carteira/remessa e HUD de dinheiro da Fase 29 (21/12/2026)

**Contexto e decisão do proprietário:** depois dos Lotes B/C/D e das correções D095/D096, o
proprietário pediu explicitamente que a interface do dinheiro seguisse o Stardew Valley,
pesquisando o layout real na Wiki: dinheiro (`{0}g`) no topo direito logo abaixo do relógio,
saldo dentro do menu de inventário (fazenda, saldo atual e data) e remoção dos textos de
Remessa/Ganhos que poluíam a tela. A decisão também consolida a arquitetura comercial que
completa a Fase 29 (lojas, comprador, comerciante itinerante, estoque, agenda, UI e save).

**Decisão:** `CCChaos.Game` mantém toda a política de economia e comércio:
`EconomyPricing`/`economy.json` (40 itens, compra base×200%, venda base×qualidade, piso 1 por
etapa), `Wallet` imutável (500g iniciais, ledger de 64 lançamentos/256 chaves, `LifetimeEarnings`
= vendas diretas + pagamentos de remessa, nunca negativo/overflow), `ShippingBin`/`ShippingSession`
(lista ordenada, último grupo homogêneo recuperável no mesmo dia, pagamento D+1 idempotente,
resumo com saldo antes/depois e vendas diretas do dia anterior), `CommerceCatalog`/
`CommerceState`/`CommerceService`/`commerce.json` (loja 06–18h fechada aos domingos, comprador
NPC 06–20h, itinerante 08–20h em dias 4/6 com oferta determinística persistida, estoque 2 e
limite 1) e `DayTransitionRunner` (valida candidato antes de gravar/publicar; exige `Pricing`
e `Weather`/`Pricing` para comércio). Filtros de horário/dia/estação/desbloqueio, estoque
e limites são avaliados antes de preparar a transação; `CommercePlan.Commit` revalida revisões
e devolve `StaleState` sem mutação parcial. Chaves padrão de compra/venda incluem comércio,
item, qualidade, ticks, revisão do inventário e do estado; repetição devolve `Duplicate`.
A Engine permanece genérica: `ContainerTransaction` (EXTEND em
`Containers/ContainerTransfer.cs`/`ItemContainer.cs`) serve baú, economia e comércio;
`DeterministicRandom` (NEW em `Randomness/DeterministicRandom.cs`, SplitMix64) é usado pelas
ofertas itinerantes e testado apenas em Contracts. A Engine não referencia o Game nem contém
regras de preço, item, loja, remessa ou cultura.

**UI e idioma:** `DemoHudLayout.GetPlayerGoldBounds` posiciona o HUD `{0}g` no topo direito
abaixo do calendário, fora da hotbar/saúde/energia; o `PlayerMenu` mostra fazenda/saldo/data no
canto inferior direito sem Pendente/Ganhos; `CommerceMenuLayout`/`ShippingSummaryLayout` mantêm
geometria pura compartilhada entre desenho e hit testing. Somente valores/chaves de formatação
foram ajustados em `title-text.json` e no fixture legado, preservando as chaves `TitleKey`.

**Save e transição:** `DemoSaveData` mantém o envelope v1 e adiciona campos opcionais
`Wallet`, `ShippingBin`, `ShippingSummary` e `Commerce`; ausência restaura padrões e `null`
explícito é inválido. Save/load, retry e repetição não duplicam pagamento, compra, venda ou
consumo de estoque; `CommerceState.Restock` e a oferta itinerante são idempotentes por dia.

**Verificação observada:** builds Debug/Release exit 0/0 warnings/0 erros; **1719/1719** testes
em Debug e Release (0 falhas/skips); `--validate-content src/CCChaos.Game` 0 erros/0 avisos;
smoke Release isolado `/tmp/opencode/ccchaos-29-smoke-6bRCC1` exit 0 (`257 updates, 180 frames`,
descarte limpo); ciclos reais de 28 e 112 dias passaram (métricas e auditoria contábil em
`docs/phases/29/PHASE29_REPORT.md`). **Aceite visual/manual do proprietário permanece
NOT VERIFIED/pendente**; nenhuma arte nova foi gerada e a Fase 30 continua `NOT STARTED /
NOT AUTHORIZED`. O trabalho foi consolidado em commit local em 21/12/2026, a pedido do
proprietário; sem tag ou push.

## D098 — Segundo NPC interativo e revisão de conteúdo `phase29-1` (22/12/2026)

**Contexto e decisão do proprietário:** ainda na Fase 29, o proprietário pediu um segundo NPC interativo com falas, além do NPC usado para comprar (`farm.neighbor`/`farm.buyer`).

**Decisão:** adicionar `farm.traveler` à Fazenda como NPC autorado (objeto Tiled `npc` id 19, point `(88,18)`, `patrolDistance=32`, `patrolSpeed=12`, `dialogueId=farm.traveler`, sem `commerceId`), com agenda própria em `schedules.json` e falas originais em `dialogue.json`; o Social do menu usa `TitleKey.MenuNpcTraveler` ("Viajante da Estrada" / "Road traveler"). Interação, roster, agenda, BFS, patrulha, proteção de corredor e diálogo são os existentes; a Engine permanece **KEEP** (nenhuma API nova). Nenhuma arte foi criada/editada: o NPC reutiliza o sprite/tint de `PlayerAssets` até decisão de arte do proprietário.

**Migração:** `CurrentContentRevision` passou de `phase25-1` para `phase29-1` (mapa Farm; Farmhouse permanece `phase25-1` e não contém NPCs). `SaveMigrationGuard.ValidateRevision` aceita `null` legado, `phase25-1` anterior e `phase29-1`, exigindo baús em previous/current e rejeitando revisões desconhecidas. `DemoSaveData.MigrateContentRevision` roda em `RestoreLoadedData` após a migração legada e antes de `Validate`: em save `phase25-1`, adiciona somente `farm.traveler` ausente na posição autorada com contador 0 e promove a revisão, preservando demais estados e contadores; `farm.neighbor` ausente na área ativa continua inválido. A exigência de roster ativo completa em `Validate` permanece invariante.

**Verificação observada:** builds Debug/Release 0 warnings/0 erros; **1721/1721** testes em Debug e Release; `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado com 180 frames exit 0 (`203 updates, 180 frames`, descarte limpo). Sem commit, tag ou push; aceite visual/manual do novo NPC e dos textos `NOT VERIFIED`; Fase 30 `NOT STARTED / NOT AUTHORIZED`.

## D099 — Arte autorizada, modal comercial e itinerante como NPC na Fazenda (22/12/2026)

**Contexto e decisão do proprietário:** ainda na Fase 29, após testar o jogo, o
proprietário pediu refinar a pixel art do armazém da fazenda e da previsão do vale para
parecer uma TV, corrigir dois botões de fechar no vizinho/itinerante (suspeitando do
botão de compra que virava \"Fechar\" sem itens) e corrigir o comerciante itinerante,
que aparecia dentro da casa como uma pixel art de móvel. A autorização de arte foi
explícita e pontual para esses dois recortes.

**Decisão — UI:** `CommerceMenuLayout.HasAction` só é verdadeiro com `EntryCount > 0` e
`SelectedIndex` válido. `DemoGame.DrawCommerce` só desenha `- quantidade +` e `Action`
com seleção válida; o rótulo de `Action` é exclusivamente `CommerceBuy`/`CommerceSell`,
nunca `CommerceClose`. `UpdateCommerce` só trata cliques em quantidade/ação quando há
ação; `ExecuteCommerceAction` sem entrada é no-op (não emite erro enganoso). O X
superior (`Close`) e `FooterClose` continuam fechando; modal vazio exibe status e
mensagem de indisponibilidade sem segundo botão \"Fechar\".

**Decisão — itinerante:** `farm.itinerant` deixa de ser `table.farmhouse` dentro da casa
e passa a ser NPC Tiled `npc` na Fazenda, point `(48,18)` (px `768,288`),
`patrolDistance=32`, `patrolSpeed=12`, `dialogueId=farm.itinerant`,
`commerceId=farm.itinerant`; agenda própria em `schedules.json` e diálogo em
`dialogue.json`. A mesa `table.farmhouse` perdeu somente `commerceId` e ficou
decorativa; `commerce.json` aponta `mapId=farm` / `pointId=farm.itinerant`. O Social
usa `TitleKey.MenuNpcItinerant` (\"Comerciante Itinerante\"/\"Traveling merchant\"). A
disponibilidade permanece sexta/domingo 08:00–20:00, com oferta determinística
persistida, estoque 2, limite 1 e preço 120–300%. A Engine permanece **KEEP** (nenhum
arquivo da Engine foi alterado).

**Decisão — revisão/save:** `Farm.tmj` e `DemoSaveData.CurrentContentRevision` passam a
`phase29-2`. `SaveMigrationGuard` aceita o atual `phase29-2`, os anteriores `phase29-1`
e `phase25-1` (exigindo baús em todos) e legado `null`; revisões desconhecidas seguem
rejeitadas. `DemoSaveData.MigrateContentRevision` adiciona somente `farm.itinerant`
ausente em saves `phase29-1`, adiciona `farm.traveler` e `farm.itinerant` ausentes em
`phase25-1`, preserva estados existentes e promove a revisão para `phase29-2`; NPCs
anteriores ausentes (`farm.neighbor`) continuam inválidos. A migração roda depois de
`MigrateLegacyContent` e antes de `Validate`.

**Decisão — arte (exceções pontuais):** sob autorização explícita, o crop `rack`
`(0,112,32,16)` de `Content/Sprites/Objects/Props.png` e o frame `ForecastBoard`
`(128,0,16,16)` de `Content/Sprites/Effects/Atmosphere.png` foram refinados por script
Python inline em grade nativa, alfa binário, sem geradores bloqueados. O armazém virou
uma lojinha rural (`16` cores opacas + transparência, bbox `(1,0,31,16)`, SHA-256
`a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`) e a previsão virou
uma TV CRT retrô (`12` cores opacas + transparência, bbox `(1,0,15,16)`, SHA-256
`ee212aacbe9aa8b212443838529ebca371d1b4a9cb2b061a99bfc12e76c3f2f0`); dimensões, crops,
footprints e o restante dos atlas foram preservados. Registro em
`docs/ART_PRODUCTION.md`; aprovação estética segue do proprietário (`NOT VERIFIED`).

**Verificação observada:** builds Debug/Release 0 warnings/0 erros; **1724/1724** testes
em Debug e Release (0 falhas/0 skips); `--validate-content src/CCChaos.Game` 0 erros/0
avisos; smoke Release isolado com 180 frames exit 0 (`236 updates, 180 frames`, descarte
limpo, 4 entidades na cena Fazenda). Fase 29 continua `PARTIAL` pelo aceite
visual/manual pendente; sem commit, tag ou push; Fase 30 `NOT STARTED / NOT AUTHORIZED`.

## D100 — Extração Engine pós-revisão: LOS, tooltip, RNG e scroll (22/12/2026)

**Contexto:** revisão solicitada pelo proprietário comparou `CCChaos.Engine` e
`CCChaos.Game` para identificar funcionalidades genéricas existentes apenas na demo. O
proprietário autorizou executar as correções rumo a uma engine mais completa, ainda
dentro da Fase 29 (`PARTIAL`), sem iniciar a Fase 30 e sem alterar saves ou conteúdo.

**Decisão — colisão (`MOVE/EXTEND` para `CCChaos.Engine.Collision`):**
`TileCollision.HasLineOfSight(ICollisionSource, Vector2 from, Vector2 to, bool
allowSolidTarget = false)` e a sobrecarga `TileMap` percorrem as células cruzadas pelo
segmento com DDA/Bresenham, incluindo quinas. A origem sólida ou qualquer célula
intermediária sólida bloqueiam o segmento; `allowSolidTarget` permite somente a célula
destino sólida, validando que ela está dentro da grade (`PixelSize`/`TileSize`). A API
valida fonte nula, coordenadas não finitas e dimensões positivas da fonte. O método
`CombatActionExecutor.HasLineOfSight` foi removido do Game; combate, `ArenaVisit`,
`DemoScene` (inclusive a previsão com `allowSolidTarget: true`) e testes chamam a
Engine. A Engine não conhece combate ou cenas; a política de permitir alvo sólido
permanece no Game.

**Decisão — UI (`MOVE` para `CCChaos.Engine.UI`):** `DemoTooltipPlacement` foi
promovido a `TooltipPlacement` público, mantendo `ScreenMargin = 4`, `Calculate` e
`CalculateAbove` com as mesmas validações e geometria. `DemoTooltipView` e
`PlayerMenu.View` usam a Engine; o arquivo `DemoTooltipPlacement.cs` do Game foi
removido. A Engine não acessa HUD, inventário ou estado de jogo.

**Decisão — aleatoriedade (`EXTEND` em `CCChaos.Engine.Randomness`):**
`DeterministicRandom.NextSingle()` expõe float em `[0,1)` com 24 bits de mantissa
(`(NextUInt64() >> 40) * (1f / 16777216)`). `SceneEffects` passou a usar
`DeterministicRandom(0x127CB31D)` em vez de um xorshift local, mantendo a seed e a
natureza cosmética das partículas/clima. `AtmosphereTests` relaxou a comparação de
posições/velocidades para tolerância absoluta de `0.001`, pois a nova sequência altera
apenas um arredondamento de borda em cerca de `3e-5`.

**Decisão — UI/painel (`KEEP` no Game, reuso de `ScrollWindow`):**
`DeveloperPanelState` mantém `ScrollOffset`, foco, páginas, snapshots e comandos como
política do jogo, mas delega a janela visível a `CCChaos.Engine.UI.ScrollWindow`
(`Reveal`, `Move`, `Reset`); a API e os call sites existentes não mudaram.

**Mantido no Game:** `ContentValidationReport`, `ContentDiagnostic` e
`ContentValidationCommand` permanecem no Game por não haver segundo consumidor real;
layouts/HUD, regras de combate, recursos, economia, NPCs, perfis, saves e o painel de
desenvolvedor continuam política do jogo. A Engine não referencia o Game.

**Verificação observada:** builds Debug/Release 0 warnings/0 erros; **1.736/1.736**
testes em Debug e Release (0 falhas/0 skips; novos contratos Engine-only de LOS e
tooltip, `NextSingle` e caracterização de scroll); `--validate-content
src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado com 180 frames exit 0 (`854
updates, 180 frames`, descarte limpo). Sem commit, tag ou push; Fase 29 `PARTIAL` e
Fase 30 `NOT STARTED / NOT AUTHORIZED`.

## D101 — Aceite formal da Fase 29 e tag `phase-29` (22/12/2026)

**Contexto:** em 22/12/2026 o proprietário declarou a Fase 29 aprovada ("fase 29
aprovada") e solicitou a criação da tag da fase, encerrando a pendência de aceite
formal que mantinha a fase em `PARTIAL`.

**Decisão:** todo o trabalho aprovado da Fase 29 (Lotes A–H, ajustes de arte/UI/NPC
itinerante, correção de colisão da TV da previsão, extração Engine de LOS, tooltip,
RNG e scroll e documentação) foi consolidado em um commit local sobre `fdc4218` e
recebeu a tag anotada `phase-29`. A extração Engine integra o mesmo corte aprovado e
não altera saves, conteúdo, mapas ou regras de gameplay. Não houve push nem release.

**Consequências:** a Fase 29 passa a **ACCEPTED** pelo proprietário; a tag `phase-29`
identifica o corte aprovado. A Fase 30 permanece **NOT STARTED / NOT AUTHORIZED**.
Execução em Windows/Android continua não verificada. Nenhum novo sistema, arte ou
mudança de save foi introduzido por esta decisão.

## D102 — Fase 29-B: snapshot aditivo de resumo de remessas e dispensa persistida (22/12/2026)

**Contexto:** a Fase 29 já liquidava a remessa no dia seguinte e persistia um resumo
paginado simples. O lote isolado 29-B precisou exibir, após sono/colapso, um resumo
noturno por categorias com detalhe, preços efetivamente aplicados, datas/identidade
estáveis, estado despensável e persistência segura, sem alterar a economia, o
pagamento D+1 ou o ledger da Fase 29 aceita.

**Decisão:** estender aditivamente o save v1 (`ShippingSummarySaveData` e linhas) com
`SummaryId`, `ShipmentDate`, `PresentationDate`, `SettlementTransactionId`,
`Categories`, `PresentationState` (`Pending`/`Dismissed`) e `CategoryId` opcional;
manter `Day` como dia de apresentação (`ShipmentDate = max(0, day-1)`,
`SummaryId = shipping-summary:{day}`, `SettlementTransactionId = shipping-payment:{day}`);
classificar e projetar o relatório no Game (`ShippingCategoryCatalog`/
`ShippingSummaryReport`) a partir do snapshot persistido, sem consultar preços atuais
e com fallback para saves legados; validar estrutura/reconciliação no domínio;
persistir a dispensa (`Dismissed`) pelo fluxo normal de save sem pagar/creditar; exibir
a UI somente como leitura do snapshot, com layout paginado do Game. A Engine
permanece **KEEP** (mecanismos de relógio, gate modal, input, save, render e scroll
existentes bastam).

**Consequências:** saves legados continuam compatíveis; abrir/redesenhar/confirmar/
recarregar/retry não duplica pagamento ou resumo; `Pending` sobrevive a reload e
`Dismissed` não reaparece; categorias vazias/fictícias não são exibidas e `other` é
apenas fallback; o lote traz 8 testes novos de domínio e layout reescrito (suíte
**1.746/1.746** em Debug e Release), 8 capturas runtime e arte original 128×64
provisória autorizada especificamente para a 29-B. A aprovação visual/manual do
proprietário permanece `NOT VERIFIED`; gamepad não existe no repositório. Sem commit,
tag ou push; a tag `phase-29` permanece preservada e a Fase 30 segue **NOT STARTED /
NOT AUTHORIZED**.

## D103 — Fase 30: pesca sobre infraestrutura genérica da Engine e save aditivo (25/12/2026)

**Contexto:** a Fase 30 autorizada exigiu pesca completa com regras/conteúdo no
`CCChaos.Game`, mas sem duplicar na Game mecanismos genéricos de RNG, transação,
input contínuo, timestep fixo, pausa por domínios e consulta/validação espacial. A
auditoria mostrou `ContainerTransaction` e `DeterministicRandom` reutilizáveis, mas
sem derivação/restauração de streams, `HoldInputTracker`, `FixedStepTimeline`,
`SimulationPauseController` ou `TileGridQuery`.

**Decisão:** manter na Engine a infraestrutura genérica — estender
`DeterministicRandom` (`Restore`, `Derive`, `DeriveSeed`, `NextInt`, `NextDouble`,
`NextBool`) e criar `HoldInputTracker<TAction>`, `FixedStepTimeline`,
`SimulationPauseController<TDomain>` e `TileGridQuery` (`Analyze`, `Depth`,
`CanPlace`) com testes Engine-only e uso real pela Game; reutilizar
`ContainerTransaction` via `FishingTransaction`. Manter no Game `fishing.json` e
`Gameplay/Fishing/*` (regras, catálogo, minijogo, covos, coleção, economia e UI).
Persistir `FishingSaveData` de forma aditiva/opcional sem bump de
`CurrentContentRevision` (`phase29-2`), rejeitando `null` explícito e validando
estrutura/restauração; `SelectSpecies` é estrito (sem fallback) e `Perfect` promove
apenas um tier a partir de Prata/Ouro. Rebalancear covos (`chancePercent` 80%,
`oldBoot` 6, `discardedCan` 4, `sunkenChest` 4, `bass` 12 em primavera/outono) para
líquido positivo após isca de 12g sem dominar a economia. Itens de pesca permanecem
artless com fallback textual/retângulos existentes; nenhuma arte foi criada nesta
entrega. (Nota: a política de arte foi revista em 25/12/2026 pela D104, que passou a
permitir pixels provisórios originais sob autorização explícita; na sequência a D105
registrou o atlas provisório de pesca e as capturas runtime.)

**Consequências:** nenhum tipo de pesca entra na Engine; regras e conteúdo ficam no
Game; saves da Fase 28/29 continuam compatíveis e a revisão `phase29-2` permanece
aceita; o resumo 29-B não ganha categoria de peixe (pesca em `other`). A verificação
observou builds Debug/Release 0/0, **1.791/1.791** testes em Debug e Release,
`--validate-content` 0/0 e smoke Release isolado de 180 frames; a revisão
visual/manual e a arte final permanecem `NOT VERIFIED`/`BLOCKED_OWNER_ASSET`. Sem
commit, tag ou push; a Fase 30 aguarda aceite formal do proprietário e a Fase 31 não
foi iniciada.

## D104 — Política de pixels provisórios originais (25/12/2026)

**Contexto:** a regra permanente anterior reservava toda criação/edição de pixels ao
proprietário, admitindo apenas exceções pontuais registradas. Com isso, a Fase 30
permaneceu com itens `artless` (`atlasFrame:-1`/`iconFrame:null`) e fallback textual,
sem arte provisória que permitisse reavaliar o gate visual com capturas runtime. Em
25/12/2026 o proprietário autorizou que agentes produzam pixels provisórios originais
para as fases em andamento, inclusive a Fase 30, mantendo a arte final sob sua
autoria.

**Decisão:** permitir que agentes criem ou editem pixels **apenas como arte provisória
original** quando a tarefa atual ou o proprietário autorizar explicitamente. A arte
final continua exclusiva do proprietário. Pixels provisórios devem: ser originais,
sem copiar, traçar ou reutilizar sprites, mapas, personagens, composições ou paletas
reconhecíveis de Stardew Valley ou de terceiros; respeitar dimensões, grades, margens,
índices, âncoras, footprints, alfa binário e pipeline MGCB/JSON/TMJ/validador/testes;
ser registrados com proveniência/método, dimensões, contrato, consumidores, SHA-256
quando aplicável e estado `provisional` no manifesto; não sobrescrever ou substituir
arte final do proprietário sem autorização explícita; e manter a aprovação estética
como `NOT VERIFIED` até revisão do proprietário. Os geradores históricos de
`scripts/art/` permanecem bloqueados e `CCCHAOS_OWNER_ART_GENERATION=1` continua
reservada ao proprietário. Aplicar a política em `AGENTS.md` (§12 e §14),
`docs/ART_PRODUCTION.md` e `docs/ART_DIRECTION.md`.

**Consequências:** a Fase 30 permaneceu, naquela entrega, sem pixels provisórios
criados (itens artless com fallback textual) e com o gate N `NOT VERIFIED` (a arte
final segue pendente do proprietário). Uma entrega posterior (D105) produziu a arte
provisória original de pesca e as capturas runtime. Nenhum código/dado foi alterado
por esta decisão, portanto não houve rebuild/reteste naquele momento; a verificação
foi documental (`git diff --check`). Sem commit, tag ou push; a Fase 30 aguarda
aceite formal do proprietário e a Fase 31 não foi iniciada.

## D105 — Fase 30: atlas provisório de pesca, ícone opcional por item e modo de captura (25/12/2026)

**Contexto:** a Fase 30 tinha 30 itens de pesca sem representação visual
(`atlasFrame:-1`/`iconFrame:null`), enquanto o catálogo usava um único atlas global de
ícones (`Sprites/Farming/Phase28Icons`) com frames de farming. O proprietário
autorizou explicitamente criar as pixel arts necessárias e concluir o gate N,
inspirando-se no gênero de Stardew Valley sem copiar/traçar assets ou paletas
reconhecíveis. Colocar os 30 ícones no atlas global misturaria responsabilidades e
arriscaria alterar arte existente; também faltavam capturas runtime reais da pesca.

**Decisão:**
- Criar no Game o atlas provisório original
  `Content/Sprites/Fishing/FishingIcons.png` (128×64, 8×4 células 16×16, 30 frames
  de item em 0–29 e 30–31 reservados/transparentes, alfa binário, 224 cores opacas,
  fonte ASCII/Pillow em `docs/phases/30/art/generate_fishing_icons.py`, preview 8× e
  SHA-256 registrados em `docs/ART_PRODUCTION.md`), sem tocar `Phase28Icons.png`.
- Estender o metadado de item no Game com `iconTextureAsset` **opcional por item**:
  o global legado continua `Sprites/Farming/Phase28Icons`; itens de pesca declaram
  `Sprites/Fishing/FishingIcons` e `iconFrame` 0–29 com `atlasFrame:-1`.
  `ItemCatalog` aceita apenas atlas conhecidos, restringe o atlas de pesca a itens
  de pesca e valida o frame pelo contrato do atlas correspondente;
  `FarmingAssets` carrega/valida ambos os atlas e fornece `GetIconTexture`/
  `GetIconCell`; `ContentValidator` ganha `AssetUsage.FishingIconAtlas`, referência
  condicional e erro de dimensão em `items.json`/`iconTextureAsset`; hotbar, menu
  de inventário/coleção, resumo de remessas e HUD/minijogo consomem o par
  texto/recorte do item. A Engine não muda (**KEEP**): o contrato é de conteúdo e
  apresentação do Game.
- Adicionar o modo opt-in `--phase30-capture <diretório absoluto novo/vazio>`,
  modelado em `--phase29b-capture`: save temporário isolado, conflitos com todos os
  outros modos/capturas, fixture de relógio pausado e 8 PNGs reais em
  `docs/phases/30/captures/` (HUDs de espera/mordida, minijogo com peixe e tesouro em
  960×540 e 480×270, inventário 100/150%, coleção 100/75%), sem save pessoal. O modo
  é evidência de runtime e não substitui input físico nem aprovação estética.
- Corrigir a página `Coleções → Peixes`: resumo e linhas começam abaixo do ícone/
  título genéricos do cabeçalho (`body.Y+38`/`body.Y+50`), eliminando a sobreposição
  observada na primeira inspeção de captura.

**Consequências:** os 30 itens de pesca passam a exibir ícones provisórios originais
no runtime; o atlas de farming existente permanece intacto; nenhum tipo da Engine
foi alterado nesta entrega. A suíte foi de 1.791 para **1.796/1.796** testes em Debug
e Release (3 fatos de atlas/metadados em `FishingTests` e 2 de validador de conteúdo
em `ContentValidatorTests`), `--validate-content` 0/0, captura Release isolada rc=0
com 8 PNGs. O gate N tem arte provisória e capturas reais, mas a **aprovação estética/
manual do proprietário permanece `NOT VERIFIED`** e a arte final segue
`BLOCKED_OWNER_ASSET`; Gate E permanece `PARTIAL`; a Fase 30 não está aceita, sem
commit/tag/push, e a Fase 31 não foi iniciada.

> **Nota de estado posterior (31/12/2026):** a Fase 30 foi aceita formalmente pelo
> proprietário em 26/12/2026 (tag anotada `phase-30`, commit `33dcbb5`), preservando
> o atlas provisório. A Fase 31 foi aceita em 27/12/2026 (tag `phase-31`) e revisada
> em 31/12/2026 (`1aba714`/`9cbd1d9`, D108); a Fase 32 foi encerrada e aceita em
> 31/12/2026 (`9cbd1d9`, tag `phase-32`, versão 0.3.2). A Fase 33 foi executada em
> 31/12/2026 e aceita/encerrada em 01/01/2027 com a tag `phase-33` (`main` e tag no
> `origin`), sem autorizar a Fase 34. Estado vigente: topo de `PROGRESS.md` e Git.

## D106 — Fase 31: consulta genérica de alcançabilidade/candidatos na Engine, ecologia no Game e arte provisória autorizada (27/12/2026)

**Contexto:** a Fase 31 autorizada exigiu coleta silvestre sazonal completa com
catálogo/pools/regras no `CCChaos.Game`, sem duplicar na Game mecanismos genéricos de
RNG, transações de contêiner, consultas espaciais ou ciclo temporal. A auditoria
mostrou que `DeterministicRandom`, `ContainerTransaction`, `SimulationClock` e o save
existente atendiam (**KEEP**), enquanto `TileGridQuery` tinha componentes/profundidade/
`CanPlace`, mas não respondia alcançabilidade a partir de origens nem seleção
determinística de candidatos com distância/exclusão/limite. O prompt também autorizou
expressamente pixel art original para a Fase 31, sem copiar/traçar Stardew Valley e
sem sobrescrever arte autoral existente.

**Decisão:**

1. **Engine (`EXTEND`):** estender `CCChaos.Engine.Maps.TileGridQuery` com
   `GridReachability`, `Reachable(width, height, origins, isBlocked)` (BFS
   4-vizinhos determinístico, ignorando origens inválidas/bloqueadas) e
   `SelectCandidates(candidates, width, height, origin, minimumDistance, excluded?,
   maxCount?)` (filtra limites/distância/exclusão, ordena por distância quadrada e
   coordenada, limite inclusivo; `maxCount=0` retorna vazio). Funções puras, sem
   conceitos de coleta/espécie/estação/bioma e sem referência ao Game; contratos
   existentes preservados. Testes Engine-only em
   `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs` (3) e call
   sites reais em `ForagingSession`.
2. **Game (`NEW`/`EXTEND`):** `Content/Data/foraging.json` v1 e `Gameplay/Foraging/*`
   concentram catálogo, validação, sessão/determinismo, arbustos, árvores silvestres,
   musgo, evento original `amberBloom`, transação (`ForagingTransaction` sobre
   `ContainerTransaction`) e persistência aditiva (`ForagingSaveData` em
   `DemoSaveData`, `null` explícito rejeitado, saves 28–30 com defaults seguros).
   `ItemCategory.Forage` + 19 itens `forage` + `sap` em `items.json`/`economy.json`
   (90 itens), `commerce.json` com `forage` em `farm.store`/`farm.buyer`,
   `ShippingCategoryCatalog` (`sap`→Materiais, `Forage`→Outros). O spawn ocorre no
   ponto canônico `DayTransitionRunner` (candidato clonado, `AdvanceDay` com clima de
   despertar, publicação/gravação atômicas).
3. **Mapa, acesso sul e fade de área:** novo mapa jogável `EcologyGrove.tmj` (60×42,
   7 zonas, retorno interativo `toFarm` em (3,36) para `farm/fromEcologyGrove`, casos
   negativos). Atendendo ao pedido adicional de 27/12/2026, a `Farm.tmj` recebeu a
   trilha sul em `x=60..61`, `y=59..74`, o gatilho de contato `toEcologyGrove` em
   (60,74) 2×1 (`requiresInteraction=false`, sem `CheckAction`), o spawn
   `fromEcologyGrove` em (60,72) e a placa sólida em (59,73), removendo o portal/placa
   antigos do leste; a transição usa o `ScreenFade` existente da Engine (**KEEP**) em
   `_areaFade` separado de `_dayFade` (fade out 420 ms, publicação da cena no preto,
   fade in 320 ms, bloqueio de relógio/gameplay/menu/painel e supressão de input).
4. **Mapa e arte provisória:** arte original provisória
   (`ForagingIcons.png` 128×64, `ForagingSprites.png` 256×128,
   `EcologyTerrain*.png` 128×128) gerada por script próprio, registrada como
   `provisional` em `Content.mgcb`/`assets.json`/manifesto e documentada em
   `docs/ART_PRODUCTION.md`; nenhuma arte autoral existente foi alterada e os
   geradores históricos bloqueados não foram executados.

**Consequências:** a Engine permanece sem políticas de ecologia e ganha um mecanismo
reutilizável de consulta de grade coberto por testes Engine-only; o Game mantém toda
a política/conteúdo da fase e reutiliza economia/inventário/remessa/agricultura e
`ScreenFade` existentes. A suíte passou de 1.825 para **1.895/1.895** testes em Debug
e Release, `--validate-content` 0/0, smoke Release isolado de 180 frames exit 0 e
captura Release isolada rc=0 com 12 PNGs idênticos à execução Debug. O proprietário
declarou a Fase 31 **aceita formalmente em 27/12/2026**, consolidada em commit local
sobre `33dcbb5` e marcada com a tag anotada `phase-31`, sem push; a arte permanece
provisória e os registros técnicos do agente (Gate O `PARTIAL`, percurso físico manual
e observação manual do fade `NOT VERIFIED`) permanecem históricos. Fases 32+ não
iniciadas.

## D107 — Fase 32: Corrida automática (Auto Run) no menu Opções (28/12/2026)

**Contexto:** dentro da Fase 32 — Revisão estrutural e técnica abrangente (contínua,
aberta), o proprietário pediu uma opção nas opções do menu do jogador para correr sem
`Shift`, com `Shift` desacelerando em vez de acelerar, como no Stardew Valley. A wiki
`Options`/`Advanced_Options` documenta **Auto Run** marcado por padrão; com Auto Run
ligado, a tecla Run/walk (`LeftShift`) faz andar; desligado, faz correr. O fluxo atual
já tinha `DemoAction.Sprint` em `settings.json` (`leftShift`), `PlayerMenuPreferences`
persistido em `title-options.json` via envelope v1 estrito e `DemoScene.Update`
multiplicando a velocidade por `RunSpeedMultiplier` apenas enquanto `Sprint` estava
segurado.

**Decisão:**

1. **Preferência e compatibilidade:** adicionar `AutoRun` como propriedade `init` com
   inicializador `true` em `PlayerMenuPreferences`, mantendo-a fora do construtor
   posicional para que catálogos `title-options.json` legados sem o campo carreguem
   com Auto Run ligado sob `JsonSaveStore` (`RespectRequiredConstructorParameters`,
   camelCase, `UnmappedMemberHandling.Disallow`). A gravação continua atômica no
   catálogo local, separada do save do mundo.
2. **UI e localização:** adicionar `TitleKey.MenuAutoRun` (`Corrida automática` /
   `Auto Run`) e a linha na aba Opções entre `MenuSnow` e `MenuControls`; alternar via
   `AdjustPlayerMenuOption`, persistir antes de aplicar e atualizar o cache
   (`_lastMenuAutoRun`, `_optionValues[12]`).
3. **Movimento:** expor `AutoRunEnabled` do `DemoGame` ao `DemoScene` por callback e
   calcular a velocidade com `running = autoRun != sprintHeld`:
   `PlayerSpeed * (running ? RunSpeedMultiplier : 1) * MovementSpeedMultiplier`.
   `DemoAction.Sprint` permanece inalterado como modificador direto de comércio
   (Shift+clique direito vende metade) e de paginação.
4. **Ownership:** política do `CCChaos.Game`; `CCChaos.Engine` permanece **KEEP** por
   não haver mecanismo genérico novo em input, tempo ou renderização. Texto de
   instruções em `settings.json` passa a `Shift: correr/andar`.

**Consequências:** o padrão fiel ao Stardew Valley é correr sem `Shift` e caminhar
segurando `Shift`, reversível na opção; preferências antigas não são invalidadas. A
suíte passou de 1.895 para **1.900/1.900** testes em Debug e Release (persistência
legada/round-trip, fórmula nas quatro combinações com energia e traduções pt/en);
builds 0 warnings/0 erros, `--validate-content` 0/0 e smoke Release isolado 180 frames
exit 0. A Fase 32 permanece contínua e aberta; sem alteração de arte, sem tocar saves
pessoais e sem commit, tag ou push.

**Nota de estado posterior (31/12/2026):** a Fase 32 foi encerrada por solicitação do
proprietário, consolidada no commit `9cbd1d9`, marcada com a tag anotada `phase-32` e
enviada ao `origin` com `main`; a identidade de versão foi atualizada para 0.3.2. O
histórico desta decisão permanece como registrado em 28/12/2026.

## D108 — Fase 31: sete mapas ecológicos focados e árvores silvestres via FarmProps (31/12/2026)

- **Contexto:** o mapa único `EcologyGrove` (60×42, sete zonas) concentrava todos os
  casos da Fase 31 e dificultava demonstrar cada família isoladamente; o sprite de
  árvore gerado para a fase era inferior ao já existente em `FarmProps.png`.
- **Decisão:** substituir o mapa único por sete mapas `phase31-2` — hub `ecologyMeadow`
  (48×34, `clearing`, liga a `Farm` e aos satélites) e satélites `ecologyGrove` (44×32,
  12 árvores), `ecologyNursery` (40×30, plantio + 4 árvores), `ecologyShaded` (42×32,
  6 mistpines/água), `ecologyBramble` (44×30, 6 arbustos), `ecologyBeach` (48×34,
  água/ilha) e `ecologyAmberGlade` (40×30, evento), todos com `start`, `fromMeadow` e
  `toMeadow` interativo. `foraging.json` passa a 7 mapas/11 pools com budgets próprios
  (6/24/24; 4/16/16; 2/8/8; 4/16/16; 3/12/12; 5/20/20; 3/12/8), spacing 2, expiração 3,
  distância mínima 3. Em `Farm.tmj`, o acesso sul passa a `toEcologyMeadow`/`fromEcologyMeadow`.
  Árvores silvestres são desenhadas por `WildTreeAtlas` sobre `Sprites/Objects/FarmProps`
  (256×128, quadro 48×64, variantes sunwillow/ironoak/mistpine = 0/1/2, estágios 0–4 com
  âncora inferior-central); os frames 0–11 de `ForagingSprites.png` ficam aposentados em
  runtime, sem alterar PNG/manifesto.
- **Ownership:** Game **EXTEND** (mapas, `foraging.json`, `WildTreeAtlas`, `DemoScene`,
  `FarmingAssets`, `DemoGame.Phase31Capture`, UI de mapa); Engine **KEEP** — nenhum
  arquivo em `src/CCChaos.Engine` foi alterado (`ForagingSession`/`ForagingCatalog`,
  `TileGridQuery`, `ScreenFade`, `ContainerTransaction` e persistência já atendiam).
- **Consequências:** preserva save, itens, economia, evento e regras; testes de forragem
  passaram a ser multi-mapa (2.032/2.032 em Debug e Release) e as capturas passaram de
  12 para 15. O aceite original de 27/12/2026 (D106, tag `phase-31`) permanece
  histórico; esta revisão não altera a política de arte final nem o escopo das fases
  seguintes, e foi entregue sem commit, tag ou push.

**Nota de estado posterior (31/12/2026):** a revisão da Fase 31 foi consolidada nos
commits `1aba714`/`9cbd1d9` dentro do encerramento da Fase 32; a Fase 31 mantém a tag
`phase-31` e a Fase 32 recebeu a tag `phase-32`.
