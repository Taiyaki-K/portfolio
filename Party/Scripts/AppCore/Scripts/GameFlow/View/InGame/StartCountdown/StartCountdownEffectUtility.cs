using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 開始カウントダウンの各演出で共通して使う、色の解決とTMPのアルファTweenをまとめた静的ヘルパー。
    /// TMP向けのDOTween拡張(<c>TMP_PRESENT</c>が必要)が使えないため、アルファは汎用の <c>DOTween.To</c> で扱う。
    /// </summary>
    public static class StartCountdownEffectUtility
    {
        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>先頭から「3」「2」「1」「START」に対応する既定の色。</summary>
        public static Color[] CreateDefaultCountColors()
        {
            return new[]
            {
                new Color(0.3f, 0.6f, 1f),
                new Color(1f, 0.85f, 0.2f),
                new Color(1f, 0.35f, 0.25f),
                new Color(1f, 0.9f, 0.4f)
            };
        }

        /// <summary>
        /// 残り秒数に応じた色を、指定アルファで返す。「3,2,1,START」の並びに対して先頭から順に対応させ、
        /// 配列がそれより短ければ末尾の色に丸める。
        /// </summary>
        public static Color ResolveCountColor(Color[] colors, int remaining, float alpha)
        {
            if (colors == null || colors.Length == 0) return new Color(1f, 1f, 1f, alpha);

            int index = Mathf.Clamp(colors.Length - 1 - remaining, 0, colors.Length - 1);
            Color color = colors[index];
            color.a = alpha;
            return color;
        }

        /// <summary>TMPラベルのアルファを指定値までTweenする。</summary>
        public static Tween FadeLabel(TMP_Text label, float endAlpha, float duration)
        {
            return DOTween.To(() => label.alpha, a => label.alpha = a, endAlpha, duration);
        }

        /// <summary>Image等の色のRGBは変えず、アルファだけを設定する。</summary>
        public static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            graphic.color = new Color(color.r, color.g, color.b, alpha);
        }
    }
}
