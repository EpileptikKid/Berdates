using Berdates.Adapters;
using Berdates.Core;
using Berdates.Unity;
using Ink.UnityIntegration;
using NUnit.Framework;
using UnityEditor;

namespace Berdates.Tests
{
    public sealed class StoryTests
    {
        [Test]
        public void IntroductionBindsLadaToThePromenade()
        {
            var intro = AssetDatabase.LoadAssetAtPath<StreetIntroduction>("Assets/Berdates/Sample/Introduction.asset");
            Assert.That(intro.Portrait.name, Is.EqualTo("Lada"));
            Assert.That(intro.Backdrop.name, Is.EqualTo("Promenade"));
            Assert.Throws<System.InvalidOperationException>(() => intro.Begin("other", Promenade.LocationId));
            Assert.Throws<System.InvalidOperationException>(() => intro.Begin(StreetCrowd.CompanionId, "station"));
        }

        [TestCase("ask_detour", "intro.windows")]
        [TestCase("ask_map", "intro.cat")]
        public void IntroductionEndsWithAnInvitation(string reply, string reaction)
        {
            var intro = AssetDatabase.LoadAssetAtPath<StreetIntroduction>("Assets/Berdates/Sample/Introduction.asset");
            var session = intro.Begin(StreetCrowd.CompanionId, Promenade.LocationId);
            void Next(string id)
            {
                Assert.That(session.TryAdvance(session.Current.Revision), Is.True, session.LastError);
                Assert.That(session.Current.LineId, Is.EqualTo(id));
            }
            Assert.That(session.Current.LineId, Is.EqualTo("intro.bridge"));
            Next("intro.detour");
            Assert.That(session.Current.Speaker, Is.EqualTo("Дівчина з альбомом"));
            Assert.That(session.Current.Replies.Count, Is.EqualTo(2));
            int choice = session.Current.Revision;
            Assert.That(session.TryAdvance(choice), Is.False);
            Assert.That(session.TrySelect(choice, reply), Is.True, session.LastError);
            Assert.That(session.TrySelect(choice, reply), Is.False);
            Assert.That(session.Current.LineId, Is.EqualTo(reaction));
            Next("intro.yaryna");
            Next("intro.hurry");
            Assert.That(session.Current.Speaker, Is.EqualTo("Лада"));
            Assert.That(session.Current.Text, Does.Contain("бігти"));
            Next("intro.goodbye");
            Next("intro.invitation");
            Assert.That(session.Current.Speaker, Is.EqualTo("Лада"));
            Assert.That(session.Current.Text, Does.Contain("Напишеш мені ввечері?"));
            Next("intro.window");
            Assert.That(session.Current.CanAdvance, Is.False);
            Assert.That(session.Current.Replies, Is.Empty);

            var book = new ContactBook();
            Assert.That(book.TryAdd(StreetCrowd.CompanionId, intro.ContactName), Is.True);
            var chat = intro.FirstChat(book.Entries);
            Assert.That(chat.PersonId, Is.EqualTo(StreetCrowd.CompanionId));
            Assert.That(chat.LocationId, Is.EqualTo(Promenade.LocationId));
            Assert.That(chat.Tip, Does.Contain("лавку під вербою").And.Contain("захід сонця"));
        }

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

        [Test]
        public void RestoringTheQuestionKeepsTheVisibleChoicesAndTheirOrder()
        {
            var original = Start(BankMemory.ObservedSunset("bank.sunset.day1"));
            var json = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink").storyJson;
            var snapshot = original.Capture();
            var restored = InkSession.Restore(json, "lada", snapshot);
            Assert.That(restored.Current.Text, Is.EqualTo(original.Current.Text));
            Assert.That(restored.Current.Revision, Is.Zero);
            Assert.That(restored.Current.Replies.Count, Is.EqualTo(2));
            for (int i = 0; i < 2; i++)
            {
                Assert.That(restored.Current.Replies[i].Id, Is.EqualTo(original.Current.Replies[i].Id));
                Assert.That(restored.Current.Replies[i].Text, Is.EqualTo(original.Current.Replies[i].Text));
            }
            Assert.That(restored.TrySelect(0, "share_sunset"));
            Assert.That(restored.Memory.SourceFor("lada"), Is.Not.Null);
            Assert.That(snapshot.history.Length, Is.EqualTo(1));
            Assert.That(snapshot.disclosures, Is.Empty);
        }

        [Test]
        public void RestoringAfterTheChoiceDoesNotRepeatAnyEffects()
        {
            var original = Start(BankMemory.ObservedSunset("bank.sunset.day1").ShareSunset("other", "earlier"));
            var json = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink").storyJson;
            Assert.That(original.TrySelect(0, "share_sunset"));
            var restored = InkSession.Restore(json, "lada", original.Capture());
            Assert.That(restored.Current.LineId, Is.EqualTo("sunset.reaction"));
            Assert.That(restored.Memory.SourceFor("other"), Is.EqualTo("earlier"));
            Assert.That(restored.Memory.SourceFor("lada"), Is.EqualTo("bank.question/share_sunset"));
            Assert.That(restored.TrySelect(0, "share_sunset"), Is.False);
            Assert.That(restored.TryAdvance(1));
            var message = InkSession.Restore(json, "lada", restored.Capture());
            Assert.That(message.Current.LineId, Is.EqualTo("sunset.message"));
            Assert.That(message.TryAdvance(2), Is.False);
            var saved = message.Capture();
            Assert.That(saved.runId, Is.EqualTo(original.Capture().runId));
            Assert.That(saved.history[1].replyId, Is.EqualTo("share_sunset"));
            Assert.That(saved.history.Length, Is.EqualTo(3));
            Assert.That(System.Array.FindAll(saved.history, turn => turn.isMessage).Length, Is.EqualTo(1));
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
