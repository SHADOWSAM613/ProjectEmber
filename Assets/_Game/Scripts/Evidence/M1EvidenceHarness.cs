#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ember.Evidence
{
    /// <summary>
    /// Editor Play Mode visual evidence capture. Only runs when a request flag file exists.
    /// Drives the real scene through PlayerController.Tick (AutoTick disabled), captures Game View PNGs via
    /// ScreenCapture and measures frame-rate limits with real Time.deltaTime stepping.
    /// </summary>
    public sealed class M1EvidenceHarness : MonoBehaviour
    {
        public static string Root => RunPaths.Root + "/M1";
        private static readonly string ImgDir = Root + "/screens";
        private static readonly string RequestPath = Root + "/logs/evidence.request";
        private static readonly string DonePath = Root + "/logs/evidence.done";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!File.Exists(RequestPath) || File.Exists(DonePath))
            {
                return;
            }
            var go = new GameObject("M1EvidenceHarness");
            DontDestroyOnLoad(go);
            go.AddComponent<M1EvidenceHarness>();
        }

        private PlayerController controller;
        private PlayerMotor motor;
        private PlayerDodge dodge;
        private Camera cam;
        private CameraFollow follow;
        private CharacterController cc;
        private Transform player;

        private static string F(float v)
        {
            return v.ToString("0.######", Inv);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(ImgDir);
            controller = FindFirstObjectByType<PlayerController>();
            motor = FindFirstObjectByType<PlayerMotor>();
            dodge = FindFirstObjectByType<PlayerDodge>();
            cam = Camera.main;
            follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (controller == null || motor == null || dodge == null || cam == null || follow == null)
            {
                File.WriteAllText(DonePath, "harness: scene references missing");
                yield break;
            }
            player = controller.transform;
            cc = player.GetComponent<CharacterController>();
            controller.AutoTick = false;
            yield return null;

            var notes = new StringBuilder();
            notes.AppendLine("M1 visual evidence (Editor Play Mode, Game View capture)");
            notes.AppendLine("screen=" + Screen.width + "x" + Screen.height + " isBatchMode=" + Application.isBatchMode);
            notes.AppendLine("capturedAt=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv));

            // ---- 01 spawn panorama -------------------------------------------------
            ResetAt(Vector3.zero);
            Face(Vector3.forward);
            yield return new WaitForEndOfFrame();
            yield return Capture("01_spawn.png");
            notes.AppendLine("01_spawn.png: spawn (0,0,0), facing +Z, no input, t=0.00s, pos=" + FlatPos());

            // ---- 02 move left while aiming right -----------------------------------
            ResetAt(new Vector3(6f, 0f, 0f));
            Vector2 rightPointer = Ptr(player.position + Vector3.right * 6f);
            controller.Tick(Vector2.zero, rightPointer, false, 1f / 60f);
            for (int i = 0; i < 36; i++)
            {
                controller.Tick(new Vector2(-1f, 0f), rightPointer, false, 1f / 60f);
            }
            follow.SnapToTarget();
            yield return new WaitForEndOfFrame();
            yield return Capture("02_move_aim_opposite.png");
            notes.AppendLine("02_move_aim_opposite.png: hold A (move -X) 0.60s while pointer stays right (+X), t=0.60s, pos=" + FlatPos() +
                             ", facing=(" + F(controller.Facing.x) + "," + F(controller.Facing.z) + ")");

            // ---- 03 mid dodge -------------------------------------------------------
            ResetAt(Vector3.zero);
            Face(Vector3.forward);
            controller.Tick(new Vector2(0f, 1f), Ptr(player.position + Vector3.forward * 6f), true, 1f / 60f);
            for (int i = 0; i < 6; i++)
            {
                controller.Tick(Vector2.zero, Ptr(player.position + Vector3.left * 6f), false, 1f / 60f);
            }
            follow.SnapToTarget();
            yield return new WaitForEndOfFrame();
            yield return Capture("03_dodge_mid.png");
            notes.AppendLine("03_dodge_mid.png: W+Space dodge started, 7 fixed ticks (0.117s) in, mouse pointed left (ignored), t=0.117s, pos=" + FlatPos() +
                             ", IsDodging=" + dodge.IsDodging + ", IsInvulnerable=" + dodge.IsInvulnerable +
                             ", dir=(" + F(dodge.Direction.x) + "," + F(dodge.Direction.z) + ")");

            // ---- 04 pillar block ----------------------------------------------------
            ResetAt(new Vector3(5f, 0f, 0f));
            Face(Vector3.forward);
            Vector2 upPointer = Ptr(player.position + Vector3.forward * 6f);
            for (int i = 0; i < 60; i++)
            {
                controller.Tick(new Vector2(0f, 1f), upPointer, false, 1f / 60f);
            }
            follow.SnapToTarget();
            yield return new WaitForEndOfFrame();
            yield return Capture("04_pillar_blocked.png");
            notes.AppendLine("04_pillar_blocked.png: start (5,0,0), hold W toward Pillar_A (x 4..6, z 2..4) for 1.00s, t=1.00s, pos=" + FlatPos() +
                             " (expected z<=1.71), facing=+Z");

            // ---- 05 continuous 15 s demo -------------------------------------------
            yield return RunDemo(notes);

            // ---- 06 frame-rate limit measurement -----------------------------------
            yield return RunFpsLimits(notes);

            File.WriteAllText(Path.Combine(ImgDir, "screens_notes.txt"), notes.ToString());
            File.WriteAllText(DonePath, "ok");
            try
            {
                if (File.Exists(RequestPath))
                {
                    File.Delete(RequestPath);
                }
            }
            catch (Exception)
            {
                // ignore
            }
            yield return null;
            UnityEditor.EditorApplication.Exit(0);
        }

        private string FlatPos()
        {
            return "(" + F(player.position.x) + "," + F(player.position.z) + ")";
        }

        private Vector2 Ptr(Vector3 world)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, sp.y);
        }

        private void ResetAt(Vector3 position)
        {
            cc.enabled = false;
            player.position = position;
            Physics.SyncTransforms();
            cc.enabled = true;
            dodge.enabled = false;
            dodge.enabled = true;
            follow.SnapToTarget();
        }

        private void Face(Vector3 dir)
        {
            controller.Tick(Vector2.zero, Ptr(player.position + dir.normalized * 6f), false, 1f / 60f);
        }

        private IEnumerator Capture(string fileName)
        {
            string path = Path.Combine(ImgDir, fileName);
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

        private IEnumerator RunDemo(StringBuilder notes)
        {
            ResetAt(Vector3.zero);
            Face(Vector3.forward);
            follow.SnapToTarget();

            float dt = 1f / 60f;
            float total = 15f;
            float nextCapture = 0f;
            float nextDodgeAt = 1.5f;
            float nextDirAt = 2f;
            int frame = 0;
            Vector2[] dirs = { new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(-1f, 0f) };
            int dirIndex = 0;
            var traj = new StringBuilder();
            traj.AppendLine("frame,t,dt,moveX,moveZ,aimX,aimZ,dodgePressed,posX,posY,posZ,facingX,facingZ,isDodging,isInvulnerable,cooldownRemaining");
            float t = 0f;
            while (t < total)
            {
                Vector2 move = dirs[dirIndex];
                if (t >= nextDirAt)
                {
                    nextDirAt += 2f;
                    dirIndex = (dirIndex + 1) % dirs.Length;
                    move = dirs[dirIndex];
                }
                bool press = false;
                if (t >= nextDodgeAt)
                {
                    nextDodgeAt += 2.25f;
                    press = true;
                }
                // Aim direction rotates slowly and is independent of movement.
                float ang = t * 1.1f;
                Vector3 aimDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector2 pointer = Ptr(player.position + aimDir * 6f);
                controller.Tick(move, pointer, press, dt);
                t += dt;
                frame++;
                traj.AppendLine(frame + "," + F(t) + "," + F(dt) + "," + F(move.x) + "," + F(move.y) + "," +
                                F(aimDir.x) + "," + F(aimDir.z) + "," + (press ? "1" : "0") + "," +
                                F(player.position.x) + "," + F(player.position.y) + "," + F(player.position.z) + "," +
                                F(controller.Facing.x) + "," + F(controller.Facing.z) + "," +
                                (dodge.IsDodging ? "1" : "0") + "," + (dodge.IsInvulnerable ? "1" : "0") + "," +
                                F(dodge.CooldownRemaining));
                if (t >= nextCapture)
                {
                    string name = "demo_" + (Mathf.RoundToInt(nextCapture * 2f) + 1).ToString("000") + ".png";
                    nextCapture += 0.5f;
                    ScreenCapture.CaptureScreenshot(Path.Combine(ImgDir, name));
                }
                yield return null;
            }
            // Let pending captures finish.
            yield return null;
            yield return null;
            yield return null;
            File.WriteAllText(Path.Combine(Root, "DemoTrajectory.csv"), traj.ToString());
            notes.AppendLine("demo_001..030.png: 15.0 s scripted continuous run, 1 fixed 1/60s tick per Editor frame, frame captured every 0.5s; " +
                             "move cycles W,D,S,A every 2s; Space pressed every 2.25s from t=1.5s; aim rotates 1.1 rad/s; trajectory in DemoTrajectory.csv; " +
                             "sim ticks=" + frame + ", GameView screen=" + Screen.width + "x" + Screen.height);
        }

        private IEnumerator RunFpsLimits(StringBuilder notes)
        {
            int oldVSync = QualitySettings.vSyncCount;
            int oldTarget = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            var sb = new StringBuilder();
            sb.AppendLine("targetFps,vSyncCount,measuredFps,frames,elapsedSeconds,holdSeconds,displacementM,speedMps,note");
            foreach (int target in new[] { 30, 60, 120 })
            {
                Application.targetFrameRate = target;
                ResetAt(Vector3.zero);
                Face(Vector3.forward);
                Vector2 pointer = Ptr(player.position + Vector3.forward * 6f);
                // let the limiter settle
                for (int i = 0; i < 10; i++)
                {
                    controller.Tick(Vector2.zero, pointer, false, 1f / 60f);
                    yield return null;
                }
                Vector3 start = player.position;
                int frames = 0;
                float elapsed = 0f;
                float wallStart = Time.realtimeSinceStartup;
                while (elapsed < 2.0f)
                {
                    float d = Time.deltaTime;
                    controller.Tick(new Vector2(0f, 1f), pointer, false, d);
                    elapsed += d;
                    frames++;
                    yield return null;
                }
                float wallElapsed = Time.realtimeSinceStartup - wallStart;
                float displacement = Vector3.Distance(new Vector3(start.x, 0f, start.z), new Vector3(player.position.x, 0f, player.position.z));
                float measuredFps = wallElapsed > 0f ? frames / wallElapsed : 0f;
                sb.AppendLine(target + "," + QualitySettings.vSyncCount + "," + F(measuredFps) + "," + frames + "," +
                              F(wallElapsed) + "," + F(elapsed) + "," + F(displacement) + "," +
                              F(wallElapsed > 0f ? displacement / wallElapsed : 0f) +
                              ",AutoTick=false; one Tick per frame with Time.deltaTime; hold W (move +Z) until simulated 2.0s");
                notes.AppendLine("fps target=" + target + ": frames=" + frames + " wallSeconds=" + F(wallElapsed) +
                                 " measuredFps=" + F(measuredFps) + " holdSeconds=" + F(elapsed) +
                                 " displacement=" + F(displacement) + "m");
            }
            Application.targetFrameRate = oldTarget;
            QualitySettings.vSyncCount = oldVSync;
            File.WriteAllText(Path.Combine(Root, "FpsLimits.csv"), sb.ToString());
            notes.AppendLine("FpsLimits.csv written; restored vSync=" + QualitySettings.vSyncCount + " targetFrameRate=" + Application.targetFrameRate);
            yield return null;
        }
    }
}
#endif
