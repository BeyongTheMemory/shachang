"""Compare two complete campaign samples produced by Tools/balance.py."""
import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path
from statistics import mean, stdev
import sys
sys.dont_write_bytecode = True
from balance_report import read, table


def compare(old, new, out):
    inputs = [json.loads((p/'inputs.json').read_text()) for p in (old,new)]
    a,b = inputs
    if (a['sources']['Tests/Balance.cs'] != b['sources']['Tests/Balance.cs']
            or a['seeds'] != b['seeds'] or set(a['roles']) != set(b['roles'])):
        raise ValueError('Same policy, seed count and professions required')
    n = a['seeds']
    progress, rooms, stalls = [], [], []
    for role in a['roles']:
        runs = []
        for arm, (path, config) in enumerate(zip((old,new), inputs)):
            version = config['version']
            sample = {}
            for run in read(path/role/'runs.tsv'):
                key = run['policy'],int(run['seed'])
                if key in sample or not run['replay'].startswith(version+'-'):
                    raise ValueError('Duplicate seed or wrong replay version')
                sample[key] = int(run['cleared'])
            if set(sample) != {(p,i) for p in ('guard','rush') for i in range(n)}:
                raise ValueError('Incomplete sample for '+role)
            runs.append(sample)
            counts = defaultdict(Counter)
            for f in read(path/role/'fights.tsv'):
                if (f['policy'],int(f['seed'])) not in sample:
                    raise ValueError('Unmatched fight')
                groups = ['all','enemy/'+f['enemy'],'room/'+f['room']]
                if f['act']=='1' and f['row']=='1':
                    groups.append('opening/'+f['enemy'])
                for group in groups:
                    t = counts[f['policy'],group]
                    t['n'] += 1
                    t[f['result']] += 1
                    if f['result']!='Limit':
                        loss = int(f['start'])-int(f['end'])
                        t['hpLoss'] += loss
                        t['lostLife'] += loss>0
                        t['rounds'] += int(f['rounds'])
            for (policy,group),t in sorted(counts.items()):
                k = t['n']-t['Limit']
                row = dict(version=version,arm=arm,role=role,policy=policy,group=group,n=t['n'],
                           won=t['Held'],dead=t['Overrun'],limit=t['Limit'],lostLife=t['lostLife'],
                           hpLoss=round(t['hpLoss']/k,3) if k else '',
                           rounds=round(t['rounds']/k,3) if k else '')
                rooms.append(row)
                if group.startswith('enemy/') and t['Limit']:
                    stalls.append(row)
        for policy in ('guard','rush'):
            for act in (1,2,3):
                x,y = [[s[policy,i]>=act for i in range(n)] for s in runs]
                delta = [int(v)-int(u) for u,v in zip(x,y)]
                avg = 100*mean(delta)
                err = 196*stdev(delta)/n**0.5 if n>1 else None
                progress.append(dict(role=role,policy=policy,act=act,n=n,original=sum(x),
                                     updated=sum(y),gain=delta.count(1),loss=delta.count(-1),
                                     deltaPP=round(avg,2),lo95=round(avg-err,2) if err is not None else '',
                                     hi95=round(avg+err,2) if err is not None else ''))
    out.mkdir(exist_ok=True,parents=True)
    table(out/'progress.csv',progress)
    table(out/'rooms.csv',rooms)
    if stalls:
        table(out/'stalls.csv',stalls)
    else:
        (out/'stalls.csv').write_text(','.join(rooms[0])+'\n')
    (out/'inputs.json').write_text(json.dumps(inputs,indent=2)+'\n')
    print((out/'progress.csv').read_text())


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('old','new','out'):
        parser.add_argument(name,type=Path)
    compare(**vars(parser.parse_args()))
