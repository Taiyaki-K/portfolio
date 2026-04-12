using RECO.Core;

namespace RECO.Menu
{
    public readonly struct FastTravelRequestEvent
    {
        public readonly LocationType Location;

        public FastTravelRequestEvent(LocationType location)
        {
            Location = location;
        }
    }
}
