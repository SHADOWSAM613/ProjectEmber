using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Ember.Tests
{
    /// <summary>
    /// PlayMode acceptance tests for M1 (A01-A09). Loads the real CombatTest scene.
    /// Writes raw CSV/log evidence to E:/EmberEvidence/M1-20261218.
    /// </summary>
    public class CombatTestTests
    {
        private const string SceneName = "CombatTest";
        private static string EvidenceDir => Ember.RunPaths.Root + "/M1";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Vector2 InvalidPointer = new Vector2(-1f, -1f);

        private Keyboard keyboard;
        private Mouse mouse;
        private PlayerController controller;
        private PlayerMotor motor;
        private PlayerDodge dodge;
        private Camera cam;
        private CameraFollow follow;
        private Transform player;
        private CharacterController characterController;

        private int errorLogCount;
        private string firstError;
        private bool recordingLogs;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            Directory.CreateDirectory(EvidenceDir);
            foreach (string name in new[] { "Movement.csv", "Dodge.csv", "Camera.csv", "Aim.csv", "A09_RunLog.txt", "FpsLimits.csv", "A07_Contacts.csv" })
            {
                string path = Path.Combine(EvidenceDir, name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorLogCount++;
                if (firstError == null)
                {
                    firstError = type + ": " + condition + "\n" + stackTrace;
                }
            }
        }

        private void BindScene()
        {
            controller = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            dodge = UnityEngine.Object.FindFirstObjectByType<PlayerDodge>();
            cam = Camera.main;
            follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            Assert.IsNotNull(controller, "PlayerController not found in CombatTest scene.");
            Assert.IsNotNull(motor, "PlayerMotor not found in CombatTest scene.");
            Assert.IsNotNull(dodge, "PlayerDodge not found in CombatTest scene.");
            Assert.IsNotNull(cam, "Main Camera not found in CombatTest scene.");
            Assert.IsNotNull(follow, "CameraFollow not found on Main Camera.");
            player = controller.transform;
            characterController = player.GetComponent<CharacterController>();
            Assert.IsNotNull(characterController, "CharacterController missing on Player.");
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Directory.CreateDirectory(EvidenceDir);
            errorLogCount = 0;
            firstError = null;
            recordingLogs = true;
            Application.logMessageReceived += OnLog;
            Time.timeScale = 1f;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            // Batchmode has no focused Game View; route all devices to the player regardless of editor focus.
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("EmberTestKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("EmberTestMouse");
            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            BindScene();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (recordingLogs)
            {
                Application.logMessageReceived -= OnLog;
                recordingLogs = false;
            }
            Time.timeScale = 1f;
            if (keyboard != null && InputSystem.devices.Contains(keyboard))
            {
                InputSystem.RemoveDevice(keyboard);
            }
            if (mouse != null && InputSystem.devices.Contains(mouse))
            {
                InputSystem.RemoveDevice(mouse);
            }
            yield return null;
        }

        // ------------------------------------------------------------------ helpers

        private void AppendRow(string fileName, string header, string row)
        {
            string path = Path.Combine(EvidenceDir, fileName);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, header + "\n");
            }
            File.AppendAllText(path, row + "\n");
        }

        private static string F(double value)
        {
            return value.ToString("0.######", Inv);
        }

        private static Vector3 Flat(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        private static float FlatAngle(Vector3 a, Vector3 b)
        {
            Vector3 fa = Flat(a);
            Vector3 fb = Flat(b);
            if (fa.sqrMagnitude < 1e-10f || fb.sqrMagnitude < 1e-10f)
            {
                return 0f;
            }
            return Vector3.Angle(fa, fb);
        }

        private void Teleport(Vector3 position)
        {
            bool previousAuto = controller.AutoTick;
            controller.AutoTick = false;
            characterController.enabled = false;
            player.position = position;
            Physics.SyncTransforms();
            characterController.enabled = true;
            controller.AutoTick = previousAuto;
        }

        private void ResetDodge()
        {
            dodge.enabled = false;
            dodge.enabled = true;
        }

        private void SetKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        private void SetMouse(Vector2 position)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        }

        private IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private IEnumerator AimAt(Vector3 worldTarget, float settle = 0.15f)
        {
            Vector2 screenPoint = cam.WorldToScreenPoint(worldTarget);
            SetMouse(screenPoint);
            yield return Wait(settle);
        }

        private Vector2 ScreenPointOf(Vector3 worldTarget)
        {
            return cam.WorldToScreenPoint(worldTarget);
        }

        private void WriteMovementRow(string testCase, string driver, string dt, string fps, Vector3 start, Vector3 end,
            float duration, float expectedDistance, float directionErrorDeg)
        {
            float distance = Vector3.Distance(Flat(start), Flat(end));
            float error = distance - expectedDistance;
            AppendRow("Movement.csv",
                "case,driver,dt,fps,startX,startZ,endX,endZ,durationS,distanceM,expectedM,errorM,directionErrorDeg",
                string.Join(",", new[]
                {
                    testCase, driver, dt, fps,
                    F(start.x), F(start.z), F(end.x), F(end.z),
                    F(duration), F(distance), F(expectedDistance), F(error), F(directionErrorDeg)
                }));
        }

        // ------------------------------------------------------------------ A01

        [UnityTest]
        public IEnumerator A01_SceneLoads_WithExpectedTopology_AndUrp()
        {
            Assert.IsTrue(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
                "URP is not the active render pipeline.");
            Debug.Log("[A01] Screen=" + Screen.width + "x" + Screen.height + " isBatchMode=" + Application.isBatchMode +
                      " pipeline=" + GraphicsSettings.currentRenderPipeline.GetType().Name +
                      " inputUpdate=" + InputSystem.settings.updateMode);

            Assert.AreEqual("CombatTest", SceneManager.GetActiveScene().name);
            Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            PlayerController[] controllers = UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            PlayerMotor[] motors = UnityEngine.Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None);
            PlayerDodge[] dodges = UnityEngine.Object.FindObjectsByType<PlayerDodge>(FindObjectsSortMode.None);
            Assert.AreEqual(1, cameras.Length, "Camera count");
            Assert.AreEqual(1, listeners.Length, "AudioListener count");
            Assert.AreEqual(1, controllers.Length, "PlayerController count");
            Assert.AreEqual(1, motors.Length, "PlayerMotor count");
            Assert.AreEqual(1, dodges.Length, "PlayerDodge count");

            Assert.IsNotNull(controller.Motor, "PlayerController.motor");
            Assert.IsNotNull(controller.Dodge, "PlayerController.dodge");
            FieldInfo actionsField = typeof(PlayerController).GetField("actions", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(actionsField, "PlayerController.actions field");
            Assert.IsNotNull(actionsField.GetValue(controller), "GameInput asset reference");
            Assert.IsNotNull(controller.Facing, "Facing");
            Assert.IsTrue(controller.AutoTick, "AutoTick default");
            Assert.IsTrue(follow.HasTarget, "CameraFollow.target");

            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                Component[] components = t.GetComponents<Component>();
                Assert.IsFalse(components.Any(c => c == null), "Missing script on " + t.name);
                Renderer renderer = t.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Assert.IsNotNull(renderer.sharedMaterial, "Null material on " + t.name);
                    Assert.IsTrue(renderer.sharedMaterial.shader != null &&
                                  renderer.sharedMaterial.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal),
                        "Non-URP material on " + t.name + ": " + (renderer.sharedMaterial.shader != null ? renderer.sharedMaterial.shader.name : "<null>"));
                }
            }

            Assert.IsFalse(Physics.GetIgnoreLayerCollision(0, 0), "Player/environment layer collision must be enabled.");
            Assert.IsNotNull(GameObject.Find("Arena/Floor"), "Floor");
            Assert.IsNotNull(GameObject.Find("Arena/North"), "North wall");
            Assert.IsNotNull(GameObject.Find("Arena/South"), "South wall");
            Assert.IsNotNull(GameObject.Find("Arena/East"), "East wall");
            Assert.IsNotNull(GameObject.Find("Arena/West"), "West wall");
            Assert.IsNotNull(GameObject.Find("Arena/Pillars/Pillar_A"), "Pillar_A");
            Assert.IsNotNull(GameObject.Find("Arena/Pillars/Pillar_B"), "Pillar_B");
            Assert.IsNotNull(GameObject.Find("Directional Light"), "Directional Light");
            yield return null;
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A02

        [UnityTest]
        public IEnumerator A02_RealInput_EightDirections_MatchSixMetersPerSecond()
        {
            var cases = new (string name, Key[] keys, Vector3 expected)[]
            {
                ("A02_W", new[] { Key.W }, new Vector3(0f, 0f, 1f)),
                ("A02_WD", new[] { Key.W, Key.D }, new Vector3(1f, 0f, 1f).normalized),
                ("A02_D", new[] { Key.D }, new Vector3(1f, 0f, 0f)),
                ("A02_SD", new[] { Key.S, Key.D }, new Vector3(1f, 0f, -1f).normalized),
                ("A02_S", new[] { Key.S }, new Vector3(0f, 0f, -1f)),
                ("A02_SA", new[] { Key.S, Key.A }, new Vector3(-1f, 0f, -1f).normalized),
                ("A02_A", new[] { Key.A }, new Vector3(-1f, 0f, 0f)),
                ("A02_WA", new[] { Key.W, Key.A }, new Vector3(-1f, 0f, 1f).normalized)
            };

            List<string> failures = new List<string>();
            foreach (var c in cases)
            {
                Teleport(Vector3.zero);
                ResetDodge();
                yield return null;

                Vector3 start = player.position;
                float t0 = Time.time;
                SetKeys(c.keys);
                while (Time.time - t0 < 0.5f)
                {
                    yield return null;
                }
                float held = Time.time - t0;
                Vector3 end = player.position;
                SetKeys();
                yield return null;

                float restStart = Time.time;
                while (Time.time - restStart < 0.5f)
                {
                    yield return null;
                }
                Vector3 afterRest = player.position;

                Vector3 displacement = Flat(end - start);
                float distance = displacement.magnitude;
                float directionError = FlatAngle(displacement, c.expected);
                float expectedDistance = motor.Speed * held;
                float distanceError = distance - expectedDistance;
                float drift = Vector3.Distance(Flat(end), Flat(afterRest));

                WriteMovementRow(c.name, "InputSystem_DynamicUpdate", "NA", "NA", start, end, held, expectedDistance, directionError);

                if (Mathf.Abs(distanceError) > 0.06f)
                {
                    failures.Add(c.name + ": distance error " + F(distanceError) + "m (distance=" + F(distance) + " expected=" + F(expectedDistance) + " held=" + F(held) + ")");
                }
                if (directionError > 2f)
                {
                    failures.Add(c.name + ": direction error " + F(directionError) + " deg");
                }
                if (drift > 0.01f)
                {
                    failures.Add(c.name + ": release drift " + F(drift) + "m");
                }
            }

            // Opposite keys cancel.
            foreach (var opposite in new[] { (name: "A02_W_plus_S", keys: new[] { Key.W, Key.S }), (name: "A02_A_plus_D", keys: new[] { Key.A, Key.D }) })
            {
                Teleport(Vector3.zero);
                ResetDodge();
                yield return null;
                Vector3 start = player.position;
                float t0 = Time.time;
                SetKeys(opposite.keys);
                while (Time.time - t0 < 0.5f)
                {
                    yield return null;
                }
                float held = Time.time - t0;
                Vector3 end = player.position;
                SetKeys();
                yield return null;

                float distance = Vector3.Distance(Flat(start), Flat(end));
                WriteMovementRow(opposite.name, "InputSystem_DynamicUpdate", "NA", "NA", start, end, held, 0f, 0f);
                if (distance > 0.005f)
                {
                    failures.Add(opposite.name + ": opposite keys moved " + F(distance) + "m");
                }
            }

            Assert.IsEmpty(failures, "A02 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A03

        [UnityTest]
        public IEnumerator A03_Aim_FollowsMouse_IgnoresPillar_KeepsFacingAtFoot_AndOutOfBounds()
        {
            Teleport(Vector3.zero);
            ResetDodge();
            follow.SnapToTarget();
            yield return null;

            var targets = new (string name, Vector3 target)[]
            {
                ("A03_right", new Vector3(6f, 0f, 0f)),
                ("A03_up", new Vector3(0f, 0f, 6f)),
                ("A03_left", new Vector3(-6f, 0f, 0f)),
                ("A03_down", new Vector3(0f, 0f, -6f)),
                ("A03_pillar_behind", new Vector3(5f, 0f, 3.7f))
            };

            List<string> failures = new List<string>();
            foreach (var t in targets)
            {
                yield return AimAt(t.target);
                Vector3 expected = Flat(t.target - player.position).normalized;
                float error = FlatAngle(controller.Facing, expected);
                AppendRow("Aim.csv", "case,targetX,targetZ,expectX,expectZ,facingX,facingZ,errorDeg",
                    string.Join(",", new[]
                    {
                        t.name, F(t.target.x), F(t.target.z), F(expected.x), F(expected.z),
                        F(controller.Facing.x), F(controller.Facing.z), F(error)
                    }));
                if (error > 2f)
                {
                    failures.Add(t.name + ": facing error " + F(error) + " deg");
                }
                if (float.IsNaN(controller.Facing.x) || float.IsNaN(controller.Facing.z) ||
                    float.IsInfinity(controller.Facing.x) || float.IsInfinity(controller.Facing.z))
                {
                    failures.Add(t.name + ": non-finite facing");
                }
            }

            // Walk left while aiming to the right.
            Teleport(Vector3.zero);
            ResetDodge();
            follow.SnapToTarget();
            yield return AimAt(new Vector3(6f, 0f, 0f));

            Vector3 start = player.position;
            SetKeys(Key.A);
            float t0 = Time.time;
            while (Time.time - t0 < 0.4f)
            {
                yield return null;
            }
            float held = Time.time - t0;
            Vector3 end = player.position;
            SetKeys();
            yield return null;

            // Settle the follow camera so the projected foot pixel maps to the player's actual position.
            follow.SnapToTarget();
            yield return null;

            float moveDistance = Vector3.Distance(Flat(start), Flat(end));
            float aimErrorWhileMoving = FlatAngle(controller.Facing, Vector3.right);
            WriteMovementRow("A03_walk_left_aim_right", "InputSystem_DynamicUpdate", "NA", "NA", start, end, held, motor.Speed * held, aimErrorWhileMoving);
            AppendRow("Aim.csv", "case,targetX,targetZ,expectX,expectZ,facingX,facingZ,errorDeg",
                string.Join(",", new[]
                {
                    "A03_walk_left_aim_right", F(6f), F(0f), F(1f), F(0f),
                    F(controller.Facing.x), F(controller.Facing.z), F(aimErrorWhileMoving)
                }));
            if (end.x > start.x - 0.5f)
            {
                failures.Add("A03_walk_left: did not move left (dx=" + F(end.x - start.x) + ")");
            }
            if (aimErrorWhileMoving > 2f)
            {
                failures.Add("A03_walk_left: aim changed with movement direction, error " + F(aimErrorWhileMoving) + " deg");
            }

            // Point at the foot: facing must stay the last valid direction.
            Vector3 facingBeforeFoot = controller.Facing;
            Vector2 footPoint = ScreenPointOf(player.position);
            SetMouse(footPoint);
            yield return Wait(0.15f);
            float footError = FlatAngle(controller.Facing, facingBeforeFoot);
            AppendRow("Aim.csv", "case,targetX,targetZ,expectX,expectZ,facingX,facingZ,errorDeg",
                string.Join(",", new[]
                {
                    "A03_foot", F(player.position.x), F(player.position.z), F(facingBeforeFoot.x), F(facingBeforeFoot.z),
                    F(controller.Facing.x), F(controller.Facing.z), F(footError)
                }));
            if (footError > 2f)
            {
                failures.Add("A03_foot: facing changed at foot, error " + F(footError));
            }

            // Out-of-bounds pointer keeps the last valid facing too.
            Vector3 facingBeforeOob = controller.Facing;
            SetMouse(new Vector2(-500f, -500f));
            yield return Wait(0.15f);
            float oobError = FlatAngle(controller.Facing, facingBeforeOob);
            AppendRow("Aim.csv", "case,targetX,targetZ,expectX,expectZ,facingX,facingZ,errorDeg",
                string.Join(",", new[]
                {
                    "A03_out_of_bounds", "-500", "-500", F(facingBeforeOob.x), F(facingBeforeOob.z),
                    F(controller.Facing.x), F(controller.Facing.z), F(oobError)
                }));
            if (oobError > 2f)
            {
                failures.Add("A03_out_of_bounds: facing changed, error " + F(oobError));
            }

            Assert.IsEmpty(failures, "A03 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A04

        [UnityTest]
        public IEnumerator A04_FixedStep_Tick_StraightDiagonalDodge_MatchContract()
        {
            controller.AutoTick = false;
            var dts = new[] { 1f / 30f, 1f / 60f, 1f / 120f };
            List<string> failures = new List<string>();

            foreach (float dt in dts)
            {
                int steps = Mathf.RoundToInt(1f / dt);
                string dtText = F(dt);
                string fpsText = F(1f / dt);

                // Straight (W / +Z)
                Teleport(Vector3.zero);
                ResetDodge();
                Vector3 start = player.position;
                float t0 = Time.time;
                for (int i = 0; i < steps; i++)
                {
                    controller.Tick(new Vector2(0f, 1f), InvalidPointer, false, dt);
                }
                Vector3 end = player.position;
                float duration = steps * dt;
                float y = Mathf.Abs(end.y);
                Vector3 disp = Flat(end - start);
                float dirErr = FlatAngle(disp, Vector3.forward);
                WriteMovementRow("A04_straight_dt" + dtText, "TickFixedStep", dtText, fpsText, start, end, 1f, 6f, dirErr);
                if (Mathf.Abs(disp.magnitude - 6f) > 0.03f)
                {
                    failures.Add("A04_straight dt=" + dtText + ": distance " + F(disp.magnitude));
                }
                if (y > 0.06f)
                {
                    failures.Add("A04_straight dt=" + dtText + ": |y|=" + F(y));
                }

                // Diagonal (W+D). Start clear of the pillars: the origin -> +Z/+X diagonal runs into Pillar_A.
                Teleport(new Vector3(0f, 0f, -8f));
                ResetDodge();
                start = player.position;
                for (int i = 0; i < steps; i++)
                {
                    controller.Tick(new Vector2(1f, 1f), InvalidPointer, false, dt);
                }
                end = player.position;
                disp = Flat(end - start);
                dirErr = FlatAngle(disp, new Vector3(1f, 0f, 1f).normalized);
                WriteMovementRow("A04_diagonal_dt" + dtText, "TickFixedStep", dtText, fpsText, start, end, 1f, 6f, dirErr);
                if (Mathf.Abs(disp.magnitude - 6f) > 0.03f)
                {
                    failures.Add("A04_diagonal dt=" + dtText + ": distance " + F(disp.magnitude));
                }
                if (Mathf.Abs(end.y) > 0.06f)
                {
                    failures.Add("A04_diagonal dt=" + dtText + ": |y|=" + F(end.y));
                }

                // Static dodge, 1 s total (start on the first Tick, then idle ticks)
                Teleport(Vector3.zero);
                ResetDodge();
                // Deterministic initial facing (+Z): aim at the point 6 m ahead through the public Tick path.
                controller.Tick(Vector2.zero, ScreenPointOf(player.position + Vector3.forward * 6f), false, dt);
                Assert.LessOrEqual(FlatAngle(controller.Facing, Vector3.forward), 2f, "A04 static dodge facing setup failed.");
                start = player.position;
                for (int i = 0; i < steps; i++)
                {
                    controller.Tick(Vector2.zero, InvalidPointer, i == 0, dt);
                }
                end = player.position;
                disp = Flat(end - start);
                dirErr = FlatAngle(disp, Vector3.forward);
                WriteMovementRow("A04_static_dodge_dt" + dtText, "TickFixedStep", dtText, fpsText, start, end, 1f, 4f, dirErr);
                if (Mathf.Abs(disp.magnitude - 4f) > 0.03f)
                {
                    failures.Add("A04_static_dodge dt=" + dtText + ": distance " + F(disp.magnitude));
                }
                if (Mathf.Abs(end.y) > 0.06f)
                {
                    failures.Add("A04_static_dodge dt=" + dtText + ": |y|=" + F(end.y));
                }
            }

            yield return null;
            Assert.IsEmpty(failures, "A04 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A05

        [UnityTest]
        public IEnumerator A05_DirectionLock_StaticDodge_AndSingleLargeStep()
        {
            controller.AutoTick = false;
            const float dt = 1f / 60f;
            List<string> failures = new List<string>();

            // Case 1: facing right, W+Space dodge -> +Z; release W, aim left while dodging.
            Teleport(Vector3.zero);
            ResetDodge();
            follow.SnapToTarget();
            yield return null;
            Vector2 rightPointer = ScreenPointOf(player.position + Vector3.right * 6f);
            controller.Tick(Vector2.zero, rightPointer, false, dt);
            Assert.LessOrEqual(FlatAngle(controller.Facing, Vector3.right), 2f, "Facing right setup failed.");

            Vector3 start = player.position;
            controller.Tick(new Vector2(0f, 1f), rightPointer, true, dt);
            Assert.IsTrue(dodge.IsDodging, "Dodge did not start.");
            int guard = 0;
            while (dodge.IsDodging && guard < 40)
            {
                Vector2 leftPointer = ScreenPointOf(player.position + Vector3.left * 6f);
                controller.Tick(Vector2.zero, leftPointer, false, dt);
                if (FlatAngle(controller.Facing, Vector3.right) > 2f)
                {
                    failures.Add("A05_case1: facing changed during dodge (" + F(FlatAngle(controller.Facing, Vector3.right)) + " deg)");
                    break;
                }
                guard++;
            }
            Vector3 end = player.position;
            float err1 = Vector3.Distance(Flat(end), new Vector3(0f, 0f, 4f));
            WriteMovementRow("A05_case1_locked_dodge_plusZ", "TickFixedStep", F(dt), F(1f / dt), start, end, 0.25f, 4f, FlatAngle(end - start, Vector3.forward));
            AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                string.Join(",", new[]
                {
                    "A05_case1", "0.25", "false", "false", F(dodge.CooldownRemaining), "true",
                    F(dodge.Direction.x), F(dodge.Direction.z), F(end.x), F(end.z), "W+Space, then W released and mouse aimed left during dodge"
                }));
            if (err1 > 0.03f)
            {
                failures.Add("A05_case1: endpoint error " + F(err1));
            }

            // After dodge ends, the first normal step must resume aim control (mouse left -> facing -X).
            Vector2 leftPointerNow = ScreenPointOf(player.position + Vector3.left * 6f);
            controller.Tick(Vector2.zero, leftPointerNow, false, dt);
            float recoveredError = FlatAngle(controller.Facing, Vector3.left);
            AppendRow("Aim.csv", "case,targetX,targetZ,expectX,expectZ,facingX,facingZ,errorDeg",
                string.Join(",", new[]
                {
                    "A05_after_dodge_aim_left", F(player.position.x - 6f), F(player.position.z), F(-1f), F(0f),
                    F(controller.Facing.x), F(controller.Facing.z), F(recoveredError)
                }));
            if (recoveredError > 2f)
            {
                failures.Add("A05_case1: aim did not recover after dodge, error " + F(recoveredError));
            }

            // Case 2: static dodge while facing right -> +X.
            Teleport(Vector3.zero);
            ResetDodge();
            controller.Tick(Vector2.zero, rightPointer, false, dt);
            start = player.position;
            controller.Tick(Vector2.zero, rightPointer, true, dt);
            guard = 0;
            while (dodge.IsDodging && guard < 40)
            {
                controller.Tick(Vector2.zero, rightPointer, false, dt);
                guard++;
            }
            end = player.position;
            float err2 = Vector3.Distance(Flat(end), new Vector3(4f, 0f, 0f));
            WriteMovementRow("A05_case2_static_dodge_plusX", "TickFixedStep", F(dt), F(1f / dt), start, end, 0.25f, 4f, FlatAngle(end - start, Vector3.right));
            AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                string.Join(",", new[]
                {
                    "A05_case2", "0.25", "false", "false", F(dodge.CooldownRemaining), "true",
                    F(dodge.Direction.x), F(dodge.Direction.z), F(end.x), F(end.z), "static dodge while facing +X"
                }));
            if (err2 > 0.03f)
            {
                failures.Add("A05_case2: endpoint error " + F(err2));
            }

            // Case 3: one 0.30 s tick holding W with Space pressed -> 4.30 m along +Z.
            Teleport(Vector3.zero);
            ResetDodge();
            Vector2 upPointer = ScreenPointOf(new Vector3(0f, 0f, 6f));
            controller.Tick(Vector2.zero, upPointer, false, dt);
            Assert.LessOrEqual(FlatAngle(controller.Facing, Vector3.forward), 2f, "Facing forward setup failed.");
            start = player.position;
            controller.Tick(new Vector2(0f, 1f), upPointer, true, 0.30f);
            end = player.position;
            float err3 = Vector3.Distance(Flat(end), new Vector3(0f, 0f, 4.30f));
            WriteMovementRow("A05_case3_single_step_0.30s", "TickFixedStep", "0.3", "3.333333", start, end, 0.30f, 4.30f, FlatAngle(end - start, Vector3.forward));
            AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                string.Join(",", new[]
                {
                    "A05_case3", "0.30", dodge.IsDodging ? "true" : "false", dodge.IsInvulnerable ? "true" : "false",
                    F(dodge.CooldownRemaining), "true", F(dodge.Direction.x), F(dodge.Direction.z), F(end.x), F(end.z),
                    "single Tick with dt=0.30s, move=W, dodge pressed"
                }));
            if (err3 > 0.03f)
            {
                failures.Add("A05_case3: endpoint error " + F(err3) + " (expected (0,0,4.30), got (" + F(end.x) + ",0," + F(end.z) + "))");
            }

            yield return null;
            Assert.IsEmpty(failures, "A05 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A06

        [UnityTest]
        public IEnumerator A06_Invulnerability_Dodge_Cooldown_Boundaries_And_NoQueuedRetrigger()
        {
            controller.AutoTick = false;
            const float dt = 1f / 60f;
            List<string> failures = new List<string>();

            // ---- Direct clock boundaries on the real PlayerDodge component.
            ResetDodge();
            double[] times = { 0.0, 0.179, 0.180, 0.249, 0.250, 0.799, 0.800 };
            bool[] expectDodging = { true, true, true, true, false, false, false };
            bool[] expectInvulnerable = { true, true, false, false, false, false, false };

            bool started = dodge.TryStart(Vector3.forward, Vector3.forward);
            if (!started)
            {
                failures.Add("A06: TryStart at t=0 was rejected.");
            }
            double current = 0.0;
            for (int i = 0; i < times.Length; i++)
            {
                if (times[i] - current > 1e-12)
                {
                    dodge.Advance((float)(times[i] - current));
                    current = times[i];
                }
                bool isDodgingBefore = dodge.IsDodging;
                bool isInvulnerableBefore = dodge.IsInvulnerable;
                float cooldownBefore = dodge.CooldownRemaining;
                string acceptedText = "-";
                if (Math.Abs(times[i] - 0.799) < 1e-9)
                {
                    bool accepted = dodge.TryStart(Vector3.forward, Vector3.forward);
                    acceptedText = accepted ? "true" : "false";
                    if (accepted)
                    {
                        failures.Add("A06: TryStart at t=0.799 accepted.");
                    }
                }
                else if (Math.Abs(times[i] - 0.800) < 1e-9)
                {
                    bool accepted = dodge.TryStart(Vector3.forward, Vector3.forward);
                    acceptedText = accepted ? "true" : "false";
                    if (!accepted)
                    {
                        failures.Add("A06: TryStart at t=0.800 rejected.");
                    }
                }

                AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                    string.Join(",", new[]
                    {
                        "A06_clock", times[i].ToString("0.000", Inv), isDodgingBefore ? "true" : "false",
                        isInvulnerableBefore ? "true" : "false", F(cooldownBefore), acceptedText,
                        F(dodge.Direction.x), F(dodge.Direction.z), "NA", "NA", "direct PlayerDodge clock (no input)"
                    }));

                if (isDodgingBefore != expectDodging[i])
                {
                    failures.Add("A06: IsDodging at t=" + times[i].ToString("0.000", Inv) + " expected " + expectDodging[i]);
                }
                if (isInvulnerableBefore != expectInvulnerable[i])
                {
                    failures.Add("A06: IsInvulnerable at t=" + times[i].ToString("0.000", Inv) + " expected " + expectInvulnerable[i]);
                }
            }

            // ---- Holding Space for 2 s must trigger exactly one dodge (real Input System path).
            controller.AutoTick = true;
            Teleport(Vector3.zero);
            ResetDodge();
            yield return null;
            SetKeys(Key.Space);
            float t0 = Time.time;
            bool previous = false;
            int risingEdges = 0;
            while (Time.time - t0 < 2.0f)
            {
                bool now = dodge.IsDodging;
                if (now && !previous)
                {
                    risingEdges++;
                }
                previous = now;
                yield return null;
            }
            SetKeys();
            yield return Wait(0.9f);
            if (risingEdges != 1)
            {
                failures.Add("A06: holding Space 2 s produced " + risingEdges + " dodge starts (expected 1).");
            }
            AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                string.Join(",", new[]
                {
                    "A06_hold_space_2s", "2.0", "false", "false", F(dodge.CooldownRemaining), "true",
                    F(dodge.Direction.x), F(dodge.Direction.z), F(player.position.x), F(player.position.z),
                    "real input hold Space 2s; dodgeStarts=" + risingEdges
                }));

            // ---- A press during cooldown must not be queued into a later dodge.
            controller.AutoTick = false;
            Teleport(Vector3.zero);
            ResetDodge();
            int starts = 0;
            previous = false;
            for (int i = 0; i < 60; i++)
            {
                bool press = i == 47; // t = 47/60 = 0.7833 s, inside cooldown (< 0.80)
                controller.Tick(Vector2.zero, InvalidPointer, press, dt);
                bool now = dodge.IsDodging;
                if (now && !previous)
                {
                    starts++;
                }
                previous = now;
            }
            if (starts != 1)
            {
                failures.Add("A06: press at t=0.7833 during cooldown produced " + starts + " dodge starts (expected 1).");
            }
            AppendRow("Dodge.csv", "case,timeS,isDodging,isInvulnerable,cooldownRemaining,accepted,dirX,dirZ,posX,posZ,note",
                string.Join(",", new[]
                {
                    "A06_early_press_no_queue", "1.0", "false", "false", F(dodge.CooldownRemaining), "true",
                    F(dodge.Direction.x), F(dodge.Direction.z), F(player.position.x), F(player.position.z),
                    "press at step 47 (t=0.7833s), 60 steps total; dodgeStarts=" + starts
                }));

            yield return null;
            Assert.IsEmpty(failures, "A06 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A07

        [UnityTest]
        public IEnumerator A07_WallsAndPillars_BlockPlayer_WithoutTunnelingOrLaunching()
        {
            controller.AutoTick = false;
            const float dt = 1f / 60f;
            const float limit = 14.71f;
            const float pillarLimit = 1.71f;
            List<string> failures = new List<string>();
            var cases = new (string name, Vector3 start, Vector2 move, bool pillar, bool expectPosX, bool expectPosZ)[]
            {
                ("A07_north_wall", new Vector3(0f, 0f, 14f), new Vector2(0f, 1f), false, false, true),
                ("A07_south_wall", new Vector3(0f, 0f, -14f), new Vector2(0f, -1f), false, false, true),
                ("A07_east_wall", new Vector3(14f, 0f, 0f), new Vector2(1f, 0f), false, true, false),
                ("A07_west_wall", new Vector3(-14f, 0f, 0f), new Vector2(-1f, 0f), false, true, false),
                ("A07_corner_ne", new Vector3(14f, 0f, 14f), new Vector2(1f, 1f), false, true, true),
                ("A07_pillar", new Vector3(5f, 0f, 0f), new Vector2(0f, 1f), true, false, true)
            };

            foreach (var c in cases)
            {
                Teleport(c.start);
                ResetDodge();
                Vector3 start = player.position;
                Vector3 moveWorld = PlayerMotor.PlanarInput(c.move);
                float minY = 0f;
                float maxY = 0f;
                float maxAbsX = Mathf.Abs(start.x);
                float maxAbsZ = Mathf.Abs(start.z);
                bool dodgeConsumedInTime = false;
                float dodgeEndPosX = 0f;
                float dodgeEndPosZ = 0f;

                for (int i = 0; i < 150; i++) // 2.5 s: dodge (0.25 s) + push (2.25 s)
                {
                    controller.Tick(c.move, InvalidPointer, i == 0, dt);
                    Vector3 p = player.position;
                    minY = Mathf.Min(minY, p.y);
                    maxY = Mathf.Max(maxY, p.y);
                    maxAbsX = Mathf.Max(maxAbsX, Mathf.Abs(p.x));
                    maxAbsZ = Mathf.Max(maxAbsZ, Mathf.Abs(p.z));
                    if (i == 17) // t = 0.30 s > 0.25 s
                    {
                        dodgeConsumedInTime = !dodge.IsDodging;
                        dodgeEndPosX = p.x;
                        dodgeEndPosZ = p.z;
                    }
                }

                Vector3 end = player.position;
                float maxAbsXOverall = Mathf.Max(maxAbsX, Mathf.Abs(end.x));
                float maxAbsZOverall = Mathf.Max(maxAbsZ, Mathf.Abs(end.z));

                if (maxAbsXOverall > limit || maxAbsZOverall > limit)
                {
                    failures.Add(c.name + ": exceeded horizontal limit (x=" + F(maxAbsXOverall) + ", z=" + F(maxAbsZOverall) + ")");
                }
                if (c.pillar && maxAbsZOverall > pillarLimit)
                {
                    failures.Add(c.name + ": exceeded pillar limit z=" + F(maxAbsZOverall));
                }
                if (Mathf.Abs(minY) > 0.1f || Mathf.Abs(maxY) > 0.1f)
                {
                    failures.Add(c.name + ": vertical drift y in [" + F(minY) + ", " + F(maxY) + "]");
                }
                if (!dodgeConsumedInTime)
                {
                    failures.Add(c.name + ": dodge did not consume its 0.25 s while blocked.");
                }

                // Reverse: must be able to walk away immediately.
                Vector3 reverseStart = player.position;
                for (int i = 0; i < 30; i++)
                {
                    controller.Tick(-c.move, InvalidPointer, false, dt);
                }
                Vector3 afterReverse = player.position;
                float away = Vector3.Distance(Flat(reverseStart), Flat(afterReverse));
                if (away < 0.5f)
                {
                    failures.Add(c.name + ": could only move " + F(away) + "m away after contact.");
                }

                AppendRow("A07_Contacts.csv", "case,startX,startZ,contactX,contactZ,maxAbsX,maxAbsZ,minY,maxY,reversedDistanceM",
                    string.Join(",", new[]
                    {
                        c.name, F(start.x), F(start.z), F(end.x), F(end.z), F(maxAbsXOverall), F(maxAbsZOverall),
                        F(minY), F(maxY), F(away)
                    }));
            }

            yield return null;
            Assert.IsEmpty(failures, "A07 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A08

        [UnityTest]
        public IEnumerator A08_CameraFollow_Converges_Smoothly_AndKeepsPlayerOnScreen()
        {
            controller.AutoTick = false;
            Teleport(Vector3.zero);
            ResetDodge();
            follow.AutoFollow = true;
            follow.SnapToTarget();
            yield return null;

            var samples = new List<(float sim, Vector3 playerPos, Vector3 camPos, Quaternion camRot, float frameJump, float distToIdeal, float vx, float vy, float rotError)>();
            float sim = 0f;
            bool dodgeDone = false;
            Vector3 lastCam = cam.transform.position;
            const float stopAt = 1.5f;
            const float endAt = 2.8f;

            while (sim < endAt)
            {
                float dt = Time.deltaTime;
                if (dt <= 0f)
                {
                    yield return null;
                    continue;
                }

                Vector2 move;
                bool dodgePress = false;
                if (sim < 0.3f)
                {
                    move = new Vector2(0f, -1f);
                }
                else if (sim < 0.6f)
                {
                    move = new Vector2(1f, 0f);
                    if (!dodgeDone && sim >= 0.45f)
                    {
                        dodgeDone = true;
                        dodgePress = true;
                    }
                }
                else if (sim < 1.0f)
                {
                    move = new Vector2(0f, -1f);
                }
                else if (sim < stopAt)
                {
                    move = new Vector2(1f, 0f);
                }
                else
                {
                    move = Vector2.zero;
                }

                controller.Tick(move, InvalidPointer, dodgePress, dt);
                sim += dt;
                yield return null; // LateUpdate runs CameraFollow.Step(Time.deltaTime)

                Vector3 camPos = cam.transform.position;
                Vector3 ideal = player.position - cam.transform.forward * follow.Distance;
                float distToIdeal = Vector3.Distance(camPos, ideal);
                float frameJump = Vector3.Distance(lastCam, camPos);
                lastCam = camPos;
                Vector3 vp = cam.WorldToViewportPoint(player.position);
                float rotError = Quaternion.Angle(cam.transform.rotation, Quaternion.Euler(55f, 0f, 0f));
                samples.Add((sim, player.position, camPos, cam.transform.rotation, frameJump, distToIdeal, vp.x, vp.y, rotError));

                AppendRow("Camera.csv",
                    "case,timeS,playerX,playerZ,camX,camY,camZ,idealX,idealY,idealZ,distToIdealM,viewportX,viewportY,rotErrorDeg,frameJumpM",
                    string.Join(",", new[]
                    {
                        "A08", F(sim), F(player.position.x), F(player.position.z),
                        F(camPos.x), F(camPos.y), F(camPos.z), F(ideal.x), F(ideal.y), F(ideal.z),
                        F(distToIdeal), F(vp.x), F(vp.y), F(rotError), F(frameJump)
                    }));
            }

            List<string> failures = new List<string>();
            foreach (var s in samples)
            {
                if (s.vx <= 0f || s.vx >= 1f || s.vy <= 0f || s.vy >= 1f)
                {
                    failures.Add("A08: player left the viewport at t=" + F(s.sim) + " (" + F(s.vx) + "," + F(s.vy) + ")");
                }
                if (s.rotError > 0.1f)
                {
                    failures.Add("A08: camera rotation error " + F(s.rotError) + " deg at t=" + F(s.sim));
                    break;
                }
            }

            var afterOneSecond = samples.Where(s => s.sim >= stopAt + 1.0f).ToList();
            foreach (var s in afterOneSecond)
            {
                if (s.distToIdeal > 0.02f)
                {
                    failures.Add("A08: camera not settled 1 s after stop: dist=" + F(s.distToIdeal) + " at t=" + F(s.sim));
                    break;
                }
            }

            var last = samples[samples.Count - 1];
            var driftStartSample = samples.LastOrDefault(s => s.sim <= endAt - 0.2f);
            float drift = driftStartSample.camPos == Vector3.zero ? 0f : Vector3.Distance(driftStartSample.camPos, last.camPos);
            AppendRow("Camera.csv",
                "case,timeS,playerX,playerZ,camX,camY,camZ,idealX,idealY,idealZ,distToIdealM,viewportX,viewportY,rotErrorDeg,frameJumpM",
                string.Join(",", new[]
                {
                    "A08_drift_last_0.2s", F(last.sim - driftStartSample.sim), "NA", "NA",
                    F(driftStartSample.camPos.x), F(driftStartSample.camPos.y), F(driftStartSample.camPos.z),
                    "NA", "NA", "NA", "NA", "NA", "NA", "NA", F(drift)
                }));
            if (drift > 0.005f)
            {
                failures.Add("A08: camera drift in last 0.2 s = " + F(drift));
            }

            float maxJumpSettled = samples.Where(s => s.sim >= stopAt + 0.5f).Select(s => s.frameJump).DefaultIfEmpty(0f).Max();
            if (maxJumpSettled > 0.01f)
            {
                failures.Add("A08: visible jitter after settle, max frame jump " + F(maxJumpSettled));
            }

            yield return null;
            Assert.IsEmpty(failures, "A08 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }

        // ------------------------------------------------------------------ A09

        [UnityTest]
        public IEnumerator A09_RealPlayModeSixtySeconds_DisableEnable_Reload_InputStillWorks()
        {
            controller.AutoTick = true;
            Teleport(Vector3.zero);
            ResetDodge();
            follow.SnapToTarget();
            yield return null;

            StringBuilder log = new StringBuilder();
            Key[][] directions =
            {
                new[] { Key.W },
                new[] { Key.D },
                new[] { Key.S },
                new[] { Key.A }
            };
            int dirIndex = 0;
            SetKeys(directions[0]);
            float runStart = Time.unscaledTime;
            float nextDirAt = 2f;
            float nextDodgeAt = 1.5f;
            bool spaceHeld = false;
            float spaceDownAt = -1f;
            int frames = 0;
            int dodgeStarts = 0;
            bool previousDodging = false;
            float maxX = 0f;
            float maxZ = 0f;
            int errorAtStart = errorLogCount;

            while (Time.unscaledTime - runStart < 60f)
            {
                float elapsed = Time.unscaledTime - runStart;
                frames++;

                bool nowDodging = dodge.IsDodging;
                if (nowDodging && !previousDodging)
                {
                    dodgeStarts++;
                }
                previousDodging = nowDodging;
                maxX = Mathf.Max(maxX, Mathf.Abs(player.position.x));
                maxZ = Mathf.Max(maxZ, Mathf.Abs(player.position.z));

                bool changed = false;
                if (elapsed >= nextDirAt)
                {
                    nextDirAt += 2f;
                    dirIndex = (dirIndex + 1) % directions.Length;
                    SetKeys(directions[dirIndex]);
                    changed = true;
                }
                if (!spaceHeld && elapsed >= nextDodgeAt)
                {
                    nextDodgeAt += 2f;
                    spaceHeld = true;
                    spaceDownAt = elapsed;
                    var keys = new List<Key>(directions[dirIndex]) { Key.Space };
                    SetKeys(keys.ToArray());
                }
                else if (spaceHeld && elapsed - spaceDownAt >= 0.06f)
                {
                    spaceHeld = false;
                    SetKeys(directions[dirIndex]);
                }
                if (changed && spaceHeld)
                {
                    var keys = new List<Key>(directions[dirIndex]) { Key.Space };
                    SetKeys(keys.ToArray());
                }

                yield return null;
            }

            SetKeys();
            yield return null;
            yield return null;
            float realSeconds = Time.unscaledTime - runStart;
            float fps = realSeconds > 0f ? frames / realSeconds : 0f;
            int loopErrors = errorLogCount - errorAtStart;

            log.AppendLine("A09 60s continuous run");
            log.AppendLine("realSeconds=" + F(realSeconds) + " frames=" + frames + " fps=" + F(fps));
            log.AppendLine("dodgeStarts=" + dodgeStarts + " (required >= 10)");
            log.AppendLine("maxAbsX=" + F(maxX) + " maxAbsZ=" + F(maxZ) + " errors=" + loopErrors);
            log.AppendLine("Screen=" + Screen.width + "x" + Screen.height + " isBatchMode=" + Application.isBatchMode);

            // Disable all control scripts, then enable them again.
            // Return to the spawn point first: the 60 s run may have left the player against a wall.
            Teleport(Vector3.zero);
            ResetDodge();
            follow.SnapToTarget();
            yield return null;
            Vector3 beforeDisable = player.position;
            SetKeys(Key.W);
            controller.enabled = false;
            motor.enabled = false;
            dodge.enabled = false;
            yield return Wait(0.3f);
            Vector3 duringDisable = player.position;
            SetKeys();
            yield return null;
            controller.enabled = true;
            motor.enabled = true;
            dodge.enabled = true;
            yield return Wait(0.1f);

            Vector3 beforeEnableMove = player.position;
            SetKeys(Key.W);
            yield return Wait(0.4f);
            Vector3 afterEnableMove = player.position;
            SetKeys();
            yield return null;
            float movedAfterEnable = Vector3.Distance(Flat(beforeEnableMove), Flat(afterEnableMove));
            float movedDuringDisable = Vector3.Distance(Flat(beforeDisable), Flat(duringDisable));
            log.AppendLine("disableEnable: movedDuringDisable=" + F(movedDuringDisable) + " movedAfterEnable=" + F(movedAfterEnable));

            // One press after re-enable must produce exactly one dodge.
            int startsAfterEnable = 0;
            bool wasDodging = false;
            SetKeys(Key.Space);
            float pressStart = Time.time;
            while (Time.time - pressStart < 0.06f)
            {
                bool d = dodge.IsDodging;
                if (d && !wasDodging) startsAfterEnable++;
                wasDodging = d;
                yield return null;
            }
            SetKeys();
            float afterPress = Time.time;
            while (Time.time - afterPress < 1.0f)
            {
                bool d = dodge.IsDodging;
                if (d && !wasDodging) startsAfterEnable++;
                wasDodging = d;
                yield return null;
            }
            log.AppendLine("afterEnable single space press dodgeStarts=" + startsAfterEnable);

            // Re-enter Play by reloading the scene and verify input still works.
            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            BindScene();
            controller.AutoTick = true;
            yield return null;

            Vector3 reloadStart = player.position;
            SetKeys(Key.W);
            yield return Wait(0.4f);
            Vector3 reloadEnd = player.position;
            SetKeys();
            yield return null;
            float movedAfterReload = Vector3.Distance(Flat(reloadStart), Flat(reloadEnd));

            int startsAfterReload = 0;
            wasDodging = false;
            SetKeys(Key.Space);
            pressStart = Time.time;
            while (Time.time - pressStart < 0.06f)
            {
                bool d = dodge.IsDodging;
                if (d && !wasDodging) startsAfterReload++;
                wasDodging = d;
                yield return null;
            }
            SetKeys();
            afterPress = Time.time;
            while (Time.time - afterPress < 1.0f)
            {
                bool d = dodge.IsDodging;
                if (d && !wasDodging) startsAfterReload++;
                wasDodging = d;
                yield return null;
            }
            log.AppendLine("reload: movedAfterReload=" + F(movedAfterReload) + " reloadSpacePressDodgeStarts=" + startsAfterReload);
            log.AppendLine("errorsDuring60s=" + loopErrors + " errorsTotal=" + errorLogCount);

            File.WriteAllText(Path.Combine(EvidenceDir, "A09_RunLog.txt"), log.ToString());

            List<string> failures = new List<string>();
            if (dodgeStarts < 10)
            {
                failures.Add("A09: only " + dodgeStarts + " dodges in 60 s (need >= 10).");
            }
            if (movedDuringDisable > 0.001f)
            {
                failures.Add("A09: player moved while control scripts were disabled (" + F(movedDuringDisable) + ").");
            }
            if (movedAfterEnable < 1f)
            {
                failures.Add("A09: input did not work after re-enabling control scripts (" + F(movedAfterEnable) + "m).");
            }
            if (startsAfterEnable != 1)
            {
                failures.Add("A09: one space press after re-enable produced " + startsAfterEnable + " dodges.");
            }
            if (movedAfterReload < 1f)
            {
                failures.Add("A09: input did not work after scene reload (" + F(movedAfterReload) + "m).");
            }
            if (startsAfterReload != 1)
            {
                failures.Add("A09: one space press after reload produced " + startsAfterReload + " dodges.");
            }

            Assert.IsEmpty(failures, "A09 failures:\n" + string.Join("\n", failures));
            Assert.AreEqual(0, errorLogCount, "Unexpected runtime errors: " + firstError);
        }
    }
}
