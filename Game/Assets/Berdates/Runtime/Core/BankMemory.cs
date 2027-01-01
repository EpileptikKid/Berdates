using System;
using System.Collections.Generic;

namespace Berdates.Core
{
    // One walk, one possible observation. A new choice must leave the pre-choice snapshot intact.
    public sealed class BankMemory
    {
        public static BankMemory Skipped => new BankMemory(false, null);
        public static BankMemory Daytime => new BankMemory(true, null);

        public bool VisitedBank { get; }
        public string ExperienceId { get; }
        public bool SawSunset => ExperienceId != null;

        private readonly Dictionary<string, string> sources;

        private BankMemory(bool visitedBank, string experienceId, Dictionary<string, string> sources = null)
        {
            VisitedBank = visitedBank;
            ExperienceId = experienceId;
            this.sources = sources ?? new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public static BankMemory ObservedSunset(string experienceId)
        {
            if (string.IsNullOrWhiteSpace(experienceId))
                throw new ArgumentException("An observation needs an experience ID.", nameof(experienceId));
            return new BankMemory(true, experienceId);
        }

        // The first disclosure is the source of this character's knowledge of this experience.
        public string SourceFor(string characterId) =>
            sources.TryGetValue(characterId, out var source) ? source : null;

        [Serializable]
        public struct Disclosure
        {
            public string characterId;
            public string sourceEventId;
        }

        public Disclosure[] CaptureDisclosures()
        {
            var copy = new Disclosure[sources.Count];
            int i = 0;
            foreach (var pair in sources)
                copy[i++] = new Disclosure { characterId = pair.Key, sourceEventId = pair.Value };
            return copy;
        }

        public static BankMemory Restore(bool visitedBank, string experienceId, Disclosure[] disclosures)
        {
            if (disclosures == null) throw new ArgumentNullException(nameof(disclosures));
            if (string.IsNullOrEmpty(experienceId))
            {
                if (disclosures.Length != 0) throw new ArgumentException("Knowledge without an observation.");
                return visitedBank ? Daytime : Skipped;
            }
            if (!visitedBank || string.IsNullOrWhiteSpace(experienceId))
                throw new ArgumentException("Invalid sunset observation.");

            var restored = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in disclosures)
            {
                if (string.IsNullOrWhiteSpace(entry.characterId) || string.IsNullOrWhiteSpace(entry.sourceEventId))
                    throw new ArgumentException("Incomplete disclosure.");
                restored.Add(entry.characterId, entry.sourceEventId);
            }
            return new BankMemory(true, experienceId, restored);
        }

        public BankMemory ShareSunset(string characterId, string sourceEventId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("Missing recipient.", nameof(characterId));
            if (string.IsNullOrWhiteSpace(sourceEventId))
                throw new ArgumentException("Missing source event.", nameof(sourceEventId));
            if (!SawSunset)
                throw new InvalidOperationException("Cannot share an unobserved sunset.");
            if (sources.ContainsKey(characterId)) return this;

            var updated = new Dictionary<string, string>(sources, StringComparer.Ordinal)
            {
                [characterId] = sourceEventId
            };
            return new BankMemory(VisitedBank, ExperienceId, updated);
        }
    }
}
