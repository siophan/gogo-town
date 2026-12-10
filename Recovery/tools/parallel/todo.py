#!/usr/bin/env python3
"""usage: python3 todo.py <regex on full type name> [-v]
Lists, per type, the methods that are still placeholders (not a key of `methods` in Recovery/method-recovery-progress.json)
with their native ISIL size (lines in the raw dump). -v lists every method, otherwise only counts + the todo list.
Type names use '/' for nested types, as in the progress JSON. Methods of generic types may be missing from the JSON even when
restored: grep Assets/Recovery for the method name before trusting a 'todo' on a generic type. Judges by method NAME only, so an
unrestored overload of a restored name is not listed."""
import json,os,re,sys,collections
P='/Users/ezreal/Documents/game/gogotown_project/Recovery'
done=collections.defaultdict(set)
for k in json.load(open(P+'/method-recovery-progress.json'))['methods']:
    m=re.match(r'\S+ (.+?)::(.+)$',k)
    if m: done[m.group(1)].add(m.group(2).split('(')[0])
pat=re.compile(sys.argv[1]); verbose='-v' in sys.argv
for f in sorted(os.listdir(P+'/isil-annotated')):
    if not f.endswith('.txt') or os.path.isdir(os.path.join(P,'isil-annotated',f)): continue
    lines=open(os.path.join(P,'isil-annotated',f),errors='replace').read().split('\n')
    if not lines or not lines[0].startswith('Type: '): continue
    t=lines[0][6:].strip()
    if not pat.search(t): continue
    idx=[i for i,l in enumerate(lines) if l.startswith('Method: ')]
    todo=[];n=0
    for j,i in enumerate(idx):
        end=idx[j+1] if j+1<len(idx) else len(lines)
        sig=lines[i][8:]; name=re.search(r'(\S+)\(',sig).group(1) if '(' in sig else sig
        n+=1
        if name not in done[t] and name not in done[t.replace('+','/')]: todo.append((end-i,sig))
    print(f'{t}  [{f}]  methods={n} todo={len(todo)} todoLines={sum(x[0] for x in todo)}')
    for s,sig in todo: print(f'    {s:6d}  {sig}')
