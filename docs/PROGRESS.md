# Progresso

## Fase 8 implementada — aguardando aceite manual

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou a Fase 7 e autorizou continuar. Aceite registrado em `0172421`, tag `phase-7`. A Fase 8 possui implementação/verificação automática em checkpoint; **a audição e o comportamento percebido ainda precisam de confirmação do proprietário**. Não criar tag phase-8 nem iniciar a Fase 9 antes disso.

## Histórico e ambiente

- Fases aceitas: phase-0 `ec69179`, phase-1 `9fa0db9`, phase-2 `a238c01`, phase-3 `e2abbe4`, phase-4 `7b4b39f`, phase-5 `2540f50`, phase-6 `51866a6`, phase-7 `0172421`. Implementação do diálogo em `5fac1e7`; evidências anteriores preservadas no histórico. F2 integer/fit coincide em 960×540; 803×487 permite ver a diferença.
- SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`, fixado em global.json. Builds/testes desta sessão usaram exports abaixo. SDK do sistema 10.0.111/runtime 10.0.11 permanece incompatível com glibc 2.43; detalhes em ARCHITECTURE.md.
- Referência: Manjaro/i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, OpenGL 4.2/Mesa 26.1.1; Wayland com janela X11/XWayland. MonoGame 3.8.6/xUnit v3 4.0.2 mantidos. Nenhuma dependência nova, shader ou ferramenta instalada na Fase 8.
- VS Code Microsoft nativo ao lado do Flatpak conforme aprovação. Sem remote/provedor CI. Windows, Android, debug interativo e editor Tiled continuam sem execução validada pelo agente.
- PipeWire: saída padrão observada **muda e com volume 0%**, preservada. O dispositivo nativo aceitou reprodução; isso não comprova som ouvido. O proprietário deve ajustar o mixer do desktop se necessário para a conferência auditiva.

## Implementado na Fase 8

- `Audio/AudioChannel` possui uma SoundEffectInstance, emprestando SoundEffect. Loop configurado antes de play; reinício explícito, pause/resume/stop e volume finito 0–1. Dispose idempotente e rejeição de uso após descarte; clip permanece com Content/chamador.
- `DemoAudio` possui dois canais de sessão, com música original de oito segundos em loop e efeito original de 0,18 s ao abrir conversa. PCM mono 16 bits/22050 Hz pelo WavImporter/SoundEffectProcessor no MGCB existente. Game.Content é o único dono dos clips; canais são descartados antes dele. Sem MediaPlayer global, streaming, mixer próprio, pooling ou sobreposição de efeitos.
- F6/F7 alteram música/efeitos em 10 pontos percentuais, voltando a zero após 100%; F8 mute. Volumes iniciais 10%/35%, configuráveis. Legenda cacheada, strings em settings.json. Primeiro play acontece após restaurar volumes/mute do slot, sem pulso inicial com ajustes padrão. Música pausa ao perder foco, efeito para; recuperação retoma música. Falta de dispositivo gera modo silencioso/aviso; falhas de asset não são ocultadas.
- `Persistence/IStorageLocation` é a seam de diretório absoluto. `DesktopStorageLocation` no jogo resolve LocalApplicationData/CCChaos/Demo; --save-directory exige override absoluto. Engine não escolhe path de plataforma; Android poderá fornecer seu diretório próprio sem implementação antecipada.
- `JsonSaveStore<T>` com envelope UTF-8 camelCase version/data, schema estrito/sem duplicatas, versão conferida antes do payload e limite padrão 1 MiB. Load não altera arquivos/cria diretórios; retorna Loaded/Missing/Invalid/UnsupportedVersion/IoError. Save usa temporário CreateNew no mesmo diretório, Flush(true), fechamento e File.Move(overwrite:true). Falha anterior à publicação preserva slot; limpeza só do temporário adquirido. Sem backup, coordenação de escritores, migração inventada ou limpeza de órfãos.
- `DemoSaveData` versão 1 guarda somente área ativa, jogador id/x/y, NPCs entity/interactionCount e ajustes de áudio. Validação completa de área, conjunto/IDs únicos, posição livre na grade, jogador fora de portal, contador não negativo e volumes antes de aplicar. Contador satura em Int32.MaxValue para continuar interagindo mesmo no limite.
- F5 salva explicitamente, F9 carrega, startup tenta carregar; sair não grava. F5/F9 passam pelo foco/barreira do diálogo. Load válido precede Tab/portal, prepara snapshot antes de Enter e pula primeiro Update para não mover imediatamente por teclas mantidas. Câmera acompanha posição restaurada. Saves inválidos/incompatíveis permanecem intactos até eventual F5 explícito. Falha mantém sessão atual; startup usa padrão. F9 mantido desde startup não cria dois pedidos de cena.
- D020/D021 preservadas: Tab/portais reiniciam áreas visitadas; não há persistência de todas as áreas. Animação, orientação, patrulha, conversa/foco e timers são transitórios. Scene-cycles ignora slot e não salva/carrega. D025–D027 registram novas decisões/premissas. Sem quebra de API existente da engine.

## Verificações reais

- Builds Debug/Release: **zero warnings e erros**, TreatWarningsAsErrors mantido. Pipeline compilou ambos os WAV e a aplicação carregou os XNB.
- xUnit Debug/Release: **164 testes passaram**, zero falhas/skips. Os 19 novos casos cobrem ausência sem criar diretórios, round-trip/substituição/UTF-8/EntityState, schema antigo/futuro reconhecido antes do payload, truncamento/nulos/campos ausentes/duplicados/desconhecidos/estado inválido, limites de tamanho, erro de serialização preservando bytes, falha de publicação/diretório e proteção de paths. Diretórios temporários exclusivos; nenhum teste instancia Game/device/SpriteBatch ou áudio nativo.
- Smoke Debug inicial --frames 180: saída 0, 194 updates/180 draws. Smoke final Release: saída 0, **187 updates/180 draws**, contadores 1/1/2 e 0/0/0 no descarte. Após aquecimento, amostras **0/0 bytes em update/draw**, 59,6–59,8 FPS e 59,6–60,6 UPS; última 59,8/59,8. Logs `/tmp/ccchaos-phase8-smoke.log` e `/tmp/ccchaos-phase8-final-smoke.log`. Sem alegação de ganho ou perfil representativo.
- Prova nativa temporária `/tmp/ccchaos-phase8-probe`, compilando os mesmos fontes do jogo com input controlado e storage isolado. Modo write completou 180 polls/saída 0: Tab para room, interação/contador, bloqueio F5/F9 no modal, volumes/mute, movimento, F5, alterações e F9 com snapshot exato, corrupção de JSON seguida de F9 preservando referência da cena/ajustes/bytes. Ao final repôs somente o slot válido da prova para o próximo processo. Log `/tmp/ccchaos-phase8-write.log`.
- Outro processo, modo read: **snapshot exato** da área room, jogador (240,222.99985), NPC room.greeter (272,208), contador 1 e áudio 20%/45%/mudo; 180 polls/saída 0. Readheld repetiu com F9 mantido desde antes da primeira ativação, sem pedido de cena sobreposto. Logs `/tmp/ccchaos-phase8-{read,readheld}.log`.
- Prova com contador salvo Int32.MaxValue abriu conversa, manteve contador saturado e salvou novamente; 180 polls/saída 0. Log `/tmp/ccchaos-phase8-counter.log`.
- Provas de áudio nativo: efeito em loop ainda Playing após 400 ms (clip 180 ms); play/pause/resume/stop, volume zero e rejeição de NaN/infinito/-1/2, Dispose repetido, erro após Dispose e clip emprestado preservado. Perda/retorno de foco conferiu música Paused/Playing e efeito Stopped. A prova final também conferiu canais e clips descartados após Game.Dispose, e canais Stopped com ajustes salvos aplicados antes do primeiro play. Log `/tmp/ccchaos-phase8-disposal.log`. Dispositivo disponível, sem capturar áudio nem alterar mixer. Os sleeps/observações da prova ficam fora da produção e invalidam suas amostras como benchmark.
- Legenda medida com SpriteFont real: 257×12 dentro da largura disponível. Captura `/tmp/ccchaos-phase8-ui.png` inspecionada: texto/acentos/volumes/mute/notificação dentro do painel, mundo e letterboxing preservados. Apenas janela identificada da prova foi capturada.
- Sete cópias isoladas com JSON truncado, versões 0/2, área desconhecida, jogador fora do mapa, volume >1 e NPC nulo: **todos saída 0**, diagnósticos específicos e `cmp` confirmou arquivos inalterados. Logs `/tmp/ccchaos-phase8-error-*.log`. Unit tests também cobrem erro de I/O/escrita e limites. Nenhum save real do usuário alterado.
- Dispositivo deliberadamente indisponível apenas no processo (`ALSOFT_DRIVERS=ccchaos_unavailable`): aviso/mode silencioso, 34 updates/30 draws, saída 0 e recursos de cena 0/0/0; log `/tmp/ccchaos-phase8-no-audio.log`.
- Regressão Release --scene-cycles 1000: saída 0, **1065 updates/1053 draws**, 64 trocas de aquecimento e 1000 medidas; cenas/texturas/entidades 1/1/2 em todos checkpoints e 0/0/0 ao descartar. Log `/tmp/ccchaos-phase8-cycles.log`.

| Trocas medidas | Heap gerenciado (bytes) | RSS (bytes) | Cenas/texturas/entidades |
|---|---|---|---|
| 0 | 2454248 | 187289600 | 1/1/2 |
| 250 | 2483640 | 188760064 | 1/1/2 |
| 500 | 2487752 | 186888192 | 1/1/2 |
| 750 | 2487752 | 187785216 | 1/1/2 |
| 1000 | 2487752 | 188149760 | 1/1/2 |

Heap variou 33504 bytes e ficou igual nos três últimos checkpoints. Não atribuir essa variação a uma causa não medida nem tratar RSS como memória de GPU. Canais/clips permanecem de sessão; as coletas/trocas forçadas alteram timing e alocam. Não há promessa de zero alocações ao salvar/carregar/trocar área/mudar volume. Atomicidade pressupõe um escritor no filesystem local, sem garantia de durabilidade contra falta de energia. Windows/Android ainda não executados.

Uma execução adicional com duas provas gráficas simultâneas registrou bloqueio inicial em Draw de aproximadamente 17,7 s, recuperação de UPS e depois amostras 0/0 bytes próximas de 60 FPS; terminou com código 0 (242 updates/180 draws). Log `/tmp/ccchaos-phase8-concurrent-smoke.log`. A causa não foi isolada; não extrapolar para desempenho normal. Smoke final repetido isoladamente. Se ocorrer no uso normal, investigar na Fase 9 antes de otimizar/trocar timing.

## Conferência manual pendente

Na raiz, no mesmo terminal:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

1. Conferir música em loop e efeito ao conversar. F6/F7 mudam níveis; F8 silencia/retoma. Trocar foco pausa/retoma música. Ajustar o volume/mute do desktop se a saída ainda estiver muda/0%; conferir junção do loop e volume confortável.
2. Visitar outra área, conversar/mover-se, escolher volumes/mute e pressionar F5. Alterar posição/ajustes; F9 deve restaurar. Fechar sem outro F5 e reabrir: mesmo estado salvo. O slot cobre só a área salva, sem guardar todas as visitas.
3. F5/F9 durante conversa não afetam sessão; soltar teclas ao fechar mantém a barreira. Conferir mensagens/painel/acentos e regressão visual de F2/F3/F4, resize, portais, colisão e animação. Arquivos corrompidos e versões incompatíveis já foram exercitados em cópias isoladas.

Para conferir sem usar o slot padrão: `dotnet run --project src/CCChaos.Game -- --save-directory /tmp/ccchaos-manual-save`. Não apagar/editar saves reais para executar a checklist.

## Próximo passo

Aguardar o aceite manual da Fase 8. Depois registrar confirmação, commit/tag phase-8 e, somente com autorização de continuar, iniciar Fase 9 (perfil representativo, release/publish Linux/Windows e plano Android). Não iniciar essa fase neste turno.
