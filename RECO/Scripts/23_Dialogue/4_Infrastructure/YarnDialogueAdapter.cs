using UnityEngine;

using VContainer;
using Yarn.Unity;

using RECO.Core;

namespace RECO.Dialogue
{
    public class YarnDialogueAdapter : DialoguePresenterBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private DialogueModel _dialogueModel;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(DialogueModel dialogueModel)
        {
            _dialogueModel = dialogueModel;
        }

        /// <summary>
        /// 会話開始時
        /// </summary>
        /// <returns></returns>
        public override YarnTask OnDialogueStartedAsync()
        {
            _dialogueModel.OnDialogueStart();
            return YarnTask.CompletedTask;
        }

        /// <summary>
        /// 会話終了時
        /// </summary>
        /// <returns></returns>
        public override YarnTask OnDialogueCompleteAsync()
        {
            _dialogueModel.OnDialogueComplete();
            return YarnTask.CompletedTask;
        }

        // セリフが来たとき
        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            await _dialogueModel.ShowLineAsync(line, token.NextContentToken);
        }

        // 選択肢の表示
        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            // OptionPresenterに丸投げして、選ばれたIDを待つ
            int selectedId = await _dialogueModel.ShowOptionsAsync(dialogueOptions, token.NextContentToken);

            // Yarn Spinnerに返す形式(DialogueOptionオブジェクト)を探して返す
            foreach (var option in dialogueOptions)
            {
                if (option.DialogueOptionID == selectedId)
                {
                    return option;
                }
            }

            Debug.LogError($"[YarnDialogueAdapter] 選択肢がうまく処理されませんでした。1番目の選択肢を選びます。");
            return dialogueOptions[0];
        }
    }
}
