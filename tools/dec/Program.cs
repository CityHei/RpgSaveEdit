using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.Metadata;

static class Program
{
    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length >= 1 && args[0] == "api")
        {
            var t = typeof(WholeProjectDecompiler);
            foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                Console.WriteLine(m.MemberType + ": " + m);
            Console.WriteLine("--- CSharpDecompiler ctors ---");
            foreach (var m in typeof(CSharpDecompiler).GetConstructors())
                Console.WriteLine(m);
            return 0;
        }

        string input = args[0];
        string outDir = args[1];
        Directory.CreateDirectory(outDir);

        var settings = new DecompilerSettings(LanguageVersion.Latest);
        settings.ThrowOnAssemblyResolveErrors = false;
        settings.RemoveDeadCode = false;
        settings.MakeAssignmentExpressions = false;

        var module = new PEFile(input);
        var resolver = new UniversalAssemblyResolver(input, false, module.DetectTargetFrameworkId());
        var decompiler = new WholeProjectDecompiler(settings, resolver, null, null);
        decompiler.DecompileProject(module, outDir);
        Console.WriteLine("DONE " + outDir);
        foreach (var f in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
            Console.WriteLine(f.Substring(outDir.Length + 1));
        return 0;
    }
}
