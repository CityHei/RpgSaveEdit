using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using RpgMakerSaveEdit.FileSystem;

namespace RpgMakerSaveEdit;

[ExcludeFromCodeCoverage]
public class App : Application
{
	private bool _contentLoaded;

	private void OnStartup(object sender, StartupEventArgs e)
	{
		InitializeComponent();
		AppDomain.CurrentDomain.UnhandledException += LogException;
		string[] args = e.Args;
		string path;
		if (args.Length != 0 && File.Exists(args[0]))
		{
			path = args[0];
		}
		else
		{
			OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Filter = "RPG Maker Save File|*.rpgsave;*.rmmzsave;*.rvdata;*.rvdata2;*.rxdata"
			};
			if (openFileDialog.ShowDialog() != true)
			{
				Shutdown();
				return;
			}
			path = openFileDialog.FileName;
		}
		try
		{
			MainWindow mainWindow = new MainWindow(SavedGameFactory.Create(new FileAdapter(path)));
			mainWindow.Show();
			base.MainWindow = mainWindow;
		}
		catch (Exception o)
		{
			ErrorLog errorLog = (ErrorLog)(base.MainWindow = ErrorLog.GetInstance());
			errorLog.Write(o);
		}
	}

	private static void LogException(object sender, UnhandledExceptionEventArgs args)
	{
		Log.LogException(args.ExceptionObject);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			base.Startup += OnStartup;
			Uri resourceLocator = new Uri("/RpgMakerSaveEdit;component/app.xaml", UriKind.Relative);
			Application.LoadComponent(this, resourceLocator);
		}
	}

	[STAThread]
	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public static void Main()
	{
		App app = new App();
		app.InitializeComponent();
		app.Run();
	}
}
