"""Validate three 30,000-run matrices. Pass chapter 1, 6, 20 CSVs and the report path."""
import csv
import statistics
import sys
from collections import Counter, defaultdict
from pathlib import Path

def evaluate(chapter, path):
    results = defaultdict(list)
    unique = set()
    counts = Counter()
    for row in csv.DictReader(Path(path).read_text(encoding='utf-8-sig').splitlines()):
        mode, stage, tier, seed = (int(row[k]) for k in ('mode','stage','tier','seed'))
        key = mode, stage, tier, seed
        if key in unique or row['result'] not in ('win','loss') or not 1 <= int(row['turns']) <= 240:
            raise ValueError(f'Invalid or duplicate match {chapter} {row}')
        unique.add(key)
        counts[row['result']] += 1
        results[mode, stage, tier].append(row)
    rows = []
    expected = set()
    for mode in range(1, 9):
        for stage in range(1, 31 if mode == 3 else 11):
            line = [chapter, mode, stage]
            for tier in range(3):
                expected.update((mode, stage, tier, 30017+79*i) for i in range(100))
                games = results[mode, stage, tier]
                if len(games) != 100:
                    raise ValueError(f'Missing games at {chapter}/{mode}/{stage}/{tier}')
                turns = [int(r['turns']) for r in games]
                line += [sum(r['result']=='win' for r in games), statistics.median(turns), max(turns)]
            rows.append(line)
    if unique != expected:
        raise ValueError(f'Wrong seed set chapter {chapter}')
    print(chapter, counts, 'maximum turns', max(max(r[5::3]) for r in rows))
    for mode in range(1, 9):
        group = [r for r in rows if r[1] == mode]
        print(mode, 'mean', [round(statistics.mean(r[i] for r in group),1) for i in (3,6,9)], 'last', group[-1][3::3])
    return rows

if __name__ == '__main__':
    if len(sys.argv) != 5:
        sys.exit(__doc__)
    output = [['chapter','mode','stage']+[tier+'_'+k for tier in ('start','mid','high') for k in ('wins_of_100','median_turns','max_turns')]]
    for number, source in zip((1,6,20),sys.argv[1:4]):
        output.extend(evaluate(number, source))
    with open(sys.argv[4], 'w', newline='', encoding='utf-8-sig') as csvfile:
        csv.writer(csvfile,lineterminator='\n').writerows(output)

