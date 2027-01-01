using System;
using System.IO;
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
