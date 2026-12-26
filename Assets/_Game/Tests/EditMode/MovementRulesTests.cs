using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

namespace Ember.Tests
{
    /// <summary>
    /// EditMode tests for pure movement math, aim math and dodge clocks.
    /// No scene loading and no Input System devices are needed here.
    /// </summary>
    public class MovementRulesTests
    {
        private GameObject controllerObject;
        private PlayerController controller;

        [SetUp]
        public void SetUp()
        {
            controllerObject = new GameObject("MovementRulesTest_Controller");
            controller = controllerObject.AddComponent<PlayerController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (controllerObject != null)
            {
                UnityEngine.Object.DestroyImmediate(controllerObject);
            }
        }

        // ------------------------------------------------------------- PlanarInput

        [Test]
        public void PlanarInput_MapsCardinalDirectionsToXZ()
        {
            Assert.AreEqual(new Vector3(1f, 0f, 0f), PlayerMotor.PlanarInput(new Vector2(1f, 0f)));
            Assert.AreEqual(new Vector3(0f, 0f, 1f), PlayerMotor.PlanarInput(new Vector2(0f, 1f)));
            Assert.AreEqual(new Vector3(-1f, 0f, 0f), PlayerMotor.PlanarInput(new Vector2(-1f, 0f)));
            Assert.AreEqual(new Vector3(0f, 0f, -1f), PlayerMotor.PlanarInput(new Vector2(0f, -1f)));
        }

        [Test]
        public void PlanarInput_LimitsLengthToOne()
        {
            Vector3 diagonal = PlayerMotor.PlanarInput(new Vector2(1f, 1f));
            Assert.AreEqual(1f, diagonal.magnitude, 1e-5f);
            Assert.AreEqual(0.70710678f, diagonal.x, 1e-5f);
            Assert.AreEqual(0f, diagonal.y, 0f);
            Assert.AreEqual(0.70710678f, diagonal.z, 1e-5f);

            Vector3 big = PlayerMotor.PlanarInput(new Vector2(3f, 4f));
            Assert.AreEqual(1f, big.magnitude, 1e-5f);
            Assert.AreEqual(0.6f, big.x, 1e-5f);
            Assert.AreEqual(0f, big.y, 0f);
            Assert.AreEqual(0.8f, big.z, 1e-5f);

            Vector3 zero = PlayerMotor.PlanarInput(Vector2.zero);
            Assert.AreEqual(Vector3.zero, zero);
        }

        // ------------------------------------------------------------- TryGetAim

        private static Ray RayThroughGroundPoint(Vector3 groundPoint)
        {
            Quaternion rotation = Quaternion.Euler(55f, 0f, 0f);
            Vector3 forward = rotation * Vector3.forward;
            return new Ray(groundPoint - forward * 20f, forward);
        }

        [Test]
        public void TryGetAim_FourCardinalGroundTargets_ReturnCorrectPlanarDirections()
        {
            Vector3[] targets =
            {
                new Vector3(6f, 0f, 0f),
                new Vector3(0f, 0f, 6f),
                new Vector3(-6f, 0f, 0f),
                new Vector3(0f, 0f, -6f)
            };

            foreach (Vector3 target in targets)
            {
                bool hit = controller.TryGetAim(RayThroughGroundPoint(target), Vector3.zero, out Vector3 direction);
                Assert.IsTrue(hit, "Expected a valid aim for " + target);
                Vector3 expected = new Vector3(target.x, 0f, target.z).normalized;
                Assert.LessOrEqual(Vector3.Angle(direction, expected), 0.01f, "Aim direction mismatch for " + target);
                Assert.AreEqual(0f, direction.y, 1e-6f);
            }
        }

