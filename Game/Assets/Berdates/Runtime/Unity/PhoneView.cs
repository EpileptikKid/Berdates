using System;
using Berdates.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Berdates.Unity
{
    // The journal is available immediately. The first introduction unlocks the inbox.
    internal sealed class PhoneView
    {
        private enum Page { Journal, Contacts, Chat }
        private Page page;
        private readonly PhoneModel model;
        private readonly VisualElement layer, glass, journal, replies, answer, contacts, backHint;
        private readonly ScrollView thread;
        private readonly ScrollView chat;
        private readonly Label saved, title, sender, greeting, tip, actionKeys, actionHint;
        private readonly Label time;
        public void SetTime(string value) => time.text = value;
        private readonly Button font, first, edit, contact, diary, back;
        private readonly Action close;
        private bool hasContact;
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
            Texture2D portrait, Action close)
        {
            this.close = close;
            model = new PhoneModel(camera, material);
            layer = Row(root, "phone-layer");
            glass = Row(layer, "phone-screen");
            glass.style.width = PhoneModel.Width;
            glass.style.height = PhoneModel.Height;

            var status = Row(glass, "phone-status");
            time = Text(status, "", "phone-time");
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
            back = Control(header, "phone-close", "‹", Back);
            title = Text(header, "Щоденник", "phone-title");
            font = Control(header, "phone-font", "Aa", ToggleFont);

            contacts = Row(glass, "phone-contacts");
            contacts.style.display = DisplayStyle.None;
            Text(contacts, "ПОВІДОМЛЕННЯ", "phone-section");
            contact = new Button(() => Navigate(Page.Chat)) { name = "phone-contact" };
            contacts.Add(contact);
            var avatar = Row(contact, "phone-avatar");
            avatar.pickingMode = PickingMode.Ignore;
            avatar.Add(new Image { image = portrait, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
            sender = Text(contact, "", "phone-contact-name");
            Text(contact, "1", "phone-number");

            Text(contacts, "ОСОБИСТЕ", "phone-section");
            diary = new Button(() => Navigate(Page.Journal)) { name = "phone-diary" };
            contacts.Add(diary);
            diary.Add(Photo(panorama, "diary-cover"));
            var caption = Row(diary, "diary-caption");
            caption.pickingMode = PickingMode.Ignore;
            Text(caption, "Щоденник", "phone-contact-name");
            Text(caption, "2", "phone-number");

            chat = Scroll(glass, "phone-chat");
            chat.style.display = DisplayStyle.None;
            var messages = Row(chat, "chat-messages");
            Text(messages, "Сьогодні", "chat-day");
            greeting = Text(messages, "", "chat-greeting");
            var place = Row(messages, "chat-place");
            place.Add(Photo(panorama, "chat-photo"));
            Text(place, "Набережна", "chat-place-name");
            tip = Text(place, "", "chat-tip");

            journal = Row(glass, "phone-journal");
            thread = Scroll(journal, "phone-thread");
            var card = Row(thread, "journal-page");
            card.Add(Photo(panorama, "journal-photo"));
            Text(card, "НАБЕРЕЖНА   /   СЬОГОДНІ", "journal-date");
            Text(card, Prompt, "journal-message");

            replies = Row(journal, "phone-replies");
            first = Control(replies, "phone-window", "1    " + Window, () => Choose(Window));
            Control(replies, "phone-sky", "2    " + Sky, () => Choose(Sky));
            answer = Row(journal, "phone-answer");
            saved = Text(answer, "", "journal-saved");
            edit = Control(answer, "phone-edit", "1    Змінити відповідь", Edit);
            answer.style.display = DisplayStyle.None;
            Row(glass, "phone-home");
            var help = Row(layer, "phone-help");
            Hint(help, "P", "Сховати");
            Hint(help, "T", "Шрифт");
            actionKeys = Text(help, "↑ ↓", "phone-shortcut");
            actionHint = Text(help, "Читати", "phone-hint");
            backHint = Row(help, "phone-back-hint");
            Hint(backHint, "Backspace", "Назад");
            backHint.style.display = DisplayStyle.None;
            layer.style.display = DisplayStyle.None;
            layer.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                if (evt.direction == NavigationMoveEvent.Direction.Up || evt.direction == NavigationMoveEvent.Direction.Down)
                    evt.StopPropagation();
            }, TrickleDown.TrickleDown);
        }

        private static Image Photo(Texture2D panorama, string name) => new Image
        {
            name = name, image = panorama, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore
        };

        private static ScrollView Scroll(VisualElement parent, string name)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = name };
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            scroll.AddToClassList("phone-scroll");
            parent.Add(scroll);
            return scroll;
        }

        public void Show(bool active, ContactChat conversation)
        {
            pressed = null;
            if (!active) RememberFocus();
            open = active;
            model.Show(active);
            layer.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (!active) return;
            if (!hasContact && conversation != null)
            {
                hasContact = true;
                sender.text = conversation.Name;
                greeting.text = conversation.Greeting;
                tip.text = conversation.Tip;
                SelectPage(Page.Contacts, contact);
            }
            rise = 0;
            Tick(0);
            RestoreFocus();
        }

        private void Back()
        {
            if (!Accept()) return;
            if (hasContact && page != Page.Contacts) SelectPage(Page.Contacts, page == Page.Chat ? contact : diary);
            else close();
        }

        private void Navigate(Page next)
        {
            if (page == Page.Contacts && Accept()) SelectPage(next, back);
        }

        private void SelectPage(Page next, Button target)
        {
            page = next;
            contacts.style.display = page == Page.Contacts ? DisplayStyle.Flex : DisplayStyle.None;
            journal.style.display = page == Page.Journal ? DisplayStyle.Flex : DisplayStyle.None;
            chat.style.display = page == Page.Chat ? DisplayStyle.Flex : DisplayStyle.None;
            backHint.style.display = page == Page.Contacts ? DisplayStyle.None : DisplayStyle.Flex;
            actionKeys.text = page == Page.Contacts ? "1  2" : "↑ ↓";
            actionHint.text = page == Page.Contacts ? "Обрати" : "Читати";
            title.text = page == Page.Chat ? sender.text : page == Page.Contacts ? "Контакти" : "Щоденник";
            focus = target;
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
            else if (keys.backspaceKey.wasPressedThisFrame) Back();
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)
            {
                if (page == Page.Contacts) Navigate(Page.Chat);
                else if (page == Page.Journal)
                {
                    if (answered) Edit();
                    else Choose(Window);
                }
            }
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)
            {
                if (page == Page.Contacts) Navigate(Page.Journal);
                else if (page == Page.Journal) Choose(Sky);
            }
            else if (page != Page.Contacts)
            {
                var scroll = page == Page.Chat ? chat : thread;
                var bar = scroll.verticalScroller;
                if (keys.homeKey.wasPressedThisFrame) bar.value = 0;
                else if (keys.endKey.wasPressedThisFrame) bar.value = bar.highValue;
                float height = scroll.contentViewport.layout.height * .85f;
                float distance = keys.pageDownKey.wasPressedThisFrame ? height : keys.pageUpKey.wasPressedThisFrame ? -height :
                    ((keys.downArrowKey.isPressed ? 1 : 0) - (keys.upArrowKey.isPressed ? 1 : 0)) * 340 * Time.deltaTime;
                if (distance != 0) bar.value += distance;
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
            if (page != Page.Journal || answered || !Accept()) return;
            answered = true;
            saved.text = text;
            replies.style.display = DisplayStyle.None;
            answer.style.display = DisplayStyle.Flex;
            focus = edit;
            RestoreFocus();
        }

        private void Edit()
        {
            if (page != Page.Journal || !answered || !Accept()) return;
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
