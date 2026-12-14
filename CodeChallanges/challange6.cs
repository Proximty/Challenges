using System;
using System.Collections.Generic;
using System.IO;

var grid = File.ReadAllLines("input6.txt");
var seen = new HashSet<(int r, int c)>();
int r = 0, c = 0;

while (seen.Add((r, c)))
{
    (r, c) = grid[r][c] switch
    {
        '>' => (r, c + 1),
        '<' => (r, c - 1),
        '^' => (r - 1, c),
        'v' => (r + 1, c),
        _ => throw new Exception()
    };
}

Console.WriteLine($"{r + 1},{c + 1}");


