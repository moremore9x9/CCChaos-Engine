# Fase 32 — Linha de base real (28/12/2026)

> **Nota histórica:** esta linha de base foi registrada em 28/12/2026, quando a
> identidade de versão vigente ainda era `0.2.9`. Após o encerramento da Fase 32, a
> versão do projeto foi atualizada para `0.3.2` (Fase 32 aceita); ver
> `PHASE32_REPORT.md` e `docs/PROGRESS.md`. O valor `0.2.9` abaixo preserva o dado
> observado naquele momento.

## Repositório e ambiente

- **Data:** 28/12/2026 (horário local das execuções em `-03:00`).
- **Git:** branch `main`, HEAD `bf0871b` (`feat: concluir e aceitar a Fase 31 com coleta
  silvestre e ecologia sazonal`), tag anotada `phase-31`, 4 commits à frente de
  `origin/main`; árvore trabalhista limpa no início da auditoria. Sem push, release ou
  operação Git mutável.
- **SDK:** `dotnet --version` = `10.0.403` via `~/.local/share/ccchaos/dotnet`; runtime
  `10.0.14`; `global.json` fixa SDK `10.0.403` com runner Microsoft Testing Platform.
- **Propriedades:** `Directory.Build.props` define `net10.0`, `Nullable`,
  `ImplicitUsings`, `Deterministic`, `TreatWarningsAsErrors`, versão `0.2.9`.
- **Dependências:** `CCChaos.Engine` (MonoGame.Framework.DesktopGL 3.8.6,
  `PrivateAssets="all"`); `CCChaos.Game` (Exe, DesktopGL, referencia Engine,
  MonoGame.Framework.DesktopGL 3.8.6, MonoGame.Content.Builder.Task 3.8.6);
  `tests/CCChaos.Engine.Tests` (referencia Engine e Game);
  `tests/CCChaos.Engine.Contracts.Tests` (referencia somente Engine).
- **Tamanho atual do código (sem `obj/`/`bin/`):** 77 arquivos `.cs` na Engine, 172 no
  Game e 143 nos testes.

## Comandos e resultados

Log consolidado: `/tmp/opencode/phase32-audit/baseline-core.log`.

| Comando | Resultado observado |
|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | `Build succeeded.` — 0 warnings, 0 erros; 37,65 s |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | 1.895 total, 1.895 succeeded, 0 failed, 0 skipped; 34 s 503 ms |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | `Build succeeded.` — 0 warnings, 0 erros; 18,99 s |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | 1.895 total, 1.895 succeeded, 0 failed, 0 skipped; 30 s 235 ms |

Validação de conteúdo (`/tmp/opencode/phase32-audit/validate-content.log`):

```text
Validação de conteúdo: 0 erros, 0 avisos.
```

Smokes Release isolados (sem tocar saves pessoais; diretórios temporários em
`/tmp/opencode/phase32-audit/smoke-save` e `smoke-save-2`):

| Execução | Saída | Log |
|---|---|---|
| `--frames 180` | rc=0; `3738 updates, 180 frames`; descarte cenas/texturas/entidades 0/0/0; iluminação 0; nenhum arquivo `save.json` criado | `smoke-release.log` |
| Repetição `--frames 180` | rc=0; `194 updates, 180 frames`; descarte 0/0/0; iluminação 0; nenhum `save.json` criado | `smoke-release-repeat.log` |

Observações de runtime e alocações estão detalhadas em `PHASE32_RUNTIME_VALIDATION.md`
e classificadas em `PHASE32_FINDINGS.md`.

## Verificações estáticas iniciais

- `grep` em `src/CCChaos.Engine` (excluindo `obj/`/`bin/`) não encontrou referências a
  `CCChaos.Game`; `CCChaos.Engine.Contracts.Tests` referencia somente a Engine.
- Nenhum `TODO`/`FIXME`/`HACK`/`XXX` encontrado em `src/` e `tests/` no momento da
  checagem.
- Exceção de tipo incomum em persistência/domínios do Game: apenas
  `SimulationClock.cs:49` (`OverflowException` ao exceder o limite de ticks simulados),
  limite teórico não atingível em operação normal.
- Logs temporários: `/tmp/opencode/phase32-audit/` (não rastreado).

## Atualização após o ajuste Auto Run (28/12/2026)

A linha de base inicial acima permanece como snapshot histórico (1.895/1.895). Após o
ajuste de **Corrida automática** no menu Opções, os logs em `/tmp/opencode/autorun-*.log`
registraram:

