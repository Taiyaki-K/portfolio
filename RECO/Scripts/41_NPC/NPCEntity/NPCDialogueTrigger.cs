using RECO.Character;
using RECO.Core;
using RECO.NPC;
using UnityEngine;
using VContainer;
using Yarn.Unity;

namespace RECO.NPC
{
    /// <summary>
    /// NPCのプレハブにアタッチされるコンポーネント。
    /// プレイヤーとのインタラクションを検知し、Modelから会話内容を取得して再生する。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class NPCDialogueTrigger : MonoBehaviour, IInteractable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private CharacterType _myCharacterType;
        private NPCPlacementModel _placementModel;
        private ICharacterFacade _characterFacade;
        private DialogueRunner _dialogueRunner;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(
            CharacterType characterType,
            NPCPlacementModel model,
            ICharacterFacade facade,
            DialogueRunner runner)
        {
            _myCharacterType = characterType;
            _placementModel = model;
            _characterFacade = facade;
            _dialogueRunner = runner;
        }

        public void Interact(Vector2 interactorPosition)
        {
            bool isSuccess = TryStartDialogue();

            if (isSuccess)
                LookAtInteractor(interactorPosition);
        }

        /// <summary>
        /// 会話を試みるメインメソッド
        /// </summary>
        public bool TryStartDialogue()
        {
            // 1. Modelから「今、このキャラが話すべきノード」を取得
            string nodeToPlay = _placementModel.GetYarnNode(_myCharacterType);

            // 2. ノードが空、またはYarnProjectに存在しない場合はエラー回避
            if (string.IsNullOrEmpty(nodeToPlay))
            {
                Debug.LogError($"[NPC] {_myCharacterType} に会話ノードが設定されていません。");
                return false;
            }

            if (!_dialogueRunner.Dialogue.NodeExists(nodeToPlay))
            {
                Debug.LogError($"[NPC] 指定されたノード '{nodeToPlay}' がYarn Projectに見つかりません");
                return false;
            }

            // 3. 会話開始
            Debug.Log($"[{_myCharacterType}] 会話開始: Node = {nodeToPlay}");
            _dialogueRunner.StartDialogue(nodeToPlay);
            return true;
        }

        /// <summary>
        /// 話しかけてきた相手の方を向く
        /// </summary>
        private void LookAtInteractor(Vector2 interactorPosition)
        {
            // 相手へのベクトルを計算
            Vector2 myPosition = transform.position;
            Vector2 directionToInteractor = interactorPosition - myPosition;

            // 4方向（上下左右）のいずれかに丸める
            Vector2 facingDirection = Vector2.zero;

            // XとY、どちらの距離が遠いかで判定
            if (Mathf.Abs(directionToInteractor.x) > Mathf.Abs(directionToInteractor.y))
            {
                facingDirection.x = directionToInteractor.x > 0 ? 1f : -1f;
            }
            else
            {
                facingDirection.y = directionToInteractor.y > 0 ? 1f : -1f;
            }

            // Facade経由で向きを変更
            _characterFacade.SetDirection(facingDirection);
        }
    }
}