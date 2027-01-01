using System;
using System.Collections.Generic;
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

    static void Main()
    {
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