| Comando | Resultado observado |
|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | `Build succeeded.` — 0 warnings, 0 erros; 29,60 s |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | **1.900 total, 1.900 succeeded**, 0 failed, 0 skipped; 32 s 262 ms |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | `Build succeeded.` — 0 warnings, 0 erros; 46,59 s |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | **1.900 total, 1.900 succeeded**, 0 failed, 0 skipped; 31 s 722 ms |
| `--validate-content src/CCChaos.Game` (Release) | 0 erros, 0 avisos |
| Smoke Release isolado `--frames 180` | rc=0; `237 updates, 180 frames`; descarte 0/0/0; iluminação 0; save temporário sem `save.json` criado |

Os logs são `/tmp/opencode/autorun-build-{debug,release}.log`,
`autorun-test-{debug,release}.log`, `autorun-validate-content.log` e
`autorun-smoke-release.log` (não rastreados). O detalhe de runtime está em
`PHASE32_RUNTIME_VALIDATION.md` e os novos testes em `PHASE32_TEST_MATRIX.md`.

## Atualização após HUD vertical, hover e colapso (28/12/2026)

A linha de base inicial (1.895/1.895) e o snapshot pós-Auto Run (1.900/1.900)
permanecem históricos. As entregas seguintes registraram:

| Entrega | Testes Debug/Release | Depois dos testes | Logs |
|---|---|---|---|
| HUD vertical de estamina/vida | **1.901/1.901**, 0 falhas/0 skips | `--validate-content` 0/0; smoke Release isolado rc=0 (`243 updates, 180 frames`, descarte 0/0/0); captura isolada de 12 PNGs | `/tmp/opencode/stamina-*.log` |
| Leitura ao pairar sobre as barras | **1.907/1.907**, 0 falhas/0 skips | `--validate-content` 0/0; smoke Release isolado rc=0 (`192 updates, 180 frames`, descarte 0/0/0, save temporário ausente) | `/tmp/opencode/hover-*.log` |
| Colapso obrigatório sob `--dev-tools` | **1.911/1.911**, 0 falhas/0 skips (Debug 48 s 249 ms; Release 26 s 990 ms) | `--validate-content` 0/0; smoke Release isolado rc=0 (`229 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente) | `/tmp/opencode/collapse-*.log` |
| Repetição contínua ao segurar UseTool | **1.916/1.916**, 0 falhas/0 skips (Debug 30 s 046 ms; Release 30 s 331 ms) | `--validate-content` 0/0; smoke Release isolado rc=0 (`214 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente) | `/tmp/opencode/hold-*.log` |
| Janela de dicas só sob preferência | **1.917/1.917**, 0 falhas/0 skips (Debug 34 s 936 ms; Release 28 s 250 ms) | `--validate-content` 0/0; smoke Release isolado rc=0 (`200 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente) | `/tmp/opencode/hint-*.log` |
| Hotbar dinâmica, Travar barra de ferramentas e HUD superior | **1.930/1.930**, 0 falhas/0 skips (Debug 39,01 s; Release 28,83 s; builds Debug 14,26 s / Release 11,96 s, 0/0) | `--validate-content` 0/0; smokes Release isolados rc=0 (`337` e `230` updates, 180 frames, descarte 0/0/0, iluminação 0, saves temporários isolados) | `/tmp/opencode/smoke-32-11.log`, `/tmp/opencode/smoke-32-11b.log` |
| Saída automática por contato de casa e estufa | **1.930/1.930**, 0 falhas/0 skips (Debug 33,191 s; Release 28,187 s; builds Debug 27,64 s / Release 20,47 s, 0/0) | `--validate-content` 0/0; smoke Release isolado rc=0 (`1401 updates, 180 frames`, descarte 0/0/0, iluminação 0) | `/tmp/opencode/exit-door-*.log` |

Os builds Debug/Release de cada entrega encerraram com 0 warnings/0 erros. O detalhe
por entrega está em `PHASE32_TEST_MATRIX.md` e `PHASE32_RUNTIME_VALIDATION.md`.
| Casa compacta 12×11, arte provisória e revisão `phase32-1` | **1.935/1.935**, 0 falhas/0 skips (Debug 46,25 s; Release 27,738 s; builds Debug 39,11 s / Release 14,37 s, 0/0) | `--validate-content` 0/0; smoke Release isolado rc=0 (`426 updates, 180 frames`, descarte 0/0/0, iluminação 0) | `/tmp/opencode/farmhouse-*.log` |
| Cartão superior do HUD com arte provisória original | **1.940/1.940**, 0 falhas/0 skips (Debug 44 s 744 ms; Release 25 s 367 ms; builds Debug 13,97 s / Release 21,55 s, 0/0) | `--validate-content` 0/0; captura Release isolada rc=0 (12 PNGs); smoke Release isolado rc=0 (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0) | `/tmp/opencode/hud-*.log` |
