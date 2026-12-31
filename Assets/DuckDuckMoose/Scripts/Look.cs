using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>The light over one world, and the materials that use it.</summary>
    public class Look
    {
        public Vector3 SunDirection = new Vector3(0.45f, -0.8f, 0.4f);
        public Color Sun = new Color(0.55f, 0.52f, 0.45f);
        public Color Above = new Color(0.62f, 0.66f, 0.7f);
        public Color Below = new Color(0.4f, 0.38f, 0.42f);

        static bool tuned;

        /// <summary>Settings for the whole game, made once: a steady frame rate, and lighter pictures on phones.</summary>
        public static void Tune()
        {
            Shader.SetGlobalVector("_DDMHaze", new Vector4(0f, 0f, 0f, 0f));
            if (tuned) return;
            tuned = true;
            Application.targetFrameRate = 60;
            bool phone = Application.isMobilePlatform;
            Shader.SetGlobalFloat("_DDMLite", phone ? 1f : 0f);
            // Phone screens have far more dots than this look needs.
            if (phone && Screen.height > 900) Screen.SetResolution(Mathf.RoundToInt(Screen.width * 900f / Screen.height), 900, true);
        }

        public Material Solid(bool aboveWorld = false)
        {
            Material m = Make("DDM_Solid");
            m.SetVector("_Look", new Vector4(aboveWorld ? 1f : 0f, 0f, 0f, 1f));
            return m;
        }

        /// <summary>An extra material for a mesh, which draws a thin edge around it in a deep shade of the mesh's own colour.</summary>
        public Material Ink(float width = 1f)
        {
            Material m = Make("DDM_Ink");
            m.SetFloat("_Width", width);
            return m;
        }

        /// <summary>For grass and seaweed: both sides show, and the wind moves it.</summary>
        public Material Plants(Vector3 wind, float speed)
        {
            Material m = Solid();
            m.SetFloat("_Cull", 0f);
            m.SetVector("_Wind", new Vector4(wind.x, 0f, wind.z, speed));
            return m;
        }

        public Material Glass(bool aboveWorld = false, float waves = 0f, float cloudy = 0f, float opacity = 1f)
        {
            Material m = Make("DDM_Glass");
            m.SetVector("_Look", new Vector4(aboveWorld ? 1f : 0f, waves, cloudy, opacity));
            return m;
        }

        /// <summary>Cartoon water with waves rolling in. DDM_Sea.shader says what the mesh has to carry.</summary>
        public Material Sea()
        {
            return Make("DDM_Sea");
        }

        /// <summary>A second material for a mesh, which draws its shadow on the block's top.</summary>
        public Material Shadow(Vector3 center, Vector2 size, float strength)
        {
            Material m = Make("DDM_Shadow");
            m.SetVector("_Tint", new Vector4(0.06f, 0.05f, 0.16f, strength));
            m.SetVector("_Area", new Vector4(center.x - size.x / 2f, center.z - size.y / 2f, center.x + size.x / 2f, center.z + size.y / 2f));
            m.SetVector("_Look", new Vector4(0f, center.y + 0.02f, 0f, 1f));
            return m;
        }

        Material Make(string shader)
        {
            var m = new Material(Resources.Load<Shader>(shader));
            Apply(m);
            m.SetVector("_Finish", new Vector4(0.4f, 1f, -100f, 0f));
            if (shader == "DDM_Solid" || shader == "DDM_Glass") m.SetTexture("_Detail", Detail());
            return m;
        }

        /// <summary>Lights any material the same way as the rest of this world.</summary>
        public void Apply(Material m)
        {
            m.SetVector("_SunDir", SunDirection.normalized);
            m.SetVector("_SunColor", Sun);
            m.SetVector("_SkyColor", Above);
            m.SetVector("_GroundColor", Below);
        }

        /// <summary>A photo or drawing from Resources. They are ordinary JPEG or PNG files with the ending .bytes.</summary>
        public static Texture2D Picture(string name, TextureWrapMode up)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true, true) { name = name };
            picture.LoadImage(Resources.Load<TextAsset>(name).bytes, true);
            picture.wrapModeU = TextureWrapMode.Repeat;
            picture.wrapModeV = up;
            picture.filterMode = FilterMode.Trilinear;
            picture.anisoLevel = 8;
            return picture;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> photos = new System.Collections.Generic.Dictionary<string, Texture2D>();

        /// <summary>A repeating photo that several worlds can share.</summary>
        public static Texture2D Photo(string name)
        {
            Texture2D photo;
            if (!photos.TryGetValue(name, out photo) || photo == null) photos[name] = photo = Picture(name, TextureWrapMode.Repeat);
            return photo;
        }

        /// <summary>Covers a mesh with a photo from Resources. The mesh's own colour tints it.</summary>
        /// <param name="across">How often the photo repeats per unit, sideways and upward.</param>
        /// <param name="relief">How much the photo's light and dark parts stand out.</param>
        public Material Covered(string photo, float across, float up, float strength = 1f, float relief = 1f)
        {
            Material m = Make("DDM_Photo");
            m.SetTexture("_Photo", Photo(photo));
            m.SetVector("_Finish", new Vector4(across, up, strength, relief));
            m.SetVector("_FogHeight", new Vector4(-100f, -200f, 0f, 0f));
            m.SetFloat("_Cull", 2f);
            m.renderQueue = 2000;
            return m;
        }

        static Texture2DArray detail;

        static Texture2DArray Detail()
        {
            if (detail != null) return detail;
            const int size = 512, slices = 9;
            byte[] raw = Resources.Load<TextAsset>("SurfaceDetail").bytes;
            detail = new Texture2DArray(size, size, slices, TextureFormat.RGBA32, true, true) { name = "Surface detail" };
            detail.wrapMode = TextureWrapMode.Repeat;
            detail.filterMode = FilterMode.Trilinear;
            detail.anisoLevel = 8;
            for (int i = 0; i < slices; i++) detail.SetPixelData(raw, 0, i, i * size * size * 4);
            detail.Apply(true, true);
            return detail;
        }

        /// <summary>A soft round shadow to lay under something. Use it with Glass.</summary>
        public static MeshKit Spot(float radius, float strength)
        {
            var spot = new MeshKit { Glow = 1f };
            Color dark = Hex(0x140A28, strength), clear = Hex(0x140A28, 0f);
            for (int i = 0; i < 28; i++)
            {
                float a0 = i * Mathf.PI * 2f / 28, a1 = (i + 1) * Mathf.PI * 2f / 28;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius, d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                spot.Triangle(Vector3.zero, d0 * 0.57f, d1 * 0.57f, Vector3.up, dark);
                spot.Quad(d0 * 0.57f, d1 * 0.57f, d1, d0, Vector3.up, dark, dark, clear, clear, 0f, 0f, 0f, 0f);
            }
            return spot;
        }

        public static void Fade(Material m, float opacity)
        {
            Vector4 look = m.GetVector("_Look");
            look.w = opacity;
            m.SetVector("_Look", look);
        }

        /// <summary>Height of the sea, from -1 to 1. Keep in step with WaveHeight in DDM_Common.hlsl.</summary>
        public static float Wave(float x, float z, float time)
        {
            return 0.5f * Mathf.Sin(x * 0.9f + time * 1.3f) + 0.5f * Mathf.Sin(z * 1.3f - time * 1.1f + x * 0.4f);
        }

        public static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);
        }

        /// <summary>Lighter above 1, darker below 1.</summary>
        public static Color Tone(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r * amount), Mathf.Clamp01(c.g * amount), Mathf.Clamp01(c.b * amount), c.a);
        }
    }

    /// <summary>Repeatable random numbers, so the scenery is the same every time.</summary>
    public class Dice
    {
        readonly System.Random random;
        public Dice(int seed) { random = new System.Random(seed); }
        public float Range(float min, float max) { return min + (float)random.NextDouble() * (max - min); }
        public bool Chance(float odds) { return random.NextDouble() < odds; }
        public Color Pick(Color[] from) { return from[random.Next(from.Length)]; }
    }
}
