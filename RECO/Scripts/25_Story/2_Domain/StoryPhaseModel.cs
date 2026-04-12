using System.Collections.Generic;
using System.Linq;

using R3;

using RECO.Core;

namespace RECO.Story
{
    public class StoryPhaseModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ReactiveProperty<StoryPhase> _currentPhase;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<StoryPhase> CurrentPhase => _currentPhase;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public StoryPhaseModel()
        {
            _currentPhase = new ReactiveProperty<StoryPhase>(StoryPhase.None)
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        public void SetPhase(StoryPhase phase) => _currentPhase.Value = phase;

        /// <summary>
        /// 指定されたPhaseのリストの中に、現在のPhaseが含まれているか判定する
        /// </summary>
        public bool IsPhaseValid(IReadOnlyList<StoryPhase> validPhases)
        {
            // リストが空、またはnullの場合は条件を満たさない（false）とする
            if (validPhases == null || validPhases.Count == 0)
            {
                return false;
            }

            // 現在のフェーズがリストに含まれているかチェック
            return validPhases.Contains(_currentPhase.Value);
        }
    }
}
