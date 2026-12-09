#!/bin/zsh
# Genera los PDF de la serie a partir de fuente/*.html con Chrome sin interfaz.
#   El-arbol-de-dotnet.pdf    · herbario n.º 03
#   El-cuaderno-de-dotnet.pdf · cuaderno de campo n.º 04
# Uso: ./generar_pdf.sh   (desde cualquier carpeta)
# Necesita: Google Chrome, python3 con pypdf e internet (Google Fonts).
set -e
cd "$(dirname "$0")"
CHROME="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"

# 1. El número de afirmaciones verificadas sale del registro, no se escribe a mano.
N=$(grep -c '^- \[x\]' fuente/verificaciones.md)
echo "const VERIFICADAS = $N;" > fuente/verificaciones.js

# 2. HTML → PDF, y metadatos.
generar() {
  local html="$1" pdf="$2" titulo="$3"
  "$CHROME" --headless=new --disable-gpu --no-pdf-header-footer --virtual-time-budget=25000 \
    --print-to-pdf="$PWD/$pdf" "file://$PWD/fuente/$html" 2>/dev/null
  python3 - "$pdf" "$titulo" <<'PY'
import sys
from pypdf import PdfReader, PdfWriter
pdf, titulo = sys.argv[1], sys.argv[2]
r = PdfReader(pdf); w = PdfWriter(); w.append(r)
w.add_metadata({"/Title": titulo, "/Author": "cristian_"})
w.write(pdf)
print(f"Generado: {pdf} · {len(r.pages)} páginas")
PY
}
generar arbol-dotnet.html    El-arbol-de-dotnet.pdf    "El árbol de dotnet · herbario n.º 03"
generar cuaderno-dotnet.html El-cuaderno-de-dotnet.pdf "El cuaderno de dotnet · cuaderno de campo n.º 04"
echo "Afirmaciones verificadas en el registro: $N"
