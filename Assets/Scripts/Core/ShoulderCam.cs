using UnityEngine;

namespace IBOfTwo
{
    /// Over-the-shoulder camera with shoulder swap, ADS zoom, sprint/back-to-back/scope modes, collision and shake.
    public class ShoulderCam : MonoBehaviour
    {
        public Camera cam;
        public Soldier target;
        public float yaw, pitch;
        public float side = 1f;           // +1 right shoulder, -1 left
        float sideSmooth = 1f, zoom, shake, fovKick;
        public bool backToBack, scope, cinematic, autoFollow;
        public float scopeZoom = 4f;
        Vector3 smoothPivot;
        public Vector3 AimPoint { get; private set; }
        public Soldier AimSoldier { get; private set; }
        public float baseFov = 62f;
        public static int AimMask = ~((1 << 2) | (1 << Layers.NoNav));

        public void Init()
        {
            cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 900f;
            cam.fieldOfView = baseFov;
        }

        public void SnapBehind(Soldier s)
        {
            target = s;
            yaw = s.transform.eulerAngles.y; pitch = 8f;
            smoothPivot = Pivot();
            LateUpdate();
        }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        public void Look(Vector2 delta)
        {
            float zoomScale = scope ? 1f / scopeZoom : zoom > 0.5f ? 0.6f : 1f;
            yaw += delta.x * zoomScale;
            pitch = Mathf.Clamp(pitch - delta.y * zoomScale, -60f, 70f);
        }

        Vector3 Pivot()
        {
            if (target == null) return transform.position;
            float h = target.IsDowned ? 0.7f : target.crouched || target.InCover && target.coverLow && target.coverLean == 0 && !target.aiming ? 1.15f : 1.6f;
            return target.transform.position + Vector3.up * h * target.profile.scale;
        }

        void LateUpdate()
        {
            if (target == null || cinematic) return;
            float dt = Time.unscaledDeltaTime;
            if (autoFollow)
            {
                Vector3 aim = target.aimPoint - target.transform.position;
                float wantYaw = target.transform.eulerAngles.y;
                float wantPitch = aim.sqrMagnitude > 1f ? Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(aim.normalized.y, -1, 1)) * Mathf.Rad2Deg + 6f, -20f, 30f) : 8f;
                yaw = Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp(-dt * 3f));
                pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-dt * 2f));
            }
            bool aiming = target.aiming || scope;
            zoom = Mathf.MoveTowards(zoom, aiming ? 1f : 0f, dt * 6f);
            sideSmooth = Mathf.MoveTowards(sideSmooth, side, dt * 5f);
            Vector3 pivotTarget = Pivot();
            smoothPivot = Vector3.Lerp(smoothPivot, pivotTarget, 1f - Mathf.Exp(-dt * 18f));
            var rot = Quaternion.Euler(pitch, yaw, 0);
            float dist = Mathf.Lerp(backToBack ? 3.6f : target.sprinting ? 3.3f : 2.9f, 1.25f, zoom);
            float right = Mathf.Lerp(0.62f, 0.5f, zoom) * sideSmooth;
            if (target.IsDowned) { dist = 2.4f; right = 0.4f * sideSmooth; }
            Vector3 offset = rot * new Vector3(right, 0.15f, -dist);
            if (scope) offset = rot * new Vector3(0.12f * sideSmooth, 0.05f, 0.2f);
            Vector3 want = smoothPivot + offset;
            // Camera collision
            Vector3 from = smoothPivot + rot * new Vector3(right * 0.4f, 0, 0);
            if (!scope && Physics.SphereCast(from, 0.18f, (want - from).normalized, out var hit, (want - from).magnitude, ~((1 << Layers.Character) | (1 << 2)), QueryTriggerInteraction.Ignore))
                want = from + (want - from).normalized * Mathf.Max(0.2f, hit.distance - 0.05f);
            if (shake > 0)
            {
                want += Random.insideUnitSphere * shake * 0.15f;
                shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
            }
            transform.SetPositionAndRotation(want, rot);
            float fov = scope ? baseFov / scopeZoom : Mathf.Lerp(baseFov, baseFov / (target.Current != null ? Mathf.Min(1.6f, target.Current.st.zoom) : 1.4f), zoom);
            if (target.sprinting) fov += 6f;
            if (Aggro.OverkillActive) fov += 4f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-dt * 12f));
            UpdateAimPoint();
        }

        void UpdateAimPoint()
        {
            var ray = new Ray(transform.position, transform.forward);
            AimSoldier = null;
            // Skip anything between the camera and the player.
            float skip = Vector3.Dot(target.transform.position + Vector3.up - transform.position, transform.forward) - 0.4f;
            Vector3 start = ray.origin + ray.direction * Mathf.Max(0.3f, skip);
            if (Physics.Raycast(start, ray.direction, out var hit, 400f, AimMask, QueryTriggerInteraction.Ignore))
            {
                var s = hit.collider.GetComponentInParent<Soldier>();
                if (s == target || s != null && s.team == target.team)
                {
                    // Look through friendlies.
                    if (Physics.Raycast(hit.point + ray.direction * 0.8f, ray.direction, out var hit2, 400f, AimMask, QueryTriggerInteraction.Ignore)) hit = hit2;
                    s = hit.collider.GetComponentInParent<Soldier>();
                }
                AimPoint = hit.point;
                if (s != null && s.team != target.team && !s.IsDead) AimSoldier = s;
            }
            else AimPoint = start + ray.direction * 300f;
        }
    }
}
