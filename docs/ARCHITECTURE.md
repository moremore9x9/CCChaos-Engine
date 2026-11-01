# Arquitetura

## Estado e máquina de referência

Levantamento de 01/11/2026. Plano aprovado pelo proprietário na mesma data, incluindo dependências, referência de compilação MonoGame na engine e VS Code Microsoft nativo ao lado do Flatpak. Valores observados por comandos locais; o acesso desta sessão a dispositivos e tela é restrito. A aprovação não constitui validação operacional.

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

Na primeira inspeção, restrições de acesso permitiam apenas llvmpipe; após a liberação, o renderer Intel acelerado foi confirmado. `glxinfo` consulta o caminho GLX/XWayland da sessão Wayland; o transporte selecionado pelo SDL não foi identificado separadamente. O pacote Manjaro SDK 10.0.111/runtime 10.0.11 instalado pelo proprietário falha por exigir GLIBC_2.44 no host com glibc 2.43. A distribuição oficial isolada preserva o sistema e funciona. A meta de desempenho representativa ainda será validada na Fase 9.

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
docs/                     apenas ARCHITECTURE.md, DECISIONS.md e PROGRESS.md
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

## Implementação atual — Fase 1

A engine contém somente `WindowSettings` e os tipos numéricos de diagnósticos em `Diagnostics/`. `FrameDiagnostics` recebe durações, bytes e intervalo real do chamador; não cria relógio, recursos gráficos ou estado global. O jogo aplica as opções, mede os callbacks e desenha os textos. O JSON é carregado e validado antes de criar `Game`, a partir de `AppContext.BaseDirectory`; o startup não depende do diretório de trabalho.

`Game.Content` carrega e descarta a SpriteFont; `DemoGame` cria e descarta somente seu `SpriteBatch`. O `GraphicsDeviceManager` registra-se no `Game`, que o descarta; esse comportamento foi conferido no fonte MonoGame v3.8.6. Nenhuma textura carregada por `Content` é descartada separadamente. O README com os avisos da fonte acompanha a saída do build/publicação.

Os textos desta fase usam coordenadas da janela; a resolução virtual e o passe UI interno continuam previstos para a Fase 2. F3/Esc usam teclado diretamente no jogo; o input por ações e sua seam entram na Fase 3. Não há câmera, cenas, animação ou service locator.

Os tempos médios e bytes medem somente o corpo de update/draw até o registro da amostra. Formatação/log, espera do loop, apresentação e outros threads ficam fora desse recorte; o intervalo real entre frames inclui esses custos. Contagens de GC são do processo. A última amostra de `--frames` pode durar menos de um segundo. Verificações finais: Debug/Release sem warnings, 11 testes aprovados, smoke de 120 draws e execução Release fora da pasta do projeto com saída 0. Validação visual/interativa ainda pendente.
