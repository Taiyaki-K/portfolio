using UnityEngine;
using Sirenix.OdinInspector;
using VContainer;
using VContainer.Unity;

namespace RECO.NPC
{
    public class NPCFieldInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Header("Scriptable Objects")]
        [SerializeField] private NPCAssetRegistry _assetRegistry;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Infra
            builder.RegisterInstance(_assetRegistry);
            builder.Register<NPCSpawner>(Lifetime.Singleton)
                .As<INPCSpawner>();

            // Presenter
            builder.RegisterEntryPoint<NPCSpawnPresenter>(Lifetime.Singleton);
        }
    }
}