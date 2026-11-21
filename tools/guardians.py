"""Which guardians can close each loop: arenas whose way home only opens once the boss falls.

A route is (entry gate, exit gate): from the entry the boss can be fought, and the exit is
reachable only after the Defeated_ waypoint is true. Uses the abilities the player has at the
end of each loop (the ability schedule).
Usage: python3 -I guardians.py <RandomizerMod/Resources dir>
"""
import sys, os, importlib.util, io, contextlib
RES = sys.argv[1]
sys.argv = [sys.argv[0], RES]
spec = importlib.util.spec_from_file_location('lk', os.path.join(os.path.dirname(__file__), 'lockkey.py'))
lk = importlib.util.module_from_spec(spec)
with contextlib.redirect_stdout(io.StringIO()):
    spec.loader.exec_module(lk)

TIERS = {
    1: ['False_Knight', 'Hornet_1', 'Gruz_Mother', 'Brooding_Mawlek', 'Massive_Moss_Charger'],
    2: ['Mantis_Lords', 'Dung_Defender', 'Crystal_Guardian', 'Flukemarm'],
    3: ['Soul_Master', 'Broken_Vessel', 'Nosk', 'Hive_Knight'],
    4: ['Watcher_Knights', 'Traitor_Lord', 'Hornet_2', 'Enraged_Guardian', 'Collector'],
}
import re
def scene_of(wp):
    m = re.findall(r'([A-Za-z0-9_]+)\[', lk.waypoints.get(wp, ''))
    return m[0] if m else None

def reach(scene, true0, items, forbid=()):
    true = set(true0); gates = lk.gates_by_scene.get(scene, [])
    changed = True
    while changed:
        changed = False
        for w, lg in lk.waypoints.items():
            if w in forbid: continue
            if w not in true and lk.ev(lk.tree(lg), true, items): true.add(w); changed = True
        for g in gates:
            if g not in true and lk.ev(lk.tree(lk.logic_t[g]['logic']), true, items): true.add(g); changed = True
    return true

def routes(boss, items):
    wp = 'Defeated_' + boss
    scene = scene_of(wp)
    if not scene: return scene, []
    out = []
    for e in lk.gates_by_scene.get(scene, []):
        if not lk.two_way(e): continue
        if wp not in reach(scene, {e}, items): continue          # can't fight the boss from here
        before = reach(scene, {e}, items, forbid={wp})          # boss alive
        after = reach(scene, {e, wp}, items)                    # boss beaten
        for x in lk.gates_by_scene[scene]:
            if x != e and lk.two_way(x) and x in after and x not in before:
                out.append((lk.gname(e), lk.gname(x)))
    return scene, out

base = {k: 1 for k in lk.INNATE}
have = dict(base)
end_items = {}
for loop, gain in lk.SCHEDULE: have = dict(have); have.update(gain); end_items[loop] = dict(have)
end_items[8] = end_items[7]
for loop in range(1, 9):
    tier = (loop + 1) // 2
    print(f'loop {loop} (tier {tier}):')
    for b in TIERS[tier]:
        scene, r = routes(b, end_items[loop])
        print(f'   {b:22} {scene or "-":22} {r if r else "no fight-gated route"}')

print('\narena-style (fight reachable from entry; return through entry once beaten):')
for tier, bosses in TIERS.items():
    for b in bosses:
        scene = scene_of('Defeated_' + b)
        if not scene: continue
        loops = [l for l in range(1, 9) if (l + 1) // 2 == tier]
        for e in lk.gates_by_scene.get(scene, []):
            if not lk.two_way(e): continue
            ok = [l for l in loops if 'Defeated_' + b in reach(scene, {e}, end_items[l])]
            if ok: print(f'   {b:22} {scene:22} enter {lk.gname(e):8} fightable on loops {ok}')

# Can a loop end at each route? Build loops into every route's entry (guardian rooms excluded).
if '--build' in sys.argv[2:] or os.environ.get('BUILD'):
    import random
    ROUTES = {'False_Knight': [('right1','left1')], 'Hornet_1': [('right1','left1')], 'Gruz_Mother': [('left1',)*2, ('right1',)*2],
              'Brooding_Mawlek': [('left1','right1'), ('right1','left1')], 'Massive_Moss_Charger': [('left1',)*2, ('right1',)*2],
              'Mantis_Lords': [('right1','left1'), ('top3','left1')], 'Dung_Defender': [('bot1','right1')],
              'Crystal_Guardian': [('left1',)*2, ('right1',)*2], 'Flukemarm': [('right1',)*2],
              'Soul_Master': [('right1','left1')], 'Broken_Vessel': [('bot1','left1')], 'Nosk': [('left1',)*2], 'Hive_Knight': [('left1',)*2],
              'Watcher_Knights': [('top1','bot1'), ('bot1','top1')], 'Traitor_Lord': [('right1','left1'), ('left1','right1')],
              'Hornet_2': [('left1','left2')], 'Enraged_Guardian': [('bot1',)*2], 'Collector': [('right1',)*2]}
    SCENES = {'Massive_Moss_Charger': 'Fungus1_29'}
    for b in ROUTES: SCENES.setdefault(b, scene_of('Defeated_' + b))
    lk.EXCLUDED |= set(SCENES.values())
    have = {k: 1 for k in lk.INNATE}
    for loop, gain in lk.SCHEDULE + [(8, {})]:
        tier = min(4, (loop + 1) // 2)
        areas = lk.T1 | (lk.T2 if loop >= 3 else set()) | (lk.T3 if loop >= 5 else set()) | (lk.T4 if loop >= 7 else set())
        before = dict(have); after = dict(have); after.update(gain)
        for b in TIERS[tier]:
            for entry, _ in ROUTES[b]:
                lk.GUARDIAN_SCENE, lk.GUARDIAN_ENTRY = SCENES[b], entry
                ok = sum(1 for seed in range(8) if lk.Loop(random.Random(seed * 101 + loop), areas, before, after).build() is not None)
                print(f'loop {loop} {b:22} enter {entry:7} built {ok}/8')
        have = after
