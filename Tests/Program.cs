using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO;
using Berdates.Core;

internal static class Program
{
    static void Check(bool valid, string test)
    {
        if (!valid) throw new Exception(test);
        Console.WriteLine("PASS " + test);
    }

    // These are frozen outputs of the Windows player, not freshly generated expectations.
    static JsonElement ReadSlot(string name)
    {
        string path = $"Tests/Fixtures/FirstEncounter/v1/{name}.json";
        using var file = JsonDocument.Parse(File.ReadAllText(path));
        var payload = file.RootElement.GetProperty("payload").GetString();
        var checksum = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        if (checksum != file.RootElement.GetProperty("checksum").GetString())
            throw new InvalidDataException($"Invalid checksum in {path}");
        using var save = JsonDocument.Parse(payload);
        if (save.RootElement.GetProperty("contentSetId").GetString() != "sample.first-encounter")
            throw new InvalidDataException($"Wrong content set in {path}");
        return save.RootElement.GetProperty("dialogue").Clone();
    }

    static void CheckSlots(BankMemory walk)
    {
        var question = ReadSlot("question");
        var run = question.GetProperty("runId").GetString();
        var story = question.GetProperty("storyRevision").GetString();
        Check(Guid.TryParseExact(run, "N", out _) && !string.IsNullOrEmpty(story)
            && question.GetProperty("visitedBank").GetBoolean() == walk.VisitedBank
            && question.GetProperty("experienceId").GetString() == walk.ExperienceId
            && question.GetProperty("disclosures").GetArrayLength() == 0
            && question.GetProperty("history").GetArrayLength() == 1
            && question.GetProperty("history")[0].GetProperty("lineId").GetString() == "bank.question",
            "T1: saved question retains the private observation");

        foreach (var (branch, reply, expected) in new[] {
            ("sketch", "ask_sketch", walk),
            ("sunset", "share_sunset", walk.ShareSunset("lada", "bank.question/share_sunset"))
        })
        {
            var saved = ReadSlot(branch);
            var entries = saved.GetProperty("disclosures").Deserialize<BankMemory.Disclosure[]>(
                new JsonSerializerOptions { IncludeFields = true });
            var actual = BankMemory.Restore(saved.GetProperty("visitedBank").GetBoolean(),
                saved.GetProperty("experienceId").GetString(), entries);
            var turns = saved.GetProperty("history");
            Check(saved.GetProperty("runId").GetString() == run
                && saved.GetProperty("storyRevision").GetString() == story
                && saved.GetProperty("companionId").GetString() == "lada"
                && actual.ExperienceId == expected.ExperienceId
                && actual.SourceFor("lada") == expected.SourceFor("lada")
                && entries.Length == expected.CaptureDisclosures().Length
                && turns.GetArrayLength() == 2
                && turns[1].GetProperty("replyId").GetString() == reply
                && turns[1].GetProperty("lineId").GetString() == branch + ".reaction",
                "T1: Windows reaction and knowledge match Core for " + reply);
        }
    }

    static void CheckContacts()
    {
        var book = new ContactBook();
        var entries = book.Entries;
        Check(entries.Count == 0 && book.TryAdd("lada", "Лада") && entries["lada"] == "Лада",
            "A completed introduction adds a named contact");
        Check(!book.TryAdd("lada", "Дівчина з альбомом") && entries.Count == 1 && entries["lada"] == "Лада",
            "Repeated contact keeps the original entry");
        Check(book.TryAdd("another", "Лада") && entries.Count == 2, "Contact identity is independent of the name");
        Check(new ContactBook().Entries.Count == 0, "A new walk has its own contacts");
    }

