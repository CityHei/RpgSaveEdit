using System;
using System.Linq;
using System.Reflection;

static class Dump
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var asm = typeof(ICSharpCode.Decompiler.CSharp.CSharpDecompiler).Assembly;
        var wp = asm.GetType("ICSharpCode.Decompiler.CSharp.ProjectDecompiler.WholeProjectDecompiler");
        foreach (var c in wp.GetConstructors())
            Console.WriteLine("ctor: " + c);
        foreach (var m in wp.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Console.WriteLine("m: " + m);
        var pw = asm.GetType("ICSharpCode.Decompiler.CSharp.ProjectDecompiler.ProjectFileWriterDefault");
        if (pw != null)
            foreach (var m in pw.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                Console.WriteLine("pw: " + m);
    }
}
