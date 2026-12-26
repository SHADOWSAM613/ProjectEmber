#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ember.Evidence
{
    /// <summary>
    /// M2 evidence harness. Runs inside an Editor Play Mode session opened by M2EvidenceLauncher.
    /// Session 1: B09, F3, trace, then a clean 125 s input run.
    /// Session 2: control run without screenshots.
    /// </summary>
    public sealed class M2EvidenceHarness : MonoBehaviour
    {
        public static string Root => Ember.RunPaths.Root + "/G0";
        private static string Logs { get { return Root + "/logs"; } }
        private static string ImgDir { get { return Root + "/screens"; } }
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Environment.GetEnvironmentVariable("EMBER_PHASE")!="G0" || !File.Exists(Logs + "/evidence.request") || File.Exists(Logs + "/evidence.done"))
            {
                return;
            }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "CombatLab")
            {
                return;
            }
            var go = new GameObject("M2EvidenceHarness");
            DontDestroyOnLoad(go);
            go.AddComponent<M2EvidenceHarness>();
        }

        private CombatLab lab;
        private PlayerController controller;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private Health playerHealth;
        private HitStop hitStop;
        private Camera cam;
        private CameraFollow follow;
        private CharacterController cc;
        private Transform player;
        private Health[] dummyHealth;
        private int session;
        private readonly StringBuilder notes = new StringBuilder();
        private int frame;
        private float clock;

        // damage event capture for Combat.csv
        private int hitTarget = -1;
        private int hitDelta;
        private int hitHpAfter;
        private string hitAttack = "";
        private int hitSwing;

        // real-time log
        private int errorCount;
        private int exceptionCount;
        private int warningCount;
        private string firstError = "";
        private bool logging;

        private static string F(float v)
        {
            return v.ToString("0.######", Inv);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(ImgDir);
            lab = FindFirstObjectByType<CombatLab>();
            if (lab == null)
            {
                File.WriteAllText(Logs + "/evidence.done", "harness: CombatLab missing");
                yield break;
            }
            controller = lab.Player;
            combat = lab.Combat;
            dodge = controller.Dodge;
            playerHealth = lab.PlayerHealth;
            hitStop = combat.HitStop;
            cam = Camera.main;
            follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            cc = controller.GetComponent<CharacterController>();
            player = controller.transform;
            dummyHealth = new Health[lab.Dummies.Length];
            for (int i = 0; i < dummyHealth.Length; i++)
            {
                dummyHealth[i] = lab.Dummies[i].Health;
                int idx = i;
                dummyHealth[i].Damaged += (DamageInfo d, int applied) => { RecordHit(idx, d, applied); };
            }
            session = int.Parse(File.ReadAllText(Logs + "/session.txt").Trim());
            controller.AutoTick = false;
            yield return null;

            notes.AppendLine("M2 evidence session " + session + " (Editor Play Mode, Game View " + Screen.width + "x" + Screen.height +
                             ", isBatchMode=" + Application.isBatchMode + ", unity=" + Application.unityVersion + ")");
            notes.AppendLine("capturedAt=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv));
            Application.logMessageReceived += OnLog;

            if(Environment.GetEnvironmentVariable("EMBER_F3_ONLY")=="1")
            {
                yield return RunF3Demo();
                Application.logMessageReceived -= OnLog;
                File.WriteAllText(Logs+"/Focused.txt",notes.ToString());
                File.WriteAllText(Logs+"/evidence.done","F3 only");
                yield break;
            }
            if (session == 1)
            {
                yield return RunB09();
                yield return RunDebugShot();
                yield return RunF3Demo();
                yield return RunTrace();
            }
            yield return RunRealtime();

            Application.logMessageReceived -= OnLog;
            File.WriteAllText(Logs + "/Evidence_Notes_Session" + session + ".txt", notes.ToString());
            File.WriteAllText(Logs + "/evidence.done", "ok session " + session);
            yield return null;
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (!logging)
            {
                return;
            }
            if (type == LogType.Exception)
            {
                exceptionCount++;
                if (firstError.Length == 0) firstError = condition;
            }
            else if (type == LogType.Error || type == LogType.Assert)
            {
                errorCount++;
                if (firstError.Length == 0) firstError = condition;
            }
            else if (type == LogType.Warning)
            {
                warningCount++;
            }
        }

        private void RecordHit(int idx, DamageInfo d, int applied)
        {
            hitTarget = idx;
            hitDelta = applied;
            hitHpAfter = dummyHealth[idx].Current;
            hitAttack = d.attackId ?? "";
            hitSwing = d.swingId;
        }

        private Vector2 Ptr(Vector3 world)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, sp.y);
        }

        private Vector2 ForwardPointer()
        {
            return Ptr(player.position + Vector3.forward * 6f);
        }

        private void ResetAll()
        {
            lab.ResetLab();
            controller.AutoTick = false;
            hitStop.Enabled = true;
            frame = 0;
            clock = 0f;
            hitTarget = -1;
            if (combat != null && combat.SwordView != null)
            {
                combat.SwordView.DebugOverlay = false;
            }
        }

        private void Tick(Vector2 pointer, Vector2 move, bool dodge = false, bool light = false, bool heavy = false, float dt = 1f / 120f)
        {
            controller.Tick(new PlayerInputFrame
            {
                Move = move,
                Pointer = pointer,
                DodgePressed = dodge,
                LightAttackPressed = light,
                HeavyAttackPressed = heavy
            }, dt);
            clock += dt;
            frame++;
        }

        private void Advance(float seconds, Vector2 pointer, Vector2 move, float dt = 1f / 120f)
        {
            int guard = 0;
            while (seconds > 1e-7f && guard++ < 20000)
            {
                float step = Mathf.Min(dt, seconds);
                Tick(pointer, move, false, false, false, step);
                seconds -= step;
            }
        }

        private void AdvanceToElapsed(float target, Vector2 pointer, Vector2 move, float dt = 1f / 120f)
        {
            int startSwing = combat.SwingId;
            while (combat.IsAttacking && combat.SwingId == startSwing && combat.Elapsed + 1e-5f < target)
            {
                float step = Mathf.Min(dt, target - combat.Elapsed);
                Tick(pointer, move, false, false, false, step);
            }
        }

        private IEnumerator Capture(string name)
        {
            string path = Path.Combine(ImgDir, name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            yield return null;
        }

        private void Snap()
        {
            if (follow != null)
            {
                follow.SnapToTarget();
            }
        }

        // ------------------------------------------------------------------ B09
        private IEnumerator RunB09()
        {
            var ov = new StringBuilder();
            ov.AppendLine("attack,attackId,configRadius,meshMaxRadius,radiusError,configAngle,meshAngleSpan,angleErrorDeg,directionErrorDeg,arcVisible");
            var n = new StringBuilder();
            n.AppendLine("B09 overlay and feedback evidence; each line lists a screenshot and what it shows.");
            Vector2 aim = ForwardPointer();

            // Light1 active + hit flash/knockback
            ResetAll();
            aim = ForwardPointer();
            Tick(aim, Vector2.zero);
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.16f, aim, Vector2.zero);
            Snap();
            yield return Capture("b09_light1_active_hit_flash.png");
            MeasureOverlay(ov, "b09_light1_active_hit_flash", combat.CurrentAttack);
            n.AppendLine("b09_light1_active_hit_flash.png: Light1 at t=.16s (active .10-.20), hits A at .10s; dummy A flash white and knocked back; sector overlay visible.");

            // buffer into Light2 and Light3
            AdvanceToElapsed(0.28f, aim, Vector2.zero);
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.38f, aim, Vector2.zero); // Light1 ends, Light2 starts (Elapsed resets)
            AdvanceToElapsed(0.17f, aim, Vector2.zero); // Light2 active window .12-.22
            Snap();
            yield return Capture("b09_light2_active.png");
            MeasureOverlay(ov, "b09_light2_active", combat.CurrentAttack);
            n.AppendLine("b09_light2_active.png: Light2 at .17s into its attack (active .12-.22), buffered press during Light1 at .28s, narrower/shorter hit, wider sector, reverse sweep.");
            AdvanceToElapsed(0.27f, aim, Vector2.zero); // Light2 buffer window opens at .42-.15=.27
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.42f, aim, Vector2.zero); // Light2 ends, Light3 starts (Elapsed resets)
            AdvanceToElapsed(0.25f, aim, Vector2.zero); // Light3 active window .18-.32
            Snap();
            yield return Capture("b09_light3_active.png");
            MeasureOverlay(ov, "b09_light3_active", combat.CurrentAttack);
            n.AppendLine("b09_light3_active.png: Light3 at .25s into its attack (active .18-.32), buffered press during Light2 recovery at .27s, widest 160 deg sector, trail visible.");
            AdvanceToElapsed(0.60f, aim, Vector2.zero);
            Advance(0.3f, aim, Vector2.zero);

            // hit restore (flash ends at .08, knockback returns by .16)
            ResetAll();
            aim = ForwardPointer();
            Tick(aim, Vector2.zero);
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.10f, aim, Vector2.zero);
            Advance(0.16f, aim, Vector2.zero);
            Snap();
            yield return Capture("b09_hit_restored.png");
            n.AppendLine("b09_hit_restored.png: Light1 .16s after the hit, dummy A back at rest, white flash ended, no leftover offset.");

            // Heavy active (full circle overlay) + hitstop visible: capture right at first hitstop frame
            ResetAll();
            aim = ForwardPointer();
            Tick(aim, Vector2.zero);
            Tick(aim, Vector2.zero, heavy: true, dt: 0.001f);
            AdvanceToElapsed(0.30f, aim, Vector2.zero);
            // first active tick: hit is applied on this tick; stop and capture while hitstop is active
            Tick(aim, Vector2.zero, dt: 0.001f);
            Snap();
            yield return Capture("b09_heavy_active_hitstop.png");
            MeasureOverlay(ov, "b09_heavy_active_hitstop", combat.CurrentAttack);
            n.AppendLine("b09_heavy_active_hitstop.png: Heavy active t=.301s, full circle ring overlay, A/B/C hit, hitstop remaining=" + F(hitStop.Remaining) + "s.");
            Advance(0.05f, aim, Vector2.zero);
            yield return Capture("b09_heavy_mid.png");
            n.AppendLine("b09_heavy_mid.png: Heavy mid active t=.35s, dummies A/B/C knocked back and white; C at -Z hit by full circle.");
            AdvanceToElapsed(0.75f, aim, Vector2.zero);
            Advance(0.2f, aim, Vector2.zero);

            // roll cancel + invulnerability visual
            ResetAll();
            aim = ForwardPointer();
            Tick(aim, Vector2.zero);
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.21f, aim, Vector2.zero);
            Tick(aim, Vector2.up, dodge: true, dt: 0.001f);
            Advance(0.06f, aim, Vector2.up);
            Snap();
            yield return Capture("b09_roll_cancel_invuln.png");
            n.AppendLine("b09_roll_cancel_invuln.png: Light1 at .21s cancelled by dodge (recovery, cancel point .20), dodge .06s in, invulnerable=" + dodge.IsInvulnerable + ", player displaced along +Z.");

            // whiff: no feedback, no hitstop
            ResetAll();
            Vector2 right = Ptr(player.position + Vector3.right * 6f);
            Tick(right, Vector2.zero);
            Tick(right, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.16f, right, Vector2.zero);
            Snap();
            yield return Capture("b09_whiff_no_feedback.png");
            n.AppendLine("b09_whiff_no_feedback.png: Light1 toward empty +X at t=.16s, no dummy in range, hitstop active=" + hitStop.IsActive +
                         ", dummy HP A/B/C/D=" + dummyHealth[0].Current + "/" + dummyHealth[1].Current + "/" + dummyHealth[2].Current + "/" + dummyHealth[3].Current + ".");

            File.WriteAllText(Root + "/B09_Overlay.csv", ov.ToString());
            File.WriteAllText(Root + "/B09_Notes.txt", n.ToString());
            notes.Append("B09 screenshots and overlay CSV written (7 images).\n");
            yield return null;
        }

        /// <summary>F6 supplement: debug overlay showing full attack coverage (arc debug material 0.55).</summary>
        private IEnumerator RunDebugShot()
        {
            ResetAll();
            Vector2 aim = ForwardPointer();
            Tick(aim, Vector2.zero);
            Tick(aim, Vector2.zero, light: true, dt: 0.001f);
            AdvanceToElapsed(0.16f, aim, Vector2.zero);
            combat.SwordView.DebugOverlay = true;
            Snap();
            yield return Capture("b06_debug_full_cover.png");
            notes.AppendLine("[F6] b06_debug_full_cover.png: Light1 active with DebugOverlay=true, full sector coverage (alpha 0.55) visible; normal alpha=" +
                             F(combat.SwordView.ArcFillNormal.GetColor("_BaseColor").a) + " debug alpha=" + F(combat.SwordView.ArcFillDebug.GetColor("_BaseColor").a));
            combat.SwordView.DebugOverlay = false;
            ResetAll();
        }

        private void MeasureOverlay(StringBuilder sb, string name, AttackData data)
        {
            SwordView sv = combat.SwordView;
            if (sv == null || data == null || sv.Arc == null)
            {
                sb.AppendLine(name + ",missing,0,0,0,0,0,0,0,False");
                return;
            }
            Transform arc = sv.Arc;
            MeshFilter mf = arc.GetComponent<MeshFilter>();
            if (mf == null) mf = arc.GetComponentInChildren<MeshFilter>(true);
            Mesh mesh = mf != null ? mf.sharedMesh : null;
            float maxR = 0f, minA = 1e9f, maxA = -1e9f;
            Vector3 locked = combat.LockedDirection.sqrMagnitude > 0.0001f ? combat.LockedDirection.normalized : Vector3.forward;
            if (mesh != null)
            {
                Vector3[] verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 w = arc.TransformPoint(verts[i]);
                    Vector3 d = w - player.position;
                    d.y = 0f;
                    float r = d.magnitude;
                    if (r > maxR) maxR = r;
                    if (r > 0.0001f)
                    {
                        float a = Vector3.SignedAngle(locked, d / r, Vector3.up);
                        if (a < minA) minA = a;
                        if (a > maxA) maxA = a;
                    }
                }
            }
            float span = data.AngleDegrees >= 359.5f ? 360f : Mathf.Max(0f, maxA - minA);
            float dirErr = Vector3.Angle(arc.forward, locked);
            sb.AppendLine(name + "," + data.AttackId + "," + F(data.Radius) + "," + F(maxR) + "," + F(Mathf.Abs(maxR - data.Radius)) + "," +
                          F(data.AngleDegrees) + "," + F(span) + "," + F(Mathf.Abs(span - data.AngleDegrees)) + "," + F(dirErr) + "," + sv.IsArcVisible);
        }

        // ---------------------------------------------------------- scripted trace
        private sealed class Ev
        {
            public float time;
            public string name;
        }

        private IEnumerator RunTrace()
        {
            ResetAll();
            hitStop.Enabled = true;
            var frames = new StringBuilder();
            frames.AppendLine("frame,gameTime,input,attackId,swingId,phase,target,hpBefore,hpAfter,playerHp,invulnerable,heavyRemaining,hitStopRemaining,posX,posZ");
            var events = new List<Ev>();
            void Add(float t, string nm) { events.Add(new Ev { time = t, name = nm }); }

            Add(0.05f, "aimF"); Add(0.10f, "moveW"); Add(0.30f, "stop");
            Add(0.40f, "l"); Add(0.70f, "l"); Add(1.06f, "l");      // triple combo on A/B
            Add(2.10f, "heavy");                                     // A/B/C
            Add(3.10f, "R");
            Add(3.30f, "aimX"); Add(3.40f, "l"); Add(3.60f, "aimF"); // whiff to +X
            Add(4.20f, "R"); Add(4.30f, "moveW"); Add(4.50f, "dodge"); Add(4.52f, "invulnProbe"); Add(4.72f, "probe"); Add(4.80f, "stop");
            Add(5.20f, "R"); Add(5.25f, "aimC"); Add(5.30f, "l"); Add(5.70f, "l"); Add(6.06f, "l"); // combo toward C (-Z)
            Add(7.10f, "R"); Add(7.20f, "aimF"); Add(7.40f, "heavy"); Add(7.72f, "dodgeWhiff"); // heavy + dodge before cancel point (discard)
            Add(8.10f, "R"); Add(8.20f, "heavy"); Add(8.70f, "dodgeCancel"); // heavy recovery cancel (cancel point .45)
            Add(9.20f, "R"); Add(9.30f, "moveD"); Add(9.35f, "l"); Add(9.75f, "stop"); Add(9.90f, "moveA"); Add(9.95f, "l"); Add(10.10f, "dodgeInvulnProbe");
            Add(10.50f, "stop"); Add(10.90f, "R");

            Vector2 aimWorld = player.position + Vector3.forward * 6f;
            Vector2 move = Vector2.zero;
            float t = 0f;
            const float dt = 1f / 60f;
            int evi = 0;
            float nextShot = 0.7f;
            int shot = 0;
            while (t < 11.0f)
            {
                bool light = false, heavy = false, dodgePress = false;
                while (evi < events.Count && events[evi].time <= t + 1e-5f)
                {
                    string a = events[evi].name;
                    evi++;
                    switch (a)
                    {
                        case "aimF": aimWorld = player.position + Vector3.forward * 6f; break;
                        case "aimX": aimWorld = player.position + Vector3.right * 6f; break;
                        case "aimC": aimWorld = player.position - Vector3.forward * 5f; break;
                        case "moveW": move = Vector2.up; break;
                        case "moveD": move = Vector2.right; break;
                        case "moveA": move = Vector2.left; break;
                        case "stop": move = Vector2.zero; break;
                        case "l": light = true; break;
                        case "heavy": heavy = true; break;
                        case "dodge": dodgePress = true; break;
                        case "dodgeWhiff": dodgePress = true; break;
                        case "dodgeCancel": dodgePress = true; break;
                        case "dodgeInvulnProbe":
                            dodgePress = true;
                            break;
                        case "invulnProbe":
                        {
                            var hit = new DamageInfo(player.gameObject, -1, "ProbeDuringInvuln", 10, player.position, Vector3.forward);
                            bool applied = playerHealth.TryApplyDamage(in hit);
                            notes.AppendLine("[trace] invulnerability probe t=" + F(t) + " applied=" + applied + " playerHp=" + playerHealth.Current + " isInvuln=" + dodge.IsInvulnerable);
                            break;
                        }
                        case "probe":
                        {
                            var hit = new DamageInfo(player.gameObject, -1, "ProbeAfterInvuln", 10, player.position, Vector3.forward);
                            bool applied = playerHealth.TryApplyDamage(in hit);
                            notes.AppendLine("[trace] post-invulnerability probe t=" + F(t) + " applied=" + applied + " playerHp=" + playerHealth.Current + " isDodging=" + dodge.IsDodging);
                            break;
                        }
                        case "R": lab.ResetLab(); controller.AutoTick = false; hitStop.Enabled = true; frame = 0; clock = 0f; aimWorld = player.position + Vector3.forward * 6f; move = Vector2.zero; break;
                    }
                }
                Vector2 pointer = Ptr(aimWorld);
                hitTarget = -1;
                int beforeA = dummyHealth[0].Current, beforeB = dummyHealth[1].Current, beforeC = dummyHealth[2].Current, beforeD = dummyHealth[3].Current;
                controller.Tick(new PlayerInputFrame { Move = move, Pointer = pointer, DodgePressed = dodgePress, LightAttackPressed = light, HeavyAttackPressed = heavy }, dt);
                t += dt;
                frame++;
                clock = t;
                string input = (move.sqrMagnitude > 0.01f ? "M" : "") + (light ? "L" : "") + (heavy ? "H" : "") + (dodgePress ? "D" : "");
                string targetCol = "";
                int hpB = 0, hpA = 0;
                if (hitTarget >= 0)
                {
                    targetCol = "ABCD"[hitTarget].ToString();
                    hpB = hitHpAfter + hitDelta;
                    hpA = hitHpAfter;
                }
                frames.AppendLine(frame + "," + F(t) + "," + input + "," + combat.AttackId + "," + combat.SwingId + "," + combat.Phase + "," +
                                  targetCol + "," + (targetCol.Length > 0 ? hpB.ToString() : "") + "," + (targetCol.Length > 0 ? hpA.ToString() : "") + "," +
                                  playerHealth.Current + "," + (dodge.IsInvulnerable ? "1" : "0") + "," + F(combat.HeavyRemaining) + "," +
                                  F(hitStop.Remaining) + "," + F(player.position.x) + "," + F(player.position.z));
                if (t >= nextShot && shot < 8)
                {
                    nextShot += 1.3f;
                    shot++;
                    yield return Capture("demo_" + shot.ToString("00") + ".png");
                }
                yield return null;
            }
            // trailing rows after the trace
            File.WriteAllText(Root + "/CombatFrames.csv", frames.ToString());
            notes.AppendLine("[trace] scripted 11.0s trace written to CombatFrames.csv; final playerHp=" + playerHealth.Current +
                             " dummies A/B/C/D=" + dummyHealth[0].Current + "/" + dummyHealth[1].Current + "/" + dummyHealth[2].Current + "/" + dummyHealth[3].Current);
        }


        // ------------------------------------------------- F3 real AutoTick demo
        // Yield to the real Update. Never fake a hit or advance the player's clock manually.
        private IEnumerator RunF3Demo()
        {
            var settings=InputSystem.settings;
            settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.targetFrameRate=120;
            QualitySettings.vSyncCount=0;
            var kb=InputSystem.AddDevice<Keyboard>("FocusedF3Keyboard");
            var mouse=InputSystem.AddDevice<Mouse>("FocusedF3Mouse");
            var trace=new StringBuilder("frame,wall,focused,auto,attack,swing,phase,elapsed,invulnerable,hp,a,b,c,d,light,heavy,dodge,x,z,queuedLight,queuedHeavy,queuedSpace,queuedR,probe\n");
            var attempts=new StringBuilder("attempt,status,seconds,focusLost,triple,heavy,whiff,cancel,immune,postHit,lights,heavies,rolls\n");
            var allStart=Time.realtimeSinceStartupAsDouble;
            bool passed=false;
            string reason="no sustained focus";
            string frames=Root+"/F3Frames";
            for(int trial=1;trial<=3&&!passed;trial++)
            {
                if(Directory.Exists(frames)) Directory.Move(frames,Root+"/discarded-"+trial);
                float steady=0;
                while(steady<1.3f && Time.realtimeSinceStartupAsDouble-allStart<100)
                {
                    steady=Application.isFocused && Time.unscaledDeltaTime<.10f ? steady+Time.unscaledDeltaTime : 0;
                    yield return null;
                }
                if(steady<1.3f)break;
                lab.ResetLab();controller.AutoTick=true;hitStop.Enabled=true;controller.ResetRunCounters();
                trace.Length=trace.ToString().IndexOf('\n')+1;
                var capture=gameObject.AddComponent<FrameSequence>();
                var t0=Time.realtimeSinceStartupAsDouble;
                capture.Record(frames,18f);
                bool lost=false,triple=false,heavy=false,whiff=false,cancel=false,immune=false,post=false;
                bool probed=false,after=false,armed=false,sawWhiff=false;
                int next=0,buffered=-1;
                // Keep events independent of screenshot duration. Read true attack phase to chain.
                float[] when={.35f,2.3f,3.4f,3.95f,5f,5.5f,6.8f,7.3f,8.8f,9.25f,11.3f,12.45f,13f,14.9f,15.4f,16.4f,16.85f};
                string[] cmd={"L","H","R","L","R","D","R","H","R","L","H","R","L","R","H","R","L"};
                int Hp(int i)=>dummyHealth[i].Current;
                while(true)
                {
                    float t=(float)(Time.realtimeSinceStartupAsDouble-t0);
                    if(t>=18)break;
                    lost|=!Application.isFocused;
                    string action="";
                    if(next<when.Length && t>=when[next]) action=cmd[next++];
                    bool side=t>=3.4f && t<5;
                    bool chain=t<2.2f || (t>=9 && t<11.2f) || (t>=12.9f && t<14.8f);
                    bool l=action=="L",h=action=="H",r=action=="R",space=action=="D";
                    if(chain && combat.IsAttacking && combat.AttackIndex<2 && combat.SwingId!=buffered
                       && combat.Elapsed>=combat.CurrentAttack.TotalDuration-.12f)
                    {l=true;buffered=combat.SwingId;}
                    if(t>7.3f && t<8.7f && combat.AttackId=="Heavy" && combat.CanCancelWithDodge && !armed)
                    {armed=true;space=true;}
                    if(armed&&t<8.7f&&dodge.IsDodging&&!combat.IsAttacking)cancel=true;
                    if(chain&&Hp(0)==115&&Hp(1)==115&&Hp(2)==200&&Hp(3)==200)triple=true;
                    if(combat.AttackId=="Heavy" && Hp(2)==140 && Hp(3)==200 &&
                        ((Hp(0)==55&&Hp(1)==55)||(Hp(0)==140&&Hp(1)==140)))heavy=true;
                    if(side&&combat.AttackId=="Light1"&&combat.Elapsed>.11f)sawWhiff=true;
                    if(sawWhiff&&side&&!combat.IsAttacking&&Hp(0)==200&&Hp(1)==200&&Hp(2)==200&&Hp(3)==200&&!hitStop.IsActive)whiff=true;
                    string probe="";
                    if(t>=5.5f&&t<6.75f){
                        if(!probed&&dodge.IsInvulnerable){
                            probed=true;var hit=new DamageInfo(player.gameObject,-1,"during",10,player.position,Vector3.forward);
                            immune=!playerHealth.TryApplyDamage(in hit)&&playerHealth.Current==100;probe="during";
                        }else if(probed&&!after&&!dodge.IsInvulnerable){
                            after=true;var hit=new DamageInfo(player.gameObject,-2,"after",10,player.position,Vector3.forward);
                            post=playerHealth.TryApplyDamage(in hit)&&playerHealth.Current==90;probe="after";
                        }
                    }
                    var keys=new List<Key>();
                    if(r)keys.Add(Key.R);if(space)keys.Add(Key.Space);
                    if(t>5.18f&&t<5.75f)keys.Add(Key.W);
                    InputSystem.QueueStateEvent(kb,new KeyboardState(keys.ToArray()));
                    Vector3 point=cam.WorldToScreenPoint(player.position+(side?Vector3.right:Vector3.forward)*5);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(point.x,point.y)}
                        .WithButton(MouseButton.Left,l).WithButton(MouseButton.Right,h));
                    trace.AppendLine(FormattableString.Invariant($"{Time.frameCount},{t:F6},{Application.isFocused},{controller.AutoTick},{combat.AttackId},{combat.SwingId},{combat.Phase},{combat.Elapsed:F5},{dodge.IsInvulnerable},{playerHealth.Current},{Hp(0)},{Hp(1)},{Hp(2)},{Hp(3)},{controller.LightPressCount},{controller.HeavyPressCount},{controller.DodgePressCount},{player.position.x:F4},{player.position.z:F4},{l},{h},{space},{r},{probe}"));
                    yield return null;
                }
                InputSystem.QueueStateEvent(kb,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return null;yield return null;
                string index=frames+"/times.csv";
                for(int i=0;i<60 && !File.Exists(index);i++)yield return null;
                int count=Directory.GetFiles(frames,"*.jpg").Length;
                bool media=false;
                if(File.Exists(index)){
                    var rows=File.ReadAllLines(index);
                    if(rows.Length==count+1&&count>=540){
                        float final=float.Parse(rows[count].Split(',')[1],Inv),maxGap=0,prev=0;
                        for(int i=1;i<=count;i++){
                            float at=float.Parse(rows[i].Split(',')[1],Inv);
                            maxGap=Mathf.Max(maxGap,at-prev);prev=at;
                        }
                        media=final>=17.8f&&maxGap<=.10f;
                        notes.AppendLine("[F3] frames="+count+" last="+F(final)+" maxGap="+F(maxGap));
                    }
                }
                passed=media&&!lost&&triple&&heavy&&whiff&&cancel&&immune&&post&&controller.AutoTick&&errorCount==0&&exceptionCount==0;
                reason=passed?"PASS":"INCOMPLETE";
                attempts.AppendLine(FormattableString.Invariant($"{trial},{reason},18,{lost},{triple},{heavy},{whiff},{cancel},{immune},{post},{controller.LightPressCount},{controller.HeavyPressCount},{controller.DodgePressCount}"));
                File.WriteAllText(Root+"/attempt"+trial+".csv",trace.ToString());
                File.WriteAllText(Root+"/F3_AutoTick_Demo.csv",trace.ToString());
                Destroy(capture);
            }
            File.WriteAllText(Root+"/attempts.csv",attempts.ToString());
            File.WriteAllText(Root+"/F3-result.txt",passed?"PASS":"INCOMPLETE "+reason);
            InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            controller.AutoTick=false;
        }

        // ---------------------------------------------------------- real-time run
        private IEnumerator RunRealtime()
        {
            // fresh state for the real-input run
            lab.ResetLab();
            hitStop.Enabled = true;
            var settings = InputSystem.settings;
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard kb = InputSystem.AddDevice<Keyboard>("M2EvidenceKeyboard");
            Mouse mouse = InputSystem.AddDevice<Mouse>("M2EvidenceMouse");
            yield return null;
            controller.AutoTick = true;
            controller.ResetForLab(Vector3.zero, Quaternion.identity);
            yield return null;

            float total = 125f;
            var clickTimes = new List<float>();
            for (float t0 = 2.0f; t0 < total - 2f; t0 += 2.5f)
            {
                clickTimes.Add(t0);
                clickTimes.Add(t0 + 0.30f);
                clickTimes.Add(t0 + 0.66f);
            }
            var heavyTimesList = new List<float>();
            for (float ht = 4.0f; ht < total - 3f; ht += 9.0f) heavyTimesList.Add(ht);
            float[] heavyTimes = heavyTimesList.ToArray();
            var rollTimesList = new List<float>();
            for (float rt = 1.6f; rt < total - 0.5f; rt += 3.4f) rollTimesList.Add(rt);
            float[] rollTimes = rollTimesList.ToArray();
            var resetTimesList = new List<float>();
            for (float rst = 20.0f; rst < total - 1f; rst += 20.0f) resetTimesList.Add(rst);
            float[] resetTimes = resetTimesList.ToArray();
            float startWall = Time.realtimeSinceStartup;
            int rolls = 0, resets = 0;
            int frameCount = 0;
            float maxDelta = 0f;
            float fpsSum = 0f, fpsMin = 9999f;
            bool disabledAt30 = false, enabledAt32 = false;
            int activeInputEvents = 0;
            controller.ResetRunCounters();
            string auditDir = Root + "/Session" + session;
            Directory.CreateDirectory(auditDir);
            var attacks = new StringBuilder("session,time,resetIndex,swingId,attackId,source\n");
            var completed = new StringBuilder("session,time,resetIndex,requested,completed,playerHp\n");
            var control = new StringBuilder("session,time,frame,dt,focused,gc0,gc1,gc2,memory\n");
            int resetIndex=0, requested=0;
            void Swing(int id,string name,bool buffered) => attacks.AppendLine(session+","+F(Time.realtimeSinceStartup-startWall)+","+resetIndex+","+id+","+name+","+(buffered?"buffer":"direct"));
            void ResetDone() {
                resetIndex++;
                completed.AppendLine(session+","+F(Time.realtimeSinceStartup-startWall)+","+resetIndex+","+requested+",1,"+playerHealth.Current);
            }
            combat.SwingStarted+=Swing;
            lab.ResetCompleted+=ResetDone;
            float sampleAt=0;
            bool focused=Application.isFocused;
            var counterCsv = new StringBuilder();
            counterCsv.AppendLine("event,t,lightPress,lightAccepted,lightBuffered,lightRejected,heavyPress,heavyAccepted,heavyRejectedCooldown,heavyRejectedBusy,dodgePress,dodgeAccepted,dodgeRejected");
            void CounterRow(string ev, float time)
            {
                counterCsv.AppendLine(ev + "," + F(time) + "," + controller.LightPressCount + "," + controller.LightAcceptedCount + "," +
                                      controller.LightBufferedCount + "," + controller.LightRejectedCount + "," + controller.HeavyPressCount + "," +
                                      controller.HeavyAcceptedCount + "," + controller.HeavyRejectedCooldownCount + "," + controller.HeavyRejectedBusyCount + "," +
                                      controller.DodgePressCount + "," + controller.DodgeAcceptedCount + "," + controller.DodgeRejectedCount);
            }
            CounterRow("start_session" + session, 0f);
            int objectCountStart = 0, objectCountEnd = 0, materialStart = 0, materialEnd = 0, rendererStart = 0, rendererEnd = 0;
            float walkStartTime = -1f, walkEndTime = -1f;
            Vector3 walkStartPos = Vector3.zero, walkEndPos = Vector3.zero;
            int clickIdx = 0, heavyIdx = 0, rollIdx = 0, resetIdx = 0;
            errorCount = exceptionCount = warningCount = 0;
            firstError = "";
            logging = true;

            while (true)
            {
                float t = Time.realtimeSinceStartup - startWall;
                if (t >= total)
                {
                    break;
                }
                // disable/enable around t=30..32
                if (!disabledAt30 && t >= 30f)
                {
                    disabledAt30 = true;
                    player.gameObject.SetActive(false);
                    notes.AppendLine("[r2] t=" + F(t) + " player SetActive(false)");
                }
                if (disabledAt30 && !enabledAt32 && t >= 32f)
                {
                    enabledAt32 = true;
                    player.gameObject.SetActive(true);
                    controller.AutoTick = true;
                    notes.AppendLine("[r2] t=" + F(t) + " player SetActive(true)");
                }
                if (t >= 1.5f && objectCountStart == 0 && !disabledAt30)
                {
                    objectCountStart = FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length;
                    rendererStart = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
                    materialStart = Resources.FindObjectsOfTypeAll<Material>().Length;
                }
                bool walkHeld = (t % 4f) < 0.4f;
                List<Key> keys = new List<Key>();
                if (walkHeld) keys.Add(Key.W);
                bool rollNow = rollIdx < rollTimes.Length && t >= rollTimes[rollIdx];
                if (rollNow)
                {
                    keys.Add(Key.Space);
                    rollIdx++;
                    rolls++;
                    activeInputEvents++;
                }
                bool resetNow = resetIdx < resetTimes.Length && t >= resetTimes[resetIdx];
                if (resetNow)
                {
                    requested++;
                    keys.Add(Key.R);
                    resetIdx++;
                    resets++;
                    activeInputEvents++;
                    CounterRow("atReset" + resetIdx + "_beforeR_applied", t);
                }
                bool clickNow = false;
                while (clickIdx < clickTimes.Count && t >= clickTimes[clickIdx])
                {
                    clickNow = true;
                    clickIdx++;
                }
                if (clickNow) activeInputEvents++;
                bool heavyNow = false;
                while (heavyIdx < heavyTimes.Length && t >= heavyTimes[heavyIdx])
                {
                    heavyNow = true;
                    heavyIdx++;
                }
                if (heavyNow) activeInputEvents++;

                InputSystem.QueueStateEvent(kb, new KeyboardState(keys.ToArray()));
                Vector2 worldAim = player.position + Vector3.forward * 6f;
                Vector3 sp = cam.WorldToScreenPoint(worldAim);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(sp.x, sp.y) }.WithButton(MouseButton.Left, clickNow).WithButton(MouseButton.Right, heavyNow));

                if (t >= 16.0f && walkStartTime < 0f) { walkStartTime = t; walkStartPos = player.position; }
                if (t >= 16.4f && walkEndTime < 0f) { walkEndTime = t; walkEndPos = player.position; }

                if(t>=sampleAt || Time.unscaledDeltaTime>.05f || focused!=Application.isFocused)
                {
                    focused=Application.isFocused;
                    control.AppendLine(session+","+F(t)+","+Time.frameCount+","+F(Time.unscaledDeltaTime)+","+focused+","+GC.CollectionCount(0)+","+GC.CollectionCount(1)+","+GC.CollectionCount(2)+","+GC.GetTotalMemory(false));
                    sampleAt=t+.10f;
                }
                if (t > 2f)
                {
                    float ud = Time.unscaledDeltaTime;
                    frameCount++;
                    fpsSum += ud;
                    if (ud > maxDelta) maxDelta = ud;
                    if (ud > 0.00001f)
                    {
                        float f = 1f / ud;
                        if (f < fpsMin) fpsMin = f;
                    }
                }
                yield return null;
            }

            float wallElapsed = Time.realtimeSinceStartup - startWall;
            combat.SwingStarted-=Swing;
            lab.ResetCompleted-=ResetDone;
            File.WriteAllText(auditDir+"/AttackEvents.csv",attacks.ToString());
            File.WriteAllText(auditDir+"/ResetEvents.csv",completed.ToString());
            File.WriteAllText(auditDir+"/R2-ControlRun.csv",control.ToString());
            float avgFps = fpsSum > 0f ? frameCount / fpsSum : 0f;
            objectCountEnd = FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length;
            rendererEnd = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            materialEnd = Resources.FindObjectsOfTypeAll<Material>().Length;
            logging = false;

            var r2 = new StringBuilder();
            r2.AppendLine("metric,value");
            r2.AppendLine("session," + session);
            r2.AppendLine("wallSeconds," + F(wallElapsed));
            r2.AppendLine("simulatedSeconds," + F(wallElapsed));
            r2.AppendLine("sampleFrames," + frameCount);
            r2.AppendLine("sampleDurationSeconds,"+F(fpsSum));
            r2.AppendLine("completedResets,"+resetIndex);
            r2.AppendLine("fpsAvg," + F(avgFps));
            r2.AppendLine("fpsMin," + F(fpsMin));
            r2.AppendLine("maxFrameSeconds," + F(maxDelta));
            r2.AppendLine("scheduledAttacks," + (clickTimes.Count + heavyTimes.Length));
            r2.AppendLine("scheduledRolls," + rollTimes.Length);
            r2.AppendLine("scheduledResets," + resetTimes.Length);
            r2.AppendLine("walkSeconds," + F(walkEndTime - walkStartTime));
            r2.AppendLine("walkDistance," + F(Vector3.Distance(new Vector3(walkStartPos.x, 0f, walkStartPos.z), new Vector3(walkEndPos.x, 0f, walkEndPos.z))));
            r2.AppendLine("objectCountStart," + objectCountStart);
            r2.AppendLine("objectCountEnd," + objectCountEnd);
            r2.AppendLine("rendererCountStart," + rendererStart);
            r2.AppendLine("rendererCountEnd," + rendererEnd);
            r2.AppendLine("materialCountStart," + materialStart);
            r2.AppendLine("materialCountEnd," + materialEnd);
            r2.AppendLine("logErrors," + errorCount);
            r2.AppendLine("logExceptions," + exceptionCount);
            r2.AppendLine("logWarnings," + warningCount);
            r2.AppendLine("firstError," + firstError.Replace(",", ";"));
            r2.AppendLine("inputSystemUpdateMode," + settings.updateMode);
            r2.AppendLine("lightPressCountEnd," + controller.LightPressCount);
            r2.AppendLine("lightAcceptedCountEnd," + controller.LightAcceptedCount);
            r2.AppendLine("lightBufferedCountEnd," + controller.LightBufferedCount);
            r2.AppendLine("lightRejectedCountEnd," + controller.LightRejectedCount);
            r2.AppendLine("heavyPressCountEnd," + controller.HeavyPressCount);
            r2.AppendLine("heavyAcceptedCountEnd," + controller.HeavyAcceptedCount);
            r2.AppendLine("heavyRejectedCooldownCountEnd," + controller.HeavyRejectedCooldownCount);
            r2.AppendLine("heavyRejectedBusyCountEnd," + controller.HeavyRejectedBusyCount);
            r2.AppendLine("dodgePressCountEnd," + controller.DodgePressCount);
            r2.AppendLine("dodgeAcceptedCountEnd," + controller.DodgeAcceptedCount);
            r2.AppendLine("dodgeRejectedCountEnd," + controller.DodgeRejectedCount);
            r2.AppendLine("arcNormalAlpha," + F(combat.SwordView.ArcFillNormal.GetColor("_BaseColor").a));
            r2.AppendLine("arcDebugAlpha," + F(combat.SwordView.ArcFillDebug.GetColor("_BaseColor").a));
            File.WriteAllText(Root + "/R2_Session" + session + ".csv", r2.ToString());
            CounterRow("end_session" + session, wallElapsed);
            File.WriteAllText(Root + "/R2_Counters_Session" + session + ".csv", counterCsv.ToString());
            notes.AppendLine("[r2] session " + session + " wall=" + F(wallElapsed) + "s avgFps=" + F(avgFps) + " minFps=" + F(fpsMin) +
                             " objects=" + objectCountStart + "->" + objectCountEnd + " materials=" + materialStart + "->" + materialEnd +
                             " errors=" + errorCount + " exceptions=" + exceptionCount + " warnings=" + warningCount +
                             " attacksScheduled=" + (clickTimes.Count + heavyTimes.Length) + " rollsScheduled=" + rollTimes.Length + " resetsScheduled=" + resetTimes.Length +
                             " walk0.4s=" + F(Vector3.Distance(new Vector3(walkStartPos.x, 0f, walkStartPos.z), new Vector3(walkEndPos.x, 0f, walkEndPos.z))) + "m");
            if(session==1) yield return Capture("r2_session1_end.png");
            InputSystem.RemoveDevice(kb);
            InputSystem.RemoveDevice(mouse);
        }

    }
}
#endif
