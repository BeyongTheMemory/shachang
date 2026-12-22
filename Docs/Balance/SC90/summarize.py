"""Summarize SC90 mounted units. Each seed contributes two paired policy runs."""
from pathlib import Path
import csv
import statistics
import sys

root = Path(sys.argv[1])
out = Path(__file__).parent
groups = ['Large89', 'LargeSkip', 'Recruit', 'Flank', 'Large90', 'Flank7']
policies = ['guard', 'rush']
seeds = range(10000)


def read(group, name):
    with (root / group / 'Cavalry' / (name+'.tsv')).open() as f:
        yield from csv.DictReader(f, delimiter='\t')


def save(file, rows):
    with (out / file).open('w', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=rows[0], lineterminator='\n')
        writer.writeheader()
        writer.writerows(rows)


def keyed(group, source):
    rows = {(int(r['seed']), r['policy']): r for r in read(group, source)}
    assert set(rows) == {(i, p) for p in policies for i in seeds}
    return rows


clears, totals, comparisons = {}, [], []
for group in groups:
    runs, usage = keyed(group, 'runs'), keyed(group, 'bridges')
    for key, row in runs.items():
        assert row['replay'].startswith('SC89-' if group=='Large89' else 'SC90-')
        assert (row['result']=='Clear') == (int(row['cleared'])==3)
    clears[group] = {k: int(r['cleared']) for k,r in runs.items()}
    for policy in policies+['both']:
        keys = [k for k in runs if policy=='both' or policy==k[1]]
        a, b, c = (sum(clears[group][k]>=i for k in keys) for i in range(1,4))
        rec = {k for k in keys if usage[k]['playedRecruit']=='1'}
        flank = {k for k in keys if usage[k]['playedFlank']=='1'}
        totals.append(dict(group=group, policy=policy, n=len(keys), act1=a, act2=b, clear=c,
                           act1Pct=round(100*a/len(keys),3), act2Pct=round(100*b/a,3),
                           act3Pct=round(100*c/b,3), clearPct=round(100*c/len(keys),3),
                           limits=sum(runs[k]['result']=='Limit' for k in keys),
                           recruit=len(rec), flank=len(flank), both=len(rec & flank)))
save('results.csv',totals)

for control, variant in [('Large89','Large90'), ('Large89','LargeSkip'), ('LargeSkip','Large90'),
                         ('LargeSkip','Recruit'), ('LargeSkip','Flank'), ('Large90','Flank7'), ('Large89','Flank7')]:
    for stage in (1,3):
        diff = {k: int(clears[variant][k]>=stage)-int(clears[control][k]>=stage) for k in clears[control]}
        by_seed = [statistics.mean(diff[i,p] for p in policies) for i in seeds]
        delta = statistics.mean(by_seed)*100
        radius = 196*statistics.stdev(by_seed)/len(seeds)**0.5
        comparisons.append(dict(control=control, variant=variant, stage=stage, gained=sum(x==1 for x in diff.values()),
                                lost=sum(x==-1 for x in diff.values()), pp=round(delta,3),
                                low95=round(delta-radius,3), high95=round(delta+radius,3)))
save('paired.csv',comparisons)

swaps=[]
for card in ('ChargeRecruit','FlankingRide'):
    rows=[r for r in read('Large90','pairs') if r['card']==card]
    assert len(rows)==300
    for room in ('0','1','2','all'):
        selected = [r for r in rows if room=='all' or r['group']==room]
        valid = [r for r in selected if 'Limit' not in (r['base'],r['test'])]
        delta = [int(r['test']=='Held')-int(r['base']=='Held') for r in valid]
        swaps.append(dict(card=card, room=room, n=len(selected), limits=len(selected)-len(valid),
                          played=sum(int(r['played']) for r in valid), gained=delta.count(1), lost=delta.count(-1),
                          pp=round(100*statistics.mean(delta),3)))
save('swaps.csv',swaps)
