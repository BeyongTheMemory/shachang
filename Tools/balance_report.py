"""Rebuild summary tables from a completed Tools/balance.py run. Stdlib only."""
from collections import defaultdict, Counter
import csv
import json
import math
from pathlib import Path
from statistics import mean, stdev
import sys


def read(path):
    with path.open(encoding='utf-8-sig') as f:
        yield from csv.DictReader(f, delimiter='\t')


def table(path, records):
    with path.open('w', encoding='utf-8', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=list(records[0]), lineterminator='\n')
        writer.writeheader()
        writer.writerows(records)


def pct(n, size):
    return round(n*100/size, 2) if size else ''


def avg(values):
    return round(mean(values), 3) if values else ''


def wilson(wins, n):
    z = 1.96
    p = wins/n
    center = p+z*z/(2*n)
    margin = z*math.sqrt((p*(1-p)+z*z/(4*n))/n)
    return [round(100*x/(1+z*z/n), 2) for x in (center-margin, center+margin)]


def summary(root):
    meta = json.loads((root/'inputs.json').read_text())
    roles = meta['roles']
    output = root/'summary'
    output.mkdir(exist_ok=True)
    cards = {r['card']: r for r in read(root/'cards.tsv')}
    outside = [k for k,v in cards.items() if v['state']=='outside']
    expected = set((root/'audit.log').read_text().split('Encounter IDs ')[1].strip().split(','))
    expected.discard('None')
    observed = set()
    totals, monsters, effects, stages = [], [], [], []
    locks = defaultdict(list)
    for r in read(root/'opening.tsv'):
        locks[int(r['seed'])].append(r)
    n = meta['seeds']
    lock_count = sum(all(int(r['zeroLock']) for r in rows) for rows in locks.values())
    totals_by_role = {}
    for role in roles:
        data = root/role
        fights = defaultdict(list)
        for f in read(data/'fights.tsv'):
            observed.add(f['enemy'])
            if f['policy']=='guard':
                act, room = int(f['act']), f['room']
                for key in [(act,room,f['enemy'],f['name']),(act,room,'*','*')]:
                    fights[key].append(f)
        for (act,room,enemy,name), rows in sorted(fights.items()):
            counts = Counter(r['result'] for r in rows)
            losses = sorted(int(r['start'])-int(r['end']) for r in rows if r['result']!='Limit')
            turns = [int(r['rounds']) for r in rows if r['result']!='Limit']
            size = len(rows)
            entry = dict(role=role,act=act,room=room,enemy=enemy,name=name,n=size,
                         held=counts['Held'],dead=counts['Overrun'],escape=counts['Escaped'],
                         limit=counts['Limit'],withdraw=sum(int(r['withdraw']) for r in rows),
                         deathPct=pct(counts['Overrun'],size),startHP=avg([int(r['start']) for r in rows]),
                         hpLoss=avg(losses),p90Loss=losses[math.ceil(.9*len(losses))-1] if losses else '',
                         rounds=avg(turns))
            (stages if enemy=='*' else monsters).append(entry)
        runs = list(read(data/'runs.tsv'))
        for policy in ['guard','rush']:
            group = [r for r in runs if r['policy']==policy]
            if sorted(int(r['seed']) for r in group)!=list(range(n)):
                raise ValueError('incomplete runs '+role)
            passed = [sum(int(r['cleared'])>=i for r in group) for i in (1,2,3)]
            lo,hi = wilson(passed[2],n)
            totals.append(dict(role=role,policy=policy,n=n,act1=passed[0],act2=passed[1],act3=passed[2],
                               winPct=pct(passed[2],n),lo95=lo,hi95=hi,
                               deaths=sum(r['result']=='Overrun' for r in group),
                               limit=sum(r['result']=='Limit' for r in group)))
        pairs = defaultdict(list)
        for p in read(data/'pairs.tsv'):
            pairs[p['card']].append(p)
        with (data/'samples.tsv').open() as f:
            samples = len(f.readlines())
        totals_by_role[role] = samples
        if not samples:
            raise ValueError('no paired samples, increase --seeds')
        for k,card in cards.items():
            if role not in card['roles'].split(','):
                continue
            rows = pairs[k]
            if len(rows)!=samples or len({r['seed'] for r in rows})!=samples:
                raise ValueError('incomplete pairs '+role+' '+k)
            # Held includes successful withdrawals. No score imputation for censored fights.
            valid = [p for p in rows if 'Limit' not in (p['base'],p['test'])]
            delta = [int(p['test']=='Held')-int(p['base']=='Held') for p in valid]
            both = [r for r in valid if r['base']==r['test']=='Held']
            se = stdev(delta)/math.sqrt(len(delta)) if len(delta)>1 else None
            gain, loss = delta.count(1), delta.count(-1)
            sign_n = gain+loss
            # Exact two-sided sign test on discordant pairs, followed by Holm below.
            prob = min(1, 2*sum(math.comb(sign_n,i) for i in range(min(gain,loss)+1))/2**sign_n)
            entry = dict(role=role,card=k,name=card['name'],rank=card['rank'],cost=card['cost'],
                         n=samples,valid=len(delta),played=sum(int(r['played']) for r in rows),
                         limitBase=sum(r['base']=='Limit' for r in rows),limitTest=sum(r['test']=='Limit' for r in rows),
                         gained=gain,lost=loss,deltaPP=pct(gain-loss,len(delta)),
                         sePP=round(se*100,2) if se is not None else '',p=prob,
                         bothHeld=len(both),hpSaved=avg([int(r['hpDelta']) for r in both]),
                         roundsSaved=avg([int(r['roundDelta']) for r in both]))
            for group,label in [('0','small'),('1','elite'),('2','boss')]:
                sub=[p for p in valid if p['group']==group]
                entry[label+'N']=len(sub)
                entry[label+'PP']=pct(sum(int(p['test']=='Held')-int(p['base']=='Held') for p in sub),len(sub))
            effects.append(entry)
    previous=0
    for i,row in enumerate(sorted(effects,key=lambda r:r['p'])):
        previous=min(1,max(previous,row['p']*(len(effects)-i)))
        row['holmP']=round(previous,7)
        row['p']=round(row['p'],9)
    for name, rows in [('runs',totals),('monsters',monsters),('stages',stages),('effects',effects)]:
        table(output/(name+'.csv'), rows)
    info=dict(meta, pairs=totals_by_role, unobservedEncounters=sorted(expected-observed),
              outsidePool=outside, shieldRouted=len(locks), shieldLocked=lock_count,
              shieldExample=next((rows[0]['replay'] for rows in locks.values() if all(int(r['zeroLock']) for r in rows)),None))
    (output/'baseline.json').write_text(json.dumps(info,ensure_ascii=False,indent=2)+'\n')
    print((output/'runs.csv').read_text(), 'Shield locks', lock_count, 'Missing', info['unobservedEncounters'],
          'Outside pool',outside,'\n',output)
    return output


