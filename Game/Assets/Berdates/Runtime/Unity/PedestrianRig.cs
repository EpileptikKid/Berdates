using UnityEngine;

namespace Berdates.Unity
{
    // The public sample uses small rigid meshes. All walkers share the same leg geometry.
    internal sealed class PedestrianRig
    {
        private readonly Transform torso;
        private readonly Leg left;
        private readonly Leg right;
        private readonly float scale;
        private readonly float stride;
        private float phase;
        private float weight = 1;

        private sealed class Leg
        {
            public Transform Hip, Knee, Ankle, Shoulder;

            public void Pose(float phase, float weight, float stride, float hipHeight)
            {
                // During stance the planted shoe travels back by the distance the root advances.
                float t = Mathf.Repeat(phase, 1f);
                float swing = Mathf.Clamp01(2f * t - 1f);
                float forward = t < .5f ? 2f * t : 1f - Mathf.SmoothStep(0, 1, swing);
                float z = (forward - .5f) * stride * .5f * weight;
                float y = hipHeight - .105f - .12f * Mathf.Sin(swing * Mathf.PI) * weight;
                float bend = Mathf.Acos(Mathf.Clamp01(Mathf.Sqrt(y*y + z*z) / .84f)) * Mathf.Rad2Deg;
                float thigh = Mathf.Atan2(-z, y) * Mathf.Rad2Deg + bend;
                Hip.localRotation = Quaternion.Euler(thigh, 0, 0);
                Knee.localRotation = Quaternion.Euler(-2f * bend, 0, 0);
                Ankle.localRotation = Quaternion.Euler(2f * bend - thigh, 0, 0);
                if (Shoulder != null) Shoulder.localRotation = Quaternion.Euler(z * 55f, 0, 0);
            }
        }

        public PedestrianRig(Transform root, Material material, float scale, float phase,
            Mesh torsoMesh, Mesh thigh, Mesh shin, Mesh shoe, Mesh sleeve)
        {
            this.scale = scale;
            this.phase = phase;
            stride = sleeve == null ? 1.47f : 1.31f;
            Transform Part(Transform parent, Mesh mesh, float x, float y)
            {
                var piece = new GameObject(mesh.name);
                piece.transform.SetParent(parent, false);
                piece.transform.localPosition = new Vector3(x,y,0);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial = material;
                return piece.transform;
            }
            // The model faces -Z. Keep the root's forward vector aligned with the route.
            var model = new GameObject("Body").transform;
            model.SetParent(root, false);
            model.localRotation = Quaternion.Euler(0,180,0);
            model.localScale = Vector3.one * scale;
            torso = Part(model, torsoMesh, 0, 0);
            Leg MakeLeg(int side)
            {
                var hip = Part(model, thigh, side*.104f, .888f);
                var knee = Part(hip, shin, 0, -.42f);
                return new Leg
                {
                    Hip = hip, Knee = knee, Ankle = Part(knee, shoe, 0, -.42f),
                    Shoulder = sleeve == null ? null : Part(torso, sleeve, side*.248f, 1.26f)
                };
            }
            left = MakeLeg(-1);
            right = MakeLeg(1);
            Step(0,0);
        }

        public void StandStill()
        {
            weight = 0;
            Step(0, 0);
        }

        public void Step(float distance, float seconds)
        {
            phase = Mathf.Repeat(phase + distance / (stride * scale), 1f);
            weight = Mathf.MoveTowards(weight, distance > 0 ? 1 : 0, seconds * 5f);
            float angle = phase * Mathf.PI * 2f;
            float bounce = -.027f * Mathf.Cos(2f * angle) * weight;
            float hipHeight = .888f + bounce;
            torso.localPosition = new Vector3(.016f * Mathf.Sin(angle) * weight, bounce, 0);
            torso.localRotation = Quaternion.Euler(0, Mathf.Cos(angle) * 6f * weight, 0);
            left.Hip.localPosition = new Vector3(-.104f, hipHeight, 0);
            right.Hip.localPosition = new Vector3(.104f, hipHeight, 0);
            left.Pose(phase, weight, stride, hipHeight);
            right.Pose(phase + .5f, weight, stride, hipHeight);
        }
    }
}
