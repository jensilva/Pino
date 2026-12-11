#!/usr/bin/env bash
# Gera src/Pino.App/Assets/pino.ico (16..256 px) a partir do logo v6 claro sobre quadrado #16181D.
set -euo pipefail
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
glyph=$(sed -e 's/<svg[^>]*>//' -e 's#</svg>##' assets/logo/pino-light.svg)
cat > "$tmp/icon.svg" <<SVG
<svg width="256" height="256" viewBox="0 0 120 120" xmlns="http://www.w3.org/2000/svg">
<rect x="2" y="2" width="116" height="116" rx="26" fill="#16181D"/>
$glyph
</svg>
SVG
cp "$tmp/icon.svg" assets/logo/pino-icon.svg
for s in 16 24 32 48 64 256; do rsvg-convert -w $s -h $s "$tmp/icon.svg" -o "$tmp/$s.png"; done
convert "$tmp"/16.png "$tmp"/24.png "$tmp"/32.png "$tmp"/48.png "$tmp"/64.png "$tmp"/256.png src/Pino.App/Assets/pino.ico
rsvg-convert -w 512 -h 512 "$tmp/icon.svg" -o assets/logo/pino-icon-512.png
rm -rf "$tmp"
