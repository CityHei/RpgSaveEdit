using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using RpgMakerSaveEdit.Mv;

static class Verify
{
    static int Main(string[] args)
    {
        string path = args[0];
        string text = File.ReadAllText(path);
        string json = LZString.DecompressFromBase64(text);
        var ser = new JavaScriptSerializer { MaxJsonLength = 1 << 26 };
        var root = (Dictionary<string, object>)ser.DeserializeObject(json);

        Console.WriteLine("root keys: " + string.Join(",", root.Keys));
        object partyObj;
        if (root.TryGetValue("party", out partyObj) && partyObj is Dictionary<string, object> party)
        {
            Console.WriteLine("party keys: " + string.Join(",", party.Keys));
            foreach (var k in new[] { "gold", "_gold" })
                if (party.ContainsKey(k)) Console.WriteLine("party." + k + " = " + party[k]);
            DumpDict(party, "_items", "items");
            DumpDict(party, "_weapons", "weapons");
            DumpDict(party, "_armors", "armors");
        }

        if (args.Length > 1 && args[1] == "json")
        {
            Console.WriteLine(json.Substring(0, Math.Min(400, json.Length)));
        }
        return 0;
    }

    static object Get(Dictionary<string, object> d, string key)
    {
        return d.ContainsKey(key) ? d[key] : null;
    }

    static void DumpDict(Dictionary<string, object> root, string key, string label)
    {
        if (!root.ContainsKey(key)) { Console.WriteLine(label + ": <missing>"); return; }
        var dict = root[key] as Dictionary<string, object>;
        if (dict == null) { Console.WriteLine(label + ": " + (root[key] ?? "null")); return; }
        var sb = new System.Text.StringBuilder();
        foreach (var kv in dict)
        {
            sb.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
        }
        Console.WriteLine(label + ": " + sb.ToString());
    }
}


