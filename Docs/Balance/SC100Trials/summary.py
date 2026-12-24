"""Aggregate the SC100 counterfactual runs. Invoke from the temporary simulation directory."""
import csv
import sys
from collections import Counter
from pathlib import Path

versions = ['base','hp','poolhp','full','plus10','plus20','surge']
release = '--release' in sys.argv
if release:
    versions = ['SC100','SC101','SC102']
roles = ['Cavalry','Archer','Infantry','Shield']
labels = ['骑兵','弓手','剑士','盾兵']
out = Path('summary')
out.mkdir(exist_ok=True)
def write(file,header,data):
    with (out/file).open('w',encoding='utf-8',newline='') as f:
        w=csv.writer(f,delimiter='\t',lineterminator='\n')
        w.writerow(header.split())
        w.writerows(data)
def pct(n,d):
    return round(n*100/d,3) if d else ''
def mean(n,d):
    return round(n/d,3) if d else ''
def table(file):
    with open(file,encoding='utf-8-sig') as f:
        yield from csv.DictReader(f,delimiter='\t')

totals, stages, chapters, limits, guide, changes = [], [], [], [], [], []
first_baseline={}
for v in versions:
    run, acts, stats = {}, {}, Counter()
    for role in roles:
        path=Path(v)/role
        for r in table(path/'runs.tsv'):
            k=(role,r['policy'],int(r['seed']))
            assert k not in run
            run[k]=(int(r['cleared']),int(r['bossWins']),r['chapters'])
            assert run[k][1]<=run[k][0]
        with (path/'fights.tsv').open(encoding='utf-8-sig') as f:
            next(f)
            for line in f:
                p,seed,act,ch,row,room,en,name,formation,hp,end,limit,turns,deck,result,wd,won,timed,idx=line.rstrip().split('\t')
                k=(role,p,int(seed))
                a=int(act)
                g=acts.setdefault((k,a),dict(ch=ch,win=run[k][0]>=a,boss=False,full=False,death='',official=False))
                assert g['ch']==ch
                # SC102 changes card rewards after the first fight.
                if v!='SC102' and a==1 and int(idx)<4 and room=='Skirmish':
                    key=k,int(idx)
                    if v==versions[0]:first_baseline[key]=line
                    else:assert first_baseline[key]==line
                if room=='Boss' and not g['boss']:
                    g.update(boss=True,full=hp==limit)
                if result in ('Limit','Overrun'):g.update(death=room)
                if result=='Limit':limits.append([v,role,p,seed,a,ch,row,name,turns])
                if room=='Boss' and result=='Held' and wd=='0' and timed=='0' and name!='徐晃':
                    g['official']=True
                stats[a,room]+=1
                stats[a,room,'net']+=int(hp)-int(end)
                stats[a,room,'rounds']+=int(turns)
    assert len(run)==8000 and len({r[2] for r in run.values()})==152
    assert len(acts)==sum(min(3,n+1) for n,_,_ in run.values())
    for k,(n,b,_) in run.items():
        assert b==sum(acts[k,a]['official'] for a in range(1,min(n+1,3)+1)),(v,k,b)
    if v==versions[0]:baseline=run
    if v=='hp':assert all((run[k][0]>0)==(baseline[k][0]>0) for k in run)
    if v=='poolhp':first={k for k in run if run[k][0]>0}
    if v=='full':assert first=={k for k in run if run[k][0]>0}
    for label,rr in [('全部',list(run))]+[(l,[k for k in run if k[0]==r]) for r,l in zip(roles,labels)]+[(l,[k for k in run if k[1]==r]) for r,l in [('guard','稳守'),('rush','抢攻')]]:
        n=[len(rr)]+[sum(run[k][0]>=j for k in rr) for j in (1,2,3)]
        official=sum(run[k][1]==3 for k in rr)
        totals.append([v,label,*n,*[pct(b,a) for a,b in zip(n,n[1:])],pct(n[3],n[0]),official,pct(official,n[0])])
    for a in (1,2,3):
        gain=sum(baseline[k][0]<a<=run[k][0] for k in run)
        loss=sum(run[k][0]<a<=baseline[k][0] for k in run)
        changes.append([v,a,gain,loss,gain-loss])
        group=[g for (k,j),g in acts.items() if j==a]
        def detail(gs):
            b=sum(g['boss'] for g in gs)
            n=len(gs)
            w=sum(g['win'] for g in gs)
            fail=[sum(g['death']==r for g in gs) for r in ('Skirmish','Elite','Boss')]
            assert n==w+sum(fail)
            return [n,w,pct(w,n),sum(g['official'] for g in gs),b,pct(sum(g['full'] for g in gs),b),*fail]
        for ch in sorted(set(g['ch'] for g in group)):
            chapters.append([v,a,ch,*detail([g for g in group if g['ch']==ch])])
        metrics=[]
        for r in ('Skirmish','Elite','Boss'):
            metrics.extend([stats[a,r],mean(stats[a,r,'net'],stats[a,r]),mean(stats[a,r,'rounds'],stats[a,r])])
        stages.append([v,a,*detail(group),*metrics])
    if release or v in ('base','full','plus10','plus20','surge'):
        t=list(table(v+'-guide.tsv'))
        assert len(t)==2000
        for i in range(0,2000,2):
            assert all(t[i][c]==t[i+1][c] for c in ('sample','policy','map','secondcamp','start'))
        g=t[::2]
        if release:
            assert all(int(r['secondcamp'])>0 for r in g)
            if v!='SC100':
                assert all(' 6Wolf:' in r['trace'] for r in g)
        b=sum(r['reached']=='1' for r in g)
        guide.append([v,len(g),sum(int(r['limit']) for r in g),sum(r['secondcamp']=='100' for r in g),b,pct(sum(r['start']=='100' for r in g),b),*[sum(int(r['win']) for r in t if r['boss']==str(j)) for j in [1,2]]])
        if release:
            for policy in (None,'guard','rush'):
                hp=[int(r['secondcamp']) for r in g if policy is None or r['policy']==policy]
                guide[-1].append(mean(sum(hp),len(hp)))
                if policy:
                    guide[-1].append(hp.count(100))
h='进入 过关 通过率% 正式守关胜场 进守关 满血入守关% 小战失败 精英失败 守关失败'
write('runs.tsv','方案 分组 总局数 过一关 过二关 过三关 首关% 二关% 三关% 全通% 三场正式胜利 胜三场%',totals)
write('acts.tsv','方案 关次 '+h+' 小战数 净损血_小战 轮数_小战 精英数 净损血_精英 轮数_精英 守关场次 净损血_守关 轮数_守关',stages)
write('chapters.tsv','方案 关次 战役 '+h,chapters)
write('limits.tsv','方案 职业 策略 种子 关次 战役 步数 敌人 轮数',limits)
write('pairs.tsv','方案 累计通过关数 败转胜 胜转败 净增',changes)
opening='方案 路线样本 超时 满血到第7步 抵达守关 满血入守关% 赵括过关 廉颇过关'
if release:
    opening+=' 第7步平均生命 稳守平均生命 稳守满血数 抢攻平均生命 抢攻满血数'
write('opening.tsv',opening,guide)
