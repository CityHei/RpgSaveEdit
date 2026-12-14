using System;
using System.Reflection;

static class ThemeCheck
{
    static void Main()
    {
        try
        {
            Type type = Type.GetType("RpgMakerSaveEdit.Theme, RpgMakerSaveEdit");
            Console.WriteLine("type: " + type);
            object value = type.GetField("PrimaryButton", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Console.WriteLine("PrimaryButton ok: " + (value != null));
            Console.WriteLine("QuietButton: " + (type.GetField("QuietButton", BindingFlags.Public | BindingFlags.Static).GetValue(null) != null));
            Console.WriteLine("Field: " + (type.GetField("Field", BindingFlags.Public | BindingFlags.Static).GetValue(null) != null));
            Console.WriteLine("Check: " + (type.GetField("Check", BindingFlags.Public | BindingFlags.Static).GetValue(null) != null));
            Console.WriteLine("ScrollBars: " + (type.GetField("ScrollBars", BindingFlags.Public | BindingFlags.Static).GetValue(null) != null));
            Console.WriteLine("MenuItemStyle: " + (type.GetField("MenuItemStyle", BindingFlags.Public | BindingFlags.Static).GetValue(null) != null));
        }
        catch (Exception ex)
        {
            Exception inner = ex;
            while (inner.InnerException != null) inner = inner.InnerException;
            Console.WriteLine("FAILED: " + inner.GetType().Name + ": " + inner.Message);
        }
        Environment.Exit(0);
    }
}
