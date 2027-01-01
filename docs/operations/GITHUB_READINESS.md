# Prontidão para GitHub — auditoria local

> **Atualização de estado (01/01/2027):** este documento preserva como snapshot histórico a auditoria local de 05/12/2026 (HEAD `437caa4`, branch `master`, tag `phase-24`, sem remote, 1.165 testes). O estado local verificado é: Fase 33 executada em 31/12/2026 no commit `1ac1b66`, encerrada e aceita formalmente pelo proprietário em 01/01/2027 com tag anotada `phase-33` (`main` e tag no `origin`) e Fase 34 não autorizada, sobre a Fase 32 aceita (`9cbd1d9`, tag anotada `phase-32`, `main` e tag no `origin`), branch `main`, remoto `origin` `https://github.com/moremore9x9/ccchaos.git`, versão 0.3.2, suíte registrada 2.083/2.083 em Debug e Release na auditoria (corte final 2.086/2.086 com a rotina do Vizinho), builds 0/0, `--validate-content` 0/0, smoke Release do Game e `--profile 1800`/`--scene-cycles 2` rc=0 após `F33-004`, amostra independente Release em duas execuções isoladas com save/load e PNG 768×448 rc=0, e pacotes locais em `artifacts/release/0.3.2/` (`CCChaos-0.3.2-linux-x64.tar.gz`, `CCChaos-0.3.2-win-x64.zip`, `SHA256SUMS`, da versão 0.3.2 aceita). A atividade adicional de licenciamento de 01/01/2027 adotou **The Unlicense** em [`LICENSE`](../../LICENSE) e reconciliou os documentos aplicáveis, consolidada no commit de encerramento da Fase 33; a auditoria e as pendências estão em [`PHASE33_LICENSE_REPORT.md`](../phases/33/PHASE33_LICENSE_REPORT.md). A execução remota do CI ainda não foi confirmada nesta rodada. As seções abaixo descrevem o snapshot de 05/12/2026, não um retrato atual; as menções históricas à ausência de licença foram superadas pela adoção da Unlicense, enquanto decisões pendentes de segurança/CI continuam válidas.

**Data:** 05/12/2026

**Escopo:** preparação local do repositório para uma futura publicação. Esta auditoria **não** cria repositório remoto, não configura remote, não faz stage/commit/tag/push e não aprova fases de gameplay.

## Classificação (snapshot de 05/12/2026)

**Categoria 1 — preparado para revisão local do proprietário.** A publicação pública permanece **condicionada** à decisão de licença, visibilidade, canal de segurança e revisão das referências que serão enviadas; a categoria “pronta para publicar após aprovação” só poderá ser declarada depois dessas decisões. Nenhum segredo confirmado ou blob acima dos limites do GitHub foi encontrado na varredura disponível, mas isso não é uma garantia absoluta de segurança ou conformidade legal.

- HEAD de referência: `437caa4`; branch atual `master`; tag local `phase-24`; nenhum remote.
- Baseline: 1.165 testes em Debug e 1.165 em Release; 0 falhas/0 skips; builds com 0 warnings/erros; validação de conteúdo 0/0 nas formas de origem, Debug compilado e Release compilado.
- O CI foi escrito, mas **não foi executado no GitHub**; os runners e as Actions não foram validados remotamente.
- Windows x64 já foi cross-published historicamente, mas **não foi executado**. Android e macOS não são suportados no estado atual.

## Gates

| Gate | Resultado | Evidência e limite |
|---|---|---|
| A — Inventário, baseline e ownership | **PASS** | Layout, projetos, dependências, Git, assets e baseline inspecionados. Engine não referencia Game; `Game → Engine`, `Tests → Engine/Game`. |
| B — README público | **PASS local** | README reescrito para o estado real, com requisitos, quickstarts Linux/Windows, controles, saves, testes, limites e links. Sem screenshot ou release inventados. Publicação ainda depende de licença. |
| C — Documentação de engenharia | **PASS local** | Arquitetura recebeu snapshot atual; guia, progresso e avisos foram atualizados; links relativos e âncoras verificados. Exemplos históricos não compilados permanecem identificados como tais. |
| D — Ignore, atributos, portabilidade e editorconfig | **PASS** | Matriz de caminhos testada; `bin/obj`, caches, saves, artefatos e dados locais ignorados; conteúdo versionável visível. `play` e `publish.sh` não dependem de SDK em caminho pessoal. |
| E — Privacidade, segurança, licenças e assets | **PARTIAL / decisão pendente** | Nenhum segredo confirmado na varredura limitada; nenhum blob ≥ 1 MiB; avisos de terceiros e fonte documentados. Não existe `LICENSE`; a licença principal é decisão do proprietário. *(Snapshot de 05/12/2026; superado em 01/01/2027 pela adoção da The Unlicense em `LICENSE` — ver [`PHASE33_LICENSE_REPORT.md`](../phases/33/PHASE33_LICENSE_REPORT.md) para escopo, auditoria e pendências.)* |
| F — GitHub, colaboração e CI | **PARTIAL** | Templates, SECURITY, CONTRIBUTING e workflow criados. Sem remote, não há execução de CI, proteção de branch, secret scanning ou canal privado ativo. |
| G — Validação reprodutível e snapshot limpo | **PASS local** | Snapshot sem `.git`/`bin`/`obj`/dados locais compilou, testou, validou conteúdo e executou smoke com save isolado. Detalhes abaixo. |
| H — Relatório e checkpoint | **PASS** | Este documento e o checkpoint no topo de [PROGRESS.md](../PROGRESS.md). |

