using System;
using System.Collections.Generic;
using System.Linq;

namespace Party.AppCore
{
    /// <summary>
    /// 1回のミニゲームの着順結果を表す不変オブジェクト。
    /// 「同着」を表現できるよう、上位から順に並べた「ティア(同着グループ)」のリストとして着順を保持する。
    /// スコア制・レース制(タイム)・サバイバル制など、どのジャンルのミニゲームでもこの形に変換して
    /// <see cref="MiniGameBase.FinishGame"/> へ渡す。生成には <see cref="FromRanking"/> / <see cref="FromScores"/> を使う。
    /// <see cref="FromScores"/> で作った結果は、プレイヤーごとのスコアと単位も持つ(Result画面が、順位ボードにスコアを出すため)。
    /// <see cref="FromRanking"/> で作った結果はスコアを持たないので、Result画面にスコアは出ない。
    /// </summary>
    public sealed class GameResult
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int FirstRank = 1;
        private const int UnrankedRank = 0;

        private readonly int[][] _tiers;
        private readonly Dictionary<int, float> _scores;
        private readonly string _scoreUnit;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>
        /// 上位から順に並んだ着順ティア。各ティアには同着のプレイヤーIndexが入る。
        /// 例: <c>[[2], [0, 3], [1]]</c> は「P2が1位、P0とP3が同着2位、P1が4位」を表す。
        /// </summary>
        public IReadOnlyList<IReadOnlyList<int>> Tiers => _tiers;

        /// <summary>最上位ティア(1位)のプレイヤーIndex一覧。同着なら複数人になる。</summary>
        public IReadOnlyList<int> Winners => _tiers.Length > 0 ? _tiers[0] : Array.Empty<int>();

        /// <summary>スコアを持っているか。<see cref="FromScores"/> で作った結果は true、<see cref="FromRanking"/> で作った結果は false。</summary>
        public bool HasScores => _scores != null;

        /// <summary>スコアの単位(「回」「点」「秒」など)。単位が無い場合や、スコアを持たない結果では空文字。</summary>
        public string ScoreUnit => _scoreUnit;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private GameResult(int[][] tiers, Dictionary<int, float> scores, string scoreUnit)
        {
            _tiers = tiers;
            _scores = scores;
            _scoreUnit = scoreUnit;
        }

        /// <summary>
        /// 指定したプレイヤーのスコアを取り出す。スコアを持たない結果(<see cref="FromRanking"/>)や、結果に含まれないプレイヤーなら false。
        /// </summary>
        public bool TryGetScore(int playerIndex, out float score)
        {
            score = 0f;
            return _scores != null && _scores.TryGetValue(playerIndex, out score);
        }

        /// <summary>
        /// 既に着順が確定している場合に、上位から順にプレイヤーIndexを並べて生成する(同着なし)。
        /// </summary>
        public static GameResult FromRanking(params int[] playerIndicesInOrder)
        {
            if (playerIndicesInOrder == null) throw new ArgumentNullException(nameof(playerIndicesInOrder));

            int[][] tiers = new int[playerIndicesInOrder.Length][];
            for (int i = 0; i < playerIndicesInOrder.Length; i++)
            {
                tiers[i] = new[] { playerIndicesInOrder[i] };
            }

            return new GameResult(tiers, null, string.Empty);
        }

        /// <summary>
        /// プレイヤーごとのスコアから着順を生成する。同スコアのプレイヤーは同着として扱う。
        /// スコアと単位は結果に残り、Result画面の順位ボードに「37回」「3.52秒」のように表示される
        /// (整数のスコアは小数点なし、小数を含むスコアは小数第2位まで)。
        /// </summary>
        /// <param name="scoreByPlayerIndex">プレイヤーIndex → スコア。</param>
        /// <param name="unit">スコアの単位(例: 「回」「点」「秒」)。単位が要らないときは空文字("")を渡す。</param>
        /// <param name="higherIsBetter">スコアが高いほど上位ならtrue。タイムなど低いほど上位ならfalse。</param>
        public static GameResult FromScores(IReadOnlyDictionary<int, float> scoreByPlayerIndex, string unit, bool higherIsBetter = true)
        {
            if (scoreByPlayerIndex == null) throw new ArgumentNullException(nameof(scoreByPlayerIndex));
            if (unit == null) throw new ArgumentNullException(nameof(unit), "単位が要らないときは、nullではなく空文字(\"\")を渡してください。");

            IEnumerable<IGrouping<float, KeyValuePair<int, float>>> groupedByScore =
                scoreByPlayerIndex.GroupBy(pair => pair.Value);

            IOrderedEnumerable<IGrouping<float, KeyValuePair<int, float>>> orderedTiers = higherIsBetter
                ? groupedByScore.OrderByDescending(group => group.Key)
                : groupedByScore.OrderBy(group => group.Key);

            int[][] tiers = orderedTiers
                .Select(group => group.Select(pair => pair.Key).ToArray())
                .ToArray();

            Dictionary<int, float> scores = scoreByPlayerIndex.ToDictionary(pair => pair.Key, pair => pair.Value);
            return new GameResult(tiers, scores, unit);
        }

        /// <summary>
        /// 参加者全員(プレイヤー番号 0〜人数-1)を同着1位にした結果を作る(スコアなし)。
        /// 基盤用: ミニゲームが結果を作れなかったときに、GameSession が代わりに使う。
        /// </summary>
        internal static GameResult AllTied(int playerCount)
        {
            int[] everyone = Enumerable.Range(0, playerCount).ToArray();
            return new GameResult(new[] { everyone }, null, string.Empty);
        }

        /// <summary>
        /// 旧形式(単位なし)の <see cref="FromScores"/>。移行のために残してあり、使うとコンパイルエラーになる(エラーの文面が、直し方の案内になる)。
        /// 全員が新しい形式へ移ったら、このメソッドは削除してよい。
        /// </summary>
        [Obsolete("FromScores には、スコアの単位を渡してください。例: GameResult.FromScores(scores, \"回\")。" +
                  "タイムのように低いほど上位なら GameResult.FromScores(times, \"秒\", higherIsBetter: false)。単位が要らないなら \"\" を渡します。", true)]
        public static GameResult FromScores(IReadOnlyDictionary<int, float> scoreByPlayerIndex, bool higherIsBetter = true)
        {
            throw new NotSupportedException("単位の無い FromScores は使えません。単位を渡す形に書き換えてください。");
        }

        /// <summary>
        /// 指定したプレイヤーの順位(1始まり)を返す。同着は同じ順位になる(1, 2, 2, 4 方式)。
        /// 結果に含まれないプレイヤーIndexの場合は <see cref="UnrankedRank"/>(0)を返す。
        /// </summary>
        public int GetRank(int playerIndex)
        {
            int rank = FirstRank;
            for (int i = 0; i < _tiers.Length; i++)
            {
                if (Array.IndexOf(_tiers[i], playerIndex) >= 0) return rank;
                rank += _tiers[i].Length;
            }

            return UnrankedRank;
        }
    }
}
