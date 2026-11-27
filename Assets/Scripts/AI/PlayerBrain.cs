using UnityEngine;

namespace IBOfTwo
{
    /// Human control: GameInput -> camera + SoldierInput. Also issues partner commands.
    public class PlayerBrain : Brain
    {
        public override bool IsHuman => true;
        public ShoulderCam cam;
        CoverSurface runCover; Vector3 runPos, runNormal; float runUntil;
        public static bool InputBlocked;

        public void RunToCover(CoverSurface cs, Vector3 pos, Vector3 n)
        {
            runCover = cs; runPos = pos; runNormal = n; runUntil = Time.time + 3f;
        }

        public override void Think(ref SoldierInput inp)
        {
            var f = GameInput.F;
            if (InputBlocked || App.Paused) { inp.aimPoint = cam != null ? cam.AimPoint : transform.position + transform.forward * 10f; return; }
            if (cam != null)
            {
                Vector2 look = f.look;
                // Gentle aim assist for touch and pads.
                if ((GameInput.scheme == Scheme.Touch && SaveData.Current.settings.touchAimAssist || GameInput.scheme == Scheme.Pad) && f.aim) look += AimAssist() * (GameInput.scheme == Scheme.Touch ? 1f : 0.45f);
                cam.Look(look);
            }
            Vector3 fwd = cam != null ? cam.transform.forward : transform.forward; fwd.y = 0; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector2 m = Vector2.ClampMagnitude(f.move, 1f);
            inp.move = fwd * m.y + right * m.x;
            inp.aimPoint = cam != null ? cam.AimPoint : transform.position + fwd * 20f;
            inp.aim = f.aim;
            inp.fire = f.fire; inp.firePressed = f.firePressed;
            inp.sprint = f.sprint;
            inp.crouch = f.crouchPressed;
            inp.reload = f.reloadTap;
            inp.feign = f.feignHeld;
            inp.switchWeapon = f.switchTap; inp.special = f.specialHold;
            inp.grenade = f.grenadePressed; inp.melee = f.meleePressed;
            inp.interact = f.interactPressed;
            // Context button: cover near a wall, roll while moving in the open, otherwise crouch.
            if (f.coverPressed)
            {
                if (soldier.InCover || NearCover(inp.move)) inp.cover = true;
                else if (m.sqrMagnitude > 0.2f) inp.roll = true;
                else inp.crouch = !inp.crouch;
            }
            if (f.shoulderPressed && cam != null) cam.side = -cam.side;
            if (f.overkillPressed) { if (Aggro.OverkillReady) Aggro.ActivateOverkill(); else App.Toast("אוברקיל עדיין לא מוכן"); }
            var partner = soldier.Partner != null ? soldier.Partner.brain as PartnerBrain : null;
            if (partner != null)
            {
                if (f.cmdAdvance) partner.Command(PartnerBrain.Order.Advance);
                if (f.cmdHold) partner.Command(PartnerBrain.Order.Hold);
                if (f.cmdRegroup) partner.Command(PartnerBrain.Order.Regroup);
                if (f.cmdMode) partner.ToggleMode();
            }
            // Automatic run to the cover picked with a cover swap.
            if (runCover != null)
            {
                if (Time.time > runUntil || m.sqrMagnitude > 0.5f && Vector3.Dot(inp.move, runPos - transform.position) < 0) runCover = null;
                else
                {
                    Vector3 d = runPos - transform.position; d.y = 0;
                    if (d.magnitude < 0.5f) { soldier.EnterCover(runCover, runPos, runNormal, null); runCover = null; }
                    else { inp.move = d.normalized; inp.sprint = true; inp.aim = false; inp.fire = false; }
                }
            }
        }

        bool NearCover(Vector3 move)
        {
            Vector3 dir = move.sqrMagnitude > 0.05f ? move.normalized : transform.forward;
            if (Physics.SphereCast(transform.position + Vector3.up * 0.7f, 0.25f, dir, out var hit, 2.2f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponent<CoverSurface>() != null;
            return false;
        }

        Vector2 AimAssist()
        {
            if (cam == null) return Vector2.zero;
            Soldier best = null; float bestAng = 6f;
            foreach (var s in Soldier.All)
            {
                if (s.team == soldier.team || s.IsDead) continue;
                Vector3 to = s.Center - cam.transform.position;
                if (to.magnitude > 60f) continue;
                float ang = Vector3.Angle(cam.transform.forward, to);
                if (ang < bestAng && !Physics.Linecast(cam.transform.position, s.Center, ~(1 << Layers.Character), QueryTriggerInteraction.Ignore)) { bestAng = ang; best = s; }
            }
            if (best == null) return Vector2.zero;
            var local = cam.transform.InverseTransformPoint(best.Center);
            float yawErr = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, pitchErr = -Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg;
            return new Vector2(yawErr, -pitchErr) * Time.deltaTime * 3f;
        }
    }
}
