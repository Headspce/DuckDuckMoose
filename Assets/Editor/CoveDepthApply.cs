using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PERMANENT version of the Nov 10 cove-depth test (CoveDepthTest).
/// Tyler approved the effect on 2026-11-12 ("we need it done [in] the graphic
/// itself"). Design history: first the box was transparent as a WHOLE (a
/// clear volume, miniature-in-a-tank); Tyler then superseded that on
/// 2026-11-12 (~2:53 PM CT): ONLY the FRONT face stays transparent - every
/// other face of the box is opaque deep water.
///
/// What this does, in Assets/Scenes/Overworld.unity, and then SAVES:
///  1. Mirrors every above-water mesh renderer of the "cozyCove" diorama
///     under the Water_Top waterline (flipped Y), tinted a saturated deep
///     blue with a faint emissive so the rock/arch silhouette stays legible
///     inside the volume instead of going near-black (the round-2 weakness).
///  2. Adds ONE "deep water box" volume under the board, built as a custom
///     two-submesh cube: submesh 0 is the FRONT face only, in the clear
///     glass material (light aqua, alpha 0.12, both faces, depth-write
///     off); submesh 1 is the other five faces (sides, back, top, bottom)
///     in an opaque deep-blue material, depth-write on. "Front" = the face
///     toward the scene's Main Camera: the Overworld camera is unparented
///     at world (0, 1.95, -13.13) looking along +Z, and the box spans
///     z -4.11..+2.71, so the camera-facing side is the box's -Z face.
///     Both box materials render both faces (Cull off): looking through
///     the clear front you must still see the INSIDE of the back/side
///     walls, which backface culling would erase.
///  3. Adds a deep-blue fade disc just above the box floor so the mirrored
///     rock grounds out instead of ending on a hard edge.
/// Everything lives under one scene root, "CoveDepth_Underwater", so it can
/// be toggled or deleted as a unit. Materials are real assets under
/// Assets/Materials/CoveDepth/ (created on first run, reused after).
///
/// The water surface objects and their shader are NOT touched, and no
/// gameplay code is modified - this only adds static visual geometry.
/// Idempotent: an existing "CoveDepth_Underwater" root is rebuilt from
/// scratch, so re-running after diorama edits refreshes the mirror.
///
/// Invoked via: -executeMethod CoveDepthApply.ApplyAndSave
/// </summary>
public static class CoveDepthApply
{
    private const string ScenePath = "Assets/Scenes/Overworld.unity";
    private const string RootName = "CoveDepth_Underwater";
    private const string MatFolder = "Assets/Materials/CoveDepth";

    public static void ApplyAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("CoveDepthApply: opened " + scene.path);

        GameObject cove = GameObject.Find("cozyCove");
        if (cove == null)
        {
            Debug.LogError("CoveDepthApply: 'cozyCove' object not found.");
            EditorApplication.Exit(1);
            return;
        }

        // Rebuild from scratch: remove any previous version of the effect
        // BEFORE collecting renderers, so the mirror never mirrors itself.
        var old = GameObject.Find(RootName);
        if (old != null)
        {
            Object.DestroyImmediate(old);
            Debug.Log("CoveDepthApply: removed previous " + RootName);
        }

