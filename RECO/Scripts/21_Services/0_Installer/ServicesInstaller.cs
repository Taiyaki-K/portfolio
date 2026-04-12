using UnityEngine;

using VContainer;
using VContainer.Unity;

namespace RECO.Services
{
    public class ServicesInstaller : MonoBehaviour, IInstaller
    {
        void IInstaller.Install(IContainerBuilder builder)
        {
            builder.Register<TimeScaleService>(Lifetime.Singleton);
        }
    }
}
