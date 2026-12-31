using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Something small with two flapping wings: a gull, a crow or a butterfly.</summary>
    public class Flyer
    {
        readonly Transform body, left, right;
        readonly float beat, sweep, glide;

        Flyer(string name, Transform parent, Mesh bodyMesh, Mesh wing, Material skin, float size, float beat, float sweep, float glide)
        {
            body = Part(name, parent, bodyMesh, skin);
            body.localScale = Vector3.one * size;
            left = Part("Left wing", body, wing, skin);
            right = Part("Right wing", body, wing, skin);
            left.localScale = new Vector3(-1f, 1f, 1f);
            this.beat = beat;
            this.sweep = sweep;
            this.glide = glide;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, Material skin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return go.transform;
        }

        /// <summary>About one unit from wing tip to wing tip. The material has to show both sides.</summary>
        public static Flyer Bird(Transform parent, Material skin, float size, Color feathers, Color back, Color tips, Color beak)
        {
            var kit = new MeshKit();
            kit.Ball(Vector3.zero, new Vector3(0.065f, 0.06f, 0.2f), 10, 7, (u, v) => Color.Lerp(feathers, back, v * 1.6f - 0.5f));
            kit.Ball(new Vector3(0f, 0.035f, 0.2f), 0.05f, feathers, 9);
            kit.Tube(new Vector3(0f, 0.03f, 0.23f), new Vector3(0f, 0.015f, 0.32f), 0.018f, 0.004f, 6, beak, beak);
            kit.Triangle(new Vector3(0f, 0.01f, -0.14f), new Vector3(-0.07f, 0.01f, -0.33f), new Vector3(0.07f, 0.01f, -0.33f), Vector3.up, tips);
            var wing = new MeshKit();
            // An inner and an outer half, swept back, with feathers at the tip.
            Vector3 a = new Vector3(0.03f, 0.02f, 0.11f), b = new Vector3(0.03f, 0.02f, -0.08f), c = new Vector3(0.24f, 0.06f, 0.16f), d = new Vector3(0.24f, 0.05f, -0.05f);
            wing.Quad(a, b, d, c, Vector3.up, back, back, back, back, 0f, 0f, 0f, 0f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 from = Vector3.Lerp(c, d, i / 5f), to = Vector3.Lerp(c, d, (i + 1f) / 5f);
                Vector3 tip = new Vector3(0.52f - i * 0.045f, 0.02f, 0.02f - i * 0.045f);
                wing.Triangle(from, to, tip, Vector3.up, Color.Lerp(tips, back, i / 6f));
            }
            return new Flyer("Bird", parent, kit.Build("Bird"), wing.Build("Wing"), skin, size, 5.5f, 34f, 0.6f);
        }

        public static Flyer Butterfly(Transform parent, Material skin, float size, Color wings, Color spots)
        {
            Color dark = Look.Hex(0x3A2A24);
            var kit = new MeshKit();
            kit.Ball(Vector3.zero, new Vector3(0.03f, 0.03f, 0.16f), 7, 5, (u, v) => dark);
            var wing = new MeshKit();
            for (int half = 0; half < 2; half++)
            {
                Vector3 middle = half == 0 ? new Vector3(0.21f, 0f, 0.12f) : new Vector3(0.16f, 0f, -0.12f);
                float r = half == 0 ? 0.2f : 0.15f;
                for (int i = 0; i < 12; i++)
                {
                    float a0 = i * Mathf.PI / 6f, a1 = (i + 1) * Mathf.PI / 6f;
                    Vector3 p = middle + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r, q = middle + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                    wing.Triangle(middle, p, q, Vector3.up, i % 3 == 0 ? spots : wings);
                }
                wing.Triangle(Vector3.zero, middle + new Vector3(0f, 0f, r), middle - new Vector3(0f, 0f, r), Vector3.up, wings);
            }
            return new Flyer("Butterfly", parent, kit.Build("Butterfly"), wing.Build("Wing"), skin, size, 17f, 62f, 0f);
        }

        /// <summary>Moves it to a place, facing the way it is going. <paramref name="phase"/> keeps a flock from flapping together.</summary>
        public void Place(Vector3 at, Vector3 heading, float bank, float time, float phase)
        {
            body.localPosition = at;
            body.localRotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0f, 0f, bank);
            // Birds rest their wings now and then and glide.
            float rest = glide > 0f ? Mathf.Clamp01(Mathf.Sin(time * 0.7f + phase * 2f) * 2f + 0.8f) : 1f;
            float angle = Mathf.Sin(time * beat + phase) * sweep * Mathf.Lerp(0.12f, 1f, rest) + 7f;
            right.localRotation = Quaternion.Euler(0f, 0f, angle);
            left.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        /// <summary>Flies around an oval.</summary>
        public void Circle(Vector3 middle, float wide, float deep, float speed, float time, float phase)
        {
            float a = time * speed + phase * 2.1f;
            Vector3 at = middle + new Vector3(Mathf.Cos(a) * wide, Mathf.Sin(a * 1.7f + phase) * 0.22f, Mathf.Sin(a) * deep);
            Vector3 heading = new Vector3(-Mathf.Sin(a) * wide, 0f, Mathf.Cos(a) * deep) * Mathf.Sign(speed);
            Place(at, heading, speed > 0f ? 18f : -18f, time, phase);
        }
    }
}
