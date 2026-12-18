# Produção de arte — autoria, importação e validação

## Regra permanente

Toda arte final do CCChaos é criada pessoalmente pelo proprietário. Agentes
podem ler, importar, organizar, validar, recortar metadados e gerar previews,
mas não podem criar ou modificar artisticamente imagens.

A única autorização aceita pelos geradores históricos é a variável de ambiente
`CCCHAOS_OWNER_ART_GENERATION=1`, definida conscientemente pelo proprietário.
Ela não deve ser usada por agentes.

## Auditoria dos scripts que produzem imagens

| Script | O que grava | Situação após a política |
|---|---|---|
| `scripts/art/generate_phase26_art.py` | Todos os atlas finais e o contato de preview | **Bloqueado** por `art_policy.py` antes de qualquer escrita. Não executar. |
| `scripts/generate_phase25_content.py` | Mapas Tiled e metadados; funções artísticas históricas permanecem mortas no arquivo | Exige `--regenerate-world`; não grava nenhum PNG e não chama mais o gerador da Fase 26. |
| `scripts/art/generate_farm_art.py` | `FarmTerrain`, `FarmProps` e previews | **Bloqueado** no `main`. |
| `scripts/art/generate_farm_map.py` | `Farm.tmj`, `resources.json` e previews de geometria antiga | **Bloqueado** no `main`; gerador obsoleto, não executar. |
| `scripts/art/generate_farming_materials.py` | Frames 26/27 de `Farming.png` | **Bloqueado** no `main`. |
| `scripts/art/generate_combat_art.py` | Frame 29 de `Farming.png` e `Combat.png` | **Bloqueado** no `main`. |
| `scripts/art/generate_atmosphere_art.py` | `Atmosphere`, variantes, `ToolPoses` e WAVs de ambiência | **Bloqueado** no `main`. |
| `scripts/art/generate_player_menu.py` | `PlayerMenu.png` | **Bloqueado** antes do desenho, no nível do módulo. |
| `scripts/art/generate_title_art.py` | `TitleAtlas.png` e `TitleLandscape.png` | **Bloqueado** no `__main__`. |
| `scripts/art/render_phase25_maps.py` | Previews derivados de mapas e atlas existentes | Permitido: só lê assets e grava previews técnicos em `docs/art/25`. |
| `scripts/art/art_policy.py` | Nada | Portão comum de autorização; não desenha. |

Os scripts bloqueados podem ser mantidos como referência histórica, mas não são
a fonte da arte final. O `Content.mgcb`, os JSONs de recorte, os TMJs e o
`ContentValidator` continuam sendo a fonte técnica dos contratos.

## Fluxo para arte enviada pelo proprietário

1. O proprietário informa o arquivo, a autoria/licença e o contrato esperado.
2. O agente compara dimensões, células, margem, espaçamento, alfa e âncoras com
   o contrato documentado em `docs/ART_DIRECTION.md`.
3. Se o contrato for compatível, o arquivo é copiado para o caminho de runtime,
   registrado no MGCB quando necessário e adicionado ao manifesto com SHA-256.
4. Recortes, frames, animações e footprints são atualizados no JSON/TMJ/código,
   com testes de conteúdo e de integridade.
5. Previews são gerados apenas por leitura do asset final, com vizinho mais
   próximo; nenhum pixel é alterado.
6. Capturas runtime reais são registradas com configuração, resolução, estação,
   clima e horário. Limitações são declaradas.

## Contrato mínimo para uma arte ausente

Ao reportar uma arte faltante, informar:

- caminho de destino e nome do asset;
- dimensões totais e formato (PNG RGBA, alfa binário para sprites);
- grade de células, margem, espaçamento e ordem dos frames;
- âncora/pivô e footprint de colisão, quando aplicável;
- variantes sazonais ou de direção necessárias;
- consumidores no código, JSON, TMJ, MGCB e testes;
- preview ou captura existente que serve de referência funcional, sem copiar
  autoria de terceiros.

## Estado dos assets atuais

O runtime foi restaurado aos atlas da Fase 25 por decisão do proprietário. A
reforma visual da Fase 26 foi removida do jogo; seus artefatos não são fonte de
arte. O proprietário adicionará as novas artes pessoalmente e solicitará a
integração de cada arquivo explicitamente.

### Exceção pontual autorizada — refinamento de `Props.png` (18/12/2026)

Em 18/12/2026 o proprietário autorizou explicitamente, nesta sessão, o refinamento
visual de três recortes do atlas legado `Content/Sprites/Objects/Props.png` pelo
agente: baú (`48,16,16,16`), casa (`64,0,96,112`) e cama (`16,0,48,16`). Dimensões,
posições, crops, footprints e o restante do atlas foram preservados; a edição foi
somente de pixels desses três recortes, com alfa binário. Nenhum gerador bloqueado de
`scripts/art/` foi executado. Esta é uma exceção registrada à autoria pessoal e não
altera a regra para os demais assets; a aprovação estética continua exclusiva do
proprietário e está pendente (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).
