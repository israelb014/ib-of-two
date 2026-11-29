using UnityEngine;

namespace IBOfTwo
{
    /// Live 3D background for the main menu: both mercenaries in their masks at a night camp, rendered in-engine.
    public class MenuScene : MonoBehaviour
    {
        Soldier ib, tsel;
        int focus;
        Vector3 camPos, camLook;
        float t;

        public static MenuScene Build()
        {
            var go = new GameObject("MenuScene");
            var ms = go.AddComponent<MenuScene>();
            ms.Make();
            return ms;
        }

        void Make()
        {
            Kit.Begin(transform);
            Kit.Ground(Vector3.zero, new Vector2(80, 80), "concrete_floor_02", 0.25f);
            Kit.Container(new Vector3(-1.5f, 0, 5.5f), 8, "container_side");
            Kit.Container(new Vector3(5.5f, 0, 4.5f), 70, "green_metal_rust");
            Kit.Container(new Vector3(-1.5f, 2.6f, 5.6f), 3, "corrugated_iron_02");
            Kit.CrateStack(new Vector3(-2.8f, 0, 2.2f), -10);
            Kit.Prop("wooden_military_crate", new Vector3(1.9f, 0, 1.6f), 40);
            Kit.Prop("Barrel_02", new Vector3(-0.7f, 0, 2.6f), 0);
            Kit.Prop("old_tyre", new Vector3(3f, 0, 2.7f), 30);
            Kit.Prop("flood_lights", new Vector3(4.5f, 0, 0.5f), -130);
            Kit.Sandbags(new Vector3(-4f, 0, 0.5f), 70, 3f);
            Kit.Sky("kloppenheim_02", 0.35f, 40, new Color(0.05f, 0.06f, 0.08f), 0.012f, 0.6f);
            var sun = Kit.Sun(new Vector3(35, 210, 0), new Color(0.55f, 0.65f, 0.9f), 0.35f);
            var fire = Kit.Lamp(new Vector3(-0.6f, 1.4f, 2.6f), new Color(1f, 0.55f, 0.2f), 9f, 3.5f, false, true, false);
            var key = Kit.Lamp(new Vector3(-1.8f, 3.2f, -2.4f), new Color(1f, 0.9f, 0.8f), 12f, 3.0f, true, true, false);
            key.transform.rotation = Quaternion.LookRotation(new Vector3(0.2f, 1.2f, 0.6f) - new Vector3(-1.8f, 3.2f, -2.4f)); key.spotAngle = 55;
            Kit.Lamp(new Vector3(1.5f, 1.8f, -1.5f), new Color(0.6f, 0.7f, 1f), 6f, 1.2f, false, false, false);
            fire.gameObject.AddComponent<Flicker>();
            Kit.Lamp(new Vector3(4.3f, 3.2f, 0.8f), new Color(0.9f, 0.95f, 1f), 14f, 2.2f, true, false, false).transform.rotation = Quaternion.Euler(50, -110, 0);
            Kit.Finish();
            // Characters (no brains): IB sits on a crate fitted to his sitting pose, צל stands ready with a pistol.
            ib = Soldier.Spawn(Profile.IB, Team.Players, new Vector3(0.9f, 0f, 0.6f), Quaternion.Euler(0, 200, 0));
            ib.transform.SetParent(transform, true);
            ib.SetScripted(true, 8); ib.scriptedNoGravity = true;
            foreach (var w in ib.weapons) if (w?.model) w.model.gameObject.SetActive(false);
            StartCoroutine(FitSeat());
            tsel = Soldier.Spawn(Profile.Tsel, Team.Players, new Vector3(-0.8f, 0, 0.2f), Quaternion.Euler(0, 160, 0));
            tsel.transform.SetParent(transform, true);
            tsel.SetSlot(1);
            tsel.SetScripted(true, 13);
            tsel.input.aimPoint = tsel.transform.position + new Vector3(0.6f, 0.4f, -10f);
            tsel.aimPoint = tsel.input.aimPoint;
            ApplyMasks();
            Focus(0);
            if (App.Cam != null) { App.Cam.cinematic = true; App.Cam.target = null; App.Cam.cam.fieldOfView = 40f; }
            PostFx.I?.Grade(-15, 22, -15, 0.2f, 0.35f, new Color(0.95f, 0.95f, 1f));
        }

