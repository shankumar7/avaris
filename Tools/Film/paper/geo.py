"""The levels of the game as plain geometry, in millimetres, packed by differences."""
import json, lzma
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent
def load(level):
    raw = lzma.decompress((HERE / 'model' / f'{level}.xz').read_bytes()); n = int.from_bytes(raw[:4], 'little'); meta = json.loads(raw[4:4+n]); raw = np.frombuffer(raw, np.uint8, offset=4+n)
    many = sum(o['v'] for o in meta); tris = sum(c for o in meta for _, c in o['s'])
    flat = np.frombuffer(raw[:many*12].reshape(4, -1).T.tobytes(), '<i4').reshape(3, -1); v = np.cumsum(flat, 1).T / 1000
    t = np.cumsum(np.frombuffer(raw[many*12:].reshape(4, -1).T.tobytes(), '<i4')).reshape(-1, 3)
    out, i, j = [], 0, 0
    for o in meta:
        subs = []
        for name, c in o['s']: subs.append((name, t[j:j+c])); j += c
        out.append(dict(name=o['n'], on=bool(o['on']), origin=np.float32(o['o']), basis=np.float32(o['b']).reshape(3, 3), v=np.float32(v[i:i+o['v']]), subs=subs)); i += o['v']
    return out
