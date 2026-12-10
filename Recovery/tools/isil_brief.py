#!/usr/bin/env python3
"""Second-pass condenser over isil_read.sh output (stdin): drops metadata-init blocks, NRE/throw tails,
and shortens annotations. usage: tools/isil_read.sh T [m] | python3 tools/isil_brief.py"""
import re, sys
out=[]; skip=False
for line in sys.stdin:
    line=line.rstrip('\n')
    if line.startswith('Method:') or line.startswith('Type:') or not line.strip():
        skip=False; out.append(line); continue
    if re.search(r'Compare \[0x184F2[0-9A-F]{4}\], 0',line): skip=True; continue
    if skip:
        if re.search(r'Move \[0x184F2[0-9A-F]{4}\], 1',line): skip=False
        elif re.search(r'^\s+\d+ Move r\w+, (rcx|rdx|r8|r9)$',line): out.append(line)
        elif 'JumpIfNotEqual' in line: pass
        continue
    if re.search(r'Call 0x1804BA9(C0|D0|B0)',line): continue          # NRE / index / etc throws
    if 'Call 0x1804BA560' in line or 'Call 0x1804BA980' in line: continue
    if 'il2cpp_codegen_object_new' in line: continue
    line=re.sub(r'\[0x18[0-9A-F]{7}\]\s+; \[[0-9A-F]+\]=(\w+):',r'<\1:',line)
    line=re.sub(r'    ; \[[0-9A-F]+\]=(\w+):',r'    ; \1:',line)
    line=re.sub(r'(    ; [^|]{0,110})[^|]*\|.*$',r'\1 |..',line)
    line=line.replace('System.Collections.Generic.','').replace('UnityEngine.InputSystem.','IS.').replace('Core.Input.Wrapper.','').replace('System.','')
    out.append(line)
print('\n'.join(out))
