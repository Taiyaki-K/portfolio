using R3;
using RECO.Condition;
using RECO.Core;
using RECO.Location;
using RECO.Story;
using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace RECO.Field
{
    public class FieldSpawnPresenter : IStartable, IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IFieldSpawnManager _manager;
        private readonly LocationModel _locationModel;
        private readonly ConditionContext _conditionContext;

        private DisposableBag _bag = new DisposableBag();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public FieldSpawnPresenter(
            IFieldSpawnManager manager,
            LocationModel locationModel,
            ConditionContext context)
        {
            _manager = manager;
            _locationModel = locationModel;
            _conditionContext = context;
        }

        void IStartable.Start()
        {
            // 場所、フェーズ、フラグのいずれかが変わったら再評価
            Observable.Merge(
                _locationModel.CurrentLocation.AsUnitObservable(),
                _conditionContext.OnConditionChanged
            )
            .Subscribe(_ => Refresh())
            .AddTo(ref _bag);
        }

        void IDisposable.Dispose() => _bag.Dispose();

        private void Refresh()
        {
            LocationType currentLoc = _locationModel.CurrentLocation.CurrentValue;

            // Managerに現在の場所と、評価用の関数(デリゲート)を渡す
            _manager.RefreshAll(currentLoc, condition => condition.Evaluate(_conditionContext));
        }
    }
}