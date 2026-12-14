using System;
using System.IO;
using System.Linq;

string pad = "input7.txt";

int totaalLangsteReeksen = File.ReadLines(pad)
    .Select(regel => regel
        .Split('.') 
        .Max(reeks => reeks.Length))
    .Sum();

Console.WriteLine(totaalLangsteReeksen);