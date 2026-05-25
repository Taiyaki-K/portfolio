using RECO.Core;
using RECO.Story;
using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;
using Yarn.Unity;

namespace RECO.Test
{
    /// <summary>
    /// アイテムなどを拾うためのシステム。
    /// Interactされると指定されたYarnノードを再生し、対応するフラグをONにする。
    /// FieldObjectCondition と併用することで、取得後の消滅を管理する。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ItemPickupTrigger : MonoBehaviour, IInteractable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Tooltip("取得時に再生するYarnのノード名")]
        [ValueDropdown("@YarnNodeHelper.GetAllNodeNames()")]
        [SerializeField] private string _yarnNodeName;

        [Tooltip("取得時にONにするフラグ名")]
        [ValueDropdown("@FlagHelper.GetAllFlagKeys()")]
        [SerializeField] private string _pickupFlagName;

        private DialogueRunner _dialogueRunner;
        private StoryFlagModel _storyFlagModel;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(DialogueRunner runner, StoryFlagModel storyFlagModel)
        {
            _dialogueRunner = runner;
            _storyFlagModel = storyFlagModel;
        }

        public void Interact(Vector2 interactorPosition)
        {
            // 1. テキスト（Yarnノード）を再生
            if (!string.IsNullOrEmpty(_yarnNodeName))
            {
                if (_dialogueRunner.Dialogue.NodeExists(_yarnNodeName))
                {
                    _dialogueRunner.StartDialogue(_yarnNodeName);
                }
                else
                {
                    Debug.LogWarning($"[ItemPickupTrigger] Yarn node '{_yarnNodeName}' が見つかりません。");
                }
            }

            // 2. 取得フラグを立てる
            // ※FieldObjectConditionがアタッチされていてこのフラグがForbiddenに設定されていれば、
            //   このフラグが立った瞬間にConditionの再評価が走り、自身を非表示にする。
            if (!string.IsNullOrEmpty(_pickupFlagName))
            {
                _storyFlagModel.SetFlag(_pickupFlagName, true);
            }
        }
    }
}
