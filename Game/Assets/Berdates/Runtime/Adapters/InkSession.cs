using System;
using System.Collections.Generic;
using Berdates.Core;
using Ink.Runtime;

namespace Berdates.Adapters
{
    public sealed class InkSession : IStorySession
    {
        private readonly string storyJson;
        private readonly string companionId;
        private Story story;
        private (DialogueFrame Frame, BankMemory Memory) committed;
        public DialogueFrame Current => committed.Frame;
        public BankMemory Memory => committed.Memory;
        public string LastError { get; private set; }

        public InkSession(string json, BankMemory walk, string companionId)
        {
            if (string.IsNullOrWhiteSpace(companionId))
                throw new ArgumentException("Missing companion.", nameof(companionId));
            if (walk == null) throw new ArgumentNullException(nameof(walk));
            this.companionId = companionId;
            storyJson = json;
            story = new Story(json);
            story.variablesState["visited_bank"] = walk.VisitedBank;
            story.variablesState["saw_sunset"] = walk.SawSunset;
            committed = (ReadLine(0, walk), walk);
        }

        public bool TrySelect(int revision, string choiceId)
        {
            LastError = null;
            int index = Current.FindReply(revision, choiceId);
            return index >= 0 && TryStep(index);
        }

        public bool TryAdvance(int revision)
        {
            LastError = null;
            return revision == Current.Revision && Current.CanAdvance && TryStep(null);
        }

        private bool TryStep(int? replyIndex)
        {
            // ChooseChoiceIndex and Continue mutate Ink before we can validate the next frame.
            var checkpoint = story.state.ToJson();
            try
            {
                var memory = Memory;
                if (replyIndex.HasValue)
                {
                    var reply = Current.Replies[replyIndex.Value];
                    if (reply.Id == "share_sunset")
                        memory = memory.ShareSunset(companionId, Current.LineId + "/" + reply.Id);
                    story.ChooseChoiceIndex(replyIndex.Value);
                }

                var next = ReadLine(Current.Revision + 1, memory);
                committed = (next, memory);
                return true;
            }
            catch (Exception error)
            {
                // A failed Continue can leave errors on the runtime. Load the saved position
                // on a clean story without reading another line or replaying the choice.
                var restored = new Story(storyJson);
                restored.state.LoadJson(checkpoint);
                story = restored;
                if (!(error is StoryException || error is FormatException ||
                      error is ArgumentException || error is InvalidOperationException))
                    throw;

                LastError = Current.LineId + ": " + error.Message;
                return false;
            }
        }

        private DialogueFrame ReadLine(int revision, BankMemory memory)
        {
            // Ink may look ahead while reading the reaction. Use the same snapshot as the frame.
            story.variablesState["told_companion"] = memory.SourceFor(companionId) != null;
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
