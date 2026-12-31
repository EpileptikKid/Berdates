using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Berdates.Unity
{
    // All distances and silhouettes are placeholders for the public sample.
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class Promenade : MonoBehaviour
    {
        private Mesh mesh;

        private void Awake()
        {
            mesh = new Scenery().Build();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private sealed class Scenery
        {
            private readonly List<Vector3> positions = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> indices = new List<int>();
            private readonly System.Random random = new System.Random(117);
            private const int Ink = 0x32213f;
            private const int Gold = 0xffce78;
            private const int Bark = 0x462441;

            private float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            public Mesh Build()
            {
                Quad(new Vector3(-250,-200,150), Vector3.right * 500, Vector3.up * 400, 0, 0);
                Quad(new Vector3(-20,-.7f,-2), Vector3.right * 200, Vector3.forward * 130, 0, 128);
                Quad(new Vector3(-8,0,0), Vector3.right * 11, Vector3.forward * 74, 0xb96d69);
                Box(2.87f,-.9f,35, .36f,1.04f,70, 0x77425a);
                for (int j = 1; j < 70; j++)
                {
                    Quad(new Vector3(-8,.002f,j), Vector3.right * 10.8f, Vector3.forward * .018f, 0x884766);
                    Box(2.84f,.1f,j,.055f,.72f,.055f, Ink);
                }
                Box(2.84f,.8f,35,.08f,.07f,70, Bark);
                Box(2.84f,.4f,35,.04f,.035f,70, Bark);

                for (int j = 0; j < 10; j++)
                {
                    float z = j * 7 + 3;
                    float height = Range(5, 9);
                    Box(-7,0,z, 5,height,6.95f, 0x944863);
                    Box(-7,height,z, 5.35f,.38f,7, Ink);
                    Box(-7,.04f,z,5.16f,.42f,7,0x64314e);
                    Box(-7,3.12f,z,5.24f,.13f,7,0x63304c);
                    Box(-7,3.25f,z,5.26f,.06f,7,0xc4726b);
                    Box(-4.42f,0,z+3.29f,.14f,height,.15f,0x58304c);
                    for (int row = 1; row < height - 1; row += 3)
                        for (int col = -2; col <= 2; col += 2)
                        {
                            Box(-4.48f,row,z + col,.07f,1.56f,1.04f, Bark);
                            Box(-4.43f,row + .08f,z + col,.04f,1.36f,.84f,
                                random.Next(3) == 1 ? Gold : 0xc97b73);
                            Box(-4.4f,row,z + col,.02f,1.5f,.05f, Bark);
                            Box(-4.39f,row + .99f,z + col,.03f,.065f,.94f, Bark);
                            Box(-4.4f,row-.07f,z + col,.24f,.11f,1.15f, Bark);
                        }
                    Tree(-2.6f,z + 1, Range(.83f,1.16f));
                    if (j % 2 == 1) Lamp(2.39f,z);
                    if (j % 2 == 0) Bench(1.94f,z + 4);
                    Quad(new Vector3(-5,.008f,z - 7), new Vector3(7,0,12), Vector3.forward * 1.5f, 0x713b58);
                }

                for (int j = 0; j < 370; ++j)
                {
                    float x = Range(-3,2.8f);
                    float z = Range(2,23);
                    Quad(new Vector3(x,.018f,z), new Vector3(.06f,0,Range(-.05f,.05f)),
                        Vector3.forward * .07f, j % 2 == 0 ? Gold : 0x8b3852);
                }

                // Distant shore, skyline, bridge and its reflection.
                Box(40,-1,78,160,1.3f,11,0x503352);
                for (int i = -24; i < 100; i += 2)
                {
                    float h = Range(1,5.4f);
                    Box(i,0,76,3,h,3,0x5a375a);
                    Crown(i,1.1f,71,Range(1.1f,2.8f),0x552749);
                }
                Box(10,0,68, 11,6,4,0x633956);
                foreach (int x in new[] { 6, 14 })
                {
                    Box(x,5,67,2.5f,4,2.5f,0x512c51);
                    Triangle(new Vector3(x-1.6f,9,66), new Vector3(x+1.6f,9,66),
                        new Vector3(x,12,66),0x4a2453);
                    Box(x,11,66,.15f,2,.15f,Ink);
                    Box(x,12.35f,66,1,.14f,.14f,Ink);
                }
                Box(45,.9f,45,90,.35f,1, 0x512d4e);
                for (int x = 2; x < 80; x += 4)
                {
                    Box(x,-1,45,.32f,2,.48f,Bark);
                    Box(x,1,45,.06f,1.9f,.06f,Bark);
                    Box(x,2.88f,45,.23f,.23f,.23f,Gold);
                }
                for (int i = 0; i < 8; i++)
                {
                    float x = Range(3,9), y = Range(5.5f,7);
                    for (int side = -1; side <= 1; side += 2)
                        Triangle(new Vector3(x,y,24),new Vector3(x+.07f*side,y+.11f,24),
                            new Vector3(x+.28f*side,y+.16f,24),Bark);
                }

                var leaves = new[] { 0xffb750, 0xf78736, 0xe15231, 0xc7413d, 0x862840 };
                // Use a second pass so foliage density does not change the street layout.
                for (int z = 4; z < 45; z += 7)
                {
                    for (int i = 0; i < 130; i++)
                    {
                        float x = Range(-5.4f, .92f);
                        float y = Range(3.2f,6.1f) + .09f*x;
                        float r = Range(.075f,.57f);
                        int color = leaves[Mathf.Clamp((int)(-x * .77f + Range(.2f,2.5f)),0,4)];
                        Crown(x,y,z-1.6f + Range(-.7f,.5f),r,color);
                    }
                }

                var output = new Mesh { name = "Evening walk", indexFormat = IndexFormat.UInt32 };
                output.SetVertices(positions);
                output.SetColors(colors);
                output.SetTriangles(indices, 0);
                output.UploadMeshData(true);
                return output;
            }

            private void Tree(float x, float z, float scale)
            {
                Box(x,0,z,.36f,5.2f*scale,.38f,Bark);
                for (int j = 0; j < 20; ++j)
                {
                    float dx = Range(-2.7f,2.7f);
                    float y = Range(4.2f,6.6f)*scale;
                    if (j % 3 == 0)
                        Triangle(new Vector3(x,2,z), new Vector3(x,3.2f,z), new Vector3(x+dx,y,z),Bark);
                    Crown(x+dx,y,z+Range(-1.4f,1.4f),Range(.7f,1.76f),
                        dx > 1.7f ? 0xed7741 : j % 2 == 0 ? 0x9f3650 : 0x70274b);
                }
            }

            private void Lamp(float x, float z)
            {
                Box(x,0,z,.1f,3.2f,.1f,Ink);
                Box(x,0,z,.24f,.26f,.24f,Bark);
                Box(x,3,z,.36f,.59f,.36f,Ink);
                Box(x,3.06f,z,.38f,.45f,.38f,Gold);
                Box(x,3.58f,z,.53f,.08f,.53f,Bark);
                Box(x,3.66f,z,.15f,.18f,.15f,Ink);
            }

            private void Bench(float x, float z)
            {
                for (int i = 0; i < 3; ++i)
                {
                    Box(x+i*.15f,.4f,z,.13f,.06f,1.95f,0x72384d);
                    Box(x+.39f,.56f+i*.13f,z,.06f,.1f,1.95f,0x80394c);
                }
                foreach (float dz in new [] { -.72f,.72f })
                {
                    Box(x+.36f,0,z+dz,.07f,.94f,.07f,Ink);
                    Box(x,0,z+dz,.07f,.42f,.07f,Ink);
                    Box(x+.18f,.38f,z+dz,.48f,.08f,.07f,Ink);
                }
            }

            private void Crown(float x, float y, float z, float r, int tint)
            {
                Vector3 center = new Vector3(x,y,z);
                Vector3 edge = center + Vector3.right * r;
                for (int i = 1; i <= 14; ++i)
                {
                    float angle = i * Mathf.PI / 7;
                    Vector3 next = center + new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)
                        * r * (i == 14 ? 1 : Range(.74f,1.18f));
                    Triangle(center, edge, next, tint);
                    edge = next;
                }
            }

            private void Box(float x, float y, float z, float w, float h, float d, int tint)
            {
                Vector3 p = new Vector3(x-w/2,y,z-d/2);
                Vector3 right = Vector3.right*w, up = Vector3.up*h, forward = Vector3.forward*d;
                Quad(p,right,up,tint);
                Quad(p+forward,right,up,tint);
                Quad(p,forward,up,tint);
                Quad(p+right,forward,up,tint);
                Quad(p+up,right,forward,tint);
                Quad(p,right,forward,tint);
            }

            private void Quad(Vector3 a, Vector3 u, Vector3 v, int tint, byte alpha = 255)
            {
                Triangle(a,a+u,a+v,tint,alpha);
                Triangle(a+v,a+u,a+u+v,tint,alpha);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, int tint, byte alpha = 255)
            {
                Color32 color = new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,alpha);
                int start = positions.Count;
                positions.Add(a); positions.Add(b); positions.Add(c);
                colors.Add(color); colors.Add(color); colors.Add(color);
                indices.Add(start); indices.Add(start+1); indices.Add(start+2);
            }
        }
    }
}
