using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.Condition
{
    public class ConditionInstaller : MonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            builder.Register<ConditionContext>(Lifetime.Singleton);
        }
    }
}
