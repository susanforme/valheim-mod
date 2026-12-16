namespace HypnoCode.Sea;

internal static class SeaEventNet
{
	private static ZRoutedRpc registered;

	private static string Name(string what)
	{
		return "itdung_sea_ev_" + what;
	}

	internal static void Ensure()
	{
		ZRoutedRpc instance = ZRoutedRpc.instance;
		if (instance == null || instance == registered)
		{
			return;
		}
		registered = instance;
		instance.Register(Name("list"), (long sender, ZPackage p) =>
		{
			SeaEventClient.Told(p);
		});
		instance.Register(Name("force"), (long sender, ZPackage p) =>
		{
			if (SeaEventServer.Instance != null)
			{
				SeaEventServer.Instance.Force(p);
			}
		});
		instance.Register(Name("day"), (long sender, int day) =>
		{
			SeaEventClient.HadToday(day);
		});
		instance.Register(Name("made"), (long sender, ZPackage p) =>
		{
			if (SeaEventServer.Instance != null)
			{
				SeaEventServer.Instance.Made(p);
			}
		});
		instance.Register(Name("captured"), (long sender, ZDOID id) =>
		{
			if (SeaEventServer.Instance != null)
			{
				SeaEventServer.Instance.Taken(id);
			}
		});
		instance.Register(Name("contract"), (long sender, ZPackage p) =>
		{
			if (SeaEventServer.Instance != null)
			{
				SeaEventServer.Instance.ContractAsked(sender, SeaContractWish.Read(p));
			}
		});
		instance.Register(Name("contract_end"), (long sender, string key) =>
		{
			if (SeaEventServer.Instance != null)
			{
				SeaEventServer.Instance.ContractEnded(key);
			}
		});
		instance.Register(Name("contract_cleared"), (long sender, string key) =>
		{
			if (SeaHost.ContractCleared != null)
			{
				SeaHost.ContractCleared(key);
			}
		});
	}

	internal static void Contract(SeaContractWish wish)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(Name("contract"), wish.Write());
		}
	}

	internal static void ContractEnd(string key)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(Name("contract_end"), key);
		}
	}

	internal static void ContractCleared(long peer, string key)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, Name("contract_cleared"), key);
		}
	}

	internal static void Captured(ZDOID id)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(Name("captured"), id);
		}
	}

	internal static void List(ZPackage p)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(0L, Name("list"), p);
		}
	}

	internal static void Force(ZPackage p)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(Name("force"), p);
		}
	}

	internal static void Day(long peer, int day)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, Name("day"), day);
		}
	}

	internal static void Made(int index, ZDOID id)
	{
		Ensure();
		if (ZRoutedRpc.instance != null)
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(index);
			zPackage.Write(id);
			ZRoutedRpc.instance.InvokeRoutedRPC(Name("made"), zPackage);
		}
	}
}
