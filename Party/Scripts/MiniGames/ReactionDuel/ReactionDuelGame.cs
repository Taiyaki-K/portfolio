using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using KanKikuchi.AudioManager;
using TMPro;

using Party.AppCore;

using Random = UnityEngine.Random;

namespace Party.ReactionDuel
{
    /// <summary>
    /// 早押し対決。2人ずつ対戦し、合図の「!」が出たら先に右ボタン(<see cref="PlayerAgent.ButtonRight"/>)を押した方が1本取る。
    /// 遅かった方も、1本の結果を見せている間に押せば、反応時間が出る。
    /// 合図より前に押すとフライングで、相手に1本入る(合図までの間は、1本ごとにランダム)。先に <c>_pointsToWin</c> 本取った方が試合の勝ち。
    /// 人数ごとの組み方は、4人なら準決勝2試合(組み合わせはランダム)→ 3位決定戦 → 決勝。
    /// 3人なら総当たり3試合で、全員が1勝1敗なら3人同時の決定戦(押した順に順位)。2人なら1試合だけ。どの人数でも、全員が2試合ずつ遊べる(2人は1試合)。
    /// 全試合のあと、優勝者を見せてから、順位(<see cref="GameResult.FromRanking"/>)で <see cref="MiniGameBase.FinishGame"/> を呼ぶ。
    /// 制限時間の機能(Use Time Limit)は使わない(ゲームが自分で終わる)。画面は <see cref="ReactionDuelBoard"/> が実行時に組み立てる。
    /// </summary>
    public sealed class ReactionDuelGame : MiniGameBase
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>1本ぶんの押下の記録。同じフレームに押した人を1つの組にまとめ(同じ組 = 同時)、押した順に並べる。</summary>
        private sealed class BoutRecord
        {
            private readonly List<List<int>> _pressGroups = new();
            private bool _isFlying;
            private double _signalTime;

            /// <summary>合図より前に押した人がいたか。true なら、<see cref="PressGroups"/> の先頭(1組だけ)がフライングした人。</summary>
            public bool IsFlying => _isFlying;

            /// <summary>押したフレームの早い順に、そのフレームに押した人の組。誰も押さなければ空。</summary>
            public IReadOnlyList<List<int>> PressGroups => _pressGroups;

            /// <summary>合図の「!」を出した時刻(<see cref="Time.timeAsDouble"/>)。フライングで合図が出なかった1本では使わない。</summary>
            public double SignalTime => _signalTime;

            public void MarkSignal(double signalTime)
            {
                _signalTime = signalTime;
            }

            public void AddFlying(List<int> fliers)
            {
                _isFlying = true;
                _pressGroups.Add(fliers);
            }

            public void AddPressGroup(List<int> pressGroup)
            {
                _pressGroups.Add(pressGroup);
            }
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int SemiFinalCount = 2;
        // 1試合に出る人数。
        private const int PlayersPerMatch = 2;
        // 「第1試合」「1位」のように、人に見せる番号は1から数える。
        private const int FirstDisplayNumber = 1;
        private const int TopRankIndex = 0;
        // やり直しの1本など、1本取った人がいないことを表す。
        private const int NoPlayer = -1;
        private const int MinPointsToWin = 1;
        private const float DefaultMinSignalDelaySeconds = 1.5f;
        private const float DefaultMaxSignalDelaySeconds = 7f;
        private const float DefaultNoPressRedoSeconds = 3f;
        private const int DefaultPointsToWin = 2;
        private const float DefaultIntroSeconds = 2f;
        private const float DefaultBoutResultSeconds = 1.5f;
        private const float DefaultMatchWinnerSeconds = 1.5f;
        private const float DefaultChampionSeconds = 2.5f;

        // 見出しと中央の言葉。{0} には番号か、プレイヤー名(色つき)が入る。
        private const string SemiFinalTitleFormat = "準決勝 第{0}試合";
        private const string ThirdPlaceTitle = "3位決定戦";
        private const string FinalTitle = "決勝";
        private const string LeagueTitleFormat = "総当たり 第{0}試合";
        private const string TiebreakTitle = "決定戦";
        private const string ResultTitle = "結果";
        private const string VersusSeparator = " vs ";
        private const string PointsToWinFormat = "{0}本先取で勝ち";
        private const string TiebreakIntroText = "全員1勝1敗!";
        private const string PointFormat = "{0} の1本!";
        private const string FlyingText = "フライング!";
        private const string FlyingPointFormat = "{0} に1本";
        private const string AllFlyingText = "全員フライング!";
        private const string TimeUpText = "時間切れ";
        private const string SimultaneousText = "同時!";
        private const string RedoText = "やり直し";
        private const string DecidedText = "決着!";
        private const string OneMoreText = "もう1本!";
        private const string OneMoreFormat = "{0} でもう1本";
        private const string MatchWinnerFormat = "{0} の勝ち!";
        private const string ChampionFormat = "{0} の優勝!";

