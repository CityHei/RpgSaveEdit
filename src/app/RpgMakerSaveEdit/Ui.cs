using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RpgMakerSaveEdit;

/// <summary>Small shared UI helpers: parsing data templates, images, layout bits.</summary>
internal static class Ui
{
	private const string XamlNs =
		"xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
		"xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' ";

	private static ImageSource _mark;

	// Loose XAML is parsed by the reflection-based reader, which costs several
	// milliseconds per fragment. Templates are sealed (frozen) so one instance
	// can be shared for the life of the process.
	private static readonly Dictionary<string, DataTemplate> DataTemplateCache = new Dictionary<string, DataTemplate>();

	private static readonly Dictionary<string, ControlTemplate> ControlTemplateCache = new Dictionary<string, ControlTemplate>();

	/// <summary>Inserts the WPF namespaces into the root tag of a loose XAML fragment.</summary>
	public static string WithNamespaces(string xaml)
	{
		string text = xaml.Trim();
		int start = text.IndexOf('<');
		int end = start < 0 ? -1 : text.IndexOf('>', start);
		if (end < 0)
		{
			return text;
		}
		return text.Substring(0, end) + " " + XamlNs + text.Substring(end);
	}

	public static DataTemplate DataTemplate(string xaml)
	{
		lock (DataTemplateCache)
		{
			if (!DataTemplateCache.TryGetValue(xaml, out DataTemplate template))
			{
				template = (DataTemplate)XamlReader.Parse(WithNamespaces(xaml));
				template.Seal();
				DataTemplateCache[xaml] = template;
			}
			return template;
		}
	}

	public static ControlTemplate Template(string xaml)
	{
		lock (ControlTemplateCache)
		{
			if (!ControlTemplateCache.TryGetValue(xaml, out ControlTemplate template))
			{
				template = (ControlTemplate)XamlReader.Parse(WithNamespaces(xaml));
				template.Seal();
				ControlTemplateCache[xaml] = template;
			}
			return template;
		}
	}

	/// <summary>The mascot from the application icon, used sparingly.</summary>
	public static ImageSource Mark
	{
		get
		{
			if (_mark == null)
			{
				try
				{
					BitmapImage image = new BitmapImage();
					image.BeginInit();
					image.UriSource = new Uri("pack://application:,,,/app-256.png", UriKind.Absolute);
					image.CacheOption = BitmapCacheOption.OnLoad;
					image.EndInit();
					image.Freeze();
					_mark = image;
				}
				catch
				{
					_mark = null;
				}
			}
			return _mark;
		}
	}

	private static readonly Dictionary<string, ImageSource> MoodCache = new Dictionary<string, ImageSource>();

	/// <summary>One of the mascot moods: greet, cheer, oops, stretch, tongue.</summary>
	public static ImageSource Mood(string name)
	{
		if (MoodCache.TryGetValue(name, out ImageSource cached))
		{
			return cached;
		}
		ImageSource source = null;
		try
		{
			BitmapImage image = new BitmapImage();
			image.BeginInit();
			image.UriSource = new Uri("pack://application:,,,/mood-" + name + ".png", UriKind.Absolute);
			image.CacheOption = BitmapCacheOption.OnLoad;
			image.EndInit();
			image.Freeze();
			source = image;
		}
		catch
		{
			source = null;
		}
		MoodCache[name] = source;
		return source;
	}

	public static Image MoodImage(string name, double size, double opacity)
	{
		ImageSource source = Mood(name);
		if (source == null)
		{
			return null;
		}
		Image image = new Image
		{
			Source = source,
			Width = size,
			Height = size,
			Opacity = opacity,
			Stretch = Stretch.Uniform,
			SnapsToDevicePixels = true
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		return image;
	}

	public static Image MarkImage(double size, double opacity)
	{
		ImageSource source = Mark;
		if (source == null)
		{
			return null;
		}
		Image image = new Image
		{
			Source = source,
			Width = size,
			Height = size,
			Opacity = opacity,
			Stretch = Stretch.UniformToFill,
			SnapsToDevicePixels = true
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		return image;
	}

	public static Border Card(UIElement child, double radius = 10.0, Thickness? padding = null)
	{
		return new Border
		{
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(radius),
			Padding = padding ?? new Thickness(0.0),
			Child = child,
			SnapsToDevicePixels = true
		};
	}

	/// <summary>A quiet pill used for small metadata such as the save format.</summary>
	public static Border Badge(string text, Brush foreground, Brush background)
	{
		return new Border
		{
			Background = background,
			CornerRadius = new CornerRadius(4.0),
			Padding = new Thickness(6.0, 2.0, 6.0, 2.0),
			VerticalAlignment = VerticalAlignment.Center,
			Child = Theme.Text(text, 11.0, foreground)
		};
	}

	public static TextBlock Elided(string text, double size, Brush color)
	{
		TextBlock block = Theme.Text(text, size, color);
		block.TextTrimming = TextTrimming.CharacterEllipsis;
		return block;
	}

	public static T WithToolTip<T>(this T element, object tip) where T : FrameworkElement
	{
		element.ToolTip = tip;
		return element;
	}
}







