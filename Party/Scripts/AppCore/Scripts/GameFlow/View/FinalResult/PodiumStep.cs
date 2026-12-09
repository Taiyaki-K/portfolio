using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// FinalResultの表彰台の「段」1つ分。縁取りのある色付きの四角と、順位の文字を持つ。
    /// 同率のプレイヤーは同じ段に並ぶので、段の幅は人数に合わせて広がる(<see cref="FinalResultPanel"/> が決める)。
    /// 段の上辺の中央が、プレイヤー(<see cref="PodiumSlot"/>)の足元の基準(<see cref="SlotRoot"/>)になる。
    /// 登場演出では、床の下から競り上がる。段の底は、床より下へ伸ばしてある(画面の下まで色を塗るため)。
    /// <see cref="Create"/> でコードから組み立てる。
    /// </summary>
    public sealed class PodiumStep : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float Half = 0.5f;
        private const float BodyExtraHeight = 200f;
        private const float FrameThickness = 8f;
        private const float RankFontSize = 76f;
        private const float RankLabelFromTop = 132f;
        private const float RiseDuration = 0.6f;
        private const string RankFormat = "{0}<size=60%>位</size>";
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 RankLabelSize = new Vector2(260f, 100f);

        private RectTransform _content;
        private RectTransform _slotRoot;
        private Tween _riseTween;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>プレイヤーを置く親。段の上辺の中央にある。</summary>
        public RectTransform SlotRoot => _slotRoot;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>段を作る。登場演出(<see cref="PlayEntrance"/>)の前は、床の下に隠れている。</summary>
        /// <param name="parent">親。底の中央を基準に置かれる(表彰台の床の位置)。</param>
        /// <param name="style">見た目の素材。</param>
        /// <param name="rank">表示する順位。</param>
        /// <param name="size">段の幅と、床から上辺までの高さ。</param>
        /// <param name="fillColor">段の色。</param>
        public static PodiumStep Create(Transform parent, PodiumStyle style, int rank, Vector2 size, Color fillColor)
        {
            RectTransform rect = RuntimeUiBuilder.CreateRect("PodiumStep", parent, size, Vector2.zero);
            rect.anchorMin = BottomCenter;
            rect.anchorMax = BottomCenter;
            rect.pivot = BottomCenter;
            rect.anchoredPosition = Vector2.zero;

            PodiumStep step = rect.gameObject.AddComponent<PodiumStep>();
            step.Build(style, rank, size, fillColor);
            return step;
        }

        /// <summary>床の下から競り上がる。</summary>
        /// <param name="delay">始めるまでの待ち時間(秒)。</param>
        /// <param name="riseSe">競り上がり始める瞬間に鳴らす音。null なら鳴らさない。動きのコールバックで鳴らすので、待ち時間を変えても絵とずれない。</param>
        /// <returns>競り上がりが終わるまでの時間(秒)。</returns>
        public float PlayEntrance(float delay, AudioClip riseSe)
        {
            _riseTween?.Kill();
            _riseTween = _content
                .DOAnchorPosY(0f, RiseDuration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);

            // OnStart は、待ち時間(SetDelay)が明けて動き始めた瞬間に1回だけ呼ばれる。
            if (riseSe != null) _riseTween.OnStart(() => SEManager.Instance.Play(riseSe));

            return RiseDuration;
        }

        private void Build(PodiumStyle style, int rank, Vector2 size, Color fillColor)
        {
            _content = RuntimeUiBuilder.CreateRect("Content", transform, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(_content, Vector2.zero, Vector2.zero);

            Image frame = RuntimeUiBuilder.CreateImage("Frame", _content, null, style.InkColor, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(frame.rectTransform, new Vector2(0f, -BodyExtraHeight), Vector2.zero);

            Image fill = RuntimeUiBuilder.CreateImage("Fill", _content, null, fillColor, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(
                fill.rectTransform,
                new Vector2(FrameThickness, -BodyExtraHeight),
                new Vector2(-FrameThickness, -FrameThickness));

            TextMeshProUGUI rankLabel = RuntimeUiBuilder.CreateText(
                "RankLabel", _content, style.Font, RankFontSize, style.InkColor, RankLabelSize,
                new Vector2(0f, size.y * Half - RankLabelFromTop));
            rankLabel.text = string.Format(RankFormat, rank);

            _slotRoot = RuntimeUiBuilder.CreateRect("SlotRoot", _content, Vector2.zero, new Vector2(0f, size.y * Half));

            _content.anchoredPosition = new Vector2(0f, -(size.y + BodyExtraHeight));
        }
    }
}
