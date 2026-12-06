"""Prototype: lock-and-key loops.

For each loop of the ability schedule:
  1. The loop's ability is placed at a pickup location in room K (anywhere from room 3
     to two rooms before the guardian),
     reachable WITHOUT the ability from that room's entrance.
  2. Rooms before K are crossable without it; rooms after K may need it, and the
     generator prefers exits that do, so the ability matters right away.
  3. Up to 2 rooms before K get a LOCKED side branch: an exit only the ability opens,
     leading through 1-2 rooms to a reward location (also needing the ability or not).

Usage: python3 -I lockkey.py <RandomizerMod/Resources dir> [runs]
"""
import random, sys, os, time
sys.path.insert(0, os.path.dirname(__file__))
from rload import load

RES = sys.argv[1]
RUNS = int(sys.argv[2]) if len(sys.argv) > 2 else 20

data_t = load(f'{RES}/Data/transitions.json')
data_r = load(f'{RES}/Data/rooms.json')
data_l = load(f'{RES}/Data/locations.json')
logic_t = {t['Name']: t for t in load(f'{RES}/Logic/transitions.json')}
logic_l = {l['name']: l['logic'] for l in load(f'{RES}/Logic/locations.json')}
waypoints = {w['name']: w['logic'] for w in load(f'{RES}/Logic/waypoints.json')}
macros = load(f'{RES}/Logic/macros.json')
pools = load(f'{RES}/Data/pools.json')

OPPOSITE = {'Left': 'Right', 'Right': 'Left', 'Top': 'Bot', 'Bot': 'Top'}
INNATE = {'LEFTSLASH', 'RIGHTSLASH', 'UPSLASH', 'DOWNSLASH', 'FOCUS', 'SWIM', 'ROOMRANDO'}
START_SCENE, START_GATE = 'Crossroads_01', 'top1'
GUARDIAN_SCENE, GUARDIAN_ENTRY = 'Crossroads_10', 'right1'
EXCLUDED = {'Deepnest_01', 'Fungus1_31', 'Ruins1_31', 'Abyss_18', 'Fungus3_50'}
T1 = {'Forgotten Crossroads', 'Greenpath', 'Fungal Wastes'}
T2 = {'City of Tears', 'Royal Waterways', 'Fog Canyon'}
T3 = {'Deepnest', 'Crystal Peak', "Queen's Gardens", "Kingdom's Edge"}
T4 = {'Ancient Basin', 'Resting Grounds', 'Howling Cliffs'}

# Pickups that are shinies or chests in the base game: good places for an ability or reward.
PICKUP_POOLS = {'Skill', 'Charm', 'Mask', 'Vessel', 'Notch', 'Ore', 'Relic', 'Key', 'Geo'}
NPC_LOCATIONS = {'Sly', 'Sly_(Key)', 'Iselda', 'Salubra', 'Salubra_(Requires_Charms)', 'Leg_Eater',
                 'Grubfather', 'Seer', 'Egg_Shop', 'Start', 'Focus', 'Lemm'}
pickup_locs = set()
for p in pools:
    if p['Name'] in PICKUP_POOLS:
        pickup_locs.update(x for x in p.get('IncludeLocations', []) if x not in NPC_LOCATIONS)
locs_by_scene = {}
for name in pickup_locs:
    d = data_l.get(name)
    if d and name in logic_l:
        locs_by_scene.setdefault(d['SceneName'], []).append(name)
skill_scenes = {data_l[n]['SceneName'] for p in pools if p['Name'] == 'Skill'
                for n in p.get('IncludeLocations', []) if n in data_l}

# --- logic evaluation (same rules as Logic/LogicExpr.cs) ---
import re
TOKEN = re.compile(r'\s*([|+()]|[^\s|+()]+)')
_tree = {}
def tree(s):
    if s not in _tree:
        toks = [m.group(1) for m in TOKEN.finditer(s) if m.group(1).strip()]
        pos = 0
        def ex():
            nonlocal pos
            t = [cj()]
            while pos < len(toks) and toks[pos] == '|': pos += 1; t.append(cj())
            return t[0] if len(t) == 1 else ('|', t)
        def cj():
            nonlocal pos
            t = [at()]
            while pos < len(toks) and toks[pos] == '+': pos += 1; t.append(at())
            return t[0] if len(t) == 1 else ('+', t)
        def at():
            nonlocal pos
            tok = toks[pos]; pos += 1
            if tok == '(':
                e = ex(); pos += 1; return e
            return ('T', tok)
        _tree[s] = ex()
    return _tree[s]

