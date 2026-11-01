# CCChaos Engine

Toolkit 2D pequeno sobre MonoGame, acompanhado de uma demonstração separada. Mecânicas de gênero e conteúdo pertencem ao jogo; a engine oferece infraestrutura reutilizável.

**Estado:** Fases 0, 1 e 2 concluídas (`phase-0`, `phase-1`, `phase-2`); funcionamento confirmado pelo proprietário e Fase 3 autorizada. Consulte [o progresso](docs/PROGRESS.md), [a arquitetura](docs/ARCHITECTURE.md) e [as decisões](docs/DECISIONS.md).

## SDK e editor nesta máquina

O projeto usa **SDK .NET 10.0.403**, fixado em `global.json`, e **MonoGame 3.8.6 DesktopGL**. O SDK Manjaro 10.0.111 instalado pelo proprietário apresentou incompatibilidade com a glibc 2.43 do host: seu runtime exige GLIBC_2.44. Foi preservado e uma distribuição oficial funcional foi instalada em `~/.local/share/ccchaos/dotnet`.

Em cada terminal de desenvolvimento nesta máquina:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --version
```

O resultado esperado é `10.0.403`. Se aparecer apenas `10.0.111` ou a mensagem de SDK compatível não encontrado, o terminal está usando a instalação do sistema. Os exports acima valem para o terminal atual; execute-os antes de `dotnet run`, build ou testes em um terminal novo. O ambiente global do shell não foi alterado.

Para reproduzir a instalação do SDK sem alterar pacotes do sistema:

```sh
curl --fail --location --output /tmp/ccchaos-dotnet-install.sh https://dot.net/v1/dotnet-install.sh
bash /tmp/ccchaos-dotnet-install.sh --version 10.0.403 --install-dir "$HOME/.local/share/ccchaos/dotnet" --no-path
```

VS Code Microsoft nativo 1.144.0 instalado em `~/.local/opt/ccchaos-vscode`, com C# Dev Kit 3.40.215 e C# 2.160.4. A instalação Flatpak existente foi preservada. Após os exports acima, abra o editor nativo com o mesmo ambiente:

```sh
"$HOME/.local/opt/ccchaos-vscode/bin/code" .
```

`.vscode/tasks.json` oferece build, testes e execução; `launch.json` oferece debug normal e encerramento após 120 frames. O debug interativo ainda precisa de conferência local.

## Compilar, testar e executar

Na raiz do repositório, com o SDK fixado disponível:

```sh
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game --no-build
dotnet run --project src/CCChaos.Game --no-build -- --frames 120
```

Builds Debug e Release verificados com zero warnings e erros; 34 testes xUnit passaram. `TreatWarningsAsErrors` está habilitado. Na Fase 2, smoke Debug de 180 draws e execução Release de 360 draws encerraram com código 0. Uma prova gráfica separada verificou resize/reset, recriação do renderer, camadas, UI e pixels do backbuffer. Os testes xUnit continuam sem criar objetos gráficos.

O manifesto local fixa ferramentas MGCB em 3.8.6 e permite roll-forward delas para o runtime 10. Nenhum runtime 8 ou Wine foi necessário. O SDK e as referências dos projetos não usam versões flutuantes. Os templates foram instalados com `dotnet new install MonoGame.Templates.CSharp@3.8.6`; não são necessários para compilar um checkout existente.

## Configuração e controles

Edite [settings.json](src/CCChaos.Game/Data/settings.json) e execute novamente com build para copiar a alteração à saída. Largura, altura, título, fullscreen, VSync e resize ficam em `window`. Campos desconhecidos, dimensões não positivas e textos vazios são rejeitados antes de abrir a janela. Textos visíveis também ficam nesse JSON UTF-8.

- Setas ou `WASD`: mover a câmera de teste, em pixels do mundo.
- `F2`: alternar entre escala inteira e `fit`.
- `F3`: mostrar/ocultar o overlay.
- `Esc` ou fechar a janela: encerrar.
- `diagnosticsVisible`: estado inicial do overlay.
- `logDiagnostics`: emitir amostras no terminal, independentemente do overlay.
- `--frames N`: encerrar depois de N chamadas de `Draw`, com N inteiro positivo.

## Resolução virtual, câmera e escala

`rendering.internalWidth` e `rendering.internalHeight` definem a resolução interna (480×270 por padrão); `tileSize` define a grade (16), e `cameraSpeed` a velocidade de teste (60 pixels/s). Esses valores estão somente no JSON. `rendering.scalingMode` aceita `integer` ou `fit`; F2 altera o modo durante a execução. As opções são validadas antes de inicializar gráficos. Na demo, o tile deve caber na área interna e a janela inicial deve comportá-la.

Na janela padrão 960×540, **os dois modos produzem a mesma imagem**, em escala 2. F2 alterna o modo; não alterna fatores de zoom nem a resolução interna. O indicador `Escala` confirma a mudança na próxima amostra dos diagnósticos, normalmente em até um segundo. Para ver diferença de tamanho, use uma janela como 803×487 e pressione F2 novamente.

A escala inteira usa o maior múltiplo que cabe no backbuffer, com `PointClamp` e barras pretas centralizadas. Em 960×540, a área interna ocupa toda a janela em escala 2; em 803×487, ocupa 480×270, com barras de 161/162 pixels nas laterais e 108/109 em cima/baixo. Bordas opostas podem diferir em um pixel quando sobra dimensão ímpar.

`fit` usa a maior área compatível com o aspecto, arredondando a dimensão dependente para baixo até o pixel físico. Em 803×487, resulta em 803×451, com 18 pixels acima/abaixo; a quantização pode alterar a razão por menos de um pixel nessa dimensão. A amostragem continua nearest-neighbor: não há filtro bilinear, mas os pixels podem ter larguras/alturas desiguais. Use `integer` para uniformidade estrita.

A janela desktop é limitada à resolução interna mínima; uma tentativa de resize menor é corrigida pelo host. Durante um display sem área, o renderer suspende a apresentação sem criar target zero. A resolução do target permanece fixa; um reset do device recria seus recursos antes do próximo frame. Alterar a resolução interna exige reiniciar a demo; não há API especulativa de configuração dinâmica.

A câmera mantém posição contínua e arredonda para pixels inteiros somente no draw. A mesma posição arredondada é usada pelas conversões. Mundo, área interna e backbuffer têm conversões distintas; as barras são excluídas de `TryScreenToInternal`. A UI usa coordenadas internas e permanece fixa enquanto o mundo se move. As camadas `Background`, `World` e `Foreground` têm passes explícitos, com ordem de chamadas preservada dentro de cada passe.

A grade possui linhas de um pixel e três sprites quadriculados de um pixel; a linha amarela sobre o primeiro sprite demonstra a camada frontal. O mundo de teste é procedural, sem parser de mapa ou entidades. F3 libera espaço para avaliar o padrão. Setas/WASD são controles de diagnóstico; o input por ações continua previsto para a Fase 3.

## Diagnósticos e limites

O overlay informa FPS, UPS, intervalo médio entre frames, médias de CPU em update/draw, bytes alocados nesses trechos no thread do jogo e contagens de coletas de GC por geração no intervalo. A amostra usa tempo real monotônico, normalmente de um segundo; a última pode ser parcial quando `--frames` encerra o jogo.

Formatação e log ocorrem fora dos trechos medidos e podem alocar; o intervalo real entre frames inclui esse custo. A apresentação do backbuffer e outros threads ficam fora da medição de CPU/alocação dos callbacks. GC é contado para todo o processo. Tempos de CPU não medem GPU. Amostras iniciais incluem aquecimento; não representam desempenho estável.

No smoke da Fase 2, amostras após aquecimento registraram aproximadamente 60 FPS/UPS e zero bytes em update/draw. Criação de batches e mudanças de recursos durante resize/reset podem alocar. Esses resultados curtos não garantem o comportamento de cenas futuras; a Fase 9 fará a validação representativa. Input por ações, cenas e animação ainda não foram implementados.

## Conferência visual da Fase 2

O proprietário confirmou o funcionamento da Fase 2, incluindo o comportamento de F2 após esclarecimento, e autorizou continuar. Checklist entregue:

- Teste 480×270, 960×540, 1280×720 e 803×487 no modo inteiro. Para tamanhos exatos, altere `window.width`/`window.height` no JSON e execute novamente **com build**. As barras devem ser simétricas até um pixel; a grade e os sprites devem ficar nítidos.
- Mantenha uma seta/WASD pressionada: a câmera deve percorrer o mundo sem borrão ou frestas inesperadas; a UI deve permanecer fixa. Use F3 para esconder os diagnósticos e avaliar toda a grade.
- Em 803×487, use F2: `fit` amplia a área útil e pode deixar pixels de espessuras desiguais. Volte ao modo inteiro para comparar uniformidade.
- Redimensione repetidamente, minimize/restaure e tente reduzir abaixo da área interna. O jogo deve continuar desenhando e respeitar o mínimo, sem exceções.
- Confira acentos, atualização dos diagnósticos, linha amarela sobre o sprite, F3 e encerramento por Esc/fechar a janela.

Sem remote configurado, nenhum provedor de CI foi assumido. A proposta é um workflow Linux/Windows com restore, build Release e testes, quando a hospedagem for definida; não foi criado nem ativado.

## Assets e licenças

A grade, os sprites e o pixel branco são gerados pelo código e originais do projeto. A única arte externa incorporada é a fonte **DejaVu Sans**, do [projeto DejaVu Fonts](https://dejavu-fonts.github.io/), com [licenças e avisos originais](https://dejavu-fonts.github.io/License.html) preservados abaixo. O PNG original usado na prova do pipeline ficou apenas no experimento descartável em `/tmp`; não faz parte da demonstração.

### Avisos da fonte incorporada

Arquivo `src/CCChaos.Game/Content/Fonts/DejaVuSans.ttf`, copiado sem alteração do pacote `ttf-dejavu 2.37+18+g9b5d1b2f-8`. SHA-256: `6038a160b491e121c1f12c7bccb4a9c8730296e3adc1086a059404ed84b7451c`. Abaixo, os avisos aplicáveis a DejaVu Sans, preservados no idioma original. A seção TeX Gyre DJV Math do pacote não se aplica a este arquivo.

```text
Fonts are (c) Bitstream (see below). DejaVu changes are in public domain.
Glyphs imported from Arev fonts are (c) Tavmjong Bah (see below)


