namespace EgorLin.DIsolated.Core
{
	internal readonly struct ForwardedRef
	{
		internal readonly DiContainer Owner;
		internal readonly BindingDescriptor Descriptor;
		internal readonly int Slot;
		internal readonly int Generation;

		internal ForwardedRef(
			DiContainer owner,
			BindingDescriptor descriptor,
			int slot,
			int generation)
		{
			Owner = owner;
			Descriptor = descriptor;
			Slot = slot;
			Generation = generation;
		}
	}
}
