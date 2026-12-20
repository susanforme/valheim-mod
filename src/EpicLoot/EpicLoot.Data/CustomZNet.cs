namespace EpicLoot.Data;

internal class CustomZNet
{
	public abstract class ZNetProperty<T>
	{
		protected readonly ZNetView zNetView;

		public string Key { get; private set; }

		public T DefaultValue { get; private set; }

		protected ZNetProperty(string key, ZNetView zNetView, T defaultValue)
		{
			Key = key;
			DefaultValue = defaultValue;
			this.zNetView = zNetView;
		}

		private void ClaimOwnership()
		{
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
		}

		public void Set(T value)
		{
			SetValue(value);
		}

		public void ForceSet(T value)
		{
			ClaimOwnership();
			Set(value);
		}

		public abstract T Get();

		protected abstract void SetValue(T value);
	}
}
