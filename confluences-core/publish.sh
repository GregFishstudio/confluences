#!/usr/bin/env bash
# Compile une application pour la mise en ligne (Jelastic) sans installer .NET :
# le SDK .NET 6 tourne dans un conteneur Docker.
#
# Usage : ./publish.sh api | mvc | idp | all
# Résultat : publish_api.zip, publish_mvc.zip, publish_idp.zip dans confluences-core/
set -euo pipefail
cd "$(dirname "$0")"

publier() {
  local nom="$1" projet="$2"
  local tmp=".publish_tmp_$nom"

  echo "=== $nom ==="
  rm -rf "$tmp" "publish_$nom.zip"

  docker run --rm \
    -v "$PWD":/src -w /src \
    -u "$(id -u):$(id -g)" -e HOME=/tmp -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    mcr.microsoft.com/dotnet/sdk:6.0 \
    dotnet publish "$projet" -c Release -o "$tmp" /p:UseAppHost=false

  (cd "$tmp" && zip -qr "../publish_$nom.zip" .)
  rm -rf "$tmp"
  echo "OK : publish_$nom.zip est prêt."
}

case "${1:-}" in
  api) publier api src/Api/Api.csproj ;;
  mvc) publier mvc src/mvc/mvc.csproj ;;
  idp) publier idp src/IdentityServerAspNetIdentity/IdentityServerAspNetIdentity.csproj ;;
  all)
    publier api src/Api/Api.csproj
    publier mvc src/mvc/mvc.csproj
    publier idp src/IdentityServerAspNetIdentity/IdentityServerAspNetIdentity.csproj
    ;;
  *) echo "Usage : ./publish.sh api | mvc | idp | all"; exit 1 ;;
esac
