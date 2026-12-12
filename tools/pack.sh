#!/usr/bin/env bash
# Publica o Pino e gera o instalador Releases/Pino-win-Setup.exe com Velopack.
# Uso: tools/pack.sh [versão]   (padrão: versão do Pino.App.csproj)
set -euo pipefail
cd "$(dirname "$0")/.."
version="${1:-$(grep -oP '(?<=<Version>)[^<]+' src/Pino.App/Pino.App.csproj)}"
rm -rf publish Releases
dotnet publish src/Pino.App -c Release -o publish -p:Version="$version"
vpk "[win]" pack --packId Pino --packVersion "$version" --packDir publish --mainExe Pino.exe \
  --icon src/Pino.App/Assets/pino.ico --splashImage assets/logo/pino-icon-512.png --packTitle Pino --packAuthors "Pino" --outputDir Releases
ls -la Releases
