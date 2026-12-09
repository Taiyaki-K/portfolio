using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using TMPro;

using Party.AppCore;

namespace Party.Mash
{
    /// <summary>
    /// 連打ゲームの1人分の星バッジ。押した回数を文字で出し、回数が増えるほどバッジ全体を大きくする。
    /// 押すたびに子の <see cref="UiFeedback"/>(Submit)で「ぽよん」と膨らむ。
    /// 親(このオブジェクト)の大きさはコードで決め、押した瞬間の膨らみは子の <see cref="UiFeedback"/> に任せる。
    /// <see cref="UiFeedback"/> は有効化時のスケールを初期状態として覚えるため、親子を分けないと
    /// コードが決めた大きさと演出が打ち消し合うので、必ずこの親子構成にすること。
    /// 入力の購読と回数のカウントは <see cref="MashGame"/> が行い、このクラスは見た目だけを担当する。
    /// </summary>
    public sealed class MashPlayerView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultMinScale = 1f;
        private const float DefaultMaxScale = 2f;
        private const int DefaultFullSizeCount = 60;
        private const float DefaultGrowSeconds = 0.1f;
        private const int MinFullSizeCount = 1;
        private const int InitialCount = 0;
        private const string CountTextFormat = "{0:0}";

        [SerializeField, Tooltip("押した瞬間に Submit 演出を再生する UiFeedback。子の Burst オブジェクトに付ける(親子を分ける理由はクラスの説明を参照)。")]
        private UiFeedback _pressFeedback;
        [SerializeField, Tooltip("星の画像に付けた PlayerColorTint。プレイヤー番号は Bind() で設定するので、Inspectorでは触らない。")]
        private PlayerColorTint _starTint;
        [SerializeField] private TMP_Text _countText;
        [SerializeField, Tooltip("参加していないとき丸ごと非表示にする、この列のルート(PlayerColumn)。星バッジだけでなくキャラクターなど列の中身すべてが消える。未設定だとバッジだけが消える。")]
        private GameObject _columnRoot;
        [SerializeField, Tooltip("0回のときのバッジの大きさ(倍率)。")]
        private float _minScale = DefaultMinScale;
        [SerializeField, Tooltip("「最大の大きさになる回数」に達したときのバッジの大きさ(倍率)。")]
        private float _maxScale = DefaultMaxScale;
        [SerializeField, Tooltip("この回数で最大の大きさになる(それ以上は大きくならない)。秒6〜8回で10秒なら60前後。")]
        private int _fullSizeCount = DefaultFullSizeCount;
        [SerializeField, Tooltip("大きさが変わるのにかける秒数。長いと連打に追いつけず、短いとカクつく。")]
        private float _growSeconds = DefaultGrowSeconds;

        private Tween _growTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 参加人数に応じて、この列(星バッジとキャラクターなど)を丸ごと表示/非表示にする。
        /// 列の親に <see cref="HorizontalLayoutGroup"/> などがあるときは、非表示の列を除いて並べ直すよう親に伝える。
        /// </summary>
        public void SetVisible(bool isVisible)
        {
            GameObject target = _columnRoot != null ? _columnRoot : gameObject;
            target.SetActive(isVisible);

            if (target.transform.parent is RectTransform layoutParent)
            {
                LayoutRebuilder.MarkLayoutForRebuild(layoutParent);
            }
        }

        /// <summary>
        /// このバッジを指定したプレイヤーのものにし、回数0・最小の大きさへ戻す。
        /// 星の色は <see cref="PlayerColorTint"/> がプレイヤーカラーで染める。
        /// </summary>
        public void Bind(int playerIndex)
        {
            _starTint.Apply(playerIndex);

            _growTween?.Kill();
            transform.localScale = Vector3.one * _minScale;
            _countText.SetText(CountTextFormat, InitialCount);
        }

        /// <summary>
        /// 1回押されたときに呼ぶ。回数の文字を更新し、回数に応じた大きさへ短時間で近づけ、押した演出を再生する。
        /// </summary>
        public void ShowPress(int count)
        {
            _countText.SetText(CountTextFormat, count);

            _growTween?.Kill();
            _growTween = transform
                .DOScale(Vector3.one * GetScale(count), _growSeconds)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);

            if (_pressFeedback != null) _pressFeedback.Play(UiFeedbackTrigger.Submit);
        }

        private float GetScale(int count)
        {
            float ratio = Mathf.Clamp01((float)count / Mathf.Max(MinFullSizeCount, _fullSizeCount));
            return Mathf.Lerp(_minScale, _maxScale, ratio);
        }
    }
}
