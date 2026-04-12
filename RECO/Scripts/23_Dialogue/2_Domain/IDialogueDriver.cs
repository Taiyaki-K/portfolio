using System.Threading;

using Cysharp.Threading.Tasks;
using Yarn.Unity;

using RECO.Core;

namespace RECO.Dialogue
{
    public interface IDialogueDriver
    {
        /// <summary>
        /// テキストを表示し、完了を待つ（スキップ含め）
        /// </summary>
        UniTask ShowTextAsync(string name, string text, CancellationToken ct = default);

        /// <summary>
        /// 即座に表示を完了させる
        /// </summary>
        void SkipText();

        /// <summary>
        /// 選択肢を表示し、結果を待つ
        /// </summary>
        UniTask<int> ShowOptionsAsync(DialogueOption[] options, CancellationToken ct = default);

        /// <summary>
        /// ウィンドウの開閉
        /// </summary>
        void SetVisible(bool isVisible);
    }
}
