using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Purely visual hit feedback: brief flash, small recoil and a tint when dead.
    /// Uses MaterialPropertyBlock only, so no shared material asset is modified.
    /// </summary>
    public sealed class HitFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private MaterialPropertyBlock Block => block ?? (block = new MaterialPropertyBlock());

        [SerializeField] private Transform visual;
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Health health;
        [SerializeField, Min(0.001f)] private float flashDuration = 0.08f;
        [SerializeField, Min(0f)] private float recoilDistance = 0.12f;
        [SerializeField, Min(0.001f)] private float recoilDuration = 0.16f;

        private Vector3 baseLocalPosition;
        private Vector3 recoilOffset;
        private float flashRemaining;
        private float recoilRemaining;
        private bool dead;
        private bool initializedBase;
        private bool subscribed;

        private void Awake()
        {
            CaptureBase();
        }

        private void OnEnable()
        {
            CaptureBase();
            if (health == null)
            {
                health = GetComponent<Health>();
            }
            if (health != null && !subscribed)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (health != null && subscribed)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
            subscribed = false;
        }

        private void CaptureBase()
        {
            if (initializedBase || visual == null)
            {
                return;
            }
            baseLocalPosition = visual.localPosition;
            initializedBase = true;
        }

        private void OnDamaged(DamageInfo hit, int applied)
        {
            if (dead)
            {
                return;
            }
            flashRemaining = flashDuration;
            recoilRemaining = recoilDuration;
            Vector3 planar = new Vector3(hit.direction.x, 0f, hit.direction.z);
            if (planar.sqrMagnitude < 0.000001f)
            {
                planar = Vector3.forward;
            }
            recoilOffset = planar.normalized * recoilDistance;
            if (visual != null)
            {
                visual.localPosition = baseLocalPosition + recoilOffset;
            }
            ApplyFlash();
        }

        private void OnDied()
        {
            dead = true;
            flashRemaining = 0f;
            recoilRemaining = 0f;
            if (visual != null)
            {
                visual.localPosition = baseLocalPosition;
            }
            ApplyDeadTint();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || dead || !initializedBase)
            {
                return;
            }
            if (flashRemaining > 0f)
            {
                flashRemaining -= dt;
                if (flashRemaining <= 0f)
                {
                    flashRemaining = 0f;
                    ClearPropertyBlock();
                }
            }
            if (recoilRemaining > 0f && visual != null)
            {
                recoilRemaining -= dt;
                if (recoilRemaining <= 0f)
                {
                    recoilRemaining = 0f;
                    visual.localPosition = baseLocalPosition;
                }
                else
                {
                    float k = Mathf.Clamp01(recoilRemaining / recoilDuration);
                    visual.localPosition = baseLocalPosition + recoilOffset * k;
                }
            }
        }

        /// <summary>Clears all hit/death visuals and restores the base local position.</summary>
        public void ResetFeedback()
        {
            CaptureBase();
            dead = false;
            flashRemaining = 0f;
            recoilRemaining = 0f;
            recoilOffset = Vector3.zero;
            if (visual != null)
            {
                visual.localPosition = baseLocalPosition;
            }
            ClearPropertyBlock();
        }

        private void ApplyFlash()
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }
                Block.Clear();
                Block.SetColor(BaseColorId, Color.white);
                Block.SetColor(EmissionColorId, new Color(1f, 1f, 1f) * 2f);
                r.SetPropertyBlock(Block);
            }
        }

        private void ApplyDeadTint()
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }
                Block.Clear();
                Block.SetColor(BaseColorId, new Color(0.16f, 0.16f, 0.18f, 1f));
                Block.SetColor(EmissionColorId, Color.black);
                r.SetPropertyBlock(Block);
            }
        }

        private void ClearPropertyBlock()
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }
        }
    }
}
