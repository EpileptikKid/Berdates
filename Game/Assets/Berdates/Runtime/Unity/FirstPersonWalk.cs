using UnityEngine;

namespace Berdates.Unity
{
    // The capsule owns the position. Pitch and step motion only affect the view.
    public sealed class FirstPersonWalk
    {
        public const float EyeHeight = 1.61f;
        public const float WalkSpeed = 2.1f;
        public const float RunSpeed = 4.8f;
        public static readonly Vector3 Spawn = new Vector3(-.4f, .03f, 1.6f);

        private readonly CharacterController body;
        private readonly Transform eye;
        private float yaw;
        private float pitch = 2f;
        private float phase;
        private float offset;

        public Vector3 Position => body.transform.position;
        public bool BobEnabled { get; set; } = true;

        public FirstPersonWalk(Transform player, Transform camera)
        {
            eye = camera;
            player.position = Spawn;
            body = player.gameObject.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.center = Vector3.up * .9f;
            body.radius = .32f;
            body.stepOffset = .1f;
            body.skinWidth = .025f;
            body.minMoveDistance = 0;
            ApplyView();
        }

        public void Move(Vector2 input, Vector2 lookDegrees, bool running, float seconds)
        {
            yaw = Mathf.Repeat(yaw + lookDegrees.x, 360f);
            pitch = Mathf.Clamp(pitch - lookDegrees.y, -80f, 80f);
            float dt = Mathf.Clamp(seconds, 0, .1f);
            Vector2 stick = Vector2.ClampMagnitude(input, 1f);
            Vector3 heading = Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y);
            Vector3 before = Position;
            body.Move((heading * (running ? RunSpeed : WalkSpeed) + Vector3.down * 2f) * dt);

            Vector3 step = Position - before;
            step.y = 0;
            float distance = step.magnitude;
            phase = Mathf.Repeat(phase + distance * (running ? 6.1f : 8f), Mathf.PI * 2);
            float target = distance > .0001f ? Mathf.Sin(phase) * (running ? .032f : .019f) : 0;
            offset = BobEnabled ? Mathf.MoveTowards(offset, target, dt * .8f) : 0;
            ApplyView();
        }

        public void ApplyView()
        {
            eye.SetPositionAndRotation(Position + Vector3.up * (EyeHeight + offset),
                Quaternion.Euler(pitch, yaw, 0));
        }
    }
}