        // 3人の総当たりの組み合わせ(プレイヤー番号の組)。試合の順番は、毎回ランダムに並べ替える。
        private static readonly int[][] LeaguePairings = { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 0, 2 } };

        [Header("1本の流れ")]
        [SerializeField, Tooltip("READY… から合図の「!」までの間の最短(秒)。1本ごとに、最短と最長のあいだでランダムに決める。")]
        private float _minSignalDelaySeconds = DefaultMinSignalDelaySeconds;
        [SerializeField, Tooltip("READY… から合図の「!」までの間の最長(秒)。")]
        private float _maxSignalDelaySeconds = DefaultMaxSignalDelaySeconds;
        [SerializeField, Tooltip("合図からこの秒数たっても誰も押さなければ、やり直す(3人の決定戦では、押していない人を待つのもここまで)。")]
        private float _noPressRedoSeconds = DefaultNoPressRedoSeconds;

        [Header("試合")]
        [SerializeField, Min(MinPointsToWin), Tooltip("先にこの本数を取った方が、試合の勝ち。")]
        private int _pointsToWin = DefaultPointsToWin;

        [Header("見せる秒数")]
        [SerializeField, Tooltip("試合の前に、組み合わせの紹介(「準決勝 第1試合」「P2 vs P4」)を見せる秒数。")]
        private float _introSeconds = DefaultIntroSeconds;
        [SerializeField, Tooltip("1本の結果(「P2 の1本!」「フライング!」など)を見せる秒数。")]
        private float _boutResultSeconds = DefaultBoutResultSeconds;
        [SerializeField, Tooltip("試合の勝者(「P2 の勝ち!」)を見せる秒数。")]
        private float _matchWinnerSeconds = DefaultMatchWinnerSeconds;
        [SerializeField, Tooltip("全試合のあと、優勝者を見せてから FINISH! までの秒数。")]
        private float _championSeconds = DefaultChampionSeconds;

