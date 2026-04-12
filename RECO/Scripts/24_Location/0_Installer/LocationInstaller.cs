using RECO.Character;
using Sirenix.OdinInspector;
using System.Linq;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.Location
{
    public class LocationInstaller : SerializedMonoBehaviour, IInstaller
    {
        [Title("PortalSettings")]
        [SerializeField] private IPortalSettings _portalSettings;

        [Title("PortalManager")]
        [SerializeField] private IPortalManager _portalManager;

        [Title("LocationSpotManager")]
        [SerializeField] private LocationSpotManager _locationSpotManager;

        void IInstaller.Install(IContainerBuilder builder)
        {
            // Domain
            builder.Register<LocationModel>(Lifetime.Singleton);

            // Presentation
            builder.RegisterEntryPoint<LocationPresenter>(Lifetime.Singleton);
            builder.RegisterInstance(_portalSettings); // すでにインターフェースでとうろくしてる　

            // Infrastructure
            builder.RegisterInstance(_portalManager);
            builder.RegisterComponent(_locationSpotManager);
        }
    }
}
