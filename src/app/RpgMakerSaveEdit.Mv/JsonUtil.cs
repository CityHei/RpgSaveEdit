namespace RpgMakerSaveEdit.Mv;

/// <summary>JSON entry points for save files and for the game data files.</summary>
public static class JsonUtil
{
	public static object DeserializeMutable(string json)
	{
		return JsonFast.ParseMutable(json);
	}

	public static object DeserializePlain(string json)
	{
		return JsonFast.ParsePlain(json);
	}

	public static string Serialize(object graph)
	{
		return JsonFast.Serialize(graph);
	}
}
