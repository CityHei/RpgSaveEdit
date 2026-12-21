using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using RpgMakerSaveEdit.Editing;
using RpgMakerSaveEdit.FileSystem;

namespace RpgMakerSaveEdit;

public class MainWindow : Window
{
	private sealed class NavEntry
	{
		public string Key;

		public string Label;

		public Func<PageView> Factory;

		public PageView Page;

		public NavTab Tab;
	}

	private const string AppVersion = "0.9.4";

	private const double InspectorWidth = 248.0;

	private const double WantedWidth = 1180.0;

	private const double WantedHeight = 780.0;

	private const double SmallestWidth = 860.0;

	private const double SmallestHeight = 560.0;

	private const double EdgeMargin = 32.0;

	private static readonly TimeSpan DrawerSlide = TimeSpan.FromMilliseconds(160.0);

	private string _path;

	private StackPanel _tabs;

	private readonly ContentControl _host;

	private TextBlock _pageMeta;

	private TextBlock _statusLeft;

	private TextBlock _statusMessage;

	private TextBlock _statusHint;

	private TextBlock _fileName;

	private TextBlock _dirtyDot;

	private Border _badgeHost;

	private readonly List<NavEntry> _entries = new List<NavEntry>();

	private readonly DispatcherTimer _statusTimer;

	private Border _inspector;

	private TextBlock _inspectorTitle;

	private TextBox _inspectorValue;

	private Button _inspectorApply;

	private StackPanel _inspectorLog;

	private Button _saveButton;

	private Button _drawerToggle;

	private Grid _shell;

	private Border _overlay;

	private SavedGame _game;

	private string _currentKey;

	private bool _dirty;

	private bool _drawerWanted = true;

	private bool _drawerOpen;

	private bool _saveOnClose = true;

