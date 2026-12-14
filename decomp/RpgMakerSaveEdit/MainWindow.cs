using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit;

[ExcludeFromCodeCoverage]
public class MainWindow : Window, IComponentConnector
{
	internal MenuItem EditVariablesMenuItem;

	internal TabControl Tabs;

	private bool _contentLoaded;

	private bool SaveOnClose { get; set; } = true;

	private SavedGame SavedGame { get; }

	private List<DataGrid> Grids { get; } = new List<DataGrid>();

	public MainWindow(SavedGame savedGame)
	{
		InitializeComponent();
		SavedGame = savedGame;
		base.Title = savedGame.File.Name;
		CreatePartyTab();
		CreateItemTabs();
		EditVariablesMenuItem.IsEnabled = SavedGame.CanEditVariables;
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		base.OnClosing(e);
		if (SaveOnClose)
		{
			Grids.ForEach(WpfExtensions.ForceCommitEdit);
			SavedGame?.Save();
		}
	}

	private void OnExit(object sender, ExecutedRoutedEventArgs e)
	{
		SaveOnClose = false;
		Close();
	}

	private void OnSaveAndExit(object sender, ExecutedRoutedEventArgs e)
	{
		SaveOnClose = true;
		Close();
	}

	private void OnEditSwitchesChecked(object sender, RoutedEventArgs e)
	{
		try
		{
			int count = Tabs.Items.Count;
			CreateVariablesTabs();
			EditVariablesMenuItem.IsEnabled = false;
			Tabs.SelectedIndex = count;
		}
		catch (Exception o)
		{
			ErrorLog.GetInstance().Write(o);
		}
	}

	private void CreatePartyTab()
	{
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(SavedGame.GetParty());
		DockPanel dockPanel = CreateTab("Party");
		CreateFilterTextbox(FilterParty, dockPanel, defaultView);
		CreateGrid(groupData: true, dockPanel, defaultView);
		static bool FilterParty(object item, string filterText)
		{
			if (item is IGameValue<int> gameValue)
			{
				if (!gameValue.Group.Name.ContainsCaseInsensitive(filterText))
				{
					return gameValue.Name.ContainsCaseInsensitive(filterText);
				}
				return true;
			}
			return false;
		}
	}

	private void CreateItemTabs()
	{
		List<string> list = new List<string>();
		int num = 0;
		foreach (IReadOnlyList<IGameValue<int>> item in SavedGame.GetItems(list))
		{
			num++;
			DockPanel dockPanel = CreateTab((num == 1) ? "Items" : ("Items (party " + num + ")"));
			if (list.Count > 0)
			{
				CreateErrorMessage(dockPanel, string.Join("\r\n", list));
			}
			if (item.Count > 0)
			{
				ICollectionView defaultView = CollectionViewSource.GetDefaultView(item);
				CreateFilterTextbox(FilterOnItemName, dockPanel, defaultView);
				CreateGrid(groupData: true, dockPanel, defaultView);
			}
		}
		static bool FilterOnItemName(object item, string filterText)
		{
			if (item is IGameValue<int> gameValue)
			{
				return gameValue.Name.ContainsCaseInsensitive(filterText);
			}
			return false;
		}
	}

	private void CreateVariablesTabs()
	{
		GameVariables variables = SavedGame.GetVariables();
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(variables.Switches);
		ICollectionView defaultView2 = CollectionViewSource.GetDefaultView(variables.Variables);
		DockPanel dockPanel = CreateTab("Switches");
		CreateFilterTextbox(FilterSwitch, dockPanel, defaultView);
		CreateCheckboxList(dockPanel, defaultView);
		DockPanel dockPanel2 = CreateTab("Variables");
		CreateFilterTextbox(FilterVariable, dockPanel2, defaultView2);
		CreateGrid(groupData: false, dockPanel2, defaultView2);
		static bool FilterSwitch(object item, string filterText)
		{
			if (item is IGameValue<bool> gameValue)
			{
				return gameValue.Name.ContainsCaseInsensitive(filterText);
			}
			return false;
		}
		static bool FilterVariable(object item, string filterText)
		{
			if (item is IGameValue<int> gameValue)
			{
				return gameValue.Name.ContainsCaseInsensitive(filterText);
			}
			return false;
		}
	}

	private DockPanel CreateTab(string header)
	{
		TabItem tabItem = new TabItem
		{
			Header = header
		};
		Tabs.Items.Add(tabItem);
		return (DockPanel)(tabItem.Content = new DockPanel());
	}

