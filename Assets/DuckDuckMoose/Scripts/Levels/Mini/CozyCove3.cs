using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The Shell Arch. The moose shakes giant shells loose for steps, the duck climbs them to a blowhole, and the
    /// blowhole throws it up to the top of the arch, where one of the shells is not a shell.
    /// </summary>
    public class CozyCove3 : MiniLevel
    {
        protected override int World { get { return 1; } }
        protected override int Level { get { return 3; } }
        protected override string Title { get { return "THE SHELL ARCH"; } }

        const float Middle = 54f, Half = 12f, Top = 11f;
        static readonly Vector3 Hole = new Vector3(38.6f, 4.3f, 2.4f), ClamAt = new Vector3(21f, 0f, 2f);

        class Falling
        {
            public Transform Model;
            public Solid Solid;
            public Vector3 From, To;
            public float Tilt, Delay, Age;
        }

        readonly Falling[] shells = new Falling[3];
        Transform lid;
        float open, blow;
        bool loose, clamOpen;
        Hotspot clam;
        LostDuck pearl;
        Birds gulls;

        protected override void Setup()
        {
            Light.SunDirection = new Vector3(0.55f, -0.5f, 0.35f);
            Light.Sun = new Color(0.8f, 0.55f, 0.42f);
            Light.Above = new Color(0.56f, 0.54f, 0.66f);
            Light.Below = new Color(0.46f, 0.36f, 0.4f);
            SkyName = "SkyCove";
            SkyHorizon = 0.22f;
            SkyTint = new Color(1f, 0.9f, 0.84f);
            Haze = Look.Hex(0xF1DCCF);
            Stage.Left = -4f;
            Stage.Right = 95f;
            Stage.Front = -6f;
            Stage.Back = 6.5f;
            Stage.Height = Ground;
            Stage.Sea = -0.75f;
            VistaAim = new Vector3(52f, 5f, 4f);
            VistaAway = new Vector3(-17f, 5f, -44f);
        }

        static float Ground(float x, float z)
        {
            float back = Mathf.Clamp01((z - 8f) / 9f), front = 0f;
            return Mathf.Lerp(0f, -4.5f, Mathf.Max(back * back, front));
        }

        static float Drawn(float x, float z)
        {
            return Ground(x, z) + 0.06f * Sculpt.Fbm(new Vector3(x * 0.4f, 0f, z * 0.6f), 2) + 0.02f * Mathf.Sin(z * 7f + 2f * Mathf.Sin(x * 0.5f));
        }

        static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.4f, 7f, z * 0.5f), 2);
            Color sand = Color.Lerp(Look.Hex(0xEBCFAE), Look.Hex(0xF3DFC4), Mathf.Clamp01(0.5f + grain));
            return Color.Lerp(sand, Look.Hex(0xA9835E), Mathf.Clamp01((-0.25f - y) * 1.6f));
        }

        protected override void Build()
        {
            Keepsake wings = Finds.AngelWings(), spirals = Finds.Spirals(), pearls = Finds.Pearls();
            Patch(wings, new Vector3(8f, 0f, -2.2f));
            Patch(spirals, new Vector3(14.4f, 0f, 2.4f), Needs.Moose);
            clam = Patch(pearls, new Vector3(21f, 0f, 0.6f), Needs.Anyone, 1.6f);
            Patch(wings, new Vector3(29.5f, 2.2f, 3f), Needs.Duck);
            Patch(spirals, new Vector3(54f, 0f, 2.7f));
            Patch(pearls, new Vector3(50f, Top, 2.6f), Needs.Duck);
            Patch(wings, new Vector3(74f, 5f, 2.6f), Needs.Duck);
            Hotspot under = Patch(spirals, new Vector3(80f, 0f, 1.2f), Needs.Anyone, 1.8f);
            Patch(pearls, new Vector3(84.5f, 0f, -2.8f), Needs.Moose);
            Cover(under, Heavy.Make("Giant snail shell", Snail(), 1.25f, false, Stage, Root, Light, new Vector3(80f, 0f, 1.2f)));
            Leave(new Vector3(90f, 0f, -0.4f));
            pearl = Hide("PEARL", new Vector3(58.6f, Top, 2.5f), 270f);
            pearl.Asleep = true;
            var hat = new MeshKit();
            Scallop(hat, new Vector3(0f, 0.05f, -0.1f), 0.8f, Look.Hex(0xF6B7A0), Look.Hex(0xFFF1E4), 1.05f);
            pearl.Wear(hat, Light.Plants(Vector3.zero, 0f));

            Land.Ground(Drawn, Paint, Surface.Sand, -46f, 140f, -6f, 40f, new[] { Look.Hex(0xE3C39A), Look.Hex(0xC9A077), Look.Hex(0xD9B68C), Look.Hex(0xA27C5A) }, null, -4f, 0.6f);
            Arch();
            Climb();
            Clam();
            Dressing();
            Material sea = Light.Sea();
            sea.SetVector("_Shallow", new Vector4(0.6f, 0.86f, 0.8f, 1f));
            sea.SetVector("_Middle", new Vector4(0.24f, 0.62f, 0.76f, 1f));
            sea.SetVector("_Deep", new Vector4(0.14f, 0.4f, 0.64f, 1f));
            Props.SeaSheet(Root, sea, Ground, -46f, 140f, 7f, 10.5f).localPosition = new Vector3(0f, Stage.Sea, 0f);
            gulls = new Birds(Root, Light, 6, new Vector3(56f, 15f, 26f), new Vector3(40f, 3f, 12f), 1.4f, Look.Hex(0xFDF6F0));
        }

        /// <summary>A scallop standing up like a fan, with its ribs drawn in two colours.</summary>
        static void Scallop(MeshKit kit, Vector3 foot, float size, Color rib, Color groove, float lean)
        {
            const int ribs = 9;
            Vector3 up = new Vector3(0f, Mathf.Sin(lean), Mathf.Cos(lean)), swell = new Vector3(0f, Mathf.Cos(lean), -Mathf.Sin(lean));
            for (int i = 0; i < ribs; i++)
            {
                float a0 = Mathf.Lerp(-1.2f, 1.2f, (float)i / ribs), a1 = Mathf.Lerp(-1.2f, 1.2f, (i + 1f) / ribs);
                Color c = i % 2 == 0 ? rib : groove;
                Vector3 last0 = foot, last1 = foot;
                for (int k = 1; k <= 4; k++)
                {
                    float t = k / 4f, high = Mathf.Sin(t * Mathf.PI * 0.75f) * 0.34f * size, r = size * t;
                    Vector3 p0 = foot + Vector3.right * Mathf.Sin(a0) * r + up * Mathf.Cos(a0) * r + swell * high, p1 = foot + Vector3.right * Mathf.Sin(a1) * r + up * Mathf.Cos(a1) * r + swell * high;
                    Color tone = Look.Tone(c, 1.08f - 0.1f * (k % 2));
                    kit.Quad(last0, last1, p1, p0, swell + up * 0.1f, tone);
                    last0 = p0;
                    last1 = p1;
                }
            }
        }

        static MeshKit Snail()
        {
            var kit = new MeshKit();
            Vector3 last = new Vector3(1.2f, 0.85f, 0f);
            Color warm = Look.Hex(0xE0A273), pale = Look.Hex(0xFBE7D0);
            for (int i = 1; i <= 44; i++)
            {
                float t = i / 44f, a = t * 13f, r = 0.95f * (1f - t);
                Vector3 p = new Vector3(0.25f + Mathf.Cos(a) * r, 1f + Mathf.Sin(a) * r, -0.75f * t);
                float w = Mathf.Lerp(0.85f, 0.12f, Mathf.Sqrt(t));
                kit.Tube(last, p, w * 1.05f, w, 12, i % 2 == 0 ? warm : pale, i % 2 == 0 ? pale : warm);
                last = p;
            }
            return kit;
        }

        static float Bow(float u, float wide, float high) { return high * Mathf.Min(1f, 1.03f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u) / wide, 5f)), 0.2f)); }

        /// <summary>The arch: one long ring of rock bent over the beach, flat enough on top to walk on.</summary>
        void Arch()
        {
            const int along = 60, around = 14;
            var p = new Vector3[along + 1, around + 1];
            var c = new Color[along + 1, around + 1];
            for (int i = 0; i <= along; i++)
            {
                // Walk up one leg, over the top and down the other.
                float t = (float)i / along, a = Mathf.PI * (1f - t);
                float outX = Mathf.Cos(a), outY = Mathf.Sin(a);
                float push = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(outX), 5f) + Mathf.Pow(Mathf.Abs(outY), 5f), 0.2f);
                Vector3 outer = new Vector3(Middle + outX * push * Half, -1.2f + (Top + 1.2f) * Mathf.Min(1f, outY * push * 1.02f), 0f);
                Vector3 inner = new Vector3(Middle + outX * push * (Half - 3.4f), -1.2f + (Top - 1.5f) * outY * push, 0f);
                for (int k = 0; k <= around; k++)
                {
                    float b = (k % around) * Mathf.PI * 2f / around, s = Mathf.Sin(b), d = Mathf.Cos(b);
                    // A rounded square: s runs from the inside to the outside, d from the front to the back.
                    float square = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(s), 6f) + Mathf.Pow(Mathf.Abs(d), 6f), 1f / 6f);
                    float across = Mathf.Clamp(s * square, -1f, 1f) * 0.5f + 0.5f, z = 2.6f - d * square * 2.35f;
                    Vector3 q = Vector3.Lerp(inner, outer, across) + Vector3.forward * z;
                    float rough = Sculpt.Ridge(q * 0.24f + new Vector3(3f, 9f, 2f), 3), topside = Mathf.Clamp01((across - 0.7f) * 3.4f) * Mathf.Clamp01((outY * push - 0.8f) * 6f);
                    Vector3 away = (q - Vector3.Lerp(inner, outer, 0.5f) - Vector3.forward * 2.6f).normalized;
                    q += away * ((rough - 0.4f) * 1.1f * (1f - topside));
                    if (topside > 0f) q.y = Mathf.Lerp(q.y, Top, topside);
                    p[i, k] = q;
                    // Bands of pink and cream, like the inside of a shell.
                    float band = Mathf.Sin(q.y * 1.7f + 1.5f * Sculpt.Fbm(q * 0.2f, 2) + q.x * 0.12f);
                    Color rock = Color.Lerp(Look.Hex(0xD9A48C), Look.Hex(0xF5DDC6), band * 0.5f + 0.5f);
                    c[i, k] = Look.Tone(Color.Lerp(rock, Look.Hex(0xFBEFE0), topside * 0.7f), 0.74f + 0.5f * rough);
                }
            }
            var kit = new MeshKit { Surface = Surface.Rock };
            kit.Sheet(p, c, Vector3.right);
            kit.Spawn("Arch", Root, Land.Solid, Light.Ink());
            Stage.Solids.Add(Solid.Box(Middle - Half + 0.3f, Middle - Half + 3.6f, 0.4f, 4.8f, Top - 0.1f));
            Stage.Solids.Add(Solid.Box(Middle + Half - 3.6f, Middle + Half - 0.3f, 0.4f, 4.8f, Top - 0.1f));
            var span = Solid.Box(Middle - Half + 0.9f, Middle + Half - 0.9f, 0.35f, 4.85f, Top);
            span.Bottom = Top - 2.2f;
            Stage.Solids.Add(span);
            // Shells grown into the rock.
            Color[] bright = { Look.Hex(0xF08C84), Look.Hex(0xF6B98A), Look.Hex(0xE07C98), Look.Hex(0xFBE3CF), Look.Hex(0x9CCFC4) };
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, y = Land.Dice.Range(0.6f, 9f), x = Middle + side * (y > 7.6f ? Land.Dice.Range(1f, 9f) : Land.Dice.Range(9.4f, 11.2f));
                if (y > 7.6f) y = Land.Dice.Range(9.2f, 10.2f);
                MeshKit near = Land.Near(x);
                near.Place(new Vector3(x, y, -0.02f), Quaternion.Euler(-90f + Land.Dice.Range(-15f, 15f), Land.Dice.Range(-40f, 40f), 0f), Land.Dice.Range(1.2f, 2.6f));
                Finds.Star(near, 5, Land.Dice.Pick(bright), Look.Hex(0xFFF1E0), 0f, 0.2f);
            }
            Land.Shade(new Vector3(Middle - 10f, 0f, 1.2f), 4.5f);
            Land.Shade(new Vector3(Middle + 10f, 0f, 1.2f), 4.5f);
            Land.KeepClear(Middle - 10f, 2.5f, 2.6f);
            Land.KeepClear(Middle + 10f, 2.5f, 2.6f);
        }

        /// <summary>The chimney with the blowhole, and the three shells stuck to it.</summary>
        void Climb()
        {
            MeshKit kit = Land.Near(Hole.x);
            CrashBeach.FlatRock(kit, Hole.x, Hole.z, 1.75f, Hole.y, -0.4f, Look.Hex(0xC99B82), Land.Dice);
            kit.Tube(Hole + Vector3.up * 0.02f, Hole + Vector3.up * 0.1f, 0.62f, 0.5f, 14, Look.Hex(0x8C6458), Look.Hex(0x4A3436));
            Stage.Solids.Add(Solid.Round(Hole.x, Hole.z, 1.75f, Hole.y));
            Land.KeepClear(Hole.x, Hole.z, 2.6f);
            // The ledge with the first high spot.
            CrashBeach.FlatRock(Land.Near(26.6f), 26.6f, 3.6f, 1.1f, 1.1f, -0.4f, Look.Hex(0xD0A68E), Land.Dice);
            CrashBeach.FlatRock(Land.Near(29.5f), 29.5f, 3f, 1.6f, 2.2f, -0.4f, Look.Hex(0xC99B82), Land.Dice);
            Stage.Solids.Add(Solid.Round(26.6f, 3.6f, 1.1f, 1.1f));
            Stage.Solids.Add(Solid.Round(29.5f, 3f, 1.6f, 2.2f));
            // The stack beyond the arch.
            CrashBeach.FlatRock(Land.Near(74f), 74f, 2.7f, 2f, 5f, -0.4f, Look.Hex(0xE2BDA4), Land.Dice);
            Stage.Solids.Add(Solid.Round(74f, 2.7f, 2f, 5f));
            Land.KeepClear(74f, 2.7f, 3f);

            Color[] ribs = { Look.Hex(0xF08C84), Look.Hex(0xF6B98A), Look.Hex(0xE58FB0) };
            Vector3[] stuck = { new Vector3(37.2f, 1.9f, 1f), new Vector3(37.6f, 3.3f, 0.9f), new Vector3(39.7f, 2.6f, 0.75f) };
            Vector3[] steps = { new Vector3(30.8f + 2.4f, 0f, 0.4f), new Vector3(35f, 0f, 1f), new Vector3(36.4f, 0f, 3.4f) };
            float[] tops = { 1.1f, 2.2f, 3.3f };
            for (int i = 0; i < 3; i++)
            {
                var shell = new MeshKit();
                float h = tops[i];
                // A deep cockle lying on its open side, with a flat crown to stand on.
                const int around = 26, up = 6;
                var p = new Vector3[around + 1, up + 1];
                var c = new Color[around + 1, up + 1];
                for (int a = 0; a <= around; a++)
                    for (int k = 0; k <= up; k++)
                    {
                        float t = (float)k / up, r = 1.22f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(t * 0.9f, 3f)), 0.5f) * (a % 2 == 0 ? 1.06f : 0.96f), turn = (a % around) * Mathf.PI * 2f / around;
                        if (k == up) r = 0f;
                        p[a, k] = new Vector3(Mathf.Cos(turn) * r, h * Mathf.Min(1f, t * 1.18f), Mathf.Sin(turn) * r);
                        c[a, k] = Look.Tone(a % 2 == 0 ? ribs[i] : Look.Hex(0xFFF1E4), 0.72f + 0.4f * t);
                    }
                shell.Sheet(p, c, Vector3.right);
                var s = new Falling { From = stuck[i], To = steps[i], Tilt = 74f, Delay = 0.25f + i * 0.35f, Solid = Solid.Round(steps[i].x, steps[i].z, 1.12f, h) };
                s.Model = shell.Spawn("Giant shell", Root, Land.Solid, Light.Ink());
                s.Model.localPosition = s.From;
                s.Model.localRotation = Quaternion.Euler(-s.Tilt, 0f, i * 25f - 20f);
                s.Model.localScale = Vector3.one * 0.62f;
                s.Solid.Off = true;
                Stage.Solids.Add(s.Solid);
                shells[i] = s;
                Land.KeepClear(steps[i].x, steps[i].z, 1.6f);
            }
            Drafts.Add(new Updraft(Hole, 1.9f, 14.6f, Root, Light, Look.Hex(0xF4FCFF, 0.75f), 9) { Lift = 6.5f });
        }

        void Clam()
        {
            var kit = new MeshKit();
            Color rib = Look.Hex(0x7FA7A8), groove = Look.Hex(0xCFE3DC);
            Bowl(kit, rib, groove, -1f);
            kit.Glow = 0.2f;
            kit.Ball(new Vector3(0f, 0.32f, 0.1f), new Vector3(1.35f, 0.22f, 0.8f), 18, 6, (u, v) => Look.Hex(0xE8A0A8));
            kit.Glow = 0f;
            kit.Spawn("Clam", Root, Light.Plants(Vector3.zero, 0f), Light.Ink()).localPosition = ClamAt + new Vector3(0f, 0.55f, 0.6f);
            kit = new MeshKit();
            Bowl(kit, rib, groove, 1f);
            lid = kit.Spawn("Clam lid", Root, Light.Plants(Vector3.zero, 0f), Light.Ink());
            lid.localPosition = ClamAt + new Vector3(0f, 0.55f, 1.5f);
            var body = Solid.Round(ClamAt.x, ClamAt.z + 0.7f, 1.5f, 1.4f);
            Stage.Solids.Add(body);
            Land.KeepClear(ClamAt.x, ClamAt.z, 2.6f);
            Land.Shade(ClamAt + Vector3.forward * 0.6f, 2.4f);
        }

        /// <summary>One wavy half of a giant clam, hinged at the back.</summary>
        static void Bowl(MeshKit kit, Color rib, Color groove, float up)
        {
            const int across = 36, deep = 6;
            var p = new Vector3[across + 1, deep + 1];
            var c = new Color[across + 1, deep + 1];
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= deep; k++)
                {
                    float a = Mathf.PI * i / across, t = (float)k / deep, wave = Mathf.Sin(a * 14f);
                    float r = 1.65f * Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.05f * wave);
                    float high = Mathf.Cos(t * Mathf.PI * 0.5f) * 0.85f + wave * 0.13f * t * t * -up;
                    p[i, k] = new Vector3(Mathf.Cos(a) * r, high * up, (up > 0f ? 0f : 0.9f) - Mathf.Sin(a) * r * 0.95f);
                    c[i, k] = Look.Tone(Color.Lerp(groove, rib, wave * 0.5f + 0.5f), 0.8f + 0.3f * t);
                }
            kit.Sheet(p, c, Vector3.up * up);
        }

        void Dressing()
        {
            Color[] stone = { Look.Hex(0xC99B82), Look.Hex(0xE2BDA4), Look.Hex(0xA87F6E) };
            Props.Pebbles(Land, Drawn, -8f, 96f, -5.7f, 9f, 130, 0.2f, stone);
            Props.Boulder(Land, new Vector3(12f, 0f, 5.8f), 1.1f, stone[0]);
            Props.Boulder(Land, new Vector3(68.6f, 0f, 5.9f), 1f, stone[2]);
            Props.Boulder(Land, new Vector3(-2f, 0f, 5.4f), 1.3f, stone[1]);
            // Shells everywhere, from thumb sized to bigger than a moose.
            Color[] bright = { Look.Hex(0xF08C84), Look.Hex(0xF6B98A), Look.Hex(0xE07C98), Look.Hex(0xFBE3CF), Look.Hex(0xBFD9D0) };
            float[,] big = { { 3f, 6.2f, 1.6f }, { 17.4f, 6f, 2.3f }, { 33f, 6.1f, 1.8f }, { 70.6f, 6.2f, 1.5f }, { 77.5f, 6f, 2.6f }, { 87f, 5.8f, 1.8f }, { 94.6f, 4.8f, 2.2f } };
            MeshKit kit;
            for (int i = 0; i < big.GetLength(0); i++)
            {
                kit = Land.Leaves(big[i, 0]);
                Scallop(kit, new Vector3(big[i, 0], -0.15f, big[i, 1]), big[i, 2], bright[i % 5], Look.Hex(0xFFF1E4), 1.25f);
                Land.Shade(new Vector3(big[i, 0], 0f, big[i, 1] - 0.2f), big[i, 2] * 0.9f);
            }
            for (int i = 0; i < 60; i++)
            {
                float x = Land.Dice.Range(-6f, 96f), z = Land.Dice.Range(-5.6f, 6.4f);
                if (!Land.Free(x, z)) continue;
                kit = Land.Near(x);
                kit.Place(new Vector3(x, Drawn(x, z) + 0.01f, z), Quaternion.Euler(Land.Dice.Range(-20f, 20f), Land.Dice.Range(0f, 360f), 0f), Land.Dice.Range(0.7f, 1.5f));
                if (i % 3 == 0) Finds.Star(kit, 5, Land.Dice.Pick(bright), Look.Hex(0xFFE2B0), 0f);
                else Keepsake.Seashell().Draw(kit, i);
            }
            Props.Grass(Land, Drawn, -10f, 8f, 5f, 8f, 26, 6, 0.8f, Look.Hex(0x7A7A3C), Look.Hex(0xE0C878));
            Props.Grass(Land, Drawn, 86f, 100f, 3.5f, 8f, 26, 6, 0.8f, Look.Hex(0x7A7A3C), Look.Hex(0xE0C878));
            // Smaller arches and stacks far out, pink in the late light.
            float[,] stacks = { { 4f, 44f, 6f, 13f }, { 28f, 30f, 4f, 9f }, { 82f, 46f, 9f, 18f }, { 104f, 32f, 6f, 14f } };
            for (int i = 0; i < stacks.GetLength(0); i++)
            {
                float x = stacks[i, 0], z = stacks[i, 1], r = stacks[i, 2], h = stacks[i, 3];
                Props.Crag(Land.Far(x), new Vector3(x, -4f, z), r * 1.2f, h + 4f, i + 11, Look.Hex(0xA8786A), Look.Hex(0xE6C2AA), 0.88f, 1000f, 22, 8, 0.75f);
                Props.Woods(Land.Far(x), new Vector3(x, -4.2f + (h + 4f) * 0.88f, z), r * 0.75f, r * 0.55f, 0.8f + r * 0.1f, 18, Land.Dice, Look.Hex(0xC8752F), Look.Hex(0xD99A3A), Look.Hex(0xA8482C));
            }
            // A palm or two, still holding on this far along the beach.
            for (int i = 0; i < 3; i++)
            {
                float x = i == 0 ? -7f : i == 1 ? 97f : 101f;
                Props.Tree(Land.Near(x), Land.Leaves(x), new Vector3(x, 0f, 6.6f + i), 6f, i == 1 ? Look.Hex(0xD9622B) : Look.Hex(0xE8A130), false, Land.Dice, 110);
            }
        }

        bool Blowing { get { return blow > 2.6f && blow < 6.2f; } }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene) return;
            if (!clamOpen && new Vector2(at.x - ClamAt.x, at.z - ClamAt.z - 0.7f).magnitude < 2.6f)
            {
                clamOpen = true;
                clam.Reveal();
                Fluff.Burst(ClamAt + Vector3.up, 10, 2f, 3f, 0.1f, 3f);
                Remark(Speaker.Moose, "KNOCK KNOCK.");
                return;
            }
            if (!loose && new Vector2(at.x - Hole.x, at.z - Hole.z).magnitude < 3f) Play(ShakeLoose());
        }

        IEnumerator ShakeLoose()
        {
            loose = true;
            LookAt = new Vector3(36.5f, 2.6f, 1f);
            StandAt = new Vector3(-1.5f, 3f, -14f);
            Shake(1f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                foreach (Falling s in shells)
                {
                    if (t < s.Delay || s.Age >= 1f) continue;
                    s.Age = Mathf.Min(1f, s.Age + Time.deltaTime / 0.62f);
                    s.Model.localPosition = Vector3.Lerp(s.From, s.To, s.Age) + Vector3.up * Mathf.Sin(s.Age * Mathf.PI) * 1.6f;
                    s.Model.localRotation = Quaternion.Euler(-s.Tilt * (1f - s.Age) - 360f * s.Age, 0f, 0f);
                    s.Model.localScale = Vector3.one * Mathf.Lerp(0.62f, 1f, s.Age);
                    if (s.Age < 1f) continue;
                    s.Model.localRotation = Quaternion.identity;
                    s.Solid.Off = false;
                    Shake(0.6f);
                    Sand.Burst(s.To + Vector3.up * 0.1f, 10, 3f, 2.4f, 0.25f, 6f);
                    foreach (Walker w in new Walker[] { Duck, Moose })
                        if (new Vector2(w.Position.x - s.To.x, w.Position.z - s.To.z).magnitude < 1.9f) w.Position = new Vector3(w.Position.x, w.Position.y, Mathf.Min(w.Position.z, s.To.z - 2f));
                }
                yield return null;
            }
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Duck, "STAIRS! YOU MADE STAIRS!");
        }

        protected override void Live(float dt, bool playing)
        {
            blow += dt;
            if (blow > 7f) blow = 0f;
            Drafts[0].Strength = Mathf.MoveTowards(Drafts[0].Strength, Blowing ? 1f : 0f, dt * 3f);
            if (blow > 2.2f && blow < 6f && Mathf.Repeat(blow, 0.16f) < dt) Spray.Burst(Hole + Vector3.up * 0.2f, Blowing ? 3 : 1, 1.1f, Blowing ? 17f : 3f, 0.2f, 14f);
            open = Mathf.MoveTowards(open, clamOpen ? 1f : 0.06f + 0.04f * Mathf.Sin(Clock * 1.2f), dt * 1.8f);
            lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, 1f, open) * 62f, 0f, 0f);
            gulls.Tick(Clock);
            if (!playing) return;
            if (Active == Duck && Duck.Position.y > Top - 0.5f && !pearl.Found && Duck.Position.x > 46f) Remark(Speaker.Duck, "THAT SHELL JUST SNEEZED.");
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            if (!clamOpen && new Vector2(p.x - ClamAt.x, p.z - ClamAt.z).magnitude < 4f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE CLAM" : "TAB: THE MOOSE CAN KNOCK ON IT");
                return true;
            }
            if (!loose && p.x > 32f && p.x < 43f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE CHIMNEY" : "TAB: THE MOOSE CAN SHAKE THOSE SHELLS LOOSE");
                return true;
            }
            if (Active == Duck && new Vector2(p.x - Hole.x, p.z - Hole.z).magnitude < 2f && p.y > 4f)
            {
                Text.Hint(Blowing ? "HOLD SPACE: SPREAD YOUR WINGS" : "WAIT FOR THE BLOWHOLE");
                return true;
            }
            return false;
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "THAT'S THE BIGGEST SHELL ON THE WHOLE BEACH!");
            yield return Say(Speaker.Moose, "THAT'S NOT A SHELL. THAT'S WHERE SHELLS COME FROM.");
        }

        protected override IEnumerator Reunion()
        {
            yield return Say(Speaker.Friend, "I AM A SHELL. NOTHING TO SEE HERE.");
            yield return Say(Speaker.Duck, "PEARL! THERE YOU ARE!");
            yield return Say(Speaker.Friend, "OH, GOOD. IS IT MY TURN TO LOOK?");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Friend, "WHICH WAY'S HOME?");
            yield return Say(Speaker.Duck, "SOUTH! PROBABLY.");
            yield return Say(Speaker.Moose, "HMM.");
        }
    }
}
