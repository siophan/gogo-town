#!/bin/zsh
# Builds Animancer.dll from the restored sources (no Unity needed).
# usage: Recovery/animancer-src/build.sh [--install]   (prints error lines; --install copies into Assets/Plugins)
cd "$(dirname $0)"
U=/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents
DN=$U/Resources/Scripting/DotNetSdk
OUT=${TMPDIR:-/tmp}/animancer-build; mkdir -p $OUT
{ echo "-target:library"; echo "-nostdlib+"; echo "-langversion:latest"; echo "-unsafe+"; echo "-nowarn:CS0169,CS0649,CS0414,CS0108,CS0114,CS0067,CS0660,CS0661,CS0659,CS8632"
  echo "-debug:embedded"; echo "-optimize-"; echo "-define:UNITY_2019_1_OR_NEWER;UNITY_2021_1_OR_NEWER"
  echo "-out:\"$OUT/Animancer.dll\""
  echo "-r:\"$U/Resources/Scripting/UnityReferenceAssemblies/unity-4.8-api/Facades/netstandard.dll\""
  for m in mscorlib System System.Core; do echo "-r:\"$U/Resources/Scripting/UnityReferenceAssemblies/unity-4.8-api/$m.dll\""; done
  for m in CoreModule AnimationModule IMGUIModule DirectorModule; do echo "-r:\"$U/Resources/Scripting/Managed/UnityEngine/UnityEngine.$m.dll\""; done
  find . -name '*.cs' | sed 's/.*/"&"/'; } > $OUT/a.rsp
$DN/dotnet $DN/sdk/8.0.318/Roslyn/bincore/csc.dll /noconfig @$OUT/a.rsp 2>&1 | grep -E 'error CS' | sort -u
rc=${pipestatus[1]}
if [[ $rc == 0 && "$1" == "--install" ]]; then
  cp $OUT/Animancer.dll ../../ExportedProject/Assets/Plugins/Animancer.dll && echo "installed Animancer.dll"
fi
exit $rc
