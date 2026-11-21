"""Prototype loop generator for the deity roguelike mod.

Reads RandomizerMod 4's logic data and builds a chain of rooms that can be
crossed with a given set of abilities. This is the reference implementation
for the C# generator; for the slice it produces a fixed chain to hard-code.

Usage: python3 -I chainfind.py <RandomizerMod/Resources dir> [seed] [length] [prefix.json]
prefix.json: a list of {"exit","entry"} links to keep at the start (already playtested).
"""
import json, random, re, sys
sys.path.insert(0, __import__('os').path.dirname(__file__))
from rload import load

RES = sys.argv[1]
SEED = int(sys.argv[2]) if len(sys.argv) > 2 else 1
LENGTH = int(sys.argv[3]) if len(sys.argv) > 3 else 14
PREFIX = json.load(open(sys.argv[4])) if len(sys.argv) > 4 else []

# What a fresh Knight can do with no movement abilities.
INNATE = {'ANY', 'TRUE', 'LEFTSLASH', 'RIGHTSLASH', 'UPSLASH', 'DOWNSLASH',
          'FOCUS', 'SWIM', 'ROOMRANDO'}

ALLOWED_AREAS = {'Forgotten Crossroads', 'Greenpath', 'Fungal Wastes'}
# Rooms the logic calls crossable but playtesting showed aren't, for this ability set.
EXCLUDED_SCENES = {
    'Deepnest_01',  # floor collapses into an uncrossable gap (slice playtest, Nov 2026)
    # Toll rooms: a player can arrive with no Geo, especially early in loop 1.
    'Fungus1_31',   # Greenpath toll: had to pay 50 Geo to proceed (slice playtest 2)
    'Ruins1_31', 'Abyss_18', 'Fungus3_50',
}
START_SCENE, START_GATE = 'Crossroads_01', 'top1'      # bottom of the well
GUARDIAN_SCENE, GUARDIAN_ENTRY, GUARDIAN_EXIT = 'Crossroads_10', 'right1', 'left1'
OPPOSITE = {'Left': 'Right', 'Right': 'Left', 'Top': 'Bot', 'Bot': 'Top'}

data_t = load(f'{RES}/Data/transitions.json')
data_r = load(f'{RES}/Data/rooms.json')
logic_t = {t['Name']: t for t in load(f'{RES}/Logic/transitions.json')}
waypoints = {w['name']: w['logic'] for w in load(f'{RES}/Logic/waypoints.json')}
macros = load(f'{RES}/Logic/macros.json')

TOKEN = re.compile(r'\s*([|+()]|[^\s|+()]+)')

def tokenize(s):
    return [m.group(1) for m in TOKEN.finditer(s) if m.group(1).strip()]

def parse(tokens):
    """Parse into nested ('|', [...]) / ('+', [...]) / ('T', name)."""
    pos = 0
    def expr():
        nonlocal pos
        terms = [conj()]
        while pos < len(tokens) and tokens[pos] == '|':
            pos += 1; terms.append(conj())
        return terms[0] if len(terms) == 1 else ('|', terms)
    def conj():
        nonlocal pos
        terms = [atom()]
        while pos < len(tokens) and tokens[pos] == '+':
            pos += 1; terms.append(atom())
        return terms[0] if len(terms) == 1 else ('+', terms)
    def atom():
        nonlocal pos
        tok = tokens[pos]; pos += 1
        if tok == '(':
            e = expr(); pos += 1  # skip ')'
            return e
        return ('T', tok)
    return expr()

_cache = {}
def tree(logic):
    if logic not in _cache:
        _cache[logic] = parse(tokenize(logic))
    return _cache[logic]

def ev(node, true, items, depth=0):
    kind = node[0]
    if kind == '|':
        return any(ev(n, true, items, depth) for n in node[1])
    if kind == '+':
        return all(ev(n, true, items, depth) for n in node[1])
    name = node[1]
    if name in true or name in items:
        return True
    if name.startswith('$') or any(c in name for c in '<>='):
        return False                     # state checks and comparisons: be conservative
    if name.startswith('COMBAT['):
        return True                      # the player fights; difficulty is our call
    if name in macros and depth < 30:
        m = macros[name]
        return m is not None and ev(tree(m), true, items, depth + 1)
    return False

def reachable_gates(scene, entry_gate, items):
    """Gates of `scene` reachable after entering through `entry_gate`."""
    gates = [n for n, t in logic_t.items() if t['sceneName'] == scene]
    true = {f'{scene}[{entry_gate}]'}
    changed = True
    while changed:
        changed = False
        for name, logic in waypoints.items():
            if name not in true and ev(tree(logic), true, items):
                true.add(name); changed = True
        for g in gates:
            if g not in true and ev(tree(logic_t[g]['logic']), true, items):
                true.add(g); changed = True
    return [g for g in gates if g in true]

def gate_name(full):
    return full[full.index('[') + 1:-1]

def usable_room(scene):
    room = data_r.get(scene)
    if not room or room['MapArea'] not in ALLOWED_AREAS or scene in EXCLUDED_SCENES:
        return False
    if scene in (START_SCENE, GUARDIAN_SCENE):
        return False
    # Skip rooms with bosses or story fights in their traversal logic.
    for t in logic_t.values():
        if t['sceneName'] == scene and 'Defeated_' in t['logic']:
            return False
    return True

def two_way_edge(full):
    d = data_t[full]
    return d['Sides'] == 'Both' and d['Direction'] in OPPOSITE

# Index of possible entrances by direction.
entrances = {}
for full, d in data_t.items():
    if two_way_edge(full) and usable_room(d['SceneName']):
        entrances.setdefault(d['Direction'], []).append(full)

def exits_from(scene, entry, items):
    out = []
    for g in reachable_gates(scene, entry, items):
        if gate_name(g) != entry and two_way_edge(g):
            out.append(g)
    return out

def build_chain(rng, items, length, prefix=()):
    chain = [(START_SCENE, START_GATE)]  # list of (scene, entry gate)
    links = []                            # list of (exit full name, entry full name)
    used = {START_SCENE}
    for link in prefix:
        nxt = link['entry']
        chain.append((data_t[nxt]['SceneName'], gate_name(nxt)))
        used.add(data_t[nxt]['SceneName'])
        links.append((link['exit'], nxt))
    def dfs():
        scene, entry = chain[-1]
        exits = exits_from(scene, entry, items)
        rng.shuffle(exits)
        if len(chain) == length:
            # Last room must exit Left into the guardian's right1 gate.
            for ex in exits:
                if data_t[ex]['Direction'] == 'Left':
                    links.append((ex, f'{GUARDIAN_SCENE}[{GUARDIAN_ENTRY}]'))
                    return True
            return False
        for ex in exits:
            want = OPPOSITE[data_t[ex]['Direction']]
            options = [e for e in entrances.get(want, []) if data_t[e]['SceneName'] not in used]
            rng.shuffle(options)
            for nxt in options[:6]:
                s = data_t[nxt]['SceneName']
                if not exits_from(s, gate_name(nxt), items):
                    continue
                chain.append((s, gate_name(nxt))); used.add(s); links.append((ex, nxt))
                if dfs():
                    return True
                chain.pop(); used.discard(s); links.pop()
        return False
    return links if dfs() else None

rng = random.Random(SEED)
links = build_chain(rng, INNATE, LENGTH, PREFIX)
if not links:
    sys.exit('No chain found')
print(json.dumps([{'exit': a, 'entry': b} for a, b in links], indent=2))
