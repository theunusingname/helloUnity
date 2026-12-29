using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using GravJump;

string artDir = Path.Combine(Application.dataPath, "Art");
string sceneDir = Path.Combine(Application.dataPath, "Scenes");
string scenePath = "Assets/Scenes/SolarSystem.unity";
Directory.CreateDirectory(artDir);
Directory.CreateDirectory(sceneDir);

Sprite circle = BuildSprite("Assets/Art/Circle.png", 256, false);
Sprite glow = BuildSprite("Assets/Art/Glow.png", 256, true);
Sprite starfield = BuildStarfield("Assets/Art/Starfield.png", 2048, 400f);
Sprite shipSprite = BuildTriangleSprite("Assets/Art/Ship.png", 128);

string trailMatPath = "Assets/Art/OrbitTrail.mat";
Material trailMat = AssetDatabase.LoadAssetAtPath<Material>(trailMatPath);
if (trailMat == null)
{
    trailMat = new Material(Shader.Find("Sprites/Default"));
    AssetDatabase.CreateAsset(trailMat, trailMatPath);
}

var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
var root = new GameObject("Solar System").transform;

var camGo = new GameObject("Main Camera");
camGo.tag = "MainCamera";
camGo.transform.position = new Vector3(0f, 0f, -10f);
var cam = camGo.AddComponent<Camera>();
cam.orthographic = true;
cam.orthographicSize = 4600f;
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = new Color(0.02f, 0.03f, 0.08f);
camGo.AddComponent<AudioListener>();

var backdropGo = new GameObject("Starfield");
backdropGo.transform.SetParent(root, false);
backdropGo.transform.localPosition = new Vector3(0f, 0f, 5f);
var backdropSr = backdropGo.AddComponent<SpriteRenderer>();
backdropSr.sprite = starfield;
backdropSr.color = new Color(1f, 1f, 1f, 0.85f);
backdropSr.sortingOrder = -10;
backdropSr.drawMode = SpriteDrawMode.Tiled;
backdropSr.tileMode = SpriteTileMode.Continuous;
backdropSr.size = new Vector2(9500f, 9500f);

var starGo = new GameObject("Star");
starGo.transform.SetParent(root, false);
starGo.transform.localScale = Vector3.one * 390.6f;
var starSr = starGo.AddComponent<SpriteRenderer>();
starSr.sprite = circle;
starSr.color = new Color(1f, 0.82f, 0.32f);
starSr.sortingOrder = 2;
var starGlowGo = new GameObject("Glow");
starGlowGo.transform.SetParent(starGo.transform, false);
starGlowGo.transform.localScale = Vector3.one * 1.9f;
var glowSr = starGlowGo.AddComponent<SpriteRenderer>();
glowSr.sprite = glow;
glowSr.color = new Color(1f, 0.68f, 0.22f, 0.35f);
glowSr.sortingOrder = 0;
var starRb = starGo.AddComponent<Rigidbody2D>();
starRb.bodyType = RigidbodyType2D.Kinematic;
starRb.mass = 1000f;
var starCollider = starGo.AddComponent<CircleCollider2D>();
starCollider.radius = 1.28f;
var starGravity = starGo.AddComponent<GravityBody>();
starGravity.gravityMass = 12000000f;
starGravity.isStatic = true;

var planetDefs = new (string name, float radius, float size, float mass, Color color, float angle)[]
{
    ("Vulcan", 1100.0f, 70.31f,  202500f, new Color(0.86f, 0.80f, 0.72f),  25f),
    ("Aurora", 1700.0f, 93.75f,  331200f, new Color(0.96f, 0.78f, 0.45f), 135f),
    ("Terra",  2400.0f, 125.00f, 563200f, new Color(0.35f, 0.68f, 1.00f), 250f),
    ("Rust",   3200.0f, 85.94f,  290400f, new Color(0.92f, 0.45f, 0.32f), 330f),
    ("Nimbus", 4200.0f, 203.13f, 1216800f, new Color(0.72f, 0.58f, 0.95f),  70f),
};

