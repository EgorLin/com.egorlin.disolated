namespace EgorLin.DIsolated.Core
{
	internal enum BindingKind : byte
	{
		Transient = 0,
		Cached = 1,
		Instance = 2,
		Self = 3
	}
}
