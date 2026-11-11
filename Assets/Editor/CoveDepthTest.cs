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

    /// <summary>
    /// ROUND 2 (Tyler approved the "deep water box" version): same mirror as
    /// Capture(), plus the Cozy Cove board gets a real water volume. In the
    /// unsaved test scene only:
    ///  1. The base slab is left completely untouched (it is a thin plate
    ///     tilted steeply toward the camera; v1's attempt to reshape it
    ///     hoisted it into a black tower - reverted).
    ///  2. A translucent teal box (the "deep water box") hangs below it:
    ///     the slab's footprint, from the waterline down past the mirrored
    ///     rock's lowest point, so the dark mirrored rock reads through its
    ///     front face like a cutaway aquarium.
    ///  3. The deep-fade disc moves to just above the box floor.
    /// The water surface objects and their shader are untouched, nothing is
    /// saved back to the scene. Renders to Screenshots/overworld-deepbox.png.
    /// Invoked via: -executeMethod CoveDepthTest.CaptureDeepBox
    /// </summary>
    public static void CaptureDeepBox()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Overworld.unity", OpenSceneMode.Single);
        Debug.Log("CoveDepthDeepBox: opened " + scene.path);

        GameObject cove = GameObject.Find("cozyCove");
        if (cove == null)
        {
            Debug.LogError("CoveDepthDeepBox: 'cozyCove' object not found.");
            EditorApplication.Exit(1);
            return;
        }

        float waterY = float.NaN;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "Water_Top") { waterY = t.position.y; break; }
        }

        var renderers = cove.GetComponentsInChildren<MeshRenderer>(true);
        Debug.Log("CoveDepthDeepBox: cove renderers = " + renderers.Length);

        if (float.IsNaN(waterY))
        {
            float minY = float.MaxValue;
            foreach (var r in renderers) minY = Mathf.Min(minY, r.bounds.min.y);
            waterY = minY + 0.05f;
        }
        Debug.Log("CoveDepthDeepBox: waterline Y = " + waterY);

        // --- Mirror the cove under the waterline (identical to round 1) ---
        var deepMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        deepMat.name = "TEST_DeepReflection";
        deepMat.SetColor("_BaseColor", new Color(0.04f, 0.10f, 0.16f, 1f));
        if (deepMat.HasProperty("_Smoothness")) deepMat.SetFloat("_Smoothness", 0.15f);

        var mirrorRoot = new GameObject("TEST_UnderwaterReflection");
        int mirrored = 0;
        float mirrorMinY = float.MaxValue;
        foreach (var r in renderers)
        {
            if (r.bounds.min.y < waterY - 0.01f) continue; // already underwater / slab
            var src = r.gameObject;
            mirrorMinY = Mathf.Min(mirrorMinY, 2f * waterY - r.bounds.max.y);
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
        Debug.Log("CoveDepthDeepBox: mirrored renderers = " + mirrored + ", mirror lowest Y = " + mirrorMinY);

        // --- Find the base slab and remember its footprint ---
        MeshRenderer slab = null;
        foreach (var r in renderers)
        {
            if (r.gameObject.name == "base_cozyCove") { slab = r; break; }
        }
        if (slab == null)
        {
            // Fallback: largest renderer whose bounds straddle the waterline.
            float best = 0f;
            foreach (var r in renderers)
            {
                if (r.bounds.min.y < waterY && r.bounds.max.y > waterY)
                {
                    float vol = r.bounds.size.x * r.bounds.size.y * r.bounds.size.z;
                    if (vol > best) { best = vol; slab = r; }
                }
            }
        }
        if (slab == null)
        {
            Debug.LogError("CoveDepthDeepBox: base slab not found.");
            EditorApplication.Exit(1);
            return;
        }
        Bounds slabBounds = slab.bounds;
        Debug.Log("CoveDepthDeepBox: slab = " + slab.gameObject.name + " bounds = " + slabBounds);

        // NOTE: the slab is NOT touched. base_cozyCove is already a thin
        // plate in local space (8 x 1.83 x 8) tilted steeply toward the
        // camera; its large world-Y extent is the tilt, not thickness.
        // Round 2 v1 scaled/shifted it and hoisted it into a black tower.
        // The mirror is occluded by the plate's lower portion, so the deep
        // box alone - built around the mirror's real volume, hanging below
        // the board - is the fix.

        // --- The deep water box: translucent volume under the board ---
        // v3: top tucks below the tilted plate's front rim (~waterY - 1.4)
        // instead of slicing across the board's face, and the material
        // renders BACK faces only - a closed transparent cube double/triple
        // tints along a ray and went nearly opaque-dark in v2. One tint
        // layer over the (opaque, first-drawn) mirrored rock reads as a
        // water volume with the dark rock inside it.
        float boxTop = waterY - 1.4f;
        float boxBottom = Mathf.Min(mirrorMinY, waterY - 2.2f) - 0.45f;
        var boxMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        boxMat.name = "TEST_DeepWaterBox";
        boxMat.SetColor("_BaseColor", new Color(0.30f, 0.70f, 0.80f, 0.22f));
        if (boxMat.HasProperty("_Surface")) boxMat.SetFloat("_Surface", 1f); // transparent
        if (boxMat.HasProperty("_Blend")) boxMat.SetFloat("_Blend", 0f);     // alpha blend
        if (boxMat.HasProperty("_ZWrite")) boxMat.SetFloat("_ZWrite", 0f);
        if (boxMat.HasProperty("_Cull")) boxMat.SetFloat("_Cull", 2f);       // back faces only: single tint layer
        if (boxMat.HasProperty("_Smoothness")) boxMat.SetFloat("_Smoothness", 0.65f);
        boxMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        boxMat.renderQueue = 3000;

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "TEST_DeepWaterBox";
        float boxH = boxTop - boxBottom;
        box.transform.position = new Vector3(slabBounds.center.x, boxBottom + boxH / 2f, slabBounds.center.z);
        box.transform.localScale = new Vector3(slabBounds.size.x + 0.08f, boxH, slabBounds.size.z + 0.08f);
        var boxRenderer = box.GetComponent<MeshRenderer>();
        boxRenderer.sharedMaterial = boxMat;
        boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        boxRenderer.receiveShadows = false;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        Debug.Log("CoveDepthDeepBox: water box center = " + box.transform.position + " scale = " + box.transform.localScale + " top = " + boxTop);

        // --- Deep-fade disc just above the box floor ---
        Bounds coveBounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(cove.transform.position, Vector3.one);
        foreach (var r in renderers) coveBounds.Encapsulate(r.bounds);
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "TEST_DeepFade";
        float radius = Mathf.Max(coveBounds.size.x, coveBounds.size.z) * 0.42f;
        disc.transform.position = new Vector3(coveBounds.center.x, boxBottom + 0.18f, coveBounds.center.z);
        disc.transform.localScale = new Vector3(radius, 0.1f, radius);
        var discMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        discMat.SetColor("_BaseColor", new Color(0.01f, 0.04f, 0.08f, 1f));
        disc.GetComponent<MeshRenderer>().sharedMaterial = discMat;
        Object.DestroyImmediate(disc.GetComponent<Collider>());

        // --- Render like OverworldScreenshot ---
        GameObject camGo = GameObject.Find("Main Camera");
        Camera cam = camGo != null ? camGo.GetComponent<Camera>() : Camera.main;
        if (cam == null)
        {
            Debug.LogError("CoveDepthDeepBox: no camera found.");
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
        File.WriteAllBytes(Path.Combine("Screenshots", "overworld-deepbox.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("CoveDepthDeepBox: saved Screenshots/overworld-deepbox.png");
    }
}
