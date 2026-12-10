#!/usr/bin/env python3
"""Rebuild the checked startup patches and run real Unity checks. Does not claim full game recovery."""
import argparse, json, os, pathlib, subprocess, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
RECOVERY = ROOT / 'Recovery'
PROJECT = ROOT / 'ExportedProject'

def run(argv, log):
    print('Running:', ' '.join(map(str, argv)), flush=True)
    with (RECOVERY / log).open('w') as stream:
        result = subprocess.run(list(map(str, argv)), cwd=ROOT, stdout=stream, stderr=subprocess.STDOUT)
    if result.returncode:
        raise RuntimeError(f'{log}: command exited {result.returncode}')

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--editor', default='/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity')
    parser.add_argument('--dotnet', default=str(pathlib.Path.home() / '.dotnet/dotnet'))
    args = parser.parse_args()
    processes = subprocess.check_output(['ps', '-ax', '-o', 'command='], text=True)
    if any('/Unity.app/Contents/MacOS/Unity ' in line and str(PROJECT) in line for line in processes.splitlines()):
        raise RuntimeError('Close this project in Unity before rebuilding; no running Editor is terminated by this script.')
    baseline = RECOVERY / 'backups/Assets/Plugins/DWC.Core.dll'
    if not baseline.is_file():
        raise RuntimeError('Original DWC.Core.dll backup is missing.')
    base = [args.editor, '-batchmode', '-nographics', '-projectPath', PROJECT]
    run(base + ['-executeMethod', 'RecoveryProbe.BatchCompile', '-quit', '-logFile', RECOVERY / 'batch-compile.log'], 'batch-compile-process.log')
    run([args.dotnet, 'run', '--project', RECOVERY / 'tools/CompatibilityPatch', '--', baseline, RECOVERY / 'DWC.Core.compat.dll'], 'compatibility-patch.txt')
    run([args.dotnet, 'run', '--project', RECOVERY / 'tools/RuntimePatch', '--', RECOVERY / 'DWC.Core.compat.dll', PROJECT / 'Library/ScriptAssemblies/GGT.Recovery.dll', RECOVERY / 'DWC.Core.runtime.dll'], 'runtime-patch.txt')
    dest = PROJECT / 'Assets/Plugins/DWC.Core.dll'
    tmp = dest.with_suffix('.dll.recovery-tmp')
    tmp.write_bytes((RECOVERY / 'DWC.Core.runtime.dll').read_bytes())
    os.replace(tmp, dest)
    run(base + ['-executeMethod', 'RecoveryProbe.BatchCompile', '-quit', '-logFile', RECOVERY / 'batch-foundation.log'], 'batch-foundation-process.log')
    if not (RECOVERY / 'foundation-checks.txt').read_text().startswith('PASS:'):
        raise RuntimeError('Foundation checks did not pass.')
    # Remove only a stale generated report; original files and backups are never deleted.
    report = RECOVERY / 'boot-verification.json'
    report.unlink(missing_ok=True)
    run(base + ['-executeMethod', 'RecoveryProbe.BatchRun', '-logFile', RECOVERY / 'batch-play.log'], 'batch-play-process.log')
    result = json.loads(report.read_text())
    print(json.dumps(result, ensure_ascii=False, indent=2))
    if not result['startupChecksPassed']:
        raise RuntimeError('Startup reconstruction checks did not pass; inspect probe-recovered.txt.')
    print('Startup checks passed. Full game remains BLOCKED_NOT_PLAYABLE. See STATUS.txt.')

if __name__ == '__main__':
    try:
        main()
    except Exception as exc:
        print(str(exc), file=sys.stderr)
        sys.exit(1)
