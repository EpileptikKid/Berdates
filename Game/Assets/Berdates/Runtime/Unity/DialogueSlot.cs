using System;
using System.IO;
using System.Text;
using Berdates.Adapters;
using UnityEngine;

namespace Berdates.Unity
{
    // A single manual slot for the First Encounter sample. Only the player can replace it.
    public sealed class DialogueSlot
    {
        [Serializable]
        private sealed class Save
        {
            public string gameVersion;
            public string contentSetId;
            public string slotId;
            public long writeNumber;
            public string focus;
            public DialogueSnapshot dialogue;
        }

        [Serializable]
        private sealed class Envelope
        {
            public string checksum;
            public string payload;
        }

        private const string Content = "sample.first-encounter";
        private const string Slot = "quick";
        // Only the wording of mention_visit changed in BD-026. Ink paths and variables are identical.
        private const string NoonVisitRevision = "IBb5Hnly6AgUrBOQYcV+pEQqzNpqoSzOyZ06bdaCavE=";
        private const string AnyTimeVisitRevision = "O/r1ocPG50vbsHKQ9PAkEgqv4uwxK44rzxlryxL15tY=";
        private readonly string folder;
        private readonly string path;
        private readonly string storyJson;
        private readonly string companionId;
        private string Backup => path + ".bak";
        public bool HasBackup => File.Exists(Backup);

        public DialogueSlot(string folder, string storyJson, string companionId)
        {
            this.folder = folder;
            this.storyJson = storyJson;
            this.companionId = companionId;
            path = Path.Combine(folder, Slot + ".json");
        }

        public void Write(InkSession session, string focus)
        {
            var save = new Save
            {
                gameVersion = Application.version,
                contentSetId = Content,
                slotId = Slot,
                writeNumber = DateTime.UtcNow.Ticks,
                focus = focus,
                dialogue = session.Capture()
            };
            string payload = JsonUtility.ToJson(save);
            string json = JsonUtility.ToJson(new Envelope
            {
                payload = payload, checksum = DialogueSnapshot.Fingerprint(payload)
            });

            Directory.CreateDirectory(folder);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                Read(temporary, out _);
                if (!File.Exists(path))
                {
                    File.Move(temporary, path);
                    return;
                }

                // Never rotate a damaged primary over a good backup.
                string backup = Backup;
                try { Read(path, out _); }
                catch (InvalidDataException) { backup = null; }
                File.Replace(temporary, path, backup);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public InkSession Load(out string focus, bool backup = false) =>
            Read(backup ? Backup : path, out focus);

        private InkSession Read(string file, out string focus)
        {
            string json = File.ReadAllText(file, Encoding.UTF8);
            try
            {
                var envelope = JsonUtility.FromJson<Envelope>(json);
                if (string.IsNullOrEmpty(envelope?.payload) ||
                    envelope.checksum != DialogueSnapshot.Fingerprint(envelope.payload))
                    throw new FormatException("Incorrect save checksum.");
                var save = JsonUtility.FromJson<Save>(envelope.payload);
                if (save == null || save.contentSetId != Content || save.slotId != Slot || save.writeNumber <= 0)
                    throw new FormatException("Unexpected save header.");
                if (save.dialogue?.storyRevision == NoonVisitRevision &&
                    DialogueSnapshot.Fingerprint(storyJson) == AnyTimeVisitRevision)
                    save.dialogue.storyRevision = AnyTimeVisitRevision;
                var candidate = InkSession.Restore(storyJson, companionId, save.dialogue);
                focus = save.focus;
                return candidate;
            }
            catch (Exception error) when (!(error is OutOfMemoryException))
            {
                // Ink and JsonUtility report malformed input with different exception types.
                throw new InvalidDataException("Cannot restore this dialogue.", error);
            }
        }
    }
}
