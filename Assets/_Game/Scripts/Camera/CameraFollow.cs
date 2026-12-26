using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Fixed-orientation orthographic follow camera with critically damped position smoothing.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float distance = 18f;
        [SerializeField, Min(0.01f)] private float smoothTime = 0.10f;
        [SerializeField] private Vector3 fixedRotation = new Vector3(55f, 0f, 0f);
        [SerializeField] private bool autoFollow = true;

        private Vector3 velocity;
        private Quaternion rotation = Quaternion.identity;

        public float Distance => distance;
        public float SmoothTime => smoothTime;
        public Vector3 FixedRotation => fixedRotation;
        public bool HasTarget => target != null;

        public bool AutoFollow
        {
            get => autoFollow;
            set => autoFollow = value;
        }

        public Vector3 IdealPosition => target != null ? target.position - rotation * Vector3.forward * distance : transform.position;

        private void Awake()
        {
            rotation = Quaternion.Euler(fixedRotation);
            velocity = Vector3.zero;
            transform.rotation = rotation;
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void OnEnable()
        {
            velocity = Vector3.zero;
        }

        private void OnDisable()
        {
            velocity = Vector3.zero;
        }

        /// <summary>
        /// Places the camera at the ideal position immediately and clears smoothing velocity.
        /// </summary>
        public void SnapToTarget()
        {
            rotation = Quaternion.Euler(fixedRotation);
            velocity = Vector3.zero;
            transform.rotation = rotation;
            if (target != null)
            {
                transform.position = target.position - rotation * Vector3.forward * distance;
            }
        }

        /// <summary>
        /// Explicit-step variant used by LateUpdate and by tests.
        /// </summary>
        public void Step(float dt)
        {
            if (target == null)
            {
                return;
            }
            dt = Mathf.Max(0f, dt);
            rotation = Quaternion.Euler(fixedRotation);
            transform.rotation = rotation;
            Vector3 ideal = target.position - rotation * Vector3.forward * distance;
            transform.position = Vector3.SmoothDamp(transform.position, ideal, ref velocity, smoothTime, Mathf.Infinity, dt);
        }

        private void LateUpdate()
        {
            if (!autoFollow)
            {
                return;
            }
            Step(Time.deltaTime);
        }
    }
}
