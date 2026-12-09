using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;
using DG.Tweening;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// セッション全体の最終結果画面。全員の勝利数を、表彰台(順位ごとの段)に並べて見せる。優勝者は、大きなキャラクター・王冠・ジャンプ・紙吹雪で華やかに祝う。
    /// 一定時間(既定20秒)が過ぎたら、ボタンを待たずに自動でタイトルへ戻る。右上に、戻るまでの残り秒数とゲージを出す。
    /// 同率のプレイヤーは同じ段に並ぶ(順位は「1位・1位・3位」のように振る)。優勝が同率なら、複数人が同じ最上段に並び、全員が祝われる。
    /// 登場は、下位の段から順に競り上がり、最後に優勝者の段が出て、見出し・光の筋・紙吹雪が一斉に現れる。
    /// 効果音は、段が競り上がり始める瞬間(段ごと。優勝者の段は別の音にできる)と、見出しが出る瞬間の2か所で鳴らす。
    /// プレイヤーがポンと出る瞬間には鳴らさない(段の音の0.3秒後で、音が詰まりすぎるため)。
    /// 人数と同率の組み合わせで形が変わるため、表彰台はコードで組み立てる(<see cref="PodiumStep"/> / <see cref="PodiumSlot"/>)。
    /// 組み立ては Awake で行う(<see cref="PlayerAvatar"/> の Start より前にプレイヤー番号を確定させるため)。
    /// 時間は <c>Time.timeScale</c> に従うので、コントローラー切断による一時停止中は進まない。
    /// </summary>
    public sealed class FinalResultPanel : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>同じ順位(同じ勝利数)のプレイヤーのまとまり。表彰台の段1つに対応する。</summary>
        private sealed class RankGroup
        {
            private readonly int _rank;
            private readonly int _wins;
            private readonly List<int> _players = new List<int>();

            public RankGroup(int rank, int wins)
            {
                _rank = rank;
                _wins = wins;
            }

            public int Rank => _rank;
            public int Wins => _wins;
            public List<int> Players => _players;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int FirstRank = 1;
        private const int SecondRank = 2;
        private const int ThirdRank = 3;
        private const int WinnerGroupIndex = 0;
        private const int SecondGroupIndex = 1;
        private const int ThirdGroupIndex = 2;
        private const int NoWins = 0;
        private const float Half = 0.5f;
        private const float DefaultSlotWidth = 400f;
        private const float DefaultWinnerAvatarScale = 1.3f;
        private const float DefaultEntranceStartDelay = 0.6f;
        private const float DefaultStepInterval = 0.7f;
        private const float DefaultWinnerExtraDelay = 0.6f;
        private const float DefaultReturnSeconds = 20f;
        private const float SlotEntranceLagRatio = 0.5f;
        private const float TitlePopDuration = 0.5f;
        private const float SunburstRevealDuration = 1.2f;
        private const string WinnerTitle = "ゆうしょう!";
        private const string TieTitle = "どうりつ ゆうしょう!";
        private const string NoWinnerTitle = "勝者なし";
        private const string CountdownCaption = "タイトルまで";

        [Header("参照")]
        [SerializeField, Tooltip("見出し(「ゆうしょう!」など)。最初は小さく畳まれていて、優勝者が出た瞬間にポンと現れる。")]
        private TextMeshProUGUI _titleLabel;
        [SerializeField, Tooltip("表彰台の段を並べる親。画面の下端の中央に置く(アンカーを下中央にする)。この親の高さが、床の高さになる。")]
        private RectTransform _podiumRoot;
        [SerializeField, Tooltip("光の筋と紙吹雪をコードで作る親。画面いっぱいに広げ、表彰台より後ろ(兄弟の先頭)に置く。")]
        private RectTransform _effectsRoot;
        [SerializeField, Tooltip("右上のカウントダウンの文字。「タイトルまで 20秒」のように出る。")]
        private TextMeshProUGUI _countdownLabel;
        [SerializeField, Tooltip("右上のカウントダウンのゲージ。Image Type を Filled(Horizontal・Origin Left)にする。")]
        private Image _countdownGauge;

        [Header("見た目")]
        [SerializeField] private PodiumStyle _style;
        [SerializeField] private Color _firstRankColor = new Color32(0xF7, 0xB5, 0x00, 0xFF);
        [SerializeField] private Color _secondRankColor = new Color32(0xC9, 0xD1, 0xDC, 0xFF);
        [SerializeField] private Color _thirdRankColor = new Color32(0xD9, 0x8A, 0x55, 0xFF);
        [SerializeField] private Color _otherRankColor = new Color32(0xEA, 0xDF, 0xC2, 0xFF);
        [SerializeField, Tooltip("優勝の背景に広がる光の筋の色。")]
        private Color _sunburstColor = new Color32(0x2B, 0x22, 0x60, 0xFF);
        [SerializeField, Tooltip("光の筋の中心の位置(画面の中心からの距離)。優勝者の段の後ろあたりに置く。")]
        private Vector2 _sunburstPosition = new Vector2(0f, -60f);

        [Header("表彰台")]
        [SerializeField, Min(1f), Tooltip("プレイヤー1人ぶんの幅。同率なら、人数ぶん段が広がる。")]
        private float _slotWidth = DefaultSlotWidth;
        [SerializeField, Tooltip("段の高さ(床から上辺まで)。要素0が最上位の段、要素1が次の順位の段…。段の数より少ないときは、最後の値を使う。")]
        private float[] _stepHeights = CreateDefaultStepHeights();
        [SerializeField, Min(1f), Tooltip("優勝者のキャラクターの大きさの倍率。")]
        private float _winnerAvatarScale = DefaultWinnerAvatarScale;

        [Header("登場演出")]
        [SerializeField, Min(0f), Tooltip("最初の段が競り上がり始めるまでの待ち時間(秒)。")]
        private float _entranceStartDelay = DefaultEntranceStartDelay;
        [SerializeField, Min(0f), Tooltip("段が順に競り上がる間隔(秒)。下位の段から先に出て、最後に優勝者の段が出る。")]
        private float _stepInterval = DefaultStepInterval;
        [SerializeField, Min(0f), Tooltip("優勝者の段だけ、直前に溜める時間(秒)。")]
        private float _winnerExtraDelay = DefaultWinnerExtraDelay;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("表彰台の段が、床の下から競り上がり始める瞬間に鳴らす音(段ごと。下位の段から順に鳴る)。優勝者の段の音が入っていれば、優勝者の段だけはそちらを鳴らす。")]
        private AudioClip _stepRiseSe;
        [SerializeField, Tooltip("優勝者の段が、溜めのあとに競り上がり始める瞬間に鳴らす音。空なら、ほかの段と同じ音を鳴らす。優勝者がいない(全員0勝)ときは、ほかの段と同じ音になる。")]
        private AudioClip _winnerStepSe;
        [SerializeField, Tooltip("見出し(「ゆうしょう!」)がポンと出る瞬間に鳴らす音。優勝者の段が上がり切った瞬間で、光の筋・紙吹雪・優勝者のジャンプも同時に始まる。優勝者がいない(全員0勝で「勝者なし」)ときは鳴らさない。")]
        private AudioClip _titleSe;

        [Header("タイトルへ戻る")]
        [SerializeField, Min(0f), Tooltip("この秒数が過ぎたら、自動でタイトルへ戻る。")]
        private float _returnSeconds = DefaultReturnSeconds;

        private PodiumStep[] _steps;
        private List<PodiumSlot>[] _slots;
        private SunburstGraphic _sunburst;
        private ConfettiRain _confetti;
        private readonly List<Color> _confettiColors = new List<Color>();
        private AutoProceedCountdown _countdown;
        private bool _hasWinner;
        private bool _isReady;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            GameSession session = GameSession.Instance;
            if (session == null || PlayerAgentRepository.Instance == null)
            {
                Debug.LogError("[FinalResultPanel] GameSession/PlayerAgentRepository が未初期化です。Lobbyから開始してください。");
                return;
            }

            if (!_style.Validate(this)) return;

            _countdown = new AutoProceedCountdown(_countdownLabel, _countdownGauge, gameObject);
            _titleLabel.rectTransform.localScale = Vector3.zero;

            BuildPodium(session);
            BuildEffects();
            _isReady = true;
        }

        private void Start()
        {
            if (!_isReady) return;

            PlayEntrances();
            _countdown.Begin(CountdownCaption, _returnSeconds, ReturnToTitle);
        }

        private void Update()
        {
            _countdown?.Tick(Time.deltaTime);
        }

        /// <summary>勝利数の多い順に、同率をまとめて、段とプレイヤーを並べる。</summary>
        private void BuildPodium(GameSession session)
        {
            List<RankGroup> groups = BuildRankGroups(session);
            _steps = new PodiumStep[groups.Count];
            _slots = new List<PodiumSlot>[groups.Count];

            float totalWidth = 0f;
            foreach (RankGroup group in groups)
            {
                totalWidth += group.Players.Count * _slotWidth;
            }

            _hasWinner = groups[WinnerGroupIndex].Wins > NoWins;
            _titleLabel.text = BuildTitle(groups[WinnerGroupIndex]);

            float left = -totalWidth * Half;
            foreach (int groupIndex in BuildDisplayOrder(groups.Count))
            {
                RankGroup group = groups[groupIndex];
                float width = group.Players.Count * _slotWidth;
                float height = _stepHeights[Mathf.Min(groupIndex, _stepHeights.Length - 1)];

                PodiumStep step = PodiumStep.Create(_podiumRoot, _style, group.Rank, new Vector2(width, height), GetRankColor(group.Rank));
                ((RectTransform)step.transform).anchoredPosition = new Vector2(left + width * Half, 0f);
                left += width;

                bool isWinnerGroup = _hasWinner && groupIndex == WinnerGroupIndex;
                List<PodiumSlot> slots = new List<PodiumSlot>(group.Players.Count);

                for (int i = 0; i < group.Players.Count; i++)
                {
                    PodiumSlot slot = PodiumSlot.Create(step.SlotRoot, _style, _slotWidth, _winnerAvatarScale);
                    float offsetX = (i - (group.Players.Count - 1) * Half) * _slotWidth;
                    ((RectTransform)slot.transform).anchoredPosition = new Vector2(offsetX, 0f);

                    slot.Bind(group.Players[i], group.Wins, session.WinThreshold, isWinnerGroup);
                    slots.Add(slot);
                }

                _steps[groupIndex] = step;
                _slots[groupIndex] = slots;
            }
        }

        /// <summary>プレイヤーを勝利数の多い順に並べ、同じ勝利数をひとまとまりにする。順位は「1位・1位・3位」のように振る。</summary>
        private static List<RankGroup> BuildRankGroups(GameSession session)
        {
            List<int> order = new List<int>(session.PlayerCount);
            for (int playerIndex = 0; playerIndex < session.PlayerCount; playerIndex++)
            {
                order.Add(playerIndex);
            }

            order.Sort((a, b) =>
            {
                int winDifference = session.GetWinCount(b).CompareTo(session.GetWinCount(a));
                return winDifference != 0 ? winDifference : a.CompareTo(b);
            });

            List<RankGroup> groups = new List<RankGroup>();
            for (int position = 0; position < order.Count; position++)
            {
                int wins = session.GetWinCount(order[position]);
                if (groups.Count == 0 || groups[groups.Count - 1].Wins != wins)
                {
                    groups.Add(new RankGroup(position + FirstRank, wins));
                }

                groups[groups.Count - 1].Players.Add(order[position]);
            }

            return groups;
        }

        /// <summary>
        /// 段を左から並べる順(グループの番号)を返す。表彰台らしく、真ん中が最上位、その左が2番目、右が3番目以降になる。
        /// </summary>
        private static List<int> BuildDisplayOrder(int groupCount)
        {
            List<int> order = new List<int>(groupCount) { WinnerGroupIndex };
            if (groupCount > SecondGroupIndex) order.Insert(0, SecondGroupIndex);

            for (int groupIndex = ThirdGroupIndex; groupIndex < groupCount; groupIndex++)
            {
                order.Add(groupIndex);
            }

            return order;
        }

        private static string BuildTitle(RankGroup winnerGroup)
        {
            if (winnerGroup.Wins <= NoWins) return NoWinnerTitle;
            return winnerGroup.Players.Count > 1 ? TieTitle : WinnerTitle;
        }

        private Color GetRankColor(int rank)
        {
            return rank switch
            {
                FirstRank => _firstRankColor,
                SecondRank => _secondRankColor,
                ThirdRank => _thirdRankColor,
                _ => _otherRankColor,
            };
        }

        /// <summary>光の筋と紙吹雪の置き場を作る(どちらも、優勝者が出るまでは何も見えない)。</summary>
        private void BuildEffects()
        {
            _sunburst = SunburstGraphic.Create(_effectsRoot, _sunburstColor, _sunburstPosition);
            _confetti = ConfettiRain.Create(_effectsRoot);

            for (int i = 0; i < _style.Palette.Count; i++)
            {
                _confettiColors.Add(_style.Palette.GetColor(i));
            }

            _confettiColors.Add(Color.white);
        }

        /// <summary>
        /// 下位の段から順に競り上がらせ、最後に優勝者の段が出た瞬間に、優勝の演出(<see cref="RevealWinners"/>)を始める。
        /// 段の効果音は、段に渡して、競り上がり始める瞬間に鳴らしてもらう(優勝者の段には、優勝者の段の音を渡す)。
        /// </summary>
        private void PlayEntrances()
        {
            int groupCount = _steps.Length;
            float winnerRevealTime = 0f;
            AudioClip winnerStepSe = _winnerStepSe != null ? _winnerStepSe : _stepRiseSe;

            for (int groupIndex = groupCount - 1; groupIndex >= 0; groupIndex--)
            {
                int appearOrder = groupCount - 1 - groupIndex;
                float delay = _entranceStartDelay + appearOrder * _stepInterval;
                if (groupIndex == WinnerGroupIndex) delay += _winnerExtraDelay;

                bool isWinnerStep = _hasWinner && groupIndex == WinnerGroupIndex;
                float riseDuration = _steps[groupIndex].PlayEntrance(delay, isWinnerStep ? winnerStepSe : _stepRiseSe);
                foreach (PodiumSlot slot in _slots[groupIndex])
                {
                    slot.PlayEntrance(delay + riseDuration * SlotEntranceLagRatio);
                }

                if (groupIndex == WinnerGroupIndex) winnerRevealTime = delay + riseDuration;
            }

            DOVirtual.DelayedCall(winnerRevealTime, RevealWinners).SetLink(gameObject);
        }

        /// <summary>見出しをポンと出し、優勝者がいれば、見出しの音・光の筋・紙吹雪・ジャンプで祝う。</summary>
        private void RevealWinners()
        {
            _titleLabel.rectTransform
                .DOScale(Vector3.one, TitlePopDuration)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);

            if (!_hasWinner) return;

            // 見出しの動きは、この瞬間に始まる(待ち時間なし)ので、ここで鳴らせば絵と同時になる。
            if (_titleSe != null) SEManager.Instance.Play(_titleSe);

            _sunburst.Reveal(SunburstRevealDuration);
            _confetti.Play(_confettiColors);

            foreach (PodiumSlot slot in _slots[WinnerGroupIndex])
            {
                slot.StartCelebration();
            }
        }

        private void ReturnToTitle()
        {
            GameSession.Instance.ReturnToTitleAsync().Forget();
        }

        /// <summary>段の高さの初期値(要素0が最上位)。</summary>
        private static float[] CreateDefaultStepHeights()
        {
            return new float[] { 380f, 320f, 270f, 230f };
        }
    }
}
