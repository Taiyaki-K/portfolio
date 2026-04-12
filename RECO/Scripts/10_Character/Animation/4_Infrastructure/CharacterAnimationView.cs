using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;

namespace RECO.Character
{
    public class CharacterAnimationView : MonoBehaviour, ICharacterAnimationView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private Animator _animator;
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int InputXHash = Animator.StringToHash("InputX");
        private static readonly int InputYHash = Animator.StringToHash("InputY");

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 移動系のアニメーションパラメーターを一括更新する
        /// </summary>
        public void UpdateMoveAnimation(bool isMoving, Vector2 direction)
        {
            _animator.SetBool(IsMovingHash, isMoving);
            _animator.SetFloat(InputXHash, direction.x);
            _animator.SetFloat(InputYHash, direction.y);
        }

        public async UniTask PlayStateAsync(string stateName, CancellationToken ct = default)
        {
            using var linkedCts = destroyCancellationToken.CreateLinked(ct);
            var token = linkedCts.Token;

            // 指定のStateを最初(0f)から再生
            _animator.Play(stateName, 0, 0f);

            // 反映待ち（安全のため）
            await UniTask.Yield(PlayerLoopTiming.Update, token);

            // 指定したステートになるまで待機
            while (!_animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            {
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            // 再生終了まで待機
            // normalizedTime は 0.0(開始) ～ 1.0(終了) です。ループしないアニメーション前提です。
            while (true)
            {
                var stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

                // 指定ステート以外に遷移してしまったら終了とみなす（安全策）
                if (!stateInfo.IsName(stateName)) break;

                // 再生が完了(1.0以上)したらループを抜ける
                if (stateInfo.normalizedTime >= 1.0f) break;

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
    }
}
