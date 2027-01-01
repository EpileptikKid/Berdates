using System;
using System.Security.Cryptography;
using System.Text;
using Berdates.Core;

namespace Berdates.Adapters
{
    // Plain data only. Ink's saved output stream also contains the current line and pending choices.
    [Serializable]
    public sealed class DialogueSnapshot
    {
        [Serializable]
        public struct Turn
        {
            public string lineId;
            public string speaker;
            public string text;
            public bool isMessage;
            public string replyId;
            public string replyText;
        }

        public const int Schema = 1;
        public int schemaVersion;
        public string storyRevision;
        public string runId;
        public string companionId;
        public bool visitedBank;
        public string experienceId;
        public BankMemory.Disclosure[] disclosures;
        public string inkState;
        public int revision;
        public Turn[] history;

        public static string Fingerprint(string value)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
    }
}
