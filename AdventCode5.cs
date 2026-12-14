using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

var tokens = File.ReadAllText("inputAC5.txt")
    .Split([' ', ',', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
    .Select(t => t.Trim().Trim('[', ']'));

Func<long, long> ToButton(string btn) => btn switch
{
    "bksp" => n => n / 10,
    "oct"  => n => Convert.ToInt64(Convert.ToString(n, 8)),
    _ when btn.StartsWith("*") => n => n * long.Parse(btn[1..]),
    _ when btn.StartsWith("/") => n => n / long.Parse(btn[1..]),
    _ when btn.StartsWith("+") => n => n + long.Parse(btn[1..]),
    _ when btn.StartsWith("-") => n => n - long.Parse(btn[1..]),
    _ when btn.Contains("->")  => n =>
    {
        var p = btn.Split("->");
        return long.Parse(n.ToString().Replace(p[0].Trim(), p[1].Trim()));
    },
    _ => n => long.Parse($"{n}{btn}")
};

var buttons = tokens.Select(ToButton).ToArray();

var sum = Enumerable.Range(0, 3)
    .Aggregate(
        new HashSet<long> { 0L },
        (seen, _) => seen.Union(seen.SelectMany(n => buttons.Select(b => b(n)))).ToHashSet()
    )
    .Sum();

Console.WriteLine(sum);

