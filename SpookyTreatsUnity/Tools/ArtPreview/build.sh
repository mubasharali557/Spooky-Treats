#!/bin/sh
# Compiles the art painters against Unity stubs and renders preview sheets into ./out
cd "$(dirname "$0")"
CSC="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
ART=$(cygpath -w "../../Assets/SpookyTreats/Scripts/Game/Art")
mkdir -p out
"$CSC" -nologo -optimize+ -out:ArtPreview.exe -r:System.Drawing.dll UnityStubs.cs Preview.cs PreviewSets.cs "-recurse:$ART\\*.cs" || exit 1
