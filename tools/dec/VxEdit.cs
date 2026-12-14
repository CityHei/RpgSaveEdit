using System;
using System.Collections.Generic;
using System.IO;
using RpgMakerSaveEdit;
using RpgMakerSaveEdit.FileSystem;
using RpgMakerSaveEdit.Editing;

static class VxEdit
{
    static void Main(string[] args)
    {
        string path = args[0];
        int value = args.Length > 1 ? int.Parse(args[1]) : 42;
        int count = args.Length > 2 ? int.Parse(args[2]) : 5;

        var game = SavedGameFactory.Create(new FileAdapter(path));
        var tables = new List<IReadOnlyList<IGameValue<int>>>(game.GetItems(new List<string>()));
        int changed = 0;
        foreach (var table in tables)
        {
            foreach (var v in table)
            {
                if (changed >= count) break;
                v.Value = value;
                changed++;
            }
        }
        game.Save();
        Console.WriteLine("wrote " + changed + " values");

        var reopened = SavedGameFactory.Create(new FileAdapter(path));
        int index = 0;
        foreach (var table in reopened.GetItems(new List<string>()))
        {
            foreach (var v in table)
            {
                if (index++ < 8) Console.WriteLine("  " + v.Name + " = " + v.Value);
            }
        }
        Environment.Exit(0);
    }
}
