using System;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// PartyGameActionsを安全に破棄するための拡張メソッド。
    /// PartyGameActionsはDisable()を呼ばずにDispose()すると、
    /// 自動生成コード内のファイナライザが「リークしている」というアサートを出すため、
    /// 必ずDisable→Disposeの順で呼び出すこの拡張経由で破棄すること。
    /// </summary>
    public static class PartyGameActionsExtensions
    {
        /// <summary>
        /// Disable()とDispose()をこの順で呼び出すIDisposableを生成する。
        /// MonoBehaviourの寿命に紐付ける場合は<c>.AddTo(this)</c>、
        /// OnEnable/OnDisableの範囲に紐付ける場合はフィールドに保持してOnDisableで手動Disposeする。
        /// </summary>
        public static IDisposable DisableAndDispose(this PartyGameActions actions)
        {
            return Disposable.Create(() =>
            {
                actions.Disable();
                actions.Dispose();
            });
        }
    }
}
