using System.Collections;
using Berdates.Sample;
using Berdates.Unity;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Camera = UnityEngine.Camera;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Physics = UnityEngine.Physics;
using Time = UnityEngine.Time;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

namespace Berdates.Tests
{
    public sealed class ScreenTests
    {
        [UnityTest]
        public IEnumerator GreetingRequiresProximityViewAndClearSight()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            var walker = street.Walker;
            Assert.That(street.StartConversation(), Is.False, "Too far");
            for (int i = 0; i < 110; i++)
                walker.Move(Vector2.up, Vector2.zero, true, 1f / 60);
            Assert.That(street.CanAddress, Is.True);
            walker.Move(Vector2.zero, new Vector2(180,0), false, 1f / 60);
            Assert.That(street.StartConversation(), Is.False, "Behind the player");
            walker.Move(Vector2.zero, new Vector2(-180,0), false, 1f / 60);
            var other = street.Crowd.Person(1);
            var previous = other.position;
            other.position = (walker.Position + street.Crowd.Companion.position) * .5f;
            Physics.SyncTransforms();
            Assert.That(street.StartConversation(), Is.False, "Another pedestrian in the way");
            other.position = previous;
            Physics.SyncTransforms();
            Assert.That(street.CanAddress, Is.True);
        }

        [UnityTest]
        public IEnumerator DialogueLabelsUseStandardTextGeneration()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var document = UnityEngine.Object.FindAnyObjectByType<Encounter>().GetComponent<UIDocument>();
            var labels = document.rootVisualElement.Query<Label>().ToList();
            Assert.That(labels, Is.Not.Empty);
            foreach (var label in labels)
                Assert.That(label.resolvedStyle.unityTextGenerator, Is.EqualTo(UnityEngine.TextGeneratorType.Standard),
                    label.text);
        }

        [UnityTest]
        public IEnumerator StreetStopsAtLadaRailPlantersAndFacade()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            yield return SampleCheck.WalkStreet(street, null);
        }

        [UnityTest]
        public IEnumerator ClockDoesNotRequireBankAndWillowHasAReturnPath()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            yield return SampleCheck.CheckBankRoutes(street, null);
        }

        private static void WalkThroughCrowd(StreetDemo street, float x, float z)
        {
            var walker = street.Walker;
            const float dt = 1f/30;
            for (int tick = 0; tick < 600; ++tick)
            {
                var delta = new Vector2(x-walker.Position.x,z-walker.Position.z);
                if (delta.sqrMagnitude < .0001f) return;
                walker.Move(delta / (FirstPersonWalk.WalkSpeed*dt),Vector2.zero,false,dt);
                street.Crowd.Advance(dt,walker.Position);
            }
            Assert.Fail($"Could not reach {x}, {z} through the crowd from {walker.Position}");
        }

        internal static void ReachWillow(StreetDemo street)
        {
            WalkThroughCrowd(street,.34f,1.6f);
            WalkThroughCrowd(street,.34f,28);
            WalkThroughCrowd(street,9.35f,28);
            WalkThroughCrowd(street,9.35f,31);
            Assert.That(street.CurrentPlace, Is.EqualTo(Promenade.Place.Lookout));
        }

        [UnityTest]
        public IEnumerator StillCameraSeesSunsetAsTimePasses()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            ReachWillow(street);
            street.Walker.Move(Vector2.zero, new Vector2(12, 4), false, 0);
            yield return null;
            Assert.That(street.VisitedBank);
            street.AdvanceClock(13); // About 19:56, before the evening arc.
            street.SetWalking(false);
            yield return new UnityEngine.WaitForSeconds(1);
            Assert.That(street.SunsetId, Is.Null, "T1 preview leaked into the walk");
            street.SetWalking(true);
            street.ReadDevices = true;
            yield return new UnityEngine.WaitForSeconds(3);
            street.ReadDevices = false;
            Assert.That(street.SunsetId, Is.EqualTo("bank.sunset.day1"));
            Assert.That(street.Contacts, Is.Empty);
            street.SkipToNextLight(); // Same sunset, 20:48.
            yield return new UnityEngine.WaitForSeconds(1);
            Assert.That(street.SunsetCount, Is.EqualTo(1));
            street.SkipToNextLight(); // 23:00
            street.AdvanceClock(200); // 05:40, low morning sun.
            street.Walker.Move(Vector2.zero, new Vector2(-37, 0), false, 0);
            yield return new UnityEngine.WaitForSeconds(1);
            Assert.That(street.SunsetCount, Is.EqualTo(1), "Sunrise was recorded as a sunset");
            Assert.That(street.SunsetId, Is.EqualTo("bank.sunset.day1"));
        }

        [UnityTest]
        public IEnumerator WalkThroughMovingCrowdToWillowAndBack()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            ReachWillow(street);
            street.SetPhone(true);
            yield return null;
            street.SetPhone(false);
            Assert.That(street.Walking, Is.True);
            Assert.That(street.CurrentPlace, Is.EqualTo(Promenade.Place.Lookout));
            WalkThroughCrowd(street,9.35f,28);
            WalkThroughCrowd(street,.34f,28);
            WalkThroughCrowd(street,.34f,1.6f);
            Assert.That(street.CurrentPlace, Is.EqualTo(Promenade.Place.Street));
            Assert.That(street.Contacts, Is.Empty);
        }

        [UnityTest]
        public IEnumerator BankRailsBenchAndWillowBlockRunning()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            var walker = street.Walker;
            void Run(Vector2 direction, int frames)
            {
                for (int i = 0; i < frames; ++i)
                {
                    walker.Move(direction,Vector2.zero,true,1f/60);
                    Assert.That(walker.Position.y, Is.InRange(-.05f,.08f));
                }
            }
            Run(Vector2.right,9);
            Run(Vector2.up,330);
            Run(Vector2.right,160);
            Assert.That(walker.Position.x, Is.InRange(10.54f,10.69f), "River edge");
            Run(Vector2.down,60);
            Assert.That(walker.Position.z, Is.InRange(25.3f,25.5f), "Near rail");
            Run(Vector2.up,120);
            Assert.That(walker.Position.z, Is.InRange(32.5f,32.7f), "Far rail");
            Run(Vector2.down,57);
            Run(Vector2.left,38);
            Run(Vector2.up,40);
            Assert.That(walker.Position.z, Is.InRange(29.15f,29.32f), "Bench");
            Run(Vector2.down,15);
            Run(Vector2.left,27);
            Run(Vector2.up,40);
            Assert.That(walker.Position.z, Is.InRange(29.38f,29.58f), "Willow planter");
            Run(Vector2.down,18);
            Run(Vector2.left,55);
            Assert.That(street.CurrentPlace, Is.EqualTo(Promenade.Place.Street));
        }

        [UnityTest]
        public IEnumerator MissedCompanionReturnsWithinReach()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            yield return SampleCheck.MeetOnReturn(street, null);
            yield return SampleCheck.CheckGreeting(street, null);
            yield return SampleCheck.CheckRepeatGreeting(street, null);
        }

        [UnityTest]
        public IEnumerator PedestriansCastShadowsWithoutGroundDiscs()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var crowd = UnityEngine.Object.FindAnyObjectByType<StreetDemo>().Crowd;
            Assert.That(crowd.Count, Is.GreaterThan(1));
            for (int i = 0; i < crowd.Count; ++i)
            {
                var person = crowd.Person(i);
                var parts = person.GetComponentsInChildren<UnityEngine.MeshRenderer>(true);
                Assert.That(parts, Is.Not.Empty, person.name);
                foreach (var part in parts)
                {
                    // Even the shoes extend above the pavement. A flat mesh underfoot does not.
                    Assert.That(part.bounds.max.y - person.position.y, Is.GreaterThan(.04f),
                        $"{person.name} has a ground mesh: {part.name}");
                    Assert.That(part.shadowCastingMode, Is.Not.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off),
                        $"{person.name} cannot cast a shadow from {part.name}");
                }
            }
        }

        [UnityTest]
        public IEnumerator CrowdReusesWalkersAndKeepsClearOfWaitingPlayer()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            var crowd = street.Crowd;
            var pool = new UnityEngine.Transform[crowd.Count];
            for (int i = 0; i < pool.Length; ++i) pool[i] = crowd.Person(i);
            var blocked = new Vector3(1.11f,0,12);
            float closest = float.MaxValue, pair = float.MaxValue;
            int passes = 0;
            for (int tick = 0; tick < 1000; ++tick)
            {
                var old = crowd.Companion.position;
                crowd.Advance(.1f, blocked);
                if (old.z >= 12 && crowd.Companion.position.z < 12) passes++;
                for (int i = 0; i < pool.Length; i++)
                {
                    var p = pool[i].position;
                    closest = System.Math.Min(closest, Vector3.Distance(p, blocked));
                    for (int j = 0; j < i; ++j)
                        pair = System.Math.Min(pair, Vector3.Distance(p, pool[j].position));
                }
            }
            Assert.That(passes, Is.GreaterThanOrEqualTo(2));
            Assert.That(closest, Is.InRange(.7f,.91f));
            Assert.That(pair, Is.GreaterThan(.63f));
            Assert.That(crowd.Count, Is.EqualTo(pool.Length));
            for (int i = 0; i < pool.Length; i++) Assert.That(crowd.Person(i), Is.SameAs(pool[i]));
        }

        [UnityTest]
        public IEnumerator SpeedIsIndependentOfDiagonalInputPitchAndBobbing()
        {
            Vector3 withBob = default;
            foreach (bool bobbing in new[] { true, false })
            {
                yield return SceneManager.LoadSceneAsync("FirstEncounter");
                yield return null;
                var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
                street.ReadDevices = false;
                var walk = street.Walker;
                walk.BobEnabled = bobbing;
                const float dt = 1f / 60;
                walk.Move(Vector2.zero, new Vector2(0, 130), false, dt);
                Assert.That(Camera.main.transform.forward.y, Is.InRange(.98f, .99f));
                var start = walk.Position;
                float peak = 0;
                for (int i = 0; i < 60; i++)
                {
                    walk.Move(Vector2.up, Vector2.zero, false, dt);
                    float offset = Camera.main.transform.position.y - walk.Position.y - FirstPersonWalk.EyeHeight;
                    peak = System.Math.Max(peak, System.Math.Abs(offset));
                }
                Assert.That(walk.Position.z - start.z, Is.EqualTo(FirstPersonWalk.WalkSpeed).Within(.01f));
                Assert.That(peak > .01f, Is.EqualTo(bobbing));
                var turn = walk.Position;
                for (int i = 0; i < 18; i++)
                    walk.Move(Vector2.one, Vector2.zero, true, dt);
                Assert.That(Vector3.Distance(turn, walk.Position),
                    Is.EqualTo(FirstPersonWalk.RunSpeed * .3f).Within(.01f));
                if (bobbing) withBob = walk.Position;
                else Assert.That(Vector3.Distance(walk.Position, withBob), Is.LessThan(.002f));
            }
        }

        [UnityTest]
        public IEnumerator StreetFurnitureBlocksMovement()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            street.ReadDevices = false;
            var walk = street.Walker;
            void Run(Vector2 direction, int frames)
            {
                for (int i = 0; i < frames; i++) walk.Move(direction, Vector2.zero, true, 1f/60);
            }
            Run(Vector2.up, 30);
            Run(Vector2.left, 40);
            Assert.That(walk.Position.x, Is.InRange(-2.17f,-2.03f), "Tree at 4 m");
            Run(Vector2.right, 21);
            Run(Vector2.up, 37);
            Run(Vector2.right, 37);
            Assert.That(walk.Position.x, Is.InRange(1.47f,1.62f), "Bench at 7 m");
            Run(Vector2.up, 38);
            Run(Vector2.right, 25);
            Assert.That(walk.Position.x, Is.InRange(1.91f,2.05f), "Lamp at 10 m");
        }

        [UnityTest]
        public IEnumerator PublicSceneSupportsAllWalksAndReplay()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var view = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            view.GetComponent<StreetDemo>().SetWalking(false);
            yield return null;
            yield return SampleCheck.WalkRoutes(view);
        }
    }

    // Isolate the keyboard from the editor window and any physical devices, including in batch mode.
    public sealed class WalkInputTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator StreetClockIgnoresReadingPauseAndPreview()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var keys = InputSystem.AddDevice<Keyboard>();
            float rate = Time.timeScale;
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
            }

            try
            {
                long initial = street.WorldSeconds;
                Assert.That(street.MinutesPerDay, Is.EqualTo(12));
                yield return Tap(Key.F6);
                Assert.That(street.MinutesPerDay, Is.EqualTo(24));
                Assert.That(street.WorldSeconds - initial, Is.InRange(0L, 60L));
                yield return Tap(Key.F7);
                Assert.That(street.WorldSeconds, Is.InRange(74880L, 74940L));
                yield return Tap(Key.P);
                long atPhone = street.WorldSeconds;
                yield return Tap(Key.F7);
                yield return Tap(Key.Escape);
                Assert.That(street.Paused && street.PhoneOpen);
                yield return Tap(Key.F6);
                yield return Tap(Key.Escape);
                Assert.That(street.WorldSeconds, Is.EqualTo(atPhone));
                Assert.That(street.MinutesPerDay, Is.EqualTo(24));
                yield return Tap(Key.P);
                yield return Tap(Key.F4);
                long atPreview = street.WorldSeconds;
                yield return new UnityEngine.WaitForSecondsRealtime(.15f);
                Assert.That(street.WorldSeconds, Is.EqualTo(atPreview));
                yield return Tap(Key.F4);
                yield return new UnityEngine.WaitForSecondsRealtime(.15f);
                Assert.That(street.Walking);
                Assert.That(street.WorldSeconds, Is.GreaterThan(atPreview));
            }
            finally
            {
                Time.timeScale = rate;
                InputSystem.RemoveDevice(keys);
            }
        }

        [UnityTest]
        public IEnumerator StartupShowsOnlyStreetAndRestoresItAfterPhoneAndPause()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var keys = InputSystem.AddDevice<Keyboard>();
            float rate = Time.timeScale;

            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
            }

            void Check(bool phone = false, bool paused = false)
            {
                void Visible(string name, bool expected)
                {
                    var element = root.Q(name);
                    Assert.That(element, Is.Not.Null, name);
                    Assert.That(element.resolvedStyle.display,
                        Is.EqualTo(expected ? DisplayStyle.Flex : DisplayStyle.None), name);
                }
                Visible("street", !phone && !paused);
                Visible("dialogue", false);
                Visible("greeting", false);
                Visible("phone-layer", phone);
                Visible("pause", paused);
                Assert.That(street.Walking, Is.EqualTo(!phone && !paused));
                Assert.That(Time.timeScale, Is.EqualTo(paused ? 0f : rate));
            }

            try
            {
                Check();
                yield return Tap(Key.Escape);
                Check(paused: true);
                yield return Tap(Key.Escape);
                Check();
                yield return Tap(Key.P);
                Check(phone: true);
                yield return Tap(Key.Escape);
                Check(phone: true, paused: true);
                yield return Tap(Key.Escape);
                Check(phone: true);
                yield return Tap(Key.P);
                Check();
            }
            finally
            {
                Time.timeScale = rate;
                InputSystem.RemoveDevice(keys);
            }
        }

        // Go through Input System and panel picking. Submitting a button directly skips both.
        [UnityTest]
        public IEnumerator PhoneAcceptsMouseClicksOnBothReplies()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var mouse = InputSystem.AddDevice<Mouse>();
            Vector2 ButtonPoint(string name)
            {
                var button = root.Q<Button>(name);
                Vector2 point = button.worldBound.center;
                var panel = root.panel;
                Assert.That(panel.Pick(point), Is.SameAs(button), name + " must receive clicks at its label");
                var size = panel.visualTree.worldBound.size;
                return new Vector2(point.x / size.x * UnityEngine.Screen.width,
                    (1 - point.y / size.y) * UnityEngine.Screen.height);
            }
            IEnumerator Click(string name, string releaseOn = null)
            {
                var state = new MouseState { position = ButtonPoint(name) };
                InputSystem.QueueStateEvent(mouse, state);
                yield return null;
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
                yield return null;
                Assert.That(mouse.leftButton.isPressed, Is.True);
                if (releaseOn != null) state.position = ButtonPoint(releaseOn);
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
                yield return null;
                yield return null;
            }
            try
            {
                street.SetPhone(true);
                yield return new UnityEngine.WaitForSeconds(.35f);
                var text = root.Q<Label>(className: "journal-message");
                var photo = root.Q<Image>("journal-photo");
                Assert.That(photo.layout.height, Is.EqualTo(108).Within(2), "Allow pixel rounding at fractional panel scale");
                Assert.That(text.resolvedStyle.whiteSpace, Is.EqualTo(WhiteSpace.Normal));
                Assert.That(text.resolvedStyle.fontSize, Is.EqualTo(18));
                Assert.That(root.Q("phone-screen").resolvedStyle.backgroundColor.a, Is.EqualTo(1f));
                var answer = root.Q<Label>(className: "journal-saved");
                yield return Click("phone-window", "phone-sky");
                Assert.That(answer.text, Is.Null.Or.Empty, "Releasing on a different button cancels the click");
                yield return Click("phone-window");
                Assert.That(answer.text, Is.EqualTo("Тепле світло вікон"));
                yield return Click("phone-edit");
                yield return Click("phone-font");
                Assert.That(text.resolvedStyle.fontSize, Is.EqualTo(25));
                yield return Click("phone-sky");
                Assert.That(answer.text, Is.EqualTo("Небо над мостом"));
                yield return Click("phone-close");
                Assert.That(street.Walking, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator PhoneReturnsFocusAndPreservesReadingPosition()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            var layer = root.Q("phone-layer");
            var thread = layer.Q<ScrollView>("phone-thread");
            var message = layer.Q<Label>(className: "journal-message");
            var first = layer.Q<Button>("phone-window");
            var second = layer.Q<Button>("phone-sky");
            try
            {
                var walker = street.Walker;
                var where = walker.Position;
                var facing = Camera.main.transform.rotation;
                var lada = street.Crowd.Companion.position;
                Keys(Key.P, Key.W);
                yield return null;
                yield return new UnityEngine.WaitForSeconds(.3f);
                Assert.That(street.PhoneOpen && !street.Walking, Is.True, "Holding P must not close the phone");
                Assert.That(root.focusController.focusedElement, Is.SameAs(layer.Q<Button>("phone-font")));
                Assert.That(Camera.main.transform.Find("Phone in hand").gameObject.activeInHierarchy, Is.True);
                var normal = message.resolvedStyle.fontSize;
                Keys(Key.T, Key.W, Key.F4, Key.E, Key.B);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(220, 140) });
                yield return null;
                Keys();
                yield return null;
                yield return null;
                Assert.That(message.resolvedStyle.fontSize, Is.GreaterThan(normal));
                Assert.That(street.PhoneOpen && walker.BobEnabled, Is.True);
                Assert.That(street.Crowd.Companion.position, Is.EqualTo(lada));
                Assert.That(walker.Position, Is.EqualTo(where));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(facing));
                Keys(Key.End);
                yield return null;
                Keys();
                yield return null;
                var offset = thread.scrollOffset.y;
                Assert.That(offset, Is.Positive);
                Assert.That(offset, Is.EqualTo(thread.verticalScroller.highValue).Within(2));
                Assert.That(message.layout.width, Is.LessThanOrEqualTo(thread.contentViewport.layout.width));
                Assert.That(first.layout.height, Is.Positive);
                Assert.That(second.layout.height, Is.Positive);
                second.Focus();
                yield return null;
                Keys(Key.Escape);
                yield return null;
                Keys(Key.P, Key.Digit1, Key.Home, Key.T);
                yield return null;
                Assert.That(street.Paused && street.PhoneOpen, Is.True);
                Keys(Key.Escape);
                yield return null;
                Keys();
                yield return null;
                yield return null;
                Assert.That(root.focusController.focusedElement, Is.SameAs(second));
                Assert.That(thread.scrollOffset.y, Is.EqualTo(offset).Within(2));
                Assert.That(layer.Q("phone-replies").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Keys(Key.Digit1);
                yield return null;
                Keys();
                yield return null;
                Assert.That(layer.Q<Label>(className: "journal-saved").text, Is.EqualTo("Тепле світло вікон"));
                Assert.That(street.Contacts, Is.Empty);
                Keys(Key.P, Key.W);
                yield return null;
                Assert.That(street.Walking, Is.True);
                Assert.That(Camera.main.transform.Find("Phone in hand").gameObject.activeInHierarchy, Is.False);
                Assert.That(walker.Position, Is.EqualTo(where));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(facing));
                Keys();
                yield return null;
                Keys(Key.W);
                yield return null;
                Assert.That(walker.Position.z, Is.GreaterThan(where.z));
                Keys(Key.P);
                yield return null;
                Keys();
                yield return null;
                yield return null;
                Assert.That(layer.Q("phone-answer").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(root.focusController.focusedElement, Is.SameAs(layer.Q<Button>("phone-edit")));
                Assert.That(message.resolvedStyle.fontSize, Is.GreaterThan(normal));
                Keys(Key.Digit1);
                yield return null;
                Keys();
                yield return null;
                yield return null;
                Assert.That(layer.Q("phone-replies").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(root.focusController.focusedElement, Is.SameAs(first));
                Keys(Key.Home);
                yield return null;
                Keys(Key.Digit2);
                yield return null;
                Assert.That(layer.Q<Label>(className: "journal-saved").text, Is.EqualTo("Небо над мостом"));
                Assert.That(thread.scrollOffset.y, Is.EqualTo(0f).Within(1));
            }
            finally
            {
                street.SetPaused(false);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator SunsetTipSurvivesReopeningAndKeepsJournalSeparate()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            IEnumerator Tap(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            void Page(string name)
            {
                Assert.That(street.PhoneOpen && !street.Walking, Is.True);
                foreach (var id in new[] { "phone-contacts", "phone-chat", "phone-journal" })
                    Assert.That(root.Q(id).resolvedStyle.display, Is.EqualTo(id == name ? DisplayStyle.Flex : DisplayStyle.None), id);
            }
            try
            {
                yield return Tap(Key.P);
                Page("phone-journal");
                Assert.That(root.Q<Label>(className: "chat-tip").text, Is.Empty);
                yield return Tap(Key.Digit2);
                yield return Tap(Key.P);
                Assert.That(street.Contacts, Is.Empty);

                for (int i = 0; i < 110; ++i) street.Walker.Move(Vector2.up, Vector2.zero, true, 1f / 60);
                yield return null;
                yield return Tap(Key.E);
                yield return Tap(Key.Enter);
                yield return Tap(Key.Digit2);
                for (int i = 0; i < 6; ++i) yield return Tap(Key.Enter);
                Assert.That(street.Walking && street.Contacts.Count == 1, Is.True);
                var where = street.Walker.Position;
                var facing = Camera.main.transform.rotation;
                yield return Tap(Key.P);
                Page("phone-contacts");
                var contact = root.Q<Button>("phone-contact");
                Assert.That(root.focusController.focusedElement, Is.SameAs(contact));
                Assert.That(contact.Q<Label>(className: "phone-contact-name").text, Is.EqualTo(street.Contacts["lada"]));
                yield return Tap(Key.Digit1);
                Page("phone-chat");
                var tip = root.Q<Label>(className: "chat-tip").text;
                Assert.That(tip, Does.Contain("лавку під вербою").And.Contain("захід сонця"));
                yield return Tap(Key.Digit1, Key.W);
                yield return Tap(Key.Digit2);
                Page("phone-chat");
                yield return Tap(Key.T);
                yield return Tap(Key.End);
                var scroll = root.Q<ScrollView>("phone-chat");
                var offset = scroll.scrollOffset.y;
                Assert.That(offset, Is.GreaterThan(0));
                yield return Tap(Key.Escape);
                Assert.That(street.Paused, Is.True);
                yield return Tap(Key.Backspace);
                yield return Tap(Key.Escape);
                Page("phone-chat");
                Assert.That(scroll.scrollOffset.y, Is.EqualTo(offset).Within(2));
                // Check the transition frame before the next walking tick settles the capsule on the pavement.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.P, Key.W));
                yield return null;
                Assert.That(street.Walking, Is.True);
                Assert.That(street.Walker.Position, Is.EqualTo(where));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(facing));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return Tap(Key.P);
                Page("phone-chat");
                Assert.That(scroll.scrollOffset.y, Is.EqualTo(offset).Within(2));
                yield return Tap(Key.Backspace);
                Page("phone-contacts");
                Assert.That(root.focusController.focusedElement, Is.SameAs(contact));
                yield return Tap(Key.Digit2);
                Page("phone-journal");
                Assert.That(root.Q("phone-answer").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(root.Q<Label>(className: "journal-saved").text, Is.EqualTo("Небо над мостом"));
                yield return Tap(Key.Backspace);
                yield return Tap(Key.Numpad1);
                Page("phone-chat");
                Assert.That(root.Q<Label>(className: "chat-tip").text, Is.EqualTo(tip));
                Assert.That(street.Contacts.Count, Is.EqualTo(1));
                yield return Tap(Key.P);
                yield return Tap(Key.W);
                Assert.That(street.Walker.Position.z, Is.GreaterThan(where.z));
            }
            finally
            {
                street.SetPaused(false);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator PausedStreetAndGreetingConsumeOneKeyPressAtATime()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var screen = street.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            float rate = Time.timeScale;
            try
            {
                Keys(Key.E);
                yield return null;
                Assert.That(street.InMeeting, Is.False);
                var walker = street.Walker;
                var lada = street.Crowd.Companion;
                for (int i = 0; i < 110; i++) walker.Move(Vector2.up, Vector2.zero, true, 1f / 60);
                yield return null;
                Assert.That(street.CanAddress, Is.True, "Holding E on the way in must not auto-start");
                Keys(Key.Escape, Key.E);
                yield return null;
                Assert.That(street.Paused, Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                var position = walker.Position;
                var look = Camera.main.transform.rotation;
                var people = new Vector3[street.Crowd.Count];
                for (int i = 0; i < people.Length; i++) people[i] = street.Crowd.Person(i).position;
                Keys(Key.W, Key.B, Key.F4);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(230, 190) });
                yield return null;
                Keys(Key.E);
                yield return null;
                Assert.That(street.Paused && !street.InMeeting && walker.BobEnabled, Is.True);
                Assert.That(walker.Position, Is.EqualTo(position));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(look));
                for (int i = 0; i < people.Length; i++)
                    Assert.That(street.Crowd.Person(i).position, Is.EqualTo(people[i]));
                Keys(Key.Escape);
                yield return null;
                Assert.That(Time.timeScale, Is.EqualTo(rate));
                Assert.That(street.CanAddress, Is.True);
                Keys(Key.E, Key.W);
                yield return null;
                Assert.That(street.InMeeting, Is.True);
                var toPlayer = position - lada.position;
                toPlayer.y = 0;
                Assert.That(Vector3.Dot(lada.forward, toPlayer.normalized), Is.GreaterThan(.99f));
                var meetingView = Camera.main.transform.rotation;
                yield return null;
                Keys(Key.F4, Key.P);
                yield return null;
                Assert.That(street.PhoneOpen, Is.False);
                Keys(Key.E);
                yield return null;
                Assert.That(street.InMeeting, Is.True);
                Assert.That(screen.Query("greeting").ToList().Count, Is.EqualTo(1));
                Keys(Key.Enter);
                yield return null;
                var choice = screen.Q<Button>("ask_map");
                Assert.That(choice, Is.Not.Null);
                Keys(Key.Escape);
                yield return null;
                Assert.That(street.Paused && street.InMeeting, Is.True);
                Keys(Key.Digit1);
                yield return null;
                Keys(Key.Escape);
                yield return null;
                Assert.That(!street.Paused && street.InMeeting, Is.True);
                Assert.That(screen.Q<Button>("ask_map"), Is.SameAs(choice));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(meetingView));
                Keys(Key.Digit2, Key.W);
                yield return null;
                Assert.That(screen.Q<Label>("intro-line").text, Does.Contain("поворот"));
                Assert.That(walker.Position, Is.EqualTo(position));
                for (int i = 0; i < 5; i++)
                {
                    Keys();
                    yield return null;
                    Keys(Key.Enter);
                    yield return null;
                }
                Assert.That(screen.Q<Button>("leave-meeting"), Is.Not.Null);
                Assert.That(street.Contacts, Is.Empty);
                Keys();
                yield return null;
                Keys(Key.Enter, Key.E);
                yield return null;
                Assert.That(street.Walking, Is.True);
                Assert.That(street.Contacts.Count, Is.EqualTo(1));
                Assert.That(street.Contacts[StreetCrowd.CompanionId], Is.EqualTo("Лада"));
                Assert.That(walker.Position, Is.EqualTo(position));
                Assert.That(Camera.main.transform.rotation, Is.EqualTo(look));
                Assert.That(lada.position, Is.EqualTo(people[0]));
                yield return null;
                Assert.That(street.InMeeting, Is.False, "Held key reopened a greeting");
                Assert.That(lada.position.z, Is.LessThan(people[0].z));
                Keys();
                yield return null;
                Assert.That(Vector3.Distance(walker.Position, lada.position), Is.LessThan(3f));
                Assert.That(Camera.main.WorldToViewportPoint(lada.position).z, Is.Positive);
                Keys(Key.E);
                yield return null;
                Assert.That(street.Walking, Is.True, "A second E press reopened the introduction");
                Assert.That(screen.Q("greeting").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(street.Contacts.Count, Is.EqualTo(1));
                Assert.That(street.Contacts[StreetCrowd.CompanionId], Is.EqualTo("Лада"));
            }
            finally
            {
                street.SetPaused(false);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator KeyboardIntroductionReturnsControlAndKeepsOneContact()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var notice = root.Q("contact-notice");
            var walker = street.Walker;
            var camera = Camera.main.transform;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            IEnumerator Tap(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            try
            {
                walker.BobEnabled = false;
                for (int i = 0; i < 110; i++) walker.Move(Vector2.up, Vector2.zero, true, 1f / 60);
                walker.Move(Vector2.zero, new Vector2(8, -3), false, 1f / 60);
                yield return null;
                var position = walker.Position;
                var eye = camera.position;
                var facing = camera.rotation;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                Assert.That(street.InMeeting, Is.True);
                yield return Tap(Key.Enter);
                yield return Tap(Key.Digit1, Key.W, Key.D);
                Assert.That(root.Q<Label>("intro-line").text, Does.Contain("п’ять вікон"));
                Assert.That(walker.Position, Is.EqualTo(position));
                for (int i = 0; i < 5; i++) yield return Tap(Key.Enter);
                Assert.That(root.Q<Button>("leave-meeting"), Is.Not.Null);
                yield return Tap(Key.Escape);
                Assert.That(street.Paused, Is.True);
                Assert.That(street.Contacts, Is.Empty);
                yield return Tap(Key.Escape);
                Assert.That(street.Contacts, Is.Empty);
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(320, 210) });
                // Check the return frame before another street update can settle the controller on the ground.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter, Key.W));
                yield return null;
                Assert.That(street.Walking, Is.True);
                Assert.That(walker.Position, Is.EqualTo(position));
                Assert.That(camera.position, Is.EqualTo(eye));
                Assert.That(camera.rotation, Is.EqualTo(facing));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(walker.Position.x, Is.EqualTo(position.x));
                Assert.That(walker.Position.z, Is.EqualTo(position.z));
                Assert.That(camera.rotation, Is.EqualTo(facing));
                Assert.That(street.Contacts.Count, Is.EqualTo(1));
                Assert.That(street.Contacts["lada"], Is.EqualTo("Лада"));
                Assert.That(notice.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(root.Q("speak-prompt").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(95, 0) });
                yield return Tap(Key.S);
                Assert.That(walker.Position.z, Is.LessThan(position.z));
                Assert.That(camera.rotation, Is.Not.EqualTo(facing));
                yield return Tap(Key.F4);
                Assert.That(notice.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                yield return Tap(Key.F4);
                Assert.That(street.Walking, Is.True);
                Assert.That(notice.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                yield return new UnityEngine.WaitForSeconds(4.1f);
                Assert.That(notice.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(street.Contacts.Count, Is.EqualTo(1));
                Assert.That(street.Contacts["lada"], Is.EqualTo("Лада"));
            }
            finally
            {
                street.SetPaused(false);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator PausedPreviewKeepsReplyAndRestoresFocus()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                street.SetWalking(false);
                street.GetComponent<Encounter>().PreviewWalk(Encounter.Walk.Sunset);
                yield return null;
                var choice = root.Q<Button>("ask_sketch");
                choice.Focus();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                Assert.That(street.Paused, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1, Key.F4, Key.Digit1));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.That(root.Q<Button>("share_sunset"), Is.Not.Null);
                Assert.That(root.Q<Button>("ask_sketch"), Is.SameAs(choice));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(street.Paused || street.Walking, Is.False);
                Assert.That(root.focusController.focusedElement, Is.SameAs(choice));
            }
            finally
            {
                street.SetPaused(false);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator StreetMouseKeyboardAndDialogueKeepSeparateControls()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return null;
                var before = street.Walker.Position;
                var lada = street.Crowd.Companion;
                var firstPosition = lada.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift, Key.B));
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(120,0) });
                yield return null;
                Assert.That(street.Walker.BobEnabled, Is.False);
                Assert.That(street.Walker.Position.z, Is.GreaterThan(before.z));
                Assert.That(lada.position.z, Is.LessThan(firstPosition.z));
                var direction = Camera.main.transform.forward;
                Assert.That(direction.x, Is.GreaterThan(.1f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F4));
                yield return null;
                Assert.That(street.Walking, Is.False);
                var stop = street.Walker.Position;
                var paused = lada.position;
                Assert.That(lada.gameObject.activeInHierarchy, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.B));
                yield return null;
                Assert.That(street.Walker.Position, Is.EqualTo(stop));
                Assert.That(street.Walker.BobEnabled, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F4));
                yield return null;
                Assert.That(street.Walking);
                Assert.That(street.Walker.Position, Is.EqualTo(stop));
                Assert.That(lada.gameObject.activeInHierarchy, Is.True);
                Assert.That(lada.position, Is.EqualTo(paused));
                Assert.That(Camera.main.transform.forward, Is.EqualTo(direction));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator F4UsesTheRealWalkAfterPresetsAndLoading()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var street = UnityEngine.Object.FindAnyObjectByType<StreetDemo>();
            var view = street.GetComponent<Encounter>();
            var screen = view.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var run = System.Guid.NewGuid();
            view.UseTemporarySlot(run);
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            try
            {
                yield return Tap(Key.F4);
                Assert.That(screen.Query<Button>(className: "answer").ToList().Count, Is.EqualTo(1));
                yield return Tap(Key.F3);
                Assert.That(view.SunsetId, Is.EqualTo("bank.sunset.day1"));
                yield return Tap(Key.F4);
                Assert.That(street.VisitedBank, Is.False);
                yield return Tap(Key.F4);
                Assert.That(screen.Q<Button>("share_sunset"), Is.Null);
                yield return Tap(Key.F4);

                street.ReadDevices = false;
                ScreenTests.ReachWillow(street);
                street.Walker.Move(Vector2.zero, new Vector2(12, 4), false, 0);
                for (int i = 0; i < 5; ++i) street.SkipToNextLight();
                yield return new UnityEngine.WaitForSeconds(1);
                Assert.That(street.SunsetId, Is.EqualTo("bank.sunset.day2"));
                street.ReadDevices = true;
                yield return Tap(Key.F4);
                Assert.That(view.SunsetId, Is.EqualTo(street.SunsetId));
                yield return Tap(Key.F5);
                yield return Tap(Key.F1);
                Assert.That(view.SunsetId, Is.Null);
                yield return Tap(Key.F9);
                Assert.That(view.SunsetId, Is.EqualTo("bank.sunset.day2"));
                yield return Tap(Key.Digit1);
                Assert.That(view.ToldCompanion);
                yield return Tap(Key.F4);
                yield return Tap(Key.F4);
                Assert.That(view.SunsetId, Is.EqualTo("bank.sunset.day2"));
                Assert.That(view.ToldCompanion, Is.False);
                Assert.That(screen.Q<Button>("share_sunset"), Is.Not.Null);
                Assert.That(street.Contacts, Is.Empty);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                var folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,
                    "BerdatesTests", run.ToString("N"));
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator QuickLoadRestoresWalkButtonsAndFocusedReply()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var view = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            view.GetComponent<StreetDemo>().SetWalking(false);
            yield return null;
            var screen = view.GetComponent<UIDocument>().rootVisualElement;
            var run = System.Guid.NewGuid();
            view.UseTemporarySlot(run);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Assert.That(view.LoadDialogue(), Is.False);
                view.PreviewWalk(Encounter.Walk.Daytime);
                yield return null;
                screen.Q<Button>("ask_sketch").Focus();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F5));
                yield return null;
                Assert.That(screen.Q<Label>("slot-status").text, Is.EqualTo("Діалог збережено"));
                view.PreviewWalk(Encounter.Walk.Skipped);
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F9));
                yield return null;
                yield return null;
                Assert.That(screen.Q<Button>("mention_visit"), Is.Not.Null);
                Assert.That(screen.Q<Button>("share_sunset"), Is.Null);
                Assert.That(screen.focusController.focusedElement, Is.SameAs(screen.Q<Button>("ask_sketch")));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null;
                Assert.That(screen.Q("visit.reaction"), Is.Not.Null);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                var folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,
                    "BerdatesTests", run.ToString("N"));
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator NumberKeysFollowTheVisibleChoicesWhenTheWalkChanges()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var dialogue = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            dialogue.GetComponent<StreetDemo>().SetWalking(false);
            yield return null;
            var screen = dialogue.GetComponent<UIDocument>().rootVisualElement;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F2));
                yield return null;
                Assert.That(screen.Q<Button>("mention_visit"), Is.Not.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F3));
                yield return null;
                Assert.That(screen.Q<Button>("share_sunset"), Is.Not.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
                yield return null;
                Assert.That(screen.Query<Button>(className: "answer").ToList().Count, Is.EqualTo(1));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.That(screen.Q<Button>("ask_sketch"), Is.Not.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null;
                Assert.That(screen.Q("sketch.reaction"), Is.Not.Null);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
