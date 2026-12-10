#!/usr/bin/env python3
"""Copy the original material keywords (lost when materials were moved to GGT/VertexColorLit) into
float flags the stand-in shader reads. Source of truth: AuxiliaryFiles/mat_backup (pre-conversion).
Idempotent. Run from the project root (parent of ExportedProject) with Unity closed."""
import os, re, sys, collections
STANDIN = "17dd9b8e28b0f4b13809f9267812d8b9"
root = "AuxiliaryFiles/mat_backup"
dry = "--dry" in sys.argv
guid2name = {}
for base in ["ExportedProject/Assets", "AuxiliaryFiles/quarantine_shaders", "AuxiliaryFiles/quarantine"]:
    for dp, dn, fn in os.walk(base):
        for f in fn:
            if not f.endswith(".shader.meta"): continue
            m = re.search(r"guid: ([0-9a-f]+)", open(os.path.join(dp, f)).read())
            sp = os.path.join(dp, f[:-5])
            if m and os.path.exists(sp):
                mm = re.search(r'Shader "([^"]+)"', open(sp, errors="ignore").read(2000))
                if mm: guid2name.setdefault(m.group(1), mm.group(1))
stats = collections.Counter()
for dp, dn, fn in os.walk(root):
    for f in fn:
        if not f.endswith(".mat"): continue
        bpath = os.path.join(dp, f)
        cur = os.path.join("ExportedProject", os.path.relpath(bpath, root))
        if not os.path.exists(cur): stats["missing"] += 1; continue
        s = open(cur, encoding="utf-8", errors="surrogateescape").read()
        if ("guid: " + STANDIN) not in s[:4000]: continue
        b = open(bpath, errors="ignore").read()
        g = re.search(r"m_Shader: \{fileID: \d+, guid: ([0-9a-f]+)", b)
        name = guid2name.get(g.group(1), "") if g else ""
        kws = re.search(r"m_ValidKeywords:(.*?)\n  m_InvalidKeywords", b, re.S)
        k = set(re.findall(r"- (\S+)", kws.group(1))) if kws else set()
        dwc = name.startswith("Shader Graphs/DWC_")
        flags = {"_GGTMode": 1 if dwc else 0}
        if dwc:
            flags.update({
                "_UseVertexColor": int("_USEVERTEXCOLOR" in k),
                "_UseTriMask": int("_USETRICOLORMASKING" in k),
                "_UseAlbedoMap": int("_USEALBEDOMAP" in k),
                "_UseSkin": int("_SUPPORTSKINSHADING" in k and name.endswith("DWC_PBRStandardNPC")),
                "_PostMulAlbedo": int("_USEPOSTMULALBEDOCOLOR" in k),
                "_AlphaTest": int("_ALPHATEST_ON" in k),
            })
        m = re.search(r"(    m_Floats:)(.*?)(\n    m_Colors:)", s, re.S)
        if not m: stats["no floats block"] += 1; continue
        body = m.group(2)
        entries = collections.OrderedDict(re.findall(r"\n    - (\S+): (\S+)", body))
        before = dict(entries)
        for kk, vv in flags.items(): entries[kk] = str(vv)
        if entries == before: stats["unchanged"] += 1; continue
        new = "".join("\n    - %s: %s" % (a, c) for a, c in sorted(entries.items()))
        s2 = s[:m.start()] + m.group(1) + new + m.group(3) + s[m.end():]
        if not dry: open(cur, "w", encoding="utf-8", errors="surrogateescape").write(s2)
        stats["patched dwc" if dwc else "patched legacy"] += 1
print(dict(stats))
