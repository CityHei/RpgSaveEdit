using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

/// <summary>An editable table of integer game values (items, party, variables).</summary>
internal sealed class ValuePage : PageView, IBatchPage
{
	/// <summary>A previous value kept so one user action can be undone as a unit.</summary>
	private readonly struct UndoEntry
	{
		public UndoEntry(ValueRow row, int previous)
		{
			Row = row;
			Previous = previous;
		}

		public ValueRow Row { get; }

		public int Previous { get; }
	}

	private const double IdColumnWidth = 56.0;

	private const double IdColumnGutter = 10.0;

	private const double ValueColumnWidth = 132.0;

	private const int MaxUndoDepth = 32;

	private readonly string _title;

	private readonly bool _withSum;

	private readonly bool _grouped;

	private readonly Func<SavedGame, IReadOnlyList<IReadOnlyList<IGameValue<int>>>> _load;

	private readonly string _emptyText;

	private readonly List<List<UndoEntry>> _undo = new List<List<UndoEntry>>();

	private readonly List<List<UndoEntry>> _redo = new List<List<UndoEntry>>();

	/// <summary>Value each edited row held when the file last matched the screen.</summary>
	private readonly Dictionary<ValueRow, int> _baseline = new Dictionary<ValueRow, int>();

	private IReadOnlyList<IReadOnlyList<IGameValue<int>>> _tables;

	private List<ValueRow> _rows = new List<ValueRow>();

	private ListCollectionView _view;

	private DataGrid _grid;

	private DataGridTemplateColumn _idColumn;

	private FilterField _filter;

	private StackPanel _partySwitcher;

	private StackPanel _emptyOverlay;

	private List<UndoEntry> _capture;

	private bool _columnsReady;

	private bool _undoing;

	private int _tableIndex;

	public ValuePage(string title, bool withSum, bool grouped, string emptyText,
		Func<SavedGame, IReadOnlyList<IReadOnlyList<IGameValue<int>>>> load)
	{
		_title = title;
		_withSum = withSum;
		_grouped = grouped;
		_emptyText = emptyText;
		_load = load;
		Background = Theme.Paper;
		RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
	}

	public override string PageTitle => _title;

	public override int NodeCount => _rows.Count;

	public override string PageMeta
	{
		get
		{
			if (_rows.Count == 0)
			{
				return string.Empty;
			}
			List<ValueRow> shown = VisibleRows();
			// Counting the whole table while a filter is on made the status bar describe a
			// different screen than the one the user is looking at.
			string meta = shown.Count.ToString("N0") + " 项";
			if (shown.Count != _rows.Count)
			{
				meta += " / 共 " + _rows.Count.ToString("N0");
			}
			if (_withSum)
			{
				meta += " · 合计 " + Sum(shown.Select(r => (IGameValue<int>)r.Source));
			}
			return meta;
		}
	}

	/// <summary>The rows the grid is actually showing, i.e. after the filter.</summary>
	private List<ValueRow> VisibleRows()
	{
		if (_view == null)
		{
			return _rows;
		}
		List<ValueRow> list = new List<ValueRow>();
		foreach (object item in _view)
		{
			if (item is ValueRow row)
			{
				list.Add(row);
			}
		}
		return list;
	}

	public override bool CanUndo => _undo.Count > 0;

	public override void Build(SavedGame game)
	{
		_tables = _load(game) ?? (IReadOnlyList<IReadOnlyList<IGameValue<int>>>)Array.Empty<IReadOnlyList<IGameValue<int>>>();
		bool any = _tables.Any(t => t != null && t.Count > 0);
		if (!any)
		{
			Children.Add(EmptyBlock());
			IsBuilt = true;
			return;
		}
		UIElement toolbar = BuildToolbar();
		Grid.SetRow(toolbar, 0);
		Children.Add(toolbar);
		UIElement body = BuildGrid();
		Grid.SetRow(body, 1);
		Children.Add(body);
		LoadTable(0);
		IsBuilt = true;
	}

