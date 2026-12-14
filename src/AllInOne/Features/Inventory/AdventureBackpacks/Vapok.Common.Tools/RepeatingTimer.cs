using System;
using System.Threading;
using Vapok.Common.Managers;

namespace Vapok.Common.Tools;

internal class RepeatingTimer : IDisposable
{
	private System.Threading.Timer _timer;

	private readonly TimeSpan _interval;

	private readonly Action _action;

	private bool _isRunning;

	public RepeatingTimer(TimeSpan interval, Action action)
	{
		_interval = interval;
		_action = action;
	}

	public void Start()
	{
		if (!_isRunning)
		{
			_timer = new System.Threading.Timer(delegate
			{
				OnTick();
			}, null, TimeSpan.Zero, _interval);
			_isRunning = true;
		}
	}

	private void OnTick()
	{
		try
		{
			_action();
		}
		catch (Exception ex)
		{
			LogManager.Log?.Error("RepeatingTimer callback threw: " + ex.Message);
			LogManager.Log?.Error(ex.StackTrace ?? "");
			Stop();
		}
	}

	public void Stop()
	{
		if (_isRunning)
		{
			_timer?.Change(-1, -1);
			_timer?.Dispose();
			_timer = null;
			_isRunning = false;
		}
	}

	public void Dispose()
	{
		Stop();
	}
}
