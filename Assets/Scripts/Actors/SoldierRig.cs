using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace IBOfTwo
{
    /// Drives the Animator from Soldier state and holds the weapon with Animation Rigging:
    /// multi-aim on spine/head toward the aim point, two-bone IK of both hands onto the weapon.
    public class SoldierRig : MonoBehaviour
    {
        Soldier s;
        public Animator anim;
        public Transform head, chest, spine, upperChest, rHand, lHand, hips, rShoulder;
        RigBuilder builder;
        Rig aimRig, armRig;
        MultiAimConstraint[] spineAims = new MultiAimConstraint[0];
        MultiAimConstraint headAim;
        TwoBoneIKConstraint rArm, lArm;
        Transform aimTarget, holder, rTarget, lTarget, rHint, lHint;
        Weapon weapon;
        float shoulderH = 1.42f;
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        Color emission, emissionTarget;
        float actionEnd; int actionPlaying;
        bool attachToHand; Vector3 handPosOff; Quaternion handRotOff;
        ShieldItem shield;
        float aimW, armW, lArmW;
        static readonly int HFwd = Animator.StringToHash("Fwd"), HRight = Animator.StringToHash("Right"), HCoverX = Animator.StringToHash("CoverX"),
            HSpeed = Animator.StringToHash("Speed"), HMode = Animator.StringToHash("Mode"), HStance = Animator.StringToHash("Stance"),
            HDeath = Animator.StringToHash("DeathIdx"), HPose = Animator.StringToHash("Pose"), HAct = Animator.StringToHash("Act"),
            HActId = Animator.StringToHash("ActId"), HActSpeed = Animator.StringToHash("ActSpeed");
        int poseOverride = -1;
        bool rolling; float rollEnd;
        bool gettingUp; float getUpEnd;
        public Transform maskRoot;
        struct Finger { public Transform t; public Quaternion bind; public Vector3 axis; public float curl; }
        Finger[] rFingers = new Finger[0], lFingers = new Finger[0];
        Quaternion rHandBind = Quaternion.identity, lHandBind = Quaternion.identity;
        float gripW; int curMode;

        public void Setup(Soldier soldier)
        {
            s = soldier;
            anim = GetComponentInChildren<Animator>();
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
            mpb = new MaterialPropertyBlock();
            holder = new GameObject("WeaponHolder").transform; holder.SetParent(transform, false);
            aimTarget = new GameObject("AimTarget").transform; aimTarget.SetParent(transform, false); aimTarget.localPosition = new Vector3(0, 1.5f, 10f);
            if (anim == null || !anim.isHuman) return;
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            upperChest = anim.GetBoneTransform(HumanBodyBones.UpperChest);
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            rHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            lHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            rShoulder = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (rShoulder != null) shoulderH = (rShoulder.position.y - transform.position.y) / transform.lossyScale.y;
            // Bind pose (T-pose, facing +Z): record finger curl axes so hands can close around the weapon.
            rFingers = Fingers(true); lFingers = Fingers(false);
            if (rHand) rHandBind = Quaternion.Inverse(transform.rotation) * rHand.rotation;
            if (lHand) lHandBind = Quaternion.Inverse(transform.rotation) * lHand.rotation;

            var rigRoot = new GameObject("Rigs").transform; rigRoot.SetParent(anim.transform, false);
            // Aim rig: spine chain + head look toward the aim target.
            var aimGo = new GameObject("AimRig"); aimGo.transform.SetParent(rigRoot, false);
            aimRig = aimGo.AddComponent<Rig>();
            var bones = new[] { spine, chest, upperChest };
            float[] w = { 0.25f, 0.35f, 0.4f };
            var list = new System.Collections.Generic.List<MultiAimConstraint>();
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                list.Add(MakeAim(aimGo.transform, "Aim_" + bones[i].name, bones[i], w[i], 50f));
            }
            spineAims = list.ToArray();
            if (head != null) headAim = MakeAim(aimGo.transform, "Aim_Head", head, 0.7f, 70f);

            // Arm rig: hands onto the weapon.
            var armGo = new GameObject("ArmRig"); armGo.transform.SetParent(rigRoot, false);
            armRig = armGo.AddComponent<Rig>();
            rTarget = new GameObject("RHandTarget").transform; rTarget.SetParent(transform, false);
            lTarget = new GameObject("LHandTarget").transform; lTarget.SetParent(transform, false);
            rHint = new GameObject("RHint").transform; rHint.SetParent(transform, false); rHint.localPosition = new Vector3(0.55f, shoulderH - 0.45f, -0.25f);
            lHint = new GameObject("LHint").transform; lHint.SetParent(transform, false); lHint.localPosition = new Vector3(-0.55f, shoulderH - 0.4f, -0.1f);
            rArm = MakeIK(armGo.transform, "RArmIK", HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, rTarget, rHint);
            lArm = MakeIK(armGo.transform, "LArmIK", HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, lTarget, lHint);

            builder = anim.gameObject.AddComponent<RigBuilder>();
            builder.layers.Clear();
            builder.layers.Add(new RigLayer(aimRig, true));
            builder.layers.Add(new RigLayer(armRig, true));
            builder.Build();
            anim.Rebind();
        }

        Finger[] Fingers(bool right)
        {
            var list = new System.Collections.Generic.List<Finger>();
            // Fingers point along +-X in bind pose; curling bends them toward -Y (palm down).
            Vector3 worldAxis = transform.rotation * (right ? Vector3.back : Vector3.forward);
            HumanBodyBones first = right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal;
            for (int f = 0; f < 4; f++)
                for (int k = 0; k < 3; k++)
                {
                    var t = anim.GetBoneTransform((HumanBodyBones)((int)first + f * 3 + k));
                    if (t == null) continue;
                    float c = k == 0 ? 62f : k == 1 ? 78f : 45f;
                    if (right && f == 0) c *= 0.45f; // trigger finger stays straighter
                    if (!right) c *= 0.85f;
                    list.Add(new Finger { t = t, bind = t.localRotation, axis = Quaternion.Inverse(t.rotation) * worldAxis, curl = c });
                }
            var thumb = anim.GetBoneTransform(right ? HumanBodyBones.RightThumbIntermediate : HumanBodyBones.LeftThumbIntermediate);
            if (thumb) list.Add(new Finger { t = thumb, bind = thumb.localRotation, axis = Quaternion.Inverse(thumb.rotation) * (transform.rotation * Vector3.up) * (right ? 1 : -1), curl = 25f });
            return list.ToArray();
        }

        void LateUpdate()
        {
            if (anim == null || gripW <= 0.01f) return;
            Pose(rFingers, gripW * armW);
            Pose(lFingers, gripW * lArmW);
        }

        static void Pose(Finger[] fs, float w)
        {
            if (w <= 0.01f) return;
            foreach (var f in fs)
            {
                var target = f.bind * Quaternion.AngleAxis(f.curl, f.axis);
                f.t.localRotation = Quaternion.Slerp(f.t.localRotation, target, w);
            }
        }

        /// World rotation for a hand whose (pre-curl) fingers point along 'fingers' with the palm facing 'palm'.
        Quaternion HandRot(bool right, Vector3 fingers, Vector3 palm)
        {
            Vector3 bf = transform.rotation * (right ? Vector3.right : Vector3.left), bp = transform.rotation * Vector3.down;
            var map = Quaternion.LookRotation(fingers, -palm) * Quaternion.Inverse(Quaternion.LookRotation(bf, -bp));
            return map * transform.rotation * (right ? rHandBind : lHandBind);
        }

        MultiAimConstraint MakeAim(Transform parent, string name, Transform bone, float weight, float limit)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var c = go.AddComponent<MultiAimConstraint>();
            var d = c.data;
            d.constrainedObject = bone;
            var src = new WeightedTransformArray(); src.Add(new WeightedTransform(aimTarget, 1f));
            d.sourceObjects = src;
            d.aimAxis = AxisFor(bone, transform.forward);
            d.upAxis = AxisFor(bone, transform.up);
            d.worldUpType = MultiAimConstraintData.WorldUpType.SceneUp;
            d.constrainedXAxis = d.constrainedYAxis = d.constrainedZAxis = true;
            d.limits = new Vector2(-limit, limit);
            d.maintainOffset = true;
            c.data = d;
            c.weight = weight;
            return c;
        }

        static MultiAimConstraintData.Axis AxisFor(Transform bone, Vector3 worldDir)
        {
            Vector3 l = bone.InverseTransformDirection(worldDir);
            float ax = Mathf.Abs(l.x), ay = Mathf.Abs(l.y), az = Mathf.Abs(l.z);
            if (ax >= ay && ax >= az) return l.x > 0 ? MultiAimConstraintData.Axis.X : MultiAimConstraintData.Axis.X_NEG;
            if (ay >= az) return l.y > 0 ? MultiAimConstraintData.Axis.Y : MultiAimConstraintData.Axis.Y_NEG;
            return l.z > 0 ? MultiAimConstraintData.Axis.Z : MultiAimConstraintData.Axis.Z_NEG;
        }

        TwoBoneIKConstraint MakeIK(Transform parent, string name, HumanBodyBones root, HumanBodyBones mid, HumanBodyBones tip, Transform target, Transform hint)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var c = go.AddComponent<TwoBoneIKConstraint>();
            var d = c.data;
            d.root = anim.GetBoneTransform(root); d.mid = anim.GetBoneTransform(mid); d.tip = anim.GetBoneTransform(tip);
            d.target = target; d.hint = hint;
            d.targetPositionWeight = 1f; d.targetRotationWeight = 1f; d.hintWeight = 0.6f;
            c.data = d;
            c.weight = 1f;
            return c;
        }

        public void SetWeapon(Weapon w)
        {
            weapon = w;
            if (w != null && w.model != null) { w.model.SetParent(holder, false); w.model.localPosition = -w.handle.localPosition; w.model.localRotation = Quaternion.identity; }
        }

        public void ApplyTint(Color c)
        {
            if (c == Color.white || renderers == null) return;
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                r.SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------------ per-frame
        public void Tick(Soldier so)
        {
            if (anim == null) return;
            float dt = Time.deltaTime;
            var st = so.state;
            bool actionActive = Time.time < actionEnd;

            // Animator parameters
            Vector3 lv = transform.InverseTransformDirection(so.Velocity) / Mathf.Max(0.5f, transform.lossyScale.y);
            float sp = lv.magnitude;
            float tier = sp <= 1.6f ? sp / 1.6f : sp <= 4.2f ? 1f + (sp - 1.6f) / 2.6f : 2f + (sp - 4.2f) / 2.2f;
            Vector2 blend = sp > 0.05f ? new Vector2(lv.x, lv.z).normalized * tier : Vector2.zero;
            anim.SetFloat(HFwd, blend.y, 0.12f, dt);
            anim.SetFloat(HRight, blend.x, 0.12f, dt);
            anim.SetFloat(HSpeed, Mathf.Clamp01(sp / 1.2f), 0.15f, dt);

            int mode = 0;
            bool twoHanded = weapon != null && weapon.data.TwoHanded;
            int stance = !twoHanded || so.shield != null ? 2 : so.crouched ? 1 : 0;
            if (rolling && Time.time < rollEnd) mode = 10; else rolling = false;
            if (gettingUp && Time.time < getUpEnd) mode = 11; else gettingUp = false;
            switch (st)
            {
                case SoldierState.Cover:
                    bool popped = so.aiming || so.coverLean != 0;
                    if (!popped) mode = so.coverLow ? 2 : 1;
                    else stance = so.coverLow && !so.aiming ? 1 : stance;
                    float cx = Vector3.Dot(so.Velocity, Vector3.Cross(Vector3.up, so.coverNormal).normalized);
                    // Animation "left/right" is in the character's frame; facing away from the wall flips the sign.
                    anim.SetFloat(HCoverX, Mathf.Clamp(cx / 1.8f, -1, 1) * (Vector3.Dot(transform.forward, so.coverNormal) > 0 ? 1 : -1), 0.1f, dt);
                    break;
                case SoldierState.Downed: mode = 3; break;
                case SoldierState.Dragged: mode = 4; break;
                case SoldierState.Dragging: mode = 5; break;
                case SoldierState.Reviving: mode = 6; break;
                case SoldierState.Feign: mode = 7; break;
                case SoldierState.Dead: mode = 8; anim.SetInteger(HDeath, so.deathIdx); break;
                case SoldierState.Scripted: if (poseOverride >= 0) { mode = 9; anim.SetInteger(HPose, poseOverride); } break;
                case SoldierState.Roll: mode = 10; break;
            }
            if (st == SoldierState.Normal && gettingUp) mode = 11;
            anim.SetInteger(HMode, mode);
            anim.SetInteger(HStance, stance);

            // Aim target
            Vector3 aimFrom = transform.position + Vector3.up * shoulderH * transform.lossyScale.y;
            Vector3 aimDir = so.aimPoint - aimFrom;
            if (aimDir.sqrMagnitude < 1f) aimDir = transform.forward;
            aimDir.Normalize();
            // Keep the aim within a cone in front of the body so the spine never twists backwards.
            Vector3 flat = Vector3.ProjectOnPlane(aimDir, Vector3.up).normalized;
            if (Vector3.Dot(flat, transform.forward) < 0.3f) aimDir = Vector3.Slerp(transform.forward, aimDir, 0.3f).normalized;
            aimTarget.position = aimFrom + aimDir * 12f;

            bool pistolPose = mode == 9 && poseOverride == 13;
            bool armsOn = mode == 0 || mode == 1 || mode == 2 || mode == 3 || mode == 4 || mode == 5 || pistolPose;
            bool aimOn = (mode == 0 && (so.aiming || Time.time - so.LastShotTime < 1f || so.input.faceAim)) || mode == 3 || mode == 4
                || (mode == 1 || mode == 2) && false;
            if (actionActive && actionPlaying != 5) { armsOn = false; aimOn = false; }
            float targetArm = armsOn ? 1f : 0f;
            // Support hand: always on the handguard of a long gun; on a pistol it joins the grip except when crawling/dragging.
            float targetL = armsOn && so.shield == null && mode != 3 && mode != 4 && mode != 5 && !(so.sprinting && !twoHanded) ? 1f : 0f;
            armW = Mathf.MoveTowards(armW, targetArm, dt * 6f);
            lArmW = Mathf.MoveTowards(lArmW, targetL, dt * 6f);
            aimW = Mathf.MoveTowards(aimW, aimOn ? 1f : 0f, dt * 5f);
            gripW = Mathf.MoveTowards(gripW, weapon != null && mode != 8 ? 1f : 0f, dt * 6f);
            if (rArm != null) rArm.weight = armW;
            if (lArm != null) lArm.weight = lArmW;
            if (aimRig != null) aimRig.weight = aimW;
            curMode = mode;

            PlaceWeapon(so, aimDir, armsOn && !actionActive, dt);
            UpdateGlow(so, dt);
        }

        void PlaceWeapon(Soldier so, Vector3 aimDir, bool floating, float dt)
        {
            if (weapon == null || weapon.model == null) return;
            if (rTarget == null) { holder.SetPositionAndRotation(transform.position + Vector3.up * shoulderH + aimDir * 0.4f, Quaternion.LookRotation(aimDir)); return; }
            if (!floating && rHand != null)
            {
                // Animated actions (reload, throw, poses): the weapon stays in the right hand with the grip offset
                // that the IK targets define, so it never drifts to the head or shoulder.
                holder.SetPositionAndRotation(rHand.TransformPoint(handPosOff), rHand.rotation * handRotOff);
                return;
            }
            float sc = transform.lossyScale.y;
            Vector3 up = Vector3.up, fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized;
            Vector3 right = Vector3.Cross(up, Vector3.ProjectOnPlane(aimDir, up).normalized);
            Vector3 bodyRight = Vector3.Cross(up, fwd);
            bool two = weapon.data.TwoHanded;
            bool aimingPose = so.aiming || Time.time - so.LastShotTime < 0.6f || so.input.faceAim && so.team == Team.Enemies;
            int mode = curMode;
            Vector3 dir = aimDir, pos;
            float h = shoulderH;
            bool crouchPose = so.crouched || mode == 2 && !so.aiming;
            if (so.state == SoldierState.Downed || so.state == SoldierState.Dragged) h = 0.5f;
            else if (crouchPose) h = shoulderH * 0.66f;
            if (mode == 1 && !aimingPose)
            {
                // High cover: weapon held diagonally across the chest, muzzle up.
                dir = (up * 0.78f + fwd * 0.42f - bodyRight * 0.3f).normalized;
                pos = transform.position + up * (shoulderH - (two ? 0.3f : 0.36f)) * sc + bodyRight * 0.07f * sc + fwd * 0.2f * sc;
                right = bodyRight;
            }
            else if (!aimingPose && mode != 3 && mode != 4 && mode != 5)
            {
                // Low ready: muzzle forward and down, weapon tucked in front of the body.
                if (so.sprinting && two) dir = (Quaternion.AngleAxis(-28f, up) * Quaternion.AngleAxis(32f, bodyRight) * fwd).normalized;
                else dir = (Quaternion.AngleAxis(two ? -12f : -4f, up) * Quaternion.AngleAxis(two ? 32f : 48f, bodyRight) * fwd).normalized;
                right = bodyRight;
                Vector3 piv = transform.position + up * (h - (two ? 0.16f : 0.3f)) * sc + bodyRight * (two ? 0.13f : 0.05f) * sc;
                pos = piv + dir * (two ? 0.18f : 0.28f) * sc + fwd * (two ? 0.06f : 0.12f) * sc;
            }
            else
            {
                Vector3 pivot = transform.position + up * h * sc + right * (two ? 0.17f : 0.04f) * sc;
                pos = two ? pivot + dir * 0.26f * sc - up * 0.07f * sc : pivot + dir * 0.46f * sc - up * 0.06f * sc;
                if (so.state == SoldierState.Dragging) pos = pivot - right * 0.1f + dir * 0.4f;
                pos -= dir * weapon.kick * (two ? 0.06f : 0.04f);
            }
            var rot = Quaternion.LookRotation(dir, up) * Quaternion.Euler(-weapon.kick * (two ? 4f : 9f) * (aimingPose ? 1f : 0.3f), 0, 0);
            holder.SetPositionAndRotation(pos, rot);
            Vector3 gf = holder.forward, gu = holder.up, gr = holder.right;
            // Right hand wraps the pistol grip from the right side; left hand cups the handguard from below.
            Vector3 rf = (gf * 0.55f - gu * 0.8f - gr * 0.15f).normalized;
            rTarget.rotation = HandRot(true, rf, -gr);
            rTarget.position = holder.position - rf * 0.075f * sc + gr * 0.028f * sc + gu * 0.01f * sc;
            Vector3 gp = weapon.grip != null ? weapon.grip.position : holder.position + gf * 0.3f;
            if (two)
            {
                Vector3 lf = (gr * 0.75f + gf * 0.35f + gu * 0.25f).normalized;
                lTarget.rotation = HandRot(false, lf, (gu * 0.7f + gr * 0.3f).normalized);
                lTarget.position = gp - lf * 0.06f * sc - gu * 0.022f * sc - gr * 0.03f * sc;
            }
            else
            {
                // Pistol: support hand wraps the shooting hand.
                Vector3 lf = (gr * 0.6f + gf * 0.3f - gu * 0.5f).normalized;
                lTarget.rotation = HandRot(false, lf, gr);
                lTarget.position = holder.position - gr * 0.05f * sc - gu * 0.02f * sc - lf * 0.05f * sc;
            }
            // Offsets used while an animation drives the hand (consistent with the IK targets above).
            handRotOff = Quaternion.Inverse(rTarget.rotation) * holder.rotation;
            handPosOff = Quaternion.Inverse(rTarget.rotation) * (holder.position - rTarget.position) / Mathf.Max(0.01f, rHand != null ? rHand.lossyScale.y : 1f);
            if (shield != null && lHand != null)
            {
                shield.transform.position = transform.position + up * (h - 0.35f) * sc + fwd * 0.55f - right * 0.08f;
                shield.transform.rotation = Quaternion.LookRotation(fwd, up);
                lTarget.position = shield.transform.position - transform.forward * 0.12f + up * 0.1f;
            }
        }

        /// The primary weapon rides diagonally across the back while another weapon is in the hands.
        public void SetBack(Weapon w)
        {
            if (w == null || w.model == null || chest == null) return;
            var bone = upperChest != null ? upperChest : chest;
            w.model.SetParent(bone, false);
            // Bind pose is a T-pose facing +Z, so these are offsets in the character's frame.
            Vector3 d = new Vector3(-0.68f, 0.73f, 0f).normalized;
            w.model.localRotation = Quaternion.Inverse(bone.rotation) * transform.rotation * Quaternion.LookRotation(d, Vector3.back);
            w.model.localPosition = bone.InverseTransformPoint(bone.position + transform.rotation * new Vector3(0.1f, -0.22f, -0.17f) * transform.lossyScale.y);
        }

        void UpdateGlow(Soldier so, float dt)
        {
            if (renderers == null || so.playerIndex < 0 || App.Headless) return;
            int i = so.playerIndex;
            if (Aggro.OverkillActive) emissionTarget = new Color(1f, 0.6f, 0.1f) * (0.25f + 0.15f * Mathf.Sin(Time.time * 10f));
            else if (Aggro.IsPeak(i)) emissionTarget = new Color(0.9f, 0.08f, 0.04f) * (0.22f + 0.12f * Mathf.Sin(Time.time * 6f));
            else if (Aggro.IsGhost(i)) emissionTarget = new Color(0.25f, 0.55f, 0.9f) * 0.12f;
            else emissionTarget = Color.black;
            emission = Color.Lerp(emission, emissionTarget, dt * 6f);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", emission);
                r.SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------------ events from Soldier
        public void PlayAction(int id, float duration)
        {
            if (anim == null) return;
            var clipLen = id == 1 || id == 2 ? 2.2f : id == 3 ? 1.3f : id == 4 ? 1.0f : 0.6f;
            anim.SetFloat(HActSpeed, Mathf.Clamp(clipLen / Mathf.Max(0.2f, duration), 0.5f, 3f));
            anim.SetInteger(HActId, id);
            anim.SetTrigger(HAct);
            actionEnd = Time.time + duration; actionPlaying = id;
        }

        public void Roll() { rolling = true; rollEnd = Time.time + 0.7f; }
        public void Downed(bool on) { if (!on) { gettingUp = true; getUpEnd = Time.time + 1.1f; } }
        public void Dragging(bool on) { }
        public void Reviving(bool on) { }
        public void Feign(bool on) { if (!on) { gettingUp = true; getUpEnd = Time.time + 1.1f; } }
        public void Pose(int pose) { poseOverride = pose; }

        public void Die(int idx, Vector3 dir)
        {
            if (anim == null) return;
            anim.SetInteger(HDeath, idx);
            anim.SetInteger(HMode, 8);
            if (aimRig) aimRig.weight = 0; if (armRig) armRig.weight = 0;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            Invoke(nameof(Freeze), 4f);
        }

        void Freeze() { if (anim) anim.enabled = false; if (builder) builder.enabled = false; }

        public void AttachShield(ShieldItem sh)
        {
            shield = sh;
            if (sh != null) sh.transform.SetParent(null);
        }

        public void ResetAll()
        {
            rolling = false; gettingUp = false; actionEnd = 0; poseOverride = -1; shield = null;
            if (anim) { anim.enabled = true; anim.Rebind(); }
            if (builder) builder.enabled = true;
        }
    }
}
