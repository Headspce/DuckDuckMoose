using System.Collections.Generic;
using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>Flat pieces cut from a picture, joined into one mesh and drawn in the order they are added.</summary>
    public class PictureKit
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> places = new List<Vector2>();
        readonly List<Vector4> offsets = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        /// <summary>A piece lying in the mesh's own flat plane. <paramref name="cut"/> is where it sits in the picture, from 0 to 1.</summary>
        public void Flat(Rect at, Rect cut, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                float u = i == 1 || i == 2 ? 1f : 0f, v = i >= 2 ? 1f : 0f;
                Corner(new Vector3(at.x + at.width * u, at.y + at.height * v, 0f), cut, u, v, color, new Vector4(0f, 0f, 0f, 0f));
            }
            Link();
        }

        /// <summary>A piece that turns to face the camera. For the Mist shader.</summary>
        public void Facing(Vector3 middle, Vector2 size, Rect cut, Color color, float phase)
        {
            for (int i = 0; i < 4; i++)
            {
                float u = i == 1 || i == 2 ? 1f : 0f, v = i >= 2 ? 1f : 0f;
                Corner(middle, cut, u, v, color, new Vector4((u - 0.5f) * size.x, (v - 0.5f) * size.y, phase, 0f));
            }
            Link();
        }

        void Corner(Vector3 point, Rect cut, float u, float v, Color color, Vector4 offset)
        {
            points.Add(point);
            normals.Add(Vector3.back);
            colors.Add(color);
            places.Add(new Vector2(cut.x + cut.width * u, cut.y + cut.height * v));
            offsets.Add(offset);
        }

        void Link()
        {
            int a = points.Count - 4;
            triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 1);
            triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 2);
        }

        /// <param name="reach">Extra room around the mesh, for pieces that face the camera.</param>
        public Mesh Build(string name, float reach = 0f)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, places);
            mesh.SetUVs(1, offsets);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (reach > 0f)
            {
                Bounds room = mesh.bounds;
                room.Expand(reach);
                mesh.bounds = room;
            }
            return mesh;
        }
    }
}
