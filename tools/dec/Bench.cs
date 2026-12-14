using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using RpgMakerSaveEdit;
using RpgMakerSaveEdit.FileSystem;
using RpgMakerSaveEdit.Mv;

static class Bench
{
    static int Main(string[] args)
    {
        string path = args[0];
        int reps = args.Length > 1 ? int.Parse(args[1]) : 3;
        Console.WriteLine("file: " + path + "  (" + new FileInfo(path).Length + " bytes)");

        // warm up the runtime
        var warm = new FileAdapter(path);
        SavedGameFactory.Create(warm);

        for (int i = 0; i < reps; i++)
        {
            var sw = Stopwatch.StartNew();
            var file = new FileAdapter(path);
            SavedGame created = SavedGameFactory.Create(file);
            long tCreate = sw.ElapsedMilliseconds;

            var errors = new List<string>();
            sw.Restart();
            int rows = 0;
            int tables = 0;
            foreach (var table in created.GetItems(errors))
            {
                tables++;
                rows += table.Count;
            }
            long tItems = sw.ElapsedMilliseconds;

            sw.Restart();
            int party = created.GetParty().Count;
            long tParty = sw.ElapsedMilliseconds;

            sw.Restart();
            bool canVars = created.CanEditVariables;
            long tVars = sw.ElapsedMilliseconds;

            Console.WriteLine($"run {i}: create={tCreate}ms items={tItems}ms({rows} rows/{tables} tables) party={tParty}ms({party}) canVars={tVars}ms={canVars} errors={errors.Count}");
        }

        // breakdown for json based saves
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".rmmzsave" || ext == ".rpgsave")
        {
            var sw = Stopwatch.StartNew();
            string text;
            using (var fs = File.OpenRead(path))
            using (var sr = new StreamReader(fs, new System.Text.UTF8Encoding(false)))
                text = sr.ReadToEnd();
            long tRead = sw.ElapsedMilliseconds;

            string json = text;
            long tDecompress = 0;
            if (ext == ".rpgsave")
            {
                sw.Restart();
                json = LZString.DecompressFromBase64(text);
                tDecompress = sw.ElapsedMilliseconds;
            }
            else
            {
                sw.Restart();
                using (var ms = new MemoryStream(File.ReadAllBytes(path)))
                {
                    ms.Position = 0;
                    using (var dec = new MzDecoderStream(ms))
                    using (var z = new System.IO.Compression.DeflateStream(dec, System.IO.Compression.CompressionMode.Decompress))
                    using (var r = new StreamReader(z, System.Text.Encoding.UTF8))
                        json = r.ReadToEnd();
                }
                tDecompress = sw.ElapsedMilliseconds;
            }

            sw.Restart();
            object graph = JsonUtil.DeserializeMutable(json);
            long tJson = sw.ElapsedMilliseconds;

            sw.Restart();
            string rewritten = JsonUtil.Serialize(graph);
            long tSerialize = sw.ElapsedMilliseconds;

            sw.Restart();
            string recompressed = LZString.CompressToBase64(rewritten);
            long tCompress = sw.ElapsedMilliseconds;

            Console.WriteLine($"breakdown: read={tRead}ms decompress={tDecompress}ms jsonParse={tJson}ms serialize={tSerialize}ms compress={tCompress}ms  jsonSize={json.Length}");
        }
        Environment.Exit(0);
        return 0;
    }
}



