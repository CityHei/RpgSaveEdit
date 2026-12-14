using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace RpgMakerSaveEdit;

/// <summary>
/// Filter box with placeholder text, a clear button and a debounced change
/// event. The value table and the switch list both use it so that searching
/// feels identical wherever the user types.
/// </summary>
internal sealed class FilterField
{
	private const double FieldWidth = 264.0;

	private const int DebounceMs = 160;

	private readonly TextBox _box;

	private readonly TextBlock _placeholder;

	private readonly Button _clear;

	private readonly DispatcherTimer _timer;

	public FilterField(string placeholder, string toolTip)
	{
		_box = new TextBox
		{
			Height = 32.0,
			Style = Theme.Field,
			ToolTip = toolTip
		};
		_placeholder = Theme.Text(placeholder, 13.0, Theme.Muted);
		// border (1) + field padding (9): the same x the caret and typed text now start at.
		_placeholder.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		_placeholder.VerticalAlignment = VerticalAlignment.Center;
		_placeholder.IsHitTestVisible = false;

		_clear = new Button
		{
			Content = "×",
			Style = Theme.IconButton,
			Width = 22.0,
			Height = 22.0,
			FontSize = 14.0,
			Foreground = Theme.Muted,
			Margin = new Thickness(0.0, 0.0, 5.0, 0.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			ToolTip = "清除筛选（Esc）"
		};
		_clear.Click += delegate
		{
			_box.Clear();
			_box.Focus();
		};

		Grid root = new Grid
		{
			Width = FieldWidth,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center
		};
		root.Children.Add(_box);
		root.Children.Add(_placeholder);
		root.Children.Add(_clear);
		Element = root;

		_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(DebounceMs) };
		_timer.Tick += delegate
		{
			_timer.Stop();
			TextChanged?.Invoke();
		};

		_box.TextChanged += delegate
		{
			bool isEmpty = _box.Text.Length == 0;
			_placeholder.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
			_clear.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
			_timer.Stop();
			_timer.Start();
		};
		_box.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && _box.Text.Length > 0)
			{
				_box.Clear();
				e.Handled = true;
			}
		};

		AutomationProperties.SetAutomationId(_box, "Filter");
		AutomationProperties.SetName(_box, placeholder);
	}

	/// <summary>The visual to place in a toolbar.</summary>
	public FrameworkElement Element { get; }

	/// <summary>Current filter text, trimmed.</summary>
	public string Text
	{
		get
		{
			return _box.Text.Trim();
		}
	}

	/// <summary>Raised after the user stops typing.</summary>
	public event Action TextChanged;

	public void Clear()
	{
		_box.Clear();
	}

	public bool FocusFilter()
	{
		return _box.Focus();
	}
}
