using System.Collections.Generic;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class VxSavedGame : RbSavedGame
{
	protected override string SystemFilePath => "Data\\System.rvdata";

	protected override string ItemsFilePath => "Data\\Items.rvdata";

	protected override string WeaponsFilePath => "Data\\Weapons.rvdata";

	protected override string ArmorsFilePath => "Data\\Armors.rvdata";

	public VxSavedGame(IFile file, object[] graph, Stream originalBytes, IReadOnlyList<RbIntegerProxy> mappings)
		: base(file, graph, originalBytes, mappings)
	{
	}

	public static VxSavedGame Create(IFile file)
	{
		using Stream stream = file.OpenReadWrite();
		object[] graph = Read(stream);
		List<RbIntegerProxy> mappings = VxMapper.GetMappings(graph);
		return new VxSavedGame(file, graph, stream, mappings);
	}

	protected static object[] Read(Stream file)
	{
		file.Position = 0L;
		return new RbReader(file).ReadFile();
	}

	protected override IDirectory GetDataDirectory(IDirectory gameDirectory)
	{
		IFile file = gameDirectory.GetFile("Game.rgss2a");
		if (file == null)
		{
			return gameDirectory;
		}
		return new VxArchive(file);
	}
}
