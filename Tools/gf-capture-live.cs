using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "gf-ui-shots"));
Directory.CreateDirectory(dir);
var file = Path.Combine(dir, "live-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
var tex = ScreenCapture.CaptureScreenshotAsTexture();
if (tex == null)
    return "FAIL|null|" + SceneManager.GetActiveScene().name;
var bytes = ImageConversion.EncodeToPNG(tex);
Object.DestroyImmediate(tex);
File.WriteAllBytes(file, bytes);
return SceneManager.GetActiveScene().name + "|" + file + "|" + bytes.Length;
