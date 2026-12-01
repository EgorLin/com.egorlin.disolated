using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Injectors.Factories;

namespace EgorLin.DIsolated.Installers
{
	public abstract class InstallerIsolated<TDerived> : InstallerBase where TDerived : InstallerIsolated<TDerived>
	{
		public static void Install(DiContainer outerContainer)
		{
			Install(outerContainer, true);
		}

		public static DiContainer Install(DiContainer outerContainer, bool reExport)
		{
			var isolatedContainer = new DiContainer(outerContainer);

			var installer = FactoryConstructorDependencies.Create(outerContainer, typeof(TDerived)) as TDerived;

			installer!.InstallBindings(isolatedContainer);

			if (reExport)
			{
				isolatedContainer.CopyBindingsTo(outerContainer, true);
			}

			installer!.InstallIsolated(isolatedContainer);

			isolatedContainer.Build();

			return isolatedContainer;
		}

		public abstract void InstallIsolated(DiContainer diContainer);
	}
}
