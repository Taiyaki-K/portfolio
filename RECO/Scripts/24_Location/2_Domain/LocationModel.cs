using MessagePipe;
using R3;
using VContainer;

using RECO.Core;

namespace RECO.Location
{
    public class LocationModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ReactiveProperty<LocationType> _currentLocation;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<LocationType> CurrentLocation => _currentLocation;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public LocationModel()
        {
            _currentLocation = new ReactiveProperty<LocationType>(LocationType.None)
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// 現在地を更新する
        /// </summary>
        public void SetLocation(LocationType location)
        {
            _currentLocation.Value = location;
        }
    }
}