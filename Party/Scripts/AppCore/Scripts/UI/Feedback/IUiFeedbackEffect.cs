using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="UiFeedback"/> に登録できる演出1種類分。
    /// Inspector のドロップダウンで選んで組み合わせる。「揺れる」「跳ねる」「音を鳴らす」など、
    /// 演出を増やしたくなったら別実装を追加すればよい(実装は <see cref="UiFeedbackEffectBase"/> を継承すると楽)。
    /// </summary>
    public interface IUiFeedbackEffect
    {
        /// <summary>
        /// 対象に対する演出を作って返す。再生・Kill・寿命管理は呼び出し側(<see cref="UiFeedback"/>)が行う。
        /// 演出の対象は、呼び出し時点で初期状態(<see cref="UiFeedbackTarget.ResetToBase"/> 済み)であることが保証される。
        /// 音を鳴らすだけなどで、時間をかけて再生する演出が無い場合は null を返してよい。
        /// </summary>
        Tween Create(UiFeedbackTarget target);
    }
}
