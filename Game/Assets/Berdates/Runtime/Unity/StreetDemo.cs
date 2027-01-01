using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Berdates.Unity
{
    // The street and the T1 dialogue are independent test views until the meeting is connected.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Encounter), typeof(UIDocument))]
    public sealed class StreetDemo : MonoBehaviour
    {
        [SerializeField] private Camera riverView;
        [SerializeField] private Promenade street;
        private Encounter dialogue;
        private Pose original;
        private float originalFov;
        private VisualElement hud;
        private Label bob;
        private Label mouse;
        private bool captured;
        private bool ignoreDelta;
        public bool Walking { get; private set; }
        public bool ReadDevices { get; set; } = true;
        public FirstPersonWalk Walker { get; private set; }
        public StreetCrowd Crowd => street.Crowd;

        private void Start()
        {
            dialogue = GetComponent<Encounter>();
            original = new Pose(riverView.transform.position, riverView.transform.rotation);
            originalFov = riverView.fieldOfView;
            var player = new GameObject("Walker");
            player.transform.SetParent(transform, false);
            Walker = new FirstPersonWalk(player.transform, riverView.transform);
            CreateHud(GetComponent<UIDocument>().rootVisualElement);
            SetWalking(true);
        }

        public void SetWalking(bool walking)
        {
            Walking = walking;
            dialogue.SetVisible(!walking);
            hud.style.display = walking ? DisplayStyle.Flex : DisplayStyle.None;
            Crowd.Show(walking);
            riverView.fieldOfView = walking ? 65f : originalFov;
            if (walking) Walker.ApplyView();
            else riverView.transform.SetPositionAndRotation(original.position, original.rotation);
            Capture(walking);
        }

        private void Capture(bool value)
        {
            captured = value;
            ignoreDelta = true;
            if (ReadDevices && !Application.isBatchMode)
            {
                Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !value;
            }
            if (!value) hud.visible = true;
            mouse.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Walking && captured) Capture(false);
        }

        private void OnDisable()
        {
            if (captured) Capture(false);
        }

        private void Update()
        {
            if (!ReadDevices) return;
            var keys = Keyboard.current;
            if (keys != null && keys.f4Key.wasPressedThisFrame)
            {
                SetWalking(!Walking);
                return;
            }
            if (!Walking) return;
            var pointer = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                if (captured) Capture(false);
                else Application.Quit();
                return;
            }
            if (!captured)
            {
                if (pointer != null && pointer.leftButton.wasPressedThisFrame) Capture(true);
                return;
            }
            if (keys != null && keys.bKey.wasPressedThisFrame)
            {
                Walker.BobEnabled = !Walker.BobEnabled;
                bob.text = BobText();
            }
            if (keys != null && keys.hKey.wasPressedThisFrame) hud.visible = !hud.visible;
            var move = keys == null ? Vector2.zero : new Vector2(
                keys.dKey.ReadValue() - keys.aKey.ReadValue(), keys.wKey.ReadValue() - keys.sKey.ReadValue());
            Vector2 look = pointer == null || ignoreDelta ? Vector2.zero : pointer.delta.ReadValue() * .105f;
            ignoreDelta = false;
            Walker.Move(move, look, keys != null && keys.shiftKey.isPressed, Time.deltaTime);
            Crowd.Advance(Mathf.Min(Time.deltaTime, .1f), Walker.Position);
        }

        private string BobText() => Walker.BobEnabled ? "Хитання увімк." : "Хитання вимк.";

        private void CreateHud(VisualElement panel)
        {
            hud = new VisualElement { name = "street", pickingMode = PickingMode.Ignore };
            panel.Add(hud);
            var heading = new VisualElement { name = "street-title" };
            hud.Add(heading);
            heading.Add(new Label("БЕРДИЧІВ    /    20:48"));
            heading.Add(new Label("Набережна") { name = "street-name" });
            mouse = new Label("Клацни, щоб продовжити     ·     Esc  Вийти") { name = "mouse-unlocked" };
            hud.Add(mouse);
            var controls = new VisualElement { name = "walk-controls" };
            hud.Add(controls);
            Label Hint(string key, string text)
            {
                var shortcut = new Label(key);
                shortcut.AddToClassList("hotkey");
                controls.Add(shortcut);
                var action = new Label(text);
                controls.Add(action);
                return action;
            }
            Hint("WASD", "Рух");
            Hint("Миша", "Огляд");
            Hint("Shift", "Біг");
            bob = Hint("B", BobText());
            Hint("F4", "Діалог Т1");
            Hint("H", "Підказки");
        }
    }
}