        [Test]
        public void TryGetAim_BehindPillarTarget_IsNotBlockedByGeometry()
        {
            // (5,0,3.7) is in the screen-space shadow of Pillar_A (5,1,3) when the camera looks along (0,-sin55,cos55).
            Vector3 target = new Vector3(5f, 0f, 3.7f);
            bool hit = controller.TryGetAim(RayThroughGroundPoint(target), Vector3.zero, out Vector3 direction);
            Assert.IsTrue(hit);
            Vector3 expected = new Vector3(target.x, 0f, target.z).normalized;
            Assert.LessOrEqual(Vector3.Angle(direction, expected), 0.01f);
        }

        [Test]
        public void TryGetAim_FootTargetWithinTenCentimeters_KeepsLastValidFacing()
        {
            bool hitOnFoot = controller.TryGetAim(RayThroughGroundPoint(Vector3.zero), Vector3.zero, out Vector3 direction);
            Assert.IsFalse(hitOnFoot);
            Assert.AreEqual(Vector3.forward, direction);

            bool hitTooClose = controller.TryGetAim(RayThroughGroundPoint(new Vector3(0.05f, 0f, 0.05f)), Vector3.zero, out Vector3 closeDirection);
            Assert.IsFalse(hitTooClose);
            Assert.AreEqual(Vector3.forward, closeDirection);

            bool hitJustOutside = controller.TryGetAim(RayThroughGroundPoint(new Vector3(0.2f, 0f, 0.2f)), Vector3.zero, out Vector3 validDirection);
            Assert.IsTrue(hitJustOutside);
            Assert.AreEqual(0.70710678f, validDirection.x, 1e-4f);
            Assert.AreEqual(0.70710678f, validDirection.z, 1e-4f);
        }

        [Test]
        public void TryGetAim_RayWithoutForwardPlaneIntersection_ReturnsFalseAndKeepsFacing()
        {
            Ray upward = new Ray(new Vector3(0f, 5f, 0f), Vector3.up);
            Assert.IsFalse(controller.TryGetAim(upward, Vector3.zero, out Vector3 direction));
            Assert.AreEqual(Vector3.forward, direction);

            Ray parallel = new Ray(new Vector3(0f, 5f, 0f), Vector3.right);
            Assert.IsFalse(controller.TryGetAim(parallel, Vector3.zero, out Vector3 parallelDirection));
            Assert.AreEqual(Vector3.forward, parallelDirection);
        }

        // ------------------------------------------------------------- PlayerDodge

        private static PlayerDodge MakeDodge()
        {
            GameObject go = new GameObject("MovementRulesTest_Dodge");
            return go.AddComponent<PlayerDodge>();
        }

        [Test]
        public void Dodge_Defaults_MatchTaskBook()
        {
            PlayerDodge dodge = MakeDodge();
            try
            {
                Assert.AreEqual(4f, dodge.Distance, 0f);
                Assert.AreEqual(0.25f, dodge.Duration, 0f);
                Assert.AreEqual(0.18f, dodge.InvulnerableDuration, 0f);
                Assert.AreEqual(0.80f, dodge.Cooldown, 0f);
                Assert.AreEqual(16f, dodge.Speed, 1e-5f);
                Assert.IsTrue(dodge.CanStart);
                Assert.IsFalse(dodge.IsDodging);
                Assert.IsFalse(dodge.IsInvulnerable);
                Assert.AreEqual(0f, dodge.CooldownRemaining, 0f);
                Assert.AreEqual(0f, dodge.RemainingDuration, 0f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dodge.gameObject);
            }
        }

