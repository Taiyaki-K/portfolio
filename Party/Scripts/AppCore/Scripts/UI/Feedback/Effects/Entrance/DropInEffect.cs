using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 画面の上から落ちてきて、着地でバウンドしながら定位置に収まる登場演出。タイトルのロゴ向け。Appear に登録して使う。
    /// 位置を動かす演出なので、レイアウトグループ配下のUIには使わないこと。
    /// </summary>
    [Serializable]
    public sealed class DropInEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultDropHeight = 900f;
        private const float DefaultDuration = 0.9f;

        [SerializeField, Tooltip("定位置からどれだけ上(UI座標)から落とすか。画面外から落としたいなら画面の高さ以上にする。")]
        private float _dropHeight = DefaultDropHeight;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private Ease _ease = Ease.OutBounce;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            Vector3 basePosition = target.TrackPosition();
            target.SetPosition(basePosition + Vector3.up * _dropHeight);

            return target.MoveTo(basePosition, _duration).SetEase(_ease);
        }
    }
}
