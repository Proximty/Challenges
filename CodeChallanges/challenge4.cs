using System;
using System.IO;
using System.Linq;

string pad = "input.txt";

int aantalZonderDubbeleLetters = File.ReadLines(pad)
    .Select(regel => regel.Trim())
    .Where(woord => woord.Length > 0)
    .Count(woord => woord
        .Select(char.ToUpperInvariant)
        .GroupBy(c => c)
        .All(groep => groep.Count() == 1));

Console.WriteLine($"Aantal woorden zonder dubbele letters: {aantalZonderDubbeleLetters}");
