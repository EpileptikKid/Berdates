using System;
using System.Collections.Generic;
using Berdates.Core;
using Ink.Runtime;

namespace Berdates.Adapters
{
    public sealed class InkSession : IStorySession
    {
        private readonly Story story;
        public DialogueFrame Current { get; private set; }

        public InkSession(string json)
        {
            story = new Story(json);
            Current = ReadLine(0);
        }

        public bool TrySelect(int revision, string choiceId)
        {
            int index = Current.FindReply(revision, choiceId);
            if (index < 0)
                return false;

            story.ChooseChoiceIndex(index);
            Current = ReadLine(revision + 1);
            return true;
        }

        public bool TryAdvance(int revision)
        {
            if (revision != Current.Revision || !Current.CanAdvance)
                return false;

            Current = ReadLine(revision + 1);
            return true;
        }

        private DialogueFrame ReadLine(int revision)
        {
            string text = story.Continue().Trim();
            var tags = story.currentTags;
            var replies = new List<Reply>();
            foreach (var option in story.currentChoices)
                replies.Add(new Reply(Tag(option.tags, "id:"), option.text.Trim()));

            return new DialogueFrame(revision, Tag(tags, "id:"), text, Tag(tags, "speaker:"),
                tags.Contains("message"), story.canContinue, replies);
        }

        private static string Tag(List<string> tags, string prefix)
        {
            string value = null;
            if (tags != null)
                foreach (var tag in tags)
                    if (tag.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        if (value != null)
                            throw new FormatException("Duplicate tag " + prefix);
                        value = tag.Substring(prefix.Length).Trim();
                    }

            return value ?? throw new FormatException("Missing Ink tag " + prefix);
        }
    }
}