var summary = new StringBuilder();
var planetTransforms = new List<Transform>();
var planetGravity = new List<GravityBody>();
int planetIndex = 0;
foreach (var def in planetDefs)
{
    float radians = def.angle * Mathf.Deg2Rad;
    var position = new Vector3(Mathf.Cos(radians) * def.radius, Mathf.Sin(radians) * def.radius, 0f);

    var planetGo = new GameObject(def.name);
    planetTransforms.Add(planetGo.transform);
    planetGo.transform.SetParent(root, false);
    planetGo.transform.localPosition = position;
    planetGo.transform.localScale = Vector3.one * def.size;

    var sr = planetGo.AddComponent<SpriteRenderer>();
    sr.sprite = BuildPlanetSprite("Assets/Art/Planet_" + def.name + ".png", 1024, def.color, planetIndex, def.name == "Nimbus");
    sr.color = Color.white;
    sr.sortingOrder = 3;

    var collider = planetGo.AddComponent<CircleCollider2D>();
    collider.radius = 1.28f;

    var rb = planetGo.AddComponent<Rigidbody2D>();
    rb.bodyType = RigidbodyType2D.Kinematic;
    rb.mass = def.mass;
    rb.gravityScale = 0f;
    rb.interpolation = RigidbodyInterpolation2D.Interpolate;

    var body = planetGo.AddComponent<GravityBody>();
    planetGravity.Add(body);
    body.gravityMass = def.mass;
    body.isStatic = true;

    planetIndex++;

    var orbit = planetGo.AddComponent<OrbitBody>();
    orbit.center = starGo.transform;
    orbit.radius = def.radius;
    orbit.startAngle = def.angle;
    orbit.centralMass = starGravity.gravityMass;
    orbit.direction = 1f;

    var trail = planetGo.AddComponent<TrailRenderer>();
    trail.sharedMaterial = trailMat;
    trail.time = 6f;
    trail.startWidth = def.size * 0.06f;
    trail.endWidth = 0f;
    trail.minVertexDistance = 0.05f;
    trail.numCapVertices = 6;
    trail.alignment = LineAlignment.View;
    trail.textureMode = LineTextureMode.Stretch;
    trail.sortingOrder = 1;
    var gradient = new Gradient();
    gradient.SetKeys(
        new[] { new GradientColorKey(def.color, 0f), new GradientColorKey(def.color, 1f) },
        new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
    trail.colorGradient = gradient;

    float speed = GravityBody.CircularSpeed(starGravity.gravityMass, def.radius);
    float period = 2f * Mathf.PI * def.radius / speed;
    summary.AppendLine($"  {def.name,-7} r={def.radius,5:0.0}  v={speed,5:0.00} u/s  T={period,5:0.0} s");
}

var terraTransform = planetTransforms[2];
var terraGravityBody = planetGravity[2];
var radialOut = ((Vector2)terraTransform.position).normalized;
var terraVelocity = Vector2.Perpendicular(radialOut)
    * GravityBody.CircularSpeed(starGravity.gravityMass, planetDefs[2].radius);
float startDistance = planetDefs[2].size * 1.28f * 1.6f;
var startPosition = (Vector2)terraTransform.position + radialOut * startDistance;
var startVelocity = terraVelocity
    + Vector2.Perpendicular(radialOut) * GravityBody.CircularSpeed(terraGravityBody.gravityMass, startDistance);
float startAngle = Mathf.Atan2(startVelocity.y, startVelocity.x) * Mathf.Rad2Deg - 90f;

var shipGo = new GameObject("Ship");
shipGo.transform.SetParent(root, false);
shipGo.transform.localPosition = startPosition;
shipGo.transform.localRotation = Quaternion.Euler(0f, 0f, startAngle);
shipGo.transform.localScale = Vector3.one * 7.8f;

var shipSr = shipGo.AddComponent<SpriteRenderer>();
shipSr.sprite = shipSprite;
shipSr.color = new Color(0.82f, 0.88f, 1f);
shipSr.sortingOrder = 4;

var shipCollider = shipGo.AddComponent<CircleCollider2D>();
shipCollider.radius = 0.45f;

var shipRb = shipGo.AddComponent<Rigidbody2D>();
shipRb.bodyType = RigidbodyType2D.Dynamic;
shipRb.mass = 1f;
shipRb.gravityScale = 0f;
shipRb.linearDamping = 0f;
shipRb.angularDamping = 2f;
shipRb.interpolation = RigidbodyInterpolation2D.Interpolate;
shipRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

var shipGravity = shipGo.AddComponent<GravityBody>();
shipGravity.gravityMass = 0.5f;

var shipOrbit = shipGo.AddComponent<CircularOrbit>();
shipOrbit.center = terraGravityBody;
shipOrbit.direction = 1f;
shipOrbit.frameVelocity = terraVelocity;

var shipController = shipGo.AddComponent<ShipController>();
    shipController.thrust = 80f;
    shipController.reverseThrust = 40f;
    shipController.maxSpeed = 150f;
    shipController.maxDistanceFromOrigin = 8000f;

var engineGo = new GameObject("Engine Glow");
engineGo.transform.SetParent(shipGo.transform, false);
engineGo.transform.localPosition = new Vector3(0f, -0.68f, 0f);
engineGo.transform.localScale = Vector3.one * 0.55f;
var engineSr = engineGo.AddComponent<SpriteRenderer>();
engineSr.sprite = glow;
engineSr.color = new Color(1f, 0.55f, 0.18f, 0.9f);
engineSr.sortingOrder = 3;
engineGo.SetActive(false);
shipController.engineGlow = engineGo;

var cameraFollow = camGo.AddComponent<CameraFollow>();
cameraFollow.target = shipGo.transform;
cameraFollow.baseViewSize = 120f;
cameraFollow.maxViewSize = 300f;
var focusBodies = new List<Transform> { starGo.transform };
focusBodies.AddRange(planetTransforms);
cameraFollow.bodies = focusBodies.ToArray();

string mapRtPath = "Assets/Art/MinimapRT.renderTexture";
var mapRt = AssetDatabase.LoadAssetAtPath<RenderTexture>(mapRtPath);
if (mapRt == null)
{
    mapRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
    AssetDatabase.CreateAsset(mapRt, mapRtPath);
}
mapRt.filterMode = FilterMode.Bilinear;

var mapCamGo = new GameObject("Minimap Camera");
mapCamGo.transform.position = new Vector3(0f, 0f, -10f);
var mapCam = mapCamGo.AddComponent<Camera>();
mapCam.orthographic = true;
mapCam.orthographicSize = 4600f;
mapCam.clearFlags = CameraClearFlags.SolidColor;
mapCam.backgroundColor = new Color(0.01f, 0.02f, 0.05f);
mapCam.targetTexture = mapRt;
mapCam.cullingMask = ~(1 << 5);
mapCam.depth = -10f;

var hudGo = new GameObject("HUD");
var canvas = hudGo.AddComponent<Canvas>();
canvas.renderMode = RenderMode.ScreenSpaceOverlay;
var scaler = hudGo.AddComponent<CanvasScaler>();
scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new Vector2(1920f, 1080f);
scaler.matchWidthOrHeight = 0.5f;
hudGo.AddComponent<GraphicRaycaster>();

const float mapSize = 220f;
var frameGo = new GameObject("Minimap", typeof(RectTransform));
frameGo.transform.SetParent(hudGo.transform, false);
var frameRect = frameGo.GetComponent<RectTransform>();
frameRect.anchorMin = new Vector2(0f, 1f);
frameRect.anchorMax = new Vector2(0f, 1f);
frameRect.pivot = new Vector2(0f, 1f);
frameRect.anchoredPosition = new Vector2(24f, -24f);
frameRect.sizeDelta = new Vector2(mapSize, mapSize);
var frameImage = frameGo.AddComponent<Image>();
frameImage.color = new Color(0.05f, 0.08f, 0.14f, 0.92f);
frameGo.AddComponent<RectMask2D>();

var mapGo = new GameObject("Map", typeof(RectTransform));
mapGo.transform.SetParent(frameGo.transform, false);
var mapRect = mapGo.GetComponent<RectTransform>();
mapRect.anchorMin = Vector2.zero;
mapRect.anchorMax = Vector2.one;
mapRect.offsetMin = new Vector2(4f, 4f);
mapRect.offsetMax = new Vector2(-4f, -4f);
var rawMap = mapGo.AddComponent<RawImage>();
rawMap.texture = mapRt;
rawMap.raycastTarget = false;

var trajectoryGo = new GameObject("Trajectory", typeof(RectTransform));
trajectoryGo.transform.SetParent(mapGo.transform, false);
var trajectoryRect = trajectoryGo.GetComponent<RectTransform>();
trajectoryRect.anchorMin = new Vector2(0.5f, 0.5f);
trajectoryRect.anchorMax = new Vector2(0.5f, 0.5f);
trajectoryRect.pivot = new Vector2(0.5f, 0.5f);
trajectoryRect.anchoredPosition = Vector2.zero;
trajectoryRect.sizeDelta = new Vector2(mapSize - 8f, mapSize - 8f);
var trajectoryLine = trajectoryGo.AddComponent<MinimapTrajectory>();
trajectoryLine.raycastTarget = false;
trajectoryLine.color = new Color(0.45f, 1f, 1f, 0.55f);

var markerGo = new GameObject("Ship Marker", typeof(RectTransform));
markerGo.transform.SetParent(mapGo.transform, false);
var markerRect = markerGo.GetComponent<RectTransform>();
markerRect.anchorMin = new Vector2(0.5f, 0.5f);
markerRect.anchorMax = new Vector2(0.5f, 0.5f);
markerRect.sizeDelta = new Vector2(16f, 16f);
var markerImage = markerGo.AddComponent<Image>();
markerImage.sprite = shipSprite;
markerImage.color = new Color(0.45f, 1f, 1f);
markerImage.raycastTarget = false;

var blipRects = new List<RectTransform>();
for (int i = 0; i < planetDefs.Length; i++)
{
    var blipGo = new GameObject(planetDefs[i].name + " Blip", typeof(RectTransform));
    blipGo.transform.SetParent(mapGo.transform, false);
    var blipRect = blipGo.GetComponent<RectTransform>();
    blipRect.anchorMin = new Vector2(0.5f, 0.5f);
    blipRect.anchorMax = new Vector2(0.5f, 0.5f);
    blipRect.sizeDelta = new Vector2(7f, 7f);
    var blipImage = blipGo.AddComponent<Image>();
    blipImage.sprite = circle;
    blipImage.color = planetDefs[i].color;
    blipImage.raycastTarget = false;
    blipRects.Add(blipRect);
}

var minimap = hudGo.AddComponent<Minimap>();
minimap.target = shipGo.transform;
minimap.marker = markerRect;
minimap.blips = planetTransforms.ToArray();
minimap.blipRects = blipRects.ToArray();
minimap.worldRadius = 4600f;
minimap.mapSize = mapSize - 8f;
minimap.trajectory = trajectoryLine;
minimap.predictionSeconds = 30f;
minimap.predictionStep = 0.1f;
minimap.trajectoryColor = new Color(0.45f, 1f, 1f, 0.55f);
minimap.trajectoryWidth = 2f;

summary.AppendLine($"  {"Ship",-7} r={startDistance,5:0.0} from Terra  v={startVelocity.magnitude,5:0.00} u/s  (W/S thrust, A/D turn, R respawn)");

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene, scenePath);
AssetDatabase.SaveAssets();