def ev(node, true, items, depth=0):
    k = node[0]
    if k == '|': return any(ev(n, true, items, depth) for n in node[1])
    if k == '+': return all(ev(n, true, items, depth) for n in node[1])
    name = node[1]
    if name in true or name in ('ANY', 'TRUE'): return True
    if name.startswith('$CASTSPELL'): return items.get('SPELLS', 0) > 0   # as Logic/LogicExpr.cs (0.9.16)
    if name in ('FALSE', 'NONE') or name[0] in '$*' or name.endswith('/'): return False
    if name.startswith('COMBAT['): return True
    for op in '><=':
        i = name.find(op)
        if i > 0:
            try: n = int(name[i + 1:])
            except ValueError: return False
            have = items.get(name[:i], 0)
            return have > n if op == '>' else have < n if op == '<' else have == n
    if items.get(name, 0) > 0: return True
    if name in macros and macros[name] is not None and depth < 30:
        return ev(tree(macros[name]), true, items, depth + 1)
    return False

gates_by_scene = {}
for n, t in logic_t.items(): gates_by_scene.setdefault(t['sceneName'], []).append(n)

_room_cache = {}
def room_state(scene, entry, items):
    """(reachable gate names, reachable pickup locations) after entering scene by entry."""
    key = (scene, entry, tuple(sorted(items.items())))
    if key in _room_cache: return _room_cache[key]
    true = {f'{scene}[{entry}]'}
    gates = gates_by_scene.get(scene, [])
    changed = True
    while changed:
        changed = False
        for w, lg in waypoints.items():
            if w not in true and ev(tree(lg), true, items): true.add(w); changed = True
        for g in gates:
            if g not in true and ev(tree(logic_t[g]['logic']), true, items): true.add(g); changed = True
    locs = [l for l in locs_by_scene.get(scene, []) if ev(tree(logic_l[l]), true, items)]
    res = ([g for g in gates if g in true], locs)
    _room_cache[key] = res
    return res

def gname(full): return full[full.index('[') + 1:-1]
def two_way(full):
    d = data_t.get(full)
    return d is not None and d['Sides'] == 'Both' and d['Direction'] in OPPOSITE

def usable(scene, areas):
    r = data_r.get(scene)
    if not r or r['MapArea'] not in areas or scene in EXCLUDED or scene in skill_scenes: return False
    if scene in (START_SCENE, GUARDIAN_SCENE): return False
    return not any('Defeated_' in logic_t[g]['logic'] for g in gates_by_scene.get(scene, []))

def exits(scene, entry, items):
    return [g for g in room_state(scene, entry, items)[0] if gname(g) != entry and two_way(g)]

def gated_exits(scene, entry, before, after):
    """Exits the loop's ability opens: reachable with it, not without."""
    without = set(room_state(scene, entry, before)[0])
    return [g for g in exits(scene, entry, after) if g not in without]

