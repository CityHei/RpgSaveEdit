using System;
using RpgMakerSaveEdit.Mv;
using RpgMakerSaveEdit.Vx;

namespace RpgMakerSaveEdit;

public static class SavedGameFactory
{
	public static SavedGame Create(IFile file)
	{
		string text = file.Extension?.ToLowerInvariant();
		return text switch
		{
			".rmmzsave" => MzSavedGame.Create(file), 
			".rpgsave" => MvSavedGame.Create(file), 
			".rvdata" => VxSavedGame.Create(file), 
			".rvdata2" => VxAceSavedGame.Create(file), 
			".rxdata" => XpSavedGame.Create(file), 
			_ => throw new NotSupportedException("Can't edit files of type " + text + "."), 
		};
	}
}
