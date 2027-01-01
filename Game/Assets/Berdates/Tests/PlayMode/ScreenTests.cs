using System.Collections;
using Berdates.Sample;
using Berdates.Unity;
using NUnit.Framework;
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
        public IEnumerator PublicSceneSupportsBothChoicesAndReplay()
        {
            yield return SceneManager.LoadSceneAsync("FirstEncounter");
            yield return null;
            var view = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            Assert.That(view, Is.Not.Null);
            yield return SampleCheck.BothRoutes(view, null);
        }
    }
}
