namespace ImmersiveTrader;

internal static class SecretPolicy
{
	internal static bool MakeSecret(SecretBook book, long now, bool oldWorld, bool nothingKept, long windowTicks, out bool windowOpened)
	{
		windowOpened = false;
		if (book.Any)
		{
			return false;
		}
		book.AddSecret(SecretBook.NewSecretHex(), now);
		if (oldWorld & nothingKept)
		{
			book.RecoveryUntil = now + windowTicks;
			windowOpened = true;
		}
		return true;
	}
}
