using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Tumbleweed Pass. The wind is too much for a duck on its own, but there is room behind a moose. Past the wind
    /// lies quicksand, a very large tumbleweed, and a small sneeze.
    /// </summary>
    public class DismalDesert2 : MiniLevel
    {
        protected override int World { get { return 2; } }
        protected override int Level { get { return 2; } }
        protected override string Title { get { return "TUMBLEWEED PASS"; } }

        const float WindLeft = 19f, WindRight = 58f, SandLeft = 66f, SandRight = 83f;
        const int Weeds = 6;
        static readonly Vector3 GiantHome = new Vector3(62.5f, 0f, -1f), Gong = new Vector3(86.5f, 0f, -1.2f), Bush = new Vector3(121f, 0f, 2f);

        readonly Transform[] weeds = new Transform[Weeds];
        readonly float[] weedX = new float[Weeds], weedZ = { -2.4f, 1.2f, -4.4f, 3.6f, -0.6f, 2.4f }, weedHop = new float[Weeds];
        readonly Mover[] pillars = new Mover[4];
        Mover bridge;
        Plate plate;
        Transform giant, gong, bush;
        Solid giantSolid;
        WindLines lines;
        LostDuck dusty;
        Birds vultures;
        float ring, rustle, sneeze = 3f;
        bool sent, found;

        protected override void Setup()
        {
            Desert.Light(Light);
            Light.Sun = new Color(0.8f, 0.56f, 0.38f);
            SkyName = "SkyDesert";
            SkyHorizon = 0.18f;
            Haze = Look.Hex(0xF2CDA6);
            HazeRange = new Vector2(30f, 150f);
            Earth = Look.Hex(0xC98A50);
            Dust = Look.Hex(0xE9BC8A);
            Stage.Left = -4f;
            Stage.Right = 135f;
            Stage.Front = -6f;
            Stage.Back = 6.5f;
            Stage.Height = (x, z) => x > SandLeft && x < SandRight ? -7f : 0f;
            VistaAim = new Vector3(56f, 5f, 8f);
            VistaAway = new Vector3(-22f, 7f, -42f);
            Pit = -2.6f;
        }

        static float Quick(float x) { return Mathf.Clamp01((x - SandLeft + 0.6f) / 1.2f) * Mathf.Clamp01((SandRight + 0.6f - x) / 1.2f); }

        static float Drawn(float x, float z)
        {
            float h = 0.06f * Sculpt.Fbm(new Vector3(x * 0.4f, 0f, z * 0.5f), 2), quick = Quick(x);
            h = Mathf.Lerp(h, -0.22f + 0.05f * Mathf.Sin(z * 3f + 2f * Mathf.Sin(x * 0.8f)), quick);
            float back = Mathf.Clamp01((z - 8f) / 12f);
            return h + back * (0.4f + 2.6f * Sculpt.Fbm(new Vector3(x * 0.05f, 5f, z * 0.06f), 3));
        }

        static Color Paint(float x, float z, float y, float steep)
        {
            Color c = Desert.Paint(x, z, y, steep);
            float swirl = Mathf.Sin(z * 3f + 2f * Mathf.Sin(x * 0.8f)) * 0.5f + 0.5f;
            return Color.Lerp(c, Color.Lerp(Look.Hex(0x8E5F38), Look.Hex(0xC2935A), swirl), Quick(x) * 0.95f);
        }

        protected override void Build()
        {
            Keepsake cards = Finds.Postcards(), roses = Finds.DesertRoses(), wire = Finds.Wire();
            Patch(cards, new Vector3(8.5f, 0f, 2f));
            Patch(roses, new Vector3(14.4f, 0f, -2.8f), Needs.Moose);
            Patch(wire, new Vector3(36.4f, 1.2f, 3.2f), Needs.Duck);
            Patch(cards, new Vector3(48.4f, 0f, -2.8f), Needs.Moose);
            Patch(roses, new Vector3(61.4f, 0f, 3.6f));
            Patch(wire, new Vector3(76f, 0.35f, -1.4f), Needs.Duck);
            Hotspot under = Patch(roses, new Vector3(92f, 0f, -2.4f), Needs.Anyone, 1.7f);
            Patch(cards, new Vector3(105.6f, 3.5f, 3.4f), Needs.Duck);
            Patch(wire, new Vector3(113f, 0f, -2f));
            Cover(under, Heavy.Boulder(Stage, Root, Light, new Vector3(92f, 0f, -2.4f)));
            Leave(new Vector3(130f, 0f, -0.8f));
            dusty = Hide("DUSTY", Bush, 270f);
            dusty.Ready = false;
            dusty.Show(false);

            Land.Ground(Drawn, Paint, Surface.Sand, -50f, 170f, -6f, 120f, new[] { Look.Hex(0xD6935A), Look.Hex(0xB5683C), Look.Hex(0xC98350), Look.Hex(0x8F4E30) }, null, -4f, 0.7f);
            Pass();
            Sinking();
            Beyond();
            Desert.Distance(Land, Drawn, -46f, 166f, 11f);

            Mesh weed = DismalDesert.Tumbleweed(new Dice(6));
            for (int i = 0; i < Weeds; i++)
            {
                weeds[i] = Copy("Tumbleweed", weed, 1.25f);
                weedX[i] = Mathf.Lerp(WindLeft - 14f, WindRight + 4f, (float)i / Weeds);
            }
            giant = Copy("Giant tumbleweed", weed, 3.7f);
            giantSolid = Solid.Round(GiantHome.x, GiantHome.z, 1.6f, 99f);
            Stage.Solids.Add(giantSolid);
            Land.KeepClear(GiantHome.x, GiantHome.z, 2.4f);
            bush = Copy("Dry bush", weed, 2.6f);
            bush.localPosition = Bush + new Vector3(0f, 0.95f, 0.1f);
            lines = new WindLines(Root, Light, WindLeft - 4f, WindRight + 2f, -5f, 6f, Look.Hex(0xFFF3DC, 0.6f), 14) { Strength = 1f };
            vultures = new Birds(Root, Light, 3, new Vector3(76f, 14f, 20f), new Vector3(8f, 1.5f, 6f), 2.2f, Look.Hex(0x2C2530), 0.25f);
        }

        Transform Copy(string name, Mesh mesh, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Land.Solid;
            return go.transform;
        }

        void Rock(float x, float z, float radius, float top, int tone)
        {
            Color[] stone = { Look.Hex(0xD9824A), Look.Hex(0xE79A5C), Look.Hex(0xC46F42) };
            CrashBeach.FlatRock(Land.Near(x), x, z, radius, top, -0.4f, stone[tone % 3], Land.Dice);
            Stage.Solids.Add(Solid.Round(x, z, radius, top));
            Land.KeepClear(x, z, radius + 0.6f);
            Land.Shade(new Vector3(x, 0f, z), radius * 1.5f);
        }

        /// <summary>The narrow part, where the wind comes through.</summary>
        void Pass()
        {
            Dice dice = Land.Dice;
            for (int i = 0; i < 7; i++)
            {
                float x = 17f + i * 7f;
                Props.Crag(Land.Near(x), new Vector3(x, -0.5f, 12.4f + (i % 3) * 1.6f), dice.Range(4.2f, 5.6f), dice.Range(12f, 19f), i + 60, Desert.Groove, Desert.Rib, 0.86f, 1000f, 24, 9, 0.85f);
            }
            // A balanced rock marks the way in.
            MeshKit kit = Land.Near(16f);
            kit.Surface = Surface.Rock;
            kit.Rock(new Vector3(16.6f, 1.4f, 7.4f), new Vector3(1.1f, 1.9f, 1.1f), Look.Hex(0xC46F42), dice, 12);
            kit.Rock(new Vector3(16.8f, 3.7f, 7.3f), new Vector3(2.6f, 1.3f, 1.9f), Look.Hex(0xE79A5C), dice, 14);
            Rock(36.4f, 3.2f, 1.35f, 1.2f, 1);
            Rock(39.4f, 3.4f, 1.6f, 3.4f, 0);
        }

        /// <summary>Quicksand, and the old stones that rise out of it when the gong is rung.</summary>
        void Sinking()
        {
            float[] at = { 68.6f, 72.2f, 76f, 79.8f }, wide = { 1.15f, 1.15f, 1.6f, 1.15f };
            for (int i = 0; i < 4; i++)
            {
                var kit = new MeshKit { Surface = Surface.Rock };
                CrashBeach.FlatRock(kit, 0f, 0f, wide[i], 0f, -3f, Look.Hex(0xCBA479), new Dice(30 + i));
                kit.Surface = Surface.Plain;
                Finds.Star(Placed(kit, new Vector3(0f, -0.02f, -wide[i] * 0.6f)), 8, Look.Hex(0x4FB3C8), Look.Hex(0xBFEFF2), 0.4f, 0.24f);
                pillars[i] = new Mover(kit.Spawn("Stone", Root, Land.Solid, Light.Ink()), Solid.Round(0f, 0f, wide[i], 0f), new Vector3(at[i], -3.2f, -1.4f), new Vector3(at[i], 0.35f, -1.4f), 0f, 0f, Stage) { Speed = 0.6f };
            }
            var slab = new MeshKit { Surface = Surface.Rock };
            for (int i = 0; i < 9; i++)
            {
                slab.Box(new Vector3(-8f + i * 2f, -0.3f, 0f), new Vector3(1.94f, 0.6f, 3.1f), Look.Tone(Look.Hex(0xCBA479), 0.9f + 0.05f * (i * 7 % 5)));
                for (int s = -1; s <= 1; s += 2) slab.Box(new Vector3(-8f + i * 2f, 0.05f, s * 1.45f), new Vector3(1.2f, 0.2f, 0.22f), Look.Hex(0xB38757));
            }
            Transform model = slab.Spawn("Bridge", Root, Land.Solid, Light.Ink());
            bridge = new Mover(model, Solid.Box(-9.2f, 9.2f, -1.6f, 1.6f, 0f), new Vector3(74.5f, -3.2f, 3.4f), new Vector3(74.5f, 0.02f, 3.4f), 0f, 0f, Stage) { Speed = 0.35f };

            // The gong stands where a big enough tumbleweed would hit it.
            MeshKit frame = Land.Near(Gong.x);
            frame.Surface = Surface.Wood;
            for (int s = -1; s <= 1; s += 2) frame.Tube(Gong + new Vector3(0.6f, -0.2f, s * 1.7f), Gong + new Vector3(0.6f, 3.6f, s * 1.5f), 0.16f, 0.13f, 8, Look.Hex(0x7B4A2C), Look.Hex(0x9A6237));
            frame.Tube(Gong + new Vector3(0.6f, 3.5f, -1.9f), Gong + new Vector3(0.6f, 3.5f, 1.9f), 0.15f, Look.Hex(0x9A6237), 8);
            var disc = new MeshKit();
            disc.Tube(new Vector3(-0.08f, -1.35f, 0f), new Vector3(0.08f, -1.35f, 0f), 1.15f, 1.15f, 26, Look.Hex(0xB5822E), Look.Hex(0xD9A441));
            disc.Tube(new Vector3(-0.16f, -1.35f, 0f), new Vector3(-0.08f, -1.35f, 0f), 0.3f, 0.5f, 16, Look.Hex(0xF2CC6E), Look.Hex(0xE0B050));
            for (int s = -1; s <= 1; s += 2) disc.Tube(new Vector3(0f, 0f, s * 0.6f), new Vector3(0f, -0.5f, s * 0.6f), 0.03f, Look.Hex(0x4B3524), 5);
            gong = disc.Spawn("Gong", Root, Land.Solid, Light.Ink());
            gong.localPosition = Gong + new Vector3(0.6f, 3.45f, 0f);
            Stage.Solids.Add(Solid.Box(Gong.x + 0.35f, Gong.x + 0.85f, Gong.z - 1.8f, Gong.z + 1.8f, 99f));
            Land.KeepClear(Gong.x, Gong.z, 2.4f);
            plate = new Plate(new Vector3(85f, 0f, 3.2f), Root, Light, Look.Hex(0x4FB3C8));
            Land.KeepClear(85f, 3.2f, 1.5f);
            plate.Pressed += () => Play(Raise());
        }

        static MeshKit Placed(MeshKit kit, Vector3 at)
        {
            kit.Place(at);
            return kit;
        }

        void Beyond()
        {
            Rock(100.4f, 3.2f, 1.1f, 1.2f, 0);
            Rock(102.7f, 3.8f, 1.2f, 2.35f, 2);
            Rock(105.6f, 3.4f, 1.7f, 3.5f, 1);
            // A mailbox in the middle of nowhere, stuffed full.
            MeshKit kit = Land.Near(126f);
            Vector3 box = new Vector3(126f, 0f, 3.6f);
            kit.Surface = Surface.Wood;
            kit.Tube(box, box + Vector3.up * 1.1f, 0.1f, 0.09f, 7, Look.Hex(0x7B4A2C), Look.Hex(0x9A6237));
            kit.Surface = Surface.Plain;
            kit.Box(box + Vector3.up * 1.35f, new Vector3(0.95f, 0.45f, 0.55f), Look.Hex(0x3F7FB8));
            kit.Tube(box + new Vector3(-0.475f, 1.57f, 0f), box + new Vector3(0.475f, 1.57f, 0f), 0.275f, Look.Hex(0x4F92CC), 14);
            kit.Box(box + new Vector3(0.3f, 1.95f, -0.3f), new Vector3(0.08f, 0.5f, 0.05f), Look.Hex(0xE0402F));
            for (int i = 0; i < 5; i++)
            {
                kit.Place(box + new Vector3(-0.55f, 1.35f + i * 0.09f, 0f), Quaternion.Euler(i * 9f - 18f, 0f, 12f * i - 20f));
                kit.Box(Vector3.zero, new Vector3(0.4f, 0.03f, 0.3f), Look.Hex(0xFAF3E2));
            }
            kit.At = Matrix4x4.identity;
            Land.KeepClear(box.x, box.z, 1f);
            for (float x = 90f; x < 160f; x += 15f)
            {
                Props.Pole(Land.Near(x), new Vector3(x, 0f, 8.6f), 6.5f, 0.5f * Mathf.Sin(x));
                Props.Wires(Land.Near(x), new Vector3(x + 0.5f * Mathf.Sin(x), 6.5f, 8.6f), new Vector3(x + 15f + 0.5f * Mathf.Sin(x + 15f), 6.5f, 8.6f));
            }
        }

        // ---------------------------------------------------------------- Wind

        bool Sheltered(Vector3 p)
        {
            if (p.x > 32.6f && p.x < 38.6f && p.z > 0.4f && p.z < 6f && p.y < 3f) return true;
            float behind = Moose.Position.x - p.x;
            return behind > 0f && behind < 4.4f && Mathf.Abs(Moose.Position.z - p.z) < 1.9f && p.y < 3.4f;
        }

        static float Blow(float x) { return Mathf.Clamp01((x - WindLeft) / 3f) * Mathf.Clamp01((WindRight - x) / 3f); }

        protected override Vector3 Wind(Walker who)
        {
            if (InScene) return Vector3.zero;
            float blow = Blow(who.Position.x);
            if (blow <= 0f) return Vector3.zero;
            if (who == Moose) return new Vector3(-0.5f * blow, 0f, 0f);
            return Sheltered(who.Position) ? Vector3.zero : new Vector3(-7.6f * blow, 0f, 0f);
        }

        void RollWeeds(float dt, bool playing)
        {
            for (int i = 0; i < Weeds; i++)
            {
                weedX[i] -= dt * (7f + i % 3);
                if (weedX[i] < WindLeft - 15f) weedX[i] = WindRight + 6f + i;
                weedHop[i] = Mathf.Max(0f, weedHop[i] - dt * 1.6f);
                Vector3 p = new Vector3(weedX[i], 0.55f + Mathf.Abs(Mathf.Sin(Clock * 3.4f + i * 1.7f)) * 0.7f + Mathf.Sin(weedHop[i] * Mathf.PI) * 3.4f, weedZ[i]);
                float size = Mathf.Clamp01((WindRight + 5f - p.x) * 0.5f) * Mathf.Clamp01((p.x - WindLeft + 14f) * 0.4f);
                weeds[i].localPosition = p;
                weeds[i].localScale = Vector3.one * Mathf.Max(0.01f, 1.25f * size);
                weeds[i].localRotation = Quaternion.Euler(0f, 0f, -p.x * 95f) * Quaternion.Euler(i * 40f, i * 70f, 0f);
                // They bounce right over a moose, but not over a duck.
                Vector3 m = Moose.Position - p;
                if (weedHop[i] <= 0f && m.x < 0f && m.x > -1.9f && Mathf.Abs(m.z) < 1.4f) weedHop[i] = 1f;
                Vector3 d = Duck.Position - p;
                if (!playing || weedHop[i] > 0f || size < 0.6f || new Vector2(d.x, d.z).magnitude > 0.95f || Mathf.Abs(d.y) > 1f) continue;
                weedHop[i] = 0.99f;
                // Nobody gets knocked away from what they are picking.
                bool busy = false;
                foreach (Hotspot h in Spots) if (h.Left > 0 && h.Reaches(Duck)) busy = true;
                if (busy) continue;
                Duck.Velocity = new Vector3(-9f, 0f, Duck.Velocity.z);
                Duck.Launch(3.4f);
                Fluff.Burst(Duck.Position + Vector3.up * 0.5f, 8, 2f, 3f, 0.12f, 3f);
                Remark(Speaker.Duck, "OOF! THAT WEED PACKS A PUNCH.");
            }
        }

        // ---------------------------------------------------------------- Scenes

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (InScene) return;
            if (!sent && new Vector2(at.x - GiantHome.x, at.z - GiantHome.z).magnitude < 2.8f) Play(Roll());
            else if (!found && new Vector2(at.x - Bush.x, at.z - Bush.z).magnitude < 2.8f)
            {
                found = true;
                dusty.Ready = true;
                dusty.Show(true);
                bush.gameObject.SetActive(false);
                Sand.Burst(Bush + Vector3.up, 24, 3.4f, 4f, 0.3f, 5f);
                Shake(0.4f);
            }
        }

        IEnumerator Roll()
        {
            sent = true;
            giantSolid.Off = true;
            Shake(0.6f);
            Vector3 to = new Vector3(Gong.x - 1.6f, 0f, Gong.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.1f)
            {
                Vector3 p = Vector3.Lerp(GiantHome, to, t);
                p.y = 1.7f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3.5f)) * 2.4f * (1f - t * 0.5f);
                giant.localPosition = p;
                giant.localRotation = Quaternion.Euler(0f, 0f, -p.x * 34f);
                LookAt = p;
                StandAt = new Vector3(2f, 4f, -18f);
                yield return null;
            }
            ring = 1f;
            Shake(0.8f);
            Text.Banner("GONNNG!", 1.6f);
            Sand.Burst(to + Vector3.up * 1.6f, 16, 4f, 4f, 0.3f, 4f);
            giant.gameObject.SetActive(false);
            yield return Wait(0.8f);
            LookAt = new Vector3(74f, 0.5f, -1f);
            StandAt = new Vector3(0f, 6f, -20f);
            for (int i = 0; i < 4; i++)
            {
                pillars[i].Goal = 1f;
                Sand.Burst(new Vector3(pillars[i].To.x, 0f, -1.4f), 8, 2.4f, 3f, 0.24f, 5f);
                Shake(0.35f);
                yield return Wait(0.35f);
            }
            yield return Wait(1.1f);
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Moose, "THOSE LOOK DUCK SIZED.");
        }

        IEnumerator Raise()
        {
            LookAt = new Vector3(76f, 0.5f, 1.5f);
            StandAt = new Vector3(0f, 6f, -20f);
            yield return Wait(0.4f);
            bridge.Goal = 1f;
            for (int i = 0; i < 6; i++)
            {
                Shake(0.3f);
                Sand.Burst(new Vector3(67f + i * 3f, 0f, 2f), 6, 2f, 2.6f, 0.24f, 5f);
                yield return Wait(0.42f);
            }
            LookAt = null;
            StandAt = null;
            yield return Say(Speaker.Duck, "YOUR TURN! IT'S PERFECTLY SAFE! I THINK!");
        }

        protected override void Live(float dt, bool playing)
        {
            RollWeeds(dt, playing);
            foreach (Mover m in pillars) m.Tick(dt);
            bridge.Tick(dt);
            plate.Tick(Clock, dt, playing && plate.Under(Duck.Position));
            lines.Tick(Clock, -1f);
            vultures.Tick(Clock);
            ring = Mathf.MoveTowards(ring, 0f, dt * 0.3f);
            gong.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 9f) * 26f * ring);
            if (!sent)
            {
                giant.localPosition = GiantHome + new Vector3(Mathf.Sin(Clock * 2.2f) * 0.06f, 1.72f, 0f);
                giant.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 2.2f) * 3f);
            }
            if (!found)
            {
                sneeze -= dt;
                if (sneeze < 0f)
                {
                    sneeze = 3.6f;
                    rustle = 1f;
                    Sand.Burst(Bush + Vector3.up * 1.2f, 5, 1.6f, 2.4f, 0.16f, 3f);
                }
                rustle = Mathf.MoveTowards(rustle, 0f, dt * 1.8f);
                bush.localScale = Vector3.one * (2.6f * (1f + 0.13f * Mathf.Sin(rustle * Mathf.PI * 3f) * rustle));
                bush.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Clock * 30f) * 7f * rustle);
            }
            // Going under in the quicksand.
            if (Duck.Position.y < -0.4f && Duck.Position.y > -1.2f && Quick(Duck.Position.x) > 0.5f) Sand.Burst(new Vector3(Duck.Position.x, 0f, Duck.Position.z), 3, 1.4f, 2f, 0.2f, 5f);
            if (!playing) return;
            Vector3 p = Active.Position;
            if (Active == Duck && Blow(p.x) > 0.2f && !Sheltered(p)) Remark(Speaker.Duck, "IT'S PUSHING ME BACKWARDS!");
            else if (Active == Moose && Blow(p.x) > 0.5f && Duck.Position.x > WindLeft) Remark(Speaker.Moose, "BREEZY. STAY BEHIND ME.");
            else if (!found && p.x > 114f) Remark(Speaker.Duck, "DID THAT BUSH JUST SAY ACHOO?");
        }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            if (Active == Duck && p.x > 13f && p.x < WindRight - 2f && !(Sheltered(p) && p.x > 34f && p.x < 39f))
            {
                foreach (Hotspot h in Spots) if (h.Reaches(Duck)) return false;
                Text.Hint("TAB: LET THE MOOSE WALK IN FRONT");
                return true;
            }
            if (Active == Moose && p.x > 32f && p.x < 40f && Spots[2].Left > 0)
            {
                Text.Hint("TAB: THE DUCK CAN HOP UP BEHIND THAT ROCK");
                return true;
            }
            if (!sent && p.x > 57f && p.x < SandLeft + 6f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE GIANT TUMBLEWEED" : "TAB: THE MOOSE CAN GET THAT WEED ROLLING");
                return true;
            }
            if (sent && bridge.Goal < 1f && p.x > 57f && p.x < 90f)
            {
                Text.Hint(Active == Moose ? "TAB: THE DUCK CAN HOP ACROSS THE STONES" : p.x > SandRight ? "STAND ON THE BLUE PLATE" : "SPACE: HOP FROM STONE TO STONE");
                return true;
            }
            if (!found && Mathf.Abs(p.x - Bush.x) < 4.5f)
            {
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE SNEEZING BUSH" : "TAB: THE MOOSE CAN SHAKE THAT BUSH");
                return true;
            }
            return false;
        }

        protected override int Part(Vector3 p)
        {
            if (bridge.Now >= 1f) return 0;
            return p.x < SandLeft + 1f ? 0 : p.x > SandRight - 1f ? 2 : 1;
        }

        protected override void Follow(Walker other)
        {
            // In the wind the duck tucks in right behind the moose.
            if (other == Duck && Blow(Moose.Position.x) > 0f && Duck.Position.x > WindLeft - 5f && Duck.Position.x < Moose.Position.x + 2f && Moose.Position.x - Duck.Position.x < 9f)
            {
                Vector3 to = Moose.Position + new Vector3(-1.9f, 0f, -0.1f) - Duck.Position;
                Duck.Haste = 2.2f;
                Duck.Controls.Direction = Vector2.ClampMagnitude(new Vector2(to.x * 1.6f, to.z * 1.6f), 1f);
                return;
            }
            // Over the bridge in single file.
            if (bridge.Goal >= 1f && other.Position.x > SandLeft - 3f && other.Position.x < SandRight + 1f && Mathf.Abs(other.Position.x - Active.Position.x) > 2f)
            {
                Vector2 way = new Vector2(Mathf.Sign(Active.Position.x - other.Position.x), (3.4f - other.Position.z) * 1.5f);
                bool lined = Mathf.Abs(other.Position.z - 3.4f) < 0.9f || other.Position.x > SandLeft + 0.5f && other.Position.x < SandRight - 0.5f;
                if (!lined) way.x *= 0.05f;
                other.Haste = 1.8f;
                other.Controls.Direction = Vector2.ClampMagnitude(way, 1f);
                return;
            }
            base.Follow(other);
        }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "WINDY! IT'S PROBABLY A TAILWIND.");
            yield return Say(Speaker.Moose, "IT'S IN YOUR FACE.");
            yield return Say(Speaker.Duck, "THEN I'M FACING THE WRONG WAY.");
        }

        protected override IEnumerator Reunion()
        {
            yield return Say(Speaker.Friend, "ACHOO! ...I WASN'T HERE.");
            yield return Say(Speaker.Duck, "DUSTY! THERE YOU ARE!");
            yield return Say(Speaker.Friend, "THREE DAYS IN A BUSH AND NOBODY SAID BLESS YOU.");
            yield return Say(Speaker.Moose, "BLESS YOU.");
        }

        protected override IEnumerator Farewell()
        {
            yield return Say(Speaker.Moose, "THESE CARDS ALL SAY THE SAME THING. WISH YOU WERE HERE.");
            yield return Say(Speaker.Duck, "THEN SOMEBODY OUGHT TO DELIVER THEM.");
        }
    }
}
