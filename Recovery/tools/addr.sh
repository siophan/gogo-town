#!/bin/zsh
# Resolve native code addresses to method names: tools/addr.sh 180A068B0 ...
cd "$(dirname $0)/.."
G=/Users/ezreal/Documents/game/gogotown
tools/dotnet/dotnet tools/VTableDump/bin/out/VTableDump.dll addr $G/GameAssembly.dll $G/GGT_Data/il2cpp_data/Metadata/global-metadata.dat 6000.0.62f1 "$@" 2>/dev/null | grep " = "
