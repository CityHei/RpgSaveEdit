using System;
using System.IO;
using RpgMakerSaveEdit.Mv;

static class LzDump
{
    static void Main(string[] args)
    {
        string text = File.ReadAllText(args[0]);
        string json = LZString.DecompressFromBase64(text);
        Console.WriteLine("len=" + (json == null ? -1 : json.Length));
        Console.WriteLine("head=" + (json == null ? "<null>" : json.Substring(0, Math.Min(160, json.Length))));
        if (args.Length > 1)
        {
            File.WriteAllText(args[1], json);
        }
    }
}
