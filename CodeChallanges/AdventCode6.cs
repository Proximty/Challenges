using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

var adj = File.ReadLines("inputAC6.txt")
    .Where(l => !string.IsNullOrWhiteSpace(l))
    .Select(l => l.Split('-', 2))
    .SelectMany(p => p[1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .SelectMany(v => new[]
        {
            (A: int.Parse(p[0].Trim()), B: int.Parse(v)),
            (A: int.Parse(v),           B: int.Parse(p[0].Trim()))
        }))
    .GroupBy(e => e.A, e => e.B)
    .ToDictionary(g => g.Key, g => g.ToHashSet());

while (adj.Count > 1)
{
    var outer = adj.Where(kv => kv.Value.Count <= 2).Select(kv => kv.Key).ToHashSet();
    adj = adj
        .Where(kv => !outer.Contains(kv.Key))
        .ToDictionary(kv => kv.Key, kv => kv.Value.Except(outer).ToHashSet());
}

Console.WriteLine(adj.Keys.Single());
