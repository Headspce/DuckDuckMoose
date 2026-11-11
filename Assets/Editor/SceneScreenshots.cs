using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// CI visual check: opens each of the game's scenes, renders the view its
/// starting camera shows to Screenshots/<scene>.png (1920x1080).
/// Generalizes OverworldScreenshot.Capture to every scene Tyler asked for.
/// Invoked from GitHub Actions via:
///   -executeMethod SceneScreenshots.CaptureAll
/// Runs in edit mode (no Play Mode) under xvfb-run with Mesa software rendering.
/// </summary>
public static class SceneScreenshots
{
    private static readonly string[,] Scenes =
    {
        { "Assets/Scenes/Title.unity", "title" },
        { "Assets/Scenes/SampleScene.unity", "samplescene" },
        { "Assets/Scenes/Overworld.unity", "overworld" },
        { "Assets/Levels/cozyCove.unity", "cozycove" },
        { "Assets/CrystalViz/CrystalViz.unity", "crystalviz" },
    };

    public static void CaptureAll()
    {
        Directory.CreateDirectory("Screenshots");
        int captured = 0;
        for (int i = 0; i < Scenes.GetLength(0); i++)
        {
            string scenePath = Scenes[i, 0];
            string outName = Scenes[i, 1];
            try
            {
                if (CaptureScene(scenePath, outName)) captured++;
            }
            catch (System.Exception ex)
            {
                Debug.LogError("SceneScreenshots: FAILED " + scenePath + " - " + ex.Message);
            }
        }
        Debug.Log("SceneScreenshots: captured " + captured + " of " + Scenes.GetLength(0) + " scenes.");
        if (captured == 0) EditorApplication.Exit(1);
    }

    private static bool CaptureScene(string scenePath, string outName)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Debug.Log("SceneScreenshots: opened scene " + scene.path);

        Camera cam = null;
        GameObject camGo = GameObject.Find("Main Camera");
        if (camGo != null) cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null && Camera.allCamerasCount > 0) cam = Camera.allCameras[0];
        if (cam == null)
        {
            Debug.LogError("SceneScreenshots: no camera found in " + scenePath + ", skipping.");
            return false;
        }

        const int w = 1920;
        const int h = 1080;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);

        string path = Path.Combine("Screenshots", outName + ".png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("SceneScreenshots: saved " + path);
        return true;
    }
}
