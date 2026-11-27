# Batch download of characters and animations from Mixamo (see mixamo_dl.py). Skips files already present.
import sys, os, json
sys.path.insert(0, os.path.dirname(__file__))
import mixamo_dl as M
CHARS = [('Vanguard By T. Choonyung', 'IB'), ('Swat', 'Tsel'), ('Gas Mask', 'Enemy_GasMask'),
         ('Survivor A Lusth', 'Enemy_Survivor'), ('Prisoner B Styperek', 'Enemy_Prisoner'), ('Swat Guy', 'Enemy_SwatGuy'),
         ('Brute', 'Enemy_Heavy'), ('Exo Gray', 'Boss')]
# (query, exact name or substring match on name/description, file, inplace)
ANIMS = [
 ('pistol idle', 'Pistol Idle', 'Pistol_Idle', False),
 ('pistol walk', 'Pistol Walk', 'Pistol_Walk', True),
 ('pistol run', 'Pistol Run', 'Pistol_Run', True),
 ('reloading', 'Reloading', 'Rifle_Reload', False),
 ('pistol reload', 'Reload', 'Pistol_Reload', False),
 ('toss grenade', 'Toss Grenade', 'Grenade_Throw', False),
 ('rifle butt', 'Gun Butt', 'Melee_RifleButt', False),
 ('rifle punch', 'Punch', 'Melee_Punch', False),
 ('roll', 'Sprinting Forward Roll', 'Roll_Forward', True),
 ('dive roll', 'Roll', 'Roll_Dive', True),
 ('cover', 'Crouched To Standing', 'Cover_CrouchToStand', False),
 ('cover idle', 'Cover', 'Cover_Idle', False),
 ('peek cover', 'Peek', 'Cover_Peek', False),
 ('crouch to stand', 'Crouch To Stand', 'Crouch_To_Stand', False),
 ('stand to crouch', 'Stand To Crouch', 'Stand_To_Crouch', False),
 ('firing rifle', 'Firing Rifle', 'Rifle_Fire', False),
 ('shooting', 'Shooting', 'Rifle_Shooting', False),
 ('blind fire', 'Fire', 'Cover_BlindFire', False),
 ('hit reaction', 'Hit Reaction', 'Hit_React_1', False),
 ('rifle hit reaction', 'Hit', 'Hit_React_2', False),
 ('head hit', 'Head Hit', 'Hit_Head', False),
 ('dying', 'Dying', 'Death_Generic', False),
 ('falling back death', 'Falling Back Death', 'Death_FallBack', False),
 ('wounded', 'Injured', 'Wounded_Idle', False),
 ('crawl', 'Crawl', 'Wounded_Crawl', True),
 ('injured crawl', 'Crawl', 'Wounded_Crawl2', True),
 ('knocked down', 'Knocked Down', 'Fall_Wounded', False),
 ('dragging', 'Drag', 'Drag_Dragger', True),
 ('pulling', 'Pull', 'Drag_Pull', True),
 ('being dragged', 'Dragged', 'Drag_Dragged', False),
 ('lying on back', 'Lying', 'Wounded_Lying', False),
 ('reviving', 'Revive', 'Revive_Giver', False),
 ('cpr', 'Cpr', 'Revive_CPR', False),
 ('kneeling', 'Kneel', 'Revive_Kneel', False),
 ('getting up', 'Getting Up', 'Revive_GetUp', False),
 ('stand up', 'Stand Up', 'Revive_StandUp', False),
 ('jump', 'Jump', 'Jump', False),
 ('climbing', 'Climbing', 'Climb_Up', False),
 ('climb ledge', 'Climbing', 'Climb_Ledge', False),
 ('boost', 'Boost', 'StepJump_Booster', False),
 ('lifting', 'Lift', 'StepJump_Lift', False),
 ('picking up', 'Picking Up', 'Pickup', False),
 ('shield', 'Shield', 'Shield_Walk', True),
 ('carrying', 'Carry', 'Shield_Carry', True),
 ('pushing', 'Push', 'Shield_Push', True),
 ('cheering', 'Cheering', 'Celebrate_Cheer', False),
 ('fist pump', 'Fist Pump', 'Celebrate_FistPump', False),
 ('victory', 'Victory', 'Celebrate_Victory', False),
 ('salute', 'Salute', 'Celebrate_Salute', False),
 ('high five', 'High Five', 'Celebrate_HighFive', False),
 ('sitting idle', 'Sitting Idle', 'Menu_Sitting', False),
 ('leaning', 'Leaning', 'Menu_Leaning', False),
 ('playing dead', 'Dead', 'FeignDeath', False),
 ('throwing', 'Throw', 'Grenade_Throw2', False),
 ('sniper', 'Sniper', 'Sniper_Aim', False),
 ('kneeling idle', 'Kneeling Idle', 'Kneel_Idle', False),
 ('rifle side step', 'Step', 'Rifle_SideStep', True),
 ('dodge', 'Dodge', 'Dodge', True),
 ('crouched sneaking', 'Sneak', 'Sneak_Walk', True),
 ('swat walk', 'Walk', 'Swat_Walk', True),
 ('heavy walk', 'Walk', 'Heavy_Walk', True),
 ('mutant walking', 'Mutant Walking', 'Boss_Walk', True),
 ('standing taunt', 'Taunt', 'Boss_Taunt', False),
 ('roaring', 'Roar', 'Boss_Roar', False),
]
def main():
    char = {}
    for name, fn in CHARS:
        res = [r for r in M.search(name, 'Character', 48) if r['name'] == name]
        if not res: print('NO CHAR', name); continue
        char[fn] = res[0]['id']
        out = f'{M.ROOT}/Characters/{fn}.fbx'
        if os.path.exists(out): print('have', fn); continue
        try: M.save('Characters', fn + '.fbx', M.export(res[0]['id'], fn, [], M.CHAR_PREFS, 'Character')); print('char', fn, name)
        except Exception as e: print('FAIL char', fn, e)
    cid = char['IB']
    # Pro Rifle Pack, each motion exported on its own so the in-place flag applies
    pack = M.product('d8c7c8cb-6fdd-4590-a62a-1ff743a7cffd', cid)
    for m in pack['details']['motions']:
        fn = 'Rifle_' + m['name'].title().replace(' ', '_').replace('90', '90')
        out = f'{M.ROOT}/Animations/{fn}.fbx'
        if os.path.exists(out): continue
        inplace = bool(m.get('details', {}).get('supports_inplace', m.get('supports_inplace', False)))
        try: M.save('Animations', fn + '.fbx', M.export(cid, fn, [M.gms_str(m['gms_hash'], inplace)], M.ANIM_PREFS)); print('anim', fn, inplace)
        except Exception as e: print('FAIL', fn, e)
    log = {}
    for q, match, fn, inplace in ANIMS:
        out = f'{M.ROOT}/Animations/{fn}.fbx'
        if os.path.exists(out): continue
        try:
            res = M.search(q, 'Motion', 48)
            pick = [r for r in res if r['name'].lower() == match.lower()] or [r for r in res if match.lower() in (r['name'] + ' ' + (r.get('description') or '')).lower()]
            if not pick: print('NOMATCH', q, '|', '; '.join(r['name'] + ':' + (r.get('description') or '') for r in res[:10])); continue
            p = M.product(pick[0]['id'], cid); g = p['details']['gms_hash']
            ip = inplace and p['details'].get('supports_inplace', False)
            M.save('Animations', fn + '.fbx', M.export(cid, fn, [M.gms_str(g, ip)], M.ANIM_PREFS))
            log[fn] = pick[0]['name'] + ' / ' + (pick[0].get('description') or '')
            print('anim', fn, '<-', log[fn], 'inplace' if ip else '')
        except Exception as e: print('FAIL', fn, e)
    json.dump(log, open(os.path.expanduser('~/work/ib-of-two/_downloads/mixamo_picks.json'), 'a'), indent=1)
main()
