using UnityEngine;

namespace Ember
{
    public enum AttackKind
    {
        Light1 = 0,
        Light2 = 1,
        Light3 = 2,
        Heavy = 3
    }

    public enum CombatPhase
    {
        Idle = 0,
        Windup = 1,
        Active = 2,
        Recovery = 3
    }

    /// <summary>
    /// Attack state machine: three-step light chain, heavy attack with cooldown, dodge cancel after the active window,
    /// buffered chain input in the last 0.15s, and a single hit-stop request per swing on first successful hit.
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        public const float HeavyCooldown = 6f;
        public const float LightSpeed = 2.4f;
        public const float HeavySpeed = 0f;
        public const float RecoverySpeed = 3.6f;
        public const float ComboWindow = 0.25f;
        public const float BufferWindow = 0.15f;
        public const float TimeEpsilon = 0.00001f;

        [SerializeField] private AttackData[] attacks;
        [SerializeField] private MeleeHitDetector detector;
        [SerializeField] private SwordView swordView;
        [SerializeField] private HitFeedback hitFeedback;
        [SerializeField] private Health health;
        [SerializeField] private HitStop hitStop;

        private int attackIndex = -1;
        private AttackData currentData;
        private float elapsed;
        private Vector3 lockedDirection = Vector3.forward;
        private int swingId;
        private bool bufferedLight;
        private bool hitStopTriggeredThisSwing;
        private float heavyRemaining;
        private float comboWindowRemaining;
        private int nextComboIndex = -1;
        private bool subscribed;

