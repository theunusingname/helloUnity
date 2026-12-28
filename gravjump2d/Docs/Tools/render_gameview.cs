using System.IO;
using UnityEngine;

var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
var ship = GameObject.Find("Ship").transform;
Vector3 savedPos = cam.transform.position;
float savedSize = cam.orthographicSize;

cam.transform.position = new Vector3(ship.position.x, ship.position.y, -10f);
cam.orthographicSize = 120f;

var rt = new RenderTexture(960, 540, 24);
cam.targetTexture = rt;
cam.Render();
RenderTexture.active = rt;
var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
tex.Apply();
string path = @"C:\Users\theun\AppData\Local\Temp\opencode\solar_gameview.png";
File.WriteAllBytes(path, tex.EncodeToPNG());

cam.targetTexture = null;
RenderTexture.active = null;
cam.transform.position = savedPos;
cam.orthographicSize = savedSize;
Object.DestroyImmediate(rt);
Object.DestroyImmediate(tex);
"rendered " + path;


