using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Berdates.Unity
{
    // All distances and silhouettes are placeholders for the public sample.
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed partial class Promenade : MonoBehaviour
    {
        public const string LocationId = "promenade";
        private Mesh mesh;
        private Material lightCycle;
        private Light sunlight;
        private static readonly int Sun = Shader.PropertyToID("_Sun");
        private static readonly int Light = Shader.PropertyToID("_LightMix");
        public StreetCrowd Crowd { get; private set; }
        public Transform Companion => Crowd.Companion;
        internal Vector3 SunDirection { get; private set; }
        internal bool IsSunset { get; private set; }

        private void Awake()
        {
            mesh = new Scenery(gameObject).Build();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var surface = GetComponent<MeshRenderer>();
            lightCycle = new Material(surface.sharedMaterial);
            surface.sharedMaterial = lightCycle;
            sunlight = new GameObject("Promenade sun").AddComponent<Light>();
            sunlight.transform.SetParent(transform, false);
            sunlight.type = LightType.Directional;
            sunlight.shadows = LightShadows.Soft;
            BuildHands();
            Crowd = new StreetCrowd(transform, lightCycle);
        }

        internal void SetTime(int secondOfDay)
        {
            // Prototype light cycle. Sunrise and sunset are symmetric around 13:30.
            float hours = secondOfDay / 3600f - 13.5f;
            float distance = Mathf.Abs(hours);
            float elevation = 1.06f * Mathf.Cos(Mathf.Min(distance, 9) * Mathf.PI / 16);
            float bearing = Mathf.Clamp(hours / 7.3f, -1, 1) * .44f;
            float horizontal = Mathf.Cos(elevation);
            var direction = new Vector3(horizontal * Mathf.Sin(bearing),
                Mathf.Sin(elevation), horizontal * Mathf.Cos(bearing));
            SunDirection = direction;
            // Use the visible evening arc, excluding the matching elevation at dawn.
            IsSunset = hours > 0 && elevation >= 3 * Mathf.Deg2Rad && elevation <= 18 * Mathf.Deg2Rad;
            lightCycle.SetVector(Sun, direction);
            // The sky points towards the sun. The light travels in the opposite direction.
            sunlight.transform.rotation = Quaternion.LookRotation(-direction);
            sunlight.shadowStrength = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f, .15f, direction.y));
            sunlight.enabled = sunlight.shadowStrength > 0;
            float day = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(4, 7, distance));
            float night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(7.8f, 9.4f, distance));
            lightCycle.SetVector(Light, new Vector4(day, night, 0, 0));
            TurnHands(secondOfDay);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (handMesh != null) Destroy(handMesh);
            if (lightCycle != null) Destroy(lightCycle);
            Crowd?.Dispose();
        }

        internal sealed partial class Scenery
        {
            private readonly List<Vector3> positions = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> indices = new List<int>();
            private readonly System.Random random = new System.Random(117);
            private const int Ink = 0x32213f;
            private const int Gold = 0xffce78;
            private const byte LitWindow = 204;
            private const int Bark = 0x462441;
            private readonly GameObject owner;

            public Scenery(GameObject owner) => this.owner = owner;

            private void Solid(float x, float y, float z, float w, float h, float d)
            {
                var obstacle = owner.AddComponent<BoxCollider>();
                obstacle.size = new Vector3(w, h, d);
                obstacle.center = new Vector3(x, y + h * .5f, z);
            }

            private float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            public Mesh Build()
            {
                // A full sky and a continuous shore keep the walk intact when looking back.
                Box(0,-100,0,254,200,254,0,0);
                Quad(new Vector3(-100,-.7f,-100), Vector3.right * 210, Vector3.forward * 205, 0, 128);
                Quad(new Vector3(-20,0,-60), Vector3.right * 23, Vector3.forward * 134, 0xb96d69);
                Solid(-2,-.4f,15,12,.4f,60);
                Solid(-5.3f,0,15,2,4,60);
                StreetRail(-60, EntranceStart);
                StreetRail(EntranceEnd, 70);
                for (int j = -60; j < 70; j++)
                {
                    Quad(new Vector3(-8,.002f,j), Vector3.right * 10.8f, Vector3.forward * .018f, 0x884766);
                    for (int tile = 0; tile < 6; tile++)
                        Quad(new Vector3(-4.4f + (tile + (j & 1)*.5f)*1.25f,.003f,j),
                            Vector3.right * .012f, Vector3.forward, 0x9c5262);
                }

                for (int j = -6; j < 10; j++)
                {
                    float z = j * 7 + 3;
                    float height = Range(5, 9);
                    // Side streets beyond each end of the playable segment.
                    if (j == -2 || j == 6)
                    {
                        Box(-17,0,z,4,9,13,0x724260);
                        for (int window = -2; window <= 2; ++window)
                            Box(-15,2,z + window*2,.08f,1.45f,1,Gold,LitWindow);
                        continue;
                    }
                    Box(-7,0,z, 5,height,7, (j & 1) == 0 ? 0x944863 : 0xad5e62);
                    Box(-7,height,z, 5.35f,.38f,7, Ink);
                    Box(-7,.04f,z,5.16f,.42f,7,0x64314e);
                    Box(-7,3.12f,z,5.24f,.13f,7,0x63304c);
                    Box(-7,3.25f,z,5.26f,.06f,7,0xc4726b);
                    Box(-4.42f,0,z+3.29f,.14f,height,.15f,0x58304c);
                    for (int row = 1; row < height - 1; row += 3)
                        for (int col = -2; col <= 2; col += 2)
                        {
                            Box(-4.48f,row,z + col,.07f,1.56f,1.04f, Bark);
                            bool lit = random.Next(3) == 1;
                            Box(-4.43f,row + .08f,z + col,.04f,1.36f,.84f,
                                lit ? Gold : 0xc97b73, lit ? LitWindow : (byte)255);
                            Box(-4.4f,row,z + col,.02f,1.5f,.05f, Bark);
                            Box(-4.39f,row + .99f,z + col,.03f,.065f,.94f, Bark);
                            Box(-4.4f,row-.07f,z + col,.24f,.11f,1.15f, Bark);
                        }
                    if (j % 2 == 0) Door(z);
                    Tree(-2.6f,z + 1, Range(.83f,1.16f));
                    if ((j & 1) == 1) Lamp(2.39f,z);
                    if (j % 2 == 0) Bench(1.94f,z + 4);
                }

                foreach (float z in new[] { -6f, 40f })
                {
                    Solid(-.8f,0,z,7.6f,1.45f,.82f);
                    foreach (float x in new[] { -3.48f, 2.18f })
                    {
                        Box(x,0,z,1.1f,.51f,.77f,0x6c4052);
                        Box(x,.44f,z,1.16f,.1f,.81f,0xad6666);
                        for (int i = -2; i <= 2; i++)
                            Crown(x+i*.22f,.69f,z,Range(.27f,.39f),i%2==0 ? 0x553951 : 0x874056);
                    }
                }
                for (int j = 0; j < 1050; ++j)
                {
                    float x = Range(-4.3f,2.8f);
                    float z = Range(-7,41);
                    var leaf = new Vector3(x,.013f,z);
                    var axis = new Vector3(Range(-.08f,.08f),0,Range(-.06f,.06f));
                    var width = new Vector3(axis.z,0,-axis.x)*.55f;
                    int tint = j%3 == 0 ? Gold : j%3 == 1 ? 0x8b3852 : 0xe48247;
                    Triangle(leaf-axis,leaf+width,leaf+axis,tint);
                    Triangle(leaf-axis,leaf-width,leaf+axis,tint);
                }

                // Distant shore, skyline, bridge and its reflection.
                Box(40,-1,78,160,1.3f,11,0x503352);
                Box(78,-1,0,9,1.3f,161,0x503352);
                Box(20,-1,-58,128,1.3f,10,0x503352);
                for (int j = -53; j < 73; j += 3)
                {
                    Box(74,0,j,4,Range(3,8),4,0x5a375a);
                    Crown(70,1,j,Range(2,4.4f),0x533250);
                    Box(j,0,-53,4,Range(3,7),5,0x5a375a);
                    Crown(j,1,-49,Range(2,4),0x502349);
                }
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
                Box(46,.9f,45,88,.35f,1, 0x512d4e);
                // Dusk.shader projects these lamps onto the river at night.
                for (int x = 3; x < 80; x += 4)
                {
                    Box(x,-1,45,.32f,2,.48f,Bark);
                    Box(x,1,45,.06f,1.9f,.06f,Bark);
                    Box(x,2.88f,45,.23f,.23f,.23f,Gold,LitWindow);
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
                for (int z = -10; z < 45; z += 7)
                {
                    for (int i = 0; i < 98; i++)
                    {
                        float x = Range(-5.4f, .92f);
                        float y = Range(3.2f,6.1f) + .09f*x;
                        float r = Range(.075f,.57f);
                        int color = leaves[Mathf.Clamp((int)(-x * .77f + Range(.2f,2.5f)),0,4)];
                        float depth = z-1.6f + Range(-1.3f,1.2f);
                        if (Mathf.Abs(x+2.82f) < 1.4f && Mathf.Abs(depth-ClockZ) < 1.05f && y-r < 4.25f)
                            continue;
                        Crown(x,y,depth,r,color);
                    }
                }

                // Keep the same seed sequence for the rest of the street.
                BuildBank();
                BuildClock();
                return Finish("Evening walk");
            }

            private Mesh Finish(string name)
            {
                var output = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                output.SetVertices(positions);
                output.SetColors(colors);
                output.SetTriangles(indices, 0);
                // Vertices are separate per triangle, so the caster gets flat face normals.
                output.RecalculateNormals();
                output.UploadMeshData(true);
                return output;
            }

            private void Tree(float x, float z, float scale)
            {
                Solid(x,0,z,.39f,3f,.41f);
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
                Solid(x,0,z,.22f,3,.22f);
                Box(x,0,z,.1f,3.2f,.1f,Ink);
                Box(x,0,z,.24f,.26f,.24f,Bark);
                Box(x,3,z,.36f,.59f,.36f,Ink);
                Box(x,3.06f,z,.38f,.45f,.38f,Gold,LitWindow);
                Box(x,3.58f,z,.53f,.08f,.53f,Bark);
                Box(x,3.66f,z,.15f,.18f,.15f,Ink);
            }

            private void Bench(float x, float z)
            {
                Solid(x+.185f,0,z,.53f,.97f,1.95f);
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
                var middle = new Vector3(x,y,z);
                var high = middle + new Vector3(.18f,.94f,0)*r;
                var low = middle - new Vector3(.14f,.86f,0)*r;
                var edge = middle + Vector3.right*r;
                for (int i = 1; i <= 9; ++i)
                {
                    float angle = i * (Mathf.PI*2 / 9);
                    var next = i == 9 ? middle + Vector3.right*r :
                        middle + new Vector3(Mathf.Cos(angle), Range(-.32f,.32f), Mathf.Sin(angle))*r*Range(.81f,1.13f);
                    Triangle(high, edge, next, tint);
                    Triangle(low, next, edge, tint);
                    edge = next;
                }
            }

            // Limb origins are at the hip, knee and ankle respectively.
            public Mesh BuildThigh()
            {
                Band(new Vector3(0,-.42f,0),.082f,.096f,Vector3.zero,.099f,.126f,0x424862);
                Oval(0,-.42f,0,.082f,.081f,.095f,0x424862);
                return Finish("Denim");
            }

            public Mesh BuildShin()
            {
                Band(new Vector3(0,-.42f,0),.071f,.074f,Vector3.zero,.082f,.096f,0x344058);
                Oval(0,-.36f,0,.079f,.044f,.08f,0x586079);
                return Finish("Cuff");
            }

            public Mesh BuildShoe(int color)
            {
                Oval(0,-.074f,-.045f,.071f,.029f,.143f,0xffebc1);
                Oval(0,-.03f,-.045f,.068f,.055f,.137f,color);
                Oval(0,.018f,0,.061f,.082f,.067f,0xffebc1);
                return Finish("Trainer");
            }

            public Mesh BuildSleeve(int coat, int skin)
            {
                Oval(0,0,0,.092f,.1f,.103f,coat);
                Band(new Vector3(0,-.31f,0),.078f,.081f,Vector3.zero,.09f,.095f,coat);
                Band(new Vector3(0,-.55f,-.095f),.067f,.07f,new Vector3(0,-.28f,0),.08f,.081f,coat);
                Oval(0,-.575f,-.108f,.054f,.093f,.058f,skin);
                return Finish("Sleeve");
            }

            public Mesh BuildPasser(int style, int coat, int skin, int hair, int accent)
            {
                bool longCoat = style % 2 == 0;
                Band(new Vector3(0,longCoat ? .745f : .86f,0),.235f,.17f,
                    new Vector3(0,1.29f,0),.22f,.145f,coat);
                Oval(0,1.28f,0,.248f,.09f,.147f,coat);
                Oval(0,1.39f,0,.085f,.13f,.08f,skin);
                Oval(0,1.368f,0,.173f,.068f,.154f,accent);
                Oval(0,1.55f,-.035f,.146f,.171f,.127f,skin);
                Oval(0,1.584f,.038f,.16f,.178f,.145f,hair);
                Oval(0,1.672f,-.039f,.157f,.084f,.113f,hair);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(.06f*side,1.555f,-.15f,.011f,.016f,.008f,Ink);
                    Oval(.145f*side,1.54f,-.002f,.027f,.046f,.026f,skin);
                    if (longCoat) Oval(.123f*side,1.468f,.053f,.061f,.184f,.118f,hair);
                    if (style % 3 == 1) Box(.135f*side,.98f,0,.046f,.37f,.303f,Ink);
                }
                Oval(0,1.528f,-.158f,.015f,.017f,.012f,skin);
                Oval(0,1.491f,-.154f,.024f,.005f,.006f,0x984c4c);
                if (style % 3 == 1)
                {
                    Box(0,.855f,.19f,.34f,.405f,.19f,Ink);
                    Box(0,.899f,.285f,.29f,.153f,.056f,accent);
                    Box(0,1.161f,.289f,.088f,.041f,.014f,Gold);
                }
                if (style % 3 == 0)
                {
                    Oval(0,1.71f,0,.176f,.127f,.17f,accent);
                    Oval(0,1.657f,0,.183f,.042f,.174f,accent);
                }
                if (style == 2) Oval(0,1.743f,.126f,.115f,.112f,.105f,hair);
                return Finish("Passer");
            }

            // Upper body and sketchbook move together.
            public Mesh BuildFigure()
            {
                const int hair = 0x4a2536, skin = 0xf3ad83, coat = 0x28606a;
                const int wool = 0xffae40, cream = 0xffebc1, red = 0xd84836;
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(.204f*side,1.26f,0,.091f,.104f,.109f,coat);
                    Band(new Vector3(.26f*side,1.02f,.01f),.076f,.074f,
                        new Vector3(.21f*side,1.29f,0),.087f,.095f,coat);
                    Band(new Vector3(.19f*side,.865f,-.135f),.064f,.07f,
                        new Vector3(.26f*side,1.045f,.01f),.078f,.075f,0x306c73);
                    Oval(.19f*side,.88f,-.129f,.066f,.049f,.079f,wool);
                    Oval(.168f*side,.839f,-.156f,.046f,.066f,.061f,skin);
                }
                Band(new Vector3(0,.75f,0),.231f,.159f,new Vector3(0,1.32f,0),.194f,.13f,coat);
                Oval(0,1.296f,0,.238f,.081f,.135f,coat);
                Oval(0,1.393f,0,.083f,.133f,.081f,skin);
                Box(0,.733f,-.172f,.335f,.264f,.071f,0x804436);
                Box(0,.752f,-.175f,.331f,.226f,.079f,cream);
                Box(0,.738f,-.219f,.342f,.257f,.018f,0xa04b36);
                Box(-.137f,.738f,-.232f,.012f,.257f,.013f,Ink);
                Box(.069f,.915f,-.232f,.113f,.043f,.011f,cream);
                Oval(.095f,1.212f,-.144f,.064f,.221f,.046f,wool);
                Oval(0,1.372f,0,.179f,.078f,.158f,0xe47630);
                Oval(-.015f,1.414f,-.02f,.178f,.059f,.163f,wool);
                Oval(0,1.556f,.054f,.168f,.21f,.138f,hair);
                Oval(0,1.562f,-.028f,.139f,.157f,.129f,skin);
                for (int s = -1; s <= 1; s += 2)
                {
                    Oval(.14f*s,1.526f,-.022f,.042f,.148f,.092f,hair);
                    Oval(.135f*s,1.475f,-.092f,.013f,.024f,.013f,Gold);
                    Oval(.055f*s,1.554f,-.146f,.012f,.018f,.008f,Ink);
                    Oval(.055f*s-.003f,1.56f,-.154f,.004f,.004f,.002f,cream);
                    Oval(.056f*s,1.588f,-.144f,.025f,.005f,.006f,hair);
                    Oval(.078f*s,1.525f,-.132f,.023f,.009f,.005f,0xed886d);
                }
                Oval(0,1.527f,-.153f,.012f,.014f,.013f,0xe18a68);
                Oval(0,1.494f,-.144f,.024f,.005f,.006f,0xa54a4e);
                Oval(-.065f,1.657f,-.115f,.084f,.06f,.048f,hair);
                Oval(.061f,1.658f,-.112f,.085f,.041f,.047f,hair);
                Oval(0,1.677f,.005f,.178f,.052f,.166f,0x932d39);
                Oval(.024f,1.724f,.014f,.194f,.079f,.18f,red);
                Oval(.024f,1.803f,.015f,.017f,.015f,.017f,0xb23131);
                return Finish("Lada · street study");
            }

            private void Oval(float x, float y, float z, float w, float h, float d, int tint)
            {
                var last = new Vector3(x,y-h,z);
                float radius = 0;
                for (int i = 1; i <= 8; i++)
                {
                    float a = i*Mathf.PI/8;
                    float nextRadius = i == 8 ? 0 : Mathf.Sin(a);
                    var next = new Vector3(x,y-h*Mathf.Cos(a),z);
                    Band(last,w*radius,d*radius,next,w*nextRadius,d*nextRadius,tint);
                    last = next;
                    radius = nextRadius;
                }
            }

            private void Band(Vector3 low, float w, float d, Vector3 high, float topW, float topD, int tint)
            {
                var a = low + Vector3.right*w;
                var b = high + Vector3.right*topW;
                for (int j = 1; j <= 16; j++)
                {
                    float angle = j*Mathf.PI/8;
                    float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                    var c = low + new Vector3(x*w,0,z*d);
                    var e = high + new Vector3(x*topW,0,z*topD);
                    if (w > 0) Triangle(a,b,c,tint);
                    if (topW > 0) Triangle(b,e,c,tint);
                    a = c;
                    b = e;
                }
            }

            private void Door(float z)
            {
                Box(-4.39f,0,z,.09f,2.81f,1.45f,Ink);
                Box(-4.33f,.06f,z,.04f,2.49f,1.21f,0x593349);
                Box(-4.30f,.87f,z,.025f,1.42f,1f,0xe88b5d);
                Box(-4.28f,.8f,z,.03f,1.53f,.05f,Bark);
                Box(-4.28f,1.85f,z,.03f,.06f,1.1f,Bark);
                Box(-4.25f,1.08f,z+.49f,.045f,.23f,.035f,Gold);
                for (int i = -4; i <= 4; i++)
                {
                    int cloth = i % 2 == 0 ? 0xc64f46 : 0xffb770;
                    Quad(new Vector3(-4.48f,3,z+i*.25f),new Vector3(1.22f,-.34f,0),Vector3.forward*.25f,cloth);
                    Box(-3.26f,2.51f,z+i*.25f+.125f,.04f,.15f,.25f,cloth);
                }
            }

            private void Box(float x, float y, float z, float w, float h, float d, int tint, byte alpha = 255)
            {
                Vector3 p = new Vector3(x-w/2,y,z-d/2);
                Vector3 right = Vector3.right*w, up = Vector3.up*h, forward = Vector3.forward*d;
                Quad(p,right,up,tint,alpha);
                Quad(p+forward,right,up,tint,alpha);
                Quad(p,forward,up,tint,alpha);
                Quad(p+right,forward,up,tint,alpha);
                Quad(p+up,right,forward,tint,alpha);
                Quad(p,right,forward,tint,alpha);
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
