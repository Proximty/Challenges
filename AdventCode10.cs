using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

string folderPath = @"c:\projecten\Challenges\CodeChallanges";
string inputPath = Path.Combine(folderPath, "inputAC10.txt");

if (!File.Exists(inputPath))
{
    Console.WriteLine($"Bestand niet gevonden op: {inputPath}");
    if (Directory.Exists(folderPath))
    {
        Console.WriteLine("Aanwezige bestanden in deze map:");
        foreach (var f in Directory.GetFiles(folderPath))
            Console.WriteLine(" - " + Path.GetFileName(f));
    }
    return;
}

string input = File.ReadAllText(inputPath);
long result = Solver.Solve(input);
Console.WriteLine(result);

record Point(int R, int C);

static class Solver
{
    static readonly (int dr, int dc)[] Dirs = [(-1, 0), (1, 0), (0, -1), (0, 1)];
    const int Inf = 1_000_000_000;

    public static long Solve(string puzzleInput)
    {
        var regions = puzzleInput
            .Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries);

        return regions
            .Select(SolveRegion)
            .Aggregate(1L, (acc, val) => acc * val);
    }

    static long SolveRegion(string regionText)
    {
        var grid = regionText
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        int rows = grid.Length;
        int cols = grid[0].Length;

        var coords =
            from r in Enumerable.Range(0, rows)
            from c in Enumerable.Range(0, cols)
            select new { Pos = new Point(r, c), Tile = grid[r][c] };

        var robots = coords
            .Where(x => x.Tile == '@')
            .Select(x => x.Pos)
            .ToList();

        var shelters = coords
            .Where(x => x.Tile == 'S')
            .Select(x => x.Pos)
            .ToList();

        var shelterIndex = shelters
            .Select((pos, idx) => (pos, idx))
            .ToDictionary(x => x.pos, x => x.idx);

        int rCount = robots.Count;
        int sCount = shelters.Count;
        int[,] cost = new int[rCount, sCount];

        for (int i = 0; i < rCount; i++)
            for (int j = 0; j < sCount; j++)
                cost[i, j] = Inf;

        foreach (var (start, rIdx) in robots.Select((pos, idx) => (pos, idx)))
        {
            var queue = new Queue<(Point Pos, int Dist)>();
            var visited = new HashSet<Point> { start };
            queue.Enqueue((start, 0));

            while (queue.Count > 0)
            {
                var (curr, dist) = queue.Dequeue();

                if (shelterIndex.TryGetValue(curr, out int sIdx))
                    cost[rIdx, sIdx] = dist;

                var nextSteps = Dirs
                    .Select(d => new Point(curr.R + d.dr, curr.C + d.dc))
                    .Where(next =>
                        next.R >= 0 && next.R < rows &&
                        next.C >= 0 && next.C < cols &&
                        grid[next.R][next.C] != '#' &&
                        visited.Add(next));

                foreach (var next in nextSteps)
                    queue.Enqueue((next, dist + 1));
            }
        }

        var memo = new Dictionary<(int RobotIdx, int UsedMask), int>();

        int Assign(int rIdx, int usedMask)
        {
            if (rIdx == rCount)
                return 0;

            var key = (rIdx, usedMask);
            if (memo.TryGetValue(key, out int cached))
                return cached;

            int best = Enumerable.Range(0, sCount)
                .Where(sIdx => (usedMask & (1 << sIdx)) == 0 && cost[rIdx, sIdx] < Inf)
                .Select(sIdx => cost[rIdx, sIdx] + Assign(rIdx + 1, usedMask | (1 << sIdx)))
                .DefaultIfEmpty(Inf)
                .Min();

            memo[key] = best;
            return best;
        }

        return Assign(0, 0);
    }
}
