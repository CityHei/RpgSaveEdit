using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RpgMakerSaveEdit;

[ExcludeFromCodeCoverage]
public class App : Application
{
	private bool _contentLoaded;

	internal static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

	internal static void Mark(string what)
	{
		if (Environment.GetEnvironmentVariable("RPGSE_TIMING") != "1")
		{
			return;
		}
		try
		{
			System.IO.File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rpgse-startup.txt"),
				Clock.ElapsedMilliseconds + " ms  " + what + Environment.NewLine);
		}
		catch
		{
		}
	}

	private void OnStartup(object sender, StartupEventArgs e)
	{
		Mark("startup begin");
		InitializeComponent();
		Mark("app resources loaded");
		AppDomain.CurrentDomain.UnhandledException += LogException;
		DispatcherUnhandledException += OnDispatcherUnhandledException;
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
				Filter = "RPG Maker 存档|*.rpgsave;*.rmmzsave;*.rvdata;*.rvdata2;*.rxdata"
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
			MainWindow mainWindow = new MainWindow(path);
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

	/// <summary>
	/// A failing click used to take the whole window down with it, and every edit that was still
	/// only in memory with it. Report it, keep the window alive, leave the trace in the log.
	/// </summary>
	private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
	{
		Log.LogException(args.Exception);
		string text = "这一步没做成，窗口里的其他改动还在。\n\n" + Display.ErrorText(args.Exception);
		Window owner = base.MainWindow;
		if (owner != null && owner.IsLoaded)
		{
			MessageBox.Show(owner, text, "存档编辑器", MessageBoxButton.OK, MessageBoxImage.Warning);
		}
		else
		{
			MessageBox.Show(text, "存档编辑器", MessageBoxButton.OK, MessageBoxImage.Warning);
		}
		args.Handled = true;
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

