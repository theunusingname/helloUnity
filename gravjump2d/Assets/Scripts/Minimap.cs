using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GravJump
{
    /// <summary>
    /// Puts the ship and the planets on a small square map of the system.
    /// The map camera renders the same scene into a RenderTexture that the HUD shows.
    /// Also draws the ship's predicted coasting trajectory under the current gravity.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        [Tooltip("The map camera's half height, in world units.")]
        public float worldRadius = 40f;

        [Tooltip("Size of the map area in UI units.")]
        public float mapSize = 212f;

        [Header("Ship")]
        public Transform target;
        public RectTransform marker;

        [Header("Planets")]
        public Transform[] blips;
        public RectTransform[] blipRects;

        [Header("Trajectory")]
        [Tooltip("How many seconds ahead to predict the coasting trajectory (no thrust).")]
        [Min(0f)]
        public float predictionSeconds = 30f;

        [Tooltip("Simulation step for the prediction, in seconds.")]
        [Min(0.01f)]
        public float predictionStep = 0.1f;

        [Tooltip("Maximum number of points drawn; larger steps are used if needed.")]
        [Min(2)]
        public int maxPredictionPoints = 512;

        [Tooltip("Line color of the predicted trajectory.")]
        public Color trajectoryColor = new Color(0.45f, 1f, 1f, 0.55f);

        [Tooltip("Line width in UI units.")]
        [Min(0.1f)]
        public float trajectoryWidth = 2f;

        [Tooltip("Optional trajectory line graphic; created automatically when left empty.")]
        public MinimapTrajectory trajectory;

        class GravitySource
        {
            public GravityBody gravity;
            public OrbitBody orbit;
            public bool orbits;
            public Vector2 position;
            public Vector2 orbitCenter;
            public float orbitRadius;
            public float orbitStartAngle;
            public float orbitOmega;
        }

        Rigidbody2D shipBody;
        float minDistance = 0.3f;
        GravitySource[] sources;
        readonly List<Vector2> samplePoints = new List<Vector2>();

        void Start()
        {
            EnsureTrajectory();
            CacheShip();
            CacheGravitySources();
        }

        void LateUpdate()
        {
            PlaceMarker(target, marker, true);

            if (blips != null && blipRects != null)
            {
                int count = Mathf.Min(blips.Length, blipRects.Length);
                for (int i = 0; i < count; i++)
                    PlaceMarker(blips[i], blipRects[i], false);
            }

            UpdateTrajectory();
        }

        void PlaceMarker(Transform tracked, RectTransform rect, bool rotate)
        {
            if (tracked == null || rect == null) return;

            Vector2 world = tracked.position;
            float u = Mathf.Clamp01(world.x / (2f * worldRadius) + 0.5f);
            float v = Mathf.Clamp01(world.y / (2f * worldRadius) + 0.5f);

            rect.anchoredPosition = new Vector2((u - 0.5f) * mapSize, (v - 0.5f) * mapSize);

            if (rotate)
                rect.localRotation = Quaternion.Euler(0f, 0f, tracked.eulerAngles.z);
        }

        void EnsureTrajectory()
        {
            if (trajectory != null) return;

            Transform parent = marker != null ? marker.parent : transform;
            var go = new GameObject("Trajectory", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling();

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(mapSize, mapSize);

            trajectory = go.AddComponent<MinimapTrajectory>();
            trajectory.raycastTarget = false;
        }

        void CacheShip()
        {
            if (target == null) return;
            shipBody = target.GetComponent<Rigidbody2D>();

            GravityBody shipGravity = target.GetComponent<GravityBody>();
            if (shipGravity != null)
                minDistance = shipGravity.minDistance;
        }

        void CacheGravitySources()
        {
            GravityBody[] all = FindObjectsByType<GravityBody>(FindObjectsInactive.Exclude);

            var list = new List<GravitySource>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                GravityBody body = all[i];
                if (body == null) continue;
                if (target != null && body.transform == target) continue;

                var source = new GravitySource
                {
                    gravity = body,
                    orbit = body.GetComponent<OrbitBody>(),
                    position = body.transform.position
                };

                list.Add(source);
            }

            sources = list.ToArray();
        }

        /// <summary>
        /// Re-anchors every gravity source at the current simulated moment. Orbiting planets keep
        /// moving along their rails from here while the prediction advances time forward.
        /// </summary>
        void RefreshSources()
        {
            if (sources == null) return;

            for (int i = 0; i < sources.Length; i++)
            {
                GravitySource source = sources[i];
                if (source == null || source.gravity == null)
                {
                    source.orbits = false;
                    continue;
                }

                Vector2 bodyPosition = source.gravity.transform.position;
                source.position = bodyPosition;
                source.orbits = false;

                OrbitBody orbit = source.orbit;
                if (orbit == null) continue;

                Vector3 center = orbit.center != null ? orbit.center.position : Vector3.zero;
                Vector2 offset = bodyPosition - (Vector2)center;
                float radius = offset.magnitude;
                if (radius <= 1e-4f) continue;

                source.orbits = true;
                source.orbitCenter = center;
                source.orbitRadius = radius;
                source.orbitStartAngle = Mathf.Atan2(offset.y, offset.x);
                float direction = orbit.direction < 0f ? -1f : 1f;
                source.orbitOmega = Mathf.Sqrt(
                    GravityBody.G * orbit.centralMass / (radius * radius * radius)) * direction;
            }
        }

        void UpdateTrajectory()
        {
            EnsureTrajectory();
            if (trajectory == null) return;

            if (target == null || predictionSeconds <= 0f || predictionStep <= 0f)
            {
                trajectory.Clear();
                return;
            }

            if (shipBody == null)
            {
                CacheShip();
                if (shipBody == null)
                {
                    trajectory.Clear();
                    return;
                }
            }

            if (sources == null || sources.Length == 0)
                CacheGravitySources();
            RefreshSources();

            float total = predictionSeconds;
            float step = Mathf.Max(predictionStep, total / Mathf.Max(1, maxPredictionPoints - 1));

            Vector2 position = target.position;
            Vector2 velocity = shipBody.linearVelocity;
            float time = 0f;

            samplePoints.Clear();
            AddSample(position);

            Vector2 acceleration = ComputeAcceleration(position, 0f);

            while (time < total - 1e-4f)
            {
                float dt = Mathf.Min(step, total - time);
                Vector2 nextPosition = position + velocity * dt + 0.5f * acceleration * (dt * dt);
                float nextTime = time + dt;
                Vector2 nextAcceleration = ComputeAcceleration(nextPosition, nextTime);
                velocity += 0.5f * (acceleration + nextAcceleration) * dt;

                position = nextPosition;
                acceleration = nextAcceleration;
                time = nextTime;
                AddSample(position);
            }

            trajectory.color = trajectoryColor;
            trajectory.width = trajectoryWidth;
            trajectory.SetPoints(samplePoints);
        }

        Vector2 ComputeAcceleration(Vector2 position, float time)
        {
            Vector2 sum = Vector2.zero;
            if (sources == null) return sum;

            float g = GravityBody.G;
            float minDistSqr = minDistance * minDistance;

            for (int i = 0; i < sources.Length; i++)
            {
                GravitySource source = sources[i];
                if (source == null || source.gravity == null) continue;

                Vector2 otherPosition = SourcePosition(source, time);
                Vector2 delta = otherPosition - position;
                float distanceSqr = delta.sqrMagnitude;
                if (distanceSqr < minDistSqr) distanceSqr = minDistSqr;
                float distance = Mathf.Sqrt(distanceSqr);

                float acceleration = g * source.gravity.gravityMass / distanceSqr;
                sum += delta / distance * acceleration;
            }

            return sum;
        }

        static Vector2 SourcePosition(GravitySource source, float time)
        {
            if (!source.orbits) return source.position;

            float angle = source.orbitStartAngle + source.orbitOmega * time;
            return source.orbitCenter + new Vector2(
                Mathf.Cos(angle) * source.orbitRadius,
                Mathf.Sin(angle) * source.orbitRadius);
        }

        void AddSample(Vector2 world)
        {
            samplePoints.Add(new Vector2(
                world.x / (2f * worldRadius) * mapSize,
                world.y / (2f * worldRadius) * mapSize));
        }
    }
}
