#!/usr/bin/env python3
"""Read bytes at virtual addresses from GameAssembly.dll. usage: pe_read.py <va-hex> [str|f32|u32|hex] [len]"""
import struct, sys
P='/Users/ezreal/Documents/game/gogotown/GameAssembly.dll'
d=open(P,'rb').read()
pe=struct.unpack_from('<I',d,0x3c)[0]; nsec=struct.unpack_from('<H',d,pe+6)[0]; opt=struct.unpack_from('<H',d,pe+20)[0]
base=struct.unpack_from('<Q',d,pe+24+24)[0]; secs=pe+24+opt
def off(va):
    rva=va-base
    for i in range(nsec):
        s=secs+40*i; vsz,vaddr,rsz,raw=struct.unpack_from('<IIII',d,s+8)
        if vaddr<=rva<vaddr+max(vsz,rsz): return raw+rva-vaddr
    raise SystemExit('va not mapped')
va=int(sys.argv[1],16); kind=sys.argv[2] if len(sys.argv)>2 else 'hex'; n=int(sys.argv[3]) if len(sys.argv)>3 else 16
o=off(va)
if kind=='str': print(d[o:d.index(b'\0',o)].decode('latin1'))
elif kind=='f32': print(struct.unpack_from('<f',d,o)[0])
elif kind=='u32': print(struct.unpack_from('<I',d,o)[0])
else: print(d[o:o+n].hex())
