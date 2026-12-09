using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// FinalResultの表彰台に立つ、プレイヤー1人分。キャラクター(<see cref="PlayerAvatar"/>)、名前の丸、勝利数の星と勝利数を持つ。
    /// 優勝者は、キャラクターが大きくなり、頭に王冠が乗り、<see cref="StartCelebration"/> でジャンプし続ける。
    /// 足元(キャラクターが立つ点)が、このオブジェクトの中心。名前の丸と星は、その下(段の側面)に並ぶ。
    /// 星は閾値の数だけ出し、多いときは <see cref="StarRowMaxWidth"/> に収まるように縮める。
    /// 閾値が <see cref="RankBoard.MaxStarsInRow"/> より大きければ、星は1つだけにする。
    /// <see cref="Create"/> でコードから組み立てる。
    /// <b><see cref="Bind"/> は、<see cref="Create"/> と同じフレーム内に呼ぶこと。</b>
    /// <see cref="PlayerAvatar"/> は Start でプレイヤー番号を読んで接続の監視を始めるため、遅れると別のプレイヤーのボタンに反応してしまう。
    /// </summary>
    public sealed class PodiumSlot : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float Half = 0.5f;
        private const float NormalAvatarScale = 1f;
        private const float AvatarScale = 95f;
        private const float AvatarLocalZ = -20f;
        private const float AvatarYawDegrees = 180f;
        private const float AvatarJumpHeight = 50f;
        private const float CrownY = 175f;
        private const float CrownWobbleAngle = 8f;
        private const float CrownWobbleHalfPeriod = 0.7f;
        private const float ChipSize = 76f;
        private const float ChipY = -48f;
        private const float NameFontSize = 40f;
        // 名前チップの画像(RankPlayerChip.png、122px四方)は、右下にずらした影を含むため、丸そのものは画像の中心より左上へ4pxずれている。
        // 「P1」の文字を、画像の中心ではなく丸の中心にそろえるために使う。
        private const float ChipSpritePixels = 122f;
        private const float ChipCircleShiftPixels = 4f;
        private const float StarsY = -196f;
        private const float StarSize = 40f;
        private const float StarGap = 8f;
        private const float StarRowMaxWidth = 300f; // 星の並び(「N勝」の文字を除く)の幅の上限。
        private const int SingleStarCount = 1;
        private const float CountLabelWidth = 80f;
        private const float CountFontSize = 40f;
        private const float EntranceDuration = 0.45f;
        private const float CelebrationInterval = 1.1f;
        private const string WinCountFormat = "{0}<size=60%>勝</size>";
        private static readonly Vector2 CrownSize = new Vector2(110f, 94f);

        private PodiumStyle _style;
        private float _winnerAvatarScale;
        private RectTransform _content;
        private RectTransform _avatarRoot;
        private PlayerAvatar _avatar;
        private GameObject _crown;
        private Image _chip;
        private TextMeshProUGUI _nameLabel;
        private Image[] _winStars;
        private TextMeshProUGUI _winCountLabel;
        private bool _isWinner;
        private Tween _entranceTween;
        private Tween _celebrationTween;
        private Tween _crownTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>プレイヤー1人分を作る。登場演出(<see cref="PlayEntrance"/>)の前は、小さく畳まれている。</summary>
        /// <param name="parent">親(<see cref="PodiumStep.SlotRoot"/>)。</param>
        /// <param name="style">見た目の素材。</param>
        /// <param name="slotWidth">1人ぶんの幅。</param>
        /// <param name="winnerAvatarScale">優勝者のキャラクターの大きさの倍率。</param>
        public static PodiumSlot Create(Transform parent, PodiumStyle style, float slotWidth, float winnerAvatarScale)
        {
            RectTransform rect = RuntimeUiBuilder.CreateRect("PodiumSlot", parent, new Vector2(slotWidth, 0f), Vector2.zero);

            PodiumSlot slot = rect.gameObject.AddComponent<PodiumSlot>();
            slot.Build(style, winnerAvatarScale);
            return slot;
        }

        /// <summary>プレイヤー・勝利数・優勝者かどうかを割り当てる。</summary>
        /// <param name="playerIndex">プレイヤー番号(0始まり)。</param>
        /// <param name="winCount">そのプレイヤーの累計勝利数。</param>
        /// <param name="winThreshold">勝利数の閾値(星の数)。</param>
        /// <param name="isWinner">優勝者なら true(王冠と大きなキャラクターになる)。</param>
        public void Bind(int playerIndex, int winCount, int winThreshold, bool isWinner)
        {
            _isWinner = isWinner;

            _nameLabel.text = PlayerLabelHelper.For(playerIndex);
            _chip.color = _style.Palette.GetColor(playerIndex);
            ApplyWinCount(winCount, winThreshold);

            _crown.SetActive(isWinner);
            _avatarRoot.localScale = Vector3.one * (isWinner ? _winnerAvatarScale : NormalAvatarScale);
            _avatar.GetComponent<PlayerColorApplier>().Apply(playerIndex);

            _entranceTween?.Kill();
            _content.localScale = Vector3.zero;
        }

        /// <summary>登場演出。足元から、ポンと跳ねるように膨らむ。</summary>
        /// <param name="delay">始めるまでの待ち時間(秒)。</param>
        public void PlayEntrance(float delay)
        {
            _entranceTween?.Kill();
            _entranceTween = _content
                .DOScale(Vector3.one, EntranceDuration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }

        /// <summary>優勝者のお祝い。キャラクターが一定間隔でジャンプし続け、王冠が揺れる。優勝者でなければ何もしない。</summary>
        public void StartCelebration()
        {
            if (!_isWinner) return;

            _celebrationTween?.Kill();
            _celebrationTween = DOTween.Sequence()
                .AppendInterval(CelebrationInterval)
                .AppendCallback(_avatar.Jump)
                .SetLoops(-1)
                .SetLink(gameObject);

            Transform crownTransform = _crown.transform;
            crownTransform.localRotation = Quaternion.Euler(0f, 0f, -CrownWobbleAngle);

            _crownTween?.Kill();
            _crownTween = crownTransform
                .DOLocalRotate(new Vector3(0f, 0f, CrownWobbleAngle), CrownWobbleHalfPeriod)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        private void Build(PodiumStyle style, float winnerAvatarScale)
        {
            _style = style;
            _winnerAvatarScale = winnerAvatarScale;

            _content = RuntimeUiBuilder.CreateRect("Content", transform, Vector2.zero, Vector2.zero);
            _avatarRoot = RuntimeUiBuilder.CreateRect("AvatarRoot", _content, Vector2.zero, Vector2.zero);

            // PlayerAvatar は Awake で自分の位置と大きさを記憶する。生成した瞬間に Awake が走らないよう、
            // 親を無効にしたまま配置を済ませ、そのあとで有効にする。
            _avatarRoot.gameObject.SetActive(false);
            _avatar = Instantiate(style.AvatarPrefab, _avatarRoot);
            Transform avatarTransform = _avatar.transform;
            avatarTransform.localPosition = new Vector3(0f, 0f, AvatarLocalZ);
            avatarTransform.localRotation = Quaternion.Euler(0f, AvatarYawDegrees, 0f);
            avatarTransform.localScale = Vector3.one * AvatarScale;
            _avatar.SetJumpHeight(AvatarJumpHeight);
            _avatarRoot.gameObject.SetActive(true);

            _crown = RuntimeUiBuilder.CreateImage(
                "Crown", _avatarRoot, style.CrownSprite, style.CrownColor, CrownSize, new Vector2(0f, CrownY)).gameObject;

            Vector2 chipSize = new Vector2(ChipSize, ChipSize);
            _chip = RuntimeUiBuilder.CreateImage("NameChip", _content, style.ChipSprite, Color.white, chipSize, new Vector2(0f, ChipY));
            _nameLabel = RuntimeUiBuilder.CreateText("NameLabel", _chip.transform, style.Font, NameFontSize, style.InkColor, chipSize, Vector2.zero);
            // 縦は、行の高さではなく字の形で中央にそろえる(日本語フォントは行の上下の余白が非対称で、英数字が下に寄って見えるため)。
            _nameLabel.verticalAlignment = VerticalAlignmentOptions.Geometry;
            // 影のぶん左上に寄っている丸の中心へ、文字を動かす(UIは上が正なので、左へ−、上へ+)。
            float chipCircleShift = ChipSize * ChipCircleShiftPixels / ChipSpritePixels;
            _nameLabel.rectTransform.anchoredPosition = new Vector2(-chipCircleShift, chipCircleShift);

            RectTransform starsRoot = RuntimeUiBuilder.CreateRect("WinStars", _content, Vector2.zero, new Vector2(0f, StarsY));
            _winStars = new Image[RankBoard.MaxStarsInRow];
            Vector2 starSize = new Vector2(StarSize, StarSize);
            for (int i = 0; i < _winStars.Length; i++)
            {
                _winStars[i] = RuntimeUiBuilder.CreateImage("Star", starsRoot, style.StarSprite, style.StarOffColor, starSize, Vector2.zero);
            }

            _winCountLabel = RuntimeUiBuilder.CreateText(
                "WinCountLabel", starsRoot, style.Font, CountFontSize, style.InkColor, new Vector2(CountLabelWidth, StarSize), Vector2.zero);
        }

        /// <summary>
        /// 閾値の数だけ星を出し、勝った数だけ点灯させる。星と「3勝」の文字は、ひとかたまりとして中央に揃える。
        /// 星の並びが <see cref="StarRowMaxWidth"/> を超えるときは、星と間隔を同じ割合で縮める。
        /// 閾値が <see cref="RankBoard.MaxStarsInRow"/> より大きいときは、星を1つだけ出す(1勝でもしていれば点灯)。
        /// </summary>
        private void ApplyWinCount(int winCount, int winThreshold)
        {
            bool isSingleStar = winThreshold > _winStars.Length;
            int visibleStarCount = isSingleStar ? SingleStarCount : Mathf.Max(0, winThreshold);

            float scale = Mathf.Min(1f, StarRowMaxWidth / (visibleStarCount * (StarSize + StarGap)));
            float starSize = StarSize * scale;
            float starPitch = (StarSize + StarGap) * scale;
            float totalWidth = visibleStarCount * starPitch + CountLabelWidth;
            float x = -totalWidth * Half + starSize * Half;

            for (int i = 0; i < _winStars.Length; i++)
            {
                bool isVisible = i < visibleStarCount;
                _winStars[i].gameObject.SetActive(isVisible);
                if (!isVisible) continue;

                _winStars[i].color = i < winCount ? _style.StarOnColor : _style.StarOffColor;
                _winStars[i].rectTransform.sizeDelta = new Vector2(starSize, starSize);
                _winStars[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                x += starPitch;
            }

            _winCountLabel.text = string.Format(WinCountFormat, winCount);
            _winCountLabel.rectTransform.anchoredPosition = new Vector2(x - starSize * Half + CountLabelWidth * Half, 0f);
        }
    }
}
