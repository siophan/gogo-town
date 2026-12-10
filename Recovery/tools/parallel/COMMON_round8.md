# GoGo Town method recovery: shared brief for parallel pass 8 (2026-12-05)

You are one of sixteen agents, each restoring one area of placeholder methods in parallel. Read this file fully, then the memory file
`/Users/ezreal/.claude/projects/-Users-ezreal-Documents-game-gogotown/memory/ggt-method-recovery-workflow.md` (conventions and
every gotcha found so far; it is long and all of it applies), then start on your area.

## What this is
`/Users/ezreal/Documents/game/gogotown_project` is a Unity 6 project exported from the shipped game GoGo Town. The game assembly
DWC.Core was exported with empty placeholder method bodies. We restore each method by reading the game's native code (IL2CPP,
dumped as ISIL pseudo-assembly) and writing the equivalent C# as a static helper tagged `[Restores("Full.Type/Nested","Method")]`
in `ExportedProject/Assets/Recovery/**`. A weaver later forwards the placeholder body to the helper. 21002 of 33043 are done.
All paths below are relative to `/Users/ezreal/Documents/game/gogotown_project` (cd there; do not rely on cwd persisting).
TOOLS = `Recovery/tools/parallel` (this brief, todo.py, check.sh, your todo list).
SCRATCH = `/private/tmp/claude-501/-Users-ezreal-Documents-game-gogotown/fcfb05a8-e874-449c-93e7-52040564ed66/scratchpad/par`

