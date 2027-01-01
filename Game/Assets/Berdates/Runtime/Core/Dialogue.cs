using System;
using System.Collections.Generic;

namespace Berdates.Core
{
    public interface IStorySession
    {
        DialogueFrame Current { get; }
        // Only a failed story step has a diagnostic. Stale input is ignored silently.
        string LastError { get; }
        bool TrySelect(int revision, string choiceId);
        bool TryAdvance(int revision);
    }

    public sealed class Reply
    {
        public string Id { get; }
        public string Text { get; }

        public Reply(string id, string text)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("A reply requires an ID and text.");
            Id = id;
            Text = text;
        }
    }

    // Reading a frame never advances the story. Commands refer to this exact revision.
    public sealed class DialogueFrame
    {
        public int Revision { get; }
        public string LineId { get; }
        public string Text { get; }
        public string Speaker { get; }
        public bool IsMessage { get; }
        public bool CanAdvance { get; }
        public IReadOnlyList<Reply> Replies { get; }

        public DialogueFrame(int revision, string lineId, string text, string speaker,
            bool isMessage, bool canAdvance, IEnumerable<Reply> replies)
        {
            if (string.IsNullOrWhiteSpace(lineId) || string.IsNullOrWhiteSpace(text)
                || string.IsNullOrWhiteSpace(speaker))
                throw new ArgumentException("Incomplete dialogue line.");

            var snapshot = new List<Reply>(replies);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reply in snapshot)
                if (reply == null || !ids.Add(reply.Id))
                    throw new ArgumentException("Empty or duplicate reply.");

            if (canAdvance && snapshot.Count != 0)
                throw new ArgumentException("A choice cannot be skipped.");

            Revision = revision;
            LineId = lineId;
            Text = text;
            Speaker = speaker;
            IsMessage = isMessage;
            CanAdvance = canAdvance;
            Replies = snapshot.AsReadOnly();
        }

        public int FindReply(int revision, string id)
        {
            if (revision == Revision)
                for (int i = 0; i < Replies.Count; ++i)
                    if (Replies[i].Id == id)
                        return i;

            return -1;
        }
    }
}
