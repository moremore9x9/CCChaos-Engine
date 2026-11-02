# Progresso

## Fase 6 implementada — entidades e interação; aceite visual pendente

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou a Fase 5 e autorizou continuar. Aceite registrado em `2540f50`, tag `phase-5`. Fase 6 implementada e verificada automaticamente; não iniciar a Fase 7 sem confirmação visual e nova autorização.

## Histórico e ambiente

- Fases concluídas: `phase-0` em `ec69179`, `phase-1` em `9fa0db9`, `phase-2` em `a238c01`, `phase-3` em `e2abbe4`, `phase-4` em `7b4b39f`, `phase-5` em `2540f50`. F2 integer/fit coincide em 960×540; testar 803×487 para ver diferença.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em global.json, executado nos builds desta sessão. `/usr/bin/dotnet` Manjaro 10.0.111 foi preservado; a incompatibilidade glibc e o levantamento da máquina em 01/11 estão em ARCHITECTURE.md. Usar exports em cada terminal novo.
- Máquina de referência registrada: Manjaro, i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2 acelerado, Mesa 26.1.1. Wayland com janela acessível por X11/XWayland. MonoGame 3.8.6, xUnit v3 4.0.2; nenhuma versão de dependência alterada.
- VS Code Microsoft nativo 1.144.0/C# ao lado do Flatpak, conforme aprovação anterior. Debug interativo, Windows, Android e editor Tiled sem validação pelo agente. Sem remote/provedor de CI configurado.

## Implementado na Fase 6

- `Entities/Entity`: ID imutável, posição finita e tamanho positivo de definição; composição, sem herança/recursos/callbacks de jogo. `EntityState` captura Id/X/Y e restaura pela mesma identidade sem alterar tamanho/registro. Snapshot imutável, JSON amigável e sem dependência do runtime gráfico.
- `EntityCollection`: registro ativo com ID ordinal único, ordem de inserção, busca/remoção e Clear. Uma instância pertence a uma coleção; falhas de Add não transferem registro. Remove/Clear desativa, sem descartar recursos externos. `InteractionQuery` escolhe por distância entre bordas de AABBs, limite inclusivo e desempate ordinal; ignora ator, inativos e outras coleções.
- `DemoCharacter`: compõe entidade/animação, compartilha PlayerAssets e mantém o snap de draw. `DemoNpc`: patrulha horizontal curta, pausa por proximidade/resposta, orientação ao jogador por eixo predominante, chamada direta de interação e estado próprio com EntityState/contador. Temporizador, seleção, animação e assets ficam fora do snapshot e são reiniciados na restauração.
- Mapas recebem pontos npc com entityId, patrolDistance, patrolSpeed e responseText. IDs explícitos `courtyard.greeter`/`room.greeter`; player reservado, duplicatas entre áreas/corredores obstruídos rejeitados. Textos e bindings E/Enter vêm dos dados UTF-8. Não há asset novo ou mudança de licença.
- Cena registra/desativa entidades em Enter/Exit. Update segue jogador/NPCs na ordem dos dados; draw usa array separado por Y dos pés e ID, preservando camadas. E/Enter usa pressed; resposta no rodapé existente por 3 s, alcance 24 px. Câmera livre desabilita interação; jogador não é bloqueado pela mensagem.
- Contadores e scene-cycles incluem entidades ativas: 1 cena/1 textura própria/2 entidades na demo, 0/0/0 após descarte. Texturas/fontes pertencem a Game.Content; clips gerenciados são compartilhados por PlayerAssets. Colisão com tiles, portais, câmera, UI e controles anteriores preservados.
- Sem ECS, DI, event bus, pathfinding, entidade base para subclasses, nova dependência, shader, diálogo ou persistência automática entre áreas. Limites: NPC não bloqueia entidades; consulta não exige direção/linha de visão. Save/load continua na Fase 8 e diálogo/foco na Fase 7. Decisões D021/D022 documentadas.

## Verificações reais

