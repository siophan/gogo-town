#!/bin/zsh
# Fast compile check of GGT.Recovery (no Unity): reuses Unity's last rsp, regenerates the source list.
# usage: Recovery/tools/quick_compile.sh   (prints error lines; exit 0 = clean)
cd "$(dirname $0)/../../ExportedProject"
RSP=$(ls -t Library/Bee/artifacts/*/GGT.Recovery.rsp | head -1)
OUT=${TMPDIR:-/tmp}/ggt-quick; mkdir -p $OUT
DN=/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/Resources/Scripting/DotNetSdk
{ grep -vE '^"Assets/|^-out:|^-refout:|^-generatedfilesout|^-errorlog' $RSP
  echo "-out:\"$OUT/GGT.Recovery.dll\""
  for a in Unity.Collections Unity.Mathematics Unity.Burst Unity.RenderPipelines.Core.Runtime Unity.RenderPipelines.Universal.Runtime; do grep -q "/$a.dll" $RSP || echo "-r:\"Library/ScriptAssemblies/$a.dll\""; done
  find Assets/Recovery -name '*.cs' | sed 's/.*/"&"/'; } > $OUT/q.rsp
$DN/dotnet $DN/sdk/8.0.318/Roslyn/bincore/csc.dll /noconfig @$OUT/q.rsp 2>&1 | grep -E 'error CS' | sort -u
exit ${pipestatus[1]}
