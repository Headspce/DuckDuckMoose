using System.Collections;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The Moon Boat. The new moon is tied up at the edge of the clouds. It leans and sails toward whichever end the
    /// moose stands on, and the end that lifts up is as good as a ladder for a duck.
    /// </summary>
    public class CrescentClouds3 : MiniLevel
    {
        protected override int World { get { return 4; } }
        protected override int Level { get { return 3; } }
        protected override string Title { get { return "THE MOON BOAT"; } }

        const float AEnd = 18f, BStart = 72f, Long = 4.7f, Across = 1.5f, Bow = 1.05f, Lean = 1.1f, Crest = 5.2f;
        const float Left = AEnd + Long + 0.1f, Right = BStart - Long - 0.1f;
        static readonly Vector3 Mooring = new Vector3(16.2f, 0f, 2.6f);
        static readonly Vector3 First = new Vector3(29.4f, 2.45f, 3.6f), Highest = new Vector3(45f, 5.25f, 3.9f), Last = new Vector3(60.6f, 2.45f, 3.6f);

        Transform boat, rope, comet;
        Material cometSkin;
        float at = Left, speed, lean, wasX, wasLean, comets;
        bool untied, sailed;
        Birds flock;
        LostDuck luna;

        protected override void Setup()
        {
            Heavens.Light(Light);
            Light.Above = new Color(0.46f, 0.5f, 0.7f);
            SkyName = "SkyCrescent";
            SkyTint = new Color(0.84f, 0.8f, 1f);
            SkyHorizon = 0.24f;
            Haze = Look.Hex(0x8890BE);
            HazeRange = new Vector2(36f, 150f);
            HazeStrength = 0.86f;
            Earth = Look.Hex(0x9FB3C4);
            Soil = Surface.Rock;
            Dust = Look.Hex(0xEAF2FF);
            Stage.Left = -4f;
            Stage.Right = 101f;
            Stage.Front = -5.6f;
            Stage.Back = 6.4f;
            Stage.Height = Ground;
            VistaAim = new Vector3(42f, 4f, 6f);
            VistaAway = new Vector3(-15f, 5f, -46f);
            Pit = -8f;
        }

        // ---------------------------------------------------------------- The boat

        static float Course(float x)
        {
            float t = Mathf.Clamp01((x - Left) / (Right - Left)), s = Mathf.Sin(t * Mathf.PI);
            return Crest * s * s;
        }

        /// <summary>How high the deck is at a place along the boat, from -1 at its left tip to 1 at its right one.</summary>
        float Deck(float u, float x, float tilt)
        {
            // At a landing the near tip rests on the shore, and the whole boat turns about it.
            float ashore = Mathf.Max(Mathf.Max(0f, -tilt) * Mathf.Clamp01(1f - (x - Left) / 3f), Mathf.Max(0f, tilt) * Mathf.Clamp01(1f - (Right - x) / 3f));
            float u2 = u * u;
            return Course(x) + Bow * (u2 * u2 - 1f) - tilt * u + ashore;
        }

        bool Aboard(Vector3 p) { return Mathf.Abs(p.x - at) < Long + 0.15f && Mathf.Abs(p.z) < Across + 0.1f; }

        /// <summary>Standing in the boat, rather than on something beside it or over it.</summary>
        bool Riding(Walker who) { return who.Grounded && Aboard(who.Position) && Mathf.Abs(who.Position.y - Deck((who.Position.x - at) / Long, at, lean)) < 0.7f; }

        float Ground(float x, float z)
        {
            if (x < AEnd || x > BStart) return 0f;
            return Aboard(new Vector3(x, 0f, z)) ? Deck((x - at) / Long, at, lean) : -60f;
        }

        protected override void Build()
        {
            Keepsake wishes = Finds.Wishes(), dust = Finds.MoonDust(), ribbons = Finds.Ribbons();
            Patch(wishes, new Vector3(7.6f, 0f, -2.4f));
            Patch(dust, new Vector3(12f, 0f, 3.2f), Needs.Moose);
            Patch(ribbons, First, Needs.Duck);
            Patch(dust, Highest, Needs.Duck);
            Patch(wishes, Last, Needs.Duck);
            Hotspot under = Patch(ribbons, new Vector3(77.6f, 0f, 3f), Needs.Anyone, 1.9f);
            Patch(dust, new Vector3(81f, 0f, -2.6f), Needs.Moose);
            Patch(ribbons, new Vector3(87.4f, 2.2f, 3.6f), Needs.Duck);
            Patch(wishes, new Vector3(90f, 0f, -2f));
            Cover(under, Heavy.Boulder(Stage, Root, Light, new Vector3(77.6f, 0f, 3f)));
            Leave(new Vector3(96f, 0f, -0.4f));
            luna = Hide("LUNA", Vector3.zero, 90f);
            luna.Asleep = true;
            luna.Ready = false;

            Heavens.Island(Land, -9f, AEnd + 0.1f, -5.6f, 7f, 0f, 23);
            Heavens.Island(Land, BStart - 0.1f, 110f, -5.6f, 7f, 0f, 29);
            Heavens.Islet(Land, Stage, First, 1.5f, 7);
            Heavens.Islet(Land, Stage, Highest, 1.7f, 8);
            Heavens.Islet(Land, Stage, Last, 1.5f, 9);
            foreach (float[] r in new[] { new[] { 85.1f, 3.8f, 1.05f, 1.15f }, new[] { 87.4f, 3.7f, 1.45f, 2.2f } })
            {
                CrashBeach.FlatRock(Land.Near(r[0]), r[0], r[1], r[2], r[3], -0.4f, Heavens.Stone, Land.Dice);
                Stage.Solids.Add(Solid.Round(r[0], r[1], r[2], r[3]));
                Land.KeepClear(r[0], r[1], r[2] + 0.6f);
                Land.Shade(new Vector3(r[0], 0f, r[1]), r[2] * 1.5f);
            }
            Moon();
            Moor();
            Heavens.Meadow(Land, -5f, AEnd, 0f);
            Heavens.Meadow(Land, BStart, 102f, 0f);
            Heavens.Lantern(Land, new Vector3(3.4f, 0f, 4.6f));
            Heavens.Lantern(Land, new Vector3(74f, 0f, 5f));
            Heavens.Lantern(Land, new Vector3(93f, 0f, 4.2f));
            Heavens.Distance(Land, Root, -20f, 104f, false);
            flock = new Birds(Root, Light, 9, new Vector3(48f, 15f, 38f), new Vector3(100f, 0f, 6f), 1.7f, Look.Hex(0x4B4F78), 0.018f, true);
            Tilt();
        }

        void Moon()
        {
            const int along = 40, around = 14;
            var kit = new MeshKit { Glow = 0.5f, Surface = Surface.Snow };
            var p = new Vector3[along + 1, around + 1];
            var c = new Color[along + 1, around + 1];
            for (int i = 0; i <= along; i++)
            {
                float u = Mathf.Lerp(-1f, 1f, (float)i / along), full = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                float top = Bow * (u * u * u * u - 1f), deep = 0.06f + 2.5f * full, wide = 0.12f + (Across + 0.2f) * Mathf.Pow(full, 0.6f);
                for (int k = 0; k <= around; k++)
                {
                    // Down the front, underneath, and up the back.
                    float a = Mathf.PI * k / around;
                    p[i, k] = new Vector3(u * (Long + 0.35f), top - Mathf.Sin(a) * deep + 0.02f, -Mathf.Cos(a) * wide);
                    float pits = Sculpt.Fbm(p[i, k] * 0.9f, 3) + 0.5f * Sculpt.Noise(p[i, k] * 2.4f);
                    c[i, k] = Color.Lerp(Look.Hex(0xB9B39C), Look.Hex(0xFFF6D6), Mathf.Clamp01(0.72f + pits * 0.7f - 0.25f * Mathf.Sin(a)));
                }
                if (i == 0) continue;
                // The deck, in long strips.
                for (int s = 0; s < 4; s++)
                {
                    float f0 = s / 4f * 2f - 1f, f1 = (s + 1) / 4f * 2f - 1f, before = Mathf.Lerp(-1f, 1f, (i - 1f) / along);
                    float w0 = 0.12f + (Across + 0.2f) * Mathf.Pow(Mathf.Sqrt(Mathf.Max(0f, 1f - before * before)), 0.6f);
                    float t0 = Bow * (before * before * before * before - 1f) + 0.02f, t1 = top + 0.02f, x0 = before * (Long + 0.35f), x1 = u * (Long + 0.35f);
                    kit.Quad(new Vector3(x0, t0, f0 * w0), new Vector3(x1, t1, f0 * wide), new Vector3(x1, t1, f1 * wide), new Vector3(x0, t0, f1 * w0), Vector3.up, Look.Tone(Look.Hex(0xE4DEC4), 0.97f + 0.03f * ((i + s) % 2)));
                }
            }
            kit.Sheet(p, c, Vector3.back);
            // Craters along the side.
            var dice = new Dice(12);
            for (int i = 0; i < 9; i++)
            {
                float u = dice.Range(-0.7f, 0.7f), a = dice.Range(0.35f, 1.05f), full = Mathf.Sqrt(1f - u * u);
                float top = Bow * (u * u * u * u - 1f), deep = 0.06f + 2.5f * full, wide = 0.12f + (Across + 0.2f) * Mathf.Pow(full, 0.6f), r = dice.Range(0.16f, 0.4f);
                kit.Ball(new Vector3(u * (Long + 0.35f), top - Mathf.Sin(a) * deep, -Mathf.Cos(a) * wide), new Vector3(r, r * 0.8f, 0.05f), 12, 5, (x, y) => Look.Hex(0xA39D88));
            }
            // A star lantern at each tip.
            foreach (float side in new[] { -1f, 1f })
            {
                kit.Glow = 1f;
                kit.Place(new Vector3(side * (Long + 0.3f), 0.32f, 0f), Quaternion.Euler(-90f, 0f, 0f), 1.5f);
                Finds.Star(kit, 5, Look.Hex(0xFFD977), Look.Hex(0xFFF9DC), 1f);
                kit.Place(Vector3.zero);
            }
            boat = kit.Spawn("Moon boat", Root, Land.Solid, Light.Ink());
        }

        void Moor()
        {
            MeshKit kit = Land.Near(Mooring.x);
            kit.Surface = Surface.Plain;
            kit.Tube(Mooring, Mooring + new Vector3(0f, 1.5f, 0f), 0.3f, 0.26f, 9, Look.Hex(0x6B5A78), Look.Hex(0x8F7C9C));
            kit.Ball(Mooring + Vector3.up * 1.55f, 0.34f, Look.Hex(0xA490B2), 9);
            Stage.Solids.Add(Solid.Round(Mooring.x, Mooring.z, 0.5f, 1.8f));
            Land.KeepClear(Mooring.x, Mooring.z, 1.3f);
            Land.Shade(Mooring, 0.9f);
            var line = new MeshKit();
            Vector3 from = Mooring + new Vector3(0.1f, 1f, -0.1f), to = new Vector3(AEnd + 0.4f, 0.15f, 0.3f), last = from;
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f;
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.3f;
                line.Tube(last, p, 0.055f, i % 2 == 0 ? Look.Hex(0xE8DFF2) : Look.Hex(0xBFB2D2), 5);
                last = p;
            }
            for (int i = 0; i < 3; i++) line.Tube(Mooring + new Vector3(0f, 0.86f + i * 0.12f, 0f), Mooring + new Vector3(0f, 0.96f + i * 0.12f, 0f), 0.36f, Look.Hex(0xE8DFF2), 10);
            rope = line.Spawn("Rope", Root, Land.Solid);

            // A comet that crosses the sky now and then.
            var tail = new MeshKit { Glow = 1f };
            tail.Ball(Vector3.zero, 0.5f, Color.white, 8);
            Color hot = Look.Hex(0xE6F4FF, 0.8f), cold = Look.Hex(0x9FC8FF, 0f);
            tail.Quad(new Vector3(0f, -0.42f, 0f), new Vector3(0f, 0.42f, 0f), new Vector3(-16f, 1.2f, 0f), new Vector3(-16f, -0.6f, 0f), Vector3.back, hot, hot, cold, cold, 0f, 0f, 0f, 0f);
            cometSkin = Light.Glass();
            comet = tail.Spawn("Comet", Root, cometSkin);
        }

        void Tilt()
        {
            float middle = Deck(0f, at, lean);
            boat.localPosition = new Vector3(at, middle + Bow, 0f);
            boat.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(lean, Long) * Mathf.Rad2Deg);
            if (!luna.Found) luna.At = new Vector3(at + 0.9f, Deck(0.9f / Long, at, lean), 1f);
        }

        protected override void Butted(Vector3 hit, Vector3 ahead)
        {
            if (InScene || untied || new Vector2(hit.x - Mooring.x, hit.z - Mooring.z).magnitude > 2.4f) return;
            untied = true;
            rope.gameObject.SetActive(false);
            Shake(0.4f);
            Fluff.Burst(Mooring + Vector3.up * 1.2f, 12, 3f, 3f, 0.14f, 3f);
            Remark(Speaker.Moose, "ALL ABOARD.");
        }

        protected override void Live(float dt, bool playing)
        {
            wasX = at;
            wasLean = lean;
            bool moose = Riding(Moose), duck = Riding(Duck);
            float weight = moose ? Mathf.Clamp((Moose.Position.x - at) / Long * 1.7f, -1f, 1f) : 0f;
            // Standing near the middle keeps it still.
            if (Mathf.Abs(weight) < 0.3f) weight = 0f;
            // It keeps the shore end down until the duck is in too.
            if (!duck && (at <= Left + 0.05f && weight > 0f || at >= Right - 0.05f && weight < 0f)) weight = 0f;
            lean = Mathf.MoveTowards(lean, untied ? weight * Lean : 0f, dt * 1.5f);
            bool go = untied && moose && duck && !(Duck.Collecting || Moose.Collecting);
            float want = go ? weight * 5f : 0f;
            // Somebody left on the shore? It comes back for them by itself.
            bool west = Duck.Position.x < AEnd;
            if (!duck && Duck.Grounded && (west ? at > Left : Duck.Position.x > BStart && at < Right)) want = west ? -4f : 4f;
            speed = Mathf.MoveTowards(speed, want, dt * (Mathf.Abs(want) < 0.01f ? 5f : 3f));
            at = Mathf.Clamp(at + speed * dt, Left, Right);
            if (at <= Left || at >= Right) speed = 0f;
            if (at > (Left + Right) / 2f) sailed = true;
            // Whoever is in it goes where it goes.
            if (moose) Carry(Moose);
            if (duck) Carry(Duck);
            // A fall from anywhere out here ends back in the boat, wherever it has got to.
            Vector3 seat = new Vector3(at - 0.6f, Deck(-0.6f / Long, at, lean), 0f);
            if (untied && moose) SetSafe(Duck, seat);
            if (moose) SetSafe(Moose, seat);
            luna.Ready = sailed && at >= Right - 0.1f && HaveAll;
            Tilt();

            flock.Tick(Clock);
            comets += dt;
            float c = comets % 15f / 2.6f;
            comet.gameObject.SetActive(c < 1f);
            comet.localPosition = new Vector3(View.transform.localPosition.x - 60f + c * 120f, 34f - c * 14f, 84f);
            comet.localRotation = Quaternion.Euler(0f, 0f, -7f);
            Look.Fade(cometSkin, Mathf.Sin(Mathf.Clamp01(c) * Mathf.PI));
            if (!playing) return;
            if (duck && !sailed) Remark(Speaker.Duck, "IS THAT LUNA? SHH. LET HER SLEEP.");
            if (go && Mathf.Abs(speed) > 2f && at > Left + 8f) Remark(Speaker.Moose, "I'VE NEVER DRIVEN A MOON BEFORE.");
        }

        void Carry(Walker who)
        {
            Vector3 p = who.Position;
            p.x += at - wasX;
            p.y += Deck((p.x - at) / Long, at, lean) - Deck((p.x - at) / Long, wasX, wasLean);
            who.Position = p;
        }

        protected override bool Steady(Walker who) { return !Riding(who) && base.Steady(who); }

        protected override bool Advice()
        {
            Vector3 p = Active.Position;
            foreach (Hotspot h in Spots) if (h.Showing) return false;
            if (!untied)
            {
                if (p.x < 12.5f || Spots[1].Left > 0 && p.x < 14f) return false;
                Text.Hint(Active == Moose ? "SPACE: HEADBUTT THE MOORING POST" : "TAB: THE MOOSE CAN KNOCK THE ROPE LOOSE");
                return true;
            }
            if (HaveAll && !luna.Found)
            {
                Text.Hint(at >= Right - 0.1f ? "WAKE LUNA UP. SHE'S ASLEEP IN THE BOAT" : "");
                return true;
            }
            if (p.x < AEnd - 4f || p.x > BStart + 0.5f) return false;
            if (!Riding(Moose))
            {
                Text.Hint(Active == Moose ? "WALK INTO THE BOAT" : "TAB: THE BOAT LEANS WHERE THE MOOSE STANDS");
                return true;
            }
            // Something high up is close by, and still full.
            for (int i = 2; i <= 4; i++)
            {
                if (Spots[i].Left == 0 || Mathf.Abs(Spots[i].Position.x - at) > Long + 2.5f) continue;
                if (Active == Moose) Text.Hint(i == 3 ? "STAND IN THE MIDDLE TO STOP, THEN TAB: DUCK" : "WALK TO THE " + (i == 2 ? "LEFT" : "RIGHT") + " END TO LIFT THE OTHER, THEN TAB: DUCK");
                else Text.Hint(i == 3 ? "SPACE: HOP UP TO THE ISLAND" : "SPACE: HOP UP FROM THE HIGH END");
                return true;
            }
            Text.Hint(Active == Moose ? Riding(Duck) ? "WALK TO ONE END TO SAIL THAT WAY" : "TAB: THE DUCK ISN'T ABOARD" : "TAB: THE MOOSE STEERS BY STANDING AT ONE END");
            return true;
        }

        protected override void Follow(Walker other)
        {
            bool mine = Riding(other), theirs = Riding(Active);
            // In the boat everyone keeps their seat, so that the moose can lean while the duck waits at the tip.
            if (mine && theirs) return;
            // The moose is an anchor: it stays while the duck looks around.
            if (mine && other == Moose && (Active.Position.x < AEnd || Active.Position.x > BStart ? Mathf.Abs(Active.Position.x - other.Position.x) < 6f : true)) return;
            if (!mine && !theirs && (other.Position.x > AEnd && other.Position.x < BStart || Active.Position.x > AEnd && Active.Position.x < BStart)) return;
            bool docked = at <= Left + 0.05f || at >= Right - 0.05f;
            if (!docked && (mine || theirs)) return;
            bool west = at < (Left + Right) / 2f;
            float edge = west ? AEnd : BStart;
            if (mine || theirs)
            {
                // Aboard or ashore, straight down the middle.
                float to = mine ? (west ? edge - 2.5f : edge + 2.5f) : at + (west ? -1.6f : 1.6f), d = to - other.Position.x, off = -other.Position.z;
                if (Mathf.Abs(d) < 0.4f) return;
                bool through = Mathf.Abs(other.Position.x - edge) < 1f || Mathf.Abs(off) < 0.6f;
                if (mine && Mathf.Abs(Active.Position.x - edge) < 1.5f) return;
                other.Haste = 1.6f;
                other.Controls.Direction = Vector2.ClampMagnitude(new Vector2(Mathf.Sign(d) * (through ? 1f : 0.05f), off * 2f), 1f);
                return;
            }
            if ((other.Position.x < AEnd) != (Active.Position.x < AEnd)) return;
            base.Follow(other);
        }

        protected override Vector3 Away(Vector3 p) { return new Vector3(0f, 3f, -17.8f); }

        protected override Vector3 Aim(Vector3 p) { return new Vector3(p.x + 0.6f, 2f + Mathf.Max(0f, p.y) * 0.85f + Mathf.Min(0f, p.y) * 0.3f, p.z * 0.5f - 0.3f); }

        protected override IEnumerator Greeting()
        {
            yield return Say(Speaker.Duck, "SOMEBODY PARKED THE MOON!");
            yield return Say(Speaker.Moose, "THEN IT MUST BE GOING SOMEWHERE.");
        }

        protected override IEnumerator Reunion()
        {
            yield return Say(Speaker.Friend, "MMF. ARE WE THERE YET?");
            yield return Say(Speaker.Duck, "LUNA! THERE YOU ARE!");
            yield return Say(Speaker.Friend, "I COUNTED TO A MILLION. THEN I COUNTED THE STARS. THEN I FELL ASLEEP.");
        }

        protected override IEnumerator Farewell()
        {
            LookAt = new Vector3(94f, 2.6f, 0f);
            StandAt = new Vector3(0f, 1.6f, -14f);
            yield return Say(Speaker.Friend, "THAT'S THE NORTH STAR. YOU'RE GOING NORTH.");
            yield return Say(Speaker.Duck, "YOU SAID SOUTH WAS THAT WAY!");
            yield return Say(Speaker.Moose, "IT WAS. YOU WENT THE OTHER WAY.");
            yield return Say(Speaker.Duck, "WHY DIDN'T YOU SAY SO?");
            yield return Wait(1.8f);
            yield return Say(Speaker.Moose, "I LIKED THE COMPANY.");
            yield return Wait(0.8f);
            LookAt = null;
            StandAt = null;
        }

        /// <summary>No dancing this time. The duck glides off the edge of the clouds without the moose.</summary>
        protected override IEnumerator Cheer()
        {
            Text.Banner("LEVEL COMPLETE!", 4f);
            LookAt = new Vector3(99f, 1.6f, 2f);
            StandAt = new Vector3(-7f, 3f, -21f);
            Stage.Right = 160f;
            Moose.Figure.Face(90f);
            Duck.Velocity.y = 6.5f;
            for (float t = 0f; t < 4.6f; t += Time.deltaTime)
            {
                Duck.Controls.Direction = new Vector2(1f, 0.1f);
                Duck.Controls.Act = t < 0.1f;
                Duck.Controls.ActHeld = true;
                Duck.Haste = 1.5f;
                yield return null;
            }
            yield return Wait(0.6f);
        }
    }
}
