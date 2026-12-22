#!/usr/bin/env python3
"""Matched Changping and Yian decisions and shield substitutions on the audited build."""
import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path
import subprocess
import sys
sys.dont_write_bytecode = True
from balance import fingerprints, mono_bin
from balance_report import read, table


def branches(root, mono, roles, yian=False):
    binary = root/'Branch.exe'
    subprocess.run([mono/'mono', mono/'../lib/mono/4.5/mcs.exe', '-langversion:latest',
                    '-r:'+str(root/'Balance.exe'), '-out:'+str(binary), 'Tests/BalanceBranch.cs'], check=True)
    with (root/'branches.tsv').open('w') as out:
        subprocess.run([mono/'mono', binary, *(root/r for r in roles)], stdout=out, check=True)
    summarize_branches(root)
    if yian:
        with (root/'yian.tsv').open('w') as out:
            subprocess.run([mono/'mono', binary, '--yian', *(root/r for r in roles)], stdout=out, check=True)
        summarize_yian(root)


def summarize_yian(root):
    groups = defaultdict(dict)
    for r in read(root/'yian.tsv'):
        key = r['role'], r['policy'], r['seed']
        if r['choice'] in groups[key]:
            raise ValueError('Duplicate branch '+str(key))
        groups[key][r['choice']] = r['result']
    expected = {(role, r['policy'], r['seed'])
                for role in json.loads((root/'inputs.json').read_text())['roles']
                for r in read(root/role/'fights.tsv') if r['room']=='Boss' and r['enemy']=='李牧'}
    if not expected or groups.keys()!=expected:
        raise ValueError('Incomplete Yian branch coverage')
    counts = defaultdict(Counter)
    for (role, policy, _), pair in groups.items():
        # Only compare Unite with the same runs that could pay the 200 merit.
        for cohort in (['all', 'eligible'] if 'Unite' in pair else ['all']):
            for key in [(role,policy), (role,'All'), ('All','All')]:
                c = counts[(cohort,) + key]
                c['n'] += 1
                guard, follow = pair['GuardCamp']=='Held', pair['Follow']=='Held'
                c['guard'] += guard
                c['follow'] += follow
                c['both'] += guard and follow
                c['unite'] += pair.get('Unite')=='Held'
                c['limits'] += sum(v=='Limit' for k,v in pair.items() if k!='Unite' or cohort=='eligible')
    table(root/'yian.csv', [
        dict(cohort=cohort, role=role, policy=policy, n=c['n'], guardHeld=c['guard'],
             followHeld=c['follow'], bothHeld=c['both'], uniteHeld=c['unite'] if cohort=='eligible' else '',
             limits=c['limits']) for (cohort,role,policy),c in sorted(counts.items())])


def summarize_branches(root):
    groups = defaultdict(dict)
    for row in read(root/'branches.tsv'):
        key = row['role'],row['policy']
        groups[key].setdefault(row['seed'],{})[row['choice']]=row
    results = []
    for (role,policy),cases in groups.items():
        counts=Counter()
        for pair in cases.values():
            z,l=pair['赵括'],pair['廉颇']
            # The choice can advance RNG before shuffling. Drawing Nightmare
            # changes HP after entry even with identical pre-decision state.
            counts['differentHP']+=z['start']!=l['start']
            counts['zhaoLimit']+=z['result']=='Limit'
            counts['lianLimit']+=l['result']=='Limit'
            counts['zhaoHeld']+=z['result']=='Held'
            counts['lianHeld']+=l['result']=='Held'
            counts['bothHeld']+=z['result']==l['result']=='Held'
            counts['paid']+=int(z['meritCost'])
            counts['lost']+=int(z['itemsLost'])
        n=len(cases)
        results.append(dict(role=role,policy=policy,n=n,zhaoHeld=counts['zhaoHeld'],lianHeld=counts['lianHeld'],
                            bothHeld=counts['bothHeld'],differentOpeningHP=counts['differentHP'],zhaoLimit=counts['zhaoLimit'],lianLimit=counts['lianLimit'],
                            avgMeritPaid=round(counts['paid']/n,2),avgItemsLost=round(counts['lost']/n,2)))
    if results:
        table(root/'changping.csv',results)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', type=Path, nargs='?', default=Path('Logs/BalanceCurrent'))
    parser.add_argument('--shield-only', action='store_true')
    parser.add_argument('--yian', action='store_true', help='also compare all legal Yian orders')
    args=parser.parse_args()
    root = args.root
    info = json.loads((root/'inputs.json').read_text())
    if info['sources'] != fingerprints():
        sys.exit('Source changed. Re-run Tools/balance.py first.')
    mono=mono_bin()
    if not args.shield_only:
        branches(root,mono,info['roles'],args.yian)
    work = root/'shield-study'
    directory = work/'Shield'
    directory.mkdir(parents=True,exist_ok=True)
    cases = [r for r in read(root/'opening.tsv') if r['column']=='0' and r['zeroLock']=='1']
    if not cases:
        print('No certified opening locks to probe')
        return
    with (directory/'samples.tsv').open('w') as samples:
        for r in cases:
            prefix = r['replay'].rsplit('R0X',1)[0]
            # Balance alternates attack and defense slots. Test both on every seed.
            samples.write(('0\t0\t'+prefix+'\n')*2)
    subprocess.run([mono/'mono', root/'Balance.exe', 'pairs', 'Shield',work],check=True)
    cards = {r['card']:r for r in read(root/'cards.tsv')}
    groups = defaultdict(Counter)
    for r in read(directory/'pairs.tsv'):
        if r['base']!='Limit' or r['enemy']!='Routed':
            raise ValueError('unexpected opening '+str(r))
        groups[r['card'],r['removed']][r['test']]+=1
    results=[]
    for (k,removed), counts in groups.items():
        if sum(counts.values())!=len(cases):
            raise ValueError('sample mismatch '+k)
        results.append(dict(card=k,name=cards[k]['name'],rank=cards[k]['rank'],removed=removed,
                            n=len(cases),held=counts['Held'],limit=counts['Limit'],dead=counts['Overrun']))
    table(work/'recovery.csv',sorted(results,key=lambda r:-r['held']))
    print(work/'recovery.csv')


if __name__=='__main__':
    main()
