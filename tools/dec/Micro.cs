using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using RpgMakerSaveEdit.Mv;

static class Micro
{
    static void Main(string[] args)
    {
        string path = args[0];
        string text = File.ReadAllText(path);
        string json = Path.GetExtension(path).ToLowerInvariant() == ".rpgsave"
            ? LZString.DecompressFromBase64(text)
            : File.ReadAllText(path);
        Console.WriteLine("json " + json.Length + " chars");

        // warm up
        JsonUtil.DeserializeMutable(json);
        JsonUtil.Serialize(JsonUtil.DeserializeMutable(json));
        LZString.CompressToBase64("warmup");

        for (int i = 0; i < 5; i++)
        {
            var sw = Stopwatch.StartNew();
            object g = JsonUtil.DeserializeMutable(json);
            long parse = sw.ElapsedMilliseconds;

            sw.Restart();
            string back = JsonUtil.Serialize(g);
            long write = sw.ElapsedMilliseconds;

            sw.Restart();
            LZString.CompressToBase64(back);
            long compress = sw.ElapsedMilliseconds;

            sw.Restart();
            object g2 = JsonUtil.DeserializeMutable(back);
            long parse2 = sw.ElapsedMilliseconds;

            Console.WriteLine($"#{i}: parse={parse}ms write={write}ms compress={compress}ms parseWritten={parse2}ms");
        }
        Environment.Exit(0);
    }
}
