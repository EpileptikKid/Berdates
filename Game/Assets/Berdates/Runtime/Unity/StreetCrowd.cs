using System.Collections.Generic;
using UnityEngine;

namespace Berdates.Unity
{
    // Each route has a straight section along the river and two turns out of sight behind the facades.
    public sealed class StreetCrowd
    {
        public const string CompanionId = "lada";
        private const float Start = -7.5f, End = 41.5f, CornerX = -2.65f, Alley = 7.7f;
        private const float LadaLane = -.4f;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Walker> walkers = new List<Walker>();
        private readonly GameObject group;
        public Transform Companion => walkers[0].Root;
        public int Count => walkers.Count;
        public Transform Person(int index) => walkers[index].Root;

        private sealed class Walker
        {
            public Transform Root;
            public PedestrianRig Rig;
            public float Lane, Speed, Distance, Offset, Rhythm;

            public float Radius => Lane - CornerX;
            public float Extension => Mathf.PI * Radius + Alley + 1f;
            public float Length => End - Start + 2f * Extension;

            public Vector3 Sample(float distance, out Vector3 direction)
            {
                float z = Mathf.Clamp(distance, Start, End);
                float beyond = distance - z;
                if (beyond == 0)
                {
                    direction = Vector3.forward;
                    // Vary the line of travel without intruding on the central passing space.
                    if (Speed < 0) return new Vector3(Lane,0,z);
                    float fade = Mathf.Clamp01(Mathf.Min(z - Start, End - z) / 4f);
                    float drift = (.11f + .105f * Mathf.Sin(z * .48f + Rhythm)) * fade;
                    return new Vector3(Lane + Mathf.Sign(Lane) * drift,0,z);
                }
                float side = Mathf.Sign(beyond);
                float t = Mathf.Abs(beyond);
                float arc = Radius * Mathf.PI / 2f;
                float across = Mathf.Clamp(t - arc, 0, Alley);
                float angle = Mathf.Min((t - across) / Radius, Mathf.PI);
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                direction = new Vector3(-side * sin, 0, cos);
                return new Vector3(CornerX - across + Radius * cos, 0,
                    z + side * (Radius * sin - Mathf.Max(0, t - Alley - 2f * arc)));
            }
        }

        internal StreetCrowd(Transform street, Material material)
        {
            group = new GameObject("Pedestrians");
            group.transform.SetParent(street, false);
            Mesh Keep(Mesh mesh)
            {
                meshes.Add(mesh);
                return mesh;
            }
            Promenade.Scenery Shape() => new Promenade.Scenery(null);
            Mesh shadow = Keep(Shape().BuildShadow());
            Mesh thigh = Keep(Shape().BuildThigh()), shin = Keep(Shape().BuildShin());
            Mesh trainers = Keep(Shape().BuildShoe(0x563642));
            void Place(string name, float lane, float z, float speed, float scale,
                Mesh torso, Mesh shoe, Mesh sleeve)
            {
                var person = new GameObject(name);
                var root = person.transform;
                root.SetParent(group.transform, false);
                var capsule = person.AddComponent<CapsuleCollider>();
                capsule.height = 1.79f * scale;
                capsule.radius = speed < 0 ? .36f : .27f;
                capsule.center = Vector3.up * (capsule.height * .5f);
                var walker = new Walker
                {
                    Root = root, Lane = lane, Distance = z, Speed = speed, Rhythm = walkers.Count * 2.4f,
                    Rig = new PedestrianRig(root, material, scale, walkers.Count * .37f,
                        shadow, torso, thigh, shin, shoe, sleeve)
                };
                root.localPosition = walker.Sample(z, out var heading);
                root.localRotation = Quaternion.LookRotation(heading * Mathf.Sign(speed));
                walkers.Add(walker);
            }

            Place("Lada", LadaLane, 12.5f, -1.78f, 1, Keep(Shape().BuildFigure()),
                Keep(Shape().BuildShoe(0xd84836)), null);
            var colors = new[]
            {
                // Coat, skin, hair, accent
                (0x543e62, 0xe6a07a, 0x462239, 0xc17c50),
                (0x9b4542, 0xc88365, 0x392134, 0xd59051),
                (0xb5763c, 0xf3bf98, 0x733933, 0x723748),
                (0x47566f, 0xbe7656, 0x482842, 0x803744),
                (0x85516a, 0xe8a37b, 0x502e34, 0x533147),
                (0x52665e, 0xf0b58d, 0x9a5240, 0xdec493)
            };
            var coats = new Mesh[colors.Length];
            var sleeves = new Mesh[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var (coat, skin, hair, accent) = colors[i];
                coats[i] = Keep(Shape().BuildPasser(i, coat, skin, hair, accent));
                sleeves[i] = Keep(Shape().BuildSleeve(coat, skin));
            }

            // Stagger the two streams. The centre stays clear even with the shortest view distance.
            void Lane(float x, float speed, int first, params float[] distances)
            {
                for (int i = 0; i < distances.Length; ++i)
                {
                    int style = (first + i) % colors.Length;
                    float scale = .926f + ((walkers.Count * 3) % 8) * .019f;
                    Place("Passer " + walkers.Count, x, distances[i], speed, scale,
                        coats[style], trainers, sleeves[style]);
                }
            }
            Lane(-1.81f, 1.28f, 5, -14, -3, 6.5f, 14, 21, 24, 34, 43, 50);
            Lane(1.11f, 1.44f, 2, -22, -12, -.8f, 5.6f, 16, 18, 29, 37, 46, 56);
        }