	public MainWindow(string path)
	{
		_path = path;
		Title = "存档编辑器";
		// A 1180x780 window does not fit a 1366x768 laptop once the taskbar is counted, and the
		// status strip at the bottom is the first thing to disappear off screen.
		Rect work = SystemParameters.WorkArea;
		Width = Math.Min(WantedWidth, Math.Max(SmallestWidth, work.Width - EdgeMargin));
		Height = Math.Min(WantedHeight, Math.Max(SmallestHeight, work.Height - EdgeMargin));
		MinWidth = Math.Min(960.0, Width);
		MinHeight = Math.Min(620.0, Height);
		WindowStartupLocation = WindowStartupLocation.CenterScreen;
		Background = Theme.Paper;
		FontFamily = Theme.UiFont;
		FontSize = 13.0;
		Foreground = Theme.Ink;
		UseLayoutRounding = true;
		SnapsToDevicePixels = true;
		Theme.Install(this);

		Grid shell = new Grid();
		_shell = shell;
		shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
		shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Content = shell;

		shell.Children.Add(BuildHeader());

		// --- content + batch drawer ----------------------------------------
		Grid contentRow = new Grid();
		contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetRow(contentRow, 1);
		shell.Children.Add(contentRow);

		_host = new ContentControl
		{
			HorizontalContentAlignment = HorizontalAlignment.Stretch,
			VerticalContentAlignment = VerticalAlignment.Stretch
		};
		contentRow.Children.Add(_host);

		_inspector = BuildInspector();
		_inspector.Visibility = Visibility.Collapsed;
		Grid.SetColumn(_inspector, 1);
		contentRow.Children.Add(_inspector);

		shell.Children.Add(BuildStatusBar());

		_statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.0) };
		_statusTimer.Tick += delegate
		{
			_statusTimer.Stop();
			_statusMessage.Visibility = Visibility.Collapsed;
			_statusHint.Visibility = Visibility.Visible;
		};

		BuildTabs();
		App.Mark("window built");
		Loaded += delegate
		{
			App.Mark("window loaded");
		};
		// Decoding starts with the window rather than on an idle beat: the parse
		// runs on its own thread, so the first paint is not pushed later.
		BeginLoad();
		PreviewKeyDown += OnWindowKeyDown;
	}

	// ------------------------------------------------------------------
	// header: identity · navigation · actions, one strip
	// ------------------------------------------------------------------
	private UIElement BuildHeader()
	{
		Grid strip = new Grid { Height = 64.0, Margin = new Thickness(24.0, 0.0, 20.0, 0.0) };
		strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetRow(strip, 0);

		StackPanel identity = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		Image mark = Ui.MoodImage("greet", 26.0, 1.0) ?? Ui.MarkImage(24.0, 1.0);
		if (mark != null)
		{
			mark.Margin = new Thickness(0.0, 0.0, 10.0, 0.0);
			mark.VerticalAlignment = VerticalAlignment.Center;
			identity.Children.Add(mark);
		}
		_fileName = new TextBlock
		{
			Text = System.IO.Path.GetFileName(_path),
			FontFamily = Theme.UiFont,
			FontSize = 14.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Theme.Ink,
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 360.0,
			ToolTip = _path
		};
		identity.Children.Add(_fileName);
		_badgeHost = new Border { Margin = new Thickness(10.0, 0.0, 0.0, 0.0), VerticalAlignment = VerticalAlignment.Center };
		identity.Children.Add(_badgeHost);
		_dirtyDot = new TextBlock
		{
			Text = "●",
			FontFamily = Theme.UiFont,
			FontSize = 11.0,
			Foreground = Theme.Danger,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			ToolTip = "有改动还没写回存档（Ctrl+S 保存）"
		};
		identity.Children.Add(_dirtyDot);
		strip.Children.Add(identity);

		_tabs = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(24.0, 0.0, 0.0, 0.0)
		};
		Grid.SetColumn(_tabs, 1);
		strip.Children.Add(_tabs);

		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		_drawerToggle = new Button
		{
			Content = "批量",
			Style = Theme.QuietButton,
			Height = 32.0,
			FontSize = 12.5,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Padding = new Thickness(11.0, 0.0, 11.0, 0.0),
			ToolTip = "显示或隐藏右侧批量面板（Ctrl+B）"
		};
		_drawerToggle.Click += delegate
		{
			_drawerWanted = !_drawerWanted;
			ApplyDrawer(true);
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_drawerToggle, "BatchToggle");
		actions.Children.Add(_drawerToggle);

		_saveButton = new Button
		{
			Content = "保存",
			Style = Theme.PrimaryButton,
			Height = 32.0,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			IsEnabled = false,
			ToolTip = "把改动写回存档（Ctrl+S）。关闭窗口同样会保存。"
		};
		_saveButton.Click += delegate
		{
			SaveChanges();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_saveButton, "SaveButton");
		actions.Children.Add(_saveButton);

		Button menu = new Button
		{
			Content = "⋯",
			Style = Theme.IconButton,
			FontSize = 16.0,
			ToolTip = "更多",
			VerticalAlignment = VerticalAlignment.Center
		};
		System.Windows.Automation.AutomationProperties.SetName(menu, "更多");
		System.Windows.Automation.AutomationProperties.SetAutomationId(menu, "MoreMenu");
		menu.Click += delegate
		{
			ContextMenu context = menu.ContextMenu;
			context.PlacementTarget = menu;
			// The stock placement is MousePoint, which is right for a real right-click but wrong here:
			// opening from the keyboard (or from a test) dropped the menu wherever the pointer last sat.
			context.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
			context.IsOpen = true;
		};
		ContextMenu context = new ContextMenu
		{
			Style = Theme.MenuPopup,
			HasDropShadow = true
		};
		MenuItem undo = Menu("撤销上一步", "Ctrl+Z", delegate
		{
			UndoActive();
		});
		MenuItem open = Menu("打开其他存档…", "Ctrl+O", delegate
		{
			OpenOther();
		});
		MenuItem about = Menu("快捷键与关于", "", delegate
		{
			ShowAbout();
		});
		MenuItem discard = Menu("不保存并退出", "", delegate
		{
			if (!ConfirmLoseWork())
			{
				return;
			}
			_saveOnClose = false;
			Close();
		});
		// The only destructive exit in the app: it must not look like every other row.
		discard.Foreground = Theme.Danger;
		context.Items.Add(undo);
		context.Items.Add(open);
		context.Items.Add(about);
		context.Items.Add(new Separator { Style = Theme.MenuSeparator });
		context.Items.Add(discard);
		menu.ContextMenu = context;
		actions.Children.Add(menu);
		Grid.SetColumn(actions, 2);
		strip.Children.Add(actions);

		return new Border
		{
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(0.0, 0.0, 0.0, 1.0),
			Child = strip
		};
	}

	private static MenuItem Menu(string header, string gesture, RoutedEventHandler onClick)
	{
		MenuItem item = new MenuItem { Header = header, Style = Theme.MenuItemStyle };
		item.Click += onClick;
		if (gesture.Length > 0)
		{
			item.InputGestureText = gesture;
		}
		return item;
	}

	private UIElement BuildStatusBar()
	{
		// The drawer sits in the row above, so the strip runs the full width and
		// its surface colour continues under the drawer instead of stopping short.
		Border status = new Border
		{
			Height = 30.0,
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(0.0, 1.0, 0.0, 0.0)
		};
		Grid.SetRow(status, 2);

		Grid grid = new Grid { Margin = new Thickness(24.0, 0.0, 24.0, 0.0) };
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		status.Child = grid;

		_statusLeft = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center
		};
		grid.Children.Add(_statusLeft);

		_pageMeta = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		};
		Grid.SetColumn(_pageMeta, 1);
		grid.Children.Add(_pageMeta);

		StackPanel right = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(right, 2);
		_statusHint = new TextBlock
		{
			Text = "Ctrl / Shift 多选 · Ctrl+Enter 填充 · Ctrl+Z 撤销 · Ctrl+F 筛选",
			FontFamily = Theme.UiFont,
			FontSize = 11.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center
		};
		right.Children.Add(_statusHint);
		_statusMessage = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			FontWeight = FontWeights.Medium,
			Foreground = Theme.Accent,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0),
			Visibility = Visibility.Collapsed
		};
		right.Children.Add(_statusMessage);
		grid.Children.Add(right);
		return status;
	}

	// ------------------------------------------------------------------
	// keyboard
	// ------------------------------------------------------------------
	private void OnWindowKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Escape && _overlay != null && _overlay.Visibility == Visibility.Visible)
		{
			_overlay.Visibility = Visibility.Collapsed;
			e.Handled = true;
			return;
		}
		// Shift may ride along (Ctrl+Shift+Z is redo), so test for Control rather than equality.
		if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
		{
			return;
		}
		bool shifting = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
		// This handler runs on the tunnel, before the focused control sees the key, so the
		// shortcuts that collide with text editing must step aside while a box has focus.
		bool typing = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;
		switch (e.Key)
		{
		case Key.S:
			SaveChanges();
			e.Handled = true;
			break;
		case Key.Z:
			if (!typing)
			{
				// Ctrl+Shift+Z, and Ctrl+Y, put back what Ctrl+Z took away: undo used to be one-way,
				// so a mis-hit could only be repaired by retyping the whole batch.
				if (shifting)
				{
					RedoActive();
				}
				else
				{
					UndoActive();
				}
				e.Handled = true;
			}
			break;
		case Key.Y:
			if (!typing)
			{
				RedoActive();
				e.Handled = true;
			}
			break;
		case Key.A:
			// The "全选" button promises this one; a cell or the filter box keeps it for text.
			if (!typing && _host.Content is IBatchPage batch)
			{
				batch.SelectAllVisible();
				e.Handled = true;
			}
			break;
		case Key.B:
			_drawerWanted = !_drawerWanted;
			ApplyDrawer(true);
			e.Handled = true;
			break;
		case Key.O:
			OpenOther();
			e.Handled = true;
			break;
		case Key.F:
			if (_game != null && _host.Content is ValuePage page)
			{
				page.FocusFilter();
				e.Handled = true;
			}
			break;
		}
	}

	// ------------------------------------------------------------------
	// pages
	// ------------------------------------------------------------------
	private void BuildTabs()
	{
		_tabs.Children.Clear();
		_entries.Clear();
		AddEntry("party", "队伍", delegate
		{
			return new ValuePage("队伍", withSum: false, grouped: true, "这里还没有队伍数据",
				g => new IReadOnlyList<IGameValue<int>>[1] { g.GetParty() });
		});
		AddEntry("items", "物品", delegate
		{
			return new ValuePage("物品", withSum: true, grouped: true, "这里还没有物品",
				g => g.GetItems(new List<string>()).ToList());
		});
		AddEntry("switches", "开关", delegate
		{
			return new SwitchPage();
		});
		AddEntry("variables", "变量", delegate
		{
			return new ValuePage("变量", withSum: false, grouped: false, "这里还没有变量",
				g => new IReadOnlyList<IGameValue<int>>[1] { g.GetVariables().Variables });
		});
	}

	private void AddEntry(string key, string label, Func<PageView> factory)
	{
		NavEntry entry = new NavEntry { Key = key, Label = label, Factory = factory };
		NavTab tab = new NavTab(label);
		tab.Click += delegate
		{
			if (_game != null)
			{
				Select(key);
			}
		};
		entry.Tab = tab;
		_entries.Add(entry);
		_tabs.Children.Add(tab);
	}

	private void Select(string key)
	{
		NavEntry entry = _entries.FirstOrDefault(e => e.Key == key);
		if (entry == null || _game == null)
		{
			return;
		}
		if (entry.Page == null)
		{
			entry.Page = entry.Factory();
			entry.Page.Message += ShowMessage;
			entry.Page.MetaChanged += delegate
			{
				if (_currentKey == key)
				{
					_pageMeta.Text = entry.Page.PageMeta;
				}
			};
			entry.Page.Changed += delegate
			{
				MarkDirty();
			};
			if (entry.Page is IBatchPage batchPage)
			{
				batchPage.SelectionChanged += delegate
				{
					if (_currentKey == key)
					{
						UpdateInspector();
					}
				};
			}
		}
		if (!entry.Page.IsBuilt)
		{
			Mouse.OverrideCursor = Cursors.Wait;
			try
			{
				entry.Page.Build(_game);
			}
			finally
			{
				Mouse.OverrideCursor = null;
			}
		}
		_currentKey = key;
		foreach (NavEntry other in _entries)
		{
			other.Tab.IsActive = other.Key == key;
		}
		_host.Content = entry.Page;
		_pageMeta.Text = entry.Page.PageMeta;
		ApplyDrawer();
		entry.Page.Activate();
		UpdateInspector();
		entry.Page.Opacity = 0.0;
		entry.Page.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(120.0)));
	}

	private PageView ActivePage
	{
		get
		{
			NavEntry entry = _entries.FirstOrDefault(e => e.Key == _currentKey);
			return entry?.Page;
		}
	}

	private void UndoActive()
	{
		PageView page = ActivePage;
		if (page == null || !page.CanUndo)
		{
			// Undo stacks live per page, so a flat "撤销不了" reads as "the app ate my undo".
			ShowMessage(OtherPageHas("撤销"));
			return;
		}
		page.Undo();
	}

	private void RedoActive()
	{
		PageView page = ActivePage;
		if (page == null || !page.CanRedo)
		{
			ShowMessage(OtherPageHas("重做"));
			return;
		}
		page.Redo();
	}

	/// <summary>Names the page that does still hold reversible steps, if any.</summary>
	private string OtherPageHas(string verb)
	{
		foreach (NavEntry entry in _entries)
		{
			if (entry.Page == null || entry.Key == _currentKey)
			{
				continue;
			}
			bool has = verb == "重做" ? entry.Page.CanRedo : entry.Page.CanUndo;
			if (has)
			{
				return verb + "要先切回「" + entry.Page.PageTitle + "」那一页，那里还有 " + entry.Page.UndoDepth + " 步";
			}
		}
		return "这一页没有可" + verb + "的改动";
	}

	// ------------------------------------------------------------------
	// batch drawer
	// ------------------------------------------------------------------
	private Border BuildInspector()
	{
		StackPanel stack = new StackPanel { Width = InspectorWidth - 36.0, Margin = new Thickness(18.0, 18.0, 18.0, 18.0) };
		stack.Children.Add(Theme.Text("批量操作", 10.5, Theme.Muted));
		_inspectorTitle = Theme.Text("未选中任何行", 14.0, Theme.Ink, FontWeights.SemiBold);
		_inspectorTitle.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stack.Children.Add(_inspectorTitle);

		TextBlock hint = Theme.Text("选中行后，在这里一次改完。", 11.0, Theme.Muted);
		hint.TextWrapping = TextWrapping.Wrap;
		hint.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		stack.Children.Add(hint);

		StackPanel valueRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0.0, 16.0, 0.0, 0.0) };
		// The box used to be a nameless empty rectangle: nothing said what belonged in it, and a
		// screen reader announced it as "edit".
		TextBlock valueLabel = Theme.Text("写入值", 11.5, Theme.Muted);
		valueLabel.VerticalAlignment = VerticalAlignment.Center;
		valueLabel.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		valueRow.Children.Add(valueLabel);
		_inspectorValue = new TextBox
		{
			Width = 84.0,
			Height = 34.0,
			Style = Theme.Field,
			FontFamily = Theme.MonoFont,
			FontSize = 14.0,
			HorizontalContentAlignment = HorizontalAlignment.Right,
			IsEnabled = false,
			ToolTip = "要一次性写进所有选中行的数值"
		};
		System.Windows.Automation.AutomationProperties.SetName(_inspectorValue, "写入值");
		_inspectorValue.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				ApplyFromInspector();
				e.Handled = true;
			}
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_inspectorValue, "BatchValue");
		valueRow.Children.Add(_inspectorValue);

		_inspectorApply = new Button
		{
			Content = "应用",
			Style = Theme.PrimaryButton,
			Height = 34.0,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			IsEnabled = false
		};
		_inspectorApply.Click += delegate
		{
			ApplyFromInspector();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(_inspectorApply, "BatchApply");
		valueRow.Children.Add(_inspectorApply);
		stack.Children.Add(valueRow);

		StackPanel links = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0.0, 10.0, 0.0, 0.0) };
		Button all = new Button
		{
			Content = "全选",
			Style = Theme.QuietButton,
			Height = 28.0,
			FontSize = 12.0,
			Padding = new Thickness(9.0, 3.0, 9.0, 4.0),
			ToolTip = "选中当前筛选结果里的所有行（Ctrl+A）"
		};
		all.Click += delegate
		{
			(_host.Content as IBatchPage)?.SelectAllVisible();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(all, "SelectAll");
		links.Children.Add(all);

		Button clear = new Button
		{
			Content = "清除",
			Style = Theme.QuietButton,
			Height = 28.0,
			FontSize = 12.0,
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
			Padding = new Thickness(9.0, 3.0, 9.0, 4.0),
			ToolTip = "取消选择（Esc）"
		};
		clear.Click += delegate
		{
			(_host.Content as IBatchPage)?.ClearSelection();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(clear, "ClearSelection");
		links.Children.Add(clear);

		Button undoLink = new Button
		{
			Content = "撤销",
			Style = Theme.QuietButton,
			Height = 28.0,
			FontSize = 12.0,
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
			Padding = new Thickness(9.0, 3.0, 9.0, 4.0),
			ToolTip = "回退上一步改动（Ctrl+Z）"
		};
		undoLink.Click += delegate
		{
			UndoActive();
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(undoLink, "Undo");
		links.Children.Add(undoLink);
		stack.Children.Add(links);

		stack.Children.Add(new Border { Height = 1.0, Background = Theme.Line, Margin = new Thickness(0.0, 16.0, 0.0, 12.0) });
		stack.Children.Add(Theme.Text("本次改动", 10.5, Theme.Muted));
		_inspectorLog = new StackPanel { Margin = new Thickness(0.0, 8.0, 0.0, 0.0) };
		stack.Children.Add(_inspectorLog);

		Border drawer = new Border
		{
			Width = InspectorWidth,
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(1.0, 0.0, 0.0, 0.0),
			ClipToBounds = true,
			Child = stack
		};
		System.Windows.Automation.AutomationProperties.SetAutomationId(drawer, "BatchDrawer");
		return drawer;
	}

	/// <summary>
	/// Shows the drawer when the user wants it and the current page can batch edit.
	/// Switching pages is not an animation: the table should already be laid out at
	/// its final width when the new page measures its rows.
	/// </summary>
	private void ApplyDrawer(bool animate = false)
	{
		PageView page = ActivePage;
		bool supportsBatch = page is IBatchPage && page.NodeCount > 0;
		SetDrawerOpen(_drawerWanted && supportsBatch, animate);
	}

	/// <summary>
	/// Opens or closes the batch drawer. The inner panel keeps its width so the
	/// content slides in behind the edge instead of reflowing.
	/// </summary>
	private void SetDrawerOpen(bool open, bool animate = true)
	{
		// Styled before the early return, and from what is actually on screen rather than what was
		// asked for: on a page with no batch support the drawer never opens, so the button used to
		// keep its lit look forever while nothing was lit.
		if (_drawerToggle != null)
		{
			_drawerToggle.Style = open ? Theme.SoftButton : Theme.QuietButton;
		}
		if (_drawerOpen == open || _inspector == null)
		{
			return;
		}
		_drawerOpen = open;
		if (!animate)
		{
			_inspector.BeginAnimation(WidthProperty, null);
			_inspector.Width = open ? InspectorWidth : 0.0;
			_inspector.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
			return;
		}
		if (!open)
		{
			AnimateDrawer(InspectorWidth, 0.0);
			return;
		}
		_inspector.Visibility = Visibility.Visible;
		AnimateDrawer(0.0, InspectorWidth);
	}

	private void AnimateDrawer(double from, double to)
	{
		DoubleAnimation width = new DoubleAnimation(from, to, DrawerSlide)
		{
			EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
		};
		_inspector.BeginAnimation(WidthProperty, width);
		if (to > 0.0)
		{
			return;
		}
		// Collapse after the slide so the panel does not snap away mid-animation.
		Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
		{
			if (!_drawerOpen)
			{
				_inspector.Visibility = Visibility.Collapsed;
			}
		}));
	}

	private void ApplyFromInspector()
	{
		if (!(_host.Content is IBatchPage batch))
		{
			return;
		}
		if (!int.TryParse(_inspectorValue.Text.Trim(), System.Globalization.NumberStyles.Integer,
			System.Globalization.CultureInfo.InvariantCulture, out int value))
		{
			ShowMessage("先填一个数字");
			_inspectorValue.Focus();
			_inspectorValue.SelectAll();
			return;
		}
		batch.ApplyValueToSelection(value);
	}

	private void UpdateInspector()
	{
		IBatchPage batch = _host.Content as IBatchPage;
		int count = batch == null ? 0 : batch.SelectedCount;
		_inspectorTitle.Text = count == 0 ? "未选中任何行" : "已选 " + count.ToString("N0") + " 项";
		_inspectorValue.IsEnabled = count > 0;
		_inspectorApply.IsEnabled = count > 0;
		if (count > 0 && !_drawerOpen)
		{
			// Selecting rows is the moment the panel earns its space.
			_drawerWanted = true;
			ApplyDrawer(true);
		}
	}

	private void LogChange(string text)
	{
		if (_inspectorLog == null)
		{
			return;
		}
		TextBlock line = Theme.Text(DateTime.Now.ToString("HH:mm") + "  " + text, 11.0, Theme.Ink2);
		line.TextWrapping = TextWrapping.Wrap;
		line.Margin = new Thickness(0.0, 0.0, 0.0, 5.0);
		_inspectorLog.Children.Insert(0, line);
		while (_inspectorLog.Children.Count > 6)
		{
			_inspectorLog.Children.RemoveAt(_inspectorLog.Children.Count - 1);
		}
	}

	// ------------------------------------------------------------------
	// loading / errors
	// ------------------------------------------------------------------
	private async void BeginLoad()
	{
		App.Mark("load begin");
		ShowLoading();
		Stopwatch watch = Stopwatch.StartNew();
		string path = _path;
		try
		{
			SavedGame game = await System.Threading.Tasks.Task.Run(() =>
			{
				SavedGame created = SavedGameFactory.Create(new FileAdapter(path));
				created.Prepare();
				return created;
			});
			watch.Stop();
			_game = game;
			ApplyLoaded(game, watch.ElapsedMilliseconds);
		}
		catch (Exception exception)
		{
			ShowError(exception);
		}
	}

	private async void Reload(string path)
	{
		ShowLoading();
		Stopwatch watch = Stopwatch.StartNew();
		_path = path;
		_dirty = false;
		UpdateSaveUi();
		try
		{
			SavedGame game = await System.Threading.Tasks.Task.Run(() =>
			{
				SavedGame created = SavedGameFactory.Create(new FileAdapter(path));
				created.Prepare();
				return created;
			});
			watch.Stop();
			_game = game;
			_currentKey = null;
			BuildTabs();
			ApplyLoaded(game, watch.ElapsedMilliseconds);
		}
		catch (Exception exception)
		{
			ShowError(exception);
		}
	}

	private void ApplyLoaded(SavedGame game, long elapsedMs)
	{
		Title = System.IO.Path.GetFileName(_path) + " · 存档编辑器";
		_fileName.Text = System.IO.Path.GetFileName(_path);
		_fileName.ToolTip = _path;
		_badgeHost.Child = Ui.Badge(Display.FormatKind(System.IO.Path.GetExtension(_path)), Theme.Accent, Theme.AccentSoft);
		bool canVariables = game.CanEditVariables;
		foreach (NavEntry entry in _entries)
		{
			bool enabled = entry.Key == "party" || entry.Key == "items" || canVariables;
			entry.Tab.IsEnabled = enabled;
			entry.Tab.ToolTip = enabled ? null : (entry.Key == "switches" ? "这个存档读不到游戏数据库里的开关名" : "这个存档读不到游戏数据库里的变量名");
		}
		_statusLeft.Foreground = Theme.Muted;
		_statusLeft.Text = Display.FormatKind(System.IO.Path.GetExtension(_path)) + " 存档 · 读取 " + elapsedMs + " ms";
		App.Mark("data ready");
		// Without this the header button reads "保存" (disabled) at launch but "已保存" after the
		// first save, i.e. the same clean state wearing two faces.
		UpdateSaveUi();
		Select("party");
		App.Mark("first page shown");
	}

	private void ShowLoading()
	{
		foreach (NavEntry entry in _entries)
		{
			entry.Tab.IsEnabled = false;
		}
		_pageMeta.Text = string.Empty;
		_statusLeft.Foreground = Theme.Muted;
		_statusLeft.Text = "正在读取 " + System.IO.Path.GetFileName(_path);

		StackPanel stack = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		Image mood = Ui.MoodImage("stretch", 108.0, 1.0);
		if (mood != null)
		{
			mood.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
			stack.Children.Add(mood);
		}
		stack.Children.Add(new TextBlock
		{
			Text = "正在读取存档",
			FontFamily = Theme.UiFont,
			FontSize = 14.0,
			Foreground = Theme.Ink2,
			HorizontalAlignment = HorizontalAlignment.Center
		});
		Border track = new Border
		{
			Width = 160.0,
			Height = 2.0,
			CornerRadius = new CornerRadius(1.0),
			Background = Theme.AccentSoft,
			ClipToBounds = true,
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		Rectangle runner = new Rectangle { Width = 52.0, Height = 2.0, Fill = Theme.Accent, RadiusX = 1.0, RadiusY = 1.0 };
		TranslateTransform offset = new TranslateTransform();
		runner.RenderTransform = offset;
		track.Child = runner;
		stack.Children.Add(track);
		DoubleAnimation slide = new DoubleAnimation(-52.0, 160.0, TimeSpan.FromMilliseconds(1300.0))
		{
			RepeatBehavior = RepeatBehavior.Forever
		};
		offset.BeginAnimation(TranslateTransform.XProperty, slide);
		SetDrawerOpen(false);
		_host.Content = stack;
	}

	private void ShowError(Exception exception)
	{
		try
		{
			System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rpgse-error.txt"), exception.ToString());
		}
		catch
		{
		}
		StackPanel stack = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MaxWidth = 460.0
		};
		Image mood = Ui.MoodImage("oops", 104.0, 1.0);
		if (mood != null)
		{
			mood.Margin = new Thickness(0.0, 0.0, 0.0, 12.0);
			stack.Children.Add(mood);
		}
		stack.Children.Add(new TextBlock
		{
			Text = "打不开这个存档",
			FontFamily = Theme.UiFont,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Theme.Ink,
			HorizontalAlignment = HorizontalAlignment.Center
		});
		stack.Children.Add(new TextBlock
		{
			Text = Display.ErrorText(exception),
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Danger,
			TextWrapping = TextWrapping.Wrap,
			TextAlignment = TextAlignment.Center,
			Margin = new Thickness(0.0, 8.0, 0.0, 6.0)
		});
		stack.Children.Add(new TextBlock
		{
			Text = "存档文件本身没有被改动，可以换个文件再试。",
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			Foreground = Theme.Muted,
			TextAlignment = TextAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 0.0, 18.0)
		});
		StackPanel buttons = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		Button retry = new Button { Content = "重新读取", Style = Theme.QuietButton, Height = 32.0 };
		retry.Click += delegate
		{
			BeginLoad();
		};
		buttons.Children.Add(retry);
		Button choose = new Button
		{
			Content = "选择其他存档",
			Style = Theme.PrimaryButton,
			Height = 32.0,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		};
		choose.Click += delegate
		{
			OpenOther();
		};
		buttons.Children.Add(choose);
		stack.Children.Add(buttons);
		_host.Content = stack;
		SetDrawerOpen(false);
		_pageMeta.Text = string.Empty;
		_statusLeft.Text = "读取失败";
		_statusLeft.Foreground = Theme.Danger;
	}

	// ------------------------------------------------------------------
	// saving
	// ------------------------------------------------------------------
	private void MarkDirty()
	{
		if (!_dirty)
		{
			_dirty = true;
		}
		UpdateSaveUi();
	}

	private void UpdateSaveUi()
	{
		if (_saveButton == null)
		{
			return;
		}
		_dirtyDot.Visibility = _dirty ? Visibility.Visible : Visibility.Collapsed;
		_saveButton.Content = _dirty ? "保存" : "已保存";
		_saveButton.Style = _dirty ? Theme.PrimaryButton : Theme.QuietButton;
		_saveButton.IsEnabled = _dirty;
	}

	/// <summary>Writes every pending change back to the save file.</summary>
	private bool SaveChanges()
	{
		if (_game == null)
		{
			ShowMessage("存档还没读进来");
			return false;
		}
		// A cell that is still being typed into has not reached the model yet.
		(_host.Content as ValuePage)?.CommitPendingEdits();
		Mouse.OverrideCursor = Cursors.Wait;
		try
		{
			Stopwatch watch = Stopwatch.StartNew();
			bool backupAlready = _game.LastBackupPath != null;
			_game.Save();
			watch.Stop();
			_dirty = false;
			// The screen now matches the file, so the "differs from the file" marks are false again.
			foreach (NavEntry entry in _entries)
			{
				entry.Page?.ClearEditedMarks();
			}
			UpdateSaveUi();
			// Say it once: this is the moment the user learns the safety net exists.
			string note = !backupAlready && _game.LastBackupPath != null ? " · 已留 .bak" : string.Empty;
			ShowMessage("已保存 · " + watch.ElapsedMilliseconds + " ms" + note, true);
			return true;
		}
		catch (Exception exception)
		{
			Log.LogException(exception);
			MessageBox.Show(this, "保存失败。\n\n" + Display.ErrorText(exception), "存档编辑器", MessageBoxButton.OK, MessageBoxImage.Warning);
			return false;
		}
		finally
		{
			Mouse.OverrideCursor = null;
		}
	}

	private void OpenOther()
	{
		if (_dirty && !ConfirmDiscard())
		{
			return;
		}
		OpenFileDialog dialog = new OpenFileDialog
		{
			Filter = "RPG Maker 存档|*.rpgsave;*.rmmzsave;*.rvdata;*.rvdata2;*.rxdata"
		};
		if (dialog.ShowDialog(this) == true)
		{
			Reload(dialog.FileName);
		}
	}

	/// <summary>
	/// The only guard between a session of edits and throwing them away, used by the exit path that
	/// deliberately does not save. Returns true when it is fine to continue.
	/// </summary>
	private bool ConfirmLoseWork()
	{
		if (!_dirty)
		{
			return true;
		}
		return MessageBox.Show(this,
			"还有改动没有写进存档，退出就找不回来了。\n\n（如果之前存过盘，存档旁边会有一份同名的 .bak，能救回上一次写盘前的样子。）",
			"丢掉改动", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK;
	}

	private bool ConfirmDiscard()
	{
		MessageBoxResult result = MessageBox.Show(this,
			"还有改动没有写回存档。\n\n「是」：先保存，再打开新存档\n「否」：丢掉改动，直接打开\n「取消」：留在这里",
			"存档编辑器", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
		if (result == MessageBoxResult.Cancel)
		{
			return false;
		}
		if (result == MessageBoxResult.Yes)
		{
			return SaveChanges();
		}
		_dirty = false;
		UpdateSaveUi();
		return true;
	}

	private void ShowAbout()
	{
		if (_overlay == null)
		{
			_overlay = new Border
			{
				Background = new SolidColorBrush(Color.FromArgb(0x30, 0x2B, 0x26, 0x22)),
				Visibility = Visibility.Collapsed
			};
			Grid.SetRow(_overlay, 0);
			Grid.SetRowSpan(_overlay, 3);
			_shell.Children.Add(_overlay);
			_overlay.MouseLeftButtonDown += delegate
			{
				_overlay.Visibility = Visibility.Collapsed;
			};

			Border card = new Border
			{
				Width = 440.0,
				Background = Theme.Surface,
				BorderBrush = Theme.Line,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(14.0),
				Padding = new Thickness(22.0),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Effect = new System.Windows.Media.Effects.DropShadowEffect
				{
					BlurRadius = 24.0,
					ShadowDepth = 6.0,
					Direction = 270.0,
					Opacity = 0.16,
					Color = Theme.InkColor
				}
			};
			card.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
			{
				e.Handled = true;
			};
			_overlay.Child = card;

			StackPanel stack = new StackPanel();
			card.Child = stack;
			Image mood = Ui.MoodImage("cheer", 88.0, 1.0);
			if (mood != null)
			{
				mood.HorizontalAlignment = HorizontalAlignment.Left;
				mood.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
				stack.Children.Add(mood);
			}
			stack.Children.Add(Theme.Text("存档编辑器 " + AppVersion, 16.0, Theme.Ink, FontWeights.SemiBold));
			TextBlock notes = Theme.Text("RPG Maker MV / MZ / VX / VX Ace / XP 存档", 11.5, Theme.Muted);
			notes.Margin = new Thickness(0.0, 4.0, 0.0, 14.0);
			stack.Children.Add(notes);

			AddKey(stack, "Ctrl + S", "保存回存档（关窗口同样会保存）");
			AddKey(stack, "Ctrl + O", "打开别的存档");
			AddKey(stack, "Ctrl + Z", "撤销上一步改动");
			AddKey(stack, "Ctrl / Shift 单击", "加选、连选");
			AddKey(stack, "Ctrl + Enter", "把当前行的值填到所有选中行");
			AddKey(stack, "Ctrl + A", "全选当前筛选结果");
			AddKey(stack, "Ctrl + F", "跳到筛选框");
			AddKey(stack, "Ctrl + B", "显示 / 隐藏批量面板");
			AddKey(stack, "Esc", "清除选择 / 关闭弹层");

			TextBlock caution = Theme.Text("改动先留在内存里，点「保存」或关窗口时才写回文件。每个存档第一次被写入前，会在旁边留一份同名的 .bak（游戏读不到它），出问题可以拿它还原上一版。", 11.0, Theme.Ink2);
			caution.TextWrapping = TextWrapping.Wrap;
			caution.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
			stack.Children.Add(caution);

			Button close = new Button
			{
				Content = "知道了",
				Style = Theme.QuietButton,
				HorizontalAlignment = HorizontalAlignment.Left,
				Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
			};
			close.Click += delegate
			{
				_overlay.Visibility = Visibility.Collapsed;
			};
			stack.Children.Add(close);
		}
		_overlay.Visibility = Visibility.Visible;
	}

	private static void AddKey(StackPanel stack, string keys, string what)
	{
		Grid row = new Grid { Margin = new Thickness(0.0, 0.0, 0.0, 8.0) };
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150.0) });
		row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		TextBlock key = Theme.Text(keys, 11.0, Theme.Ink, null, mono: true);
		row.Children.Add(key);
		TextBlock desc = Theme.Text(what, 11.5, Theme.Ink2);
		Grid.SetColumn(desc, 1);
		row.Children.Add(desc);
		stack.Children.Add(row);
	}

	/// <summary>
	/// Puts a line in the status bar. Only real mutations reach 「本次改动」: routing every toast in
	/// there ("先填一个数字", "已保存 · 8 ms") turned a change log into a message history nobody trusts.
	/// </summary>
	private void ShowMessage(string text, bool logged = false)
	{
		if (logged)
		{
			LogChange(text);
		}
		_statusMessage.Text = text;
		_statusMessage.Visibility = Visibility.Visible;
		_statusHint.Visibility = Visibility.Collapsed;
		_statusTimer.Stop();
		_statusTimer.Start();
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		if (_game != null && _saveOnClose && _dirty)
		{
			if (!SaveChanges())
			{
				e.Cancel = true;
			}
		}
		base.OnClosing(e);
	}
}

