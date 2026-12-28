using System.IO;
using UnityEngine;

var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
var rt = new RenderTexture(960, 540, 24);
cam.targetTexture = rt;
cam.Render();
RenderTexture.active = rt;
var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
tex.Apply();
string path = @"C:\Users\theun\AppData\Local\Temp\opencode\solar_preview.png";
File.WriteAllBytes(path, tex.EncodeToPNG());
cam.targetTexture = null;
RenderTexture.active = null;
Object.DestroyImmediate(rt);
Object.DestroyImmediate(tex);
"rendered " + path;
