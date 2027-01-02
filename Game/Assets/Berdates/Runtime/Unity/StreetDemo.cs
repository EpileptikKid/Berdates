using System.Collections.Generic;
using Berdates.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Berdates.Unity
{
    // F4 previews the walk without committing dialogue choices to the street.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Encounter), typeof(UIDocument))]
    public sealed class StreetDemo : MonoBehaviour
    {
        [SerializeField] private Camera riverView;
        [SerializeField] private Promenade street;
        [SerializeField] private StreetIntroduction introduction;
        private readonly ContactBook contacts = new ContactBook();
        private readonly WorldClock clock = new WorldClock();
        private readonly BankWalk walk = new BankWalk();
        private const int Evening = 19 * 3600 + 30 * 60;
        private const int PreviewSunset = 20 * 3600 + 48 * 60;
        private static readonly int[] landmarks = { 14 * 3600, Evening, PreviewSunset, 23 * 3600 };
        private ContactChat chat;
        private IStorySession meeting;
        private Encounter dialogue;
        private Pose original;
        private float originalFov;
        private VisualElement hud;
        private Label bob, streetName, streetTime, pace;
        private StreetOverlay overlay;
        private PhoneView phone;
        private Quaternion companionHeading;
        private float previousTimeScale;
        private int lastTransition = -1;
        private bool ignoreDelta;
        private enum View { Street, Meeting, Preview, Phone }
        private View view;
        public bool Walking => view == View.Street && !Paused;
        public long WorldSeconds => clock.TotalSeconds;
        public int MinutesPerDay => clock.MinutesPerDay;
        public bool VisitedBank => walk.Memory.VisitedBank;
        public string SunsetId => walk.Memory.ExperienceId;
        public int SunsetCount => walk.SunsetCount;
        public bool InMeeting => view == View.Meeting;
        public bool PhoneOpen => view == View.Phone;
        public bool Paused { get; private set; }
        public bool CanAddress => TryTarget(out _);
        public bool ReadDevices { get; set; } = true;
        public FirstPersonWalk Walker { get; private set; }
        public StreetCrowd Crowd => street.Crowd;
        public Promenade.Place CurrentPlace => street.PlaceAt(Walker.Position);
        public IReadOnlyDictionary<string, string> Contacts => contacts.Entries;

        private void Start()
        {
            dialogue = GetComponent<Encounter>();
            original = new Pose(riverView.transform.position, riverView.transform.rotation);
            originalFov = riverView.fieldOfView;
            var player = new GameObject("Walker");
            player.transform.SetParent(transform, false);
            Walker = new FirstPersonWalk(player.transform, riverView.transform);
            var panel = GetComponent<UIDocument>().rootVisualElement;
            CreateHud(panel);
            phone = new PhoneView(panel, riverView, street.GetComponent<MeshRenderer>().sharedMaterial,
                introduction.Backdrop, introduction.Portrait, () => SetPhone(false));
            overlay = new StreetOverlay(panel, hud, introduction, StepMeeting, () => SetPaused(false));
            clock.AdvanceTo(Evening);
            RefreshTime();
            SetWalking(true);
        }

        public void AdvanceClock(double seconds)
        {
            if (!Walking) return;
            long before = WorldSeconds;
            clock.Advance(seconds);
            if (before != WorldSeconds) RefreshTime(before / 60 != WorldSeconds / 60);
        }

        public void TogglePace()
        {
            if (!Walking) return;
            clock.TogglePace();
            RefreshTime();
        }

        // Prototype shortcut. Visit the next lighting preset in chronological order.
        public void SkipToNextLight()
        {
            if (!Walking) return;
            walk.StopWatching();
            long midnight = WorldSeconds - clock.SecondOfDay;
            int next = System.Array.Find(landmarks, time => time > clock.SecondOfDay);
            clock.AdvanceTo(midnight + (next == 0 ? WorldClock.SecondsPerDay + landmarks[0] : next));
            RefreshTime();
        }

        private void RefreshTime(bool updateLabels = true)
        {
            street.SetTime(clock.SecondOfDay);
            if (!updateLabels) return;
            int minute = clock.SecondOfDay / 60;
            string time = $"{minute / 60:00}:{minute % 60:00}";
            streetTime.text = $"БЕРДИЧІВ    /    ДЕНЬ {clock.Day}    /    {time}";
            pace.text = $"F6   Доба {MinutesPerDay} хв      F7   Час доби";
            phone.SetTime(time);
            overlay.SetTime(time);
        }

        public void SetWalking(bool walking)
        {
            if (Paused || InMeeting || PhoneOpen) return;
            view = walking ? View.Street : View.Preview;
            street.SetTime(walking ? clock.SecondOfDay : PreviewSunset);
            dialogue.SetPreview(walking ? null : walk.Memory);
            hud.style.display = walking ? DisplayStyle.Flex : DisplayStyle.None;
            Crowd.Show(walking);
            riverView.fieldOfView = walking ? 65f : originalFov;
            if (walking) Walker.ApplyView();
            else riverView.transform.SetPositionAndRotation(original.position, original.rotation);
            Capture(walking);
        }

        private void OnDestroy() => phone?.Dispose();

        public void SetPhone(bool active)
        {
            if (Paused || lastTransition == Time.frameCount || (active ? !Walking : !PhoneOpen)) return;
            lastTransition = Time.frameCount;
            view = active ? View.Phone : View.Street;
            hud.style.display = active ? DisplayStyle.None : DisplayStyle.Flex;
            phone.Show(active, chat);
            Capture(!active);
        }

        private void Capture(bool value)
        {
            ignoreDelta = true;
            if (ReadDevices && !Application.isBatchMode)
            {
                Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !value;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && overlay != null && ReadDevices && !Application.isBatchMode)
                SetPaused(true);
        }

        private void OnEnable()
        {
            if (overlay == null) return;
            if (Paused) Time.timeScale = 0;
            Capture(Walking);
        }

        private void OnDisable()
        {
            if (Paused) Time.timeScale = previousTimeScale;
            if (overlay != null) Capture(false);
        }

        private bool TryTarget(out float viewportX)
        {
            viewportX = .5f;
            if (!Walking || Walker == null || Contacts.ContainsKey(StreetCrowd.CompanionId)) return false;
            var companion = street.Companion;
            if (!companion.gameObject.activeInHierarchy ||
                (companion.position - Walker.Position).sqrMagnitude > 3f * 3f) return false;
            var target = companion.position + Vector3.up * 1.45f;
            var point = riverView.WorldToViewportPoint(target);
            viewportX = point.x;
            return point.z > 0 && point.x > .04f && point.x < .96f && point.y > 0 && point.y < 1 &&
                Physics.Linecast(riverView.transform.position, target, out var hit) && hit.transform == companion;
        }

        private void LateUpdate()
        {
            if (Walking)
            {
                var place = CurrentPlace;
                ObserveBank(place);
                streetName.text = place switch
                {
                    Promenade.Place.Bank => "Біля води",
                    Promenade.Place.Lookout => "Лавка під вербою",
                    Promenade.Place.Meeting => "Під годинником",
                    _ => "Набережна"
                };
            }
            else walk.StopWatching();
            bool available = TryTarget(out float x);
            overlay.Hint(available, x);
            overlay.UpdateNotice(Walking, Time.deltaTime);
            phone.Tick(Time.deltaTime);
            if (PhoneOpen && ReadDevices) phone.FinishMouseInput(Mouse.current);
        }

        private void ObserveBank(Promenade.Place place)
        {
            bool atBank = place == Promenade.Place.Bank || place == Promenade.Place.Lookout;
            var eye = riverView.transform;
            var sun = street.SunDirection;
            float alignment = Vector3.Dot(eye.forward, sun);
            bool visible = false;
            if (atBank && street.IsSunset && alignment > 0)
            {
                const float distance = 35f;
                var target = eye.position + sun * distance;
                var point = riverView.WorldToViewportPoint(target);
                visible = point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1 &&
                    !Physics.Linecast(eye.position, target, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }

            var before = walk.Memory;
            walk.Observe(clock.Day, atBank, street.IsSunset, alignment, visible, Time.deltaTime);
            if (before != walk.Memory && (Application.isEditor || Debug.isDebugBuild))
                Debug.Log(SunsetId == null ? "BD-025: bank visited" : $"BD-025: observed {SunsetId}");
        }

        public bool StartConversation()
        {
            if (lastTransition == Time.frameCount || !CanAddress) return false;
            meeting = introduction.Begin(StreetCrowd.CompanionId, Promenade.LocationId);
            lastTransition = Time.frameCount;
            view = View.Meeting;
            var companion = street.Companion;
            companionHeading = companion.rotation;
            Crowd.FacePlayer(Walker.Position);
            riverView.transform.LookAt(companion.position + Vector3.up * 1.34f);
            hud.style.display = DisplayStyle.None;
            overlay.ShowMeeting(true);
            overlay.Render(meeting.Current);
            Capture(false);
            return true;
        }

        private void StepMeeting(DialogueFrame frame, string replyId)
        {
            if (!InMeeting || Paused || lastTransition == Time.frameCount || frame != meeting.Current)
                return;
            lastTransition = Time.frameCount;
            if (replyId == null && frame.Replies.Count == 0 && !frame.CanAdvance)
            {
                EndMeeting();
                return;
            }
            bool changed = replyId == null
                ? meeting.TryAdvance(frame.Revision)
                : meeting.TrySelect(frame.Revision, replyId);
            if (changed) overlay.Render(meeting.Current);
            else if (meeting.LastError != null) Debug.LogError(meeting.LastError);
        }

        private void EndMeeting()
        {
            bool added = contacts.TryAdd(StreetCrowd.CompanionId, introduction.ContactName);
            meeting = null;
            street.Companion.rotation = companionHeading;
            view = View.Street;
            overlay.ShowMeeting(false);
            hud.style.display = DisplayStyle.Flex;
            Walker.ApplyView();
            Capture(true);
            if (added)
            {
                chat = introduction.FirstChat(Contacts);
                overlay.ShowContact(chat.Name);
            }
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            lastTransition = Time.frameCount;
            if (paused) previousTimeScale = Time.timeScale;
            Time.timeScale = paused ? 0 : previousTimeScale;
            Paused = paused;
            if (view == View.Preview) dialogue.SetSuspended(paused);
            if (PhoneOpen) phone.Suspend(paused);
            hud.style.display = Walking ? DisplayStyle.Flex : DisplayStyle.None;
            overlay.ShowPause(paused, InMeeting);
            Capture(Walking);
        }

        private void Update()
        {
            if (!ReadDevices || lastTransition == Time.frameCount) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                SetPaused(!Paused);
                return;
            }
            if (Paused) return;
            if ((Walking || PhoneOpen) && keys != null && keys.pKey.wasPressedThisFrame)
            {
                SetPhone(!PhoneOpen);
                return;
            }
            if (PhoneOpen)
            {
                phone.Read(keys);
                return;
            }
            if (InMeeting)
            {
                if (keys == null) return;
                var frame = meeting.Current;
                if (frame.Replies.Count == 0)
                {
                    if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                        StepMeeting(frame, null);
                }
                else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)
                    StepMeeting(frame, frame.Replies[0].Id);
                else if (frame.Replies.Count > 1 && (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame))
                    StepMeeting(frame, frame.Replies[1].Id);
                return;
            }
            if (keys != null && keys.f4Key.wasPressedThisFrame)
            {
                SetWalking(!Walking);
                return;
            }
            if (!Walking) return;
            if (keys != null && keys.eKey.wasPressedThisFrame && StartConversation()) return;
            if (keys != null && keys.f6Key.wasPressedThisFrame) TogglePace();
            else if (keys != null && keys.f7Key.wasPressedThisFrame) SkipToNextLight();
            else AdvanceClock(Time.deltaTime);
            var pointer = Mouse.current;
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
            streetTime = new Label { name = "street-time" };
            heading.Add(streetTime);
            streetName = new Label("Набережна") { name = "street-name" };
            heading.Add(streetName);
            pace = new Label { name = "street-pace" };
            heading.Add(pace);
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
            Hint("P", "Телефон");
            bob = Hint("B", BobText());
            Hint("F4", "Діалог Т1");
            Hint("H", "Підказки");
            Hint("Esc", "Пауза");
        }
    }
}
