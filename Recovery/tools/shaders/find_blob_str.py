# usage: find_blob_str.py <string> ...  -> shaders whose compiled blobs (per-variant parameter tables) mention the string
import UnityPy, sys, os, glob, lz4.block
root = "/Users/ezreal/Documents/game/gogotown/GGT_Data"
files = [root + "/globalgamemanagers.assets", root + "/resources.assets", root + "/sharedassets0.assets"] + glob.glob(root + "/StreamingAssets/aa/**/*.bundle", recursive=True)
want = [w.encode() for w in sys.argv[1:]]
for f in files:
    try: env = UnityPy.load(f)
    except Exception: continue
    for o in env.objects:
        if o.type.name != "Shader": continue
        try:
            d = o.read(); data = bytes(d.compressedBlob)
            blob = b"".join(lz4.block.decompress(data[a:a+c], uncompressed_size=u) for a, c, u in zip(d.offsets[0], d.compressedLengths[0], d.decompressedLengths[0]))
        except Exception as e: continue
        hit = [w.decode() for w in want if w in blob]
        if hit: print(os.path.basename(f)[:12], "|", d.m_ParsedForm.m_Name, "|", hit)
