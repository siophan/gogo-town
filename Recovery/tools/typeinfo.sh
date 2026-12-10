#!/bin/zsh
# Print il2cpp field offsets and vtable slots for the given type names (dotted nested names).
# usage: tools/typeinfo.sh Core.Player.PlayerManager Core.Input.Wrapper.PlayerWrapper_Local ...
cd "$(dirname $0)/.."
G=/Users/ezreal/Documents/game/gogotown
TMP=$(mktemp -d "${TMPDIR:-/tmp}/typeinfo.XXXX")
for t in "$@"; do echo "Type: $t"; done > $TMP/q.txt
tools/dotnet/dotnet tools/VTableDump/bin/out/VTableDump.dll annotate $G/GameAssembly.dll $G/GGT_Data/il2cpp_data/Metadata/global-metadata.dat 6000.0.62f1 $TMP $TMP/q.txt >/dev/null
grep -v "  FIELD .*\(Object\|MonoBehaviour\|Component\|Behaviour\)\.\(m_CachedPtr\|kInstanceID\|OffsetOf\|objectIsNull\|cloneDestroyed\|m_CancellationTokenSource\)" $TMP/q.txt
rm -rf $TMP
