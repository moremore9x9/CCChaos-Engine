# Progresso

## Fase 9 preparada — aguardando execução Windows e aceite final

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou todos os testes e funcionamento da Fase 8 e autorizou continuar. Aceite registrado em `e80d6d0`, tag `phase-8`; implementação de áudio/save em `31a3b16`. A Fase 9 possui perfil e publicação no checkpoint `a7fbd65`. O proprietário adiou a conferência manual e autorizou continuar; depois escolheu definir o próximo marco da engine. Isso não representa aceite da Fase 9. **Execução Windows e conferência final do pacote continuam pendentes**; não criar tag phase-9 antes do aceite.

## Histórico e ambiente

- Fases aceitas: phase-0 `ec69179`, phase-1 `9fa0db9`, phase-2 `a238c01`, phase-3 `e2abbe4`, phase-4 `7b4b39f`, phase-5 `2540f50`, phase-6 `51866a6`, phase-7 `0172421`, phase-8 `e80d6d0`.
- .NET SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`; global.json sem roll-forward. SDK do sistema 10.0.111/runtime 10.0.11 exige GLIBC_2.44 e foi preservado. Usar exports abaixo. MonoGame 3.8.6, xUnit v3 4.0.2, MTP 2.5.1 mantidos.
- Referência: Manjaro/i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, Mesa 26.1.1/OpenGL 4.2; Wayland com janela X11/XWayland. Levantamento detalhado em ARCHITECTURE.md. VS Code Microsoft nativo ao lado do Flatpak aprovado; debug interativo, Tiled e Android não executados pelo agente. Sem remote/provedor CI configurado.
- Nenhuma dependência nova, atualização de pacote, shader, workload, pooling, threading ou mudança de timestep. Runtime packs oficiais .NET 10.0.14 dos dois RIDs foram baixados no restore para self-contained; versão conferida nos BundledVersions.props do SDK e runtimeconfig das publicações.

## Implementado na Fase 9

- `DemoPerformanceRun`, somente no jogo, implementa a fonte de ações existente. --profile N aceita 1800–36000 draws, exclusivo com --frames/--scene-cycles. Ignora teclado e saves locais; não grava. Roteiro de 1200 polls alterna área, conversa, movimento, contato com parede, câmera livre e retorno. Valida movimento/contato reais, diálogo aberto, câmera e contadores de recursos. Dados/defaults alterados podem exigir adaptar o roteiro; não é um benchmark genérico.
- Janelas estáveis excluem eventos/aquecimento (diálogo 140–230, movimento 270–350/390–470, colisão 560–600, câmera 750–830). Cronômetros/alocações existentes reutilizados; buffers de intervalos por cenário são alocados antes do jogo. Relatório após Dispose calcula média, p95 nearest-rank e máximo, separa FPS/UPS, CPU e bytes. GC/memória são capturados antes da formatação final; memória inclui buffers retidos e não força coleta. Interromper antes do limite retorna 1; argumentos inválidos, 2.
- Release usa Optimize/Deterministic do SDK. scripts/publish.sh produz linux-x64 e win-x64 self-contained, runtime fixado 10.0.14, sem trimming/single-file/AOT/ReadyToRun, mantendo JIT/tiered defaults medidos. Exige saída nova e não remove diretórios. Manifestos SHA-256 ordenam caminhos relativos e ficam fora das pastas publicadas. Nenhuma promessa de hashes iguais entre commits distintos: versão informativa inclui SourceRevisionId.
- Content/Data/README e DEPENDENCY-NOTICES.txt acompanham cada pacote. Avisos originais de MonoGame, SDL, NVorbis e OpenAL Soft, inclusive LGPL v2 e referência ao commit da fonte usada, foram preservados. O SDK não copiou automaticamente LICENSE.TXT/THIRD-PARTY-NOTICES.TXT do runtime pack nesta versão; script consulta NuGetPackageRoot e copia como DOTNET-LICENSE.txt/DOTNET-NOTICES.txt. Avisos da fonte continuam no README, sem alteração de TTF.
- Plano Android em ARCHITECTURE.md: projeto/Activity próprios, recompilar fontes contra pacote Android, input touch/gamepad, métricas físicas/área útil/rotação, storage privado, JSON por streams de assets, XNB para o target, lifecycle/surface loss e linker/reflection. As três seams existem; loaders da demo ainda usam paths desktop e precisam de abertura compatível com assets no host móvel. Nenhum projeto ou abstração móvel antecipada. D028–D030 registradas.

## Verificações reais

- Builds Debug/Release: **zero warnings/erros**, TreatWarningsAsErrors mantido. xUnit em ambos: **164 passaram**, zero falhas/skips; engine/lógica anteriores preservadas. Nenhum teste xUnit cria Game/device/áudio. O novo diagnóstico pertence ao jogo e verifica seus invariantes no runtime gráfico.
- --profile 0, 1799 e 36001 retornaram 2; combinar --profile/--frames retornou 2. Script recusou saída existente com código 2 antes de publicar, preservando-a. Bash -n e formatação/diff conferidos.
- Perfil Release de **3600 draws/3654 updates**, saída 0, sem debugger nem outra prova gráfica simultânea. Contadores conferidos durante todos os updates, 0/0/0 no descarte. Janelas medidas abaixo; não incluir eventos/primeiros frames nas conclusões de estado estável. Log `/tmp/ccchaos-phase9-profile.log`.

| Cenário | Updates/draws | FPS / UPS | Frame médio / p95 / máximo (ms) | CPU update / draw média (ms) | Bytes update/draw |
|---|---|---|---|---|---|
| Diálogo | 273/271 | 59,60 / 60,04 | 16,778 / 17,134 / 35,690 | 0,0072 / 0,5494 | 0/0 |
| Movimento | 486/485 | 59,82 / 59,95 | 16,716 / 17,018 / 20,146 | 0,0243 / 0,5347 | 0/0 |
| Colisão | 123/122 | 59,80 / 60,29 | 16,722 / 17,139 / 17,355 | 0,0269 / 0,5879 | 0/0 |
| Câmera | 243/242 | 59,83 / 60,08 | 16,715 / 17,126 / 18,834 | 0,0270 / 0,5469 | 0/0 |

- Perfil inicial: zero updates medidos sem foco e GC 0/0/0 na execução. Máximo CPU update 0,0919 ms; draw 3,8981 ms. A cadência teve picos maiores que 16,67 ms, sem causa isolada; isso não comprova gargalo em callback nem garante todos os frames dentro do orçamento. Nenhuma otimização foi proposta/alegada. Fonte da medição inclui startup/transições fora das janelas e buffers, logo não comparar heap diretamente com scene-cycles como se fosse ganho/regressão da engine.
- Primeira publicação dos dois RIDs concluiu, com apphost ELF/PE x64 e runtime coreclr da arquitetura correta. Cinco XNB e cinco arquivos de dados em cada; MonoGame/NVorbis e SDL/OpenAL presentes. Runtimeconfig confirma includedFrameworks Microsoft.NETCore.App 10.0.14. ldd de SDL/OpenAL Linux não apontou dependência ausente. Isso não testa execução Windows nem todas as dependências/carregamentos opcionais do sistema.
- Smoke publicado Linux, executado a partir de `/tmp` com DOTNET_ROOT/DOTNET_ROOT_X64 removidos do processo: **184 updates/180 draws**, saída 0 e descarte 0/0/0. Amostras estáveis 0/0 bytes; log `/tmp/ccchaos-phase9-published-smoke.log`. Não usou diretório de trabalho do checkout nem o SDK para iniciar o apphost.
- Segunda publicação com avisos completos em `/tmp/ccchaos-phase9-verified-release`: todos os avisos .NET comparados byte a byte aos packs resolvidos, README idêntico ao checkout, dados/Content conferidos. Tamanho dos arquivos da pasta: linux-x64 89163018 bytes; win-x64 86263197 bytes. Pastas com runtime, não instaladores; não incluem driver OpenGL/serviços/bibliotecas do OS.

- Perfil da pasta publicada, com os campos finais do relatório, **1844 updates/1800 draws**, saída 0. Quatro cenários com zero bytes em update/draw; FPS 59,64–59,82, p95 17,00–17,18 ms, máximo 32,25 ms (movimento). Zero updates medidos sem foco, GC 0/0/0; snapshot após Dispose e antes da formatação com 4236536 bytes gerenciados/RSS 140095488 bytes. O slot de teste continha JSON inválido; `cmp` confirmou que foi ignorado/preservado. Log `/tmp/ccchaos-phase9-published-profile.log`.
- Regressão da pasta publicada --scene-cycles 1000: **1065 updates/1056 draws**, saída 0; 64 trocas de aquecimento e 1000 medidas. Cenas/texturas/entidades em 1/1/2 nos cinco checkpoints, 0/0/0 no descarte. Heap gerenciado: 2369256, 2373088, 2373088, 2373088 e 1889008 bytes; RSS 145436672–147312640 bytes. A queda final não foi atribuída a otimização; coletas forçadas/caches e timing tornam esse modo impróprio como benchmark de FPS. Log `/tmp/ccchaos-phase9-published-cycles.log`.
- Publicação repetida em `/tmp/ccchaos-phase9-reproduced-release`, sem mudar inputs/commit/toolchain: `cmp` dos dois manifestos confirmou **212 arquivos idênticos em cada RID**, incluindo DLL/PDB, executável, runtime, Content/Data/README/avisos. Logs `/tmp/ccchaos-phase9-{verified,reproduced}-publish.log`. Artefatos finais são novamente publicados após o commit do checkpoint, para incorporar seu SourceRevisionId.

## Limites e evidência preservada

As Fases 0–8 estão aceitas. A Fase 8 verificou round-trip real entre processos, F5/F9/modal, contador saturado, arquivos corrompidos/versões desconhecidas preservados e áudio nativo/disposal; o proprietário confirmou audição e comportamento. Save continua sendo um snapshot da área ativa, sem autosave nem estado de todas as áreas.

O bloqueio inicial de ~17,7 s da Fase 8 ocorreu com provas gráficas simultâneas, não reapareceu no smoke isolado; não foi atribuída causa. A Fase 9 executa uma prova gráfica por vez. Picos reais de apresentação continuam documentados; CPU medido não é GPU e não inclui todo o loop. Não prometer jitter zero, desempenho de mundos maiores ou outras máquinas. Perfil é uma medição representativa da demo existente, não de todos os sistemas futuros. Publicar Windows não valida janela, DPI, driver, som, saves ou descarte naquele OS. Android é plano de compatibilidade, sem build/runtime.

## Conferência manual pendente

O README contém a checklist completa. Artefatos do checkpoint de revisão: `artifacts/release-review/linux-x64` e `artifacts/release-review/win-x64`, com manifestos ao lado. Para desenvolvimento nesta máquina:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

No Linux, executar a pasta publicada e conferir controles/renderização/áudio/save e ausência de pausa perceptível depois do aquecimento. No Windows compatível, copiar a pasta win-x64 inteira e executar no PowerShell:

```powershell
.\CCChaos.Game.exe --frames 180 --save-directory "$env:TEMP\CCChaos-Phase9-Save"
$LASTEXITCODE
.\CCChaos.Game.exe --save-directory "$env:TEMP\CCChaos-Phase9-Save"
```

Confirmar código 0/recursos 0/0/0, janela e diagnósticos; movimento/colisão/portais/Tab; animação/NPC/diálogo/acentos; F2 em 803×487, F3/F4, resize/minimizar/foco/DPI; áudio/F6–F8; F5/F9 e persistência após reiniciar; bloqueio durante diálogo e encerramento sem exceção. Informar versão de Windows, CPU/GPU/driver e escala do desktop. Runtime .NET já acompanha o pacote.

## Revisão posterior ao checkpoint

- Encontrado e reproduzido um erro de ownership no SceneManager: nos callbacks Enter/Exit/Dispose era possível aceitar novamente a instância em ativação/liberação ou o destino já reservado, gerando reativação após descarte. Três casos falharam antes da correção; dois casos de transição legítima passaram.
- Corrigido com reservas temporárias de referências e limpeza em finally. Sem nova API pública nem mudança de ordem/Current. Pedidos para outra cena dentro de callbacks continuam deferidos, preservando D014. D031 registra a correção.
- Após a correção: builds Debug/Release sem warnings/erros; **169 testes passaram em ambos**, sem falhas/skips. Cinco casos novos de lifecycle. Logs `/tmp/ccchaos-review-scenes-{before,after}.log`.
- Regressão nativa Release após a correção: --scene-cycles 1000 terminou com código 0, **1065 updates/1043 draws**, contadores de cena/textura/entidade em 1/1/2 e 0/0/0 no descarte. Heap observado 2255712–2260624 bytes, sem alegação de otimização. Log `/tmp/ccchaos-scenes-review-cycles.log`.
- Validação manual Windows permanece adiada pelo proprietário (D032). Não criar phase-9 nem substituir aceite humano por resultado de build/test. Novos pacotes serão publicados em `artifacts/release-review`, sem remover/substituir o diretório de artefatos anterior.

## Proposta do próximo marco — aguardando aprovação

**Marco 10: provar a engine em um segundo jogo consumidor.** O objetivo é testar a definição de extensibilidade do projeto com um consumidor independente da demonstração atual, antes de acrescentar sistemas ao core.

Escopo proposto:

1. Um projeto mínimo `samples/CCChaos.SampleGame`, referenciando Engine e as dependências já aprovadas; sem referência ao projeto CCChaos.Game e sem copiar suas classes internas.
2. Uma cena própria implementando IScene, um tipo de entidade por composição e uma interação pertencente ao jogo. Exemplo recomendado: um interruptor altera um estado visível, sem introduzir colisão dinâmica ou mecânica de gênero.
3. Definição e textos próprios em JSON; um snapshot próprio usa JsonSaveStore para persistir o estado da interação. Assets originais/reutilizáveis licenciados, sem asset manager adicional.
4. Build limpo, testes focados da regra/estado do consumidor e smoke gráfico reproduzível, com lifecycle/disposal explícitos. Documentar como executar nos quatro arquivos existentes.

**Aceite proposto:** o consumidor adiciona cena, entidade, interação e definição de conteúdo usando apenas API pública, sem modificar fontes da engine nem depender de internals da demo. A demo atual continua compilando/executando. Se surgir uma lacuna real do core, apresentar o caso mínimo e a mudança antes de implementá-la, especialmente se alterar API existente.

**Fora deste marco:** porte Android, novo sistema de UI, ECS, editor, scripting, bibliotecas novas, expansão para RPG e empacotamento NuGet da engine. O consumidor é uma prova integrada pequena; o proprietário decide seu aceite e qualquer escopo adicional. Não criar o projeto antes de aprovar esta proposta.

## Próximo passo

Aguardar aprovação do escopo do Marco 10 para implementá-lo. Manter resultado Windows/conferência dos pacotes como pendência separada da Fase 9; registrar aceite/tag phase-9 somente quando confirmado. Sem instalação Android nem expansão automática de mecânicas.
