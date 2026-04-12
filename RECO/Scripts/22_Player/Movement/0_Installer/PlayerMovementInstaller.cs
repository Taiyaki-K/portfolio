using UnityEngine;

using Sirenix.OdinInspector;
using VContainer.Unity;
using VContainer;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerMovementInstaller : SerializedMonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            // Presentation
            builder.RegisterEntryPoint<PlayerMovementOperator>(Lifetime.Singleton)
                .AsSelf();
        }
    }
}