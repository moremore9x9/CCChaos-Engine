# Progresso

## Fase 0 — concluída em 01/11/2026

Modo: edição do repositório e execução real de comandos. O proprietário aprovou o plano, as dependências, a referência MonoGame de compilação na engine e o VS Code Microsoft nativo ao lado do Flatpak. Também autorizou explicitamente iniciar a Fase 1.

## Entregue e verificado

- Plano pequeno de três projetos e limites engine/jogo, compartilhamento futuro Android, renderização/timing, ownership, subset Tiled e estratégia de testes nos quatro documentos autorizados.
- Máquina de referência registrada: i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, Manjaro e Mesa 26.1.1. Acesso liberado confirmou OpenGL 4.2 acelerado, em sessão Wayland com GLX/XWayland disponível.
- SDK Manjaro 10.0.111 instalado pelo proprietário apresentou erro de GLIBC_2.44. Distribuição oficial SDK 10.0.403/runtime 10.0.14 instalada em `~/.local/share/ccchaos/dotnet` e executada com sucesso, preservando o sistema.
- Templates MonoGame 3.8.6 instalados; template `mglib` inspecionado. Pipeline clássico validado em experimento descartável fora de `src/`, retargetado para `net10.0`, com PNG original e fonte DejaVu Sans explícita.
- Experimento `/tmp/ccchaos-probe-20261101`: build com zero warnings/erros; `ContentManager` carregou textura e SpriteFont, confirmou dimensões e caractere `ã`, e o programa encerrou com código 0 após três draws.
- Ferramentas MGCB 3.8.6 restauradas com roll-forward para runtime 10, sem runtime 8 adicional.
- VS Code Microsoft nativo 1.144.0 instalado em `~/.local/opt/ccchaos-vscode`; CLI confirmou C# Dev Kit 3.40.215, C# 2.160.4 e .NET Install Tool 3.2.0. Flatpak preservado.
- Repositório Git inicializado após liberação de acesso. Commit inicial do plano aprovado: `5665135`. Este checkpoint registra a conclusão da Fase 0; nenhum push ou remote configurado.

## Limites

A capacidade física nominal de RAM e o transporte selecionado pelo SDL não foram identificados separadamente. Debug interativo do VS Code e avaliação visual da demonstração ficam para a Fase 1. Android não foi instalado nem testado. Não há evidência para garantir desempenho de cenas futuras.

## Próxima fase autorizada

Fase 1: solução engine/game/tests, configurações compartilhadas e VS Code, janela configurável, loop fixo, diagnósticos e encerramento por `--frames`. A avaliação visual da janela, texto, resize e controle de diagnósticos exigirá confirmação do proprietário antes de marcar essa fase como concluída. A Fase 2 continuará dependendo de nova autorização.