Bitstream Vera Fonts Copyright
------------------------------

Copyright (c) 2003 by Bitstream, Inc. All Rights Reserved. Bitstream Vera is
a trademark of Bitstream, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of the fonts accompanying this license ("Fonts") and associated
documentation files (the "Font Software"), to reproduce and distribute the
Font Software, including without limitation the rights to use, copy, merge,
publish, distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to the
following conditions:

The above copyright and trademark notices and this permission notice shall
be included in all copies of one or more of the Font Software typefaces.

The Font Software may be modified, altered, or added to, and in particular
the designs of glyphs or characters in the Fonts may be modified and
additional glyphs or characters may be added to the Fonts, only if the fonts
are renamed to names not containing either the words "Bitstream" or the word
"Vera".

This License becomes null and void to the extent applicable to Fonts or Font
Software that has been modified and is distributed under the "Bitstream
Vera" names.

The Font Software may be sold as part of a larger software package but no
copy of one or more of the Font Software typefaces may be sold by itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS
OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF COPYRIGHT, PATENT,
TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL BITSTREAM OR THE GNOME
FOUNDATION BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, INCLUDING
ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL DAMAGES,
WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF
THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM OTHER DEALINGS IN THE
FONT SOFTWARE.

Except as contained in this notice, the names of Gnome, the Gnome
Foundation, and Bitstream Inc., shall not be used in advertising or
otherwise to promote the sale, use or other dealings in this Font Software
without prior written authorization from the Gnome Foundation or Bitstream
Inc., respectively. For further information, contact: fonts at gnome dot
org.

