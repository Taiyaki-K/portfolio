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
        [SerializeField] private MapMenuPanel _mapMenuPanel;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // ==========================================
            // Shared (ViewModels & Events)
            // ==========================================
            builder.Register<MapMenuDataViewModel>(Lifetime.Singleton);
            
            var options = builder.RegisterMessagePipe();
            builder.RegisterMessageBroker<FastTravelRequestEvent>(options);

            // ==========================================
            // Domain (Logic / State)
            // ==========================================
            builder.Register<MenuModel>(Lifetime.Singleton);

            // ==========================================
            // Presentation
            // ==========================================
            builder.RegisterEntryPoint<MenuPresenter>(Lifetime.Singleton);
            builder.RegisterEntryPoint<MenuOperator>(Lifetime.Singleton)
                .AsSelf();

            // ==========================================
            // Infrastructure
            // ==========================================
            // シーン上の実体をインターフェースとして登録
            // (Presenter は IMenuCanvasView を要求するため)
            builder.RegisterInstance<IMenuCanvasView>(_menuCanvasView);
            builder.RegisterComponent(_mapMenuPanel);
        }
    }
}
