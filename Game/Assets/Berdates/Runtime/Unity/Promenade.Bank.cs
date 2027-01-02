using UnityEngine;

namespace Berdates.Unity
{
    public sealed partial class Promenade
    {
        public enum Place { Street, Bank, Lookout, Meeting }

        private const int Near = 25, Far = 33, End = 11;
        private const int EntranceStart = Near + 1, EntranceEnd = Far - 3;
        private const float RailX = 2.84f, ClockZ = 36;

        // A position query only. Time, gaze and the player's history belong to the walk.
        public Place PlaceAt(Vector3 worldPosition)
        {
            var p = transform.InverseTransformPoint(worldPosition);
            if (Mathf.Abs(p.y) > 1) return Place.Street;
            if (p.x >= -4.3f && p.x <= -2 && Mathf.Abs(p.z - ClockZ) <= 1.5f)
                return Place.Meeting;
            if (p.x < 3.1f || p.x > End || p.z < Near || p.z > Far) return Place.Street;
            return p.x >= 6.5f && p.z >= 27.5f ? Place.Lookout : Place.Bank;
        }

        private static readonly Vector3 ClockCentre = new Vector3(-2.82f,3.34f,ClockZ);
        private static readonly Vector3 ClockFront = new Vector3(.5f,0,-.866f);
        private readonly Transform[] hands = new Transform[4];
        private Mesh handMesh;

        private void BuildHands()
        {
            handMesh = new Scenery(gameObject).BuildHand();
            for (int i = 0; i < hands.Length; ++i)
            {
                bool hour = i % 2 == 0;
                var hand = new GameObject(hour ? "Hour" : "Minute");
                hand.AddComponent<MeshFilter>().sharedMesh = handMesh;
                hand.AddComponent<MeshRenderer>().sharedMaterial = lightCycle;
                hands[i] = hand.transform;
                hands[i].SetParent(transform, false);
                hands[i].localPosition = ClockCentre + (i < 2 ? ClockFront : -ClockFront) * (hour ? .05f : .064f);
                hands[i].localScale = new Vector3(1, hour ? .32f : .48f, 1);
            }
        }

        private void TurnHands(int seconds)
        {
            for (int i = 0; i < hands.Length; ++i)
            {
                float angle = i % 2 == 0 ? seconds / 120f : seconds / 10f;
                hands[i].localRotation = Quaternion.LookRotation(i < 2 ? -ClockFront : ClockFront)
                    * Quaternion.Euler(0, 0, -angle);
            }
        }

        internal sealed partial class Scenery
        {
            private void StreetRail(int start, int end)
            {
                float mid = (start + end) * .5f, length = end - start;
                Solid(2.9f,0,mid,.22f,1.3f,length);
                Box(2.87f,-.9f,mid,.36f,1.04f,length,0x77425a);
                for (int j = start; j <= end; j++) Box(RailX,.1f,j,.055f,.72f,.055f,Ink);
                Box(RailX,.8f,mid,.08f,.07f,length,Bark);
                Box(RailX,.4f,mid,.04f,.035f,length,Bark);
            }

