// Presentation層

using System.Threading;

using Cysharp.Threading.Tasks;
using R3;
using Yarn.Unity;

using RECO.Core;

namespace RECO.Dialogue
{
    public class DialogueDriver : IDialogueDriver, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IDialogueView _dialogueView;
        private readonly IOptionView _optionView;
        private readonly CancellationTokenSource _disposeCts;
        private DisposableBag _bag = new();


        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public DialogueDriver(IDialogueView dialogueView, IOptionView optionView)
        {
            // 代入
            _dialogueView = dialogueView;
            _optionView = optionView;
            // 初期化
            _disposeCts = new CancellationTokenSource()
                .AddToWithCancel(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// テキストウィンドウの表示・非表示を切り替える
        /// </summary>
        /// <param name="isVisible"></param>
        public void SetVisible(bool isVisible) => _dialogueView.SetVisible(isVisible);

        /// <summary>
        /// テキストウィンドウにセリフを表示する
        /// </summary>
        public async UniTask ShowTextAsync(string name, string text, CancellationToken ct = default)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);
            // 先に待ち受けを開始する（Hotなタスクにする）
            var waitTask = _dialogueView.OnTypewriterComplete.FirstAsync(linkedCts.Token);

            _dialogueView.ShowCharaName(name);
            _dialogueView.ShowMessage(text);

            // Viewからの「文字送り完了通知」を待つ
            // Skipされた場合もViewが即座にCompleteを発火する
            await waitTask;
        }

        public void SkipText()
        {
            _dialogueView.Skip();
        }

        public async UniTask<int> ShowOptionsAsync(DialogueOption[] options, CancellationToken ct = default)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);
            var tcs = new UniTaskCompletionSource<int>();
            using var reg = linkedCts.Token.Register(() => tcs.TrySetCanceled());

            // Viewに表示
            _optionView.ShowOptions(options, (index) =>
            {
                // コールバックでTCSを完了させる
                tcs.TrySetResult(index);
            });

            try
            {
                // 待機
                return await tcs.Task;
            }
            finally
            {
                // 成功してもキャンセルしても、必ずUIを消す
                _optionView.Clear();
            }
        }
    }
}
