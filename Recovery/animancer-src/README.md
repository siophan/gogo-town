# Animancer.dll restored from native code

The exported `Assets/Plugins/Animancer.dll` (Animancer Pro 7.3) is a stub: every method body is a placeholder.
This folder is the stub decompiled to C# (`ilspycmd -p`), with method bodies being translated back from the game's
native code. It is compiled outside Unity into a drop-in `Animancer.dll` (same type and member names, so the script
references in prefabs and the references from `DWC.Core.dll` keep working).

- Original stub: `Recovery/backups/Assets/Plugins/Animancer.dll`
- Build: `TMPDIR=<scratch dir> Recovery/animancer-src/build.sh` prints `error CS` lines (empty = clean), output
  `<scratch dir>/animancer-build/Animancer.dll`. `--install` also copies it to `ExportedProject/Assets/Plugins/`.
- Native pseudo code per type: `Recovery/tools/anim_read.sh <TypeFile> [method] | python3 Recovery/tools/isil_brief.py`
  (files in `Recovery/isil-annotated-animancer/`, nested types `Outer_NestedType_Inner`, generic types keep the backtick:
  quote them, e.g. `'AnimancerTransition`1'`).
- Field offsets / vtable slots: `Recovery/tools/typeinfo.sh "Animancer.AnimancerNode"` (nested types use `+`).

Rules: bodies only. Never change a signature, a field (name, type, attributes), a base type or an attribute: Unity
serialization and the game assembly bind by name. Deviations from native are marked `// approx:`.
Not restored (still placeholders): see the list at the end of this file.

## Not restored
Types left as decompiled stubs (not used by the game's character animation path):
- `ControllerState`, `Float1ControllerState`, `Float2ControllerState`, `Float3ControllerState`, `ControllerTransition*`
  and their assets, `HybridAnimancerComponent`
- `PlayableAssetState`, `PlayableAssetTransition(Asset)`
- `DirectionalAnimationSet`, `DirectionalAnimationSet8`, `SpriteRendererTextureSwap`, `SoloAnimation`
- `Assets/Plugins/Animancer.FSM.dll` (separate assembly, untouched)

Everything else has its native body. Methods that are empty in these sources are empty in the native player build too
(`[Conditional]` assertions, `UNITY_EDITOR` helpers such as `SetNextGraphName`, `SetDebugName`, `Validate.*`,
`EditModePlay`). Known literal-native oddities kept on purpose: `AnimancerState.NormalizedTime` returns 0 when `Clip`
is null (so mixers report 0), `Sequence.CopyFrom` clears with a negative length when the target is longer,
`LazyStack(int)` is marked `// approx:` (unused).

Editor notes: the player build has no editor-only graph cleanup; graphs are destroyed by
`AnimancerComponent.OnDestroy` only. `build.sh` embeds the PDB so Unity shows line numbers.
