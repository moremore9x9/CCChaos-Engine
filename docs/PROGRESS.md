# Progresso

## Fase ativa: 1 — bootstrap e loop

Sessão de 01/11/2026, modo de edição do repositório e execução real de comandos. O proprietário aprovou a stack, a referência MonoGame na engine e o VS Code nativo ao lado do Flatpak; autorizou explicitamente iniciar a Fase 1. Implementação e verificações automáticas prontas; falta confirmação visual/interativa para concluir e criar `phase-1`. Não iniciar a Fase 2 sem nova autorização.

## Fase 0 concluída

Plano aprovado no commit `5665135`; validação registrada em `ec69179`, tag `phase-0`. As restrições iniciais de rede, escrita e GPU foram removidas. Git e NuGet estão acessíveis. Experimento `/tmp/ccchaos-probe-20261101`: template `mgdesktopgl` retargetado para `net10.0`, PNG original e SpriteFont DejaVu Sans processados e carregados, caractere `ã` confirmado, saída 0 após três draws; build sem warnings/erros.

## Implementado na Fase 1

- Solução `CCChaos.sln` com engine, jogo DesktopGL e testes; sem referência da engine ao jogo.
- SDK oficial 10.0.403 fixado em `global.json`; configurações compartilhadas, nullable, formatação, gitignore e `TreatWarningsAsErrors` após o primeiro build limpo.
- `WindowSettings` pública com validação; configuração JSON UTF-8 da janela e textos no jogo.
- Loop fixo de 60 UPS, VSync configurável, resize/fullscreen iniciais, encerramento normal e `--frames N` contando draws.
- Engine acumula diagnósticos determinísticos, sem gráficos ou relógio interno; jogo mede tempo monotônico, bytes do thread e GC, e mostra overlay alternável por F3 e log opcional.
- Fonte DejaVu Sans versionada com avisos no README, compilada via MGCB e carregada por `Game.Content`; propriedade e descarte de recursos explícitos.
- Tarefas e configurações VS Code para build, execução, testes e debug; nenhuma implementação de Fase 2 antecipada.

## Ambiente e verificações reais

- SDK Manjaro 10.0.111/runtime 10.0.11 falhou por exigir GLIBC_2.44 no host com glibc 2.43. SDK oficial 10.0.403/runtime 10.0.14 instalado em `~/.local/share/ccchaos/dotnet`, preservando os pacotes do sistema. Usar `DOTNET_ROOT` e `PATH` conforme README; o `/usr/bin/dotnet` original continua incompatível.
- GPU Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado, Mesa 26.1.1; sessão Wayland, GLX/XWayland disponível.
- VS Code nativo 1.144.0 em `~/.local/opt/ccchaos-vscode`; C# Dev Kit 3.40.215, C# 2.160.4 e .NET Install Tool 3.2.0 instalados e confirmados pela CLI. Flatpak preservado.
- `dotnet tool restore` e restore dos três projetos concluídos. MGCB 3.8.6 executa no runtime 10 com roll-forward; runtime 8 não instalado.
- Builds finais Debug e Release: zero warnings, zero erros. Primeira tentativa de build encontrou conflito com restore de ferramentas ainda em andamento; após concluí-lo, os builds passaram.
- `dotnet test --solution CCChaos.sln -c Debug --no-build`: 11 testes passaram, sem falhas ou skips. Testes cobrem configuração inválida, taxas distintas de update/draw, custos, reset de amostras e argumentos inválidos do acumulador, sem objetos gráficos.
- Smoke Debug `--frames 120`: saída 0, exatamente 120 draws e 206 updates, encerramento e descarte normais. Após aquecimento, últimas amostras: 60,3 e 59,8 FPS/UPS, zero bytes nos trechos medidos e zero coletas no intervalo. Não extrapolar esse smoke para a meta representativa da Fase 9.
- Smoke Release a partir de `/tmp`, `--frames 1`: saída 0, um draw, dois updates, dados e assets encontrados independentemente do diretório de trabalho.
- `--frames 0`: rejeitado com código 2 antes da inicialização gráfica.
- `dotnet format whitespace` aplicado e `--verify-no-changes` aprovado. UTF-8, JSON, links locais, direção das referências e diff conferidos; somente os quatro Markdown autorizados estão no repositório. O README copiado para a saída Release é idêntico ao original e inclui os avisos da fonte.

## Conferência pendente do proprietário

Executar `dotnet run --project src/CCChaos.Game --no-build` usando o SDK oficial, conforme os exports do README, e confirmar:

1. Janela com título correto, heading, acentos pt-BR e diagnósticos legíveis e atualizados.
2. F3 alterna o overlay uma vez por pressionamento; Esc e fechamento pelo sistema encerram normalmente.
3. Resize, minimizar e restaurar funcionam sem erro.
4. F5 e breakpoint em `DemoGame.Update` funcionam no VS Code nativo iniciado com o mesmo ambiente.

As verificações gráficas automáticas exercitaram a inicialização e os callbacks reais, mas não substituem essa confirmação visual/interativa. Windows e Android ainda não foram executados. Nenhum remote configurado: propor CI Linux/Windows com restore, build Release e testes quando a hospedagem for definida, sem criar workflow presumindo provedor.

## Próximo passo

Este checkpoint reúne a implementação e as verificações automáticas da Fase 1. Receber a conferência acima, corrigir problemas se houver e então concluir a fase com tag `phase-1`. A Fase 2 permanece fora do escopo autorizado.
