using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

string fileName = "inputAC10.txt";
string scriptDir = Path.GetDirectoryName(GetScriptPath()) ?? Environment.CurrentDirectory;

string inputPath = new[]
{
    Path.Combine(scriptDir, fileName),
    Path.Combine(Environment.CurrentDirectory, fileName),
    Path.Combine(Environment.CurrentDirectory, "CodeChallanges", fileName),
    Path.Combine(AppContext.BaseDirectory, fileName)
}
.Select(Path.GetFullPath)
.Distinct()
.FirstOrDefault(File.Exists)
?? throw new FileNotFoundException(
    $"Kon '{fileName}' niet vinden. Scriptmap: {scriptDir} | Huidige map: {Environment.CurrentDirectory}");

Console.WriteLine($"Bestand geladen vanaf: {inputPath}");

string input = File.ReadAllText(inputPath);
long result = Solver.SolvePart2(input);
Console.WriteLine($"Resultaat Deel 2: {result}");

static string GetScriptPath([CallerFilePath] string path = "") => path;

readonly record struct Point(int R, int C);

sealed class RobotState : IEquatable<RobotState>
{
    public Point[] Positions { get; }
    private readonly int _hashCode;

    public RobotState(Point[] positions)
    {
        Positions = positions;
        var hc = new HashCode();
        for (int i = 0; i < positions.Length; i++)
            hc.Add(positions[i]);
        _hashCode = hc.ToHashCode();
    }

    public bool Equals(RobotState? other)
    {
        if (other is null || Positions.Length != other.Positions.Length)
            return false;

        for (int i = 0; i < Positions.Length; i++)
        {
            if (Positions[i] != other.Positions[i])
                return false;
        }
        return true;
    }

    public override bool Equals(object? obj) => Equals(obj as RobotState);
    public override int GetHashCode() => _hashCode;
}

static class Solver
{
    static readonly (int dr, int dc)[] Dirs = [(-1, 0), (1, 0), (0, -1), (0, 1)];

    public static long SolvePart2(string puzzleInput)
    {
        var regions = puzzleInput
            .Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries);

        return regions
            .Select((region, index) =>
            {
                long steps = SolveRegionPart2Fast(region);
                Console.WriteLine($"Regio {index + 1}: {steps} instructies");
                return steps;
            })
            .Aggregate(1L, (acc, val) => acc * val);
    }

    static long SolveRegionPart2Fast(string regionText)
    {
        var grid = regionText
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        int rows = grid.Length;
        int cols = grid[0].Length;

        var coords =
            from r in Enumerable.Range(0, rows)
            from c in Enumerable.Range(0, cols)
            select new { Pos = new Point(r, c), Tile = grid[r][c] };

        var startRobots = coords
            .Where(x => x.Tile == '@')
            .Select(x => x.Pos)
            .ToArray();

        var shelters = coords
            .Where(x => x.Tile == 'S')
            .Select(x => x.Pos)
            .ToList();

        // Multi-source BFS vanaf alle shelters voor kortste afstand per tegel
        int[,] distToNearestShelter = new int[rows, cols];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                distToNearestShelter[r, c] = int.MaxValue / 4;

        var shelterQueue = new Queue<(int R, int C, int Dist)>();
        foreach (var s in shelters)
        {
            distToNearestShelter[s.R, s.C] = 0;
            shelterQueue.Enqueue((s.R, s.C, 0));
        }

        while (shelterQueue.Count > 0)
        {
            var (r, c, d) = shelterQueue.Dequeue();
            foreach (var (dr, dc) in Dirs)
            {
                int nr = r + dr;
                int nc = c + dc;
                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && grid[nr][nc] != '#')
                {
                    if (distToNearestShelter[nr, nc] > d + 1)
                    {
                        distToNearestShelter[nr, nc] = d + 1;
                        shelterQueue.Enqueue((nr, nc, d + 1));
                    }
                }
            }
        }

        // Admissible heuristiek: in 1 broadcast-instructie beweegt elke robot hooguit 1 stap,
        // dus het minimum aantal resterende instructies is minstens het maximum van de afstanden.
        int Heuristic(Point[] positions)
        {
            int maxDist = 0;
            for (int i = 0; i < positions.Length; i++)
            {
                int d = distToNearestShelter[positions[i].R, positions[i].C];
                if (d > maxDist)
                    maxDist = d;
            }
            return maxDist;
        }

        var initial = new RobotState(startRobots);
        int initialH = Heuristic(initial.Positions);
        if (initialH == 0)
            return 0;

        var pq = new PriorityQueue<(RobotState State, int Steps), int>();
        var bestSteps = new Dictionary<RobotState, int> { [initial] = 0 };
        pq.Enqueue((initial, 0), initialH);

        while (pq.TryDequeue(out var current, out _))
        {
            var (state, steps) = current;

            if (bestSteps.TryGetValue(state, out int recorded) && recorded < steps)
                continue;

            foreach (var dir in Dirs)
            {
                var next = StepBroadcastFast(state.Positions, dir, grid, rows, cols);
                int nextSteps = steps + 1;

                if (bestSteps.TryGetValue(next, out int prevBest) && prevBest <= nextSteps)
                    continue;

                int h = Heuristic(next.Positions);
                if (h == 0)
                    return nextSteps;

                bestSteps[next] = nextSteps;
                pq.Enqueue((next, nextSteps), nextSteps + h);
            }
        }

        throw new InvalidOperationException("Geen geldige oplossing gevonden voor deze regio.");
    }

    static RobotState StepBroadcastFast(
        Point[] current,
        (int dr, int dc) dir,
        string[] grid,
        int rows,
        int cols)
    {
        int n = current.Length;
        var nextPos = new Point[n];
        Array.Copy(current, nextPos, n);

        // Robots kunnen elkaar opzij schuiven als een robot vooraan zelf ook kan bewegen
        var moved = new bool[n];
        bool changed;
        do
        {
            changed = false;
            for (int i = 0; i < n; i++)
            {
                if (moved[i])
                    continue;

                int nr = nextPos[i].R + dir.dr;
                int nc = nextPos[i].C + dir.dc;

                if (nr < 0 || nr >= rows || nc < 0 || nc >= cols || grid[nr][nc] == '#')
                    continue;

                var target = new Point(nr, nc);

                // Check of een andere robot nu op de doeltegel staat
                bool blockedByRobot = false;
                for (int j = 0; j < n; j++)
                {
                    if (i != j && nextPos[j] == target)
                    {
                        blockedByRobot = true;
                        break;
                    }
                }

                if (!blockedByRobot)
                {
                    nextPos[i] = target;
                    moved[i] = true;
                    changed = true;
                }
            }
        } while (changed);

        return new RobotState(nextPos);
    }
}
