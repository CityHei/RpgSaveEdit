using System;
using RpgMakerSaveEdit;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

// Compiled together with the application sources so the internal theme classes are reachable.
// Covers the three fixes a screenshot cannot prove on its own:
//   - hex literals keep alpha (a lost alpha byte turned "Transparent" into opaque black)
//   - a variable named exactly "Class XP" no longer crashes the label mapper
//   - the menu styles parse and survive a layout pass
internal static class UiCheck
{
	private static int _failures;

	[STAThread]
	private static void Main()
	{
		Check("Hex(Transparent) keeps alpha", Theme.Hex(Colors.Transparent), "#00FFFFFF");
		Check("Hex(60,2B,26,22)", Theme.Hex(Color.FromArgb(0x60, 0x2B, 0x26, 0x22)), "#602B2622");
		Check("Hex(opaque) stays 6 digits", Theme.Hex(Theme.InkColor), "#2B2622");
		PressedFill("QuietButton  ", Theme.QuietButton);
		PressedFill("SoftButton   ", Theme.SoftButton);
		PressedFill("PrimaryButton", Theme.PrimaryButton);

		Check("ValueLabel(Class XP)", Display.ValueLabel("Class XP"), "Class XP");
		Check("ValueLabel(Class  XP)", Display.ValueLabel("Class  XP"), "Class  XP");
		Check("ValueLabel(Class Mage XP)", Display.ValueLabel("Class Mage XP"), "经验 · Mage");
		Check("ValueLabel(Gold)", Display.ValueLabel("Gold"), "金钱");
		Check("ValueLabel(Bonus HP)", Display.ValueLabel("Bonus HP"), "生命 加成");

		try
		{
			// A ContextMenu refuses to sit inside another panel, so measure it on its own.
			ContextMenu menu = new ContextMenu { Style = Theme.MenuPopup };
			menu.Items.Add(new MenuItem { Header = "撤销上一步", InputGestureText = "Ctrl+Z", Style = Theme.MenuItemStyle });
			menu.Items.Add(new MenuItem { Header = "打开其他存档…", Style = Theme.MenuItemStyle });
			menu.Items.Add(new MenuItem { Header = "禁用项", IsEnabled = false, Style = Theme.MenuItemStyle });
			menu.Items.Add(new Separator { Style = Theme.MenuSeparator });
			menu.Items.Add(new MenuItem { Header = "不保存并退出", Style = Theme.MenuItemStyle });
			menu.Measure(new Size(400.0, 400.0));
			menu.Arrange(new Rect(0.0, 0.0, menu.DesiredSize.Width, menu.DesiredSize.Height));
			int containers = 0;
			DependencyObject presenter = Find(menu, typeof(ItemsPresenter));
			if (presenter != null)
			{
				containers = VisualTreeHelper.GetChildrenCount(presenter);
			}
			Console.WriteLine("PASS  menu layout => desired " + menu.DesiredSize.Width.ToString("0.#") + "x" +
				menu.DesiredSize.Height.ToString("0.#") + ", containers " + containers);
			MenuItem first = Find(menu, typeof(MenuItem)) as MenuItem;
			if (first == null)
			{
				_failures++;
				Console.WriteLine("FAIL  item row => no MenuItem was realized");
			}
			else
			{
				Point origin = first.TransformToVisual(menu).Transform(new Point(0.0, 0.0));
				bool gutter = origin.X > 10.0;
				if (gutter)
				{
					_failures++;
				}
				Console.WriteLine((gutter ? "FAIL  item row left inset => " : "PASS  item row left inset => ") +
					origin.X.ToString("0.#") + ", row " + first.RenderSize.Width.ToString("0.#") + "x" +
					first.RenderSize.Height.ToString("0.#") + " (the stock theme reserves about 28 here)");
			}
		}
		catch (Exception exception)
		{
			_failures++;
			Exception inner = exception;
			while (inner.InnerException != null)
			{
				inner = inner.InnerException;
			}
			Console.WriteLine("FAIL  menu layout => " + inner.GetType().Name + ": " + inner.Message);
		}

		Console.WriteLine(_failures == 0 ? "ALL OK" : _failures + " FAILURES");
		Environment.Exit(_failures == 0 ? 0 : 1);
	}

	private static DependencyObject Find(DependencyObject root, Type type)
	{
		if (root == null)
		{
			return null;
		}
		if (type.IsInstanceOfType(root))
		{
			return root;
		}
		int count = root is Visual || root is System.Windows.Media.Media3D.Visual3D
			? VisualTreeHelper.GetChildrenCount(root)
			: 0;
		for (int i = 0; i < count; i++)
		{
			DependencyObject hit = Find(VisualTreeHelper.GetChild(root, i), type);
			if (hit != null)
			{
				return hit;
			}
		}
		return null;
	}

	private static void Check(string name, string actual, string expected)
	{
		bool ok = string.Equals(actual, expected, StringComparison.Ordinal);
		if (!ok)
		{
			_failures++;
		}
		Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + " => " + actual +
			(ok ? string.Empty : "   (expected " + expected + ")"));
	}

	private static void Info(string name, string actual)
	{
		Console.WriteLine("      " + name + " => " + actual);
	}

	private static string Describe(object value)
	{
		SolidColorBrush brush = value as SolidColorBrush;
		if (brush != null)
		{
			return brush.Color.ToString();
		}
		if (value == null)
		{
			return "null";
		}
		return value.GetType().Name + ":" + value;
	}

	private static ControlTemplate TemplateOf(Style style)
	{
		foreach (SetterBase baseSetter in style.Setters)
		{
			Setter setter = baseSetter as Setter;
			if (setter != null && setter.Property == Control.TemplateProperty)
			{
				return (ControlTemplate)setter.Value;
			}
		}
		throw new InvalidOperationException("style has no Template setter");
	}

	private static void PressedFill(string name, Style style)
	{
		ControlTemplate template = TemplateOf(style);
		string found = "no IsPressed trigger";
		foreach (TriggerBase triggerBase in template.Triggers)
		{
			Trigger trigger = triggerBase as Trigger;
			if (trigger == null || trigger.Property != ButtonBase.IsPressedProperty)
			{
				continue;
			}
			foreach (Setter setter in trigger.Setters)
			{
				found = setter.TargetName + "." + setter.Property.Name + "=" + Describe(setter.Value);
			}
		}
		Info("pressed fill " + name, found);
	}
}