- Builds Debug/Release com TreatWarningsAsErrors: zero warnings/erros.
- xUnit Debug/Release: **130 testes passaram**, sem falhas/skips. Os 17 casos novos cobrem identidade/posição/tamanho inválidos, snapshots JSON sem runtime, restauração por ID, ownership/rejeições, ordem/lista somente leitura, 10000 ciclos de registro/limpeza e interação (alcance exato/diagonal, zero, empate por ID, inativos/outro mundo e números grandes). Nenhum teste cria Game/GraphicsDevice/SpriteBatch.
- Smoke normal Debug `--frames 180`: saída 0, **213 updates/180 draws**, cenas/texturas/entidades 1/1/2 e 0/0/0 no descarte. Após aquecimento, amostras aproximadamente 60 FPS/UPS e **0/0 bytes em update/draw**, incluindo consulta, animação e sorting do draw. Log `/tmp/ccchaos-phase6-smoke.log`; não é validação representativa da Fase 9.
- Prova gráfica em `/tmp/ccchaos-phase6-probe`, compilando os mesmos fontes do jogo com fonte de input controlada: saída 0, **733 polls, três interações verificadas e dois portais**. Segurar Interact por 210 polls manteve contador 1 e permitiu expiração; soltar/pressionar incrementou para 2; fora do alcance não interagiu; patrulha moveu/alternou frames e interação ao retornar incrementou para 3. Snapshot camelCase restaurou posição/contador e descartou estado transitório. IDs mantidos na recriação, entidades antigas inativas, atlas reutilizado e descarte 0/0/0 com textura IsDisposed. Reflection somente no observador temporário; alocações dele não são perfil do jogo. Log `/tmp/ccchaos-phase6-probe.log`.
- Dados inválidos em cópia isolada: ID de NPC duplicado entre áreas, ID player reservado e patrulha sobre parede produziram diagnóstico com caminho e saída 1; logs `/tmp/ccchaos-phase6-duplicate-id.log`, `/tmp/ccchaos-phase6-reserved-id.log` e `/tmp/ccchaos-phase6-blocked-patrol.log`. Dados de produção preservados.
- Formatação, diff, UTF-8, quatro Markdown, links locais, JSON/TMJ/IDs, fronteira Engine/Game, restrições dos testes e licença da fonte conferidos. README da saída Release idêntico ao original.
- Captura `/tmp/ccchaos-phase6-response.png` inspecionada: dois personagens, realce, contagem 2 e resposta pt-BR legível no rodapé, com UI fixa e sem clipping no tamanho padrão. Conferência humana de movimento/feedback permanece pendente.
- Regressão Release `--scene-cycles 1000`: saída 0, **1083 updates/37 draws**, 64 trocas de aquecimento mais 1000 medidas. Contagens esperadas mantidas em todos os updates, 0/0/0 no fim. Log `/tmp/ccchaos-phase6-scene-cycles.log`. A execução concentrou updates e teve poucos draws; não é prova de 60 FPS durante troca forçada a cada update.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas/entidades |
|---|---|---|---|
| 0 | 2221952 | 148586496 | 1/1/2 |
| 250 | 2226816 | 147705856 | 1/1/2 |
| 500 | 2226816 | 147935232 | 1/1/2 |
| 750 | 2226816 | 147898368 | 1/1/2 |
| 1000 | 1744808 | 148705280 | 1/1/2 |

O heap caiu na última amostra; registrar os valores observados sem atribuir causa ou alegar otimização. Coletas completas desse modo alteram o timing. Contadores registram ativações, não todos os objetos gerenciados ou memória de GPU. O snapshot inclui somente dados; não é ainda um formato de save versionado. Reentrada da área reinicia posição/contador, conforme a política anterior.

## Conferência manual pendente

Na raiz, no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. No início, E/Enter deve acionar o NPC destacado à direita: resposta no rodapé, contorno dourado e término após três segundos. Segurar não repete; soltar/pressionar responde novamente.
2. Afaste-se para a esquerda para ver a patrulha. Interação de longe não produz resposta; aproxime-se para o NPC parar/olhar e voltar a responder. Use F3 para liberar a visão se necessário.
3. Conferir ordem por Y ao atravessar o NPC (sem colisão entre entidades), animação e câmera. F4 desabilita interação; F3 oculta diagnósticos e mantém o rodapé.
4. Repetir Tab/portais: nenhum NPC duplicado ou resposta da cena anterior. Esperado 1/1/2; teste colisão com tiles, F2/resize, minimizar/restaurar e fechamento.

## Próximo passo

Aguardar aceite visual da Fase 6; então registrar conclusão e tag `phase-6`. Somente depois de nova autorização iniciar a Fase 7 (UI e diálogo com foco de input). Nenhuma dependência nova ou quebra de API existente para aprovar.
