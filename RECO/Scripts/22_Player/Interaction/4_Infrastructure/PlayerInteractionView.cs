#nullable enable

using UnityEngine;

using VContainer;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerInteractionView : MonoBehaviour, IPlayerInteractionView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private Transform _origin; // レイの発射点（プレイヤーの中心）
        [SerializeField] private PlayerInteractionSettings _settings = default!;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 指定した方向にある IInteractable を探してあれば実行する
        /// </summary>
        public bool TryInteract(Vector2 direction)
        {
            float detectDistance = _settings.DetectDistance;
            LayerMask interactLayer = _settings.InteractLayer;

            // レイキャストを飛ばす
            RaycastHit2D hit = Physics2D.Raycast(_origin.position, direction, detectDistance, interactLayer);

            // デバッグ用に線を引く
            Debug.DrawRay(_origin.position, direction * detectDistance, Color.yellow, 0.5f);

            if (hit.collider != null)
            {
                Debug.Log($"{hit}");
                // 当たった相手が IInteractable を持っているか確認
                if (hit.collider.TryGetComponent<IInteractable>(out var interactable))
                {
                    interactable.Interact(transform.position);
                    return true;
                }
            }
            return false;
        }
    }
}
