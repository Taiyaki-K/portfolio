using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 指定した色まで色を変えて、その色を保つ演出。「選択中は明るい色にする」ように Select に、
    /// 選択が外れたら元の色へ戻すように Deselect(<c>Return To Base</c> をON)に登録して使う。
    /// 対象に<see cref="UnityEngine.UI.Graphic"/>(Image / TextMeshProUGUI)が付いていない場合は何もしない。
    /// 元の色(Base Color)は、対象の有効化時の色。選択されていない状態の色を Inspector で元の色に設定しておき、
    /// Select で明るい色へ変える、という使い方が基本。
    /// </summary>
    [Serializable]
    public sealed class ColorToEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultDuration = 0.2f;

        [SerializeField] private Color _color = Color.white;
        [SerializeField, Tooltip("ONにすると、上の Color ではなく、対象の元の色(有効化時の色)へ戻す。選択が外れたときの演出に使う。")]
        private bool _returnToBase;
        [SerializeField] private float _duration = DefaultDuration;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            if (target.Graphic == null) return null;

            Color destination = _returnToBase ? target.BaseColor : _color;
            return target.Graphic.DOColor(destination, _duration);
        }
    }
}
