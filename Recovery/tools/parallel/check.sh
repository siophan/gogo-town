#!/bin/zsh
# usage: check.sh <your scratch dir> <YourFilePrefix> [HelperClassName ...]
# 1) Compiles GGT.Recovery WITHOUT the other agents' in-progress files of this pass (their prefixes are in prefixes.txt), so only
#    your own errors show. Output dll: <scratch>/ggt-quick/GGT.Recovery.dll
# 2) If it compiles and class names are given: dry-runs the weaver into <scratch> (never touches shared Recovery outputs) and
#    prints how many [Restores] of each class were bound. Compare with the number of [Restores] attributes in that class.
SCR=$1; OWN=$2; shift 2
HERE=$(cd $(dirname $0) && pwd)
P=/Users/ezreal/Documents/game/gogotown_project
mkdir -p $SCR/Recovery $SCR/ggt-quick
[ -e $SCR/AuxiliaryFiles ] || ln -s $P/AuxiliaryFiles $SCR/AuxiliaryFiles
[ -e $SCR/ExportedProject ] || ln -s $P/ExportedProject $SCR/ExportedProject
cd $P/ExportedProject
RSP=$(ls -t Library/Bee/artifacts/*/GGT.Recovery.rsp | head -1)
OUT=$SCR/ggt-quick
DN=/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/Resources/Scripting/DotNetSdk
EXCL=$(grep -v "^$OWN\$" $HERE/prefixes.txt | grep . | sed 's/.*/\/&[^\/]*\\.cs$/' | paste -sd'|' -)
[ -z "$EXCL" ] && EXCL='^$'
{ grep -vE '^"Assets/|^-out:|^-refout:|^-generatedfilesout|^-errorlog' $RSP
  echo "-out:\"$OUT/GGT.Recovery.dll\""
  for a in Unity.Collections Unity.Mathematics Unity.Burst Unity.RenderPipelines.Core.Runtime Unity.RenderPipelines.Universal.Runtime; do grep -q "/$a.dll" $RSP || echo "-r:\"Library/ScriptAssemblies/$a.dll\""; done
  find Assets/Recovery -name '*.cs' | grep -vE "$EXCL" | sed 's/.*/"&"/'; } > $OUT/q.rsp
rm -f $OUT/GGT.Recovery.dll
$DN/dotnet $DN/sdk/8.0.318/Roslyn/bincore/csc.dll /noconfig @$OUT/q.rsp 2>&1 | grep -E 'error CS' | sort -u > $SCR/qc.log
if [ -s $SCR/qc.log ]; then echo "COMPILE ERRORS ($(wc -l < $SCR/qc.log)):"; head -60 $SCR/qc.log; exit 1; fi
echo "compile OK"
[ $# -eq 0 ] && exit 0
cd $SCR
~/.dotnet/dotnet $P/Recovery/tools/RuntimePatch/bin/Debug/net8.0/RuntimePatch.dll $P/Recovery/DWC.Core.compat.dll $OUT/GGT.Recovery.dll $SCR/weave.dll > $SCR/weave.log 2>&1
rc=$?
if [ $rc -ne 0 ]; then echo "WEAVER FAILED (exit $rc):"; grep -vE '^(RESTORED|TYPED|PUBLICIZE|BACKING|BASE CALL|STAGE2|STARTUP)' $SCR/weave.log | head -20; exit 1; fi
grep 'RESTORES ERROR' $SCR/weave.log | head -20
for c in "$@"; do echo "$c: bound $(grep -c "=> $c\." $SCR/weave.log)   (list: grep '=> $c\\.' $SCR/weave.log)"; done
