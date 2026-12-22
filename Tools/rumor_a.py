#!/usr/bin/env python3
"""Paired full campaigns, stock engine vs two-round shared rumor. Never edits Assets."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
sys.dont_write_bytecode = True
from balance import mono_bin, GAME, MODEL


def replace_once(src, old, new):
    if src.count(old) != 1:
        raise ValueError('Review the experiment against the new engine: '+old)
    return src.replace(old,new)


def experiment(src):
    # Keep both current and queued RNG draws. Normalize current intents only,
    # before player control so killing/stunning a caster cannot move the cast.
    src=replace_once(src,'        internal void FinishTurn(RunRandom random)', '''        internal void LimitRumor(ref bool taken)
        {
            if(!Alive || power!=0) return;
            if(taken) power=1;
            taken=true;
        }

        internal void FinishTurn(RunRandom random)''')
    src=replace_once(src,'        void Begin()\n        {','''        int rumorRelease;
        void Begin()
        {
            if(Routed && !IsExtraTurn) {
                if(rumorRelease==Round) {
                    ChangeMorale(1);
                    rumorRelease=0;
                }
                bool taken=rumorRelease>0;
                for(int i=4;i<AttackOrder.Length;i++)
                    Enemies[(int)AttackOrder[i]].LimitRumor(ref taken);
            }''')
    return replace_once(src,'                    rumorsThisRound++;','''                    if(rumorRelease!=0) throw new InvalidOperationException("rumor stacked");
                    rumorRelease=Round+3;
                    rumorsThisRound++;''')


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--seeds',type=int,default=1000)
    p.add_argument('--out',type=Path,default=Path('Logs/RumorCurrent'))
    args=p.parse_args()
    if args.seeds<1:
        p.error('positive seed count required')
    root=args.out
    root.mkdir(exist_ok=True,parents=True)
    mono=mono_bin()
    files=GAME+MODEL+['Tests/RumorChecks.cs']
    data={f:Path(f).read_text() for f in files}
    version=re.search(r'const string Version="(SC\d+)"',data[GAME[1]]).group(1)
    roles=['Cavalry','Archer','Infantry','Shield']
    def verify():
        if any(Path(f).read_text()!=s for f,s in data.items()):
            raise RuntimeError('Source changed. Results are only valid for the captured snapshot.')
    def run(*cmd,**kw):
        subprocess.run([mono/'mono',*cmd],check=True,**kw)
    def prepare(arm):
        d=root/arm
        d.mkdir(exist_ok=True)
        for f,s in data.items():
            if arm=='A' and f==GAME[0]:
                s=experiment(s)
            if f==MODEL[0]:
                # Vanilla victory actions are not expected to be legal after a rule change.
                if arm=='A':
                    s=replace_once(s,'var fixture=File.ReadAllText(path).Trim();','')
                    s=replace_once(s,'Require(Replay(Version+fixture.Substring(fixture.IndexOf(\'-\'))).Complete,"golden replay");',
                                   'Console.Error.WriteLine("Variant: validate generated replays instead");')
                    s=replace_once(s,'Console.Error.WriteLine("Victory actions verified under "+Version+" from "+path);','')
                s=replace_once(s,'if(args[0]=="audit") { Audit(); return; }',
                    'if(args[0]=="audit") { Audit(); RumorChecks.Run('+str(arm=='A').lower()+'); return; }')
            (d/Path(f).name).write_text(s)
        exe=d/'Runner.exe'
        run(mono/'../lib/mono/4.5/mcs.exe','-langversion:latest','-main:Balance','-out:'+str(exe),
            *(d/Path(f).name for f in files))
        with (d/'cards.tsv').open('w') as out,(d/'audit.log').open('w') as err:
            run(exe,'audit',stdout=out,stderr=err)
        print('Passed audit',arm,flush=True)
    with ThreadPoolExecutor(2) as pool:
        list(pool.map(prepare,['base','A']))
    def card_rows(arm):
        return [r for r in (root/arm/'cards.tsv').read_text().splitlines() if not r.startswith('PASS ')]
    if card_rows('base')!=card_rows('A'):
        raise ValueError('card audit mismatch')
    verify()
    meta=dict(version=version,seeds=args.seeds,roles=roles,
              sources={p:hashlib.sha256(s.encode()).hexdigest() for p,s in data.items()},
              variant=hashlib.sha256((root/'A/Battle.cs').read_bytes()).hexdigest())
    (root/'inputs.json').write_text(json.dumps(meta,indent=2)+'\n')
    def execute(pair):
        arm,role=pair
        d=root/arm
        run(d/'Runner.exe','run',role,d,str(args.seeds),'0')
        print('PASS',arm,role,flush=True)
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(execute,[(arm,role) for role in reversed(roles) for arm in ['base','A']]))
    subprocess.run([sys.executable,'Tools/rumor_report.py',root],check=True)


if __name__=='__main__':
    main()
