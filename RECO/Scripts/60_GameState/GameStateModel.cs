using System.Collections.Generic;

using UnityEngine;

using R3;
using VContainer.Unity;

using RECO.Core;

namespace RECO.GameState
{
    public class GameStateModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly Stack<GameStateType> _stateStack = new(); // 状態の履歴を保持するスタック
        private readonly ReactiveProperty<GameStateType> _currentState; // 現在の状態を外部に通知するRP
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<GameStateType> CurrentState => _currentState;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public GameStateModel()
        {
            // 初期化
            _currentState = new ReactiveProperty<GameStateType>(GameStateType.None)
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// 新しい状態を開始する（スタックに積む）
        /// </summary>
        public void PushState(GameStateType state)
        {
            _stateStack.Push(state);
            ApplyCurrentState();
        }

        /// <summary>
        /// 現在の状態を終了し、前の状態に戻る
        /// </summary>
        public void PopState()
        {
            if (_stateStack.Count <= 1)
            {
                Debug.LogWarning("これ以上Popできません（初期状態です）");
                return;
            }

            _stateStack.Pop();
            ApplyCurrentState();
        }

        /// <summary>
        /// スタックをリセットして指定の状態にする（シーン遷移時などに使用）
        /// </summary>
        public void ResetState(GameStateType state)
        {
            _stateStack.Clear();
            _stateStack.Push(state);
            ApplyCurrentState();
        }

        private void ApplyCurrentState()
        {
            // Stackの先頭（現在地）を取得して通知
            _currentState.Value = _stateStack.Peek();
            Debug.Log($"GameState Changed: {_currentState.Value} (Stack: {_stateStack.Count})");
        }

        /// <summary>
        /// 指定した状態がスタック内に存在するかどうかを判定する
        /// </summary>
        public bool ContainsState(GameStateType state)
        {
            return _stateStack.Contains(state);
        }
    }
}
