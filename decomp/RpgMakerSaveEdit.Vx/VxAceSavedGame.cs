using System.Collections.Generic;
using System.IO;

namespace RpgMakerSaveEdit.Vx;

public class VxAceSavedGame : RbSavedGame
{
	protected override string SystemFilePath => "Data\\System.rvdata2";

	protected override string ItemsFilePath => "Data\\Items.rvdata2";

	protected override string WeaponsFilePath => "Data\\Weapons.rvdata2";

	protected override string ArmorsFilePath => "Data\\Armors.rvdata2";

	public VxAceSavedGame(IFile file, object[] graph, Stream originalBytes, IReadOnlyList<RbIntegerProxy> mappings)
		: base(file, graph, originalBytes, mappings)
	{
	}

	public static VxAceSavedGame Create(IFile file)
	{
		using Stream stream = file.OpenReadWrite();
		object[] graph = Read(stream);
		List<RbIntegerProxy> mappings = VxMapper.GetMappings(graph);
		return new VxAceSavedGame(file, graph, stream, mappings);
	}

	protected static object[] Read(Stream file)
	{
		file.Position = 0L;
		return VxAceMapper.SkipHeader(new RbReader(file).ReadFile());
	}

	protected override IDirectory GetDataDirectory(IDirectory gameDirectory)
	{
		IFile file = gameDirectory.GetFile("Game.rgss3a");
		if (file == null)
		{
			return gameDirectory;
		}
		return new VxAceArchive(file);
	}
}
