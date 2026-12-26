using System.Collections.Generic;
using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Visual-only presentation of the sword, the swing sector and the trail.
    /// A unit-radius arc mesh is built once per rounded angle and scaled to the attack radius.
    /// </summary>
    public sealed class SwordView : MonoBehaviour
    {
        private static readonly Dictionary<int, Mesh> ArcMeshCache = new Dictionary<int, Mesh>();

        [SerializeField] private Transform visual;
        [SerializeField] private Transform swordPivot;
        [SerializeField] private Transform sword;
        [SerializeField] private Transform arc;
        [SerializeField] private MeshFilter arcMeshFilter;
        [SerializeField] private MeshRenderer arcRenderer;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private LineRenderer arcEdge;
        [SerializeField] private Material arcFillNormal;
        [SerializeField] private Material arcFillDebug;

        public Material PlayFill { get; set; }
        public bool EmberHeavy { get; set; }
        public Transform SwordPivot => swordPivot;
        public Transform Arc => arc;
        public MeshRenderer ArcRenderer => arcRenderer;
        public LineRenderer ArcEdge => arcEdge;
        public TrailRenderer Trail => trail;
        public bool DebugOverlay { get; set; }
        public bool IsArcVisible => arcRenderer != null && arcRenderer.enabled;
        public bool IsArcEdgeVisible => arcEdge != null && arcEdge.enabled;
        public bool IsSwordVisible => swordPivot != null && swordPivot.gameObject.activeSelf;
        public float CurrentArcAngle { get; private set; }
        public float CurrentArcRadius { get; private set; }
        public Material CurrentArcMaterial => arcRenderer != null ? arcRenderer.sharedMaterial : null;
        public Material ArcFillNormal => arcFillNormal;
        public Material ArcFillDebug => arcFillDebug;
        public float CurrentArcAlpha => arcRenderer != null && arcRenderer.sharedMaterial != null
            ? arcRenderer.sharedMaterial.GetColor("_BaseColor").a
            : 0f;

        public void Render(AttackData data, int attackIndex, CombatPhase phase, float elapsed, Vector3 lockedDirection)
        {
            if (data == null || swordPivot == null)
            {
                return;
            }

            float windup = data.Windup;
            float active = data.Active;
            float recovery = data.Recovery;
            float halfAngle = data.AngleDegrees * 0.5f;
            float pitch = 0f;
            float yaw = 0f;
            float trailEmission = 0f;

            switch (phase)
            {
                case CombatPhase.Windup:
                {
                    float p = windup > 0f ? Mathf.Clamp01(elapsed / windup) : 1f;
                    pitch = -70f * (1f - (1f - p) * (1f - p));
                    yaw = 0f;
                    break;
                }
                case CombatPhase.Active:
                {
                    float u = active > 0f ? Mathf.Clamp01((elapsed - windup) / active) : 1f;
                    pitch = data.Pattern == AttackData.SwingPattern.Wide ? -20f : (data.Pattern == AttackData.SwingPattern.FullCircle ? -10f : -15f);
                    switch (data.Pattern)
                    {
                        case AttackData.SwingPattern.RightToLeft:
                            yaw = Mathf.Lerp(halfAngle, -halfAngle, u);
                            break;
                        default:
                            yaw = Mathf.Lerp(-halfAngle, halfAngle, u);
                            break;
                    }
                    break;
                }
                case CombatPhase.Recovery:
                {
                    float u = recovery > 0f ? Mathf.Clamp01((elapsed - windup - active) / recovery) : 1f;
                    float ease = u * u * (3f - 2f * u);
                    float endYaw = data.Pattern == AttackData.SwingPattern.RightToLeft ? -halfAngle : halfAngle;
                    if (data.Pattern == AttackData.SwingPattern.FullCircle)
                    {
                        endYaw = halfAngle;
                    }
                    yaw = Mathf.Lerp(endYaw, 0f, ease);
                    pitch = Mathf.Lerp(-15f, 0f, ease);
                    break;
                }
            }

            // Presentation only. Neither the arc nor the detector follows the blade pose.
            if(EmberHeavy && attackIndex==3){
                if(phase==CombatPhase.Windup){
                    float q=Mathf.Clamp01(elapsed/windup);
                    yaw=-153f*Mathf.SmoothStep(0,1,Mathf.Min(q*1.28f,1))-27f*Mathf.Pow(q,6);
                    pitch=-48f*Mathf.Sin(q*Mathf.PI)-8*q;
                }else if(phase==CombatPhase.Active){
                    float q=Mathf.Clamp01((elapsed-windup)/active);
                    yaw=-180+360*(1-(1-q)*(1-q));
                    pitch=-8+18*Mathf.Sin(q*Mathf.PI);
                }else if(phase==CombatPhase.Recovery){
                    float q=Mathf.Clamp01((elapsed-windup-active)/recovery);
                    yaw=180+180*Mathf.SmoothStep(0,1,q);
                    pitch=-8*(1-q);
                }
            }
            bool activeNow = phase == CombatPhase.Active;
            if (swordPivot != null)
            {
                swordPivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (arc != null)
            {
                float yawDir = Mathf.Atan2(lockedDirection.x, lockedDirection.z) * Mathf.Rad2Deg;
                arc.localRotation = Quaternion.Euler(0f, yawDir, 0f);
                arc.localScale = new Vector3(data.Radius, 1f, data.Radius);
                CurrentArcAngle = data.AngleDegrees;
                CurrentArcRadius = data.Radius;
            }

            if (arcRenderer != null)
            {
                if (arcMeshFilter != null)
                {
                    Mesh mesh = GetArcMesh(data.AngleDegrees);
                    if (arcMeshFilter.sharedMesh != mesh)
                    {
                        arcMeshFilter.sharedMesh = mesh;
                    }
                }
                arcRenderer.enabled = activeNow;
                if (arcFillNormal != null && arcFillDebug != null)
                {
                    arcRenderer.sharedMaterial = DebugOverlay ? arcFillDebug : (PlayFill ? PlayFill : arcFillNormal);
                }
            }

            if (arcEdge != null)
            {
                if (activeNow)
                {
                    UpdateArcEdge(data.AngleDegrees);
                }
                arcEdge.enabled = activeNow;
            }

            if (trail != null)
            {
                trailEmission = activeNow ? 1f : 0f;
                trail.emitting = trailEmission > 0f;
                if (!activeNow)
                {
                    trail.Clear();
                }
            }
        }

        public void RenderIdle()
        {
            if (swordPivot != null)
            {
                swordPivot.localRotation = Quaternion.identity;
            }
            if (arcRenderer != null)
            {
                arcRenderer.enabled = false;
            }
            if (arcEdge != null)
            {
                arcEdge.enabled = false;
            }
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        public void SetHidden(bool hidden)
        {
            if (swordPivot != null)
            {
                swordPivot.gameObject.SetActive(!hidden);
            }
            if (hidden)
            {
                if (arcRenderer != null)
                {
                    arcRenderer.enabled = false;
                }
                if (arcEdge != null)
                {
                    arcEdge.enabled = false;
                }
                if (trail != null)
                {
                    trail.emitting = false;
                    trail.Clear();
                }
            }
        }

        public void ResetView()
        {
            SetHidden(false);
            RenderIdle();
        }

        private void UpdateArcEdge(float angleDegrees)
        {
            float angle = Mathf.Clamp(angleDegrees, 1f, 360f);
            int segments = Mathf.Max(2, Mathf.CeilToInt(angle / 10f));
            float halfRad = angle * 0.5f * Mathf.Deg2Rad;
            float totalRad = angle * Mathf.Deg2Rad;
            Vector3[] positions = new Vector3[segments + 3];
            int count = 0;
            for (int i = 0; i <= segments; i++)
            {
                float a = -halfRad + totalRad * (i / (float)segments);
                positions[count++] = new Vector3(Mathf.Sin(a), 0.02f, Mathf.Cos(a));
            }
            positions[count++] = new Vector3(0f, 0.02f, 0f);
            positions[count] = positions[0];
            arcEdge.positionCount = count + 1;
            arcEdge.SetPositions(positions);
            arcEdge.loop = false;
            arcEdge.useWorldSpace = false;
            arcEdge.widthMultiplier = 0.035f;
            arcEdge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arcEdge.receiveShadows = false;
        }

        private static Mesh GetArcMesh(float angleDegrees)
        {
            float angle = Mathf.Clamp(angleDegrees, 1f, 360f);
            int key = Mathf.RoundToInt(angle * 10f);
            if (ArcMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            int segments = Mathf.Max(1, Mathf.CeilToInt(angle / 5f));
            float halfRad = angle * 0.5f * Mathf.Deg2Rad;
            float totalRad = angle * Mathf.Deg2Rad;
            Vector3[] vertices = new Vector3[segments + 2];
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = -halfRad + totalRad * (i / (float)segments);
                vertices[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }

            int[] triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            Vector3[] normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.up;
            }

            Mesh mesh = new Mesh { name = "SwingArc_" + key, hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            ArcMeshCache[key] = mesh;
            return mesh;
        }
    }
}
