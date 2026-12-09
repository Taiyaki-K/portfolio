using System.Globalization;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// Result画面の順位ボード1行分。順位(リボンと「1位」)、プレイヤー名の丸、勝利数の星、累計勝利数を表示する。
    /// 1〜3位はリボンが金・銀・銅になり王冠が付く。4位以下は王冠なしの地味な色になる。同着のプレイヤーは同じ順位の見た目になる。
    /// スコア型のミニゲーム(<see cref="GameResult.FromScores"/>)の結果なら、右端の「N勝」の文字がそのゲームのスコア(「37回」「3.52秒」など)に入れ替わり、
    /// ボードが現れたあとに、0から数え上がる。順位型(<see cref="GameResult.FromRanking"/>)の結果なら、今までどおり「N勝」を出す(星は、どちらでも出す)。
    /// 勝利数の星は、閾値がPrefabの星の数(5個)以下なら閾値の数だけ出す。<see cref="MaxStarsInRow"/> 以下なら、星を足して欄の幅に収まる大きさへ縮める。
    /// それより大きければ、星1つと「12 / 20」(勝利数 / 閾値)の数字にする。
    /// ボードの左に立つキャラクター(<see cref="PlayerAvatar"/>)は、<see cref="Bind"/> で渡したプレイヤーの色になり、
    /// そのプレイヤーの右ボタンでジャンプする(Overviewと同じ動き。ここで押しても、何も進まない)。
    /// <b><see cref="Bind"/> は、必ず <see cref="PlayerAvatar"/> の Start より前(呼び出し側の Awake)に呼ぶこと。</b>
    /// <see cref="PlayerAvatar"/> は Start でプレイヤー番号を読んで接続の監視を始めるため、遅れると別のプレイヤーのボタンに反応してしまう。
    /// 効果音の欄は持たない。シーンに1つの <see cref="ResultPanel"/> が持ち、<see cref="PlayEntrance"/> で渡す(ボードごとに設定しなくて済むように)。
    /// </summary>
    public sealed class RankBoard : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        /// <summary>星を閾値の数だけ並べて見せる上限。これより大きい閾値は、星1つと数字にする(FinalResultの <see cref="PodiumSlot"/> と共通)。</summary>
        internal const int MaxStarsInRow = 10;

        private const string WinProgressFormat = "{0}<size=55%> / {1}</size>";
        private const string WinProgressLabelName = "WinProgressLabel";
        private const float WinProgressLabelWidth = 240f;
        private const int FirstRank = 1;
        private const int LastCrownRank = 3;
        private const float DefaultEntranceDuration = 0.45f;
        private const float DefaultCrownLabelDropY = 22f;
        private const string RankSuffixFormat = "{0}<size=55%>位</size>";
        private const string WinCountFormat = "{0}<size=55%>勝</size>";
        private const string ScoreFormat = "{0}<size=55%>{1}</size>";
        private const string WholeScoreNumberFormat = "0";
        private const string DecimalScoreNumberFormat = "0.00";
        private const float DefaultScoreCountDuration = 0.9f;
        private const float StartScore = 0f;

        [Header("参照")]
        [SerializeField, Tooltip("ボード全体(板・リボン・キャラクター)をまとめた子。登場演出で、これを大きくする。")]
        private RectTransform _content;
        [SerializeField] private Image _plate;
        [SerializeField] private Image _ribbon;
        [SerializeField, Tooltip("1〜3位のときだけ表示する王冠。")]
        private GameObject _crown;
        [SerializeField] private TextMeshProUGUI _rankLabel;
        [SerializeField, Tooltip("プレイヤーカラーで染める名前の丸。")]
        private PlayerColorTint _nameChipTint;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField, Tooltip("勝利数の星。左から順に、勝利数の閾値の分だけ表示し、勝った数だけ点灯させる。HorizontalLayoutGroup の付いた親に並べる(閾値がここの数より多いときは、実行時に星を足す)。")]
        private Image[] _winStars;
        [SerializeField] private TextMeshProUGUI _winCountLabel;
        [SerializeField, Tooltip("そのゲームのスコア(「37回」など)。スコア型の結果のときだけ表示し、このとき「N勝」の文字(_winCountLabel)は隠す。")]
        private TextMeshProUGUI _scoreLabel;

        [Header("順位ごとの色")]
        [SerializeField] private Color _firstRibbonColor = new Color32(0xF7, 0xB5, 0x00, 0xFF);
        [SerializeField] private Color _secondRibbonColor = new Color32(0xC9, 0xD1, 0xDC, 0xFF);
        [SerializeField] private Color _thirdRibbonColor = new Color32(0xD9, 0x8A, 0x55, 0xFF);
        [SerializeField] private Color _otherRibbonColor = new Color32(0xEA, 0xDF, 0xC2, 0xFF);
        [SerializeField, Tooltip("1位の板の色。ほんのり金色にして、1位を目立たせる。")]
        private Color _firstPlateColor = new Color32(0xFF, 0xF0, 0xB3, 0xFF);
        [SerializeField] private Color _plateColor = new Color32(0xFF, 0xF6, 0xE3, 0xFF);

        [Header("勝利数の星")]
        [SerializeField] private Color _winStarOnColor = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
        [SerializeField] private Color _winStarOffColor = new Color32(0xE6, 0xDC, 0xC4, 0xFF);

        [Header("スコア")]
        [SerializeField] private Color _scoreColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        [SerializeField, Tooltip("1位のスコアの色。ほんのり金色(濃いめ)にして、1位を目立たせる。")]
        private Color _firstScoreColor = new Color32(0xB2, 0x6A, 0x00, 0xFF);
        [SerializeField, Min(0f), Tooltip("スコアが0から最終の値まで数え上がる時間(秒)。ボードが現れ終わってから始まる。")]
        private float _scoreCountDuration = DefaultScoreCountDuration;

        [Header("順位ラベルの位置(リボン内)")]
        [SerializeField, Tooltip("王冠が無いとき(4位以下)の「4位」の位置。リボンの中央あたり。")]
        private Vector2 _rankLabelPlainPosition = new Vector2(-535f, 0f);
        [SerializeField, Tooltip("王冠があるとき(1〜3位)の「1位」の位置。王冠の下へ下げる。")]
        private Vector2 _rankLabelCrownPosition = new Vector2(-535f, -DefaultCrownLabelDropY);

        [Header("登場演出")]
        [SerializeField, Min(0f)] private float _entranceDuration = DefaultEntranceDuration;

        private PlayerColorApplier _avatarColor;
        private Image[] _extendedStars;
        private TextMeshProUGUI _winProgressLabel;
        private Tween _entranceTween;
        private Tween _scoreTween;
        private int _rank;
        private bool _hasScore;
        private float _score;
        private bool _isWholeScore;
        private string _scoreUnit;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary><see cref="Bind"/> で割り当てた順位(1始まり。同着は同じ値)。</summary>
        public int Rank => _rank;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// このボードに、順位・プレイヤー・勝利数・スコアを割り当てる。表示を更新し、キャラクターをそのプレイヤーの色・操作にする。
        /// 登場演出の前に呼ぶと、ボードは小さく畳まれた状態になる(<see cref="PlayEntrance"/> で膨らむ)。
        /// </summary>
        /// <param name="rank">順位(1始まり。同着は同じ値)。</param>
        /// <param name="playerIndex">プレイヤー番号(0始まり)。</param>
        /// <param name="winCount">そのプレイヤーの累計勝利数。</param>
        /// <param name="winThreshold">勝利数の閾値(星の数)。</param>
        /// <param name="result">そのミニゲームの結果。スコアを持っていれば(スコア型)、スコアも表示する。</param>
        public void Bind(int rank, int playerIndex, int winCount, int winThreshold, GameResult result)
        {
            _rank = rank;
            ApplyRankStyle(rank);

            _nameLabel.text = PlayerLabelHelper.For(playerIndex);
            _nameChipTint.Apply(playerIndex);

            ApplyWinCount(winCount, winThreshold);
            ApplyScore(rank, playerIndex, result);

            if (_avatarColor == null) _avatarColor = GetComponentInChildren<PlayerColorApplier>(true);
            if (_avatarColor != null)
            {
                _avatarColor.Apply(playerIndex);
            }
            else
            {
                Debug.LogError($"[RankBoard] '{name}': 子に PlayerColorApplier(キャラクター)が見つかりません。", this);
            }

            _entranceTween?.Kill();
            _content.localScale = Vector3.zero;
        }

        /// <summary>
        /// 登場演出。小さな状態から、ポンと跳ねるように膨らむ。スコアがあれば、膨らみ終わってから0から数え上がる。
        /// 効果音は、それぞれの動きのコールバックで鳴らすので、待ち時間や演出の秒数を変えても、絵とずれない。
        /// </summary>
        /// <param name="delay">演出を始めるまでの待ち時間(秒)。</param>
        /// <param name="appearSe">膨らみ始める瞬間に鳴らす音。null なら鳴らさない。</param>
        /// <param name="scoreCountedSe">スコアの数え上げが終わった瞬間に鳴らす音。null、またはスコアの無い(順位型の)結果なら鳴らさない。</param>
        public void PlayEntrance(float delay, AudioClip appearSe, AudioClip scoreCountedSe)
        {
            _entranceTween?.Kill();
            _entranceTween = _content
                .DOScale(Vector3.one, _entranceDuration)
                .SetDelay(delay)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);

            // OnStart は、待ち時間(SetDelay)が明けて動き始めた瞬間に1回だけ呼ばれる。
            if (appearSe != null) _entranceTween.OnStart(() => SEManager.Instance.Play(appearSe));

            _scoreTween?.Kill();
            if (!_hasScore) return;

            _scoreTween = DOVirtual
                .Float(StartScore, _score, _scoreCountDuration, ShowScore)
                .SetDelay(delay + _entranceDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);

            if (scoreCountedSe != null) _scoreTween.OnComplete(() => SEManager.Instance.Play(scoreCountedSe));
        }

        private void ApplyRankStyle(int rank)
        {
            bool showCrown = rank >= 1 && rank <= LastCrownRank;

            _ribbon.color = GetRibbonColor(rank);
            _plate.color = rank == 1 ? _firstPlateColor : _plateColor;
            _crown.SetActive(showCrown);

            _rankLabel.text = string.Format(RankSuffixFormat, rank);
            _rankLabel.rectTransform.anchoredPosition = showCrown ? _rankLabelCrownPosition : _rankLabelPlainPosition;
        }

        private Color GetRibbonColor(int rank)
        {
            return rank switch
            {
                1 => _firstRibbonColor,
                2 => _secondRibbonColor,
                3 => _thirdRibbonColor,
                _ => _otherRibbonColor,
            };
        }

        /// <summary>勝利数の星と「N勝」を更新する。星の並べ方は閾値で変わる(閾値はセッション中に変わらない)。</summary>
        private void ApplyWinCount(int winCount, int winThreshold)
        {
            if (winThreshold <= _winStars.Length)
            {
                LightStars(_winStars, winCount, winThreshold);
            }
            else if (winThreshold <= MaxStarsInRow)
            {
                if (_extendedStars == null) _extendedStars = CreateExtendedStars(winThreshold);
                LightStars(_extendedStars, winCount, winThreshold);
            }
            else
            {
                ShowWinProgress(winCount, winThreshold);
            }

            _winCountLabel.text = string.Format(WinCountFormat, winCount);
        }

        /// <summary>星を左から <paramref name="visibleCount"/> 個だけ出し、そのうち勝った数だけ点灯させる。</summary>
        private void LightStars(Image[] stars, int winCount, int visibleCount)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                bool isVisible = i < visibleCount;
                stars[i].gameObject.SetActive(isVisible);

                if (isVisible)
                {
                    stars[i].color = i < winCount ? _winStarOnColor : _winStarOffColor;
                }
            }
        }

        /// <summary>
        /// Prefabの星を複製して <paramref name="starCount"/> 個にし、全部が今の欄の幅に収まるように、星と間隔を同じ割合で縮める。
        /// </summary>
        private Image[] CreateExtendedStars(int starCount)
        {
            RectTransform row = (RectTransform)_winStars[0].transform.parent;
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();

            Image[] stars = new Image[starCount];
            for (int i = 0; i < starCount; i++)
            {
                stars[i] = i < _winStars.Length ? _winStars[i] : Instantiate(_winStars[0], row);
            }

            Vector2 originalSize = _winStars[0].rectTransform.sizeDelta;
            float originalWidth = starCount * originalSize.x + (starCount - 1) * layout.spacing;
            float scale = Mathf.Min(1f, row.rect.width / originalWidth);

            foreach (Image star in stars)
            {
                star.rectTransform.sizeDelta = originalSize * scale;
            }

            layout.spacing *= scale;
            return stars;
        }

        /// <summary>
        /// 星を並べるには閾値が大きすぎるとき: 星を1つだけ出し(1勝でもしていれば点灯)、その右に「12 / 20」を出す。
        /// 数字は「N勝」の文字を複製して作る(フォントと色をそろえるため)。
        /// </summary>
        private void ShowWinProgress(int winCount, int winThreshold)
        {
            LightStars(_winStars, winCount, 1);

            if (_winProgressLabel == null)
            {
                _winProgressLabel = Instantiate(_winCountLabel, _winStars[0].transform.parent);
                _winProgressLabel.name = WinProgressLabelName;
                _winProgressLabel.horizontalAlignment = HorizontalAlignmentOptions.Left;
                _winProgressLabel.rectTransform.sizeDelta =
                    new Vector2(WinProgressLabelWidth, _winProgressLabel.rectTransform.sizeDelta.y);
                _winProgressLabel.gameObject.SetActive(true);
            }

            _winProgressLabel.text = string.Format(WinProgressFormat, winCount, winThreshold);
        }

        /// <summary>
        /// スコア型の結果なら、右端の「N勝」をスコアの文字に入れ替える(数え上げの前なので、最初は0を出す)。
        /// 順位型の結果なら、スコアの文字を隠し、「N勝」を出す。
        /// </summary>
        private void ApplyScore(int rank, int playerIndex, GameResult result)
        {
            _scoreTween?.Kill();

            _score = StartScore;
            _hasScore = result != null && result.TryGetScore(playerIndex, out _score);

            _winCountLabel.gameObject.SetActive(!_hasScore);
            _scoreLabel.gameObject.SetActive(_hasScore);
            if (!_hasScore) return;

            _scoreUnit = result.ScoreUnit;
            _isWholeScore = Mathf.Approximately(_score, Mathf.Round(_score));
            _scoreLabel.color = rank == FirstRank ? _firstScoreColor : _scoreColor;
            ShowScore(StartScore);
        }

        /// <summary>
        /// スコアの文字を更新する。整数のスコアは小数点なし(「37回」)、小数を含むスコアは小数第2位まで(「3.52秒」)。
        /// 数え上げの途中でも形が変わらないよう、最終のスコアが整数かどうかで決める。
        /// </summary>
        private void ShowScore(float value)
        {
            string number = _isWholeScore
                ? Mathf.RoundToInt(value).ToString(WholeScoreNumberFormat, CultureInfo.InvariantCulture)
                : value.ToString(DecimalScoreNumberFormat, CultureInfo.InvariantCulture);

            _scoreLabel.text = string.Format(ScoreFormat, number, _scoreUnit);
        }
    }
}
