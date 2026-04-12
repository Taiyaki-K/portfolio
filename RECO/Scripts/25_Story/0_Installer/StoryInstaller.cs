using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.Story
{
    public class StoryInstaller : SerializedMonoBehaviour, IInstaller
    {
        [SerializeField] private IFlagDatabase _flagDatabase;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // データベース（SO）をインターフェースとして登録
            builder.RegisterInstance(_flagDatabase);

            // Model
            builder.Register<StoryFlagModel>(Lifetime.Singleton);
            builder.Register<StoryPhaseModel>(Lifetime.Singleton);
        }
    }
}