## Hard rules
1. Write ONLY your own source file(s): `ExportedProject/Assets/Recovery/<folder>/<YourPrefix>*.cs` (prefix and folder are in your
   task). Never edit any other file under `Assets/` or `Recovery/` (tools, logs, json, other agents' files, existing Restored*.cs).
   Temporary files go in your scratch dir `SCRATCH/<your id>/` only.
2. Do NOT launch Unity, do NOT run `Recovery/claude_rebuild.py`, no git, no installing software, no network.
3. No cheats, debug features, probes or logging in the restored code: only what the native code does.
4. If something outside your area is still a placeholder: just call it (the game method itself, never another agent's helper
   class). It will work once someone restores it. If it is a tiny leaf (a few lines) that blocks you and belongs to no area of this
   pass, you may restore it in your file; list it in your report (duplicates are resolved at integration).
5. Never add a `[Restores]` for a method that is already restored (check with todo.py and grep, below): duplicate bindings fail
   the build. Auto-property accessors already work in the baseline: do not restore them.

## Tools
- Your todo list: `TOOLS/todo_<area>.txt` (native line count + signature of every still-placeholder method per type). Re-create
  or widen with `python3 TOOLS/todo.py '<regex on full type name>'` (nested types print as `Outer+Inner`; in `[Restores]` write
  `Outer/Inner`). A method counts as restored when it is a key of `methods` in `Recovery/method-recovery-progress.json` (key form
  `System.Void Core.Sim.Systems.LogicSystem::TickInternal()`); for generic types also `grep -rn '"MethodName"' ExportedProject/Assets/Recovery`.
  todo.py judges by method NAME only: an unrestored overload of an already restored name is not listed, and a listed overload may
  share its name with a restored one. Grep `ExportedProject/Assets/Recovery` for the method name before each overload.
- Read native code: `Recovery/tools/isil_read.sh '<TypeFile>' '<method substring>' | python3 Recovery/tools/isil_brief.py`
  (TypeFile = file name in `Recovery/isil-annotated/` without `.txt`; nested = `Outer_NestedType_Inner`; generics keep the backtick,
  so quote). EVERY type of the game is annotated there. The brief pass hides bare conditional jumps and init noise: when a
  branch direction or loop shape is unclear, re-read that method without `| python3 ...isil_brief.py`, or fully raw with
  `python3 Recovery/tools/isil_compact.py Recovery/isil-annotated/<TypeFile>.txt '<method>'`.
- Field offsets of a type: `Recovery/tools/typeinfo.sh <Full.Type.Name>` (does not find nested types: read the `FIELD` lines at the
  top of the annotated ISIL file, or use ilspycmd). Address -> method name: `Recovery/tools/addr.sh <hex>`.
- Exact C# signatures / enum names / generated accessors of the placeholder types:
  `cd /Users/ezreal/Documents/game/gogotown_project && DOTNET_ROOT=$PWD/Recovery/tools/dotnet PATH=$PWD/Recovery/tools/dotnet:$PATH Recovery/tools/ilspy/ilspycmd -t <Full.Type> Recovery/DWC.Core.public.dll`
  (nested: `Outer+Inner`). Save big outputs to your scratch dir and grep them instead of re-running.
- Float / string constants (ISIL loses them): `Recovery/tools/objdis.sh "<Type::Method>" <outfile>` then
  `python3 Recovery/tools/objclean.py <outfile>` (one out file per call; `"Outer+Inner::"` dumps a whole nested type), then
  `python3 Recovery/tools/pe_read.py <va> f32|str`.
- Compile + binding check (use this, NOT quick_compile.sh: it leaves out the other agents' half-written files):
  `TOOLS/check.sh SCRATCH/<your id> <YourPrefix> <HelperClass> [<HelperClass2> ...]`
  It prints compile errors, then weaver errors (`RESTORES ERROR ...` = a `[Restores]` matched no method or was ambiguous), then how
  many `[Restores]` of each class were bound. The bound count must equal the number of `[Restores]` attributes in that class.
  Run it often (after every few methods), not only at the end. Your file must end the pass compiling and fully bound.
- Shared generics: calls through `[rgctx+N]` cannot be resolved directly (the old rg.sh is gone). Two techniques that worked in
  pass 7: (a) a small shared-generic thunk starts by loading a MethodRef from a fixed metadata slot (`mov 0x...(%rip),%rbx  #
  0x184d2b6d0`): objdis/objdump its first instructions, then grep that slot address in `Recovery/isil-annotated/` to find the
  instantiation; (b) read the callee bytes with `python3 Recovery/tools/pe_read.py <va> hex` and compare them with the candidate
  methods' disassembly. Otherwise match the call shape against the candidate type's own dump. If a target stays unknown, leave
  that method a placeholder and report it.
- Big methods: the ISIL dump of methods over ~640 lines can be truncated; read the rest from objdis.
- Game data assets are YAML under `ExportedProject/Assets/Content/Data/` (read them to learn which branch real data takes).

## How to write helpers (details + examples in the memory file)
- `namespace GGT.Recovery.States` (or `.Menus`), `public static class <YourPrefix>...`, one helper per native method:
  `[Restores("Core.X.Type/Nested", "Method")] public static Ret Name(Type self, args...)`; first param is the declaring type
  (`ref` for structs, omitted for static methods; add `IsStatic = true/false` only when overloads make it ambiguous).
  The weaver matches on the parameter list, so the helper's parameters must equal the original ones exactly (ref/out included).
  `.ctor` helpers run after the base ctor call and must redo field initialisers; `.cctor` helpers assign statics.
- Fields of `Core.*` types are usually public in the publicized DLL; when the compiler says a field is inaccessible, or for other
  types, use `Type.__f_field(self)` / `Type.__bf_Prop(self)` (structs: `Type.__f_field(ref self)`; it returns a ref, assignable).
  Base call: `self.__base_Method(args)`.
- Lambdas / local functions that native keeps in `<>c` or `<>c__DisplayClass` types: write a normal C# lambda in your helper and
  do not restore the closure type. Iterator types (`<Name>d__N`): write the owning getter as a C# iterator (`yield return`) only if
  the iterator body is simple, mark it `// approx: C# iterator`, and do not restore the `d__N` type itself; else skip and list it.
- Recent examples to imitate: round 7 `Assets/Recovery/Menus/R7InvA*.cs` / `R7InvB*.cs` (inventory modes), `R7StockMenu*.cs`,
  `States/R7TreasureSys*.cs` (system + visuals), `R7SimB*.cs` (sim systems), `R7Conditions*.cs`; round 6 `Assets/Recovery/States/RestoredStoryCondA.cs` (many small element types), `RestoredTrader.cs`,
  `RestoredTreasureDisplay.cs`, `RestoredCollectPool.cs` (a sim system), `Assets/Recovery/Menus/RestoredTownTablesWidgets.cs` (UI); `RestoredStoryMgr.cs` (StoryManager, round 5), `RestoredSpawnBase*.cs`
  (generic SpawnPool`1, round 5), `RestoredFeelLogic.cs` (logic elements), `RestoredStorageUtils.cs`, `RestoredLogicElements.cs`,
  `RestoredGrowSystem.cs` (a sim system), `Assets/Recovery/Menus/RestoredFloater.cs` and `RestoredManageInfoPanels.cs` (UI views).
- Translate faithfully: same order of side effects, same copies of component structs modified and committed, same early returns,
  no extra null guards or try/catch that native lacks. Where you must deviate (protected Unity member, missing API, stub plugin),
  mark the line `// approx: <reason>`. Never invent behaviour: if a part cannot be read reliably, leave that method a placeholder
  and report it, rather than guess.
- Reading hints: ISIL prints `test a,b` as `Compare a,b` and unsigned `jbe` as `JumpIfLessOrEqual`. An inlined `HasActor` shows up
  as `ActorComponent.TryGet` + a check of byte +0x41 (IsDestroyed). `cmp x,1; jl; cmp x,4; jg` on an actor id = "is player".
  `ItemStorage.TryInsert` behaviour 2 = Add, 0 = TryAdd. `test al, sil` also prints as `Compare`; `Compare [mem], const;
  JumpIfLessOrEqual` may really be `test + jbe`. The brief filter can swallow an early-return check: when a method seems to lack a
  guard, confirm with the raw dump or objdis. il2cpp vtable offset = 0x138 + 16*slot; interface calls go through an
  interface-offset lookup (the annotated dump usually names it). `OverrideValue<T>.GetOrElse / get_Value` are still placeholders:
  read `Override` / `__f_m_value` directly as earlier passes did.
- Known constants: 0x184808598 = +inf, 0x184808318 = 10f, 0x184807D20 = float.Epsilon, 0x184807D38 = 1e-10f, 0x184808250 = 4f,
  0x184808660 = -1f, 0x184808048 = 1f, 0x184808530 = 1000f, 0x184808140 = 2f, 0x184808274 = 5f, 0x184807ECC = 0.3f,
  0x184807D90 = 0.01f, 0x184808444 = 90f, 0x184807DA8 = Deg2Rad, 0x1848082F0 = 86400.0 (f64), 0x1848093D0 = float sign mask.
  0x1805BFB40 = Vector2.magnitude, 0x180610D20 = Vector3.magnitude, 0x180573200 = powf, 0x180571AF0 = floor,
  0x1807DD520 = Math.Clamp(float,float,float); SingletonManager<T>.get_Instance: 0x180010340 CinematicManager,
  0x180011DB0 StoryManager, 0x1800146F0 GameEventManager, 0x18000F880 AudioManager. ISIL drops xmm moves: for float-heavy
  methods read the objdis output, not only the ISIL.

## The areas of this pass (so you know what belongs to someone else: just call it, do not restore it)
Each area's todo list is `TOOLS/todo_<area>.txt`; the type set is exactly the types listed there.
uiinv: Core.UI.Inventory.UIV_Inventory | placevis: Core.UI.WorldSpace.PlacementVisual, PlacementCell, PlacementZoneCell,
PlacementSubGridCell, PlacementGrid, BoundsVisual | placeval: Core.UI.WorldSpace.Validation.* | placemods:
Core.UI.WorldSpace.Modules.* (PlacementDrone, ActorDrone + its CMD_ nested types, PlacementVisualModuleBase, ...),
PlacementVisualLabels (+nested) | invrest: Core.UI.Inventory.Modes.* (what pass 7 left: Zones, ThreadedZoneContiguousCheck, Paint,
Blockers, ComponentRaycastTargets`1, ...) | produce: Core.Produce.*, ForageModule (+Component), ManagerModule (+Component),
ForageSystem, VegetationSystem, EnviroDataSO, Core.Sim.SimActorQueue | spawnzone: Core.SpawnZoning.* | spawning: Core.Spawning.*
except NPCJoinRequest*, and Core.NPC.* (body mods, facial features, NPCVisualData) | vehvis: Core.Visuals.Types.ActorVisual_Vehicle,
ActorVisual_VehicleCreature | itemvis: ActorVisual_Item, ActorVisual_Tool, ActorVisual_FishingRod | vismisc: every other
Core.Visuals.Types.* type outside Components.* and Debugging.* (VisualItemSorting, ActorVisual_Construction, _ImportDrone,
_ImportExport, _CrabPotCrane, _Collectable, ...) | visact: Core.Visuals.Types.Components.Actions.* | visbindA / visbindB:
Core.Visuals.Types.Components.* (not Actions) whose type name starts with A-L / M-Z | modA / modB: Core.Actors.Modules.* whose
type name starts with A-L / M-Z, plus Inventories.* in modB (not ForageModule / ManagerModule, not the other session's modules below).
ANOTHER SESSION works in this same project right now. Never restore anything of: MaintWorkerScheduleManager,
TouristScheduleManager, TouristSorter / TouristTaskCache / Garbird / Simple / Mascot ScheduleManager, MaintenanceSystem,
VehicleSystem, Core.Couriers.*, LogicElement_Courier*, Core.Actors.ActionStage.*, every Core.Commands.CMD_*, NPCDefinitionModule
(+Component), CoordinateCollection* (Core.UI.WorldSpace.Placement), GameData_Coins, PropModifyUtils, ZonePlacementUtils,
PropPlacementUtils, DockHelper / DockModule, Core.AI.ScheduleSorting, StandaloneActionSO, Core.Level.LevelData (+nested),
TerrainTypeRuleset, Core.Sim.Systems.Emergency.EmergencyExitSystem (+nested), EmergencyExitModule, CustomNameModule,
VehicleModule (+Component), VehicleDockModule (+Component),
non-UI Core.ImportExport.* (ImportExportSO, ImportExportSystem, ImportExportItem*, ExportSlot, ImportDroneModule, ImportExportModule,
MiniExportModule, ImportItemRequirements, catalogues), Core.Spawning.NPCJoinRequest* / NPCJoinRequestManager. Call them; if one blocks you, report it.
Restored in earlier passes (already working, call freely): round 7: every LogicElement_* except Sit.Execute/OnStand and a few
finders, logic groups, Core.GameLogic (blackboard, variables, conditions, comparisons, queries, GlobalVars_Logic, EvaluatedAction*,
EquationGroup*), Core.Conditions.*, Core.Actors.Treasure.*, ActorEventSystem, AutoActionSystem, Core.Achievements.*, PestSystem,
WildlifeSystem (+WildlifeActorModule), StinkSystem, VisBlockerSystem, SpawnZoneSystem, most InventoryMode_* (Generic, Props,
ActorType, Terrain, Move, Grouped, Paint), Core.Stock.*, RecipeInventoryModule, UIMenu_PhoneApp_TownInfo, DisabledActors,
EnviroManager, GameData_Inventory`1, PFXHelper, RandoGameData, TagsComponent, BlackboardComponent.get_Blackboard; round 6: StoryExecutor, every StoryElement_* (conditions, triggers,
get), StoryBlackboardVariables, SpawnHubModule, Core.Calendar.Agenda.*, Core.Trader.*, DialogueModule, ActorEventModule,
AchievementStats (main type), EquationSO, TreasureInventory, TreasureDisplayModule, TreasureProxyActorType, CollectableSystem,
GenericPooling, GridEmitSystem, GridEmit operations, Core.TownInfo.DataTables.*, TIW_* widgets, SpawnSystem, spawner positions;
round 5: StoryManager, Core.Feelings.*, UIV_UIFloater + subclasses, SpawnPool`1(+Info) and SpawnPool_* subclasses,
SpawnedActorComponent, TraderHelper, TraderDataSO, NPCVIPSO; alert display/items, FluxOp_*, NPCUtils, GameData_Feelings,
ExitChecks, TownInfoRuntimeData (all), DataViewer, LeaderboardSO (+instances), TechTreeSO (+instances, packages, rebuy),
ToolInteractorModule, VehicleDockUtils, ConstructionActorType, FitoutModule, TransitionModule, GameData_SlotUnlocks,
GridEmitModuleProvider, ChosenSpawnable, FootprintCollisionModifierModule; InputOutputData, storage utils, haul logic elements,
industry, grow visuals, HUD widgets, GlobalEvents callbacks, recipes, zoned props, ActorUtils, Actor/ActorComponent,
InventoryModuleBase`1, ActorLocations, LogicQuery, HoldModule, position modules, ToolUtils, AlertManager, GridHelper, Todo*,
IconDisplay, StatModule, Core.Stats.*, FluxSystem/FluxModule, GridManager, GridCell, ActorManager, ActorType, FootprintModule,
OwnerModule, NPC traits and archetypes, NetworkCallback`N, RuntimeDataManager. Some types in your list are partly restored
already (todo.py lists only what is left).
Interface types in a todo list (ILogicOwner, IStockItemCollection, ...): only default-implemented interface methods with a real
native body need restoring; abstract members have nothing to restore (list them as "abstract").

## Scope and order
Work through your todo list by call chain: constructors / static constructors and small getters first, then the methods the game
loop reaches (Tick/Update/Execute/TryGet.../OnEnable paths), then the rest. Skip only: `ToString`, debug-draw / editor-only
validation (`EDITOR_*`, `OnValidate`, `DisplayInternal`-style inspector code larger than a few lines), and network or save
(de)serialisation methods larger than ~150 lines (list them as skipped). Do not stop early while reachable gameplay methods of
your area remain; if your context is running low, finish the method in hand, make the file compile and bind, and report what is left.

## Final report (your last message; keep it under 350 words, plain text, in Chinese)
1. File(s) written, number of `[Restores]` per class, and the bound counts printed by check.sh (state plainly if they differ).
2. Methods of your todo list NOT restored, each with a one-phrase reason.
3. Every `// approx:` you added (method + what differs from native).
4. External placeholders your code calls that will make the feature not work yet (exact `Type::Method`), most important first.
5. Any leaf outside your area that you restored (rule 4), and anything surprising another area should know.
