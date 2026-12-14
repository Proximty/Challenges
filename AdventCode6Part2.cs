using System;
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

int n = (int)Math.Sqrt(adj.Count);
int c0 = adj.First(kv => kv.Value.Count == 2).Key;

// 1. Bovenste rij (r = 0) en linkerkolom (c = 0)
var top = Enumerable.Range(0, n - 2).Aggregate(
    new[] { c0, adj[c0].First() }.ToList(),
    (row, _) => { row.Add(adj[row[^1]].Single(x => x != row[^2] && adj[x].Count <= 3)); return row; });

var leftCol = Enumerable.Range(0, n - 2).Aggregate(
    new[] { c0, adj[c0].Single(x => x != top[1]) }.ToList(),
    (col, _) => { col.Add(adj[col[^1]].Single(x => x != col[^2] && adj[x].Count <= 3)); return col; });

// 2. Vul het volledige rooster rij voor rij
var grid = Enumerable.Range(1, n - 1).Aggregate(
    new[] { top }.ToList(),
    (rows, r) =>
    {
        rows.Add(Enumerable.Range(1, n - 1).Aggregate(
            new[] { leftCol[r] }.ToList(),
            (row, c) => { row.Add(adj[row[^1]].Intersect(adj[rows[r - 1][c]]).Single(x => x != rows[r - 1][c - 1])); return row; }));
        return rows;
    });

var coords = grid
    .SelectMany((row, r) => row.Select((id, c) => (id, r: (long)r, c: (long)c)))
    .ToDictionary(x => x.id, x => (x.r, x.c));

// 3. Exacte geheeltallige affiene afbeelding (pas op het einde delen door det)
var ((r1, c1), (r2, c2), (r3, c3)) = (coords[1], coords[2], coords[3]);
var ((x1, y1), (x2, y2), (x3, y3)) = ((47L, 30L), (29L, 59L), (56L, 35L));
var (dr2, dc2, dr3, dc3) = (r2 - r1, c2 - c1, r3 - r1, c3 - c1);
long det = dr2 * dc3 - dc2 * dr3;

var (r, c) = coords[2026];
long numA = (r - r1) * dc3 - (c - c1) * dr3;
long numB = dr2 * (c - c1) - dc2 * (r - r1);

long ansX = x1 + (numA * (x2 - x1) + numB * (x3 - x1)) / det;
long ansY = y1 + (numA * (y2 - y1) + numB * (y3 - y1)) / det;

Console.WriteLine($"{ansX},{ansY}");
