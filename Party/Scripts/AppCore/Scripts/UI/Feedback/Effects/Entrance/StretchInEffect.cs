using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 縦方向(Y)だけを0から広げて登場させる演出。横方向はそのまま変化しない。
    /// 対象のRectTransformのPivotを下端(Y=0)にしておくと「下から生えるように伸びる」見た目になる
    /// (Pivotが中心(0.5)のままだと、上下同時に中心から広がって見える。上端(1)なら上から垂れ下がる)。
    /// Appear に登録して使う。
    /// </summary>
    [Serializable]
    public sealed class StretchInEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultStartScaleY = 0f;
        private const float DefaultDuration = 0.4f;

        [SerializeField, Tooltip("開始時の縦方向の倍率。0なら潰れた状態から伸びる。")]
        private float _startScaleY = DefaultStartScaleY;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private Ease _ease = Ease.OutBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            Vector3 baseScale = target.BaseScale;
            target.Transform.localScale = new Vector3(baseScale.x, baseScale.y * _startScaleY, baseScale.z);
            return target.Transform.DOScaleY(baseScale.y, _duration).SetEase(_ease);
        }
    }
}