class Loop:
    def __init__(self, rng, areas, before, after, length=15, branches=2):
        self.rng, self.areas, self.before, self.after = rng, areas, before, after
        # The ability can land anywhere from room 3 (so earlier rooms can hold locks)
        # to two rooms before the guardian (so later rooms can use it).
        self.length, self.k, self.branches = length, rng.randint(3, length - 2), branches
        self.ent = {}
        for full, d in data_t.items():
            if two_way(full) and usable(d['SceneName'], areas):
                self.ent.setdefault(d['Direction'], []).append(full)
        self.budget = 50000

    def items_for(self, room_no):
        return self.before if room_no <= self.k else self.after

    def build(self):
        self.chain = [(START_SCENE, START_GATE)]
        self.links, self.used = [], {START_SCENE}
        if not self.dfs(1): return None
        return self.add_branches()

    def dfs(self, n):
        self.budget -= 1
        if self.budget < 0: return False
        scene, entry = self.chain[-1]
        items = self.items_for(n)
        if n == self.k:
            # The ability's room: a pickup reachable without the ability.
            locs = room_state(scene, entry, self.before)[1]
            if not locs: return False
            self.ability_loc = self.rng.choice(locs)
        ex = exits(scene, entry, items)
        self.rng.shuffle(ex)
        if n > self.k:
            # Prefer exits the new ability opens, so it matters right away.
            gated = set(gated_exits(scene, entry, self.before, self.after))
            ex.sort(key=lambda g: g not in gated)
        if n == self.length:
            need = OPPOSITE[data_t[f'{GUARDIAN_SCENE}[{GUARDIAN_ENTRY}]']['Direction']]
            for g in ex:
                if data_t[g]['Direction'] == need:
                    self.links.append((g, f'{GUARDIAN_SCENE}[{GUARDIAN_ENTRY}]')); return True
            return False
        for g in ex:
            opts = [e for e in self.ent.get(OPPOSITE[data_t[g]['Direction']], [])
                    if data_t[e]['SceneName'] not in self.used]
            self.rng.shuffle(opts)
            if n + 1 < self.k:
                # Before the ability: prefer rooms with an exit only the ability opens (a lock).
                opts.sort(key=lambda e: not gated_exits(data_t[e]['SceneName'], gname(e), self.before, self.after))
            elif n + 1 > self.k:
                # After it: prefer rooms the ability lets you through.
                opts.sort(key=lambda e: not gated_exits(data_t[e]['SceneName'], gname(e), self.before, self.after))
            for nxt in opts[:6]:
                s = data_t[nxt]['SceneName']
                if not exits(s, gname(nxt), self.items_for(n + 1)): continue
                self.chain.append((s, gname(nxt))); self.used.add(s); self.links.append((g, nxt))
                if self.dfs(n + 1): return True
                self.chain.pop(); self.used.discard(s); self.links.pop()
        return False

    def add_branches(self):
        """Locked side branches off rooms before the ability, each ending at a reward."""
        used_gates = {a for a, b in self.links} | {b for a, b in self.links}
        candidates = []
        for i, (scene, entry) in enumerate(self.chain[:self.k - 1]):
            for g in gated_exits(scene, entry, self.before, self.after):
                if g not in used_gates: candidates.append((i + 1, g))
        self.rng.shuffle(candidates)
        branches = []
        for room_no, lock in candidates:
            if len(branches) == self.branches: break
            pocket = self.pocket(lock)
            if pocket: branches.append((room_no, lock, pocket))
        return branches

    def pocket(self, lock, depth=2):
        """1-2 rooms behind a locked exit, ending in a room with a reachable reward."""
        want = OPPOSITE[data_t[lock]['Direction']]
        opts = [e for e in self.ent.get(want, []) if data_t[e]['SceneName'] not in self.used]
        self.rng.shuffle(opts)
        for nxt in opts[:12]:
            s = data_t[nxt]['SceneName']
            rewards = room_state(s, gname(nxt), self.after)[1]
            if rewards:
                self.used.add(s)
                return [(lock, nxt, self.rng.choice(rewards))]
            if depth > 1:
                for g in exits(s, gname(nxt), self.after)[:4]:
                    self.used.add(s)
                    rest = self.pocket(g, depth - 1)
                    if rest: return [(lock, nxt, None)] + rest
                    self.used.discard(s)
        return None

SCHEDULE = [  # (loop, ability terms added this loop). Dive and Lantern open no exits, so they aren't keys.
    (1, {'LEFTDASH': 1, 'RIGHTDASH': 1}),          # Mothwing Cloak
    (2, {'LEFTCLAW': 1}),                           # first Claw half (shown: left)
    (3, {'RIGHTCLAW': 1}),                          # second Claw half
    (4, {'LEFTSUPERDASH': 1, 'RIGHTSUPERDASH': 1}), # Crystal Heart or Isma's Tear (shown: Crystal Heart)
    (5, {'WINGS': 1}),                              # Monarch Wings
    (6, {'ACID': 1}),                               # the other one (shown: Isma's Tear)
    (7, {'LEFTDASH': 2, 'RIGHTDASH': 2}),           # Shade Cloak
]

if __name__ == '__main__':
    have = {k: 1 for k in INNATE}
    for loop, gain in SCHEDULE:
        areas = T1 | (T2 if loop >= 3 else set()) | (T3 if loop >= 5 else set()) | (T4 if loop >= 7 else set())
        before = dict(have)
        after = dict(have); after.update(gain)
        ok = nbr = gated_after = 0; t0 = time.time(); sample = None
        tries_total = 0
        for seed in range(RUNS):
            # Retry a few seeds until the loop has at least one lock.
            for attempt in range(10):
                L = Loop(random.Random(seed * 7919 + loop * 31 + attempt), areas, before, after)
                br = L.build()
                tries_total += 1
                if br: break
            if br is None: continue
            ok += 1; nbr += len(br)
            gated_after += sum(1 for i, (a, b) in enumerate(L.links[L.k:], L.k + 1)
                               if a in set(gated_exits(*L.chain[i - 1], before, after)))
            if sample is None: sample = (L, br)
        ms = (time.time() - t0) / RUNS * 1000
        print(f'loop {loop}: {ok}/{RUNS} built ({tries_total / RUNS:.1f} tries) | avg locked branches {nbr / max(ok, 1):.1f} | '
              f'avg main-path exits after the pickup that need the ability {gated_after / max(ok, 1):.1f} | {ms:.0f} ms')
        if sample and loop in (1, 2):
            L, br = sample
            print(f'   e.g. ability at {L.ability_loc} in room {L.k} ({L.chain[L.k - 1][0]})')
            for room_no, lock, pocket in br:
                print(f'   locked exit in room {room_no}: {lock} -> ' +
                      ' -> '.join(f'{b}' + (f' [reward: {r}]' if r else '') for a, b, r in pocket))
        have = after
