using UnityEngine;

using VContainer;
using VContainer.Unity;

namespace RECO.Field
{
    public class FieldRootInstaller : MonoBehaviour, IInstaller
    {
        [SerializeField] private FieldRootObjectManager _fieldRootObjectManager;

        void IInstaller.Install(IContainerBuilder builder)
        {
            builder.RegisterComponent(_fieldRootObjectManager)
                .As<IFieldRootObjectManager>();
            builder.RegisterEntryPoint<FieldRootPresenter>(Lifetime.Singleton);
        }
    }
}
