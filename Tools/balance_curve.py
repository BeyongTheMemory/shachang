"""Audit campaign progression from a completed balance.py run, counting each act once."""
import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path
import sys

sys.dont_write_bytecode = True
from balance_report import pct, read, table


# Design bands for this project, measured on entries into each act.
TARGETS = {1: (60, 70), 2: (60, 70), 3: (55, 70)}


def curve(root):
    meta = json.loads((root / 'inputs.json').read_text())
    roles, n = meta['roles'], meta['seeds']
    policies = ('guard', 'rush')
    expected = {(p, i) for p in policies for i in range(n)}
    stage, chapters, threats = (defaultdict(Counter) for _ in range(3))
    paired = []
    pressure = defaultdict(Counter)
    for role in roles:
        runs, last, seen = {}, {}, set()
        for row in read(root / role / 'runs.tsv'):
            key = row['policy'], int(row['seed'])
            cleared, act = int(row['cleared']), int(row['act'])
            if (key in runs or not row['replay'].startswith(f"{meta['version']}-{key[1]}-")
                    or not 1 <= act <= 3 or cleared != (3 if row['result'] == 'Clear' else act - 1)):
                raise ValueError(f'Invalid campaign {role} {key}')
            runs[key] = cleared, row['result']
        if runs.keys() != expected:
            raise ValueError(f'Incomplete campaigns for {role}')
        for f in read(root / role / 'fights.tsv'):
            policy, seed, act = f['policy'], int(f['seed']), int(f['act'])
            key = policy, seed, act
            chapter, result = f['chapter'], f['result']
            if ((policy, seed) not in runs or act not in (1, 2, 3)
                    or (key in last and (last[key][0] != chapter or last[key][2] in ('Overrun', 'Limit')))):
                raise ValueError(f'Invalid battle sequence {role} {key}')
            last[key] = chapter, f['room'], result
            encounter = (key, f['room'], f['enemy'], f['name'])
            values = pressure[act, f['room']]
            values['n'] += 1
            values['repeat'] += encounter in seen
            values[result] += 1
            if result in ('Held', 'Escaped'):
                loss = int(f['start']) - int(f['end'])
                values['won'] += 1
                values['netLoss'] += loss
                values['noNetLoss'] += loss <= 0
                values['oneRound'] += int(f['rounds']) == 1
                values['repeatNoLoss'] += encounter in seen and loss <= 0
            seen.add(encounter)
            for who in (role, 'All'):
                counts = threats[who, act, f['room'], f['enemy'], f['name']]
                counts['n'] += 1
                counts[result] += 1
                if result != 'Limit':
                    counts['netLoss'] += int(f['start']) - int(f['end'])
                    counts['turns'] += int(f['rounds'])
        for (policy, seed), (cleared, result) in runs.items():
            for act in range(1, min(cleared + 1, 3) + 1):
                # Multiple fights at one node (e.g. Xiangfan) are one chapter attempt.
                chapter, room, outcome = last.pop((policy, seed, act))
                passed = cleared >= act
                if (passed and outcome not in ('Held', 'Escaped')) or (not passed and outcome != result):
                    raise ValueError(f'Inconsistent outcome {role} {policy} {seed} act {act}')
                for who in (role, 'All'):
                    targets = [stage[who, p, act] for p in (policy, 'All')]
                    targets.append(chapters[who, act, chapter])
                    for counts in targets:
                        counts['entered'] += 1
                        if passed:
                            counts['pass'] += 1
                            counts['withoutBoss'] += room != 'Boss'
                        elif outcome == 'Limit':
                            counts['limit'] += 1
                        else:
                            counts[room] += 1
                            counts['dead'] += 1
        if last:
            raise ValueError(f'Unexpected extra battles for {role}')
        for act in (1, 2, 3):
            pairs = Counter((runs['guard', i][0] >= act, runs['rush', i][0] >= act) for i in range(n))
            paired.append(dict(role=role, act=act, n=n, both=pairs[True, True], neither=pairs[False, False],
                               guardOnly=pairs[True, False], rushOnly=pairs[False, True],
                               guardAdvantagePP=pct(pairs[True, False]-pairs[False, True], n)))

    def stats(t):
        return dict(entered=t['entered'], passed=t['pass'], conditionalPct=pct(t['pass'], t['entered']),
                    withoutBoss=t['withoutBoss'], dead=t['dead'], limit=t['limit'],
                    smallDeaths=t['Skirmish'], eliteDeaths=t['Elite'], bossDeaths=t['Boss'])

    rows = []
    for (role, policy, act), t in sorted(stage.items()):
        start = stage[role, policy, 1]['entered']
        if act > 1 and t['entered'] != stage[role, policy, act - 1]['pass']:
            raise ValueError(f'Invalid transition {role} {policy} {act}')
        failed = start - stage.get((role, policy, 3), Counter())['pass']
        rows.append(dict(role=role, policy=policy, act=act, n=start, **stats(t),
                         cumulativePct=pct(t['pass'], start),
                         shareOfNonClearsPct=pct(t['dead'] + t['limit'], failed)))
    out = root / 'summary'
    out.mkdir(exist_ok=True)
    table(out / 'curve.csv', rows)
    targets = []
    for row in rows:
        if row['policy'] != 'All':
            continue
        lo, hi = TARGETS[row['act']]
        n, wins = row['entered'], row['passed']
        status = ('noEntries' if not n else 'below' if 100*wins < lo*n else
                  'above' if 100*wins > hi*n else 'inBand')
        targets.append(dict(role=row['role'], act=row['act'], entered=n, passed=wins,
                            conditionalPct=row['conditionalPct'], minPct=lo, maxPct=hi, status=status))
    table(out / 'targets.csv', targets)
    table(out / 'pressure.csv', [
        dict(act=a, room=r, n=t['n'], dead=t['Overrun'], limit=t['Limit'], won=t['won'],
             meanNetLossWon=round(t['netLoss']/t['won'], 2) if t['won'] else '',
             oneRoundWon=t['oneRound'], noNetLossWon=t['noNetLoss'], repeats=t['repeat'],
             repeatNoNetLossWon=t['repeatNoLoss'])
        for (a, r), t in sorted(pressure.items())])
    table(out / 'chapter_curve.csv', [
        dict(role=r, act=a, chapter=c, **stats(t)) for (r, a, c), t in sorted(chapters.items())])
    table(out / 'policy_pairs.csv', paired)
    fights = []
    for (role, act, room, enemy, name), t in sorted(threats.items()):
        valid = t['n'] - t['Limit']
        fights.append(dict(role=role, act=act, room=room, enemy=enemy, name=name, n=t['n'],
                           dead=t['Overrun'], limit=t['Limit'], deathPct=pct(t['Overrun'], t['n']),
                           meanNetLoss=round(t['netLoss']/valid, 2) if valid else '',
                           meanRounds=round(t['turns']/valid, 2) if valid else ''))
    table(out / 'threats.csv', fights)
    for row in rows:
        if row['role'] == row['policy'] == 'All':
            print(row)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', type=Path)
    curve(parser.parse_args().root)
