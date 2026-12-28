using UnityEngine;
using UnityEngine.UI;

namespace GravJump
{
    /// <summary>
    /// Puts the ship and the planets on a small square map of the system.
    /// The map camera renders the same scene into a RenderTexture that the HUD shows.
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

        void LateUpdate()
        {
            PlaceMarker(target, marker, true);

            if (blips == null || blipRects == null) return;
            int count = Mathf.Min(blips.Length, blipRects.Length);
            for (int i = 0; i < count; i++)
                PlaceMarker(blips[i], blipRects[i], false);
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
    }
}