	private UIElement EmptyBlock()
	{
		StackPanel stack = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(40.0)
		};
		Image mark = Ui.MoodImage("tongue", 96.0, 1.0);
		if (mark != null)
		{
			mark.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
			stack.Children.Add(mark);
		}
		stack.Children.Add(new TextBlock
		{
			Text = _emptyText,
			FontFamily = Theme.UiFont,
			FontSize = 15.0,
			FontWeight = FontWeights.Medium,
			Foreground = Theme.Ink,
			HorizontalAlignment = HorizontalAlignment.Center
		});
		stack.Children.Add(new TextBlock
		{
			Text = "游戏数据库里没有这类条目，或者存档还没有这部分数据。",
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Muted,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0),
			HorizontalAlignment = HorizontalAlignment.Center
		});
		Grid.SetRow(stack, 1);
		return stack;
	}

	private UIElement BuildToolbar()
	{
		Grid bar = new Grid
		{
			Margin = new Thickness(20.0, 4.0, 20.0, 10.0)
		};
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		_partySwitcher = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 12.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		bar.Children.Add(_partySwitcher);

		_filter = new FilterField("筛选名称或编号", "按名称或编号筛选，Ctrl+F 可以直接跳到这里");
		_filter.TextChanged += ApplyFilter;
		Grid.SetColumn(_filter.Element, 1);
		bar.Children.Add(_filter.Element);
		Grid.SetColumn(_partySwitcher, 0);
		return bar;
	}

	private UIElement BuildGrid()
	{
		Grid host = new Grid();
		host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });

		Border hairline = new Border { Height = 1.0, Background = Theme.Line };
		Grid.SetRow(hairline, 0);
		host.Children.Add(hairline);

		_grid = new DataGrid
		{
			AutoGenerateColumns = false,
			HeadersVisibility = DataGridHeadersVisibility.None,
			CanUserAddRows = false,
			CanUserDeleteRows = false,
			CanUserResizeRows = false,
			CanUserResizeColumns = false,
			CanUserReorderColumns = false,
			CanUserSortColumns = false,
			SelectionMode = DataGridSelectionMode.Extended,
			SelectionUnit = DataGridSelectionUnit.FullRow,
			RowHeight = double.NaN,
			BorderThickness = new Thickness(0.0),
			Background = Theme.Paper,
			RowBackground = Brushes.Transparent,
			HorizontalGridLinesBrush = Brushes.Transparent,
			VerticalGridLinesBrush = Brushes.Transparent,
			GridLinesVisibility = DataGridGridLinesVisibility.None,
			EnableRowVirtualization = true,
			FontFamily = Theme.UiFont,
			FontSize = 13.0
		};
		ScrollViewer.SetCanContentScroll(_grid, true);
		ScrollViewer.SetHorizontalScrollBarVisibility(_grid, ScrollBarVisibility.Disabled);
		VirtualizingPanel.SetIsVirtualizing(_grid, true);
		VirtualizingPanel.SetVirtualizationMode(_grid, VirtualizationMode.Recycling);
		VirtualizingPanel.SetIsVirtualizingWhenGrouping(_grid, true);
		_grid.RowStyle = BuildRowStyle();
		_grid.CellStyle = BuildCellStyle();
		_grid.SelectionChanged += delegate
		{
			UpdateSelectionState();
		};
		_grid.PreviewKeyDown += OnGridKeyDown;
		_grid.SizeChanged += OnGridSizeChanged;

		if (_grouped)
		{
			GroupStyle groupStyle = new GroupStyle();
			groupStyle.HeaderTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <Border Background='{Theme.Hex(Theme.PaperColor)}' BorderBrush='{Theme.Hex(Theme.LineColor)}' BorderThickness='0,0,0,1'
          Padding='20,14,20,7'>
    <StackPanel Orientation='Horizontal'>
      <TextBlock Text='{{Binding Name}}' FontSize='12' FontWeight='SemiBold' Foreground='{Theme.Hex(Theme.Ink2Color)}' />
      <TextBlock Text='{{Binding ItemCount, StringFormat={{}}{{0}} 项}}' FontSize='11' Foreground='{Theme.Hex(Theme.MutedColor)}'
                 Margin='8,1,0,0' />
    </StackPanel>
  </Border>
</DataTemplate>");
			_grid.GroupStyle.Add(groupStyle);
		}

		AutomationProperties.SetAutomationId(_grid, "ValueGrid");
		Grid.SetRow(_grid, 1);
		host.Children.Add(_grid);

		// An empty result used to be a dead end: the only way out was to notice the small × up in the
		// toolbar, so the way out now sits next to the words.
		_emptyOverlay = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			Margin = new Thickness(0.0, 40.0, 0.0, 0.0)
		};
		_emptyOverlay.Children.Add(new TextBlock
		{
			Text = "没有匹配的条目",
			FontFamily = Theme.UiFont,
			FontSize = 13.0,
			Foreground = Theme.Muted,
			HorizontalAlignment = HorizontalAlignment.Center
		});
		Button clearFilter = new Button
		{
			Content = "清除筛选",
			Style = Theme.QuietButton,
			Height = 30.0,
			FontSize = 12.0,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
			HorizontalAlignment = HorizontalAlignment.Center,
			Padding = new Thickness(12.0, 4.0, 12.0, 5.0)
		};
		clearFilter.Click += delegate
		{
			_filter.Clear();
			_filter.FocusFilter();
		};
		_emptyOverlay.Children.Add(clearFilter);
		Grid.SetRow(_emptyOverlay, 1);
		host.Children.Add(_emptyOverlay);
		return host;
	}

	/// <summary>
	/// Columns are built once and reused for every table on this page: the label
	/// column takes the leftover width itself, so no manual sizing per layout pass.
	/// </summary>
	private bool _starRefreshQueued;

	/// <summary>
	/// Star columns keep the width they were measured with while rows are
	/// virtualized, so shrinking the table (opening the batch drawer, resizing
	/// the window) can leave the value column drawn past the edge. Re-asserting
	/// the star width makes the grid remeasure the rows against the new viewport.
	/// This runs after the current layout pass: changing a column width during
	/// one leaves the grid holding the temporary value.
	/// </summary>
	private void OnGridSizeChanged(object sender, SizeChangedEventArgs e)
	{
		if (_starRefreshQueued || Math.Abs(e.PreviousSize.Width - e.NewSize.Width) < 1.0)
		{
			return;
		}
		_starRefreshQueued = true;
		Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
			new Action(RefreshStarColumns));
	}

	private void RefreshStarColumns()
	{
		_starRefreshQueued = false;
		if (_grid == null)
		{
			return;
		}
		foreach (DataGridColumn column in _grid.Columns)
		{
			if (!column.Width.IsStar)
			{
				continue;
			}
			DataGridLength star = column.Width;
			// Both writes land in the same dispatcher turn, so the temporary
			// pixel width is never rendered.
			column.Width = new DataGridLength(star.Value, DataGridLengthUnitType.Pixel);
			column.Width = star;
		}
	}

	private void EnsureColumns()
	{
		if (_columnsReady)
		{
			return;
		}
		_idColumn = new DataGridTemplateColumn
		{
			Width = new DataGridLength(IdColumnGutter),
			CellTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <TextBlock Text='{{Binding Id}}' FontFamily='{Theme.MonoFontName}' FontSize='11.5' Foreground='{Theme.Hex(Theme.MutedColor)}'
             HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0' />
</DataTemplate>")
		};
		_grid.Columns.Add(_idColumn);
		_grid.Columns.Add(new DataGridTemplateColumn
		{
			Width = new DataGridLength(1.0, DataGridLengthUnitType.Star),
			CellTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <StackPanel VerticalAlignment='Center' Margin='0,3,12,3'>
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto' />
        <ColumnDefinition Width='*' />
      </Grid.ColumnDefinitions>
      <!-- the dot marks a row that differs from the file; the padding rides inside the bound
           string so rows without a dot keep their alignment -->
      <TextBlock Text='{{Binding EditedGlyph}}' FontSize='9' Foreground='{Theme.Hex(Theme.AccentColor)}'
                 VerticalAlignment='Center' />
      <TextBlock Grid.Column='1' Text='{{Binding Label}}' FontSize='13' Foreground='{Theme.Hex(Theme.InkColor)}'
                 TextTrimming='CharacterEllipsis' />
    </Grid>
    <TextBlock Text='{{Binding Description}}' FontSize='11' Foreground='{Theme.Hex(Theme.MutedColor)}'
               TextTrimming='CharacterEllipsis' Margin='0,2,0,0'>
      <TextBlock.Style>
        <Style TargetType='TextBlock'>
          <Setter Property='Visibility' Value='Collapsed' />
          <Style.Triggers>
            <DataTrigger Binding='{{Binding HasDescription}}' Value='True'>
              <Setter Property='Visibility' Value='Visible' />
            </DataTrigger>
          </Style.Triggers>
        </Style>
      </TextBlock.Style>
    </TextBlock>
  </StackPanel>
</DataTemplate>")
		});
		_grid.Columns.Add(new DataGridTemplateColumn
		{
			Width = new DataGridLength(ValueColumnWidth),
			CellTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <TextBlock Text='{{Binding ValueText}}' FontFamily='{Theme.MonoFontName}' FontSize='14.5' Foreground='{Theme.Hex(Theme.InkColor)}'
             HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,24,0' />
</DataTemplate>"),
			CellEditingTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <TextBox Text='{{Binding Value, Mode=TwoWay, UpdateSourceTrigger=LostFocus}}' FontFamily='{Theme.MonoFontName}'
           FontSize='14.5' HorizontalContentAlignment='Right' Padding='6,2' Margin='0,2,16,2' />
</DataTemplate>")
		});
		_columnsReady = true;
	}

	private Style BuildRowStyle()
	{
		Style style = new Style(typeof(DataGridRow));
		style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding("Description")));
		style.Setters.Add(new Setter(Control.TemplateProperty, Ui.Template($@"
<ControlTemplate TargetType='DataGridRow'>
  <Border x:Name='Bd' Background='Transparent' BorderBrush='{Theme.Hex(Theme.LineSoftColor)}' BorderThickness='0,0,0,1' SnapsToDevicePixels='True'>
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='3' />
        <ColumnDefinition Width='*' />
      </Grid.ColumnDefinitions>
      <Rectangle x:Name='Mark' Grid.Column='0' Fill='Transparent' />
      <DataGridCellsPresenter Grid.Column='1' ItemsPanel='{{TemplateBinding ItemsPanel}}' SnapsToDevicePixels='True' />
    </Grid>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Theme.Hex(Theme.RowHoverColor)}' />
    </Trigger>
    <Trigger Property='IsSelected' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Theme.Hex(Theme.SelectionColor)}' />
      <Setter TargetName='Mark' Property='Fill' Value='{Theme.Hex(Theme.AccentColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private Style BuildCellStyle()
	{
		Style style = new Style(typeof(DataGridCell));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Theme.Ink));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(Control.TemplateProperty, Ui.Template(@"
<ControlTemplate TargetType='DataGridCell'>
  <Border Background='Transparent' SnapsToDevicePixels='True'>
    <ContentPresenter VerticalAlignment='Center' />
  </Border>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private void LoadTable(int index)
	{
		_tableIndex = index;
		IReadOnlyList<IGameValue<int>> table = _tables[index];
		_rows = new List<ValueRow>(table.Count);
		foreach (IGameValue<int> value in table)
		{
			ValueRow row = new ValueRow(value);
			row.Writing += OnRowWriting;
			// Any path that lands a value (cell edit, batch fill, undo, redo) raises this, so the
			// "differs from the file" dot cannot be forgotten by one of them.
			row.PropertyChanged += delegate(object sender, System.ComponentModel.PropertyChangedEventArgs args)
			{
				if (args.PropertyName == "Value")
				{
					RefreshMark((ValueRow)sender);
				}
			};
			_rows.Add(row);
		}

		_partySwitcher.Children.Clear();
		if (_tables.Count > 1)
		{
			for (int i = 0; i < _tables.Count; i++)
			{
				int captured = i;
				Button tab = new Button
				{
					Content = "队伍 " + (i + 1),
					Style = i == index ? Theme.SoftButton : Theme.QuietButton,
					Height = 30.0,
					Margin = new Thickness(0.0, 0.0, 4.0, 0.0),
					FontSize = 12.0
				};
				tab.Click += delegate
				{
					if (_tableIndex != captured)
					{
						LoadTable(captured);
					}
				};
				_partySwitcher.Children.Add(tab);
			}
		}

		_view = (ListCollectionView)CollectionViewSource.GetDefaultView(_rows);
		if (_grouped)
		{
			_view.GroupDescriptions.Clear();
			_view.GroupDescriptions.Add(new PropertyGroupDescription("GroupName"));
		}
		_view.Filter = FilterRow;
		EnsureColumns();
		_idColumn.Width = new DataGridLength(_rows.Any(r => r.HasId) ? IdColumnWidth : IdColumnGutter);
		_grid.ItemsSource = _view;
		if (_filter != null && _filter.Text.Length > 0)
		{
			ApplyFilter();
		}
		UpdateSelectionState();
		RaiseMeta();
	}

	private bool FilterRow(object item)
	{
		string text = _filter.Text;
		if (text.Length == 0)
		{
			return true;
		}
		ValueRow row = item as ValueRow;
		if (row == null)
		{
			return false;
		}
		return row.Label.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Id.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Description.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private void ApplyFilter()
	{
		if (_view == null)
		{
			return;
		}
		_view.Refresh();
		_emptyOverlay.Visibility = _view.IsEmpty && _filter.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		RaiseMeta();
		UpdateSelectionState();
	}

	private void OnGridKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
		{
			FillFromCurrent();
			e.Handled = true;
		}
		else if (e.Key == Key.Escape && _grid.SelectedItems.Count > 0
			&& !(Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase))
		{
			// While a cell is being edited, Esc belongs to that edit. Clearing the selection as well
			// threw away a multi-row selection someone had just built, on the way to cancelling one
			// typo.
			_grid.UnselectAll();
			e.Handled = true;
		}
	}

	// ------------------------------------------------------------------
	// undo journal
	// ------------------------------------------------------------------
	private void OnRowWriting(ValueRow row, int previous)
	{
		if (_undoing)
		{
			return;
		}
		UndoEntry entry = new UndoEntry(row, previous);
		if (!_baseline.ContainsKey(row))
		{
			_baseline[row] = previous;
		}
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
		// A fresh edit invalidates the reverted future, same rule every editor uses.
		_redo.Clear();
	}

	/// <summary>Writes one journaled group back, collecting the mirror image so it can be undone again.</summary>
	private int ApplyGroup(List<UndoEntry> group, List<UndoEntry> opposite)
	{
		int applied = 0;
		_undoing = true;
		try
		{
			foreach (UndoEntry entry in group)
			{
				try
				{
					int was = entry.Row.Value;
					entry.Row.Value = entry.Previous;
					opposite.Add(new UndoEntry(entry.Row, was));
					applied++;
					RefreshMark(entry.Row);
				}
				catch
				{
					// A read-only entry cannot be moved; the rest of the group still applies.
				}
			}
		}
		finally
		{
			_undoing = false;
		}
		return applied;
	}

	private void RefreshMark(ValueRow row)
	{
		int saved;
		if (_baseline.TryGetValue(row, out saved))
		{
			row.Edited = row.Value != saved;
		}
	}

	public override void Undo()
	{
		if (_undo.Count == 0)
		{
			return;
		}
		List<UndoEntry> group = _undo[_undo.Count - 1];
		_undo.RemoveAt(_undo.Count - 1);
		List<UndoEntry> back = new List<UndoEntry>();
		int restored = ApplyGroup(group, back);
		if (back.Count > 0)
		{
			_redo.Add(back);
		}
		RaiseEdited();
		Report("已撤销 " + restored.ToString("N0") + " 项", true);
	}

	public override bool CanRedo => _redo.Count > 0;

	public override int UndoDepth => _undo.Count;

	public override void Redo()
	{
		if (_redo.Count == 0)
		{
			return;
		}
		List<UndoEntry> group = _redo[_redo.Count - 1];
		_redo.RemoveAt(_redo.Count - 1);
		List<UndoEntry> back = new List<UndoEntry>();
		int applied = ApplyGroup(group, back);
		if (back.Count > 0)
		{
			_undo.Add(back);
			while (_undo.Count > MaxUndoDepth)
			{
				_undo.RemoveAt(0);
			}
		}
		RaiseEdited();
		Report("已重做 " + applied.ToString("N0") + " 项", true);
	}

	public override void ClearEditedMarks()
	{
		foreach (KeyValuePair<ValueRow, int> pair in _baseline)
		{
			pair.Key.Edited = false;
		}
		_baseline.Clear();
	}

	// ------------------------------------------------------------------
	// editing
	// ------------------------------------------------------------------
	private void RunJournalized(Action mutate)
	{
		List<UndoEntry> group = new List<UndoEntry>();
		List<UndoEntry> outer = _capture;
		_capture = group;
		try
		{
			mutate();
		}
		finally
		{
			_capture = outer;
		}
		if (group.Count > 0)
		{
			PushUndo(group);
		}
	}

	private void ApplyValue(int value)
	{
		CommitEdits();
		List<ValueRow> selected = SelectedRows();
		if (selected.Count == 0)
		{
			Report("还没有选中任何行");
			return;
		}
		(int changed, int skipped) = WriteRows(selected, value);
		if (changed == 0)
		{
			Report("这 " + selected.Count.ToString("N0") + " 行在数据库里没有对应条目，改不了");
			return;
		}
		RaiseEdited();
		Report("已把 " + changed.ToString("N0") + " 项设为 " + value.ToString("N0") + Refused(skipped), true);
	}

	/// <summary>Writes one value to many rows inside a single undo group. A row whose database
	/// entry is missing throws on write, so failures are counted and handed back rather than lost.</summary>
	private (int Changed, int Skipped) WriteRows(List<ValueRow> rows, int value)
	{
		int changed = 0;
		int skipped = 0;
		RunJournalized(delegate
		{
			foreach (ValueRow row in rows)
			{
				try
				{
					row.Value = value;
					changed++;
				}
				catch
				{
					skipped++;
				}
			}
		});
		return (changed, skipped);
	}

	private static string Refused(int skipped)
	{
		return skipped > 0 ? "，另有 " + skipped.ToString("N0") + " 行在数据库里缺定义，没改" : "";
	}

	private void FillFromCurrent()
	{
		CommitEdits();
		if (!(_grid.CurrentItem is ValueRow current))
		{
			return;
		}
		int value = current.Value;
		List<ValueRow> targets = SelectedRows().Where(row => !ReferenceEquals(row, current)).ToList();
		if (targets.Count == 0)
		{
			return;
		}
		(int changed, int skipped) = WriteRows(targets, value);
		if (changed == 0)
		{
			Report("选中的行在数据库里没有对应条目，填不进去");
			return;
		}
		RaiseEdited();
		Report("已用 " + value.ToString("N0") + " 填充 " + changed.ToString("N0") + " 项" + Refused(skipped), true);
	}

	private List<ValueRow> SelectedRows()
	{
		return _grid.SelectedItems.OfType<ValueRow>().ToList();
	}

	private void SelectAllFiltered()
	{
		_grid.UnselectAll();
		foreach (object item in _view)
		{
			_grid.SelectedItems.Add(item);
		}
	}

	private void UpdateSelectionState()
	{
		SelectionChanged?.Invoke();
	}

	public event Action SelectionChanged;

	public int SelectedCount
	{
		get
		{
			return _grid == null ? 0 : _grid.SelectedItems.Count;
		}
	}

	/// <summary>Writes a value into every selected row (used by the inspector panel).</summary>
	public void ApplyValueToSelection(int value)
	{
		if (_grid == null)
		{
			return;
		}
		ApplyValue(value);
	}

	public void SelectAllVisible()
	{
		if (_grid != null)
		{
			SelectAllFiltered();
		}
	}

	public void ClearSelection()
	{
		if (_grid != null)
		{
			_grid.UnselectAll();
		}
	}

	private void CommitEdits()
	{
		_grid.CommitEdit(DataGridEditingUnit.Cell, true);
		_grid.CommitEdit(DataGridEditingUnit.Row, true);
	}

	/// <summary>Flushes a cell that is still being typed into. The window calls this on the
	/// way to the file: without it a value entered without Enter is quietly dropped.</summary>
	public void CommitPendingEdits()
	{
		if (_grid != null)
		{
			CommitEdits();
		}
	}

	public void FocusFilter()
	{
		_filter?.FocusFilter();
	}
}
