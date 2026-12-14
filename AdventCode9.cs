using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

record Dir(int Dr, int Dc, string Name)
{
    public static readonly Dir Up    = new(-1,  0, "Up");
    public static readonly Dir Down  = new( 1,  0, "Down");
    public static readonly Dir Left  = new( 0, -1, "Left");
    public static readonly Dir Right = new( 0,  1, "Right");

    public static readonly Dir[] All = [Up, Down, Left, Right];

    public Dir Opposite =>
        this == Up ? Down :
        this == Down ? Up :
        this == Left ? Right : Left;
}

static class MainboardSolver
{
    private static readonly Dictionary<char, (Dir A, Dir B, long Cost)> Traces = new()
    {
        ['|'] = (Dir.Up,   Dir.Down,  2),
        ['-'] = (Dir.Left, Dir.Right, 3),
        ['F'] = (Dir.Down, Dir.Right, 5),
        ['7'] = (Dir.Down, Dir.Left,  7),
        ['L'] = (Dir.Up,   Dir.Right, 11),
        ['J'] = (Dir.Up,   Dir.Left,  13),
    };

    public static void Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "inputAC9.txt";
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"Bestand niet gevonden: {Path.GetFullPath(path)}");
            return;
        }

        char[][] initialGrid = File.ReadLines(path)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => line.ToCharArray())
            .ToArray();

        // --- PART 1 ---
        char[][] part1Grid = Clone(initialGrid);
        Propagate(part1Grid);
        Console.WriteLine($"Part 1 - Total print time: {CalculatePrintTime(part1Grid)}");

        // --- PART 2 ---
        Console.WriteLine("Part 2 - Zoeken naar enkele gesloten lus...");
        int totalTraceCells = initialGrid
            .SelectMany(row => row)
            .Count(ch => ch != '#');

        char[][]? part2Grid = SolveSingleLoop(Clone(part1Grid), totalTraceCells);

        if (part2Grid is not null)
        {
            Console.WriteLine($"Part 2 - Total print time: {CalculatePrintTime(part2Grid)}");
            File.WriteAllLines("output_part2.txt", part2Grid.Select(r => new string(r)));
        }
        else
        {
            Console.WriteLine("Part 2 - Geen geldige enkele gesloten lus gevonden.");
        }
    }

    private static char[][]? SolveSingleLoop(char[][] grid, int totalTraceCells)
    {
        if (!Propagate(grid))
            return null;

        if (HasDeadEndTrace(grid))
            return null;

        if (HasPrematureClosedLoop(grid, totalTraceCells))
            return null;

        var candidates = AllCoords(grid)
            .Where(p => grid[p.r][p.c] == '.')
            .Select(p => (p.r, p.c, Options: GetValidShapes(grid, p.r, p.c).ToList()))
            .OrderBy(x => x.Options.Count)
            .ToList();

        if (candidates.Count == 0)
            return IsSingleClosedLoop(grid, totalTraceCells) ? grid : null;

        var next = candidates[0];
        if (next.Options.Count == 0)
            return null;

        foreach (char shape in next.Options)
        {
            char[][] branch = Clone(grid);
            branch[next.r][next.c] = shape;

            var solved = SolveSingleLoop(branch, totalTraceCells);
            if (solved is not null)
                return solved;
        }

        return null;
    }

    // Controleert of een spoorvakje minder dan 2 mogelijke verbindingen over heeft
    private static bool HasDeadEndTrace(char[][] grid)
    {
        int rows = grid.Length, cols = grid[0].Length;

        return AllCoords(grid)
            .Where(p => Traces.ContainsKey(grid[p.r][p.c]))
            .Any(p =>
            {
                var (a, b, _) = Traces[grid[p.r][p.c]];
                var requiredDirs = new[] { a, b };

                int openSides = requiredDirs.Count(d =>
                {
                    int nr = p.r + d.Dr, nc = p.c + d.Dc;
                    if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) return false;
                    char nCh = grid[nr][nc];
                    if (nCh == '#') return false;
                    if (nCh == '.') return true;

                    var (nA, nB, _) = Traces[nCh];
                    return nA == d.Opposite || nB == d.Opposite;
                });

                return openSides < 2;
            });
    }

    private static bool Propagate(char[][] grid)
    {
        bool changed;

        do
        {
            changed = false;
            var updates = new List<(int r, int c, char shape)>();

            foreach (var (r, c) in AllCoords(grid).Where(p => grid[p.r][p.c] == '.'))
            {
                var options = GetValidShapes(grid, r, c).ToList();
                if (options.Count == 0) return false;
                if (options.Count == 1)
                    updates.Add((r, c, options[0]));
            }

            foreach (var (r, c, shape) in updates)
            {
                grid[r][c] = shape;
                changed = true;
            }
        } while (changed);

        return true;
    }

    private static IEnumerable<char> GetValidShapes(char[][] grid, int r, int c)
    {
        int rows = grid.Length, cols = grid[0].Length;
        bool InBounds(int nr, int nc) => nr >= 0 && nr < rows && nc >= 0 && nc < cols;

        return Traces.Keys.Where(shape =>
        {
            var (dirA, dirB, _) = Traces[shape];
            var ports = new HashSet<Dir> { dirA, dirB };

            return Dir.All.All(d =>
            {
                int nr = r + d.Dr, nc = c + d.Dc;
                bool weConnect = ports.Contains(d);

                if (!InBounds(nr, nc) || grid[nr][nc] == '#')
                    return !weConnect;

                char nCh = grid[nr][nc];
                if (nCh == '.')
                    return true;

                var (nA, nB, _) = Traces[nCh];
                bool neighborConnectsBack = nA == d.Opposite || nB == d.Opposite;
                return weConnect == neighborConnectsBack;
            });
        });
    }

    private static bool HasPrematureClosedLoop(char[][] grid, int totalTraceCells)
    {
        var visited = new HashSet<(int r, int c)>();

        foreach (var start in AllCoords(grid).Where(p => Traces.ContainsKey(grid[p.r][p.c])))
        {
            if (visited.Contains(start)) continue;

            var component = TraceComponent(grid, start.r, start.c, out bool isClosed);
            foreach (var cell in component) visited.Add(cell);

            if (isClosed && component.Count < totalTraceCells)
                return true;
        }

        return false;
    }

    private static bool IsSingleClosedLoop(char[][] grid, int totalTraceCells)
    {
        var first = AllCoords(grid).FirstOrDefault(p => Traces.ContainsKey(grid[p.r][p.c]));
        var component = TraceComponent(grid, first.r, first.c, out bool isClosed);
        return isClosed && component.Count == totalTraceCells;
    }

    private static HashSet<(int r, int c)> TraceComponent(char[][] grid, int sr, int sc, out bool isClosed)
    {
        var seen = new HashSet<(int r, int c)> { (sr, sc) };
        var queue = new Queue<(int r, int c)>();
        queue.Enqueue((sr, sc));
        isClosed = true;

        while (queue.Count > 0)
        {
            var (r, c) = queue.Dequeue();
            char ch = grid[r][c];
            if (!Traces.TryGetValue(ch, out var info))
            {
                isClosed = false;
                continue;
            }

            foreach (var d in new[] { info.A, info.B })
            {
                int nr = r + d.Dr, nc = c + d.Dc;
                if (nr < 0 || nr >= grid.Length || nc < 0 || nc >= grid[0].Length || grid[nr][nc] == '#' || grid[nr][nc] == '.')
                {
                    isClosed = false;
                    continue;
                }
                if (seen.Add((nr, nc)))
                    queue.Enqueue((nr, nc));
            }
        }

        return seen;
    }

    private static long CalculatePrintTime(char[][] grid) =>
        AllCoords(grid)
            .Where(p => Traces.ContainsKey(grid[p.r][p.c]))
            .Sum(p => Traces[grid[p.r][p.c]].Cost * (1L + p.r + 1000L * p.c));

    private static IEnumerable<(int r, int c)> AllCoords(char[][] grid) =>
        Enumerable.Range(0, grid.Length)
            .SelectMany(r => Enumerable.Range(0, grid[0].Length).Select(c => (r, c)));

    private static char[][] Clone(char[][] grid) =>
        grid.Select(row => row.ToArray()).ToArray();
}