# Second Mixamo pass: exact (name, description) picks for cover, wounded, drag, revive, step jump, pistol and misc.
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import mixamo_dl as M
A = [
 ('cover', 'Taking Cover', 'Taking Cover Against A Wall With Rifle', 'Cover_Enter', False),
 ('cover', 'Cover Idle', 'Standing Cover Against Object', 'Cover_Stand_Idle', False),
 ('cover', 'Cover Idle', 'Crouched For Cover Against Object', 'Cover_Crouch_Idle', False),
 ('cover', 'Stand To Cover', 'Standing To A Crouched Cover Position', 'Cover_Crouch_Enter', False),
 ('cover', 'Cover To Stand', 'Crouch Cover To Standing Ready', 'Cover_Crouch_Exit', False),
 ('cover', 'Cover To Stand', 'Standing Cover To Standing Ready', 'Cover_Stand_Exit', False),
 ('cover', 'Left Cover Sneak', 'Left Standing Sneak Behind Cover', 'Cover_Stand_Left', True),
 ('cover', 'Right Cover Sneak', 'Right Standing Sneak Behind Cover', 'Cover_Stand_Right', True),
 ('crouch cover', 'Crouched Sneaking Left', 'Crouched Cover Sneaking Left', 'Cover_Crouch_Left', True),
 ('crouch cover', 'Crouched Sneaking Right', 'Crouched Cover Sneaking Right', 'Cover_Crouch_Right', True),
 ('cover', 'Standing Cover To Cover', 'Standing Cover To Cover Transition', 'Cover_ToCover_Stand', True),
 ('cover', 'Crouch Cover To Cover', 'Crouch Cover To Cover', 'Cover_ToCover_Crouch', True),
 ('cover', 'Shooting Pistol', 'Shooting A Pistol From Behind Cover', 'Cover_BlindFire', False),
 ('cover', 'Gunplay', 'Cover To Shooting', 'Cover_ToShoot', False),
 ('cover', 'Stand Cover To Look', 'Stand Cover To Looking Around A Corner', 'Cover_Peek', False),
 ('cover', 'Emerge From Cover', 'Emerging Left From Cover Idle', 'Cover_Emerge', False),
 ('cover', 'Hiding', 'Crouched Hiding To Ducking', 'Cover_Duck', False),
 ('injured', 'Injured Idle', 'Injured Standard Idle', 'Injured_Idle', False),
 ('injured', 'Injured Walk', 'Injured Walking', 'Injured_Walk', True),
 ('crawling', 'Crawling Backwards', 'Frantically Crawling Backwards On Stomach', 'Wounded_CrawlBack', True),
 ('crawling', 'Crawl Backwards In Prone', 'Crawling Backwards While In A Prone Position', 'Wounded_Dragged', True),
 ('laying', 'Laying', 'Laying On Back Idle', 'Wounded_Lying', False),
 ('lying on back', 'Writhing In Pain', 'Laying On Back Writhing In Pain', 'Wounded_Writhing', False),
 ('drag', 'Pull Heavy Object', 'Pulling A Heavy Object', 'Drag_Dragger', True),
 ('drag', 'Pull Heavy Object Start', 'Start To Pull A Heavy Object', 'Drag_Start', False),
 ('heal', 'Administering Cpr', 'Administering Cpr To A Victim On The Ground', 'Revive_Giver', False),
 ('help', 'Helping Out', 'Helping Someone Into A Vehicle', 'StepJump_Booster', False),
 ('drag', 'Pulling A Rope', 'Mime Pulling A Rope', 'Rope_Pull', False),
 ('climb', 'Climbing', 'Starting To Climb Onto A Box Or Short Fence', 'Climb_Box', False),
 ('climb', 'Climbing Up Wall', 'Climbing Up A Wall', 'Climb_Wall', False),
 ('climb', 'Climbing A Rope', 'Climbing A Rope With Hands And Feet', 'Climb_Rope', False),
 ('hanging', 'Freehang Climb', 'Freehang Climb To Standing', 'Climb_Freehang', False),
 ('fist bump', 'Running Jump', 'Fast Run To Jump Up Onto Higher Level', 'Jump_Up', False),
 ('pistol', 'Pistol Idle', 'Idle With Aimed Pistol', 'Pistol_Idle', False),
 ('pistol', 'Pistol Idle', 'Ready Alert Two Hand Pistol Grip', 'Pistol_Ready', False),
 ('pistol', 'Pistol Walk Backward', 'Walking Backward With An Aimed Pistol', 'Pistol_WalkBack', True),
 ('pistol', 'Pistol Strafe', 'Strafe Left With An Aimed Pistol', 'Pistol_StrafeLeft', True),
 ('pistol', 'Pistol Strafe', 'Strafe Right With An Aimed Pistol', 'Pistol_StrafeRight', True),
 ('pistol', 'Pistol Run Backward', 'Running Backward With An Aimed Pistol', 'Pistol_RunBack', True),
 ('pistol', 'Pistol Kneeling Idle', 'Kneeling Idle With Aimed Pistol', 'Pistol_Kneel', False),
 ('pistol', 'Hit Reaction', 'Hit Reaction While Holding A Pistol', 'Pistol_Hit', False),
 ('pistol', 'Pistol Whip', 'Overhand Strike With Pistol', 'Melee_PistolWhip', False),
 ('shooting', 'Shooting Gun', 'Shooting Handgun', 'Pistol_Shoot', False),
 ('grenade', 'Throw Grenade', 'Throwing Grenade While Crouched', 'Grenade_ThrowCrouch', False),
 ('grenade', 'Grenade Throw', 'Throwing A Grenade While Walking', 'Grenade_ThrowWalk', False),
 ('reload', 'Reload', 'Reload Rifle While In Crouch Position', 'Rifle_ReloadCrouch', False),
 ('reload', 'Reload', 'Walk While Reloading Rifle', 'Rifle_ReloadWalk', True),
 ('crouch fire', 'Crouch Rapid Fire', 'Rapid Fire While In Crouch Posistion', 'Rifle_FireCrouch', False),
 ('rifle', 'Rifle Death', 'Dying Reaction While Standing Holding A Rifle', 'Death_Rifle', False),
 ('rifle', 'Rifle Hit To Back', 'Rifle Getting Hit To Ground', 'Hit_ToGround', False),
 ('rifle', 'Rifle Run To Dying', 'Getting Shot While Running With An Aimed Rifle', 'Death_Running', False),
 ('rifle', 'Rifle Idle', 'Rifle Idle Looking Around', 'Rifle_IdleLook', False),
 ('rifle', 'Rifle Kneel Idle', 'Rifle Kneeling Idle', 'Rifle_Kneel', False),
 ('rifle', 'Rifle Block', 'Blocking With A Rifle', 'Shield_Block', False),
 ('rifle', 'Walk With Rifle', 'Walking With Rifle At Waist Level', 'Rifle_WalkWaist', True),
 ('ready', 'Ready Idle', 'Ready To Combat To Defensive Idle', 'Ready_Idle', False),
 ('dead', 'Zombie Death', 'Zombie Getting Hit And Falling Onto Back', 'Death_Back', False),
 ('prone', 'Prone Idle', 'Lying Down Prone With Rifle', 'Sniper_Prone', False),
 ('prone', 'Prone Firing Rifle', 'Firing A Rifle While Prone', 'Sniper_ProneFire', False),
 ('help', 'Injured Wave Idle', 'Injured Wave For Help Idle', 'Wounded_Wave', False),
 ('fist bump', 'Standing Fist Pump', 'Restrained Enthusiasm Standing Fist Pump', 'Celebrate_FistPump2', False),
 ('sit down', 'Sitting Idle', 'Sitting Reclined On The Floor', 'Menu_SitFloor', False),
 ('kneel', 'Kneeling', 'Kneeling On One Knee Idle', 'Menu_Kneel', False),
 ('kneel', 'Rifle Kneel To Stand', 'Rifle Kneeling To Standing', 'Rifle_KneelToStand', False),
]
def main():
    cid = [r for r in M.search('Vanguard By T. Choonyung', 'Character', 10)][0]['id']
    for q, name, desc, fn, inplace in A:
        if os.path.exists(f'{M.ROOT}/Animations/{fn}.fbx'): continue
        try:
            res = M.search(q, 'Motion', 96)
            pick = [r for r in res if r['name'] == name and (r.get('description') or '') == desc]
            if not pick:
                res = M.search(name, 'Motion', 96)
                pick = [r for r in res if r['name'] == name and (r.get('description') or '') == desc]
            if not pick: print('NOMATCH', fn, name, desc, flush=True); continue
            p = M.product(pick[0]['id'], cid); g = p['details']['gms_hash']
            ip = inplace and p['details'].get('supports_inplace', False)
            M.save('Animations', fn + '.fbx', M.export(cid, fn, [M.gms_str(g, ip)], M.ANIM_PREFS))
            print('anim', fn, 'inplace' if ip else '', flush=True)
        except Exception as e: print('FAIL', fn, e, flush=True)
main()