## Linha de base verificada

Comandos executados na árvore de trabalho, com o SDK local 10.0.403:

```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

Resultados: 0 warnings/erros nos dois builds; **1.165 testes aprovados** em cada configuração, 0 falhas/0 skips. A validação `--validate-content` retornou 0 erros/0 avisos para a árvore de origem, para a saída Debug e para a saída Release. O restore das ferramentas avisou que existe MGCB 3.8.6.1; a versão 3.8.6 do manifesto foi preservada e nenhuma atualização foi aplicada.

O snapshot de G verificou a compilação sem depender de `bin/`, `obj/`, arquivos ignorados, caminhos absolutos do checkout original ou dados pessoais. O restore usou o cache global de pacotes NuGet; portanto, a reprodutibilidade em uma máquina sem cache ainda depende de rede e das versões públicas dos pacotes. Nenhuma execução Windows foi realizada.

## Inventário e classificação

| Categoria | Decisão |
|---|---|
| Código-fonte, solução, projetos, testes e fixtures | **VERSIONAR** |
| `Content/`, mapas Tiled, JSON de dados, fontes e assets originais | **VERSIONAR**, com proveniência/licença documentada |
| `docs/art` gerados por scripts | **VERSIONAR** como previews originais; não são assets finais de Stardew Valley |
| `.github`, README, guia e templates | **VERSIONAR** após aprovação do proprietário |
| `bin/`, `obj/`, `artifacts`, `TestResults`, `.vs`, caches e `__pycache__` | **IGNORAR** |
| Saves, perfis, `title-options.json`, capturas, logs, dumps e backups no checkout | **IGNORAR** |
| `AGENTS.md` local da raiz | **MANTER LOCAL/IGNORADO** até decisão sobre uma versão pública |
| Pacotes self-contained em `artifacts/` | **GERAR EM BUILD/RELEASE**, não no código-fonte |
| Conteúdo sem proveniência ou licença confirmada | **REVISAR/BLOQUEAR**; nenhum caso confirmado nesta auditoria |

Matriz de ignore testada com 63 caminhos: fontes, mapas, conteúdo, documentação e scripts permanecem visíveis; build, caches, saves, logs, artefatos e segredos locais são ignorados. `git ls-files -ci --exclude-standard` não retornou arquivos rastreados que hoje estejam ignorados.

O `.gitattributes` define texto LF para fontes/documentação/scripts, CRLF para scripts PowerShell e binários sem conversão para imagens, áudio, fontes e executáveis. `git ls-files --eol` não mostrou conteúdo textual rastreado fora de LF; não foi feita renormalização em massa.

## Privacidade, segurança e licenças

- Não há remote configurado, URL autenticada ou credencial de Git no repositório.
- A varredura disponível foi limitada a metadados e padrões offline; não há `gitleaks`, `trufflehog` ou scanner dedicado instalado. Nenhum segredo confirmado foi encontrado. Isso **não prova ausência universal** de segredo no histórico ou em arquivos externos.
- O histórico tem 59 commits e 1.406 objetos; os maiores blobs ficam abaixo de 1 MiB (o maior é a fonte DejaVu Sans, com 759.720 bytes). O total único de blobs é de aproximadamente 27,1 MB. Não há indício de que LFS seja necessário, mas o proprietário deve confirmar a política antes de publicar.
- A identidade de autor do histórico não é reproduzida neste relatório. O proprietário deve revisar se deseja publicá-la.
- `DEPENDENCY-NOTICES.txt` e [THIRD_PARTY_NOTICES.md](../../THIRD_PARTY_NOTICES.md) documentam MonoGame, SDL, OpenAL, NVorbis, xUnit/Microsoft Testing Platform, runtime .NET e a fonte DejaVu. A lista não substitui a revisão jurídica de todas as obrigações de redistribuição.
- **Não existe `LICENSE`.** A ausência impede descrever o projeto como open source e impede uma publicação pública com termos claros. Não foi escolhida, criada ou substituída licença nesta auditoria. O proprietário deve decidir entre licença própria, licença de terceiros compatível ou manutenção como código privado. *(Snapshot de 05/12/2026; superado em 01/01/2027 pela adoção da The Unlicense em `LICENSE` — ver [`PHASE33_LICENSE_REPORT.md`](../phases/33/PHASE33_LICENSE_REPORT.md).)*
- O pipeline self-contained inclui as licenças/avisos do runtime e os avisos do projeto; a inclusão de novos assets ou dependências exige atualização dos avisos.

## CI e colaboração

O workflow [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) usa `ubuntu-latest` e `windows-latest`, .NET 10, build Release, testes headless e validação de conteúdo. `actions/checkout` e `actions/setup-dotnet` estão fixados por SHA completo, e o workflow declara `permissions: contents: read`. Não há secrets, escrita, publicação de pacotes, upload de saves ou `pull_request_target`.

A execução remota **não foi verificada**. O workflow será considerado validado somente depois de uma execução real no GitHub. Também não foram habilitados proteção de branch, secret scanning, push protection, Private Vulnerability Reporting ou qualquer configuração de repositório.

## Snapshot limpo

O snapshot foi criado em diretório temporário exclusivo, copiando os bytes atuais dos arquivos rastreados e dos arquivos novos deliberadamente incluídos, sem `.git`, sem stage e sem dados privados. A partir dele:

- `dotnet restore` e builds Debug/Release concluíram com 0 warnings/erros;
- 1.165 testes passaram em Debug e 1.165 em Release;
- `--validate-content` retornou 0 erros/0 avisos nas formas de origem e compilada;
- `./play` funcionou com `dotnet` no `PATH` e sem `DOTNET_ROOT`, usando save isolado;
- o smoke de 180 frames encerrou com código 0.

Limitações: restore usou o cache NuGet global; a prova é Linux; não houve inspeção visual, áudio físico, input físico ou execução Windows. O pipeline completo de publicação self-contained não foi reexecutado após a mudança de detecção de SDK; `publish.sh --help`, a sintaxe Bash/Python e a validação de conteúdo foram verificados, mas a geração final de `.tar.gz`/`.zip` continua dependendo de uma prova no momento da release.

## Decisões pendentes do proprietário

1. Nome definitivo do repositório e visibilidade inicial (recomendação: privado até licença e auditoria serem aprovadas).
2. Licença principal do código e dos assets originais; eventuais termos para contribuições. *(Atendida em 01/01/2027 para o material original com a The Unlicense; termos formais de contribuição/CLA/DCO e pendências `BLOCKED_OWNER_CONFIRMATION`/`NOT VERIFIED` permanecem registrados em [`PHASE33_LICENSE_REPORT.md`](../phases/33/PHASE33_LICENSE_REPORT.md).)*
3. Referências a publicar: branch `master`, tag `phase-24` e/ou outras; não criar tags `phase-22`/`phase-23` sem decisão.
4. Inclusão de `AGENTS.md` local, documentos de planejamento e histórico de fases na versão pública.
5. Canal privado de segurança e contato; habilitar Private Vulnerability Reporting antes da publicação.
6. Ativação de CI, proteção de branch, secret scanning/push protection e regras de merge.
7. Primeira versão de distribuição e se os pacotes locais serão anexados a uma Release; o pipeline existente deve ser reutilizado, não recriado.
8. Revisão da identidade de autor no histórico e de qualquer obrigação de atribuição adicional.

## Procedimento futuro, somente após aprovação

Não executar antes de o proprietário autorizar explicitamente:

1. Criar um repositório vazio com nome e visibilidade aprovados, sem gerar README/LICENSE conflitantes.
2. Configurar o remote somente depois de confirmar a URL; não usar credenciais em URLs.
3. Revisar `git status`, `git diff` e a lista seletiva de arquivos aprovados.
4. Adicionar seletivamente os arquivos aprovados, criar um commit com mensagem revisada e enviar apenas o branch aprovado.
5. Não usar `git add .`, `git push --all`, `git push --tags`, `--force` ou reescrita de histórico por conveniência.
6. Executar o CI no GitHub, revisar o README renderizado, testar um clone limpo e só então considerar uma Release.
7. Confirmar downloads, somas SHA-256, licenças e uma execução Windows separada antes de anunciar suporte.

## Limites desta auditoria

Esta é uma auditoria de preparação local, não uma certificação de segurança, licença ou qualidade. Não foram executados: criação de repositório remoto, push, CI remoto, Release, assinatura de código, teste Windows/Android/macOS, inspeção visual final, áudio físico, input físico ou revisão jurídica. O proprietário deve revisar o diff completo antes de qualquer publicação.
