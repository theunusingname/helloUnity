using UnityEngine;

namespace GravJump
{
    /// <summary>
    /// On start, gives the body the sideways speed of a stable circular orbit around its star.
    /// Orbit radius comes from where the body sits in the scene, so scenes can be tuned by dragging.
    /// </summary>
    [RequireComponent(typeof(GravityBody))]
    public class CircularOrbit : MonoBehaviour
    {
        [Tooltip("The body to orbit around.")]
        public GravityBody center;

        [Tooltip("+1 or -1 for the direction of the orbit.")]
        public float direction = 1f;

        [Tooltip("Velocity of the frame the center moves in, e.g. the orbital velocity of a planet you start around.")]
        public Vector2 frameVelocity;

        void Start()
        {
            GravityBody self = GetComponent<GravityBody>();
            if (center == null || self == null || self.Body == null) return;

            self.Body.linearVelocity = GravityBody.CircularVelocity(
                center.transform.position, center.gravityMass, transform.position, direction) + frameVelocity;
        }
    }
}
