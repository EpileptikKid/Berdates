using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Berdates.Core
{
    // The walk owns this book. Phone and other views can only read it.
    public sealed class ContactBook
    {
        private readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
        public IReadOnlyDictionary<string, string> Entries { get; }

        public ContactBook()
        {
            Entries = new ReadOnlyDictionary<string, string>(names);
        }

        public bool TryAdd(string personId, string displayName)
        {
            if (string.IsNullOrWhiteSpace(personId) || string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("A contact requires a person ID and a display name.");
            return names.TryAdd(personId, displayName);
        }
    }
}
