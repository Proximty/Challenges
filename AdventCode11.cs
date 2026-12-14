using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

readonly record struct Range(long Lo, long Hi)
{
    public long Count => Hi >= Lo ? Hi - Lo + 1 : 0;
}

enum OpKind
{
    Add,          // acc = acc + operand
    SubFromConst  // acc = operand - acc
}

enum CondKind
{
    None,
    LessThan,     // acc < threshold
    GreaterThan   // acc > threshold
}

record Instruction(
    OpKind Op,
    long Operand,
    CondKind Cond,
    long Threshold
)
{
    public bool MatchesCondition(long acc) => Cond switch
    {
        CondKind.None => true,
        CondKind.LessThan => acc < Threshold,
        CondKind.GreaterThan => acc > Threshold,
        _ => throw new ArgumentOutOfRangeException()
    };

    public long Apply(long acc) => Op switch
    {
        OpKind.Add => acc + Operand,
        OpKind.SubFromConst => Operand - acc,
        _ => throw new ArgumentOutOfRangeException()
    };

    public Range InvertRange(Range after) => Op switch
    {
        OpKind.Add => new Range(after.Lo - Operand, after.Hi - Operand),
        OpKind.SubFromConst => new Range(Operand - after.Hi, Operand - after.Lo),
        _ => throw new ArgumentOutOfRangeException()
    };
}

static class Program
{
    static readonly Regex LinePattern = new(
        @"^acc = (?<expr>acc \+ -?\d+|-?\d+ - acc)(?: if acc (?<op>[<>]) (?<y>-?\d+))?$",
        RegexOptions.Compiled
    );

    static Instruction Parse(string line)
    {
        var match = LinePattern.Match(line.Trim());
        if (!match.Success)
            throw new FormatException($"Ongeldige instructie: {line}");

        string expr = match.Groups["expr"].Value;
        bool isAdd = expr.StartsWith("acc + ");
        OpKind op = isAdd ? OpKind.Add : OpKind.SubFromConst;

        long operand = isAdd
            ? long.Parse(expr[6..], CultureInfo.InvariantCulture)
            : long.Parse(expr[..expr.IndexOf(" - acc", StringComparison.Ordinal)], CultureInfo.InvariantCulture);

        CondKind cond = CondKind.None;
        long threshold = 0;

        if (match.Groups["op"].Success)
        {
            cond = match.Groups["op"].Value == "<" ? CondKind.LessThan : CondKind.GreaterThan;
            threshold = long.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture);
        }

        return new Instruction(op, operand, cond, threshold);
    }

    static List<Instruction> LoadInstructions(string filePath) =>
        File.ReadLines(filePath)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(Parse)
            .ToList();

    static long RunPart1(IReadOnlyList<Instruction> instructions, long initialAcc = 2026)
    {
        long acc = initialAcc;
        foreach (var inst in instructions)
        {
            if (inst.MatchesCondition(acc))
                acc = inst.Apply(acc);
        }
        return acc;
    }

    static Range RestrictToCondition(Range r, CondKind cond, long threshold)
    {
        if (r.Lo > r.Hi)
            return new Range(1, 0);

        long lo = r.Lo;
        long hi = r.Hi;

        switch (cond)
        {
            case CondKind.None:
                break;
            case CondKind.LessThan:
                hi = Math.Min(hi, threshold - 1);
                break;
            case CondKind.GreaterThan:
                lo = Math.Max(lo, threshold + 1);
                break;
        }

        return lo <= hi ? new Range(lo, hi) : new Range(1, 0);
    }

    static Range RestrictToNotCondition(Range r, CondKind cond, long threshold)
    {
        if (r.Lo > r.Hi)
            return new Range(1, 0);

        long lo = r.Lo;
        long hi = r.Hi;

        switch (cond)
        {
            case CondKind.None:
                return new Range(1, 0);
            case CondKind.LessThan:
                lo = Math.Max(lo, threshold);
                break;
            case CondKind.GreaterThan:
                hi = Math.Min(hi, threshold);
                break;
        }

        return lo <= hi ? new Range(lo, hi) : new Range(1, 0);
    }

    static List<Range> Normalize(List<Range> ranges)
    {
        if (ranges.Count == 0)
            return ranges;

        ranges.Sort((a, b) =>
        {
            int cmp = a.Lo.CompareTo(b.Lo);
            return cmp != 0 ? cmp : a.Hi.CompareTo(b.Hi);
        });

        var merged = new List<Range>(ranges.Count) { ranges[0] };

        for (int i = 1; i < ranges.Count; i++)
        {
            Range prev = merged[^1];
            Range curr = ranges[i];

            if (prev.Hi == long.MaxValue || curr.Lo <= prev.Hi + 1)
            {
                long newHi = Math.Max(prev.Hi, curr.Hi);
                merged[^1] = new Range(prev.Lo, newHi);
            }
            else
            {
                merged.Add(curr);
            }
        }

        return merged;
    }

    static long CountLocationIdsForItem(IReadOnlyList<Instruction> instructions, long targetItem = 2026)
    {
        var current = new List<Range> { new(targetItem, targetItem) };

        for (int i = instructions.Count - 1; i >= 0; i--)
        {
            var inst = instructions[i];
            var next = new List<Range>();

            foreach (Range after in current)
            {
                Range inverted = inst.InvertRange(after);
                Range executedSrc = RestrictToCondition(inverted, inst.Cond, inst.Threshold);
                if (executedSrc.Lo <= executedSrc.Hi)
                    next.Add(executedSrc);

                if (inst.Cond != CondKind.None)
                {
                    Range skippedSrc = RestrictToNotCondition(after, inst.Cond, inst.Threshold);
                    if (skippedSrc.Lo <= skippedSrc.Hi)
                        next.Add(skippedSrc);
                }
            }

            current = Normalize(next);
        }

        long total = 0;
        foreach (Range r in current)
            total += r.Count;

        return total;
    }

    static void Main()
    {
        var instructions = LoadInstructions("inputAC11.txt");

        long part1 = RunPart1(instructions, 2026);
        long part2 = CountLocationIdsForItem(instructions, 2026);

        Console.WriteLine($"Part 1 (Locatie-ID): {part1}");
        Console.WriteLine($"Part 2 (Aantal locatie-ID's): {part2}");
    }
}
