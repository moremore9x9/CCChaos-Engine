# Progresso

## Sessão de 01/11/2026

**Fase ativa: 0 — análise e plano de arquitetura.** Modo: edição de arquivos e execução real de comandos, com restrições de rede, Git e gráficos. Plano aprovado pelo proprietário em 01/11/2026; conclusão operacional pendente e Fase 1 não iniciada.

## Realizado

- Inspecionada a pasta: sem código, solução, documentos anteriores ou AGENTS.md aplicável encontrado.
- `git status --short --branch`: falhou, pasta não reconhecida como repositório. `.git` vazio e somente para leitura; `git init` falhou com `Read-only file system`. Nenhum commit, tag ou push efetuado.
- `dotnet --info`: falhou, comando ausente. Consultados pacotes locais e repositório do pacman; SDK 10 disponível, não instalado.
- Levantados CPU, RAM utilizável, kernel, GPU PCI, driver e pacotes gráficos; registrados em ARCHITECTURE.md.
- Sessão declarada Wayland; `glxinfo -B` falhou; `eglinfo -B` obteve apenas llvmpipe surfaceless. Aceleração real não verificada.
- Encontrado Microsoft VS Code 1.139.1 via Flatpak; integração C# e debug não testados.
- Consulta web a fontes oficiais confirmou MonoGame 3.8.6 estável, DesktopGL ainda distribuído e mudança da recomendação para Content Builder em C#; pipeline clássico mantido como proposta justificada.
- Propostos estrutura de três projetos, compartilhamento futuro Android, renderização/timing, ownership, subset Tiled, testes e primeiro protótipo.
- Criados apenas os quatro documentos autorizados. Nenhuma dependência, projeto de engine ou asset adicionado.
- Verificados por script: exatamente quatro documentos, UTF-8 válido, links locais existentes, blocos de código fechados e ausência de espaços ao final das linhas. Nova consulta de `git status` confirmou o impedimento do repositório.

## Verificação e impedimentos

Build, testes, MGCB, carregamento de assets e smoke gráfico **não executados**. Falta SDK; `curl` para `https://api.nuget.org/v3/index.json` falhou com `Could not resolve host`. A navegação web funciona por ferramenta separada e não comprova acesso de restore pelo terminal. O template `mglib` instalado e seu `.csproj` ainda precisam de inspeção.

Antes de encerrar a Fase 0:

1. Aprovação do plano e das três decisões: recebida e registrada abaixo.
2. Em ambiente autorizado, instalar SDK/templates/ferramentas pelos comandos do README, confirmar versões reais e acesso NuGet.
3. Executar prova descartável `net10.0` com PNG e fonte, incluindo processamento MGCB e carregamento; registrar resultados. Inspecionar o template `mglib` e a referência de compilação aprovada.
4. Confirmar OpenGL acelerado e funcionamento do editor/debugger na sessão local; atualizar a máquina de referência.
5. Disponibilizar metadados Git graváveis, inspecionar novamente o estado, fazer commit `docs: record phase 0 architecture plan` e somente então tag `phase-0` quando a aceitação estiver completa.

Não iniciar Fase 1 automaticamente, mesmo depois de resolver os impedimentos.

## Aprovações do proprietário — 01/11/2026

1. **Plano e dependências aprovados:** .NET 10, MonoGame 3.8.6 DesktopGL, pipeline clássico e xUnit v3 4.0.2/MTP. Defaults de D004/D005 aprovados; validação local continua pendente.
2. **Referência de compilação MonoGame na engine aprovada:** exceção limitada documentada em D002. Inicialização/código específico permanecem no executável; não presumir DLL DesktopGL portátil para Android.
3. **VS Code Microsoft nativo ao lado do Flatpak aprovado:** preservar a instalação existente.

Na retomada após a aprovação, `dotnet` e `code` continuam indisponíveis no PATH do host; a instalação nativa prevista não foi encontrada. `.git` permanece somente para leitura e `git status` continua falhando. Novas tentativas de acesso a `api.nuget.org` e `dot.net` falharam por resolução DNS. O ambiente permite escrita somente na pasta de trabalho e em temporários; a instalação no sistema ou no diretório pessoal do editor precisa ocorrer no host. Nenhuma instalação foi executada e nenhuma nova aprovação das decisões acima é necessária.

## Próximo trabalho autorizado

Fechar as verificações e o registro Git da própria Fase 0. A Fase 1 exigirá autorização explícita e conterá somente solução/configuração, janela/loop, diagnósticos e saída após quantidade fixa de frames. As três seams Android serão introduzidas apenas nas respectivas fases.
