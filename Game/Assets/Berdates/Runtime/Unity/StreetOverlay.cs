using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Berdates.Unity
{
    // Both overlays share the street's UIDocument. Pause is always the top input layer.
    internal sealed class StreetOverlay
    {
        private readonly VisualElement prompt;
        private readonly VisualElement meeting;
        private readonly VisualElement pause;
        private readonly Button resume;
        private readonly Button leave;

        public StreetOverlay(VisualElement root, VisualElement hud, Action closeMeeting, Action unpause)
        {
            prompt = Row(hud, "speak-prompt");
            Text(prompt, "E", "key");
            Text(prompt, "Заговорити", "prompt-text");
            prompt.style.display = DisplayStyle.None;

            // Temporary first line until the authored introduction is connected.
            meeting = Row(root, "greeting");
            meeting.AddToClassList("street-layer");
            var card = Row(meeting, "greeting-card");
            card.AddToClassList("card");
            var caption = Row(card, "greeting-caption");
            caption.AddToClassList("caption");
            Text(caption, "Ярина", "speaker");
            Text(caption, "ЗНАЙОМСТВО", "eyebrow");
            Text(card, "Привіт! Маєш хвилинку?", "greeting-line");
            leave = ActionButton(card, "leave-meeting", "Enter", "Повернутися до прогулянки", closeMeeting);
            meeting.style.display = DisplayStyle.None;

            pause = Row(root, "pause");
            pause.AddToClassList("street-layer");
            var menu = Row(pause, "pause-menu");
            menu.AddToClassList("card");
            Text(menu, "БЕРДИЧІВ    /    НАБЕРЕЖНА", "eyebrow");
            Text(menu, "Пауза", "pause-title");
            resume = ActionButton(menu, "resume-game", "Esc", "Продовжити", unpause);
            ActionButton(menu, "quit-game", "", "Вийти з гри", () => Application.Quit());
            pause.style.display = DisplayStyle.None;
        }

        public void Hint(bool available, float viewportX)
        {
            prompt.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
            if (available)
                prompt.style.left = Length.Percent(100 * Mathf.Clamp(viewportX, .22f, .78f));
        }

        public void ShowMeeting(bool active)
        {
            meeting.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (active) leave.schedule.Execute(leave.Focus);
        }

        public void ShowPause(bool active, bool inMeeting)
        {
            if (inMeeting) meeting.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
            pause.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (active) resume.schedule.Execute(resume.Focus);
            else if (inMeeting) leave.schedule.Execute(leave.Focus);
        }

        private static VisualElement Row(VisualElement parent, string name)
        {
            var element = new VisualElement { name = name };
            parent.Add(element);
            return element;
        }

        private static void Text(VisualElement parent, string value, string style)
        {
            var label = new Label(value) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
        }

        private static Button ActionButton(VisualElement parent, string id, string key, string text, Action click)
        {
            var button = new Button(click) { name = id };
            button.AddToClassList("overlay-action");
            if (key.Length > 0) Text(button, key, "key");
            Text(button, text, "reply");
            parent.Add(button);
            return button;
        }
    }
}
