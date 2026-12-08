#!/bin/sh
# Type-checks every runtime script (Core + Game + EditMode tests) against the Unity API stubs with Roslyn at C# 9.
# Usage: sh check.sh                                   (legacy Input Manager branch)
#        DEFINES=-define:ENABLE_INPUT_SYSTEM sh check.sh  (new Input System branch)
#        DEFINES=-define:UNITY_ANDROID sh check.sh        (Android-only code, e.g. haptics)
# Needs the Roslyn csc from Visual Studio Build Tools; Unity itself is not required.
cd "$(dirname "$0")"
CSC="/c/Program Files (x86)/Microsoft Visual Studio/18/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe"
S="../../Assets/SpookyTreats/Scripts"
"$CSC" -nologo -langversion:9.0 -nullable:disable -t:library -warn:4 $DEFINES \
  -out:"$(cygpath -w "${TEMP:-/tmp}")\\spooky_check.dll" \
  UnityApiStubs.cs InputSystemStubs.cs NUnitStub.cs \
  -recurse:"$(cygpath -w "$S/Core")\\*.cs" \
  -recurse:"$(cygpath -w "$S/Game")\\*.cs" \
  "$(cygpath -w ../../Assets/SpookyTreats/Tests/Editor/CoreRulesTests.cs)" \
  && echo "COMPILE OK"