        [Header("見た目")]
        [SerializeField, Tooltip("列・観戦中の札を塗るプレイヤーカラー。未設定なら白になる。")]
        private PlayerColorPalette _palette;
        [SerializeField, Tooltip("文字のフォント。未設定なら TextMesh Pro の既定のフォントを使う。")]
        private TMP_FontAsset _font;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("合図の「!」が出たとき。")]
        private AudioClip _signalSe;
        [SerializeField, Tooltip("合図のあとに押したとき(1本取ったとき)。決定戦では、押すたびに鳴る。")]
        private AudioClip _pointSe;
        [SerializeField, Tooltip("合図より前に押して、フライングになったとき。")]
        private AudioClip _flyingSe;
        [SerializeField, Tooltip("試合の勝者が決まったとき。最後に優勝者を見せるときにも鳴る。")]
        private AudioClip _matchWinnerSe;

        private ReactionDuelBoard _board;
        private PlayerAgent[] _agents;
        private int _playerCount;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>参加人数分の列を持つ画面を組み立てる。試合はカウントダウンのあとに始める。</summary>
        protected override void OnSceneReady()
        {
            if (HasTimeLimit)
            {
                Debug.LogWarning(
                    "[ReactionDuelGame] Use Time Limit がONです。このゲームは自分で終わるので、ReactionDuelGame の Inspector でOFFにしてください。", this);
            }

            if (_palette == null)
            {
                Debug.LogWarning("[ReactionDuelGame] Palette が未設定です。列と観戦中の札が白になります。", this);
            }

            _playerCount = GameSession.Instance.PlayerCount;
            _agents = new PlayerAgent[_playerCount];
            for (int i = 0; i < _playerCount; i++)
            {
                _agents[i] = PlayerAgentRepository.Instance.PlayerAgents[i];
            }

            _board = new ReactionDuelBoard(transform, _playerCount, _palette, _font);
        }

        /// <summary>STARTの瞬間。人数に合わせた組み方で、全試合を順に始める。</summary>
        protected override void OnCountdownFinished()
        {
            RunAllMatchesAsync().Forget();
        }

        /// <summary>人数に合わせて全試合を行い、優勝者を見せてから、順位で決着させる。</summary>
        private async UniTaskVoid RunAllMatchesAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            int[] ranking;
            if (_playerCount == FourPlayers)
            {
                ranking = await PlayFourPlayerTournamentAsync(token);
            }
            else if (_playerCount == ThreePlayers)
            {
                ranking = await PlayThreePlayerLeagueAsync(token);
            }
            else
            {
                ranking = await PlayTwoPlayerMatchAsync(token);
            }

            await ShowChampionAsync(ranking, token);
            FinishGame(GameResult.FromRanking(ranking));
        }

        /// <summary>2人のとき。1試合だけ行い、勝った方が1位。</summary>
        private async UniTask<int[]> PlayTwoPlayerMatchAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            int[] players = CreatePlayerIndices();
            int firstPlayer = players[0];
            int secondPlayer = players[1];

            int champion = await PlayMatchAsync(FinalTitle, firstPlayer, secondPlayer, announcesWinner: false, token);
            return new[] { champion, GetOpponent(firstPlayer, secondPlayer, champion) };
        }

        /// <summary>
        /// 4人のとき。組み合わせをランダムに決めて準決勝を2試合行い、準決勝で負けた2人の3位決定戦、勝った2人の決勝の順に行う。
        /// 順位は、決勝の勝者 → 決勝の敗者 → 3位決定戦の勝者 → 3位決定戦の敗者。
        /// </summary>
        private async UniTask<int[]> PlayFourPlayerTournamentAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            int[] seeds = CreatePlayerIndices();
            Shuffle(seeds);

            int[] semiFinalWinners = new int[SemiFinalCount];
            int[] semiFinalLosers = new int[SemiFinalCount];
            for (int i = 0; i < SemiFinalCount; i++)
            {
                int firstPlayer = seeds[i * PlayersPerMatch];
                int secondPlayer = seeds[i * PlayersPerMatch + 1];
                string title = Format(SemiFinalTitleFormat, i + FirstDisplayNumber);

                semiFinalWinners[i] = await PlayMatchAsync(title, firstPlayer, secondPlayer, announcesWinner: true, token);
                semiFinalLosers[i] = GetOpponent(firstPlayer, secondPlayer, semiFinalWinners[i]);
            }

            int thirdPlace = await PlayMatchAsync(ThirdPlaceTitle, semiFinalLosers[0], semiFinalLosers[1], announcesWinner: true, token);
            int fourthPlace = GetOpponent(semiFinalLosers[0], semiFinalLosers[1], thirdPlace);

            int champion = await PlayMatchAsync(FinalTitle, semiFinalWinners[0], semiFinalWinners[1], announcesWinner: false, token);
            int runnerUp = GetOpponent(semiFinalWinners[0], semiFinalWinners[1], champion);

            return new[] { champion, runnerUp, thirdPlace, fourthPlace };
        }

        /// <summary>
        /// 3人のとき。総当たりで3試合(順番はランダム)を行い、勝ち数の多い順に順位を付ける。
        /// 全員が1勝1敗になったら、3人同時の決定戦(<see cref="PlayTiebreakAsync"/>)で決める。
        /// </summary>
        private async UniTask<int[]> PlayThreePlayerLeagueAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            int[] matchOrder = new int[LeaguePairings.Length];
            for (int i = 0; i < matchOrder.Length; i++)
            {
                matchOrder[i] = i;
            }

            Shuffle(matchOrder);

            int[] wins = new int[_playerCount];
            for (int i = 0; i < matchOrder.Length; i++)
            {
                int[] pairing = LeaguePairings[matchOrder[i]];
                string title = Format(LeagueTitleFormat, i + FirstDisplayNumber);

                int winner = await PlayMatchAsync(title, pairing[0], pairing[1], announcesWinner: true, token);
                wins[winner]++;
            }

            if (AreAllEqual(wins)) return await PlayTiebreakAsync(token);

            // 3試合の勝ち数は 2・1・0 に分かれるので、同じ勝ち数の人はいない。
            int[] ranking = CreatePlayerIndices();
            Array.Sort(ranking, (left, right) => wins[right].CompareTo(wins[left]));
            return ranking;
        }

        /// <summary>
        /// 2人の試合を1つ行い、勝った人のプレイヤー番号を返す。先に <c>_pointsToWin</c> 本取った方の勝ち。
        /// 始めに見出しと組み合わせを見せ、そのあと1本ずつ結果を見せる。同時・時間切れ・両者フライングは、本数を変えずにやり直す。
        /// </summary>
        /// <param name="title">見出し(「準決勝 第1試合」など)。</param>
        /// <param name="firstPlayer">左に並べる人。</param>
        /// <param name="secondPlayer">右に並べる人。</param>
        /// <param name="announcesWinner">決着後に「P2 の勝ち!」を見せるか。優勝者がそのまま決まる試合では見せず、優勝者の表示に任せる。</param>
        private async UniTask<int> PlayMatchAsync(
            string title, int firstPlayer, int secondPlayer, bool announcesWinner, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            int[] contestants = { firstPlayer, secondPlayer };
            int[] points = new int[_playerCount];

            _board.ShowMatch(title, contestants);
            for (int i = 0; i < contestants.Length; i++)
            {
                _board.GetColumn(contestants[i]).ShowPoints(points[contestants[i]], _pointsToWin);
            }

            _board.Signal.ShowMessage(FormatVersus(contestants), Format(PointsToWinFormat, _pointsToWin));
            await UniTask.Delay(ToTimeSpan(_introSeconds), cancellationToken: token);

            int winner = NoPlayer;
            while (winner == NoPlayer)
            {
                BoutRecord record = await PlayBoutAsync(contestants, waitsForAll: false, token);
                int scorer = ShowMatchBoutResult(record, contestants);
                if (scorer != NoPlayer)
                {
                    points[scorer]++;
                    _board.GetColumn(scorer).ShowPoints(points[scorer], _pointsToWin);
                }

                await ShowBoutResultAsync(record, contestants, token);

                if (scorer != NoPlayer && points[scorer] >= _pointsToWin) winner = scorer;
            }

            if (!announcesWinner) return winner;

            _board.GetColumn(winner).ShowWinner();
            _board.GetColumn(GetOpponent(firstPlayer, secondPlayer, winner)).SetDimmed(true);
            _board.Signal.ShowMessage(Format(MatchWinnerFormat, _board.FormatPlayer(winner)), string.Empty);
            PlaySe(_matchWinnerSe);
            await UniTask.Delay(ToTimeSpan(_matchWinnerSeconds), cancellationToken: token);

            return winner;
        }

        /// <summary>
        /// 2人の試合の1本の結果を <c>_boutResultSeconds</c> 秒見せる。合図のあとに押されて終わった1本では、
        /// その間に遅れて押した人(負けた側)の反応時間も、その人の列に出す。勝ち負けは変えない。
        /// フライングと時間切れの1本は、見せて待つだけ。
        /// </summary>
        private async UniTask ShowBoutResultAsync(BoutRecord record, IReadOnlyList<int> contestants, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            if (record.IsFlying || record.PressGroups.Count == 0)
            {
                await UniTask.Delay(ToTimeSpan(_boutResultSeconds), cancellationToken: token);
                return;
            }

            bool[] hasPressed = new bool[_playerCount];
            foreach (List<int> pressGroup in record.PressGroups)
            {
                foreach (int playerIndex in pressGroup)
                {
                    hasPressed[playerIndex] = true;
                }
            }

            double endTime = Time.timeAsDouble + _boutResultSeconds;
            while (Time.timeAsDouble < endTime)
            {
                await UniTask.NextFrame(token);

                List<int> latePressGroup = CollectPressedThisFrame(contestants, hasPressed);
                if (latePressGroup == null) continue;

                float reactionSeconds = (float)(Time.timeAsDouble - record.SignalTime);
                foreach (int playerIndex in latePressGroup)
                {
                    hasPressed[playerIndex] = true;
                    _board.GetColumn(playerIndex).ShowReaction(reactionSeconds);
                }
            }
        }

        /// <summary>
        /// 3人の総当たりで全員が1勝1敗のときの決定戦。3人同時に1本を行い、押した順に順位を付ける(<see cref="RankGroupAsync"/>)。
        /// </summary>
        private async UniTask<int[]> PlayTiebreakAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            List<int> players = new(CreatePlayerIndices());
            int[] ranking = new int[players.Count];

            _board.ShowMatch(TiebreakTitle, players);
            // 「押した順に順位が決まる」のような説明は出さない(「早く押せ」と読めて、フライングを誘うため)。
            _board.Signal.ShowMessage(TiebreakIntroText, string.Empty);
            await UniTask.Delay(ToTimeSpan(_introSeconds), cancellationToken: token);

            await RankGroupAsync(players, TopRankIndex, ranking, token);
            return ranking;
        }

        /// <summary>
        /// 決定戦で、<paramref name="group"/> の人に、上から <paramref name="firstRankIndex"/> 番目以降の順位を付けて <paramref name="ranking"/> に書く。
        /// 1本ごとに、上の順位から順に組に分ける(<see cref="SplitByBout"/>)。1人だけの組は、その場で順位が決まる。
        /// 2人以上の組(同時に押した・いっしょにフライングした・押さなかった)は、その人たちだけでもう1本行う。
        /// 組に分けられなかった(全員が同時・全員フライング・誰も押さない)ときは、同じ顔ぶれでやり直す。
        /// </summary>
        private async UniTask RankGroupAsync(List<int> group, int firstRankIndex, int[] ranking, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            if (group.Count == 1)
            {
                AssignRank(group[0], firstRankIndex, ranking);
                return;
            }

            List<List<int>> subgroups = null;
            bool isSplit = false;
            while (!isSplit)
            {
                _board.DimAllExcept(group);
                BoutRecord record = await PlayBoutAsync(group, waitsForAll: true, token);
                subgroups = SplitByBout(record, group);
                isSplit = subgroups.Count > 1;

                if (isSplit)
                {
                    AssignSingleRanks(subgroups, firstRankIndex, ranking);
                    ShowTiebreakBoutResult(record, subgroups);
                }
                else
                {
                    ShowRedoMessage(record);
                }

                await UniTask.Delay(ToTimeSpan(_boutResultSeconds), cancellationToken: token);
            }

            int rankIndex = firstRankIndex;
            foreach (List<int> subgroup in subgroups)
            {
                if (subgroup.Count > 1) await RankGroupAsync(subgroup, rankIndex, ranking, token);

                rankIndex += subgroup.Count;
            }
        }

        /// <summary>全試合のあと、全員の列を順位の順に並べ、優勝者を見せる。</summary>
        private async UniTask ShowChampionAsync(int[] ranking, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            _board.ShowMatch(ResultTitle, ranking);
            for (int i = 0; i < ranking.Length; i++)
            {
                _board.GetColumn(ranking[i]).ShowRank(i + FirstDisplayNumber);
            }

            int champion = ranking[TopRankIndex];
            _board.GetColumn(champion).ShowChampion();
            _board.Signal.ShowMessage(Format(ChampionFormat, _board.FormatPlayer(champion)), string.Empty);
            PlaySe(_matchWinnerSe);

            await UniTask.Delay(ToTimeSpan(_championSeconds), cancellationToken: token);
        }

        /// <summary>
        /// 1本を行う。READY… →(ランダムな間)→ 合図の「!」→ 押す、の順に進める。
        /// 合図より前に誰かが押したら、そのフレームに押した全員をフライングとして、すぐに終える。
        /// 合図のあとは、<paramref name="waitsForAll"/> が false なら誰かが押したフレームで終える(2人の試合)。
        /// true なら全員が押すまで待つ(決定戦)。どちらも、合図から <c>_noPressRedoSeconds</c> 秒たったら打ち切る。
        /// 押した人の列には、その場で反応時間かフライングを出す。中央の結果の言葉は、呼び出し元が出す。
        /// 入力は毎フレーム <see cref="PlayerAgent.WasPressedThisFrame"/> で読む(同じフレームの押下を「同時」と判定するため)。
        /// </summary>
        /// <param name="contestants">この1本に出る人。ほかの人の入力は無視する。</param>
        private async UniTask<BoutRecord> PlayBoutAsync(IReadOnlyList<int> contestants, bool waitsForAll, CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            CancellationToken token = linkedCts.Token;

            BoutRecord record = new();
            for (int i = 0; i < contestants.Count; i++)
            {
                _board.GetColumn(contestants[i]).ClearStatus();
            }

            _board.Signal.ShowReady();

            float signalDelaySeconds = Random.Range(_minSignalDelaySeconds, _maxSignalDelaySeconds);
            double readyTime = Time.timeAsDouble;

            // 合図の前。押したらフライング。
            // 先に1フレーム進めるので、READY… を出したフレームの押下は数えない(まだ前の1本の結果が見えていたときの押下なので)。
            while (true)
            {
                await UniTask.NextFrame(token);

                List<int> fliers = CollectPressedThisFrame(contestants, null);
                if (fliers != null)
                {
                    record.AddFlying(fliers);
                    for (int i = 0; i < fliers.Count; i++)
                    {
                        _board.GetColumn(fliers[i]).ShowFlying();
                    }

                    PlaySe(_flyingSe);
                    return record;
                }

                float elapsedSeconds = (float)(Time.timeAsDouble - readyTime);
                if (elapsedSeconds >= signalDelaySeconds) break;
            }

            // 合図のあと。合図を出したフレームの押下は、上でフライングとして見ている(合図はまだ見えていなかったので)。
            _board.Signal.ShowSignal();
            PlaySe(_signalSe);
            double signalTime = Time.timeAsDouble;
            record.MarkSignal(signalTime);
            bool[] hasPressed = new bool[_playerCount];
            int pressedCount = 0;
            while (true)
            {
                await UniTask.NextFrame(token);

                float reactionSeconds = (float)(Time.timeAsDouble - signalTime);
                List<int> pressGroup = CollectPressedThisFrame(contestants, hasPressed);
                if (pressGroup != null)
                {
                    record.AddPressGroup(pressGroup);
                    for (int i = 0; i < pressGroup.Count; i++)
                    {
                        hasPressed[pressGroup[i]] = true;
                        _board.GetColumn(pressGroup[i]).ShowReaction(reactionSeconds);
                    }

                    pressedCount += pressGroup.Count;
                    PlaySe(_pointSe);

                    if (!waitsForAll || pressedCount >= contestants.Count) return record;
                }

                if (reactionSeconds >= _noPressRedoSeconds) return record;
            }
        }

        /// <summary>
        /// <paramref name="contestants"/> のうち、このフレームに右ボタンを押した人を集める。誰も押していなければ null(毎フレームのアロケーションを避けるため)。
        /// <paramref name="alreadyPressed"/> が true の人は飛ばす(null なら全員を見る)。
        /// </summary>
        private List<int> CollectPressedThisFrame(IReadOnlyList<int> contestants, bool[] alreadyPressed)
        {
            List<int> pressed = null;
            for (int i = 0; i < contestants.Count; i++)
            {
                int playerIndex = contestants[i];
                if (alreadyPressed != null && alreadyPressed[playerIndex]) continue;
                if (!_agents[playerIndex].WasPressedThisFrame(ControllerInput.ButtonRight)) continue;

                pressed ??= new List<int>();
                pressed.Add(playerIndex);
            }

            return pressed;
        }

        /// <summary>
        /// 1本の記録から、<paramref name="group"/> の人を、上の順位から順に組に分ける。空の組は入れない。
        /// フライングなら [フライングしなかった人, フライングした人]。そうでなければ [押した順の組…, 押さなかった人]。
        /// 組が1つだけなら、分けられなかった(やり直し)ということ。
        /// </summary>
        private static List<List<int>> SplitByBout(BoutRecord record, IReadOnlyList<int> group)
        {
            List<List<int>> subgroups = new();
            if (record.IsFlying)
            {
                List<int> fliers = record.PressGroups[0];
                List<int> others = new(group);
                others.RemoveAll(fliers.Contains);

                if (others.Count > 0) subgroups.Add(others);
                subgroups.Add(fliers);
                return subgroups;
            }

            List<int> notPressed = new(group);
            foreach (List<int> pressGroup in record.PressGroups)
            {
                subgroups.Add(pressGroup);
                notPressed.RemoveAll(pressGroup.Contains);
            }

            if (notPressed.Count > 0) subgroups.Add(notPressed);
            return subgroups;
        }

        /// <summary>2人の試合の1本の結果を中央に出し、1本取った人を返す。やり直しなら <see cref="NoPlayer"/>。</summary>
        private int ShowMatchBoutResult(BoutRecord record, IReadOnlyList<int> contestants)
        {
            List<List<int>> subgroups = SplitByBout(record, contestants);
            if (subgroups.Count <= 1)
            {
                ShowRedoMessage(record);
                return NoPlayer;
            }

            // 2人なので、上の組は1人だけ(フライングなら相手、そうでなければ先に押した人)。
            int scorer = subgroups[0][0];
            string scorerLabel = _board.FormatPlayer(scorer);
            if (record.IsFlying)
            {
                _board.Signal.ShowAlert(FlyingText, Format(FlyingPointFormat, scorerLabel));
            }
            else
            {
                _board.Signal.ShowMessage(Format(PointFormat, scorerLabel), string.Empty);
            }

            return scorer;
        }

        /// <summary>決定戦の1本で、順位が(一部でも)決まったときの中央の言葉。まだ決まっていない組があれば、もう1本行う顔ぶれを出す。</summary>
        private void ShowTiebreakBoutResult(BoutRecord record, List<List<int>> subgroups)
        {
            List<int> undecided = subgroups.Find(subgroup => subgroup.Count > 1);

            if (record.IsFlying)
            {
                string subText = undecided != null ? Format(OneMoreFormat, FormatVersus(undecided)) : string.Empty;
                _board.Signal.ShowAlert(FlyingText, subText);
            }
            else if (undecided != null)
            {
                _board.Signal.ShowMessage(OneMoreText, FormatVersus(undecided));
            }
            else
            {
                _board.Signal.ShowMessage(DecidedText, string.Empty);
            }
        }

        /// <summary>やり直しになった1本の、中央の言葉(やり直す理由)。</summary>
        private void ShowRedoMessage(BoutRecord record)
        {
            if (record.IsFlying)
            {
                _board.Signal.ShowAlert(AllFlyingText, RedoText);
                return;
            }

            // 組に分けられなかったのは、誰も押さなかったか、全員が同じフレームに押したとき。
            string reason = record.PressGroups.Count == 0 ? TimeUpText : SimultaneousText;
            _board.Signal.ShowMessage(reason, RedoText);
        }

        /// <summary>1人だけの組に、その場で順位を付ける(2人以上の組は、あとでもう1本行って決める)。</summary>
        private void AssignSingleRanks(List<List<int>> subgroups, int firstRankIndex, int[] ranking)
        {
            int rankIndex = firstRankIndex;
            foreach (List<int> subgroup in subgroups)
            {
                if (subgroup.Count == 1) AssignRank(subgroup[0], rankIndex, ranking);

                rankIndex += subgroup.Count;
            }
        }

        private void AssignRank(int playerIndex, int rankIndex, int[] ranking)
        {
            ranking[rankIndex] = playerIndex;
            _board.GetColumn(playerIndex).ShowRank(rankIndex + FirstDisplayNumber);
        }

        /// <summary>「P2 vs P4」のように、色つきの名前を並べる。</summary>
        private string FormatVersus(IReadOnlyList<int> players)
        {
            string[] labels = new string[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                labels[i] = _board.FormatPlayer(players[i]);
            }

            return string.Join(VersusSeparator, labels);
        }

        /// <summary>参加している人のプレイヤー番号(0〜人数-1)を、小さい順に並べた配列を作る。</summary>
        private int[] CreatePlayerIndices()
        {
            int[] indices = new int[_playerCount];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = i;
            }

            return indices;
        }

        private static int GetOpponent(int firstPlayer, int secondPlayer, int player)
        {
            return player == firstPlayer ? secondPlayer : firstPlayer;
        }

        private static bool AreAllEqual(int[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] != values[0]) return false;
            }

            return true;
        }

        /// <summary>配列の中身を、ランダムな順に並べ替える(Fisher–Yates)。</summary>
        private static void Shuffle(int[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }

        private static string Format(string format, object argument)
        {
            return string.Format(CultureInfo.InvariantCulture, format, argument);
        }

        /// <summary>UniTask.Delay に渡す長さ。Time.timeScale に従うので、切断の一時停止中は待ち時間も止まる。</summary>
        private static TimeSpan ToTimeSpan(float seconds)
        {
            return TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
        }

        private static void PlaySe(AudioClip clip)
        {
            if (clip == null) return;

            SEManager.Instance.Play(clip);
        }
    }
}
