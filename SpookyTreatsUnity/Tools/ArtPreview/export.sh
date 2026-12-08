#!/bin/sh
# Builds WebExport.exe (levels + sprites for the web game) against the Unity stubs and runs it.
# Usage: sh export.sh <outDir> [webRoot]
#   With webRoot (the folder holding package.json), the levels are copied into src/game/data and the sprites are
#   converted to WebP into public/game (needs Python with Pillow).
cd "$(dirname "$0")"
CSC="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
ART=$(cygpath -w "../../Assets/SpookyTreats/Scripts/Game/Art")
CORE=$(cygpath -w "../../Assets/SpookyTreats/Scripts/Core")
"$CSC" -nologo -optimize+ -nowarn:1668 -out:WebExport.exe -r:System.Drawing.dll UnityStubs.cs WebExport.cs "-recurse:$ART\*.cs" "-recurse:$CORE\*.cs" || exit 1
./WebExport.exe "$1" || exit 1
if [ -n "$2" ]; then
  cp "$1/levels.js" "$2/src/game/data/levels.js" || exit 1
  python "$2/scripts/to-webp.py" "$1/img" "$2/public/game" || exit 1
fi