    static void CheckChat()
    {
        var book = new ContactBook();
        ContactChat Open(string location) => new ContactChat(book.Entries, "lada", "Hello", location, "Look west");
        bool Rejected(string location)
        {
            try { Open(location); return false; }
            catch (ArgumentException) { return true; }
        }

        book.TryAdd("another", "Лада");
        Check(Rejected("promenade"), "A matching name does not unlock a stranger's chat");
        book.TryAdd("lada", "Лада");
        Check(Rejected(" "), "A recommendation requires a location");
        var chat = Open("promenade");
        Check(chat.PersonId == "lada" && chat.Name == book.Entries["lada"] && chat.Greeting == "Hello"
            && chat.LocationId == "promenade" && chat.Tip == "Look west" && book.Entries.Count == 2,
            "A chat associates the tip with the existing contact and place");
    }

    static void CheckBankWalk()
    {
        var walk = new BankWalk();
        walk.Observe(1, false, true, 1, true, 2);
        Check(!walk.Memory.VisitedBank && walk.SunsetCount == 0, "P1: an open view from the street is not a bank visit");
        walk.Observe(1, true, false, 1, true, 2);
        var visit = walk.Memory;
        Check(visit.VisitedBank && !visit.SawSunset, "P1: visit by day without an observation");
        walk.Observe(1, true, true, -1, true, 2);
        walk.Observe(1, true, true, .8f, true, 2);
        walk.Observe(1, true, true, 1, false, 2);
        Check(walk.Memory == visit, "P1: wrong direction, peripheral or blocked view");
        void Watch(double seconds, long day = 1) => walk.Observe(day, true, true, .95f, true, seconds);
        Watch(.5);
        walk.Observe(1, true, true, -1, true, .01);
        Watch(.5);
        walk.StopWatching();
        Watch(.5);
        walk.Observe(1, false, true, 1, true, .01);
        Watch(.5);
        Check(walk.Memory == visit, "P1: turning away, interruption and leaving reset dwell");
        Watch(.25);
        var first = walk.Memory;
        Check(first.ExperienceId == "bank.sunset.day1" && first.SourceFor("lada") == null &&
            !visit.SawSunset, "P1: steady gaze creates a private memory and preserves the visit snapshot");
        walk.Observe(1, false, false, -1, false, 1);
        Watch(2);
        Check(walk.Memory == first && walk.SunsetCount == 1, "P1: returning on the same evening keeps the exact experience");
        walk.Observe(2, true, false, 1, true, 2);
        Check(walk.Memory == first, "P1: a later daytime visit cannot erase the observation");
        Watch(.5, 2);
        Watch(.5, 3);
        Check(walk.Memory == first, "P1: dwell does not carry to a different evening");
        Watch(.25, 3);
        Check(walk.Memory.ExperienceId == "bank.sunset.day3" && walk.SunsetCount == 2 &&
            first.ExperienceId == "bank.sunset.day1", "P1: a new evening gets its own experience");
    }

    static void CheckClock()
    {
        var clock = new WorldClock();
        clock.Advance(.00625);
        clock.TogglePace();
        clock.Advance(.00625);
        Check(clock.TotalSeconds == 1 && clock.MinutesPerDay == 24, "P2: keep fractional time across pace changes");
        clock.AdvanceTo(WorldClock.SecondsPerDay - 1);
        clock.Advance(.015);
        Check(clock.Day == 1 && clock.SecondOfDay == 86399, "P2: jump lands exactly on its target");
        clock.Advance(.002);
        Check(clock.Day == 2 && clock.SecondOfDay == 0, "P2: cross midnight once");
        foreach (int minutes in new[] { 12, 24 })
        {
            var day = new WorldClock();
            if (minutes == 24) day.TogglePace();
            for (int i = 0; i < minutes * 60 * 64; ++i) day.Advance(1d / 64);
            Check(day.TotalSeconds == 86400 && day.Day == 2, $"P2: full day in {minutes} minutes");
        }
        foreach (double value in new[] { -1, double.NaN, double.PositiveInfinity })
        {
            try { clock.Advance(value); throw new Exception("Accepted invalid elapsed time"); }
            catch (ArgumentOutOfRangeException) { }
        }
        try { clock.AdvanceTo(0); throw new Exception("Clock went backwards"); }
        catch (ArgumentOutOfRangeException) { }
        Check(clock.TotalSeconds == 86400, "P2: reject invalid clock input without mutation");
    }

