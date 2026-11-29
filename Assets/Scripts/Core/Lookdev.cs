using System.Collections;
using System.IO;
using UnityEngine;

namespace IBOfTwo
{
    /// Fixed-input brain for look-development shots.
    public class PoseBrain : Brain
    {
        public Vector3 move, target; public bool aim, crouch, sprint; public CoverPoint cover;
        public override void Think(ref SoldierInput i)
        {
            i.move = move; i.aim = aim; i.sprint = sprint; i.aimPoint = target; i.faceAim = aim; i.takeCover = cover;
            if (crouch != soldier.crouched) i.crouch = true;
        }
    }

    /// -lookdev [-outdir dir]: studio close-ups of masks, characters, poses and every weapon, for visual checks.
    public static class Lookdev
    {
        static string dir;
        static Camera cam;

        static IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("TEST SHOT " + name);
        }

        static Soldier Make(Profile p, Vector3 pos, float yaw, int playerIndex = -1)
        {
            var s = Soldier.Spawn(p, playerIndex >= 0 ? Team.Players : Team.Enemies, pos, Quaternion.Euler(0, yaw, 0), playerIndex);
            var b = s.gameObject.AddComponent<PoseBrain>(); b.soldier = s; s.brain = b;
            b.target = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.4f, 20f);
            return s;
        }

        static void Look(Vector3 from, Vector3 at, float fov = 30f)
        {
            cam.transform.position = from; cam.transform.LookAt(at); cam.fieldOfView = fov;
        }

        public static IEnumerator Run(App app)
        {
            int ai = System.Array.IndexOf(App.Args, "-outdir");
            dir = ai >= 0 ? App.Args[ai + 1] : Path.Combine(Application.persistentDataPath, "lookdev");
            Directory.CreateDirectory(dir);
            App.BaseTimeScale = 1f;
            Hud.Show(false);
            App.Cam.enabled = false;
            cam = app.mainCam;
            var root = new GameObject("Studio").transform;
            Kit.Begin(root);
            Kit.Sky("kloofendal_38d_partly_cloudy", 1f, 0f, new Color(0.7f, 0.65f, 0.55f), 0f);
            Kit.Sun(new Vector3(42, 135, 0), new Color(1f, 0.95f, 0.85f), 1.6f);
            Kit.Ground(Vector3.zero, new Vector2(60, 60), "concrete_floor_worn_001");
            Kit.Box(new Vector3(0, 0, 8), new Vector3(20, 4, 0.4f), "concrete_wall_008");
            Kit.LowWall(new Vector3(-14, 0, 0), 0, 4f, "concrete_wall_008");
            Kit.Box(new Vector3(-22, 0, 0), new Vector3(4, 2.6f, 0.5f), "brushed_concrete", 0, CoverKind.High, 0.5f, null, "wall");
            Kit.Finish();
            yield return null;

            var ib = Make(Profile.IB, new Vector3(0, 0, 0), 180f, 0);
            var ts = Make(Profile.Tsel, new Vector3(3, 0, 0), 180f, 1);
            Mask.Attach(ib, SaveData.Current.maskIB);
            Mask.Attach(ts, SaveData.Current.maskTsel);
            var en = Make(Profile.Enemy(EnemyKind.Rifleman, 0), new Vector3(-3, 0, 0), 180f);
            var hv = Make(Profile.Enemy(EnemyKind.Heavy, 0), new Vector3(-6, 0, 0), 180f);
            var en2 = Make(Profile.Enemy(EnemyKind.Rifleman, 1), new Vector3(6, 0, 0), 180f);
            yield return new WaitForSeconds(1.5f);

            // Faces at idle (not aiming) and while aiming (head turned by the aim rig).
            foreach (var (s, n) in new[] { (ib, "ib"), (ts, "tsel") })
            {
                var h = s.rig.head;
                Vector3 c = h.position + Vector3.up * 0.1f;
                Look(c + new Vector3(0, 0.05f, -0.9f), c, 28); yield return Snap(n + "_face_front");
                Look(c + new Vector3(-0.65f, 0.05f, -0.65f), c, 28); yield return Snap(n + "_face_34");
                Look(c + new Vector3(-0.9f, 0.0f, 0f), c, 28); yield return Snap(n + "_face_side");
                Look(c + new Vector3(0.5f, -0.45f, -0.6f), c, 28); yield return Snap(n + "_face_low");
                Look(c + new Vector3(0.3f, 0.2f, 0.9f), c, 28); yield return Snap(n + "_face_back");
            }
            foreach (var s in new[] { ib, ts, en, hv, en2 }) ((PoseBrain)s.brain).aim = true;
            yield return new WaitForSeconds(1f);
            {
                var c = ib.rig.head.position + Vector3.up * 0.05f;
                Look(c + new Vector3(-0.7f, 0.1f, -0.8f), c, 30); yield return Snap("ib_face_aim");
            }
            // Full body poses.
            Look(new Vector3(-2.2f, 1.4f, -3.6f), new Vector3(0, 1.1f, 0), 35); yield return Snap("ib_aim_34");
            Look(new Vector3(2.6f, 1.3f, -0.2f), new Vector3(0, 1.2f, 0), 35); yield return Snap("ib_aim_side");
            Look(new Vector3(0.6f, 1.7f, 2.4f), new Vector3(0, 1.3f, -2f), 45); yield return Snap("ib_aim_back");
            Look(new Vector3(-4.5f, 1.5f, -5f), new Vector3(-4.5f, 1.1f, 0), 50); yield return Snap("enemies_aim");
            Look(new Vector3(4.5f, 1.4f, -4.5f), new Vector3(4.5f, 1.1f, 0), 45); yield return Snap("tsel_enemy_aim");
            ((PoseBrain)ib.brain).crouch = true; ((PoseBrain)ts.brain).crouch = true;
            yield return new WaitForSeconds(1f);
            Look(new Vector3(-2.2f, 1.1f, -3.4f), new Vector3(0, 0.8f, 0), 35); yield return Snap("ib_crouch_aim");
            ((PoseBrain)ib.brain).aim = false; yield return new WaitForSeconds(1f);
            Look(new Vector3(-2.2f, 1.1f, -3.4f), new Vector3(0, 0.8f, 0), 35); yield return Snap("ib_crouch_idle");
            ((PoseBrain)ib.brain).crouch = false; yield return new WaitForSeconds(1f);
            Look(new Vector3(-2.2f, 1.4f, -3.6f), new Vector3(0, 1.1f, 0), 35); yield return Snap("ib_idle");
            // Locomotion: walk (aiming), run, sprint across the studio, camera tracking.
            foreach (var (mode, n) in new[] { (0, "ib_walk_aim"), (1, "ib_run"), (2, "ib_sprint") })
            {
                ib.transform.position = new Vector3(0, 0, -10); Physics.SyncTransforms();
                var b = (PoseBrain)ib.brain;
                b.aim = mode == 0; b.sprint = mode == 2; b.move = new Vector3(0, 0, mode == 0 ? 0.5f : 1f);
                b.target = new Vector3(0, 1.4f, 30);
                for (float t = 0; t < 1.6f; t += Time.deltaTime)
                {
                    Look(ib.transform.position + new Vector3(-2.6f, 1.4f, 2.2f), ib.transform.position + Vector3.up, 40);
                    yield return null;
                }
                yield return Snap(n);
                b.move = Vector3.zero; b.sprint = false;
            }
            // Every weapon, held and aimed, from the side.
            ib.transform.position = Vector3.zero; ib.transform.rotation = Quaternion.Euler(0, 180, 0); Physics.SyncTransforms();
            ((PoseBrain)ib.brain).aim = true; ((PoseBrain)ib.brain).target = new Vector3(0, 1.4f, -20);
            foreach (var d in WeaponData.All)
            {
                if (ib.weapons[0]?.model) Object.Destroy(ib.weapons[0].model.gameObject);
                ib.weapons[0] = new Weapon(d, null); ib.weapons[0].CreateModel(ib.transform);
                ib.SetSlot(1); ib.SetSlot(0); ib.ShowWeapon();
                yield return new WaitForSeconds(0.8f);
                Look(new Vector3(-1.5f, 1.45f, -0.5f), new Vector3(0, 1.3f, -0.35f), 34);
                yield return Snap("gun_" + d.id);
            }
            // Low ready (not aiming) and walking with each weapon class.
            foreach (var id in new[] { "m4", "pistol9", "pump", "m24", "m249" })
            {
                var d = WeaponData.Get(id);
                var b = (PoseBrain)ib.brain;
                b.aim = false; b.move = Vector3.zero;
                ib.transform.position = Vector3.zero; ib.transform.rotation = Quaternion.Euler(0, 180, 0); Physics.SyncTransforms();
                int sl = (int)d.slot;
                if (ib.weapons[sl]?.model) Object.Destroy(ib.weapons[sl].model.gameObject);
                ib.weapons[sl] = new Weapon(d, null); ib.weapons[sl].CreateModel(ib.transform);
                ib.SetSlot(sl == 0 ? 1 : 0); ib.SetSlot(sl); ib.ShowWeapon();
                yield return new WaitForSeconds(1.2f);
                Look(new Vector3(-1.7f, 1.3f, -1.4f), new Vector3(0, 1.1f, 0), 38); yield return Snap("ready_" + id);
                b.move = new Vector3(0, 0, -0.5f); b.target = new Vector3(0, 1.4f, -30);
                for (float t = 0; t < 1.2f; t += Time.deltaTime) { Look(ib.transform.position + new Vector3(-2.2f, 1.3f, -1.2f), ib.transform.position + Vector3.up, 40); yield return null; }
                yield return Snap("walk_" + id);
                b.move = Vector3.zero;
            }
            // Cover: low and high, idle and aiming, with a rifle and a pistol.
            Kit.Finish();
            foreach (var (wx, n) in new[] { (-14f, "low"), (-22f, "high") })
                foreach (var id in new[] { "m4", "pistol9" })
                {
                    var b = (PoseBrain)ib.brain;
                    var d = WeaponData.Get(id); int sl = (int)d.slot;
                    if (ib.weapons[sl]?.model) Object.Destroy(ib.weapons[sl].model.gameObject);
                    ib.weapons[sl] = new Weapon(d, null); ib.weapons[sl].CreateModel(ib.transform);
                    ib.SetSlot(sl == 0 ? 1 : 0); ib.SetSlot(sl); ib.ShowWeapon();
                    CoverPoint cp = null; float best = 99;
                    foreach (var c in CoverPoint.All) { float dd = Vector3.Distance(c.pos, new Vector3(wx, 0, -0.8f)); if (c.normal.z < -0.5f && dd < best) { best = dd; cp = c; } }
                    if (cp == null) continue;
                    ib.transform.position = cp.pos; Physics.SyncTransforms();
                    b.aim = false; b.cover = cp; b.target = cp.pos + new Vector3(0, 1.4f, -20);
                    yield return new WaitForSeconds(1.5f);
                    Look(cp.pos + new Vector3(-1.8f, 1.3f, -2.4f), cp.pos + Vector3.up * 0.9f, 40); yield return Snap($"cover_{n}_{id}");
                    Look(cp.pos + new Vector3(2.2f, 1.2f, -0.6f), cp.pos + Vector3.up * 0.9f, 40); yield return Snap($"cover_{n}_{id}_side");
                    b.aim = true; yield return new WaitForSeconds(1.2f);
                    Look(cp.pos + new Vector3(-1.8f, 1.5f, -2.4f), cp.pos + Vector3.up * 1.1f, 40); yield return Snap($"cover_{n}_{id}_aim");
                    b.aim = false; b.cover = null; b.move = new Vector3(0, 0, -1); yield return new WaitForSeconds(0.6f); b.move = Vector3.zero;
                }
            Tests.Quit(0);
        }
    }
}