            private void BuildBank()
            {
                const float mid = (Near + Far) * .5f;
                const float span = End - 3;
                // The existing pavement runs to x=3, its floor collider to x=4.
                Solid((4+End)*.5f,-.4f,mid,End-4,.4f,Far-Near);
                Box(7,-.88f,mid,span,.87f,Far-Near,0x5c3449);
                int[] timber = { 0xb77057, 0xc47c58, 0xb96b53, 0xc58160, 0xaf6652 };
                for (int i = 0; i < 32; ++i)
                {
                    float x = 3.125f + i * .25f;
                    Box(x,-.085f,mid,.241f,.085f,Far-Near,timber[random.Next(timber.Length)]);
                    for (int j = 0; j < 3; ++j)
                    {
                        float z = Near + 1 + j * 3;
                        Quad(new Vector3(x-.01f,.002f,z), Vector3.right*.02f, Vector3.forward*.02f,Bark);
                    }
                }
                Box(3,-.1f,mid,.12f,.105f,Far-Near,0x924f43);
                // Three closed edges. A low double rail leaves the sky and water in view.
                foreach (int z in new[] { Near, Far })
                {
                    Solid(7,0,z,span+.3f,1.3f,.15f);
                    Box(7,.75f,z,span+.3f,.08f,.105f,Ink);
                    Box(7,.34f,z,span+.3f,.035f,.04f,Bark);
                    for (int x = 3; x < End; x += 2) Post(x,z);
                }
                Solid(End,0,mid,.15f,1.3f,Far-Near);
                Box(End,.75f,mid,.105f,.08f,Far-Near,Ink);
                Box(End,.34f,mid,.04f,.035f,Far-Near,Bark);
                for (int z = Near; z <= Far; z += 2) Post(End,z);
                Post(RailX,EntranceStart);
                Post(RailX,EntranceEnd);

                Willow(5.45f,30.6f);
                WillowBench(7.55f,29.85f);
                for (int i = 0; i < 225; ++i)
                {
                    var p = new Vector3(Range(3.15f,9.7f),.017f,Range(25.12f,32.86f));
                    var stem = new Vector3(Range(-.1f,.1f),0,Range(-.08f,.08f));
                    Triangle(p-stem,p+stem,p+new Vector3(stem.z,0,-stem.x)*.46f,i%3==0 ? Gold : 0x9b4040);
                }
            }

            private void Post(float x, float z)
            {
                Box(x,0,z,.115f,.9f,.115f,Ink);
                Box(x,.84f,z,.135f,.04f,.135f,Gold);
                Box(x,.9f,z,.145f,.04f,.145f,Bark);
            }

            private void WillowBench(float x, float z)
            {
                // This bench faces the bridge. The street benches face the houses.
                Solid(x,0,z,2.08f,1,.61f);
                for (int i = 0; i < 4; ++i)
                {
                    Box(x,.43f,z-.18f+i*.135f,2.08f,.055f,.124f,0xad5340);
                    Box(x,.54f+i*.12f,z-.235f-i*.02f,2.08f,.108f,.055f,0x8d4140);
                }
                foreach (float side in new[] { x-.87f,x+.87f })
                {
                    Box(side,0,z-.28f,.075f,1,.08f,Ink);
                    Box(side,0,z+.2f,.075f,.64f,.075f,Ink);
                    Box(side,.63f,z,.09f,.055f,.58f,Ink);
                    Box(side,.38f,z,.11f,.06f,.58f,Ink);
                }
                // The small boat in the daytime conversation, cut into the top slat.
                var hull = new Vector3(x+.39f,.934f,z-.264f);
                Triangle(hull,hull+Vector3.right*.17f,hull+new Vector3(.08f,-.04f,0),Gold);
                Quad(hull+Vector3.right*.085f,Vector3.up*.054f,Vector3.right*.007f,Gold);
            }

