using UnityEngine;

namespace GravJump
{
    /// <summary>
    /// Keeps a body on an exact circular orbit around its center. The angle advances at the
    /// Kepler rate w = sqrt(G * M / r^3), so the orbit never decays no matter how long the game runs.
    /// Gravity itself still comes from <see cref="GravityBody"/>, so ships and debris feel these planets.
    /// </summary>
    [DisallowMultipleComponent]
    public class OrbitBody : MonoBehaviour
    {
        [Tooltip("Body to orbit around. The world origin is used when empty.")]
        public Transform center;

        [Min(0.01f)] public float radius = 8f;

        [Tooltip("Starting angle around the center, in degrees.")]
        public float startAngle;

        [Tooltip("+1 or -1 for the direction of the orbit.")]
        public float direction = 1f;

        [Tooltip("Gravitational mass of the body in the middle.")]
        [Min(0f)] public float centralMass = 5000f;

        float angle;

        void Awake()
        {
            angle = startAngle * Mathf.Deg2Rad;
            Apply();
        }

        void FixedUpdate()
        {
            float omega = Mathf.Sqrt(GravityBody.G * centralMass / (radius * radius * radius));
            angle += omega * direction * Time.fixedDeltaTime;
            Apply();
        }

        void Apply()
        {
            Vector3 origin = center != null ? center.position : Vector3.zero;
            transform.position = new Vector3(
                origin.x + Mathf.Cos(angle) * radius,
                origin.y + Mathf.Sin(angle) * radius,
                origin.z);
        }

        /// <summary>Current speed along the orbit, for anything that needs to match it.</summary>
        public float Speed => GravityBody.CircularSpeed(centralMass, radius);

        /// <summary>Orbital period in seconds.</summary>
        public float Period => 2f * Mathf.PI * radius / Mathf.Max(Speed, 0.001f);
    }
}
