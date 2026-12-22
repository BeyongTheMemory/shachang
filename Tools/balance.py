#!/usr/bin/env python3
"""Compile and audit current game rules, then replay paired balance experiments."""
import argparse
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
os.chdir(ROOT)
GAME = ['Assets/Scripts/Battle.cs', 'Assets/Scripts/Campaign.cs']
MODEL = ['Tests/Balance.cs', 'Tests/BalanceOpening.cs']
CHECKS = 'Tests/BattleChecks.cs'


def fingerprints():
    return {p: hashlib.sha256(Path(p).read_bytes()).hexdigest() for p in GAME + MODEL}


def mono_bin():
    version = Path('ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    return Path(os.environ.get('MONO', f'/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin'))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--seeds', type=int, default=1000)
    parser.add_argument('--quota', type=int, default=80, help='per profession and battle type')
    parser.add_argument('--out', type=Path, default=Path('Logs/BalanceCurrent'))
    parser.add_argument('--full', action='store_true', help='run the entire legacy suite too')
    parser.add_argument('--followups', action='store_true', help='paired Changping and shield diagnostics')
    parser.add_argument('--baseline', type=Path)
    args = parser.parse_args()
    if min(args.seeds, args.quota) < 1:
        parser.error('positive seeds and quota required')
    out = args.out
    out.mkdir(exist_ok=True, parents=True)
    mono = mono_bin()
    sources = fingerprints()
    rules = re.search(r'const string Version="(SC\d+)"', Path(GAME[1]).read_text()).group(1)
    checks, program = out/'Checks.exe', out/'Balance.exe'

    def run(*cmd, **kw):
        subprocess.run([mono/'mono', *cmd], check=True, **kw)

    def verify():
        if fingerprints() != sources:
            sys.exit('Source changed during regression. Refusing to publish mixed results.')

    for binary, files in [(checks, [CHECKS]), (program, MODEL)]:
        run(mono/'../lib/mono/4.5/csc.exe', '-langversion:latest', '-out:'+str(binary), *GAME, *files)
    with (out/'cards.tsv').open('w') as cards, (out/'audit.log').open('w') as audit:
        attempt = subprocess.run([mono/'mono', program, 'audit'], stdout=cards, stderr=audit)
    if attempt.returncode:
        sys.exit((out/'audit.log').read_text())
    audit = (out/'audit.log').read_text()
    print(audit, flush=True)
    roles = [line.split('\t')[1] for line in audit.splitlines() if line.startswith(rules+'\t')]
    if len(roles) != 4:
        sys.exit('Unexpected role list')
    flags = ['--elite-treasure', '--balance85', '--balance84', '--rebels', '--skirmish-balance', '--skirmish-pools', '--aftermath', '--yiling', '--tian', '--openings', '--orders', '--card-labels']
    flags.extend(['--shield','--infantry','--archer','--cavalry'])
    with (out/'rules.log').open('w') as log:
        if args.full:
            run(checks, stdout=log)
        else:
            for flag in flags:
                run(checks, flag, stdout=log)
    verify()
    print('PASS preflight', rules, flush=True)
    meta = dict(version=rules, sources=sources, seeds=args.seeds, quota=args.quota,
                checks='full' if args.full else flags, roles=roles)
    (out/'inputs.json').write_text(json.dumps(meta, indent=2)+'\n')

    def experiment(role):
        if role == 'opening':
            with (out/'opening.tsv').open('w') as f:
                run(program, 'opening', str(args.seeds), stdout=f)
            return
        run(program, 'run', role, out, str(args.seeds), str(args.quota))
        verify()
        run(program, 'pairs', role, out)
        print('PASS', role, flush=True)

    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(experiment, roles+['opening']))
    verify()
    subprocess.run([sys.executable, 'Tools/balance_report.py', out] +
                   ([args.baseline] if args.baseline else []), check=True)
    subprocess.run([sys.executable, 'Tools/balance_curve.py', out], check=True)
    if args.followups:
        subprocess.run([sys.executable, 'Tools/balance_followups.py', out], check=True)


if __name__ == '__main__':
    main()
