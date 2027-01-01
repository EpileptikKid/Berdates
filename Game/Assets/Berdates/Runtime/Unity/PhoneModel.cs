using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Berdates.Unity
{
    // Reference units match the display at 720p. The front glass is on the local z=0 plane.
    internal sealed class PhoneModel
    {
        public const float Width = 328, Height = 624;
        private readonly Camera camera;
        private readonly Transform rig;
        private readonly Mesh mesh;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> triangles = new List<int>();

        public PhoneModel(Camera camera, Material material)
        {
            this.camera = camera;
            rig = new GameObject("Phone in hand").transform;
            rig.SetParent(camera.transform, false);
            rig.gameObject.SetActive(false);
            Case();
            Hand();
            mesh = new Mesh { name = "Handset and right hand" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            rig.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = rig.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Show(bool visible) => rig.gameObject.SetActive(visible);

        public void Pose(float lift, float angle, float fraction)
        {
            const float depth = .15f;
            float unit = 2 * depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * fraction;
            rig.localScale = Vector3.one * unit;
            rig.localPosition = new Vector3(0, -lift * unit, depth);
            rig.localRotation = Quaternion.Euler(0, 0, angle);
        }

        public void Dispose()
        {
            if (rig != null) Object.Destroy(rig.gameObject);
            Object.Destroy(mesh);
        }

        private void Vertex(Vector3 point, int tint)
        {
            vertices.Add(point);
            colors.Add(new Color32((byte)(tint >> 16), (byte)(tint >> 8), (byte)tint, 255));
        }

        private void Connect(int size)
        {
            int first = vertices.Count - size * 2;
            for (int i = 0; i < size; i++)
            {
                int a = first + i, b = first + (i + 1) % size;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + size);
                triangles.Add(b); triangles.Add(b + size); triangles.Add(a + size);
            }
        }

        private void Case()
        {
            const int segments = 12;
            void Rim(float edge, float z, int color, bool start = false)
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = (Width / 2 - 32) * (corner == 0 || corner == 3 ? 1 : -1);
                    float y = (Height / 2 - 32) * (corner < 2 ? 1 : -1);
                    for (int i = 0; i <= segments; i++)
                    {
                        float a = (corner + (float)i / segments) * Mathf.PI / 2;
                        float r = 32 + edge;
                        Vertex(new Vector3(x + r * Mathf.Cos(a), y + r * Mathf.Sin(a), z), color);
                    }
                }
                if (!start) Connect((segments + 1) * 4);
            }

            Rim(13, 24, 0x492c3a, true);
            Rim(15, 7, 0x9a5961);
            Rim(14, 3, 0xffbc78);
            Rim(11, 1, 0x9c6864);
            Rim(9, 0, 0x191424);
            Rim(-4, 0, 0x100f19);
            for (int i = 1; i < (segments + 1) * 4 - 1; i++)
            {
                int a = vertices.Count - (segments + 1) * 4;
                triangles.Add(a); triangles.Add(a + i); triangles.Add(a + i + 1);
            }
            Ellipsoid(-179, 155, 9, 7, 34, 6, 0, 0x794250);
            Ellipsoid(-179, 81, 9, 7, 30, 6, 0, 0x794250);
            Ellipsoid(179, 113, 9, 7, 50, 6, 0, 0x8d5355);
        }

        private void Hand()
        {
            // Palm behind the case, fingers curled around the far edge, thumb on the near edge.
            Ellipsoid(112, -191, 99, 198, 238, 65, 25, 0xb06459);
            for (int i = 0; i < 4; i++)
            {
                float y = 30 - 78 * i, x = -185 + (i == 3 ? 12 : 0);
                float r = i == 3 ? 33 : 39;
                Ellipsoid(-79, y - 35, 77, 172, r, 38, 9, 0xad5651);
                Ellipsoid(x - 9, y - 11, 39, r + 11, r + 3, 41, 26, 0xd57a61);
                Ellipsoid(x, y, 10, r, r - 4, 24, 23, 0xf19973);
            }

            Ellipsoid(247, -223, 60, 114, 181, 77, 15, 0xca6f5e);
            Ellipsoid(243, -128, 18, 60, 121, 45, 11, 0xe68868);
            Ellipsoid(220, -29, 2, 42, 86, 37, 19, 0xf39c72);
            Ellipsoid(215, -7, -31, 26, 36, 7, 18, 0xffc2a3);
            Ellipsoid(214, 1, -36, 20, 25, 3, 18, 0xffd0ad);

            // Knit cuff and sleeve slope toward the lower right of the view.
            var axis = new Vector3(.57f, -.82f, 0);
            void Cuff(float distance, float radius, int color, bool first = false)
            {
                var center = new Vector3(242, -253, 54) + distance * axis;
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI / 16;
                    var offset = new Vector3(-axis.y, axis.x, 0) * Mathf.Cos(a) + Vector3.forward * (.77f * Mathf.Sin(a));
                    Vertex(center + offset * radius, color);
                }
                if (!first) Connect(32);
            }
            Cuff(-5, 75, 0x8f4b4a, true);
            Cuff(22, 111, 0xefa674);
            Cuff(25, 119, 0x64394b);
            Cuff(32, 131, 0x855069);
            Cuff(42, 130, 0x63344f);
            Cuff(48, 130, 0xf5aa60);
            Cuff(54, 131, 0xf6bf74);
            Cuff(60, 131, 0x74384e);
            Cuff(95, 135, 0x412944);
            Cuff(108, 156, 0x63344f);
            Cuff(295, 178, 0x36243e);
        }

        private void Ellipsoid(float x, float y, float z, float rx, float ry, float rz, float turn, int color)
        {
            const int sides = 16;
            var rotation = Quaternion.Euler(0, 0, turn);
            for (int j = 0; j <= 12; j++)
            {
                float b = j * Mathf.PI / 12, ring = Mathf.Sin(b);
                for (int i = 0; i < sides; i++)
                {
                    float a = 2 * Mathf.PI * i / sides;
                    var point = new Vector3(rx * ring * Mathf.Cos(a), ry * Mathf.Cos(b), rz * ring * Mathf.Sin(a));
                    Vertex(new Vector3(x, y, z) + rotation * point, color);
                }
                if (j > 0) Connect(sides);
            }
        }
    }
}
