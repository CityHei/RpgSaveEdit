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

	private readonly string _path;

	private readonly StackPanel _tabs;

	private readonly ContentControl _host;

	private readonly TextBlock _meta;

	private readonly TextBlock _statusLeft;

	private readonly StackPanel _statusRight;

	private readonly TextBlock _statusMessage;

	private readonly TextBlock _statusHint;

	private readonly TextBlock _fileName;

	private readonly Border _badgeHost;

	private readonly List<NavEntry> _entries = new List<NavEntry>();

	private readonly DispatcherTimer _statusTimer;

	private Border _inspector;

	private TextBlock _inspectorTitle;

	private TextBox _inspectorValue;

	private Button _inspectorApply;

	private StackPanel _inspectorLog;

	private Grid _shell;

	private Border _overlay;

	private SavedGame _game;

	private string _currentKey;

	private bool _saveOnClose = true;

	public MainWindow(string path)
	{
		_path = path;
		Title = "存档编辑器";
		Width = 1180.0;
		Height = 780.0;
		MinWidth = 960.0;
		MinHeight = 620.0;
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
		shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Content = shell;

		// --- title strip ---------------------------------------------------
		Grid title = new Grid { Margin = new Thickness(24.0, 0.0, 20.0, 0.0), Height = 58.0 };
		title.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		title.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		title.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		shell.Children.Add(title);

		StackPanel identity = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		Image mark = Ui.MoodImage("greet", 24.0, 1.0) ?? Ui.MarkImage(22.0, 1.0);
		if (mark != null)
		{
			mark.Margin = new Thickness(0.0, 0.0, 9.0, 0.0);
			mark.VerticalAlignment = VerticalAlignment.Center;
			identity.Children.Add(mark);
		}
		_fileName = new TextBlock
		{
			Text = System.IO.Path.GetFileName(_path),
			FontFamily = Theme.UiFont,
			FontSize = 13.5,
			FontWeight = FontWeights.Medium,
			Foreground = Theme.Ink,
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 520.0,
			ToolTip = _path
		};
		identity.Children.Add(_fileName);
		_badgeHost = new Border { Margin = new Thickness(10.0, 0.0, 0.0, 0.0), VerticalAlignment = VerticalAlignment.Center };
		identity.Children.Add(_badgeHost);
		title.Children.Add(identity);

		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		actions.Children.Add(new TextBlock
		{
			Text = "关闭窗口时自动保存",
			FontFamily = Theme.UiFont,
			FontSize = 11.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		});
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
			menu.ContextMenu.PlacementTarget = menu;
			menu.ContextMenu.IsOpen = true;
		};
		ContextMenu context = new ContextMenu
		{
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(4.0),
			HasDropShadow = true
		};
		MenuItem open = new MenuItem { Header = "打开其他存档…", Style = Theme.MenuItemStyle };
		open.Click += delegate
		{
			OpenOther();
		};
		MenuItem about = new MenuItem { Header = "快捷键与关于", Style = Theme.MenuItemStyle };
		about.Click += delegate
		{
			ShowAbout();
		};
		MenuItem discard = new MenuItem { Header = "不保存并退出", Style = Theme.MenuItemStyle };
		discard.Click += delegate
		{
			_saveOnClose = false;
			Close();
		};
		context.Items.Add(open);
		context.Items.Add(about);
		context.Items.Add(new Separator { Background = Theme.Line, Margin = new Thickness(8.0, 4.0, 8.0, 4.0) });
		context.Items.Add(discard);
		menu.ContextMenu = context;
		actions.Children.Add(menu);
		Grid.SetColumn(actions, 2);
		title.Children.Add(actions);

		// --- content + inspector -------------------------------------------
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
		Grid.SetColumn(_inspector, 1);
		contentRow.Children.Add(_inspector);

		// --- sheet tabs (bottom) -------------------------------------------
		Border tabStrip = new Border
		{
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(0.0, 1.0, 0.0, 0.0)
		};
		Grid.SetRow(tabStrip, 2);
		shell.Children.Add(tabStrip);

		Grid tabRow = new Grid { Height = 44.0, Margin = new Thickness(24.0, 0.0, 24.0, 0.0) };
		tabRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		tabRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		tabRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		tabStrip.Child = tabRow;

		_tabs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
		tabRow.Children.Add(_tabs);

		_meta = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Grid.SetColumn(_meta, 2);
		tabRow.Children.Add(_meta);

		// --- status bar ----------------------------------------------------
		Border status = new Border
		{
			Height = 32.0,
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(0.0, 1.0, 0.0, 0.0)
		};
		Grid.SetRow(status, 3);
		shell.Children.Add(status);

		Grid statusGrid = new Grid { Margin = new Thickness(24.0, 0.0, 24.0, 0.0) };
		statusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		statusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		status.Child = statusGrid;

		_statusLeft = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis
		};
		statusGrid.Children.Add(_statusLeft);

		_statusRight = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(_statusRight, 1);
		statusGrid.Children.Add(_statusRight);

		_statusHint = new TextBlock
		{
			Text = "Ctrl / Shift 复选 · Ctrl+Enter 填充 · Ctrl+F 筛选",
			FontFamily = Theme.UiFont,
			FontSize = 11.0,
			Foreground = Theme.Muted,
			VerticalAlignment = VerticalAlignment.Center
		};
		_statusRight.Children.Add(_statusHint);

		_statusMessage = new TextBlock
		{
			FontFamily = Theme.UiFont,
			FontSize = 11.5,
			Foreground = Theme.Accent,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
			Visibility = Visibility.Collapsed
		};
		_statusRight.Children.Add(_statusMessage);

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
			Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(BeginLoad));
		};
		PreviewKeyDown += OnWindowKeyDown;
	}

	private void OnWindowKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Escape && _overlay != null && _overlay.Visibility == Visibility.Visible)
		{
			_overlay.Visibility = Visibility.Collapsed;
			e.Handled = true;
			return;
		}
		if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && _game != null)
		{
			if (_host.Content is ValuePage page)
			{
				page.FocusFilter();
				e.Handled = true;
			}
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
				g => new IReadOnlyList<IGameValue<int>>[1] { g.GetParty() }, batchControls: false);
		});
		AddEntry("items", "物品", delegate
		{
			return new ValuePage("物品", withSum: true, grouped: true, "这里还没有物品",
				g => g.GetItems(new List<string>()).ToList(), batchControls: false);
		});
		AddEntry("switches", "开关", delegate
		{
			return new SwitchPage();
		});
		AddEntry("variables", "变量", delegate
		{
			return new ValuePage("变量", withSum: false, grouped: false, "这里还没有变量",
				g => new IReadOnlyList<IGameValue<int>>[1] { g.GetVariables().Variables }, batchControls: false);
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
					_meta.Text = entry.Page.PageMeta;
				}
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
		_meta.Text = entry.Page.PageMeta;
		_inspector.Visibility = entry.Page.NodeCount > 0 && entry.Page is IBatchPage ? Visibility.Visible : Visibility.Collapsed;
		entry.Page.Activate();
		UpdateInspector();
		entry.Page.Opacity = 0.0;
		entry.Page.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(120.0)));
	}

	// ------------------------------------------------------------------
	// inspector
	// ------------------------------------------------------------------
	private Border BuildInspector()
	{
		StackPanel stack = new StackPanel { Margin = new Thickness(18.0, 18.0, 18.0, 18.0) };
		stack.Children.Add(Theme.Text("批量操作", 10.5, Theme.Muted));
		_inspectorTitle = Theme.Text("未选中任何行", 14.0, Theme.Ink, FontWeights.SemiBold);
		_inspectorTitle.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stack.Children.Add(_inspectorTitle);

		TextBlock hint = Theme.Text("选中行后，在这里一次改完。", 11.0, Theme.Muted);
		hint.TextWrapping = TextWrapping.Wrap;
		hint.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		stack.Children.Add(hint);

		StackPanel valueRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0.0, 16.0, 0.0, 0.0) };
		_inspectorValue = new TextBox
		{
			Width = 92.0,
			Height = 34.0,
			Style = Theme.Field,
			FontFamily = Theme.MonoFont,
			FontSize = 14.0,
			HorizontalContentAlignment = HorizontalAlignment.Right,
			IsEnabled = false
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
			Padding = new Thickness(9.0, 3.0, 9.0, 4.0)
		};
		all.Click += delegate
		{
			(_host.Content as IBatchPage)?.SelectAllVisible();
		};
		links.Children.Add(all);

		Button clear = new Button
		{
			Content = "清除",
			Style = Theme.QuietButton,
			Height = 28.0,
			FontSize = 12.0,
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
			Padding = new Thickness(9.0, 3.0, 9.0, 4.0)
		};
		clear.Click += delegate
		{
			(_host.Content as IBatchPage)?.ClearSelection();
		};
		links.Children.Add(clear);
		stack.Children.Add(links);

		stack.Children.Add(new Border { Height = 1.0, Background = Theme.Line, Margin = new Thickness(0.0, 16.0, 0.0, 12.0) });
		stack.Children.Add(Theme.Text("本次改动", 10.5, Theme.Muted));
		_inspectorLog = new StackPanel { Margin = new Thickness(0.0, 8.0, 0.0, 0.0) };
		stack.Children.Add(_inspectorLog);

		return new Border
		{
			Width = 276.0,
			Background = Theme.Surface,
			BorderBrush = Theme.Line,
			BorderThickness = new Thickness(1.0, 0.0, 0.0, 0.0),
			Child = stack
		};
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
				System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal;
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
		_badgeHost.Child = Ui.Badge(Display.FormatKind(System.IO.Path.GetExtension(_path)), Theme.Accent, Theme.AccentSoft);
		bool canVariables = game.CanEditVariables;
		foreach (NavEntry entry in _entries)
		{
			bool enabled = entry.Key == "party" || entry.Key == "items" || canVariables;
			entry.Tab.IsEnabled = enabled;
			entry.Tab.ToolTip = enabled ? null : "这个存档读不到游戏数据库里的变量名";
		}
		_statusLeft.Text = Display.FormatKind(System.IO.Path.GetExtension(_path)) + " 存档 · 读取 " + elapsedMs + " ms";
		App.Mark("data ready");
		Select("party");
		App.Mark("first page shown");
	}

	private void ShowLoading()
	{
		foreach (NavEntry entry in _entries)
		{
			entry.Tab.IsEnabled = false;
		}
		_meta.Text = string.Empty;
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
		_inspector.Visibility = Visibility.Collapsed;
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
			Text = exception.Message,
			FontFamily = Theme.UiFont,
			FontSize = 12.0,
			Foreground = Theme.Danger,
			TextWrapping = TextWrapping.Wrap,
			TextAlignment = TextAlignment.Center,
			Margin = new Thickness(0.0, 8.0, 0.0, 18.0)
		});
		Button retry = new Button { Content = "重新读取", Style = Theme.QuietButton, HorizontalAlignment = HorizontalAlignment.Center };
		retry.Click += delegate
		{
			BeginLoad();
		};
		stack.Children.Add(retry);
		_host.Content = stack;
		_inspector.Visibility = Visibility.Collapsed;
		_meta.Text = string.Empty;
		_statusLeft.Text = "读取失败";
		_statusLeft.Foreground = Theme.Danger;
	}

	private void OpenOther()
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Filter = "RPG Maker 存档|*.rpgsave;*.rmmzsave;*.rvdata;*.rvdata2;*.rxdata"
		};
		if (dialog.ShowDialog(this) == true)
		{
			Reload(dialog.FileName);
		}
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
			Grid.SetRowSpan(_overlay, 4);
			_shell.Children.Add(_overlay);
			_overlay.MouseLeftButtonDown += delegate
			{
				_overlay.Visibility = Visibility.Collapsed;
			};

			Border card = new Border
			{
				Width = 420.0,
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
			stack.Children.Add(Theme.Text("存档编辑器 0.8", 16.0, Theme.Ink, FontWeights.SemiBold));
			TextBlock notes = Theme.Text("RPG Maker MV / MZ / VX / VX Ace / XP 存档", 11.5, Theme.Muted);
			notes.Margin = new Thickness(0.0, 4.0, 0.0, 14.0);
			stack.Children.Add(notes);

			AddKey(stack, "Ctrl / Shift 单击", "加选、连选");
			AddKey(stack, "Ctrl + Enter", "把当前行的值填到所有选中行");
			AddKey(stack, "Ctrl + A", "全选当前筛选结果");
			AddKey(stack, "Ctrl + F", "跳到筛选框");
			AddKey(stack, "Esc", "清除选择 / 关闭弹层");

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

	private void ShowMessage(string text)
	{
		LogChange(text);
		_statusMessage.Text = text;
		_statusMessage.Visibility = Visibility.Visible;
		_statusHint.Visibility = Visibility.Collapsed;
		_statusTimer.Stop();
		_statusTimer.Start();
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		if (_game != null && _saveOnClose)
		{
			Mouse.OverrideCursor = Cursors.Wait;
			try
			{
				_game.Save();
			}
			catch (Exception exception)
			{
				e.Cancel = true;
				MessageBox.Show(this, "保存失败：" + exception.Message, "存档编辑器", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
			finally
			{
				Mouse.OverrideCursor = null;
			}
		}
		base.OnClosing(e);
	}
}

/// <summary>A bottom sheet destination. Text only: no invented icon set.</summary>
internal sealed class NavTab : Button
{
	private readonly TextBlock _label;

	private readonly Border _underline;

	private bool _active;

	public NavTab(string label)
	{
		Height = 44.0;
		Background = Brushes.Transparent;
		BorderThickness = new Thickness(0.0);
		Padding = new Thickness(0.0);
		Margin = new Thickness(0.0, 0.0, 26.0, 0.0);
		Cursor = Cursors.Hand;
		VerticalAlignment = VerticalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Center;
		HorizontalContentAlignment = HorizontalAlignment.Left;
		SnapsToDevicePixels = true;
		System.Windows.Automation.AutomationProperties.SetName(this, label);
		System.Windows.Automation.AutomationProperties.SetAutomationId(this, "Tab_" + label);

		_label = Theme.Text(label, 13.5, Theme.Ink2);
		_underline = new Border
		{
			Height = 2.0,
			VerticalAlignment = VerticalAlignment.Bottom,
			Background = Brushes.Transparent,
			CornerRadius = new CornerRadius(1.0)
		};
		Grid inner = new Grid();
		inner.Children.Add(_label);
		inner.Children.Add(_underline);
		Content = inner;

		Template = Ui.Template(@"
<ControlTemplate TargetType='Button'>
  <Border Background='Transparent' SnapsToDevicePixels='True'>
    <ContentPresenter VerticalAlignment='Stretch' HorizontalAlignment='Stretch' Margin='0,8,0,0' />
  </Border>
</ControlTemplate>");

		MouseEnter += delegate
		{
			if (!_active && IsEnabled)
			{
				_label.Foreground = Theme.Ink;
				_underline.Background = Theme.Line;
			}
		};
		MouseLeave += delegate
		{
			if (!_active)
			{
				_label.Foreground = Theme.Ink2;
				_underline.Background = Brushes.Transparent;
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
			_underline.Background = value ? Theme.Accent : Brushes.Transparent;
		}
	}
}















