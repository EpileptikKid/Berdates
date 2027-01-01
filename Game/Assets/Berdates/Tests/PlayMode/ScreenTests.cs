using System.Collections;
using Berdates.Sample;
using Berdates.Unity;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Berdates.Tests
{
    public sealed class ScreenTests
    {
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
        public IEnumerator PublicSceneSupportsAllWalksAndReplay()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var view = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            Assert.That(view, Is.Not.Null);
            yield return SampleCheck.WalkRoutes(view, null);
        }
    }

    // Isolate the keyboard from the editor window and any physical devices, including in batch mode.
    public sealed class WalkInputTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator QuickLoadRestoresWalkButtonsAndFocusedReply()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var view = UnityEngine.Object.FindAnyObjectByType<Encounter>();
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
            var screen = UnityEngine.Object.FindAnyObjectByType<Encounter>()
                .GetComponent<UIDocument>().rootVisualElement;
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
