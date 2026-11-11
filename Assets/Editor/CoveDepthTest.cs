using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// TEST ONLY (branch: cove-depth-test) - not part of the game.
/// Opens the Overworld scene, finds the Cozy Cove diorama (the "cozyCove"
/// hierarchy), and for every mesh renderer in it above the waterline adds a
/// mirrored copy flipped under the water surface: same shapes, tinted dark
/// blue, so the cove reads as continuing deep under the water. Also adds a
/// soft dark "deep fade" disc under the arch. Then renders the Main Camera
/// to Screenshots/overworld.png like OverworldScreenshot does.
/// Nothing is saved back to the scene - the change exists only for this shot.
/// Invoked via: -executeMethod CoveDepthTest.Capture
/// </summary>
public static class CoveDepthTest
{
    public static void Capture()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Overworld.unity", OpenSceneMode.Single);
        Debug.Log("CoveDepthTest: opened " + scene.path);

        GameObject cove = GameObject.Find("cozyCove");
        if (cove == null)
        {
            Debug.LogError("CoveDepthTest: 'cozyCove' object not found.");
            EditorApplication.Exit(1);
            return;
        }

        // Waterline: prefer the Water_Top object's height.
        float waterY = float.NaN;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "Water_Top") { waterY = t.position.y; break; }
        }

        var renderers = cove.GetComponentsInChildren<MeshRenderer>(true);
        Debug.Log("CoveDepthTest: cove renderers = " + renderers.Length);

        // Fallback waterline: just under the lowest above-water cove geometry.
        if (float.IsNaN(waterY))
        {
            float minY = float.MaxValue;
            foreach (var r in renderers) minY = Mathf.Min(minY, r.bounds.min.y);
            waterY = minY + 0.05f;
        }
        Debug.Log("CoveDepthTest: waterline Y = " + waterY);

        var deepMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        deepMat.name = "TEST_DeepReflection";
        deepMat.SetColor("_BaseColor", new Color(0.04f, 0.10f, 0.16f, 1f));
        if (deepMat.HasProperty("_Smoothness")) deepMat.SetFloat("_Smoothness", 0.15f);

        var mirrorRoot = new GameObject("TEST_UnderwaterReflection");
        int mirrored = 0;
        foreach (var r in renderers)
        {
            if (r.bounds.min.y < waterY - 0.01f) continue; // already underwater
            var src = r.gameObject;
            var copy = Object.Instantiate(src);
            copy.name = src.name + "_deep";
            copy.transform.SetParent(mirrorRoot.transform, false);
            Vector3 p = src.transform.position;
            Vector3 s = src.transform.localScale;
            copy.transform.position = new Vector3(p.x, 2f * waterY - p.y, p.z);
            copy.transform.rotation = src.transform.rotation;
            copy.transform.localScale = new Vector3(s.x, -Mathf.Abs(s.y), s.z);
            foreach (var c in copy.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            foreach (var mr in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.sharedMaterial = deepMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            mirrored++;
        }
        Debug.Log("CoveDepthTest: mirrored renderers = " + mirrored);

        // Soft deep-fade disc under the cove center, a few units below the
        // waterline, so the mirrored rock fades into darkness instead of
        // ending on a hard edge.
        Bounds coveBounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(cove.transform.position, Vector3.one);
        foreach (var r in renderers) coveBounds.Encapsulate(r.bounds);
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "TEST_DeepFade";
        float radius = Mathf.Max(coveBounds.size.x, coveBounds.size.z) * 0.42f;
        disc.transform.position = new Vector3(coveBounds.center.x, waterY - 2.2f, coveBounds.center.z);
        disc.transform.localScale = new Vector3(radius, 0.1f, radius);
        var discMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        discMat.SetColor("_BaseColor", new Color(0.01f, 0.04f, 0.08f, 1f));
        disc.GetComponent<MeshRenderer>().sharedMaterial = discMat;
        Object.DestroyImmediate(disc.GetComponent<Collider>());

        // Render like OverworldScreenshot.
        GameObject camGo = GameObject.Find("Main Camera");
        Camera cam = camGo != null ? camGo.GetComponent<Camera>() : Camera.main;
        if (cam == null)
        {
            Debug.LogError("CoveDepthTest: no camera found.");
            EditorApplication.Exit(1);
            return;
        }
        const int w = 1920, h = 1080;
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
        Directory.CreateDirectory("Screenshots");
        File.WriteAllBytes(Path.Combine("Screenshots", "overworld.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("CoveDepthTest: saved Screenshots/overworld.png");
    }
}
