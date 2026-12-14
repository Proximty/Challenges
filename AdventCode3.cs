using System;
using System.IO;
using System.Linq;

var lines = File.ReadAllLines("inputAC2.txt");

var trees = lines
    .SelectMany((row, y) => row.Select((ch, x) => (ch, x, y)))
    .Where(t => t.ch == '#')
    .Select(t => (t.x, t.y))
    .ToHashSet();

int squares = (
    from a in trees
    from b in trees
    where a != b
    let dx = b.x - a.x
    let dy = b.y - a.y
    where trees.Contains((b.x - dy, b.y + dx)) && trees.Contains((a.x - dy, a.y + dx))
    select 1
).Count() / 4;

Console.WriteLine(squares);
