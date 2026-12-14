using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigPigeon
{
    /// Builds many shapes into one mesh, with one submesh per material.
    /// Texture coordinates are in metres, so every wall shares the same texture density.
    public sealed class Mason
    {
        sealed class Layer
        {
            public readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        readonly Stack<Matrix4x4> frames = new Stack<Matrix4x4>();
        Matrix4x4 frame = Matrix4x4.identity;

        /// "#RRGGBB" is a plain colour; any other name is a material in Resources/City.
        public static Material Material(string name)
        {
            if (name[0] == '#') return PigeonWorld.Mat(name.Substring(1));
            Material found;
            if (materials.TryGetValue(name, out found) && found != null) return found;
            found = Resources.Load<Material>("City/" + name);
            if (found == null)
            {
                Debug.LogWarning("Missing city material: " + name);
                found = PigeonWorld.Mat("FF00FF");
            }
            return materials[name] = found;
        }

        public Mason Push(Vector3 position, float yaw = 0) { return Push(position, new Vector3(0, yaw, 0), Vector3.one); }
        public Mason Push(Vector3 position, Vector3 euler, Vector3 scale)
        {
            frames.Push(frame);
            frame *= Matrix4x4.TRS(position, Quaternion.Euler(euler), scale);
            return this;
        }
        public Mason Pop() { frame = frames.Pop(); return this; }

        Layer Get(string material)
        {
            Layer layer;
            if (!layers.TryGetValue(material, out layer)) layers[material] = layer = new Layer();
            return layer;
        }

        int Add(Layer layer, Vector3 point, Vector3 normal, Vector2 uv)
        {
            layer.points.Add(frame.MultiplyPoint3x4(point));
            layer.normals.Add(frame.MultiplyVector(normal).normalized);
            layer.uv.Add(uv);
            return layer.points.Count - 1;
        }

        /// Corners in order bottom-left, top-left, top-right, bottom-right, as seen from the front.
        public void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv0, Vector2 uv1)
        {
            var layer = Get(material);
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-9f) normal = Vector3.Cross(c - a, d - a);
            int k = Add(layer, a, normal, uv0);
            Add(layer, b, normal, new Vector2(uv0.x, uv1.y));
            Add(layer, c, normal, uv1);
            Add(layer, d, normal, new Vector2(uv1.x, uv0.y));
            layer.triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        public void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Quad(material, a, b, c, d, Vector2.zero, new Vector2((d - a).magnitude, (b - a).magnitude));
        }

        public void Box(string material, Vector3 centre, Vector3 size)
        {
            var h = size * .5f;
            Face(material, centre, Vector3.back, Vector3.up, h);
            Face(material, centre, Vector3.forward, Vector3.up, h);
            Face(material, centre, Vector3.left, Vector3.up, h);
            Face(material, centre, Vector3.right, Vector3.up, h);
            Face(material, centre, Vector3.up, Vector3.forward, h);
            if (centre.y - h.y > .05f) Face(material, centre, Vector3.down, Vector3.forward, h);
        }

        public void Box(string material, float x, float y, float z, float w, float h, float d)
        {
            Box(material, new Vector3(x, y, z), new Vector3(w, h, d));
        }

        void Face(string material, Vector3 centre, Vector3 normal, Vector3 up, Vector3 half)
        {
            var right = Vector3.Cross(normal, up);
            var front = centre + Vector3.Scale(normal, half);
            var r = Vector3.Scale(right, half);
            var u = Vector3.Scale(up, half);
            Vector3 low = front - r - u, high = front + r + u;
            Quad(material, low, front - r + u, high, front + r - u,
                new Vector2(Vector3.Dot(low, right), Vector3.Dot(low, up)),
                new Vector2(Vector3.Dot(high, right), Vector3.Dot(high, up)));
        }

        /// A tapered tube standing on "foot". Radius 0 at the top makes a cone.
        public void Tube(string material, Vector3 foot, float low, float high, float height, int sides = 12, bool cap = true)
        {
            var layer = Get(material);
            float slope = (low - high) / Mathf.Max(.001f, height);
            int first = layer.points.Count;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var normal = (outward + Vector3.up * slope).normalized;
                float u = angle * Mathf.Max(low, high);
                Add(layer, foot + outward * low, normal, new Vector2(u, foot.y));
                Add(layer, foot + outward * high + Vector3.up * height, normal, new Vector2(u, foot.y + height));
                if (i == sides) break;
                int k = first + i * 2;
                layer.triangles.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            if (cap && high > .001f) Disc(material, foot + Vector3.up * height, high, sides);
        }

        public void Disc(string material, Vector3 centre, float radius, int sides = 24)
        {
            var layer = Get(material);
            int k = Add(layer, centre, Vector3.up, new Vector2(centre.x, centre.z));
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                var p = centre + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                Add(layer, p, Vector3.up, new Vector2(p.x, p.z));
                if (i > 0) layer.triangles.AddRange(new[] { k, k + i + 1, k + i });
            }
        }

        /// A raised ring with an open middle, such as a pool edge.
        public void Ring(string material, Vector3 foot, float outer, float inner, float height, int sides = 32)
        {
            Tube(material, foot, outer, outer, height, sides, false);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                var top = foot + Vector3.up * height;
                Quad(material, top + p * inner, top + q * inner, top + q * outer, top + p * outer);
                Quad(material, foot + q * inner, top + q * inner, top + p * inner, foot + p * inner);
            }
        }

        public void Ball(string material, Vector3 centre, Vector3 radius, int sides = 12)
        {
            var layer = Get(material);
            int rows = Mathf.Max(3, sides / 2), first = layer.points.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, b = Mathf.PI * (j / (float)rows - .5f);
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    var normal = new Vector3(n.x / radius.x, n.y / radius.y, n.z / radius.z);
                    Add(layer, centre + Vector3.Scale(n, radius), normal, new Vector2(a * radius.x, b * radius.y));
                    if (i == sides || j == rows) continue;
                    int k = first + j * (sides + 1) + i;
                    layer.triangles.AddRange(new[] { k, k + sides + 1, k + sides + 2, k, k + sides + 2, k + 1 });
                }
        }

        public void Ball(string material, Vector3 centre, float radius, int sides = 12)
        {
            Ball(material, centre, Vector3.one * radius, sides);
        }

        /// A straight bar between two points.
        public void Bar(string material, Vector3 from, Vector3 to, float thickness, float end = -1, int sides = 4)
        {
            var way = to - from;
            if (way.sqrMagnitude < 1e-6f) return;
            frames.Push(frame);
            frame *= Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, way.normalized), Vector3.one);
            Tube(material, Vector3.zero, thickness, end < 0 ? thickness : end, way.magnitude, sides);
            Pop();
        }

        /// A four-sided roof that narrows toward the top.
        public void Hip(string material, Vector3 foot, float width, float depth, float height, float inset, string top = null)
        {
            float w = width * .5f, d = depth * .5f, x = Mathf.Max(0, w - inset), z = Mathf.Max(0, d - inset);
            Vector3 a = foot + new Vector3(-w, 0, -d), b = foot + new Vector3(w, 0, -d);
            Vector3 c = foot + new Vector3(w, 0, d), e = foot + new Vector3(-w, 0, d);
            var up = Vector3.up * height;
            Vector3 ta = foot + new Vector3(-x, 0, -z) + up, tb = foot + new Vector3(x, 0, -z) + up;
            Vector3 tc = foot + new Vector3(x, 0, z) + up, te = foot + new Vector3(-x, 0, z) + up;
            Quad(material, a, ta, tb, b);
            Quad(material, b, tb, tc, c);
            Quad(material, c, tc, te, e);
            Quad(material, e, te, ta, a);
            if (x > .01f && z > .01f) Quad(top ?? material, ta, te, tc, tb);
        }

        public Mesh Mesh(string name, out Material[] used)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (var layer in layers.Values)
            {
                points.AddRange(layer.points);
                normals.AddRange(layer.normals);
                uv.AddRange(layer.uv);
            }
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = layers.Count;
            used = new Material[layers.Count];
            int index = 0, start = 0;
            foreach (var pair in layers)
            {
                mesh.SetTriangles(pair.Value.triangles, index, false, start);
                used[index++] = Material(pair.Key);
                start += pair.Value.points.Count;
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        public GameObject Finish(string name, Transform parent, Vector3 position = default(Vector3))
        {
            var built = PigeonWorld.Group(name, parent, position);
            Material[] used;
            built.AddComponent<MeshFilter>().sharedMesh = Mesh(name, out used);
            built.AddComponent<MeshRenderer>().sharedMaterials = used;
            built.AddComponent<MasonMesh>();
            return built;
        }
    }
}