    static void Main()
    {
        CheckClock();
        CheckBankWalk();
        CheckContacts();
        CheckChat();
        const string path = "Game/Assets/Berdates/Runtime/Core/Berdates.Core.asmdef";
        using var assembly = JsonDocument.Parse(File.ReadAllText(path));
        var settings = assembly.RootElement;
        Check(settings.GetProperty("noEngineReferences").GetBoolean()
            && settings.GetProperty("overrideReferences").GetBoolean()
            && settings.GetProperty("references").GetArrayLength() == 0
            && (!settings.TryGetProperty("precompiledReferences", out var libs)
                || libs.GetArrayLength() == 0), "Core assembly isolation");

        var options = new List<Reply> { new Reply("a", "Так"), new Reply("b", "Інакше") };
        DialogueFrame Frame(bool advance = false) =>
            new DialogueFrame(2, "test", "Їжак пам’ятає ґанок", "Іра", false, advance, options);

        var frame = Frame();
        Check(frame.FindReply(2, "b") == 1 && frame.FindReply(2, "b") == 1, "Repeatable ID lookup");
        Check(frame.FindReply(1, "a") < 0 && frame.FindReply(2, "z") < 0, "Stale or invalid command");
        var canSkip = true;
        try { Frame(true); }
        catch (ArgumentException) { canSkip = false; }
        Check(!canSkip, "Cannot skip a pending decision");

        options.Add(new Reply("b", "Ще раз"));
        Check(frame.Replies.Count == 2, "Snapshot independent of mutable input");
        var acceptsDuplicate = true;
        try { Frame(); }
        catch (ArgumentException) { acceptsDuplicate = false; }
        Check(!acceptsDuplicate, "Duplicate reply ID rejected");

        var skipped = BankMemory.Skipped;
        var daytime = BankMemory.Daytime;
        var privateView = BankMemory.ObservedSunset("bank.sunset.day1");
        CheckSlots(privateView);
        var shared = privateView.ShareSunset("lada", "first.story");
        Check(!skipped.VisitedBank && !skipped.SawSunset && skipped.SourceFor("lada") == null,
            "A: skipped the bank");
        Check(daytime.VisitedBank && !daytime.SawSunset && daytime.SourceFor("lada") == null,
            "B: visited without observing");
        Check(privateView.VisitedBank && privateView.SawSunset && privateView.SourceFor("lada") == null,
            "C: observation stays private in the original snapshot");
        Check(shared.VisitedBank && shared.SawSunset && shared.ExperienceId == privateView.ExperienceId
            && shared.SourceFor("lada") == "first.story" && shared.SourceFor("other") == null,
            "D: sharing informs only the recipient");
        Check(shared.ShareSunset("lada", "later.photo") == shared
            && shared.SourceFor("lada") == "first.story", "Repeated disclosure keeps its first source");
        var both = shared.ShareSunset("other", "second.story");
        Check(both.SourceFor("lada") == "first.story" && both.SourceFor("other") == "second.story"
            && BankMemory.ObservedSunset("bank.sunset.day2").SourceFor("lada") == null,
            "Knowledge is scoped to its recipient and experience");
        var disclosures = both.CaptureDisclosures();
        var restored = BankMemory.Restore(true, both.ExperienceId, disclosures);
        disclosures[0] = default;
        Check(restored.SourceFor("lada") == "first.story" && restored.SourceFor("other") == "second.story"
            && restored.ExperienceId == both.ExperienceId, "Restore preserves independent disclosures");
        var acceptedWithoutObservation = true;
        try { BankMemory.Restore(true, null, shared.CaptureDisclosures()); }
        catch (ArgumentException) { acceptedWithoutObservation = false; }
        Check(!acceptedWithoutObservation, "Restore rejects knowledge without an observation");
        foreach (var walk in new[] { skipped, daytime })
        {
            var rejected = false;
            try { walk.ShareSunset("lada", "invalid"); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "Cannot share a sunset without observing it, visited=" + walk.VisitedBank);
        }
    }
}
