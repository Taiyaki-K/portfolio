using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// ゲーム開始前のカウントダウン(3→2→1→START)の演出1種類分。
    /// <see cref="StartCountdownPanel"/> が Inspector のドロップダウンで実装を差し替えて保持する。
    /// 「ポップ」「シャッター」など演出を増やしたくなったら、別実装を追加すればよい。
    /// </summary>
    public interface IStartCountdownEffect
    {
        /// <summary>
        /// 演出の見た目を、指定した親の配下から探して保持し、初期状態にする。表示が始まる前に一度だけ呼ばれる。
        /// </summary>
        void Bind(GameObject visualRoot);

        /// <summary>
        /// 残り秒数 <paramref name="remaining"/> に対応する演出を作って返す。<c>0</c> は「START」を意味する。
        /// 再生・Kill・寿命管理は呼び出し側(<see cref="StartCountdownPanel"/>)が行う。
        /// </summary>
        Sequence Play(int remaining);
    }
}
