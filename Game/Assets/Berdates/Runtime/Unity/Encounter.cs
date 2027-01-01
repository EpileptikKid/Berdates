using System;
using Berdates.Adapters;
using Berdates.Core;
using Ink.UnityIntegration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Berdates.Unity
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class Encounter : MonoBehaviour
    {
        // Temporary inputs for the Sample until the walk provides real observations.
        public enum Walk { Skipped, Daytime, Sunset }

        [SerializeField] private InkFile story;
        [SerializeField] private StyleSheet style;
        private Walk walk = Walk.Sunset;
        private IStorySession session;
        private VisualElement root;
        private DialogueFrame shown;
        private int lastAction = -1;

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(style);
            root.AddToClassList("screen");
            Restart();
        }

        private void Restart()
        {
            var memory = walk switch
            {
                Walk.Skipped => BankMemory.Skipped,
                Walk.Daytime => BankMemory.Daytime,
                Walk.Sunset => BankMemory.ObservedSunset("bank.sunset.day1"),
                _ => throw new ArgumentOutOfRangeException()
            };
            session = new InkSession(story.storyJson, memory, "lada");
            Render();
        }

        public void PreviewWalk(Walk preset)
        {
            if (shown.Replies.Count == 0 || walk == preset) return;
            walk = preset;
            Restart();
        }

        public void Render()
        {
            var frame = session.Current;
            if (shown == frame) return;
            shown = frame;
            root.Clear();
            var header = new VisualElement();
            header.AddToClassList("header");
            root.Add(header);
            AddText(header, "BERDATES", "title");
            AddText(header, frame.IsMessage ? "БЕРДИЧІВ    /    21:36" : "НАБЕРЕЖНА    /    20:48", "location");

            var card = new VisualElement { name = frame.LineId };
            card.AddToClassList("card");
            root.Add(card);
            var caption = new VisualElement();
            caption.AddToClassList("caption");
            card.Add(caption);
            AddText(caption, frame.Speaker, "speaker");
            AddText(caption, frame.IsMessage ? "ПОВІДОМЛЕННЯ  •  ПІСЛЯ ЗУСТРІЧІ" : "ПЕРША ЗУСТРІЧ", "eyebrow");
            AddText(card, frame.Text, "line");

            if (frame.Replies.Count > 0)
            {
                for (int i = 0; i < frame.Replies.Count; ++i)
                {
                    var reply = frame.Replies[i];
                    AddAction(card, reply.Id, (i + 1).ToString(), reply.Text, () => Select(frame, reply.Id));
                }
            }
            else if (frame.CanAdvance)
                AddAction(card, "next", "↵", "Прочитати повідомлення", () => Select(frame, null));
            else
                AddAction(card, "restart", "↵", "Повторити зустріч", () => Select(frame, null));

            var first = card.Q<Button>();
            first.schedule.Execute(() => first.Focus());
        }

        private static void AddText(VisualElement parent, string text, string type)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(type);
            parent.Add(label);
        }

        private static void AddAction(VisualElement card, string id, string key, string text, Action action)
        {
            var button = new Button(action) { name = id };
            button.AddToClassList("answer");
            AddText(button, key, "key");
            AddText(button, text, "reply");
            card.Add(button);
        }

        private void Select(DialogueFrame frame, string choiceId)
        {
            if (frame != session.Current || lastAction == Time.frameCount) return;
            lastAction = Time.frameCount;
            if (choiceId == null && !frame.CanAdvance && frame.Replies.Count == 0)
            {
                Restart();
                return;
            }

            bool accepted = choiceId != null
                ? session.TrySelect(frame.Revision, choiceId)
                : session.TryAdvance(frame.Revision);
            if (accepted)
                Render();
            else if (session.LastError != null)
                Debug.LogWarning("Dialogue step cancelled. " + session.LastError, this);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Application.Quit();

            if (keyboard.f1Key.wasPressedThisFrame) PreviewWalk(Walk.Skipped);
            else if (keyboard.f2Key.wasPressedThisFrame) PreviewWalk(Walk.Daytime);
            else if (keyboard.f3Key.wasPressedThisFrame) PreviewWalk(Walk.Sunset);
            else if (shown.Replies.Count > 0 && keyboard.digit1Key.wasPressedThisFrame)
                Select(shown, shown.Replies[0].Id);
            else if (shown.Replies.Count > 1 && keyboard.digit2Key.wasPressedThisFrame)
                Select(shown, shown.Replies[1].Id);
        }
    }
}
