using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using RpgMakerSaveEdit.Mv;

static class RoundTrip
{
    static int errors;

    static int Main(string[] args)
    {
        foreach (string path in args)
        {
            Console.WriteLine("== " + Path.GetFileName(path));
            string json = LoadJson(path);
            object mine = Mutable(JsonUtil.DeserializeMutable(json));

            object reference = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json);
            reference = Mutable(reference);
            Compare("parse-vs-reference", mine, reference, "$");

            string written = JsonUtil.Serialize(mine);
            object reparsedRef = Mutable(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(written));
            Compare("write-vs-reference", mine, reparsedRef, "$");

            object reparsedMine = Mutable(JsonUtil.DeserializeMutable(written));
            Compare("write-vs-parse", mine, reparsedMine, "$");

            Console.WriteLine("   size " + json.Length + " -> " + written.Length);
        }
        Console.WriteLine(errors == 0 ? "ALL OK" : ("MISMATCHES: " + errors));
        Environment.Exit(errors == 0 ? 0 : 1);
        return errors == 0 ? 0 : 1;
    }

    static string LoadJson(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".rpgsave" || ext == ".rmmzsave")
        {
            if (ext == ".rpgsave")
            {
                return LZString.DecompressFromBase64(File.ReadAllText(path));
            }
            using (var ms = new MemoryStream(File.ReadAllBytes(path)))
            {
                ms.Position = 0;
                int header = ms.ReadByte();
                ms.Position = 0;
                using (var dec = new MzDecoderStream(ms))
                {
                    if (header == 120) { dec.ReadByte(); dec.ReadByte(); }
                    using (Stream z = header == 31
                        ? (Stream)new System.IO.Compression.GZipStream(dec, System.IO.Compression.CompressionMode.Decompress)
                        : new System.IO.Compression.DeflateStream(dec, System.IO.Compression.CompressionMode.Decompress))
                    using (var reader = new StreamReader(z, Encoding.UTF8))
                        return reader.ReadToEnd();
                }
            }
        }
        return File.ReadAllText(path, Encoding.UTF8);
    }

    static object Mutable(object value)
    {
        if (value is IDictionary<string, object> map)
        {
            var result = new Dictionary<string, object>();
            foreach (var kv in map) result[kv.Key] = Mutable(kv.Value);
            return result;
        }
        if (value is IList<object> list && !(value is string))
        {
            var result = new List<object>();
            foreach (var item in list) result.Add(Mutable(item));
            return result;
        }
        if (value is object[] array)
        {
            var result = new List<object>();
            foreach (var item in array) result.Add(Mutable(item));
            return result;
        }
        if (value is int || value is long || value is decimal || value is double) return Convert.ToDouble(value);
        return value;
    }

    static void Compare(string label, object a, object b, string where)
    {
        if (a == null && b == null) return;
        if (a == null || b == null) { Fail(label, where, a, b); return; }
        if (a is Dictionary<string, object> da && b is Dictionary<string, object> db)
        {
            if (da.Count != db.Count) { Fail(label, where + ".count", da.Count, db.Count); return; }
            foreach (var kv in da)
            {
                if (!db.TryGetValue(kv.Key, out object other)) { Fail(label, where + "." + kv.Key, "present", "missing"); return; }
                Compare(label, kv.Value, other, where + "." + kv.Key);
            }
            return;
        }
        if (a is List<object> la && b is List<object> lb)
        {
            if (la.Count != lb.Count) { Fail(label, where + ".length", la.Count, lb.Count); return; }
            for (int i = 0; i < la.Count; i++) Compare(label, la[i], lb[i], where + "[" + i + "]");
            return;
        }
        if (a is double x && b is double y)
        {
            if (Math.Abs(x - y) > 1e-9) Fail(label, where, x, y);
            return;
        }
        if (a is string sa && b is string sb)
        {
            if (sa != sb) Fail(label, where, sa, sb);
            return;
        }
        if (a is bool ba && b is bool bb)
        {
            if (ba != bb) Fail(label, where, ba, bb);
            return;
        }
        if (!a.Equals(b)) Fail(label, where, a, b);
    }

    static void Fail(string label, string where, object a, object b)
    {
        errors++;
        if (errors < 20)
            Console.WriteLine("   MISMATCH " + label + " at " + where + ": " + Describe(a) + " vs " + Describe(b));
    }

    static string Describe(object o) => o == null ? "null" : (o.GetType().Name + ":" + o);
}



