using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

internal sealed class SwitchRow : INotifyPropertyChanged
{
	private static readonly Regex IdPrefix = new Regex("^(?<id>\\d+):\\s*(?<label>.*)$", RegexOptions.Compiled);

	private readonly IGameValue<bool> _source;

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
			if (_source.Value == value)
			{
				return;
			}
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
	private readonly List<SwitchRow> _rows = new List<SwitchRow>();

	private ListCollectionView _view;

	private TextBox _filterBox;

	private TextBlock _filterHint;

	private TextBlock _metaText;

	private DispatcherTimer _filterTimer;

	private string _filter = string.Empty;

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
			int on = _rows.Count(r => r.Value);
			return "开启 " + on.ToString("N0") + " / 共 " + _rows.Count.ToString("N0");
		}
	}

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
			row.Changed += delegate
			{
				RaiseMeta();
			};
			_rows.Add(row);
		}
		UIElement toolbar = BuildToolbar();
		Grid.SetRow(toolbar, 0);
		Children.Add(toolbar);
		UIElement body = BuildList();
		Grid.SetRow(body, 1);
		Children.Add(body);
		IsBuilt = true;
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
		Grid bar = new Grid { Margin = new Thickness(20.0, 2.0, 20.0, 10.0) };
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		Grid field = new Grid { Width = 248.0, VerticalAlignment = VerticalAlignment.Center };
		_filterBox = new TextBox
		{
			Height = 32.0,
			Style = Theme.Field,
			ToolTip = "按名称或编号筛选"
		};
		_filterBox.TextChanged += OnFilterChanged;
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
		Grid.SetColumn(field, 0);
		bar.Children.Add(field);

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
			Style = Theme.PrimaryButton,
			Height = 32.0,
			ToolTip = "把筛选结果里的开关全部打开"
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
			ToolTip = "把筛选结果里的开关全部关闭"
		};
		off.Click += delegate
		{
			SetAll(false);
		};
		right.Children.Add(off);
		Grid.SetColumn(right, 2);
		bar.Children.Add(right);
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
  <StackPanel Orientation='Horizontal' Height='32' Background='Transparent'>
    <TextBlock Text='{{Binding Id}}' Width='44' Margin='20,0,8,0' VerticalAlignment='Center'
               FontFamily='{Theme.MonoFontName}' FontSize='11.5' Foreground='{Theme.Hex(Theme.MutedColor)}' />
    <CheckBox IsChecked='{{Binding Value, Mode=TwoWay}}' Content='{{Binding Label}}' VerticalAlignment='Center' />
  </StackPanel>
</DataTemplate>");
		_view = (ListCollectionView)CollectionViewSource.GetDefaultView(_rows);
		_view.Filter = FilterRow;
		list.ItemsSource = _view;
		Grid.SetRow(list, 1);
		host.Children.Add(list);
		return host;
	}

	private static Style BuildItemStyle()
	{
		Style style = new Style(typeof(ListBoxItem));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 32.0));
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
		if (_filter.Length == 0)
		{
			return true;
		}
		SwitchRow row = item as SwitchRow;
		return row != null && (row.Label.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
			|| row.Id.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	private void OnFilterChanged(object sender, TextChangedEventArgs e)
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
				_filter = _filterBox.Text.Trim();
				_view.Refresh();
			};
		}
		_filterTimer.Stop();
		_filterTimer.Start();
	}

	private void SetAll(bool value)
	{
		SetAllCore(value);
	}

	private void SetAllCore(bool value)
	{
		int changed = 0;
		foreach (SwitchRow row in _view.Cast<SwitchRow>())
		{
			if (row.Value != value)
			{
				row.Value = value;
				changed++;
			}
		}
		RaiseMeta();
		Report((value ? "已开启 " : "已关闭 ") + changed.ToString("N0") + " 个开关");
	}

	public override void Activate()
	{
		RaiseMeta();
	}
}







