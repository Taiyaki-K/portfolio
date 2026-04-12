using UnityEngine;
using VContainer.Unity;
using VContainer;

namespace RECO.Character
{
    public class CharacterGlobalInstaller : MonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            builder.Register<CharacterRegistry>(Lifetime.Singleton);
        }
    }
}
