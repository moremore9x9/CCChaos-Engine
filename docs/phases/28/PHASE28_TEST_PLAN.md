# Fase 28 — Plano de testes

Data: 17/12/2026. HEAD: `7136316`. A Fase 28 permanece **aberta e não aceita**; a
Fase 29 não foi iniciada. Este plano cobre o núcleo da Fase 28 já implementado
(qualidade, fertilizantes, aspersores, árvores frutíferas, estufa, sazonalidade, save e
conteúdo), o ajuste de teste anterior: baú da Fase 28 em frente à casa, semente de
itens em jogo novo e portas da casa com `requiresInteraction`, e as correções deste
lote: plantio de árvores frutíferas (gate, solo não arado, 3×3, estufa), clique direito
acumulativo no baú/inventário e crash de override/avanço de dia na devtools.

O objetivo é separar o que cada camada de teste realmente prova. Testes puros e
headless não provam runtime gráfico, input físico, aparência nem aceite estético;
smoke e perfil não substituem inspeção manual nem benchmark.

## 1. Evidência já observada neste lote

| Camada | Status | Evidência |
|---|---|---|
| Build Debug | PASS | `CCChaos.sln` com 0 avisos / 0 erros |
| Testes Debug | PASS | **1.424/1.424**, 0 falhas, 0 skips (inclui 4 regressões de `DeveloperDateOverrideTests`) |
| Build Release | PASS | `CCChaos.sln` com 0 avisos / 0 erros |
| Testes Release | PASS | **1.424/1.424**, 0 falhas, 0 skips |
| Conteúdo | PASS | `--validate-content` Release: 0 erros, 0 avisos |
| Smoke gráfico isolado | PASS | 180 frames, exit 0, `214 updates / 180 frames`, descarte limpo (cenas/texturas/entidades 0/0/0), `drawAllocated=0` no trecho estável; save em `/tmp/opencode/fix-smoke` |
| Clique X11 real pós-correção da devtools | NOT VERIFIED | tentativas no mutter/Wayland não entregaram o clique ao painel; handler equivalente e transação diária exercitados programaticamente sem exceção |
| Sandbox `--dev-tools` | NOT VERIFIED | não executado neste ajuste; roteiro abaixo |
| Inspeção manual de input/UI | NOT VERIFIED | não executada pelo agente; roteiro abaixo |
| Arte final / estética | BLOCKED_OWNER_ASSET | PNGs provisórios preservados; aprovação é do proprietário |
| Perfil de 1.800 frames | PARTIAL | execução anterior pós-integração terminou com exit 0 e descarte limpo, mas sofreu throttling (~1 FPS em três cenários); não foi reexecutado após o ajuste de baú/portas e não é benchmark de 60 FPS |
| Benchmark de escala | NOT VERIFIED | sem milhares de aspersores/árvores |

Nomes de status usados neste plano e no relatório: `PASS`, `PARTIAL`,
`NOT VERIFIED`, `BLOCKED_OWNER_ASSET`, `FAIL`.

## 2. Camadas e comandos

Usar o SDK em `~/.local/share/ccchaos/dotnet` e sempre um save temporário isolado em
`/tmp/opencode`. Nunca usar save pessoal nem executar provas gráficas concorrentes na
máquina histórica.

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"

dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --frames 180 --save-directory "$(mktemp -d /tmp/opencode/f28-smoke.XXXXXX)"
```

### 2.1 Domínio puro, conteúdo e integração headless

A suíte atual não instancia `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`.
Portanto, o comportamento de cena é coberto por classes puras extraídas do Game
(`TransitionInteraction`, `Phase28TestChest`, `MapAssets`), por integração de domínio e
save, e complementado por smoke/manual.

| Sistema | Testes representativos | O que deve provar |
|---|---|---|
| Qualidade de colheita | `CropQualityPolicyTests`, `CropQualityInventoryTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests` | ordem/fórmula do roll, RNG determinístico por área/tile/dia/fase, qualidade na identidade do slot, não fusão de qualidades, save/baú/hotbar |
| Nove fertilizantes | `FertilizerDomainTests`, `FarmingDomainTests`, `FarmingIntegrationTests`, `SeasonalCropTests` | catálogo, um por tile, janelas, Speed-Gro por fase efetiva, retenção 33/66/100%, consumo/rejeição, remoção sazonal |
| Três aspersores | `SprinklerDomainTests`, `DayTransitionTransactionTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests` | raios 4/8/24 sem centro, irrigação diária idempotente após `PrepareFarming` e antes da chuva, colocação/remoção contextual, persistência em `WorldState` |
| Árvores frutíferas | `FruitTreeDomainTests`, `FruitTreeCollectionDomainTests`, `FruitTreePlantingTests`, `FarmingIntegrationTests`, `FarmingPersistenceTests`, `SeasonalCropTests` | 8 espécies, 16 itens, 3×3, estágios/produção/qualidade, coleta, machado em estágio 1 devolve só muda, save global e `LastAdvancedDay` idempotente, 18 posições periféricas na estufa; plantio real em solo não arado/estufa e gate `UseTool` |
| Estufa | `GreenhouseDomainTests`, `GreenhouseMapTests`, `SaveCompatibilityIntegrationTests`, `ContentStructureTests` | 120 tiles 12×10, regras protegidas, mapa 20×16, portal bidirecional, gate `Unrestored/Restored`, novos jogos vs. `FromLegacySave`, sandbox declarado, conservação de cultura/fertilizante |
| Sazonalidade e picareta | `SeasonalCropTests`, `FarmingDomainTests` | morte externa (`IsDead=true`), remoção de fertilizante, sobrevivência de madura em estação permitida, picareta remove planta morta/reseta solo vazio, estufa preserva |
| Save e migração | `DemoSaveDataTests`, `DemoSaveValidationTests`, `SaveMigrationTests`, `SaveCompatibilityIntegrationTests`, `FarmingPersistenceTests`, `ChestTests`, `PlayerMenuTests` | round-trip de qualidade/fertilizante/estufa/árvores/baú, saves legados válidos, rejeição de candidato inválido, baú de 36 slots, cursor transacional e acúmulo de clique direito até `MaxStack` |
| Conteúdo, atlas e mapas | `FarmingContentTests`, `ContentStructureTests`, `ContentValidatorTests`, `ContentValidationCommandTests`, `FarmMapTests`, `GreenhouseMapTests` | 40 itens e ícones, atlas provisórios 128×64/128×384, manifesto, mapas/Farmland, links recíprocos, spawns, colisão, `requiresInteraction` |
| Ajuste baú/portas | `ChestTests`, `TransitionInteractionTests`, `FarmMapTests`, `ContentStructureTests`, `BedInteractionTests` | baú externo em `(84,12)` sólido e ausente da casa, IDs preservados, 28 itens semeados cabendo em 36 slots, semente não reaplicada em save legado/restaurado, portas `toFarmhouse`/`toFarm` exigem interação, hitbox da fazenda 32×16 na linha 12, portais da estufa continuam automáticos, cama continua interativa |

Critérios de sucesso: 0 falhas, 0 skips, builds sem avisos e `--validate-content` com 0
erros/0 avisos. Um teste de domínio não prova que o binding físico `X`/clique direito
ou o desenho da porta funcionam; isso pertence ao roteiro manual.

### 2.2 Smoke gráfico isolado

Executar o comando `--frames 180` com diretório temporário novo. Critérios:

- exit code 0 e encerramento normal;
- nenhuma exceção de carregamento de mapa, prop, baú ou texto;
- recursos de cena após descarte: cenas/texturas/entidades 0/0/0 e iluminação 0;
- sem regressão de alocação no draw no trecho estável (`drawAllocated=0`);
- registrar contagens de updates/frames e o diretório do save.

O smoke carrega a Fazenda (novo jogo) e valida a inicialização do mapa/baú, mas não
abre o baú, não anda até a porta e não testa input físico.

### 2.3 Sandbox `--dev-tools`

Usar `./play --release --save-directory "$(mktemp -d /tmp/opencode/f28-sandbox.XXXXXX)"`
(ou `--dev-tools` em execução direta) e conferir:

1. `I` abre o painel apenas em sessão elegível; enquanto aberto, câmera/simulação não
   avançam por update normal e o foco modal é preservado.
2. A página Fazenda concede os três aspersores (`sprinklerBasic/Quality/Iridium`) e
   mantém preview/override/simulado claramente separados; fechar limpa preview.
3. `Desbloquear estufa (sandbox)` muda `Unrestored→Restored`, grava somente no save de
   teste selecionado e libera o portal; reabrir o save preserva o estado.
4. Ações temporais explícitas (avançar dia/estação quando disponíveis) chamam os
   serviços canônicos e preservam fertilizantes/aspersores/árvores/estufa. Na página
   Tempo, `Data +1 dia · override` deve atualizar a data sem fechar o jogo, rejeitar
   alvo inválido com status de erro e preservar o estado; `Avançar 1 dia` deve concluir
   a transação canônica, gravar o save sandbox e manter snapshot/rewind coerentes.
   Confirmar também o caminho de clique real após a correção no ambiente gráfico
   (o agente não conseguiu reproduzi-lo com foco/mouse confiáveis no mutter/Wayland).
5. Fertilizantes e mudas não têm grant sandbox: para o roteiro manual, usar o baú da
   Fase 28 em frente à casa (semente de jogo novo), ciente de que é conteúdo de teste,
   não aquisição de gameplay.

### 2.4 Checklist manual de runtime e input (ajuste baú/portas)

Executar em save novo e isolado:

```sh
./play --release --save-directory "$(mktemp -d /tmp/opencode/f28-manual.XXXXXX)"
```

**A. Baú em frente à casa**

- [ ] Em jogo novo, o baú aparece do lado de fora, à direita da porta, no tile `(84,12)`
      da Fazenda (pixel `1344,192`), encostado à fachada; o jogador não o atravessa.
- [ ] A casa não contém mais o baú no canto superior direito (`(22,4)` livre).
- [ ] `CheckAction` (X ou clique direito) no baú abre o modal; o cursor/transferência
      movem pilhas sem duplicar/perder itens. Com cursor vazio, cada clique direito num
      slot do baú **ou do inventário** retira 1 item e acumula no cursor; cliques
      seguintes do mesmo item/qualidade somam +1 até `MaxStack`; item diferente, slot
      vazio ou cursor cheio não fazem nada; clique esquerdo completa troca/merge.
- [ ] O baú contém exatamente 28 pilhas: 9 fertilizantes ×15 (slots 0–8), 3 aspersores
      ×3 (9–11), 8 mudas ×5 (12–19) e 8 frutas ×5 (20–27); slots 28–35 vazios.
- [ ] Retirar/devolver itens, fechar com cursor vazio e com item no cursor, salvar com
      F5, carregar com F9 e reabrir o processo preserva o conteúdo exato.
- [ ] Um save antigo (ou restaurado) não recebe a semente por cima do conteúdo salvo.

**B. Portas da casa (hitbox e interação)**

- [ ] Caminhar até a porta externa (colunas 82–83, linha 12) **não** entra
      automaticamente nem parando sobre o vão; a hitbox cobre apenas a linha 12, não as
      duas linhas anteriores (`32×32`→`32×16`).
- [ ] Parado um tile abaixo (linha 13) olhando para cima e pressionando X/clique direito
      no vão da porta entra na casa; clicar em parede/baú vizinho não teleporta.
- [ ] De dentro, caminhar sobre o vão de saída (linha 20, colunas 15–16) **não** sai
      automaticamente; X/clique direito no vão (ou olhando para ele) sai para
      `HouseDoor` (tile `82,15`) sem reentrar nem ativar a porta de novo).
- [ ] A cama continua usando `CheckAction`, a placa e NPCs continuam com prioridade
      própria, e abrir o baú não dispara troca de área.
- [ ] O portal da estufa continua **automático** por contato, bloqueado com aviso
      enquanto `Unrestored` e liberado após restauração/sandbox. `F3` continua sendo
      troca diagnóstica (sabidamente ignora o gate; achado não corrigido).

**C. Sistemas da Fase 28 com os itens do baú**

- [ ] Aplicar cada família de fertilizante com `UseTool` no solo/cultura; conferir
      rejeição sem consumo, efeito de Speed-Gro e retenção na virada do dia.
- [ ] Colocar os três aspersores com `UseTool` e retirá-los pelo fluxo contextual;
      conferir irrigação da manhã seguinte e idempotência após salvar/carregar.
- [ ] Plantar uma muda em solo **não arado** da fazenda (3×3 livre, inclusive no tile
      adjacente ao jogador), conferir que solo arado é rejeitado e que exatamente 1 muda
      é consumida; avançar dias, colher fruta por `CheckAction`, remover muda estágio 1
      com machado (devolve só muda) e estágio posterior (madeira + muda).
- [ ] Na estufa, plantar nas 18 posições periféricas, confirmar que o centro é rejeitado
      e que a cultura/fertilizante permanecem na virada de estação.
- [ ] Fora da estufa, virar para estação não permitida: planta viva fica morta, fertilizante
      sai, picareta remove a planta morta; planta madura sobrevive se a próxima estação
      for permitida.
- [ ] Colher cultivo e confirmar qualidade (Normal/Prata/Ouro/Irídio) no inventário,
      hotbar, baú, tooltip e save.
- [ ] Conferir locks de UI: diálogo/baú/menu bloqueiam ações; sem click-through; barreira
      de liberação respeitada; dicas de interação atualizadas mencionam a porta.

### 2.5 Checklist visual e aceite do proprietário

Capturar evidências em diretório temporário (não sobrescrever PNGs de referência nem
editar os atlas existentes):

- [ ] Baú externo em frente à casa e sua colisão visual com a fachada.
- [ ] Porta externa/interna: posição visual do vão coincide com a hitbox de interação.
- [ ] Ícones provisórios `Phase28Icons.png` (28 itens + 3 aspersores + planta morta) no
      inventário/hotbar/baú.
- [ ] `FruitTrees.png` nos quatro estágios das oito espécies e fruto maduro coletável.
- [ ] Aspersores colocados, irrigação visível no solo e planta morta na virada sazonal.
- [ ] Estufa restaurada (borda, interior, portal) e estado bloqueado antes da restauração.
- [ ] Apreciação estética/legibilidade e aprovação final: **BLOCKED_OWNER_ASSET** até
      arte autoral do proprietário; este plano não altera PNGs nem gera arte.

## 3. Critérios de evidência e encerramento

1. **Automatizado:** registrar contagem total Debug/Release, 0 falhas/skips, 0 avisos e
   `--validate-content` 0/0. Qualquer falha é `FAIL` até correção; baseline não pode
   esconder falha preexistente.
2. **Runtime:** smoke isolado com exit 0 e descarte limpo; save/round-trip confirmado por
   teste e por checklist manual; nenhum uso de save pessoal.
3. **Manual/input:** itens A e B do roteiro precisam de evidência do proprietário
   (observação registrada e, se possível, log/captura) para sair de `NOT VERIFIED`.
4. **Visual:** arte final e aceite estético são do proprietário; até lá os itens
   provisórios ficam `BLOCKED_OWNER_ASSET`.
5. **Performance:** perfil de 1.800 frames e benchmark de escala só podem ser
   declarados `PASS` com execução sem throttling e critério de frame time documentado;
   o resultado anterior permanece evidência funcional `PARTIAL`.
6. **Fora do critério de aceite da Fase 28:** Fase 29 (economia/lojas), restauração
   narrativa completa da F42, Speed-Gro contra calendários nomeados sem conteúdo
   correspondente e divergência Wiki sobre árvores no centro da estufa (`NOT VERIFIED`).

## 4. Lacunas conhecidas que este plano não fecha

- `F3`/troca diagnóstica ignora o gate `Unrestored` da estufa.
- Plantio de cultura em `DemoScene` não chama `GreenhouseRules.CanPlantCrop`.
- Sem loja/crafting/grant sandbox para fertilizantes e mudas; a semente do baú é
  exclusivamente para teste manual desta fase.
- Ponto de água da estufa é apenas marcador visual; recarga do regador não integrada.
- Restauração narrativa completa da F42, arte autoral final, inspeção visual manual e
  benchmark de escala continuam pendentes.
- Os 18 slots periféricos da estufa têm espaçamento 2 e vizinhos compartilham linha/coluna
  do 3×3 sob a regra atual de não sobreposição; decidir com o proprietário se o layout ou
  a regra da estufa deve mudar.
