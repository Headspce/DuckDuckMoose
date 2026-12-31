using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>What both mountain levels are made of.</summary>
    public static class Peaks
    {
        public static readonly Color Groove = Look.Hex(0x3E3C50), Rib = Look.Hex(0x9A97AE), Snow = Look.Hex(0xE4EBFA);

        public static void Light(Look light)
        {
            light.SunDirection = new Vector3(0.55f, -0.6f, 0.45f);
            light.Sun = new Color(0.52f, 0.58f, 0.76f);
            light.Above = new Color(0.4f, 0.44f, 0.6f);
            light.Below = new Color(0.28f, 0.27f, 0.4f);
        }

        public static Color Paint(float x, float z, float y, float steep)
        {
            float grain = Sculpt.Fbm(new Vector3(x * 0.25f, 3f, z * 0.3f), 2);
            return Color.Lerp(Look.Hex(0xC9D5EE), Look.Hex(0xF4F8FF), Mathf.Clamp01(0.55f + grain * 1.2f - steep * 0.3f));
        }

        /// <summary>Snowy peaks, and a forest that runs all the way to their feet.</summary>
        public static void Distance(Scenery land, System.Func<float, float, float> ground, float left, float right, float near, float taller = 1f)
        {
            Dice dice = land.Dice;
            int seed = 0;
            for (float x = left - 40f; x < right + 60f; x += dice.Range(16f, 26f), seed++)
            {
                float z = dice.Range(62f, 100f), r = dice.Range(16f, 25f), h = dice.Range(24f, 44f) * taller;
                Props.Crag(land.Far(x), new Vector3(x, -2f, z), r, h, seed + 80, Look.Tone(Groove, 1.2f), Rib, 1f, h * 0.42f, 26, 9);
            }
            for (int i = 0; i < (right - left) * 0.75f; i++)
            {
                float x = dice.Range(left - 14f, right + 22f), z = near + 5f + 36f * dice.Range(0f, 1f) * dice.Range(0.3f, 1f);
                Props.Pine(land.Far(x), new Vector3(x, ground(x, z), z), dice.Range(4f, 7.5f), 0.8f, i, 5);
            }
            for (float x = left; x < right; x += dice.Range(4.5f, 9f))
            {
                float z = dice.Range(near, near + 4f), tall = dice.Range(4f, 7f);
                if (!land.Free(x, z, 0.5f)) continue;
                Props.Pine(land.Near(x), new Vector3(x, ground(x, z), z), tall, 0.9f, seed++, 8);
                land.Shade(new Vector3(x, ground(x, z), z), tall * 0.26f);
            }
        }
    }

    /// <summary>
    /// The Foothills. Meteors always fall on the lodestone. So wherever the moose rolls it, something is about to break.
    /// </summary>
    public class MeteorMountains1 : MiniLevel
    {
        protected override int World { get { return 3; } }
        protected override int Level { get { return 1; } }
        protected override string Title { get { return "THE FOOTHILLS"; } }

        const float Every = 6.5f, Blast = 3.6f, Ice = 48f, Rock = 78f, Geode = 31f;

        Heavy stone;
        Meteor meteor;
        Solid iceSolid, rockSolid, geodeSolid;
        Transform ice, rock, shut, split, halo;
        Material haloSkin;
        Burst chips;
        Snowfall snow;
        Hotspot inside;
        float wait = 4f;
        bool iceGone, rockGone, geodeOpen;

        protected override void Setup()
        {
            Peaks.Light(Light);
            SkyName = "SkyMountains";
            SkyHorizon = 0.29f;
            Haze = Look.Hex(0x3F4878);
            HazeRange = new Vector2(34f, 150f);
            HazeStrength = 0.72f;
            Earth = Look.Hex(0xDDE6F7);
            Soil = Surface.Snow;
            Dust = Look.Hex(0xF2F6FF);
            Stage.Left = -4f;
            Stage.Right = 104f;
            Stage.Front = -6f;
            Stage.Back = 6.5f;
            Stage.Height = (x, z) => 0f;
            VistaAim = new Vector3(52f, 6f, 10f);
            VistaAway = new Vector3(-20f, 6f, -42f);
        }

        static float Drawn(float x, float z)
        {
            float back = Mathf.Clamp01((z - 8f) / 12f);
            return 0.07f * Sculpt.Fbm(new Vector3(x * 0.35f, 0f, z * 0.4f), 2) + back * (0.5f + 3.4f * Sculpt.Fbm(new Vector3(x * 0.05f, 3f, z * 0.06f), 3));
        }

        protected override void Build()
        {
            Keepsake embers = Finds.Embers(), crystals = Finds.Crystals(), markers = Finds.Markers();
            Patch(embers, new Vector3(8f, 0f, -2.4f));
            Patch(markers, new Vector3(14f, 0f, 3f), Needs.Moose);
            inside = Patch(crystals, new Vector3(Geode, 0f, 3f), Needs.Anyone, 2.2f);
            Patch(markers, new Vector3(39.6f, 2.2f, 4f), Needs.Duck);
            Patch(embers, new Vector3(43f, 0f, -3.4f), Needs.Moose);
            Patch(crystals, new Vector3(54f, 0f, -2.8f));
            Patch(markers, new Vector3(64.6f, 3.4f, 3.8f), Needs.Duck);
            Hotspot under = Patch(crystals, new Vector3(70f, 0f, -2.6f), Needs.Anyone, 1.8f);
            Patch(embers, new Vector3(88f, 0f, 1.6f));
            var ball = new MeshKit { Surface = Surface.Snow };
            ball.Ball(Vector3.zero, new Vector3(1.12f, 1.06f, 1.12f), 18, 11, (u, v) => Look.Tone(Look.Hex(0xEFF4FF), 0.94f + 0.12f * Sculpt.Noise(new Vector3(u * 12f, v * 9f, 1f))));
            Cover(under, Heavy.Make("Snowball", ball, 1.1f, true, Stage, Root, Light, new Vector3(70f, 0f, -2.6f)));
            Leave(new Vector3(98f, 0f, -0.6f));
            Unfinished = "LOCKED. WE HAVEN'T BEEN EVERYWHERE YET.";

            Land.Ground(Drawn, Peaks.Paint, Surface.Snow, -46f, 140f, -6f, 120f, new[] { Look.Hex(0xD9E4F6), Look.Hex(0x7D7A92), Look.Hex(0x5E5B74), Look.Hex(0x4A475E) }, null, -4f, 0.8f);
            Lodestone();
            Barriers();
            Ledges();
            Peaks.Distance(Land, Drawn, -40f, 130f, 8f);
            // Scorched rings where others have landed.
            for (int i = 0; i < 9; i++)
            {
                float x = 6f + i * 11f, z = Land.Dice.Range(-4.5f, 6f);
                if (!Land.Free(x, z, 0.5f)) continue;
                Land.Shade(new Vector3(x, 0f, z), 1.5f, 0.5f);
                MeshKit kit = Land.Near(x);
                kit.Surface = Surface.Rock;
                kit.Rock(new Vector3(x, 0.05f, z), new Vector3(0.34f, 0.24f, 0.3f), Look.Hex(0x3A2C32), Land.Dice, 8);
            }
            meteor = new Meteor(Root, Light, 1.25f);
            meteor.Landed += Hit;
            snow = new Snowfall(Root, Light);
        }

        void Lodestone()
        {
            var kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(Vector3.zero, Vector3.one * 1.02f, Look.Hex(0x3C4254), new Dice(17), 14);
            kit.Surface = Surface.Plain;
            var dice = new Dice(9);
            // Veins that glow like the northern lights.
            for (int i = 0; i < 9; i++)
            {
                Vector3 a = new Vector3(dice.Range(-1f, 1f), dice.Range(-1f, 1f), dice.Range(-1f, 1f)).normalized, b = (a + new Vector3(dice.Range(-0.8f, 0.8f), dice.Range(-0.8f, 0.8f), dice.Range(-0.8f, 0.8f))).normalized;
                kit.Glow = 1f;
                Vector3 last = a * 0.95f;
                for (int k = 1; k <= 4; k++)
                {
                    Vector3 next = Vector3.Lerp(a, b, k / 4f).normalized * 0.95f;
                    kit.Tube(last, next, 0.1f, 0.09f, 5, Look.Hex(0x5CF2D0), Look.Hex(0x4FA8FF));
                    last = next;
                }
            }
            kit.Glow = 0f;
            stone = Heavy.Make("Lodestone", kit, 1f, true, Stage, Root, Light, new Vector3(20.5f, 0f, -0.4f), 0.92f);
            Heavies.Add(stone);
            Land.KeepClear(20.5f, -0.4f, 1.8f);
            var ring = new MeshKit { Glow = 1f };
            Color bright = Look.Hex(0x5CF2D0, 0.6f), clear = Look.Hex(0x5CF2D0, 0f);
            for (int i = 0; i < 28; i++)
            {
                float a0 = i * Mathf.PI / 14f, a1 = (i + 1) * Mathf.PI / 14f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                ring.Quad(d0 * 1.05f, d1 * 1.05f, d1 * 1.7f, d0 * 1.7f, Vector3.up, bright, bright, clear, clear, 0f, 0f, 0f, 0f);
            }
            haloSkin = Light.Glass();
            halo = ring.Spawn("Pull", Root, haloSkin);
        }

        void Barriers()
        {
            // A frozen waterfall across the path.
            var kit = new MeshKit();
            var dice = new Dice(31);
            Color deep = Look.Hex(0x5FA4DE), pale = Look.Hex(0xE2F6FF);
            for (int i = 0; i < 40; i++)
            {
                float z = Mathf.Lerp(-6f, 8f, i / 39f) + dice.Range(-0.15f, 0.15f), x = Ice + dice.Range(-0.8f, 0.8f), tall = dice.Range(3.2f, 5.4f), r = dice.Range(0.3f, 0.55f);
                kit.Glow = 0.35f;
                kit.Tube(new Vector3(x, -0.2f, z), new Vector3(x + dice.Range(-0.2f, 0.2f), tall * 0.75f, z), r * 1.2f, r, 6, deep, Color.Lerp(deep, pale, 0.6f));
                kit.Tube(new Vector3(x, tall * 0.75f, z), new Vector3(x, tall, z), r, 0.04f, 6, Color.Lerp(deep, pale, 0.6f), pale);
            }
            ice = kit.Spawn("Ice wall", Root, Land.Solid, Light.Ink());
            iceSolid = Solid.Box(Ice - 1.3f, Ice + 1.3f, -9f, 9f, 99f);
            Stage.Solids.Add(iceSolid);
            // And a slab of the mountain that slid down over it.
            kit = new MeshKit { Surface = Surface.Rock };
            for (int i = 0; i < 20; i++)
            {
                float z = Mathf.Lerp(-6f, 7.5f, (i % 7) / 6f), up = i / 7;
                kit.Rock(new Vector3(Rock + dice.Range(-0.7f, 0.7f), 0.6f + up * 1.7f, z), new Vector3(1.8f, 1.35f, 1.5f), Look.Tone(Look.Hex(0x8F8CA0), dice.Range(0.85f, 1.15f)), dice, 10);
            }
            kit.Surface = Surface.Plain;
            kit.Glow = 0.9f;
            for (int i = 0; i < 7; i++) kit.Tube(new Vector3(Rock - 1.75f, 0.4f + i * 0.55f, -4f + i * 1.1f), new Vector3(Rock - 1.6f, 1.2f + i * 0.5f, -3.3f + i * 1.3f), 0.05f, 0.02f, 4, Look.Hex(0xFF9A4A), Look.Hex(0xFF5A2A));
            rock = kit.Spawn("Rock slab", Root, Land.Solid, Light.Ink());
            rockSolid = Solid.Box(Rock - 1.9f, Rock + 1.9f, -9f, 9f, 99f);
            Stage.Solids.Add(rockSolid);
            for (float z = -5f; z < 9f; z += 2f)
            {
                Land.KeepClear(Ice, z, 1.8f);
                Land.KeepClear(Rock, z, 2.4f);
            }

            // The geode: a dull boulder that is anything but dull inside.
            kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(new Vector3(0f, 1.05f, 0f), new Vector3(2.1f, 1.75f, 1.6f), Look.Hex(0x8A8698), new Dice(12), 16);
            shut = kit.Spawn("Geode", Root, Land.Solid, Light.Ink());
            shut.localPosition = new Vector3(Geode, 0f, 3.2f);
            kit = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Place(new Vector3(s * 1.95f, 0f, 0.9f), Quaternion.Euler(0f, s * 24f, 0f));
                kit.Surface = Surface.Rock;
                kit.Ball(new Vector3(0f, 0.8f, 0.35f), new Vector3(1.05f, 1.35f, 0.75f), 12, 8, (u, v) => Look.Hex(0x8A8698));
                kit.Surface = Surface.Plain;
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.7f;
                    kit.Place(new Vector3(s * 1.95f + Mathf.Cos(a) * 0.55f, 0.85f + Mathf.Sin(a) * 0.75f, 0.45f), Quaternion.Euler(-80f, s * 24f, i * 31f), 1.35f);
                    Finds.Points(kit, i, Look.Hex(0x7A3FC4), Look.Hex(0xE4C2FF), 0.6f);
                }
            }
            split = kit.Spawn("Open geode", Root, Land.Solid, Light.Ink());
            split.localPosition = new Vector3(Geode, 0f, 3.2f);
            split.gameObject.SetActive(false);
            geodeSolid = Solid.Round(Geode, 3.2f, 1.7f, 99f);
            Stage.Solids.Add(geodeSolid);
            Land.KeepClear(Geode, 3.2f, 3.4f);

            kit = new MeshKit { Surface = Surface.Rock };
            kit.Rock(Vector3.zero, Vector3.one * 0.7f, Look.Hex(0xB9CDE8), dice, 8);
            chips = new Burst(kit, 14, Root, Land.Solid);
        }

        void Shelf(float x, float z, float radius, float top)
        {
            MeshKit kit = Land.Near(x);
            CrashBeach.FlatRock(kit, x, z, radius, top, -0.4f, Look.Hex(0x9592A8), Land.Dice);
            kit.Surface = Surface.Snow;
            kit.Ball(new Vector3(x, top - 0.1f, z), new Vector3(radius * 0.95f, 0.13f, radius * 0.95f), 14, 6, (u, v) => Peaks.Snow);
            Stage.Solids.Add(Solid.Round(x, z, radius, top));
            Land.KeepClear(x, z, radius + 0.6f);
            Land.Shade(new Vector3(x, 0f, z), radius * 1.5f);
        }

        void Ledges()
        {
            Shelf(37.2f, 4.2f, 1f, 1.15f);
            Shelf(39.6f, 4.2f, 1.5f, 2.2f);
            Shelf(59.6f, 3.6f, 1.05f, 1.15f);
            Shelf(61.9f, 4.3f, 1.1f, 2.3f);
            Shelf(64.6f, 3.9f, 1.55f, 3.4f);
        }

        void Hit(Vector3 at)
        {
            float near = Mathf.Abs(Active.Position.x - at.x);
            Shake(Mathf.Clamp01(1.1f - near * 0.05f) * 0.7f);
            Sand.Burst(at + Vector3.up * 0.3f, 14, 4.5f, 5f, 0.34f, 7f);
            foreach (Walker w in new Walker[] { Duck, Moose })
            {
                Vector3 d = w.Position - at;
                d.y = 0f;
                float far = d.magnitude;
                if (far > (w == Duck ? 3.3f : 2.1f)) continue;
                Vector3 off = far > 0.05f ? d * (1f / far) : Vector3.left;
                w.Velocity = off * (w == Duck ? 10f : 7f);
                if (w != Duck) continue;
                Duck.Launch(6f);
                Fluff.Burst(Duck.Position + Vector3.up * 0.5f, 12, 2.4f, 4f, 0.13f, 3f);
                Remark(Speaker.Duck, "MY TAIL IS SMOKING. IS MY TAIL SMOKING?");
            }
            if (!geodeOpen && new Vector2(at.x - Geode, at.z - 3f).magnitude < Blast + 0.8f)
            {
                geodeOpen = true;
                shut.gameObject.SetActive(false);
                split.gameObject.SetActive(true);
                geodeSolid.Off = true;
                Stage.Solids.Add(Solid.Round(Geode - 2.1f, 4.3f, 0.9f, 99f));
                Stage.Solids.Add(Solid.Round(Geode + 2.1f, 4.3f, 0.9f, 99f));
                chips.Go(new Vector3(Geode, 1f, 3f), 1f, 6f, Vector3.zero);
                inside.Reveal();
                Remark(Speaker.Duck, "IT'S PURPLE! IT WAS PURPLE THE WHOLE TIME!");
            }
            if (!iceGone && Mathf.Abs(at.x - Ice) < Blast)
            {
                iceGone = true;
                ice.gameObject.SetActive(false);
                iceSolid.Off = true;
                chips.Go(new Vector3(Ice, 1.5f, at.z), 1.8f, 7f, new Vector3(4f, 0f, 0f));
                for (int i = 0; i < 4; i++) Spray.Burst(new Vector3(Ice, 2f, -4f + i * 3f), 10, 4f, 5f, 0.35f, 9f);
                Shake(1f);
                Remark(Speaker.Moose, "DOOR'S OPEN.");
            }
            if (!rockGone && Mathf.Abs(at.x - Rock) < Blast + 0.5f)
            {
                rockGone = true;
                rock.gameObject.SetActive(false);
                rockSolid.Off = true;
                Unfinished = "";
                chips.Go(new Vector3(Rock, 1.5f, at.z), 2f, 8f, new Vector3(5f, 0f, 0f));
                for (int i = 0; i < 4; i++) Sand.Burst(new Vector3(Rock, 2f, -4f + i * 3f), 9, 4f, 5f, 0.5f, 7f);
                Shake(1f);
                Remark(Speaker.Moose, "GOOD THROW, SKY.");
                CheckDone();
            }
        }

        protected override void Live(float dt, bool playing)
        {
            snow.Tick(Clock, View.transform.position + new Vector3(0f, -3f, 16f));
            chips.Tick(dt);
            halo.localPosition = stone.Position + Vector3.up * 0.06f;
            halo.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Clock * 2.4f));
            Look.Fade(haloSkin, 0.6f + 0.3f * Mathf.Sin(Clock * 2.4f));
            if (meteor.Left < 0f)
            {
                if (playing) wait -= dt;
                if (wait <= 0f)
                {
                    wait = Every - 2.4f;
                    meteor.Aim(stone.Position, 2.4f);
                }
            }
            // It follows the lodestone until the last moment.
            if (meteor.Left > 0.8f) meteor.Target = stone.Position;
            meteor.Tick(Clock, dt);
            if (!playing) return;
            float x = Active.Position.x;
            if (x > 16f && meteor.Left > 0f) Remark(Speaker.Moose, "THEY KEEP HITTING THAT ONE STONE.");
            else if (!iceGone && x > Ice - 7f) Remark(Speaker.Duck, "WALL OF ICE. IF ONLY SOMETHING VERY HOT CAME ALONG.");
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            bool near = (stone.Position - p).magnitude < 5f;
            float next = !geodeOpen ? Geode : !iceGone ? Ice : Rock;
            if (rockGone && geodeOpen) return false;
            if (near && Active == Duck && p.x > 15f)
            {
                foreach (Hotspot h in Spots) if (h.Reaches(Duck) || h.Defeats(Duck)) return false;
                Text.Hint("TAB: THE MOOSE CAN ROLL THE LODESTONE");
                return true;
            }
            if (near && Active == Moose)
            {
                bool there = Mathf.Abs(stone.Position.x - next) < 4f;
                Text.Hint(there ? "NOW STAND BACK AND WAIT" : next == Geode ? "ROLL IT TO THE BIG GRAY BOULDER" : next == Ice ? "ROLL IT TO THE ICE WALL" : "ROLL IT TO THE CRACKED ROCKS");
                return true;
            }
            if ((!iceGone && Mathf.Abs(p.x - Ice) < 6f) || (iceGone && !rockGone && Mathf.Abs(p.x - Rock) < 6f))
            {
                Text.Hint("BRING THE LODESTONE HERE. METEORS FOLLOW IT");
                return true;
            }
            return false;
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "SHOOTING STARS! MAKE A WISH!");
            yield return Say(Speaker.Moose, "I WISH THEY'D MISS.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Duck, "ONLY ONE MOUNTAIN LEFT. HOW HIGH CAN IT BE?");
            yield return Say(Speaker.Moose, "LOOK UP.");
            yield return Say(Speaker.Duck, "...OH.");
        }
    }
}
