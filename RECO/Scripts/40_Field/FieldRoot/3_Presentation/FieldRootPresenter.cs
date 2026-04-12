using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Location;

namespace RECO.Field
{
    public class FieldRootPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly LocationModel _locationModel;
        private readonly IFieldRootObjectManager _view;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public FieldRootPresenter(LocationModel locationModel, FieldRootObjectManager view)
        {
            _locationModel = locationModel;
            _view = view;
        }

        void IStartable.Start()
        {
            // Modelの状態(場所名)が変わったらマップを切り替える
            _locationModel.CurrentLocation
                .Where(loc => loc != LocationType.None)
                .Subscribe(locationType => _view.SetActiveField(locationType))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}