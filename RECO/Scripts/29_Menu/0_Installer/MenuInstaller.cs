using UnityEngine;

using Sirenix.OdinInspector;
using VContainer.Unity;
using VContainer;
using MessagePipe;

using RECO.Core;

namespace RECO.Menu
{
    public class MenuInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Header("Views")]
        [SerializeField] private IMenuCanvasView _menuCanvasView;
        [SerializeField] private IMapMenuView _mapMenuView;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // ==========================================
            // MenuRoot
            // ==========================================
            builder.Register<MenuModel>(Lifetime.Singleton);

            builder.RegisterEntryPoint<MenuPresenter>(Lifetime.Singleton);
            builder.RegisterEntryPoint<MenuOperator>(Lifetime.Singleton)
                .AsSelf();

            builder.RegisterInstance<IMenuCanvasView>(_menuCanvasView);

            // ==========================================
            // MapMenu
            // ==========================================
            builder.Register<MapMenuDataViewModel>(Lifetime.Singleton);
            builder.RegisterEntryPoint<MapMenuPresenter>(Lifetime.Singleton);

            builder.RegisterComponent((Component)_mapMenuView).As<IMapMenuView>();

            // IRequestHandler<FastTravelRequest, FastTravelResponse>は、MainGameAppのUseCaseで登録される
        }
    }
}
