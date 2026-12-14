using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

/// <summary>An editable table of integer game values (items, party, variables).</summary>
internal sealed class ValuePage : PageView, IBatchPage
{
	private readonly string _title;

	private readonly bool _withSum;

	private readonly bool _grouped;

	private readonly bool _compact;

	private readonly bool _batchControls;

	private readonly Func<SavedGame, IReadOnlyList<IReadOnlyList<IGameValue<int>>>> _load;

	private readonly string _emptyText;

	private IReadOnlyList<IReadOnlyList<IGameValue<int>>> _tables;

	private List<ValueRow> _rows = new List<ValueRow>();

	private ListCollectionView _view;

	private DataGrid _grid;

	private DataGridColumn _labelColumn;

	private bool _hasIdColumn;



	private TextBox _filterBox;

	private TextBlock _filterHint;

	private TextBox _valueBox;

	private TextBlock _selectionText;

	private TextBlock _emptyOverlay;

	private StackPanel _partySwitcher;

	private Button _applyButton;

	private Button _clearButton;

	private DispatcherTimer _filterTimer;

	private string _filter = string.Empty;

	private int _tableIndex;

	public ValuePage(string title, bool withSum, bool grouped, string emptyText,
		Func<SavedGame, IReadOnlyList<IReadOnlyList<IGameValue<int>>>> load, bool compact = false, bool batchControls = true)
	{
		_compact = compact;
		_batchControls = batchControls;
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
			string meta = _rows.Count.ToString("N0") + " 项";
			if (_withSum)
			{
				meta += " · 合计 " + Sum(_rows.Select(r => (IGameValue<int>)r.Source));
			}
			return meta;
		}
	}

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
		UIElement body = BuildGrid();
		if (_compact)
		{
			AddFloatingBar((Grid)body);
		}
		else
		{
			UIElement toolbar = BuildToolbar();
			Grid.SetRow(toolbar, 0);
			Children.Add(toolbar);
		}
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
			Margin = new Thickness(20.0, 2.0, 20.0, 10.0)
		};
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
		_partySwitcher = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0.0, 0.0, 12.0, 0.0), VerticalAlignment = VerticalAlignment.Center };
		left.Children.Add(_partySwitcher);

		Grid field = new Grid { Width = 248.0, VerticalAlignment = VerticalAlignment.Center };
		_filterBox = new TextBox
		{
			Height = 32.0,
			Style = Theme.Field,
			ToolTip = "按名称或编号筛选，Ctrl+F 可以直接跳到这里"
		};
		_filterBox.TextChanged += OnFilterTextChanged;
		_filterBox.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && _filterBox.Text.Length > 0)
			{
				_filterBox.Clear();
				e.Handled = true;
			}
		};
		field.Children.Add(_filterBox);
		_filterHint = new TextBlock
		{
			Text = "筛选名称或编号",
			FontFamily = Theme.UiFont,
			FontSize = 13.0,
			Foreground = Theme.Muted,
			Margin = new Thickness(11.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false
		};
		field.Children.Add(_filterHint);
		left.Children.Add(field);
		Grid.SetColumn(left, 0);
		bar.Children.Add(left);

		StackPanel right = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};

		if (_batchControls)
		{
			_selectionText = new TextBlock
			{
				Text = string.Empty,
				FontFamily = Theme.UiFont,
				FontSize = 12.0,
				Foreground = Theme.Muted,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
				MinWidth = 54.0,
				TextAlignment = TextAlignment.Right
			};
			right.Children.Add(_selectionText);
		}

		if (_batchControls)
		{
			right.Children.Add(CreateValueBox());
			right.Children.Add(CreateApplyButton());
		}

		Button selectAll = null;
		if (_batchControls)
		{
			selectAll = new Button
			{
				Content = "全选",
				Style = Theme.QuietButton,
				Height = 32.0,
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				ToolTip = "选中当前筛选结果里的所有行（Ctrl+A）"
			};
			selectAll.Click += delegate
			{
				SelectAllFiltered();
			};
			right.Children.Add(selectAll);
		}

		if (_batchControls)
		{
			_clearButton = new Button
			{
				Content = "清除",
				Style = Theme.QuietButton,
				Height = 32.0,
				Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
				IsEnabled = false,
				ToolTip = "取消选择（Esc）"
			};
			_clearButton.Click += delegate
			{
				_grid.UnselectAll();
			};
			right.Children.Add(_clearButton);
		}

		Grid.SetColumn(right, 2);
		bar.Children.Add(right);

		System.Windows.Automation.AutomationProperties.SetAutomationId(_filterBox, "Filter");
		if (selectAll != null)
		{
			System.Windows.Automation.AutomationProperties.SetAutomationId(selectAll, "SelectAll");
		}
		if (_clearButton != null)
		{
			System.Windows.Automation.AutomationProperties.SetAutomationId(_clearButton, "ClearSelection");
		}
		return bar;
	}

	private Grid CreateValueBox()
	{
		_valueBox = new TextBox
		{
			Width = 78.0,
			Height = 32.0,
			Style = Theme.Field,
			FontFamily = Theme.MonoFont,
			HorizontalContentAlignment = HorizontalAlignment.Right,
			ToolTip = "要写入选中行的数值，回车即可应用"
		};
		_valueBox.PreviewTextInput += OnValuePreviewTextInput;
		_valueBox.KeyDown += OnValueKeyDown;
		Grid valueHost = new Grid { Margin = new Thickness(0.0, 0.0, 8.0, 0.0) };
		valueHost.Children.Add(_valueBox);
		TextBlock valueHint = new TextBlock
		{
			Text = "数值",
			FontFamily = Theme.UiFont,
			FontSize = 12.5,
			Foreground = Theme.Muted,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false
		};
		valueHost.Children.Add(valueHint);
		_valueBox.TextChanged += delegate
		{
			valueHint.Visibility = _valueBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_valueBox, "BatchValue");
		return valueHost;
	}

	private Button CreateApplyButton()
	{
		_applyButton = new Button
		{
			Content = "应用",
			Style = Theme.PrimaryButton,
			Height = 32.0,
			IsEnabled = false,
			ToolTip = "把上面的数值写入所有选中行（Ctrl+Enter 可用当前行的值填充）"
		};
		_applyButton.Click += delegate
		{
			ApplyValue();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_applyButton, "BatchApply");
		return _applyButton;
	}

	private void AddFloatingBar(Grid body)
	{
		StackPanel cluster = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
		_selectionText = new TextBlock
		{
			Text = "未选中",
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 12.0, 0.0)
		};
		cluster.Children.Add(_selectionText);
		cluster.Children.Add(CreateValueBox());
		cluster.Children.Add(CreateApplyButton());
		Border chip = new Border
		{
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(10.0),
			Padding = new Thickness(12.0, 8.0, 12.0, 8.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 24.0, 24.0),
			Child = cluster,
			Effect = new DropShadowEffect
			{
				BlurRadius = 14.0,
				ShadowDepth = 2.0,
				Direction = 270.0,
				Opacity = 0.14,
				Color = Theme.InkColor
			}
		};
		Grid.SetRow(chip, 1);
		body.Children.Add(chip);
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

		System.Windows.Automation.AutomationProperties.SetAutomationId(_grid, "ValueGrid");
		Grid.SetRow(_grid, 1);
		host.Children.Add(_grid);

		_emptyOverlay = new TextBlock
		{
			Text = "没有匹配的条目",
			FontFamily = Theme.UiFont,
			FontSize = 13.0,
			Foreground = Theme.Muted,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			Margin = new Thickness(0.0, 40.0, 0.0, 0.0)
		};
		Grid.SetRow(_emptyOverlay, 1);
		host.Children.Add(_emptyOverlay);
		return host;
	}

	private void ConfigureColumns(bool withId)
	{
		_grid.Columns.Clear();
		if (true)
		{
			_grid.Columns.Add(new DataGridTemplateColumn
			{
				Width = new DataGridLength(52.0),
				CellTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <TextBlock Text='{{Binding Id}}' FontFamily='{Theme.MonoFontName}' FontSize='11.5' Foreground='{Theme.Hex(Theme.MutedColor)}'
             HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0' />
</DataTemplate>")
			});
		}
		_hasIdColumn = true;
		DataGridTemplateColumn labelColumn = new DataGridTemplateColumn
		{
			Width = new DataGridLength(400.0),
			CellTemplate = Ui.DataTemplate($@"
<DataTemplate>
  <StackPanel VerticalAlignment='Center' Margin='0,3,12,3'>
    <TextBlock Text='{{Binding Label}}' FontSize='13' Foreground='{Theme.Hex(Theme.InkColor)}'
               TextTrimming='CharacterEllipsis' />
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
		};
		_labelColumn = labelColumn;
		_grid.Columns.Add(labelColumn);
		_grid.Columns.Add(new DataGridTemplateColumn
		{
			Width = new DataGridLength(120.0),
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
	}
	private void LayoutColumns()
	{
		if (_labelColumn == null || _grid == null)
		{
			return;
		}
		double available = _grid.ActualWidth - (_hasIdColumn ? 52.0 : 0.0) - 120.0;
		if (available < 160.0)
		{
			available = 160.0;
		}
		if (Math.Abs(_labelColumn.Width.Value - available) > 0.5)
		{
			_labelColumn.Width = new DataGridLength(available);
		}
	}

	private Style BuildRowStyle()
	{
		Style style = new Style(typeof(DataGridRow));
		style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding("Description")));
		style.Setters.Add(new Setter(Control.TemplateProperty, Ui.Template($@"
<ControlTemplate TargetType='DataGridRow'>
  <Border x:Name='Bd' Background='Transparent' BorderBrush='#F0ECE3' BorderThickness='0,0,0,1' SnapsToDevicePixels='True'>
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='2' />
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
      <Setter TargetName='Bd' Property='Background' Value='{Theme.Hex(Theme.AccentSoftColor)}' />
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
			_rows.Add(new ValueRow(value));
		}

		if (_partySwitcher != null)
		{
			_partySwitcher.Children.Clear();
		}
		if (_partySwitcher != null && _tables.Count > 1)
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
		ConfigureColumns(_rows.Any(r => r.HasId));
		_grid.SizeChanged += delegate
		{
			LayoutColumns();
		};
		_grid.ItemsSource = _view;
		if (_filterBox != null)
		{
			_filterBox.Clear();
		}
		UpdateSelectionState();
		RaiseMeta();
	}

	private bool FilterRow(object item)
	{
		if (_filter.Length == 0)
		{
			return true;
		}
		ValueRow row = item as ValueRow;
		if (row == null)
		{
			return false;
		}
		return row.Label.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Id.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Description.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private void OnFilterTextChanged(object sender, TextChangedEventArgs e)
	{
		_filterHint.Visibility = _filterBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
		if (_view == null)
		{
			return;
		}
		if (_filterTimer == null)
		{
			_filterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160.0) };
			_filterTimer.Tick += delegate
			{
				_filterTimer.Stop();
				ApplyFilter();
			};
		}
		_filterTimer.Stop();
		_filterTimer.Start();
	}

	private void ApplyFilter()
	{
		_filter = _filterBox.Text.Trim();
		_view.Refresh();
		_emptyOverlay.Visibility = _view.IsEmpty && _filter.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		UpdateSelectionState();
	}

	private void OnValuePreviewTextInput(object sender, TextCompositionEventArgs e)
	{
		foreach (char c in e.Text)
		{
			if (!char.IsDigit(c) && c != '-')
			{
				e.Handled = true;
				return;
			}
		}
	}

	private void OnValueKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Enter)
		{
			ApplyValue();
			e.Handled = true;
		}
	}

	private void OnGridKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
		{
			FillFromCurrent();
			e.Handled = true;
		}
		else if (e.Key == Key.Escape && _grid.SelectedItems.Count > 0)
		{
			_grid.UnselectAll();
			e.Handled = true;
		}
	}

	private void ApplyValue()
	{
		if (_valueBox.Text.Trim().Length == 0)
		{
			Report("先填一个数字");
			_valueBox.Focus();
			return;
		}
		if (!int.TryParse(_valueBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
		{
			Report("这个数字读不出来");
			_valueBox.Focus();
			_valueBox.SelectAll();
			return;
		}
		CommitEdits();
		List<ValueRow> selected = SelectedRows();
		if (selected.Count == 0)
		{
			Report("还没有选中任何行");
			return;
		}
		int changed = 0;
		foreach (ValueRow row in selected)
		{
			try
			{
				row.Value = value;
				changed++;
			}
			catch
			{
			}
		}
		RaiseMeta();
		Report("已把 " + changed.ToString("N0") + " 项设为 " + value.ToString("N0"));
	}

	private void FillFromCurrent()
	{
		CommitEdits();
		if (!(_grid.CurrentItem is ValueRow current))
		{
			return;
		}
		int value = current.Value;
		int changed = 0;
		foreach (ValueRow row in SelectedRows())
		{
			if (ReferenceEquals(row, current))
			{
				continue;
			}
			try
			{
				row.Value = value;
				changed++;
			}
			catch
			{
			}
		}
		if (changed > 0)
		{
			RaiseMeta();
			Report("已用 " + value.ToString("N0") + " 填充 " + changed.ToString("N0") + " 项");
		}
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
		int count = _grid.SelectedItems.Count;
		if (_selectionText != null)
		{
			_selectionText.Text = count == 0 ? "未选中" : "已选 " + count.ToString("N0");
		}
		if (_applyButton != null)
		{
			_applyButton.IsEnabled = count > 0;
		}
		if (_clearButton != null)
		{
			_clearButton.IsEnabled = count > 0;
		}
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
		CommitEdits();
		int changed = 0;
		foreach (ValueRow row in SelectedRows())
		{
			try
			{
				row.Value = value;
				changed++;
			}
			catch
			{
			}
		}
		RaiseMeta();
		Report("已把 " + changed.ToString("N0") + " 项设为 " + value.ToString("N0"));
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

	public void FocusFilter()
	{
		_filterBox?.Focus();
	}
}






















