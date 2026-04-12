using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;

namespace RECO.Character
{
    public interface ICharacterAnimationView
    {
        void UpdateMoveAnimation(bool isMoving, Vector2 direction);

        /// <summary>
        /// 特定のアニメーションを再生する
        /// </summary>
        /// <param name="stateName"></param>
        UniTask PlayStateAsync(string stateName, CancellationToken cancellationToken = default);
    }
}
