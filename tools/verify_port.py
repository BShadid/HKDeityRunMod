"""Checks the C# port's design choices against the Python reference.
1. Relevant-waypoint closure gives the same reachable exits as evaluating all waypoints.
2. Every loop 1-8 (area tiers as in LoopPlans.cs) generates a 15-room chain with no abilities.
Usage: python3 -I verify_port.py <RandomizerMod/Resources dir>
"""
import random, sys, time, importlib.util, os
RES = sys.argv[1]
sys.argv = [sys.argv[0], RES, '1', '15']
spec = importlib.util.spec_from_file_location('cf', os.path.join(os.path.dirname(__file__), 'chainfind.py'))
cf = importlib.util.module_from_spec(spec)
import io, contextlib
with contextlib.redirect_stdout(io.StringIO()):
    spec.loader.exec_module(cf)

# C#-style comparisons on ability counts.
def ev(node, true, items, depth=0):
    kind = node[0]
    if kind == '|': return any(ev(n, true, items, depth) for n in node[1])
    if kind == '+': return all(ev(n, true, items, depth) for n in node[1])
    name = node[1]
    if name in true: return True
    if name in ('ANY', 'TRUE'): return True
    if name in ('FALSE', 'NONE'): return False
    if name[0] in '$*' or name.endswith('/'): return False
    if name.startswith('COMBAT['): return True
    for op in '><=':
        i = name.find(op)
        if i > 0:
            try: n = int(name[i+1:])
            except ValueError: return False
            have = items.get(name[:i], 0)
            return have > n if op == '>' else have < n if op == '<' else have == n
    if items.get(name, 0) > 0: return True
    if name in cf.macros and depth < 30:
        m = cf.macros[name]
        return m is not None and ev(cf.tree(m), true, items, depth + 1)
    return False

def terms(node, out):
    if node[0] in '|+':
        for n in node[1]: terms(n, out)
    else: out.add(node[1])

relevant_cache = {}
def relevant(scene):
    if scene in relevant_cache: return relevant_cache[scene]
    seen, pending, res = set(), [], []
    def walk(t):
        s = set(); terms(t, s)
        for x in s:
            if x not in seen: seen.add(x); pending.append(x)
    for g, t in cf.logic_t.items():
        if t['sceneName'] == scene: walk(cf.tree(t['logic']))
    while pending:
        x = pending.pop()
        if x in cf.waypoints: res.append(x); walk(cf.tree(cf.waypoints[x]))
        elif x in cf.macros and cf.macros[x] is not None: walk(cf.tree(cf.macros[x]))
    relevant_cache[scene] = res
    return res

def reach(scene, entry, items, only_relevant):
    gates = [n for n, t in cf.logic_t.items() if t['sceneName'] == scene]
    wps = relevant(scene) if only_relevant else list(cf.waypoints)
    true = {f'{scene}[{entry}]'}
    changed = True
    while changed:
        changed = False
        for w in wps:
            if w not in true and ev(cf.tree(cf.waypoints[w]), true, items): true.add(w); changed = True
        for g in gates:
            if g not in true and ev(cf.tree(cf.logic_t[g]['logic']), true, items): true.add(g); changed = True
    return sorted(g for g in gates if g in true)

items0 = {k: 1 for k in cf.INNATE}
# 1. Closure equivalence over every two-way entrance in the game.
mismatch = 0; checked = 0
for full, d in cf.data_t.items():
    if d['Sides'] != 'Both' or full not in cf.logic_t: continue
    s, g = d['SceneName'], cf.gate_name(full)
    checked += 1
    if reach(s, g, items0, True) != reach(s, g, items0, False): mismatch += 1; print('MISMATCH', full)
print(f'closure check: {checked} entrances, {mismatch} mismatches')

