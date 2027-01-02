using System;
using System.Collections.Generic;
using Berdates.Adapters;
using Berdates.Core;
using Ink.UnityIntegration;
using UnityEngine;

namespace Berdates.Unity
{
    // The public sample has one introduction. Keep its visual assets and script together.
    public sealed class StreetIntroduction : ScriptableObject
    {
        [SerializeField] private string characterId;
        [SerializeField] private string contactName;
        [SerializeField] private string locationId;
        [SerializeField, TextArea] private string greeting;
        [SerializeField, TextArea] private string tip;
        [SerializeField] private InkFile story;
        [SerializeField] private Texture2D portrait;
        [SerializeField] private Texture2D backdrop;
        public Texture2D Portrait => portrait;
        public Texture2D Backdrop => backdrop;
        public string ContactName => contactName;

        public void ValidateFor(string character, string location)
        {
            if (characterId != character || locationId != location)
                throw new InvalidOperationException("Introduction does not match the person and street.");
            if (string.IsNullOrWhiteSpace(contactName) || string.IsNullOrWhiteSpace(greeting) || string.IsNullOrWhiteSpace(tip))
                throw new InvalidOperationException("Introduction needs a contact name, greeting and place tip.");
            if (portrait == null || backdrop == null || story == null || string.IsNullOrEmpty(story.storyJson))
                throw new InvalidOperationException("Introduction needs a portrait, backdrop and compiled story.");
        }

        public ContactChat FirstChat(IReadOnlyDictionary<string, string> contacts) =>
            new ContactChat(contacts, characterId, greeting, locationId, tip);

        public IStorySession Begin(string character, string location)
        {
            ValidateFor(character, location);
            return InkSession.OpenIntroduction(story.storyJson, characterId);
        }
    }
}
