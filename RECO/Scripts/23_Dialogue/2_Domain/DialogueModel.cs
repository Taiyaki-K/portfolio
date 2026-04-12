using System.Numerics;
using System.Threading;
using System;

using Cysharp.Threading.Tasks;
using R3;
using Yarn.Unity;

using RECO.Core;

namespace RECO.Dialogue
{
    public class DialogueModel : IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 依存
        private readonly IDialogueDriver _driver;
        // 状態
        private readonly ReactiveProperty<bool> _isActive;
        private readonly ReactiveProperty<DialogueState> _currentState;
        // 制御用
        private UniTaskCompletionSource _inputTcs;
        private readonly CancellationTokenSource _disposeCts;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<bool> IsActive => _isActive;
        public ReadOnlyReactiveProperty<DialogueState> CurrentState => _currentState;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public DialogueModel(IDialogueDriver driver)
        {
            // 代入
            _driver = driver;
            // 初期化
            _isActive = new ReactiveProperty<bool>(false)
                .AddTo(ref _bag);
            _currentState = new ReactiveProperty<DialogueState>(DialogueState.Idle)
                .AddTo(ref _bag);
            _disposeCts = new CancellationTokenSource()
                .AddToWithCancel(ref _bag);
        }

        void IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// Operatorから呼ばれるInteract処理
        /// </summary>
        public void Interact()
        {
            if (!_isActive.Value) return;

            // 現在の状態に応じて「Interact」の意味を変える
            switch (_currentState.Value)
            {
                case DialogueState.Printing:
                    // 文字送り中なら -> 演出スキップ
                    _driver.SkipText();
                    break;

                case DialogueState.WaitingForNext:
                    // 読み終わり待機中なら -> 次へ進む（TCSを解除）
                    _inputTcs?.TrySetResult();
                    break;
            }
        }

        /// <summary>
        /// YarnAdapterから呼ばれる開始処理
        /// </summary>
        public void OnDialogueStart()
        {
            _isActive.Value = true;
            _currentState.Value = DialogueState.Idle;
            _driver.SetVisible(true);
        }

        /// <summary>
        /// YarnAdapterから呼ばれる終了処理
        /// </summary>
        public void OnDialogueComplete()
        {
            _driver.SetVisible(false);
            _currentState.Value = DialogueState.Idle;
            _isActive.Value = false;
        }

        /// <summary>
        /// テキスト表示の処理
        /// </summary>
        public async UniTask ShowLineAsync(LocalizedLine line, CancellationToken ct = default)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);

            try
            {
                // Printing開始
                _currentState.Value = DialogueState.Printing;
                // プレイヤーの入力はInteractで分岐させているため、_inputTcsの完了は必ずこのタスクの後にくる
                await _driver.ShowTextAsync(line.CharacterName, line.TextWithoutCharacterName.Text, linkedCts.Token);

                // Waiting開始
                _currentState.Value = DialogueState.WaitingForNext;
                _inputTcs = new UniTaskCompletionSource();
                await _inputTcs.Task
                    .AttachExternalCancellation(linkedCts.Token);
            }
            finally
            {
                // 後処理
                _currentState.Value = DialogueState.Idle;
                _inputTcs = null;
            }
        }

        /// <summary>
        /// 選択肢分岐の処理
        /// </summary>
        public async UniTask<int> ShowOptionsAsync(DialogueOption[] options, CancellationToken ct = default)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);

            try
            {
                _currentState.Value = DialogueState.Selecting;
                // ユーザーが選んだら -> intが返る -> finallyを通って -> intをreturn
                // キャンセルされたら -> OperationCanceledExceptionが飛ぶ -> finallyを通って -> 例外が上位へ飛ぶ
                return await _driver.ShowOptionsAsync(options, linkedCts.Token);
            }
            finally
            {
                // 後処理
                _currentState.Value = DialogueState.Idle;
            }
        }
    }
}
