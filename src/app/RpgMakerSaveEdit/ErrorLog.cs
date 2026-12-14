using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace RpgMakerSaveEdit;

public class ErrorLog : Window, IComponentConnector
{
	private static ErrorLog Instance;

	internal TextBox Output;

	private bool _contentLoaded;

	public ErrorLog()
	{
		InitializeComponent();
	}

	public static ErrorLog GetInstance()
	{
		if (Instance == null)
		{
			Instance = new ErrorLog();
		}
		return Instance;
	}

	public void Write(object o)
	{
		string message = o?.ToString();
		if (!string.IsNullOrEmpty(message))
		{
			Application.Current?.Dispatcher.BeginInvoke(new Action(WriteOutput));
		}
		void WriteOutput()
		{
			if (!base.IsVisible)
			{
				Show();
			}
			Focus();
			Output.AppendText(message);
			Output.ScrollToEnd();
		}
	}

	protected override void OnClosed(EventArgs e)
	{
		base.OnClosed(e);
		if (Instance == this)
		{
			Instance = null;
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("/RpgMakerSaveEdit;component/errorlog.xaml", UriKind.Relative);
			Application.LoadComponent(this, resourceLocator);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "4.0.0.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		if (connectionId == 1)
		{
			Output = (TextBox)target;
		}
		else
		{
			_contentLoaded = true;
		}
	}
}
