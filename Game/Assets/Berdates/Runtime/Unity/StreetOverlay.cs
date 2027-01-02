using System;
using Berdates.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Berdates.Unity
{
    // Both overlays share the street's UIDocument. Pause is always the top input layer.
    internal sealed class StreetOverlay
    {
        private readonly VisualElement prompt;
        private readonly VisualElement notice;
        private readonly Label contactName;
        private float noticeSeconds;
        private readonly VisualElement meeting;
        private readonly VisualElement pause;
        private readonly Button resume;
        private readonly Label speaker;
        private readonly Label time;
        public void SetTime(string value) => time.text = "НАБЕРЕЖНА    /    " + value;
        private readonly Label line;
        private readonly VisualElement actions;
        private readonly Action<DialogueFrame, string> step;

        public StreetOverlay(VisualElement root, VisualElement hud, StreetIntroduction introduction,
            Action<DialogueFrame, string> step, Action unpause)
        {
            this.step = step;
            prompt = Row(hud, "speak-prompt");
            Text(prompt, "E", "key");
            Text(prompt, "Заговорити", "prompt-text");
            prompt.style.display = DisplayStyle.None;

            notice = Row(root, "contact-notice");
            notice.style.display = DisplayStyle.None;
            var avatar = Row(notice, "contact-avatar");
            avatar.Add(new Image { name = "contact-portrait", image = introduction.Portrait,
                scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
            var details = Row(notice, "contact-details");
            contactName = Text(details, "", "contact-name");
            Text(details, "Додано до контактів", "contact-status");
            Row(Row(notice, "contact-badge"), "contact-check");

            meeting = Row(root, "greeting");
            meeting.AddToClassList("street-layer");
            meeting.Add(new Image { name = "intro-backdrop", image = introduction.Backdrop,
                scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore });
            meeting.Add(new Image { name = "intro-portrait", image = introduction.Portrait,
                scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
            var card = Row(meeting, "greeting-card");
            card.AddToClassList("card");
            var caption = Row(card, "greeting-caption");
            caption.AddToClassList("caption");
            speaker = Text(caption, "", "speaker");
            speaker.name = "intro-speaker";
            time = Text(caption, "", "eyebrow");
            line = Text(card, "", "greeting-line");
            line.name = "intro-line";
            actions = Row(card, "intro-actions");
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

        public void ShowContact(string name)
        {
            contactName.text = name;
            noticeSeconds = 4f;
            notice.style.opacity = 1f;
            notice.style.display = DisplayStyle.Flex;
        }

        public void UpdateNotice(bool walking, float seconds)
        {
            if (noticeSeconds <= 0) return;
            if (walking) noticeSeconds -= seconds;
            notice.style.display = walking && noticeSeconds > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            notice.style.opacity = Mathf.Clamp01(noticeSeconds / .35f);
        }

        public void ShowMeeting(bool active)
        {
            meeting.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Render(DialogueFrame frame)
        {
            speaker.text = frame.Speaker;
            line.text = frame.Text;
            actions.Clear();
            if (frame.Replies.Count == 0)
            {
                ActionButton(actions, frame.CanAdvance ? "intro-next" : "leave-meeting", "Enter",
                    frame.CanAdvance ? "Далі" : "Повернутися до прогулянки", () => step(frame, null));
                return;
            }
            for (int i = 0; i < frame.Replies.Count; i++)
            {
                var reply = frame.Replies[i];
                ActionButton(actions, reply.Id, (i + 1).ToString(), reply.Text, () => step(frame, reply.Id));
            }
        }

        public void ShowPause(bool active, bool inMeeting)
        {
            if (inMeeting) meeting.SetEnabled(!active);
            pause.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (active) resume.schedule.Execute(resume.Focus);
        }

        private static VisualElement Row(VisualElement parent, string name)
        {
            var element = new VisualElement { name = name };
            parent.Add(element);
            return element;
        }

        private static Label Text(VisualElement parent, string value, string style)
        {
            var label = new Label(value) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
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
