using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>A level marker: a solid red top on a cloudy, see-through red bottom.</summary>
    public class Puck
    {
        const float Radius = 0.8f;
        const float BodyHeight = 0.44f;
        const float CapHeight = 0.09f;
        const float Hover = 0.3f;

        public readonly int World;
        public readonly int Number;
        public readonly Vector3 Ground;
        public bool Locked { get; private set; }

        readonly Transform root;
        readonly Transform padlock;
        readonly Transform shade;
        readonly Material shadeMaterial;
        float press, rattle;

        public Puck(int world, int number, Vector3 ground, Transform parent, Look light, bool aboveWorld = true)
        {
            World = world;
            Number = number;
            Ground = ground;

            root = new GameObject("Puck " + (world + 1) + "-" + (number + 1)).transform;
            root.SetParent(parent, false);

            Color red = Look.Hex(0xE3141E);
            var cap = new MeshKit();
            cap.Tube(new Vector3(0f, BodyHeight, 0f), new Vector3(0f, BodyHeight + CapHeight, 0f), Radius, Radius, 40, red, red);
            cap.Spawn("Solid top", root, light.Solid(aboveWorld));

            // The inside faces come first so that they show through the outside ones.
            var body = new MeshKit();
            Color cloudy = Look.Hex(0xF2434A, 0.42f);
            const int sides = 40;
            for (int layer = 0; layer < 2; layer++)
            {
                float facing = layer == 0 ? -1f : 1f;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * Radius * 0.96f;
                    Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * Radius * 0.96f;
                    Vector3 up = Vector3.up * BodyHeight;
                    body.Quad(p0, p1, p1 + up, p0 + up, (p0 + p1) * facing, cloudy);
                    if (layer == 0) body.Triangle(Vector3.zero, p0, p1, Vector3.up, cloudy);
                }
            }
            body.Spawn("Cloudy bottom", root, light.Glass(aboveWorld, 0f, 1f));

            shadeMaterial = light.Glass();
            shadeMaterial.renderQueue = 3020;
            shade = Look.Spot(1.05f, 0.34f).Spawn("Shade", parent, shadeMaterial);
            shade.localPosition = ground + Vector3.up * 0.07f;

            padlock = BuildPadlock(light, aboveWorld);
            SetLocked(false);
        }

        Transform BuildPadlock(Look light, bool aboveWorld)
        {
            string[] art = { "..###..", ".#...#.", ".#...#.", "ooooooo", "ooo.ooo", "ooo.ooo", "ooooooo" };
            var kit = new MeshKit();
            kit.Voxels(new Vector3Int(0, 0, 0), new Vector3Int(6, 6, 1), 0.085f, new Vector3(3f, 0f, 0.5f), (x, y, z) =>
            {
                char c = art[6 - y][x];
                return c == '#' ? Look.Hex(0xC9D2DC) : c == 'o' ? Look.Hex(0xFFC83D) : Color.clear;
            });
            return kit.Spawn("Padlock", root, light.Solid(aboveWorld));
        }

        public void SetLocked(bool locked)
        {
            Locked = locked;
            padlock.gameObject.SetActive(locked);
        }

        /// <summary>Where the duck's feet go, in world space.</summary>
        public Vector3 Seat
        {
            get { return root.position + Vector3.up * (BodyHeight + CapHeight); }
        }

        /// <summary>Shakes the padlock when someone tries a locked puck.</summary>
        public void Rattle()
        {
            rattle = 1f;
        }

        /// <summary>Dips the puck when the duck lands.</summary>
        public void Press()
        {
            press = 1f;
        }

        public void Tick(float time, float dt)
        {
            press = Mathf.MoveTowards(press, 0f, dt * 2.2f);
            float dip = Mathf.Sin(press * Mathf.PI * 3f) * press * 0.16f;
            float bob = Mathf.Sin(time * 1.7f + Number * 1.9f + World) * 0.05f;
            root.localPosition = Ground + Vector3.up * (Hover + bob - Mathf.Abs(dip));
            // Hangs on the side facing the camera, so it stays in view when the duck lands on a locked puck.
            rattle = Mathf.MoveTowards(rattle, 0f, dt * 1.6f);
            padlock.localPosition = new Vector3(0f, -0.1f, -0.92f);
            padlock.localRotation = Quaternion.Euler(14f, -12f + Mathf.Sin(time * 1.2f + Number) * 8f, Mathf.Sin(time * 38f) * rattle * 22f);
        }
    }
}
