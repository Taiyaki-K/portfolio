using R3;

namespace RECO.Location
{
    public interface IPortalManager
    {
        Observable<LocationPoint> OnWarpRequested { get; }
    }
}
