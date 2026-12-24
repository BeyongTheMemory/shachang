"""Pair SC102 decisions by role, seed and policy, checking the exact pre-order replay."""
import csv
from collections import defaultdict
from pathlib import Path

roles = {'Cavalry': '骑兵', 'Archer': '弓手', 'Infantry': '剑士', 'Shield': '盾兵'}
orders = {'长平': {1: '离间迎赵括', 2: '拒绝战廉颇'}, '宜安': {1: '守营', 3: '随征', 2: '合兵'}}
runs = [defaultdict(dict), defaultdict(dict)]
for role, name in roles.items():
    with open(role + '.tsv', encoding='utf-8') as f:
        for row in csv.reader(f, delimiter='\t'):
            who, seed, style, chapter, order, funds, acts, saved, wins, prefix, replay, mode = row
            pairs = runs[int(mode)]
            key = (chapter, name, int(seed), style)
            d = int(order)
            assert who == role and d not in pairs[key] and replay.startswith(prefix)
            pairs[key][d] = (int(acts) >= 1, int(acts) == 3, int(wins) == 3, int(saved), int(funds), prefix)
    with open(Path('data') / role / 'runs.tsv', encoding='utf-8') as f:
        assert all(r['result'] != 'Limit' for r in csv.DictReader(f, delimiter='\t'))

for (chapter, _, _, _), group in list(runs[0].items()) + list(runs[1].items()):
    if 0 in group:
        assert len(group) == 1 and not group[0][0]
        continue
    assert len({v[4:] for v in group.values()}) == 1
    assert set(group) == ({1, 2} if chapter == '长平' else {1, 2, 3} if group[1][4] >= 200 else {1, 3})
assert {k for k in runs[0] if k[0] == '宜安'} == set(runs[1])
pairs = {k: v for k, v in runs[0].items() if 0 not in v}
# Compare to the original policy, including its seed-dependent choice in Changping.
for chapter, expected in [('长平', (1848, 1170)), ('宜安', (1753, 911))]:
    baseline = [v[1 + seed % 2 if ch == '长平' else 1][0]
                for (ch, _, seed, _), v in pairs.items() if ch == chapter]
    assert (len(baseline), sum(baseline)) == expected

with open('orders.tsv', 'w', encoding='utf-8') as f:
    out = csv.writer(f, delimiter='\t', lineterminator='\n')
    out.writerow(['战役', '样本', '军令', '到达军议', '过首关', '过三关', '正式三胜', '过首关且桓齮生还',
                  '仅此令过首关', '仅此令过三关'])
    for chapter, options in orders.items():
        for segment in ['全部', *roles.values(), '稳守', '抢攻'] + (['军功≥200'] if chapter == '宜安' else []):
            groups = [v for (ch, role, _, style), v in pairs.items() if ch == chapter and
                      segment in ('全部', role, '稳守' if style == 'guard' else '抢攻',
                                  '军功≥200' if v[1][4] >= 200 else '')]
            choices = [d for d in options if all(d in v for v in groups)]
            for d in choices:
                totals = [sum(v[d][i] for v in groups) for i in range(4)]
                if chapter == '长平':
                    totals[3] = '—'
                only = [sum(v[d][i] and not any(v[j][i] for j in choices if j != d)
                            for v in groups) for i in (0, 1)]
                out.writerow([chapter, segment, options[d], len(groups), *totals, *only])
print(len(pairs), 'paired decisions,', sum(map(len, pairs.values())), 'branches')

with open('reserve.tsv', 'w', encoding='utf-8') as f:
    out = csv.writer(f, delimiter='\t', lineterminator='\n')
    out.writerow(['购物', '样本', '军令', '出发', '到达军议', '可合兵', '过首关', '过三关', '正式三胜', '过首关且桓齮生还'])
    for mode, data in enumerate(runs):
        groups = [v for k, v in data.items() if k[0] == '宜安']
        assert len(groups) == 2040
        for rich in [False, True]:
            pool = [v for v in groups if 2 in v or not rich]
            for d in ([1, 3, 2] if rich else [1, 3, 2, 4]):
                # If the united order is not available, use guard (2) or follow (4).
                pick = [v[0] if 0 in v else v[2] if d in (2, 4) and 2 in v else v[3 if d in (3, 4) else 1]
                        for v in pool]
                out.writerow(['预留' if mode else '常规', '能合兵' if rich else '全部',
                              {1:'守营', 3:'随征', 2:'合兵' if rich else '优先合兵否则守营', 4:'优先合兵否则随征'}[d],
                              len(pool), sum(0 not in v for v in pool), sum(2 in v for v in pool),
                              *(sum(v[i] for v in pick) for i in range(4))])

with open('replays.txt', 'w', encoding='utf-8') as f:
    for mode, chapter, seed in [(0, '长平', 601), (0, '宜安', 877), (1, '宜安', 107)]:
        group = runs[mode][chapter, '弓手', seed, 'rush']
        print(group[1][5], file=f)
