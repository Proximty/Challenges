using System;
using System.IO;
using System.Linq;

const string colors = "roygbv";
string program = File.ReadAllText("inputAC.txt").Trim();
var pool = program.ToList();
char current = 'r';

int Dist(char from, char to) =>
    (colors.IndexOf(to) - colors.IndexOf(from) + 6) % 6 is var d && d == 0 ? 6 : d;

long totalDistance = program
    .Select(_ =>
    {
        char next = pool.OrderByDescending(c => Dist(current, c)).First();
        int step = Dist(current, next);
        pool.Remove(next);
        current = next;
        return (long)step;
    })
    .Sum();

Console.WriteLine(totalDistance);

