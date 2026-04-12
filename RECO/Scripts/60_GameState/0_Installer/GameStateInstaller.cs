using Sirenix.OdinInspector;
using VContainer.Unity;
using VContainer;

using RECO.Core;
using RECO.MenuUseCase;

namespace RECO.GameState
{
    public class GameStateInstaller : SerializedMonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            // Domain
            builder.Register<GameStateModel>(Lifetime.Singleton);

            // Condition Providers (DIP for other layers)
            builder.Register<FastTravelConditionProvider>(Lifetime.Singleton)
                .As<ICanExecuteFastTravel>();

            // Synchronizers
            builder.RegisterEntryPoint<InputSynchronizer>(Lifetime.Singleton);
            builder.RegisterEntryPoint<ServicesSynchronizer>(Lifetime.Singleton);
            builder.RegisterEntryPoint<PlayerMovementSynchronizer>(Lifetime.Singleton);
            builder.RegisterEntryPoint<MenuSynchronizer>(Lifetime.Singleton);
            builder.RegisterEntryPoint<DialogueSynchronizer>(Lifetime.Singleton);
        }
    }
}
