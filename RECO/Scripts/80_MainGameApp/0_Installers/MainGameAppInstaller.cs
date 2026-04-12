using UnityEngine;
using VContainer;
using VContainer.Unity;
using Yarn.Unity;

namespace RECO.MainGameApp
{
    public class MainGameAppInstaller : MonoBehaviour, IInstaller
    {
        [SerializeField] private GameBootSettings _gameBootSettings;
        void IInstaller.Install(IContainerBuilder builder)
        {
            builder.RegisterInstance(_gameBootSettings);
            builder.RegisterEntryPoint<MainGameLifecycleManager>(Lifetime.Singleton);
        }
    }
}