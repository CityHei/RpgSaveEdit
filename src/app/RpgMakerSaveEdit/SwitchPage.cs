using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

internal sealed class SwitchRow : INotifyPropertyChanged
{
	private static readonly Regex IdPrefix = new Regex("^(?<id>\\d+):\\s*(?<label>.*)$", RegexOptions.Compiled);

	private readonly IGameValue<bool> _source;

	/// <summary>Called just before a new value lands, with the value it replaces, so the page can journal it.</summary>
	public Action<SwitchRow, bool> Writing;

	public SwitchRow(IGameValue<bool> source)
	{
		_source = source;
		Match match = IdPrefix.Match(source.Name ?? string.Empty);
		if (match.Success)
		{
			Id = match.Groups["id"].Value;
			Label = match.Groups["label"].Value;
		}
		else
		{
			Id = string.Empty;
			Label = source.Name ?? string.Empty;
		}
	}

	public string Id { get; }

	public string Label { get; }

	public bool Value
	{
		get
		{
			return _source.Value;
		}
		set
		{
			bool previous = _source.Value;
			if (previous == value)
			{
				return;
			}
			Writing?.Invoke(this, previous);
			_source.Value = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Value"));
			Changed?.Invoke(this);
		}
	}

	public event PropertyChangedEventHandler PropertyChanged;

	public event Action<SwitchRow> Changed;
}

/// <summary>Switch list with a whole-list "all on / all off" action.</summary>
internal sealed class SwitchPage : PageView
{
	private const int MaxUndoDepth = 32;

	private readonly struct UndoEntry
	{
		public UndoEntry(SwitchRow row, bool previous)
		{
			Row = row;
			Previous = previous;
		}

		public SwitchRow Row { get; }

		public bool Previous { get; }
	}

	private readonly List<SwitchRow> _rows = new List<SwitchRow>();

	private readonly List<List<UndoEntry>> _undo = new List<List<UndoEntry>>();

	private readonly List<List<UndoEntry>> _redo = new List<List<UndoEntry>>();

	private ListCollectionView _view;

	private Button _bulkOn;

	private Button _bulkOff;

	private FilterField _filter;

	private TextBlock _metaText;

	private List<UndoEntry> _capture;

	private bool _undoing;

	private int _onCount;

	public SwitchPage()
	{
		Background = Theme.Paper;
		RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
	}

	public override string PageTitle => "开关";

	public override int NodeCount => _rows.Count;

	public override string PageMeta
	{
		get
		{
			if (_rows.Count == 0)
			{
				return string.Empty;
			}
			return "开启 " + _onCount.ToString("N0") + " / 共 " + _rows.Count.ToString("N0");
		}
	}

	public override bool CanUndo => _undo.Count > 0;

	public override bool CanRedo => _redo.Count > 0;

	public override int UndoDepth => _undo.Count;

	public override void Build(SavedGame game)
	{
		IReadOnlyList<IGameValue<bool>> switches = game.GetVariables().Switches;
		if (switches == null || switches.Count == 0)
		{
			Children.Add(EmptyBlock());
			IsBuilt = true;
			return;
		}
		foreach (IGameValue<bool> value in switches)
		{
			SwitchRow row = new SwitchRow(value);
			row.Writing += OnRowWriting;
			row.Changed += delegate
			{
				// Bulk actions and undo count once at the end, not once per row.
				if (_capture == null && !_undoing)
				{
					CountOn();
					RaiseEdited();
				}
			};
			_rows.Add(row);
		}
		CountOn();
		UIElement toolbar = BuildToolbar();
		Grid.SetRow(toolbar, 0);
		Children.Add(toolbar);
		UIElement body = BuildList();
		Grid.SetRow(body, 1);
		Children.Add(body);
		UpdateBulkLabels();
		IsBuilt = true;
	}

	/// <summary>
	/// One pass over the rows. Called once after a bulk action instead of from
	/// every row, which kept the whole list counting itself n times.
	/// </summary>
	private void CountOn()
	{
		int on = 0;
		foreach (SwitchRow row in _rows)
		{
			if (row.Value)
			{
				on++;
			}
		}
		_onCount = on;
		if (_metaText != null)
		{
			// The slot existed but nothing ever wrote to it; it now carries the live count next to
			// the bulk buttons instead of only down in the status strip.
			_metaText.Text = PageMeta;
		}
	}

