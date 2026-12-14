using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Vx;

public abstract class RbSavedGame : SavedGame
{
	private readonly IReadOnlyList<IGameValue<int>> values;

	public override bool CanEditVariables
	{
		get
		{
			try
			{
				IDirectory gameDirectory = GetGameDirectory();
				return GetDataDirectory(gameDirectory).GetFile(SystemFilePath) != null;
			}
			catch
			{
				return false;
			}
		}
	}

	protected object[] Graph { get; }

	protected abstract string SystemFilePath { get; }

	protected abstract string ItemsFilePath { get; }

	protected abstract string WeaponsFilePath { get; }

	protected abstract string ArmorsFilePath { get; }

	private MemoryStream OriginalBytes { get; }

	private GameVariables? _variablesCache;

	private List<IPatchableRbValue> Proxies { get; } = new List<IPatchableRbValue>();

	protected RbSavedGame(IFile file, object[] graph, Stream originalBytes, IReadOnlyList<RbIntegerProxy> mappings)
		: base(file)
	{
		Proxies.AddRange(mappings.Select((RbIntegerProxy m) => m.ProxiedValue));
		values = ((IEnumerable<IGameValue<int>>)mappings).ToList();
		Graph = graph;
		OriginalBytes = new MemoryStream();
		originalBytes.Position = 0L;
		originalBytes.CopyTo(OriginalBytes);
	}

	public override IReadOnlyList<IGameValue<int>> GetParty()
	{
		return values;
	}

	public override void Save()
	{
		OriginalBytes.Position = 0L;
		byte[] array = RbWriter.Patch(OriginalBytes, Proxies.ToArray());
		using Stream stream = base.File.OpenReadWrite();
		stream.Position = 0L;
		stream.SetLength(0L);
		stream.Write(array, 0, array.Length);
	}

	/// <summary>
	/// Cached: every call registers the switch array and each variable proxy as patch targets, and
	/// RbWriter.Patch throws on a range it has already consumed. The switches page and the variables
	/// page each ask once, so an uncached second call made saving a VX save impossible.
	/// </summary>
	public override GameVariables GetVariables()
	{
		if (!_variablesCache.HasValue)
		{
			object graph = ReadGameData(GetDataDirectory(GetGameDirectory()).GetFile(SystemFilePath));
			string[] switchNames = VxMapper.GetSwitchNames(graph);
			string[] variableNames = VxMapper.GetVariableNames(graph);
			Tuple<RbArray, IReadOnlyList<IGameValue<bool>>> switches = VxMapper.GetSwitches(Graph, switchNames);
			IReadOnlyList<RbIntegerProxy> variables = VxMapper.GetVariables(Graph, variableNames);
			// Item1 is null when the save has no Game_Switches; a null patch target would throw later.
			if (switches.Item1 != null)
			{
				Proxies.Add(switches.Item1);
			}
			Proxies.AddRange(variables.Select((RbIntegerProxy v) => v.ProxiedValue));
			_variablesCache = new GameVariables(switches.Item2, variables);
		}
		return _variablesCache.Value;
	}

	public override IEnumerable<IReadOnlyList<IGameValue<int>>> GetItems(IList<string> errorMessagesOut)
	{
		IReadOnlyList<IGameValue<int>> readOnlyList = new List<IGameValue<int>>();
		try
		{
			IDirectory dataDirectory = GetDataDirectory(GetGameDirectory());
			string[] itemNames = GetItemNames(ItemsFilePath);
			string[] weaponNames = GetItemNames(WeaponsFilePath);
			string[] armorNames = GetItemNames(ArmorsFilePath);
			Tuple<IReadOnlyList<IGameValue<int>>, ICollection<PatchableItems>> items = VxMapper.GetItems(Graph, itemNames, weaponNames, armorNames);
			Proxies.AddRange(items.Item2);
			readOnlyList = items.Item1;
			string[] GetItemNames(string path)
			{
				IFile file = dataDirectory.GetFile(path);
				if (file != null)
				{
					return VxMapper.GetItemNames(ReadGameData(file) as object[]);
				}
				errorMessagesOut.Add("Unable to find " + path + ".");
				return new string[0];
			}
		}
		catch (Exception exceptionObject)
		{
			Log.LogException(exceptionObject);
		}
		return new IReadOnlyList<IGameValue<int>>[1] { readOnlyList };
	}

	protected abstract IDirectory GetDataDirectory(IDirectory gameDirectory);

	private static object ReadGameData(IFile file)
	{
		using Stream stream = file.OpenRead();
		return new RbReader(stream).ReadFile();
	}

	private IDirectory GetGameDirectory()
	{
		IDirectory directory = base.File.Directory;
		if ("save".Equals(directory.Name, StringComparison.OrdinalIgnoreCase))
		{
			return directory.Directory;
		}
		return directory;
	}
}
