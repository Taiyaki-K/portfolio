using System;
using System.Collections.Generic;

using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 候補からランダムに1つ選ぶ <see cref="IMiniGameSelector"/> の実装。
    /// 既定では、全部の候補が1回ずつ出るまで同じミニゲームを出さない(シャッフルした山から1枚ずつ引くような出し方)。
    /// 全部出終わったら次の周に入り、また全部の候補から選ぶ。今の周でどれが出たかは、出題履歴(<c>history</c>)を古い順にたどって求める
    /// (このクラスは状態を持たない。履歴はセッションの開始で空になるので、周もセッションごとに数え直しになる)。
    /// <see cref="_allowRepeatBeforeAllPlayed"/> を ON にすると、全部出る前でも同じミニゲームがまた出る(以前の出し方)。
    /// どちらの場合も、<see cref="_avoidImmediateRepeat"/> が ON なら、直前と同じミニゲームは続けて出さない(周の変わり目も含む)。
    /// </summary>
    [Serializable]
    public sealed class RandomMiniGameSelector : IMiniGameSelector
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("候補が2つ以上あるとき、直前と同じミニゲームを連続で出さない")]
        private bool _avoidImmediateRepeat = true;

        // 既定値(false)を「全部出るまで被らせない」にしてある。Bootstrap に保存済みの設定にはこの欄が無いため、
        // 欄が無いときの値(false)で新しい出し方になるようにするため。
        [SerializeField, Tooltip("ON にすると、全部のミニゲームが1回ずつ出る前でも、同じミニゲームがまた出る(以前の出し方)。" +
                                 "OFF(既定)なら、全部が1回ずつ出るまで同じミニゲームを出さない。")]
        private bool _allowRepeatBeforeAllPlayed;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MiniGameDefinition SelectNext(
            IReadOnlyList<MiniGameDefinition> candidates,
            IReadOnlyList<MiniGameDefinition> history)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (candidates.Count == 0) throw new ArgumentException("候補が空です。", nameof(candidates));

            List<MiniGameDefinition> pool = new(candidates);
            if (!_allowRepeatBeforeAllPlayed)
            {
                HashSet<MiniGameDefinition> playedInCurrentRound = CollectPlayedInCurrentRound(candidates, history);
                pool.RemoveAll(playedInCurrentRound.Contains);
            }

            MiniGameDefinition previous = history != null && history.Count > 0
                ? history[history.Count - 1]
                : null;
            if (_avoidImmediateRepeat && previous != null && pool.Count > 1)
            {
                pool.Remove(previous);
            }

            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        /// <summary>
        /// 出題履歴を古い順にたどり、今の周ですでに出たミニゲームを集める。
        /// 候補が全部出そろった時点で周が終わり、次のミニゲームから新しい周として数え直す。
        /// 同じ周の中で同じミニゲームが2回目に出ていたら(以前の出し方で遊んだ履歴など)、そこから新しい周として数え直す。
        /// 候補に無いミニゲーム(人数が合わないもの)は数えない。
        /// </summary>
        private static HashSet<MiniGameDefinition> CollectPlayedInCurrentRound(
            IReadOnlyList<MiniGameDefinition> candidates,
            IReadOnlyList<MiniGameDefinition> history)
        {
            HashSet<MiniGameDefinition> candidateSet = new(candidates);
            HashSet<MiniGameDefinition> played = new();
            if (history == null) return played;

            foreach (MiniGameDefinition game in history)
            {
                if (game == null || !candidateSet.Contains(game)) continue;

                if (played.Count >= candidateSet.Count) played.Clear();

                if (!played.Add(game))
                {
                    played.Clear();
                    played.Add(game);
                }
            }

            // 最後の周が出そろっていたら、次は新しい周(全部が候補)になる。
            if (played.Count >= candidateSet.Count) played.Clear();

            return played;
        }
    }
}
