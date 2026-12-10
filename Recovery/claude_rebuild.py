#!/usr/bin/env python3
"""Two-stage rebuild for typed recovery code, then the real Unity checks.

Stage A: baseline DWC.Core -> CompatibilityPatch -> RuntimePatch --publicize-only -> ScopeNormalizer, installed into
         Assets/Plugins so GGT.Recovery (including typed [Restores] code) compiles against it.
Stage B: Unity compiles GGT.Recovery -> RuntimePatch forwards placeholder bodies to it -> BridgeSync ->
         install -> compile + foundation checks -> 90 s Play probe (boot-verification.json).
Never terminates a running Editor; refuses to run while this project is open in Unity."""
import argparse, json, os, pathlib, subprocess, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
REC = ROOT / 'Recovery'
PROJECT = ROOT / 'ExportedProject'
BRIDGE_INTERFACES = ['Core.Cameras.Solvers.IBlendable', 'Core.Cameras.Solvers.IActorFollowCamera', 'Core.UI.Alignment.IAlignable']

def run(argv, log, check=True):
    print('Running:', ' '.join(map(str, argv)), flush=True)
    with (REC / log).open('w') as stream:
        r = subprocess.run(list(map(str, argv)), cwd=ROOT, stdout=stream, stderr=subprocess.STDOUT)
    if r.returncode and check:
        raise RuntimeError(f'{log}: command exited {r.returncode}')

def install(src):
    dest = PROJECT / 'Assets/Plugins/DWC.Core.dll'
    tmp = dest.with_suffix('.dll.recovery-tmp')
    tmp.write_bytes(src.read_bytes())
    os.replace(tmp, dest)

def compile_errors(log):
    text = (REC / log).read_text(errors='replace')
    return [l for l in text.splitlines() if 'error CS' in l]

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--editor', default='/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity')
    p.add_argument('--dotnet', default=str(pathlib.Path.home() / '.dotnet/dotnet'))
    p.add_argument('--no-play', action='store_true')
    a = p.parse_args()
    ps = subprocess.check_output(['ps', '-ax', '-o', 'command='], text=True)
    if any('/Unity.app/Contents/MacOS/Unity ' in l and str(PROJECT) in l for l in ps.splitlines()):
        raise RuntimeError('Close this project in Unity before rebuilding.')
    baseline = REC / 'backups/Assets/Plugins/DWC.Core.dll'
    base = [a.editor, '-batchmode', '-nographics', '-projectPath', PROJECT]
    run([a.dotnet, 'run', '--project', REC / 'tools/CompatibilityPatch', '--', baseline, REC / 'DWC.Core.compat.dll'], 'compatibility-patch.txt')
    run([a.dotnet, 'run', '--project', REC / 'tools/RuntimePatch', '--', REC / 'DWC.Core.compat.dll', '--publicize-only', REC / 'DWC.Core.public.dll'], 'publicize.txt')
    # Retarget Queue<T> refs mscorlib -> System (Unity 4.8 API) in public + compat (from codex framework-scope-normalizer).
    run([a.dotnet, 'run', '--project', REC / 'tools/ScopeNormalizer', '--', ROOT, REC], 'framework-scope-normalization.txt')
    install(REC / 'DWC.Core.public.dll')
    run(base + ['-executeMethod', 'RecoveryProbe.BatchCompile', '-quit', '-logFile', REC / 'batch-compile.log'], 'batch-compile-process.log', check=False)
    errs = compile_errors('batch-compile.log')
    if errs:
        raise RuntimeError('GGT.Recovery failed to compile against the publicized DLL:\n' + '\n'.join(sorted(set(errs))[:40]))
    run([a.dotnet, 'run', '--project', REC / 'tools/RuntimePatch', '--', REC / 'DWC.Core.compat.dll', PROJECT / 'Library/ScriptAssemblies/GGT.Recovery.dll', REC / 'DWC.Core.runtime.dll'], 'runtime-patch.txt')
    # Point explicit interface bridges (compat copies of default bodies) at the restored helpers (from codex BridgeSync).
    run([a.dotnet, 'run', '--project', REC / 'tools/BridgeSync', '--', baseline, REC / 'DWC.Core.compat.dll', REC / 'DWC.Core.runtime.dll',
         PROJECT / 'Library/ScriptAssemblies/GGT.Recovery.dll', REC / 'method-recovery-progress.json', REC / 'DWC.Core.bridged.dll',
         REC / 'bridge-sync.json', ','.join(BRIDGE_INTERFACES)], 'bridge-sync.txt')
    # Codex post-steps (copied from codex-validation run-20261119T151006181250Z): value-type interface bridges for
    # TextNotification and the GameEvent_* structs, then the three concrete ILogicEvent.Trigger slots.
    helper, progress = PROJECT / 'Library/ScriptAssemblies/GGT.Recovery.dll', REC / 'method-recovery-progress.json'
    run([a.dotnet, 'run', '--project', REC / 'tools/NotificationBridgeSync', '--', baseline, REC / 'DWC.Core.compat.dll', REC / 'DWC.Core.bridged.dll',
         helper, progress, REC / 'DWC.Core.bridged-n.dll', REC / 'notification-bridge-sync.json',
         'Core.UI.Visuals.Notifications.NotificationStyleSO/INotification'], 'notification-bridge-sync.txt')
    run([a.dotnet, 'run', '--project', REC / 'tools/GameEventBridgeSync', '--', baseline, REC / 'DWC.Core.compat.dll', REC / 'DWC.Core.bridged-n.dll',
         helper, progress, REC / 'DWC.Core.bridged-g.dll', REC / 'game-event-bridge-sync.json'], 'game-event-bridge-sync.txt')
    run([a.dotnet, 'run', '--project', REC / 'tools/LogicTriggerBridges', '--', baseline, REC / 'DWC.Core.bridged-g.dll', progress,
         REC / 'DWC.Core.final.dll', REC / 'logic-trigger-bridges.json', helper], 'logic-trigger-bridges.txt')
    install(REC / 'DWC.Core.final.dll')
    run(base + ['-executeMethod', 'RecoveryProbe.BatchCompile', '-quit', '-logFile', REC / 'batch-foundation.log'], 'batch-foundation-process.log', check=False)
    errs = compile_errors('batch-foundation.log')
    if errs:
        raise RuntimeError('Compile failed after patch:\n' + '\n'.join(sorted(set(errs))[:40]))
    if not (REC / 'foundation-checks.txt').read_text().startswith('PASS:'):
        raise RuntimeError('Foundation checks did not pass.')
    if a.no_play:
        print('Built; play probe skipped.'); return
    report = REC / 'boot-verification.json'
    report.unlink(missing_ok=True)
    run(base + ['-executeMethod', 'RecoveryProbe.BatchRun', '-logFile', REC / 'batch-play.log'], 'batch-play-process.log')
    result = json.loads(report.read_text())
    print(json.dumps(result, ensure_ascii=False, indent=2))
    if not result['startupChecksPassed']:
        raise RuntimeError('Startup checks did not pass; inspect probe-recovered.txt / batch-play.log.')
    print('Startup checks passed.')

if __name__ == '__main__':
    try:
        main()
    except Exception as e:
        print(str(e), file=sys.stderr); sys.exit(1)
