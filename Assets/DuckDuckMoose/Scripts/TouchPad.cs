using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && DDM_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DuckDuckMoose
{
    /// <summary>
    /// The controls for phones: a stick under the left thumb and round buttons under the right one.
    /// They appear by themselves on a phone, or the first time anyone touches the screen.
    /// </summary>
    public static class TouchPad
    {
        public enum Button { None, Stick, Act, Collect, Swap, Thin, Leave, Look }

        /// <summary>One finger on the glass. Places are in screen heights from the bottom left corner.</summary>
        struct Finger
        {
            public int Id;
            public Vector2 At;
            public bool Began, Ended;
        }

        class Hold
        {
            public Button Button;
            public Vector2 From, At;
        }

        /// <summary>A round button: its distance from the right edge and from the bottom, and its size.</summary>
        public struct Spot
        {
            public Button Button;
            public float Right, Up, Radius;
        }

        public static readonly Spot[] Spots =
        {
            new Spot { Button = Button.Act, Right = 0.19f, Up = 0.2f, Radius = 0.115f },
            new Spot { Button = Button.Collect, Right = 0.43f, Up = 0.14f, Radius = 0.088f },
            new Spot { Button = Button.Swap, Right = 0.15f, Up = 0.45f, Radius = 0.078f },
            new Spot { Button = Button.Thin, Right = 0.37f, Up = 0.36f, Radius = 0.078f },
            new Spot { Button = Button.Leave, Right = 0.09f, Up = 0.91f, Radius = 0.055f },
        };

        /// <summary>How far the thumb slides for full speed, in screen heights.</summary>
        public const float Reach = 0.1f;

        /// <summary>Whether to show the buttons at all.</summary>
        public static bool Active { get { return touched || Application.isMobilePlatform; } }
        /// <summary>What the big button does right now.</summary>
        public static string ActWord = "GO";
        /// <summary>Which of the smaller buttons this scene uses.</summary>
        public static bool CanCollect, CanSwap, CanThin;
        /// <summary>In an open level, sliding a finger over the right half turns the camera.</summary>
        public static bool CanLook;
        /// <summary>While someone talks, a tap anywhere moves the talk along.</summary>
        public static bool TapAnywhere;

        static bool touched;
        static readonly Dictionary<int, Hold> holds = new Dictionary<int, Hold>();
        static readonly List<Finger> fingers = new List<Finger>();
        static readonly List<int> gone = new List<int>();

        /// <summary>A fresh scene starts with only the big button.</summary>
        public static void Reset()
        {
            ActWord = "GO";
            CanCollect = CanSwap = CanThin = CanLook = TapAnywhere = false;
            holds.Clear();
        }

        static float Wide { get { return (float)Screen.width / Mathf.Max(1, Screen.height); } }

        /// <summary>Room to leave at the right for a notch or a rounded corner, in screen heights.</summary>
        public static float Margin
        {
            get { return Mathf.Max(0f, Screen.width - Screen.safeArea.x - Screen.safeArea.width) / Mathf.Max(1, Screen.height); }
        }

        static void Fingers()
        {
            fingers.Clear();
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                fingers.Add(new Finger { Id = t.fingerId, At = new Vector2(t.position.x / Screen.height, t.position.y / Screen.height), Began = t.phase == TouchPhase.Began, Ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled });
            }
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            if (Touchscreen.current == null) return;
            foreach (var t in Touchscreen.current.touches)
            {
                var phase = t.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.None) continue;
                Vector2 at = t.position.ReadValue();
                fingers.Add(new Finger { Id = t.touchId.ReadValue(), At = new Vector2(at.x / Screen.height, at.y / Screen.height), Began = t.press.wasPressedThisFrame, Ended = phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled });
            }
#endif
        }

        public static bool Shown(Button b)
        {
            return b == Button.Act || b == Button.Leave || (b == Button.Collect && CanCollect) || (b == Button.Swap && CanSwap) || (b == Button.Thin && CanThin);
        }

        static Button Under(Vector2 at)
        {
            foreach (Spot s in Spots)
            {
                Vector2 d = at - new Vector2(Wide - Margin - s.Right, s.Up);
                // A little bigger than it looks, because thumbs are.
                if (Shown(s.Button) && d.magnitude < s.Radius * 1.25f) return s.Button;
            }
            return at.x < Wide * 0.5f ? Button.Stick : CanLook ? Button.Look : Button.None;
        }

        /// <summary>Adds whatever the fingers are asking for to what the keys and gamepad are.</summary>
        public static void Read(ref PlayerControls c)
        {
            Fingers();
            gone.Clear();
            foreach (KeyValuePair<int, Hold> pair in holds) gone.Add(pair.Key);
            foreach (Finger f in fingers)
            {
                gone.Remove(f.Id);
                touched = true;
                Hold hold;
                if (f.Began || !holds.TryGetValue(f.Id, out hold))
                {
                    hold = new Hold { Button = Under(f.At), From = f.At };
                    holds[f.Id] = hold;
                    switch (hold.Button)
                    {
                        case Button.Act: c.Act = true; break;
                        case Button.Collect: c.Collect = true; break;
                        case Button.Swap: c.Swap = true; break;
                        case Button.Leave: c.Leave = true; break;
                    }
                    // Not while playing, when a remark may be up: there a tap on GRAB must only grab.
                    if (TapAnywhere && !CanCollect && hold.Button != Button.Leave) c.Act = true;
                }
                if (hold.Button == Button.Look && !f.Began) c.Look += (f.At - hold.At) * 150f;
                hold.At = f.At;
                if (f.Ended) gone.Add(f.Id);
            }
            foreach (int id in gone) holds.Remove(id);
            foreach (Hold hold in holds.Values)
            {
                if (hold.Button == Button.Act) c.ActHeld = true;
                if (hold.Button == Button.Thin) c.Sideways = true;
                if (hold.Button != Button.Stick) continue;
                Vector2 pull = hold.At - hold.From;
                // The stick trails along behind a thumb that wanders off.
                if (pull.magnitude > Reach * 1.5f)
                {
                    Vector2 slack = pull.normalized;
                    hold.From = hold.At - new Vector2(slack.x * Reach * 1.5f, slack.y * Reach * 1.5f);
                    pull = hold.At - hold.From;
                }
                if (pull.magnitude > Reach * 0.2f) c.Direction = Vector2.ClampMagnitude(new Vector2(pull.x / Reach, pull.y / Reach), 1f);
            }
        }

        /// <summary>Where the stick is being held, if it is.</summary>
        public static bool Stick(out Vector2 from, out Vector2 at)
        {
            foreach (Hold hold in holds.Values)
            {
                if (hold.Button != Button.Stick) continue;
                from = hold.From;
                at = hold.At;
                return true;
            }
            from = at = new Vector2(0.24f, 0.24f);
            return false;
        }

        public static bool Pressed(Button b)
        {
            foreach (Hold hold in holds.Values) if (hold.Button == b) return true;
            return false;
        }

        /// <summary>Hints are written for a keyboard. This rewords them for thumbs.</summary>
        public static string Words(string hint)
        {
            if (!Active) return hint;
            return hint.Replace("TAP E", "TAP GRAB").Replace("HOLD SHIFT", "HOLD THIN").Replace("TAB", "SWAP").Replace("HOLD SPACE", "HOLD " + ActWord).Replace("SPACE", ActWord).Replace("ARROWS", "LEFT THUMB").Replace("ESCAPE", "X").Replace("Z AND C", "SLIDE ON THE RIGHT");
        }
    }

    /// <summary>Draws the touch controls in front of a level's camera.</summary>
    public class TouchButtons
    {
        const float Distance = 2.9f;
        readonly Transform view, ring, knob;
        readonly Transform[] buttons = new Transform[TouchPad.Spots.Length];
        readonly MeshFilter[] words = new MeshFilter[TouchPad.Spots.Length];
        readonly Material[] skins = new Material[TouchPad.Spots.Length];
        readonly string[] written = new string[TouchPad.Spots.Length];

        public TouchButtons(Transform camera)
        {
            view = camera;
            Color[] paints = { Look.Hex(0xE3141E, 0.6f), Look.Hex(0xE9A21E, 0.66f), Look.Hex(0x1A9457, 0.6f), Look.Hex(0x2F6FB5, 0.6f), Look.Hex(0x1B1F3B, 0.6f) };
            for (int i = 0; i < buttons.Length; i++)
            {
                skins[i] = Skin(3300);
                buttons[i] = Disc(1f, paints[i], Look.Hex(0xFFFFFF, 0.85f)).Spawn("Touch button", view, skins[i]);
                var go = new GameObject("Word");
                go.transform.SetParent(buttons[i], false);
                go.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                go.AddComponent<MeshRenderer>().sharedMaterial = Skin(3310);
                words[i] = go.AddComponent<MeshFilter>();
            }
            ring = Disc(1f, Look.Hex(0x1B1F3B, 0.22f), Look.Hex(0xFFFFFF, 0.55f)).Spawn("Touch stick", view, Skin(3300));
            knob = Disc(1f, Look.Hex(0xFFFFFF, 0.55f), Look.Hex(0xFFFFFF, 0.9f)).Spawn("Touch knob", view, Skin(3310));
        }

        static Material Skin(int queue)
        {
            Material m = new Look().Glass(true);
            m.renderQueue = queue;
            return m;
        }

        static MeshKit Disc(float radius, Color fill, Color rim)
        {
            var kit = new MeshKit { Glow = 1f };
            const int sides = 36;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * radius, d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * radius;
                kit.Triangle(Vector3.zero, d0 * 0.93f, d1 * 0.93f, Vector3.back, fill);
                kit.Quad(d0 * 0.93f, d1 * 0.93f, d1, d0, Vector3.back, rim);
            }
            return kit;
        }

        static Mesh Word(string word)
        {
            var kit = new MeshKit { Glow = 1f };
            float size = Mathf.Min(0.075f, 1.45f / PixelFont.Width(word)), x = -PixelFont.Width(word) * size / 2f;
            foreach (char c in word)
            {
                int width = PixelFont.Rows(c)[0].Length;
                kit.Place(new Vector3(x + width / 2f * size, 0f, 0f));
                PixelFont.Letter(kit, c, size, 0f, Color.white, Color.white);
                x += (width + 1) * size;
            }
            return kit.Build("Word");
        }

        static string Label(TouchPad.Button b)
        {
            switch (b)
            {
                case TouchPad.Button.Act: return TouchPad.ActWord;
                case TouchPad.Button.Collect: return "GRAB";
                case TouchPad.Button.Swap: return "SWAP";
                case TouchPad.Button.Thin: return "THIN";
                default: return "X";
            }
        }

        public void Tick(float fieldOfView, float aspect)
        {
            // One screen height, seen this far from the camera.
            float tall = 2f * Distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            bool show = TouchPad.Active;
            for (int i = 0; i < buttons.Length; i++)
            {
                TouchPad.Spot s = TouchPad.Spots[i];
                bool on = show && TouchPad.Shown(s.Button);
                buttons[i].gameObject.SetActive(on);
                if (!on) continue;
                bool down = TouchPad.Pressed(s.Button);
                buttons[i].localPosition = new Vector3((aspect * 0.5f - TouchPad.Margin - s.Right) * tall, (s.Up - 0.5f) * tall, Distance);
                buttons[i].localScale = Vector3.one * (s.Radius * tall * (down ? 0.9f : 1f));
                Look.Fade(skins[i], down ? 1.35f : 1f);
                string label = Label(s.Button);
                if (label == written[i]) continue;
                written[i] = label;
                if (words[i].sharedMesh != null) Object.Destroy(words[i].sharedMesh);
                words[i].sharedMesh = Word(label);
            }
            Vector2 from, at;
            TouchPad.Stick(out from, out at);
            Vector2 pull = Vector2.ClampMagnitude(at - from, TouchPad.Reach);
            ring.gameObject.SetActive(show);
            knob.gameObject.SetActive(show);
            ring.localPosition = new Vector3((from.x - aspect * 0.5f) * tall, (from.y - 0.5f) * tall, Distance);
            ring.localScale = Vector3.one * (0.13f * tall);
            knob.localPosition = new Vector3((from.x + pull.x - aspect * 0.5f) * tall, (from.y + pull.y - 0.5f) * tall, Distance);
            knob.localScale = Vector3.one * (0.055f * tall);
        }
    }
}
