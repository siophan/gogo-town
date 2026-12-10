#!/usr/bin/env python3
"""Compact an annotated ISIL dump for reading. Removes only well-defined il2cpp boilerplate:
raw disassembly, method metadata-init guards (Compare [flag],0 / JNE / init calls / Move [flag],1),
class-init guards (Compare [rcx+228],0 / JNE / class_init), GC write-barrier card marking,
and UnityEngine.Object op_Implicit init guards. Instruction numbers are preserved so jump
targets line up. Usage: isil_compact.py <annotated.txt> [method-substring] [--fields]"""
import re, sys

args = [a for a in sys.argv[1:] if not a.startswith('--')]
show_fields = '--fields' in sys.argv
src = open(args[0], encoding='utf-8', errors='replace').read().splitlines()
want = args[1] if len(args) > 1 else None

def body(l):
    s = l.strip()
    return s.split(' ', 1)[1] if ' ' in s else s

methods, cur = [], None
header = []
for line in src:
    if line.startswith('Method: '):
        cur = [line, None, []]; methods.append(cur); continue
    if cur is None:
        if line.startswith('Type: ') or show_fields: header.append(line)
        continue
    if line.startswith('Disassembly:'): cur[1] = 'asm'; continue
    if line.startswith('ISIL:'): cur[1] = 'isil'; continue
    if cur[1] == 'isil' and line.strip(): cur[2].append(line.strip())

out = list(header)
for name, _, ins in methods:
    if want and want not in name: continue
    keep = []
    i = 0
    while i < len(ins):
        b = body(ins[i])
        nb = body(ins[i + 1]) if i + 1 < len(ins) else ''
        m = re.match(r'Compare \[(0x18[0-9A-F]+)\], 0$', b)
        if m and nb.startswith('JumpIfNotEqual'):
            flag = m.group(1); j = i + 2
            while j < len(ins) and not body(ins[j]).startswith('Move [' + flag + '], 1'): j += 1
            if j < len(ins) and j - i < 40: i = j + 1; continue
        if re.match(r'Compare \[r(cx|ax|dx)\+228\], 0$', b) and nb.startswith('JumpIfNotEqual'):
            i += 2
            if i < len(ins) and 'il2cpp_runtime_class_init_actual' in ins[i]: i += 1
            continue
        if b.startswith('Compare [0x184F26B80], 0'):   # write barrier enabled?
            # skip the card-marking loop: up to the instruction the JumpIfEqual skips to
            mj = re.match(r'JumpIfEqual \{(\d+)\}', nb)
            if mj:
                target = int(mj.group(1)); j = i + 2
                while j < len(ins) and int(ins[j].split(' ', 1)[0]) < target: j += 1
                # keep stores that are interleaved (the store itself precedes this compare or follows)
                stores = [x for x in ins[i + 2:j] if re.match(r'\d+ Move \[r\w+\+\d+\], r\w+$', x) and '+' in x]
                keep.extend(stores)
                i = j; continue
        if b == 'Or stack:0x0, stack:0x0, 0': i += 1; continue
        keep.append(ins[i]); i += 1
    # drop now-unreferenced UnityEngine.Object typeof loads used only for init
    out.append('')
    out.append(name)
    out.extend('  ' + k for k in keep if body(k) != 'Move rcx, typeof(UnityEngine.Object)')
print('\n'.join(out))
