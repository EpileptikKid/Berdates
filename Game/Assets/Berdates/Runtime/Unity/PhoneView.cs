using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Berdates.Unity
{
    // Trial screen for FE-02. A private journal prompt exercises reading and answering
    // before there are contacts. It does not write to the story or contact book.
    internal sealed class PhoneView
    {
        private readonly PhoneModel model;
        private readonly VisualElement layer, glass, replies, answer;
        private readonly ScrollView thread;
        private readonly Label saved;
        private readonly Button font, first, edit;
        private Button pressed;
        private VisualElement focus;
        private bool large, suspended, open, answered;
        private Vector2 panelSize;
        private float rise;
        private int lastAction = -1;

        private const string Window = "Тепле світло вікон";
        private const string Sky = "Небо над мостом";
        private const string Prompt =
            "Якби від цього вечора можна було залишити тільки один кадр, що було б на ньому?\n\n" +
            "Я думала, що запам’ятаю Бердичів за вежами. А тепер заплющую очі й бачу, як у будинку навпроти вмикають світло. Спочатку на кухні, потім у коридорі.\n\n" +
            "Хтось ставить на плиту чайник. У шибці відбивається рожеве небо, і на мить пішохідний міст простягається через усю кухню.";

        public PhoneView(VisualElement root, Camera camera, Material material, Texture2D panorama,
            StyleSheet style, Action close)
        {
            model = new PhoneModel(camera, material);
            layer = Row(root, "phone-layer");
            layer.styleSheets.Add(style);
            glass = Row(layer, "phone-screen");
            glass.style.width = PhoneModel.Width;
            glass.style.height = PhoneModel.Height;

            var status = Row(glass, "phone-status");
            Text(status, "20:48", "phone-time");
            Row(status, "phone-island");
            var icons = Row(status, "phone-icons");
            for (int i = 0; i < 4; i++)
            {
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("signal-bar");
                bar.style.height = 4 + i * 2.5f;
                icons.Add(bar);
            }
            Row(Row(icons, "battery"), "charge");
            Row(icons, "terminal");

            var header = Row(glass, "phone-header");
            Control(header, "phone-close", "‹", close);
            Text(header, "Щоденник", "phone-title");
            font = Control(header, "phone-font", "Aa", ToggleFont);

            thread = new ScrollView(ScrollViewMode.Vertical) { name = "phone-thread" };
            thread.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            thread.verticalScrollerVisibility = ScrollerVisibility.Auto;
            glass.Add(thread);
            var card = Row(thread, "journal-page");
            card.Add(new Image { name = "journal-photo", image = panorama,
                scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore });
            Text(card, "НАБЕРЕЖНА   /   СЬОГОДНІ", "journal-date");
            Text(card, Prompt, "journal-message");

            replies = Row(glass, "phone-replies");
            first = Control(replies, "phone-window", "1    " + Window, () => Choose(Window));
            Control(replies, "phone-sky", "2    " + Sky, () => Choose(Sky));
            answer = Row(glass, "phone-answer");
            saved = Text(answer, "", "journal-saved");
            edit = Control(answer, "phone-edit", "1    Змінити відповідь", Edit);
            answer.style.display = DisplayStyle.None;
            Row(glass, "phone-home");
            var help = Row(layer, "phone-help");
            Hint(help, "P", "Сховати");
            Hint(help, "T", "Шрифт");
            Hint(help, "↑ ↓", "Читати");
            layer.style.display = DisplayStyle.None;
            layer.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                if (evt.direction == NavigationMoveEvent.Direction.Up || evt.direction == NavigationMoveEvent.Direction.Down)
                    evt.StopPropagation();
            }, TrickleDown.TrickleDown);
        }

        public void Show(bool active)
        {
            pressed = null;
            if (!active) RememberFocus();
            open = active;
            model.Show(active);
            layer.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (!active) return;
            rise = 0;
            Tick(0);
            RestoreFocus();
        }

        public void Suspend(bool value)
        {
            pressed = null;
            if (value) RememberFocus();
            suspended = value;
            layer.SetEnabled(!value);
            if (!value) RestoreFocus();
        }

        private void RememberFocus()
        {
            if (layer.focusController?.focusedElement is VisualElement current && glass.Contains(current))
                focus = current;
        }

        private void RestoreFocus()
        {
            layer.schedule.Execute(() =>
            {
                if (open && !suspended) (focus ?? font).Focus();
            });
        }

        public void Tick(float seconds)
        {
            if (!open || suspended) return;
            var panel = layer.parent.contentRect;
            if (!(panel.height > 0 && panel.width > 0)) return;
            if (rise >= 1 && panel.size == panelSize) return;
            panelSize = panel.size;
            rise = Mathf.Min(1, rise + seconds * 4.5f);
            float scale = Mathf.Min(panel.height / 720, panel.width / 425);
            float t = (1 - rise) * (1 - rise);
            float lift = 730 * t;
            float angle = 1.5f - 14 * t;
            // Glass stays parallel to the camera. Project its centre, roll and size into the same panel.
            model.Pose(lift, angle, scale / panel.height);
            glass.style.left = (panel.width - PhoneModel.Width) * .5f;
            glass.style.top = (panel.height - PhoneModel.Height) * .5f + lift * scale;
            glass.style.scale = new Scale(new Vector3(scale, scale, 1));
            glass.style.rotate = new Rotate(Angle.Degrees(-angle));
        }

        public void Read(Keyboard keys)
        {
            if (keys == null || !open || suspended) return;
            if (keys.tKey.wasPressedThisFrame) ToggleFont();
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)
            {
                if (answered) Edit();
                else Choose(Window);
            }
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)
                Choose(Sky);
            else if (keys.homeKey.wasPressedThisFrame) thread.verticalScroller.value = 0;
            else if (keys.endKey.wasPressedThisFrame) thread.verticalScroller.value = thread.verticalScroller.highValue;
            else
            {
                float page = thread.contentViewport.layout.height * .85f;
                float distance = keys.pageDownKey.wasPressedThisFrame ? page : keys.pageUpKey.wasPressedThisFrame ? -page :
                    ((keys.downArrowKey.isPressed ? 1 : 0) - (keys.upArrowKey.isPressed ? 1 : 0)) * 340 * Time.deltaTime;
                if (distance != 0) thread.verticalScroller.value += distance;
            }
        }

        // The editor can deliver mouse state to Input System without a UI Toolkit click.
        // Give native buttons the first chance. An accepted action clears the pending press.
        public void FinishMouseInput(Mouse mouse)
        {
            if (!open || suspended || mouse == null || lastAction == Time.frameCount) return;
            var left = mouse.leftButton;
            if (!left.wasPressedThisFrame && !left.wasReleasedThisFrame) return;
            var position = mouse.position.ReadValue();
            position.y = Screen.height - position.y;
            var panel = layer.panel;
            var point = RuntimePanelUtils.ScreenToPanel(panel, position);
            var hit = panel.Pick(point) as Button;
            if (left.wasPressedThisFrame)
                pressed = hit != null && glass.Contains(hit) && hit.enabledInHierarchy ? hit : null;
            if (!left.wasReleasedThisFrame) return;
            var target = pressed;
            pressed = null;
            if (target == null || target != hit || !target.enabledInHierarchy) return;
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = target;
            target.SendEvent(submit);
        }

        private bool Accept()
        {
            if (!open || suspended || lastAction == Time.frameCount) return false;
            pressed = null;
            lastAction = Time.frameCount;
            return true;
        }

        private void ToggleFont()
        {
            if (!Accept()) return;
            large = !large;
            glass.EnableInClassList("large-print", large);
            font.Focus();
        }

        private void Choose(string text)
        {
            if (answered || !Accept()) return;
            answered = true;
            saved.text = text;
            replies.style.display = DisplayStyle.None;
            answer.style.display = DisplayStyle.Flex;
            focus = edit;
            RestoreFocus();
        }

        private void Edit()
        {
            if (!answered || !Accept()) return;
            answered = false;
            answer.style.display = DisplayStyle.None;
            replies.style.display = DisplayStyle.Flex;
            focus = first;
            RestoreFocus();
        }

        public void Dispose() => model.Dispose();

        private static VisualElement Row(VisualElement parent, string name)
        {
            var row = new VisualElement { name = name };
            parent.Add(row);
            return row;
        }

        private static Label Text(VisualElement parent, string value, string style)
        {
            var text = new Label(value) { pickingMode = PickingMode.Ignore };
            text.AddToClassList(style);
            parent.Add(text);
            return text;
        }

        private static void Hint(VisualElement parent, string key, string value)
        {
            Text(parent, key, "phone-shortcut");
            Text(parent, value, "phone-hint");
        }

        private static Button Control(VisualElement parent, string name, string text, Action click)
        {
            var button = new Button(click) { name = name };
            Text(button, text, "phone-label");
            parent.Add(button);
            return button;
        }
    }
}
