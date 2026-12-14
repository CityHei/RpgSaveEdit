using RpgMakerSaveEdit.Editing;

namespace RpgMakerSaveEdit.Vx;

public class RbIntegerProxy : IGameValue<int>
{
	public string Name { get; }

	public GameValueGrouping Group { get; set; }

	public int Value
	{
		get
		{
			return ProxiedValue.Value;
		}
		set
		{
			ProxiedValue.Value = value;
		}
	}

	public RbInteger ProxiedValue { get; }

	public RbIntegerProxy(string name, RbInteger proxiedValue)
	{
		Name = name;
		ProxiedValue = proxiedValue;
	}

	public RbIntegerProxy(string name, GameValueGrouping group, RbInteger proxiedValue)
	{
		Name = name;
		Group = group;
		ProxiedValue = proxiedValue;
	}
}