# 2. Every loop's area tier generates.
T1 = {'Forgotten Crossroads', 'Greenpath', 'Fungal Wastes'}
T2 = {'City of Tears', 'Royal Waterways', 'Fog Canyon'}
T3 = {'Deepnest', 'Crystal Peak', "Queen's Gardens", "Kingdom's Edge"}
T4 = {'Ancient Basin', 'Resting Grounds', 'Howling Cliffs'}
cf.reachable_gates = lambda scene, entry, items: [f'{scene}[{g}]' for g in [x[x.index('[')+1:-1] for x in reach(scene, entry, items, True)]]
for loop in range(1, 9):
    areas = set(T1) | (T2 if loop >= 3 else set()) | (T3 if loop >= 5 else set()) | (T4 if loop >= 7 else set())
    cf.ALLOWED_AREAS.clear(); cf.ALLOWED_AREAS.update(areas)
    cf.entrances.clear()
    for full, d in cf.data_t.items():
        if cf.two_way_edge(full) and cf.usable_room(d['SceneName']):
            cf.entrances.setdefault(d['Direction'], []).append(full)
    ok = 0; t0 = time.time(); areas_seen = {}
    for seed in range(10):
        links = cf.build_chain(random.Random(seed * 1009 + loop), items0, 15)
        if links:
            ok += 1
            for a, b in links:
                ar = cf.data_r[cf.data_t[b]['SceneName']]['MapArea']; areas_seen[ar] = areas_seen.get(ar, 0) + 1
    print(f'loop {loop}: {ok}/10 seeds found a chain, {(time.time()-t0)/10*1000:.0f} ms each; rooms by area: {areas_seen}')

# 3. Pickup spots: the C# closure (exits' and pickups' waypoints) matches evaluating all waypoints.
import importlib.util as _u
_spec = _u.spec_from_file_location('lk', os.path.join(os.path.dirname(__file__), 'lockkey.py'))
lk = _u.module_from_spec(_spec)
sys.argv = [sys.argv[0], RES]
with contextlib.redirect_stdout(io.StringIO()):
    _spec.loader.exec_module(lk)
def relevant_with_pickups(scene):
    seen, pending, res = set(), [], []
    def walk(t):
        s = set(); terms(t, s)
        for x in s:
            if x not in seen: seen.add(x); pending.append(x)
    for g, t in cf.logic_t.items():
        if t['sceneName'] == scene: walk(cf.tree(t['logic']))
    for l in lk.locs_by_scene.get(scene, []): walk(cf.tree(lk.logic_l[l]))
    while pending:
        x = pending.pop()
        if x in cf.waypoints: res.append(x); walk(cf.tree(cf.waypoints[x]))
        elif x in cf.macros and cf.macros[x] is not None: walk(cf.tree(cf.macros[x]))
    return res
def pickups(scene, entry, items, only_relevant):
    gates = [n for n, t in cf.logic_t.items() if t['sceneName'] == scene]
    wps = relevant_with_pickups(scene) if only_relevant else list(cf.waypoints)
    true = {f'{scene}[{entry}]'}; changed = True
    while changed:
        changed = False
        for w in wps:
            if w not in true and ev(cf.tree(cf.waypoints[w]), true, items): true.add(w); changed = True
        for g in gates:
            if g not in true and ev(cf.tree(cf.logic_t[g]['logic']), true, items): true.add(g); changed = True
    return sorted(l for l in lk.locs_by_scene.get(scene, []) if ev(cf.tree(lk.logic_l[l]), true, items))
mm = n = 0
for full, d in cf.data_t.items():
    s = d['SceneName']
    if d['Sides'] != 'Both' or full not in cf.logic_t or s not in lk.locs_by_scene: continue
    for items in (items0, dict(items0, LEFTDASH=1, RIGHTDASH=1, LEFTCLAW=1, RIGHTCLAW=1, WINGS=1)):
        n += 1
        if pickups(s, cf.gate_name(full), items, True) != pickups(s, cf.gate_name(full), items, False): mm += 1
print(f'pickup closure check: {n} entrance/ability cases, {mm} mismatches')
