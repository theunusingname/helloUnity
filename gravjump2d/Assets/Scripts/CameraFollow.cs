using UnityEngine;

namespace GravJump
{
    /// <summary>
    /// Smoothly follows the target and zooms to frame big bodies (planets / star) that are close,
    /// while keeping a tight view in open space so the ship stays readable.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;

        [Tooltip("Ortho size when no big body is nearby.")]
        public float baseViewSize = 120f;

        [Tooltip("Never zoom out past this, so the ship does not become a speck.")]
        public float maxViewSize = 300f;

        [Tooltip("Bodies (planets + star) used to frame the view.")]
        public Transform[] bodies;

        public float damping = 3f;
        public float zoomDamping = 2f;

        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            float follow = 1f - Mathf.Exp(-damping * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, goal, follow);

            if (cam == null || !cam.orthographic) return;

            float desired = baseViewSize;
            if (bodies != null)
            {
                Vector2 ship = target.position;
                for (int i = 0; i < bodies.Length; i++)
                {
                    Transform body = bodies[i];
                    if (body == null) continue;

                    float radius = body.lossyScale.x * 1.28f;
                    float distance = Vector2.Distance(ship, (Vector2)body.position);
                    float needed = (distance + radius) * 0.55f;
                    if (needed > desired) desired = needed;
                }
            }

            desired = Mathf.Min(desired, maxViewSize);

            float zoom = 1f - Mathf.Exp(-zoomDamping * Time.deltaTime);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, desired, zoom);
        }
    }
}
