using System;
using System.IO;
using System.Text;
using System.Threading;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.CSharp.ProjectDecompiler;
using ICSharpCode.Decompiler.Metadata;

static class Program
{
    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string input = Path.GetFullPath(args[0]);
        string outDir = Path.GetFullPath(args[1]);
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        var settings = new DecompilerSettings(LanguageVersion.Latest);
        settings.ThrowOnAssemblyResolveErrors = false;
        settings.ShowXmlDocumentation = false;

        var module = new PEFile(input);
        var resolver = new UniversalAssemblyResolver(input, false, module.DetectTargetFrameworkId());
        var decompiler = new WholeProjectDecompiler(resolver);
        decompiler.LanguageVersion = LanguageVersion.Latest;
        decompiler.DecompileProject(module, outDir, CancellationToken.None);

        Console.WriteLine("DONE");
        foreach (var f in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
            Console.WriteLine(f.Substring(outDir.Length + 1));
        return 0;
    }
}