	private UIElement EmptyBlock()
	{
		StackPanel stack = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		Image mark = Ui.MoodImage("tongue", 96.0, 1.0);
		if (mark != null)
		{
			mark.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
			stack.Children.Add(mark);
		}
		stack.Children.Add(new TextBlock
		{
			Text = "这个存档没有可编辑的开关。",
			FontFamily = Theme.UiFont,
			FontSize = 14.0,
			Foreground = Theme.Ink2,
			HorizontalAlignment = HorizontalAlignment.Center
		});
		Grid.SetRow(stack, 1);
		return stack;
	}

	private UIElement BuildToolbar()
	{
		Grid bar = new Grid { Margin = new Thickness(20.0, 4.0, 20.0, 10.0) };
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		_filter = new FilterField("筛选名称或编号", "按名称或编号筛选，Ctrl+F 可以直接跳到这里");
		_filter.TextChanged += ApplyFilter;
		bar.Children.Add(_filter.Element);

		_metaText = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(14.0, 0.0, 0.0, 0.0)
		};
		Grid.SetColumn(_metaText, 1);
		bar.Children.Add(_metaText);

		StackPanel right = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		Button on = new Button
		{
			Content = "全部开启",
			Style = Theme.SoftButton,
			Height = 32.0,
			ToolTip = "把所有开关打开"
		};
		on.Click += delegate
		{
			SetAll(true);
		};
		right.Children.Add(on);
		Button off = new Button
		{
			Content = "全部关闭",
			Style = Theme.QuietButton,
			Height = 32.0,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			ToolTip = "把所有开关关闭"
		};
		off.Click += delegate
		{
			SetAll(false);
		};
		right.Children.Add(off);
		Grid.SetColumn(right, 2);
		bar.Children.Add(right);
		AutomationProperties.SetAutomationId(on, "SwitchesOn");
		AutomationProperties.SetAutomationId(off, "SwitchesOff");
		_bulkOn = on;
		_bulkOff = off;
		return bar;
	}

	private UIElement BuildList()
	{
		Grid host = new Grid();
		host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
		host.Children.Add(new Border { Height = 1.0, Background = Theme.Line });

		ListBox list = new ListBox
		{
			Background = Theme.Paper,
			BorderThickness = new Thickness(0.0),
			Padding = new Thickness(0.0),
			ItemContainerStyle = BuildItemStyle()
		};
		ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
		VirtualizingPanel.SetIsVirtualizing(list, true);
		VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);

		list.ItemTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <StackPanel Orientation='Horizontal' Height='34' Background='Transparent'>
    <TextBlock Text='{{Binding Id}}' Width='44' Margin='20,0,8,0' VerticalAlignment='Center'
               FontFamily='{Theme.MonoFontName}' FontSize='11.5' Foreground='{Theme.Hex(Theme.MutedColor)}' />
    <CheckBox IsChecked='{{Binding Value, Mode=TwoWay}}' Content='{{Binding Label}}' VerticalAlignment='Center' />
  </StackPanel>
