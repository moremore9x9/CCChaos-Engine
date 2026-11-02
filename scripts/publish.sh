#!/usr/bin/env bash
set -euo pipefail

repository_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repository_dir"
if (( $# > 1 )); then
    printf 'Uso: scripts/publish.sh [diretório de saída novo]\n' >&2
    exit 2
fi
release_dir="${1:-$repository_dir/artifacts/release}"
if [[ -e "$release_dir" ]]; then
    printf 'A saída já existe: %s. Escolha outro diretório para evitar arquivos obsoletos.\n' "$release_dir" >&2
    exit 2
fi
# O SDK vem de global.json; a versão do runtime acompanha a distribuição já validada nesta máquina.
runtime_version=10.0.14
dotnet tool restore
mkdir -p -- "$release_dir"
release_dir="$(cd -- "$release_dir" && pwd)"
for runtime_id in linux-x64 win-x64; do
    dotnet publish src/CCChaos.Game/CCChaos.Game.csproj --configuration Release --runtime "$runtime_id" \
        --self-contained true --output "$release_dir/$runtime_id" \
        -p:RuntimeFrameworkVersion="$runtime_version" -p:PublishTrimmed=false \
        -p:PublishSingleFile=false -p:PublishReadyToRun=false -m:1
    # O SDK não copia estes avisos do runtime pack automaticamente para a publicação.
    package_root="$(dotnet msbuild src/CCChaos.Game/CCChaos.Game.csproj -nologo -getProperty:NuGetPackageRoot)"
    runtime_pack="$package_root/microsoft.netcore.app.runtime.$runtime_id/$runtime_version"
    cp -- "$runtime_pack/LICENSE.TXT" "$release_dir/$runtime_id/DOTNET-LICENSE.txt"
    cp -- "$runtime_pack/THIRD-PARTY-NOTICES.TXT" "$release_dir/$runtime_id/DOTNET-NOTICES.txt"
done
# Manifestos usam caminhos relativos; não incluem timestamps ou o próprio manifesto.
for runtime_id in linux-x64 win-x64; do
    (
        cd "$release_dir/$runtime_id"
        find . -type f -print0 | LC_ALL=C sort -z | xargs -0 sha256sum > "$release_dir/$runtime_id.sha256"
    )
done
printf 'Publicação concluída: %s\n' "$release_dir"
