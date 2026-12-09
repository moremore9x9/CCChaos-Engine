# Capturas runtime — Fase 26

Todas as imagens abaixo foram produzidas pelo renderer real do jogo em 480×270, com HUD de
diagnóstico oculto, usando `SpriteRenderer.CaptureFrame`. Não são montagens nem recortes de atlas.
A janela foi executada com `SDL_VIDEODRIVER=offscreen`, saves isolados em `/tmp` e inspeção visual
manual das imagens geradas.

| Arquivo | Configuração |
|---|---|
| `farm-spring.png` | Fazenda, primavera, dia 10h, sol, posição 40,30 |
| `farm-summer.png` | Fazenda, verão, dia 10h, sol, posição 40,30 |
| `farm-autumn.png` | Fazenda, outono, dia 10h, sol, posição 40,30 |
| `farm-winter-snow.png` | Fazenda, inverno, dia 10h, neve, posição 40,30 |
| `farm-night.png` | Fazenda, primavera, 21h, sol, posição 40,30; iluminação noturna |
| `farm-rain.png` | Fazenda, primavera, 14h, chuva, posição 40,30 |
| `farm-lake-shore.png` | Fazenda, primavera, 10h, margem sul do lago, posição 30,48 |
| `farm-house-exterior.png` | Fazenda, primavera, 10h, entrada da casa, posição 78,18 |
| `npc-dialogue.png` | Vizinho da fazenda, diálogo aberto, posição 14,18 |
| `farmhouse-interior.png` | Interior, 10h, posição 14,8; cama, baú, mesa e tapete |
| `farmhouse-chest.png` | Modal do baú de 36 slots, posição 20,6 |
| `combat-training.png` | `--combat-demo`, clareira de treino na Fazenda; boneco e Gosma |
| `title.png` | Tela de título real |
| `menu-inventory.png` | PlayerMenu, aba Inventário |
| `menu-map.png` | PlayerMenu, aba Mapa com geometria real |
| `menu-social.png` | PlayerMenu, aba Social |

## Limites honestos

- Não há captura runtime de cada fase de cultivo, de cada ferramenta em uso, de caminhada nas
  quatro direções ou de um golpe de espada no instante do impacto. Esses comportamentos têm
  cobertura automatizada, mas a aparência em movimento permanece **NOT VERIFIED**.
- A cama e a sequência visual de sono não foram capturadas; o fluxo é coberto por testes.
- A aprovação estética é do proprietário. Nenhuma comparação percentual com Stardew Valley ou
  Harvest Moon é alegada.