</DataTemplate>");
		_view = (ListCollectionView)CollectionViewSource.GetDefaultView(_rows);
		_view.Filter = FilterRow;
		list.ItemsSource = _view;
		AutomationProperties.SetAutomationId(list, "SwitchList");
		Grid.SetRow(list, 1);
		host.Children.Add(list);
		return host;
	}

	private static Style BuildItemStyle()
	{
		Style style = new Style(typeof(ListBoxItem));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 34.0));
		style.Setters.Add(new Setter(Control.TemplateProperty, Ui.Template($@"
<ControlTemplate TargetType='ListBoxItem'>
  <Border x:Name='Bd' Background='Transparent' SnapsToDevicePixels='True'>
    <ContentPresenter VerticalAlignment='Center' />
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Theme.Hex(Theme.RowHoverColor)}' />
    </Trigger>
    <Trigger Property='IsSelected' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='Transparent' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private bool FilterRow(object item)
	{
		string text = _filter.Text;
		if (text.Length == 0)
		{
			return true;
		}
		SwitchRow row = item as SwitchRow;
		return row != null && (row.Label.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Id.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	private void ApplyFilter()
	{
		if (_view == null)
		{
			return;
		}
		_view.Refresh();
		UpdateBulkLabels();
		RaiseMeta();
	}

	/// <summary>
	/// SetAll only ever walks the filtered rows, so the buttons have to name that scope instead of
	/// promising "全部" while a filter is on, and go quiet when nothing is left on screen.
	/// </summary>
	private void UpdateBulkLabels()
	{
		if (_bulkOn == null || _bulkOff == null || _view == null)
		{
			return;
		}
		// ItemCount is not public on this runtime, and enumerating the view yields the
		// filtered rows (grouping lives in Groups), which is exactly the scope SetAll uses.
		int shown = _view.Cast<SwitchRow>().Count();
		bool filtered = _filter != null && _filter.Text.Length > 0;
		string scope = shown.ToString("N0");
		_bulkOn.Content = filtered ? "开启这 " + scope + " 项" : "全部开启";
		_bulkOff.Content = filtered ? "关闭这 " + scope + " 项" : "全部关闭";
		_bulkOn.ToolTip = filtered ? "把筛选出来的 " + scope + " 个开关全部打开" : "把所有开关打开";
		_bulkOff.ToolTip = filtered ? "把筛选出来的 " + scope + " 个开关全部关闭" : "把所有开关关闭";
		_bulkOn.IsEnabled = shown > 0;
		_bulkOff.IsEnabled = shown > 0;
	}

	// ------------------------------------------------------------------
	// undo journal
	// ------------------------------------------------------------------
	private void OnRowWriting(SwitchRow row, bool previous)
	{
		if (_undoing)
		{
			return;
		}
		UndoEntry entry = new UndoEntry(row, previous);
		if (_capture != null)
		{
			_capture.Add(entry);
			return;
		}
		PushUndo(new List<UndoEntry> { entry });
	}

	private void PushUndo(List<UndoEntry> group)
	{
		_undo.Add(group);
		while (_undo.Count > MaxUndoDepth)
		{
			_undo.RemoveAt(0);
		}
		_redo.Clear();
	}

	public override void Undo()
	{
		if (_undo.Count == 0)
		{
			return;
		}
		List<UndoEntry> group = _undo[_undo.Count - 1];
		_undo.RemoveAt(_undo.Count - 1);
		int restored = 0;
		_undoing = true;
		try
		{
			foreach (UndoEntry entry in group)
			{
				try
				{
					entry.Row.Value = entry.Previous;
					restored++;
				}
				catch
				{
					// A read-only entry cannot be restored; the rest of the group still moves back.
				}
			}
		}
		finally
		{
			_undoing = false;
		}
		CountOn();
		RaiseEdited();
		Report("已撤销 " + restored.ToString("N0") + " 个开关", true);
	}

	public override void Redo()
	{
		if (_redo.Count == 0)
		{
			return;
		}
		List<UndoEntry> group = _redo[_redo.Count - 1];
		_redo.RemoveAt(_redo.Count - 1);
		List<UndoEntry> back = new List<UndoEntry>();
		int applied = 0;
		_undoing = true;
		try
		{
			foreach (UndoEntry entry in group)
			{
				try
				{
					bool was = entry.Row.Value;
					entry.Row.Value = entry.Previous;
					back.Add(new UndoEntry(entry.Row, was));
					applied++;
				}
				catch
				{
					// A switch whose save entry vanished cannot move; the rest of the group still applies.
				}
			}
		}
		finally
		{
			_undoing = false;
		}
		if (back.Count > 0)
		{
			_undo.Add(back);
			while (_undo.Count > MaxUndoDepth)
			{
				_undo.RemoveAt(0);
			}
		}
		CountOn();
		RaiseEdited();
		Report("已重做 " + applied.ToString("N0") + " 个开关", true);
	}

	private void SetAll(bool value)
	{
		List<UndoEntry> group = new List<UndoEntry>();
		List<UndoEntry> outer = _capture;
		_capture = group;
		int changed = 0;
		try
		{
			foreach (SwitchRow row in _view.Cast<SwitchRow>())
			{
				if (row.Value != value)
				{
					row.Value = value;
					changed++;
				}
			}
		}
		finally
		{
			_capture = outer;
		}
		if (group.Count > 0)
		{
			PushUndo(group);
		}
		CountOn();
		RaiseEdited();
		Report((value ? "已开启 " : "已关闭 ") + changed.ToString("N0") + " 个开关", true);
	}

	public override void Activate()
	{
		RaiseMeta();
	}
}
