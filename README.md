<img width="100" height="100" alt="starCCChaosDrop" src="https://github.com/user-attachments/assets/8f9128fc-7a82-49b1-8093-01137efff274" />

**CCChaos Engine** é uma engine 2D especializada, escrita em C#/.NET 10 sobre MonoGame DesktopGL, e **CCChaos.Game**, a demo jogável que a exercita. O repositório contém os dois produtos em desenvolvimento conjunto — uma biblioteca de mecanismos reutilizáveis e um jogo DesktopGL com título, catálogo de partidas, fazenda, NPCs, combate simples e menu do jogador — além de **CCChaos.Engine.PortabilitySample** (“Lumen Drift”), amostra independente que prova a portabilidade da API pública da Engine sem referenciar o Game e sem ser um terceiro jogo de produção.

O projeto é inspirado funcionalmente em Stardew Valley, mas **não é afiliado, endossado ou patrocinado pela ConcernedApe ou pelo Stardew Valley**. O material original do projeto está disponível sob **The Unlicense** ([`LICENSE`](LICENSE)); a única fonte incorporada é DejaVu Sans, sob sua licença, e os demais componentes de terceiros mantêm seus próprios avisos ([`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)).

> **Estado (atualizado em 01/01/2027):** desenvolvimento ativo, sem promessa de estabilidade de API ou de jogo final. A versão atual é **0.3.2**, correspondente à **Fase 32 — Revisão estrutural e técnica abrangente**, aceita formalmente pelo proprietário em 31/12/2026 (commit `9cbd1d9`, tag anotada `phase-32`; `main` e tag enviados ao remoto `origin`), com pacotes locais em `artifacts/release/0.3.2/`.
>
> A **Fase 33 — Auditoria técnica, evolução da Engine e prova de reuso** foi executada em 31/12/2026 sobre `8aecbef` e **encerrada e aceita formalmente pelo proprietário em 01/01/2027**, com tag anotada **`phase-33`** (`main` e tag enviados ao remoto `origin`) — sem autorizar a Fase 34. Ela reúne a auditoria em `docs/phases/33/`, dois `EXTEND` compatíveis na Engine (`AreaWorldState.Enumerate()` sem boxing e escrita limitada durante a serialização em `JsonSaveStore<T>`), a remediação de `F32-002` (cache por revisão na forragem) e de `F33-004` (diagnósticos de textura), a amostra independente **Lumen Drift Portability Sample 1.0.0** em `src/CCChaos.Engine.PortabilitySample/` (somente Engine + MonoGame, mapas/save próprios e sem referência ao Game), a rotina autorada do Vizinho na Fazenda (viagem de ida e volta à casa e variante `winter:1`, 3 testes novos) e a adoção da **The Unlicense** ([`LICENSE`](LICENSE)). Evidência final do corte: builds Debug/Release 0/0, **2.086/2.086** testes em Debug e Release (47 novos da auditoria + 3 da rotina do Vizinho sobre 2.036), `--validate-content` 0/0 em Debug e Release, smoke do Game e `--profile 1800`/`--scene-cycles 2` rc=0, amostra isolada em duas execuções com save/load e PNG 768×448. O jogo continua com fazenda, economia/remessa, pesca, coleta em sete mapas ecológicos, HUD e menu em evolução; a arte final é exclusiva do proprietário, há assets provisórios e a revisão manual/visual/estética permanece `NOT VERIFIED`.
>
> Consulte [PROGRESS.md](docs/PROGRESS.md) para o histórico datado, [docs/README.md](docs/README.md) para o mapa documental e o [relatório da Fase 33](docs/phases/33/PHASE33_REPORT.md) para evidências e limites. O material original está sob The Unlicense (`LICENSE`); não há release público e as decisões operacionais pendentes estão em [GITHUB_READINESS.md](docs/operations/GITHUB_READINESS.md).

## O que existe hoje

### `CCChaos.Engine`

| Área | Capacidade |
|---|---|
| Ciclo de vida | `IScene`, `SceneManager`, transições e descarte de cena |
| Renderização | Rasterização na resolução do destino com `RenderTarget2D` único, `SpriteRenderer`, `Camera2D`, layout de apresentação, zoom do mundo 75–200%, escala de UI independente 75–150%, ordenação determinística por profundidade, luz 2D e fade de tela (`ScreenFade`) |
| Mapas e colisão | Leitor/renderizador do subset Tiled JSON adotado, `TileCollision` (AABB, movimento e linha de visão em grade), obstáculos dinâmicos, `WorldState`/`AreaWorldState` (`GetAll()` e `Enumerate()` sem boxing) e `TileGridQuery` (componentes de grade, profundidade/distância de borda, validação de colocação, alcançabilidade BFS a partir de origens e seleção determinística de candidatos com distância/exclusão/limite) |
| Entidades e navegação | `Entity`, coleções, consultas, caminho BFS determinístico e seguimento de waypoints |
| Entrada | Ações digitais, teclado/mouse, composição de fontes, barreira de gameplay modal e `HoldInputTracker<TAction>` (duração/pressed/held/released de ações contínuas) |
| Tempo e persistência | `SimulationClock`, agendador one-shot, `FixedStepTimeline` (timestep fixo com acumulador e round-trip), `SimulationPauseController<TDomain>` (pausa por domínios), `DeterministicRandom` (derivação/restauração de streams) e `JsonSaveStore<T>` versionado com escrita atômica e limite aplicado durante a serialização (`BoundedWriteStream`) |
| UI e áudio | Diálogo, quebra de texto, geometria/seleção de slots, posicionamento de tooltip, janela de rolagem e canais de áudio |
| Contêineres | `ItemStack`, `ItemContainer` de capacidade configurável, `ContainerTransfer`, `ContainerTransaction` transacional com `ExpectedRevision` e cursor de contêiner com acúmulo e `IContainerPolicy` opcional |
| Combate | Caixas, linha temporal de ataque, consulta de acertos, vida, impacto e recuo |

As regras de fazenda, inventário, calendário, agenda de NPCs, combate concreto e apresentação pertencem a `CCChaos.Game`. A Engine não referencia o jogo.

### `CCChaos.Game`

- Título com **Novo**, **Carregar** e **Sair**, idioma PT-BR/English e créditos.
- Catálogo local de até 96 perfis, mais um save legado, com criação, carregamento e arquivamento.
- Dez áreas: Fazenda (100×75), casa da fazenda (12×11, interior útil 10×7), Estufa (20×16, interior cultivável 12×10, com grama e moldura de piso/parede de madeira e bordas externas vazias, sem tiles de pedra) e **sete mapas ecológicos focados** ligados pelo hub **Prado Sazonal** (`ecologyMeadow`, 48×34): **Bosque das Árvores** (`ecologyGrove`, 44×32, árvores multi-espécie/musgo), **Viveiro Silvestre** (`ecologyNursery`, 40×30, plantio ecológico), **Bosque Sombrio** (`ecologyShaded`, 42×32, cogumelos/umidade), **Sebe dos Arbustos** (`ecologyBramble`, 44×30, arbustos sazonais), **Praia das Marés** (`ecologyBeach`, 48×34, costa/chuva/ilha inacessível) e **Clareira Âmbar** (`ecologyAmberGlade`, 40×30, evento `amberBloom`), com transições bidirecionais entre o prado e cada satélite; as portas externas de entrada da casa (`toFarmhouse`) e da estufa (`toGreenhouse`) exigem `CheckAction` (não entram por contato), enquanto as saídas internas `toFarm` da casa (linha 9, colunas 3–4) e da estufa (`(9..10,14)`) têm `requiresInteraction: false` e saem automaticamente ao pisar na região, com o mesmo fade out/fade in; a estufa fica a oeste da casa na Fazenda, separada por um campo aberto (`x36..42,y6..11`), como no mapa padrão de Stardew Valley, o **Prado Sazonal** é acessado indo até a borda sul da Fazenda pela trilha `x=60..61`, `y=59..74` (gatilho de contato `toEcologyMeadow` em `(60,74)`, `requiresInteraction: false`, com placa em `(59,73)` e retorno `fromEcologyMeadow` em `(60,72)`) e toda troca de área faz fade out/fade in via `ScreenFade` (`_areaFade`); o retorno do prado à Fazenda é pelo portal interativo `toFarm` em `(23,32)` do prado (o retorno dos satélites ao prado é pelo portal interativo `toMeadow` de cada mapa). Pátio, Sala e Arena foram retirados do fluxo e do conteúdo publicado.
- Fazenda original com casa no nordeste, bordas naturais de grama sem tiles de pedra, lago principal no sudoeste, segundo lago menor, cinco regiões agrícolas, **52 árvores** e **30 rochas** conversíveis, caminhos orgânicos, um vizinho comprador, um viajante da estrada com diálogo próprio e o comerciante itinerante na estrada da Fazenda.
- Dois cultivos, ferramentas, inventário real dinâmico de 12, 24 ou 36 posições conforme as expansões de mochila compradas (hotbar sempre nos 12 primeiros slots) com qualidade, baú persistente de **36 posições** em frente à casa (jogo novo recebe nele os 28 itens de teste da Fase 28), coleta de recompensas e save. As expansões **Mochila Grande** (`backpackLarge`, 2.000g) e **Mochila de Luxo** (`backpackDeluxe`, 10.000g, exige a Grande) são compradas no Armazém e ampliam a capacidade diretamente, sem ocupar slot; não podem ser vendidas, guardadas em baú/remessa nem carregadas no cursor e usam ícones provisórios originais vermelho/azul de `BackpackIcons.png` (32×16, 2×1 células 16×16, 2 cores/frames). Cada expansão já comprada desaparece da lista da loja.
- Agricultura avançada em integração: qualidade Normal/Prata/Ouro/Irídio, nove fertilizantes, três aspersores colocáveis, oito árvores frutíferas e estufa com clima protegido.
- Economia e comércio (Fase 29): preços estritos em `Content/Data/economy.json` (92 itens com a pesca da Fase 30, a coleta silvestre da Fase 31 e as duas expansões de mochila), carteira persistida com 500 de ouro iniciais, ledger limitado, ganhos vitalícios separados e trocas atômicas/idempotentes. `Content/Data/commerce.json` define o Armazém da Fazenda (`rack.farm`, 06–18h, fechado domingos, estoque diário e limites; vende as expansões de mochila `backpackLarge`/`backpackDeluxe` por 2.000g/10.000g, estoque 1, limite 1, com a de Luxo exigindo a Grande e cada expansão já comprada removida da lista), o Vizinho comprador (`farm.neighbor`, 06–20h) e o Comerciante Itinerante (`farm.itinerant`, NPC na Fazenda em `(48,18)`, 08–20h, sextas/domingos, três ofertas determinísticas persistidas, estoque 2, limite 1, preço 120–300%; a mesa `table.farmhouse` da casa ficou decorativa). O HUD mostra `{0}g` no topo direito (desde 28/12/2026 integrado ao cartão superior do HUD com data/estação/clima/horário); o inventário mostra fazenda, saldo e data no canto inferior direito, sem textos de Remessa/Ganhos. O modal de lojas (desde 29/12/2026 no layout do Stardew Valley, refinado para painel compacto sem abas) não tem aba nem legenda inferior: o painel de ofertas fica compacto logo acima do inventário, com até 4 linhas visíveis (2–4 conforme o viewport e as linhas do inventário; 3 linhas em 320×180 com 36 slots), cada uma com sprite à esquerda, nome e preço unitário, barra de rolagem lateral (setas, trilho e polegar arrastável; só aparece com overflow) e roda do mouse, sem botões Próxima/Anterior nem controles `Comprar`/`- quantidade +`; a janela não exibe estoque/limite dos itens nem a antiga legenda inferior (nome/estoque/limite/preço/instruções), ofertas com estoque zerado são omitidas da lista, o tooltip de oferta mostra só nome e categoria e o feedback transitório aparece no cabeçalho à direita no lugar do status. O inventário real fica sempre visível no rodapé central em 1–3 linhas de 12 slots (12, 24 ou 36 conforme a mochila), com a caixa de ouro à esquerda e sem a antiga aba Inventário nem botão "Fechar" de rodapé (fecha pelo X superior ou teclas de menu/cancelar). Na oferta, clique esquerdo compra 1 e seleciona; `X` (`CheckAction`) compra 1 da selecionada; pressionar o botão direito compra 1 na hora e mantê-lo pressionado repete a compra de 1 em 1 após >650 ms (reinício de 600 ms por repetição, conforme a sondagem do `ShopMenu` 1.6), acumulando no cursor até estoque/ouro/limite/espaço, somente enquanto o ponteiro permanece sobre a oferta. No inventário do rodapé, com o cursor vazio, clique esquerdo em item aceito vende a pilha inteira, clique direito vende 1 unidade, Shift+clique direito vende a metade arredondada para cima e `X` sobre um slot vende 1 (ou metade com Shift), pelo serviço atômico existente; rejeitados ficam esmaecidos, item comprado no cursor só move/empilha e fechar devolve a pilha ou bloqueia sem perda; uma guarda de UI de 180 ms protege compras iniciais/`CheckAction` e vendas contra clique repetido, sem bloquear os tiques da repetição segurada. O estoque e os limites continuam no domínio (`commerce.json`/`CommerceService`), apenas não são exibidos na UI.
- Remessa diária (Fase 29): envia uma pilha inteira com clique esquerdo ou uma unidade com clique direito; somente o grupo do último item/qualidade enviado pode ser recuperado no mesmo dia, inclusive acumulado de envios unitários repetidos, enquanto os envios anteriores ficam bloqueados para retirada e pendentes para a venda noturna. A venda ocorre na transição diária, com pagamento na manhã seguinte (idempotente) e resumo paginado com saldo antes/depois e vendas diretas. Save anterior de 36 slots migra automaticamente e o contador recuperável é preservado (ou inferido em saves D095/D096). A caixa de remessa ocupa o antigo local da caixa de ferramentas, que foi movida para a esquerda; a pixel art própria de D096 aguarda aprovação estética do proprietário. A Fase 29-B acrescenta o resumo noturno automático após sono/colapso (visão geral por categorias + detalhe paginado com qualidade, preço unitário e total), com snapshot imutável reconciliado com o crédito D+1, estado persistido `Pending`/`Dismissed` e estado vazio que não abre modal. Sem remessa por NPC ou profissões.
- Pesca (Fase 30): duas regiões de água (`farm.lake` e `farm.eastPond`), 19 espécies (12 peixes, 2 especiais, 3 lixos e 2 algas), minijogo determinístico em timestep fixo com cinco perfis de movimento, tesouros (`sunkenChest`/`ancientCoin`), três varas (`bambooRod`, `fiberglassRod`, `carbonRod`), três iscas (`bait`, `lureBait`, `treasureBait`), dois acessórios (`bobber`, `spinnerTackle`) e covos (`crabPot`) com coleta passiva diária. Lançamento no estilo Stardew Valley (desde 29/12/2026): segurar `UseTool` carrega uma barra acima da cabeça (onda triangular de 2 s, vermelho→amarelo→verde, `Máx` acima de 99%) e soltar lança a bóia proporcionalmente à força (mínimo 2 tiles, alcance 3/4/5, pouso exato em água); na água, o antigo painel preto de diagnóstico não aparece e a bóia treme por 0,8 s (`maxTimeToNibble`) com `!` sobre o jogador; pressionar `UseTool` na janela inicia o minijogo (ou conclui lixo/alga) e, se a janela expirar, o peixe re-morde após nova espera determinística em vez de fugir. Qualidade/tamanho/perfeito, coleção em **Menu → Coleções → Peixes**, equipamento pelo menu (`Espaço`/`Enter`), HUD/feedback textual, venda direta/remessa D+1 e save aditivo. Os 30 itens de pesca usam ícones provisórios originais do atlas `FishingIcons.png` (128×64, 8×4×16, frames 0–29, alfa binário, D104/D105); a barra, linha, `!` são procedurais e a bóia usa o ícone provisório existente. A arte final está pendente do proprietário (`BLOCKED_OWNER_ASSET`), a aprovação estética/manual permanece `NOT VERIFIED` e há 9 capturas runtime reais em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md). Sem XP/níveis/profissões, peixes lendários ou desafios de endgame.
- Coleta silvestre e ecologia sazonal (Fase 31): catálogo `Content/Data/foraging.json` v1 com 19 itens `Forage` + `sap` e 11 pools sazonais/regionais/clima/evento distribuídos em sete mapas ecológicos com orçamentos/salts próprios (Prado Sazonal diário 6/semanal 24/máximo 24; demais mapas 2–5/8–20/8–20); spawn noturno determinístico no ponto canônico da transição diária (espaçamento 2, expiração 3 dias, distância mínima 3 do jogador, alcançabilidade BFS e ocupação), coleta atômica via `ContainerTransaction` com inventário cheio preservando a fonte, arbustos sazonais persistentes (`springBush`/`autumnBush`/`winterBush`, 6 na Sebe dos Arbustos), costa por areia/água e clima na Praia das Marés (sem marés/pesca), três árvores silvestres (`sunwillow`/`ironoak`/`mistpine`) com plantio validado, estágios diários, bloqueio no inverno, competição 3×3, madeira/seiva/sementes, autoradas preservadas (12 no Bosque, 4 no Viveiro, 6 no Bosque Sombrio) e corte persistido, musgo em árvores elegíveis (coleta sem derrubar) e evento original `amberBloom` (“Florescimento Âmbar”) determinístico na Clareira Âmbar com duração de 3 dias, bônus de musgo reversível e itens `EventOnly` sem destruir árvores. As árvores silvestres são desenhadas pelo `WildTreeAtlas` reutilizando `Sprites/Objects/FarmProps.png` (256×128; 3 variantes 48×64; estágios 0–4); os frames 0–11 de `ForagingSprites.png` estão aposentados em runtime (PNG/manifesto provisórios intactos). Usa `UseTool`/`CheckAction` existentes, categoria **Coleta** no menu, feedback textual de coleta/inventário cheio/fonte indisponível, venda direta/remessa D+1 e save aditivo (`ForagingSaveData`, saves 28–30 migram). Os 6 assets provisórios restantes (ícones, sprites e tilesets sazonais) têm arte original provisória (`provisional`); sem XP/profissões/receitas/máquinas/missões/museu/regiões de campanha.
- Calendário de quatro estações, relógio 6h–2h, cama na casa, sono, colapso, clima e apresentação por estação.
- Três NPCs com agenda/rotina local: o vizinho comprador (`farm.neighbor`), o viajante da estrada (`farm.traveler`), que só conversa, e o comerciante itinerante (`farm.itinerant`), que abre comércio às sextas/domingos das 08h às 20h; gel verde e combate real ficam disponíveis apenas numa sessão de treino isolada da Fazenda.
- Painel Developer Tools experimental, habilitado por padrão pelo launcher `./play` (desative com `--no-dev-tools`), com dez páginas: visão geral, tempo, clima, fazenda, **Ouro & cheats** (créditos fixos de `100g` a `1.000.000g` pela Wallet/ledger reais, com checkpoint, sem campo de valor livre ou débito), jogador, NPCs, mundo, combate e métricas da Engine.
- Menu modal com dez abas. **Inventário, Mapa, Opções, Sair e a categoria Peixes dentro de Coleções** têm fluxo funcional; **Social** lista os NPCs e a área atual, com amizade apenas ilustrativa; **Habilidades, Artesanato, Animais e Poderes** (e as demais categorias de Coleções) são estruturas visuais sem sistemas de domínio correspondentes.
- HUD com cartão superior de data/estação/ano, ícone de estação, clima, horário e ouro; barras verticais de estamina e vida com leitura `atual/máximo` ao pairar; hotbar que sobe ao se aproximar da borda inferior (ou fica fixa com **Travar barra de ferramentas**); notificações de item recebido no canto inferior esquerdo com sprite, nome e quantidade (apenas quando >1).
- Preferências de áudio, escala de UI, zoom do mundo, apresentação, **Corrida automática** (ligada por padrão; `Shift` caminha), **Travar barra de ferramentas** (desligada por padrão; mínimo 35% de opacidade atrás do personagem), **Dicas e diagnósticos** (desligados por padrão), clarões e neve.
- Sem co-op, multiplayer, gamepad, toque, crafting utilizável, remessa por NPC, profissões, missões, peixes lendários/endgame, mochila além de 36 slots ou suporte Android/macOS.

## Requisitos

- **.NET SDK 10** compatível com [`global.json`](global.json). O projeto foi validado com SDK 10.0.403.
- **MonoGame DesktopGL 3.8.6**, restaurado pelos pacotes NuGet; não é necessário instalar templates.
- Linux x64 ou Windows x64 com sessão gráfica e driver OpenGL funcional.
- Para `./play`: Bash. Para publicar: Bash, Python 3.11+ e Git.
- O jogo publicado é autocontido em relação ao .NET, mas ainda depende do sistema operacional, do driver OpenGL e das bibliotecas nativas usuais do DesktopGL. Ele não é um executável autônomo em relação a esses componentes.

## Começar no Linux

```bash
git clone https://github.com/moremore9x9/ccchaos.git CCChaos
cd CCChaos

dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
./play
```

O lançador `./play` usa um catálogo temporário isolado por padrão:

```bash
./play                 # Debug, painel I habilitado em sandbox novo
./play --no-dev-tools  # execução normal sem o painel
./play --build         # compila Debug e executa; exige restore prévio
./play --release       # Release, painel I habilitado em sandbox novo
./play --release --no-dev-tools
./play -- --frames 180
./play --personal      # catálogo pessoal; painel desligado por padrão
./play --help
```

O treino de combate opcional usa a mesma Fazenda, sem tornar a Gosma permanente no jogo normal. Ele exige um save isolado e uma sessão gráfica:

```bash
./play --release -- --combat-demo --save-directory "$(mktemp -d)" --frames 1800
```

### Roteiro de aceite manual (save isolado)

1. Abra `./play --release --save-directory "$(mktemp -d)"`. No título, confira Novo jogo, Carregar, perfis e versão 0.3.2; crie um jogo e confira que ele começa na Fazenda, em frente à casa.
2. Percorra a Fazenda: margem do lago, colisão de água/casa/copa (o tronco bloqueia, a copa apenas oculta), clareiras, câmera/zoom/resize. Corte uma árvore com machado (`UseTool`, LMB/C), quebre uma rocha com picareta, colete os drops e are/plante/regue/colha em uma clareira.
3. Fale com o vizinho no canto noroeste, com o viajante da estrada a leste da casa (`farm.traveler`, na região de `(88,18)`) e com o comerciante itinerante na estrada da Fazenda (`farm.itinerant`, em `(48,18)`; `CheckAction`, RMB/X); confira diálogo/Social (os três listados com nome), abra inventário e Mapa pelo `E`, e observe o relógio.
4. Abra o baú em frente à casa (à direita da porta): em jogo novo ele contém os 28 itens de teste da Fase 28. Guarde, retire, divida, combine e troque itens; o clique direito (`CheckAction`/botão direito no baú ou no inventário) retira 1 item por clique e acumula no cursor enquanto a pilha for compatível e houver espaço (`MaxStack`), sem depositar no slot. Feche com inventário cheio e item no cursor. Interaja com a porta da casa (`CheckAction`, RMB/X no vão): caminhar contra ou sobre a porta não entra automaticamente; dentro, caminhe até o vão de saída (linha 9, colunas 3–4) para sair automaticamente com fade out/fade in, sem `CheckAction`. Use a cama (`CheckAction`), cancele uma vez e depois durma; acorde, caminhe até o vão de saída para sair com fade e confira crescimento/chuva.
5. Com `--dev-tools`, use o painel Fazenda para conceder os três aspersores; o botão `Desbloquear estufa (sandbox)` continua disponível e é idempotente (novos jogos e saves existentes carregam a estufa restaurada/acessível). Fertilizantes e mudas não têm fonte normal nem grant sandbox: use os itens de teste do baú externo em jogo novo para exercitá-los. Use `UseTool` no tile; confira qualidade na colheita, cobertura do aspersor na manhã seguinte, plantio/coleta/remoção de árvore frutífera (18 slots periféricos na estufa) e a Estufa a oeste da casa na Fazenda, separada por um campo aberto (`x36..42,y6..11`), com moldura de madeira, interior de grama e bordas externas vazias (sem tiles de pedra): entre pela porta externa com `CheckAction` (X/clique direito), não por contato, e saia caminhando até o vão interno `(9..10,14)`, que dispara a saída automática com fade out/fade in. A estufa e os novos itens usam mapa/tiles/ícones/árvores provisórios; a recarga de água no ponto da estufa e a inspeção visual manual final ainda estão pendentes. O roteiro completo está em [`docs/phases/28/PHASE28_TEST_PLAN.md`](docs/phases/28/PHASE28_TEST_PLAN.md).
6. Economia e comércio da Fase 29: confira o HUD `{0}g` no topo direito (desde 28/12/2026 no rodapé do cartão superior do HUD, com data/estação/clima/horário) e o saldo com fazenda/data no canto inferior direito do inventário (`E`), sem textos de Remessa/Ganhos. Interaja com o Armazém (`rack.farm` na Fazenda, `CheckAction`, 06–18h; fechado aos domingos) e teste comprar sementes/fertilizantes/aspersores/madeira e erros de saldo/estoque (o estoque/limite continua no domínio, mas não aparece no modal). No Armazém, compre a **Mochila Grande** (2.000g; inventário 12→24 e a oferta some da lista) e depois a **Mochila de Luxo** (10.000g; 24→36, exige a Grande e também some), confira que a hotbar continua nos 12 primeiros slots, que inventário e modais de baú/remessa/loja se ajustam a 1–3 linhas, que as mochilas não podem ser vendidas/guardadas e os ícones provisórios vermelho/azul (`BackpackIcons.png`). Abra o Armazém ou o Vizinho comprador (`farm.neighbor`, 06–20h) e confira o modal no layout do Stardew Valley refinado: sem abas e sem legenda inferior, o painel superior de ofertas fica compacto logo acima do inventário, com até 4 linhas visíveis (2–4 conforme o viewport e as linhas ocupadas pelo inventário) com sprite à esquerda, nome e preço unitário à direita, barra de rolagem lateral (setas, trilho e polegar arrastável; só aparece com overflow) e roda do mouse descendo a seleção item a item, sem botões Próxima/Anterior nem controles `Comprar`/`- quantidade +`; a janela não mostra estoque/limite dos itens nem a antiga legenda inferior (nome/estoque/limite/preço/instruções), ofertas com estoque zerado somem da lista, o tooltip de oferta mostra apenas nome e categoria e o feedback transitório aparece no cabeçalho à direita no lugar do status. O inventário real fica **sempre visível no rodapé central** em 1–3 linhas de 12 slots (12/24/36 conforme a mochila), com a caixa de ouro à esquerda alinhada ao topo do grid, sem aba Inventário e sem botão "Fechar" de rodapé (a saída é o X superior ou as teclas de menu/cancelar). Na oferta, clique esquerdo compra 1 unidade e a seleciona; a tecla `X` (`CheckAction`) compra 1 unidade da selecionada; pressionar o botão direito sobre uma oferta compra 1 na hora e mantê-lo pressionado repete a compra de 1 em 1 após >650 ms (reinício de 600 ms por repetição), acumulando no cursor até estoque/ouro/limite/espaço e parando ao soltar, sair da oferta ou quando a compra falha. No inventário do rodapé, com o cursor vazio, clique esquerdo em item aceito vende a pilha inteira, clique direito vende 1 unidade, Shift+clique direito vende a metade arredondada para cima e `X` sobre um slot vende 1 unidade (ou metade com Shift), creditando o saldo imediatamente com um lançamento no ledger; itens rejeitados ficam esmaecidos e não vendem, e um segundo clique rápido dentro do intervalo de proteção (180 ms) não repete a operação inicial (a repetição por botão direito segurado segue a sondagem >650 ms/600 ms). Com item comprado no cursor, o clique em slot/destino compatível move/empilha sem vender, e fechar com item carregado devolve a pilha ao inventário ou bloqueia o fechamento se não houver espaço. Deposite itens na caixa de remessa (clique esquerdo = pilha, direito = 1), recupere somente o último grupo no mesmo dia, durma e confira o resumo paginado e o pagamento no saldo na manhã seguinte. Na Fazenda, em `(48,18)`, interaja com o Comerciante Itinerante (`farm.itinerant`, 08–20h, sextas/domingos — `day%7` 4 ou 6); confira as três ofertas persistidas, estoque 2, limite 1, preço 120–300%, que a mesa da casa (`table.farmhouse`) ficou apenas decorativa e que fora do dia/horário o modal não exibe botão de ação "Fechar" duplicado. Salve/carregue e confirme saldo, ledger, estoque, oferta e resumo preservados. Roteiro detalhado e limitações em [`docs/phases/29/PHASE29_REPORT.md`](docs/phases/29/PHASE29_REPORT.md).
6b. Resumo noturno da Fase 29-B: durma (ou sofra colapso) e confira o resumo automático com data da manhã seguinte, categorias reais, total geral igual ao crédito D+1, detalhe de cada categoria (quantidade uma vez, qualidade, preço unitário e total à direita), paginação/rolagem e botões; teste mouse, setas, `Confirm`/Enter/X, `Esc`/`E` (volta do detalhe/fecha), o bloqueio de gameplay atrás e o hit testing. Confirme/feche e salve/recarregue: o estado `Dismissed` não deve reaparecer nem pagar de novo; salve com `Pending` antes de confirmar e recarregue para vê-lo reaparecer sem novo crédito. Durma sem remessas e confirme que o modal não abre. Roteiro e limitações em [`docs/phases/29b/PHASE29B_TEST_PLAN.md`](docs/phases/29b/PHASE29B_TEST_PLAN.md).
6c. Pesca da Fase 30: selecione uma vara na hotbar (compre `bambooRod` no Armazém), segure `UseTool` (LMB/C) na água ao alcance para carregar a barra acima da cabeça (mínimo 2 tiles, `Máx` >99%) e solte para lançar; aguarde a bóia tremer com `!` (janela de 0,8 s), fisgue com `UseTool` dentro da janela e segure no minijogo; se a janela expirar, aguarde a próxima mordida. Teste lançamento curto/longe, cancelamento na espera, tesouro, lixo/alga, fuga/perfeito, iscas/acessórios no menu (`Espaço`/`Enter`) e a coleção em `E` → **Coleções** → **Peixes**. Coloque covos em água rasa (`UseTool` com covo selecionado), isque/colha com `CheckAction` (RMB/X), durma e confira processamento/save; remova com `P`/`Delete`. Confira compra/venda/remessa, os ícones provisórios originais (`FishingIcons.png`) e a arte final ainda pendente (`BLOCKED_OWNER_ASSET`); a Fase 30 foi aceita pelo proprietário em 26/12/2026 (tag `phase-30`); capturas runtime reais em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md). Roteiro completo e limitações em [`docs/phases/30/PHASE30_TEST_PLAN.md`](docs/phases/30/PHASE30_TEST_PLAN.md).
6d. Coleta silvestre e ecologia sazonal da Fase 31: use o mesmo save isolado e, na Fazenda, desça pela trilha sul (`x=60..61`, de `y=59` até a borda inferior em `y=74`; há uma placa em `(59,73)`); ao entrar no gatilho de contato `toEcologyMeadow` em `(60,74)` o jogo faz fade out/fade in até o **Prado Sazonal** (`fromFarm`), sem precisar pressionar `CheckAction` (o mesmo fade vale para portas/portais; o retorno à Fazenda é pelo portal interativo `toFarm` em `(23,32)` do prado, que devolve o jogador a `fromEcologyMeadow` em `(60,72)`). No **Prado Sazonal** (hub) confira a coleta nas quatro estações e as placas/saídas para os seis mapas satélites — **Bosque das Árvores** (`toGrove`, 8,1), **Viveiro Silvestre** (`toNursery`, 22,1), **Bosque Sombrio** (`toShaded`, 1,12), **Sebe dos Arbustos** (`toBramble`, 46,12), **Praia das Marés** (`toBeach`, 1,24) e **Clareira Âmbar** (`toAmberGlade`, 46,24) — cada um retornando ao prado pelo portal interativo `toMeadow`. Teste em cada mapa o foco profundo: prado sazonal; bosque (12 árvores autoradas, musgo sem derrubar, corte com machado `UseTool`, sementes, árvores via `FarmProps.png`); viveiro (plantio de sementes em solo válido, estágios, inverno bloqueando, competição 3×3, musgo); bosque sombrio (cogumelos de outono/inverno, umidade e água); sebe (arbustos sazonais, janela/cooldown/fora de estação); praia (costa seca e chuvosa `coast_rain`, água/ilha sem spawn); clareira âmbar (evento `amberBloom`, chão `eventMoss`, itens `EventOnly`, bônus de musgo e reversão); além de inventário cheio preservando a fonte, troca de estação, retorno ao prado/Fazenda e salvar/recarregar no mesmo dia sem duplicação; confira no menu a categoria **Coleta**, venda/remessa/feedback e os assets provisórios (`provisional`). Em 27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente** (commit local e tag `phase-31`, sem push); a revisão manual/estética do agente permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` e a arte continua provisória, não final. Roteiro completo em [`docs/phases/31/PHASE31_TEST_PLAN.md`](docs/phases/31/PHASE31_TEST_PLAN.md), mapas/legenda em [`docs/phases/31/ECOLOGY_GROVE_MAP.md`](docs/phases/31/ECOLOGY_GROVE_MAP.md) e capturas reais em [`docs/phases/31/captures/README.md`](docs/phases/31/captures/README.md).
6e. Ajustes da Fase 32 (revisão contínua, aceita em 31/12/2026 com a tag `phase-32`): em `E` → **Opções**, confira **Corrida automática** ligada por padrão (correr é o normal e `Shift` desacelera para caminhada; desligada, `Shift` volta a correr). No HUD, confira as barras verticais desenhadas em código no canto inferior direito — estamina 12×72 à direita com placa `E` e vida 12×54 à esquerda com placa `H`, sem número em repouso —, a subida acima da hotbar em escala alta (150%) e a leitura `atual/máximo` sem caixa ao pairar o ponteiro sobre uma barra visível (energia clara, vida salmão; oculta em diálogo/menu/prompt de sono/painel). Teste valores baixos, dano/guarda e escalas 75–150%. Com `--dev-tools`, leve a energia até ≤ -15 ou force o relógio até 26:00: o colapso deve concluir o dia às 06:00 do dia seguinte com um único fade, exibir o resumo noturno de remessas quando houver itens enviados e registrar no painel rewind indisponível se o snapshot opcional falhar; o sono voluntário e o avanço explícito do painel continuam exigindo snapshot válido. Segure o clique esquerdo sobre uma árvore ou recurso danificável com machado/picareta para repetir os golpes enquanto o botão ficar pressionado e o alvo continuar danificável, soltando para parar; `C` segurado repete no alvo direcional, e trocar o item, cancelar, abrir modal ou perder o foco também encerra a repetição. A janela preta de dicas do topo fica oculta por padrão durante ferramentas, coleta, pesca e avisos; ela só aparece com **Dicas e diagnósticos** ativada no menu Opções e sem diálogo, menu, prompt de sono ou painel de desenvolvedor aberto. Caminhe até a parte inferior do mapa com a hotbar na base: por padrão ela deve subir ao topo quando o personagem se aproximar/ficar atrás dela, deslocando o cartão superior do HUD em 17 px para baixo em 480×270; com **Dicas e diagnósticos** ativa deve ficar abaixo do cabeçalho. Confira o cartão superior do HUD (substitui os antigos relógio/ouro em faixas pretas): data/estação/ano à esquerda sobre papel, medalhão com ícone de estação, caixa de clima (sol/chuva/vento/trovoada/neve), horário e rodapé com moeda e ouro à direita; data/horário e ouro devem permanecer legíveis, dentro da tela e sem cobrir hotbar/barras em 75–150%, com o cartão recuando para a esquerda das barras quando deslocado em 150%; previews e capturas em `docs/phases/32/art/hud-card-*` (arte provisória, `OWNER_VISUAL_REVIEW = NOT VERIFIED`; detalhes e limitações em `docs/phases/32/PHASE32_REPORT.md`). Em `E` → **Opções**, ative **Travar barra de ferramentas** (`Lock Toolbar`) e confirme que a barra permanece na base e perde opacidade quando o personagem fica atrás. Para testar as saídas automáticas, entre na casa ou na estufa por `CheckAction` e caminhe até o vão interno de saída (casa: linha 9, colunas 3–4; estufa: `(9..10,14)`): a troca de área deve ocorrer ao pisar na região, com fade out/fade in, sem `CheckAction`; as entradas externas continuam exigindo `CheckAction`. Confira também a casa compacta 12×11 (cama vertical no canto inferior direito, TV no canto superior esquerdo, mesa/cadeira, planta, tapete e arte provisória de `Props.png`; preview em `docs/phases/32/art/farmhouse-props-preview-8x.png`). Com `--dev-tools`, abra a página **Ouro** (`I`, depois `Tab` até Ouro), confira saldo/revisão/teto/ganhos vitalícios/ledger e teste um dos cinco botões `Adicionar 100g`…`Adicionar 1.000.000g`: o ouro deve subir no HUD, o painel marcar dirty, o lançamento aparecer como `AdministrativeAdjustment` e `Restaurar checkpoint`/rewind desfazer a sessão; nada é salvo até `Salvar sandbox`/F5/sono, e o teto deve recusar o excesso sem truncar. Confira também a borda natural de grama da Fazenda (sem tiles de pedra, inclusive em `(0,0)`), a estufa separada da casa por campo aberto em `x36..42,y6..11` e o mapa interno sem bordas de pedra. Para testar os itens no chão, abra o inventário (`E`), arraste uma pilha para fora do painel e solte: ela deve sair do slot e aparecer no chão à frente em tamanho reduzido (8×8) com sombra e salto curto; jogue duas pilhas seguidas no mesmo lugar e confirme que aparecem em tiles livres distintos, sem sobreposição; afaste-se e volte para recolher, teste inventário cheio/parcial, ferramentas/mochilas protegidas e salvar/recarregar com itens no chão. Para testar as notificações de item recebido, colete gosma, madeira, pedra, um cultivo ou um peixe e confira no canto inferior esquerdo uma caixa com o sprite e o nome do item (quantidade somente quando >1), letras nítidas sem duplicação/sombra estranha, permanência de ~3,5 s, ícone entrando maior e voltando ao tamanho normal, fade final, empilhamento acima da hotbar e mesclagem ao receber o mesmo item novamente; abra menu/diálogo e confirme que as caixas ficam ocultas. A revisão visual/manual do proprietário desses ajustes, da casa compacta, das mochilas, do drop no chão e das notificações permanece `NOT VERIFIED`; relatório e limitações em [`docs/phases/32/PHASE32_REPORT.md`](docs/phases/32/PHASE32_REPORT.md).
7. Pressione F5, F9 e retorne ao título; abra o mesmo perfil em outro processo. Confira Fazenda, recursos, plantações, baú, saldo/comércio, HP e NPCs (agenda, posição e nome no Social). Repita colapso/resgate pelo modo de combate isolado abaixo e confirme que não há encontro nem itens diagnósticos no Novo jogo normal.

Prévias do mapa e capturas reais estão em [`docs/art/25/`](docs/art/25/). A matriz de sistemas, testes e limites manuais está em [`docs/PROGRESS.md`](docs/PROGRESS.md#matriz-e1--sistemas-na-fazenda-e-na-casa).

Use `--build` depois de alterar código ou dados. Sem ele, o script executa `dotnet run --no-build --no-restore`.

## Começar no Windows

Em PowerShell, na raiz do repositório:

```powershell
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game --no-build
```

O script `play` é Bash e não é o caminho de execução no Windows. Para isolar dados em um teste gráfico:

```powershell
New-Item -ItemType Directory -Force -Path "$env:TEMP\ccchaos-smoke" | Out-Null
dotnet run --project src/CCChaos.Game --no-build -- --frames 180 --save-directory "$env:TEMP\ccchaos-smoke"
```

O build e o cross-publish `win-x64` já foram gerados no Linux. **A execução nativa no Windows ainda não foi verificada** e deve ser tratada como pendência de validação.

## Validar conteúdo

A validação headless não abre janela:

```bash
dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content src/CCChaos.Game
dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content
```

O primeiro comando valida a árvore de origem; o segundo valida a saída compilada. Código `0` indica sucesso, `1` erros de conteúdo e `2` uso inválido. A validação cobre JSON, mapas, referências de textura e vínculos semânticos; não cobre todo asset fixo em código, o manifesto `.mgcb`, dimensões de `.xnb`, glifos ou áudio.

## Amostra independente da Engine (Fase 33)

A amostra **Lumen Drift Portability Sample 1.0.0** exercita a API pública da Engine sem referenciar `CCChaos.Game` direta ou transitivamente: referencia somente `CCChaos.Engine` e MonoGame, com mapas Tiled, save e texturas procedurais próprios. Ela está no commit `1ac1b66` (Fase 33, encerrada e aceita em 01/01/2027 com a tag `phase-33`) e é prova técnica, não um terceiro jogo do projeto. Use sempre um diretório de save isolado:

```bash
work="$(mktemp -d)"
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- --version
dotnet run --project src/CCChaos.Engine.PortabilitySample -c Release --no-build -- \
  --frames 330 --save-directory "$work" \
  --capture "$work/capture.png"
```

A primeira execução cria o save próprio `drift-save.json`; repetir o comando reutilizando o mesmo diretório (`$work`) carrega o estado e continua de forma determinística. `--capture` grava um PNG 768×448 da cena. A amostra tem 25 testes próprios/arquiteturais em `tests/CCChaos.Engine.PortabilitySample.Tests/`; duas execuções Release isoladas no mesmo save (criação/carregamento do save próprio e captura PNG 768×448) terminaram com rc=0 no relatório da Fase 33. Os relatórios da Fase 33 ficam em `docs/phases/33/`, incluindo o guia prático para criar um novo jogo sobre a Engine.

## Capturas de evidência da Fase 28

```bash
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --phase28-capture "$PWD/artifacts/phase28-owner-review"
```

O comando opt-in grava 15 PNGs na resolução física do destino do layout (por
exemplo, 960×540 na janela padrão 960×540 com `integer` 2×; em `fit` 803×487 gera
803×451) pelos passes reais do renderer em um diretório absoluto ausente ou vazio,
usando save temporário isolado e recusando `--personal`, `--dev-tools`, saves/perfis,
título, combate, temporada e modos scripted conflitantes. A captura contém somente
`PresentationLayout.Destination`, sem as barras de letterbox do backbuffer. As fixtures, o perfil fixo, as anotações e as limitações de cada imagem
estão em [`artifacts/phase28-owner-review/README.md`](artifacts/phase28-owner-review/README.md).
O pacote é evidência de runtime para revisão do proprietário; não é aceite visual e, naquele momento, não constituía aceite da Fase 29, que só foi implementada posteriormente (aceite formal do proprietário em 22/12/2026, tag `phase-29`).

### Capturas de evidência da Fase 29-B

```bash
dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --phase29b-capture "$(mktemp -d)"
```

O modo opt-in grava 8 PNGs (960×540 e 480×270, escalas de UI 100/150/75) do resumo
noturno de remessas — visão geral, detalhe de colheitas em duas páginas, layout
compacto e escalas alternativas — em um diretório absoluto ausente ou vazio, usando
save temporário isolado, sem anotações sobre o modal e recusando conflitos com
`--personal`, `--dev-tools`, saves/perfis e outros modos scripted/captura. Fixtures,
dimensões, limitações e descrições estão em
[`docs/phases/29b/captures/README.md`](docs/phases/29b/captures/README.md).
As imagens Release já copiadas para o pacote estão em
[`docs/phases/29b/captures/`](docs/phases/29b/captures/).

### Capturas de evidência das Fases 30 e 31

Os modos opt-in `--phase30-capture <diretório absoluto novo/vazio>` e `--phase31-capture <diretório absoluto novo/vazio>` seguem o mesmo contrato de save temporário isolado e diretório novo/vazio, recusando conflitos com `--personal`, `--dev-tools`, saves/perfis e outros modos scripted/captura. As imagens, fixtures e limitações estão em [`docs/phases/30/captures/README.md`](docs/phases/30/captures/README.md) (9 PNGs) e [`docs/phases/31/captures/README.md`](docs/phases/31/captures/README.md) (12 PNGs).

## Controles principais

| Ação | Teclado/mouse |
|---|---|
| Mover / correr ou andar | `WASD` ou setas / `Shift` esquerdo (com **Corrida automática** ligada, padrão, correr é o normal e `Shift` desacelera para caminhada; desligada, `Shift` corre) |
| Usar ferramenta ou item (inclui vara: lançar, cancelar na espera, fisgar na mordida e segurar no minijogo; e colocar covo) | clique esquerdo ou `C` |
| Interagir, abrir baú/remessa/loja/comerciante, guardar, confirmar; retirar 1 e acumular no cursor; covo: iscar vazio com isca selecionada, coletar pronto ou informar estado | clique direito ou `X` |
| Remover covo no alvo resolvido (devolve covo/isca/pendência) | `P` / `Delete` (ações de prop de diagnóstico) |
| Equipar vara ou acoplar/desacoplar isca e acessório no menu | `Espaço` ou `Enter` no slot (clique esquerdo mantém o fluxo existente) |
| Abrir coleção de peixes | `E` → **Coleções** → **Peixes** |
| Avançar diálogo | `E`, `Enter` ou `Espaço` |
| Abrir/fechar menu | `E` ou `Esc` |
| Resumo noturno de remessas (Fase 29-B) | mouse seleciona/abre linha, botões e roda paginam; setas selecionam; `Confirm`/Enter/X confirma ou abre; `Esc`/`E` volta do detalhe ou fecha |
| Developer Tools (launcher de desenvolvimento) | `I` abre/fecha; `Tab`/`Shift+Tab` troca de página; setas movem o foco; `Enter`/`Espaço` ativam; `Esc` fecha |
| Selecionar hotbar | `1`–`0`, teclado numérico, `-`/`+` ou roda do mouse |
| Salvar / carregar | `F5` / `F9` |
| Inspecionar alvo | `F1` ou clique do meio |
| Colocar / remover prop de diagnóstico | `P` / `Delete` |
| Câmera livre / cena / escala de apresentação | `F4` / `F3` / `F2` |
| Diagnósticos / sair | `F12` / `F10` |

No título e nos menus, use setas ou `Tab`/`Shift+Tab`, `Enter`/`Espaço` para confirmar e `Esc` para voltar. O menu do jogador pausa o gameplay enquanto está aberto. Em `E` → **Opções**, a linha **Corrida automática** (`Auto Run`) liga/desliga o comportamento padrão de correr sem `Shift`; o valor é salvo na hora em `title-options.json` e aplicado ao movimento assim que o menu fecha. A linha **Travar barra de ferramentas** (`Lock Toolbar`, padrão desligada) mantém a hotbar fixa na base; quando o personagem fica atrás dela, a barra perde opacidade (mínimo 35%).

`I` é um atalho específico da CCChaos, não um binding padrão de Stardew Valley. `./play` passa `--dev-tools` por padrão; use `--no-dev-tools` para desativá-lo. A execução direta do Game precisa da flag `--dev-tools`. A tecla só funciona numa sessão jogável elegível; o painel pausa o relógio e consome o input do mundo.

Fechar Developer Tools não desfaz alterações: previews e overlays ficam ativos na sessão até limpar ou alternar seus controles. Overrides aplicados ao clima permanecem no mundo; use Salvar sandbox/F5 ou o save normal ao dormir para gravar alterações de domínio. O fechamento do painel não salva automaticamente.

## Dados, saves e perfis

- `./play` cria um sandbox de Developer Tools novo por execução em `${TMPDIR:-/tmp}`. `--no-dev-tools` usa o catálogo temporário normal; nenhum dos dois toca no catálogo pessoal.
- Execuções diretas de desenvolvimento usam um catálogo temporário próprio; `--personal` opta pelo catálogo em `LocalApplicationData/CCChaos/Demo`.
- Builds publicados usam `$XDG_DATA_HOME/CCChaos/Demo` (fallback `~/.local/share/CCChaos/Demo`) no Linux e `%LOCALAPPDATA%\CCChaos\Demo` no Windows.
- `--save-root DIR` seleciona um catálogo; `--save-directory DIR` seleciona `DIR/save.json`.
- O launcher habilita Developer Tools por padrão e seleciona um sandbox temporário vazio por execução. `--personal` desliga o painel por padrão; se `--dev-tools` for pedido junto, o Game recusa a combinação. Um `--save-root` explícito deve ser dedicado a desenvolvimento. Na tela de título, crie/carregue um perfil dentro desse sandbox.
- O save de mundo é JSON versionado, com limite de 1 MiB e publicação atômica. F5/F9 são explícitos; o jogo também grava ao dormir ou colapsar, não a cada frame.
- Preferências do título ficam em `title-options.json`, separadas do save, com limite de 4 KiB; incluem a **Corrida automática** (padrão ligada; catálogos antigos sem o campo carregam ligados), **Travar barra de ferramentas** (padrão desligada) e as demais preferências de áudio, escala de UI, zoom, apresentação, dicas e diagnósticos, clarões e neve.
- O save persiste a capacidade da mochila (`12`, `24` ou `36` slots) e valida a contagem de slots; saves anteriores de 12 slots continuam válidos.
- Nunca use um save pessoal em testes, issues ou contribuições.

## Compilar, testar e publicar

```bash
# Debug e Release
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet test --solution CCChaos.sln -c Release --no-build
```

**Baseline registrada em 31/12/2026** (Fase 33 no commit `1ac1b66`, encerrada e aceita em 01/01/2027 com tag `phase-33`, sobre a Fase 32 aceita `9cbd1d9`/tag `phase-32`; versão 0.3.2): builds Debug e Release com **0 warnings e 0 erros**; suíte **2.083/2.083** testes em Debug e Release (0 falhas/0 skips; 47 novos sobre a baseline aceita de 2.036); `--validate-content src/CCChaos.Game` com **0 erros/0 avisos**; smoke Release do Game `--frames 180` rc=0; `--profile 1800` e `--scene-cycles 2` Release rc=0 após a correção de `F33-004`; amostra Release isolada em duas execuções com save/load e PNG 768×448 rc=0; `git diff --check` limpo. Logs das verificações foram gravados em diretórios temporários fora do repositório (não versionados). Os números foram medidos em Linux x64 e não provam execução Windows, áudio, input físico ou inspeção visual interativa (`NOT VERIFIED`). **Nota consolidada no encerramento de 01/01/2027:** a rotina autorada do `farm.neighbor` (Fazenda/casa, portais e variante `winter:1`) adicionou 3 casos em `NpcScheduleTests`; no corte final, builds Debug/Release 0/0, suíte **2.086/2.086** em Debug e Release e `--validate-content` 0/0 em Debug e Release, sem novo smoke gráfico nesta rodada (caminhada/travessia visual `NOT VERIFIED`).

O pipeline da Fase 23 gera arquivos autocontidos, manifestos e somas, sem upload automático:

```bash
scripts/publish.sh --version 0.3.2 --target both
python3 scripts/release_package.py verify artifacts/release/0.3.2/CCChaos-0.3.2-linux-x64.tar.gz
```

Não há release público; existem tags anotadas `phase-29`, `phase-30`, `phase-31`, `phase-32` e `phase-33` (aceites formais do proprietário); `main` e a tag `phase-32` foram enviados ao remoto `origin` em 31/12/2026, e o encerramento da Fase 33 enviou `main` e a tag `phase-33` em 01/01/2027. O pacote local da versão atual (0.3.2, correspondente à Fase 32 aceita) fica em `artifacts/release/0.3.2/` (Linux x64 e Windows x64, com `SHA256SUMS`); a Fase 33 (`1ac1b66` mais o encerramento em 01/01/2027) não alterou a versão 0.3.2, e os pacotes antigos citados no histórico são artefatos locais deliberadamente ignorados pelo Git. Esses pacotes 0.3.2 foram gerados antes da adoção da The Unlicense e ainda não incluem `LICENSE` nem os textos atualizados; os avisos de terceiros existentes permanecem válidos. Consulte o [guia de publicação](docs/GAME_DEVELOPMENT_GUIDE.md#capítulo-20-fluxo-de-trabalho-prático-de-desenvolvimento) antes de gerar ou distribuir uma versão.

## Estrutura do repositório

```text
CCChaos.sln
LICENSE                      The Unlicense (material original; exceções em THIRD_PARTY_NOTICES.md)
global.json, Directory.Build.props, .editorconfig
src/CCChaos.Engine/          biblioteca reutilizável
src/CCChaos.Engine.PortabilitySample/  amostra independente da Engine (Lumen Drift)
src/CCChaos.Game/            executável DesktopGL, Content/ e Data/
tests/CCChaos.Engine.Tests/  testes xUnit v3 do jogo e da Engine
tests/CCChaos.Engine.Contracts.Tests/  contratos independentes da Engine
tests/CCChaos.Engine.PortabilitySample.Tests/  testes da amostra independente
scripts/                     publicação, verificação e geradores de arte
docs/                        arquitetura, decisões, guia e histórico
play                         lançador local com dados isolados
```

## Documentação

| Documento | Conteúdo |
|---|---|
| [Índice da documentação](docs/README.md) | mapa da pasta `docs/`, ordem de leitura e convenções |
| [Arquitetura](docs/ARCHITECTURE.md) | ownership Engine/Game, módulos, ciclo de vida e contratos |
| [Guia de desenvolvimento](docs/GAME_DEVELOPMENT_GUIDE.md) | uso da Engine, mapas, conteúdo, testes e fluxo prático |
| [Decisões](docs/DECISIONS.md) | registro `D001`–`D108` de contratos e mudanças arquiteturais (a Fase 33 não criou novo `Dnnn`: extensões compatíveis) |
| [Progresso](docs/PROGRESS.md) | relatórios datados, evidências e limites de cada fase |
| [Relatório da Fase 33](docs/phases/33/PHASE33_REPORT.md) | auditoria técnica, dois `EXTEND` compatíveis na Engine (`AreaWorldState.Enumerate`, escrita limitada no `JsonSaveStore`), remediação de `F32-002`/`F33-004`, amostra independente `Lumen Drift` sem referência ao Game, rotina do Vizinho (`winter:1`), licença The Unlicense, **2.086/2.086** testes no corte final (2.083 da auditoria + 3 novos), `--profile`/`--scene-cycles` e smokes rc=0, gates §20 e limitações; **executada em 31/12/2026 e encerrada/aceita formalmente em 01/01/2027 (tag `phase-33`)** |
| [Auditoria de reuso — Fase 33](docs/phases/33/ENGINE_REUSE_AUDIT.md) | escopo, linha de base, camadas, decisões KEEP/EXTEND/MOVE/NEW, achados F32-001..F32-007 e F33-001..F33-006, auditorias de content pipeline/persistência/ciclo de vida, antes/depois e evidência da amostra |
| [Paridade de capacidades — Fase 33](docs/phases/33/ENGINE_CAPABILITY_PARITY.md) | matriz Engine × Game × amostra em todas as categorias, camadas, uso real, evidência/testes, status e critérios para futura extração de módulo compartilhado |
| [Guia de novo jogo — Fase 33](docs/phases/33/NEW_GAME_GUIDE.md) | caminho prático para um jogo independente sobre a Engine (projeto, composição, consumo, mapas, sessão, save, apresentação, content pipeline, testes e fronteira arquitetural) |
| [Relatório da Fase 32](docs/phases/32/PHASE32_REPORT.md) | revisão estrutural e técnica contínua (28–31/12/2026, aceita em 31/12/2026 com tag `phase-32`): linha de base, achados F32-001..F32-007, Auto Run, HUD vertical de estamina/vida, leitura ao pairar, colapso obrigatório sob `--dev-tools`, repetição contínua ao segurar UseTool, dicas só sob preferência, hotbar dinâmica no topo/Travar barra de ferramentas, HUD superior deslocada, cartão superior do HUD com data/estação/clima/horário/ouro (arte provisória), página Ouro & cheats no Developer Tools, casa compacta 12×11, borda natural de grama da Fazenda sem pedra, estufa separada da casa e com bordas externas vazias sem pedra, expansões de mochila 12/24/36 no Armazém, itens do inventário largados no chão com arrastar/soltar em tiles livres sem sobreposição, coleta e save aditivo `DroppedItems`, e notificações de item recebido no canto inferior esquerdo com sprite, nome em texto nítido sem duplicação, quantidade condicional, mesclagem, fade e empilhamento, além do lançamento de pesca com barra de carga e fisgada por timing (aceita em 31/12/2026, tag `phase-32`, push de `main`/tag para `origin`, suíte final 2.036/2.036) |
| [Changelog da Fase 32](docs/phases/32/PHASE32_CHANGELOG.md) | registro detalhado dos ajustes da revisão contínua da Fase 32 (mapas, HUD, Developer Tools e entregas correlatas) |
| [Relatório da Fase 31](docs/phases/31/PHASE31_REPORT.md) | coleta silvestre e ecologia sazonal: catálogo, spawn determinístico, fontes especiais, árvores/musgo/evento, sete mapas ecológicos, árvores via FarmProps, arte provisória, 15 capturas, testes e gates A–P (aceita formalmente em 27/12/2026, tag `phase-31`; revisão multi-mapa documentada em adenda de 31/12/2026, sem novo commit/tag) |
| [Plano de testes da Fase 31](docs/phases/31/PHASE31_TEST_PLAN.md) | camadas de verificação, evidências reais, balanceamento e roteiro manual de 14 itens da coleta silvestre |
| [Mapas ecológicos da Fase 31](docs/phases/31/ECOLOGY_GROVE_MAP.md) | sete mapas focados (Prado Sazonal como hub + Bosque, Viveiro, Sombrio, Sebe, Praia e Clareira Âmbar), tamanhos, zonas, pools, árvores/arbustos, `WildTreeAtlas`, casos negativos e testes |
| [Capturas da Fase 31](docs/phases/31/captures/README.md) | 15 capturas runtime reais nos sete mapas (prado nas quatro estações, bosque com musgo/FarmProps, plantio no viveiro, cogumelos no sombrio, sebe no inverno e indisponível, praia seca/chuvosa, evento âmbar, inventário cheio/coletáveis e 480×270); arte provisória |
| [Relatório da Fase 30](docs/phases/30/PHASE30_REPORT.md) | pesca: catálogo, minijogo, equipamento, covos, coleção, economia, arte provisória, capturas, testes e pendências da Fase 30 (aceita em 26/12/2026; tag `phase-30`) |
| [Plano de testes da Fase 30](docs/phases/30/PHASE30_TEST_PLAN.md) | camadas de verificação, evidências reais e roteiro manual de 20 passos da pesca |
| [Capturas da Fase 30](docs/phases/30/captures/README.md) | 9 capturas runtime reais (HUD, lançamento com barra de carga, minijogo, inventário e coleção) para revisão do proprietário; arte provisória |
| [Relatório da Fase 29](docs/phases/29/PHASE29_REPORT.md) | economia, comércio, remessas, ciclos 28/112 dias, evidências e pendências da Fase 29 |
| [Relatório da Fase 29-B](docs/phases/29b/PHASE29B_REPORT.md) | resumo noturno de remessas, snapshot imutável, arte, capturas reais e matriz A–P |
| [Plano de testes da Fase 29-B](docs/phases/29b/PHASE29B_TEST_PLAN.md) | camadas de verificação, comandos e checklist manual da 29-B |
| [Relatório da Fase 28](docs/phases/28/PHASE28_REPORT.md) | implementação, correções, testes e pendências da Fase 28 |
| [Plano de testes da Fase 28](docs/phases/28/PHASE28_TEST_PLAN.md) | camadas de verificação e checklists manuais |
| [Roadmap Fases 31–53](docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_31-53.md) | planejamento de longo prazo (referência, não autorização automática) |
| [Prontidão para GitHub](docs/operations/GITHUB_READINESS.md) | auditoria local de publicação, riscos e decisões pendentes |
| [Contribuição](CONTRIBUTING.md) | preparação, testes e critérios de mudança |
| [Segurança](SECURITY.md) | relato responsável e proteção de dados |
| [Avisos de terceiros](THIRD_PARTY_NOTICES.md) | dependências, fonte, licenças de terceiros e escopo da Unlicense |
| [Licença](LICENSE) | The Unlicense para o material original; exceções de terceiros nos avisos |
| [Relatório de licença da Fase 33](docs/phases/33/PHASE33_LICENSE_REPORT.md) | auditoria de autoria/IA, terceiros, escopo, verificações e limitações do licenciamento |

## Licença e uso

O material original de CCChaos que o proprietário tem direito de licenciar — código, testes, documentação, mapas, dados, scripts, textos, arte e áudio originais, incluindo a arte provisória original registrada como `provisional` nos manifestos — é disponibilizado sob **The Unlicense** (`SPDX-License-Identifier: Unlicense`), cujo texto integral está em [`LICENSE`](LICENSE). Dentro desse escopo, a Unlicense permite copiar, modificar, publicar, usar, compilar, vender e distribuir livremente, inclusive para fins comerciais, sem exigência de atribuição, aviso de copyright ou copyleft.

A Unlicense **não relicencia nem concede direitos sobre material de terceiros**: dependências e componentes como MonoGame (Ms-PL e porções MIT), SDL (zlib), OpenAL Soft (LGPL e avisos adicionais), NVorbis (MIT), runtime .NET, ferramentas de teste (xUnit/Microsoft.Testing.Platform) e a fonte **DejaVu Sans** (Bitstream Vera/Arev) permanecem sob suas próprias licenças e avisos. Marcas, patentes e direitos de terceiros também ficam fora do que a Unlicense concede. Leia [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) e [DEPENDENCY-NOTICES.txt](DEPENDENCY-NOTICES.txt); preserve esses avisos e textos legais em redistribuições.

A escolha da Unlicense não substitui revisão jurídica independente nem garante efeito idêntico em todas as jurisdições. O [relatório de licença da Fase 33](docs/phases/33/PHASE33_LICENSE_REPORT.md) registra o inventário e a auditoria de autoria/IA, as exceções de terceiros e as pendências de verificação (`BLOCKED_OWNER_CONFIRMATION`/`NOT VERIFIED`), incluindo a confirmação formal de titularidade de conteúdo assistido por agentes/IA e a atualização do pipeline de pacotes para incluir `LICENSE`.

## Contribuições e problemas

Leia [CONTRIBUTING.md](CONTRIBUTING.md) antes de abrir uma mudança. Para falhas e propostas, use os modelos em [.github/ISSUE_TEMPLATE](.github/ISSUE_TEMPLATE/). Não inclua saves pessoais, credenciais, chaves, capturas privadas ou logs com dados sensíveis.

Para vulnerabilidades, siga [SECURITY.md](SECURITY.md): não publique detalhes sensíveis em uma issue.