        public CombatPhase Phase { get; private set; } = CombatPhase.Idle;
        public string AttackId => currentData != null ? currentData.AttackId : "None";
        public float Elapsed => elapsed;
        public event System.Action<int,string,bool> SwingStarted;
        public event System.Action<int,string> StrikeReleased;
        bool releaseSent;
        public RunDirector Run { get; set; }
        public void CarryCooldown(float seconds) => heavyRemaining = Mathf.Clamp(seconds, 0, HeavyCooldown);
        public int SwingId => swingId;
        public float HeavyRemaining => heavyRemaining;
        public bool HeavyReady => heavyRemaining <= TimeEpsilon;
        public bool IsAttacking => attackIndex >= 0 && currentData != null;
        public bool IsAlive => health == null || health.IsAlive;
        public int AttackIndex => attackIndex;
        public AttackData CurrentAttack => currentData;
        public Vector3 LockedDirection => lockedDirection;
        public HitStop HitStop => hitStop;
        public Health Health => health;
        public MeleeHitDetector Detector => detector;
        public SwordView SwordView => swordView;
        public HitFeedback HitFeedback => hitFeedback;
        public AttackData[] Attacks => attacks;
        public bool HasBufferedLight => bufferedLight;
        public float ComboWindowRemaining => comboWindowRemaining;
        public bool CanCancelWithDodge => IsAttacking && currentData != null && elapsed >= currentData.CancelPoint - TimeEpsilon;
        public float CurrentMoveSpeed
        {
            get
            {
                if (!IsAttacking || currentData == null)
                {
                    return 0f;
                }
                if (Phase == CombatPhase.Recovery)
                {
                    return RecoverySpeed;
                }
                return attackIndex == (int)AttackKind.Heavy ? HeavySpeed : LightSpeed;
            }
        }

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<Health>();
            }
        }

        private void OnEnable()
        {
            if (health == null)
            {
                health = GetComponent<Health>();
            }
            if (health != null && !subscribed)
            {
                health.Died += HandleOwnerDied;
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (health != null && subscribed)
            {
                health.Died -= HandleOwnerDied;
            }
            subscribed = false;
            if (IsAttacking)
            {
                CancelAttack();
            }
            else
            {
                ResetCombo();
            }
            if (detector != null)
            {
                detector.EndSwing();
            }
        }

        /// <summary>Starts an explicitly chosen attack when idle. Heavy is rejected while on cooldown.</summary>
        public bool TryBeginAttack(AttackKind kind, Vector3 aimDirection)
        {
            if (!IsAlive || IsAttacking || attacks == null || attacks.Length < 4)
            {
                return false;
            }
            int index = (int)kind;
            if (index < 0 || index >= attacks.Length || attacks[index] == null)
            {
                return false;
            }
            if (kind == AttackKind.Heavy && !HeavyReady)
            {
                return false;
            }
            if (kind == AttackKind.Heavy)
            {
                heavyRemaining = Run ? Run.Build.HeavySeconds : HeavyCooldown;
            }
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
            BeginSegment(index, aimDirection);
            return true;
        }

        /// <summary>Starts the next light attack: Light1, or the follow-up if the 0.25s combo window is still open.</summary>
        public bool TryBeginNextLight(Vector3 aimDirection)
        {
            if (!IsAlive || IsAttacking || attacks == null || attacks.Length < 4)
            {
                return false;
            }
            int index = (comboWindowRemaining > 0f && (nextComboIndex == 1 || nextComboIndex == 2)) ? nextComboIndex : 0;
            if (attacks[index] == null)
            {
                return false;
            }
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
            BeginSegment(index, aimDirection);
            return true;
        }

        /// <summary>Buffers a light-chain press during Light1/Light2 in the last 0.15s of the segment.</summary>
        public void NotifyLightPressed()
        {
            if (!IsAttacking || currentData == null || attackIndex < 0 || attackIndex > 1)
            {
                return;
            }
            if (elapsed < currentData.TotalDuration - BufferWindow - TimeEpsilon)
            {
                return;
            }
            bufferedLight = true;
        }

        /// <summary>Dodge cancel success: clears the current attack, combo window and buffered light input.</summary>
        public void CancelAttack()
        {
            if (detector != null)
            {
                detector.EndSwing();
            }
            attackIndex = -1;
            currentData = null;
            elapsed = 0f;
            Phase = CombatPhase.Idle;
            bufferedLight = false;
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
            if (swordView != null)
            {
                swordView.RenderIdle();
            }
        }

        public void ResetCombo()
        {
            bufferedLight = false;
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
        }

        /// <summary>Full lab reset: no attack, no combo, no cooldown, idle sword and visible sword.</summary>
        public void ResetState()
        {
            if (detector != null)
            {
                detector.EndSwing();
            }
            attackIndex = -1;
            currentData = null;
            elapsed = 0f;
            Phase = CombatPhase.Idle;
            bufferedLight = false;
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
            heavyRemaining = 0f;
            hitStopTriggeredThisSwing = false;
            if (swordView != null)
            {
                swordView.ResetView();
            }
        }

        public void Advance(float dt, Vector3 latestAim)
        {
            if (dt <= 0f)
            {
                return;
            }
            float left = dt;
            int guard = 0;
            while (left > 0f && guard++ < 128)
            {
                if (!IsAttacking)
                {
                    float idleStep = left;
                    if (heavyRemaining > 0f)
                    {
                        heavyRemaining = Mathf.Max(0f, heavyRemaining - idleStep);
                    }
                    if (comboWindowRemaining > 0f)
                    {
                        comboWindowRemaining = Mathf.Max(0f, comboWindowRemaining - idleStep);
                        if (comboWindowRemaining <= 0f)
                        {
                            nextComboIndex = -1;
                        }
                    }
                    left = 0f;
                    break;
                }

                AttackData data = currentData;
                float total = data.TotalDuration;
                float windup = data.Windup;
                float activeEnd = windup + data.Active;
                float toBoundary = ComputeTimeToNextBoundary();
                float step = Mathf.Min(left, Mathf.Max(0f, toBoundary));
                float prev = elapsed;
                if (step > 0f)
                {
                    elapsed = Mathf.Min(total, elapsed + step);
                    heavyRemaining = Mathf.Max(0f, heavyRemaining - step);
                    left -= step;
                }

                // Sample every step whose interval [prev, elapsed] intersects [windup, activeEnd).
                if (prev < activeEnd - TimeEpsilon && elapsed >= windup - TimeEpsilon)
                {
                    if(!releaseSent){
                        releaseSent=true;
                        StrikeReleased?.Invoke(swingId,data.AttackId);
                    }
                    int applied = 0;
                    if (detector != null && detector.OwnerRoot != null)
                    {
                        applied = detector.Sample(detector.OwnerRoot.position, lockedDirection, data);
                    }
                    if (applied > 0 && !hitStopTriggeredThisSwing && hitStop != null)
                    {
                        hitStop.Request(data.HitStopSeconds);
                        hitStopTriggeredThisSwing = true;
                    }
                }

                if (elapsed >= total - TimeEpsilon || step <= 0f)
                {
                    elapsed = total;
                    bool chained = false;
                    if (attackIndex >= 0 && attackIndex < 2 && bufferedLight && attacks != null)
                    {
                        int next = attackIndex + 1;
                        if (next < attacks.Length && attacks[next] != null)
                        {
                            chained = true;
                            BeginSegment(next, latestAim, true);
                        }
                    }
                    if (chained)
                    {
                        continue;
                    }

                    if (attackIndex == 0 || attackIndex == 1)
                    {
                        nextComboIndex = attackIndex + 1;
                        comboWindowRemaining = ComboWindow;
                    }
                    else
                    {
                        nextComboIndex = -1;
                        comboWindowRemaining = 0f;
                    }
                    if (detector != null)
                    {
                        detector.EndSwing();
                    }
                    attackIndex = -1;
                    currentData = null;
                    elapsed = 0f;
                    Phase = CombatPhase.Idle;
                    bufferedLight = false;
                    if (swordView != null)
                    {
                        swordView.RenderIdle();
                    }
                    continue;
                }

                Phase = ComputePhase(elapsed);
                if (swordView != null)
                {
                    swordView.Render(currentData, attackIndex, Phase, elapsed, lockedDirection);
                }
            }
        }

        /// <summary>Overload kept for callers that do not resample aim; keeps the locked direction.</summary>
        public void Advance(float dt)
        {
            Advance(dt, lockedDirection);
        }

        /// <summary>Time from the current elapsed to the next segment boundary (windup end, active end, total).</summary>
        public float TimeToNextBoundary()
        {
            return IsAttacking ? ComputeTimeToNextBoundary() : 0f;
        }

        private float ComputeTimeToNextBoundary()
        {
            AttackData data = currentData;
            float windup = data.Windup;
            float activeEnd = windup + data.Active;
            float total = data.TotalDuration;
            if (elapsed < windup - TimeEpsilon)
            {
                return windup - elapsed;
            }
            if (elapsed < activeEnd - TimeEpsilon)
            {
                return activeEnd - elapsed;
            }
            return Mathf.Max(0f, total - elapsed);
        }

        private CombatPhase ComputePhase(float t)
        {
            AttackData data = currentData;
            float windup = data.Windup;
            float activeEnd = windup + data.Active;
            if (t < windup - TimeEpsilon)
            {
                return CombatPhase.Windup;
            }
            if (t < activeEnd - TimeEpsilon)
            {
                return CombatPhase.Active;
            }
            if (t < data.TotalDuration - TimeEpsilon)
            {
                return CombatPhase.Recovery;
            }
            return CombatPhase.Idle;
        }

        private void BeginSegment(int index, Vector3 aimDirection, bool viaBuffer = false)
        {
            attackIndex = index;
            currentData = Run ? Run.Prepare(attacks[index], index) : attacks[index];
            elapsed = 0f;
            Phase = CombatPhase.Windup;
            bufferedLight = false;
            hitStopTriggeredThisSwing = false;
            comboWindowRemaining = 0f;
            nextComboIndex = -1;

            Vector3 planar = new Vector3(aimDirection.x, 0f, aimDirection.z);
            lockedDirection = planar.sqrMagnitude > 0.000001f ? planar.normalized : Vector3.forward;
            releaseSent=false;
            swingId++;
            SwingStarted?.Invoke(swingId, AttackId, viaBuffer);
            if (detector != null)
            {
                detector.BeginSwing(swingId);
            }
            if (swordView != null)
            {
                swordView.Render(currentData, attackIndex, Phase, elapsed, lockedDirection);
            }
        }

        private void HandleOwnerDied()
        {
            if (detector != null)
            {
                detector.EndSwing();
            }
            attackIndex = -1;
            currentData = null;
            elapsed = 0f;
            Phase = CombatPhase.Idle;
            bufferedLight = false;
            comboWindowRemaining = 0f;
            nextComboIndex = -1;
            if (swordView != null)
            {
                swordView.SetHidden(true);
            }
        }
    }
}