        internal void Show(bool visible) => group.SetActive(visible);

        internal void FacePlayer(Vector3 playerPosition)
        {
            var towardPlayer = playerPosition - Companion.position;
            towardPlayer.y = 0;
            Companion.rotation = Quaternion.LookRotation(towardPlayer);
            walkers[0].Rig.StandStill();
        }

        public void Advance(float seconds, Vector3 playerPosition)
        {
            if (!group.activeSelf || seconds <= 0) return;
            var player = group.transform.InverseTransformPoint(playerPosition);
            player.y = 0;
            foreach (var walker in walkers)
            {
                float step = walker.Speed * seconds;
                if (step > 0)
                {
                    step *= 1f + .115f * Mathf.Sin(walker.Distance * .38f + walker.Rhythm);
                    // A queue forms behind a stopped pedestrian, including across the loop boundary.
                    foreach (var other in walkers)
                    {
                        if (other == walker || other.Lane != walker.Lane) continue;
                        float gap = Mathf.Repeat(other.Distance - walker.Distance, walker.Length);
                        step = Mathf.Min(step, Mathf.Max(0, gap - 1.05f));
                    }
                }
                float start = Start - walker.Extension;
                float next = start + Mathf.Repeat(walker.Distance + step - start, walker.Length);
                Vector3 point = walker.Sample(next, out var forward);
                float offset = 0;
                if (walker.Speed < 0 && next >= Start && next <= End)
                {
                    // Pass a waiting player on the free side without leaving the central corridor.
                    float dx = player.x - LadaLane;
                    float lateral = Mathf.Max(0, .75f - Mathf.Abs(dx)) * (dx > 0 ? -1 : 1);
                    float fade = Mathf.InverseLerp(3.3f, 1f, Mathf.Abs(point.z - player.z));
                    offset = Mathf.MoveTowards(walker.Offset, lateral * Mathf.SmoothStep(0,1,fade), seconds * 1.65f);
                    point.x += offset;
                }
                Vector3 old = walker.Root.localPosition;
                float clearance = walker.Speed < 0 ? .705f : .74f;
                float separation = (point - player).sqrMagnitude;
                if (separation < clearance * clearance && separation < (old - player).sqrMagnitude)
                {
                    // If the player cuts in front, finish the sidestep before advancing.
                    point = old + Vector3.right * (offset - walker.Offset);
                    if ((point - player).sqrMagnitude < (old - player).sqrMagnitude)
                    {
                        point = old;
                        offset = walker.Offset;
                    }
                    step = 0;
                    next = walker.Distance;
                }
                walker.Distance = next;
                walker.Offset = offset;
                walker.Root.localPosition = point;
                var travel = point - old;
                // The hidden return to the opposite alley is not a giant stride.
                bool recycled = travel.sqrMagnitude > 1f;
                if (recycled) travel = forward * step;
                if (travel.sqrMagnitude > .000001f)
                {
                    var heading = Quaternion.LookRotation(travel);
                    walker.Root.localRotation = recycled ? heading :
                        Quaternion.RotateTowards(walker.Root.localRotation, heading, 210f * seconds);
                }
                walker.Rig.Step(travel.magnitude, seconds);
            }
            Physics.SyncTransforms();
        }

        internal void Dispose()
        {
            foreach (Mesh mesh in meshes) Object.Destroy(mesh);
        }
    }
}
