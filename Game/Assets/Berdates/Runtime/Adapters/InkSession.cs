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
        private readonly string runId;
        private readonly bool usesBankFacts;
        private readonly List<DialogueSnapshot.Turn> history = new List<DialogueSnapshot.Turn>();
        private Story story;
        private (DialogueFrame Frame, BankMemory Memory) committed;
        public DialogueFrame Current => committed.Frame;
        public BankMemory Memory => committed.Memory;
        public string LastError { get; private set; }

        private InkSession(string json, string companionId, string runId, bool usesBankFacts = true)
        {
            if (string.IsNullOrWhiteSpace(companionId))
                throw new ArgumentException("Missing companion.", nameof(companionId));
            this.companionId = companionId;
            this.runId = runId;
            this.usesBankFacts = usesBankFacts;
            storyJson = json;
            story = new Story(json);
        }

        public InkSession(string json, BankMemory walk, string companionId)
            : this(json, companionId, Guid.NewGuid().ToString("N"))
        {
            if (walk == null) throw new ArgumentNullException(nameof(walk));
            story.variablesState["visited_bank"] = walk.VisitedBank;
            story.variablesState["saw_sunset"] = walk.SawSunset;
            Commit(ReadLine(0, walk), walk, null);
        }

        public static IStorySession OpenIntroduction(string json, string companionId)
        {
            var session = new InkSession(json, companionId, Guid.NewGuid().ToString("N"), usesBankFacts: false);
            var memory = BankMemory.Skipped;
            session.Commit(session.ReadLine(0, memory), memory, null);
            return session;
        }

        public DialogueSnapshot Capture() => new DialogueSnapshot
        {
            schemaVersion = DialogueSnapshot.Schema,
            storyRevision = DialogueSnapshot.Fingerprint(storyJson),
            runId = runId,
            companionId = companionId,
            visitedBank = Memory.VisitedBank,
            experienceId = Memory.ExperienceId,
            disclosures = Memory.CaptureDisclosures(),
            inkState = story.state.ToJson(),
            revision = Current.Revision,
            history = history.ToArray()
        };

        public static InkSession Restore(string json, string companionId, DialogueSnapshot snapshot)
        {
            if (snapshot == null || snapshot.schemaVersion != DialogueSnapshot.Schema ||
                snapshot.storyRevision != DialogueSnapshot.Fingerprint(json) ||
                snapshot.companionId != companionId || !Guid.TryParseExact(snapshot.runId, "N", out _))
                throw new FormatException("Incompatible dialogue snapshot.");
            if (snapshot.history == null || snapshot.revision < 0 ||
                snapshot.history.Length != snapshot.revision + 1 || string.IsNullOrEmpty(snapshot.inkState))
                throw new FormatException("Incomplete dialogue snapshot.");

            var memory = BankMemory.Restore(snapshot.visitedBank, snapshot.experienceId, snapshot.disclosures);
            var session = new InkSession(json, companionId, snapshot.runId);
            session.story.state.LoadJson(snapshot.inkState);
            // Observe the loaded output. Neither Continue nor Commit may run during restore.
            var frame = session.CurrentOutput(snapshot.revision);
            var last = snapshot.history[snapshot.revision];
            var vars = session.story.variablesState;
            if (last.lineId != frame.LineId || last.text != frame.Text || last.speaker != frame.Speaker ||
                last.isMessage != frame.IsMessage || !Equals(vars["visited_bank"], memory.VisitedBank) ||
                !Equals(vars["saw_sunset"], memory.SawSunset) ||
                !Equals(vars["told_companion"], memory.SourceFor(companionId) != null))
                throw new FormatException("Ink, history and memory disagree.");

            session.history.AddRange(snapshot.history);
            session.committed = (frame, memory);
            return session;
        }

        private void Commit(DialogueFrame frame, BankMemory memory, Reply reply)
        {
            history.Add(new DialogueSnapshot.Turn
            {
                lineId = frame.LineId, speaker = frame.Speaker, text = frame.Text,
                isMessage = frame.IsMessage, replyId = reply?.Id, replyText = reply?.Text
            });
            committed = (frame, memory);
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
                Reply reply = null;
                if (replyIndex.HasValue)
                {
                    reply = Current.Replies[replyIndex.Value];
                    if (usesBankFacts && reply.Id == "share_sunset")
                        memory = memory.ShareSunset(companionId, Current.LineId + "/" + reply.Id);
                    story.ChooseChoiceIndex(replyIndex.Value);
                }

                var next = ReadLine(Current.Revision + 1, memory);
                Commit(next, memory, reply);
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
            if (usesBankFacts)
                story.variablesState["told_companion"] = memory.SourceFor(companionId) != null;
            story.Continue();
            return CurrentOutput(revision);
        }

        private DialogueFrame CurrentOutput(int revision)
        {
            string text = story.currentText.Trim();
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
