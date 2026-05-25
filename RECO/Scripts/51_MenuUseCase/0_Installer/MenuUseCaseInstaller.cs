using MessagePipe;
using RECO.Menu;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.MenuUseCase
{
    public class MenuUseCaseInstaller : MonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            // ViewModel構築用のUseCase
            builder.RegisterEntryPoint<MapMenuDataBinder>(Lifetime.Singleton);

            // Warpイベント発行などの実処理を行うUseCase
            var options = builder.RegisterMessagePipe();
            builder.RegisterRequestHandler<FastTravelRequest, FastTravelResponse, MapMenuExecutor>(options);
        }
    }
}
