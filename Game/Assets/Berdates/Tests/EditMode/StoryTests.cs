using Berdates.Adapters;
using Ink.UnityIntegration;
using NUnit.Framework;
using UnityEditor;

namespace Berdates.Tests
{
    public sealed class StoryTests
    {
        [TestCase("share_sunset", "sunset", "термос")]
        [TestCase("ask_sketch", "sketch", "кеди")]
        public void ChoiceLeadsToItsOwnFollowUp(string reply, string branch, string keyword)
        {
            var file = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink");
            Assert.That(file.isCompiled && !file.hasErrors && !file.hasUnhandledCompileErrors);
            var session = new InkSession(file.storyJson);
            var frame = session.Current;
            Assert.That(frame.LineId, Is.EqualTo("bank.question"));
            Assert.That(frame.Replies.Count, Is.EqualTo(2));
            Assert.That(frame.Text, Does.Contain("пам’ятаєш"));
            Assert.That(session.TryAdvance(frame.Revision), Is.False);
            Assert.That(session.TrySelect(frame.Revision, "unknown"), Is.False);
            Assert.That(session.Current, Is.SameAs(frame));

            Assert.That(session.TrySelect(frame.Revision, reply));
            Assert.That(session.TrySelect(frame.Revision, reply), Is.False);
            Assert.That(session.TryAdvance(frame.Revision), Is.False);
            Assert.That(session.Current.LineId, Is.EqualTo(branch + ".reaction"));
            Assert.That(session.Current.IsMessage, Is.False);
            Assert.That(session.TryAdvance(session.Current.Revision));
            Assert.That(session.Current.LineId, Is.EqualTo(branch + ".message"));
            Assert.That(session.Current.IsMessage);
            Assert.That(session.Current.Text, Does.Contain(keyword));
            Assert.That(session.TryAdvance(session.Current.Revision), Is.False);
        }
    }
}