/// <summary>A header destination: a quiet pill that fills in when it is the current page.</summary>
internal sealed class NavTab : Button
{
	private readonly TextBlock _label;

	private readonly Border _pill;

	private bool _active;

	public NavTab(string label)
	{
		Height = 34.0;
		Background = Brushes.Transparent;
		BorderThickness = new Thickness(0.0);
		Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		Cursor = Cursors.Hand;
		VerticalAlignment = VerticalAlignment.Center;
		Template = Ui.Template(@"
<ControlTemplate TargetType='Button'>
  <Border Background='Transparent' SnapsToDevicePixels='True'>
    <ContentPresenter Margin='0' />
  </Border>
</ControlTemplate>");

		_label = Theme.Text(label, 13.5, Theme.Ink2);
		_label.HorizontalAlignment = HorizontalAlignment.Center;
		_label.VerticalAlignment = VerticalAlignment.Center;

		_pill = new Border
		{
			Background = Brushes.Transparent,
			BorderBrush = Brushes.Transparent,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(17.0),
			SnapsToDevicePixels = true
		};

		Grid inner = new Grid { MinWidth = 62.0 };
		inner.Children.Add(_pill);
		inner.Children.Add(_label);
		Content = inner;

		System.Windows.Automation.AutomationProperties.SetName(this, label);
		System.Windows.Automation.AutomationProperties.SetAutomationId(this, "Tab_" + label);

		MouseEnter += delegate
		{
			if (!_active && IsEnabled)
			{
				_pill.Background = Theme.RowHover;
			}
		};
		MouseLeave += delegate
		{
			if (!_active)
			{
				_pill.Background = Brushes.Transparent;
			}
		};
		// A tab that cannot be opened has to look like it: disabled tabs used to keep the same ink
		// and the same hand cursor as the working ones, inviting clicks that did nothing.
		IsEnabledChanged += delegate
		{
			_label.Opacity = IsEnabled ? 1.0 : 0.45;
			Cursor = IsEnabled ? Cursors.Hand : Cursors.Arrow;
			if (!IsEnabled && !_active)
			{
				_pill.Background = Brushes.Transparent;
			}
		};
	}

	public bool IsActive
	{
		set
		{
			_active = value;
			_label.Foreground = value ? Theme.Ink : Theme.Ink2;
			_label.FontWeight = value ? FontWeights.SemiBold : FontWeights.Normal;
			_pill.Background = value ? Theme.AccentSoft : Brushes.Transparent;
			_pill.BorderBrush = value ? Theme.AccentLine : Brushes.Transparent;
		}
	}
}
