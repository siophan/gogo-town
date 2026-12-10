#!/usr/bin/env python3
# Compact annotated objdump output: drop metadata-init boilerplate, map known singleton getter stubs.
import re,sys,json,os
stubs=json.load(open(os.path.join(os.path.dirname(__file__),'singleton_stubs.json'))) if os.path.exists(os.path.join(os.path.dirname(__file__),'singleton_stubs.json')) else {}
for l in open(sys.argv[1]):
    if re.search(r'\tlock$|orl\t(\$0x0|%e[a-z]+), \(%rsp\)|DllCanUnloadNow\+0xd8a0', l): continue
    l=re.sub(r' <il2cpp\+0x[0-9a-f]+>','',l); l=re.sub(r'[ \t]+',' ',l).rstrip()
    m=re.search(r'callq 0x(18[0-9a-f]{7})',l)
    if m and m.group(1) in stubs: l+=' ; SINGLETON '+stubs[m.group(1)]
    print(l[:230])
