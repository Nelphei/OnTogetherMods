using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BubbleShell
{
    // Coloured lines in the world, drawn for the main camera only: bright where you can see them, faint
    // where something's in front. Uses the shader the game paints its chalkboards with.
    internal sealed class LineMesh
    {
        private static Material _front;
        private static Material _through;

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<int> _indices = new List<int>();
        private Mesh _mesh;

        // Points added so far (two to a line).
        public int Count => _points.Count;

        public void Clear()
        {
            _points.Clear();
            _colors.Clear();
        }

        public void Line(Vector3 a, Vector3 b, Color32 color)
        {
            _points.Add(a);
            _points.Add(b);
            _colors.Add(color);
            _colors.Add(color);
        }

        // Puts the lines added since Clear on the graphics card.
        public void Apply()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "BubbleShell Lines", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
                _mesh.MarkDynamic();
            }
            _mesh.Clear();
            if (_points.Count == 0)
            {
                return;
            }
            while (_indices.Count < _points.Count)
            {
                _indices.Add(_indices.Count);
            }
            _mesh.SetVertices(_points);
            _mesh.SetColors(_colors);
            _mesh.SetIndices(_indices, 0, _points.Count, MeshTopology.Lines, 0, false);
        }

        public void Draw(Camera camera)
        {
            if (_mesh == null || _points.Count == 0 || !Materials())
            {
                return;
            }
            Draw(camera, _through);
            Draw(camera, _front);
        }

        private void Draw(Camera camera, Material material)
        {
            var how = new RenderParams(material)
            {
                camera = camera,
                layer = 0,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
                // Never skipped for being off screen: the lines are all around you.
                worldBounds = new Bounds(camera.transform.position, Vector3.one * 2000f),
            };
            Graphics.RenderMesh(how, _mesh, 0, Matrix4x4.identity);
        }

        public void Destroy()
        {
            if (_mesh != null)
            {
                Object.Destroy(_mesh);
                _mesh = null;
            }
        }

        public static void DestroyMaterials()
        {
            if (_front != null)
            {
                Object.Destroy(_front);
                Object.Destroy(_through);
            }
            _front = _through = null;
        }

        private static bool Materials()
        {
            if (_front != null)
            {
                return true;
            }
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null)
            {
                return false;
            }
            _front = Make(shader, CompareFunction.LessEqual, 0.95f);
            _through = Make(shader, CompareFunction.Always, 0.28f);
            return true;
        }

        private static Material Make(Shader shader, CompareFunction test, float alpha)
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3500 };
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_ZTest", (int)test);
            material.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
            return material;
        }

        // ---- Shapes ----

        // A circle around `centre`, flat across the two directions given (their length is the radius).
        public void Circle(Vector3 centre, Vector3 right, Vector3 up, Color32 color, int sides = 32)
        {
            Vector3 last = centre + right;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Vector3 next = centre + right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Line(last, next, color);
                last = next;
            }
        }

        public void Box(Matrix4x4 place, Vector3 centre, Vector3 size, Color32 color)
        {
            Vector3 h = size * 0.5f;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                corners[i] = place.MultiplyPoint3x4(centre + new Vector3(
                    (i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
            }
            for (int i = 0; i < 8; i++)
            {
                for (int bit = 1; bit < 8; bit <<= 1)
                {
                    if ((i & bit) == 0)
                    {
                        Line(corners[i], corners[i | bit], color);
                    }
                }
            }
        }

        // A pill from the middle of one end ball to the middle of the other.
        public void Capsule(Vector3 a, Vector3 b, float radius, Color32 color, int sides = 16)
        {
            Vector3 up = (b - a).sqrMagnitude > 1e-6f ? (b - a).normalized : Vector3.up;
            Vector3 right = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized * radius;
            Vector3 forward = Vector3.Cross(right, up).normalized * radius;
            Circle(a, right, forward, color, sides);
            Circle(b, right, forward, color, sides);
            Line(a + right, b + right, color);
            Line(a - right, b - right, color);
            Line(a + forward, b + forward, color);
            Line(a - forward, b - forward, color);
            Arc(b, right, up * radius, color, sides);
            Arc(b, forward, up * radius, color, sides);
            Arc(a, right, -up * radius, color, sides);
            Arc(a, forward, -up * radius, color, sides);
        }

        // Half a circle, from one side over the top to the other.
        private void Arc(Vector3 centre, Vector3 side, Vector3 top, Color32 color, int sides)
        {
            Vector3 last = centre + side;
            for (int i = 1; i <= sides / 2; i++)
            {
                float angle = i * Mathf.PI / (sides / 2);
                Vector3 next = centre + side * Mathf.Cos(angle) + top * Mathf.Sin(angle);
                Line(last, next, color);
                last = next;
            }
        }
    }
}
