using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Ember;

namespace Ember.Tests
{
    /// <summary>
    /// M2 combat acceptance tests (B02..B08, R1). Manual tests drive PlayerController.Tick with a fixed
    /// delta so timing is asserted to 1e-4 s; B02 drives the real Input Actions path through Update.
    /// </summary>
    public class CombatLabTests
    {
        private CombatLab lab;
        private PlayerController player;
        private PlayerCombat combat;
        private Health playerHealth;
        private TrainingDummy[] dummies;
        private Camera cam;
        private float clock;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("CombatLab");
            yield return null;
            yield return null;
            lab = UnityEngine.Object.FindFirstObjectByType<CombatLab>();
            Assert.That(lab, Is.Not.Null, "CombatLab object missing");
            player = lab.Player;
            combat = lab.Combat;
            playerHealth = lab.PlayerHealth;
            dummies = lab.Dummies;
            cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "Main camera missing");
            Assert.That(dummies.Length, Is.EqualTo(4));
            Reset();
        }

        private void Reset()
        {
            lab.ResetLab();
            player.AutoTick = false;
            combat.HitStop.Enabled = false;
            clock = 0f;
            for (int i = 0; i < dummies.Length; i++)
            {
                dummies[i].transform.position = DummyDefault(i);
                dummies[i].transform.rotation = Quaternion.identity;
            }
        }

        private static Vector3 DummyDefault(int i)
        {
            switch (i)
            {
                case 0: return new Vector3(0f, 0f, 1.6f);
                case 1: return new Vector3(1f, 0f, 1.5f);
                case 2: return new Vector3(0f, 0f, -2.8f);
                default: return new Vector3(0f, 0f, 4f);
            }
        }

        private Vector2 ScreenPoint(Vector3 worldOnGround)
        {
            Vector3 p = cam.WorldToScreenPoint(worldOnGround);
            return new Vector2(p.x, p.y);
        }

        private Vector2 AimForward => ScreenPoint(new Vector3(0f, 0f, 10f));

        private void ParkDummies(int keepFrom = 4)
        {
            for (int i = 0; i < dummies.Length; i++)
            {
                if (i >= keepFrom) dummies[i].transform.position = new Vector3(20f + i, 0f, 20f);
            }
        }

        private void PlaceDummy(int index, Vector3 pos)
        {
            dummies[index].transform.position = pos;
        }

        private void Tick(Vector2 pointer, Vector2 move, bool dodge = false, bool light = false, bool heavy = false, float dt = 0.0001f)
        {
            player.Tick(new PlayerInputFrame
            {
                Move = move,
                Pointer = pointer,
                DodgePressed = dodge,
                LightAttackPressed = light,
                HeavyAttackPressed = heavy
            }, dt);
            clock += dt;
        }

        private void Advance(float seconds, Vector2 pointer, Vector2 move, float dt = 0.001f)
        {
            int guard = 0;
            while (seconds > 1e-7f && guard++ < 100000)
            {
                float step = Mathf.Min(dt, seconds);
                Tick(pointer, move, false, false, false, step);
                seconds -= step;
            }
        }

        private void AdvanceToElapsed(float target, Vector2 pointer, Vector2 move, float dt = 0.001f)
        {
            float remaining = target - combat.Elapsed;
            Assert.That(remaining, Is.GreaterThanOrEqualTo(-1e-5f), "cannot go back in attack time");
            Advance(remaining, pointer, move, dt);
        }

        private void ResetPlayerAt(Vector3 position)
        {
            player.ResetForLab(position, Quaternion.identity);
            player.AutoTick = false;
            combat.HitStop.Enabled = false;
            CameraFollow follow = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
            if (follow != null) follow.SnapToTarget();
        }

        private static void ConfigureTestInputForBatchmode()
        {
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        private static float Angle(Vector3 a, Vector3 b)
        {
            return Vector3.Angle(a, b);
        }

        // ---------------------------------------------------------------- B02
        [UnityTest]
        public IEnumerator B02_RealInputActions_ThreeHitChain()
        {
            ConfigureTestInputForBatchmode();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard");
            Mouse mouse = InputSystem.AddDevice<Mouse>("TestMouse");
            int damagedEvents = 0;
            var swingIds = new Dictionary<int, List<int>>();
            var attackIds = new Dictionary<int, List<string>>();
            Action<DamageInfo, int>[] handlers = new Action<DamageInfo, int>[dummies.Length];
            for (int i = 0; i < dummies.Length; i++)
            {
                int idx = i;
                Action<DamageInfo, int> handler = (hit, applied) =>
                {
                    damagedEvents++;
                    if (!swingIds.TryGetValue(idx, out var ids)) { ids = new List<int>(); swingIds[idx] = ids; }
                    if (!attackIds.TryGetValue(idx, out var aids)) { aids = new List<string>(); attackIds[idx] = aids; }
                    ids.Add(hit.swingId);
                    aids.Add(hit.attackId);
                };
                handlers[i] = handler;
                dummies[i].Health.Damaged += handler;
            }

            try
            {
                combat.HitStop.Enabled = false;
                player.AutoTick = true;
                Time.captureDeltaTime = 0.01f;
                yield return null;
                yield return null;

                Vector2 aim = ScreenPoint(new Vector3(0f, 0f, 5f));
                for (int f = 0; f <= 139; f++)
                {
                    bool pressed = f == 0 || f == 30 || f == 70;
                    MouseState state = new MouseState { position = aim };
                    state = state.WithButton(MouseButton.Left, pressed);
                    InputSystem.QueueStateEvent(mouse, state);
                    yield return null;
                }
                yield return null;

                Assert.That(dummies[0].Health.Current, Is.EqualTo(115), "A HP");
                Assert.That(dummies[1].Health.Current, Is.EqualTo(115), "B HP");
                Assert.That(dummies[2].Health.Current, Is.EqualTo(200), "C HP");
                Assert.That(dummies[3].Health.Current, Is.EqualTo(200), "D HP");
                Assert.That(swingIds.ContainsKey(0) && swingIds[0].Count == 3, "A hit 3 times");
                Assert.That(swingIds.ContainsKey(1) && swingIds[1].Count == 3, "B hit 3 times");
                Assert.That(new HashSet<int>(swingIds[0]).Count, Is.EqualTo(3), "three distinct swing ids");
                Assert.That(attackIds[0], Is.EqualTo(new[] { "Light1", "Light2", "Light3" }));
                Assert.That(combat.IsAttacking, Is.False, "attack ended by 1.40 s");
                Assert.That(damagedEvents, Is.EqualTo(6), "only A and B damaged");
            }
            finally
            {
                for (int i = 0; i < dummies.Length; i++) dummies[i].Health.Damaged -= handlers[i];
                Time.captureDeltaTime = 0f;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                player.AutoTick = false;
            }
        }

        // ---------------------------------------------------------------- B03
        [UnityTest]
        public IEnumerator B03_BufferAndComboWindows()
        {
            Vector2 aim = AimForward;
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Light1"));
            AdvanceToElapsed(0.229f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.HasBufferedLight, Is.False, "0.229 s press is discarded");
            AdvanceToElapsed(0.230f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.HasBufferedLight, Is.True, "0.230 s press is accepted");
            int firstSwing = combat.SwingId;
            AdvanceToElapsed(0.30f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.HasBufferedLight, Is.True, "repeated presses do not stack");
            AdvanceToElapsed(0.38f, aim, Vector3.zero);
            Assert.That(combat.AttackId, Is.EqualTo("Light2"), "buffer chains to segment 2");
            Assert.That(combat.AttackIndex, Is.EqualTo(1));
            Assert.That(combat.SwingId, Is.Not.EqualTo(firstSwing));
            Assert.That(combat.HasBufferedLight, Is.False);

            // no buffer: finish Light1, then press at .249 -> Light2, at .250 -> Light1
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.38f, aim, Vector3.zero);
            Assert.That(combat.IsAttacking, Is.False);
            Tick(aim, Vector3.zero, light: false, dt: 0.249f);
            Assert.That(combat.ComboWindowRemaining, Is.GreaterThan(0f));
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Light2"), "0.249 s after finish starts segment 2");

            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.38f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, light: false, dt: 0.25f);
            Assert.That(combat.ComboWindowRemaining, Is.LessThanOrEqualTo(0.0001f), "combo window expired at .250 s");
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            Assert.That(combat.AttackIndex, Is.EqualTo(0), "0.250 s restarts at segment 1");

            // long-press: a single down edge only starts one swing in 7 s, for each button
            Reset();
            aim = AimForward;
            int swingBefore = combat.SwingId;
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            for (int i = 0; i < 700; i++)
            {
                Tick(aim, Vector3.zero, dt: 0.01f);
            }
            Assert.That(combat.IsAttacking, Is.False, "held light does not repeat");
            Assert.That(combat.SwingId, Is.EqualTo(swingBefore + 1), "only one swing started for held light");

            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Heavy"));
            int heavyStartSwing = combat.SwingId;
            for (int i = 0; i < 700; i++) Tick(aim, Vector3.zero, dt: 0.01f);
            Assert.That(combat.IsAttacking, Is.False, "held heavy does not repeat");
            Assert.That(combat.SwingId, Is.EqualTo(heavyStartSwing), "heavy started once");
            yield return null;
        }

        // ---------------------------------------------------------------- B04
        [UnityTest]
        public IEnumerator B04_DetectorGeometry_LOS_Lock()
        {
            Vector2 aim = AimForward;

            // multi collider + multi frame: one deduction
            Reset();
            aim = AimForward;
            int events = 0;
            Action<DamageInfo, int> count = (h, a) => events++;
            dummies[0].Health.Damaged += count;
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.38f, aim, Vector3.zero, 1f / 120f);
            dummies[0].Health.Damaged -= count;
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "two colliders count once");
            Assert.That(events, Is.EqualTo(1), "one damage event per swing");

            // radius 2.20 / 2.21
            Reset(); ParkDummies(1); PlaceDummy(0, new Vector3(0f, 0f, 2.20f));
            aim = AimForward; Tick(aim, Vector3.zero, light: true, dt: 0.0001f); AdvanceToElapsed(0.2f, aim, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "2.20 m hits");
            Reset(); ParkDummies(1); PlaceDummy(0, new Vector3(0f, 0f, 2.21f));
            aim = AimForward; Tick(aim, Vector3.zero, light: true, dt: 0.0001f); AdvanceToElapsed(0.38f, aim, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(200), "2.21 m misses");

            // angle 55 / 55.1
            float r = 2.0f;
            float a55 = 55f * Mathf.Deg2Rad;
            Reset(); ParkDummies(1); PlaceDummy(0, new Vector3(r * Mathf.Sin(a55), 0f, r * Mathf.Cos(a55)));
            aim = AimForward; Tick(aim, Vector3.zero, light: true, dt: 0.0001f); AdvanceToElapsed(0.2f, aim, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "55 deg hits");
            float a551 = 55.1f * Mathf.Deg2Rad;
            Reset(); ParkDummies(1); PlaceDummy(0, new Vector3(r * Mathf.Sin(a551), 0f, r * Mathf.Cos(a551)));
            aim = AimForward; Tick(aim, Vector3.zero, light: true, dt: 0.0001f); AdvanceToElapsed(0.38f, aim, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(200), "55.1 deg misses");

            // pillar blocks a target that is inside reach; then a visible target at the same side is hit
            Reset(); ParkDummies(1);
            PlaceDummy(0, new Vector3(5.5f, 0f, 3f));
            ResetPlayerAt(new Vector3(2f, 0f, 3f));
            Vector2 east = ScreenPoint(new Vector3(12f, 0f, 3f));
            Tick(east, Vector3.zero, dt: 0.0001f); // face +X
            Assert.That(Vector3.Angle(player.Facing, Vector3.right), Is.LessThan(0.5f), "faced +X");
            Tick(east, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.45f, east, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(200), "target behind pillar is not hit");

            Reset(); ParkDummies(1);
            PlaceDummy(0, new Vector3(3.8f, 0f, 3f));
            ResetPlayerAt(new Vector3(2f, 0f, 3f));
            east = ScreenPoint(new Vector3(12f, 0f, 3f));
            Tick(east, Vector3.zero, dt: 0.0001f);
            Tick(east, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.2f, east, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "visible target in front of pillar is hit");

            // whiff never triggers hitstop
            Reset(); ParkDummies(4);
            combat.HitStop.Enabled = true;
            aim = AimForward;
            Tick(aim, Vector3.zero, light: true, dt: 1f / 120f);
            bool everFrozen = false;
            for (int i = 0; i < 60; i++) { Tick(aim, Vector3.zero, dt: 1f / 120f); everFrozen |= combat.HitStop.IsActive; }
            Assert.That(everFrozen, Is.False, "whiff must not freeze");
            combat.HitStop.Enabled = false;

            // aim lock during segment, re-aim at next segment
            Reset(); ParkDummies(4);
            PlaceDummy(0, new Vector3(2f, 0f, 0f)); // east
            PlaceDummy(1, new Vector3(0f, 0f, 2f)); // north
            Vector2 north = AimForward;
            Vector2 east2 = ScreenPoint(new Vector3(3f, 0f, 0f));
            Tick(north, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.12f, north, Vector3.zero, 1f / 120f);
            Assert.That(Vector3.Angle(player.Facing, Vector3.forward), Is.LessThan(0.5f));
            // move mouse east mid-swing: facing and lock stay north through the rest of segment 1
            while (combat.Elapsed < 0.299f)
            {
                Tick(east2, Vector3.zero, dt: 0.001f);
                Assert.That(Vector3.Angle(player.Facing, Vector3.forward), Is.LessThan(0.5f), "facing locked during swing");
                Assert.That(combat.LockedDirection.z, Is.GreaterThan(0.99f), "locked direction stays north");
            }
            AdvanceToElapsed(0.30f, east2, Vector3.zero);
            Tick(east2, Vector3.zero, light: true, dt: 0.0001f); // buffer
            Assert.That(combat.HasBufferedLight, Is.True);
            Tick(east2, Vector3.zero, dt: 0.001f);
            AdvanceToElapsed(0.38f, east2, Vector3.zero, 1f / 120f);
            Assert.That(combat.AttackId, Is.EqualTo("Light2"));
            Assert.That(combat.LockedDirection.x, Is.GreaterThan(0.99f), "segment 2 locks to new aim");
            Assert.That(player.Facing.x, Is.GreaterThan(0.99f), "segment 2 turns to new aim");
            AdvanceToElapsed(0.38f + 0.42f, east2, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(175), "east target took only Light2");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(180), "north target took only Light1");
            yield return null;
        }

        // ---------------------------------------------------------------- B05
        [UnityTest]
        public IEnumerator B05_Heavy_Cooldown_And_Cancel()
        {
            Vector2 aim = AimForward;
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Advance(0.8f, aim, Vector3.zero);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(140));
            Assert.That(dummies[1].Health.Current, Is.EqualTo(140));
            Assert.That(dummies[2].Health.Current, Is.EqualTo(140));
            Assert.That(dummies[3].Health.Current, Is.EqualTo(200));
            Assert.That(combat.IsAttacking, Is.False);

            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(5.999f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Assert.That(combat.IsAttacking, Is.False, "5.999 s rejected");
            AdvanceToElapsed(6.000f, aim, Vector3.zero);
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Heavy"), "6.000 s accepted");

            // dodge-cancel recovery does not refund cooldown
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.50f, aim, Vector3.zero);
            float before = combat.HeavyRemaining;
            Assert.That(before, Is.GreaterThan(5f));
            Tick(aim, new Vector3(1f, 0f, 0f), dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsDodging, Is.True);
            Assert.That(combat.IsAttacking, Is.False);
            Assert.That(combat.HeavyRemaining, Is.GreaterThan(before - 0.01f), "cooldown not refunded on cancel");
            Advance(0.5f, aim, Vector3.zero);
            Assert.That(combat.HeavyRemaining, Is.GreaterThan(4.5f));
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Assert.That(combat.IsAttacking, Is.False, "heavy still on cooldown after cancelled recovery");
            yield return null;
        }

        // ---------------------------------------------------------------- B06
        private void AssertCancelPoint(AttackKind kind, int segment, float cancelPoint)
        {
            Reset();
            Vector2 aim = AimForward;
            if (kind == AttackKind.Heavy)
            {
                Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            }
            else
            {
                Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
                if (segment >= 1)
                {
                    AdvanceToElapsed(0.30f, aim, Vector3.zero);
                    Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
                    AdvanceToElapsed(0.38f, aim, Vector3.zero);
                }
                if (segment >= 2)
                {
                    AdvanceToElapsed(0.28f, aim, Vector3.zero);
                    Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
                    AdvanceToElapsed(0.42f, aim, Vector3.zero);
                }
                Assert.That(combat.AttackIndex, Is.EqualTo(segment), "segment reached");
            }

            AdvanceToElapsed(cancelPoint - 0.001f, aim, Vector3.zero);
            Tick(aim, new Vector3(1f, 0f, 0f), dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsDodging, Is.False, "dodge rejected before cancel point");
            Assert.That(combat.IsAttacking, Is.True);
            float hpA = dummies[0].Health.Current;
            AdvanceToElapsed(cancelPoint, aim, Vector3.zero);
            Tick(aim, new Vector3(1f, 0f, 0f), dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsDodging, Is.True, "dodge allowed at cancel point");
            Assert.That(combat.IsAttacking, Is.False, "attack cancelled");
            Assert.That(combat.HasBufferedLight, Is.False, "buffer cleared on cancel");
            float afterCancel = dummies[0].Health.Current;
            Advance(0.3f, aim, Vector3.zero, 1f / 120f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(afterCancel), "no residual hit after cancel");
        }

        [UnityTest]
        public IEnumerator B06_CancelPoints_Speed_Priority()
        {
            AssertCancelPoint(AttackKind.Light1, 0, 0.20f);
            AssertCancelPoint(AttackKind.Light1, 1, 0.22f);
            AssertCancelPoint(AttackKind.Light1, 2, 0.32f);
            AssertCancelPoint(AttackKind.Heavy, 0, 0.45f);

            // attacks during a dodge are discarded
            Reset();
            Vector2 aim = AimForward;
            Tick(aim, new Vector3(1f, 0f, 0f), dodge: true, dt: 0.0001f);
            Advance(0.05f, aim, new Vector3(1f, 0f, 0f));
            Tick(aim, Vector3.zero, light: true, heavy: true, dt: 0.0001f);
            Assert.That(combat.IsAttacking, Is.False, "attacks discarded during dodge");
            Advance(0.3f, aim, Vector3.zero);
            Assert.That(combat.IsAttacking, Is.False);
            Assert.That(player.Dodge.IsDodging, Is.False);

            // stage movement multipliers
            Reset();
            aim = AimForward;
            Vector3 start = player.transform.position;
            Advance(0.1f, aim, Vector2.up, 0.001f);
            float idleDz = player.transform.position.z - start.z;
            Assert.That(idleDz, Is.EqualTo(0.6f).Within(0.002f), "idle speed 6 m/s");

            Reset();
            aim = AimForward;
            start = player.transform.position;
            Tick(aim, Vector2.up, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.38f, aim, Vector2.up, 0.001f);
            Assert.That(player.transform.position.z - start.z, Is.EqualTo(1.128f).Within(0.003f), "Light1 2.4->3.6 m/s");

            Reset();
            aim = AimForward;
            start = player.transform.position;
            Tick(aim, Vector2.up, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.75f, aim, Vector2.up, 0.001f);
            Assert.That(player.transform.position.z - start.z, Is.EqualTo(1.08f).Within(0.003f), "Heavy windup/active 0, recovery 3.6 m/s");

            // same-frame priority: dodge > heavy > light
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.right, dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsDodging, Is.True, "dodge has priority");
            Advance(0.25f, aim, Vector3.zero); // dodge over, cooldown still running
            Advance(0.01f, aim, Vector3.zero);
            Assert.That(player.Dodge.CanStart, Is.False);
            Tick(aim, Vector3.zero, dodge: true, heavy: true, light: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Heavy"), "heavy is next when dodge is unavailable");

            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.50f, aim, Vector3.zero);
            Tick(aim, Vector3.right, dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsDodging, Is.True);
            Advance(0.25f, aim, Vector3.zero);
            Advance(0.01f, aim, Vector3.zero);
            Assert.That(player.Dodge.CanStart, Is.False);
            Assert.That(combat.HeavyReady, Is.False);
            Tick(aim, Vector3.zero, dodge: true, heavy: true, light: true, dt: 0.0001f);
            Assert.That(combat.AttackId, Is.EqualTo("Light1"), "light is used when dodge and heavy are unavailable");
            yield return null;
        }

        // ---------------------------------------------------------------- B07
        private static DamageInfo Hit(int amount, GameObject source)
        {
            return new DamageInfo(source, 0, "TestHit", amount, source.transform.position, Vector3.forward);
        }

        [UnityTest]
        public IEnumerator B07_Invulnerability_Death_Reset()
        {
            Vector2 aim = AimForward;
            Reset();
            aim = AimForward;
            int events = 0;
            Action<DamageInfo, int> onHit = (h, a) => events++;
            playerHealth.Damaged += onHit;
            Tick(aim, new Vector3(1f, 0f, 0f), dodge: true, dt: 0.0001f);
            Assert.That(player.Dodge.IsInvulnerable, Is.True);
            playerHealth.TryApplyDamage(Hit(10, player.gameObject));
            Assert.That(playerHealth.Current, Is.EqualTo(100), "t=0 invulnerable");
            Assert.That(events, Is.EqualTo(0));
            AdvanceToRelative(0.179f, aim);
            playerHealth.TryApplyDamage(Hit(10, player.gameObject));
            Assert.That(playerHealth.Current, Is.EqualTo(100), "t=0.179 invulnerable");
            Assert.That(events, Is.EqualTo(0));
            AdvanceToRelative(0.180f, aim);
            bool applied = playerHealth.TryApplyDamage(Hit(10, player.gameObject));
            Assert.That(applied, Is.True, "t=0.180 vulnerable");
            Assert.That(playerHealth.Current, Is.EqualTo(90));
            Assert.That(events, Is.EqualTo(1));

            // lethal damage: clamp to 0, Died once, dead player cannot move or attack
            int died = 0;
            Action onDied = () => died++;
            Reset();
            playerHealth.Died += onDied;
            events = 0;
            playerHealth.TryApplyDamage(Hit(150, player.gameObject));
            Assert.That(playerHealth.Current, Is.EqualTo(0));
            Assert.That(died, Is.EqualTo(1));
            Assert.That(playerHealth.TryApplyDamage(Hit(10, player.gameObject)), Is.False);
            Assert.That(died, Is.EqualTo(1), "death fires once");
            Vector3 pos = player.transform.position;
            int swingBefore = combat.SwingId;
            for (int i = 0; i < 60; i++) Tick(aim, Vector2.up, light: true, heavy: true, dodge: true, dt: 1f / 120f);
            Assert.That(Vector3.Distance(pos, player.transform.position), Is.LessThan(0.001f), "dead player does not move");
            Assert.That(combat.SwingId, Is.EqualTo(swingBefore), "dead player does not swing");
            playerHealth.Damaged -= onHit;
            playerHealth.Died -= onDied;
            lab.ResetLab();
            Assert.That(playerHealth.Current, Is.EqualTo(100), "R restores full HP");
            Assert.That(playerHealth.IsAlive, Is.True);
            Assert.That(player.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(combat.IsAttacking, Is.False);

            // dummy death and reset
            Reset();
            aim = AimForward;
            ParkDummies(1);
            playerHealth.Damaged += onHit; // keep handler referenced (no-op for dummy)
            int dummyDied = 0;
            Action dummyOnDied = () => dummyDied++;
            dummies[0].Health.Died += dummyOnDied;
            dummies[0].Health.TryApplyDamage(Hit(200, player.gameObject));
            Assert.That(dummies[0].IsFallen, Is.True, "dummy falls");
            Assert.That(dummies[0].Health.IsAlive, Is.False);
            Assert.That(dummyDied, Is.EqualTo(1));
            for (int i = 0; i < dummies[0].TargetColliders.Length; i++)
                Assert.That(dummies[0].TargetColliders[i].enabled, Is.False, "fallen dummy colliders off");
            Assert.That(dummies[0].Health.TryApplyDamage(Hit(10, player.gameObject)), Is.False);
            Assert.That(dummyDied, Is.EqualTo(1));
            lab.ResetLab();
            Assert.That(dummies[0].Health.Current, Is.EqualTo(200), "R restores dummy HP");
            Assert.That(dummies[0].IsFallen, Is.False);
            for (int i = 0; i < dummies[0].TargetColliders.Length; i++)
                Assert.That(dummies[0].TargetColliders[i].enabled, Is.True, "dummy colliders restored");
            dummies[0].Health.Died -= dummyOnDied;
            playerHealth.Damaged -= onHit;
            yield return null;
        }

        private void AdvanceToRelative(float target, Vector2 aim)
        {
            float remaining = target - player.Dodge.CooldownRemaining;
            // CooldownRemaining = cooldown - elapsed; convert target elapsed to elapsed delta
            float elapsedNow = player.Dodge.Cooldown - player.Dodge.CooldownRemaining;
            remaining = target - elapsedNow;
            Assert.That(remaining, Is.GreaterThanOrEqualTo(-1e-5f));
            Advance(remaining, aim, Vector3.zero, 0.001f);
        }

        [UnityTest]
        public IEnumerator B07_SameFrameSpaceAndH_RealUpdate()
        {
            ConfigureTestInputForBatchmode();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard");
            try
            {
                player.AutoTick = true;
                combat.HitStop.Enabled = false;
                Time.captureDeltaTime = 0.01f;
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space, Key.H));
                yield return null;
                yield return null;
                Assert.That(player.Dodge.IsInvulnerable, Is.True, "dodge started this frame");
                Assert.That(playerHealth.Current, Is.EqualTo(100), "same-frame H is blocked by dodge invulnerability");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                player.AutoTick = false;
            }
        }

        // ---------------------------------------------------------------- B08
        [UnityTest]
        public IEnumerator B08_FixedSteps_And_HitStop()
        {
            Vector2 aim = AimForward;
            float[] steps = { 1f / 30f, 1f / 60f, 1f / 120f };
            foreach (float dt in steps)
            {
                Reset();
                aim = AimForward;
                Tick(aim, Vector3.zero, light: true, dt: dt);
                float t = dt;
                int guard = 0;
                while (t < 1.40f - 1e-4f && guard++ < 10000)
                {
                    bool press = Mathf.Abs(t - 0.30f) < dt * 0.5f || Mathf.Abs(t - 0.70f) < dt * 0.5f;
                    Tick(aim, Vector3.zero, light: press, dt: dt);
                    t += dt;
                }
                Assert.That(dummies[0].Health.Current, Is.EqualTo(115), "A at step " + dt);
                Assert.That(dummies[1].Health.Current, Is.EqualTo(115), "B at step " + dt);
                Assert.That(dummies[2].Health.Current, Is.EqualTo(200), "C at step " + dt);
                Assert.That(dummies[3].Health.Current, Is.EqualTo(200), "D at step " + dt);
                Assert.That(combat.IsAttacking, Is.False, "three segments end at 1.40 s, step " + dt);
            }

            // single big steps still sample the active window
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, light: true, dt: 0.35f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "single .35 s step hits once");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(180));
            Assert.That(combat.AttackId, Is.EqualTo("Light1"));
            Tick(aim, Vector3.zero, dt: 0.05f);
            Assert.That(combat.IsAttacking, Is.False, "Light1 ends at .38 s after big step");
            Reset();
            aim = AimForward;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.60f);
            Assert.That(dummies[0].Health.Current, Is.EqualTo(140), "single .60 s heavy hits");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(140));
            Assert.That(dummies[2].Health.Current, Is.EqualTo(140));
            Assert.That(dummies[3].Health.Current, Is.EqualTo(200));
            Assert.That(combat.AttackId, Is.EqualTo("Heavy"));
            Tick(aim, Vector3.zero, dt: 0.2f);
            Assert.That(combat.IsAttacking, Is.False, "Heavy ends at .75 s after big step");

            // hitstop: single vs multi target freeze duration equal, cooldown does not tick while frozen
            float[] single = MeasureFreeze(false);
            float[] multi = MeasureFreeze(true);
            Assert.That(single[0], Is.EqualTo(multi[0]).Within(1e-4f), "single and multi target freeze duration equal");
            Assert.That(single[0], Is.EqualTo(0.070f).Within(1f / 60f), "freeze ~ heavy hitstop .070 s");
            Assert.That(single[1], Is.LessThan(1e-4f), "elapsed did not advance while frozen");
            Assert.That(single[2], Is.LessThan(1e-4f), "heavy cooldown did not tick while frozen");
            yield return null;
        }

        private float[] MeasureFreeze(bool multi)
        {
            Reset();
            Vector2 aim = AimForward;
            if (!multi)
            {
                ParkDummies(1);
            }
            combat.HitStop.Enabled = true;
            Tick(aim, Vector3.zero, heavy: true, dt: 1f / 120f);
            int guard = 0;
            while (!combat.HitStop.IsActive && guard++ < 2000)
            {
                float e = combat.Elapsed;
                Tick(aim, Vector3.zero, dt: 1f / 120f);
                if (e > 0.30f && combat.IsAttacking && !multi)
                {
                    // single target still hits A at .30; stop when freeze starts or at .45
                }
                if (combat.Elapsed >= 0.46f) break;
            }
            Assert.That(combat.HitStop.IsActive, Is.True, "hitstop did not start");
            float frozenElapsed = 0f;
            float frozenCooldown = 0f;
            int frozenTicks = 0;
            float lastElapsed = combat.Elapsed;
            float lastCooldown = combat.HeavyRemaining;
            while (combat.HitStop.IsActive && frozenTicks < 100)
            {
                Tick(aim, Vector3.zero, dt: 1f / 120f);
                frozenTicks++;
                if (combat.HitStop.IsActive)
                {
                    frozenElapsed += Mathf.Abs(combat.Elapsed - lastElapsed);
                    frozenCooldown += Mathf.Abs(combat.HeavyRemaining - lastCooldown);
                    lastElapsed = combat.Elapsed;
                    lastCooldown = combat.HeavyRemaining;
                }
            }
            combat.HitStop.Enabled = false;
            return new[] { frozenTicks / 120f, frozenElapsed, frozenCooldown };
        }

        // ---------------------------------------------------------------- R1
        [UnityTest]
        public IEnumerator R1_PillarAimRegression()
        {
            Reset();
            Vector2 west = ScreenPoint(new Vector3(-10f, 0f, 0f));
            Tick(west, Vector3.zero, dt: 0.0001f);
            Assert.That(player.Facing.x, Is.LessThan(-0.99f), "starts facing -X");
            Vector3 oldFacing = player.Facing;
            Vector3 expected = new Vector3(5f, 0f, 3f).normalized;
            Vector2 pillarPoint = ScreenPoint(new Vector3(7.5f, 0f, 4.5f));
            Tick(pillarPoint, Vector3.zero, dt: 0.0001f);
            float angle = Angle(player.Facing, expected);
            Assert.That(angle, Is.LessThanOrEqualTo(2f), "aims through pillar toward (5,3): " + player.Facing);
            Assert.That(Angle(player.Facing, oldFacing), Is.GreaterThan(30f), "does not keep the old facing");

            GameObject pillarA = GameObject.Find("Pillar_A");
            Assert.That(pillarA, Is.Not.Null, "Pillar_A missing");
            BoxCollider pillarCollider = pillarA.GetComponent<BoxCollider>();
            Assert.That(pillarCollider, Is.Not.Null);
            Vector3 withPillar = player.Facing;
            pillarCollider.enabled = false;
            Tick(pillarPoint, Vector3.zero, dt: 0.0001f);
            Assert.That(Angle(player.Facing, withPillar), Is.LessThan(0.05f), "facing independent of pillar collider (off)");
            Vector3 off = player.Facing;
            pillarCollider.enabled = true;
            Tick(pillarPoint, Vector3.zero, dt: 0.0001f);
            Assert.That(Angle(player.Facing, withPillar), Is.LessThan(0.05f), "facing independent of pillar collider (on)");

            var audit = new StringBuilder("case,x,z,errorDegrees\n");
            void LogAim(string label,Vector3 v) => audit.AppendLine(System.FormattableString.Invariant($"{label},{v.x:R},{v.z:R},{Angle(v,expected):R}"));
            LogAim("west",oldFacing); LogAim("expected",expected); LogAim("on",withPillar);
            LogAim("off",off); LogAim("restored",player.Facing);
            WriteBoundaryCsv("R1_Aim.csv",audit);
            // foot point and out-of-bounds pointer keep facing
            Vector2 forward = AimForward;
            Tick(forward, Vector3.zero, dt: 0.0001f);
            Vector3 beforeFoot = player.Facing;
            Vector2 foot = ScreenPoint(player.transform.position);
            Tick(foot, Vector3.zero, dt: 0.0001f);
            Assert.That(Angle(player.Facing, beforeFoot), Is.LessThan(0.05f), "foot point keeps facing");
            Tick(new Vector2(-1f, -1f), Vector3.zero, dt: 0.0001f);
            Assert.That(Angle(player.Facing, beforeFoot), Is.LessThan(0.05f), "out-of-bounds pointer keeps facing");
            yield return null;
        }

        [UnityTest]
        public IEnumerator G0_CancelAndContinuousCooldown()
        {
            Reset();
            player.ResetRunCounters();
            Tick(AimForward,Vector3.zero,light:true);
            AdvanceToElapsed(.30f,AimForward,Vector3.zero);
            Tick(AimForward,Vector3.zero,dodge:true,light:true,heavy:true);
            Assert.AreEqual(1,player.DodgeAcceptedCount);
            Assert.AreEqual(1,player.HeavyRejectedBusyCount);
            Assert.AreEqual(1,player.LightRejectedCount);
            Assert.AreEqual(player.LightPressCount,player.LightBufferedCount+player.LightAcceptedCount+player.LightRejectedCount);
            Reset();
            var csv = new StringBuilder("seconds,phase,swingId,remaining\n");
            Tick(AimForward,Vector3.zero,heavy:true,dt:.125f);
            int id=combat.SwingId;
            // Keep long spans binary-exact. Check fresh edges without resetting the player.
            double at=.125;
            foreach(double stamp in new[]{.750,.800,1.001,5.999,6.000})
            {
                while(stamp-at>.125){ Tick(AimForward,Vector3.zero,dt:.125f); at+=.125; }
                if(stamp-at>1e-7) Tick(AimForward,Vector3.zero,dt:(float)(stamp-at));
                Assert.IsFalse(combat.IsAttacking);
                Assert.AreEqual(id,combat.SwingId);
                csv.AppendLine(System.FormattableString.Invariant($"{stamp:F3},{combat.Phase},{combat.SwingId},{combat.HeavyRemaining:R}"));
                Tick(AimForward,Vector3.zero,heavy:stamp>.750,dt:.0001f);
                Assert.AreEqual(stamp==6.0,combat.IsAttacking);
                at=stamp+.0001;
            }
            Assert.AreEqual(id+1,combat.SwingId);
            WriteBoundaryCsv("G0_Continuous.csv",csv);
            yield return null;
        }
        // ------------------------------------------------------------- M2.1 F1/F2
        private string BoundaryRow(string ev, bool pressed, bool accepted)
        {
            return string.Join(",",
                ev,
                pressed ? 1 : 0,
                accepted ? 1 : 0,
                combat.Phase.ToString(),
                combat.Elapsed.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                combat.HeavyRemaining.ToString("F5", System.Globalization.CultureInfo.InvariantCulture),
                combat.SwingId,
                dummies[0].Health.Current,
                dummies[1].Health.Current,
                dummies[2].Health.Current,
                dummies[3].Health.Current);
        }

        private static void WriteBoundaryCsv(string name, StringBuilder sb)
        {
            string dir = Ember.RunPaths.Root + "/G0";
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, name), sb.ToString(), new UTF8Encoding(false));
        }

        private void HealAll()
        {
            for (int i = 0; i < dummies.Length; i++) dummies[i].Health.ResetToFull();
        }

        [UnityTest]
        public IEnumerator F1_HeavyCooldown_Boundaries_Cancel_DisableEnable()
        {
            Vector2 aim = AimForward;
            StringBuilder sb = new StringBuilder("event,pressed,accepted,phase,elapsed,heavyRemaining,swingId,hpA,hpB,hpC,hpD\n");

            // Recovery ends at .750; full-clock damage check.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("press_at_0.000", true, true));
            AdvanceToElapsed(0.749f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("before_recovery_ends_0.749", false, false));
            Assert.That(combat.IsAttacking, Is.True, "Heavy still attacking at .749");
            AdvanceToElapsed(0.750f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("at_recovery_end_0.750", false, false));
            Assert.That(combat.IsAttacking, Is.False, "Heavy finished at .750");
            Assert.That(dummies[0].Health.Current, Is.EqualTo(140), "A took 60");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(140), "B took 60");
            Assert.That(dummies[2].Health.Current, Is.EqualTo(140), "C took 60");
            Assert.That(dummies[3].Health.Current, Is.EqualTo(200), "D outside radius");

            // Press at .80 during cooldown is rejected.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.80f, aim, Vector3.zero, 0.0001f);
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("press_at_0.800_rejected", true, false));
            Assert.That(combat.IsAttacking, Is.False, "no heavy at .80");
            Assert.That(dummies[0].Health.Current, Is.EqualTo(140), "rejected press adds no damage (only the first Heavy's 60)");

            // 5.999 rejected, 6.000 accepted.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            Advance(5.9989f, aim, Vector3.zero, 0.0001f);
            float before = combat.HeavyRemaining;
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("press_at_5.999_rejected", true, false));
            Assert.That(combat.IsAttacking, Is.False, "no heavy before 6.000");
            Assert.That(before, Is.GreaterThan(0f), "cooldown still active at 5.999, remaining=" + before);
            Advance(0.0009f, aim, Vector3.zero, 0.0001f);
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("press_at_6.000_accepted", true, true));
            Assert.That(combat.IsAttacking, Is.True, "heavy accepted at 6.000");
            Assert.That(combat.AttackId, Is.EqualTo("Heavy"));

            // Dodge cancel at .450; cooldown not refunded; disable/enable keeps it.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            AdvanceToElapsed(0.450f, aim, Vector3.zero, 0.0001f);
            Tick(aim, Vector3.zero, dodge: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("dodge_cancel_at_0.450", false, false));
            Assert.That(combat.IsAttacking, Is.False, "dodge cancels heavy");
            Assert.That(combat.HeavyReady, Is.False, "cooldown not refunded");
            Advance(0.25f, aim, Vector3.zero, 0.001f);
            float remaining = combat.HeavyRemaining;
            Assert.That(remaining, Is.GreaterThan(4.5f), "cooldown runs during/after dodge");
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("after_cancel_advance_rejected", true, false));
            Assert.That(combat.IsAttacking, Is.False, "no heavy after cancelled heavy");
            player.gameObject.SetActive(false);
            player.gameObject.SetActive(true);
            player.AutoTick = false;
            sb.AppendLine(BoundaryRow("after_disable_enable", false, false));
            Assert.That(combat.HeavyRemaining, Is.GreaterThan(4.5f), "cooldown preserved across disable/enable");
            Tick(aim, Vector3.zero, heavy: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("after_disable_enable_press_rejected", true, false));
            Assert.That(combat.IsAttacking, Is.False, "no early heavy after disable/enable");
            WriteBoundaryCsv("F1_Boundaries.csv", sb);
            yield return null;
        }

        [UnityTest]
        public IEnumerator F2_FirstHitBoundaries_And_NoHitStopChain()
        {
            Vector2 aim = AimForward;
            StringBuilder sb = new StringBuilder("event,pressed,accepted,phase,elapsed,heavyRemaining,swingId,hpA,hpB,hpC,hpD\n");

            // First hit boundary .099 / .100.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.099f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("light1_0.099", false, false));
            Assert.That(dummies[0].Health.Current, Is.EqualTo(200), "no A damage at .099");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(200), "no B damage at .099");
            AdvanceToElapsed(0.100f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("light1_0.100", false, false));
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "A hit at .100");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(180), "B hit at .100");

            // Dodge cancel boundary .199 / .200 for the first attack.
            Reset();
            aim = AimForward;
            HealAll();
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            AdvanceToElapsed(0.199f, aim, Vector3.zero, 0.0001f);
            Tick(aim, Vector3.zero, dodge: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("dodge_at_0.199_rejected", true, false));
            Assert.That(player.Dodge.IsDodging, Is.False, "dodge rejected at .199");
            Assert.That(combat.IsAttacking, Is.True, "still attacking after rejected dodge");
            AdvanceToElapsed(0.200f, aim, Vector3.zero, 0.0001f);
            Tick(aim, Vector3.zero, dodge: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("dodge_at_0.200_accepted", true, true));
            Assert.That(player.Dodge.IsDodging, Is.True, "dodge accepted at .200");
            Assert.That(combat.IsAttacking, Is.False, "attack cancelled by dodge at .200");

            // Light chain with hitstop disabled: presses at 0/.30/.70, ends at 1.40.
            Reset();
            aim = AimForward;
            HealAll();
            Assert.That(combat.HitStop.Enabled, Is.False, "hitstop disabled for timing");
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("chain_press_0.000", true, true));
            Advance(0.2999f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("at_0.300_before_press2", false, false));
            Assert.That(dummies[0].Health.Current, Is.EqualTo(180), "A after Light1");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(180), "B after Light1");
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("chain_press_0.300", true, combat.HasBufferedLight));
            Assert.That(combat.HasBufferedLight, Is.True, "press at .30 buffered");
            Advance(0.3999f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("at_0.700_before_press3", false, false));
            Assert.That(dummies[0].Health.Current, Is.EqualTo(155), "A after Light2");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(155), "B after Light2");
            Tick(aim, Vector3.zero, light: true, dt: 0.0001f);
            sb.AppendLine(BoundaryRow("chain_press_0.700", true, combat.HasBufferedLight));
            Assert.That(combat.HasBufferedLight, Is.True, "press at .70 buffered");
            Advance(0.7012f, aim, Vector3.zero, 0.0001f);
            sb.AppendLine(BoundaryRow("chain_end_1.400_plus_tolerance", false, false));
            Assert.That(combat.IsAttacking, Is.False, "chain ended at ~1.40");
            Assert.That(dummies[0].Health.Current, Is.EqualTo(115), "A after Light3");
            Assert.That(dummies[1].Health.Current, Is.EqualTo(115), "B after Light3");
            Assert.That(dummies[2].Health.Current, Is.EqualTo(200), "C behind never hit");
            Assert.That(dummies[3].Health.Current, Is.EqualTo(200), "D out of range never hit");
            WriteBoundaryCsv("F2_Boundaries.csv", sb);
            yield return null;
        }
    }
}
