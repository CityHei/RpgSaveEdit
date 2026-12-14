using System.Diagnostics;

namespace RpgMakerSaveEdit;

internal static class Log
{
	public static void LogException(object exceptionObject)
	{
		EventLog eventLog = new EventLog("Application", ".", ".NET Runtime");
		try
		{
			eventLog.WriteEntry(exceptionObject.ToString(), EventLogEntryType.Error, 1026);
		}
		catch
		{
		}
	}
}
