using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Dialogue;

namespace RECO.GameState
{
    public class DialogueSynchronizer : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameStateModel _gameStateModel;
        private readonly DialogueModel _dialogueModel;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public DialogueSynchronizer(
            GameStateModel gameStateModel,
            DialogueModel dialogueModel)
        {
            _gameStateModel = gameStateModel;
            _dialogueModel = dialogueModel;
        }

        void IStartable.Start()
        {
            // 会話がアクティブになったら Dialogue State へ遷移
            // 終了したら Exploration へ戻す（PopStateにする設計もありかも）
            _dialogueModel.IsActive
                .Subscribe(isActive =>
                {
                    if (isActive)
                        _gameStateModel.ResetState(GameStateType.Dialogue);
                    else
                        _gameStateModel.ResetState(GameStateType.Exploration);
                })
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}