def compare(old, new):
    def load(path, key):
        with path.open(encoding='utf-8-sig') as f:
            return {tuple(row[k] for k in key):row for row in csv.DictReader(f)}
    before, after = [json.loads((d/'baseline.json').read_text()) for d in (old,new)]
    if any(before[x]!=after[x] for x in ['seeds','quota']):
        raise ValueError('use the same --seeds and --quota as the reference')
    for file, digest in before['sources'].items():
        if file.startswith('Tests/') and after['sources'].get(file)!=digest:
            print('WARNING policy/probe changed:',file)
    changes = []
    def add(entity, name, field, x, y):
        if x==y:
            return
        delta = '' if '' in (x,y) else round(float(y)-float(x),3)
        changes.append(dict(entity=entity,key=name,metric=field,before=x,after=y,delta=delta))

    add('opening','Shield','shieldLocked',before['shieldLocked'],after['shieldLocked'])
    for key in ('unobservedEncounters','outsidePool'):
        for name in sorted(set(before[key])|set(after[key])):
            add('coverage',name,key,int(name in before[key]),int(name in after[key]))
    for file, key, metrics in [
        ('runs',['role','policy'],['act1','act2','act3','limit','winPct']),
        ('effects',['role','card'],['valid','played','deltaPP','hpSaved','bossPP','limitTest']),
        ('monsters',['role','act','room','enemy','name'],['n','deathPct','hpLoss','rounds','limit','escape'])
    ]:
        left,right = (load(d/(file+'.csv'),key) for d in (old,new))
        for k in sorted(set(left)|set(right)):
            if k not in left or k not in right:
                add(file,'/'.join(k),'present',int(k in left),int(k in right))
            else:
                for m in metrics:
                    add(file,'/'.join(k),m,left[k][m],right[k][m])
    path = new.parent/'changes.csv'
    if changes:
        table(path,changes)
    else:
        path.write_text('entity,key,metric,before,after,delta\n')
    print(len(changes),'changes in',path)


if __name__=='__main__':
    root=Path(sys.argv[1])
    if len(sys.argv)>2 and (root/'summary').resolve()==Path(sys.argv[2]).resolve():
        raise ValueError('save the reference separately from the new summary')
    result=summary(root)
    if len(sys.argv)>2:
        compare(Path(sys.argv[2]),result)
