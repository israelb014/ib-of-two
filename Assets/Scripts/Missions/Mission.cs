using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

namespace IBOfTwo
{
    /// Base class for the five missions: builds the level, runs the beat list, handles checkpoints, cash and failure.
    public abstract class Mission : MonoBehaviour
    {
        public static Mission Current;
        public int index;
        public string title, place, briefing;
        public string music = "combat_1", calmMusic = "tension", ambient = "wind_1";
        public readonly List<Beat> beats = new List<Beat>();
        public int beatIdx;
        public Beat beat;
        public int cash, kills;
        public float startTime, timeOffset;
        public Transform level, dyn;
        public Vector3 briefCamPos; public Vector3 briefCamLook;
        public bool complete, failed, restarting;
        public int checkpointBeat;
        public Vector3 startPos, startPos2; public float startYaw;
        public string[] grunts = { "Enemy_Militia", "Enemy_Thug" };
        public System.Action<Mission> onComplete;
        public float Elapsed => Time.time - startTime + timeOffset;

        public Vector3 GuidePos
        {
            get
            {
                if (beat != null) { var g = beat.Guide(this); if (g.HasValue) return g.Value; }
                return Soldier.Players[0] != null ? Soldier.Players[0].transform.position : Vector3.zero;
            }
        }

        protected abstract void Build();
        protected abstract void Script();
        public virtual void Grade(PostFx fx) { }

        public static Mission Create(int i)
        {
            var go = new GameObject("Mission" + (i + 1));
            Mission m;
            switch (i)
            {
                case 0: m = go.AddComponent<M1Camp>(); break;
                case 1: m = go.AddComponent<M2Village>(); break;
                case 2: m = go.AddComponent<M3Harbor>(); break;
                case 3: m = go.AddComponent<M4Mountain>(); break;
                default: m = go.AddComponent<M5Tower>(); break;
            }
            m.index = i;
            m.Setup();
            return m;
        }

        public void Setup()
        {
            Current = this;
            level = new GameObject("Level").transform; level.SetParent(transform, false);
            dyn = new GameObject("Dynamic").transform; dyn.SetParent(transform, false);
            Kit.Begin(level);
            Profile.Grunts = grunts;
            float t0 = Time.realtimeSinceStartup;
            Debug.Log($"TEST load m{index + 1} build");
            Build();
            Profile.Grunts = grunts;
            Debug.Log($"TEST load built {Time.realtimeSinceStartup - t0:0.0}s, finishing");
            Kit.Finish();
            Debug.Log($"TEST load finished {Time.realtimeSinceStartup - t0:0.0}s, baking nav");
            BakeNav();
            Debug.Log($"TEST load nav {Time.realtimeSinceStartup - t0:0.0}s");
            Script();
        }

        void BakeNav()
        {
            var surf = level.gameObject.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Children;
            surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = ~((1 << Layers.Character) | (1 << Layers.NoNav) | (1 << 2));
            surf.overrideVoxelSize = true; surf.voxelSize = 0.12f;
            surf.overrideTileSize = true; surf.tileSize = 128;
            surf.BuildNavMesh();
        }

        // ------------------------------------------------------------------ run
        public void Begin(int fromBeat, int savedCash)
        {
            Aggro.Reset();
            GameEvents.Counts.Clear();
            cash = savedCash;
            startTime = Time.time;
            checkpointBeat = fromBeat;
            // Apply persistent effects of skipped beats.
            for (int i = 0; i < fromBeat && i < beats.Count; i++) beats[i].Skip(this);
            var cpBeat = beats[Mathf.Clamp(fromBeat, 0, beats.Count - 1)];
            Vector3 p1 = startPos, p2 = startPos2; float yaw = startYaw;
            for (int i = fromBeat; i >= 0; i--) if (i < beats.Count && beats[i].checkpoint) { p1 = beats[i].cp1; p2 = beats[i].cp2; yaw = beats[i].cpYaw; break; }
            App.SpawnPlayers(p1, p2, yaw);
            beatIdx = fromBeat - 1;
            Sfx.Music(calmMusic); Sfx.Ambient(ambient);
            NextBeat();
        }

        void NextBeat()
        {
            beat?.End(this);
            beatIdx++;
            if (beatIdx >= beats.Count) { Complete(); return; }
            beat = beats[beatIdx];
            Hud.Prompt(null, null);
            if (beat.checkpoint && !restarting && beatIdx > 0) SaveCheckpoint();
            beat.Start(this);
            Hud.Objective(beat.objective);
            GameEvents.Raise("beat_" + beatIdx);
        }

        void SaveCheckpoint()
        {
            checkpointBeat = beatIdx;
            var s = SaveData.Current;
            s.checkpoint.mission = index; s.checkpoint.beat = beatIdx; s.checkpoint.moneyEarned = cash;
            s.Save();
            Hud.Toast("נקודת שמירה");
            GameEvents.Raise("checkpoint");
        }

        void Update()
        {
            if (complete || beat == null || restarting) return;
            Aggro.Tick(Time.deltaTime);
            if (beat.Tick(this)) NextBeat();
            CheckFail();
        }

        void CheckFail()
        {
            var a = Soldier.Players[0]; var b = Soldier.Players[1];
            if (a == null || b == null) return;
            bool dead = a.IsDead || b.IsDead;
            bool bothDown = a.IsDowned && b.IsDowned;
            if (dead || bothDown) StartCoroutine(FailRoutine(dead ? "אחד מכם מת." : "שניכם נפלתם."));
        }

