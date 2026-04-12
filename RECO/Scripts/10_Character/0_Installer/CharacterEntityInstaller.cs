using RECO.Core;
using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.Character
{
    public class CharacterEntityInstaller : MonoBehaviour, IInstaller
    {
        [Title("Identity")]
        [SerializeField] private CharacterType _characterType;

        [Title("Views")]
        [SerializeField] private CharacterAnimationView _characterAnimationView;
        [SerializeField] private CharacterMovementSettings _characterMovementSettings;
        [SerializeField] private CharacterMovementView _characterMovementView;

        void IInstaller.Install(IContainerBuilder builder)
        {
            if (_characterType == CharacterType.None)
            {
                Debug.LogError($"CharacterTypeが登録されていません。初期化をスキップします。");
                return;
            }

            // Identity
            builder.RegisterInstance(_characterType);

            // Animation
            builder.RegisterComponent(_characterAnimationView)
                .As<ICharacterAnimationView>();

            // Movement
            builder.RegisterInstance(_characterMovementSettings)
                .As<ICharacterMovementSettings>();
            builder.RegisterComponent(_characterMovementView)
                .As<ICharacterMovementView>();
            builder.RegisterEntryPoint<CharacterMovementPresenter>(Lifetime.Singleton);
            builder.Register<CharacterMovementModel>(Lifetime.Singleton);

            // Acting
            builder.Register<CharacterActingModel>(Lifetime.Singleton);
            builder.Register<CharacterActingExecutor>(Lifetime.Singleton)
                .As<ICharacterActingExecutor>();

            // Facade
            builder.RegisterEntryPoint<CharacterFacade>(Lifetime.Singleton)
                .As<ICharacterFacade>();
        }
    }
}
