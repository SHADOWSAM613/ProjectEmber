using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Broad-phase by target layer, then XZ radius + cone + chest-height line-of-sight test.
    /// Each swing requests damage from a target at most once, deduplicated by root Health.
    /// </summary>
    public sealed class MeleeHitDetector : MonoBehaviour
    {
        public event Action<DamageInfo> Confirmed;
        private const float Epsilon = 0.00001f;

        [SerializeField] private Transform ownerRoot;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private LayerMask blockerMask = 1;
        [SerializeField] private float chestHeight = 1.2f;
        [SerializeField] private float broadMargin = 1.5f;

        private readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
        private readonly List<RaycastHit> blockers = new List<RaycastHit>(8);
        private int currentSwingId = -1;
        private bool active;
        private int appliedThisSwing;

        public Transform OwnerRoot => ownerRoot;
        public int CurrentSwingId => currentSwingId;
        public int AppliedThisSwing => appliedThisSwing;
        public bool HasActiveSwing => active;
        public LayerMask TargetMask => targetMask;
        public LayerMask BlockerMask => blockerMask;

        private void Awake()
        {
            if (ownerRoot == null)
            {
                ownerRoot = transform;
            }
        }

        private void OnDisable()
        {
            EndSwing();
        }

        public void BeginSwing(int id)
        {
            currentSwingId = id;
            active = true;
            appliedThisSwing = 0;
            hitThisSwing.Clear();
        }

        public void EndSwing()
        {
            active = false;
            currentSwingId = -1;
            hitThisSwing.Clear();
        }

        /// <summary>
        /// origin is the attacker root position (feet); forward is the locked attack direction on XZ.
        /// Returns the number of successful health deductions (not the number of candidates).
        /// </summary>
        public int Sample(Vector3 origin, Vector3 forward, AttackData data)
        {
            if (!active || data == null || ownerRoot == null || targetMask.value == 0)
            {
                return 0;
            }

            Vector3 fwd = new Vector3(forward.x, 0f, forward.z);
            if (fwd.sqrMagnitude < 0.000001f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();

            Vector3 queryCenter = new Vector3(origin.x, origin.y + chestHeight, origin.z);
            float broadRadius = data.Radius + broadMargin;
            // OverlapSphere returns all overlaps (no fixed-size buffer), so no candidate is silently dropped.
            Collider[] candidates = Physics.OverlapSphere(queryCenter, broadRadius, targetMask, QueryTriggerInteraction.Collide);
            if (candidates == null || candidates.Length == 0)
            {
                return 0;
            }

            int applied = 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                Collider col = candidates[i];
                if (col == null)
                {
                    continue;
                }
                Health target = col.GetComponentInParent<Health>();
                if (target == null)
                {
                    continue;
                }
                Transform targetRoot = target.transform;
                if (IsSelfOrChild(targetRoot, ownerRoot) || IsSelfOrChild(ownerRoot, targetRoot))
                {
                    continue;
                }
                if (hitThisSwing.Contains(target))
                {
                    continue;
                }

                Vector3 delta = targetRoot.position - origin;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > data.Radius + Epsilon)
                {
                    continue;
                }
                if (data.AngleDegrees < 359.999f && distance > 0.0001f)
                {
                    float cosHalf = Mathf.Cos(data.AngleDegrees * 0.5f * Mathf.Deg2Rad);
                    float dot = Vector3.Dot(fwd, delta / distance);
                    if (dot < cosHalf - Epsilon)
                    {
                        continue;
                    }
                }

                Vector3 from = origin + Vector3.up * chestHeight;
                Vector3 to = targetRoot.position + Vector3.up * chestHeight;
                if (IsBlocked(from, to, targetRoot))
                {
                    continue;
                }

                hitThisSwing.Add(target);
                DamageInfo hit = new DamageInfo(ownerRoot.gameObject, currentSwingId, data.AttackId, data.Damage, targetRoot.position, fwd);
                if (target.TryApplyDamage(in hit))
                {
                    applied++;
                    appliedThisSwing++;
                    Confirmed?.Invoke(hit);
                }
            }
            return applied;
        }

        private static bool IsSelfOrChild(Transform candidate, Transform root)
        {
            return candidate == root || candidate.IsChildOf(root);
        }

        private bool IsBlocked(Vector3 from, Vector3 to, Transform targetRoot)
        {
            Vector3 dir = to - from;
            float length = dir.magnitude;
            if (length <= 0.0001f || blockerMask.value == 0)
            {
                return false;
            }

            blockers.Clear();
            RaycastHit[] hits = Physics.RaycastAll(from, dir / length, length, blockerMask, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0)
            {
                return false;
            }
            blockers.AddRange(hits);
            blockers.Sort(static (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < blockers.Count; i++)
            {
                Collider col = blockers[i].collider;
                if (col == null || col.isTrigger)
                {
                    continue;
                }
                Transform t = col.transform;
                if (IsSelfOrChild(t, ownerRoot) || IsSelfOrChild(t, targetRoot))
                {
                    continue;
                }
                // Floor lies far below the chest-height line in this arena; any other non-trigger hit blocks.
                return true;
            }
            return false;
        }
    }
}
