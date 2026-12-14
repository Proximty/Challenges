using System;
using System.IO;
using System.Linq;

var s = string.Concat(File.ReadAllLines("inputAC4.txt").Select(l => l.Trim()));

Console.WriteLine(Enumerable.Range(1, s.Length).First(p =>
    s.Select((c, i) => (c, i)).Where(t => t.c != '?')
     .GroupBy(t => t.i % p).All(g => g.Select(t => t.c).Distinct().Count() == 1)));