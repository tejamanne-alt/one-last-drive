using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneLastDrive.Core;

// Dumps every spoken line in the game, one per row: key, speaker, how it is heard (voice: in the car or in person;
// radio: over Kessler's radio or the gangs' CB), where it comes from, and the words. voices.py voices each row once.
// Run: dotnet run --project tools/voices/script -- tools/voices/lines.tsv
public static class Program
{
    private static readonly Dictionary<string, (Speaker who, string text, string heard, List<string> where)> Rows =
        new Dictionary<string, (Speaker, string, string, List<string>)>();

    // Kessler, Bishop, Dr. Park, the Saints and the stations are heard over a radio, unless a comic page has them in the room.
    private static string Heard(Speaker who) =>
        who == Speaker.Kessler || who == Speaker.Bishop || who == Speaker.Park || who == Speaker.Radio ? "radio" : who == Speaker.Saint ? "cb" : "voice";

    private static void Add(Speaker who, string text, string where, string heard = null)
    {
        if (!Voicing.Speakable(text)) return;
        string key = Voicing.Key(who, text);
        if (!Rows.TryGetValue(key, out var row)) Rows[key] = row = (who, text, heard ?? Heard(who), new List<string>());
        if (!row.where.Contains(where)) row.where.Add(where);
    }

    public static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "lines.tsv";
        foreach (int n in LevelRegistry.Slice)
        {
            var def = LevelRegistry.Build(n);
            string page = "page" + n;
            foreach (var kv in def.Conversations)
                foreach (var l in kv.Value.Lines)
                {
                    Add(l.Who, l.Text, page + "/" + kv.Key);
                    if (l.Choices == null) continue;
                    // Cal says the answer picked (DialogueRunner.Choose); an action ("FLOOR IT") is not said.
                    foreach (var c in l.Choices)
                        if (Voicing.Said(c.Text)) Add(Speaker.Cal, c.Text, page + "/" + kv.Key + "/choice");
                }
            foreach (var l in def.Barks.All) Add(l.Who, l.Text, page + "/barks");
            foreach (var lm in def.Landmarks) Add(Speaker.June, lm.JuneLine, page + "/landmark");
            if (def.Panel != null)
            {
                Add(def.Panel.Who, def.Panel.Say, page + "/panel");
                Add(def.Panel.Who, def.Panel.SayInk, page + "/panel");
            }
            if (def.LightningEvery > 0f) foreach (var c in LevelSim.Counts) Add(Speaker.June, c, page + "/thunder");
            if (def.Watch != null)
            {
                // The watch read aloud: the time, then how they stand. Up to two hours past the page's span covers the
                // slowest run.
                for (int m = def.Watch.StartMin; m <= def.Watch.StartMin + def.Watch.SpanMin + 120; m++)
                    Add(Speaker.June, LevelSim.WatchClock(m), page + "/watch");
                foreach (var c in LevelSim.WatchCalls) Add(Speaker.June, c, page + "/watch");
            }
        }
        foreach (var kv in Cutscenes.All)
            foreach (var pg in kv.Value)
                foreach (var p in pg.Panels)
                {
                    Add(Speaker.Narrator, p.Caption, "comic/" + kv.Key);
                    foreach (var b in p.Balloons) Add(b.Who, b.Text, "comic/" + kv.Key, b.Radio ? Heard(b.Who) : "voice");
                }
        using (var w = new StreamWriter(path))
        {
            w.WriteLine("key\tspeaker\theard\twhere\ttext");
            foreach (var kv in Rows.OrderBy(r => r.Value.where[0]).ThenBy(r => r.Key))
                w.WriteLine($"{kv.Key}\t{kv.Value.who}\t{kv.Value.heard}\t{string.Join(",", kv.Value.where)}\t{kv.Value.text}");
        }
        Console.WriteLine($"{Rows.Count} lines to {path}");
        foreach (var g in Rows.Values.GroupBy(r => r.who)) Console.WriteLine($"  {g.Key}: {g.Count()}");
        return 0;
    }
}