        /// Waits for the sitting pose to settle, then builds the crate exactly under the pelvis (feet on the floor,
        /// thighs on the lid) and leans the rifle against its side.
        System.Collections.IEnumerator FitSeat()
        {
            for (int i = 0; i < 12; i++) yield return null;
            var hips = ib.rig != null ? ib.rig.hips : null;
            if (hips == null) yield break;
            Vector3 hp = hips.position;
            float seat = Mathf.Max(0.3f, hp.y - 0.11f);
            Vector3 back = -Vector3.ProjectOnPlane(ib.transform.forward, Vector3.up).normalized;
            Vector3 c = new Vector3(hp.x, 0, hp.z) + back * 0.08f;
            float yaw = ib.transform.eulerAngles.y;
            var crate = Kit.Box(c, new Vector3(0.62f, seat, 0.56f), "brown_planks_05", yaw, CoverKind.None, 1f, transform, "crate");
            crate.isStatic = false;
            // Rifle stands on its butt beside the crate, leaning on it, muzzle up.
            var src = ib.weapons[0] != null ? ib.weapons[0].model : null;
            if (src != null)
            {
                var rifle = Instantiate(src.gameObject, transform); rifle.SetActive(true);
                Vector3 side = Vector3.Cross(Vector3.up, back).normalized;
                Vector3 lean = (Vector3.up * 0.93f - side * 0.36f).normalized;
                rifle.transform.rotation = Quaternion.LookRotation(lean, back);
                rifle.transform.position = c + side * 0.48f;
                var rs = rifle.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                rifle.transform.position += Vector3.up * (0.005f - b.min.y);
            }
        }

        public void ApplyMasks()
        {
            Mask.Attach(ib, SaveData.Current.maskIB);
            Mask.Attach(tsel, SaveData.Current.maskTsel);
        }

        public void Focus(int f)
        {
            focus = f;
            if (f == 0) { camPos = new Vector3(-2.6f, 1.55f, -3.4f); camLook = new Vector3(0.6f, 1.05f, 0.8f); }
            else if (f == 1) { camPos = new Vector3(0.75f, 1.45f, -0.25f); camLook = new Vector3(0.95f, 1.6f, 0.65f); }
            else { camPos = new Vector3(-0.95f, 1.75f, -0.75f); camLook = new Vector3(-0.8f, 1.7f, 0.2f); }
            if (App.Cam != null) { App.Cam.cinematic = true; App.Cam.target = null; }
        }

        void LateUpdate()
        {
            if (App.Cam == null) return;
            // Close-ups frame the real head bone.
            var who = focus == 1 ? ib : focus == 2 ? tsel : null;
            if (who != null && who.rig != null && who.rig.head != null)
            {
                Vector3 h = who.rig.head.position + Vector3.up * 0.05f;
                Vector3 f = who.transform.forward;
                camLook = h; camPos = h + f * 0.95f + who.transform.right * -0.25f + Vector3.up * 0.05f;
            }
            t += Time.unscaledDeltaTime;
            var cam = App.Cam.transform;
            Vector3 sway = new Vector3(Mathf.Sin(t * 0.21f) * 0.35f, Mathf.Sin(t * 0.17f) * 0.08f, 0) * (focus == 0 ? 1f : 0.1f);
            cam.position = Vector3.Lerp(cam.position, camPos + sway, Time.unscaledDeltaTime * 2.5f);
            var rot = Quaternion.LookRotation(camLook - cam.position);
            cam.rotation = Quaternion.Slerp(cam.rotation, rot, Time.unscaledDeltaTime * 3f);
            App.Cam.cam.fieldOfView = Mathf.Lerp(App.Cam.cam.fieldOfView, focus == 0 ? 42f : 30f, Time.unscaledDeltaTime * 3f);
            if (tsel != null) { tsel.input.aimPoint = tsel.transform.position + new Vector3(Mathf.Sin(t * 0.3f) * 4f, 0.6f, -10f); tsel.aimPoint = tsel.input.aimPoint; }
        }

        void OnDestroy()
        {
            if (App.Cam != null) App.Cam.cinematic = false;
        }
    }

    public class Flicker : MonoBehaviour
    {
        Light l; float baseI;
        void Start() { l = GetComponent<Light>(); baseI = l.intensity; }
        void Update() { l.intensity = baseI * (0.85f + Mathf.PerlinNoise(Time.time * 6f, 0) * 0.3f); }
    }
}
