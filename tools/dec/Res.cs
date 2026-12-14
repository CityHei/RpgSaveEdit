using System;
using System.Linq;
using ICSharpCode.Decompiler.Metadata;

static class Res
{
    static void Main(string[] args)
    {
        foreach (var path in args)
        {
            Console.WriteLine("== " + path);
            var m = new PEFile(path);
            Console.WriteLine("assembly: " + m.Name);
            foreach (var r in m.Resources)
                Console.WriteLine("  " + r.Name + "  (" + r.Name.Length + " chars)");
        }
    }
}