            private void Willow(float x, float z)
            {
                // Keep the wide planter at ground level so it does not hide the view beside the trunk.
                Solid(x,0,z,1.62f,.48f,1.62f);
                Solid(x+.1f,.48f,z,.72f,2.22f,.72f);
                Box(x,0,z,1.6f,.4f,1.6f,0x673c4d);
                Box(x,.35f,z,1.68f,.1f,1.68f,0xd18965);
                Box(x,.45f,z,1.5f,.03f,1.5f,0x5a3648);
                var fork = new Vector3(x+.18f,2.3f,z);
                Band(new Vector3(x,.45f,z),.46f,.41f,fork,.26f,.26f,Bark);
                int[] shades = { 0x9b4938, 0xbc6228, 0xd48627, 0xebaa39, 0xffcb51 };
                for (int i = 0; i < 16; ++i)
                {
                    float angle = i * Mathf.PI / 8;
                    var dir = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var limb = fork + dir * Range(1.35f,2.1f) + Vector3.up * Range(1.35f,2.25f);
                    Band(fork,.16f,.15f,limb,.065f,.065f,Bark);
                    int shade = dir.z > .1f ? 2 : 0;
                    Crown(limb.x,limb.y,limb.z,Range(1.1f,1.65f),shades[shade+random.Next(2)]);
                    // Narrow, tapering sprays hang down from the rim of the crown.
                    for (int j = 0; j < 10; ++j)
                    {
                        var start = limb + dir * Range(.45f,1.1f) + new Vector3(Range(-.56f,.56f),0,Range(-.56f,.56f));
                        float floor = start.x > 6.3f || start.z < 29 ? 2.55f : 1.05f;
                        float length = Range(.65f,start.y-floor);
                        var width = new Vector3(dir.z,0,-dir.x)*Range(.06f,.16f);
                        var bend = start + dir * .15f - Vector3.up * length * .42f;
                        int tint = shades[shade+random.Next(3)];
                        Triangle(start-width,start+width,bend+width*.64f,tint);
                        Triangle(start-width,bend+width*.64f,bend-width*.64f,tint);
                        Triangle(bend-width*.64f,bend+width*.64f,start-Vector3.up*length,tint);
                    }
                }
                // Short leaf clusters break up the long silhouette, clear of the way to the bench.
                for (int i = 0; i < 130; ++i)
                {
                    float angle = Range(0,Mathf.PI*2);
                    var spray = new Vector3(x+Mathf.Cos(angle)*Range(1.7f,2.67f),Range(3.25f,4.64f),
                        z+Mathf.Sin(angle)*Range(1.64f,2.38f));
                    Crown(spray.x,spray.y,spray.z,Range(.17f,.46f),shades[random.Next(5)]);
                    for (int j = 0; j < 6; j++)
                    {
                        var p = spray - Vector3.up * (.1f*j);
                        var tip = p + new Vector3(j%2==0 ? .12f : -.09f,-.24f,.04f);
                        Triangle(p,p+Vector3.right*.06f,tip,shades[random.Next(5)]);
                    }
                }
                for (int i = 0; i < 30; ++i)
                {
                    float angle = i*Mathf.PI/15;
                    float a = x+.59f*Mathf.Sin(angle), b = z+.59f*Mathf.Cos(angle);
                    Crown(a,.52f,b,Range(.13f,.22f),i%2==0 ? 0x824054 : 0x69384c);
                    Crown(a,.67f,b,Range(.04f,.1f),i%3==0 ? Gold : 0xe36a3b);
                }
            }

            private void BuildClock()
            {
                // Project a two-sided clock from the facade so it can be spotted along the walk.
                Box(-3.5f,4.35f,ClockZ,2.15f,.09f,.12f,Ink);
                Box(-4.36f,3.8f,ClockZ,.21f,.97f,.24f,Bark);
                Box(-2.82f,4,ClockZ,.1f,.38f,.1f,Ink);
                Oval(-2.82f,4.42f,ClockZ,.12f,.14f,.12f,Gold);
                var centre = ClockCentre;
                var across = new Vector3(.866f,0,.5f);
                var front = ClockFront;
                ClockFace(centre,across,front);
                ClockFace(centre,-across,-front);
                Oval(centre.x,centre.y,centre.z,.09f,.09f,.09f,Bark);
            }

            private void ClockFace(Vector3 centre, Vector3 across, Vector3 front)
            {
                Vector3 Dial(float minutes) => across*Mathf.Sin(minutes*Mathf.PI/30) +
                    Vector3.up*Mathf.Cos(minutes*Mathf.PI/30);
                for (int i = 0; i < 60; ++i)
                {
                    var a = Dial(i);
                    var b = Dial(i+1);
                    Triangle(centre,centre+a*.75f,centre+b*.75f,Ink);
                    var ring = centre+front*.014f;
                    Triangle(ring,ring+a*.67f,ring+b*.67f,Gold);
                    var face = ring+front*.012f;
                    Triangle(face,face+a*.63f,face+b*.63f,0xffdf99);
                    if (i%5 == 0)
                        Quad(face+a*.49f+front*.009f-Dial(i+15)*.023f,a*.105f,Dial(i+15)*.046f,Ink);
                }
            }

            public Mesh BuildHand()
            {
                Quad(Vector3.left*.024f,Vector3.up,Vector3.right*.048f,Ink);
                return Finish("Clock hand");
            }
        }
    }
}
