using Berdates.Adapters;
using Berdates.Core;
using Ink.UnityIntegration;
using NUnit.Framework;
using UnityEditor;

namespace Berdates.Tests
{
    public sealed class StoryTests
    {
        private static InkSession Start(BankMemory walk, string companionId = "lada")
        {
            var file = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink");
            Assert.That(file.isCompiled && !file.hasErrors && !file.hasUnhandledCompileErrors);
            return new InkSession(file.storyJson, walk, companionId);
        }

        // The broken branch changes an Ink variable before the adapter validates the reaction.
        private const string FaultyStory = @"VAR visited_bank = false
VAR saw_sunset = false
VAR told_companion = false
VAR attempted = false
Питання # id:bank.question # speaker:Лада
* [Розповісти # id:share_sunset] -> broken
* [Запитати # id:ask_sketch] -> sketch

=== broken ===
~ attempted = true
Без ідентифікатора # speaker:Лада
-> END

=== sketch ===
{attempted:Зміни залишились|Чистий стан} # id:sketch.reaction # speaker:Лада
Повідомлення # id:sketch.message # speaker:Лада # message
-> END";

        [Test]
        public void FailedReactionRollsBackInkAndKnowledgeBeforeRetry()
        {
            var walk = BankMemory.ObservedSunset("bank.sunset.day1");
            var session = new InkSession(new Ink.Compiler(FaultyStory).Compile().ToJson(), walk, "lada");
            var question = session.Current;
            Assert.That(session.TrySelect(question.Revision, "share_sunset"), Is.False);
            Assert.That(session.LastError, Does.Contain("Missing Ink tag id:"));
            Assert.That(session.Current, Is.SameAs(question));
            Assert.That(session.Memory, Is.SameAs(walk));
            Assert.That(session.Memory.SourceFor("lada"), Is.Null);

            Assert.That(session.TrySelect(question.Revision, "ask_sketch"));
            Assert.That(session.LastError, Is.Null);
            Assert.That(session.Current.Text, Is.EqualTo("Чистий стан"));
            Assert.That(session.Current.Revision, Is.EqualTo(question.Revision + 1));
            Assert.That(session.TryAdvance(session.Current.Revision));
            Assert.That(session.Current.LineId, Is.EqualTo("sketch.message"));
            Assert.That(session.Memory.SourceFor("lada"), Is.Null);
        }

        [Test]
        public void InvalidDisclosureInTheScriptCannotInventAnObservation()
        {
            var walk = BankMemory.Daytime;
            var session = new InkSession(new Ink.Compiler(FaultyStory).Compile().ToJson(), walk, "lada");
            var question = session.Current;
            Assert.That(session.TrySelect(question.Revision, "share_sunset"), Is.False);
            Assert.That(session.LastError, Does.Contain("unobserved sunset"));
            Assert.That(session.Memory, Is.SameAs(walk));
            Assert.That(session.Current, Is.SameAs(question));
            Assert.That(session.TrySelect(question.Revision, "ask_sketch"));
            Assert.That(session.Current.Text, Is.EqualTo("Чистий стан"));
        }

        [Test]
        public void BrokenMessageLeavesTheSameReactionAvailable()
        {
            var source = FaultyStory.Replace(" # id:sketch.message", "");
            var session = new InkSession(new Ink.Compiler(source).Compile().ToJson(), BankMemory.Skipped, "lada");
            Assert.That(session.TrySelect(0, "ask_sketch"));
            var reaction = session.Current;
            Assert.That(session.TryAdvance(reaction.Revision), Is.False);
            Assert.That(session.TryAdvance(reaction.Revision), Is.False);
            Assert.That(session.Current, Is.SameAs(reaction));
            Assert.That(session.Current.CanAdvance);
        }

        [Test]
        public void InvalidOrRepeatedCommandsNeverCommitASecondStep()
        {
            var walk = BankMemory.ObservedSunset("bank.sunset.day1");
            var session = Start(walk);
            var question = session.Current;
            Assert.That(session.TrySelect(question.Revision - 1, "share_sunset"), Is.False);
            Assert.That(session.TrySelect(question.Revision, "mention_visit"), Is.False);
            Assert.That(session.LastError, Is.Null);
            Assert.That(session.Current, Is.SameAs(question));
            Assert.That(session.Memory, Is.SameAs(walk));
            Assert.That(session.TrySelect(question.Revision, "share_sunset"));
            var reaction = session.Current;
            var shared = session.Memory;
            Assert.That(reaction.LineId, Is.EqualTo("sunset.reaction"));
            Assert.That(shared.SourceFor("lada"), Is.Not.Null);
            Assert.That(session.TrySelect(question.Revision, "share_sunset"), Is.False);
            Assert.That(session.TrySelect(question.Revision, "ask_sketch"), Is.False);
            Assert.That(session.Current, Is.SameAs(reaction));
            Assert.That(session.Memory, Is.SameAs(shared));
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
                Assert.That(frame.FindReply(0, "mention_visit") >= 0, Is.EqualTo(walk.VisitedBank && !walk.SawSunset));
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

        private static DialogueFrame ReadMessage(InkSession session, string reply)
        {
            Assert.That(session.TrySelect(session.Current.Revision, reply), Is.True, session.LastError);
            var afterChoice = session.Memory;
            Assert.That(session.TryAdvance(session.Current.Revision), Is.True, session.LastError);
            Assert.That(session.Current.IsMessage, Is.True);
            Assert.That(session.Memory, Is.SameAs(afterChoice));
            return session.Current;
        }

        [Test]
        public void SameWalkOnlyLeadsToASunsetMessageAfterDisclosure()
        {
            var walk = BankMemory.ObservedSunset("bank.sunset.day1");
            var shared = Start(walk);
            var privateWalk = Start(walk);
            var sunset = ReadMessage(shared, "share_sunset");
            var sketch = ReadMessage(privateWalk, "ask_sketch");

            Assert.That(sunset.LineId, Is.EqualTo("sunset.message"));
            Assert.That(sunset.Text, Does.Contain("десять хвилин").And.Contain("заходу сонця"));
            Assert.That(shared.Memory.SourceFor("lada"), Is.Not.Null);
            Assert.That(shared.Memory.SourceFor("other"), Is.Null);
            Assert.That(privateWalk.Memory.SawSunset);
            Assert.That(privateWalk.Memory.SourceFor("lada"), Is.Null);
            Assert.That(sketch.LineId, Is.EqualTo("sketch.message"));
            Assert.That(sketch.Text, Is.EqualTo(ReadMessage(Start(BankMemory.Skipped), "ask_sketch").Text));
            Assert.That(sketch.Text, Does.Not.Contain("захід").And.Not.Contain("заходу"));
        }

        [Test]
        public void FollowUpReadsOnlyTheCurrentCompanionsKnowledge()
        {
            var walk = BankMemory.ObservedSunset("bank.sunset.day1").ShareSunset("lada", "earlier");
            var informed = ReadMessage(Start(walk, "lada"), "ask_sketch");
            var uninformed = ReadMessage(Start(walk, "other"), "ask_sketch");

            Assert.That(informed.LineId, Is.EqualTo("sunset.message"));
            Assert.That(uninformed.LineId, Is.EqualTo("sketch.message"));
            Assert.That(walk.SourceFor("other"), Is.Null);
        }

        [Test]
        public void DaytimeVisitAloneDoesNotStartTheChalkConversation()
        {
            var sketch = ReadMessage(Start(BankMemory.Daytime), "ask_sketch");
            Assert.That(sketch.LineId, Is.EqualTo("sketch.message"));
            Assert.That(sketch.Text, Does.Contain("кеди").And.Not.Contain("крейди"));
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
