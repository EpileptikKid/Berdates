using System;
using System.Collections.Generic;

namespace Berdates.Core
{
    // FE-02 is one incoming greeting and a place recommendation. Neither schedules a meeting.
    public sealed class ContactChat
    {
        public string PersonId { get; }
        public string Name { get; }
        public string Greeting { get; }
        public string LocationId { get; }
        public string Tip { get; }

        public ContactChat(IReadOnlyDictionary<string, string> contacts, string personId, string greeting,
            string locationId, string tip)
        {
            if (!contacts.TryGetValue(personId, out var name))
                throw new ArgumentException("A chat requires a known contact.", nameof(personId));
            if (string.IsNullOrWhiteSpace(greeting) || string.IsNullOrWhiteSpace(locationId) || string.IsNullOrWhiteSpace(tip))
                throw new ArgumentException("Incomplete place recommendation.");

            PersonId = personId;
            Name = name;
            Greeting = greeting;
            LocationId = locationId;
            Tip = tip;
        }
    }
}
