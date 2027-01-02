using System;
using System.IO;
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
        // Manual comparison cases for F1–F3, separate from the street's memory.
        public enum Walk { Skipped, Daytime, Sunset }

        [SerializeField] private InkFile story;
        [SerializeField] private StyleSheet style;
        private BankMemory initialMemory;
        private const string CompanionId = StreetCrowd.CompanionId;
        private InkSession session;
        private DialogueSlot slot;
        private string focusedAction;
        private VisualElement root;
        private DialogueFrame shown;
        private int lastAction = -1;
        public string SunsetId => session?.Memory.ExperienceId;
        public bool ToldCompanion => session?.Memory.SourceFor(CompanionId) != null;

        private void Start()
        {
            var panel = GetComponent<UIDocument>().rootVisualElement;
            panel.styleSheets.Add(style);
            root = new VisualElement { name = "dialogue" };
            panel.Add(root);
            root.AddToClassList("screen");
            slot = new DialogueSlot(Path.Combine(Application.persistentDataPath, "Sample", "FirstEncounter"),
                story.storyJson, CompanionId);
        }

        internal void SetPreview(BankMemory memory)
        {
            bool visible = memory != null;
            // BankWalk replaces the immutable snapshot only when the facts change.
            // Resume an unchanged walk, but never let a preset or a load override a new visit.
            if (visible && initialMemory != memory)
            {
                initialMemory = memory;
                Restart();
            }
            enabled = visible;
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) root.Q<Button>(focusedAction)?.Focus();
        }

        public void SetSuspended(bool suspended)
        {
            enabled = !suspended;
            root.SetEnabled(!suspended);
            if (!suspended) root.Q<Button>(focusedAction)?.Focus();
        }

        private void Restart()
        {
            session = new InkSession(story.storyJson, initialMemory, CompanionId);
            Render();
        }

        public void UseTemporarySlot(Guid run)
        {
            slot = new DialogueSlot(Path.Combine(Application.temporaryCachePath, "BerdatesTests", run.ToString("N")),
                story.storyJson, CompanionId);
        }

        public bool SaveDialogue()
        {
            try
            {
                slot.Write(session, focusedAction);
                Notify("Діалог збережено");
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is InvalidDataException)
            {
                Debug.LogWarning("Dialogue save failed. " + error.Message, this);
                Notify("Не вдалося зберегти діалог. Спробуй ще раз.");
                return false;
            }
        }

        public bool LoadDialogue(bool backup = false)
        {
            InkSession loaded;
            string focus;
            try
            {
                loaded = slot.Load(out focus, backup);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is InvalidDataException)
            {
                bool missing = error is FileNotFoundException || error is DirectoryNotFoundException;
                if (!missing) Debug.LogWarning("Dialogue load failed. " + error.Message, this);
                Notify(!backup && slot.HasBackup ? "Не вдалося відкрити слот. F8 — резервна копія." :
                    missing ? "Збереження не знайдено" : "Не вдалося відновити розмову.");
                return false;
            }

            session = loaded;
            initialMemory = loaded.Memory.SawSunset
                ? BankMemory.ObservedSunset(loaded.Memory.ExperienceId)
                : loaded.Memory;
            Render(focus);
            Notify(backup ? "Відновлено резервну копію" : "Діалог відновлено");
            return true;
        }

        public void PreviewWalk(Walk preset)
        {
            if (shown.Replies.Count == 0) return;
            initialMemory = preset switch
            {
                Walk.Skipped => BankMemory.Skipped,
                Walk.Daytime => BankMemory.Daytime,
                Walk.Sunset => BankMemory.ObservedSunset("bank.sunset.day1"),
                _ => throw new ArgumentOutOfRangeException(nameof(preset))
            };
            Restart();
        }

        public void Render() => Render(null);

        private void Render(string focus)
        {
            var frame = session.Current;
            if (shown == frame) return;
            shown = frame;
            root.Clear();
            var header = new VisualElement();
            header.AddToClassList("header");
            root.Add(header);
            AddText(header, "BERDATES", "title");
            var controls = new VisualElement();
            controls.AddToClassList("slot-controls");
            header.Add(controls);
            AddSlotButton(controls, "save", "F5", "Зберегти", () => SaveDialogue());
            AddSlotButton(controls, "load", "F9", "Завантажити", () => LoadDialogue());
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

            var first = (string.IsNullOrEmpty(focus) ? null : card.Q<Button>(focus)) ?? card.Q<Button>();
            focusedAction = first.name;
            first.schedule.Execute(() => first.Focus());
        }

        private void Notify(string text)
        {
            root.Q("slot-status")?.RemoveFromHierarchy();
            var notice = new Label(text) { name = "slot-status", pickingMode = PickingMode.Ignore };
            root.Add(notice);
            notice.schedule.Execute(notice.RemoveFromHierarchy).StartingIn(3200);
        }

        private static void AddSlotButton(VisualElement parent, string name, string key, string text, Action action)
        {
            var button = new Button(action) { name = name, focusable = false };
            button.AddToClassList("slot-button");
            AddText(button, key, "key");
            AddText(button, text, "slot-label");
            parent.Add(button);
        }

        private static void AddText(VisualElement parent, string text, string type)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(type);
            parent.Add(label);
        }

        private void AddAction(VisualElement card, string id, string key, string text, Action action)
        {
            var button = new Button(action) { name = id };
            button.RegisterCallback<FocusInEvent>(_ => focusedAction = id);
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
            if (keyboard == null || keyboard.escapeKey.wasPressedThisFrame || keyboard.f4Key.wasPressedThisFrame) return;

            if (keyboard.f5Key.wasPressedThisFrame) SaveDialogue();
            else if (keyboard.f9Key.wasPressedThisFrame) LoadDialogue();
            else if (keyboard.f8Key.wasPressedThisFrame) LoadDialogue(true);
            else if (keyboard.f1Key.wasPressedThisFrame) PreviewWalk(Walk.Skipped);
            else if (keyboard.f2Key.wasPressedThisFrame) PreviewWalk(Walk.Daytime);
            else if (keyboard.f3Key.wasPressedThisFrame) PreviewWalk(Walk.Sunset);
            else if (shown.Replies.Count > 0 && keyboard.digit1Key.wasPressedThisFrame)
                Select(shown, shown.Replies[0].Id);
            else if (shown.Replies.Count > 1 && keyboard.digit2Key.wasPressedThisFrame)
                Select(shown, shown.Replies[1].Id);
        }
    }
}
