namespace RpgMakerSaveEdit.Vx;

public static class VxAceMapper
{
	public static object[] SkipHeader(object[] graph)
	{
		if (graph.Length == 2 && graph[1] is RbHash)
		{
			return new object[1] { graph[1] };
		}
		return graph;
	}
}
