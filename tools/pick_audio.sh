#!/bin/bash
# Copies chosen CC0 sounds into Assets/Resources/Audio with semantic names (sources listed in CREDITS.md).
O=~/work/_downloads_dummy
D=~/work/ib-of-two/_downloads/oga; K=~/work/kfitsa-gdola-unity/_kenney
A=~/work/ib-of-two/Assets/Resources/Audio; rm -rf $A; mkdir -p $A/sfx $A/music $A/amb $A/ui
c(){ cp "$1" "$A/$2"; }
I="$D/impactsgunsfx/x/Impacts"
for i in 1 2 3 4; do c "$I/Pistol $i.wav" sfx/pistol_$i.wav; c "$I/Shotgun $i.wav" sfx/shotgun_$i.wav; done
for i in 1 2 3 4 5; do c "$I/Gunshot $i.wav" sfx/smg_$i.wav; c "$I/Impact Gun $i.wav" sfx/silenced_$i.wav; done
for i in 10 11 12 13 14; do c "$I/Gunshot $i.wav" sfx/rifle_$((i-9)).wav; done
for i in 15 16 17 18 19 20 21; do c "$I/Gunshot $i.wav" sfx/lmg_$((i-14)).wav; done
for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15; do c "$I/Impact $i.wav" sfx/impact_$i.wav; done
G=$D/gunshot-sounds/x/sounds; c $G/sks.wav sfx/rifle_6.wav; c $G/shotty.wav sfx/shotgun_5.wav; c $G/mosin.wav sfx/sniper_1.wav; c $G/cz.wav sfx/pistol_5.wav
c "$D/gunshots/22 Magnum.wav" sfx/sniper_2.wav
R=$D/gun-reload-sounds; c $R/assaultriflereload1_0.wav sfx/reload_rifle.wav; c $R/gunreload1.wav sfx/reload_smg.wav; c $R/shotguncock_0.wav sfx/reload_shotgun.wav
c $D/handgun-reload-sound-effect/reload.wav sfx/reload_pistol.wav
c $D/2-gun-reloads/x/gun_reload.1.ogg sfx/reload_lmg.ogg; c $D/2-gun-reloads/x/gun_reload.2.ogg sfx/reload_sniper.ogg
c $D/gun-reload-sound-effects/singlebullet1.wav sfx/shell.wav
c $D/equipment-clicks-iii/equipment_clicks3.wav sfx/empty.wav
X=$D/100-cc0-sfx/x; c $X/explosion.ogg sfx/explosion_1.ogg; c $D/explosion-0/explosion.wav sfx/explosion_2.wav; c "$D/chunky-explosion/Chunky Explosion.mp3" sfx/explosion_3.mp3
for i in 1 2 3 4; do c $X/hit_0$i.ogg sfx/punch_$i.ogg; done
c $X/metal_01.ogg sfx/metal_1.ogg; c $X/metal_05.ogg sfx/metal_2.ogg; c $X/door_close_01.ogg sfx/door.ogg; c $X/switch_01.ogg sfx/switch.ogg
V=$D/100-cc0-sfx-2/x; c $V/sfx100v2_footstep_01.ogg sfx/step_1.ogg; c $V/sfx100v2_footstep_02.ogg sfx/step_2.ogg
c $V/sfx100v2_footstep_wood_01.ogg sfx/step_3.ogg; c $V/sfx100v2_footstep_wood_02.ogg sfx/step_4.ogg
c $V/sfx100v2_metal_hit_01.ogg sfx/shield_hit_1.ogg; c $V/sfx100v2_metal_hit_02.ogg sfx/shield_hit_2.ogg
c $V/sfx100v2_air_01.ogg sfx/whoosh.ogg; c $V/sfx100v2_items_01.ogg sfx/pickup.ogg; c $V/sfx100v2_stones_01.ogg sfx/land.ogg
c $D/wind/x/wind/Wind.ogg amb/wind_1.ogg; c $D/wind/x/wind/Wind2.ogg amb/wind_2.ogg
c "$D/high-traffic-road-sounds/gatve Varniu_3.ogg" amb/city.ogg; c $V/sfx100v2_loop_water_02.ogg amb/water.ogg
c "$D/solo-seagull-sound-effects/Seagull Ambient 1.wav" amb/gull_1.wav; c "$D/solo-seagull-sound-effects/Seagull Ambient 3.wav" amb/gull_2.wav
c $D/ambient-bird-sounds/birds-isaiah658.ogg amb/birds.ogg; c $V/sfx100v2_loop_ambient_01.ogg amb/night.ogg
c $V/sfx100v2_loop_construction_site.ogg amb/camp.ogg
M=$A/music
c "$D/epic-main-menu-theme-loop/Übermensch [ Main Menu ]_0.ogg" music/menu.ogg
c $D/suspense-0/suspense.ogg music/briefing.ogg
c "$D/war-theme/war theme.ogg" music/combat_1.ogg; c $D/tense-drive/tense_drive.mp3 music/combat_2.mp3
c "$D/action-music-loop/action loop.ogg" music/combat_3.ogg; c $D/battle-theme-a/battleThemeA.mp3 music/combat_4.mp3
c "$D/night-of-the-streets-horrorsuspense/Night of the Streets.mp3" music/stealth.mp3; c $D/tense-future-loop/tensefutureloop.ogg music/tension.ogg
c $D/epic-endgame-cinematic/ChoirChordsBassMaster.mp3 music/boss.mp3; c $D/war-on-water-tracks/wowmenu.ogg music/victory.ogg
U=$K/interface-sounds/Audio; c $U/click_002.ogg ui/click.ogg; c $U/confirmation_002.ogg ui/confirm.ogg; c $U/back_002.ogg ui/back.ogg; c $U/error_004.ogg ui/error.ogg; c $U/select_002.ogg ui/move.ogg 2>/dev/null || c $U/click_004.ogg ui/move.ogg
c $U/maximize_006.ogg ui/buy.ogg
du -sh $A; ls $A/* | wc -l
