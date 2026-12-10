#!/bin/zsh
# Disassemble + annotate native methods by name: tools/objdis.sh "Core.States.GameState_Run_In::DoUpdate" [out.txt]
cd "$(dirname $0)/.."
G=/Users/ezreal/Documents/game/gogotown
V=(tools/dotnet/dotnet tools/VTableDump/bin/out/VTableDump.dll)
tmp=$(mktemp); out=${2:-/dev/stdout}
$V range $G/GameAssembly.dll $G/GGT_Data/il2cpp_data/Metadata/global-metadata.dat 6000.0.62f1 "$1" 2>/dev/null | grep "^0x" | while read s e n; do
  echo "=== $n @ $s" >> $tmp
  objdump -d --no-show-raw-insn --start-address=$s --stop-address=$e $G/GameAssembly.dll | tail -n +7 >> $tmp
done
$V objdump $G/GameAssembly.dll $G/GGT_Data/il2cpp_data/Metadata/global-metadata.dat 6000.0.62f1 $tmp $out 2>/dev/null
rm -f $tmp
