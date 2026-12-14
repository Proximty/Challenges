using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

var rules = File.ReadLines("inputAC7.txt")
    .Where(line => !string.IsNullOrWhiteSpace(line))
    .Select(line => line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
    .Where(parts => parts.Length >= 4 && parts[1] == "is")
    .Select(parts => (Name: parts[0], Rhs: parts[2..]))
    .ToList();

var resolved = new Dictionary<string, (long X, long Y)>();

// 1. Eerst alle directe "NAME is at X,Y" regels laden met LINQ
foreach (var item in rules
    .Where(r => r.Rhs is ["at", _])
    .Select(r => (r.Name, Coord: TryParseCoord(r.Rhs[1], out var c) ? ((long X, long Y)?)c : null))
    .Where(x => x.Coord.HasValue))
{
    resolved.TryAdd(item.Name, item.Coord!.Value);
}

// 2. Iteratief met LINQ voorwaartse en omgekeerde regels oplossen tot er niets meer bijkomt
bool changed;
do
{
    changed = false;

    var newlyFound = rules
        .SelectMany(r => r.Rhs switch
        {
            // NAME is dx,dy from REF
            [var offStr, "from", var refName] when TryParseCoord(offStr, out var off) =>
                GetForwardFrom(r.Name, refName, off),

            // NAME is between A and B
            ["between", var a, "and", var b] =>
                GetForwardBetween(r.Name, a, b),

            _ => Enumerable.Empty<(string Key, (long X, long Y) Coord)>()
        })
        .Where(entry => !resolved.ContainsKey(entry.Key))
        .ToList();

    foreach (var entry in newlyFound)
    {
        if (resolved.TryAdd(entry.Key, entry.Coord))
            changed = true;
    }

} while (changed);

IEnumerable<(string Key, (long X, long Y) Coord)> GetForwardFrom(
    string name, string refName, (long X, long Y) off)
{
    // Vooruit: als refName bekend is -> name = refName + off
    if (resolved.TryGetValue(refName, out var r))
        yield return (name, (r.X + off.X, r.Y + off.Y));

    // Omgekeerd: als name bekend is -> refName = name - off
    if (resolved.TryGetValue(name, out var n))
        yield return (refName, (n.X - off.X, n.Y - off.Y));
}

IEnumerable<(string Key, (long X, long Y) Coord)> GetForwardBetween(
    string name, string a, string b)
{
    bool hasName = resolved.TryGetValue(name, out var n);
    bool hasA = resolved.TryGetValue(a, out var pA);
    bool hasB = resolved.TryGetValue(b, out var pB);

    // Vooruit: A en B bekend -> name = (A + B) / 2
    if (hasA && hasB)
        yield return (name, ((pA.X + pB.X) / 2, (pA.Y + pB.Y) / 2));

    // Omgekeerd: name en A bekend -> B = 2 * name - A
    if (hasName && hasA)
        yield return (b, (2 * n.X - pA.X, 2 * n.Y - pA.Y));

    // Omgekeerd: name en B bekend -> A = 2 * name - B
    if (hasName && hasB)
        yield return (a, (2 * n.X - pB.X, 2 * n.Y - pB.Y));
}

if (resolved.TryGetValue("SHOVEL", out var shovel))
    Console.WriteLine($"SHOVEL: {shovel.X},{shovel.Y}");

if (resolved.TryGetValue("X", out var giantX))
    Console.WriteLine($"X (via relaties): {giantX.X},{giantX.Y}");

// 3. Plot de punten met LINQ om de grote X te controleren
var pts = resolved.Values.ToList();
long minX = pts.Min(p => p.X), maxX = pts.Max(p => p.X);
long minY = pts.Min(p => p.Y), maxY = pts.Max(p => p.Y);

const int w = 70, h = 25;
var gridPts = pts
    .Select(p => (
        X: maxX == minX ? 0 : (int)((p.X - minX) * (w - 1) / (maxX - minX)),
        Y: maxY == minY ? 0 : (int)((p.Y - minY) * (h - 1) / (maxY - minY))
    ))
    .ToHashSet();

Console.WriteLine("\nPlot:");
var plot = Enumerable.Range(0, h)
    .Select(y => new string(Enumerable.Range(0, w).Select(x => gridPts.Contains((x, y)) ? '#' : '.').ToArray()));
Console.WriteLine(string.Join(Environment.NewLine, plot));

static bool TryParseCoord(string text, out (long X, long Y) coord)
{
    var parts = text.Split(',');
    if (parts.Length == 2 &&
        long.TryParse(parts[0], out var x) &&
        long.TryParse(parts[1], out var y))
    {
        coord = (x, y);
        return true;
    }
    coord = default;
    return false;
}
