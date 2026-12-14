using System;
using System.IO;
using System.Linq;

var zwaarsteKolom = File.ReadAllLines("input5.txt")
    .Where(rij => !string.IsNullOrWhiteSpace(rij))
    .SelectMany(rij => rij
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select((waarde, index) => new { Kolom = index + 1, Getal = int.Parse(waarde) }))
    .GroupBy(item => item.Kolom)
    .Select(groep => new
    {
        Kolom = groep.Key,
        Som = groep.Sum(item => item.Getal)
    })
    .MaxBy(k => k.Som);

Console.WriteLine(zwaarsteKolom!.Kolom);
