"""Shares the pictures between machines: parts.py PART PARTS [SHOT ...] prints 'SHOT FROM:TO' for one of them."""
import sys
from shots import SHOTS
COST = dict(table=12, street=15, gate=16, scales=18, mill=8, granary=20, colossus=16, meridian=20, roots=32, bridges=24, still=34, choir=52, sluice=44, maker=18, finale=8)   # Seconds for a picture, roughly
part, parts, wanted = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3:]
every = [(n, f) for n, (a, b, s) in SHOTS.items() if s and (not wanted or n in wanted) for f in range(b - a)]
total, done, mine = sum(COST[n] for n, _ in every), 0, {}
for n, f in every:
    if int(done * parts / total) == part: mine.setdefault(n, []).append(f)
    done += COST[n]
for n, f in mine.items(): print(n, f'{f[0]}:{f[-1] + 1}')
