// とりあえずPlayerを追うだけのカメラ
// 後でちゃんとしたCameraSystemを作る時に捨てる用

using UnityEngine;

using RECO.Core;

namespace RECO.Test
{
    public class SimpleFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target; // ここにPlayerを入れる
        [SerializeField] private float _smoothTime = 0.2f; // 遅れ具合

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (_target == null) return;

            // Playerの座標 + Z軸の維持
            Vector3 targetPos = new Vector3(_target.position.x, _target.position.y, transform.position.z);

            // ちょっとリッチに遅延追従させる (SmoothDamp)
            //transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref _velocity, _smoothTime);

            // 遅延がいらないならこれだけでOK
            transform.position = targetPos;
        }
    }
}
