using UnityEngine;

using Sirenix.OdinInspector;
using VContainer.Unity;
using VContainer;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerInteractionInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Header("Views")]
        [SerializeField] private IPlayerInteractionView _interactionView;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Domain
            builder.Register<PlayerInteractionModel>(Lifetime.Singleton);

            // Presentation
            builder.RegisterEntryPoint<PlayerInteractionOperator>(Lifetime.Singleton);
            builder.RegisterEntryPoint<PlayerInteractionPresenter>(Lifetime.Singleton);
            builder.RegisterInstance(_interactionView);
        }
    }
}
