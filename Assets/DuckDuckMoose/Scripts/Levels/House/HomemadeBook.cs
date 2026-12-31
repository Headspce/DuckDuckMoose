using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// The book the whole game happens in, held up close to the camera. Cardboard covers, a taped spine and crooked
    /// letters outside. Inside, a duck and a moose stand up from the pages.
    /// </summary>
    public class HomemadeBook
    {
        // Small and close, so nothing in the room can poke through it.
        const float Wide = 1.5f, High = 2f, Size = 0.5f;

        readonly Transform root, front, pages, turning, scenery;
        readonly PaperFigure duck, moose;
        readonly PaperFigure[] flock = new PaperFigure[3];
        readonly Material dimMaterial, glowMaterial;
        readonly Transform dim;

        /// <summary>0 is out of sight below the picture, 1 is held up.</summary>
        public float Raised;
        /// <summary>0 is shut, 1 is open flat.</summary>
        public float Open;
        /// <summary>How far the paper scenery has stood up.</summary>
        public float Popped;
        /// <summary>How far the camera has fallen into the page.</summary>
        public float Dive;
        public Vector3 Centre { get { return root.position; } }

        public HomemadeBook(Transform parent, Transform camera)
        {
            var light = new Look { SunDirection = new Vector3(0.35f, -0.7f, 0.6f), Sun = new Color(0.62f, 0.52f, 0.38f), Above = new Color(0.72f, 0.65f, 0.58f), Below = new Color(0.5f, 0.4f, 0.38f) };
            Material solid = light.Solid(), ink = light.Ink();
            solid.SetVector("_Finish", new Vector4(0.6f, 0.6f, -100f, 0f));

            var sheet = new MeshKit { Glow = 1f };
            sheet.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), Vector3.back, Look.Hex(0x1A1024, 0.62f));
            dimMaterial = light.Glass();
            dim = sheet.Spawn("Dim", camera, dimMaterial);
            dim.localPosition = new Vector3(0f, 0f, 4.3f);
            dim.localScale = new Vector3(14f, 6f, 1f);

            root = new GameObject("Homemade book, open").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * Size;

            // The book lies with its spine along z. The front cover turns over to the left.
            var back = new Carpentry { Surface = Surface.Snow };
            Color card = Look.Hex(0xC4935A), page = Look.Hex(0xFBF3DC), tape = Look.Hex(0xC9CDC6);
            back.Slab(-0.05f, Wide + 0.05f, -0.06f, 0f, -High / 2f - 0.05f, High / 2f + 0.05f, card, 0.02f);
            back.Slab(-0.16f, 0.14f, -0.075f, -0.05f, -High / 2f - 0.06f, High / 2f + 0.06f, tape, 0.01f);
            back.Spawn("Back cover", root, solid, ink);
            pages = Spread(1f, page).Spawn("Right pages", root, solid, ink);

            var hinge = new GameObject("Front cover").transform;
            hinge.SetParent(root, false);
            front = hinge;
            Cover(card, tape).Spawn("Cover", front, solid, ink);
            turning = Spread(-1f, page).Spawn("Left pages", root, solid, ink);

            scenery = new GameObject("Pop-up").transform;
            scenery.SetParent(root, false);
            Waves(light).Spawn("Paper sea", scenery, solid, ink);

            duck = Figure("Book duck", Duck.Drawings, Duck.Cell, Duck.Rows, Duck.FeetAt, 0.0098f);
            moose = Figure("Book moose", MooseWalker.Drawings, MooseWalker.Cell, MooseWalker.Rows, MooseWalker.FeetAt, 0.0082f);
            for (int i = 0; i < flock.Length; i++) flock[i] = Figure("Book flock " + (i + 1), Duck.Drawings, Duck.Cell, Duck.Rows, Duck.FeetAt, 0.0056f);
            duck.Face(135f);
            moose.Face(225f);
            foreach (PaperFigure f in flock) f.Face(90f);

            var glow = new Carpentry { Glow = 1f };
            glow.Halo(Vector3.zero, 2.6f, 1.9f, Look.Hex(0xFFD98F), 0.75f);
            glowMaterial = light.Glass();
            glow.Spawn("Page glow", scenery, glowMaterial).localPosition = new Vector3(0f, 0.55f, 1.05f);
            root.gameObject.SetActive(false);
            dim.gameObject.SetActive(false);
        }

        PaperFigure Figure(string name, string drawings, int cell, int rows, float feet, float pixel)
        {
            var figure = new PaperFigure(name, drawings, cell, rows, feet, pixel, 0.02f, false);
            figure.Root.SetParent(scenery, false);
            return figure;
        }

        /// <summary>One side of the open book: a stack of uneven pages with a crayon drawing on top.</summary>
        static Carpentry Spread(float side, Color page)
        {
            var kit = new Carpentry();
            for (int i = 0; i < 5; i++)
            {
                float y = 0.012f + i * 0.022f, w = Wide - 0.05f - (i * 37 % 5) * 0.012f, h = High / 2f - 0.05f - (i * 23 % 4) * 0.012f;
                float a = side > 0f ? 0.02f : -w, b = side > 0f ? w : -0.02f;
                kit.Slab(a, b, y - 0.01f, y + 0.01f, -h, h, Look.Tone(page, i % 2 == 0 ? 1f : 0.93f), 0.004f);
            }
            // Ground coloured in with crayon: sand on the left page, grass on the right.
            const float top = 0.112f;
            Color ground = side < 0f ? Look.Hex(0xF0CF86) : Look.Hex(0x9CC46A);
            for (int i = 0; i < 26; i++)
            {
                float z = -0.82f + i * 0.055f, wobble = 0.05f * Mathf.Sin(i * 2.7f);
                float l = side > 0f ? 0.1f + wobble : -1.32f + wobble, r = side > 0f ? 1.3f + wobble : -0.1f + wobble;
                kit.Quad(new Vector3(l, top, z), new Vector3(r, top, z + 0.02f), new Vector3(r, top, z + 0.055f), new Vector3(l, top, z + 0.035f), Vector3.up, Look.Tone(ground, 0.93f + 0.1f * (i % 3)));
            }
            return kit;
        }

        /// <summary>Paper waves, a paper sun and hills that stand up from the page.</summary>
        static Carpentry Waves(Look light)
        {
            var kit = new Carpentry();
            Color[] blues = { Look.Hex(0x3C86B4), Look.Hex(0x5BA6CC), Look.Hex(0x86C5DE) };
            for (int row = 0; row < 3; row++)
            {
                float z = 0.78f - row * 0.14f;
                for (int i = 0; i < 15; i++)
                {
                    float x0 = -1.36f + i * 0.0934f, x1 = x0 + 0.0934f;
                    float h0 = 0.34f - row * 0.1f + 0.05f * Mathf.Abs(Mathf.Sin(i * 0.9f + row)), h1 = 0.34f - row * 0.1f + 0.05f * Mathf.Abs(Mathf.Sin((i + 1) * 0.9f + row));
                    kit.Quad(new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), new Vector3(x1, h1, z), new Vector3(x0, h0, z), Vector3.back, blues[row]);
                }
            }
            Color[] greens = { Look.Hex(0x7D6A86), Look.Hex(0x5E8C57), Look.Hex(0x86B25E) };
            for (int row = 0; row < 3; row++)
            {
                float z = 0.8f - row * 0.15f;
                for (int i = 0; i < 18; i++)
                {
                    float x0 = 0.08f + i * 0.07f, x1 = x0 + 0.07f;
                    System.Func<float, float> hill = x => row == 0 ? 0.25f + 0.5f * Mathf.Max(0f, 1f - Mathf.Abs(x - 0.85f) * 2.1f) + 0.2f * Mathf.Max(0f, 1f - Mathf.Abs(x - 0.35f) * 4f)
                        : (0.3f - row * 0.07f) + 0.07f * Mathf.Sin(x * 5f + row * 2f);
                    kit.Quad(new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), new Vector3(x1, hill(x1), z), new Vector3(x0, hill(x0), z), Vector3.back, greens[row]);
                }
            }
            kit.Glow = 0.4f;
            kit.Tube(new Vector3(-0.35f, 0.88f, 0.92f), new Vector3(-0.35f, 0.88f, 0.9f), 0.2f, Look.Hex(0xF6C04A), 22);
            kit.Glow = 0f;
            kit.Tube(new Vector3(-0.35f, 0f, 0.93f), new Vector3(-0.35f, 0.75f, 0.93f), 0.012f, Look.Hex(0xE9D3A6), 5);
            return kit;
        }

        /// <summary>The outside of the front cover, measured from the spine. It is drawn facing up.</summary>
        static Carpentry Cover(Color card, Color tape)
        {
            var kit = new Carpentry { Surface = Surface.Snow };
            const float y = 0.13f, top = y + 0.052f;
            kit.Slab(0f, Wide + 0.05f, y, y + 0.05f, -High / 2f - 0.05f, High / 2f + 0.05f, card, 0.02f);
            // Silver tape down the spine and across one corner.
            for (int i = 0; i < 3; i++) kit.Slab(-0.05f, 0.2f + 0.02f * (i % 2), y - 0.02f, top + 0.006f + i * 0.002f, -High / 2f - 0.06f + i * 0.7f, -High / 2f + 0.68f + i * 0.72f, Look.Tone(tape, 0.95f + i * 0.05f), 0.008f);
            kit.Place(new Vector3(Wide - 0.12f, top, High / 2f - 0.1f), Quaternion.Euler(0f, 38f, 0f));
            kit.Block(Vector3.zero, new Vector3(0.5f, 0.012f, 0.17f), tape, 0.004f);
            kit.Surface = Surface.Plain;

            // Letters cut from different papers, stuck on by someone with more love than a ruler.
            string[] words = { "DUCK", "DUCK", "MOOSE" };
            Color[] papers = { Look.Hex(0x1F8C57), Look.Hex(0xC2453A), Look.Hex(0x3F6FA8), Look.Hex(0xE0A62E), Look.Hex(0x7A4C7E) };
            var dice = new Dice(12);
            for (int w = 0; w < words.Length; w++)
            {
                for (int i = 0; i < words[w].Length; i++)
                {
                    float x = 0.36f + i * (words[w].Length == 5 ? 0.232f : 0.27f) + (w == 1 ? 0.06f : 0f), z = 0.72f - w * 0.32f + dice.Range(-0.035f, 0.035f);
                    // Lying down, so "up" on the page is away from the reader.
                    Quaternion flat = Quaternion.Euler(0f, dice.Range(-13f, 13f), 0f) * Quaternion.Euler(90f, 0f, 0f);
                    kit.Place(new Vector3(x, top + 0.004f, z), flat);
                    kit.Block(Vector3.zero, new Vector3(0.23f, 0.28f, 0.008f), Look.Hex(0xFBF3DC), 0.002f);
                    kit.Place(new Vector3(x, top + 0.012f, z), flat);
                    PixelFont.Letter(kit, words[w][i], 0.032f, 0f, papers[(i * 2 + w * 3) % 5], papers[(i * 2 + w * 3) % 5]);
                }
            }
            // A crayon duck and moose.
            string[] art =
            {
                "...................n.n...n.n",
                "...................nnn...nnn",
                "....................nn...nn.",
                "....ggg..............nnnnn..",
                "...ggkgg............mmkmkmm.",
                "..bbgggg............mmmmmmm.",
                "....wwww.............mttttm.",
                "....rrrrr...........mmtkktm.",
                "....rrrssss.w......mmmmttmm.",
                ".....sssssssw......mmmmmmmm.",
                ".....ssssssw.......mmmmmmmm.",
                "......ssss.........mmmmmmmm.",
                "......o.o..........mm.mm.mm.",
                ".....oo.oo.........kk.kk.kk.",
            };
            kit.Place(new Vector3(0.82f, top + 0.006f, -0.56f), Quaternion.Euler(0f, -3f, 0f) * Quaternion.Euler(90f, 0f, 0f));
            kit.Picture(Vector3.zero, 0.042f, art, c => c == 'g' ? Look.Hex(0x1F8C57) : c == 'k' ? Look.Hex(0x241B2B) : c == 'b' || c == 'o' ? Look.Hex(0xF28A2E) : c == 'w' ? Look.Hex(0xFFFFFF)
                : c == 'r' ? Look.Hex(0x8F4A2C) : c == 's' ? Look.Hex(0xE4DCCB) : c == 'n' ? Look.Hex(0xE8BE72) : c == 't' ? Look.Hex(0xC2A584) : Look.Hex(0x6E4630));
            return kit;
        }

        /// <summary>Holds the book in front of the camera.</summary>
        public void Tick(float time, float dt, Transform camera)
        {
            bool show = Raised > 0f;
            root.gameObject.SetActive(show);
            dim.gameObject.SetActive(show);
            if (!show) return;
            Look.Fade(dimMaterial, Mathf.Clamp01(Raised));

            float up = 1f - (1f - Mathf.Clamp01(Raised)) * (1f - Mathf.Clamp01(Raised)), open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Open)), fall = Dive * Dive;
            Vector3 ahead = camera.rotation * Vector3.forward, above = camera.rotation * Vector3.up, right = camera.rotation * Vector3.right;
            // Shut, it faces the reader. Open, it lies nearly flat so the paper can stand up.
            float tilt = Mathf.Lerp(-74f, -27f, open);
            root.rotation = camera.rotation * Quaternion.Euler(tilt, 0f, Mathf.Sin(time * 0.9f) * 0.8f);
            Vector3 hold = ahead * Mathf.Lerp(6.4f, 5.7f, open) + above * (Mathf.Lerp(-4.2f, Mathf.Lerp(0.1f, -0.42f, open), up) + Mathf.Sin(time * 1.1f) * 0.015f) - right * Mathf.Lerp(Wide / 2f, 0f, open);
            root.position = camera.position + Vector3.Lerp(hold, ahead * 1.1f - above * 0.5f, fall) * Size;

            front.localRotation = Quaternion.Euler(0f, 0f, 180f * open);
            front.localPosition = new Vector3(0f, open * 0.1f, 0f);
            turning.localRotation = Quaternion.Euler(0f, 0f, -180f * (1f - open));
            turning.gameObject.SetActive(open > 0.02f);
            pages.gameObject.SetActive(true);

            float pop = Mathf.Clamp01(Popped), stand = pop < 1f ? 1f - Mathf.Cos(pop * Mathf.PI * 1.35f) * (1f - pop) - (1f - pop) * 0f : 1f;
            scenery.gameObject.SetActive(pop > 0f);
            scenery.localPosition = new Vector3(0f, 0.115f, 0f);
            scenery.localScale = new Vector3(1f, Mathf.Max(0.01f, pop <= 0f ? 0f : stand), 1f);
            Look.Fade(glowMaterial, pop * (0.85f + 0.15f * Mathf.Sin(time * 2f)));
            duck.Root.localPosition = new Vector3(-0.42f, 0f, -0.28f);
            moose.Root.localPosition = new Vector3(0.55f, 0f, -0.12f);
            float yaw = camera.eulerAngles.y;
            duck.Pose(dt, yaw, Duck.StandRow, Mathf.Sin(time * 2.4f) * 3f);
            moose.Pose(dt, yaw, MooseWalker.StandRow, 0f, 0f, 1f + Mathf.Sin(time * 1.6f) * 0.012f);
            for (int i = 0; i < flock.Length; i++)
            {
                flock[i].Root.localPosition = new Vector3(-0.1f + i * 0.34f + Mathf.Sin(time * 0.5f) * 0.1f, 0.98f + (i % 2) * 0.12f + Mathf.Sin(time * 1.7f + i) * 0.025f, 0.55f);
                flock[i].Pose(dt, yaw, Duck.Flap(time + i * 0.17f));
            }
        }
    }
}
