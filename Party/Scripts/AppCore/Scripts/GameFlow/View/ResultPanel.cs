using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;

namespace Party.AppCore
{
    /// <summary>
    /// ミニゲーム1回分の結果画面。着順を順位ボード(<see cref="RankBoard"/>)で上から1位・2位…の順に並べて見せ、
    /// 一定時間(既定8秒)が過ぎたら、ボタンを待たずに自動で次(次のOverview、またはセッション終了ならFinalResult)へ進む。
    /// 「準備OK」のような確認は無い。ボードの横に立つキャラクターは、右ボタンでジャンプして遊べるだけで、進行には関わらない。
    /// 右上には、次へ進むまでの残り秒数を「次のゲームまで 8秒」のように出す(セッション終了時は「最終結果まで」)。
    /// 文字の後ろには板があり、その上の色付きのゲージが、残り時間に合わせて右から減っていく(背景に文字が埋もれないための板でもある)。
    /// 秒数とゲージの動きは、FinalResultと共通の <see cref="AutoProceedCountdown"/> が行う。
    /// 順位ボードの割り当ては Awake で行う(<see cref="RankBoard.Bind"/> を、<see cref="PlayerAvatar"/> の Start より前に済ませるため)。
    /// 時間は <c>Time.timeScale</c> に従うので、コントローラー切断による一時停止中は進まない(表示の秒数も止まる)。
    /// 効果音の欄はここにまとめ、順位ボードには登場のときに渡す(ボードは下位から順に出るので、音も下位から順に鳴り、最後に1位の音が鳴る)。
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int FirstRank = 1;
        private const float DefaultAutoProceedSeconds = 8f;
        private const float DefaultEntranceStartDelay = 0.3f;
        private const float DefaultEntranceInterval = 0.25f;
        private const string NextGameCaption = "次のゲームまで";
        private const string FinalResultCaption = "最終結果まで";

        [SerializeField, Tooltip("順位ボード。要素0が1位の行、要素1が2位の行…。参加人数より多い分は非表示にする。")]
        private RankBoard[] _rankBoards;
        [SerializeField, Tooltip("右上のカウントダウン表示。「次のゲームまで 8秒」のように、次へ進むまでの残り秒数を出す。")]
        private TextMeshProUGUI _countdownLabel;
        [SerializeField, Tooltip("カウントダウンの後ろのゲージ。Image Type を Filled(Horizontal・Origin Left)にしておくと、残り時間の割合だけ左側に残り、右から減っていく。")]
        private Image _countdownGauge;
        [SerializeField, Min(0f), Tooltip("この秒数が過ぎたら、自動で次へ進む。")]
        private float _autoProceedSeconds = DefaultAutoProceedSeconds;
        [SerializeField, Min(0f), Tooltip("最初のボードが登場するまでの待ち時間(秒)。")]
        private float _entranceStartDelay = DefaultEntranceStartDelay;
        [SerializeField, Min(0f), Tooltip("ボードが順に登場する間隔(秒)。下位から先に登場し、最後に1位が出る。")]
        private float _entranceInterval = DefaultEntranceInterval;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("順位ボードが1枚ずつ膨らんで出る瞬間に鳴らす音(ボードごと。下位から順に鳴る)。1位用の音が入っていれば、1位のボードはそちらを鳴らす。")]
        private AudioClip _boardAppearSe;
        [SerializeField, Tooltip("1位のボードが膨らんで出る瞬間に鳴らす音(最後に鳴る)。同着の1位が複数いれば、その全員のボードで鳴る。空なら、ほかの順位と同じ音を鳴らす。")]
        private AudioClip _firstBoardAppearSe;
        [SerializeField, Tooltip("スコアの数え上げ(0から最終の値まで)が終わった瞬間に鳴らす音(ボードごと)。スコア型の結果のときだけ鳴る(順位型の結果には数え上げが無い)。")]
        private AudioClip _scoreCountedSe;

        private int _shownBoardCount;
        private bool _isReady;
        private string _countdownCaption;
        private AutoProceedCountdown _countdown;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.LastResult == null || PlayerAgentRepository.Instance == null)
            {
                Debug.LogError("[ResultPanel] GameSession/LastResult/PlayerAgentRepository が未初期化です。Lobbyから開始してください。");
                return;
            }

            _countdown = new AutoProceedCountdown(_countdownLabel, _countdownGauge, gameObject);
            _countdownCaption = session.IsSessionFinished() ? FinalResultCaption : NextGameCaption;

            ShowRanking(session);
            _isReady = true;
        }

        private void Start()
        {
            if (!_isReady) return;

            PlayEntrances();
            _countdown.Begin(_countdownCaption, _autoProceedSeconds, ProceedFromResult);
        }

        private void Update()
        {
            _countdown?.Tick(Time.deltaTime);
        }

        /// <summary>着順の並びどおりに、ボードへプレイヤーを割り当てる。余ったボードは隠す。</summary>
        private void ShowRanking(GameSession session)
        {
            int boardIndex = 0;
            int rank = FirstRank;

            foreach (IReadOnlyList<int> tier in session.LastResult.Tiers)
            {
                foreach (int playerIndex in tier)
                {
                    // 範囲外のプレイヤー番号は、GameSession が契約違反として報告済みなので、黙って飛ばす。
                    if (playerIndex < 0 || playerIndex >= session.PlayerCount) continue;
                    if (boardIndex >= _rankBoards.Length) continue;

                    RankBoard board = _rankBoards[boardIndex];
                    board.gameObject.SetActive(true);
                    board.Bind(rank, playerIndex, session.GetWinCount(playerIndex), session.WinThreshold, session.LastResult);
                    boardIndex++;
                }

                rank += tier.Count;
            }

            for (int i = boardIndex; i < _rankBoards.Length; i++)
            {
                _rankBoards[i].gameObject.SetActive(false);
            }

            _shownBoardCount = boardIndex;
        }

        /// <summary>ボードを下位から順に登場させる(最後に1位が出る)。1位のボードには、1位用の登場音を渡す(空なら、ほかと同じ音)。</summary>
        private void PlayEntrances()
        {
            AudioClip firstAppearSe = _firstBoardAppearSe != null ? _firstBoardAppearSe : _boardAppearSe;

            for (int i = 0; i < _shownBoardCount; i++)
            {
                RankBoard board = _rankBoards[i];
                int appearOrder = _shownBoardCount - 1 - i;
                AudioClip appearSe = board.Rank == FirstRank ? firstAppearSe : _boardAppearSe;

                board.PlayEntrance(_entranceStartDelay + appearOrder * _entranceInterval, appearSe, _scoreCountedSe);
            }
        }

        private void ProceedFromResult()
        {
            GameSession.Instance.ProceedFromResultAsync().Forget();
        }
    }
}
