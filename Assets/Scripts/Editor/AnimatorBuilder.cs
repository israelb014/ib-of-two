using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    /// Builds the shared humanoid controller: blend-tree locomotion per stance, cover, downed/drag/revive,
    /// deaths, scripted poses, and an upper-body action layer.
    public static class AnimatorBuilder
    {
        public const string Path = Setup.Gen + "/Soldier.controller";
        static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

        public static readonly string[] Deaths = { "Rifle_Death_From_The_Front", "Rifle_Death_From_The_Back", "Rifle_Death_From_Right", "Rifle_Death_From_Front_Headshot", "Death_FallBack", "Death_Rifle" };
        public static readonly string[] Poses = { "StepJump_Booster", "Climb_Wall", "Rope_Pull", "Climb_Rope", "Celebrate_Cheer", "Celebrate_FistPump", "Celebrate_Salute", "Celebrate_Victory",
            "Menu_Sitting", "Menu_Kneel", "Rifle_Idle", "Rifle_IdleLook", "Sniper_Prone", "Pistol_Ready", "Menu_SitFloor", "Injured_Idle", "Jump_Up", "Ready_Idle", "Rifle_Kneel", "Boss_Roar", "Boss_Taunt", "Kneel_Idle", "Wounded_Wave", "Climb_Box" };

        static AnimationClip C(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            var path = $"Assets/ThirdParty/Mixamo/Animations/{name}.fbx";
            c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
            if (c == null) Debug.LogWarning("SETUP missing clip " + name);
            clips[name] = c;
            return c;
        }

        public static void Build()
        {
            clips.Clear();
            AssetDatabase.DeleteAsset(Path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Path);
            foreach (var p in new[] { ("Fwd", AnimatorControllerParameterType.Float), ("Right", AnimatorControllerParameterType.Float), ("CoverX", AnimatorControllerParameterType.Float),
                ("Speed", AnimatorControllerParameterType.Float), ("ActSpeed", AnimatorControllerParameterType.Float),
                ("Mode", AnimatorControllerParameterType.Int), ("Stance", AnimatorControllerParameterType.Int), ("DeathIdx", AnimatorControllerParameterType.Int),
                ("Pose", AnimatorControllerParameterType.Int), ("ActId", AnimatorControllerParameterType.Int), ("Act", AnimatorControllerParameterType.Trigger) })
                ctrl.AddParameter(p.Item1, p.Item2);
            foreach (var p in ctrl.parameters) if (p.name == "ActSpeed") p.defaultFloat = 1f;
            var ps = ctrl.parameters; foreach (var p in ps) if (p.name == "ActSpeed") p.defaultFloat = 1f; ctrl.parameters = ps;

            var sm = ctrl.layers[0].stateMachine;
            sm.entryPosition = new Vector3(0, 0); sm.anyStatePosition = new Vector3(0, 60);

            // --- stance locomotion (Mode 0)
            var rifle = AddTree(ctrl, sm, "Rifle", RifleTree(ctrl), new Vector3(300, 0));
            SetDefault(sm, rifle);
            AnyTo(sm, rifle, 0.2f, ("Mode", 0), ("Stance", 0));
            AnyTo(sm, AddTree(ctrl, sm, "Crouch", CrouchTree(ctrl), new Vector3(300, 60)), 0.25f, ("Mode", 0), ("Stance", 1));
            AnyTo(sm, AddTree(ctrl, sm, "Pistol", PistolTree(ctrl), new Vector3(300, 120)), 0.2f, ("Mode", 0), ("Stance", 2));
            AnyTo(sm, AddTree(ctrl, sm, "CoverStand", Tree1D(ctrl, "CoverX", ("Rifle_Walk_Left", -1), ("Rifle_Idle", 0), ("Rifle_Walk_Right", 1)), new Vector3(300, 180)), 0.25f, ("Mode", 1));
            AnyTo(sm, AddTree(ctrl, sm, "CoverCrouch", Tree1D(ctrl, "CoverX", ("Rifle_Walk_Crouching_Left", -1), ("Rifle_Idle_Crouching", 0), ("Rifle_Walk_Crouching_Right", 1)), new Vector3(300, 240)), 0.25f, ("Mode", 2));
            AnyTo(sm, AddTree(ctrl, sm, "Downed", Tree1D(ctrl, "Speed", ("Wounded_Lying", 0), ("Wounded_Crawl", 1)), new Vector3(300, 300)), 0.3f, ("Mode", 3));
            AnyTo(sm, AddState(sm, "Dragged", "Wounded_Lying", new Vector3(300, 360)), 0.3f, ("Mode", 4));
            AnyTo(sm, AddTree(ctrl, sm, "Dragging", Tree1D(ctrl, "Speed", ("Drag_Start", 0), ("Drag_Dragger", 1)), new Vector3(300, 420)), 0.25f, ("Mode", 5));
            AnyTo(sm, AddState(sm, "Reviving", "Revive_Giver", new Vector3(300, 480)), 0.25f, ("Mode", 6));
            AnyTo(sm, AddState(sm, "Feign", "Death_Back", new Vector3(300, 540)), 0.15f, ("Mode", 7));
            AnyTo(sm, AddState(sm, "Roll", "Roll_Forward", new Vector3(300, 600)), 0.08f, ("Mode", 10));
            AnyTo(sm, AddState(sm, "GetUp", "Revive_GetUp", new Vector3(300, 660)), 0.2f, ("Mode", 11));
            for (int i = 0; i < Deaths.Length; i++)
                AnyTo(sm, AddState(sm, "Death" + i, Deaths[i], new Vector3(600, i * 60)), 0.1f, ("Mode", 8), ("DeathIdx", i));
            for (int i = 0; i < Poses.Length; i++)
                AnyTo(sm, AddState(sm, "Pose" + i, Poses[i], new Vector3(900, i * 50)), 0.25f, ("Mode", 9), ("Pose", i));

            // --- upper body actions
            var mask = UpperMask();
            ctrl.AddLayer("Upper");
            var layers = ctrl.layers;
            layers[1].avatarMask = mask; layers[1].defaultWeight = 1f; layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = layers;
            var up = ctrl.layers[1].stateMachine;
            var empty = up.AddState("Empty", new Vector3(300, 0));
            up.defaultState = empty;
            string[] acts = { null, "Rifle_Reload", "Rifle_ReloadCrouch", "Grenade_Throw", "Melee_Punch", "Hit_React_1", "Cover_BlindFire", "Pickup", "Pistol_Hit" };
            for (int i = 1; i < acts.Length; i++)
            {
                var s = up.AddState("Act" + i, new Vector3(600, i * 60));
                s.motion = C(acts[i]);
                s.speedParameterActive = true; s.speedParameter = "ActSpeed";
                var t = up.AddAnyStateTransition(s);
                t.AddCondition(AnimatorConditionMode.If, 0, "Act");
                t.AddCondition(AnimatorConditionMode.Equals, i, "ActId");
                t.duration = 0.12f; t.canTransitionToSelf = true;
                var back = s.AddTransition(empty);
                back.hasExitTime = true; back.exitTime = 0.92f; back.duration = 0.15f;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP animator built");
        }

        static AvatarMask UpperMask()
        {
            string path = Setup.Gen + "/UpperBody.mask";
            AssetDatabase.DeleteAsset(path);
            var m = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool on = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                m.SetHumanoidBodyPartActive(part, on);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void SetDefault(AnimatorStateMachine sm, AnimatorState s) => sm.defaultState = s;

        static AnimatorState AddState(AnimatorStateMachine sm, string name, string clip, Vector3 pos)
        {
            var s = sm.AddState(name, pos);
            s.motion = C(clip);
            return s;
        }

        static AnimatorState AddTree(AnimatorController ctrl, AnimatorStateMachine sm, string name, BlendTree tree, Vector3 pos)
        {
            var s = sm.AddState(name, pos);
            s.motion = tree;
            return s;
        }

        static void AnyTo(AnimatorStateMachine sm, AnimatorState s, float dur, params (string, int)[] conds)
        {
            var t = sm.AddAnyStateTransition(s);
            foreach (var c in conds) t.AddCondition(AnimatorConditionMode.Equals, c.Item2, c.Item1);
            t.duration = dur; t.canTransitionToSelf = false; t.hasExitTime = false;
            t.interruptionSource = TransitionInterruptionSource.Destination;
        }

        static BlendTree NewTree(AnimatorController ctrl, string name, BlendTreeType type, string px, string py = null)
        {
            var bt = new BlendTree { name = name, blendType = type, blendParameter = px, useAutomaticThresholds = false };
            if (py != null) bt.blendParameterY = py;
            AssetDatabase.AddObjectToAsset(bt, ctrl);
            bt.hideFlags = HideFlags.HideInHierarchy;
            return bt;
        }

        static readonly (string, Vector2)[] Dirs8 =
        {
            ("Forward", new Vector2(0, 1)), ("Forward_Right", new Vector2(0.707f, 0.707f)), ("Right", new Vector2(1, 0)), ("Backward_Right", new Vector2(0.707f, -0.707f)),
            ("Backward", new Vector2(0, -1)), ("Backward_Left", new Vector2(-0.707f, -0.707f)), ("Left", new Vector2(-1, 0)), ("Forward_Left", new Vector2(-0.707f, 0.707f))
        };

        static BlendTree RifleTree(AnimatorController ctrl)
        {
            var bt = NewTree(ctrl, "RifleLoco", BlendTreeType.FreeformCartesian2D, "Right", "Fwd");
            bt.AddChild(C("Rifle_Idle_Aiming"), Vector2.zero);
            foreach (var (d, v) in Dirs8) bt.AddChild(C("Rifle_Walk_" + d), v);
            foreach (var (d, v) in Dirs8) bt.AddChild(C("Rifle_Run_" + d), v * 2f);
            bt.AddChild(C("Rifle_Sprint_Forward"), new Vector2(0, 3));
            bt.AddChild(C("Rifle_Sprint_Forward_Left"), new Vector2(-2.1f, 2.1f));
            bt.AddChild(C("Rifle_Sprint_Forward_Right"), new Vector2(2.1f, 2.1f));
            return bt;
        }

        static BlendTree CrouchTree(AnimatorController ctrl)
        {
            var bt = NewTree(ctrl, "CrouchLoco", BlendTreeType.FreeformCartesian2D, "Right", "Fwd");
            bt.AddChild(C("Rifle_Idle_Crouching_Aiming"), Vector2.zero);
            foreach (var (d, v) in Dirs8) bt.AddChild(C("Rifle_Walk_Crouching_" + d), v);
            return bt;
        }

        static BlendTree PistolTree(AnimatorController ctrl)
        {
            var bt = NewTree(ctrl, "PistolLoco", BlendTreeType.FreeformCartesian2D, "Right", "Fwd");
            bt.AddChild(C("Pistol_Idle"), Vector2.zero);
            bt.AddChild(C("Pistol_Walk"), new Vector2(0, 1));
            bt.AddChild(C("Pistol_WalkBack"), new Vector2(0, -1));
            bt.AddChild(C("Pistol_StrafeLeft"), new Vector2(-1, 0));
            bt.AddChild(C("Pistol_StrafeRight"), new Vector2(1, 0));
            bt.AddChild(C("Pistol_Run"), new Vector2(0, 2));
            bt.AddChild(C("Pistol_RunBack"), new Vector2(0, -2));
            return bt;
        }

        static BlendTree Tree1D(AnimatorController ctrl, string param, params (string, float)[] items)
        {
            var bt = NewTree(ctrl, param + "Tree", BlendTreeType.Simple1D, param);
            foreach (var (c, th) in items) bt.AddChild(C(c), th);
            return bt;
        }
    }
}