var scenes = EditorBuildSettings.scenes.ToList();
if (!scenes.Any(s => s.path == scenePath))
{
    scenes.Add(new EditorBuildSettingsScene(scenePath, true));
    EditorBuildSettings.scenes = scenes.ToArray();
}

$"Created {scenePath}: 1 star + {planetDefs.Length} planets\n{summary}G={GravityBody.G}, starMass={starGravity.gravityMass}";

Sprite BuildSprite(string path, int size, bool softGlow, float pixelsPerUnit = 100f)
{
    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    float center = (size - 1) * 0.5f;
    float radius = size * 0.5f - 2f;

    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
            float normalized = Mathf.Clamp01(1f - distance / radius);
            float alpha = softGlow
                ? Mathf.Pow(normalized, 3f)
                : Mathf.Clamp01((radius - distance) + 0.5f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
    }

    WriteTexture(texture, path, pixels);
    ImportSprite(path, pixelsPerUnit);
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}

Sprite BuildStarfield(string path, int size, float worldWidth)
{
    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    var random = new System.Random(20261120);

    for (int i = 0; i < 400; i++)
    {
        int x = random.Next(1, size - 1);
        int y = random.Next(1, size - 1);
        float brightness = 0.18f + 0.82f * Mathf.Pow((float)random.NextDouble(), 2f);
        float starRadius = random.NextDouble() < 0.92 ? 0.7f : 1.5f;
        int extent = Mathf.CeilToInt(starRadius) + 1;

        for (int dy = -extent; dy <= extent; dy++)
        {
            for (int dx = -extent; dx <= extent; dx++)
            {
                int px = x + dx;
                int py = y + dy;
                if (px < 0 || py < 0 || px >= size || py >= size) continue;

                float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / (starRadius + 0.8f));
                if (falloff <= 0f) continue;

                int index = py * size + px;
                byte alpha = (byte)Mathf.Min(255f, pixels[index].a + falloff * brightness * 255f);
                pixels[index] = new Color32(255, 252, 240, alpha);
            }
        }
    }

    WriteTexture(texture, path, pixels);
    ImportSprite(path, size / worldWidth, true);
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}

