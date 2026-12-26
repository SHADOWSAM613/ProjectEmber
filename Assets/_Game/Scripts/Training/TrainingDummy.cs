using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Target dummy: death disables its colliders and lets the visual fall; reset restores HP, colliders and visuals.
    /// </summary>
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private HitFeedback feedback;
        [SerializeField] private Transform visual;
        [SerializeField] private Collider[] targetColliders;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation = Quaternion.identity;
        private bool fallen;
        private bool subscribed;

        public Health Health => health;
        public HitFeedback Feedback => feedback;
        public bool IsFallen => fallen;
        public Collider[] TargetColliders => targetColliders;

        private void Awake()
        {
            CaptureBase();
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
                health.Died += OnDied;
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (health != null && subscribed)
            {
                health.Died -= OnDied;
            }
            subscribed = false;
        }

        private void CaptureBase()
        {
            if (visual != null && baseLocalRotation == Quaternion.identity)
            {
                baseLocalPosition = visual.localPosition;
                baseLocalRotation = visual.localRotation;
            }
        }

        private void OnDied()
        {
            fallen = true;
            SetCollidersEnabled(false);
        }

        private void Update()
        {
            if (!fallen || visual == null)
            {
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }
            Quaternion target = baseLocalRotation * Quaternion.Euler(80f, 0f, 0f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, target, 1f - Mathf.Exp(-12f * dt));
        }

        public void ResetDummy()
        {
            if (health != null)
            {
                health.ResetToFull();
            }
            fallen = false;
            SetCollidersEnabled(true);
            if (visual != null)
            {
                visual.localPosition = baseLocalPosition;
                visual.localRotation = baseLocalRotation;
            }
            if (feedback != null)
            {
                feedback.ResetFeedback();
            }
        }

        private void SetCollidersEnabled(bool value)
        {
            if (targetColliders == null)
            {
                return;
            }
            for (int i = 0; i < targetColliders.Length; i++)
            {
                if (targetColliders[i] != null)
                {
                    targetColliders[i].enabled = value;
                }
            }
        }
    }
}
