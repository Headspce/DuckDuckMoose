using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Level 3: ribbed peaks standing in fog at night, with meteors always falling around them into glowing craters.</summary>
    public class MeteorMountains : World
    {
        public const float PeakHeight = 3.5f, LowPeak = 1.35f;
        const float Depth = 1.5f;

        class Meteor
        {
            public Transform Body, Tail;
            public Material Skin;
            public Vector3 End;
            public float Age, Life;
            public int Crater;
        }

        Material[] embers, halos;
        float[] heat = new float[5];
        Transform[] sparks;
        Meteor[] meteors;
        readonly Dice falling = new Dice(77);
        static readonly Vector3 FallFrom = new Vector3(-0.42f, 1f, 0.1f);

        protected override void Setup()
        {
            Size = new Vector2(11f, 8f);
            SkyName = "SkyMountains";
            Light.SunDirection = new Vector3(0.6f, -0.65f, 0.3f);
            Light.Sun = new Color(0.66f, 0.68f, 0.77f);
            Light.Above = new Color(0.37f, 0.39f, 0.49f);
            Light.Below = new Color(0.22f, 0.21f, 0.29f);
        }

        protected override void Build()
        {
            var dice = new Dice(33);
            Shadow.SetVector("_Look", new Vector4(0f, Root.position.y + 0.24f, 0f, 1f));
            BuildTerrain(dice);
            BuildPeaks();
            BuildCraters();
            BuildFog(dice);
            BuildMeteors(dice);
        }

        /// <summary>Where the meteors land, and how wide each crater is.</summary>
        static readonly Vector3[] Craters = { new Vector3(-0.4f, 0.75f, -2.5f), new Vector3(4.3f, 0.6f, -2.9f), new Vector3(-4.6f, 0.5f, 0.5f), new Vector3(2.2f, 0.42f, -3.2f), new Vector3(4.6f, 0.5f, 0.2f) };

        float Height(float x, float z)
        {
            Vector3 at = new Vector3(x, 0f, z);
            float land = 0.12f + 0.16f * Sculpt.Fbm(at * 0.8f, 3) + 0.12f * Sculpt.Ridge(at * 1.4f, 4);
            foreach (Vector3 crater in Craters)
            {
                float d = new Vector2(crater.x - x, crater.z - z).magnitude / crater.y * (1f + 0.12f * Sculpt.Noise(at * 3f));
                // A bowl with a raised lip.
                if (d < 1f) land = Mathf.Lerp(-0.16f, 0.26f, d * d * d);
                else land += 0.16f * Mathf.Exp(-(d - 1f) * 4f);
            }
            return land * Inside(x, z, 0.4f);
        }

        void BuildTerrain(Dice dice)
        {
            var kit = new MeshKit();
            Color dust = Look.Hex(0xA8A3A8), dark = Look.Hex(0x504C58), burnt = Look.Hex(0x3A2A34);
            Ground(kit, 230, 168, Height, (x, z) =>
            {
                Vector3 at = new Vector3(x, 0f, z);
                Color c = Color.Lerp(dark, dust, Mathf.Clamp01(0.45f + Sculpt.Fbm(at * 0.9f, 3) + Height(x, z) * 1.4f));
                foreach (Vector3 crater in Craters)
                {
                    float d = new Vector2(crater.x - x, crater.z - z).magnitude / crater.y;
                    c = Color.Lerp(c, burnt, 0.85f * Mathf.Clamp01(1.5f - d));
                }
                return c;
            });
            Color[] stone = { Look.Hex(0x928D95), Look.Hex(0xA9A4A9), Look.Hex(0x6C6874) };
            for (int i = 0; i < 90; i++)
            {
                float x = dice.Range(-5.2f, 5.2f), z = dice.Range(-3.8f, 0.5f), r = dice.Range(0.05f, 0.22f);
                if (NearPuck(x, z, 1.4f)) continue;
                kit.Rock(new Vector3(x, Height(x, z) + r * 0.2f, z), new Vector3(r * 1.3f, r, r * 1.15f), dice.Pick(stone), dice, 11);
            }
            kit.Spawn("Ground", Root, Light.Covered("RockPhoto", 0.17f, 0.17f, 0.6f, 1f));
            var sides = new MeshKit();
            SculptedSides(sides, Surface.Plain, 0.26f, Height, new Layer(0xA8A3A8, 0.24f, 0.06f), new Layer(0x6C6772, 0.72f, 0.1f), new Layer(0x8B8590, 1f, 0.07f), new Layer(0x4C4854, Depth, 0f));
            sides.Spawn("Cliffs", Root, Light.Covered("RockPhoto", 0.34f, 0.24f, 0.85f, 1.1f));
        }

        void BuildPeaks()
        {
            var kit = new MeshKit();
            Color groove = Look.Hex(0x4B4854), rib = Look.Hex(0xC9C3CB);
            // The great broken-off peak, with its shoulders.
            Spire(kit, new Vector3(0.3f, 0f, 1.3f), 2.9f, PeakHeight / 0.68f, 0.68f, 21, groove, rib, 2.5f);
            Spire(kit, new Vector3(-1.35f, 0f, 1.7f), 1.7f, 2.9f, 1f, 22, groove, rib, 1.7f);
            Spire(kit, new Vector3(2f, 0f, 1.6f), 1.7f, 3.1f, 1f, 23, groove, rib, 1.8f);
            Spire(kit, new Vector3(1.15f, 0f, 0.2f), 1.25f, 1.9f, 1f, 31, groove, rib, 1.8f);
            Spire(kit, new Vector3(-0.75f, 0f, 0.35f), 1.15f, 2.1f, 1f, 32, groove, rib, 1.8f);
            Spire(kit, new Vector3(3.1f, 0f, 2.1f), 1.25f, 2.3f, 1f, 33, groove, rib, 1.7f);
            Spire(kit, new Vector3(-2.6f, 0f, 2.2f), 1.3f, 2.5f, 1f, 34, groove, rib, 1.8f);
            // Farther peaks at the back corners.
            Spire(kit, new Vector3(-3.7f, 0f, 2.4f), 1.6f, 3.6f, 1f, 24, groove, rib, 2.4f);
            Spire(kit, new Vector3(-4.5f, 0f, 1.9f), 1f, 2f, 1f, 25, groove, rib, 1.7f);
            Spire(kit, new Vector3(4f, 0f, 2.5f), 1.5f, 3.2f, 1f, 26, groove, rib, 1.8f);
            // Foothills in front, one of them flat on top for the first puck.
            Spire(kit, new Vector3(-3f, 0f, -1.9f), 1.75f, LowPeak / 0.5f, 0.5f, 27, groove, rib, 2.4f);
            Spire(kit, new Vector3(-4.05f, 0f, -1.35f), 1f, 1.6f, 1f, 28, groove, rib, 1.7f);
            Spire(kit, new Vector3(2.55f, 0f, -1.35f), 1.5f, 2.1f, 1f, 29, groove, rib, 1.6f);
            Spire(kit, new Vector3(3.35f, 0f, -1.2f), 1.05f, 1.5f, 1f, 30, groove, rib, 1.4f);
            kit.Spawn("Peaks", Root, Light.Covered("CliffPhoto", 0.42f, 0.24f, 0.85f, 1.3f), Shadow);
        }

        void BuildCraters()
        {
            embers = new Material[Craters.Length];
            halos = new Material[Craters.Length];
            for (int n = 0; n < Craters.Length; n++)
            {
                Vector3 crater = Craters[n];
                const int around = 90, rings = 26;
                var p = new Vector3[around + 1, rings + 1];
                var c = new Color[around + 1, rings + 1];
                Color hot = Look.Hex(0xFFE08A), glow = Look.Hex(0xFF6A1F);
                for (int i = 0; i <= around; i++)
                {
                    float a = (i % around) * Mathf.PI * 2f / around;
                    for (int k = 0; k <= rings; k++)
                    {
                        float r = (float)k / rings;
                        float x = crater.x + Mathf.Cos(a) * r * crater.y, z = crater.z + Mathf.Sin(a) * r * crater.y;
                        p[i, k] = new Vector3(x, Height(x, z) + 0.03f, z);
                        // Molten rock shows through the cracks, hottest in the middle.
                        float crack = 1f - Mathf.Abs(Sculpt.Noise(new Vector3(x * 5f, n * 4f, z * 5f))) * 1.9f, heat = Mathf.Clamp01(1.05f - r);
                        float on = Mathf.Clamp01(Mathf.Max(crack * 1.3f, (heat - 0.4f) * 2.4f)) * Mathf.Clamp01(heat * 3f);
                        c[i, k] = Color.Lerp(glow, hot, on * heat);
                        c[i, k].a = on;
                    }
                }
                var kit = new MeshKit { Glow = 1f };
                kit.Sheet(p, c, Vector3.up);
                embers[n] = Light.Glass();
                kit.Spawn("Embers", Root, embers[n]);
                halos[n] = Light.Glass();
                halos[n].renderQueue = 3010;
                Transform halo = Glimmer(crater.y * 2.2f, Look.Hex(0xFF7A2C, 0.5f)).Spawn("Firelight", Root, halos[n]);
                halo.localPosition = new Vector3(crater.x, 0.32f, crater.z);
            }
            // Sparks drifting up out of the craters.
            sparks = new Transform[26];
            var spark = new MeshKit { Glow = 1f };
            spark.Ball(Vector3.zero, 0.022f, Look.Hex(0xFFD27A), 6);
            Mesh mesh = spark.Build("Spark");
            for (int i = 0; i < sparks.Length; i++) sparks[i] = Spawn("Spark", mesh, Solid);
        }

        void BuildFog(Dice dice)
        {
            var pieces = new List<Vector4>();
            // Around the feet of the peaks, thickest at the back.
            Vector3[] feet =
            {
                new Vector3(-1.9f, 0.45f, 0.1f), new Vector3(-0.7f, 0.4f, -0.9f), new Vector3(1f, 0.4f, -0.8f), new Vector3(2.5f, 0.55f, 0.2f), new Vector3(3.7f, 0.6f, 0.9f), new Vector3(-3.2f, 0.6f, 0.9f),
                new Vector3(-4.7f, 0.5f, 1.2f), new Vector3(4.9f, 0.6f, 1.8f), new Vector3(-5.2f, 0.7f, 3f), new Vector3(5.3f, 0.7f, 3.2f), new Vector3(-2f, 0.9f, 3.6f), new Vector3(2.2f, 0.9f, 3.7f),
                new Vector3(-4.3f, 0.25f, -2.9f), new Vector3(-2f, 0.25f, -3.1f), new Vector3(1.6f, 0.3f, -2.2f), new Vector3(3.6f, 0.3f, -2.1f)
            };
            foreach (Vector3 f in feet)
                for (int k = 0; k < 3; k++) pieces.Add(new Vector4(f.x + dice.Range(-0.6f, 0.6f), f.y + dice.Range(-0.2f, 0.12f), f.z + dice.Range(-0.3f, 0.3f), dice.Range(1.5f, 2.4f)));
            Color tint = new Color(0.7f, 0.76f, 0.98f), shade = new Color(0.27f, 0.3f, 0.52f);
            Mist("Fog", pieces, dice, tint, shade, 0.62f);
            Skirt(dice, tint, shade, Depth, 0.9f);
        }

        Meteor NewMeteor(Mesh rock, Mesh tail)
        {
            var m = new Meteor();
            m.Body = Spawn("Meteor", rock, Solid);
            m.Skin = Light.Glass();
            m.Tail = Spawn("Tail", tail, m.Skin);
            m.Tail.SetParent(m.Body, false);
            return m;
        }

        Transform Spawn(string name, Mesh mesh, Material skin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return go.transform;
        }

        void BuildMeteors(Dice dice)
        {
            var kit = new MeshKit { Glow = 0.55f };
            kit.Ball(Vector3.zero, 0.2f, Look.Hex(0x9A4A33), 7);
            kit.Glow = 1f;
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = new Vector3(dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f)).normalized;
                kit.Ball(d * 0.14f, 0.08f, i % 2 == 0 ? Look.Hex(0xFFB13B) : Look.Hex(0xFF6A2A), 6);
            }
            Mesh rock = kit.Build("Meteor");

            // The tail points up the rock's forward axis, brightest in the middle.
            kit = new MeshKit { Glow = 1f };
            Color clear = Look.Hex(0xFF4A2A, 0f);
            kit.Tube(Vector3.zero, new Vector3(0f, 0f, 2.7f), 0.25f, 0.02f, 12, Look.Hex(0xFF5A22, 0.55f), clear);
            kit.Tube(Vector3.zero, new Vector3(0f, 0f, 1.8f), 0.17f, 0.02f, 10, Look.Hex(0xFFB43C, 0.8f), Look.Hex(0xFF8A2A, 0f));
            kit.Tube(Vector3.zero, new Vector3(0f, 0f, 1f), 0.1f, 0.02f, 8, Look.Hex(0xFFF6CF, 0.95f), Look.Hex(0xFFD86B, 0f));
            Mesh tail = kit.Build("Tail");

            meteors = new Meteor[9];
            for (int i = 0; i < meteors.Length; i++)
            {
                meteors[i] = NewMeteor(rock, tail);
                Launch(meteors[i]);
                meteors[i].Age = i / (float)meteors.Length * meteors[i].Life;
            }
        }

        void Launch(Meteor m)
        {
            // Most hit a crater. The rest sink into the fog behind the peaks.
            m.Crater = falling.Chance(0.6f) ? (int)falling.Range(0f, Craters.Length - 0.01f) : -1;
            m.End = m.Crater >= 0 ? new Vector3(Craters[m.Crater].x, 0f, Craters[m.Crater].z) : new Vector3(falling.Range(-5f, 5f), -0.4f, falling.Range(3.2f, 3.9f));
            m.Age = 0f;
            m.Life = falling.Range(1.5f, 2.4f);
        }

        public override void Tick(float time, float dt)
        {
            for (int i = 0; i < Craters.Length; i++)
            {
                // Flares when something lands, then dies down.
                heat[i] = Mathf.MoveTowards(heat[i], 0f, dt * 0.7f);
                float simmer = 0.8f + 0.15f * Mathf.Sin(time * 1.3f + i * 2f);
                Look.Fade(embers[i], Mathf.Clamp01(simmer + 0.5f * heat[i]));
                Look.Fade(halos[i], 0.75f * simmer + 1.2f * heat[i] * heat[i]);
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                float t = Mathf.Repeat(time * (0.22f + i % 5 * 0.03f) + i * 0.37f, 1f);
                Vector3 crater = Craters[i % Craters.Length];
                sparks[i].localPosition = new Vector3(crater.x + Mathf.Sin(i * 5.3f + t * 3f) * 0.3f, 0.1f + t * 1.5f, crater.z + Mathf.Cos(i * 3.7f + t * 2f) * 0.25f);
                sparks[i].localScale = Vector3.one * Mathf.Sin(t * Mathf.PI);
            }
            foreach (Meteor m in meteors)
            {
                m.Age += dt;
                if (m.Age >= m.Life)
                {
                    if (m.Crater >= 0) heat[m.Crater] = 1f;
                    Launch(m);
                }
                float t = m.Age / m.Life;
                m.Body.localPosition = m.End + FallFrom * (8f * (1f - t));
                m.Body.localRotation = Quaternion.LookRotation(FallFrom, Vector3.forward);
                float fade = Mathf.Clamp01(t * 5f) * Mathf.Clamp01((1f - t) * 5f);
                m.Body.localScale = Vector3.one * (0.35f + 0.65f * fade);
                Look.Fade(m.Skin, fade);
            }
        }
    }
}