void WriteTexture(Texture2D texture, string path, Color32[] pixels)
{
    texture.SetPixels32(pixels);
    texture.Apply();
    File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(texture);
}

void ImportSprite(string path, float pixelsPerUnit, bool repeat = false)
{    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
    importer.textureType = TextureImporterType.Sprite;
    importer.spriteImportMode = SpriteImportMode.Single;
    importer.spritePixelsPerUnit = pixelsPerUnit;
    importer.alphaIsTransparency = true;
    importer.mipmapEnabled = false;
    importer.filterMode = FilterMode.Bilinear;
    importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
    if (repeat)
    {
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }    importer.SaveAndReimport();
}

Sprite BuildTriangleSprite(string path, int size){
    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    var apex = new Vector2(0.5f, 0.95f);
    var left = new Vector2(0.10f, 0.08f);
    var right = new Vector2(0.90f, 0.08f);

    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            float coverage = 0f;
            for (int sy = 0; sy < 3; sy++)
            {
                for (int sx = 0; sx < 3; sx++)
                {
                    var p = new Vector2(
                        (x + (sx + 0.5f) / 3f) / size,
                        (y + (sy + 0.5f) / 3f) / size);
                    if (InsideTriangle(p, apex, left, right)) coverage += 1f / 9f;
                }
            }

            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(coverage) * 255f));
        }
    }

    WriteTexture(texture, path, pixels);
    ImportSprite(path, 100f);
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}

