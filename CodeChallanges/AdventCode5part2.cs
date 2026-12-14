using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

Func<long, long>[] buttons = [.. File.ReadAllText("inputAC5.txt")
    .Split([' ', ',', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
    .Select<string, Func<long, long>>(t =>
    {
        var b = t.Trim().Trim('[', ']');
        Func<long, long> op = b switch
        {
            "bksp" => n => n / 10,
            "oct"  => n => Convert.ToInt64(Convert.ToString(n, 8)),
            ['*', .. var x] => n => n * long.Parse(x),
            ['/', .. var x] => n => n / long.Parse(x),
            ['+', .. var x] => n => n + long.Parse(x),
            ['-', .. var x] => n => n - long.Parse(x),
            var s when s.Contains("->") => n =>
            {
                var p = s.Split("->");
                return long.Parse(n.ToString().Replace(p[0].Trim(), p[1].Trim()));
            },
            _ => n => long.Parse($"{n}{b}")
        };
        return n => op(n) is >= 0 and <= 9999 ? op(n) : n;
    })];

HashSet<long> seen = [0L], frontier = [0L];
while (frontier.Count > 0)
    seen.UnionWith(frontier = [.. from n in frontier from b in buttons let x = b(n) where seen.Add(x) select x]);

Console.WriteLine(seen.Sum());
