using System.Collections.Generic;
using UnityEngine;

namespace GravJump
{
    /// <summary>
    /// 2D n-body gravity. Every body attracts every other body with F = G * m1 * m2 / r^2.
    /// A star is marked <see cref="isStatic"/>: it pulls the others but is not pulled itself.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public class GravityBody : MonoBehaviour
    {
        /// <summary>Gravitational constant of the simulation, in scene units per second.</summary>
        public static float G = 1f;

        static readonly List<GravityBody> bodies = new List<GravityBody>();

        [Tooltip("Gravitational mass. A star is thousands, a planet tens.")]
        [Min(0f)] public float gravityMass = 10f;

        [Tooltip("The body stays where it is and only attracts the others (a star).")]
        public bool isStatic;

        [Tooltip("Closest distance used for the force, so two bodies never get infinite force.")]
        [Min(0.01f)] public float minDistance = 0.3f;

        public Rigidbody2D Body { get; private set; }

        void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Body.gravityScale = 0f;
        }

        void OnEnable()
        {
            if (!bodies.Contains(this)) bodies.Add(this);
        }

        void OnDisable() => bodies.Remove(this);

        void FixedUpdate()
        {
            if (isStatic || Body == null) return;

            Vector2 position = transform.position;

            // Evaluate the pull at the middle of the step (velocity-Verlet style). Unity integrates
            // positions with the velocity at the start of the step, and sampling the force there pumps
            // energy into orbits; the midpoint keeps them far steadier over minutes.
            Vector2 predicted = position + Body.linearVelocity * (Time.fixedDeltaTime * 0.5f);

            for (int i = 0; i < bodies.Count; i++)
            {
                GravityBody other = bodies[i];
                if (other == null || other == this) continue;

                Vector2 delta = (Vector2)other.transform.position - predicted;
                float distance = Mathf.Max(delta.magnitude, minDistance);
                float acceleration = G * other.gravityMass / (distance * distance);

                Body.AddForce(delta / distance * (acceleration * Body.mass));
            }
        }

        /// <summary>Speed of a circular orbit of the given radius around a body of the given mass.</summary>
        public static float CircularSpeed(float centralMass, float radius)
        {
            return Mathf.Sqrt(G * centralMass / Mathf.Max(radius, 0.001f));
        }

        /// <summary>Sideways velocity that keeps <paramref name="position"/> on a circular orbit.</summary>
        public static Vector2 CircularVelocity(Vector2 center, float centralMass, Vector2 position, float direction)
        {
            Vector2 radius = position - center;
            if (radius.sqrMagnitude < 1e-6f) return Vector2.zero;

            float sign = direction < 0f ? -1f : 1f;
            return Vector2.Perpendicular(radius.normalized) * (CircularSpeed(centralMass, radius.magnitude) * sign);
        }
    }
}
