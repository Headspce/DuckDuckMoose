using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// A character cut out of paper, with a pixel drawing for each of 8 directions.
    /// It spins edge-on, like a turning card, whenever it changes sides.
    /// </summary>
    public class PaperFigure
    {
        const float FlipTime = 0.24f;

        // Drawings, left to right: away, away-right, right, toward-right, toward.
        // The three left-facing directions are the right-facing ones mirrored.
        static readonly int[] Column = { 0, 1, 2, 3, 4, 3, 2, 1 };

        public Transform Root { get; private set; }
        /// <summary>The direction it is turning to, from 0 (away) clockwise in steps of 45 degrees.</summary>
        public float Heading { get { return Around.HasValue ? facing : wanted * 45f; } }
        /// <summary>The direction it is drawn in, as the camera sees it.</summary>
        public float Seen { get { return wanted * 45f; } }

        /// <summary>For open levels, where the camera turns: the way the camera looks. Which side of a figure shows then depends on both.</summary>
        public static float? Around;
        float facing = 90f;

        readonly Transform sheet;
        readonly Material paper;
        readonly float feet;
        int shown = 3, wanted = 3;
        float flip = 1f, spin = 90f;
        float heading;
        bool hasHeading;

        /// <param name="drawings">A .bytes file in Resources with 5 columns of square drawings.</param>
        /// <param name="feetAt">Pixels between the bottom of a drawing and the feet.</param>
        /// <param name="aboveWorld">Always draw in front of the scenery.</param>
        /// <param name="outline">Width of the white rim, in pixels of the drawing.</param>
        public PaperFigure(string name, string drawings, int cell, int rows, float feetAt, float pixel, float thickness, bool aboveWorld, float outline = 2f)
        {
            Root = new GameObject(name).transform;
            feet = feetAt * pixel;

            paper = new Material(Resources.Load<Shader>("DDM_Paper"));
            paper.SetTexture("_Sheet", Load(drawings, cell, rows));
            paper.SetVector("_Grid", new Vector4(5f, rows, outline / cell, 0f));
            paper.SetFloat("_Lift", aboveWorld ? 1f : 0f);

            // A few layers with bare paper in the middle, so the sheet has a visible edge.
            var kit = new MeshKit();
            const int layers = 7, strips = 14;
            float size = cell * pixel;
            for (int layer = 0; layer < layers; layer++)
            {
                float z = (layer / (layers - 1f) - 0.5f) * thickness;
                kit.Glow = layer == 0 || layer == layers - 1 ? 0f : 1f;
                for (int i = 0; i < strips; i++)
                {
                    float l = (float)i / strips, r = (i + 1f) / strips;
                    // The colour carries each corner's place on the drawing.
                    kit.Quad(new Vector3((l - 0.5f) * size, 0f, z), new Vector3((r - 0.5f) * size, 0f, z),
                        new Vector3((r - 0.5f) * size, size, z), new Vector3((l - 0.5f) * size, size, z), Vector3.back,
                        new Color(l, 0f, 0f), new Color(r, 0f, 0f), new Color(r, 1f, 0f), new Color(l, 1f, 0f), 0f, 0f, 0f, 0f);
                }
            }
            sheet = kit.Spawn("Paper", Root, paper);
        }

        static readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

        static Texture2D Load(string drawings, int cell, int rows)
        {
            Texture2D texture;
            if (loaded.TryGetValue(drawings, out texture) && texture != null) return texture;
            texture = new Texture2D(cell * 5, cell * rows, TextureFormat.RGBA32, false, true) { name = drawings };
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.LoadRawTextureData(Resources.Load<TextAsset>(drawings).bytes);
            texture.Apply(false, true);
            loaded[drawings] = texture;
            return texture;
        }

        /// <summary>Turns to the nearest of 8 directions. 0 is away from the camera, 90 is right.</summary>
        public void Face(float towards)
        {
            facing = towards;
            if (!Around.HasValue) Turn(towards);
        }

        void Turn(float towards)
        {
            // Hold on to a direction a little, so a shaky stick does not make the figure flicker.
            if (hasHeading && Mathf.Abs(Mathf.DeltaAngle(heading, towards)) < 28f) return;
            hasHeading = true;
            int next = Mathf.RoundToInt(Mathf.Repeat(towards, 360f) / 45f) % 8;
            heading = next * 45f;
            if (next == wanted) return;
            wanted = next;
            // Crossing from one side to the other turns the card right over. Smaller turns only tilt it.
            bool sameSide = (shown <= 4) == (next <= 4);
            spin = (sameSide ? 45f : 90f) * (Mathf.DeltaAngle(shown * 45f, heading) >= 0f ? 1f : -1f);
            flip = 0f;
        }

        /// <summary>Whether it is drawn in front of all scenery.</summary>
        public void AboveWorld(bool above)
        {
            paper.SetFloat("_Lift", above ? 1f : 0f);
        }

        /// <summary>Draws one pose.</summary>
        /// <param name="row">The pose, as a row of the drawings counted from the bottom.</param>
        /// <param name="lean">Degrees tipped over within the sheet.</param>
        /// <param name="bend">How much the paper curls.</param>
        /// <param name="squash">Above 1 is taller, below 1 is flatter.</param>
        /// <param name="edgeOn">1 turns the sheet sideways, so only its thin edge shows.</param>
        public void Pose(float dt, float cameraYaw, int row, float lean = 0f, float bend = 0f, float squash = 1f, float edgeOn = 0f)
        {
            if (Around.HasValue) Turn(facing - Around.Value);
            flip = Mathf.MoveTowards(flip, 1f, dt / FlipTime);
            if (flip >= 0.5f) shown = wanted;
            float turn = (flip < 0.5f ? flip : flip - 1f) * 2f * spin;
            turn = Mathf.Lerp(turn, 90f, edgeOn);

            Root.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
            // Leaning back a little keeps the drawing square to a camera that looks down.
            sheet.localRotation = Quaternion.Euler(12f, 0f, 0f) * Quaternion.Euler(0f, turn, lean);
            sheet.localScale = new Vector3(2f - squash, squash, 1f);
            sheet.localPosition = Quaternion.Euler(12f, 0f, lean) * Vector3.down * (feet * squash);
            paper.SetVector("_Frame", new Vector4(Column[shown], row, shown > 4 ? 1f : 0f, bend * (1f - edgeOn)));
        }
    }
}
