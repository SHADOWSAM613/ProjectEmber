using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ember
{
    /// <summary>One frame of gameplay input for the shared deterministic controller path.</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;
        public Vector2 Pointer;
        public bool DodgePressed;
        public bool LightAttackPressed;
        public bool HeavyAttackPressed;
    }

    /// <summary>
    /// Reads GameInput, drives movement / aim / dodge / combat and owns the facing direction.
    /// The controller is the only component that advances the combat clock.
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerDodge dodge;
        [SerializeField] private Transform visual;
        [SerializeField] private PlayerCombat combat;

        private InputAction moveAction;
        private InputAction pointAction;
        private InputAction dodgeAction;
        private InputAction lightAttackAction;
        private InputAction heavyAttackAction;
        private InputActionMap gameplayMap;
        private Camera cachedCamera;
        private Vector3 facing = Vector3.forward;
        private Vector3 latestAim = Vector3.forward;
        private bool initialized;
        private bool frozenDodge;
        private bool frozenLight;
        private bool frozenHeavy;

        /// <summary>
        /// When false, Update does not sample input or call Tick (used by deterministic tests).
        /// </summary>
        public bool AutoTick { get; set; } = true;

        public Vector3 Facing => facing;
        public Vector3 LatestAim => latestAim;
        public bool IsInvulnerable => dodge != null && dodge.IsInvulnerable;
        public PlayerMotor Motor => motor;
        public PlayerDodge Dodge => dodge;
        public PlayerCombat Combat => combat;

        // Run counters for M2.1 F4 (persist across R; cleared only by ResetRunCounters at a run/session start).
        public int LightPressCount { get; private set; }
        public int LightAcceptedCount { get; private set; }
        public int LightBufferedCount { get; private set; }
        public int LightRejectedCount { get; private set; }
        public int HeavyPressCount { get; private set; }
        public int HeavyAcceptedCount { get; private set; }
        public int HeavyRejectedCooldownCount { get; private set; }
        public int HeavyRejectedBusyCount { get; private set; }
        public int DodgePressCount { get; private set; }
        public int DodgeAcceptedCount { get; private set; }
        public int DodgeRejectedCount { get; private set; }

        public void ResetRunCounters()
        {
            LightPressCount = LightAcceptedCount = LightBufferedCount = LightRejectedCount = 0;
            HeavyPressCount = HeavyAcceptedCount = HeavyRejectedCooldownCount = HeavyRejectedBusyCount = 0;
            DodgePressCount = DodgeAcceptedCount = DodgeRejectedCount = 0;
        }

        private void Awake()
        {
            initialized = Initialize();
            if (initialized)
            {
                SetFacing(Vector3.forward);
                latestAim = facing;
            }
        }

        private void OnEnable()
        {
            if (!initialized)
            {
                initialized = Initialize();
            }
            gameplayMap?.Enable();
        }

        private void OnDisable()
        {
            gameplayMap?.Disable();
            if (combat != null)
            {
                combat.CancelAttack();
                combat.ResetCombo();
                if (combat.HitStop != null)
                {
                    combat.HitStop.ResetState();
                }
            }
            frozenDodge = false;
            frozenLight = false;
            frozenHeavy = false;
        }

        private bool Initialize()
        {
            bool ok = true;
            if (actions == null)
            {
                Debug.LogError("[PlayerController] GameInput (InputActionAsset) is not assigned.", this);
                ok = false;
            }
            if (motor == null)
            {
                Debug.LogError("[PlayerController] PlayerMotor is not assigned.", this);
                ok = false;
            }
            if (dodge == null)
            {
                Debug.LogError("[PlayerController] PlayerDodge is not assigned.", this);
                ok = false;
            }
            if (visual == null)
            {
                Debug.LogError("[PlayerController] Visual transform is not assigned.", this);
                ok = false;
            }

            if (actions != null)
            {
                gameplayMap = actions.FindActionMap("Gameplay", false);
                moveAction = actions.FindAction("Move", false);
                pointAction = actions.FindAction("Point", false);
                dodgeAction = actions.FindAction("Dodge", false);
                lightAttackAction = actions.FindAction("LightAttack", false);
                heavyAttackAction = actions.FindAction("HeavyAttack", false);
                if (gameplayMap == null || moveAction == null || pointAction == null || dodgeAction == null)
                {
                    Debug.LogError("[PlayerController] GameInput is missing the Gameplay map or its Move/Point/Dodge actions.", this);
                    ok = false;
                }
                if (combat != null && (lightAttackAction == null || heavyAttackAction == null))
                {
                    Debug.LogError("[PlayerController] GameInput is missing LightAttack/HeavyAttack actions required by PlayerCombat.", this);
                    ok = false;
                }
            }

            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogError("[PlayerController] The active render pipeline is not UniversalRenderPipelineAsset.", this);
                ok = false;
            }

            if (motor != null && motor.Controller == null)
            {
                Debug.LogError("[PlayerController] PlayerMotor has no CharacterController.", this);
                ok = false;
            }

            if (!ok)
            {
                enabled = false;
                return false;
            }

            ResolveCamera();
            return true;
        }

        private void ResolveCamera()
        {
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (!AutoTick)
            {
                return;
            }

            Tick(ReadFrame(), Time.deltaTime, Time.unscaledDeltaTime);
        }

        public PlayerInputFrame ReadFrame()
        {
            Vector2 move = moveAction.ReadValue<Vector2>();
            Vector2 pointer = pointAction.ReadValue<Vector2>();
            bool dodgePressed = dodgeAction.WasPressedThisFrame();
            bool lightPressed = lightAttackAction != null && lightAttackAction.WasPressedThisFrame();
            bool heavyPressed = heavyAttackAction != null && heavyAttackAction.WasPressedThisFrame();

            // Batchmode editors have no focused window; focus clearing only applies to real input contexts.
            if (!Application.isFocused && !Application.isBatchMode)
            {
                move = Vector2.zero;
                pointer = new Vector2(-1f, -1f);
                dodgePressed = false;
                lightPressed = false;
                heavyPressed = false;
            }

            PlayerInputFrame frame = new PlayerInputFrame
            {
                Move = move,
                Pointer = pointer,
                DodgePressed = dodgePressed,
                LightAttackPressed = lightPressed,
                HeavyAttackPressed = heavyPressed,
            };
            return frame;
        }

        /// <summary>Legacy M1 signature. No attack edges are implied.</summary>
        public void Tick(Vector2 move, Vector2 pointerPixels, bool dodgePressed, float dt)
        {
            PlayerInputFrame frame = new PlayerInputFrame
            {
                Move = move,
                Pointer = pointerPixels,
                DodgePressed = dodgePressed,
            };
            Tick(frame, dt, dt);
        }

        /// <summary>Deterministic single step with unscaled time equal to dt.</summary>
        public void Tick(PlayerInputFrame frame, float dt)
        {
            Tick(frame, dt, dt);
        }

        /// <summary>
        /// One game-clock step. Hit-stop freezes simulation for its unscaled-time budget, then the
        /// remainder of the frame is simulated. Edge inputs arriving while frozen are latched once.
        /// </summary>
        public void Tick(PlayerInputFrame frame, float dt, float unscaledDt)
        {
            if (dt <= 0f || motor == null || dodge == null)
            {
                return;
            }
            if (combat != null && !combat.IsAlive)
            {
                return;
            }

            float simDt = dt;
            if (combat != null && combat.HitStop != null)
            {
                HitStop stop = combat.HitStop;
                if (stop.IsActive)
                {
                    float before = stop.Remaining;
                    float unscaled = unscaledDt > 0f ? unscaledDt : dt;
                    stop.Advance(unscaled);
                    float frozen = Mathf.Min(dt, before);
                    if (frozen > 0f)
                    {
                        frozenDodge |= frame.DodgePressed;
                        frozenLight |= frame.LightAttackPressed;
                        frozenHeavy |= frame.HeavyAttackPressed;
                        simDt = dt - frozen;
                    }
                }
            }

            if (simDt <= PlayerDodge.TimeEpsilon)
            {
                return;
            }

            if (frozenDodge || frozenLight || frozenHeavy)
            {
                frame.DodgePressed |= frozenDodge;
                frame.LightAttackPressed |= frozenLight;
                frame.HeavyAttackPressed |= frozenHeavy;
                frozenDodge = false;
                frozenLight = false;
                frozenHeavy = false;
            }

            bool dodgeActiveAtStart = dodge.IsDodging;

            if (combat != null)
            {
                if (!dodgeActiveAtStart)
                {
                    if (combat.IsAttacking)
                    {
                        UpdateAimDuringAttack(frame.Pointer);
                    }
                    else
                    {
                        UpdateAim(frame.Pointer);
                        latestAim = facing;
                    }
                }

                ResolveCombatInput(frame, dodgeActiveAtStart);
                SyncFacingToCombat();
                if (dodge.IsDodging)
                {
                    combat.ResetCombo();
                }
            }
            else if (!dodgeActiveAtStart)
            {
                UpdateAim(frame.Pointer);
                if (frame.DodgePressed)
                {
                    dodge.TryStart(new Vector3(frame.Move.x, 0f, frame.Move.y), facing);
                }
            }

            float remaining = simDt;
            bool aimRestoredAfterDodge = false;
            int guard = 0;

            while (remaining > PlayerDodge.TimeEpsilon && guard++ < 128)
            {
                if (dodge.IsDodging)
                {
                    float segment = Mathf.Min(remaining, dodge.RemainingDuration);
                    if (segment <= 0f)
                    {
                        dodge.Advance(remaining);
                        remaining = 0f;
                        continue;
                    }
                    motor.MoveStep(dodge.Direction * (dodge.Speed * segment), segment);
                    if (combat != null)
                    {
                        combat.Advance(segment, latestAim);
                    }
                    dodge.Advance(segment);
                    remaining -= segment;
                    continue;
                }

                if (dodgeActiveAtStart && !aimRestoredAfterDodge)
                {
                    // First normal control step after leaving dodge: aim control returns immediately.
                    aimRestoredAfterDodge = true;
                    UpdateAim(frame.Pointer);
                    latestAim = facing;
                    SyncFacingToCombat();
                }

                if (combat != null && combat.IsAttacking)
                {
                    float step = Mathf.Min(remaining, combat.TimeToNextBoundary());
                    if (step <= 0f)
                    {
                        combat.Advance(remaining, latestAim);
                        dodge.Advance(remaining);
                        SyncFacingToCombat();
                        remaining = 0f;
                        break;
                    }
                    float speed = combat.CurrentMoveSpeed;
                    if (speed > 0f)
                    {
                        Vector3 planar = PlayerMotor.PlanarInput(frame.Move);
                        motor.MoveStep(planar * (speed * step), step);
                    }
                    combat.Advance(step, latestAim);
                    dodge.Advance(step);
                    SyncFacingToCombat();
                    remaining -= step;
                    continue;
                }

                Vector3 idlePlanar = PlayerMotor.PlanarInput(frame.Move);
                motor.MoveStep(idlePlanar * (motor.Speed * (combat && combat.Run ? combat.Run.Build.MoveFactor : 1f) * remaining), remaining);
                if (combat != null)
                {
                    combat.Advance(remaining, latestAim);
                }
                dodge.Advance(remaining);
                remaining = 0f;
            }
        }

        private void ResolveCombatInput(PlayerInputFrame frame, bool dodgeActiveAtStart)
        {
            Vector3 moveDirection = new Vector3(frame.Move.x, 0f, frame.Move.y);
            if (frame.LightAttackPressed) LightPressCount++;
            if (frame.HeavyAttackPressed) HeavyPressCount++;
            if (frame.DodgePressed) DodgePressCount++;
            if (combat.IsAttacking)
            {
                if (frame.DodgePressed && !dodgeActiveAtStart && combat.CanCancelWithDodge)
                {
                    // Dodge cancellation consumes this input even when the roll is cooling down.
                    if (frame.LightAttackPressed) LightRejectedCount++;
                    if (frame.HeavyAttackPressed) HeavyRejectedBusyCount++;
                    if (dodge.TryStart(moveDirection, facing))
                    {
                        DodgeAcceptedCount++;
                        if (combat.Run) combat.Run.Build.ArmDodge();
                        combat.CancelAttack();
                        return;
                    }
                    DodgeRejectedCount++;
                    return;
                }
                if (frame.HeavyAttackPressed) HeavyRejectedBusyCount++;
                if (frame.DodgePressed && !dodgeActiveAtStart) DodgeRejectedCount++;
                if (frame.LightAttackPressed)
                {
                    bool wasBuffered = combat.HasBufferedLight;
                    combat.NotifyLightPressed();
                    if (!wasBuffered && combat.HasBufferedLight) LightBufferedCount++;
                    else LightRejectedCount++;
                }
                return;
            }

            if (dodgeActiveAtStart)
            {
                if (frame.HeavyAttackPressed) HeavyRejectedBusyCount++;
                if (frame.LightAttackPressed) LightRejectedCount++;
                if (frame.DodgePressed) DodgeRejectedCount++;
                return;
            }

            if (frame.DodgePressed && dodge.TryStart(moveDirection, facing))
            {
                DodgeAcceptedCount++;
                        if (combat.Run) combat.Run.Build.ArmDodge();
                if (frame.HeavyAttackPressed) HeavyRejectedBusyCount++;
                if (frame.LightAttackPressed) LightRejectedCount++;
                return;
            }
            if (frame.DodgePressed) DodgeRejectedCount++;
            if (frame.HeavyAttackPressed)
            {
                if (combat.TryBeginAttack(AttackKind.Heavy, latestAim))
                {
                    HeavyAcceptedCount++;
                    if (frame.LightAttackPressed) LightRejectedCount++;
                    return;
                }
                if (!combat.HeavyReady) HeavyRejectedCooldownCount++;
                else HeavyRejectedBusyCount++;
            }
            if (frame.LightAttackPressed)
            {
                if (combat.TryBeginNextLight(latestAim)) LightAcceptedCount++;
                else LightRejectedCount++;
            }
        }

        /// <summary>Full lab reset used by the R key. Restores position, facing, combat, dodge, hit-stop and input latches.</summary>
        public void ResetForLab(Vector3 position, Quaternion rotation)
        {
            bool controllerWasEnabled = motor != null && motor.Controller != null && motor.Controller.enabled;
            if (motor != null && motor.Controller != null)
            {
                motor.Controller.enabled = false;
            }
            transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            if (motor != null && motor.Controller != null)
            {
                motor.Controller.enabled = controllerWasEnabled;
            }

            facing = rotation * Vector3.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.000001f)
            {
                facing = Vector3.forward;
            }
            facing.Normalize();
            latestAim = facing;
            frozenDodge = false;
            frozenLight = false;
            frozenHeavy = false;
            if (combat != null)
            {
                combat.ResetState();
                if (combat.HitStop != null)
                {
                    combat.HitStop.ResetState();
                }
            }
            dodge?.ResetState();
            SetFacing(facing);
            if (initialized)
            {
                gameplayMap?.Enable();
            }
        }

        private void SyncFacingToCombat()
        {
            if (combat != null && combat.IsAttacking)
            {
                SetFacing(combat.LockedDirection);
            }
        }

        private bool TryReadAim(Vector2 pointerPixels, out Vector3 direction)
        {
            direction = facing;
            ResolveCamera();
            if (cachedCamera == null)
            {
                return false;
            }
            if (pointerPixels.x < 0f || pointerPixels.y < 0f ||
                pointerPixels.x > Screen.width || pointerPixels.y > Screen.height)
            {
                return false;
            }

            Ray ray = cachedCamera.ScreenPointToRay(new Vector3(pointerPixels.x, pointerPixels.y, 0f));
            return TryGetAim(ray, transform.position, out direction);
        }

        private void UpdateAim(Vector2 pointerPixels)
        {
            if (TryReadAim(pointerPixels, out Vector3 direction))
            {
                SetFacing(direction);
                latestAim = facing;
            }
        }

        /// <summary>While a swing is active only the pending aim is recorded; the sword never turns mid-swing.</summary>
        private void UpdateAimDuringAttack(Vector2 pointerPixels)
        {
            if (TryReadAim(pointerPixels, out Vector3 direction))
            {
                Vector3 planar = new Vector3(direction.x, 0f, direction.z);
                if (planar.sqrMagnitude > 0.000001f)
                {
                    latestAim = planar.normalized;
                }
            }
        }

        /// <summary>
        /// Intersects the ray with the horizontal plane through origin (ignores walls).
        /// Returns false and keeps the last valid facing when the target is too close or there is no forward hit.
        /// </summary>
        public bool TryGetAim(Ray ray, Vector3 origin, out Vector3 direction)
        {
            direction = facing;
            Plane plane = new Plane(Vector3.up, origin);
            if (!plane.Raycast(ray, out float enter))
            {
                return false;
            }

            Vector3 hit = ray.GetPoint(enter);
            Vector3 delta = hit - origin;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.1f * 0.1f)
            {
                return false;
            }

            direction = delta.normalized;
            return true;
        }

        private void SetFacing(Vector3 direction)
        {
            Vector3 planar = new Vector3(direction.x, 0f, direction.z);
            if (planar.sqrMagnitude < 0.000001f)
            {
                return;
            }
            facing = planar.normalized;
            if (visual != null)
            {
                float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
    }
}