        [Test]
        public void Dodge_ClockBoundaries_AreEvaluatedFromDodgeStart()
        {
            PlayerDodge dodge = MakeDodge();
            try
            {
                double[] times = { 0.0, 0.179, 0.180, 0.249, 0.250, 0.799, 0.800 };
                bool[] expectDodging = { true, true, true, true, false, false, false };
                bool[] expectInvulnerable = { true, true, false, false, false, false, false };

                Assert.IsTrue(dodge.TryStart(Vector3.forward, Vector3.forward), "Start at t=0 should be accepted.");

                double current = 0.0;
                for (int i = 0; i < times.Length; i++)
                {
                    if (times[i] > current)
                    {
                        dodge.Advance((float)(times[i] - current));
                        current = times[i];
                    }

                    Assert.AreEqual(expectDodging[i], dodge.IsDodging, "IsDodging at t=" + times[i].ToString("0.000", CultureInfo.InvariantCulture));
                    Assert.AreEqual(expectInvulnerable[i], dodge.IsInvulnerable, "IsInvulnerable at t=" + times[i].ToString("0.000", CultureInfo.InvariantCulture));

                    if (Math.Abs(times[i] - 0.799) < 1e-9)
                    {
                        Assert.IsFalse(dodge.TryStart(Vector3.forward, Vector3.forward), "t=0.799 must reject a new dodge.");
                    }
                    else if (Math.Abs(times[i] - 0.800) < 1e-9)
                    {
                        Assert.IsTrue(dodge.TryStart(Vector3.forward, Vector3.forward), "t=0.800 must accept a new dodge.");
                        Assert.IsTrue(dodge.IsDodging);
                        Assert.IsTrue(dodge.IsInvulnerable);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dodge.gameObject);
            }
        }

        [Test]
        public void Dodge_CooldownEndsAtPointEight_WithoutAutoRetrigger()
        {
            PlayerDodge dodge = MakeDodge();
            try
            {
                Assert.IsTrue(dodge.TryStart(new Vector3(0f, 0f, 1f), Vector3.forward));
                dodge.Advance(0.5f);
                Assert.IsFalse(dodge.TryStart(Vector3.forward, Vector3.forward), "A press during cooldown must not be queued.");
                dodge.Advance(0.3f);
                Assert.IsFalse(dodge.IsDodging, "No new dodge may start without a new press.");
                Assert.AreEqual(0f, dodge.CooldownRemaining, 1e-5f);
                Assert.IsTrue(dodge.CanStart);
                Assert.IsTrue(dodge.TryStart(Vector3.forward, Vector3.forward), "A new press after cooldown should be accepted.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dodge.gameObject);
            }
        }

        [Test]
        public void Dodge_DirectionLock_PrefersNormalizedMoveInput_OtherwiseFacing()
        {
            PlayerDodge dodge = MakeDodge();
            try
            {
                Assert.IsTrue(dodge.TryStart(new Vector3(2f, 0f, 2f), Vector3.forward));
                Assert.AreEqual(0.70710678f, dodge.Direction.x, 1e-5f);
                Assert.AreEqual(0f, dodge.Direction.y, 0f);
                Assert.AreEqual(0.70710678f, dodge.Direction.z, 1e-5f);
                dodge.Advance(0.1f);
                Assert.AreEqual(0.70710678f, dodge.Direction.x, 1e-5f, "Direction must stay locked during the dodge.");

                dodge.Advance(0.8f);
                Assert.IsTrue(dodge.TryStart(Vector3.zero, Vector3.right));
                Assert.AreEqual(Vector3.right, dodge.Direction);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dodge.gameObject);
            }
        }

        [Test]
        public void Dodge_RemainingDuration_And_ZeroOrNegativeDelta_DoNotAdvance()
        {
            PlayerDodge dodge = MakeDodge();
            try
            {
                Assert.IsTrue(dodge.TryStart(Vector3.forward, Vector3.forward));
                Assert.AreEqual(0.25f, dodge.RemainingDuration, 1e-5f);
                dodge.Advance(0f);
                dodge.Advance(-1f);
                Assert.AreEqual(0.25f, dodge.RemainingDuration, 1e-5f);
                dodge.Advance(0.1f);
                Assert.AreEqual(0.15f, dodge.RemainingDuration, 1e-5f);
                dodge.Advance(10f);
                Assert.AreEqual(0f, dodge.RemainingDuration, 0f);
                Assert.IsFalse(dodge.IsDodging);
                Assert.IsFalse(dodge.IsInvulnerable);
                Assert.AreEqual(0f, dodge.CooldownRemaining, 0f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dodge.gameObject);
            }
        }
    }
}
