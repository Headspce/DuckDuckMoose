using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>What the three levels above the clouds are made of.</summary>
    public static class Heavens
    {
        public static readonly Color Stone = Look.Hex(0x9A9FB2), Turf = Look.Hex(0xA9C3C9), White = Look.Hex(0xF6FAFF), Shade = Look.Hex(0x9DB4D6);

        public static void Light(Look light)
        {
            light.SunDirection = new Vector3(0.6f, -0.6f, 0.45f);
            light.Sun = new Color(0.6f, 0.63f, 0.68f);
            light.Above = new Color(0.52f, 0.6f, 0.74f);
            light.Below = new Color(0.4f, 0.45f, 0.6f);
        }

        /// <summary>An island of rock that hangs among the clouds.</summary>
        public static void Island(Scenery land, float left, float right, float front, float back, float top, int seed)
        {
            MeshKit kit = land.Near((left + right) / 2f);
            Props.Ledge(kit, left, right, front, back, top, top - 7f, Stone, Turf, seed, Surface.Rock, 1.2f, true);
            Dice dice = land.Dice;
            // Roots of rock hanging down underneath.
            for (float x = left + 2f; x < right - 1f; x += dice.Range(2f, 3.6f))
            {
                float r = dice.Range(0.7f, 1.6f);
                kit.Surface = Surface.Rock;
                kit.Rock(new Vector3(x, top - dice.Range(5.4f, 7.4f), dice.Range(front + 3f, back - 1f)), new Vector3(r, r * 1.9f, r), Look.Tone(Stone, 0.85f), dice, 8);
            }
        }

        /// <summary>A small rock that hangs in the air with room for a duck and a hotspot.</summary>
        public static void Islet(Scenery land, Stage stage, Vector3 at, float radius, int seed)
        {
            Props.Ledge(land.Near(at.x), at.x - radius, at.x + radius, at.z - radius, at.z + radius, at.y, at.y - 2.2f, Stone, Turf, seed + 30, Surface.Rock, 0.6f, true);
            stage.Solids.Add(new Solid { Center = new Vector3(at.x, 0f, at.z), Half = new Vector2(radius, radius), Top = at.y, Bottom = at.y - 1.6f });
        }

        /// <summary>Tufts of silver grass and little star flowers, wherever there is room.</summary>
        public static void Meadow(Scenery land, float left, float right, float top)
        {
            System.Func<float, float, float> flat = (x, z) => top;
            Props.Grass(land, flat, left + 0.6f, right - 0.6f, 2f, 5.8f, (int)((right - left) * 1.6f), 6, 0.55f, Look.Hex(0x5F8A96), Look.Hex(0xC9E8E6));
            Props.Grass(land, flat, left + 0.6f, right - 0.6f, -5.2f, 2f, (int)((right - left) * 0.7f), 5, 0.3f, Look.Hex(0x5F8A96), Look.Hex(0xC9E8E6));
            for (int i = 0; i < (right - left) * 0.7f; i++)
            {
                float x = land.Dice.Range(left + 1f, right - 1f), z = land.Dice.Range(-5f, 5.6f);
                if (!land.Free(x, z)) continue;
                MeshKit kit = land.Near(x);
                kit.Place(new Vector3(x, top + 0.18f, z), Quaternion.Euler(-24f, i * 40f, 0f), 0.75f);
                Finds.Star(kit, 5, i % 2 == 0 ? Look.Hex(0xFFF1B0) : Look.Hex(0xD9CCFF), Color.white, 0.8f, 0.17f);
                kit.Place(Vector3.zero);
                kit.Glow = 0f;
                kit.Tube(new Vector3(x, top, z), new Vector3(x, top + 0.2f, z), 0.012f, Look.Hex(0x6F9A9E), 3);
            }
        }

        /// <summary>Far peaks that stand up out of the clouds, stars, and heaps of cloud between them.</summary>
        public static void Distance(Scenery land, Transform root, float left, float right, bool moon)
        {
            Dice dice = land.Dice;
            int seed = 0;
            for (float x = left - 30f; x < right + 50f; x += dice.Range(20f, 34f), seed++)
            {
                float z = dice.Range(50f, 95f), r = dice.Range(9f, 17f), h = dice.Range(26f, 44f);
                Props.Crag(land.Far(x), new Vector3(x, -24f, z), r, h, seed + 120, Look.Hex(0x5E6484), Look.Hex(0xC4CBDC), 1f, h - 24f - 8f, 22, 9);
            }
            // Heaps of cloud. They fade into the painted ones behind them.
            for (float x = left - 24f; x < right + 40f; x += dice.Range(15f, 25f))
            {
                float z = dice.Range(24f, 42f), y = dice.Range(-11f, -4f), size = dice.Range(4f, 8f);
                MeshKit kit = land.Far(x);
                kit.Glow = 0.2f;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 2.4f, d = i == 0 ? 0f : size * 0.95f, s = size * (i == 0 ? 0.9f : dice.Range(0.45f, 0.72f));
                    kit.Ball(new Vector3(x + Mathf.Cos(a) * d * 1.3f, y + (i == 0 ? size * 0.12f : 0f), z + Mathf.Sin(a) * d * 0.5f), new Vector3(s * 1.25f, s * 0.78f, s), 12, 8, (u, v) => Color.Lerp(Shade, White, Mathf.Clamp01(v * 1.5f - 0.15f)));
                }
            }
            if (!moon) return;
            MeshKit big = land.Far(right * 0.62f);
            big.Glow = 1f;
            big.Ball(new Vector3(right * 0.62f, 38f, 118f), Vector3.one * 9f, 26, 14, (u, v) => Look.Tone(Look.Hex(0xFBF7E6), 0.93f + 0.12f * Sculpt.Fbm(new Vector3(Mathf.Cos(u * 6.28f) * 3f, v * 6f, Mathf.Sin(u * 6.28f) * 3f), 3)));
        }

        /// <summary>A lantern on a crooked post, so the islands feel looked after.</summary>
        public static void Lantern(Scenery land, Vector3 at)
        {
            MeshKit kit = land.Near(at.x);
            kit.Tube(at, at + new Vector3(0.1f, 2.4f, 0f), 0.09f, 0.07f, 7, Look.Hex(0x59607C), Look.Hex(0x7C86A6));
            kit.Tube(at + new Vector3(0.1f, 2.4f, 0f), at + new Vector3(0.75f, 2.65f, 0f), 0.05f, Look.Hex(0x7C86A6), 5);
            kit.Glow = 1f;
            kit.Place(at + new Vector3(0.75f, 2.15f, 0f), Quaternion.Euler(-90f, 0f, 0f), 1.5f);
            Finds.Star(kit, 5, Look.Hex(0xFFD977), Look.Hex(0xFFF9DC), 1f);
            kit.Place(Vector3.zero);
            land.KeepClear(at.x, at.z, 0.8f);
        }
    }

    /// <summary>
    /// Soft Steps. The clouds will carry a duck but not a moose. Bounce on a rain cloud long enough, though, and there is
    /// a moonbow, and a moonbow will carry anybody.
    /// </summary>
    public class CrescentClouds1 : MiniLevel
    {
        protected override int World { get { return 4; } }
        protected override int Level { get { return 1; } }
        protected override string Title { get { return "SOFT STEPS"; } }

        const float AEnd = 16f, BStart = 40f, BEnd = 57f, CStart = 86f;
        static readonly Vector3 Pad = new Vector3(53f, 0.16f, 2.6f), Tower = new Vector3(63.6f, 6.6f, 1.6f);

        class Bow
        {
            public float Left, Right, High, Grown;
            public bool On;
            public Transform Model;
            public Bouncer Rain;
            public Transform Drops;
            public Material Skin, Wet;

            public float At(float x) { return High * Mathf.Sin(Mathf.Clamp01((x - Left) / (Right - Left)) * Mathf.PI); }
        }

        readonly List<Bouncer> clouds = new List<Bouncer>();
        readonly Bow[] bows = new Bow[2];
        Bouncer pad;
        Birds geese;
        bool thrown;

        protected override void Setup()
        {
            Heavens.Light(Light);
            SkyName = "SkyCrescent";
            SkyHorizon = 0.24f;
            Haze = Look.Hex(0x93AECB);
            HazeRange = new Vector2(36f, 140f);
            HazeStrength = 0.86f;
            Earth = Look.Hex(0x9FB3C4);
            Soil = Surface.Rock;
            Dust = Look.Hex(0xEAF2FF);
            Stage.Left = -4f;
            Stage.Right = 114f;
            Stage.Front = -5.6f;
            Stage.Back = 6f;
            Stage.Height = Ground;
            VistaAim = new Vector3(44f, 1f, 6f);
            VistaAway = new Vector3(-16f, 6f, -46f);
            Pit = -8f;
        }

        float Ground(float x, float z)
        {
            if (x < AEnd || x > BStart && x < BEnd || x > CStart) return 0f;
            foreach (Bow b in bows) if (b != null && b.Grown > 0.95f && x > b.Left && x < b.Right && Mathf.Abs(z) < 1.35f) return b.At(x);
            return -60f;
        }

        protected override void Build()
        {
            Keepsake wool = Finds.Wool(), pieces = Finds.Rainbows(), feathers = Finds.Feathers();
            Patch(wool, new Vector3(8f, 0f, -2.2f));
            Patch(feathers, new Vector3(12.4f, 0f, 2.8f), Needs.Moose);
            Patch(pieces, new Vector3(33.9f, 2.4f, 3.5f), Needs.Duck);
            Patch(wool, new Vector3(45.4f, 0f, -2.6f));
            Patch(feathers, Tower, Needs.Duck);
            Hotspot under = Patch(pieces, new Vector3(48f, 0f, 3.4f), Needs.Anyone, 1.9f);
            Patch(wool, new Vector3(91f, 0f, -2.6f), Needs.Moose);
            Patch(feathers, new Vector3(98.4f, 2.2f, 3.6f), Needs.Duck);
            Patch(pieces, new Vector3(102f, 0f, -1.6f));
            Cover(under, Heavy.Boulder(Stage, Root, Light, new Vector3(48f, 0f, 3.4f)));
            Leave(new Vector3(109f, 0f, -0.4f));

            Heavens.Island(Land, -9f, AEnd + 0.1f, -5.6f, 7f, 0f, 3);
            Heavens.Island(Land, BStart - 0.1f, BEnd + 0.1f, -5.6f, 7f, 0f, 5);
            Heavens.Island(Land, CStart - 0.1f, 122f, -5.6f, 7f, 0f, 9);
            Heavens.Islet(Land, Stage, new Vector3(33.9f, 2.4f, 3.5f), 1.5f, 1);
            Heavens.Islet(Land, Stage, Tower, 1.9f, 2);
            Step(96.2f, 3.8f, 1.05f, 1.15f);
            Step(98.4f, 3.7f, 1.45f, 2.2f);
            Land.KeepClear(Pad.x, Pad.z, 2.4f);

            // Stepping clouds, and in the middle of each gap one that is full of rain.
            Puff(new Vector3(19.8f, -0.1f, 0.4f), 1.7f, 1.2f, Vector3.zero);
            Puff(new Vector3(23.8f, 0.7f, 1.4f), 1.5f, 1.1f, Vector3.right * 0.5f);
            bows[0] = Rain(new Vector3(29f, 1.4f, 2.6f), AEnd - 0.4f, BStart + 0.4f, 3.2f);
            Puff(new Vector3(36.4f, 0.5f, 0.6f), 1.6f, 1.2f, Vector3.zero);
            pad = Puff(Pad, 1.5f, 1.2f, Vector3.zero);
            pad.Up = pad.High = 0f;
            bows[1] = Rain(new Vector3(71.4f, 4.6f, 2.8f), BEnd - 0.4f, CStart + 0.4f, 3.8f);
            Puff(new Vector3(78f, 2.4f, 0.8f), 1.7f, 1.2f, Vector3.right * 0.7f);
            Puff(new Vector3(83f, 0.8f, 0.4f), 1.6f, 1.2f, Vector3.zero);

            Heavens.Meadow(Land, -5f, AEnd, 0f);
            Heavens.Meadow(Land, BStart, BEnd, 0f);
            Heavens.Meadow(Land, CStart, 114f, 0f);
            Heavens.Lantern(Land, new Vector3(3.4f, 0f, 4.6f));
            Heavens.Lantern(Land, new Vector3(42f, 0f, 4.8f));
            Heavens.Lantern(Land, new Vector3(88.4f, 0f, 4.6f));
            Heavens.Lantern(Land, new Vector3(106f, 0f, 4.2f));
            Heavens.Distance(Land, Root, -20f, 120f, true);
            geese = new Birds(Root, Light, 7, new Vector3(56f, 13f, 36f), new Vector3(110f, 0f, 6f), 1.8f, Look.Hex(0x4B5678), 0.018f, true);
            Stage.Spring = (who, on) =>
            {
                if (who != Duck) return 0f;
                foreach (Bouncer c in clouds) if (c.Solid == on && c.Up > 0f) return c.Throw(Controls.ActHeld && Active == Duck);
                return 0f;
            };
        }

        void Step(float x, float z, float radius, float top)
        {
            CrashBeach.FlatRock(Land.Near(x), x, z, radius, top, -0.4f, Heavens.Stone, Land.Dice);
            Stage.Solids.Add(Solid.Round(x, z, radius, top));
            Land.KeepClear(x, z, radius + 0.6f);
            Land.Shade(new Vector3(x, 0f, z), radius * 1.5f);
        }

        Bouncer Puff(Vector3 at, float wide, float deep, Vector3 drift)
        {
            var c = new Bouncer(at, wide, deep, Root, Land.Solid, 11 + clouds.Count, Heavens.White, Heavens.Shade, Stage) { Drift = drift };
            clouds.Add(c);
            return c;
        }

        Bow Rain(Vector3 at, float left, float right, float high)
        {
            var b = new Bow { Left = left, Right = right, High = high };
            b.Rain = new Bouncer(at, 2.1f, 1.4f, Root, Land.Solid, 31 + clouds.Count, Look.Hex(0x8E9BC0), Look.Hex(0x4F5B86), Stage) { Up = 7.6f, High = 9.2f };
            clouds.Add(b.Rain);
            var kit = new MeshKit { Glow = 1f };
            const int along = 30;
            for (int i = 0; i < along; i++)
            {
                float x0 = Mathf.Lerp(left, right, (float)i / along), x1 = Mathf.Lerp(left, right, (i + 1f) / along);
                float y0 = b.At(x0), y1 = b.At(x1), f0 = Mathf.Clamp01(Mathf.Min(i, along - i) * 0.5f), f1 = Mathf.Clamp01(Mathf.Min(i + 1, along - i - 1) * 0.5f);
                for (int s = 0; s < 6; s++)
                {
                    float z0 = 1.5f - s * 0.5f, z1 = z0 - 0.5f;
                    Color c0 = Finds.Band(s), c1 = c0;
                    c0.a = Mathf.Lerp(0.35f, 0.86f, f0);
                    c1.a = Mathf.Lerp(0.35f, 0.86f, f1);
                    kit.Quad(new Vector3(x0, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y0, z1), Vector3.up, c0, c1, c1, c0, 0f, 0f, 0f, 0f);
                    // Its cut front edge, all six bands again.
                    float d = s * 0.14f;
                    kit.Quad(new Vector3(x0, y0 - d - 0.14f, -1.5f), new Vector3(x1, y1 - d - 0.14f, -1.5f), new Vector3(x1, y1 - d, -1.5f), new Vector3(x0, y0 - d, -1.5f), Vector3.back, c0, c1, c1, c0, 0f, 0f, 0f, 0f);
                }
            }
            b.Skin = Light.Glass();
            b.Skin.renderQueue = 2980;
            b.Model = kit.Spawn("Moonbow", Root, b.Skin);
            b.Model.gameObject.SetActive(false);
            kit = new MeshKit { Glow = 1f };
            var dice = new Dice(3);
            Color wet = Look.Hex(0xCFE6FF, 0.75f), dry = Look.Hex(0xCFE6FF, 0f);
            for (int i = 0; i < 34; i++)
            {
                Vector3 p = new Vector3(dice.Range(-1.8f, 1.8f), dice.Range(-7f, -0.8f), dice.Range(-1.2f, 1.2f));
                kit.Quad(p + Vector3.left * 0.018f, p + Vector3.right * 0.018f, p + new Vector3(0.018f, 0.6f, 0f), p + new Vector3(-0.018f, 0.6f, 0f), Vector3.back, wet, wet, dry, dry, 0f, 0f, 0f, 0f);
            }
            b.Wet = Light.Glass();
            b.Drops = kit.Spawn("Rain", Root, b.Wet);
            return b;
        }

        IEnumerator Shine(Bow b)
        {
            b.On = true;
            b.Model.gameObject.SetActive(true);
            LookAt = new Vector3((b.Left + b.Right) / 2f, 2.4f, 1f);
            StandAt = new Vector3(0f, 6f, -26f);
            while (b.Grown < 1f)
            {
                b.Grown = Mathf.Min(1f, b.Grown + Time.deltaTime * 0.55f);
                float s = Mathf.SmoothStep(0f, 1f, b.Grown);
                b.Model.localScale = new Vector3(1f, s, 1f);
                Look.Fade(b.Skin, s);
                yield return null;
            }
            yield return Wait(0.6f);
            LookAt = null;
            StandAt = null;
            if (b == bows[0])
            {
                yield return Say(Speaker.Moose, "THAT'S A RAINBOW. AT NIGHT.");
                yield return Say(Speaker.Duck, "THAT'S A BRIDGE. COME ON!");
            }
            else yield return Say(Speaker.Moose, "I COULD GET USED TO THIS.");
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene || new Vector2(at.x - Pad.x, at.z - Pad.z).magnitude > 2.7f) return;
            pad.Throw(false);
            Fluff.Burst(Pad + Vector3.up * 0.3f, 14, 3f, 4f, 0.28f, 3f);
            Shake(0.4f);
            if (Duck.Standing != pad.Solid) return;
            Duck.Launch(17.4f);
            thrown = true;
            Swap();
            Remark(Speaker.Duck, "WAAAAAAAAH! AGAIN!");
        }

        protected override void Live(float dt, bool playing)
        {
            foreach (Bouncer c in clouds) c.Tick(Clock, dt);
            geese.Tick(Clock);
            foreach (Bow b in bows)
            {
                float wet = Mathf.Clamp01(b.Rain.Bounces / 3f);
                b.Drops.localPosition = b.Rain.Model.localPosition + Vector3.down * Mathf.Repeat(Clock * 5f, 0.9f);
                Look.Fade(b.Wet, b.On ? 0.25f : wet);
                if (playing && !b.On && b.Rain.Bounces >= 3 && Duck.Position.y > b.Rain.At.y) Play(Shine(b));
            }
            if (!playing) return;
            if (Active == Moose && !bows[0].On && Moose.Position.x > 12f) Remark(Speaker.Moose, "CLOUDS DON'T HOLD MOOSE. I'VE ASKED.");
            else if (Active == Duck && Duck.Position.x > AEnd + 1f && !Duck.Grounded) Remark(Speaker.Duck, "IT'S LIKE JUMPING ON THE BED!");
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            foreach (Bow b in bows)
            {
                if (b.On || p.x < b.Left - 5f || p.x > b.Right) continue;
                if (b == bows[1] && p.x < BEnd + 0.4f)
                {
                    if (Spots[4].Left == 0 && !thrown) break;
                    if (Duck.Standing == pad.Solid) Text.Hint(Active == Duck ? "TAB: NOW THE MOOSE GIVES IT A WHACK" : "SPACE: HEADBUTT THE CLOUD");
                    else Text.Hint(Active == Duck ? "HOP ONTO THE LITTLE CLOUD ON THE GRASS" : "TAB: THE DUCK CAN SIT ON THAT LITTLE CLOUD");
                    return true;
                }
                if (Active == Moose) Text.Hint("TAB: CLOUDS WILL ONLY HOLD THE DUCK");
                else Text.Hint(p.x > b.Left + 6f ? "BOUNCE ON THE RAIN CLOUD, THREE TIMES" : "SPACE: BOUNCE OVER THE CLOUDS. HOLD TO GO HIGHER");
                return true;
            }
            return false;
        }

        protected override int Part(Vector3 p)
        {
            int at = p.x < 28f ? 0 : p.x < 71f ? 1 : 2;
            if (at == 0 && bows[0].On) at = 1;
            if (at == 1 && bows[1].On) at = 2;
            return at;
        }

        protected override void Follow(Walker other)
        {
            // The duck stays put on the launching cloud until it goes off.
            if (other == Duck && Duck.Standing == pad.Solid && !bows[1].On) return;
            if (Part(other.Position) != Part(Active.Position)) return;
            foreach (Bow b in bows) if (b.On && Lane(other, b.Left, b.Right, 0f, 0.7f)) return;
            base.Follow(other);
        }

        protected override Vector3 Away(Vector3 p) { return new Vector3(0f, 3.4f, -17.4f); }

        protected override Vector3 Aim(Vector3 p) { return new Vector3(p.x + 0.8f, 1.9f + Mathf.Max(0f, p.y) * 0.85f + Mathf.Min(0f, p.y) * 0.3f, p.z * 0.5f - 0.3f); }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "WE'RE ON TOP OF THE CLOUDS! LAST ONE ACROSS IS A ROTTEN EGG!");
            yield return Say(Speaker.Moose, "ACROSS WHAT?");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "THESE FEATHERS ARE FROM THE FLOCK. THEY CAME THIS WAY!");
            yield return Say(Speaker.Moose, "THEY WERE HEADED NORTH.");
            yield return Say(Speaker.Duck, "THEY GET TURNED AROUND A LOT.");
        }
    }
}
