namespace RpgMakerSaveEdit.Vx;

public static class CryptoUtil
{
	public static void XorBytes(byte[] bytes, int localKey)
	{
		int num = 0;
		for (int i = 0; i < bytes.Length; i++)
		{
			if (num == 4)
			{
				num = 0;
				localKey *= 7;
				localKey += 3;
			}
			bytes[i] ^= (byte)(localKey >> num * 8);
			num++;
		}
	}
}
