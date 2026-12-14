namespace RpgMakerSaveEdit.Vx;

public class Offset
{
	public long StartPosition { get; }

	public long EndPosition { get; }

	public Offset(long startPosition, long endPosition)
	{
		StartPosition = startPosition;
		EndPosition = endPosition;
	}
}
