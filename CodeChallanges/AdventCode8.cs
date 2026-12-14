using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// 1. Lees input.txt uit
var config = File.ReadAllLines("inputAC8.txt")
    .Where(line => !string.IsNullOrWhiteSpace(line) && line.Contains(':'))
    .Select(line => line.Split(':', 2))
    .ToDictionary(
        parts => parts[0].Trim(),
        parts => parts[1].Trim(),
        StringComparer.OrdinalIgnoreCase
    );

string seed = config["Seed"];
long passwordStart = long.Parse(config["Password start"]) + 100_000_000_000_000L;
int passwordLength = int.Parse(config["Password length"]);

long requiredLength = passwordStart - 1 + passwordLength;

// 2. Bouw alleen de lijst met lengtes per stap op (zonder de string echt te maken)
// Elke entry bevat: (step N, startIndex van nieuw blok, eindIndex exclusief)
var steps = new List<(long Step, long Start, long End)>();
long currentLength = seed.Length;
long step = 1;

while (currentLength < requiredLength)
{
    if (step - 1 + step > currentLength)
        throw new InvalidOperationException($"Seed te kort voor stap {step}.");

    steps.Add((step, currentLength, currentLength + step));
    currentLength += step;
    step++;
}

// 3. Functie die één 0-based index terugrekent naar de oorspronkelijke seed
char ResolveCharAt(long targetIndex)
{
    // Zoek via binary search de stap waarin targetIndex is toegevoegd
    int stepIdx = steps.Count - 1;
    long idx = targetIndex;

    while (idx >= seed.Length)
    {
        // Zoek de stap waar Start <= idx < End
        int low = 0, high = stepIdx;
        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            if (idx < steps[mid].Start)
                high = mid - 1;
            else if (idx >= steps[mid].End)
                low = mid + 1;
            else
            {
                stepIdx = mid;
                break;
            }
        }

        var (n, start, _) = steps[stepIdx];
        long offset = idx - start;
        // Spiegel terug naar de bronpositie in stap n
        idx = (n - 1) + (n - 1 - offset);
        stepIdx--;
    }

    return seed[(int)idx];
}

// 4. Haal met LINQ alle letters van het wachtwoord op
string password = new string(
    Enumerable.Range(0, passwordLength)
        .Select(offset => ResolveCharAt(passwordStart - 1 + offset))
        .ToArray()
);

Console.WriteLine($"Part 2 Password: {password}");
