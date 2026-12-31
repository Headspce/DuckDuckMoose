using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Smooth random fields for shaping land. The same point always gives the same answer.</summary>
    public static class Sculpt
    {
        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
            }
        }

        static float Mix(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>Soft lumps, from -1 to 1.</summary>
        public static float Noise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float u = p.x - x, v = p.y - y, w = p.z - z;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            w = w * w * (3f - 2f * w);
            float near = Mix(Mix(Hash(x, y, z), Hash(x + 1, y, z), u), Mix(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), u), v);
            float far = Mix(Mix(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), u), Mix(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), u), v);
            return Mix(near, far, w);
        }

        /// <summary>Lumps with smaller lumps on them, roughly -0.6 to 0.6.</summary>
        public static float Fbm(Vector3 p, int layers)
        {
            float sum = 0f, size = 0.5f;
            for (int i = 0; i < layers; i++)
            {
                sum += Noise(p) * size;
                p = p * 2.03f + new Vector3(17.1f, 9.7f, 31.3f);
                size *= 0.5f;
            }
            return sum;
        }

        /// <summary>Sharp crests with valleys between, from 0 to 1.</summary>
        public static float Ridge(Vector3 p, int layers)
        {
            float sum = 0f, size = 0.55f;
            for (int i = 0; i < layers; i++)
            {
                float crest = 1f - Mathf.Abs(Noise(p));
                sum += crest * crest * size;
                p = p * 2.1f + new Vector3(5.3f, 21.9f, 13.7f);
                size *= 0.45f;
            }
            return sum;
        }
    }
}
