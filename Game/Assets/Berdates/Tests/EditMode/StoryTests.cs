using Berdates.Adapters;
using Berdates.Core;
using Ink.UnityIntegration;
using NUnit.Framework;
using UnityEditor;

namespace Berdates.Tests
{
    public sealed class StoryTests
    {
        private static InkSession Start(BankMemory walk)
        {
            var file = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink");
            Assert.That(file.isCompiled && !file.hasErrors && !file.hasUnhandledCompileErrors);
            return new InkSession(file.storyJson, walk, "lada");
        }

        [Test]
        public void AvailableRepliesFollowTheWalkEvenIfTheSunsetWasAlreadyShared()
        {
            var observed = BankMemory.ObservedSunset("bank.sunset.day1");
            foreach (var walk in new[] { BankMemory.Skipped, BankMemory.Daytime, observed,
                observed.ShareSunset("lada", "earlier") })
            {
                var session = Start(walk);
                var frame = session.Current;
                Assert.That(frame.FindReply(0, "ask_sketch"), Is.GreaterThanOrEqualTo(0));
                Assert.That(frame.FindReply(0, "share_sunset") >= 0, Is.EqualTo(walk.SawSunset));
                Assert.That(frame.FindReply(0, "mention_visit") >= 0, Is.EqualTo(walk == BankMemory.Daytime));
                Assert.That(frame.Replies.Count, Is.EqualTo(walk.VisitedBank ? 2 : 1));
                if (!walk.SawSunset)
                {
                    Assert.That(session.TrySelect(0, "share_sunset"), Is.False);
                    Assert.That(session.Current, Is.SameAs(frame));
                }
                Assert.That(session.TrySelect(0, "ask_sketch"));
                Assert.That(session.Memory, Is.SameAs(walk));
            }
        }

        [TestCase("share_sunset", "sunset", "термос")]
        [TestCase("ask_sketch", "sketch", "кеди")]
        [TestCase("mention_visit", "visit", "крейди")]
        public void ChoiceLeadsToItsOwnFollowUp(string reply, string branch, string keyword)
        {
            var walk = reply == "mention_visit" ? BankMemory.Daytime : BankMemory.ObservedSunset("bank.sunset.day1");
            var session = Start(walk);
            var frame = session.Current;
            Assert.That(frame.LineId, Is.EqualTo("bank.question"));
            Assert.That(frame.Replies.Count, Is.EqualTo(2));
            Assert.That(frame.Text, Does.Contain("пам’ятаєш"));
            Assert.That(session.TryAdvance(frame.Revision), Is.False);
            Assert.That(session.TrySelect(frame.Revision, "unknown"), Is.False);
            Assert.That(session.Current, Is.SameAs(frame));

            Assert.That(session.TrySelect(frame.Revision, reply));
            Assert.That(session.Memory.SourceFor("lada"),
                Is.EqualTo(reply == "share_sunset" ? "bank.question/share_sunset" : null));
            Assert.That(session.Memory.SourceFor("other"), Is.Null);
            Assert.That(walk.SourceFor("lada"), Is.Null);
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
