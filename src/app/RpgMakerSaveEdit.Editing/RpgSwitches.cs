using System;
using System.Collections.Generic;

namespace RpgMakerSaveEdit.Editing;

public static class RpgSwitches
{
	public static IReadOnlyList<IGameValue<bool>> Create(ref object[] switches, int idOffset, params string[] switchNames)
	{
		List<IGameValue<bool>> list = new List<IGameValue<bool>>();
		if (switches.Length < switchNames.Length)
		{
			object[] array = new object[switchNames.Length];
			Array.Copy(switches, array, switches.Length);
			switches = array;
		}
		int num = Math.Min(switchNames.Length, switches.Length);
		for (int i = 0; i < num; i++)
		{
			string text = switchNames[i];
			if (!string.IsNullOrEmpty(text))
			{
				if (switches[i] == null)
				{
					switches[i] = false;
				}
				if (ArrayValueProxy<bool>.TryCreate($"{i + idOffset}: {text}", i, switches, out var proxy))
				{
					list.Add(proxy);
				}
			}
		}
		return list;
	}
}
