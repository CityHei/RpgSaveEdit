using System.Collections.Generic;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class XpSavedGame : RbSavedGame
{
	protected override string SystemFilePath => "Data\\System.rxdata";

	protected override string ItemsFilePath => "Data\\Items.rxdata";

	protected override string WeaponsFilePath => "Data\\Weapons.rxdata";

	protected override string ArmorsFilePath => "Data\\Armors.rxdata";

	public XpSavedGame(IFile file, object[] graph, Stream originalBytes, IReadOnlyList<RbIntegerProxy> mappings)
		: base(file, graph, originalBytes, mappings)
	{
	}

	public static XpSavedGame Create(IFile file)
	{
		using Stream stream = file.OpenReadWrite();
		object[] graph = Read(stream);
		List<RbIntegerProxy> mappings = VxMapper.GetMappings(graph);
		return new XpSavedGame(file, graph, stream, mappings);
	}

	protected static object[] Read(Stream file)
	{
		file.Position = 0L;
		return new RbReader(file).ReadFile();
	}

	protected override IDirectory GetDataDirectory(IDirectory gameDirectory)
	{
		IFile file = gameDirectory.GetFile("Game.rgssad");
		if (file == null)
		{
			return gameDirectory;
		}
		return new VxArchive(file);
	}
}