Arev Fonts Copyright
------------------------------

Copyright (c) 2006 by Tavmjong Bah. All Rights Reserved.

Permission is hereby granted, free of charge, to any person obtaining
a copy of the fonts accompanying this license ("Fonts") and
associated documentation files (the "Font Software"), to reproduce
and distribute the modifications to the Bitstream Vera Font Software,
including without limitation the rights to use, copy, merge, publish,
distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to
the following conditions:

The above copyright and trademark notices and this permission notice
shall be included in all copies of one or more of the Font Software
typefaces.

The Font Software may be modified, altered, or added to, and in
particular the designs of glyphs or characters in the Fonts may be
modified and additional glyphs or characters may be added to the
Fonts, only if the fonts are renamed to names not containing either
the words "Tavmjong Bah" or the word "Arev".

This License becomes null and void to the extent applicable to Fonts
or Font Software that has been modified and is distributed under the
"Tavmjong Bah Arev" names.

The Font Software may be sold as part of a larger software package but
no copy of one or more of the Font Software typefaces may be sold by
itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL
TAVMJONG BAH BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.

Except as contained in this notice, the name of Tavmjong Bah shall not
be used in advertising or otherwise to promote the sale, use or other
dealings in this Font Software without prior written authorization
from Tavmjong Bah. For further information, contact: tavmjong @ free
. fr.
```
