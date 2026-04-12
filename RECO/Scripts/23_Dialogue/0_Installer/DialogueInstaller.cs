using UnityEngine;

using Sirenix.OdinInspector;
using VContainer.Unity;
using VContainer;

using RECO.Core;

namespace RECO.Dialogue
{
    public class DialogueInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Header("Views")]
        [SerializeField] private YarnDialogueAdapter _dialogueAdapter;
        [SerializeField] private IDialogueView _dialogueView;
        [SerializeField] private IOptionView _optionView;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Domain
            builder.Register<DialogueModel>(Lifetime.Singleton);

            // Presentation
            builder.RegisterEntryPoint<DialogueOperator>(Lifetime.Singleton);
            builder.Register<DialogueDriver>(Lifetime.Singleton)
                .As<IDialogueDriver>();
            builder.RegisterInstance(_dialogueView);
            builder.RegisterInstance(_optionView);

            // Infrastructure
            builder.RegisterComponent(_dialogueAdapter);
        }
    }
}
