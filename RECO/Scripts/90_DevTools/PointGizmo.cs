using RECO.Core;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.DevTools
{
    public class PointGizmo : MonoBehaviour
    {
        [Header("Settings")]
        [ValueDropdown("@GetColorChoices()")]
        [SerializeField] private Color _color = Color.cyan;
        [SerializeField] private float _radius = 0.2f;
        [SerializeField] private float _arrowLength = 0.5f;

#if UNITY_EDITOR
        private static IEnumerable<ValueDropdownItem<Color>> GetColorChoices()
        {
            return new List<ValueDropdownItem<Color>>
            {
                new ValueDropdownItem<Color>("Cyan (水色)", Color.cyan),
                new ValueDropdownItem<Color>("Purple (紫色)", new Color(0.6f, 0.2f, 0.8f)),
                new ValueDropdownItem<Color>("Magenta (マゼンタ)", Color.magenta)
            };
        }
#endif

        // シーンビュー描画用（選択していなくても常に表示される）
        private void OnDrawGizmos()
        {
            // ギズモの色設定
            Gizmos.color = _color;

            // 位置を表す球体を描く
            Gizmos.DrawWireSphere(transform.position, _radius);

            // 向きを表す線を描く
            Vector3 direction = transform.up * _arrowLength;
            Gizmos.DrawRay(transform.position, direction);

            // 矢印の先端を描いてわかりやすくする
            Vector3 right = Quaternion.Euler(0, 0, -30) * direction * 0.3f;
            Vector3 left = Quaternion.Euler(0, 0, 30) * direction * 0.3f;
            Gizmos.DrawRay(transform.position + direction, -right);
            Gizmos.DrawRay(transform.position + direction, -left);
        }
    }
}
