"""Summarize a matched A/B run. One paired observation per role, policy and seed."""
from collections import Counter, defaultdict
import hashlib
import json
import math
from pathlib import Path
from statistics import mean, stdev
import sys
sys.dont_write_bytecode = True
from balance_report import read, table
from balance import GAME, MODEL


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def load(directory, policy, n):
    runs = {}
    for r in read(directory/'runs.tsv'):
        if r['policy']==policy:
            seed=int(r['seed'])
            require(seed not in runs, 'duplicate seed')
            runs[seed]=r
    require(set(runs)==set(range(n)), 'missing runs '+str(directory))
    fights=defaultdict(list)
    for f in read(directory/'fights.tsv'):
        if f['policy']==policy:
            fights[int(f['seed'])].append(f)
    return runs,fights


def paired(x,y):
    delta=[int(b)-int(a) for a,b in zip(x,y)]
    n=len(delta)
    m=100*mean(delta)
    err=196*stdev(delta)/math.sqrt(n) if n>1 else 0
    return dict(n=n,original=sum(x),planA=sum(y),gain=delta.count(1),loss=delta.count(-1),
                deltaPP=round(m,2),lo95=round(m-err,2),hi95=round(m+err,2))


def describe(rows):
    resolved=[r for r in rows if r['result']!='Limit']
    def value(fn):
        return round(mean([fn(r) for r in resolved]),3) if resolved else ''
    return dict(n=len(rows),won=sum(r['result']=='Held' for r in rows),
                dead=sum(r['result']=='Overrun' for r in rows),
                limit=len(rows)-len(resolved),rounds=value(lambda r:int(r['rounds'])),
                hpLoss=value(lambda r:int(r['start'])-int(r['end'])),
                longFight=sum(int(r['rounds'])>6 for r in resolved))


def summarize(root):
    meta=json.loads((root/'inputs.json').read_text())
    for path in MODEL+['Tests/RumorChecks.cs']:
        require(sha(path)==meta['sources'][path], 'changed policy '+path)
    if any(sha(path)!=meta['sources'][path] for path in GAME):
        print('Working tree changed. Reporting only the audited '+meta['version']+' snapshot.')
    for file in GAME:
        require(sha(root/'base'/Path(file).name)==meta['sources'][file], 'control mismatch')
    require(sha(root/'A/Campaign.cs')==meta['sources'][GAME[1]], 'campaign mismatch')
    require(sha(root/'A/Battle.cs')==meta['variant'],'variant hash mismatch')
    for arm in ['base','A']:
        require((root/arm/'audit.log').read_text().startswith(meta['version']+'\t'), 'wrong audited version')
        require(sha(root/arm/'RumorChecks.cs')==meta['sources']['Tests/RumorChecks.cs'], 'changed probes')
    out=root/'summary'
    out.mkdir(exist_ok=True)
    n=meta['seeds']
    for arm in ['base','A']:
        for role in meta['roles']:
            for r in read(root/arm/role/'runs.tsv'):
                require(r['replay'].startswith(meta['version']+'-'), 'unexpected version')
    totals,transitions,rooms,first,examples=[],[],[],[],[]
    stalls=[]
    old=set(int(r['seed']) for r in read(Path('Docs/Balance/SC76/locks.tsv')))
    for role in meta['roles']:
        for policy in ['guard','rush']:
            arms=['base','A']
            (b,fb),(a,fa)=[load(root/arm/role,policy,n) for arm in arms]
            label=dict(role=role,policy=policy)
            for act in range(1,4):
                metrics=paired(*[[int(r[i]['cleared'])>=act for i in range(n)] for r in [b,a]])
                totals.append(dict(**label,act=act,**metrics))
            t=Counter((b[i]['result'],a[i]['result']) for i in range(n))
            for fr in ['Clear','Overrun','Limit']:
                transitions.append(dict(**label,original=fr,**{k:t[fr,k] for k in ['Clear','Overrun','Limit']}))
            for arm,runs,fights in [('base',b,fb),('A',a,fa)]:
                counts=Counter(group[-1]['enemy'] for group in fights.values() if group[-1]['result']=='Limit')
                for enemy,num in sorted(counts.items()):
                    blocked=[i for i in runs if runs[i]['result']=='Limit' and fights[i][-1]['enemy']==enemy]
                    require(len(blocked)==num,'timeout mismatch')
                    end=Counter((a if arm=='base' else b)[i]['result'] for i in blocked)
                    stalls.append(dict(**label,arm=arm,enemy=enemy,n=num,otherClear=end['Clear'],
                                       otherDead=end['Overrun'],otherLimit=end['Limit']))
            # Compare the first group on each run only. Later room draws can diverge.
            before,after=[],[]
            for seed in range(n):
                x,y=fb[seed],fa[seed]
                ix=next((i for i,r in enumerate(x) if r['enemy']=='Routed'),len(x))
                iy=next((i for i,r in enumerate(y) if r['enemy']=='Routed'),len(y))
                require(ix==iy and x[:ix]==y[:iy],'diverged before rumor '+role+str(seed))
                if ix==len(x):
                    require(b[seed]==a[seed],'non-exposed run changed')
                    continue
                u,v=x[ix],y[iy]
                for field in ['act','chapter','row','room','enemy','start','limit','deck']:
                    require(u[field]==v[field], 'unmatched first encounter '+field)
                before.append(u)
                after.append(v)
                if role=='Shield' and seed in old:
                    examples.append(dict(**label,seed=seed,firstRoom=int(ix==0),
                                         original=u['result'],planA=v['result'],rounds=v['rounds'],
                                         hpLoss=int(v['start'])-int(v['end']),runA=a[seed]['result']))
            both=[(u,v) for u,v in zip(before,after) if u['result']==v['result']=='Held']
            for name,func in [('allFirst',lambda r:True),('opening',lambda r:r['act']=='1' and r['row']=='1')]:
                for arm,group in zip(arms,[before,after]):
                    first.append(dict(**label,sample=name,arm=arm,**describe([r for r in group if func(r)])))
            for arm,j in zip(arms,[0,1]):
                first.append(dict(**label,sample='bothHeld',arm=arm,**describe([pair[j] for pair in both])))
            for arm,allf in zip(arms,[fb,fa]):
                rows=[f for group in allf.values() for f in group if f['enemy']=='Routed']
                for act in [0,1,2,3]:
                    rooms.append(dict(**label,arm=arm,act=act,
                                      **describe([r for r in rows if not act or int(r['act'])==act])))
    for name,rows in [('progress',totals),('outcomes',transitions),('routed',rooms),('first',first),('recheck',examples),('stalls',stalls)]:
        if rows:
            table(out/(name+'.csv'),rows)
    print((out/'progress.csv').read_text())


if __name__=='__main__':
    summarize(Path(sys.argv[1]))
