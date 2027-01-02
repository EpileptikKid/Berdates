using System;
using System.IO;
using System.Linq;
using Berdates.Adapters;
using Berdates.Core;
using Berdates.Unity;
using Ink.UnityIntegration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Berdates.Tests
{
    public sealed class DialogueSlotTests
    {
        private string folder;
        private string story;
        private DialogueSlot slot;
        private InkSession session;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, "BerdatesTests", Guid.NewGuid().ToString("N"));
            story = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Berdates/Sample/FirstEncounter.ink").storyJson;
            slot = new DialogueSlot(folder, story, "lada");
            session = new InkSession(story, BankMemory.ObservedSunset("bank.sunset.day1"), "lada");
        }

        [TearDown]
        public void CleanUp()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void QA02_A_Skipped()
        {
            var skipped = new InkSession(story, BankMemory.Skipped, "lada");
            Assert.That(skipped.Current.Replies.Select(r => r.Id), Is.EqualTo(new[] { "ask_sketch" }));
            slot.Write(skipped, "ask_sketch");
            PlayFromSlot(skipped, "ask_sketch", "sketch", "кеди", null);
        }

        [Test]
        public void QA02_B_Daytime()
        {
            var daytime = new InkSession(story, BankMemory.Daytime, "lada");
            Assert.That(daytime.Current.Replies.Select(r => r.Id),
                Is.EqualTo(new[] { "mention_visit", "ask_sketch" }));
            slot.Write(daytime, "ask_sketch");
            PlayFromSlot(daytime, "mention_visit", "visit", "крейди", null);
        }

        [Test]
        public void VisitWordingUpdateKeepsPreviousSlotAndRejectsUnrelatedRevisions()
        {
            var previous = story.Replace("Я там була.", "Я була там в обід.");
            Assert.That(previous, Is.Not.EqualTo(story));
            var original = new DialogueSlot(folder, previous, "lada");
            original.Write(new InkSession(previous, BankMemory.Daytime, "lada"), "mention_visit");
            var bytes = File.ReadAllBytes(Path.Combine(folder, "quick.json"));
            var loaded = slot.Load(out string focus);
            Assert.That(focus, Is.EqualTo("mention_visit"));
            Assert.That(loaded.TrySelect(loaded.Current.Revision, focus));
            Assert.That(loaded.Current.LineId, Is.EqualTo("visit.reaction"));
            var unrelated = new DialogueSlot(folder, story + " ", "lada");
            Assert.Throws<InvalidDataException>(() => unrelated.Load(out _));
            Assert.That(File.ReadAllBytes(Path.Combine(folder, "quick.json")), Is.EqualTo(bytes));
        }

        [TestCase(false, TestName = "QA02_C_Then_D")]
        [TestCase(true, TestName = "QA02_D_Then_C")]
        public void TwoAnswersFromOneSaveAreIndependent(bool shareFirst)
        {
            Assert.That(session.Current.Replies.Select(r => r.Id),
                Is.EqualTo(new[] { "share_sunset", "ask_sketch" }));
            slot.Write(session, "ask_sketch");
            var path = Path.Combine(folder, "quick.json");
            var before = File.ReadAllBytes(path);

            InkSession Share() => PlayFromSlot(session, "share_sunset", "sunset", "заходу сонця",
                "bank.question/share_sunset");
            InkSession ChangeTopic() => PlayFromSlot(session, "ask_sketch", "sketch", "кеди", null);

            var first = shareFirst ? Share() : ChangeTopic();
            var second = shareFirst ? ChangeTopic() : Share();
            var shared = shareFirst ? first : second;
            var privateWalk = shareFirst ? second : first;

            Assert.That(shared.Memory.SourceFor("lada"), Is.EqualTo("bank.question/share_sunset"));
            Assert.That(privateWalk.Memory.SourceFor("lada"), Is.Null);
            Assert.That(privateWalk.Current.Text, Does.Not.Contain("заходу").And.Not.Contain("захід"));
            Assert.That(shared.Current.LineId, Is.Not.EqualTo(privateWalk.Current.LineId));
            Assert.That(shared.Current.Text, Is.Not.EqualTo(privateWalk.Current.Text));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before), "The original question was overwritten.");
        }

        private InkSession PlayFromSlot(InkSession original, string reply, string branch, string keyword,
            string expectedSource)
        {
            var loaded = slot.Load(out var focus);
            var question = loaded.Current;
            var start = loaded.Capture();
            Assert.That(start.runId, Is.EqualTo(original.Capture().runId));
            Assert.That(start.companionId, Is.EqualTo("lada"));
            Assert.That(start.history.Length, Is.EqualTo(1));
            Assert.That(start.history[0].isMessage, Is.False);
            Assert.That(start.disclosures, Is.Empty);
            Assert.That(question.LineId, Is.EqualTo("bank.question"));
            Assert.That(question.Text, Is.EqualTo(original.Current.Text));
            Assert.That(question.Replies.Select(r => (r.Id, r.Text)),
                Is.EqualTo(original.Current.Replies.Select(r => (r.Id, r.Text))));
            Assert.That(focus, Is.EqualTo("ask_sketch"));
            Assert.That(loaded.Memory.VisitedBank, Is.EqualTo(original.Memory.VisitedBank));
            Assert.That(loaded.Memory.ExperienceId, Is.EqualTo(original.Memory.ExperienceId));

            Assert.That(loaded.TrySelect(question.Revision, reply), Is.True, loaded.LastError);
            Assert.That(loaded.TrySelect(question.Revision, reply), Is.False);
            Assert.That(loaded.Current.LineId, Is.EqualTo(branch + ".reaction"));
            Assert.That(loaded.TryAdvance(loaded.Current.Revision), Is.True, loaded.LastError);
            Assert.That(loaded.TryAdvance(loaded.Current.Revision), Is.False);
            Assert.That(loaded.Current.LineId, Is.EqualTo(branch + ".message"), "Follow-up for " + reply);
            Assert.That(loaded.Current.Text, Does.Contain(keyword));

            var result = loaded.Capture();
            Assert.That(loaded.Memory.VisitedBank, Is.EqualTo(original.Memory.VisitedBank));
            Assert.That(loaded.Memory.ExperienceId, Is.EqualTo(original.Memory.ExperienceId));
            Assert.That(loaded.Memory.SourceFor("lada"), Is.EqualTo(expectedSource));
            Assert.That(loaded.Memory.SourceFor("other"), Is.Null);
            Assert.That(result.disclosures.Length, Is.EqualTo(expectedSource == null ? 0 : 1));
            Assert.That(result.history.Count(t => t.isMessage), Is.EqualTo(1), "Message count for " + reply);
            Assert.That(result.history.Select(t => t.lineId),
                Is.EqualTo(new[] { "bank.question", branch + ".reaction", branch + ".message" }));
            Assert.That(result.history[1].replyId, Is.EqualTo(reply));
            Assert.That(result.history[2].isMessage, Is.True);
            return loaded;
        }

        [Test]
        public void NewSlotInstanceCanReadTheQuestionAndRestoreFocus()
        {
            slot.Write(session, "ask_sketch");
            Assert.That(session.TrySelect(0, "share_sunset"));
            var loaded = new DialogueSlot(folder, story, "lada").Load(out var focus);
            Assert.That(focus, Is.EqualTo("ask_sketch"));
            Assert.That(loaded.Current.Replies[1].Id, Is.EqualTo(focus));
            Assert.That(loaded.Memory.SourceFor("lada"), Is.Null);
            Assert.That(loaded.TrySelect(0, focus));
            Assert.That(loaded.TryAdvance(1));
            Assert.That(loaded.Current.LineId, Is.EqualTo("sketch.message"));
        }

        [Test]
        public void ARejectedWriteKeepsThePreviousSlotAndCleansUp()
        {
            slot.Write(session, "share_sunset");
            var wrong = new InkSession(story, BankMemory.Daytime, "other");
            Assert.Throws<InvalidDataException>(() => slot.Write(wrong, "mention_visit"));
            Assert.That(slot.Load(out _).Memory.SawSunset);
            Assert.That(Directory.GetFiles(folder, "*.tmp"), Is.Empty);
            Assert.That(slot.HasBackup, Is.False);
        }

        [Test]
        public void DamagedPrimaryDoesNotEraseItsBackup()
        {
            slot.Write(session, "share_sunset");
            Assert.That(session.TrySelect(0, "share_sunset"));
            slot.Write(session, "next");
            Assert.That(session.TryAdvance(1));
            slot.Write(session, "restart");
            Assert.That(slot.Load(out _).Current.LineId, Is.EqualTo("sunset.message"));
            File.WriteAllText(Path.Combine(folder, "quick.json"), "{");
            Assert.Throws<InvalidDataException>(() => slot.Load(out _));
            Assert.That(slot.Load(out _, true).Current.LineId, Is.EqualTo("sunset.reaction"));
            slot.Write(session, "restart");
            Assert.That(slot.Load(out _, true).Current.LineId, Is.EqualTo("sunset.reaction"));
        }

        [Test]
        public void DifferentStoryRevisionCannotConsumeOrChangeTheSave()
        {
            slot.Write(session, "share_sunset");
            var other = new DialogueSlot(folder, story + " ", "lada");
            Assert.Throws<InvalidDataException>(() => other.Load(out _));
            Assert.That(slot.Load(out _).Current.Text, Is.EqualTo(session.Current.Text));
        }
    }
}
