# CCChaos Engine

Toolkit 2D pequeno sobre MonoGame, acompanhado de uma demonstração separada. Mecânicas de gênero e conteúdo pertencem ao jogo; a engine oferece apenas infraestrutura reutilizável.

**Estado:** Fase 0, plano aprovado em 01/11/2026; validação operacional e registro Git pendentes. Ainda não existem solução, engine ou jogo executável. Consulte [o progresso](docs/PROGRESS.md), [a arquitetura](docs/ARCHITECTURE.md) e [as decisões aprovadas](docs/DECISIONS.md).

## Preparação do Manjaro

Inspeção em 01/11/2026: SDK .NET ausente no ambiente de execução; VS Code Microsoft 1.139.1 instalado via Flatpak; Mesa e ferramentas gráficas já instalados. Nenhum pacote foi instalado nesta sessão. A instalação das dependências propostas está aprovada; os comandos abaixo precisam ser executados no terminal do host, pois este ambiente tem restrições de escrita e acesso à rede.

```sh
sudo pacman -Syu --needed dotnet-sdk-10.0
dotnet --info
dotnet --list-sdks
dotnet --list-runtimes
dotnet new install MonoGame.Templates.CSharp@3.8.6
dotnet new list mg
```

O banco local do pacman contém `dotnet-sdk-10.0` na versão de pacote `10.0.11.sdk111-1`. Isso não substitui a leitura de `dotnet --version`: a versão exata do SDK será fixada em `global.json`, com `rollForward: disable` e `allowPrerelease: false`, após a instalação e validação. Atualizações serão explícitas; o SDK fixado precisa continuar instalado.

Para verificar gráficos na sessão local:

```sh
sudo pacman -Syu --needed mesa mesa-utils libglvnd
printenv XDG_SESSION_TYPE WAYLAND_DISPLAY DISPLAY
lspci -nnk -d ::03xx
glxinfo -B
eglinfo -B
```

Não é necessário instalar Wine para o escopo inicial, que não inclui shaders `.fx` próprios. Não instalar workloads Android nesta fase.

## Editor

O Flatpak existente contém a distribuição Microsoft, reempacotada pelo Flathub; não é Code OSS. Entretanto, o SDK do host não fica automaticamente disponível ao processo das extensões dentro do Flatpak. Um terminal com `host-spawn` resolve comandos do terminal, mas não comprova funcionamento do debugger ou C# Dev Kit. Essa limitação é descrita pelo [mantenedor do pacote](https://github.com/flathub/com.visualstudio.code).

Uso aprovado em 01/11/2026: instalar também o arquivo oficial Linux x64 do VS Code fora do Flatpak, para usar o SDK do host. Para instalar sem substituir o editor existente, em um caminho novo:

```sh
mkdir -p "$HOME/.local/opt"
curl --fail --location --output /tmp/ccchaos-vscode.tar.gz 'https://update.code.visualstudio.com/latest/linux-x64/stable'
mkdir "$HOME/.local/opt/ccchaos-vscode"
tar -xzf /tmp/ccchaos-vscode.tar.gz --strip-components=1 -C "$HOME/.local/opt/ccchaos-vscode"
"$HOME/.local/opt/ccchaos-vscode/bin/code" --version
"$HOME/.local/opt/ccchaos-vscode/bin/code" --install-extension ms-dotnettools.csdevkit
```

`mkdir` deve falhar se o destino já existir; não extraia sobre uma instalação existente sem inspecioná-la. O endpoint baixa a versão estável disponível no momento. Registre a versão efetivamente instalada. O [guia oficial Linux](https://code.visualstudio.com/docs/setup/linux) apresenta as distribuições disponíveis. O pacote Manjaro `code` é Code OSS; não é a alternativa proposta para C# Dev Kit.

## Validação pendente do toolchain

Antes da Fase 1, fazer um experimento descartável fora de `src/`, com um template `mgdesktopgl` 3.8.6 retargetado para `net10.0`. Fixar os pacotes oficiais em 3.8.6, sem curingas. Criar/restaurar um manifesto local com o MGCB clássico; se os templates já o fornecerem, reutilizá-lo.

Comandos para um manifesto novo, na pasta do experimento:

```sh
dotnet new tool-manifest
dotnet tool install --local dotnet-mgcb --version 3.8.6 --allow-roll-forward
dotnet tool install --local dotnet-mgcb-editor --version 3.8.6 --allow-roll-forward
dotnet tool restore
dotnet tool list --local
```

O pacote [dotnet-mgcb 3.8.6](https://www.nuget.org/packages/dotnet-mgcb/3.8.6) mira .NET 8; isso não prova execução automática com apenas o runtime 10. `--allow-roll-forward`, [opção oficial do SDK](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-install), permite testar essa combinação sem instalar outro runtime. Se ela falhar, registrar o erro e pedir uma decisão antes de adicionar runtime ou trocar o pipeline.

O experimento deve compilar um PNG original e uma SpriteFont DejaVu Sans com caracteres U+0020–U+00FF, carregar ambos e encerrar sem exceção. Um `.mgcb` vazio não valida processamento de assets. Registrar versões, saída do build e resultado da execução. A fonte deve vir de um arquivo conhecido, não de resolução implícita pelo nome instalado no sistema.

## Compilar, testar e executar

Comandos previstos **somente após o bootstrap da Fase 1**; ainda não funcionam nesta pasta:

```sh
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore
dotnet test --solution CCChaos.sln -c Debug
dotnet run --project src/CCChaos.Game
dotnet run --project src/CCChaos.Game -- --frames 120
```

`--frames` será implementado na Fase 1 e contará chamadas de `Draw`, sem confundir frames com updates. Os testes usarão xUnit v3 com Microsoft Testing Platform; o runner será explicitamente selecionado no `global.json`.

## Assets e licenças

Nenhum asset foi incorporado. Sprites e padrões de teste iniciais serão originais. Fonte proposta: **DejaVu Sans**, do [projeto DejaVu Fonts](https://dejavu-fonts.github.io/), com [licença Bitstream Vera, alterações DejaVu em domínio público e avisos Arev quando aplicáveis](https://dejavu-fonts.github.io/License.html). Ao incorporar a fonte, preservar os avisos completos da distribuição neste README e registrar o arquivo e a versão exatos. A máquina tem `ttf-dejavu 2.37+18+g9b5d1b2f-8`; essa instalação ainda não é um asset versionado do jogo.
