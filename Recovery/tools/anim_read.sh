#!/bin/zsh
# Same as isil_read.sh, for the Animancer library: tools/anim_read.sh <TypeFile> [method-substring]
cd "$(dirname $0)/.."
python3 tools/isil_compact.py isil-annotated-animancer/$1.txt ${2:-} | grep -vE "initialize_runtime_metadata|^  [0-9]+ (ShiftStack|Move stack:0x[0-9A-F]+, (r[a-z0-9]+|xmm[0-9]+)$|Move (r[a-z0-9]+|xmm[0-9]+), stack:0x[0-9A-F]+$)|Interrupt$|Compare \[0x184F26B80\]|\[0x184F85C40\]|ShiftRight r8|ShiftRight rax, 6|And r8, r8|bts|^  [0-9]+ Nop$|LoadAddress rcx, \[0x184D47A18\]|0x462E0|^  [0-9]+ Move rax, \[rdx\]$|^  [0-9]+ Compare rax, \[rdx\]$|^  [0-9]+ Move \[rdx\], rcx$|^  [0-9]+ Move rcx, rax$|LoadAddress rdx, \[r(cx|si)\+rax\*8\]|^  [0-9]+ Move rax, r8$|LoadAddress r8, \[r[a-z0-9]+\+[0-9]+\]$|^  [0-9]+ Add r8, r8, [0-9]+$|LoadAddress rsi, \[0x184F3F960\]"
