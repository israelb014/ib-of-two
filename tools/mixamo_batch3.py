# Third Mixamo pass (v1.2): rifle cover animations and a calmer pistol stance.
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import mixamo_dl as M
A = [
 ('rifle cover', 'Taking Cover Idle', 'Cover Idle Against A Wall With Rifle', 'CoverRifle_Idle', False),
 ('rifle cover', 'Left Cover Sneak W/ Rifle', 'Left Standing Sneak Behind Cover W/ Rifle', 'CoverRifle_Left', True),
 ('rifle cover', 'Right Cover Sneak W/ Rifle', 'Right Standing Sneak Behind Cover W/ Rifle', 'CoverRifle_Right', True),
]
def main():
    cid = [r for r in M.search('Vanguard By T. Choonyung', 'Character', 10)][0]['id']
    for q, name, desc, fn, inplace in A:
        if os.path.exists(f'{M.ROOT}/Animations/{fn}.fbx'): continue
        try:
            res = M.search(q, 'Motion', 96)
            pick = [r for r in res if r['name'] == name and (r.get('description') or '') == desc]
            if not pick: print('NOMATCH', fn, flush=True); continue
            p = M.product(pick[0]['id'], cid); g = p['details']['gms_hash']
            ip = inplace and p['details'].get('supports_inplace', False)
            M.save('Animations', fn + '.fbx', M.export(cid, fn, [M.gms_str(g, ip)], M.ANIM_PREFS))
            print('anim', fn, 'inplace' if ip else '', flush=True)
        except Exception as e: print('FAIL', fn, e, flush=True)
main()
