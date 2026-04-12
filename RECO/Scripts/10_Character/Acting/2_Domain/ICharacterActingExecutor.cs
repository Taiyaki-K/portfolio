using System.Threading;

using Cysharp.Threading.Tasks;

namespace RECO.Character
{
    public interface ICharacterActingExecutor
    {
        /// <summary>
        /// 指定されたアニメーションを再生し、完了するまで待機する
        /// </summary>
        UniTask PlayAnimationAsync(string stateName, CancellationToken ct);
    }
}
