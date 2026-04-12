using System.Linq;

using UnityEngine;

using Sirenix.OdinInspector;
using VContainer;
using VContainer.Unity;

namespace RECO.Field
{
    public class FieldSpawnInstaller : SerializedMonoBehaviour, IInstaller
    {
        [SerializeField] IFieldSpawnManager _fieldSpawnManager;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Presentation
            builder.RegisterEntryPoint<FieldSpawnPresenter>(Lifetime.Singleton);

            // Infrastructure
            builder.RegisterInstance(_fieldSpawnManager);
        }
    }
}
