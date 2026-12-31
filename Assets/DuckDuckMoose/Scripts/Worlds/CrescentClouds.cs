using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Level 5: jagged peaks rising out of a cloud, under a crescent moon and a constellation.</summary>
    public class CrescentClouds : World
    {
        /// <summary>The ledges that hold the pucks on the tall peak and on the small one in front.</summary>
        public const float HighLedge = 2.7f, LowLedge = 1.15f;

        Transform moon;
        Transform[] stars;
        Material[] starSkin;

        protected override void Setup()
        {
            SkyName = "SkyCrescent";
            Light.SunDirection = new Vector3(0.62f, -0.6f, 0.45f);
            Light.Sun = new Color(0.62f, 0.62f, 0.6f);
            Light.Above = new Color(0.6f, 0.66f, 0.74f);
            Light.Below = new Color(0.4f, 0.44f, 0.52f);
        }

        protected override void Build()
        {
            var dice = new Dice(55);
            BuildPeaks();
            BuildCloud(dice);
            BuildMoon();
            BuildConstellation();
            BuildStars(dice);
        }

        void BuildPeaks()
        {
            var kit = new MeshKit();
            Color groove = Look.Hex(0x5E5A55), rib = Look.Hex(0xC4BBAC);
            // The tall one with its shoulders, the one behind, and the small one in front.
            Spire(kit, new Vector3(-1.9f, 0f, 2f), 2.1f, 5.9f, 1f, 1, groove, rib);
            Spire(kit, new Vector3(-1.05f, 0f, 1.75f), 1.8f, 4.3f, 1f, 2, groove, rib);
            Spire(kit, new Vector3(-3f, 0f, 1.6f), 1.5f, 3f, 1f, 3, groove, rib);
            Spire(kit, new Vector3(-0.25f, 0f, 1.35f), 1.5f, 2.9f, 1f, 4, groove, rib);
            Spire(kit, new Vector3(-1.75f, 0f, 0.35f), 1.75f, HighLedge / 0.52f, 0.52f, 5, groove, rib);

            Spire(kit, new Vector3(2f, 0f, 2.3f), 1.8f, 4.7f, 1f, 6, groove, rib);
            Spire(kit, new Vector3(2.75f, 0f, 2.1f), 1.45f, 3.4f, 1f, 7, groove, rib);
            Spire(kit, new Vector3(1.3f, 0f, 1.9f), 1.2f, 2.4f, 1f, 8, groove, rib);

            Spire(kit, new Vector3(3f, 0f, -0.35f), 1.35f, 3.2f, 1f, 9, groove, rib);
            Spire(kit, new Vector3(3.65f, 0f, -0.4f), 1.05f, 2.1f, 1f, 10, groove, rib);
            Spire(kit, new Vector3(2.8f, 0f, -1.35f), 1.45f, LowLedge / 0.46f, 0.46f, 11, groove, rib);

            Material rock = Light.Covered("CliffPhoto", 0.42f, 0.24f, 0.8f, 1.2f);
            rock.renderQueue = 2895;
            rock.SetVector("_Fog", new Color(0.87f, 0.9f, 0.95f));
            rock.SetVector("_FogHeight", new Vector4(1.2f, 0.15f, 0f, 0f));
            kit.Spawn("Peaks", Root, rock);
        }

        void BuildCloud(Dice dice)
        {
            var puffs = new System.Collections.Generic.List<Vector4>();
            for (int i = 0; i < 120; i++)
            {
                float a = dice.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(dice.Range(0f, 1f));
                float lumps = Sculpt.Noise(new Vector3(Mathf.Cos(a) * r * 2.2f, 4f, Mathf.Sin(a) * r * 2.2f));
                // Deep and heaped up in the middle, thin at the rim.
                puffs.Add(new Vector4(Mathf.Cos(a) * r * 5.6f, dice.Range(-2.2f, 0.1f) * (1.1f - 0.6f * r) + 0.35f * lumps, Mathf.Sin(a) * r * 3.7f, dice.Range(2.6f, 4.8f) * (1.1f - 0.45f * r)));
            }
            // Bigger heaps piled up around the back and the sides.
            for (int i = 0; i < 22; i++)
            {
                float a = Mathf.Lerp(-25f, 205f, i / 21f) * Mathf.Deg2Rad;
                puffs.Add(new Vector4(Mathf.Cos(a) * dice.Range(4.6f, 5.6f), dice.Range(0f, 0.8f), Mathf.Sin(a) * dice.Range(3.2f, 4.2f), dice.Range(2.2f, 3.4f)));
            }
            Color white = new Color(0.94f, 0.975f, 1f), hollow = new Color(0.52f, 0.62f, 0.78f);
            // First the cloud, then the peaks standing in it, then the wisps in front of them.
            Mist("Cloud", puffs, dice, white, hollow, 0.94f).renderQueue = 2890;
            puffs.Clear();
            // Wisps lapping at the rocks.
            Vector3[] feet =
            {
                new Vector3(-3.6f, 0.75f, 0.5f), new Vector3(-0.3f, 0.7f, -0.4f), new Vector3(0.8f, 0.8f, 0.7f), new Vector3(1.9f, 0.7f, 0.9f),
                new Vector3(4f, 0.6f, 0.6f), new Vector3(4.3f, 0.3f, -1.6f), new Vector3(2.4f, 0.25f, -2.7f), new Vector3(1.4f, 0.35f, -1.5f), new Vector3(-2.9f, 0.5f, -1.1f)
            };
            foreach (Vector3 f in feet) puffs.Add(new Vector4(f.x, f.y, f.z, dice.Range(1.5f, 2.2f)));
            Mist("Wisps", puffs, dice, white, hollow, 0.7f);
        }

        void BuildMoon()
        {
            const int along = 60, across = 16;
            const float outer = 1.05f;
            var p = new Vector3[along + 1, across + 1];
            var c = new Color[along + 1, across + 1];
            Color silver = Look.Hex(0xF4F3EE), dim = Look.Hex(0x9FA6B2);
            for (int i = 0; i <= along; i++)
            {
                float s = (float)i / along, a = Mathf.Lerp(-202f, 38f, s) * Mathf.Deg2Rad;
                float thick = 0.01f + 0.52f * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(s * Mathf.PI)), 0.8f);
                Vector3 rim = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k <= across; k++)
                {
                    // A rounded section, bulging toward the camera.
                    float b = (float)k / across * Mathf.PI;
                    float inward = (1f - Mathf.Cos(b)) * 0.5f;
                    p[i, k] = rim * (outer - thick * inward) + Vector3.back * (Mathf.Sin(b) * thick * 0.55f);
                    float pits = Sculpt.Fbm(p[i, k] * 3.2f, 4) + 0.6f * Sculpt.Noise(p[i, k] * 7f);
                    c[i, k] = Color.Lerp(dim, silver, Mathf.Clamp01(0.72f + pits * 0.7f));
                }
            }
            var kit = new MeshKit { Glow = 0.45f, Surface = Surface.Snow };
            kit.Sheet(p, c, Vector3.back);
            moon = kit.Spawn("Moon", Root, Light.Plants(Vector3.zero, 0f));
            moon.localPosition = new Vector3(-6.6f, 2.6f, 4.4f);
        }

        void BuildConstellation()
        {
            // The plough: a bent handle and a bowl.
            Vector2[] at =
            {
                new Vector2(-2.6f, 1.95f), new Vector2(-1.9f, 1f), new Vector2(-0.95f, 0.75f), new Vector2(0f, 0.4f),
                new Vector2(1.1f, -0.9f), new Vector2(1.6f, -0.15f), new Vector2(0.65f, 0.85f)
            };
            var kit = new MeshKit { Glow = 1f };
            Color line = Look.Hex(0xF2F0E6), star = Look.Hex(0xFFFDF2);
            for (int i = 0; i < at.Length; i++)
            {
                Vector2 to = i + 1 < at.Length ? at[i + 1] : at[3];
                kit.Tube(at[i], to, 0.018f, line, 6);
                kit.Ball(at[i], 0.06f, star, 10);
            }
            Transform plough = kit.Spawn("Constellation", Root, Solid);
            plough.localPosition = new Vector3(7f, 2.4f, 4.4f);
            // Faces the camera, which looks down from the front.
            plough.localRotation = Quaternion.Euler(45f, 0f, 0f);
        }

        void BuildStars(Dice dice)
        {
            stars = new Transform[4];
            starSkin = new Material[stars.Length];
            for (int s = 0; s < stars.Length; s++)
            {
                var kit = new MeshKit { Glow = 1f };
                for (int i = 0; i < 20; i++)
                {
                    Vector3 at = new Vector3(dice.Range(-11f, 11f), dice.Range(-3f, 4f), dice.Range(-3f, 5.5f));
                    // Not in front of the peaks or the cloud.
                    if (Mathf.Abs(at.x) < 6.2f && at.y > -2f && at.z < 3f) continue;
                    float r = dice.Range(0.015f, 0.035f);
                    kit.Ball(at, r, Look.Hex(0xFFFCEF), 6);
                    kit.Ball(at, r * 2.6f, Look.Hex(0xDDEBFF, 0.22f), 8);
                }
                starSkin[s] = Light.Glass();
                stars[s] = kit.Spawn("Stars", Root, starSkin[s]);
            }
        }

        public override void Tick(float time, float dt)
        {
            moon.localPosition = new Vector3(-6.6f, 2.6f + Mathf.Sin(time * 0.5f) * 0.12f, 4.4f);
            moon.localRotation = Quaternion.Euler(45f, 0f, 28f + Mathf.Sin(time * 0.4f) * 4f);
            for (int s = 0; s < stars.Length; s++) Look.Fade(starSkin[s], 0.65f + 0.35f * Mathf.Sin(time * (0.9f + s * 0.23f) + s * 1.9f));
        }
    }
}
