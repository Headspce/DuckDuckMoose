using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Builds a level's land and props in stretches, so a phone only draws the few that are in view,
    /// and joins everything in a stretch into a handful of meshes.
    /// </summary>
    public class Scenery
    {
        public const float Stretch = 24f;
        readonly Transform root;
        readonly Look light;
        readonly Stage stage;
        readonly SortedDictionary<int, MeshKit> near = new SortedDictionary<int, MeshKit>(), far = new SortedDictionary<int, MeshKit>(), leaves = new SortedDictionary<int, MeshKit>(), shades = new SortedDictionary<int, MeshKit>();
        readonly List<Vector3> clear = new List<Vector3>();

        /// <summary>How the wind moves the plants.</summary>
        public Vector3 Wind = new Vector3(0.12f, 0f, 0.03f);
        public float WindSpeed = 1.8f;
        public Material Solid { get; private set; }
        public Material Plants { get; private set; }
        public readonly Dice Dice;

        public Scenery(Transform root, Look light, Stage stage)
        {
            this.root = root;
            this.light = light;
            this.stage = stage;
            Solid = light.Solid();
            Dice = new Dice(41);
        }

        static MeshKit Pick(SortedDictionary<int, MeshKit> from, float x, float wide)
        {
            int at = Mathf.FloorToInt(x / wide);
            MeshKit kit;
            if (!from.TryGetValue(at, out kit)) from[at] = kit = new MeshKit();
            kit.At = Matrix4x4.identity;
            kit.Surface = Surface.Plain;
            kit.Glow = kit.Bend = 0f;
            return kit;
        }

        /// <summary>Solid things near the path. They get a thin edge.</summary>
        public MeshKit Near(float x) { return Pick(near, x, Stretch); }
        /// <summary>Solid things in the distance, without edges, in bigger stretches.</summary>
        public MeshKit Far(float x) { return Pick(far, x, Stretch * 2f); }
        /// <summary>Anything the wind moves.</summary>
        public MeshKit Leaves(float x) { return Pick(leaves, x, Stretch); }

        /// <summary>Keeps loose scenery away from somewhere the player needs to get at.</summary>
        public void KeepClear(float x, float z, float room) { clear.Add(new Vector3(x, z, room)); }

        public bool Free(float x, float z, float room = 0f)
        {
            foreach (Vector3 c in clear) if (new Vector2(c.x - x, c.y - z).magnitude < c.z + room) return false;
            return true;
        }

        /// <summary>A soft shadow on the ground under something.</summary>
        public void Shade(Vector3 at, float radius, float strength = 0.34f)
        {
            MeshKit kit = Pick(shades, at.x, Stretch);
            kit.Glow = 1f;
            Color dark = Look.Hex(0x140A28, strength), none = Look.Hex(0x140A28, 0f);
            const int sides = 12;
            at.y += 0.045f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius, d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                kit.Triangle(at, at + d0 * 0.55f, at + d1 * 0.55f, Vector3.up, dark);
                kit.Quad(at + d0 * 0.55f, at + d1 * 0.55f, at + d1, at + d0, Vector3.up, dark, dark, none, none, 0f, 0f, 0f, 0f);
            }
        }

        /// <summary>Joins everything up and puts it in the scene.</summary>
        public void Finish()
        {
            Plants = light.Plants(Wind, WindSpeed);
            Material ink = light.Ink(), dark = light.Glass();
            dark.renderQueue = 2985;
            foreach (MeshKit kit in near.Values) if (!kit.Empty) kit.Spawn("Things", root, Solid, ink);
            foreach (MeshKit kit in far.Values) if (!kit.Empty) kit.Spawn("Distance", root, Solid);
            foreach (MeshKit kit in leaves.Values) if (!kit.Empty) kit.Spawn("Plants", root, Plants);
            foreach (MeshKit kit in shades.Values) if (!kit.Empty) kit.Spawn("Shadows", root, dark);
        }

        /// <summary>
        /// The ground, fine where the player walks and coarse toward the horizon, with a cut front like a slab of cake.
        /// </summary>
        /// <param name="drawn">How high the land is anywhere. It can have ripples too small to feel.</param>
        /// <param name="paint">The colour at a place, given its height and how steep it is.</param>
        public void Ground(Func<float, float, float> drawn, Func<float, float, float, float, Color> paint, Surface surface, float left, float right, float front, float deep, Color[] layers, Material skin = null, float bottom = -4f, float fine = 0.5f)
        {
            Material m = skin ?? Solid;
            const float seam = 15f;
            for (float x0 = left; x0 < right - 0.1f; x0 += Stretch)
            {
                float x1 = Mathf.Min(x0 + Stretch, right);
                var rows = new List<float>();
                for (float z = front; z < seam; z += fine * (z < 6f ? 0.9f : 1.6f)) rows.Add(z);
                rows.Add(seam);
                var kit = new MeshKit { Surface = surface };
                Patch(kit, drawn, paint, x0, x1, Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / fine)), rows, 0f);
                if (layers != null) Face(kit, drawn, x0, x1, front, bottom, layers);
                kit.Spawn("Ground", root, m);
            }
            if (deep <= seam) return;
            for (float x0 = left; x0 < right - 0.1f; x0 += Stretch * 3f)
            {
                float x1 = Mathf.Min(x0 + Stretch * 3f, right);
                var rows = new List<float> { seam - 0.4f };
                for (float z = seam, step = 1.5f; z < deep; z += step, step *= 1.22f) rows.Add(z);
                rows.Add(deep);
                var kit = new MeshKit { Surface = surface };
                Patch(kit, drawn, paint, x0, x1, Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 2f)), rows, -0.35f);
                kit.Spawn("Far ground", root, m);
            }
        }

        static void Patch(MeshKit kit, Func<float, float, float> h, Func<float, float, float, float, Color> paint, float x0, float x1, int across, List<float> rows, float firstRow)
        {
            var p = new Vector3[across + 1, rows.Count];
            var n = new Vector3[across + 1, rows.Count];
            var c = new Color[across + 1, rows.Count];
            for (int i = 0; i <= across; i++)
            {
                for (int k = 0; k < rows.Count; k++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)i / across), z = rows[k], y = h(x, z);
                    float dx = (h(x + 0.15f, z) - h(x - 0.15f, z)) / 0.3f, dz = (h(x, z + 0.15f) - h(x, z - 0.15f)) / 0.3f;
                    p[i, k] = new Vector3(x, y + (k == 0 ? firstRow : 0f), z);
                    n[i, k] = new Vector3(-dx, 1f, -dz).normalized;
                    c[i, k] = paint(x, z, y, Mathf.Sqrt(dx * dx + dz * dz));
                }
            }
            kit.Sheet(p, n, c);
        }

        static void Face(MeshKit kit, Func<float, float, float> h, float x0, float x1, float front, float bottom, Color[] layers)
        {
            int across = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 0.6f));
            const int down = 9;
            var p = new Vector3[across + 1, down + 1];
            var c = new Color[across + 1, down + 1];
            for (int i = 0; i <= across; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)i / across), top = h(x, front);
                for (int k = 0; k <= down; k++)
                {
                    float t = (float)k / down, y = Mathf.Lerp(top, Mathf.Min(bottom, top - 0.5f), t);
                    float rough = Sculpt.Ridge(new Vector3(x, y, 0f) * 0.9f, 2);
                    p[i, k] = new Vector3(x, y, front - rough * 0.2f * Mathf.Clamp01(t * 8f));
                    c[i, k] = Look.Tone(layers[Mathf.Min(layers.Length - 1, Mathf.FloorToInt((top - y) * 1.1f + Mathf.Sin(x * 0.7f) * 0.2f + 0.2f))], 0.78f + rough * 0.3f);
                }
            }
            kit.Surface = Surface.Soil;
            kit.Sheet(p, c, Vector3.back);
        }
    }
}
