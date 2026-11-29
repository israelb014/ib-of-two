using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace IBOfTwo
{
    /// Automated play-throughs (-autotest), performance runs (-perf) and screenshot capture (-shots).
    /// An autopilot plays IB, the normal partner AI plays צל. Results go to the log and -results <file>.
    public static class Tests
    {
        static string Arg(string a, string def = null) { int i = System.Array.IndexOf(App.Args, a); return i >= 0 && i + 1 < App.Args.Length ? App.Args[i + 1] : def; }
        static bool Has(string a) => System.Array.IndexOf(App.Args, a) >= 0;

        public static IEnumerator Run(App app)
        {
            Debug.Log("TEST run start");
            App.AutoPlay = true;
            yield return null;
            if (Has("-lookdev")) { yield return Lookdev.Run(app); yield break; }
            if (Has("-shots")) { yield return Shots.Run(app); yield break; }
            if (Has("-perf")) { yield return Perf(app); yield break; }
            if (Has("-navprobe"))
            {
                App.LoadMission(int.Parse(Arg("-mission", "0")), 0, 0, false);
                yield return new WaitUntil(() => Mission.Current != null && Mission.Current.beat != null);
                foreach (var pair in Arg("-navprobe").Split(';'))
                {
                    var pts = pair.Split('/');
                    Vector3 P3(string t) { var c = t.Split(','); return new Vector3(float.Parse(c[0]), float.Parse(c[1]), float.Parse(c[2])); }
                    Vector3 a = P3(pts[0]), b = P3(pts[1]);
                    UnityEngine.AI.NavMesh.SamplePosition(a, out var ha, 3, UnityEngine.AI.NavMesh.AllAreas);
                    UnityEngine.AI.NavMesh.SamplePosition(b, out var hb, 3, UnityEngine.AI.NavMesh.AllAreas);
                    var path = new UnityEngine.AI.NavMeshPath();
                    UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    var sb = new StringBuilder();
                    foreach (var c in path.corners) sb.Append($"({c.x:0.0},{c.y:0.0},{c.z:0.0}) ");
                    Log($"TEST NAV {a}->{b} sampled {ha.position}->{hb.position} status={path.status} corners: {sb}");
                }
                Quit(0); yield break;
            }
            App.BaseTimeScale = float.Parse(Arg("-timescale", "3"), System.Globalization.CultureInfo.InvariantCulture);
            if (Arg("-difficulty") != null) SaveData.Current.difficulty = (Difficulty)int.Parse(Arg("-difficulty"));
            string list = Arg("-mission", "0,1,2,3,4");
            var report = new StringBuilder();
            bool allOk = true;
            foreach (var part in list.Split(','))
            {
                int mi = int.Parse(part);
                int fromBeat = int.Parse(Arg("-beat", "0"));
                Log($"TEST mission {mi + 1} start");
                App.LoadMission(mi, fromBeat, 0, false);
                yield return new WaitUntil(() => Mission.Current != null && Mission.Current.beat != null);
                var m = Mission.Current;
                float lastProgress = Time.time; int lastBeat = m.beatIdx; float lastLog = 0;
                float limit = float.Parse(Arg("-limit", "2400"));
                string why = "";
                while (!m.complete)
                {
                    yield return null;
                    if (m.beatIdx != lastBeat) { lastBeat = m.beatIdx; lastProgress = Time.time; Log($"TEST mission {mi + 1} beat {m.beatIdx}/{m.beats.Count} t={m.Elapsed:0} '{m.beat?.objective}' fails={GameEvents.Count("mission_fail")}"); }
                    if (Time.time - lastLog > 60f)
                    {
                        lastLog = Time.time;
                        var ib = Soldier.Players[0]; var ts = Soldier.Players[1];
                        Log($"TEST mission {mi + 1} heartbeat t={m.Elapsed:0} beat={m.beatIdx} ib={P(ib)} tsel={P(ts)} guide={m.GuidePos} nav={(ib != null && ib.brain is AIBrain ab ? ab.NavInfo : "-")} enemies={CountEnemies()} kills={m.kills} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime) * Time.timeScale:0} {(CountEnemies() <= 3 ? EnemyList() : "")}");
                    }
                    if (Time.time - lastProgress > 420f) { why = $"stuck at beat {m.beatIdx} '{m.beat?.objective}'"; break; }
                    if (m.Elapsed > limit) { why = "time limit"; break; }
                    if (GameEvents.Count("mission_fail") > 25) { why = "too many failures"; break; }
                }
                bool ok = m.complete;
                allOk &= ok;
                string line = $"TEST RESULT mission={mi + 1} ok={ok} time={m.Elapsed:0}s beats={m.beatIdx}/{m.beats.Count} kills={m.kills} fails={GameEvents.Count("mission_fail")} partnerWarps={GameEvents.Count("partner_warp")} autoWarps={GameEvents.Count("autopilot_warp")} culled={GameEvents.Count("enemy_culled")} guard={GameEvents.Count("ground_guard")} downsIB={GameEvents.Count("ib_down")} downsTsel={GameEvents.Count("tsel_down")} revives={GameEvents.Count("ib_revived") + GameEvents.Count("tsel_revived")} {why}";
                var srcs = new System.Collections.Generic.List<string>();
                foreach (var kv in GameEvents.Counts) if (kv.Key.StartsWith("dmgsrc_")) srcs.Add($"{kv.Key.Substring(7)}={kv.Value}");
                line += " damage: " + string.Join(" ", srcs);
                Log(line); report.AppendLine(line);
                App.UnloadMission();
                yield return null;
            }
            var res = Arg("-results");
            if (res != null) File.WriteAllText(res, report.ToString());
            Log("TEST DONE " + (allOk ? "ALL OK" : "FAILURES"));
            Quit(allOk ? 0 : 1);
        }

        public static void Quit(int code)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }

        static string P(Soldier s) => s == null ? "-" : $"{s.state}/{s.health:0}@{s.transform.position.x:0},{s.transform.position.y:0},{s.transform.position.z:0} v={s.Velocity.magnitude:0.0} in={s.input.move.magnitude:0.0} lock={s.lockMove} sh={(s.shield != null)} task={(s.brain is PartnerBrain pb && pb.task != null)}";
        static int CountEnemies() { int n = 0; foreach (var s in Soldier.All) if (s.team == Team.Enemies && !s.IsDead) n++; return n; }
        static string EnemyList()
        {
            var sb = new StringBuilder();
            foreach (var s in Soldier.All) if (s.team == Team.Enemies && !s.IsDead) sb.Append($"[{s.profile.kind} {s.state} {s.transform.position.x:0},{s.transform.position.y:0.0},{s.transform.position.z:0} {(s.brain as AIBrain)?.NavInfo}] ");
            return sb.ToString();
        }
        public static void Log(string s) => Debug.Log(s);

        /// Visible triangles grouped by object name (static-batched renderers counted by their submesh range).
        static void DumpTris()
        {
            var cam = Camera.main; var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var by = new System.Collections.Generic.Dictionary<string, long>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                long t = 0;
                if (r is SkinnedMeshRenderer sk && sk.sharedMesh) t = sk.sharedMesh.triangles.LongLength / 3;
                else if (r is MeshRenderer mr && mr.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                {
                    var m = mf.sharedMesh; int start = mr.isPartOfStaticBatch ? mr.subMeshStartIndex : 0;
                    for (int i = 0; i < r.sharedMaterials.Length && start + i < m.subMeshCount; i++) t += m.GetSubMesh(start + i).indexCount / 3;
                }
                string key = r.name.Replace("(Clone)", "").Trim();
                if (r.transform.parent != null && (key == "mesh" || key.StartsWith("Object") || key.Length < 3)) key = r.transform.parent.name.Replace("(Clone)", "");
                by[key] = (by.TryGetValue(key, out var v) ? v : 0) + t;
            }
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, long>>(by);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new StringBuilder("PERF tris by object:");
            for (int i = 0; i < Mathf.Min(25, list.Count); i++) sb.Append($" {list[i].Key}={list[i].Value / 1000f:0.0}k");
            Log(sb.ToString());
        }

        static IEnumerator Perf(App app)
        {
            int mi = int.Parse(Arg("-mission", "1"));
            float secs = float.Parse(Arg("-seconds", "60"));
            App.BaseTimeScale = 1f;
            App.LoadMission(mi, int.Parse(Arg("-beat", "0")), 0, false);
            yield return new WaitUntil(() => Mission.Current != null && Mission.Current.beat != null);
            yield return new WaitForSecondsRealtime(3f);
            if (Has("-perfdump")) DumpTris();
            var times = new System.Collections.Generic.List<float>();
            var rec = new[] {
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"),
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Batches Count"),
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count"),
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"),
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal, "Main Thread", 15),
                Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "Total Used Memory") };
            var sums = new double[rec.Length]; int samples = 0;
            float end = Time.realtimeSinceStartup + secs;
            while (Time.realtimeSinceStartup < end)
            {
                times.Add(Time.unscaledDeltaTime);
                for (int r = 0; r < rec.Length; r++) if (rec[r].Valid) sums[r] += rec[r].LastValue;
                samples++;
                yield return null;
            }
            string prof = $"drawCalls={sums[0] / samples:0} batches={sums[1] / samples:0} setPass={sums[2] / samples:0} tris={sums[3] / samples / 1000:0}k mainThreadMs={sums[4] / samples / 1e6:0.0} memMB={sums[5] / samples / 1048576:0}";
            foreach (var r in rec) r.Dispose();
            times.Sort();
            float avg = 0; foreach (var t in times) avg += t; avg /= Mathf.Max(1, times.Count);
            float p99 = times[Mathf.Clamp((int)(times.Count * 0.99f), 0, times.Count - 1)];
            string line = $"PERF mission={mi + 1} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} frames={times.Count} avgFps={1f / avg:0.0} p99ms={p99 * 1000:0.0} res={Screen.width}x{Screen.height} gpu={SystemInfo.graphicsDeviceName} enemies={CountEnemies()} {prof}";
            Log(line);
            var res = Arg("-results"); if (res != null) File.WriteAllText(res, line + "\n");
            Quit(0);
        }
    }
}
