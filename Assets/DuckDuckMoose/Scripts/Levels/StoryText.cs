using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    public enum Speaker { Duck, Moose, Gramps, Child, Friend }

    /// <summary>
    /// Everything written on screen during a level. Characters in the book talk on paper at the bottom.
    /// Gramps and the child talk over the top, on the dark of the bedroom.
    /// </summary>
    public class StoryText
    {
        /// <summary>The name over a Friend's lines: whichever lost duck this level is about.</summary>
        public static string FriendName = "FRIEND";

        const float Distance = 3f, Letter = 0.0078f;
        const int LineLength = 50;

        readonly TouchButtons touch;
        readonly Transform view;
        readonly MeshFilter talk, bedroom, hint, banner, note;
        readonly List<Transform> icons = new List<Transform>();
        readonly List<MeshFilter> tallies = new List<MeshFilter>();
        readonly Queue<KeyValuePair<Speaker, string>> waiting = new Queue<KeyValuePair<Speaker, string>>();
        float bedroomLeft, bannerLeft, noteLeft, talkAge, bedroomAge, iconPop;
        int counted = -1;
        string hintNow = "";

        public bool Talking { get; private set; }
        public bool BedroomTalking { get { return bedroomLeft > 0f || waiting.Count > 0; } }

        public StoryText(Transform camera)
        {
            view = camera;
            TouchPad.Reset();
            touch = new TouchButtons(camera);
            talk = Slot("Talk");
            bedroom = Slot("Bedroom voices");
            hint = Slot("Hint");
            banner = Slot("Banner");
            note = Slot("Note");
        }

        MeshFilter Slot(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(view, false);
            go.AddComponent<MeshRenderer>().sharedMaterial = new Look().Solid(true);
            go.SetActive(false);
            return go.AddComponent<MeshFilter>();
        }

        static void Fill(MeshFilter slot, Mesh mesh)
        {
            if (slot.sharedMesh != null) Object.Destroy(slot.sharedMesh);
            slot.sharedMesh = mesh;
            slot.gameObject.SetActive(mesh != null);
        }

        /// <summary>How long a line should stay up for a relaxed reader.</summary>
        public static float ReadingTime(string words)
        {
            return 1.3f + words.Length * 0.052f;
        }

        public void Talk(Speaker who, string words)
        {
            Talking = true;
            talkAge = 0f;
            Fill(talk, Panel(who, words));
        }

        public void Hush()
        {
            Talking = false;
            Fill(talk, null);
        }

        /// <summary>A line from the bedroom. It waits its turn and never stops the game.</summary>
        public void Bedroom(Speaker who, string words)
        {
            waiting.Enqueue(new KeyValuePair<Speaker, string>(who, words));
        }

        public void Hint(string words)
        {
            if (words + TouchPad.Active + TouchPad.ActWord == hintNow) return;
            hintNow = words + TouchPad.Active + TouchPad.ActWord;
            Fill(hint, words == "" ? null : Strip(TouchPad.Words(words), 0.0076f, Color.white));
        }

        public void Banner(string words, float seconds)
        {
            Fill(banner, Strip(TouchPad.Active && words == "TAB: SWAP" ? "TAP SWAP TO TRADE PLACES" : words, 0.017f * Mathf.Min(1f, 26f / words.Length), Look.Hex(0xFFD84D)));
            bannerLeft = seconds;
        }

        /// <summary>A small line under the counts.</summary>
        public void Note(string words, float seconds)
        {
            Fill(note, Strip(words, 0.009f, Look.Hex(0xFFD84D)));
            noteLeft = seconds;
        }

        /// <summary>One picture and one count for each kind of thing, stacked in the corner.</summary>
        public void Tally(IEnumerable<MeshKit> shapes)
        {
            foreach (MeshKit kit in shapes)
            {
                icons.Add(kit.Spawn("Icon", view, new Look().Solid(true)));
                tallies.Add(Slot("Count"));
            }
        }

        /// <summary>Changes one count, with a little jump of its picture.</summary>
        public void Count(int index, int have, int all)
        {
            Fill(tallies[index], Strip(have + "/" + all, 0.0085f, have >= all ? Look.Hex(0xFFD84D) : Color.white));
            if (have == 0) return;
            counted = index;
            iconPop = 1f;
        }

        public void ShowTally(bool show)
        {
            foreach (Transform icon in icons) icon.gameObject.SetActive(show);
            foreach (MeshFilter tally in tallies) tally.gameObject.SetActive(show);
        }

        public void Tick(float time, float dt, float fieldOfView, float aspect)
        {
            float top = Distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad), side = top * aspect;
            float size = Mathf.Min(1f, aspect / 1.6f);

            TouchPad.TapAnywhere = Talking;
            touch.Tick(fieldOfView, aspect);

            talkAge += dt;
            Put(talk, new Vector3(0f, -top + 0.3f * size, Distance), size * Pop(talkAge), Mathf.Sin(time * 1.3f) * 0.4f);

            bedroomLeft -= dt;
            bedroomAge += dt;
            if (bedroomLeft <= 0f)
            {
                if (waiting.Count > 0)
                {
                    KeyValuePair<Speaker, string> next = waiting.Dequeue();
                    Fill(bedroom, Panel(next.Key, next.Value));
                    bedroomLeft = ReadingTime(next.Value);
                    bedroomAge = 0f;
                }
                else if (bedroom.sharedMesh != null) Fill(bedroom, null);
            }
            Put(bedroom, new Vector3(0f, top - 0.26f * size, Distance), size * Pop(bedroomAge), 0f);

            if (hint.sharedMesh != null)
            {
                hint.gameObject.SetActive(!Talking);
                Put(hint, new Vector3(0f, -top + 0.085f, Distance), size, 0f);
            }

            bannerLeft -= dt;
            if (banner.sharedMesh != null)
            {
                Put(banner, new Vector3(0f, -top * 0.5f, Distance), size, 0f);
                // It gives way to anyone talking.
                banner.gameObject.SetActive(!Talking);
                if (bannerLeft <= 0f) Fill(banner, null);
            }

            noteLeft -= dt;
            if (note.sharedMesh != null)
            {
                float half = note.sharedMesh.bounds.size.x * size / 2f;
                Put(note, new Vector3(-side + 0.05f + half, top - 0.55f * size, Distance), size, 0f);
                if (noteLeft <= 0f) Fill(note, null);
            }

            iconPop = Mathf.MoveTowards(iconPop, 0f, dt * 5f);
            for (int i = 0; i < icons.Count; i++)
            {
                float grow = i == counted ? 1f + Mathf.Sin(iconPop * Mathf.PI) * 0.35f : 1f;
                float row = top - (0.11f + i * 0.15f) * size;
                icons[i].localPosition = new Vector3(-side + 0.12f * size, row, Distance);
                icons[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 1.5f + i) * 14f, 0f);
                icons[i].localScale = Vector3.one * 0.17f * size * grow;
                float half = tallies[i].sharedMesh == null ? 0f : tallies[i].sharedMesh.bounds.size.x * size / 2f;
                Put(tallies[i], new Vector3(-side + 0.21f * size + half, row, Distance), size, 0f);
            }
        }

        static float Pop(float age)
        {
            float t = Mathf.Clamp01(age / 0.18f);
            return 0.7f + 0.3f * t + Mathf.Sin(t * Mathf.PI) * 0.06f;
        }

        static void Put(MeshFilter slot, Vector3 position, float size, float tilt)
        {
            slot.transform.localPosition = position;
            slot.transform.localScale = Vector3.one * size;
            slot.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        static List<string> Wrap(string words)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in words.Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > LineLength)
                {
                    lines.Add(line);
                    line = "";
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            lines.Add(line);
            return lines;
        }

        static Mesh Panel(Speaker who, string words)
        {
            bool night = who == Speaker.Gramps || who == Speaker.Child;
            Color sheet = night ? Look.Hex(0x231F3D) : Look.Hex(0xFBF6E8), edge = night ? Look.Hex(0xFFC766) : Look.Hex(0x1B1F3B);
            Color text = night ? Look.Hex(0xFFE9BE) : Look.Hex(0x2A2433);
            Color tab = who == Speaker.Duck ? Look.Hex(0x1A9457) : who == Speaker.Moose ? Look.Hex(0x7A4C2E) : who == Speaker.Gramps ? Look.Hex(0xC9762B) : who == Speaker.Friend ? Look.Hex(0x2F6FB5) : Look.Hex(0x6C63C9);
            string name = who == Speaker.Friend ? FriendName : who.ToString().ToUpperInvariant();
            List<string> lines = Wrap(words);

            int wide = PixelFont.Width(name) + 8;
            foreach (string l in lines) wide = Mathf.Max(wide, PixelFont.Width(l));
            float w = (wide + 14) * Letter / 2f, h = (lines.Count * 11 + 11) * Letter / 2f;
            var kit = new MeshKit { Glow = 1f };
            Rect(kit, -w - 0.012f, -h - 0.012f, w + 0.012f, h + 0.012f, 0.012f, edge);
            Rect(kit, -w, -h, w, h, 0.008f, sheet);
            float tabWide = (PixelFont.Width(name) + 8) * Letter;
            Rect(kit, -w + 0.03f, h - 0.03f, -w + 0.03f + tabWide, h + 0.075f, 0.004f, edge);
            Rect(kit, -w + 0.038f, h - 0.022f, -w + 0.022f + tabWide, h + 0.067f, 0f, tab);
            Write(kit, name, -w + 0.03f + 4f * Letter, h + 0.0225f, Color.white);
            for (int i = 0; i < lines.Count; i++) Write(kit, lines[i], -w + 7f * Letter, h - (12f + i * 11f) * Letter, text);
            return kit.Build("Panel");
        }

        /// <summary>Plain words on a dark strip, centred.</summary>
        static Mesh Strip(string words, float letter, Color color)
        {
            var kit = new MeshKit { Glow = 1f };
            float w = (PixelFont.Width(words) + 10) * letter / 2f, h = 6.5f * letter;
            Rect(kit, -w, -h, w, h, 0.008f, Look.Hex(0x1B1F3B));
            Write(kit, words, -w + 5f * letter, 0f, color, letter);
            return kit.Build("Strip");
        }

        static void Rect(MeshKit kit, float left, float low, float right, float high, float z, Color color)
        {
            kit.Place(Vector3.zero);
            kit.Quad(new Vector3(left, low, z), new Vector3(right, low, z), new Vector3(right, high, z), new Vector3(left, high, z), Vector3.back, color);
        }

        static void Write(MeshKit kit, string words, float x, float y, Color color, float letter = Letter)
        {
            foreach (char c in words)
            {
                int width = PixelFont.Rows(c)[0].Length;
                kit.Place(new Vector3(x + width / 2f * letter, y, -0.004f));
                PixelFont.Letter(kit, c, letter, 0f, color, color);
                x += (width + 1) * letter;
            }
        }
    }
}
