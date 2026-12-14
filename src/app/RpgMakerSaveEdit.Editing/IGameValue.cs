namespace RpgMakerSaveEdit.Editing;

public interface IGameValue<TValue>
{
	string Name { get; }

	GameValueGrouping Group { get; }

	TValue Value { get; set; }
}
