using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Moves the CharacterController. The only place that changes the player root position directly.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField, Min(0.01f)] private float speed = 6f;
        [SerializeField, Min(0f)] private float groundStick = 2f;

        public float Speed => speed;
        public float GroundStick => groundStick;
        public CharacterController Controller => characterController;

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }
        }

        /// <summary>
        /// Maps a 2D input to world XZ and limits its length to one.
        /// </summary>
        public static Vector3 PlanarInput(Vector2 input)
        {
            Vector3 planar = new Vector3(input.x, 0f, input.y);
            float magnitude = planar.magnitude;
            if (magnitude > 1f)
            {
                planar /= magnitude;
            }
            return planar;
        }

        /// <summary>
        /// One CharacterController.Move call per segment with downward ground stick included.
        /// </summary>
        public CollisionFlags MoveStep(Vector3 horizontalDelta, float seconds)
        {
            if (characterController == null || !characterController.enabled)
            {
                return CollisionFlags.None;
            }

            Vector3 delta = horizontalDelta;
            delta.y = -groundStick * Mathf.Max(0f, seconds);
            return characterController.Move(delta);
        }
    }
}
