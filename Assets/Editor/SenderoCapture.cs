using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Genera capturas del nivel para revisión y para el informe (vista general y tramos).
/// Menú: Tools > Sendero del Pudú > Capturas del nivel.
/// </summary>
public static class SenderoCapture
{
    const string OutDir = "../_capturas";

    [MenuItem("Tools/Sendero del Pudú/3. Capturas del nivel")]
    public static void CaptureLevel()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level1_Bosque.unity", OpenSceneMode.Single);
        Directory.CreateDirectory(OutDir);

        // Vista general (todo el nivel, del Punto A al Punto B).
        Render("00_vista_general.png", new Vector3(95f, 8f, -10f), 11.5f, 3900, 420, false);

        // Tramos a escala de juego (encuadre más alto para lucir el bosque húmedo).
        float[] xs = { 8, 28, 45, 60, 75, 92, 110, 128, 145, 165, 186 };
        for (int i = 0; i < xs.Length; i++)
        {
            Render($"{i + 1:00}_tramo_x{xs[i]:000}.png", new Vector3(xs[i], 8.5f, -10f), 6.5f, 1600, 900);
        }
        Debug.Log("[Sendero] Capturas guardadas en " + Path.GetFullPath(OutDir));
    }

    public static void BatchCapture() => CaptureLevel();

    static void Render(string file, Vector3 pos, float orthoSize, int w, int h, bool parallax = true)
    {
        var go = new GameObject("CapturaTemporal");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.transform.position = pos;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.21f, 0.24f, 0.45f);

        // Las capas de parallax se ubican como si la cámara del juego estuviera aquí.
        var main = Camera.main;
        foreach (var layer in parallax ? Object.FindObjectsByType<ParallaxLayer>() : new ParallaxLayer[0])
        {
            var t = layer.transform;
            t.position = new Vector3(t.position.x + (pos.x - (main != null ? main.transform.position.x : 0f)) * layer.parallaxX, t.position.y, t.position.z);
        }

        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);

        // Restaura el fondo (no se guarda la escena).
        EditorSceneManager.OpenScene("Assets/Scenes/Level1_Bosque.unity", OpenSceneMode.Single);
    }
}