        // Waterline: the Water_Top object's height (2.87 in the Nov 10 tests).
        float waterY = float.NaN;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "Water_Top") { waterY = t.position.y; break; }
        }

        var renderers = cove.GetComponentsInChildren<MeshRenderer>(true);
        Debug.Log("CoveDepthApply: cove renderers = " + renderers.Length);

        if (float.IsNaN(waterY))
        {
            float minY = float.MaxValue;
            foreach (var r in renderers) minY = Mathf.Min(minY, r.bounds.min.y);
            waterY = minY + 0.05f;
        }
        Debug.Log("CoveDepthApply: waterline Y = " + waterY);

        // --- Materials (persistent assets, not runtime-only) ---
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/Materials", "CoveDepth");

        // Mirrored rock: lighter, more saturated deep blue than the test's
        // (0.04, 0.10, 0.16), plus a faint emissive - the test mirror went
        // near-black and merged with the fade disc; this keeps the
        // silhouette readable through the clear box.
        var deepMat = LoadOrCreateMaterial(MatFolder + "/CoveDeepReflection.mat", "CoveDeepReflection");
        deepMat.SetColor("_BaseColor", new Color(0.07f, 0.27f, 0.45f, 1f));
        if (deepMat.HasProperty("_Smoothness")) deepMat.SetFloat("_Smoothness", 0.35f);
        deepMat.SetColor("_EmissionColor", new Color(0.0f, 0.045f, 0.085f, 1f));
        deepMat.EnableKeyword("_EMISSION");

        // Front-face glass (Tyler's Nov 12 update): ONLY the face toward
        // the board camera stays clear. Same recipe as the original
        // whole-box glass: light aqua at alpha 0.12, both faces rendered,
        // no depth write - one faint tint layer over the mirrored cove.
        var boxMat = LoadOrCreateMaterial(MatFolder + "/CoveDeepWaterBox.mat", "CoveDeepWaterBox");
        boxMat.SetColor("_BaseColor", new Color(0.50f, 0.80f, 0.90f, 0.12f));
        if (boxMat.HasProperty("_Surface")) boxMat.SetFloat("_Surface", 1f); // transparent
        if (boxMat.HasProperty("_Blend")) boxMat.SetFloat("_Blend", 0f);     // alpha blend
        if (boxMat.HasProperty("_ZWrite")) boxMat.SetFloat("_ZWrite", 0f);
        if (boxMat.HasProperty("_Cull")) boxMat.SetFloat("_Cull", 0f);       // both faces
        if (boxMat.HasProperty("_Smoothness")) boxMat.SetFloat("_Smoothness", 0.9f);
        boxMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        boxMat.renderQueue = 3000;

        // The other five faces: OPAQUE deep water (round-2 spirit - a solid
        // dark blue volume), depth-write ON. Cull off as well: through the
        // glass front, the inside of the back and side walls has to render,
        // and backface culling would erase exactly those surfaces. A faint
        // emissive (same as the mirror's) keeps the interior reading as
        // deep water instead of a black void under the scene lighting.
        var boxSolidMat = LoadOrCreateMaterial(MatFolder + "/CoveDeepWaterBoxSolid.mat", "CoveDeepWaterBoxSolid");
        boxSolidMat.SetColor("_BaseColor", new Color(0.05f, 0.16f, 0.27f, 1f));
        if (boxSolidMat.HasProperty("_Surface")) boxSolidMat.SetFloat("_Surface", 0f); // opaque
        if (boxSolidMat.HasProperty("_ZWrite")) boxSolidMat.SetFloat("_ZWrite", 1f);
        if (boxSolidMat.HasProperty("_Cull")) boxSolidMat.SetFloat("_Cull", 0f);       // both faces: interior walls must render
        if (boxSolidMat.HasProperty("_Smoothness")) boxSolidMat.SetFloat("_Smoothness", 0.55f);
        boxSolidMat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        boxSolidMat.SetColor("_EmissionColor", new Color(0.0f, 0.045f, 0.085f, 1f));
        boxSolidMat.EnableKeyword("_EMISSION");
        boxSolidMat.renderQueue = -1; // default opaque queue

        // Fade disc: deep blue (was near-black in the test) so the lighter
        // mirror contrasts against it instead of merging into it.
        var discMat = LoadOrCreateMaterial(MatFolder + "/CoveDeepFade.mat", "CoveDeepFade");
        discMat.SetColor("_BaseColor", new Color(0.03f, 0.10f, 0.18f, 1f));

        // --- Hierarchy root (identity transform at origin: children keep
        // the same world transforms the test used). ---
        var root = new GameObject(RootName);
        var mirrorRoot = new GameObject("UnderwaterReflection");
        mirrorRoot.transform.SetParent(root.transform, false);

        // --- Mirror the cove under the waterline (round-1/round-2 recipe) ---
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
        Debug.Log("CoveDepthApply: mirrored renderers = " + mirrored + ", mirror lowest Y = " + mirrorMinY);
        if (mirrored == 0)
        {
            Debug.LogError("CoveDepthApply: nothing was mirrored - aborting without saving.");
            EditorApplication.Exit(1);
            return;
        }

        // --- Locate the base slab for the box footprint (never modified) ---
        MeshRenderer slab = null;
        foreach (var r in renderers)
        {
            if (r.gameObject.name == "base_cozyCove") { slab = r; break; }
        }
        if (slab == null)
        {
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
            Debug.LogError("CoveDepthApply: base slab not found - aborting without saving.");
            EditorApplication.Exit(1);
            return;
        }
        Bounds slabBounds = slab.bounds;
        Debug.Log("CoveDepthApply: slab = " + slab.gameObject.name + " bounds = " + slabBounds);

        // --- The deep water box (round-2 v3 geometry, per-face materials) ---
        // Top tucks below the tilted plate's front rim (~waterY - 1.4);
        // bottom hangs past the mirrored rock's lowest point.
        // The mesh is a custom unit cube with two submeshes (see
        // BuildDeepWaterBoxMesh): submesh 0 = FRONT face (-Z, toward the
        // Main Camera at z = -13.13) in clear glass; submesh 1 = the other
        // five faces in opaque deep water.
        float boxTop = waterY - 1.4f;
        float boxBottom = Mathf.Min(mirrorMinY, waterY - 2.2f) - 0.45f;
        var box = new GameObject("CoveDeepWaterBox");
        box.transform.SetParent(root.transform, false);
        float boxH = boxTop - boxBottom;
        box.transform.position = new Vector3(slabBounds.center.x, boxBottom + boxH / 2f, slabBounds.center.z);
        box.transform.localScale = new Vector3(slabBounds.size.x + 0.08f, boxH, slabBounds.size.z + 0.08f);
        // The box mesh is a real asset (like the materials): an in-memory
        // mesh referenced by a saved scene does not survive a reload.
        var boxMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MatFolder + "/CoveDeepWaterBoxMesh.asset");
        if (boxMesh == null)
        {
            boxMesh = BuildDeepWaterBoxMesh();
            AssetDatabase.CreateAsset(boxMesh, MatFolder + "/CoveDeepWaterBoxMesh.asset");
            Debug.Log("CoveDepthApply: created mesh asset " + MatFolder + "/CoveDeepWaterBoxMesh.asset");
        }
        var boxFilter = box.AddComponent<MeshFilter>();
        boxFilter.sharedMesh = boxMesh;
        var boxRenderer = box.AddComponent<MeshRenderer>();
        boxRenderer.sharedMaterials = new Material[] { boxMat, boxSolidMat };
        boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        boxRenderer.receiveShadows = false;
        Debug.Log("CoveDepthApply: water box center = " + box.transform.position + " scale = " + box.transform.localScale + " top = " + boxTop + " bottom = " + boxBottom + " (front face -Z = glass, other faces opaque)");

        // --- Deep-fade disc just above the box floor ---
        Bounds coveBounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(cove.transform.position, Vector3.one);
        foreach (var r in renderers) coveBounds.Encapsulate(r.bounds);
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "CoveDeepFade";
        disc.transform.SetParent(root.transform, false);
        float radius = Mathf.Max(coveBounds.size.x, coveBounds.size.z) * 0.42f;
        disc.transform.position = new Vector3(coveBounds.center.x, boxBottom + 0.18f, coveBounds.center.z);
        disc.transform.localScale = new Vector3(radius, 0.1f, radius);
        disc.GetComponent<MeshRenderer>().sharedMaterial = discMat;
        Object.DestroyImmediate(disc.GetComponent<Collider>());

        // --- Save for real: materials + scene ---
        EditorUtility.SetDirty(deepMat);
        EditorUtility.SetDirty(boxMat);
        EditorUtility.SetDirty(boxSolidMat);
        EditorUtility.SetDirty(discMat);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        if (!saved)
        {
            Debug.LogError("CoveDepthApply: SaveScene returned false - aborting.");
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("CoveDepthApply: SAVED - Cozy Cove deep water effect is now permanent in " + ScenePath);
    }

    /// <summary>
    /// Unit cube centered on the origin (scaled by the object's transform),
    /// 24 vertices with per-face outward normals, split into two submeshes:
    /// submesh 0 = the FRONT face (-Z, the side facing the Overworld Main
    /// Camera), submesh 1 = the remaining five faces (+Z back, +/-X sides,
    /// +Y top, -Y bottom). Per-face vertex order runs around the perimeter;
    /// both materials render with Cull off, so winding is not load-bearing -
    /// the per-face normals carry the lighting.
    /// </summary>
    private static Mesh BuildDeepWaterBoxMesh()
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var normals = new System.Collections.Generic.List<Vector3>();
        var frontTris = new System.Collections.Generic.List<int>();
        var restTris = new System.Collections.Generic.List<int>();

        // Each face: outward normal, then its four perimeter corners.
        var faces = new (Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d)[]
        {
            // FRONT (-Z) - toward the Main Camera; this is the glass face.
            (new Vector3(0, 0, -1),
             new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
             new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f)),
            // BACK (+Z)
            (new Vector3(0, 0, 1),
             new Vector3(0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f),
             new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f)),
            // RIGHT (+X)
            (new Vector3(1, 0, 0),
             new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, 0.5f),
             new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f)),
            // LEFT (-X)
            (new Vector3(-1, 0, 0),
             new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, -0.5f),
             new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f)),
            // TOP (+Y)
            (new Vector3(0, 1, 0),
             new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f),
             new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)),
            // BOTTOM (-Y)
            (new Vector3(0, -1, 0),
             new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f),
             new Vector3(0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f)),
        };

        for (int f = 0; f < faces.Length; f++)
        {
            int baseIdx = verts.Count;
            var face = faces[f];
            verts.Add(face.a); verts.Add(face.b); verts.Add(face.c); verts.Add(face.d);
            for (int k = 0; k < 4; k++) normals.Add(face.n);
            var tris = (f == 0) ? frontTris : restTris;
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
            tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
        }

        var mesh = new Mesh { name = "CoveDeepWaterBoxMesh" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(frontTris, 0);
        mesh.SetTriangles(restTris, 1);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material LoadOrCreateMaterial(string path, string matName)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = matName;
            AssetDatabase.CreateAsset(mat, path);
            Debug.Log("CoveDepthApply: created material asset " + path);
        }
        return mat;
    }
}
