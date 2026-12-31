using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>The way down from the lagoon into the gem cave and back up, and what happens in it.</summary>
    public partial class OpenCove
    {
        GemCave cave;
        bool inside;
        Material murk;
        // Counts down after coming up, so that tapping through a scene does not send the duck straight back.
        float murky, breath;
        Transform glimmer;
        Material glimmerSkin;

        protected override bool Apart { get { return inside; } }
        protected override bool Walled(Vector3 p) { return inside && GemCave.Rock(p); }

        void Way()
        {
            cave = new GemCave(Root, Light, Stage);
            foreach (GemCave.Gem g in cave.Gems)
            {
                GemCave.Gem gem = g;
                Landmarks.Add(new KeyValuePair<Func<Vector3?>, Color>(() => inside && !gem.Awake ? gem.At : (Vector3?)null, gem.Color));
            }
            Color sea = Look.Hex(0x2FB9D8);
            Landmarks.Add(new KeyValuePair<Func<Vector3?>, Color>(() => inside ? Hole(true) : (Vector3?)null, sea));
            // A gleam in the deep part of the lagoon, to make someone wonder.
            var kit = new MeshKit { Glow = 1f };
            for (int i = 0; i < 3; i++)
            {
                Color c = i == 0 ? Look.Hex(0x7FF3FF, 0.9f) : i == 1 ? Look.Hex(0xFF9AD5, 0.9f) : Look.Hex(0xFFE08A, 0.9f);
                Vector3 at = new Vector3(Mathf.Cos(i * 2.1f), 0f, Mathf.Sin(i * 2.1f)) * 0.55f;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 way = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward, across = new Vector3(way.z, 0f, -way.x);
                    kit.Triangle(at + across * 0.06f, at - across * 0.06f, at + way * 0.36f, Vector3.up, c);
                }
            }
            glimmerSkin = Light.Glass();
            glimmer = kit.Spawn("Gleam", Root, glimmerSkin);
            glimmer.localPosition = new Vector3(Lagoon.x, 0.03f, Lagoon.y);
        }

        /// <summary>The middle of the hole in the lagoon, or of the pool it leads to.</summary>
        static Vector3 Hole(bool below) { return below ? new Vector3(GemCave.Pool.x, 0f, GemCave.Pool.y) : new Vector3(Lagoon.x, 0f, Lagoon.y); }

        bool OverHole
        {
            get
            {
                Vector3 d = Duck.Position - Hole(inside);
                return breath <= 0f && Active == Duck && Duck.Floating && new Vector2(d.x, d.z).magnitude < 2.3f;
            }
        }

        void Below(float dt, bool playing)
        {
            if (murk == null)
            {
                murk = new Look().Glass(true, 0f, 0f, 0f);
                murk.renderQueue = 3490;
                var page = new MeshKit { Glow = 1f };
                page.Quad(new Vector3(-3f, -1.5f, 0f), new Vector3(3f, -1.5f, 0f), new Vector3(3f, 1.5f, 0f), new Vector3(-3f, 1.5f, 0f), Vector3.back, Look.Hex(0x0B2338));
                page.Spawn("Deep water", View.transform, murk).localPosition = new Vector3(0f, 0f, 1f);
            }
            Look.Fade(murk, murky);
            glimmer.localRotation = Quaternion.Euler(0f, Clock * 14f, 0f);
            Look.Fade(glimmerSkin, 0.55f + 0.45f * Mathf.Sin(Clock * 2.3f));
            if (inside) cave.Tick(Clock, dt, Active.Position, View.transform.position, View.transform.rotation);
            if (!playing) return;
            breath -= dt;

            if (OverHole)
            {
                TouchPad.ActWord = inside ? "UP" : "DIVE";
                if (Controls.Act) Play(Dive());
                return;
            }
            if (!inside) return;
            GemCave.Gem g = cave.Near(Active.Position, 1.7f, false);
            if (g != null) Light1(g);
        }

        void Light1(GemCave.Gem g)
        {
            cave.Wake(g);
            Fluff.Burst(g.At + Vector3.up * 0.6f, 10, 2.2f, 3.4f, 0.09f, 3f);
            int left = cave.Gems.Count - cave.Awake;
            Text.Note(left > 0 ? "GEMS AWAKE: " + cave.Awake + " OF " + cave.Gems.Count : "EVERY GEM IS AWAKE!", 3f);
            if (left == 0) Play(HeartWakes());
            else if (cave.Awake == 1) Remark(Speaker.Duck, "IT WOKE UP! QUACK!");
            else if (cave.Awake == 5 && Together) Remark(Speaker.Moose, "FINE. IT'S PRETTY.");
            else if (cave.Awake == 9 && Together) Remark(Speaker.Moose, "SOMETHING BIG'S HUMMING BACK THERE.");
        }

        protected override void Butted(Vector3 at, Vector3 ahead)
        {
            if (!inside) return;
            GemCave.Gem g = cave.Near(Moose.Position + ahead * 1.2f, 1.9f, true);
            if (g == null) return;
            Shake(0.5f);
            Sand.Burst(g.At + Vector3.up * 0.8f, 16, 3f, 4f, 0.24f, 8f);
            Light1(g);
        }

        IEnumerator Dive()
        {
            bool down = !inside;
            Vector3 hole = Hole(inside);
            Duck.Puppet = true;
            Vector3 from = Duck.Position;
            Spray.Burst(new Vector3(from.x, 0f, from.z), 16, 2.4f, 4.4f, 0.18f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.5f)
            {
                Duck.Position = Vector3.Lerp(from, hole, t) + Vector3.up * (Mathf.Sin(Mathf.Min(t * 2f, 1f) * Mathf.PI) * 0.5f - 2.4f * t * t);
                Duck.ForcedLean = Mathf.Lerp(0f, 40f, t * 2f);
                murky = Mathf.Clamp01(t * 2f - 1f);
                yield return null;
            }
            murky = 1f;
            Text.Hint("");
            Duck.ForcedLean = 0f;
            inside = down;
            cave.Show(inside);
            View.farClipPlane = inside ? 100f : 340f;
            View.backgroundColor = inside ? Look.Hex(0x0A0E1E) : Haze;
            Color far = inside ? Look.Hex(0x10142A) : Haze;
            Shader.SetGlobalVector("_DDMHaze", new Vector4(far.r, far.g, far.b, inside ? 0.7f : HazeStrength));
            Shader.SetGlobalVector("_DDMHazeRange", inside ? new Vector4(14f, 80f, 0f, 0f) : new Vector4(HazeRange.x, HazeRange.y, 0f, 0f));
            if (inside) GemCave.Bound(Stage);
            else
            {
                Stage.Left = -Wide;
                Stage.Right = Wide;
                Stage.Front = Inland;
                Stage.Back = 64f;
            }
            Vector3 up = Hole(inside);
            Duck.Place(new Vector3(up.x, -0.3f, up.z), 90f);
            Vector3 shore = inside ? new Vector3(up.x + 5.6f, 0f, up.z + 1.8f) : new Vector3(up.x + 0.5f, 0f, up.z + 9.5f);
            shore.y = Stage.Height(shore.x, shore.z);
            if (Together) Moose.Place(shore, 90f);
            SetSafe(Duck, shore);
            SetSafe(Moose, shore);
            Duck.Puppet = false;
            breath = 1.5f;
            Cut(inside ? 90f : 0f);
            yield return Wait(0.35f);
            Spray.Burst(new Vector3(up.x, 0f, up.z), 14, 2.2f, 4f, 0.18f);
            for (; murky > 0f; murky -= Time.deltaTime * 1.4f) yield return null;
            murky = 0f;
            if (inside && First("cave"))
            {
                yield return Say(Speaker.Duck, "IT'S VERY DARK. QUACK?");
                if (Together) yield return Say(Speaker.Moose, "I DIDN'T DIVE. I FELL.");
                Text.Banner("THE GEM CAVE", 2.6f);
            }
        }

        IEnumerator HeartWakes()
        {
            Vector3 at = cave.Heart.At;
            LookAt = at + Vector3.up * 2.6f;
            StandAt = new Vector3(-13f, 1.2f, 2.5f);
            yield return Wait(1.1f);
            Shake(0.6f);
            yield return Wait(0.5f);
            cave.Wake(cave.Heart);
            Fluff.Burst(at + Vector3.up * 2.5f, 24, 4.5f, 5f, 0.14f, 3f);
            yield return Wait(1.8f);
            yield return Say(Speaker.Duck, "IT'S LIKE THE SKY, BUT DOWN HERE.");
            if (Together) yield return Say(Speaker.Moose, "HHHHH. OKAY. THAT'S A GOOD ONE.");
            LookAt = null;
            StandAt = null;
        }

        bool CaveAdvice()
        {
            if (OverHole)
            {
                Text.Hint(inside ? "SPACE: SWIM BACK UP" : "SPACE: DIVE");
                return true;
            }
            if (!inside)
            {
                if (Active != Duck || !Duck.Floating || (Duck.Position - Hole(false)).magnitude > 9f) return false;
                Text.Hint("SOMETHING'S GLEAMING IN THE DEEP PART");
                return true;
            }
            if (Together && cave.Near(Active.Position, 3f, true) != null)
            {
                Text.Hint(Active == Duck ? "TAB: THE MOOSE CAN CRACK IT OPEN" : "SPACE: HEADBUTT IT");
                return true;
            }
            return false;
        }
    }
}
