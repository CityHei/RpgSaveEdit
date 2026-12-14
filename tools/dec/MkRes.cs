using System;
using System.IO;
using System.Resources;

static class MkRes
{
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: mkres <out.resources> name=path [name=path...]");
            return 2;
        }
        using (var writer = new ResourceWriter(args[0]))
        {
            for (int i = 1; i < args.Length; i++)
            {
                int eq = args[i].IndexOf('=');
                string name = args[i].Substring(0, eq);
                string path = args[i].Substring(eq + 1);
                writer.AddResource(name, new MemoryStream(File.ReadAllBytes(path)));
                Console.WriteLine("  + " + name + " <- " + path);
            }
            writer.Generate();
        }
        Console.WriteLine("wrote " + args[0] + " (" + new FileInfo(args[0]).Length + " bytes)");
        return 0;
    }
}