	private void CreateFilterTextbox(Func<object, string, bool> filter, DockPanel tabDock, ICollectionView dataView)
	{
		Grid grid = new Grid();
		DockPanel.SetDock(grid, Dock.Top);
		tabDock.Children.Add(grid);
		TextBox textBox = new TextBox();
		grid.Children.Add(textBox);
		TextBlock element = new TextBlock
		{
			Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
			FontStyle = FontStyles.Italic,
			IsHitTestVisible = false,
			Text = "Filter...",
			Foreground = Brushes.DarkGray,
			Style = new Style
			{
				Setters = { (SetterBase)new Setter(UIElement.VisibilityProperty, Visibility.Collapsed) },
				Triggers = { (TriggerBase)new DataTrigger
				{
					Binding = new Binding("Text")
					{
						Source = textBox
					},
					Value = "",
					Setters = { (SetterBase)new Setter(UIElement.VisibilityProperty, Visibility.Visible) }
				} }
			}
		};
		grid.Children.Add(element);
		Filterer<string> filterer = new Filterer<string>(dataView, "");
		dataView.Filter = (object o) => filter(o, filterer.FilterValue);
		textBox.SetBinding(TextBox.TextProperty, filterer.CreateBinding());
	}

	private void CreateGrid(bool groupData, DockPanel parent, ICollectionView dataView)
	{
		DataGrid dataGrid = new DataGrid
		{
			HeadersVisibility = DataGridHeadersVisibility.None,
			GridLinesVisibility = DataGridGridLinesVisibility.None,
			AutoGenerateColumns = false,
			Background = Brushes.White
		};
		DockPanel.SetDock(dataGrid, Dock.Bottom);
		ScrollViewer.SetCanContentScroll(dataGrid, canContentScroll: false);
		dataGrid.Columns.Add(new DataGridTextColumn
		{
			Binding = new Binding("Name")
			{
				Mode = BindingMode.OneWay
			}
		});
		dataGrid.Columns.Add(new DataGridTextColumn
		{
			Binding = new Binding("Value")
			{
				Mode = BindingMode.TwoWay
			},
			Width = new DataGridLength(10.0, DataGridLengthUnitType.Star)
		});
		if (groupData)
		{
			GroupData(dataView, dataGrid);
		}
		dataGrid.ItemsSource = dataView;
		parent.Children.Add(dataGrid);
		Grids.Add(dataGrid);
	}

	private void GroupData(ICollectionView data, ItemsControl itemsControl)
	{
		data.GroupDescriptions.Add(new PropertyGroupDescription("Group"));
		GroupStyle item = new GroupStyle
		{
			ContainerStyle = (Style)FindResource("CommonGroupStyle")
		};
		itemsControl.GroupStyle.Add(item);
	}

	private void CreateCheckboxList(DockPanel parent, ICollectionView dataView)
	{
		ListBox listBox = new ListBox();
		listBox.HorizontalContentAlignment = HorizontalAlignment.Stretch;
		ScrollViewer.SetCanContentScroll(listBox, canContentScroll: false);
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(CheckBox));
		frameworkElementFactory.SetBinding(ContentControl.ContentProperty, new Binding("Name"));
		frameworkElementFactory.SetBinding(ToggleButton.IsCheckedProperty, new Binding("Value"));
		listBox.ItemTemplate = new DataTemplate
		{
			VisualTree = frameworkElementFactory
		};
		listBox.ItemsSource = dataView;
		parent.Children.Add(listBox);
	}

	private void CreateErrorMessage(DockPanel parent, string errorMessage)
	{
		Label element = new Label
		{
			Content = errorMessage
		};
		DockPanel.SetDock(element, Dock.Top);
		parent.Children.Add(element);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("/RpgMakerSaveEdit;component/mainwindow.xaml", UriKind.Relative);
			Application.LoadComponent(this, resourceLocator);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		switch (connectionId)
		{
		case 1:
			((CommandBinding)target).Executed += OnExit;
			break;
		case 2:
			((CommandBinding)target).Executed += OnSaveAndExit;
			break;
		case 3:
			EditVariablesMenuItem = (MenuItem)target;
			EditVariablesMenuItem.Checked += OnEditSwitchesChecked;
			break;
		case 4:
			Tabs = (TabControl)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
