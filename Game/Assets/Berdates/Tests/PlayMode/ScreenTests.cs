using System.Collections;
using Berdates.Sample;
using Berdates.Unity;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Berdates.Tests
{
    public sealed class ScreenTests
    {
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
