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
    }
}