bool InsideTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
{
    float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
    float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
    bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
    bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
    return !(hasNeg && hasPos);
}

Sprite BuildPlanetSprite(string path, int size, Color baseColor, int seed, bool bands)
{
    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    float center = (size - 1) * 0.5f;
    float radius = size * 0.5f - 2f;
    float seedOffset = seed * 13.37f;

    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            float dx = x - center;
            float dy = y - center;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(radius - distance + 0.5f);
            if (alpha <= 0f)
            {
                pixels[y * size + x] = new Color32(0, 0, 0, 0);
                continue;
            }

            float coarse = bands
                ? Mathf.PerlinNoise(x * 0.004f + seedOffset, y * 0.05f + seedOffset)
                : Mathf.PerlinNoise(x * 0.012f + seedOffset, y * 0.012f + seedOffset);
            float detail = bands
                ? Mathf.PerlinNoise(x * 0.02f + seedOffset, y * 0.16f + seedOffset)
                : Mathf.PerlinNoise(x * 0.045f + seedOffset, y * 0.045f + seedOffset);
            float noise = coarse * 0.7f + detail * 0.3f;

            float shade = 0.72f + 0.52f * noise;
            float normalizedDistance = Mathf.Clamp01(distance / radius);
            float limb = 0.5f + 0.5f * Mathf.Sqrt(1f - normalizedDistance * normalizedDistance);

            Color color = baseColor * (shade * limb);
            color.a = alpha;
            pixels[y * size + x] = color;
        }
    }

    WriteTexture(texture, path, pixels);
    ImportSprite(path, 400f);
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}






















