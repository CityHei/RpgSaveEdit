using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Vx;

public class PatchableItems : IPatchableRbValue
{
	public Offset OriginalOffset { get; }

	public RpgItems Items { get; }

	public long StartPosition => OriginalOffset.StartPosition;

	public long EndPosition => OriginalOffset.EndPosition;

	public PatchableItems(Offset originalOffset, RpgItems items)
	{
		OriginalOffset = originalOffset;
		Items = items;
	}
}
