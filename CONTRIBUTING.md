# Como contribuir

Obrigado pelo interesse em CCChaos. Este é um projeto em desenvolvimento ativo; mudanças devem ser pequenas, verificáveis e coerentes com a fronteira entre Engine e jogo.

## Antes de começar

- Leia [`README.md`](README.md), [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) e [`docs/DECISIONS.md`](docs/DECISIONS.md).
- Consulte o [`docs/GAME_DEVELOPMENT_GUIDE.md`](docs/GAME_DEVELOPMENT_GUIDE.md) para fundamentos, APIs, padrões, conteúdo, testes e fluxo prático de desenvolvimento.
- Verifique o estado atual em [`docs/PROGRESS.md`](docs/PROGRESS.md). Uma fase concluída não autoriza automaticamente a fase seguinte.
- Abra uma issue para discutir uma mudança grande, uma mudança de contrato, save ou conteúdo antes de implementá-la.
- **Licença:** o material original do projeto está sob **The Unlicense** ([`LICENSE`](LICENSE)); componentes de terceiros mantêm suas próprias licenças ([`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)). Ainda não há CLA, DCO ou política formal para contribuições externas; discuta o escopo com o proprietário antes de investir em uma contribuição extensa e não envie assets de terceiros sem licença documentada.

## Ambiente

Requisitos: .NET SDK 10 compatível com [`global.json`](global.json), Git, driver OpenGL e uma sessão gráfica para os testes que abrem janela.

```bash
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
```

No Windows, use os mesmos comandos em PowerShell. `./play` requer Bash. Não instale SDKs alternativos nem altere versões de pacotes para contornar uma falha local sem discutir a mudança.

Use sempre dados sintéticos e isolados:

```bash
./play -- --save-directory "$(mktemp -d)"
```

Nunca use, anexe ou versione saves pessoais, perfis, capturas privadas, credenciais ou logs com dados sensíveis.

## Fronteira Engine/Game

Antes de criar um manager ou helper, verifique se a Engine já oferece o mecanismo. A classificação esperada é:

- **KEEP:** reutilizar o componente existente.
- **EXTEND:** ampliar uma API genérica real, preservando compatibilidade quando possível.
- **MOVE:** extrair um mecanismo reutilizável com testes e análise de dependências.
- **NEW:** criar o mínimo necessário no projeto correto.

A Engine não pode referenciar `CCChaos.Game`. Regras de agricultura, inventário, calendário, agenda, combate concreto e apresentação pertencem ao jogo. Um recurso usado por várias classes do jogo não se torna automaticamente infraestrutura genérica.

## Estilo e escopo

- Código e identificadores em inglês; comentários, mensagens de documentação e textos do projeto em português do Brasil.
- Preserve o estilo do arquivo e evite reformatações em massa.
- Não altere gameplay, formato de save, arte ou API pública apenas por preferência estética.
- Não adicione dependências, runtimes, workloads ou ferramentas sem necessidade demonstrada e autorização.
- Mudanças de save exigem análise de versão, migração, limites e testes de compatibilidade.
- Testes da Engine validam contratos reutilizáveis; testes do Game validam o comportamento concreto. Use testes puros quando não forem necessários `Game`, `GraphicsDevice` ou áudio.

## Testes e conteúdo

Para uma mudança funcional, execute os testes focais e a regressão proporcional ao risco:

```bash
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content src/CCChaos.Game
```

Se alterar scripts, conteúdo ou caminhos, valide também a saída compilada e os fluxos afetados. Não apresente build, teste headless, captura automatizada ou smoke gráfico como prova de inspeção visual, áudio ou execução em outra plataforma.

Assets novos devem ser originais ou ter licença compatível e documentada. Não copie sprites, mapas, músicas, diálogos ou outros assets de Stardew Valley. Atualize os avisos de terceiros quando necessário.

## Pull request

No repositório remoto atual (`origin`, branch padrão `main`):

1. Crie um branch curto a partir do branch padrão do remoto (`main`).
2. Mantenha um objetivo coeso por PR; não misture refatorações sem relação.
3. Descreva o problema, a solução, a propriedade Engine/Game, os testes executados e os limites.
4. Informe impacto em persistência, compatibilidade, conteúdo e documentação.
5. Confirme que o diff não contém segredos, saves, dados pessoais, binários gerados ou caches.
6. Responda à revisão; não faça force-push em um PR aberto sem combinar.

O modelo em [`.github/pull_request_template.md`](.github/pull_request_template.md) contém a checklist usada na revisão. Não há CLA, DCO ou política de contribuição legal aprovada neste momento; a existência da The Unlicense não altera essa ausência nem garante aceite de um PR ou de assets de terceiros.