        IEnumerator FailRoutine(string why)
        {
            restarting = true; failed = true;
            GameEvents.Raise("mission_fail");
            Hud.Banner("המשימה נכשלה", why + " חוזרים לנקודת השמירה.");
            Time.timeScale = Mathf.Min(Time.timeScale, 0.4f);
            yield return new WaitForSecondsRealtime(App.Headless ? 0.2f : 2.6f);
            Time.timeScale = App.BaseTimeScale;
            RestartFromCheckpoint();
        }

        public void RestartFromCheckpoint()
        {
            beat?.End(this);
            foreach (var s in Soldier.All.ToArray()) if (s.team == Team.Enemies || s.playerIndex < 0) Destroy(s.gameObject);
            foreach (var g in FindObjectsByType<Grenade>(FindObjectsSortMode.None)) Destroy(g.gameObject);
            foreach (Transform t in dyn) Destroy(t.gameObject);
            foreach (var c in CoverPoint.All) { c.occupant = null; c.reservedUntil = 0; }
            Aggro.Reset();
            int i = checkpointBeat;
            var cpb = beats[i];
            Vector3 p1 = startPos, p2 = startPos2; float yaw = startYaw;
            for (int k = i; k >= 0; k--) if (beats[k].checkpoint) { p1 = beats[k].cp1; p2 = beats[k].cp2; yaw = beats[k].cpYaw; break; }
            Soldier.Players[0].ResetForCheckpoint(p1, Quaternion.Euler(0, yaw, 0));
            Soldier.Players[1].ResetForCheckpoint(p2, Quaternion.Euler(0, yaw, 0));
            foreach (var p in Soldier.Players) if (p.brain is PartnerBrain pb) { pb.task = null; pb.order = PartnerBrain.Order.Follow; }
            App.Cam?.SnapBehind(Soldier.Players[0]);
            cash = SaveData.Current.checkpoint.mission == index ? Mathf.Max(SaveData.Current.checkpoint.moneyEarned, 0) : cash;
            beatIdx = i - 1; beat = null;
            restarting = false; failed = false;
            Sfx.Music(calmMusic);
            GameEvents.Raise("checkpoint_restart");
            NextBeat();
        }

        void Complete()
        {
            if (complete) return;
            complete = true;
            int bonus = Mathf.RoundToInt((6000 + index * 2500) * Diff.CashMul);
            cash += bonus;
            GameEvents.Raise("mission_complete");
            var s = SaveData.Current;
            s.money += cash;
            s.missionCash[index] = Mathf.Max(s.missionCash[index], cash);
            int t = Mathf.RoundToInt(Elapsed);
            if (s.bestTimes[index] == 0 || t < s.bestTimes[index]) s.bestTimes[index] = t;
            s.unlocked = Mathf.Max(s.unlocked, Mathf.Min(5, index + 2));
            if (index == 4) s.campaignDone = true;
            s.checkpoint.mission = -1;
            s.Save();
            onComplete?.Invoke(this);
        }

        public void OnEnemyKilled(Soldier e, Soldier killer)
        {
            kills++;
            int r = Mathf.RoundToInt(e.profile.reward * Diff.CashMul);
            if (killer != null && killer.playerIndex >= 0) cash += r;
            beat?.OnKill(this, e);
        }

        // ------------------------------------------------------------------ helpers for mission scripts
        public Soldier Enemy(EnemyKind k, Vector3 pos, float yaw, EnemyBrain.Mode mode = EnemyBrain.Mode.Combat, int variant = -1, bool hold = false)
        {
            bool dummy = variant == -2;
            pos = ValidSpawn(pos);
            var p = Profile.Enemy(k, variant < 0 ? Random.Range(0, 8) : variant);
            if (dummy) { p.health = 30; p.grenades = 0; }
            var s = Soldier.Spawn(p, Team.Enemies, pos, Quaternion.Euler(0, yaw, 0));
            s.transform.SetParent(dyn, true);
            var b = s.gameObject.AddComponent<EnemyBrain>();
            b.soldier = s; s.brain = b; b.mode = mode; b.holdPosition = hold || k == EnemyKind.Sniper;
            if (mode == EnemyBrain.Mode.Combat) { b.lastKnown = Soldier.Players[0] != null ? Soldier.Players[0].transform.position : pos; }
            if (dummy) { b.dummy = true; b.mode = EnemyBrain.Mode.Idle; }
            if (k == EnemyKind.Heavy) GameEvents.Raise("heavy_spawn");
            return s;
        }

        public static Vector3 V(float x, float z, float y = 0) => new Vector3(x, y, z);

        /// Moves a spawn point onto the NavMesh where a path to the players exists (never inside sealed geometry).
        public static Vector3 ValidSpawn(Vector3 pos)
        {
            var ib = Soldier.Players[0];
            Vector3 goal = ib != null ? ib.transform.position : pos;
            UnityEngine.AI.NavMesh.SamplePosition(goal, out var g, 3f, UnityEngine.AI.NavMesh.AllAreas);
            var path = new UnityEngine.AI.NavMeshPath();
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Vector3.Lerp(pos, goal, i * 0.1f);
                if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(hit.position.y - p.y) < 1.6f)
                {
                    if (ib == null || g.hit && UnityEngine.AI.NavMesh.CalculatePath(hit.position, g.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                        return hit.position;
                    if (Mathf.Abs(hit.position.y - pos.y) > 1.5f) continue;
                }
            }
            return pos;
        }
    }
}
