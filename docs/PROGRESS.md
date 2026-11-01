# Progresso

## Fase 3 concluída — input e cenas

Sessão de 01/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou funcionamento da Fase 2 e autorizou continuar; aceite em `a238c01`, tag `phase-2`. O proprietário confirmou que tudo funciona e autorizou continuar em 01/11/2026; este checkpoint registra o aceite e a conclusão da Fase 3.

## Histórico e ambiente

- Fases anteriores: `phase-0` em `ec69179`, `phase-1` em `9fa0db9`, `phase-2` em `a238c01`. A dúvida sobre F2 foi resolvida: em 960×540, integer/fit coincidem; modo muda pelo indicador. Texto/documentação esclarecidos em `610fc37`.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em `global.json`. O `/usr/bin/dotnet` Manjaro 10.0.111 foi preservado, mas é incompatível com a glibc 2.43 do host. Usar os exports abaixo em cada terminal novo.
- Manjaro, i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado e Mesa 26.1.1. Sessão Wayland com janela da demo acessível por X11/XWayland.
- VS Code Microsoft nativo 1.144.0 com extensões C# instalado ao lado do Flatpak. Debug interativo não executado pelo agente. Windows e Android não executados. Sem remote ou provedor de CI configurado; proposta Linux/Windows preservada no README.

## Implementado na Fase 3

- `Input/`: `IInputSource<TAction>`, `ActionInput<TAction>` e `KeyboardInputSource<TAction>`. Ações do jogo, snapshots atual/anterior, bordas pressed/released, held e movimento normalizado. Bindings JSON com múltiplas teclas por ação; fonte desabilitada quando o jogo perde foco. Sem alocações de snapshots por frame.
- `Scenes/`: interface independente de gráficos e gerenciador com uma cena ativa/uma pendente. Troca no início de Update; ciclo Exit/Dispose → Enter → Update → Draw. Tratamento de falha de ativação/saída, propriedade de candidatas e guardas contra reentrada documentados/testados.
- O jogo implementa `DemoScene` usando a API pública. Dois temas/nome de cena, personagem verde provisório, movimento por setas/WASD e Tab para trocar uma vez por pressionamento. F4 preserva câmera livre; F2/F3, grade, camadas, resize e encerramento permanecem.
- Cada cena possui sua textura procedural e inscrição em DeviceReset; fonte e renderer são compartilhados. Contadores de sessão para cenas/texturas de cena, sem estado global oculto. Posição e modo de câmera reiniciam na nova ativação.
- `--scene-cycles N` para repetir trocas gráficas reais após 64 de aquecimento, medir memória em checkpoints e verificar recursos; encerramento não completado retorna erro. Não é combinado com `--frames`.
- Nenhuma nova dependência, shader, container, ECS ou sistema de entidades/animação antecipado. Data e textos continuam JSON UTF-8; todos os comandos da demo passaram pelo mesmo input por ações.

## Verificações reais

- Builds Debug/Release: zero warnings e zero erros com TreatWarningsAsErrors.
- xUnit Debug e Release: **47 testes passaram**, sem falhas/skips. Incluem bordas de input, diagonais/opostos, enum não contíguo, bindings inválidos, fonte desabilitada, ordem de callbacks, candidatas pendentes/rejeitadas, falhas de Enter/Exit, reentrada e 10000 transições determinísticas. Nenhum teste xUnit cria Game, device ou batch.
- Smoke normal Debug `--frames 180`: saída 0, 184 updates, 180 draws, contadores 1/1 durante a execução e 0/0 no descarte. Após aquecimento, trechos medidos de update/draw sem bytes alocados; amostras próximas de 60 FPS/UPS. Não extrapolar para o perfil representativo da Fase 9.
- Diagnóstico gráfico `--scene-cycles 1000`: saída 0, 1065 updates e 1051 draws; 64 trocas de aquecimento mais 1000 medidas. Uma cena/uma textura viva em todos os checkpoints e zero ao descartar. Log completo em `/tmp/ccchaos-phase3-scene-cycles.log`.
- Preview Release isolado em `/tmp/ccchaos-phase3-preview-20261101`, usando os mesmos binários e título próprio: saída 0 após 300 draws e 306 updates. Captura `/tmp/ccchaos-phase3-preview.png` inspecionada: personagem, instruções, acentos e contadores legíveis no tamanho padrão. Não substitui o teste manual dos controles.
- `dotnet format whitespace --verify-no-changes` aprovado; UTF-8, JSON, links locais, fronteira dos projetos, restrições dos testes e diff conferidos. Somente os quatro Markdown autorizados foram alterados; README copiado para a saída Release é idêntico ao original e inclui os avisos da fonte.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas |
|---|---|---|---|
| 0 | 1947304 | 186843136 | 1/1 |
| 250 | 1952704 | 187531264 | 1/1 |
| 500 | 1956816 | 186392576 | 1/1 |
| 750 | 1956816 | 186867712 | 1/1 |
| 1000 | 1956816 | 187981824 | 1/1 |

O heap variou 9512 bytes e ficou igual nas três últimas amostras; RSS ficou entre 186392576 e 187981824 bytes. As coletas completas são exclusivas do diagnóstico. Esses contadores não inventariam todos os recursos do device nem medem diretamente memória de GPU. A contagem final de recursos de cena foi zero; não foi imposto um limite arbitrário para esconder crescimento.

## Conferência manual aceita pelo proprietário

Na raiz, executar no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. Retângulo verde responde a setas/WASD, para ao soltar e não fica mais rápido na diagonal. A câmera acompanha e mantém a UI fixa.
2. Tab troca tema e nome de cena uma vez por pressionamento; manter a tecla não repete. Repetir idas/voltas; contadores devem permanecer 1/1.
3. F4 alterna câmera livre/seguindo; F2/F3, acentos, resize, minimizar/restaurar e fechamento continuam funcionando. A nova cena reinicia na posição inicial e com câmera seguindo.
4. Opcional: alterar bindings no JSON e executar com build para confirmar as novas teclas; atualizar as instruções também. Os rótulos de diagnóstico podem levar até a próxima amostra de um segundo para atualizar.

## Próximo passo

O proprietário confirmou os controles e as cenas e autorizou a Fase 4: textura pelo pipeline, reutilização via ContentManager existente, spritesheet e animação por frames com definições JSON. Não iniciar a Fase 5 sem nova autorização.
